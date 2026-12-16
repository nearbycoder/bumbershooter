using UnityEngine;

namespace Bumbershooter
{
    public struct Picked { public int Kind, Count; }

    /// <summary>
    /// Every umbrella in the sky and in the mud. Ids are opaque ints that go stale safely (a stale id is simply not Alive).
    /// CONTRACT (owner: brolly agent): this is a small working version so others can shoot and fetch; the members are fixed, the insides are not.
    /// </summary>
    public sealed class BrollyField
    {
        /// <summary>Most umbrellas released a second; supply above this is bundled (see Mult). Set by Quality.</summary>
        public static float VisualCapPerSecond = 60;
        public const int Max = 4096;
        public int Flying { get; private set; }
        public int Landed { get; private set; }
        /// <summary>How many real brollies one newly released drawn brolly stands for.</summary>
        public int Mult { get; private set; } = 1;
        /// <summary>Last-one moment and finale: everything in the sky sails away, nothing new arrives.</summary>
        public bool Emptying { get; set; }

        enum S : byte { Free, Fly, Fall, Mud }
        struct B { public S State; public int Gen, Kind, Count; public Vector3 Pos, Vel; public float Seed, Age, Fold, Flash, MarkedUntil; public bool Claimed; public Quaternion Rot; }
        readonly B[] all = new B[Max]; float[] owed = new float[12]; int cursor;

        static int Id(int i, int gen) => (gen << 12) | i;
        bool Get(int id, out int i) { i = id & 4095; return id >= 0 && all[i].State != S.Free && (all[i].Gen << 12 | i) == id; }

        public void Reset() { for (int i = 0; i < Max; i++) all[i].State = S.Free; System.Array.Clear(owed, 0, owed.Length); Flying = Landed = 0; }

        public void Tick(float dt)
        {
            var g = Game.I; var p = g.P; float total = (float)p.TotalRate; Mult = Mathf.Max(1, Mathf.CeilToInt(total / VisualCapPerSecond));
            if (!Emptying && !p.OnlyRedLeft) for (int k = 0; k < p.kinds; k++) { owed[k] += (float)p.VaneRate(k) / Mult * dt; while (owed[k] >= 1) { owed[k]--; Spawn(k); } }
            Flying = Landed = 0;
            for (int i = 0; i < Max; i++)
            {
                ref var b = ref all[i]; if (b.State == S.Free) continue;
                b.Age += dt; b.Flash = Mathf.Max(0, b.Flash - dt * 6);
                if (b.State == S.Fly)
                {
                    Flying++; b.Pos += b.Vel * dt + new Vector3(0, Mathf.Sin(b.Age * 1.7f + b.Seed * 9) * .9f * dt, 0);
                    b.Rot = Quaternion.Euler(Mathf.Sin(b.Age * 1.3f + b.Seed * 20) * 14, b.Age * 40 * (b.Seed - .5f), -18 + Mathf.Sin(b.Age + b.Seed * 7) * 12);
                    if (b.Pos.x > Layout.SkyHalfWidth) b.State = S.Free;
                }
                else if (b.State == S.Fall)
                {
                    b.Vel.y -= 24 * dt; b.Pos += b.Vel * dt; b.Fold = Mathf.Min(1, b.Fold + dt * 9); b.Rot = Quaternion.Slerp(b.Rot, Quaternion.Euler(176, b.Seed * 360, 8 * (b.Seed - .5f)), 1 - Mathf.Exp(-9 * dt));
                    if (b.Pos.y < .42f) { b.Pos.y = .3f; b.State = S.Mud; Fx.Splash(b.Pos, 1); g.Place.Ripple(b.Pos, .6f); Sfx.At("thunk", b.Pos); }
                }
                else Landed++;
            }
        }
        void Spawn(int k)
        {
            for (int n = 0; n < Max; n++)
            {
                cursor = (cursor + 1) % Max; ref var b = ref all[cursor]; if (b.State != S.Free) continue;
                var d = Economy.Kinds[k]; float z = Random.Range(Layout.SkyNear, Layout.SkyFar);
                b = new B { State = S.Fly, Gen = (b.Gen + 1) & 0x3FFFF, Kind = k, Count = Mult, Seed = Random.value, Pos = new Vector3(-Layout.SkyHalfWidth, Random.Range(Layout.SkyLow, Layout.SkyHigh), z), Vel = new Vector3(9 * d.Speed * Random.Range(.8f, 1.2f), 0, 0), Rot = Quaternion.identity }; return;
            }
        }

