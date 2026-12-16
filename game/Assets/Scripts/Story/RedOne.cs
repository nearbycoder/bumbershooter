using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// The red umbrella, flying itself. It leads with its canopy, swings like a bell and bows when it means you.
    /// Knows three ways of passing by, one way down, and how to fall.
    /// </summary>
    public sealed class RedOne
    {
        public const float Size = 1.5f;
        Transform prop; Vector3 was, vel, up = Vector3.up; float yaw, bow;

        public Vector3 Pos { get; private set; }
        public bool Visible => prop && prop.gameObject.activeSelf;
        public Transform Prop { get { if (!prop) { prop = BrollyLook.Prop(Cast.Red); prop.name = "the red one"; Hide(); } return prop; } }

        public void Hide() { if (prop) prop.gameObject.SetActive(false); }
        public void Appear(Vector3 at) { Prop.gameObject.SetActive(true); Pos = was = at; vel = Vector3.zero; up = Vector3.up; bow = 0; }

        /// <summary>Flies on to a point. bowing 0..1 tips the crown towards whoever it is meant for.</summary>
        public void Fly(Vector3 to, float dt, float bowing = 0, Vector3 towards = default, float spin = 14)
        {
            if (dt <= 0) return; Pos = to; vel = Vector3.Lerp(vel, (to - was) / dt, 1 - Mathf.Exp(-5 * dt)); was = to; bow = Mathf.Lerp(bow, bowing, 1 - Mathf.Exp(-4 * dt)); float t = Clock.Now;
            var lean = new Vector3(vel.x * .055f + Mathf.Sin(t * 1.15f) * .16f, 1, vel.z * .055f + Mathf.Sin(t * .87f + 1.3f) * .13f).normalized;
            var d = towards - to; d.y *= .2f; if (bow > .002f) lean = Vector3.Slerp(lean, (d.normalized + Vector3.up * .35f).normalized, bow * .8f);
            up = Vector3.Slerp(up, lean, 1 - Mathf.Exp(-4 * dt)).normalized; yaw += spin * dt;
            Wear(to, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, yaw, 0), Size, -.02f + .03f * Mathf.Sin(t * 2.1f), .55f);
        }
        public void Wear(Vector3 at, Quaternion rot, float size, float fold, float flutter, float flash = 0)
        {
            Pos = at; Prop.SetPositionAndRotation(at, rot); prop.localScale = Vector3.one * size; BrollyLook.SetFold(prop, fold, flutter, flash);
        }
        public Quaternion Rot => Prop.rotation;

        // ---------------------------------------------------------------- passing by

        public static float Length(int place) => place switch { 1 => 19, 2 => 25, _ => 22 };
        static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

        /// <summary>Where it is, u of the way through its visit, seen from where you stand. Every place has its own: by, round and over.</summary>
        public static Vector3 Pass(int place, float u, float side, out float bowing)
        {
            float m = 2 * u - 1, far = Mathf.Abs(m); bowing = 0;
            switch (place)
            {
                case 1:      // past you, slower and slower, a dip, and off over the roofs
                    bowing = S(.40f, .49f, u) * (1 - S(.56f, .64f, u)); return new Vector3(side * 58 * (.80f * m * m * m + .20f * m), 4.2f + 24 * m * m * far - bowing * .9f, 7.2f + 36 * m * m);
                case 2:      // right round you, as if it knew you
                {
                    float a = (Mathf.Lerp(-100, 415, S(-.12f, 1.12f, u)) * side) * Mathf.Deg2Rad, r = 6.8f + 52 * far * far * far * far; bowing = .55f * S(.2f, .35f, u) * (1 - S(.66f, .8f, u)); return new Vector3(Mathf.Sin(a) * r, 3.9f + 25 * far * far * far + Mathf.Sin(u * 21) * .35f, Mathf.Cos(a) * r);
                }
                default:     // down out of the light, stops, bows twice, and goes over your head
                {
                    float z = u < .62f ? Mathf.Lerp(52, 6.6f, 1 - Mathf.Pow(1 - u / .62f, 2.6f)) : 6.6f - 62 * Mathf.Pow((u - .62f) / .38f, 2.2f), y = u < .62f ? 4.1f + 34 * Mathf.Pow(1 - u / .62f, 2.4f) : 4.1f + 1.3f * S(.62f, .74f, u) + 24 * Mathf.Pow(Mathf.Max(0, u - .74f) / .26f, 2);
                    bowing = S(.40f, .45f, u) * (1 - S(.49f, .53f, u)) + S(.54f, .58f, u) * (1 - S(.61f, .66f, u)); return new Vector3(side * (1.2f + 9 * Mathf.Pow(Mathf.Max(0, 1 - u / .62f), 1.5f) * Mathf.Cos(u * 16)), y, z);
                }
            }
        }

        // ---------------------------------------------------------------- the last time down

        public const float Descent = 21;
        /// <summary>From the gap in the clouds to the place where it waits: a wide spiral getting narrower. u 0..1, hover is where it ends.</summary>
        public static Vector3 Down(float u, Vector3 hover)
        {
            float e = 1 - Mathf.Pow(1 - u, 1.75f), r = 13 * Mathf.Pow(1 - u, .8f) * Mathf.Min(1, .35f + u * 2), a = u * 19.5f + .6f; return Vector3.Lerp(hover + new Vector3(0, 60, 24), hover, e) + new Vector3(Mathf.Sin(a) * r, Mathf.Sin(a * 2) * .5f * (1 - u), Mathf.Cos(a) * r * .8f);
        }

        /// <summary>Waiting in the air: never quite still, and a bow now and then.</summary>
        public static Vector3 Wait(float t, Vector3 hover, out float bowing)
        {
            float k = Mathf.Repeat(t + 4.5f, 8) / 8; bowing = S(.5f, .58f, k) * (1 - S(.68f, .78f, k));
            return hover + new Vector3(Mathf.Sin(t * .62f) * 1.3f, Mathf.Sin(t * 1.05f) * .42f - bowing * .7f, Mathf.Sin(t * .47f + 1) * .7f) * Mathf.Min(1, t * .5f);
        }

        // ---------------------------------------------------------------- hit

        public const float Falling = 5.2f;
        /// <summary>Shut, rocking like a leaf, then point first into the water. k 0..1.</summary>
        public void Fall(float k, Vector3 from, Vector3 foot, Quaternion struck)
        {
            float e = k < .86f ? k / .86f * .84f : Mathf.Lerp(.84f, 1, (k - .86f) / .14f), rock = Mathf.Sin(k * 17) * (1 - k) * S(0, .12f, k), side = Mathf.Sin(k * 17 - .9f) * 1.5f * (1 - S(.7f, .95f, k)) * S(0, .2f, k); var flat = foot - from; flat.y = 0; var across = Vector3.Cross(Vector3.up, flat.normalized);
            var at = new Vector3(Mathf.Lerp(from.x, foot.x, e), 0, Mathf.Lerp(from.z, foot.z, e)) + across * side; float top = from.y + 1.1f * Mathf.Sin(Mathf.Min(1, k * 7) * Mathf.PI) * .5f, low = StuckHeight; at.y = Mathf.Lerp(top, low, e) + Mathf.Abs(rock) * .35f;
            var hang = Quaternion.AngleAxis(rock * 62, flat.normalized) * Quaternion.AngleAxis(S(.02f, .3f, k) * 172, across); var rot = Quaternion.Slerp(Quaternion.Slerp(struck, hang * Quaternion.Euler(0, k * 190, 0), S(0, .16f, k)), Stuck, S(.72f, .93f, k));
            float shut = 1 - Mathf.Exp(-k * Falling * 7) * Mathf.Cos(k * Falling * 16); Wear(at, rot, Size, Mathf.Min(1.1f, shut * .98f), .5f, .25f * Mathf.Exp(-k * Falling * 5));
        }
        public static readonly Quaternion Stuck = Quaternion.Euler(189, 30, 7);
        /// <summary>Height of the middle of it when the point is in the mud.</summary>
        public const float StuckHeight = BrollyLook.TipY * Size - .13f;
        /// <summary>Standing in the water, quivering since t seconds.</summary>
        public void Stand(float t, Vector3 foot)
        {
            float ring = Mathf.Exp(-3.2f * t); var rot = Quaternion.AngleAxis(15 * ring * Mathf.Sin(t * 23), Vector3.forward) * Quaternion.AngleAxis(1.2f * Mathf.Sin(Clock.Now * 1.1f), Vector3.right) * Stuck; Wear(foot + Vector3.up * .25f + rot * Vector3.up * -(StuckHeight - .25f), rot, Size, .97f - ring * .2f * Mathf.Abs(Mathf.Sin(t * 12)), .2f);
        }
    }
}
