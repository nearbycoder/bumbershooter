using UnityEngine;

namespace Bumbershooter
{
    public struct Picked { public int Kind, Count; }

    /// <summary>
    /// Every umbrella in the sky, on its way down and in the mud. Ids are opaque ints that go stale safely (a stale id is simply not Alive).
    /// Flight is a path, not a simulation: a flock shares one ribbon through the air (BrollyWind) and each member keeps its own place in it,
    /// so Predict is exact and four thousand cost next to nothing.
    /// </summary>
    public sealed class BrollyField
    {
        /// <summary>Most umbrellas released a second; supply above this is bundled (see Mult). Set by Quality.</summary>
        public static float VisualCapPerSecond = 60;
        public const int Max = 4096;
        /// <summary>Most drawn in the mud at once. Later ones slip in beside a neighbour and join its bundle.</summary>
        public const int LandedCap = 1200;
        const float FlyingMost = 2500; const int Showy = 10;                                // splashes a frame; every other hit still answers with its own motion

        public int Flying => fly.Count;
        public int Landed => mud.Count;
        /// <summary>How many real brollies one newly released drawn brolly stands for (rounded up; bundles differ by one to keep the sum exact).</summary>
        public int Mult { get; private set; } = 1;
        /// <summary>The same, exactly.</summary>
        public float Bundled => Bundle(VisualCapPerSecond);
        float Bundle(float cap) => Mathf.Max(1, (float)Game.I.P.TotalRate / Mathf.Min(cap, FlyingMost / Seconds));
        /// <summary>How long an ordinary brolly stays in this sky.</summary>
        public float Seconds => wind.Seconds(1);
        /// <summary>
        /// Fairness between machines. A fine one draws more brollies in smaller bundles, so there boots and frogs have to be as much busier; a slow one the other way round.
        /// 1 on middling machines and as long as nothing is bundled.
        /// </summary>
        public float Plenty => Bundle(70) / Bundled;
        /// <summary>How many boots a shot of this level really throws here.</summary>
        public int BootsOut(int level) => Mathf.Max(1, Mathf.RoundToInt(Economy.Boots(level) * Plenty));
        /// <summary>Last-one moment and finale: everything in the sky sails away, nothing new arrives. Reset turns it off.</summary>
        public bool Emptying { get; set; }
        /// <summary>What has become of every brolly the wind brought since Reset, bundles counted in full. Released is always the sum of the rest and Adrift.</summary>
        public long Released { get; private set; } public long Escaped { get; private set; } public long Fetched { get; private set; } public long Mine { get; private set; } public long Theirs { get; private set; }
        /// <summary>Real brollies in the sky, on their way down and in the mud.</summary>
        public long Adrift { get { long n = 0; for (int i = 0; i < Max; i++) if (all[i].State != S.Free) n += all[i].Count; return n; } }
        /// <summary>Share of them that has been getting away lately, 0..1.</summary>
        public float Lost { get; private set; } float tally; long wentThen, cameThen;
        void Tally(float dt) { if ((tally += dt) < 1) return; tally = 0; Lost += (Mathf.Clamp01((Escaped - wentThen) / Mathf.Max(1f, Released - cameThen)) - Lost) / 12; wentThen = Escaped; cameThen = Released; }

        enum S : byte { Free, Fly, Fall, Mud }
        struct B
        {
            public S State; public bool Claimed, Still, Whistles; public int Gen, Kind, Count, At;   // At: place in its list
            public Vector3 Pos, Vel; public float Seed, Size, Age, Fold, Flash, MarkedUntil;
            public BrollyWind.Rider Ride; public float Rise, Tumble; public bool InsideOut;
            public Vector3 From, Kick, Axis, Foot; public Quaternion Rot, Rest; public float Fall, Up, FoldFrom, Wobble; public int Cell;
        }
        /// <summary>A dense list of slots with constant-time removal.</summary>
        sealed class Set
        {
            public readonly int[] Slots = new int[Max]; public int Count;
            public void Add(B[] all, int i) { all[i].At = Count; Slots[Count++] = i; }
            public void Remove(B[] all, int i) { int at = all[i].At, last = Slots[--Count]; Slots[at] = last; all[last].At = at; }
        }

