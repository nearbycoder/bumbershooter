using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// The split-flap counter: seven cells, two commas. Single brollies turn single flaps; a flood turns into a blur, but the board is never
    /// more than half a second behind the truth. Drawn as two instanced half-cards from one digit atlas (Bumber/Flap).
    /// </summary>
    public sealed class FlapBoard
    {
        const int Cells = 7, Comma = 10, Blank = 11;
        struct Cell { public int Old, New; public float T, Dur, Blur, Spin; }
        readonly Cell[] cells = new Cell[Cells]; double shown; float rate, flare, click; Jelly jolt;
        Transform face; Vector3 centre; Material mat; Mesh top, bottom;
        readonly Matrix4x4[] topM = new Matrix4x4[Cells * 2], lowM = new Matrix4x4[Cells * 2 + 2]; readonly Vector4[] topG = new Vector4[Cells * 2], lowG = new Vector4[Cells * 2 + 2]; int tops, lows;
        MaterialPropertyBlock topBlock, lowBlock; static readonly int Glyph = Shader.PropertyToID("_Glyph"), Flare = Shader.PropertyToID("_Flare");

        /// <summary>Remembers where the plate on the model is.</summary>
        public void Attach(Transform stand, Transform board)
        {
            face = stand; centre = (board ? stand.InverseTransformPoint(board.position) : new Vector3(0, 2.05f, -.3f)) + Vector3.forward * .008f;    // the plate's origin is on its face
            mat = new Material(Shader.Find("Bumber/Flap")) { enableInstancing = true }; mat.mainTexture = Resources.Load<Texture2D>("Textures/flaps");
            top = Card(0, .5f); bottom = Card(-.5f, 0); topBlock = new MaterialPropertyBlock(); lowBlock = new MaterialPropertyBlock();
        }

        static Mesh Card(float y0, float y1)
        {
            var m = new Mesh
            {
                vertices = new[] { new Vector3(-.5f, y0), new Vector3(-.5f, y1), new Vector3(.5f, y1), new Vector3(.5f, y0) },
                uv = new[] { new Vector2(1, y0 + .5f), new Vector2(1, y1 + .5f), new Vector2(0, y1 + .5f), new Vector2(0, y0 + .5f) },   // seen from +Z, left is +X
                normals = new[] { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward }, triangles = new[] { 0, 2, 1, 0, 3, 2 }
            };
            m.RecalculateBounds(); return m;
        }

        /// <summary>0..1, how brightly the lamps over the board burn just now.</summary>
        public float Lamps => flare;

        /// <summary>Shows a number at once, without the clatter.</summary>
        public void Jump(long total) { shown = total; for (int i = 0; i < Cells; i++) cells[i] = new Cell { Old = Digit(i), New = Digit(i), T = 1, Dur = .16f }; }

        static readonly double[] Ten = { 1, 10, 100, 1e3, 1e4, 1e5, 1e6 };
        int Digit(int cell) { double v = System.Math.Min(9999999, System.Math.Floor(shown + 1e-4)); return cell > 0 && v < Ten[cell] ? Blank : (int)(v / Ten[cell] % 10); }

        public void Tick(float dt, long total, Transform stand)
        {
            if (total < shown) Jump(total);
            double gap = total - shown, step = gap <= 0 ? 0 : System.Math.Min(gap, System.Math.Max(gap * (1 - Mathf.Exp(-7 * dt)), 14 * dt)); shown += step; if (total - shown < .02) shown = total;
            rate = Mathf.Lerp(rate, dt > 0 ? (float)(step / dt) : rate, 1 - Mathf.Exp(-9 * dt)); click -= dt; flare = Mathf.Max(0, flare - dt * 1.6f); jolt.Step(0, 300, 12, dt);
            for (int i = 0; i < Cells; i++)
            {
                ref var c = ref cells[i]; float perSecond = rate / (float)Ten[i]; int d = Digit(i);
                c.Blur = Mathf.MoveTowards(c.Blur, perSecond > 13 ? 1 : 0, dt * 7);
                if (d != c.New)
                {
                    if (c.New == Blank) { flare = 1; jolt.V += 2; }
                    c.Old = c.New; c.New = d; c.T = perSecond < 3 ? -.35f * i : 0; c.Dur = Mathf.Clamp(.7f / Mathf.Max(.1f, perSecond), .045f, .17f);
                    if (click < 0) { click = .05f; Sfx.At("flap", stand.position + Vector3.up * 2, Mathf.Lerp(.3f, .6f, i / 4f), 1.25f - i * .09f); }
                    if (i >= 2) { flare = Mathf.Max(flare, .35f + i * .1f); jolt.V += .25f * i; }
                }
                c.T = Mathf.Min(1, c.T + dt / c.Dur); c.Spin = Mathf.Repeat(c.Spin + dt * Mathf.Min(15, 6 + perSecond * .2f), 1);
            }
        }

        /// <summary>Every frame, also while the game is paused and nothing ticks.</summary>
        public void Draw()
        {
            tops = lows = 0; const float h = .32f, w = h * .56f, gap = .013f, comma = .05f; float x = (Cells * w + (Cells - 1) * gap + 2 * comma) * .5f - w * .5f; var plate = face.localToWorldMatrix * Matrix4x4.Translate(centre + Vector3.up * (jolt.X * .06f));
            for (int i = 0; i < Cells; i++)
            {   // cell 0 is the ones, on the viewer's right (the board faces +Z, so right is -X)
                var c = cells[i]; var at = new Vector3(-x, 0, 0); var s = new Vector3(w, h, 1); float t = Mathf.Clamp01(c.T), blur = c.Blur;
                Top(plate * Matrix4x4.TRS(at, Quaternion.identity, s), c.New, blur, 1); Low(plate * Matrix4x4.TRS(at, Quaternion.identity, s), t < 1 ? c.Old : c.New, blur, 1);
                if (blur > .5f) t = c.Spin;
                if (t < 1) { float a = t * t * 180; bool falling = a < 90; var q = Matrix4x4.TRS(at + Vector3.forward * .005f, Quaternion.Euler(falling ? a : a - 180, 0, 0), s); if (falling) Top(q, c.Old, blur, 1 + a / 260); else Low(q, c.New, blur, 1.15f - (180 - a) / 150); }
                if (i is 3 or 6 && c.New != Blank) Low(plate * Matrix4x4.TRS(at - Vector3.right * (w * .5f + (gap + comma) * .5f) + Vector3.up * -.012f, Quaternion.identity, new Vector3(comma * 1.6f, h, 1)), Comma, 0, 1);
                x -= w + gap + (i is 2 or 5 ? comma : 0);
            }
            mat.SetFloat(Flare, flare); topBlock.SetVectorArray(Glyph, topG); lowBlock.SetVectorArray(Glyph, lowG); var bounds = new Bounds(face.position + Vector3.up * 2, Vector3.one * 3);
            Graphics.RenderMeshInstanced(new RenderParams(mat) { worldBounds = bounds, matProps = topBlock }, top, 0, topM, tops);
            Graphics.RenderMeshInstanced(new RenderParams(mat) { worldBounds = bounds, matProps = lowBlock }, bottom, 0, lowM, lows);
        }
        void Top(in Matrix4x4 m, int glyph, float blur, float light) { topM[tops] = m; topG[tops++] = new Vector4(glyph, blur, light, 0); }
        void Low(in Matrix4x4 m, int glyph, float blur, float light) { lowM[lows] = m; lowG[lows++] = new Vector4(glyph, blur, light, 0); }
    }
}
