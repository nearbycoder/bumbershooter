using UnityEngine;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>
    /// An umbrella seen from above, round the reticle: one scallop of its hem for every rib that your second wind has opened, with a knob on every rib.
    /// When the last one clicks into place the whole cloth shows for a moment. Drawn, not painted: no picture needed.
    /// </summary>
    public sealed class Ribs : MaskableGraphic
    {
        const float R = 80, Sag = 12, Thick = 7.5f, Line = 3.6f, Knob = 6.5f, Step = Mathf.PI * 2 / SecondWind.Ribs; const int Cuts = 9;
        float open, shown = -1, kick, cloth, spin; bool full;

        public static Ribs On(Transform reticle)
        {
            var r = Kit.Box(reticle, "ribs", .5f, .5f, 0, -8, 200, 200).gameObject.AddComponent<Ribs>(); r.raycastTarget = false; r.transform.SetAsFirstSibling(); return r;
        }

        public void Tick(SecondWind wind, float dt)
        {
            int was = (int)open; open = wind.Open; if ((int)open > was) kick = 1; kick = Mathf.Max(0, kick - dt * 5); if (wind.Full && !full) cloth = 1; full = wind.Full; bool turns = full && !Prefs.Calm;
            this.Show(open > .03f); this.Rect().Scale(1 + .09f * kick + .16f * cloth * cloth + (turns ? .015f * Kit.Alternate(1.6f) : 0));
            if (turns) spin = (spin + 26 * dt + 260 * cloth * cloth * dt) % 360; else if (spin != 0) spin = Mathf.MoveTowards(spin, spin > 180 ? 360 : 0, 240 * dt) % 360; this.Rect().Turn(-spin);      // folds up the way it opened
            if (Mathf.Abs(open - shown) < .012f && cloth <= 0) return; cloth = Mathf.Max(0, cloth - dt * 1.9f); shown = open; SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear(); int last = Mathf.Min(SecondWind.Ribs - 1, (int)Mathf.Max(0, open - .05f));
            if (cloth > 0) for (int i = 0; i < SecondWind.Ribs; i++) Panel(vh, i, Cloth(i).Fade(.5f * Mathf.SmoothStep(0, 1, cloth)));
            for (int i = last + 2; i < SecondWind.Ribs; i++) { Ball(vh, Hem(i, 0), 4, Kit.Ink.Fade(.4f)); Ball(vh, Hem(i, 0), 2.4f, Kit.Cream.Fade(.9f)); }          // so many to go
            for (int layer = 0; layer < 2; layer++)
                for (int i = 0; i <= last; i++)
                {
                    float k = Mathf.Clamp01(open - i); if (k < .05f) continue; k = 1 - (1 - k) * (1 - k);
                    Scallop(vh, i, k, layer == 0 ? Thick + Line * 2 : Thick, layer == 0 ? Kit.Ink : Cloth(i));
                    Ball(vh, Hem(i, 0), layer == 0 ? Knob + Line : Knob, layer == 0 ? Kit.Ink : Kit.Cream); if (i == last && i < SecondWind.Ribs - 1) Ball(vh, Hem(i, k), (layer == 0 ? Knob + Line : Knob) * k, layer == 0 ? Kit.Ink : Kit.Cream);
                }
        }

        static Color Cloth(int panel) => (panel & 1) == 0 ? Kit.Butter : Kit.Coral;
        static float Angle(int i, float u) => Mathf.PI / 2 - (i + u) * Step;
        /// <summary>A point on the hem, u of the way from rib i to the next: it sags in between.</summary>
        static Vector2 Hem(int i, float u, float by = 0) { float a = Angle(i, u), r = R - Sag * Mathf.Sin(u * Mathf.PI) + by; return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r); }

        // soft edges everywhere, because nothing else smooths them
        static void Scallop(VertexHelper vh, int i, float k, float wide, Color32 c)
        {
            var soft = new Color32(c.r, c.g, c.b, 0); float half = wide / 2; int at = vh.currentVertCount;
            for (int n = 0; n <= Cuts; n++)
            {
                float u = k * n / Cuts; vh.AddVert(Hem(i, u, -half - 1), soft, default); vh.AddVert(Hem(i, u, -half), c, default); vh.AddVert(Hem(i, u, half), c, default); vh.AddVert(Hem(i, u, half + 1), soft, default);
                if (n == 0) continue; int q = at + (n - 1) * 4; for (int e = 0; e < 3; e++) { vh.AddTriangle(q + e, q + e + 4, q + e + 1); vh.AddTriangle(q + e + 1, q + e + 4, q + e + 5); }
            }
        }

        static void Ball(VertexHelper vh, Vector2 mid, float r, Color32 c)
        {
            const int Sides = 12; var soft = new Color32(c.r, c.g, c.b, 0); int at = vh.currentVertCount; vh.AddVert(mid, c, default);
            for (int n = 0; n < Sides; n++)
            {
                float a = n * Mathf.PI * 2 / Sides; var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a)); vh.AddVert(mid + d * r, c, default); vh.AddVert(mid + d * (r + 1), soft, default);
                int p = at + 1 + n * 2, q = at + 1 + (n + 1) % Sides * 2; vh.AddTriangle(at, p, q); vh.AddTriangle(p, p + 1, q); vh.AddTriangle(q, p + 1, q + 1);
            }
        }

        static void Panel(VertexHelper vh, int i, Color32 c)
        {
            int at = vh.currentVertCount; vh.AddVert(Vector3.zero, c, default); for (int n = 0; n <= Cuts; n++) { vh.AddVert(Hem(i, n / (float)Cuts), c, default); if (n > 0) vh.AddTriangle(at, at + n, at + n + 1); }
        }
    }
}