        readonly B[] all = new B[Max]; readonly Set fly = new Set(), fall = new Set(), mud = new Set(); readonly int[] free = new int[Max]; int freeCount;
        readonly Matrix4x4[] at = new Matrix4x4[Max]; readonly BrollyWind wind = new BrollyWind(); readonly BrollyPlots plots = new BrollyPlots(); readonly Murmur murmur = new Murmur(); readonly Wheel wheel = new Wheel();
        readonly float[] owed = new float[12], weight = new float[12], flockAt = new float[12];
        const int Few = 6; int shows; float early;                 // how many the wind is ahead of its own timetable

        static int Id(int i, int gen) => (gen << 12) | i;
        bool Get(int id, out int i) { i = id & 4095; return id >= 0 && all[i].State != S.Free && Id(i, all[i].Gen) == id; }

        public BrollyField() { Clear(); }
        void Clear() { Released = Escaped = Fetched = Mine = Theirs = wentThen = cameThen = 0; Lost = 0; fly.Count = fall.Count = mud.Count = 0; freeCount = Max; for (int i = 0; i < Max; i++) { all[i].State = S.Free; free[i] = Max - 1 - i; } }

        /// <summary>New place: clean water, and a sky that looks as if it had been blowing for a while.</summary>
        public void Reset()
        {
            Clear(); Emptying = false; early = 0; System.Array.Clear(owed, 0, owed.Length); System.Array.Clear(weight, 0, weight.Length); plots.Reset(Game.I.P.place); wind.Reset(Game.I.P.place); murmur.Reset(Game.I.P.place); wheel.Reset(Game.I.P.place);
            float m = Bundle(), way = Random.value; if (!Game.I.P.OnlyRedLeft) for (int k = 0; k < Game.I.P.kinds; k++) { float n = (float)Game.I.P.VaneRate(k) / m * wind.Seconds(Economy.Kinds[k].Speed) * .92f + (Game.I.P.total == 0 ? 2 : 0); while (n >= 1) { way = Mathf.Repeat(way + .6180f, 1); n -= Flock(k, Mathf.Min((int)n, FlockSize(k, m)), m, Mathf.Lerp(.04f, .92f, way)); } flockAt[k] = FlockSize(k, m); owed[k] = flockAt[k] * Random.value; }
        }

        /// <summary>The fewest real brollies each drawn one must stand for, so neither the eye nor the pool overflows.</summary>
        float Bundle() { float m = Mathf.Max(1, (float)Game.I.P.TotalRate / Mathf.Min(VisualCapPerSecond, FlyingMost / wind.Seconds(1))); Mult = Mathf.CeilToInt(m - .001f); wind.Supply((float)Game.I.P.TotalRate / m); return m; }
        static int FlockSize(int kind, float m) { float r = (float)Game.I.P.VaneRate(kind) / m; return Mathf.Clamp(Mathf.RoundToInt((1 + r * 1.6f) * Random.Range(.6f, 1.6f)), 1, 18); }

        // ---------------------------------------------------------------- time

        public void Tick(float dt)
        {
            extra = 0; if (dt <= 0) return; Tally(dt);              // a frame may hold several steps: only the last one's are drawn
            var g = Game.I; shows = 0; wind.Tick(dt, g.Place.Gust, g.Player.Pos);
            float m = Bundle(), hurry = fly.Count < Few && early < (mud.Count > 9 ? 70 : 14) ? 4 : early > 0 && fly.Count > Few + 2 ? .6f : 1;          // swept clean? the next ones come early, the more so if the frogs have plenty to do, and are missed later
            if (!Emptying && !g.P.OnlyRedLeft)
                for (int k = 0; k < g.P.kinds; k++)
                {
                    float come = (float)g.P.VaneRate(k) / m * dt; early += come * (hurry - 1); owed[k] = Mathf.Min(owed[k] + come * hurry, 60); if (flockAt[k] < 1) flockAt[k] = FlockSize(k, m);
                    if (owed[k] >= flockAt[k]) { owed[k] -= Flock(k, (int)flockAt[k], m, 0); flockAt[k] = FlockSize(k, m); }
                }
            for (int n = fly.Count - 1; n >= 0; n--) Fly(fly.Slots[n], dt);
            for (int n = fall.Count - 1; n >= 0; n--) Fall(fall.Slots[n], dt);
            for (int n = mud.Count - 1; n >= 0; n--) { int i = mud.Slots[n]; if (!all[i].Still) Stand(i, dt); }
        }

