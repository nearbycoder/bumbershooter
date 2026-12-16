using System.Collections.Generic;
using UnityEngine;

namespace Bumbershooter
{
    /// <summary>At 999,999 every umbrella that is still about, in the mud or on a frog's back, shakes itself, opens, and goes up and out. Nearest first, a wave of them outwards.</summary>
    public sealed class Farewell
    {
        struct One { public Vector3 At; public float Born, Seed, Size; public int Kind; }
        readonly List<One> all = new List<One>(512); float t; int heard;

        public void Begin(Vector3 from)
        {
            all.Clear(); t = 0; heard = 0; Gather(from);
        }
        /// <summary>And whatever came down since then.</summary>
        public void Gather(Vector3 from)
        {
            middle = from; go ??= (kind, at, size) => all.Add(new One { At = at, Kind = kind, Size = size, Seed = Random.value, Born = t + .5f + (t < .1f ? (at - middle).magnitude * .075f : 0) + Random.value * 1.1f });
            Game.I.Sky.Release(go); for (int i = 0; i < Game.I.Frogs.Count; i++) Game.I.Frogs[i].Release(go);
        }
        System.Action<int, Vector3, float> go; Vector3 middle;

        public void Draw()
        {
            t += Clock.Dt; if (all.Count == 0) return; bool any = false; var sky = Game.I.Sky; float wind = Game.I.Place.Wind.magnitude * .05f;
            for (int i = 0; i < all.Count; i++)
            {
                var b = all[i]; float a = t - b.Born; if (a > 11) continue; any = true; float shiver = a < 0 ? Mathf.Clamp01(a * 2 + 1) * Mathf.Sin(t * 46 + b.Seed * 9) * .12f : 0, go = Mathf.Max(0, a), open = Mathf.Max(0, a - .22f);
                float y = .55f * Mathf.Min(1, go * 4) + 1.5f * go * go * (.8f + .4f * b.Seed), fold = open <= 0 ? 1 : Mathf.Exp(-5 * open) * Mathf.Cos(open * 11), over = 1 - Mathf.SmoothStep(0, 1, go * 2.4f);
                var up = Quaternion.AngleAxis(176 * over + shiver * 60, new Vector3(Mathf.Cos(b.Seed * 9), 0, Mathf.Sin(b.Seed * 9))) * new Vector3(Mathf.Sin(go * 1.9f + b.Seed * 20) * .2f, 1, Mathf.Cos(go * 1.4f + b.Seed * 13) * .18f).normalized;
                sky.DrawExtra(b.Kind, Eruption.Basis(b.At + new Vector3(go * go * wind, .42f * b.Size + y, go * go * wind * .4f), up, b.Seed * 9 + go * (b.Seed - .5f), b.Size * (1 - Mathf.SmoothStep(0, 1, (a - 8.5f) / 2.5f))), new Vector4(fold, 0, b.Seed, .6f));
                if (a > .2f && i >= heard && i % 3 == 0) { heard = i + 1; if (heard < 60) Sfx.At("fwip", b.At, .35f, 1.2f); if (b.At.y < .5f) Fx.Splash(new Vector3(b.At.x, 0, b.At.z), .4f); }
            }
            if (!any) all.Clear();
        }
    }
}
