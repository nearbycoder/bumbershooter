using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Bumbershooter.Dev
{
    /// <summary>
    /// Plays the game by itself, through GameInput like a person: turns its head at human speed, picks busy bits of sky, takes what the frogs
    /// hold up, rings, shops for whatever is holding things up, and moves on. Ships in release builds, starts only when asked:
    ///   -bs-pilot [skill 0..1]  -bs-speed N (fast forward)  -bs-minutes N (stop after N game minutes)  -bs-from place  -bs-blind (draws nothing: faster)  -bs-lazy place (stops shooting there)  -bs-quality 0..2
    ///   or ?pilot=.7&amp;speed=8 in the browser. Skill is aim, quickness, how often it looks in the kit roll and how wisely it spends.
    /// Logs one [Pilot] line per game minute (what got away, what lies about, what held things up), per purchase worth mentioning and per place,
    /// to compare with tools/econsim.sh.
    /// </summary>
    public sealed class Pilot
    {
        readonly Game g; readonly float skill, minutes, lazy; readonly bool quiet;
        readonly int[] ids = new int[24], crowd = new int[64]; readonly Stopwatch wall = Stopwatch.StartNew();
        int target = -1; float retarget, react, hands, look, shop = 14, shopping, buyIn, pressIn, took, wander, travel, stare; Vector2 drift, turn; bool trigger;
        double minute = 60, placeFrom, lastBuy, longestGap, worldly, lived; long lastTotal; int frames, buys, waits, shots; double lastWall; float banked, rate, visit;
        long released, escaped, mine, theirs; string wanted = "";
        readonly double[] held = new double[3], heldHere = new double[3]; double byMe, byThem;               // seconds that fetching, shooting and wind were the thing to wait for, this minute and in this place; drawn brollies folded

        public static void Begin(Game g) { if (Args.Has("pilot")) new Pilot(g, Args.Num("pilot", .7f)); }

        /// <summary>Somebody to hold the controls in a film: do=Dev.Pilot.Play.</summary>
        static void Play() => new Pilot(Game.I, .85f, true);
        /// <summary>Takes the controls. Quiet: only plays, says nothing and never ends the run (SoakDev).</summary>
        internal Pilot(Game g, float skill, bool quiet = false)
        {
            this.g = g; this.skill = Mathf.Clamp01(skill); this.quiet = quiet; Clock.Speed = Mathf.Max(.1f, Args.Num("speed", 1)); minutes = Args.Num("minutes", 0); lazy = Args.Num("lazy", 9);
            GameInput.Override = Think; Events.Banked += (k, n) => banked += n; Events.PlaceChanged += p => { if (P.place > 0 && P.seconds > 0) Arrived(); }; Events.LastOne += () => { Sum("Only one left"); };
            if (Args.Has("blind")) g.Cam.enabled = false; Quality.Auto = false; Quality.Set((int)Args.Num("quality", Quality.Level)); Debug.Log($"[Pilot] skill {skill:0.00} speed x{Clock.Speed:0.#} quality {Quality.Level}");
        }

        Profile P => g.P;
        string Stamp => $"{(int)P.seconds / 60,3}:{(int)P.seconds % 60:00}";
        void Say(string s) { if (!quiet) Debug.Log($"[Pilot] {Stamp}  {s}"); }
        void Sum(string where) => Say($"---- {where}: last place took {(P.seconds - placeFrom) / 60:0.0} min, {buys} buys, {waits} waits over 45 s, longest {longestGap:0} s, total {P.total:n0}, waiting for {Share(heldHere)}");
        static string Share(double[] t) { double all = System.Math.Max(1, t[0] + t[1] + t[2]); return $"frogs {t[0] / all * 100:0}% shots {t[1] / all * 100:0}% wind {t[2] / all * 100:0}%"; }
        void Arrived() { Sum(P.Place.Name); placeFrom = lastBuy = P.seconds; longestGap = 0; buys = waits = 0; target = -1; shop = 4; released = escaped = mine = theirs = 0; System.Array.Clear(heldHere, 0, 3); }

        internal Intent Think()
        {
            if (Clock.First) frames++; float dt = Clock.Beat; var i = new Intent();
            if (g.State == GameState.Title) { if ((travel += Clock.Raw) > .6f) { travel = 0; int from = (int)Args.Num("from", 0); if (from > 0) Skip(from); g.Play(); placeFrom = P.seconds; } return i; }
            if (g.State == GameState.Travelling || g.Paused) return i; if (g.Finale.Running) return StoryDev.Attend(false, false, true);
            rate = Mathf.Lerp(rate, banked / Mathf.Max(dt, 1e-4f), 1 - Mathf.Exp(-dt / 8)); banked = 0; Log(); pressIn -= dt; took += dt;

            if (shopping > 0) { Shop(dt); return i; }
            if ((shop -= dt) < 0 && g.Player.Holding < 0)
            {   // a look in the kit roll now and then: ring first, then spend
                i.Cash = P.StandValue > 0; shopping = 1.6f; buyIn = .9f; visit = 0; shop = Mathf.Lerp(26, 9, skill); trigger = false; return i;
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
            at = default; float best = -2; if (stare > 4) { if ((stare -= Clock.Beat) < 5) stare = 0; return false; }              // gave up on somebody: shoot for a while
            for (int i = 0; i < g.Frogs.Count; i++)
            {
                var f = g.Frogs[i]; if (f.Now is not (Frog.Mode.Present or Frog.Mode.Offer)) continue;
                var to = f.Drawn + Vector3.up * .5f - g.Player.Eye; float score = Vector3.Dot(to.normalized, g.Player.Aim) + (f.Now == Frog.Mode.Present ? 3 : 0); if (score > best) { best = score; at = to + g.Player.Eye; }
            }
            if (best < -1.5f) { stare = 0; return false; }
            if ((stare += Clock.Beat) > 4) stare = 12; return true;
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
            trigger = react < 0 && ready && miss < burst * .75f; i.Fire = trigger && P.place < lazy; if (trigger && P.me.crank < Economy.CrankMax) { react = Mathf.Lerp(.5f, .3f, skill); retarget = Mathf.Min(retarget, .15f); }
            return d / dist;
        }

        // ---------------------------------------------------------------- money

        void Shop(float dt)
        {
            shopping -= dt; visit += dt; buyIn -= dt; if (buyIn > 0) return; if (visit > 9) { shopping = 0; return; }          // nobody stares at a price list for ever
            if (!Choose(out var b)) { buyIn = 9; return; }
            int was = P.place; if (!P.Buy(b)) { buyIn = 9; return; }
            double gap = P.seconds - lastBuy; longestGap = System.Math.Max(longestGap, gap); if (gap > 45) { waits++; Say($"waited {gap:0} s for {b}{(wanted == "" ? "" : ", saving for " + wanted)}"); }
            if (P.total < 400 && buys == 0 && was == 0) Say($"first purchase {b}");
            buys++; lastBuy = P.seconds; buyIn = P.place >= 2 ? .05f : Mathf.Max(.12f, .4f - visit * .06f); shopping = Mathf.Max(shopping, .9f);        // holds the button, or takes the whole basket
            if (b.Type is BuyType.NewVane or BuyType.NewFrog or BuyType.NewMate or BuyType.AutoBell or BuyType.Stir or BuyType.MoveOn) Say($"{b,-9} total {P.total,8:n0}  buttons {Economy.Short(P.buttons)}");
            if (P.place != was) { shopping = 0; if (g.Place.Index != P.place && g.State == GameState.Playing) g.Arrive(); }
        }

        /// <summary>Seconds' worth of banking that lies in the mud.</summary>
        float Mud => (float)(g.Sky.Landed * (double)g.Sky.Bundled / System.Math.Max(.3, rate));

        /// <summary>The same shopper as the pacing simulator (tools/econsim), but looking at the real sky and the real mud.</summary>
        bool Choose(out Purchase best) { wanted = ""; return Shopper.Choose(P, g.Sky.Lost, Mud, g.Sky.Bundled, skill, out best, ref wanted); }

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

        /// <summary>What would help most right now, the way the simulator sees it too.</summary>
        void Weigh(float dt)
        {
            var sky = g.Sky; int by = Mud > 8 ? 0 : sky.Lost > .25f ? 1 : 2; held[by] += dt; heldHere[by] += dt;
            byMe += System.Math.Max(0, sky.Mine - mine) / (double)sky.Bundled; byThem += System.Math.Max(0, sky.Theirs - theirs) / (double)sky.Bundled; mine = sky.Mine; theirs = sky.Theirs;
        }

        void Log()
        {
            worldly += Clock.Dt; lived += Clock.Beat; Weigh(Clock.Beat); if (quiet || !Clock.First || P.seconds < minute) return; var sky = g.Sky;
            minute = System.Math.Floor(P.seconds / 60) * 60 + 60; double now = wall.Elapsed.TotalSeconds, fps = frames / System.Math.Max(.001, now - lastWall), haste = 60 / System.Math.Max(.001, now - lastWall); frames = 0; lastWall = now;
            int hop = 0, stack = 0; foreach (var f in P.frogs) { hop = Mathf.Max(hop, f.hop); stack = Mathf.Max(stack, f.stack); } int vane = 0; for (int k = 0; k < P.kinds; k++) vane = Mathf.Max(vane, P.vanes[k]);
            double shot = P.shots - shots, lost = (sky.Escaped - escaped) / System.Math.Max(1.0, sky.Released - released); int rate1 = 0; foreach (var m in P.mates) rate1 = Mathf.Max(rate1, m.rate);
            Say($"{P.Place.Id,-6} total {P.total,9:n0} +{P.total - lastTotal,7:n0}  wind {P.TotalRate,7:0.0}/s x{sky.Bundled,-5:0.#}  banked {rate,7:0.0}/s  {Share(held),-34} lost {lost * 100,3:0}%  mud {Mud,4:0}s  sky {sky.Flying,4}  me {shot / 60:0.0}/s x {byMe / System.Math.Max(1, shot):0.0}  crew {byThem / 60,4:0.0}/s  ribs {P.puff * 8:0.0}  buttons {Economy.Short(P.buttons),6}  hop {hop} stack {stack} vane {vane} crank {P.me.crank} boots {P.me.boots} burst {P.me.burst} rate {rate1} stir {P.stir}  {fps:0} fps x{haste:0}");
            shots = P.shots; escaped = sky.Escaped; released = sky.Released; byMe = byThem = 0; System.Array.Clear(held, 0, 3);
            lastTotal = P.total; if (minutes > 0 && P.seconds >= minutes * 60 || P.finished || P.OnlyRedLeft) { Debug.Log($"[Pilot] done, slow motion took {100 - 100 * worldly / System.Math.Max(1, lived):0.0}% of the time"); Application.Quit(); }
        }
    }
}