        /// <summary>Lets a flock of one kind go, all on the same ribbon of wind. progress above 0 puts it somewhere along its way already.</summary>
        int Flock(int kind, int count, float m, float progress)
        {
            int flock = wind.NewFlock(kind, count); var d = Economy.Kinds[kind]; int made = 0;
            for (int j = 0; j < count && freeCount > 0; j++, made++)
            {
                int i = free[--freeCount]; ref var b = ref all[i]; weight[kind] += m; int stands = Mathf.Max(1, (int)(weight[kind] + .001f)); weight[kind] -= stands;
                b = new B { State = S.Fly, Gen = (b.Gen + 1) & 0x3FFFF, Kind = kind, Count = stands, Seed = Random.value, Size = d.Size, Cell = -1, Ride = wind.Board(flock, j, d.Speed, progress), Age = progress > 0 ? 9 : 0, Tumble = -Random.Range(2f, 12f) };
                b.Pos = wind.Path(b.Ride, b.Ride.Along, b.Age, d.Flutter); fly.Add(all, i); at[i] = default; Released += stands;
            }
            return Mathf.Max(1, made);
        }

        void Fly(int i, float dt)
        {
            ref var b = ref all[i]; var d = Economy.Kinds[b.Kind]; var g = Game.I; b.Age += dt;
            b.Ride.Along += wind.Pace(b.Ride) * dt;
            var p = wind.Path(b.Ride, b.Ride.Along, b.Age, d.Flutter); float show = Mathf.Min(Smooth(b.Age / 1.6f), wind.Show(b.Ride.Along));
            if (Emptying || b.Rise > 0) { b.Rise += dt; float r = Mathf.Max(0, b.Rise - b.Seed * 1.6f); p += new Vector3(.5f, 1, .25f) * (2.6f * r * r); show *= 1 - Smooth((p.y - 70) / 60); }
            var v = (p - b.Pos) / dt; b.Vel = Vector3.Lerp(b.Vel, v, 1 - Mathf.Exp(-8 * dt)); b.Pos = p;
            if (wind.Over(b.Ride.Along) || p.y > 130) { Escaped += b.Count; Free(i, fly); return; }

            // now and then one loses its footing and goes right over
            float fold = 0, turn = 0, rough = Rough(b.Kind);
            b.Tumble += dt * (b.Tumble < 0 ? rough : 1 / 1.15f);
            if (b.Tumble >= 1) { b.Tumble = -Random.Range(5f, 16f); b.InsideOut = false; }
            else if (b.Tumble > 0)
            {
                if (b.Tumble - dt * 2 <= 0) b.InsideOut = wind.Rough > 1.5f && b.Seed * 7 % 1 < .5f;
                float q = b.Tumble; turn = (q * q * (3 - 2 * q)) * 2 * Mathf.PI; fold = b.InsideOut ? -1.05f * Mathf.Sin(Mathf.Min(1, q * 1.25f) * Mathf.PI) : .28f * Mathf.Sin(q * Mathf.PI);
            }
            b.Fold = fold; b.Flash = 0;

            // the canopy leads, the handle trails, and it swings like a bell
            float sway = b.Age * (1.1f + .5f * b.Seed) * Mathf.Sqrt(d.Flutter) + b.Seed * 20, swing = .20f * d.Flutter * (1 + g.Place.Gust);
            var away = new Vector3(b.Pos.x - g.Player.Pos.x, 0, b.Pos.z - g.Player.Pos.z); float far = Mathf.Sqrt(away.x * away.x + away.z * away.z) + .01f;
            float ease = b.Rise > 0 ? Mathf.Exp(-b.Rise) : 1, lean = wind.Lean * ease, open = .16f * ease / far;
            var up = new Vector3(b.Vel.x * lean + away.x * open + Mathf.Sin(sway) * swing, 1, b.Vel.z * lean + away.z * open + Mathf.Sin(sway * .83f + 2) * swing * 1.5f).normalized;
            if (turn > 0) { var ahead = new Vector3(b.Vel.x, 0, b.Vel.z).normalized; float c = Mathf.Cos(turn), s = Mathf.Sin(turn); up = (up * c + ahead * s).normalized; }
            at[i] = Basis(b.Pos, up, b.Age * (b.Seed - .5f) * 1.5f + b.Seed * 9, b.Size * show);
        }

