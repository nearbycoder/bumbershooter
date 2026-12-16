using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Bumbershooter
{
    /// <summary>
    /// The flood: one big disc under the camera, a camera below the surface that films the mirror image, and a small map of impact rings.
    /// The mirror camera is the real one reflected in y = 0 with its x axis flipped back, so triangles keep their winding; the shader reads it at 1 - u.
    /// </summary>
    public sealed class Water
    {
        public const int Layer = 4;                                    // Unity's built-in Water layer: anything on it is not mirrored
        /// <summary>The layer of what stands in the water. Where the picture's depth cannot be copied (WebGL, GLES with smoothing) only these are drawn a second time, for the foam round them.</summary>
        public const int Wades = 8;
        /// <summary>The same for what is yours and not part of the scenery (the Stand): not in the still panorama.</summary>
        public const int Yours = 9;
        public static Transform Wade(Transform t, int layer = Wades) { if (t) foreach (var r in t.GetComponentsInChildren<Renderer>(true)) r.gameObject.layer = layer; return t; }
        const int MaxRings = 320; const float Area = 68;               // metres the ripple map covers

        readonly Material mat; readonly Mesh disc; readonly Camera eye; RenderTexture mirror, map; int mirrorLines; bool rest;
        struct Ring { public Vector2 At; public float Born, Strength; }
        readonly Ring[] rings = new Ring[MaxRings]; int next;
        struct Corner { public Vector3 P; public Vector4 Q; public Vector2 K; }
        readonly Mesh quads; NativeArray<Corner> corners; readonly CommandBuffer cmd = new CommandBuffer { name = "Ripples" }; readonly Material ringMat;

        static readonly int MirrorTex = Shader.PropertyToID("_MirrorTex"), RippleMap = Shader.PropertyToID("_RippleMap"), RippleArea = Shader.PropertyToID("_RippleArea"), Look = Shader.PropertyToID("_Look"), Look2 = Shader.PropertyToID("_Look2"),
            Deep = Shader.PropertyToID("_Deep"), Shallow = Shader.PropertyToID("_Shallow"), Foam = Shader.PropertyToID("_Foam"), Bank = Shader.PropertyToID("_Bank"), Body = Shader.PropertyToID("_CloudBody"), Lit = Shader.PropertyToID("_CloudLit"), MirrorX = Shader.PropertyToID("_MirrorX"), MirrorY = Shader.PropertyToID("_MirrorY"), MirrorW = Shader.PropertyToID("_MirrorW");

        public Water()
        {
            mat = new Material(Shader.Find("Bumber/Water")); mat.SetTexture("_Ripples", Resources.Load<Texture2D>("Paint/ripples")); mat.SetTexture("_Rings", Resources.Load<Texture2D>("Paint/rings"));
            disc = Disc(); ringMat = new Material(Shader.Find("Bumber/Ripple"));
            eye = new GameObject("Mirror").AddComponent<Camera>(); eye.enabled = false; eye.depth = -10; eye.cullingMask = ~(1 << Layer | 1 << 5); eye.clearFlags = CameraClearFlags.SolidColor; eye.allowMSAA = false;
            var d = eye.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false; d.requiresColorOption = CameraOverrideOption.Off; d.requiresDepthOption = CameraOverrideOption.Off; d.antialiasing = AntialiasingMode.None;
            quads = new Mesh { name = "rings" }; quads.MarkDynamic(); corners = new NativeArray<Corner>(MaxRings * 4, Allocator.Persistent);
            quads.SetVertexBufferParams(MaxRings * 4, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 2));
            var idx = new ushort[MaxRings * 6]; for (int i = 0; i < MaxRings; i++) { int v = i * 4, t = i * 6; idx[t] = (ushort)v; idx[t + 1] = (ushort)(v + 1); idx[t + 2] = (ushort)(v + 2); idx[t + 3] = (ushort)v; idx[t + 4] = (ushort)(v + 2); idx[t + 5] = (ushort)(v + 3); }
            quads.SetIndexBufferParams(idx.Length, IndexFormat.UInt16); quads.SetIndexBufferData(idx, 0, 0, idx.Length); quads.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f);
            if (Application.isBatchMode) new GameObject("Mirror by hand").AddComponent<ByHand>().Eye = eye;
            Application.quitting += () => { if (corners.IsCreated) corners.Dispose(); };
        }

        /// <summary>Without a window Unity only renders cameras when asked to. Capture asks for the real one at the end of the frame, so this films the mirror just before it.</summary>
        sealed class ByHand : MonoBehaviour
        {
            public Camera Eye; readonly WaitForEndOfFrame end = new WaitForEndOfFrame();
            System.Collections.IEnumerator Start() { while (true) { yield return end; if (Eye.enabled) Eye.Render(); } }
        }

        /// <summary>A fan with rings that get wider outwards: fine steps near, the horizon far away.</summary>
        static Mesh Disc()
        {
            const int seg = 48; float[] r = { 3, 10, 30, 90, 260, 900 }; var v = new Vector3[1 + r.Length * seg]; var t = new int[seg * 3 + (r.Length - 1) * seg * 6]; int n = 0;
            for (int i = 0; i < r.Length; i++) for (int k = 0; k < seg; k++) { float a = k * Mathf.PI * 2 / seg; v[1 + i * seg + k] = new Vector3(Mathf.Cos(a) * r[i], 0, Mathf.Sin(a) * r[i]); }
            for (int k = 0; k < seg; k++)
            {
                int q = (k + 1) % seg; t[n++] = 0; t[n++] = 1 + q; t[n++] = 1 + k;
                for (int i = 0; i < r.Length - 1; i++) { int a = 1 + i * seg + k, b = 1 + i * seg + q, c = a + seg, d = b + seg; t[n++] = a; t[n++] = b; t[n++] = c; t[n++] = b; t[n++] = d; t[n++] = c; }
            }
            return new Mesh { name = "flood", vertices = v, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 2000) };
        }

        Vector4 look2;
        /// <summary>How far the cloud panorama has turned, for the reflection without a mirror.</summary>
        public void Turn(float turn) { look2.w = turn; mat.SetVector(Look2, look2); }

        public void Dress(Mood m, Texture bank)
        {
            mat.SetVector(Deep, m.WaterDeep.linear); mat.SetVector(Shallow, m.WaterShallow.linear); mat.SetVector(Foam, m.Foam.linear); mat.SetVector(Body, m.CloudBody.linear); mat.SetVector(Lit, m.CloudLit.linear); mat.SetTexture(Bank, bank);
            mat.SetVector(Look, new Vector4(Quality.MirrorLines > 0 ? 1 : 0, Quality.Level > 0 ? 1 : 0, m.Rain, m.Chop)); look2 = new Vector4(m.Reflect, m.Glitter, m.Mud, look2.w);
        }

        public void Reset() { for (int i = 0; i < MaxRings; i++) rings[i].Strength = 0; }
        public void Ripple(Vector3 p, float strength) { rings[next] = new Ring { At = new Vector2(p.x, p.z), Born = Clock.Now, Strength = Mathf.Min(strength, 2.5f) }; next = (next + 1) % MaxRings; }

        public void Draw(Camera cam)
        {
            Graphics.RenderMesh(new RenderParams(mat) { layer = Layer, worldBounds = new Bounds(cam.transform.position, Vector3.one * 2000) }, disc, 0, Matrix4x4.identity);
            DrawRings(cam); PlaceMirror(cam);
        }

        /// <summary>No water in sight: the mirror need not look either.</summary>
        public void Rest() => eye.enabled = false;

        void DrawRings(Camera cam)
        {
            int size = Quality.Level == 0 ? 512 : 1024;
            if (!map || map.width != size) { if (map) map.Release(); map = new RenderTexture(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "ripples", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }; Shader.SetGlobalTexture(RippleMap, map); }
            var f = cam.transform.forward; f.y = 0; var mid = cam.transform.position + f.normalized * (Area * .5f - 8); float x0 = mid.x - Area / 2, z0 = mid.z - Area / 2; int n = 0;
            for (int i = 0; i < MaxRings; i++)
            {
                ref var r = ref rings[i]; if (r.Strength <= 0) continue;
                float age = Clock.Now - r.Born, life = 1.5f + r.Strength * 1.1f; if (age > life) { r.Strength = 0; continue; }
                float front = age * (1.25f + .25f * r.Strength), width = .20f + .17f * r.Strength + age * .07f, reach = front + width * 1.4f, fade = 1 - age / life, k = Mathf.Min(1.4f, .35f + r.Strength * .5f) * fade * fade * Mathf.Min(1, age * 14 + .3f) / (1 + front * .35f);
                float x = (r.At.x - x0) / Area, z = (r.At.y - z0) / Area, h = reach / Area; if (x < -h || z < -h || x > 1 + h || z > 1 + h) continue;
                for (int c = 0; c < 4; c++) { float sx = c == 0 || c == 3 ? -1 : 1, sz = c < 2 ? -1 : 1; corners[n++] = new Corner { P = new Vector3(x + sx * h, z + sz * h, 0), Q = new Vector4(sx * reach, sz * reach, front, width), K = new Vector2(k, 5.2f) }; }
            }
            while (n < 4) corners[n++] = default;                // always something: WebGL skips a frame's first full-screen pass (the colour table!) if the mesh drawn before it has been destroyed since
            quads.SetVertexBufferData(corners, 0, 0, n, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers); quads.SetSubMesh(0, new SubMeshDescriptor(0, n / 4 * 6), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            cmd.Clear(); cmd.SetRenderTarget(map); cmd.ClearRenderTarget(false, true, Color.clear); cmd.DrawMesh(quads, Matrix4x4.identity, ringMat, 0, 0); Graphics.ExecuteCommandBuffer(cmd);
            Shader.SetGlobalVector(RippleArea, new Vector4(x0, z0, 1 / Area, 0));
        }

        RenderTexture still; const int Face = 256;
        /// <summary>
        /// For machines that cannot draw everything twice a frame: films the scenery once, all the way round from the middle of the pond, and the
        /// water reflects that from then on. What moves is missing, the place itself is all there. Everything to be seen must have been drawn this frame.
        /// </summary>
        public void Film()
        {
            if (!still) still = new RenderTexture(Face * 4, Face, 0, Format) { name = "still", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var one = RenderTexture.GetTemporary(Face, Face, 24, Format); int mask = eye.cullingMask; eye.cullingMask &= ~(1 << Yours); eye.targetTexture = one; eye.nearClipPlane = 1; eye.farClipPlane = 1000; const float n = 1;
            for (int i = 0; i < 4; i++)
            {
                eye.transform.SetPositionAndRotation(new Vector3(0, .3f, 4), Quaternion.Euler(0, i * 90, 0)); eye.ResetWorldToCameraMatrix(); eye.projectionMatrix = Matrix4x4.Frustum(-n, n, -.02f * n, n, n, 1000); eye.Render();
                cmd.Clear(); cmd.SetRenderTarget(still); cmd.SetViewport(new Rect(i * Face, 0, Face, Face)); Blitter.BlitTexture(cmd, one, new Vector4(1, 1, 0, 0), Blitter.GetBlitMaterial(TextureDimension.Tex2D), 0); Graphics.ExecuteCommandBuffer(cmd);
            }
            eye.cullingMask = mask; eye.targetTexture = null; RenderTexture.ReleaseTemporary(one); mirrorLines = 0; Shader.SetGlobalTexture(MirrorTex, still);
        }
        static RenderTextureFormat Format => SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.RGB111110Float) ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.ARGBHalf;

        void PlaceMirror(Camera cam)
        {
            int lines = Quality.MirrorLines; rest = Quality.Level < 2 && !rest;            // every other frame is enough, see _MirrorX
            eye.enabled = lines > 0 && !rest && cam.transform.position.y > .05f; if (!eye.enabled) return;
            if (!mirror || mirrorLines != lines || Mathf.Abs(mirror.width / (float)mirror.height - cam.aspect) > .02f)
            {
                if (mirror) mirror.Release(); mirrorLines = lines;
                mirror = new RenderTexture(Mathf.RoundToInt(lines * cam.aspect / 4) * 4, lines, 24, Format) { name = "mirror", useMipMap = false, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                
            }
            eye.targetTexture = mirror; Shader.SetGlobalTexture(MirrorTex, mirror);
            var t = cam.transform; Vector3 p = t.position, f = t.forward, u = t.up; p.y = -p.y; f.y = -f.y; u.y = -u.y;
            eye.transform.SetPositionAndRotation(p, Quaternion.LookRotation(f, u)); eye.fieldOfView = cam.fieldOfView; eye.nearClipPlane = cam.nearClipPlane; eye.farClipPlane = cam.farClipPlane; eye.ResetProjectionMatrix(); eye.aspect = cam.aspect;
            var w2c = eye.worldToCameraMatrix; var seen = eye.projectionMatrix * w2c; mat.SetVector(MirrorX, seen.GetRow(0)); mat.SetVector(MirrorY, seen.GetRow(1)); mat.SetVector(MirrorW, seen.GetRow(3)); Vector3 n = w2c.MultiplyVector(Vector3.up), o = w2c.MultiplyPoint(new Vector3(0, -.015f, 0)); eye.projectionMatrix = eye.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(n, o)));      // nothing below the surface
        }
    }
}
