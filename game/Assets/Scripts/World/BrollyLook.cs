using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// How umbrellas look: procedural meshes (BrollyTailor), one material per kind, fold animation in the vertex shader.
    /// Kinds 0..11 are Economy.Kinds, 12 is the Red One, 13 is the player's own see-through dome.
    ///
    /// Model space: the shaft is the Y axis, canopy rim plane near y = 0 when open, canopy radius 1, top spike (ferrule) tip at
    /// y = +TipY, handle end at y = -HandleY. Closed, the canopy wraps the shaft between them.
    /// A landed brolly is upside down (spike in the mud, handle in the air).
    /// Per-instance vector: x = fold (0 open .. 1 closed, may overshoot either way; below about -0.4 it is blown inside out),
    /// y = white flash 0..1, z = random seed 0..1, w = flutter strength 0..1. A negative w flutters the same but makes the
    /// cloth trail the way it does when opening instead of closing (only matters while x is between 0 and 1).
    /// </summary>
    public static class BrollyLook
    {
        public const float TipY = .42f, HandleY = 1.0f;
        public const int Kinds = 14, Details = 4;
        const int Slice = 511;

        static readonly Mesh[,] meshes = new Mesh[Kinds, Details]; static readonly Material[][] mats = new Material[Kinds][];     // cloth and frame, and for some the light they throw
        static readonly Vector4[] slice = new Vector4[Slice]; static MaterialPropertyBlock block; static Shader shader;
        static readonly int InstId = Shader.PropertyToID("_Inst"), TimeId = Shader.PropertyToID("_BrollyTime");
        static readonly int[] tints = { 0xf7a41c, 0x35458a, 0x1ba3a3, 0xff9cc0, 0x58b0f0, 0x9a3a86, 0xf3e4f5, 0x565cae, 0x6fe0dc, 0xf0b63c, 0x14938c, 0x4a3fa0, 0xdc2f22, 0xeca81e };

        public static void Init()
        {
            if (shader) return;
            shader = Shader.Find("Bumber/Brolly"); block = new MaterialPropertyBlock();
            for (int k = 0; k < Kinds; k++)
            {
                var c = BrollyCut.All[k]; var m = new Material(shader) { name = "Brolly " + k, enableInstancing = true };
                for (int i = 0; i < Kinds; i++) if (i != k) m.DisableKeyword("K" + i); m.EnableKeyword("K" + k);
                m.SetVector("_Dome", new Vector4(c.A0 * Mathf.Deg2Rad, c.A1 * Mathf.Deg2Rad, c.Length, c.Top)); m.SetVector("_Link", new Vector4(BrollyCut.Joint, c.Stretcher, c.Half, 0)); m.SetVector("_Body", new Vector4(c.Thin, c.Gloss, c.Pulse));
                if (c.Sheer) { m.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZW", 0); m.renderQueue = 3000; }
                mats[k] = new[] { m };
                if (c.Throws) { var light = new Material(m) { name = m.name + " light", renderQueue = 3001 }; light.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.One); light.SetFloat("_ZW", 0); mats[k] = new[] { m, light }; }
                for (int d = 0; d < Details; d++) meshes[k, d] = BrollyTailor.Sew(c, d, $"brolly {k}.{d}");
            }
        }

        /// <summary>Draws in slices, so count may be anything up to the array length.</summary>
        public static void Draw(int kind, bool near, Matrix4x4[] matrices, Vector4[] inst, int count) => Draw(kind, near ? 2 : 0, matrices, inst, 0, count);

        /// <summary>detail: 3 in your hand (about 2500 triangles), 2 a stone's throw away (1200), 1 across the garden (450), 0 on the horizon (120).</summary>
        public static void Draw(int kind, int detail, Matrix4x4[] matrices, Vector4[] inst, int start, int count)
        {
            Init(); var rp = new RenderParams { worldBounds = new Bounds(Vector3.zero, Vector3.one * 800), matProps = block, layer = 0, renderingLayerMask = uint.MaxValue };
            for (int s = 0; s < count; s += Slice)
            {
                int n = Mathf.Min(Slice, count - s); System.Array.Copy(inst, start + s, slice, 0, n); block.SetVectorArray(InstId, slice);
                for (int part = 0; part < mats[kind].Length; part++) { rp.material = mats[kind][part]; Graphics.RenderMeshInstanced(rp, meshes[kind, detail], part, matrices, n, start + s); }
            }
        }
        /// <summary>The cloth's clock, once a frame. Wraps where every wave in the shader does.</summary>
        public static void Tick() => Shader.SetGlobalFloat(TimeId, Clock.Now % (200 * Mathf.PI));

        /// <summary>Draws one of each far out of sight, so no shader is compiled in the middle of the action.</summary>
        public static void Warm()
        {
            warmM[0] = Matrix4x4.Translate(Vector3.down * 300);
            for (int k = 0; k < Kinds; k++) Draw(k, 0, warmM, warmI, 0, 1);
        }
        static readonly Matrix4x4[] warmM = new Matrix4x4[1]; static readonly Vector4[] warmI = new Vector4[1];

        /// <summary>A single brolly as a GameObject (ceremony, Stand, your own). Set its fold with SetFold.</summary>
        public static Transform Prop(int kind, Transform parent = null)
        {
            Init();
            var t = new GameObject("brolly " + kind).transform; t.SetParent(parent, false);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = meshes[kind, 3]; var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterials = mats[kind];
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; SetFold(t, 0, .4f); return t;
        }
        static readonly Vector4 propSeed = new Vector4(0, 0, .37f, 0); static MaterialPropertyBlock propBlock;
        public static void SetFold(Transform prop, float fold, float flutter = 0, float flash = 0)
        {
            var v = propSeed; v.x = fold; v.y = flash; v.w = flutter; (propBlock ??= new MaterialPropertyBlock()).SetVector(InstId, v);
            if (prop.TryGetComponent<MeshRenderer>(out var r)) r.SetPropertyBlock(propBlock);
        }

        /// <summary>Main canopy colour, for particles, UI tints and popups.</summary>
        public static Color Tint(int kind) { int c = tints[kind]; return new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255); }
    }
}