        /// <summary>How fast one of this kind gets round to losing its footing.</summary>
        float Rough(int kind) => wind.Rough * Economy.Kinds[kind].Flutter * (.35f + 1.3f * Game.I.Place.Gust);
        static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        /// <summary>A matrix with this up, turned by yaw around it.</summary>
        static Matrix4x4 Basis(Vector3 pos, Vector3 up, float yaw, float size)
        {
            var a = Mathf.Abs(up.z) < .95f ? new Vector3(up.y, -up.x, 0) : new Vector3(0, up.z, -up.y); a /= Mathf.Sqrt(a.x * a.x + a.y * a.y + a.z * a.z); var b = Vector3.Cross(a, up);
            float c = Mathf.Cos(yaw), s = Mathf.Sin(yaw); Vector3 x = (a * c + b * s) * size, z = Vector3.Cross(x, up), y = up * size;
            Matrix4x4 m; m.m00 = x.x; m.m10 = x.y; m.m20 = x.z; m.m30 = 0; m.m01 = y.x; m.m11 = y.y; m.m21 = y.z; m.m31 = 0; m.m02 = z.x; m.m12 = z.y; m.m22 = z.z; m.m32 = 0; m.m03 = pos.x; m.m13 = pos.y; m.m23 = pos.z; m.m33 = 1; return m;
        }

        /// <summary>The nearest spot of water with nothing standing in it.</summary>
        public Vector3 Open(Vector3 p) => plots.Open(p);
        void Free(int i, Set from) { if (all[i].Cell >= 0) plots.Leave(all[i].Cell); from.Remove(all, i); all[i].State = S.Free; free[freeCount++] = i; }

        // ---------------------------------------------------------------- coming down

        const float Gravity = 30, Snap = .09f;

        void Fall(int i, float dt)
        {
            ref var b = ref all[i]; b.Age += dt; float t = b.Age, k = Mathf.Min(1, t / b.Fall);
            b.Flash = Mathf.Exp(-t * 4.5f) + .16f * (1 - k); b.Fold = t < Snap ? Mathf.Lerp(b.FoldFrom, 1.14f, t / Snap * (2 - t / Snap)) : 1 + .14f * Mathf.Cos((t - Snap) * 38) * Mathf.Exp(-(t - Snap) * 9);
            var was = b.Pos; float glide = k * (.45f + .55f * k);
            b.Pos = new Vector3(Mathf.Lerp(b.From.x, b.Foot.x, glide), b.From.y + b.Up * t - .5f * Gravity * t * t, Mathf.Lerp(b.From.z, b.Foot.z, glide)) + b.Kick * (t * Mathf.Exp(-3.2f * t) * (1 - k));
            b.Vel = (b.Pos - was) / dt; if (b.Whistles && b.Vel.y < -4) { b.Whistles = false; Sfx.At("whistle", b.Pos, .6f, 1.2f - .2f * b.Size); }
            if (k >= 1) { Land(i); return; }
            // spun by the boot, then the spike finds its way down
            var spun = Quaternion.AngleAxis(260 * (1 - Mathf.Exp(-3.4f * t)), b.Axis) * b.Rot; var aim = Quaternion.FromToRotation(b.Rest * Vector3.up, Vector3.Slerp(b.Vel.normalized, b.Rest * Vector3.up, k * k * k)) * b.Rest * Quaternion.Euler(0, 500 * (b.Fall - t), 0);
            var r = Quaternion.Slerp(spun, aim, Smooth((t - .12f) / Mathf.Min(.5f, b.Fall * .6f))); float fast = Mathf.Clamp01(-b.Vel.y / 34), punch = 1 + .30f * Mathf.Exp(-t * 16) + .28f * (1 - k * k);              // a little larger than life on the way down, so you can follow it
            at[i] = Matrix4x4.TRS(b.Pos, r, new Vector3(1 - .12f * fast, 1 + .22f * fast, 1 - .12f * fast) * (b.Size * punch));
            if (fast > .55f && (i + (int)(b.Age * 60)) % 3 == 0 && shows < Showy) { var tail = b.Pos - b.Vel.normalized * (b.Size * .9f); Fx.Streak(tail, tail - b.Vel * .035f, Color.Lerp(BrollyLook.Tint(b.Kind), Color.white, .55f), .05f * b.Size, .16f); }
        }

