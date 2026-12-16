using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Bumbershooter.Dev
{
    /// <summary>
    /// Plays the game by itself, through GameInput like a person: turns its head at human speed, picks busy bits of sky, takes what the frogs
    /// hold up, rings, shops for whatever is holding things up, and moves on. Ships in release builds, starts only when asked:
    ///   -bs-pilot [skill 0..1]  -bs-speed N (fast forward)  -bs-minutes N (stop after N game minutes)  -bs-from place     or ?pilot=.7&amp;speed=8 in the browser
    /// Logs one [Pilot] line per game minute, per purchase worth mentioning and per place, to compare with tools/econsim.sh.
    /// </summary>
    public sealed class Pilot
    {
        const float LongestStep = 1 / 30f;                           // fast forward never makes a world step longer than this
        readonly Game g; readonly float skill, speed, minutes;
        readonly int[] ids = new int[24], crowd = new int[64]; readonly Stopwatch wall = Stopwatch.StartNew();
        int target = -1; float retarget, react, hands, look, shop = 12, shopping, buyIn, pressIn, took, wander, travel, stare; Vector2 drift, turn; bool trigger;
        double minute = 60, placeFrom, lastBuy, longestGap; long lastTotal; int frames, buys; double lastWall; float banked, rate;

        public static void Begin(Game g) { if (Args.Has("pilot")) new Pilot(g); }

        Pilot(Game g)
        {
            this.g = g; skill = Mathf.Clamp01(Args.Num("pilot", .7f)); speed = Mathf.Max(.1f, Args.Num("speed", 1)); minutes = Args.Num("minutes", 0);
            GameInput.Override = Think; Events.Banked += (k, n) => banked += n; Events.PlaceChanged += p => { if (P.place > 0 && P.seconds > 0) Arrived(); };
            Debug.Log($"[Pilot] skill {skill:0.00} speed x{speed:0.#}");
        }

        Profile P => g.P;
        string Stamp => $"{(int)P.seconds / 60,3}:{(int)P.seconds % 60:00}";
        void Say(string s) => Debug.Log($"[Pilot] {Stamp}  {s}");
        void Arrived() { Say($"---- {P.Place.Name}: last place took {(P.seconds - placeFrom) / 60:0.0} min, {buys} buys, longest wait {longestGap:0} s, total {P.total:n0}"); placeFrom = lastBuy = P.seconds; longestGap = 0; buys = 0; target = -1; shop = 4; }

        Intent Think()
        {
            frames++; Clock.Speed = Mathf.Min(speed, Mathf.Max(1, LongestStep / Mathf.Max(1e-4f, Clock.Raw))); float dt = Clock.Dt; var i = new Intent();
            if (g.State == GameState.Title) { if ((travel += Clock.Raw) > .6f) { travel = 0; int from = (int)Args.Num("from", 0); if (from > 0) Skip(from); g.Play(); placeFrom = P.seconds; } return i; }
            if (g.State == GameState.Travelling || g.Paused) return i;
            rate = Mathf.Lerp(rate, banked / Mathf.Max(dt, 1e-4f), 1 - Mathf.Exp(-dt / 8)); banked = 0; Log(); pressIn -= dt; took += dt;

            if (shopping > 0) { Shop(dt); return i; }
            if ((shop -= dt) < 0 && g.Player.Holding < 0)
            {   // a look in the kit roll now and then: ring first, then spend
                i.Cash = P.StandValue > 0; shopping = 1.6f; buyIn = .9f; shop = P.place == 0 && P.seconds < 240 ? 12 : 16; trigger = false; return i;
            }

            var eye = g.Player.Eye; Vector3 want; bool press = false;
            if (g.Player.Holding >= 0) { want = g.Player.Aim; hands += dt; press = hands > 1.6f; }
            else if (Waiting(out var frog)) { hands = 0; want = (frog - eye).normalized; press = stare > .7f && g.Frogs.Offer(eye, g.Player.Aim) == "Take"; }
            else { hands = 0; want = Hunt(eye, dt, ref i); press = took > 6; }
            if (press && pressIn < 0) { i.Interact = true; pressIn = .5f; took = 0; trigger = false; }

            // the head: quick flicks that slow down near the mark, a hand that is never quite still
            look += dt; drift = new Vector2(Mathf.PerlinNoise(look * .9f, 3) - .5f, Mathf.PerlinNoise(7, look * .9f) - .5f) * (5.5f * (1 - skill));
            float yaw = Mathf.Atan2(want.x, want.z) * Mathf.Rad2Deg + drift.x, pitch = Mathf.Asin(Mathf.Clamp(want.y, -1, 1)) * Mathf.Rad2Deg + drift.y;
            var off = new Vector2(Mathf.DeltaAngle(g.Player.Yaw, yaw), pitch - g.Player.Pitch); float top = Mathf.Lerp(130, 420, skill);
            turn = Vector2.MoveTowards(turn, Vector2.ClampMagnitude(off * Mathf.Lerp(5, 11, skill), top), top * 9 * dt); i.Look = Vector2.ClampMagnitude(turn * dt, off.magnitude + .2f);

            // shuffles about, never far from the Stand
            wander += dt; var home = new Vector3(Mathf.Sin(wander * .07f) * 2, 0, Mathf.Cos(wander * .05f) * 1.5f + .5f) - g.Player.Pos; home = Quaternion.Euler(0, -g.Player.Yaw, 0) * home;
            if (home.magnitude > 1.2f) i.Move = Vector2.ClampMagnitude(new Vector2(home.x, home.z) * .5f, 1);
            return i;
        }

        /// <summary>Somebody is holding something up: the nearest frog that will not go on until you take it.</summary>
        bool Waiting(out Vector3 at)
        {
            at = default; float best = -2; if (stare > 4) { if ((stare -= Clock.Dt) < 5) stare = 0; return false; }              // gave up on somebody: shoot for a while
            for (int i = 0; i < g.Frogs.Count; i++)
            {
                var f = g.Frogs[i]; if (f.Now is not (Frog.Mode.Present or Frog.Mode.Offer)) continue;
                var to = f.Drawn + Vector3.up * .5f - g.Player.Eye; float score = Vector3.Dot(to.normalized, g.Player.Aim) + (f.Now == Frog.Mode.Present ? 3 : 0); if (score > best) { best = score; at = to + g.Player.Eye; }
            }
            if (best < -1.5f) { stare = 0; return false; }
            if ((stare += Clock.Dt) > 4) stare = 12; return true;
        }

        /// <summary>Finds the busiest patch near where it already looks, follows it, and shoots once the aim is inside the burst.</summary>
        Vector3 Hunt(Vector3 eye, float dt, ref Intent i)
        {
            var sky = g.Sky; float burst = (float)Economy.Burst(P.me.burst); retarget -= dt;
            if (target >= 0 && (!sky.Alive(target) || Mathf.Abs(sky.PosOf(target).x) > 55)) target = -1;
            if (target < 0 || retarget < 0)
            {
                int n = sky.Aim(eye, (g.Player.Aim * 1.4f + new Vector3(-.12f, .32f, 1)).normalized, 26, ids.Length, ids); float best = -1e9f; int was = target; target = -1;
                for (int k = 0; k < n; k++)
                {
                    var to = sky.PosOf(ids[k]) - eye; float far = to.magnitude; if (Mathf.Abs(to.x) > 45) continue;
                    float score = sky.Aim(eye, to / far, burst, Mathf.Min(Economy.Boots(P.me.boots), crowd.Length), crowd) * 2 - far * .03f - Vector3.Angle(to, g.Player.Aim) * .03f; if (score > best) { best = score; target = ids[k]; }
                }
                retarget = Mathf.Lerp(1.5f, .7f, skill); if (target != was) react = Mathf.Lerp(.32f, .12f, skill);
            }
            if (target < 0) { i.Fire = false; return new Vector3(-.2f, .35f, 1).normalized; }
            var at = sky.PosOf(target) + sky.VelOf(target) * .12f; var d = at - eye; float dist = d.magnitude; react -= dt;
            float miss = Vector3.Cross(g.Player.Aim, d / dist).magnitude * dist; bool ready = g.Launcher.InBarrels > 0 || P.me.crank >= Economy.CrankMax;
            trigger = react < 0 && ready && miss < burst * .75f; i.Fire = trigger; if (trigger && P.me.crank < Economy.CrankMax) { react = Mathf.Lerp(.5f, .3f, skill); retarget = Mathf.Min(retarget, .15f); }
            return d / dist;
        }

        // ---------------------------------------------------------------- money

        void Shop(float dt)
        {
            shopping -= dt; buyIn -= dt; if (buyIn > 0) return;
            if (!Choose(out var b)) { buyIn = 9; return; }
            int was = P.place; if (!P.Buy(b)) { buyIn = 9; return; }
            buys++; longestGap = System.Math.Max(longestGap, P.seconds - lastBuy); lastBuy = P.seconds; buyIn = .4f; shopping = Mathf.Max(shopping, .9f);
            if (b.Type is BuyType.NewVane or BuyType.NewFrog or BuyType.NewMate or BuyType.AutoBell or BuyType.Stir or BuyType.MoveOn) Say($"{b.Type,-9} total {P.total,8:n0}  buttons {Economy.Short(P.buttons)}");
            if (P.place != was) { shopping = 0; if (g.Place.Index != P.place && g.State == GameState.Playing) g.Arrive(); }
        }

        /// <summary>The same shopper as the pacing simulator (tools/econsim), but looking at the real sky and the real mud.</summary>
        bool Choose(out Purchase best)
        {
            best = default; var p = P; double value = 0, top = 0; for (int k = 0; k < p.kinds; k++) value += p.VaneRate(k) * Economy.Kinds[k].Value;
            double next = p.place + 1 < Economy.Places.Length ? Economy.Places[p.place + 1].Cost : double.MaxValue;
            if (p.kinds >= p.Place.MaxKinds && p.CanBuy(new Purchase(BuyType.MoveOn))) { best = new Purchase(BuyType.MoveOn); return true; }
            if (p.kinds >= p.Place.MaxKinds && p.buttons + value * 60 > next) return false;                                     // nearly there: save
            double stir = p.Price(new Purchase(BuyType.Stir)); if (stir > 0 && p.buttons + value * 75 > stir) { best = new Purchase(BuyType.Stir); return p.buttons >= stir; }   // worth a minute's saving, always
            double full = g.Sky.Flying * (double)g.Sky.Mult / System.Math.Max(1, p.TotalRate * 13), mud = g.Sky.Landed * (double)g.Sky.Mult / System.Math.Max(.3, rate);
            double fetch = mud > 8 ? 4 : mud > 2 ? 1.5 : .3, shoot = full > .6 ? 3 : full > .3 ? 1.2 : .3, sky = full < .5 && mud < 8 ? 3 : .6;
            Purchase pick = default;
            void Try(BuyType t, double worth, int n = 0) { var b = new Purchase(t, n); double c = p.Price(b); if (c < 0 || c > p.buttons) return; double s = worth / System.Math.Max(5, c); if (s > top) { top = s; pick = b; } }
            Try(BuyType.NewVane, 400 * sky + value * 40); Try(BuyType.AutoBell, 8000);
            for (int k = 0; k < p.kinds; k++) Try(BuyType.VaneUp, 8 * sky * p.VaneRate(k) * Economy.Kinds[k].Value + 2, k);
            for (int k = 0; k < p.frogs.Count; k++) { double v = value * fetch / p.frogs.Count; Try(BuyType.FrogHop, 10 * v + 3, k); Try(BuyType.FrogStack, 7 * v + 2, k); Try(BuyType.FrogKnack, 9 * v + 40, k); }
            Try(BuyType.NewFrog, 200 + value * fetch * 14); Try(BuyType.NewMate, 600 + value * shoot * 30);
            double w = value * shoot; Try(BuyType.MeCrank, 14 * w + 40); Try(BuyType.MeBoots, 6 * w + 10); Try(BuyType.MeBurst, 5 * w + 10);
            for (int k = 0; k < p.mates.Count; k++) { Try(BuyType.MateRate, 9 * w + 5, k); Try(BuyType.MateCrank, 8 * w + 5, k); Try(BuyType.MateBoots, 5 * w, k); Try(BuyType.MateBurst, 5 * w, k); }
            best = pick; return top > 0;
        }

        /// <summary>Starts in a later place with what the game gives you there.</summary>
        void Skip(int place)
        {
            while (P.place < place)
            {
                while (P.kinds < P.Place.MaxKinds) P.kinds++; while (P.frogs.Count < P.Place.MaxFrogs) P.frogs.Add(new FrogSave { name = Profile.FrogNames[P.frogs.Count % 12], style = P.frogs.Count }); while (P.mates.Count < P.Place.MaxMates) P.mates.Add(new ShooterSave());
                P.buttons = P.Price(new Purchase(BuyType.MoveOn)); P.Buy(new Purchase(BuyType.MoveOn)); for (int k = 0; k < P.kinds; k++) P.met[k] = true;
            }
            g.Arrive();
        }

        void Log()
        {
            if (P.seconds < minute) return;
            minute = System.Math.Floor(P.seconds / 60) * 60 + 60; double now = wall.Elapsed.TotalSeconds, fps = frames / System.Math.Max(.001, now - lastWall); frames = 0; lastWall = now;
            int hop = 0; foreach (var f in P.frogs) hop = Mathf.Max(hop, f.hop); int vane = 0; for (int k = 0; k < P.kinds; k++) vane = Mathf.Max(vane, P.vanes[k]);
            Say($"{P.Place.Name,-12} total {P.total,9:n0}  +{P.total - lastTotal,7:n0}  supply {P.TotalRate,7:0.0}/s  banked {rate,7:0.0}/s  sky {g.Sky.Flying,4}x{g.Sky.Mult}  mud {g.Sky.Landed,3}  buttons {Economy.Short(P.buttons),7}  hop {hop} vane {vane} crank {P.me.crank} boots {P.me.boots}  {fps:0} fps");
            lastTotal = P.total; if (minutes > 0 && P.seconds >= minutes * 60 || P.finished) { Debug.Log("[Pilot] done"); Application.Quit(); }
        }
    }
}
