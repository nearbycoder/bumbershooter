using UnityEngine;
using UnityEngine.Rendering;

namespace Bumbershooter
{
    /// <summary>
    /// Thousands of painted quads in one draw call: the corners are worked out here and written into one mesh a frame. (Instanced, WebGL and GLES
    /// manage 64 at a time.) Colours travel as square roots, so a byte is enough for the dark ones too. Bumber/Fx unpacks them.
    /// </summary>
    public sealed class Quads
    {
        struct Corner { public Vector3 At; public Color32 Tint, Ext; }              // Ext: corner + 4 x shape, wear, ink, glow
        readonly Mesh mesh; readonly RenderParams rp; readonly int most; readonly Corner[] corners; int n;
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers | MeshUpdateFlags.DontResetBoneBounds;

        public Quads(Material mat, int most)
        {
            this.most = most; corners = new Corner[most * 4];
            mesh = new Mesh { name = "quads" }; mesh.MarkDynamic(); mesh.SetVertexBufferParams(most * 4, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4));
            var t = new ushort[most * 6]; for (int i = 0, v = 0; i < t.Length; i += 6, v += 4) { t[i] = (ushort)v; t[i + 1] = (ushort)(v + 2); t[i + 2] = (ushort)(v + 1); t[i + 3] = (ushort)(v + 1); t[i + 4] = (ushort)(v + 2); t[i + 5] = (ushort)(v + 3); }
            mesh.SetIndexBufferParams(t.Length, IndexFormat.UInt16); mesh.SetIndexBufferData(t, 0, 0, t.Length, Quiet); mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000);
            rp = new RenderParams(mat) { worldBounds = mesh.bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false };
        }

        static byte Byte(float v) => (byte)(Mathf.Clamp01(v) * 255 + .5f);
        static byte Root(float v) => Byte(Mathf.Sqrt(Mathf.Clamp01(v)));

        /// <summary>m places a unit quad. tint: linear colour and opacity. ext: shape, wear 0..1, ink -2..2, glow 0..2, see Fx.shader.</summary>
        public void Add(in Matrix4x4 m, in Vector4 tint, in Vector4 ext)
        {
            if (n == most) return; int at = n++ * 4;
            float rx = m.m00 * .5f, ry = m.m10 * .5f, rz = m.m20 * .5f, ux = m.m01 * .5f, uy = m.m11 * .5f, uz = m.m21 * .5f;
            var paint = new Color32(Root(tint.x), Root(tint.y), Root(tint.z), Byte(tint.w)); var e = new Color32((byte)((int)ext.x * 4), Byte(ext.y), Byte(ext.z * .25f + .5f), Byte(ext.w * .5f));
            for (int i = 0; i < 4; i++)
            {
                float a = (i & 1) * 2 - 1, b = (i >> 1) * 2 - 1; ref var c = ref corners[at + i]; c.At.x = m.m03 + rx * a + ux * b; c.At.y = m.m13 + ry * a + uy * b; c.At.z = m.m23 + rz * a + uz * b; c.Tint = paint; c.Ext = e; e.r++;
            }
        }

        public void Flush()
        {
            if (n == 0) return; mesh.SetVertexBufferData(corners, 0, 0, n * 4, 0, Quiet); mesh.SetSubMesh(0, new SubMeshDescriptor(0, n * 6) { bounds = mesh.bounds }, Quiet); Graphics.RenderMesh(rp, mesh, 0, Matrix4x4.identity); n = 0;
        }
    }
}