        void Land(int i)
        {
            ref var b = ref all[i]; var g = Game.I; var foot = b.Foot;
            if (shows++ < Showy) { Fx.Splash(foot, .8f + .3f * b.Size); Fx.Ring(foot, b.Size); g.Place.Ripple(foot, .55f); }
            Sfx.At("thunk", foot, 1, 1.15f - .15f * b.Size);
            if (mud.Count >= LandedCap && Neighbour(foot, out int n))
            {   // full: it slides in beside another, which takes over what it stood for
                all[n].Count += b.Count; all[n].Age = 0; all[n].Wobble = .22f; all[n].Still = false; Free(i, fall); return;
            }
            fall.Remove(all, i); b.State = S.Mud; b.Age = 0; b.Still = false; b.Flash = 0; b.Wobble = .30f + .12f * b.Seed; b.Axis = Vector3.Cross(Vector3.up, new Vector3(b.Vel.x + b.Seed - .5f, 0, b.Vel.z + .1f)).normalized; mud.Add(all, i); Stand(i, 0);
        }

        /// <summary>In the mud: plunges, springs back, quivers and goes still with its handle in the air and its cloth a little loose.</summary>
        void Stand(int i, float dt)
        {
            ref var b = ref all[i]; b.Age += dt; float t = b.Age, ring = Mathf.Exp(-4.2f * t);
            var r = Quaternion.AngleAxis(b.Wobble * Mathf.Rad2Deg * ring * Mathf.Sin(t * 27 + .9f), b.Axis) * b.Rest; float size = b.Size * (1 + .05f * Mathf.Log(Mathf.Max(1, (float)b.Count / Mult), 2));
            b.Fold = .975f - .08f * b.Seed - ring * .34f * Mathf.Abs(Mathf.Sin(t * 13.5f)) * (b.Wobble / .36f); float sunk = -.12f - .16f * Mathf.Exp(-11 * t) + .05f * ring * Mathf.Sin(t * 22);
            b.Pos = new Vector3(b.Foot.x, sunk, b.Foot.z) - r * Vector3.up * (BrollyLook.TipY * size); b.Vel = default;
            at[i] = Matrix4x4.TRS(b.Pos, r, new Vector3(size, size * (1 - .10f * Mathf.Exp(-13 * t)), size)); b.Still = t > 1.5f;
        }

        bool Neighbour(Vector3 p, out int best)
        {
            best = -1; float bd = 1e9f;
            for (int n = 0; n < mud.Count; n++) { int i = mud.Slots[n]; float d = (all[i].Foot - p).sqrMagnitude + (all[i].Claimed ? 400 : 0); if (d < bd) { bd = d; best = i; } }
            return best >= 0;
        }

        // ---------------------------------------------------------------- shooting

