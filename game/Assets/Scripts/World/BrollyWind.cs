using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// The shape of the wind in each place: a path through the air for every flock, as a pure function of how far along it you are.
    /// 0 lazy ribbons drifting left to right, 1 over the roofs, down into the street, round and round and out again, 2 a streaming storm,
    /// 3 one slow vortex around you, counter-tilted rings spiralling inwards. Everything hops over the tall things of the place (BrollyPlots.Things).
    /// </summary>
    public sealed class BrollyWind
    {
        /// <summary>One brolly's seat on the wind.</summary>
        public struct Rider { public int Flock; public Vector3 Own; public float Along, Speed, Seed; }

        struct Flock { public float Y, Z, A, B, C, Big, Reach; public int Ring; }
        readonly Flock[] flocks = new Flock[512]; int next; int place; float gust, time, deep; Vector3 heart;

        // per place: metres per second, length of the way, how the canopy leans into it, how often it tumbles
        static readonly float[] speeds = { 8, 10.5f, 15, 10.5f }, lengths = { 180, In + Round + In, 200, 400 }, leans = { .05f, .045f, .042f, .03f }, roughs = { .25f, .4f, 2.2f, .35f };
        const float Half = Layout.SkyHalfWidth;
        const float In = Half + 5, Round = 100, Tight = 5.2f, Wide = 9.2f;                  // the whirlwinds in the street: how far to them, how long in them, radius at foot and head

        public bool Around => place == 3;
        public float Lean => leans[place];
        public float Rough => roughs[place];
        /// <summary>How long a brolly of this speed stays in the sky.</summary>
        public float Seconds(float speed) => lengths[place] / (speeds[place] * speed);
        public bool Over(float along) => along > lengths[place];
        /// <summary>How much of the way is behind it, 0..1.</summary>
        public float Gone(float along) => along / lengths[place];
        /// <summary>Scale at the ends of the way, so nothing pops.</summary>
        public float Show(float along) { float end = Mathf.Clamp01((lengths[place] - along) / 14); return end * end * (3 - 2 * end); }

        /// <summary>How deep the sky is, by how much blows through it (drawn brollies a second): a handful comes low, slow and close, a flood fills it to the horizon.</summary>
        public void Supply(float perSecond) => deep = Ease(Mathf.Log(Mathf.Max(.4f, perSecond) / .4f, 2) / 4);

        public void Reset(int newPlace) { place = newPlace; heart = default; }
        public void Tick(float dt, float newGust, Vector3 player) { time += dt; gust = newGust; heart = Vector3.Lerp(heart, player * .7f, 1 - Mathf.Exp(-.25f * dt)); }

        /// <summary>A new ribbon through the sky. Two in three follow the last one's lane, so streams build up and then move on.</summary>
        public int NewFlock(int kind, int size)
        {
            int was = next; next = (next + 1) % flocks.Length; var f = new Flock { A = Random.value * 6.28f, B = Random.value * 6.28f, C = Random.value * 6.28f, Big = 1 + Mathf.Sqrt(size) * .75f };
            if (place == 1) f.Ring = Random.value < .22f ? 3 : Random.Range(0, 3);
            if (place == 3) { f.Ring = Random.Range(0, 5); f.A = Random.value * 6.28f; f.Y = Random.Range(-1f, 1f); flocks[next] = f; return next; }
            float near = Random.value; near = Mathf.Lerp(Layout.SkyNear + 3, Layout.SkyFar - 4, near * (.55f + .45f * near)); f.Reach = 1;
            f.Z = near; f.Y = Mathf.Lerp(Layout.SkyLow + 2.5f, Layout.SkyHigh - 3, Random.value) * Mathf.Lerp(.72f, 1, near / Layout.SkyFar);
            if (place == 0 && Random.value > deep * .85f) { f.Reach = Random.Range(.34f, .44f); f.Z = Random.Range(12.5f, Mathf.Lerp(19, 24, deep)); f.Y = Random.Range(5.6f, 7) + (f.Z - 12.5f) * Random.Range(.05f, .3f); }
            else if (place < 2 && Random.value < .4f && flocks[was].Z > 0 && flocks[was].Reach == 1) { f.Y = Mathf.Clamp(flocks[was].Y + Random.Range(-3f, 3f), Layout.SkyLow + 2, Layout.SkyHigh - 2); f.Z = flocks[was].Z + Random.Range(-4f, 4f); f.A = flocks[was].A; f.B = flocks[was].B; }
            flocks[next] = f; return next;
        }

        /// <summary>Member j takes its seat: strung out behind the leader, golden-angle spread so canopies seldom touch.</summary>
        public Rider Board(int flock, int j, float speed, float progress)
        {
            float turn = j * 2.4f + Random.value * .6f, wide = (j == 0 ? .2f : 1) * flocks[flock].Big * Mathf.Sqrt(Random.Range(.25f, 1f));
            return new Rider { Flock = flock, Seed = Random.value, Speed = speed * Random.Range(.97f, 1.03f), Own = new Vector3(Random.Range(-.5f, .5f), Mathf.Cos(turn) * wide * .8f, Mathf.Sin(turn) * wide * 1.15f), Along = progress * lengths[place] - j * 1.35f - Random.value };
        }

        /// <summary>Metres a second along the way, just now.</summary>
        public float Pace(in Rider r) => speeds[place] * r.Speed * (1 + gust * (place == 2 ? .45f : .55f));

        /// <summary>Ribbons sweep round you in a wide arc instead of passing on a straight line: more of them in view, for longer.</summary>
        static float Arc(float x, float z, float end = 74) { float k = x / Half; return z + k * k * (end - z) * .85f; }

        static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }

        /// <summary>Where a brolly is after s metres of its way. Pure: ask for any s you like.</summary>
        public Vector3 Path(in Rider r, float s, float age, float flutter)
        {
            var p = Free(r, s, age, flutter); float floor = 5; var things = BrollyPlots.Things[place];
            for (int i = 0; i < things.Length; i++)
            {
                var t = things[i]; if (t.w <= 5) continue; float x = p.x - t.x, z = p.z - t.y, k = 1.6f * (1 - (x * x + z * z) / (4.8f * t.z * t.z));
                if (k > 0) { k = Mathf.Min(1, k); floor = Mathf.Max(floor, t.w * k * (2 - k)); }
            }
            float h = Mathf.Clamp01(.5f + (p.y - floor) / 6); p.y = Mathf.Lerp(floor, p.y, h) + 3 * h * (1 - h); return p;                     // a soft maximum: no kinks in the ribbon
        }

        Vector3 Free(in Rider r, float s, float age, float flutter)
        {
            ref var f = ref flocks[r.Flock]; float bob = Mathf.Sin(age * 1.7f + r.Seed * 40) * .4f * flutter, loose = 1 + .3f * Mathf.Sin(s * .05f + r.Seed * 12);
            switch (place)
            {
                case 0:
                {   // long lazy waves, and now and then one of them swoops
                    float dip = Mathf.Max(0, Mathf.Sin(s * .052f + r.Seed * 50)); dip *= dip; dip *= dip;
                    float lazy = f.Reach, x = s - Half - 5;                                       // the near ones cover half the ground in the same time
                    return new Vector3(x * lazy + r.Own.x, f.Y + (2.3f * Mathf.Sin(s * .061f + f.A) + 1.0f * Mathf.Sin(s * .137f + f.B)) * (lazy < 1 ? .4f : 1) + r.Own.y * loose + bob - 2.6f * dip * flutter * lazy, Arc(x, f.Z, lazy < 1 ? 48 : 74) + 4.5f * lazy * Mathf.Sin(s * .037f + f.C) + r.Own.z * loose);
                }
                case 1:
                {   // over the roofs on the left, down into the street, twice round a whirlwind that widens as it climbs, out over the roofs on the right
                    float t = s - In, k = Mathf.Clamp01(t / Round), x = t < 0 ? t : Mathf.Max(0, t - Round), high = Mathf.Max(f.Y, 16.5f) + 1.5f * Mathf.Sin(s * .06f + f.A);
                    if (f.Ring == 3) { x = (s / lengths[1] * 2 - 1) * In; float spin = s * .09f + f.A, c = Mathf.Cos(spin), n = Mathf.Sin(spin); return new Vector3(x + r.Own.x, high + 5 + 2.5f * n + r.Own.y * c - r.Own.z * n + bob, Arc(x, f.Z) + 2.5f * c + r.Own.y * n + r.Own.z * c); }
                    float g = 4 * Mathf.PI * k * k * (3 - 2 * k) + Round / Tight * k * (k * k - 2 * k + 1) + Round / Wide * k * k * (k - 1), far = f.Ring == 1 ? -1 : 1;                                  // turns evenly, and joins the straights without a kink
                    float rad = Mathf.Lerp(Tight, Wide, Ease(k)) * (1 + .10f * f.Ring) + r.Own.z * .75f, throat = 25 + 15 * f.Ring + 1.5f * Mathf.Sin(time * .13f + f.Ring * 2), lane = Ease((Mathf.Abs(x) - 13) / 45);
                    float y = Mathf.Lerp(Mathf.Lerp(high, 7.5f, Ease((t + 17) / 24)), 18.5f + f.Y * .1f, Ease((t - 14) / (Round - 8))); y = Mathf.Lerp(y, high + 4, Ease((t - Round) / 50));
                    var at = new Vector3(Mathf.Sin(g) * rad + x + r.Own.x, y + r.Own.y * loose * (.6f + .4f * lane) + bob, throat - far * Mathf.Cos(g) * rad); at.z = Mathf.Lerp(at.z, Arc(x, f.Z) + r.Own.z, lane); return at;
                }
                case 2:
                {   // sheets of it, streaming, buckling, dropping out of the air and picked up again
                    float x = s - Half - 12, roll = Mathf.Sin(s * .11f + f.A + r.Seed * .8f), drop = Mathf.Max(0, Mathf.Sin(s * .07f + r.Seed * 30)); drop *= drop * drop;
                    return new Vector3(x + r.Own.x * 4 + 2 * Mathf.Sin(age * 1.3f + r.Seed * 9), (f.Y + 4 - s * .045f + 2.6f * roll + r.Own.y * 1.3f * loose + bob * 1.4f - 4.5f * drop), Arc(x, f.Z) + 3.5f * Mathf.Sin(s * .06f + f.B) + r.Own.z * 1.3f * loose);
                }
                default:
                {   // five rings, each leaning its own way, all turning together and closing in; from the middle they go up and out
                    float k = Mathf.Clamp01(s / lengths[3]), rad = Mathf.Lerp(66, 15, Mathf.Pow(k, .8f)) + r.Own.z * 1.2f * loose, lift = Mathf.Max(0, k - .84f) / .16f; int ring = f.Ring;
                    float turned = 400 * 1.25f / (66 - 15) * Mathf.Log(66 / Mathf.Max(8, Mathf.Lerp(66, 15, k))), a = f.A + turned + r.Own.x * .02f;         // the integral of ds / radius
                    float tilt = (.16f + .06f * ring) * (ring % 2 == 0 ? 1 : -1), y = 7.5f + ring * 4.6f + f.Y * 1.5f + rad * .10f + tilt * rad * Mathf.Sin(a - ring * 1.26f - time * .02f) + r.Own.y * loose + bob + 26 * lift * lift;
                    return new Vector3(heart.x + Mathf.Sin(a) * rad, Mathf.Max(5.5f + 2 * Mathf.Sin(r.Seed * 20), y), heart.z + Mathf.Cos(a) * rad);
                }
            }
        }
    }
}