        // ---------------------------------------------------------------- shooting
        /// <summary>Flying, unmarked brollies within radius metres of the aim line, closest to the line first. Returns how many ids were written.</summary>
        public int Aim(Vector3 origin, Vector3 dir, float radius, int max, int[] ids)
        {
            int n = 0; max = Mathf.Min(max, ids.Length);
            for (int i = 0; i < Max; i++)
            {
                ref var b = ref all[i]; if (b.State != S.Fly || b.MarkedUntil > Clock.Now) continue;
                var to = b.Pos - origin; float along = Vector3.Dot(to, dir); if (along < 2) continue;
                float off = (to - dir * along).sqrMagnitude; if (off > radius * radius) continue;
                int at = n; while (at > 0 && score[at - 1] > off) at--;
                if (at >= max) continue;
                for (int q = Mathf.Min(n, max - 1); q > at; q--) { ids[q] = ids[q - 1]; score[q] = score[q - 1]; }
                ids[at] = Id(i, b.Gen); score[at] = off; if (n < max) n++;
            }
            return n;
        }
        readonly float[] score = new float[256];
        /// <summary>A boot is on its way to this one: Aim skips it for a while.</summary>
        public void Mark(int id, float seconds) { if (Get(id, out int i)) all[i].MarkedUntil = Clock.Now + seconds; }
        /// <summary>Still in the sky?</summary>
        public bool Alive(int id) => Get(id, out int i) && all[i].State == S.Fly;
        public Vector3 PosOf(int id) => all[id & 4095].Pos;
        public Vector3 VelOf(int id) => all[id & 4095].Vel;
        public int KindOf(int id) => all[id & 4095].Kind;
        /// <summary>A boot landed on it: snaps shut, spins, drops point first and sticks in the mud. Returns the bundle it stood for (0 if too late).</summary>
        public int Hit(int id, Vector3 push, bool mine)
        {
            if (!Get(id, out int i) || all[i].State != S.Fly) return 0;
            ref var b = ref all[i]; b.State = S.Fall; b.Flash = 1; b.Vel = b.Vel * .3f + push * 4 + Vector3.up * 2;
            Sfx.At("fwip", b.Pos); Fx.Snap(b.Pos, BrollyLook.Tint(b.Kind)); return b.Count;
        }
        /// <summary>Somewhere worth aiming at: a brolly in a busy patch (for the crew). False when the sky is empty.</summary>
        public bool Crowd(float random01, out Vector3 pos, out Vector3 vel)
        {
            int s = (int)(random01 * (Max - 1));
            for (int n = 0; n < Max; n++) { int i = (s + n) % Max; if (all[i].State == S.Fly && all[i].MarkedUntil <= Clock.Now && Mathf.Abs(all[i].Pos.x) < 45) { pos = all[i].Pos; vel = all[i].Vel; return true; } }
            pos = vel = default; return false;
        }

        // ---------------------------------------------------------------- fetching
        /// <summary>Nearest landed brolly nobody is fetching yet. It is yours until you Take or Unclaim it.</summary>
        public bool ClaimNearest(Vector3 from, out int id, out Vector3 pos)
        {
            int best = -1; float bd = 1e9f;
            for (int i = 0; i < Max; i++) if (all[i].State == S.Mud && !all[i].Claimed) { float d = (all[i].Pos - from).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            if (best < 0) { id = -1; pos = default; return false; }
            all[best].Claimed = true; id = Id(best, all[best].Gen); pos = all[best].Pos; return true;
        }
        public void Unclaim(int id) { if (Get(id, out int i)) all[i].Claimed = false; }
        /// <summary>Pulls it out of the mud. Count 0 if it is gone.</summary>
        public Picked Take(int id)
        {
            if (!Get(id, out int i) || all[i].State != S.Mud) return default;
            all[i].State = S.Free; return new Picked { Kind = all[i].Kind, Count = all[i].Count };
        }

        // ---------------------------------------------------------------- drawing
        /// <summary>Queues one extra brolly for this frame only (on a frog's back, sailing into the Stand). inst: see BrollyLook. Call before Draw runs in LateUpdate.</summary>
        public void DrawExtra(int kind, Matrix4x4 m, Vector4 inst) { if (extra < xm.Length) { xk[extra] = kind; xm[extra] = m; xi[extra++] = inst; } }
        readonly int[] xk = new int[2048]; readonly Matrix4x4[] xm = new Matrix4x4[2048]; readonly Vector4[] xi = new Vector4[2048]; int extra;
        readonly Matrix4x4[] bm = new Matrix4x4[Max]; readonly Vector4[] bi = new Vector4[Max];
        public void Draw()
        {
            for (int k = 0; k < 14; k++)
            {
                int n = 0;
                if (k < 12) { float size = Economy.Kinds[k].Size; for (int i = 0; i < Max; i++) if (all[i].State != S.Free && all[i].Kind == k) { bm[n] = Matrix4x4.TRS(all[i].Pos, all[i].Rot, Vector3.one * size); bi[n++] = new Vector4(all[i].Fold, all[i].Flash, all[i].Seed, all[i].State == S.Fly ? 1 : 0); } }
                for (int e = 0; e < extra && n < Max; e++) if (xk[e] == k) { bm[n] = xm[e]; bi[n++] = xi[e]; }
                if (n > 0) BrollyLook.Draw(k, true, bm, bi, n);
            }
            extra = 0;
        }
    }
}