        readonly float[] score = new float[256];
        /// <summary>Flying, unmarked brollies within radius metres of the aim line (their own size and a little kindness included), closest to the line first. Returns how many ids were written. The crew only sees what Spent lets go.</summary>
        public int Aim(Vector3 origin, Vector3 dir, float radius, int max, int[] ids, bool crew = false)
        {
            int n = 0; max = Mathf.Min(max, Mathf.Min(ids.Length, score.Length)); float now = Clock.Now; if (max <= 0) return 0;
            for (int q = 0; q < fly.Count; q++)
            {
                int i = fly.Slots[q]; ref var b = ref all[i]; float x = b.Pos.x - origin.x, y = b.Pos.y - origin.y, z = b.Pos.z - origin.z, along = x * dir.x + y * dir.y + z * dir.z; if (along < 2) continue;
                float reach = radius + b.Size * .6f + along * .015f, off = x * x + y * y + z * z - along * along; if (off > reach * reach || b.MarkedUntil > now || b.Age < .4f || crew && !Spent(b)) continue;
                if (n == max && off >= score[n - 1]) continue;
                int at0 = n < max ? n++ : n - 1; while (at0 > 0 && score[at0 - 1] > off) { score[at0] = score[at0 - 1]; ids[at0] = ids[at0 - 1]; at0--; }
                ids[at0] = Id(i, b.Gen); score[at0] = off;
            }
            return n;
        }
        /// <summary>A near miss: the few that a shot goes just past are bowled over by the draught of it, and right themselves.</summary>
        public void Rock(Vector3 origin, Vector3 dir, float radius)
        {
            int left = 4; float now = Clock.Now;
            for (int q = 0; q < fly.Count && left > 0; q++)
            {
                int i = fly.Slots[q]; ref var b = ref all[i]; var to = b.Pos - origin; float along = Vector3.Dot(to, dir); if (along < 2 || along > 60 || b.MarkedUntil > now || b.Tumble > 0) continue;
                float reach = radius + b.Size * .6f + along * .015f, off = (to - dir * along).magnitude; if (off < reach || off > reach + 1.8f + along * .04f) continue;
                b.Tumble = Mathf.Max(b.Tumble, -along / 70 * Rough(b.Kind)); left--;
            }
        }
        /// <summary>A boot is on its way to this one: Aim skips it for a while.</summary>
        public void Mark(int id, float seconds) { if (Get(id, out int i)) all[i].MarkedUntil = Clock.Now + seconds; }
        /// <summary>Still in the sky?</summary>
        public bool Alive(int id) => Get(id, out int i) && all[i].State == S.Fly;
        public Vector3 PosOf(int id) => all[id & 4095].Pos;
        public Vector3 VelOf(int id) => all[id & 4095].Vel;
        public int KindOf(int id) => all[id & 4095].Kind;
        /// <summary>Where it will be in so many seconds if nothing hits it: throw the boot there.</summary>
        public Vector3 Predict(int id, float seconds)
        {
            ref var b = ref all[id & 4095]; if (b.State != S.Fly) return b.Pos;
            float flutter = Economy.Kinds[b.Kind].Flutter; var now = wind.Path(b.Ride, b.Ride.Along, b.Age, flutter); return b.Pos + wind.Path(b.Ride, b.Ride.Along + wind.Pace(b.Ride) * seconds, b.Age + seconds, flutter) - now;
        }

        /// <summary>A boot landed on it: snaps shut, spins, drops point first and sticks in the mud. Returns the bundle it stood for (0 if too late).</summary>
        public int Hit(int id, Vector3 push, bool mine)
        {
            if (!Get(id, out int i) || all[i].State != S.Fly) return 0;
            ref var b = ref all[i]; fly.Remove(all, i); b.State = S.Fall; b.Age = 0; b.Flash = 1; b.Whistles = mine; b.FoldFrom = Mathf.Min(b.Fold, .5f); b.From = b.Pos; b.Rot = at[i].ValidTRS() ? at[i].rotation : Quaternion.identity;
            push = Vector3.ClampMagnitude(push, 1.5f); b.Kick = push * 9; b.Up = 5 + 3 * b.Seed; var axis = Vector3.Cross(Vector3.up, push); b.Axis = axis.sqrMagnitude > .01f ? axis.normalized : Vector3.right;
            var full = mud.Count + fall.Count >= LandedCap && Neighbour(new Vector3(b.Pos.x, 0, b.Pos.z), out int n) ? all[n].Foot + new Vector3(.3f, 0, .2f) : (Vector3?)null;
            b.Foot = full ?? plots.Find(b.Pos, push, Game.I.Player.Pos, wind.Around, Home, out b.Cell);
            b.Rest = Quaternion.Euler(180 + (b.Seed * 17 % 1 - .5f) * 32, b.Seed * 360, (b.Seed * 31 % 1 - .5f) * 32);
            float down = b.From.y - (BrollyLook.TipY * b.Size - .05f); b.Fall = (b.Up + Mathf.Sqrt(b.Up * b.Up + 2 * Gravity * Mathf.Max(.5f, down))) / Gravity; fall.Add(all, i);
            Sfx.At("fwip", b.Pos, mine ? 1 : .7f, 1.12f - .12f * b.Size);
            if (shows++ < Showy) Fx.Snap(b.Pos, BrollyLook.Tint(b.Kind), b.Size);
            if (mine) Mine += b.Count; else Theirs += b.Count; return b.Count;
        }

