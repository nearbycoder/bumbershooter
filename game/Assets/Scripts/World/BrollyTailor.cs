using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// The pattern book: how each umbrella is cut. The dome is an arc from slope A0 at the crown to A1 at the rim, which is also how its ribs
    /// bend in the shader; everything else here is tailoring on top of it.
    /// </summary>
    public sealed class BrollyCut
    {
        public int Ribs = 8;
        public float A0 = 8, A1 = 46, Top = .3f;             // degrees down from flat, height of the crown
        public float Taut, Puff = .04f;                      // straight cloth between ribs, pillow between ribs
        public Func<float, int, float> Rim = (u, p) => 1;    // where the cloth ends along s
        public Func<float, float, int, Vector2> Shape;       // extra (outward, up) on top of the arc, gone when folded
        public int Across = 6;                               // quads per panel, close up
        public float Shaft = .017f, Thin = 1, Gloss = .3f, Pulse;
        public bool Sheer, Throws;                           // really transparent; throws coloured light
        public int Wood = 0x8a5a34, Metal = 0xd9b45a, Bone = 0x5b4a44;   // handle, fittings, ribs
        public Action<BrollyTailor> Trim;                    // handle and extras

        public float Half => Mathf.PI / Ribs;
        public float Length { get { float a = A0 * Mathf.Deg2Rad, b = A1 * Mathf.Deg2Rad, k = b - a, peak = Mathf.Min(b, Mathf.PI / 2); return (1 - .02f) * k / (Mathf.Sin(peak) - Mathf.Sin(a)); } }
        public Vector2 Arc(float s) { float a = A0 * Mathf.Deg2Rad, k = (A1 - A0) * Mathf.Deg2Rad, b = a + k * s; return new Vector2(.02f, Top) + Length / k * new Vector2(Mathf.Sin(b) - Mathf.Sin(a), Mathf.Cos(b) - Mathf.Cos(a)); }
        public const float Joint = .46f;                     // where the stretchers meet the ribs
        public float Stretcher { get { var j = Arc(Joint); return new Vector2(j.x - .03f, j.y - RunnerOpen).magnitude; } }
        public float RunnerOpen => Arc(Joint).y - .30f;

        static float Lobe(float u) => Mathf.Sqrt(Mathf.Max(0, 1 - u * u));
        static float Rand(int i) => Mathf.Repeat(Mathf.Sin(i * 127.1f + 3.7f) * 43758.55f, 1);

        public static readonly BrollyCut[] All =
        {
            // Common Marigold: eight round petals
            new BrollyCut { A0 = 10, A1 = 44, Puff = .075f, Across = 8, Rim = (u, p) => .93f + .20f * Lobe(u), Wood = 0x7a4a26, Trim = t => t.Crooked() },
            // Pinstripe Gent: taut as a drum, brass spike, cane
            new BrollyCut { A0 = 6, A1 = 52, Taut = 1, Puff = -.015f, Across = 4, Rim = (u, p) => 1 - .035f * (1 - u * u), Shaft = .015f, Gloss = .6f, Wood = 0xc98d45, Bone = 0x2b2f45, Trim = t => t.Cane() },
            // Seaside Stripe: nearly flat, with a valance and a fringe
            new BrollyCut { A0 = 14, A1 = 25, Top = .3f, Taut = .6f, Puff = .012f, Across = 4, Shaft = .026f, Wood = 0xf3e6cc, Bone = 0xe8dcc4, Metal = 0xf0b23c, Trim = t => t.Beach() },
            // Cocktail Sprig: a paper cone on a toothpick
            new BrollyCut { Ribs = 12, A0 = 22, A1 = 23.5f, Top = .34f, Puff = -.022f, Across = 4, Rim = (u, p) => 1 - .02f * (1 - u * u), Shaft = .021f, Gloss = 0, Wood = 0xe9c48c, Bone = 0xd9a76a, Metal = 0x28a09a, Trim = t => t.Toothpick() },
            // Polka Dotty: the classic
            new BrollyCut { A0 = 4, A1 = 58, Puff = .03f, Rim = (u, p) => 1 - .055f * (1 - u * u), Wood = 0xfff3df, Metal = 0xffd25a, Bone = 0x35507c, Trim = t => t.Ring() },
            // Toadstool: a deep cap, gills, a fat stalk
            new BrollyCut { A0 = 0, A1 = 84, Top = .36f, Puff = .02f, Rim = (u, p) => 1 + .03f * (1 - u * u), Shaft = .045f, Gloss = .7f, Wood = 0xf2dfc2, Metal = 0x8e3a78, Bone = 0xb98a92, Trim = t => t.Stalk() },
            // Frilly Parasol: two tiers of lace and a ribbon
            new BrollyCut { A0 = 12, A1 = 40, Puff = .03f, Rim = (u, p) => .97f + .03f * (1 - u * u), Shaft = .014f, Wood = 0xfbf1df, Metal = 0xe9c777, Bone = 0xcdb6dc, Trim = t => t.Lace() },
            // Stormcap: lumpy as a thunderhead, torn at the edge
            new BrollyCut { A0 = 0, A1 = 64, Top = .33f, Puff = .05f, Across = 8, Thin = .8f, Rim = (u, p) => 1 + .05f * (1 - u * u) + .07f * (Rand(p) - .4f) * (1 - u * u),
                Shape = (u, s, p) => new Vector2(.4f, 1) * (.045f * Mathf.Sin(s * 9 + p * 2.1f) * Mathf.Sin(u * 4.2f + p) * s), Wood = 0xffcf3f, Metal = 0xffd95a, Bone = 0x23264d, Trim = t => t.Bolt() },
            // Jellybell: a bell with a flared lip, arms and tentacles
            new BrollyCut { A0 = 0, A1 = 82, Top = .36f, Puff = .035f, Across = 6, Sheer = true, Pulse = .12f, Gloss = 1, Rim = (u, p) => 1.02f + .05f * (1 - u * u),
                Shape = (u, s, p) => { float lip = Mathf.Max(0, s - .72f) / .3f; return new Vector2(.15f, .05f) * lip * lip; }, Shaft = .016f, Wood = 0xbdf5ee, Metal = 0xe6c8ff, Bone = 0xaef0ec, Trim = t => t.Jelly() },
            // Stained Glass: flat panes between leads
            new BrollyCut { A0 = 16, A1 = 40, Taut = 1, Puff = 0, Across = 4, Rim = (u, p) => 1 + .05f * (1 - Mathf.Abs(u)), Gloss = 1, Throws = true, Wood = 0x2c2c38, Metal = 0xb88a3a, Bone = 0x2c2c38, Trim = t => t.Iron() },
            // Peacock: feathers past the rim, a bird for a handle
            new BrollyCut { A0 = 10, A1 = 38, Puff = .02f, Across = 8, Rim = (u, p) => 1.05f + .13f * Lobe(Mathf.Repeat(u + 1, 1) * 2 - 1), Gloss = .5f, Wood = 0x1f4fb0, Metal = 0xc98d3c, Bone = 0x2a6b62, Trim = t => t.Bird() },
            // Night Sky: deep points, a star on each, the moon in your hand
            new BrollyCut { A0 = 4, A1 = 54, Puff = .035f, Rim = (u, p) => 1.02f - .15f * (1 - u * u), Wood = 0xf4cf74, Metal = 0xf4cf74, Bone = 0x3a3470, Trim = t => t.Moon() },
            // the Red One: one rib never was the same after Skegness
            new BrollyCut { A0 = 7, A1 = 50, Puff = .03f, Across = 8, Rim = (u, p) => 1 - .05f * (1 - u * u), Wood = 0xb5763a, Bone = 0x4a3d3c, Shape = Bent, Trim = t => t.Grandad() },
            // your own: a clear bell you can see the weather through
            new BrollyCut { A0 = 0, A1 = 74, Top = .36f, Puff = .02f, Sheer = true, Gloss = 1, Rim = (u, p) => 1 + .035f * (1 - u * u), Wood = 0xe9a41f, Metal = 0xf7d98a, Bone = 0xf6ead0, Trim = t => t.Crook(0xe9a41f, 0x9a6a3a) },
        };

        /// <summary>The bent rib sits between panels 1 and 2: its outer half kicks up.</summary>
        static Vector2 Bent(float u, float s, int p)
        {
            float from = p == 1 ? 1 - u : p == 2 ? 1 + u : 9; if (from > 2) return default;
            float near = 1 - from / 2; near = near * near * (3 - 2 * near); float k = Mathf.Max(0, s - .52f) / .48f;
            return new Vector2(-.10f * k * k, .30f * k * Mathf.Sqrt(k)) * near;
        }
    }

    /// <summary>Sews one umbrella mesh from its cut. Detail 3 is for your hand, 2 for a stone's throw, 1 across the garden, 0 on the horizon.</summary>
    public sealed class BrollyTailor
    {
        // parts and vertex layout are explained in Brolly.hlsl
        const int Cloth = 0, RibPart = 1, StretcherPart = 2, Solid = 3, RunnerPart = 4, Ribbon = 5, Strap = 6, Light = 7;
        readonly BrollyCut cut; readonly int detail; bool Fine => detail >= 2;
        readonly List<Vector3> pos = new List<Vector3>(), nor = new List<Vector3>(); readonly List<Vector4> tan = new List<Vector4>(), a = new List<Vector4>(), b = new List<Vector4>();
        readonly List<Color32> col = new List<Color32>(); readonly List<int> tri = new List<int>(), light = new List<int>();

        BrollyTailor(BrollyCut c, int d) { cut = c; detail = d; }

        public static Mesh Sew(BrollyCut cut, int detail, string name)
        {
            var t = new BrollyTailor(cut, detail); t.Frame(); cut.Trim(t);
            t.Sheet(0, 0, cut.Rim, null, Pick(detail, 7, 4, 3)); if (cut.Throws) t.Shafts();
            var m = new Mesh { name = name };
            m.SetVertices(t.pos); m.SetNormals(t.nor); m.SetTangents(t.tan); m.SetColors(t.col); m.SetUVs(0, t.a); m.SetUVs(1, t.b); m.subMeshCount = cut.Throws ? 2 : 1; m.SetTriangles(t.tri, 0, false); if (cut.Throws) m.SetTriangles(t.light, 1, false);
            m.bounds = new Bounds(new Vector3(0, -.3f, 0), Vector3.one * 3.2f); m.UploadMeshData(true); return m;
        }
        static int Pick(int detail, int fine, int mid, int far) => detail == 3 ? fine * 5 / 3 : detail == 2 ? fine : detail == 1 ? mid : far;
        static Color32 Hex(int rgb, float gloss = 0) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, (byte)(gloss * 255));

        int Add(Vector3 p, Vector3 n, Vector4 t, Color32 c, Vector4 uv, Vector4 more) { pos.Add(p); nor.Add(n); tan.Add(t); col.Add(c); a.Add(uv); b.Add(more); return pos.Count - 1; }
        void Quad(int p, int q, int r, int s) { tri.Add(p); tri.Add(q); tri.Add(r); tri.Add(r); tri.Add(q); tri.Add(s); }

        // ---------------------------------------------------------------- cloth

        Vector3 Open(float u, float s, int panel, Func<float, float, int, Vector2> extra)
        {
            float half = cut.Half, slope = (cut.A0 + (cut.A1 - cut.A0) * s) * Mathf.Deg2Rad; var p = cut.Arc(s);
            p.x *= Mathf.Lerp(1, Mathf.Cos(half) / Mathf.Cos(u * half), cut.Taut);
            p += new Vector2(Mathf.Sin(slope), Mathf.Cos(slope)) * (cut.Puff * (1 - u * u) * Mathf.Min(1, s * 1.6f));
            if (cut.Shape != null) p += cut.Shape(u, s, panel);
            if (extra != null) p += extra(u, s, panel);
            float angle = (2 * panel + u) * half; return new Vector3(Mathf.Sin(angle) * p.x, p.y, Mathf.Cos(angle) * p.x);
        }

        /// <summary>A layer of cloth from s0 to the rim, over every panel.</summary>
        void Sheet(int layer, float s0, Func<float, int, float> rim, Func<float, float, int, Vector2> extra, int down, int across = 0)
        {
            if (across == 0) across = Pick(detail, cut.Across, cut.Ribs > 8 ? 2 : 4, 2) & ~1; const float e = .004f;
            for (int p = 0; p < cut.Ribs; p++)
            {
                int first = pos.Count; float mid = 2 * p * cut.Half;
                for (int j = 0; j <= down; j++) for (int i = 0; i <= across; i++)
                {
                    float u = 2f * i / across - 1, v = (float)j / down, s = Mathf.Lerp(s0, rim(u, p), v);
                    var at = Open(u, s, p, extra); float ue = u > .5f ? -e : e;
                    var du = (Open(u + ue, s, p, extra) - at) / ue; var ds = (Open(u, s + e, p, extra) - at) / e; var n = Vector3.Cross(ds, du).normalized;
                    Add(at, n, new Vector4(du.x, du.y, du.z, 1), new Color32(255, 255, 255, 255), new Vector4(u, s, mid, Cloth), new Vector4(v, layer, new Vector2(at.x, at.z).magnitude, 0));
                }
                for (int j = 0; j < down; j++) for (int i = 0; i < across; i++) { int q = first + j * (across + 1) + i; Quad(q, q + across + 1, q + 1, q + across + 2); }
            }
        }

        /// <summary>Coloured daylight falling out of the panes: a curtain per panel, let down from the hem by the shader.</summary>
        void Shafts()
        {
            int across = Pick(detail, 4, 2, 2) & ~1; const int down = 3;
            for (int p = 0; p < cut.Ribs; p++)
            {
                int first = pos.Count;
                for (int j = 0; j <= down; j++) for (int i = 0; i <= across; i++)
                {
                    float u = 2f * i / across - 1, s = cut.Rim(u, p); var at = Open(u, s, p, null);
                    Add(at, new Vector3(at.x, 0, at.z).normalized, default, new Color32(255, 255, 255, 255), new Vector4(u, s, 2 * p * cut.Half, Light), new Vector4((float)j / down, 0, new Vector2(at.x, at.z).magnitude, 0));
                }
                for (int j = 0; j < down; j++) for (int i = 0; i < across; i++) { int q = first + j * (across + 1) + i; foreach (int k in new[] { q, q + across + 1, q + 1, q + 1, q + across + 1, q + across + 2 }) light.Add(k); }
            }
        }

        // ---------------------------------------------------------------- frame

        void Frame()
        {
            var bone = Hex(cut.Bone, .35f); var metal = Hex(cut.Metal, .9f);
            Tube(Solid, Pick(detail, 8, 4, 3), metal, (0, BrollyLook.TipY, .003f), (0, Mathf.Lerp(BrollyLook.TipY, cut.Top, .7f), .013f), (0, cut.Top + .004f, .019f), (0, cut.Top - .03f, cut.Shaft));
            Tube(Solid, Pick(detail, 8, 4, 3), Hex(cut.Metal, .5f), (0, cut.Top, cut.Shaft), (0, -.78f, cut.Shaft));
            if (detail == 0) return;
            if (Fine)
            {
                Tube(Solid, 10, metal, (0, cut.Top + .028f, .02f), (0, cut.Top + .014f, .045f), (0, cut.Top + .002f, .05f));
                Tube(RunnerPart, 10, metal, (0, cut.RunnerOpen + .03f, cut.Shaft + .004f), (0, cut.RunnerOpen + .03f, .036f), (0, cut.RunnerOpen - .02f, .036f), (0, cut.RunnerOpen - .03f, .026f), (0, cut.RunnerOpen - .10f, .024f), (0, cut.RunnerOpen - .10f, cut.Shaft + .002f));
                Tube(Strap, 12, Hex(cut.Metal, .4f), (0, cut.Top - .92f * .60f, .082f), (0, cut.Top - .92f * .655f, .084f));
            }
            for (int i = 0; i < cut.Ribs; i++)
            {
                float half = cut.Half, angle = (2 * i + 1) * half; int segs = Fine ? 6 : 3; float thick = Fine ? .0085f : .011f;
                // each rib is a little gutter: two faces that meet below the cloth
                var sides = Fine ? new[] { new Vector2(-1, .35f), new Vector2(0, 1.3f), new Vector2(1, .35f) } : new[] { new Vector2(-1, .6f), new Vector2(1, .6f) };
                int first = pos.Count; float end = cut.Rim(1, i) + (Fine ? .015f : 0);
                for (int j = 0; j <= segs; j++) foreach (var k in sides) { float s = Mathf.Lerp(.03f, end, (float)j / segs); Add(Open(1, s, i, null), k, default, bone, new Vector4(1, s, 2 * i * half, RibPart), new Vector4(0, 0, thick * (1.15f - .45f * j / segs), 0)); }
                for (int j = 0; j < segs; j++) for (int k = 0; k < sides.Length - 1; k++) { int q = first + j * sides.Length + k; Quad(q, q + sides.Length, q + 1, q + sides.Length + 1); }
                first = pos.Count;
                for (int j = 0; j <= 1; j++) foreach (var k in sides) Add(Vector3.zero, k, default, bone, new Vector4(1, j, angle, StretcherPart), new Vector4(0, 0, thick * .8f, 0));
                for (int k = 0; k < sides.Length - 1; k++) Quad(first + k, first + sides.Length + k, first + k + 1, first + sides.Length + k + 1);
            }
        }

        /// <summary>Round things along the shaft: (x, y, radius) from top to bottom, all in one colour.</summary>
        void Tube(int part, int sides, Color32 c, params (float x, float y, float r)[] path) { var p = new Vector3[path.Length]; var r = new float[path.Length]; for (int i = 0; i < p.Length; i++) { p[i] = new Vector3(path[i].x, path[i].y, 0); r[i] = path[i].r; } Tube(part, sides, p, r, c, c); }

        void Tube(int part, int sides, Vector3[] path, float[] radius, Color32 from, Color32 to)
        {
            int first = pos.Count; var side = Vector3.forward;
            for (int i = 0; i < path.Length; i++)
            {
                var dir = (path[Mathf.Min(i + 1, path.Length - 1)] - path[Mathf.Max(i - 1, 0)]).normalized; if (dir == Vector3.zero) dir = Vector3.down;
                side = Vector3.ProjectOnPlane(side, dir).normalized; var other = Vector3.Cross(dir, side);
                float slope = i + 1 < path.Length ? radius[i] - radius[i + 1] : radius[i - 1] - radius[i], run = i + 1 < path.Length ? (path[i + 1] - path[i]).magnitude : (path[i] - path[i - 1]).magnitude;
                var lean = dir * Mathf.Clamp(slope / Mathf.Max(run, .001f), -4, 4);
                for (int k = 0; k <= sides; k++) { float g = k * 2 * Mathf.PI / sides; var n = side * Mathf.Cos(g) + other * Mathf.Sin(g); Add(path[i] + n * radius[i], (n + lean).normalized, default, Color32.Lerp(from, to, i / (path.Length - 1f)), new Vector4(0, 0, 0, part), new Vector4(0, 0, Mathf.Max(radius[i], .002f), 0)); }
            }
            for (int i = 0; i < path.Length - 1; i++) for (int k = 0; k < sides; k++) { int q = first + i * (sides + 1) + k; Quad(q, q + 1, q + sides + 1, q + sides + 2); }
        }

        /// <summary>A bent stick with a rounded end: f gives the middle and the radius from 0 to 1.</summary>
        void Stick(int segs, Color32 from, Color32 to, Func<float, Vector4> f)
        {
            segs = Pick(detail, segs, Mathf.Max(3, segs / 2), Mathf.Max(3, segs / 3)); int cap = detail > 0 ? 2 : 0; var p = new Vector3[segs + 1 + cap]; var r = new float[p.Length];
            for (int i = 0; i <= segs; i++) { var v = f((float)i / segs); p[i] = v; r[i] = v.w; }
            if (cap > 0) { var dir = (p[segs] - p[segs - 1]).normalized; for (int i = 1; i <= 2; i++) { p[segs + i] = p[segs] + dir * (r[segs] * (i == 1 ? .55f : .8f)); r[segs + i] = r[segs] * (i == 1 ? .72f : .05f); } }
            Tube(Solid, Pick(detail, 8, 5, 3), p, r, from, to);
        }
        void Ball(Vector3 at, float r, Color32 c, float tall = 1)
        {
            int rings = Pick(detail, 6, 4, 3); var p = new Vector3[rings + 1]; var q = new float[rings + 1];
            for (int i = 0; i <= rings; i++) { float g = Mathf.PI * i / rings; p[i] = at + Vector3.up * (Mathf.Cos(g) * r * tall); q[i] = Mathf.Max(.001f, Mathf.Sin(g) * r); }
            Tube(Solid, Pick(detail, 8, 5, 4), p, q, c, c);
        }
        /// <summary>A flat cut-out with some thickness, in the plane of the handle.</summary>
        void Plate(Vector2[] outline, float thick, Color32 c)
        {   // outline: pairs of left and right points going down
            for (int face = -1; face <= 1; face += 2)
            {
                int first = pos.Count; foreach (var p in outline) Add(new Vector3(p.x, p.y, face * thick), new Vector3(0, 0, face), default, c, new Vector4(0, 0, 0, Solid), new Vector4(0, 0, .02f, 0));
                for (int i = 0; i + 3 < outline.Length; i += 2) Quad(first + i, first + i + 2, first + i + 1, first + i + 3);
            }
            for (int s = 0; s < 2; s++) for (int i = s; i + 2 < outline.Length; i += 2)
            {
                Vector3 p = outline[i], q = outline[i + 2]; var n = Vector3.Cross(q - p, Vector3.forward).normalized * (s == 0 ? -1 : 1); int first = pos.Count; var dim = Color32.Lerp(c, new Color32(60, 40, 30, c.a), .25f);
                foreach (var e in new[] { p, q }) for (int f = -1; f <= 1; f += 2) Add(e + Vector3.forward * (f * thick), n, default, dim, new Vector4(0, 0, 0, Solid), new Vector4(0, 0, .02f, 0));
                Quad(first, first + 2, first + 1, first + 3);
            }
        }
        /// <summary>A strip of cloth that hangs from the canopy and floats on the wind.</summary>
        void Streamer(float angle, float rootS, float width, float length, int segs)
        {
            var root = cut.Arc(rootS); int first = pos.Count; segs = Pick(detail, segs, segs / 2, 2);
            for (int j = 0; j <= segs; j++) for (int k = -1; k <= 1; k += 2) Add(new Vector3(width, length, 0), Vector3.up, default, new Color32(255, 255, 255, 255), new Vector4(k, (float)j / segs, angle, Ribbon), new Vector4(rootS, 3, root.x, root.y));
            for (int j = 0; j < segs; j++) Quad(first + j * 2, first + j * 2 + 2, first + j * 2 + 1, first + j * 2 + 3);
        }

        // ---------------------------------------------------------------- handles and trimmings, in the order of the kinds

        /// <summary>The hook everyone draws when they draw an umbrella.</summary>
        public void Crook(int wood, int dark, float r = .036f, float bend = .13f, float wobble = 0)
        {
            Stick(16, Hex(wood, .35f), Hex(dark, .35f), t =>
            {
                float w = wobble * Mathf.Sin(t * 21) * .02f; if (t < .4f) return new Vector4(w, Mathf.Lerp(-.60f, -.84f, t / .4f), w, Mathf.Lerp(.022f, r, Mathf.Min(1, t * 8)));
                float g = (t - .4f) / .6f * Mathf.PI * 1.12f; return new Vector4(bend - Mathf.Cos(g) * bend + w, -.84f - Mathf.Sin(g) * bend, -w, r * (1 + wobble * .25f * Mathf.Sin(t * 33)));
            });
            if (Fine) Tube(Solid, 10, Hex(cut.Metal, .9f), (0, -.585f, .022f), (0, -.59f, .042f), (0, -.635f, .042f), (0, -.64f, .03f));
        }
        public void Crooked() { Crook(cut.Wood, 0x5a3218, .038f, .125f, 1); if (Fine) { Ball(new Vector3(.045f, -.72f, .012f), .026f, Hex(0x6b3f20)); Ball(new Vector3(.24f, -.93f, .02f), .024f, Hex(0x4d2a14)); } }
        public void Cane()
        {
            Crook(cut.Wood, 0xa5692c, .032f, .15f);
            if (Fine) foreach (float y in new[] { -.70f, -.79f }) Tube(Solid, 8, Hex(0x8c5622, .3f), (0, y + .012f, .031f), (0, y, .039f), (0, y - .012f, .031f));
        }
        public void Beach()
        {
            float drop = .15f; Sheet(1, 1, (u, p) => 1.0f + drop * (.72f + .28f * (1 - Mathf.Abs(Mathf.Repeat(u + 1, 1) * 2 - 1))), Hang, detail == 0 ? 1 : 2, detail >= 2 ? 8 : detail == 1 ? 4 : 2);
            if (detail > 0) Sheet(2, 1 + drop * .72f, (u, p) => 1 + drop * 1.5f, Hang, 1, 2);
            Tube(Solid, Pick(detail, 8, 5, 3), Hex(cut.Wood, .3f), (0, -.5f, .026f), (0, -.5f, .034f), (0, -.93f, .034f)); Ball(new Vector3(0, -.94f, 0), .062f, Hex(0x0e8e92, .6f));
            if (Fine) for (int i = 0; i < 3; i++) Tube(Solid, 8, Hex(i == 1 ? 0xfaeed2 : 0x0e8e92), (0, -.62f - i * .045f, .035f), (0, -.64f - i * .045f, .043f), (0, -.66f - i * .045f, .035f));
        }
        /// <summary>Past the rim this cloth hangs straight down instead of carrying on outwards.</summary>
        Vector2 Hang(float u, float s, int p) { var rim = cut.Arc(1); var at = cut.Arc(s); return new Vector2(rim.x + .006f - at.x, rim.y - (s - 1) * 1.1f - at.y); }
        public void Toothpick()
        {
            Tube(Solid, Pick(detail, 6, 4, 3), Hex(cut.Wood), (0, -.7f, cut.Shaft), (0, -.97f, cut.Shaft), (0, -1, .004f));
            Ball(new Vector3(0, -.80f, 0), .105f, Hex(0x7c1250, 1), .94f); if (detail > 0) Stick(5, Hex(0x5e8c3a), Hex(0x3f6b2c), t => new Vector4(.02f + .10f * t, -.71f + .10f * t - .02f * t * t, .02f * t, .009f));
            if (Fine) Tube(Solid, 10, Hex(0xfdf3e2), (0, cut.Top + .05f, .03f), (0, cut.Top + .05f, .05f), (0, cut.Top - .0f, .055f));
        }
        public void Ring()
        {
            float r = .105f; Stick(18, Hex(cut.Wood, .7f), Hex(cut.Wood, .7f), t => { float g = t * 2 * Mathf.PI; return new Vector4(Mathf.Sin(g) * r, -.865f + Mathf.Cos(g) * r, 0, .027f); });
            Tube(Solid, Pick(detail, 8, 5, 3), Hex(0x2f7fd0, .6f), (0, -.60f, .02f), (0, -.61f, .036f), (0, -.75f, .030f), (0, -.765f, .02f)); Ball(new Vector3(0, BrollyLook.TipY - .03f, 0), .034f, Hex(0xfffaf0, .7f));
        }
        public void Stalk()
        {
            if (detail > 0) Sheet(1, .30f, (u, p) => .985f, (u, s, p) => { var at = cut.Arc(s); float k = (s - .30f) / .685f; var rim = cut.Arc(.985f); return new Vector2(Mathf.Lerp(.07f, rim.x - .01f, k) - at.x, rim.y + .02f + .14f * Mathf.Sin(k * Mathf.PI) * (1 - k * .4f) + (1 - k) * .10f - at.y); }, 3, 2);
            Stick(10, Hex(cut.Wood), Hex(0xd9b892), t => new Vector4(.018f * Mathf.Sin(t * 5), Mathf.Lerp(-.18f, -.985f, t), 0, t > .99f ? .03f : Mathf.Lerp(.046f, .072f, t) + .038f * Mathf.Exp(-Mathf.Pow((t - .88f) / .12f, 2))));
            if (Fine) Tube(Solid, 14, Hex(0xfbeedd), (0, -.50f, .052f), (0, -.515f, .085f), (0, -.575f, .118f), (0, -.565f, .06f));
        }
        public void Lace()
        {
            Func<float, float, int, Vector2> lower = (u, s, p) => { float k = Mathf.Max(0, s - .965f) / .17f; return new Vector2(-.02f, -.05f) * k + new Vector2(.5f, .6f) * (.035f * k * Mathf.Sin(u * 9.42f)); };
            Func<float, float, int, Vector2> upper = (u, s, p) => { float k = Mathf.Max(0, s - .56f) / .16f; return new Vector2(.02f, .02f + .035f * k) + new Vector2(.3f, 1) * (.028f * k * Mathf.Sin(u * 9.42f + 1.5f)); };
            Sheet(1, .56f, (u, p) => .73f, upper, detail == 0 ? 1 : 2, Pick(detail, 8, 4, 2)); Sheet(2, .965f, (u, p) => 1.145f, lower, detail == 0 ? 1 : 2, Pick(detail, 8, 4, 2));
            Stick(14, Hex(cut.Wood, .5f), Hex(0xe8d4b8, .5f), t => { float y = Mathf.Lerp(-.60f, -.95f, t), n = Mathf.Sin(t * Mathf.PI * 3); return new Vector4(0, y, 0, .021f + .012f * n * n); }); Ball(new Vector3(0, -.965f, 0), .038f, Hex(0xb996e0, .8f));
            if (detail == 0) return;
            var silk = Hex(0xb58ae2, .2f); foreach (int side in new[] { -1, 1 })
            {
                Stick(8, silk, silk, t => { float g = t * 2 * Mathf.PI; return new Vector4(side * (.085f - .085f * Mathf.Cos(g)), -.66f + .052f * Mathf.Sin(g), .03f, .014f + .012f * Mathf.Sin(t * Mathf.PI)); });
                Stick(6, silk, Hex(0xd9c0f2), t => new Vector4(side * (.02f + .09f * t + .012f * Mathf.Sin(t * 9)), -.67f - .22f * t, .03f + .01f * Mathf.Sin(t * 7), .014f + .006f * t));
            }
            Ball(new Vector3(0, -.66f, .035f), .028f, silk);
        }
        public void Bolt()
        {
            var mid = new[] { (0f, -.54f, .022f), (.02f, -.60f, .05f), (-.07f, -.74f, .052f), (.015f, -.735f, .066f), (-.055f, -.875f, .045f), (.03f, -.86f, .040f), (-.04f, -1f, .003f) };
            var o = new Vector2[mid.Length * 2]; for (int i = 0; i < mid.Length; i++) { o[i * 2] = new Vector2(mid[i].Item1 - mid[i].Item3, mid[i].Item2); o[i * 2 + 1] = new Vector2(mid[i].Item1 + mid[i].Item3, mid[i].Item2 + (i % 2 == 1 ? .03f : 0)); }
            Plate(o, .022f, Hex(cut.Wood, .6f));
        }
        public void Jelly()
        {
            for (int i = 0; i < (detail == 0 ? 4 : 8); i++) Streamer((i * (detail == 0 ? 2 : 1) + .5f) * Mathf.PI / 4, 1, detail == 0 ? .05f : .034f, .95f + .35f * ((i * 5) % 3), 10);
            for (int i = 0; i < (detail == 0 ? 0 : 4); i++) Streamer(i * Mathf.PI / 2 + .4f, .16f, .085f, .85f, 10);
            Stick(16, Hex(cut.Wood, .9f), Hex(0xe6b8ff, .9f), t => { if (t < .3f) return new Vector4(0, Mathf.Lerp(-.6f, -.80f, t / .3f), 0, .026f); float k = (t - .3f) / .7f, g = k * Mathf.PI * 2.6f, r = .10f * (1 - k * .78f); return new Vector4(.10f - Mathf.Cos(g) * r - k * .0f, -.86f - Mathf.Sin(g) * r + .06f * (1 - k), 0, Mathf.Lerp(.030f, .012f, k)); });
        }
        public void Iron()
        {
            var iron = Hex(cut.Wood, .5f); Tube(Solid, Pick(detail, 8, 5, 3), iron, (0, -.6f, .018f), (0, -.97f, .02f), (0, -1, .003f));
            foreach (int side in new[] { -1, 1 }) Stick(14, iron, iron, t => { float g = t * Mathf.PI * 1.9f, r = .085f * (1 - t * .62f); return new Vector4(side * (.088f - Mathf.Cos(g) * r - t * .012f), -.80f - Mathf.Sin(g) * r * 1.25f + .02f, 0, .016f - .005f * t); });
            Ball(new Vector3(0, -.665f, 0), .052f, Hex(0xffb52c, 1)); if (Fine) Tube(Solid, 8, Hex(cut.Metal, .9f), (0, -.60f, .02f), (0, -.605f, .034f), (0, -.62f, .02f));
        }
        public void Bird()
        {
            Stick(16, Hex(0x1d8f86, .5f), Hex(cut.Wood, .6f), t => new Vector4(.085f * Mathf.Sin(t * 5.4f) * t, Mathf.Lerp(-.58f, -.90f, t), 0, Mathf.Lerp(.032f, .026f, t)));
            var head = new Vector3(-.085f * .77f + .005f, -.915f, 0); Ball(head, .046f, Hex(cut.Wood, .6f)); Tube(Solid, Pick(detail, 6, 4, 3), new[] { head + Vector3.left * .03f, head + new Vector3(-.07f, -.006f, 0), head + new Vector3(-.115f, .016f, 0) }, new[] { .024f, .015f, .002f }, Hex(0xe0b04c, .5f), Hex(0xb98a34, .5f));
            if (detail == 0) return;
            for (int i = -1; i <= 1; i++) { var tip = head + new Vector3(.03f + .02f * Mathf.Abs(i), -.085f + .012f * Mathf.Abs(i), i * .035f); Tube(Solid, 4, new[] { head + Vector3.down * .03f, tip }, new[] { .004f, .004f }, Hex(0xd9a441, .6f), Hex(0xd9a441, .6f)); Ball(tip, .016f, Hex(0x25b6b0, .8f)); }
            foreach (int s in new[] { -1, 1 }) Ball(head + new Vector3(-.018f, -.008f, s * .040f), .011f, Hex(0xfff6e0, .9f));
        }
        public void Moon()
        {
            Stick(16, Hex(cut.Wood, .9f), Hex(cut.Wood, .9f), t => { float g = Mathf.Lerp(.35f, 2 * Mathf.PI - .9f, t); return new Vector4(Mathf.Sin(g) * .115f - .03f, -.86f + Mathf.Cos(g) * .115f, 0, .006f + .040f * Mathf.Pow(Mathf.Sin(t * Mathf.PI), .8f)); });
            Tube(Solid, Pick(detail, 8, 5, 3), Hex(0x2a2868, .6f), (0, -.60f, .02f), (0, -.61f, .03f), (0, -.74f, .026f), (0, -.75f, .01f));
            if (detail == 0) return;
            Star(new Vector3(.045f, -.865f, 0), .036f, .012f); Star(new Vector3(0, BrollyLook.TipY - .02f, 0), .06f, .02f);
            if (Fine) for (int i = 0; i < cut.Ribs; i++) { var p = Open(1, 1.02f, i, null); int at = pos.Count; Ball(Vector3.zero, .022f, Hex(0xffe39a, 1)); for (int k = at; k < pos.Count; k++) { a[k] = new Vector4(1, 1.02f, 2 * i * cut.Half, RibPart); var o = pos[k]; nor[k] = new Vector3(o.x, o.y, 0).normalized * 2.6f; b[k] = new Vector4(0, 0, .0085f, 0); pos[k] = p; } }
        }
        void Star(Vector3 at, float r, float thick)
        {
            var gold = Hex(0xffe39a, 1); int first = pos.Count;
            for (int f = -1; f <= 1; f += 2) { Add(at + Vector3.forward * (f * thick), Vector3.forward * f, default, gold, new Vector4(0, 0, 0, Solid), new Vector4(0, 0, .02f, 0)); for (int i = 0; i < 10; i++) { float g = i * Mathf.PI / 5, q = i % 2 == 0 ? r : r * .45f; var d = new Vector3(Mathf.Sin(g), Mathf.Cos(g), 0); Add(at + d * q, (d + Vector3.forward * f).normalized, default, gold, new Vector4(0, 0, 0, Solid), new Vector4(0, 0, .02f, 0)); } }
            for (int f = 0; f < 2; f++) for (int i = 0; i < 10; i++) { tri.Add(first + f * 11); tri.Add(first + f * 11 + 1 + i); tri.Add(first + f * 11 + 1 + (i + 1) % 10); }
        }
        public void Grandad()
        {
            Crook(cut.Wood, 0x7d4a22, .038f, .14f);
            if (detail == 0) return;
            if (Fine) for (int i = 0; i < 5; i++) Tube(Solid, 8, Hex(i % 2 == 0 ? 0xe9d9b4 : 0xd3bd90), (0, -.66f - i * .022f, .038f), (0, -.671f - i * .022f, .045f), (0, -.682f - i * .022f, .038f));      // twine
            Stick(4, Hex(0xd3bd90), Hex(0xd3bd90), t => new Vector4(-.04f - .05f * t, -.70f - .10f * t, .02f, .005f));                                                                                         // a luggage label
            Plate(new[] { new Vector2(-.100f, -.79f), new Vector2(-.085f, -.785f), new Vector2(-.135f, -.83f), new Vector2(-.060f, -.815f), new Vector2(-.155f, -.93f), new Vector2(-.080f, -.915f) }, .004f, Hex(0xf4e3bd));
        }
    }
}
