using System.Collections.Generic;
using UnityEngine;

namespace Bumbershooter
{
    /// <summary>What the rain looks like from above. A flat sea of cloud with sculpted ones standing in it, bigger towards the edge of the world.</summary>
    public sealed class CloudSea
    {
        readonly List<Matrix4x4>[] at = new List<Matrix4x4>[5]; readonly Matrix4x4[][] slices = new Matrix4x4[5][]; readonly Mesh[] mesh = new Mesh[5]; readonly Mesh disc; readonly Material heaps, flat; readonly float level;

        public CloudSea(Vector3 middle)
        {
            level = middle.y; var r = new System.Random(12); float F(float a, float b) => a + (float)r.NextDouble() * (b - a); for (int k = 0; k < 5; k++) { at[k] = new List<Matrix4x4>(); mesh[k] = Models.MeshOf("cloud_" + k); }
            void Puff(float x, float z, float size) { int k = r.Next(5); at[k].Add(Matrix4x4.TRS(middle + new Vector3(x, -.9f * size - F(0, 1.2f), z), Quaternion.Euler(F(-5, 5), F(0, 360), F(-5, 5)), new Vector3(size * F(.9f, 1.25f), size * F(.85f, 1.35f), size * F(.9f, 1.25f)) * (k == 4 ? 3 : k == 3 ? 2 : k == 2 ? 1.4f : 1))); }
            int n = Mathf.RoundToInt(430 * Mathf.Lerp(.6f, 1, Quality.Density)); for (int i = 0; i < n; i++) { float k = (i + .5f) / n, a = i * 2.39996f, d = 16 + 420 * Mathf.Pow(k, 1.25f); Puff(Mathf.Cos(a) * d, Mathf.Sin(a) * d, Mathf.Lerp(1.5f, 9.5f, Mathf.Pow(k, 1.1f)) * F(.75f, 1.3f)); }
            for (int i = 0; i < 11; i++) { float a = i * .5712f + F(-.15f, .15f), d = F(250, 340); for (int s = 0; s < 4; s++) Puff(Mathf.Cos(a) * d + F(-26, 26), Mathf.Sin(a) * d + F(-26, 26), F(8, 17)); }      // and a few towers on the horizon
            for (int k = 0; k < 5; k++) slices[k] = at[k].ToArray();
            heaps = new Material(Shader.Find("Bumber/FinaleCloud")) { name = "Cloud sea", enableInstancing = true }; flat = new Material(heaps) { name = "Cloud floor" }; heaps.SetVector("_Sea", new Vector4(level, 5, .25f, 0)); flat.SetVector("_Sea", new Vector4(level, 5, 0, 1));
            foreach (var m in new[] { heaps, flat }) { m.SetVector("_Lit", Mood.Hex("FFE7C6").linear); m.SetVector("_Body", Mood.Hex("F6B9AE").linear); m.SetVector("_Shade", Mood.Hex("A284C6").linear); }
            const int seg = 48, rings = 14; var v = new List<Vector3>(); var c = new List<Color>(); var normal = new List<Vector3>(); var t = new List<int>();
            for (int q = 0; q <= rings; q++) for (int s = 0; s <= seg; s++) { float d = 900 * Mathf.Pow(q / (float)rings, 2.2f), a = s * 6.28318f / seg; v.Add(middle + new Vector3(Mathf.Cos(a) * d, 0, Mathf.Sin(a) * d)); normal.Add(Vector3.up); c.Add(Color.white); if (q < rings && s < seg) { int p = q * (seg + 1) + s, w = p + seg + 1; t.Add(p); t.Add(p + 1); t.Add(w); t.Add(p + 1); t.Add(w + 1); t.Add(w); } }
            disc = new Mesh { name = "cloud floor" }; disc.SetVertices(v); disc.SetNormals(normal); disc.SetColors(c); disc.SetTriangles(t, 0); disc.bounds = new Bounds(middle, Vector3.one * 2000);
        }
        public void Destroy() { Object.Destroy(disc); Object.Destroy(heaps); Object.Destroy(flat); }

        public void Draw()
        {
            var rp = new RenderParams(heaps) { worldBounds = new Bounds(Vector3.up * level, Vector3.one * 2000) };
            for (int k = 0; k < 5; k++) if (mesh[k]) Graphics.RenderMeshInstanced(rp, mesh[k], 0, slices[k], Mathf.Min(511, slices[k].Length)); rp.material = flat; Graphics.RenderMesh(rp, disc, 0, Matrix4x4.identity);
        }
    }
}