        /// <summary>1 for the very first brollies, gone after the first hundred or so: they come down between you and the Stand, so the first errands are short and you see them.</summary>
        static float Home => Mathf.Clamp01(1 - Game.I.P.total / 120f);

        /// <summary>It has been past you and most of its way is behind it. The crew leaves the rest to you, so however well they shoot, the sky stays full.</summary>
        bool Spent(in B b) => wind.Gone(b.Ride.Along) > .5f + .4f * b.Seed;

        /// <summary>Somewhere worth aiming at: a brolly in a busy patch, for the crew. False when there is none.</summary>
        public bool Crowd(float random01, out Vector3 pos, out Vector3 vel)
        {   // a handful of candidates, the one with the most company wins
            int best = -1, most = -1; float now = Clock.Now;
            for (int c = 0; c < 12 && fly.Count > 0; c++)
            {
                int q = (int)((random01 + c * .618f) % 1 * fly.Count), i = fly.Slots[q]; ref var b = ref all[i]; if (b.MarkedUntil > now || !Spent(b)) continue;
                var away = b.Pos - Game.I.Player.Pos; if (Mathf.Abs(b.Pos.x) > 52 && !wind.Around || away.sqrMagnitude > 70 * 70) continue;
                int company = 0; for (int s = -9; s <= 9; s++) { int o = q + s; if (o >= 0 && o < fly.Count && (all[fly.Slots[o]].Pos - b.Pos).sqrMagnitude < 36) company++; }
                if (company > most) { most = company; best = i; }
            }
            if (best < 0) { pos = vel = default; return false; }
            pos = all[best].Pos; vel = all[best].Vel; return true;
        }

        // ---------------------------------------------------------------- fetching

        /// <summary>Nearest landed brolly nobody is fetching yet. It is yours until you Take or Unclaim it.</summary>
        public bool ClaimNearest(Vector3 from, out int id, out Vector3 pos)
        {
            int best = -1; float bd = 1e9f;
            for (int n = 0; n < mud.Count; n++) { ref var b = ref all[mud.Slots[n]]; if (b.Claimed) continue; float x = b.Foot.x - from.x, z = b.Foot.z - from.z, d = x * x + z * z; if (d < bd) { bd = d; best = mud.Slots[n]; } }
            if (best < 0) { id = -1; pos = default; return false; }
            all[best].Claimed = true; id = Id(best, all[best].Gen); pos = all[best].Foot; return true;
        }
        public void Unclaim(int id) { if (Get(id, out int i)) all[i].Claimed = false; }
        /// <summary>Pulls it out of the mud. Count 0 if it is gone.</summary>
        public Picked Take(int id)
        {
            if (!Get(id, out int i) || all[i].State != S.Mud) return default;
            var p = new Picked { Kind = all[i].Kind, Count = all[i].Count }; Fetched += p.Count; Free(i, mud); return p;
        }

        /// <summary>Everything in the mud belongs to somebody else from now on (kind, place, size).</summary>
        internal void Release(System.Action<int, Vector3, float> to)
        {
            while (mud.Count > 0) { int i = mud.Slots[mud.Count - 1]; to(all[i].Kind, all[i].Foot, all[i].Size); Free(i, mud); }
        }

        // ---------------------------------------------------------------- drawing

        const int Extras = 6144, Buckets = BrollyLook.Kinds * BrollyLook.Details;
        readonly int[] xk = new int[Extras]; readonly Matrix4x4[] xm = new Matrix4x4[Extras]; readonly Vector4[] xi = new Vector4[Extras]; int extra;
        readonly Matrix4x4[] outM = new Matrix4x4[Max + Extras]; readonly Vector4[] outI = new Vector4[Max + Extras]; readonly byte[] bucket = new byte[Max + Extras]; readonly int[] start = new int[Buckets + 1], fill = new int[Buckets];
        const byte Unseen = 255;

