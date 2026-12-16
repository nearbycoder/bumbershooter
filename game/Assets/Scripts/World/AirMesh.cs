using System.Collections.Generic;
using UnityEngine;

namespace Bumbershooter
{
    /// <summary>Builds meshes for the Bumber/Air shader: halos that face the camera, ribbons, sheets.</summary>
    public sealed class AirMesh
    {
        readonly List<Vector3> v = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(), corner = new List<Vector2>(); readonly List<Color> c = new List<Color>(); readonly List<int> t = new List<int>();
        public bool Empty => v.Count == 0;

        int Add(Vector3 p, Vector2 u, Color col, Vector2 off = default) { v.Add(p); uv.Add(u); c.Add(col); corner.Add(off); return v.Count - 1; }
        void Quad(int a, int b, int d, int e) { t.Add(a); t.Add(b); t.Add(d); t.Add(a); t.Add(d); t.Add(e); }

        public void Halo(Vector3 at, float size, Color col) { Quad(Add(at, new Vector2(0, 0), col, new Vector2(-size, -size)), Add(at, new Vector2(1, 0), col, new Vector2(size, -size)), Add(at, new Vector2(1, 1), col, new Vector2(size, size)), Add(at, new Vector2(0, 1), col, new Vector2(-size, size))); }

        /// <summary>A trail of smoke that always faces you: from a point, bending along lean, getting wider.</summary>
        public void Plume(Vector3 from, Vector3 lean, float narrow, float wide, Color col)
        {
            const int n = 9; int first = v.Count; var none = col; none.a = 0;
            for (int i = 0; i < n; i++)
            {
                float k = i / (n - 1f), w = Mathf.Lerp(narrow, wide, Mathf.Pow(k, .8f)); var p = from + new Vector3(lean.x * k * k, lean.y * k, lean.z * k * k); var q = col; q.a *= Mathf.Min(1, k * 9 + .2f) * (1 - k) * (1 - k * .3f);
                Add(p, new Vector2(k, 0), none, new Vector2(-w, 0)); Add(p, new Vector2(k, .5f), q); Add(p, new Vector2(k, 1), none, new Vector2(w, 0));
                if (i > 0) for (int s = 0; s < 2; s++) { int a = first + (i - 1) * 3 + s; Quad(a, a + 1, a + 4, a + 3); }
            }
        }

        /// <summary>A shaft of light from top to foot, broad side towards the middle of the place.</summary>
        public void Shaft(Vector3 top, Vector3 foot, float wideTop, float wideFoot, Color col)
        {
            var side = Vector3.Cross(foot - top, new Vector3(foot.x, 0, foot.z)).normalized;
            Strip(new[] { top - side * wideTop, Vector3.Lerp(top, foot, .5f) - side * (wideTop + wideFoot) * .5f, foot - side * wideFoot }, new[] { top + side * wideTop, Vector3.Lerp(top, foot, .5f) + side * (wideTop + wideFoot) * .5f, foot + side * wideFoot }, k => { var q = col; q.a *= k < .25f ? .0f : k > .75f ? .25f : 1; return q; });
        }

        /// <summary>A strip through pairs of points; alpha per step, soft across when edge is given as a third line of points between them.</summary>
        public void Strip(IReadOnlyList<Vector3> left, IReadOnlyList<Vector3> right, System.Func<float, Color> color, float uvLength = 1, bool softSides = true)
        {
            int n = left.Count, first = v.Count, lanes = softSides ? 3 : 2;
            for (int i = 0; i < n; i++)
            {
                float k = i / (n - 1f); var col = color(k); var none = col; none.a = 0; float u = k * uvLength;
                Add(left[i], new Vector2(u, 0), softSides ? none : col); if (softSides) Add((left[i] + right[i]) * .5f, new Vector2(u, .5f), col); Add(right[i], new Vector2(u, 1), softSides ? none : col);
                if (i > 0) for (int s = 0; s < lanes - 1; s++) { int a = first + (i - 1) * lanes + s; Quad(a, a + 1, a + lanes + 1, a + lanes); }
            }
        }

        /// <summary>A band of mist round the player: fades at the top, thickest just over the water.</summary>
        public void Ring(float radius, float height, int seg, Color col)
        {
            int first = v.Count; var none = col; none.a = 0; float[] h = { -.02f, .16f, .45f, 1 }, a = { .75f, 1, .5f, 0 };
            for (int i = 0; i <= seg; i++) for (int r = 0; r < 4; r++) { float an = i * Mathf.PI * 2 / seg; var q = col; q.a *= a[r]; Add(new Vector3(Mathf.Sin(an) * radius, h[r] * height, Mathf.Cos(an) * radius), new Vector2(i / (float)seg, h[r]), q); }
            for (int i = 0; i < seg; i++) for (int r = 0; r < 3; r++) { int k = first + i * 4 + r; Quad(k, k + 1, k + 5, k + 4); }
        }

        public Mesh Done(string name)
        {
            var m = new Mesh { name = name }; m.SetVertices(v); m.SetUVs(0, uv); m.SetUVs(1, corner); m.SetColors(c); m.SetTriangles(t, 0); var b = m.bounds; b.Expand(12); m.bounds = b; return m;
        }

        public static Material Material(Color tint, Vector4 paint, float additive, float broken, bool round, bool fogged = true, int queue = 3000)
        {
            var m = new Material(Shader.Find("Bumber/Air")) { renderQueue = queue }; m.SetVector("_Tint", (Vector4)tint.linear); m.SetVector("_Paint", paint); m.SetVector("_Blend", new Vector4(additive, broken, round ? 1 : 0, fogged ? 1 : 0)); return m;
        }
    }
}
