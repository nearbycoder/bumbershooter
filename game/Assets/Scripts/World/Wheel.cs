using UnityEngine;
using UnityEngine.Rendering;

namespace Bumbershooter
{
    /// <summary>
    /// The storm you have been stirring: a wall of far umbrellas winding round and up about the Eye. A few arms when you arrive, all the way round
    /// when the million is near, and every stir of the pot shows in it at once. Out of reach, out of mind of every rule: one mesh in one draw call,
    /// moved by its shader. When only the Red One is left it lets go and climbs out of the sky.
    /// </summary>
    public sealed class Wheel
    {
        const int Most = 4600, Arms = 7, Panels = 8, Points = Panels * 5 + 3, Corners = Panels * 9 + 3;
        Mesh mesh; Material mat; int shown = -1; float share, gone = 1, turn, climb, last; bool here;
        static readonly int Ride = Shader.PropertyToID("_Ride");

        public void Reset(int place) { here = place == 3; share = 0; gone = 0; last = Clock.Now; if (here && !mesh) Build(); }

        /// <summary>How full the sky is: by the count, and by how often the pot was stirred.</summary>
        static float Full(Profile P)
        {
            if (P.finished) return .42f; float count = Mathf.InverseLerp(Mathf.Log(5e4f), Mathf.Log(9e5f), Mathf.Log(Mathf.Max(1, P.total)));
            return .05f + .95f * (count * Mathf.Sqrt(count) * .6f + .4f * P.stir / Economy.StirMax);
        }

        public void Draw(bool leaving)
        {
            if (!here) return; var P = Game.I.P; float dt = Mathf.Clamp(Clock.Now - last, 0, 1); last = Clock.Now;
            share = Mathf.Lerp(share, Full(P), 1 - Mathf.Exp(-dt * .8f)); gone = leaving ? Mathf.Min(1, gone + dt / 10) : gone >= 1 ? 0 : Mathf.Max(0, gone - dt / 6);
            turn = Mathf.Repeat(turn + dt * (.045f + .10f * share + .25f * gone), Mathf.PI * 2 * 100); climb = Mathf.Repeat(climb + dt * (.004f + .007f * share), 1); if (leaving && gone >= 1) { share = 0; return; }
            float part = share * (Quality.Level == 0 ? .4f : Quality.Level == 1 ? .75f : 1); int n = Mathf.Min(Most, Mathf.CeilToInt((part + .075f) * Most));
            if (n != shown) { shown = n; mesh.SetSubMesh(0, new SubMeshDescriptor(0, n * Corners), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers); }
            mat.SetVector(Ride, new Vector4(turn, climb, part, gone));
            Graphics.RenderMesh(new RenderParams(mat) { worldBounds = new Bounds(Vector3.up * 60, new Vector3(340, 320, 340)), layer = 0, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false }, mesh, 0, Matrix4x4.identity);
        }

        static Color32 C(int rgb, float lift = 0) => Color.Lerp(new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255), Color.white, lift);
        // the twelve kinds as they look from far away: one panel, the next panel. Nothing here may look red: there is only one red umbrella
        static readonly (int a, int b)[] cloth = { (0xf7a41c, 0xffc247), (0x35458a, 0x55659f), (0x1ba3a3, 0xfff1d8), (0xff9cc0, 0xffe3ec), (0x58b0f0, 0xe8f6ff), (0x84489c, 0xb272c4), (0xf3e4f5, 0xe2b9e8), (0x4a4f9c, 0xe9c84a), (0x6fe0dc, 0xa8f2ec), (0xf0b63c, 0x3f8fd0), (0x14938c, 0x3cb88a), (0x4a3fa0, 0x7a5fd0) };

        void Build()
        {
            mat = new Material(Shader.Find("Bumber/Wheel")); mesh = new Mesh { name = "wheel", indexFormat = IndexFormat.UInt32 }; int all = Most * Points;
            var at = new Vector3[all]; var q = new Vector4[all]; var k = new Vector2[all]; var n = new Vector3[all]; var c = new Color32[all]; var t = new int[Most * Corners]; var rng = new System.Random(77); float R() => (float)rng.NextDouble(); int v = 0, w = 0;
            for (int i = 0; i < Most; i++)
            {
                float s = R(), place = i / (float)Most, spread = (R() + R() + R() - 1.5f) * .62f; int kind = rng.Next(cloth.Length); var (ca, cb) = cloth[kind]; Color32 a = C(ca), b = C(cb), shaft = C(0x7a5236);
                // first the arms, later everything in between
                var mid = new Vector3((i % Arms + spread * Mathf.Lerp(.55f, 1.9f, place)) * Mathf.PI * 2 / Arms, R(), R() * 2 - 1); var size = new Vector2(Economy.Kinds[kind].Size * (1.15f + .5f * R()), place);
                void Put(Vector3 p, Vector3 normal, Color32 col) { at[v] = mid; q[v] = new Vector4(p.x, p.y, p.z, s); k[v] = size; n[v] = normal.normalized; c[v++] = col; }
                for (int p = 0; p < Panels; p++)
                {
                    float f = p * Mathf.PI * 2 / Panels, g = f + Mathf.PI * 2 / Panels; Vector3 u = new Vector3(Mathf.Cos(f), 0, Mathf.Sin(f)), o = new Vector3(Mathf.Cos(g), 0, Mathf.Sin(g)), up = Vector3.up; var col = p % 2 == 0 ? a : b; int at0 = v;
                    Put(up * .56f, up + (u + o) * .12f, col); Put(u * .62f + up * .38f, u * .6f + up, col); Put(o * .62f + up * .38f, o * .6f + up, col); Put(u, u + up * .35f, col); Put(o, o + up * .35f, col);
                    foreach (int e in new[] { 0, 2, 1, 1, 2, 4, 1, 4, 3 }) t[w++] = at0 + e;
                }
                Put(new Vector3(-.035f, .5f, 0), Vector3.back, shaft); Put(new Vector3(.035f, .5f, 0), Vector3.back, shaft); Put(new Vector3(.05f, -.85f, 0), Vector3.back, shaft); for (int e = 3; e > 0; e--) t[w++] = v - e;
            }
            mesh.SetVertices(at); mesh.SetUVs(0, q); mesh.SetUVs(1, k); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetIndices(t, MeshTopology.Triangles, 0, false); mesh.bounds = new Bounds(Vector3.up * 60, new Vector3(340, 320, 340)); mesh.UploadMeshData(false);
        }
    }
}