        /// <summary>Queues one extra brolly for this frame only (on a frog's back, sailing into the Stand). inst: see BrollyLook. Call before Draw runs in LateUpdate.</summary>
        public void DrawExtra(int kind, Matrix4x4 m, Vector4 inst) { if (extra < Extras) { xk[extra] = kind; xm[extra] = m; xi[extra++] = inst; } }

        Vector3 eye, look; float spread, sharp; bool warm;
        /// <summary>Which mesh it deserves, or Unseen if neither the camera nor its reflection in the water can see it.</summary>
        byte Sort(int kind, in Matrix4x4 m, float size)
        {
            float x = m.m03 - eye.x, y = m.m13 - eye.y, z = m.m23 - eye.z, d2 = x * x + y * y + z * z, r = size * 1.8f + 1;
            if (!Seen(x, y, z, d2, r)) { float my = -m.m13 - eye.y; if (!Seen(x, my, z, x * x + my * my + z * z, r)) return Unseen; }
            float near = sharp * size / Mathf.Sqrt(d2 + .01f); return (byte)(kind * BrollyLook.Details + (near > 1 / 4.5f ? 3 : near > 1 / 14f ? 2 : near > 1 / 40f ? 1 : 0));
        }
        bool Seen(float x, float y, float z, float d2, float r) { float along = x * look.x + y * look.y + z * look.z; if (along < -r) return false; float side = along * spread + r * 1.6f; return d2 - along * along < side * side; }

        public void Draw()
        {
            BrollyLook.Tick(); if (!warm) { warm = true; BrollyLook.Warm(); }
            var cam = Game.I.Cam; eye = cam.transform.position; look = cam.transform.forward; float tan = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad); spread = tan * Mathf.Sqrt(1 + cam.aspect * cam.aspect); sharp = .637f / tan * (Quality.Level == 0 ? .5f : Quality.Level == 1 ? .8f : 1);
            System.Array.Clear(fill, 0, Buckets);
            int n = 0; n = Sort(fly, n); n = Sort(fall, n); n = Sort(mud, n); int own = n;
            for (int e = 0; e < extra; e++) { var up = xm[e].GetColumn(1); byte s = bucket[n++] = Sort(xk[e], xm[e], Mathf.Sqrt(up.x * up.x + up.y * up.y + up.z * up.z)); if (s != Unseen) fill[s]++; }
            start[0] = 0; for (int s = 0; s < Buckets; s++) { start[s + 1] = start[s] + fill[s]; fill[s] = start[s]; }
            n = 0; float gust = Game.I.Place.Gust; n = Place(fly, n, .45f + .55f * gust); n = Place(fall, n, 1); n = Place(mud, n, .12f + .5f * gust);
            for (int e = 0; e < extra; e++) { byte s = bucket[own + e]; if (s == Unseen) continue; outM[fill[s]] = xm[e]; outI[fill[s]++] = xi[e]; }
            for (int s = 0; s < Buckets; s++) if (start[s + 1] > start[s]) BrollyLook.Draw(s / BrollyLook.Details, s % BrollyLook.Details, outM, outI, start[s], start[s + 1] - start[s]);
            bool empty = Emptying || Game.I.P.OnlyRedLeft; extra = 0; murmur.Draw(cam, empty); wheel.Draw(empty);
        }
        int Sort(Set set, int n) { for (int q = 0; q < set.Count; q++) { int i = set.Slots[q]; byte s = bucket[n++] = Sort(all[i].Kind, at[i], all[i].Size); if (s != Unseen) fill[s]++; } return n; }
        int Place(Set set, int n, float flutter)
        {
            for (int q = 0; q < set.Count; q++)
            {
                byte s = bucket[n++]; if (s == Unseen) continue; int i = set.Slots[q]; ref var b = ref all[i];
                outM[fill[s]] = at[i]; outI[fill[s]++] = new Vector4(b.Fold, b.Flash, b.Seed, Mathf.Min(1, flutter * Economy.Kinds[b.Kind].Flutter));
            }
            return n;
        }
    }
}
