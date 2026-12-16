using UnityEngine;
using UnityEngine.Rendering;

namespace Bumbershooter
{
    /// <summary>
    /// What a frog too quick to see leaves behind: two curtains of spray, a widening line of foam and one brush stroke in her colour.
    /// A leg is written once, when she jumps off; Bumber/Wake works out from its clock how far she has got and how old each inch is.
    /// </summary>
    public sealed class Wakes
    {
        const int Max = 448;
        struct Leg { public Vector3 A, B; public Vector4 Look, Tint; public float Born, Dur, Life; }
        readonly Leg[] legs = new Leg[Max]; int next;

        static readonly int A = Shader.PropertyToID("_A"), B = Shader.PropertyToID("_B"), Look = Shader.PropertyToID("_Look"), Tint = Shader.PropertyToID("_Tint");
        readonly Matrix4x4[] unit = new Matrix4x4[Max]; readonly Vector4[] a = new Vector4[Max], b = new Vector4[Max], look = new Vector4[Max], tint = new Vector4[Max];
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock(); readonly RenderParams rp; readonly Mesh strip = Strip();

        public Wakes()
        {
            for (int i = 0; i < Max; i++) unit[i] = Matrix4x4.identity;
            rp = new RenderParams(new Material(Shader.Find("Bumber/Wake")) { name = "Wake", enableInstancing = true }) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 600), matProps = block, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, layer = Water.Layer };
        }
        public void Clear() => System.Array.Clear(legs, 0, Max);

        /// <summary>One jump from a to b: height of its arc, when it began (Clock.Now), how long it takes. Spray 0..1.5 is how hard the water is hit, bow how far the stroke bends sideways.</summary>
        public void Add(Vector3 from, Vector3 to, float height, float born, float dur, float life, float spray, float width, float bow, Color skin)
        {
            var c = skin.linear; legs[next] = new Leg { A = from, B = to, Look = new Vector4(spray, height, width, bow), Tint = new Vector4(c.r, c.g, c.b, Random.value), Born = born, Dur = Mathf.Max(dur, 1e-4f), Life = life }; next = (next + 1) % Max;
        }

        public void Draw()
        {
            int n = 0; float now = Clock.Now;
            for (int i = 0; i < Max; i++)
            {
                ref var l = ref legs[(next + i) % Max]; float age = now - l.Born; if (l.Life <= 0 || age < 0) continue; if (age > l.Dur + l.Life) { l.Life = 0; continue; }
                a[n] = new Vector4(l.A.x, l.A.y, l.A.z, age / l.Life); b[n] = new Vector4(l.B.x, l.B.y, l.B.z, l.Dur / l.Life); look[n] = l.Look; tint[n++] = l.Tint;
            }
            if (n == 0) return;
            block.SetVectorArray(A, a); block.SetVectorArray(B, b); block.SetVectorArray(Look, look); block.SetVectorArray(Tint, tint); Graphics.RenderMeshInstanced(rp, strip, 0, unit, n);
        }

        /// <summary>x along the leg, y across (or which side), z up the curtain; uv.x says which part: 0 foam, 1 spray, 2 stroke.</summary>
        static Mesh Strip()
        {
            float[] along = { 0, .02f, .05f, .09f, .14f, .2f, .27f, .34f, .41f, .48f, .55f, .62f, .69f, .76f, .83f, .89f, .95f, 1 }; int n = along.Length;
            var rows = new[] { (new Vector3(0, -1, 0), 0), (new Vector3(0, 0, 0), 0), (new Vector3(0, 1, 0), 0), (new Vector3(0, -1, 0), 1), (new Vector3(0, -1, .5f), 1), (new Vector3(0, -1, 1), 1), (new Vector3(0, 1, 0), 1), (new Vector3(0, 1, .5f), 1), (new Vector3(0, 1, 1), 1), (new Vector3(0, -1, 0), 2), (new Vector3(0, 1, 0), 2) };
            var v = new Vector3[rows.Length * n]; var uv = new Vector2[v.Length]; var t = new System.Collections.Generic.List<int>();
            for (int r = 0; r < rows.Length; r++)
                for (int i = 0; i < n; i++)
                {
                    int k = r * n + i; v[k] = rows[r].Item1 + Vector3.right * along[i]; uv[k] = new Vector2(rows[r].Item2, 0);
                    bool joined = r + 1 < rows.Length && rows[r + 1].Item2 == rows[r].Item2 && (rows[r].Item2 != 1 || rows[r + 1].Item1.y == rows[r].Item1.y);
                    if (joined && i + 1 < n) t.AddRange(new[] { k, k + n, k + 1, k + 1, k + n, k + n + 1 });
                }
            return new Mesh { name = "wake", vertices = v, uv = uv, triangles = t.ToArray(), bounds = new Bounds(Vector3.zero, Vector3.one * 600) };
        }
    }
}
