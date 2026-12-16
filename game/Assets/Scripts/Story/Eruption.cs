using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// Everything that ever went into the Stand comes out again: shut, then open, a column that widens into a sky full of umbrellas.
    /// Every one is a path through time, nothing is simulated, so the whole thing can be asked for any moment.
    /// </summary>
    public sealed class Eruption
    {
        const int Most = 3000, Cough = 300; const float For = 10.5f;
        struct One { public float Born, Turn, Reach, Speed, Seed, Size, Side, Up; public int Kind; }
        readonly One[] all = new One[Most]; readonly int count;

        public Eruption()
        {
            count = Mathf.RoundToInt(Most * Mathf.Lerp(.45f, 1, Mathf.InverseLerp(.4f, 1, Quality.Density))); var r = new System.Random(41); float F() => (float)r.NextDouble();
            for (int i = 0; i < count; i++)
            {   // a cough in every direction, a moment to think about it, and then all of them
                bool first = i < Cough; float k = (i - Cough) / (float)(count - Cough), low = Mathf.Sqrt(F()); all[i] = new One { Born = first ? .42f * F() * F() : .62f + For * Mathf.Pow(k, .74f), Turn = i * 2.39996f, Reach = Mathf.Sqrt(F()), Speed = Mathf.Lerp(.62f, 1.3f, F()), Seed = F(), Size = Mathf.Lerp(1.05f, 1.75f, F() * F()), Side = first ? Mathf.Lerp(1.5f, 15, low) : 0, Up = first ? Mathf.Lerp(13, 2.5f, low * F()) : 0, Kind = r.Next(12) };
            }
        }

        /// <summary>Queues the lot for drawing, t seconds after the first one popped out of mouth. Nobody gets into the eye.</summary>
        public void Draw(float t, Vector3 mouth, Vector3 eye)
        {
            var sky = Game.I.Sky;
            for (int i = 0; i < count; i++)
            {
                ref var b = ref all[i]; float a = t - b.Born; if (a <= 0 || a > 14) continue; float y, r, turn = b.Turn;
                if (b.Side > 0) { float fling = 1 - Mathf.Exp(-2.1f * a), rise = Mathf.Max(0, a - .9f); y = b.Up * fling + b.Speed * (rise < 2 ? 1.1f * rise * rise : 4.4f * (rise - 1)); r = .2f + b.Side * fling; turn += a * .12f; }
                else { y = b.Speed * (15 * a - 4.6f * (1 - Mathf.Exp(-1.6f * a))); float wide = Mathf.Max(0, y - 11); r = (.2f + Mathf.Min(y, 11) * .16f + wide * (.2f + .0058f * wide)) * (.15f + b.Reach); turn += a * (.9f / (1 + wide * .05f)) + y * .045f; }
                var at = mouth + new Vector3(Mathf.Cos(turn) * r, y - .9f * Mathf.Exp(-a * 3), Mathf.Sin(turn) * r); float lean = Mathf.Clamp(r * .022f + b.Side * .05f * Mathf.Exp(-1.6f * a), 0, .9f), sway = Mathf.Sin(a * 2.1f + b.Seed * 30) * .22f;
                float pop = a - .14f - b.Seed * .5f, fold = pop <= 0 ? 1 : Mathf.Exp(-5.5f * pop) * Mathf.Cos(pop * 12), size = b.Size * Mathf.Lerp(.5f, 1, Mathf.Clamp01(a * 2.2f)) * (1 - Mathf.SmoothStep(0, 1, (a - 11.5f) / 2.5f)) * Mizzle.Clear(at, eye, .7f, 2.2f); if (size <= 0) continue;
                var up = new Vector3(Mathf.Cos(turn) * lean + sway, 1, Mathf.Sin(turn) * lean + Mathf.Cos(a * 1.7f + b.Seed * 20) * .2f).normalized;
                sky.DrawExtra(b.Kind, Basis(at, up, b.Seed * 9 + a * (2.5f - 5 * b.Seed) * (pop < .4f ? 2 : .4f), size), new Vector4(fold, pop > 0 && pop < .1f ? .15f : 0, b.Seed, .8f));
            }
        }

        /// <summary>A matrix with this up, turned by yaw around it.</summary>
        public static Matrix4x4 Basis(Vector3 pos, Vector3 up, float yaw, float size)
        {
            var a = Mathf.Abs(up.z) < .95f ? new Vector3(up.y, -up.x, 0) : new Vector3(0, up.z, -up.y); a /= Mathf.Sqrt(a.x * a.x + a.y * a.y + a.z * a.z); var b = Vector3.Cross(a, up);
            float c = Mathf.Cos(yaw), s = Mathf.Sin(yaw); Vector3 x = (a * c + b * s) * size, z = Vector3.Cross(x, up), y = up * size;
            Matrix4x4 m; m.m00 = x.x; m.m10 = x.y; m.m20 = x.z; m.m30 = 0; m.m01 = y.x; m.m11 = y.y; m.m21 = y.z; m.m31 = 0; m.m02 = z.x; m.m12 = z.y; m.m22 = z.z; m.m32 = 0; m.m03 = pos.x; m.m13 = pos.y; m.m23 = pos.z; m.m33 = 1; return m;
        }
    }
}
