using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// One frog: fetches on a time budget (metres a second from Economy.HopSpeed), carries a tower on her back, and acts her heart out.
    /// The first half decides where she is, the second half how she looks being there.
    /// </summary>
    public sealed class Frog
    {
        public enum Mode : byte { Rest, Hop, Reach, Yank, Offer, Give, Present, Arrive, Rev, Lap, Pet }
        enum Goal : byte { Pad, Brolly, Home, Player }
        enum Act : byte { None, Tilt, Yawn, Croak, EyeLick, Turn, Shake, Nap, Stretch }

        public const float Mach1 = 343, Blur = 25, Web = 600;       // metres a second: streaks begin, sound gives up, she never seems to leave
        const float TongueReach = 1.3f, Big = 1.22f;

        public readonly int Index; public readonly FrogSave Save; public readonly FrogStyle Style; public FrogRig Rig { get; private set; }
        readonly Frogs all; readonly Transform pad; Jelly padDip;

        public Mode Now { get; private set; } = Mode.Rest;
        /// <summary>Metres a second. The very first errand of a game is done with all the eagerness of a new job, so you meet her soon.</summary>
        public float Speed => (float)Economy.HopSpeed(Save.hop) * (G.P.total == 0 ? 1.8f : 1);
        public int Room => Economy.StackSize(Save.stack);

        Goal goal; Vector3 pos, from, to, dest; float t, dur, height, wait, stillFor;
        int claim = -1; Vector3 target; float spare, wakeIn;         // what is left of this frame's budget, and of this moment's streaks
        int bounces;                                                 // entrance hops left

        // the haul, bottom first
        public const int MaxHaul = 12;
        readonly Picked[] haul = new Picked[MaxHaul]; readonly float[] flip = new float[MaxHaul]; readonly Vector3[] flipFrom = new Vector3[MaxHaul]; public int Carried { get; private set; }
        int gift = -1;                                               // slot of a brolly nobody has ever held before

        public Frog(Frogs all, int index, FrogSave save)
        {
            this.all = all; Index = index; Save = save; Style = FrogStyle.All[save.style % Cast.FrogStyles];
            Dress(); pad = Models.Spawn("lilypad", null, Layout.FrogRest(index), index * 73, (.86f + Style.Size * .14f) * Big); Herd.Take(pad, wades: true);
            pos = from = to = Rest; yaw = RestYaw; nextBlink = Random.value * 3; nextAct = 2 + Random.value * 6; drawn = pos;
        }
        /// <summary>Puts her together, and again when a new name turns out to come with a costume.</summary>
        public void Dress()
        {
            int c = Is("Prince") ? 1 : Is("Tiny") ? 2 : Is("Disco") ? 3 : 0; if (Rig != null && c == costume) return;
            if (Rig != null) { Rig.Destroy(); Fx.Confetti(pos + Vector3.up * .6f, 30); joy = 1; }
            costume = c; int style = Save.style % Cast.FrogStyles; Rig = new FrogRig(style, Style.Size * Big * (c == 2 ? 1.7f : 1), c == 1 ? 11 : style);
        }
        int costume;
        public void Destroy() { Drop(); Rig.Destroy(); Object.Destroy(pad.gameObject); }

        public bool Is(string name) => string.Equals(Save.name, name, System.StringComparison.OrdinalIgnoreCase);
        Vector3 Rest => Layout.FrogRest(Index) + Vector3.up * PadTop;
        float PadTop => .06f + Mathf.Sin(Clock.Now * 1.1f + Index * 2.1f) * .012f + padDip.X;
        static Game G => Game.I;

        // ================================================================ where she is

        /// <summary>Spends dt seconds of fetching. At silly speeds one call holds many stops, or several whole trips.</summary>
        public void Run(float dt)
        {
            wakeIn = Mathf.Max(0, wakeIn - dt);
            for (int guard = 0; dt > 0 && guard < 96; guard++)
                switch (Now)
                {
                    case Mode.Rest:
                        if (wait > 0) { float w = Mathf.Min(wait, dt); wait -= w; dt -= w; break; }
                        spare = dt; if (!Work()) { wait = .06f; stillFor += dt; dt = 0; }
                        break;
                    case Mode.Hop: case Mode.Arrive:
                        if (Spend(ref dt)) { pos = to; spare = dt; Land(); }
                        break;
                    case Mode.Reach:
                        if (Spend(ref dt)) Take();
                        break;
                    case Mode.Yank:
                        if (Spend(ref dt)) { Now = Mode.Rest; wait = 0; }
                        break;
                    case Mode.Give:
                        if (!Spend(ref dt)) break;
                        if (Carried > 0) { Toss(); Begin(Mode.Give, giveStep); } else { Now = Mode.Rest; wait = Save.knack ? 0 : .12f; }
                        break;
                    case Mode.Rev:
                        if (Spend(ref dt)) { Begin(Mode.Lap, .62f); hatLost = 1.25f; all.Lap(this, pos); }
                        break;
                    case Mode.Lap:
                        if (Spend(ref dt)) { Now = Mode.Rest; wait = .9f; pos = Rest; crouch.V -= 5; skid = 1; padDip.V -= 1.4f; G.Place.Ripple(pos, .8f); Fx.Splash(pos + Vector3.right * .5f, .8f); }
                        break;
                    case Mode.Pet:
                        if (Spend(ref dt)) { Now = before; if (before == Mode.Hop) Now = Mode.Rest; }
                        break;
                    default: dt = 0; break;                          // Offer and Present wait for you
                }
        }
        Mode before;
        void Begin(Mode m, float seconds) { Now = m; t = 0; dur = Mathf.Max(1e-5f, seconds); }
        bool Spend(ref float dt) { float left = dur - t; if (dt < left) { t += dt; dt = 0; return false; } dt -= left; t = dur; return true; }

        /// <summary>Decides the next errand from a standstill. False when there is nothing to do.</summary>
        bool Work()
        {
            if (revDue) { if (Carried == 0) { revDue = false; Begin(Mode.Rev, .95f); Sfx.At("crank", pos, .7f, 1.5f); return true; } }
            if (gift >= 0 && all.MayPresent(this)) { goal = Goal.Player; return HopTo(all.PresentSpot()); }
            if (Carried < Room && Claim())
            {
                if (stillFor > .4f) { wait = Mathf.Min(.2f, 1.2f / Speed); stillFor = 0; crouch.V -= 3; act = Act.None; Now = Mode.Rest; return true; }   // ears up first
                stillFor = 0; goal = Goal.Brolly; var d = Flat(target - pos); float far = d.magnitude;
                return far <= TongueReach + .25f ? Reach() : HopTo(target - d / far * TongueReach);
            }
            if (Carried > 0 && gift < 0) { goal = Goal.Home; return HopTo(Home); }
            if (Flat(pos - Rest).sqrMagnitude > .01f) { goal = Goal.Pad; return HopTo(Rest); }
            return false;
        }

        /// <summary>Holds on to the nearest unclaimed brolly if it is worth the detour with what she already carries.</summary>
        bool Claim()
        {
            if (claim >= 0) return true;
            if (!G.Sky.ClaimNearest(pos, out claim, out target)) { claim = -1; return false; }
            if (Carried > 0)
            {
                float there = Flat(target - pos).magnitude, back = Flat(Home - target).magnitude, now = Flat(Home - pos).magnitude;
                if (there + back - now > 16 + Speed) { G.Sky.Unclaim(claim); claim = -1; return false; }
            }
            return true;
        }

        /// <summary>With the knack she only needs to come within slinging distance, and later she never leaves her pad for longer than a blink.</summary>
        Vector3 Home
        {
            get
            {
                if (!Save.knack || Speed > Web) return Rest;
                var d = Flat(pos - Layout.Stand); if (d.sqrMagnitude < 4) return pos;
                d = d.normalized; var side = new Vector3(d.z, 0, -d.x); return Layout.Stand + d * 1.9f + side * (((Index % 5) - 2) * .45f);
            }
        }

        bool HopTo(Vector3 where) { dest = where; Now = Mode.Hop; NextHop(); return true; }
        void NextHop()
        {
            var aim = BrollyPlots.Route(G.P.place, pos, dest); bool last = aim == dest; aim.y = last ? dest.y : -.03f;
            float v = Speed, far = Flat(aim - pos).magnitude, nice = 1.6f * Mathf.Pow(v / 2.2f, .58f);
            int n = Mathf.Max(1, Mathf.RoundToInt(far / nice)); float len = far / n;
            from = pos; to = n == 1 ? aim : pos + (aim - pos) / n; if (n > 1) to.y = -.03f;
            height = Mathf.Min(len * .27f, v > 60 ? .45f : 1.5f) + (v < 25 ? .12f : 0);
            Begin(Mode.Hop, Mathf.Max(len / v, v < 8 ? .3f : 0)); lead = Random.value < .5f ? -1 : 1;
            if (v < 60) Sfx.At("hop", pos, .55f, Style.Voice * Random.Range(.95f, 1.05f));
            if (v < Blur || wakeIn > .25f) return;                     // in the web she takes more trips than anybody could tell apart
            if (v > Web) { height = .8f + len * .045f; wakeIn += 1 / 45f; }
            all.Leg(this, from, to, height, Clock.Now - spare, dur);
        }

        void Land()
        {
            float v = Speed; crouch.V -= Now == Mode.Arrive ? 6.5f : Mathf.Lerp(2.6f, 4.5f, Mathf.InverseLerp(2, 30, v)); stack.V -= 1.4f;
            bool onPad = Flat(pos - Rest).sqrMagnitude < .05f;
            if (onPad) { padDip.V -= .9f; G.Place.Ripple(pos, .5f); if (v < 60) Sfx.At("land", pos, .5f, Style.Voice); }
            else if (all.MaySpray(v)) { Fx.Splash(pos, Now == Mode.Arrive ? 3 : .42f); G.Place.Ripple(pos, Now == Mode.Arrive ? 1 : .45f); if (v < 60) Sfx.At(Now == Mode.Arrive ? "splash_l" : "land", pos, .6f, Style.Voice); }

            if (Now == Mode.Arrive) { if (--bounces > 0) EntranceHop(); else { Now = Mode.Rest; wait = 1.1f; Begin(Act.Croak); Fx.Ring(pos, 2.2f); G.Place.Ripple(pos, 1); } return; }
            if (goal == Goal.Player) { dest = all.PresentSpot(); if (Flat(dest - pos).magnitude < .7f) { Now = Mode.Present; t = 0; Sfx.At("ribbit", pos, 1, Style.Voice); } else NextHop(); return; }
            if (goal == Goal.Pad && !onPad && (revDue || Carried < Room && Claim())) { Now = Mode.Rest; wait = 0; return; }
            if (goal == Goal.Home && Carried < Room && Flat(dest - pos).sqrMagnitude > 4 && Claim()) { Now = Mode.Rest; wait = 0; return; }
            if (Flat(dest - pos).sqrMagnitude > .02f) { NextHop(); return; }

            if (goal == Goal.Brolly) Reach();
            else if (goal == Goal.Home)
            {
                if (v > Blur) skid = 1;
                if (Save.knack) { giveStep = Mathf.Min(.1f, 4 / v) / Mathf.Max(1, Carried); Begin(Mode.Give, giveStep); }
                else { Now = Mode.Offer; offeredAt = Clock.Now; Sfx.At("ribbit", pos, .8f, Style.Voice); }
            }
            else { Now = Mode.Rest; wait = 0; if (Random.value < .4f) Begin(Act.Shake); }
        }
        float giveStep, offeredAt;

        bool Reach()
        {
            float grab = GrabTime; Begin(Mode.Reach, grab * .42f);
            if (grab > .05f) Sfx.At("tongue", pos, .8f, Style.Voice); return true;
        }

        float GrabTime => Mathf.Min(.6f, 2 / Speed);

        void Take()
        {
            float grab = GrabTime; var got = claim >= 0 ? G.Sky.Take(claim) : default; claim = -1;
            Begin(Mode.Yank, grab * .58f); if (got.Count <= 0) return;
            int s = Carried++; haul[s] = got; flipFrom[s] = target + Vector3.up * .25f; flip[s] = grab > .05f ? 0 : 1;
            if (all.MaySpray(Speed)) { Fx.Splash(target, .4f); G.Place.Ripple(target, .35f); }
            if (Speed > Blur && Speed < Web) Fx.Streak(pos + Vector3.up * .3f, flipFrom[s], TonguePink, .05f, .12f);
            if (!G.P.met[got.Kind] && all.FirstToBring(got.Kind)) gift = s;
        }
        static readonly Color TonguePink = new Color(1, .45f, .55f);

        /// <summary>Top brolly off the back, into the Stand.</summary>
        void Toss()
        {
            int s = --Carried; G.Stand.Throw(haul[s].Kind, haul[s].Count, Speed > Web ? pos + Vector3.up * .6f : SlotAt(s)); arm = 1; crouch.V += 1.6f;
            if (gift == s) gift = -1;
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0, v.z);
        void Drop() { if (claim >= 0) G.Sky.Unclaim(claim); claim = -1; }

        // ---------------------------------------------------------------- things that happen to her

        /// <summary>First appearance: three big bounces in from the horizon.</summary>
        public void Enter()
        {
            pos = new Vector3(6, 0, 38); bounces = 3; Now = Mode.Arrive; EntranceHop(); drawn = pos; yaw = 190;
        }
        void EntranceHop()
        {
            from = pos; to = bounces == 3 ? new Vector3(3.2f, -.03f, 20) : bounces == 2 ? new Vector3(.6f, -.03f, 9.5f) : Rest;
            height = bounces == 3 ? 7.5f : bounces == 2 ? 4.6f : 2.8f; Begin(Mode.Arrive, bounces == 3 ? 1.25f : bounces == 2 ? 1 : .8f); Sfx.At("hop", pos, 1, .7f);
        }

        /// <summary>You bought her something.</summary>
        public void Treat(BuyType what)
        {
            joy = 1; crouch.V += 2.5f; Fx.Ring(pos + Vector3.up * .1f, 1.1f, Style.Skin);
            if (what == BuyType.FrogKnack && Now == Mode.Offer) Give(.35f, .075f);
            if (what == BuyType.FrogHop && Economy.HopSpeed(Save.hop - 1) < Mach1 && Speed >= Mach1) revDue = true;
        }
        bool revDue;
        public void Cheer(float delay) { if (joy <= 0) joy = -delay - .01f; }

        public bool CanPet => Now is Mode.Rest or Mode.Offer or Mode.Present || Speed > Web && Now is not (Mode.Arrive or Mode.Rev or Mode.Lap);
        public void Stroke()
        {
            before = Now is Mode.Offer or Mode.Present ? Now : Mode.Rest; if (before == Mode.Rest) { Drop(); if (Speed > Web) pos = Rest; }
            Begin(Mode.Pet, 1.15f); crouch.V -= 4.5f; act = Act.None; hearts = 3; heartIn = .1f;
        }
        int hearts; float heartIn;

        /// <summary>Lets go of the haul: one leaps after the other into the Stand.</summary>
        public void Give(float delay, float step) { giveStep = step; Begin(Mode.Give, delay + .05f); }

        /// <summary>They leave her, all of them.</summary>
        internal void Release(System.Action<int, Vector3, float> to)
        {
            if (Carried == 0 && claim < 0) return; for (int i = 0; i < Carried; i++) to(haul[i].Kind, SlotAt(i), Economy.Kinds[haul[i].Kind].Size * .82f); if (gift >= 0) all.Forget(Gift); Carried = 0; gift = -1; before = Mode.Rest; Drop(); if (goal != Goal.Pad && Now == Mode.Hop) { goal = Goal.Pad; dest = Rest; } if (Now is Mode.Offer or Mode.Present or Mode.Give or Mode.Reach) { Now = Mode.Rest; wait = 1.2f; }
        }

        /// <summary>Hands over the one nobody has met. She keeps the rest.</summary>
        public Picked HandOver()
        {
            var g = haul[gift]; for (int i = gift; i < Carried - 1; i++) { haul[i] = haul[i + 1]; flip[i] = flip[i + 1]; flipFrom[i] = flipFrom[i + 1]; }
            Carried--; gift = -1; joy = 1; Now = Mode.Rest; wait = .7f; return g;
        }
        public int Gift => gift >= 0 ? haul[gift].Kind : -1;

        // ================================================================ how she looks

        float yaw, nextBlink, blink, nextAct, actT, side, arm, joy, skid, lead = 1, hatLost, gazeFor, smug, awe; Act act; Vector3 drawn, gaze; int watching = -1;
        Jelly crouch, stack; Vector3 hatVel, tongueEnd;
        public Vector3 Drawn => drawn;
        bool Grounded => Now != Mode.Hop && Now != Mode.Arrive;
        float RestYaw { get { var d = G.Player.Pos - Layout.FrogRest(Index); return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + Mathf.Sin(Index * 5.3f) * 14 + 8; } }

        void Begin(Act a) { act = a; actT = 0; side = Random.value < .5f ? -1 : 1; }
        static float Bump(float u, float rise = .25f) => Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Min(u, 1 - u) / rise));
        float Length(Act a) => a switch { Act.Tilt => 1.5f, Act.Yawn => 2.3f, Act.Croak => .95f, Act.EyeLick => 1.5f, Act.Turn => .5f, Act.Shake => .6f, Act.Nap => 9, Act.Stretch => 1.8f, _ => 0 };

        /// <summary>Poses the rig for this frame. Returns where the path of this frame ended, for the streaks.</summary>
        public void Pose(float dt)
        {
            var r = Rig; float v = Speed, n = Clock.Now; var me = G.Player.Pos + Vector3.up * 1.5f; var camera = G.Cam.transform.position; if (Dev.Capture.FreeCam) me = camera;
            float squash = 1, smear = 1, pitch = 0, roll = 0, legs = 0, arms = 0, jaw = 0, shut = 0, shutL = -1, throat = 0, turnTo = yaw, turnSpeed = 10; var at = pos; bool tongue = false; r.TongueCurl = .1f;
            bool web = v > Web && Now is not (Mode.Arrive or Mode.Rev or Mode.Lap or Mode.Present) && gift < 0;

            // ---- the body follows the errand
            if (!Grounded && !web)
            {
                float u = Mathf.Clamp01(t / dur), ground = Now == Mode.Arrive ? .12f : Mathf.Lerp(.36f, .05f, Mathf.InverseLerp(2, 40, v)); var d = Flat(to - from); float len = Mathf.Max(.01f, d.magnitude);
                turnTo = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; turnSpeed = 14 + v;
                if (u < ground)
                {   // gather: down, a little back, eyes on the spot
                    float k = u / ground; at = from; float down = Mathf.SmoothStep(0, 1, k / .75f), up = Mathf.Clamp01((k - .8f) / .2f);
                    squash = 1 - .34f * down * (1 - up) + .2f * up; pitch = -10 * down * (1 - up) - 24 * up; legs = up * .55f; arms = -.4f * down;
                }
                else
                {   // fly: kick, trail the legs, reach for the water
                    float a = (u - ground) / (1 - ground), slope = height * 4 * (1 - 2 * a) / len;
                    at = Vector3.Lerp(from, to, a) + Vector3.up * (4 * height * a * (1 - a));
                    squash = 1 - .1f * Mathf.Sin(a * Mathf.PI); smear = 1 + Mathf.Sin(Mathf.Min(1, a * 1.5f) * Mathf.PI) * Mathf.Lerp(.2f, .6f, v / 40);
                    pitch = -Mathf.Atan(slope) * Mathf.Rad2Deg * .85f; legs = a < .12f ? .55f + a / .12f * .45f : 1 - Mathf.SmoothStep(0, 1, (a - .58f) / .34f); arms = a < .55f ? -1 : Mathf.Lerp(-1, .28f, (a - .55f) / .35f);
                    roll = lead * 5 * Mathf.Sin(a * Mathf.PI);
                    if (v > Blur) { legs = 1; arms = -1; smear = Mathf.Min(3.2f, 1.5f + v / 90); squash = .82f; pitch *= .4f; }
                }
                if (v > 12) jaw = .3f + .2f * Mathf.Sin(n * 40);
            }
            else if (Now == Mode.Reach || Now == Mode.Yank)
            {
                var d = Flat(target - pos); turnTo = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; turnSpeed = 30; tongue = true; jaw = 1;
                float u = t / dur;
                if (Now == Mode.Reach) { r.Tongue = 1 - Mathf.Pow(1 - Mathf.Min(1, u * 1.7f), 3); r.TongueTip = target + Vector3.up * .35f; squash = 1 - .18f * Mathf.Sin(Mathf.Min(1, u * 1.7f) * 1.57f); pitch = 11 * Mathf.Min(1, u * 2) - 14 * Mathf.Max(0, u * 2 - 1); r.TongueCurl = .25f * Mathf.Max(0, 1 - u * 2); }
                else
                {   // it sticks, she throws her head back, it flies, she lets go
                    pitch = Mathf.Lerp(-3, -24, Mathf.SmoothStep(0, 1, u * 2.4f)) + 20 * Mathf.Max(0, u * 2 - 1); squash = Mathf.Lerp(.84f, 1.18f, Mathf.Min(1, u * 1.8f)); arms = -.5f * u; legs = .3f * Bump(u);
                    if (Carried > 0 && flip[Carried - 1] < .45f) tongueEnd = Flying(Carried - 1); r.TongueTip = tongueEnd; r.Tongue = Mathf.Clamp01((1 - u) * 1.9f); r.TongueCurl = .12f;
                }
            }
            else if (Now == Mode.Offer || Now == Mode.Present || Now == Mode.Give)
            {   // proud: up tall, haul over the head, eyes on you, and an impatient bounce now and then
                var d = Flat((Now == Mode.Give ? Layout.Stand : me) - pos); turnTo = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; turnSpeed = Now == Mode.Give ? 24 : 7;
                arms = Now == Mode.Give && Save.knack ? arm : 1; squash = 1.07f + Mathf.Sin(n * 3 + Index) * .015f; pitch = -5;
                bool show = Now == Mode.Present; if (show && (t += dt) <= dt) leap = LeapIntoView(me, d.magnitude);
                float air = show ? .44f + .13f * leap : .46f, every = show ? air + .7f : 2.9f + Style.Sleepy, past = Mathf.Repeat(show ? t : n - offeredAt + 1.2f, every), k = past / air;
                if (Now != Mode.Give && k < 1)
                {
                    float up = Mathf.Sin(k * Mathf.PI); at.y += (show ? leap : .26f) * 4 * k * (1 - k); legs = (show ? .9f : .35f) * up; squash *= 1 + .1f * Mathf.Cos(k * Mathf.PI * 2);
                    if (past + dt >= air) { crouch.V -= show ? 3.4f : 2.2f; stack.V -= 2; G.Place.Ripple(at, show ? .7f : .3f); if (show) { Fx.Splash(pos, .5f); Sfx.At("land", pos, .8f, Style.Voice); } }
                }
                else if (show) { squash -= .22f * Mathf.InverseLerp(every - .16f, every, past); if (past + dt >= every) leap = LeapIntoView(me, d.magnitude); }      // gathers herself for the next one
                if (Now == Mode.Present && Flat(all.PresentSpot() - pos).magnitude > 4) { goal = Goal.Player; HopTo(all.PresentSpot()); }
            }
            else if (Now == Mode.Rev)
            {   // running on the spot faster and faster, then gone
                float u = t / dur; turnTo = -66; turnSpeed = 16; roll = Mathf.Sin(n * 70) * 5 * u; squash = 1 - .3f * u + Mathf.Sin(n * 55) * .05f; pitch = -14 * u; legs = .35f + .35f * Mathf.Sin(n * (30 + 60 * u)); arms = -u; shut = .35f * u; jaw = .12f;
                at.x += Mathf.Sin(n * 90) * .025f * u; padDip.V -= dt * 2.5f * u;
                if (Random.value < dt * 40 * u) Fx.Puff(pos + new Vector3(.4f, .1f, Random.Range(-.2f, .2f)), new Vector3(5, 1.6f, Random.Range(-1, 1f)), new Color(.9f, .97f, 1), .6f, 3);
                Sfx.Hold("wind_rise", .5f * u, .8f + u);
            }
            else if (Now == Mode.Lap) { at.y -= 6; turnTo = -66; }                                            // not here. Only her hat is
            else if (Now == Mode.Pet)
            {
                float u = t / dur, k = Bump(u, .18f); shut = k; squash = 1 - .2f * k + Mathf.Sin(u * 34) * .035f * k; roll = Mathf.Sin(u * 12) * 5 * k; throat = k * (.45f + .2f * Mathf.Sin(u * 60)); jaw = .18f * k;
                var d = Flat(me - pos); turnTo = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; turnSpeed = 9; if (before != Mode.Rest) arms = 1;
                if (hearts > 0 && (heartIn -= dt) < 0) { heartIn = .24f; hearts--; Fx.Heart(r.Crown + new Vector3(Random.Range(-.25f, .25f), .15f, 0)); Sfx.At("heart", pos, .7f, 1 + (3 - hearts) * .12f); }
            }
            else
            {   // at home: breathe, be nosy, be silly
                if (web) at = Rest;
                turnTo = RestYaw; turnSpeed = 5; squash = 1 + Mathf.Sin(n * (1.7f + Style.Bouncy * .5f) + Index) * .022f; throat = Mathf.Max(0, Mathf.Sin(n * 2.6f + Index * 1.7f)) * .22f;
                if (Is("Boing")) { float k = Mathf.Abs(Mathf.Sin(n * 5)); at.y += k * .5f; squash += (k - .4f) * .25f; legs = k * .4f; }
                if (Frogs.Watch is Vector3 red) { var d = Flat(red - pos); turnTo = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; turnSpeed = 3; act = Act.None; nextAct = 2; pitch = -8; }
                else if (act == Act.None && (nextAct -= dt) < 0) PickAct();
                if (act != Act.None) Perform(dt, ref turnTo, ref at, ref squash, ref pitch, ref roll, ref legs, ref arms, ref jaw, ref shut, ref shutL, ref throat, ref tongue);
            }

            if (web)
            {   // gone and back before you blinked. She would like you to notice that
                bool busy = Now != Mode.Rest || wait <= 0; smug = Mathf.MoveTowards(smug, busy || stillFor < .4f ? 1 : 0, dt * 4);
                shut = Mathf.Max(shut, .42f * smug); pitch -= 7 * smug; throat += .2f * smug; at.x += Mathf.Sin(n * 80 + Index) * .012f * smug; squash += Mathf.Sin(n * 43) * .012f * smug;
            }
            if (joy < 0) joy = Mathf.Min(0, joy + dt) == 0 ? 1 : joy + dt;
            else if (joy > 0) { joy = Mathf.Max(0, joy - dt * 2.1f); if (Grounded) { float k = 1 - joy; at.y += Mathf.Sin(Mathf.Clamp01(k * 1.1f) * Mathf.PI) * .5f; legs = Mathf.Max(legs, Bump(k, .3f) * .7f); arms = Mathf.Max(arms, Bump(k)); squash *= 1 + .16f * Mathf.Cos(k * 9) * joy; if (joy == 0) { crouch.V -= 4; padDip.V -= .7f; } } }
            if (skid > 0) { skid = Mathf.Max(0, skid - dt * 2.6f); pitch -= 22 * skid * skid; }
            arm = Mathf.Max(0, arm - dt * 5);

            // ---- face
            if ((nextBlink -= dt) < 0) { blink = 1; nextBlink = Random.value < .22f ? .16f : Random.Range(1.4f, 5.5f); }
            blink = Mathf.Max(0, blink - dt * 6.5f); Look(dt, me);
            bool amazed = Frogs.Watch != null || joy > 0 || Now is Mode.Reach or Mode.Yank or Mode.Arrive || Now == Mode.Rest && claim >= 0 || !Grounded && v > 12, keen = Now is Mode.Present or Mode.Offer || (me - at).sqrMagnitude < 12;
            awe = Mathf.MoveTowards(awe, amazed ? 1 : keen ? .55f : 0, dt * 7); float closed = Mathf.Max(shut, Mathf.Sin(Mathf.Clamp01(blink) * Mathf.PI)), lids = closed - awe * Mathf.Clamp01(1 - closed * 3);

            // ---- put it on
            crouch.Step(0, 260, 13, dt); padDip.Step(0, 90, 7, dt);
            if (web || !Grounded && v > 200) yaw = turnTo; else yaw = Mathf.LerpAngle(yaw, turnTo, 1 - Mathf.Exp(-turnSpeed * dt));
            r.Pos = drawn = at; r.Yaw = yaw; r.Pitch = pitch; r.Roll = roll; r.Squash = Mathf.Clamp(squash + crouch.X * .5f, .42f, 1.55f); r.Smear = smear; r.Legs = legs; r.Arms = arms; r.Jaw = Mathf.Max(jaw, throat * .2f);
            r.ShutL = Mathf.Max(lids, shutL); r.ShutR = lids; r.Throat = throat * Mathf.Clamp01(1.3f - jaw * 1.6f); r.Gaze = gaze;
            if (!tongue)
            {   // flaps behind her like a scarf once she is quick enough
                bool flag = !Grounded && !web && v > 30 && Now != Mode.Arrive; r.Tongue = Mathf.MoveTowards(r.Tongue, flag ? 1 : 0, dt * 8);
                if (flag) { r.TongueTip = r.Mouth + r.Rotation * new Vector3(.25f * Mathf.Sin(n * 31), .12f + .1f * Mathf.Sin(n * 47), -.75f); r.TongueCurl = .25f * Mathf.Sin(n * 38); }
                else r.TongueTip = r.Mouth + r.Rotation * new Vector3(0, .04f, .4f);                     // the rest of it comes home with her
            }
            if (Is("Disco")) r.Paint(Color.HSVToRGB(Mathf.Repeat(n * .35f, 1), .62f, 1), Color.HSVToRGB(Mathf.Repeat(n * .35f + .5f, 1), .25f, 1), Color.HSVToRGB(Mathf.Repeat(n * .35f + .33f, 1), .8f, .9f));
            r.Apply(dt); LoseHat(dt);
            pad.position = Layout.FrogRest(Index) + Vector3.up * (PadTop - .012f); pad.rotation = Quaternion.Euler(padDip.X * 60, Index * 73, Mathf.Sin(n * .9f + Index) * 1.2f);
            Tower(dt);
        }

        /// <summary>Breaking the sound barrier leaves the hat behind. It hangs there, thinks about it, and drops back on her head.</summary>
        void LoseHat(float dt)
        {
            if (hatLost <= 0) { Rig.HatLoose = false; return; }
            if (!Rig.HatLoose) { Rig.HatLoose = true; Rig.Hat.position = Rest + Vector3.up * (.62f * Rig.Size); hatVel = new Vector3(0, 1.1f, 0); }
            hatLost -= dt; hatVel.y -= 1.8f * dt; Rig.Hat.position += hatVel * dt; Rig.Hat.Rotate(0, 420 * dt, 0);
            if (hatLost < .25f) Rig.Hat.position = Vector3.Lerp(Rig.Hat.position, Rig.Crown, 1 - Mathf.Exp(-16 * dt));
            if (hatLost <= 0) { crouch.V -= 1.5f; blink = 1; }
        }

        void PickAct()
        {
            nextAct = Random.Range(2.5f, 7f) / (.6f + Style.Bouncy * .5f);
            float nap = stillFor > 14 ? Style.Sleepy * 1.6f : 0, sum = nap + Style.Curious + Style.Sleepy * .6f + Style.Chatty + .35f + Style.Bouncy * .7f + .3f, x = Random.value * sum;
            if ((x -= nap) < 0) Begin(Act.Nap); else if ((x -= Style.Curious) < 0) Begin(Act.Tilt); else if ((x -= Style.Sleepy * .6f) < 0) Begin(Act.Yawn); else if ((x -= Style.Chatty) < 0) Begin(Act.Croak);
            else if ((x -= .35f) < 0) Begin(Act.EyeLick); else if ((x -= Style.Bouncy * .7f) < 0) Begin(Act.Turn); else Begin(Act.Stretch);
        }
        /// <summary>Plays one of her little habits by number (staging).</summary>
        public void Do(int a) { Begin((Act)a); nextAct = 4; }

        void Perform(float dt, ref float turnTo, ref Vector3 at, ref float squash, ref float pitch, ref float roll, ref float legs, ref float arms, ref float jaw, ref float shut, ref float shutL, ref float throat, ref bool tongue)
        {
            float was = actT, u = (actT += dt) / Length(act); if (u >= 1) { act = Act.None; return; }
            bool At(float s) => was < s && actT >= s;
            switch (act)
            {
                case Act.Tilt: roll += 17 * side * Bump(u, .16f); turnTo += side * 8; break;
                case Act.Yawn: { float k = Bump(u, .34f); jaw = k * 1.15f; shut = k; squash += .12f * k - .1f * Bump(Mathf.Clamp01((u - .72f) / .28f), .5f); pitch -= 16 * k; arms = .35f * k; throat = .35f * k; if (At(.35f)) Sfx.At("ribbit", pos, .5f, Style.Voice * .5f); break; }
                case Act.Croak:
                    { float k = Bump(Mathf.Repeat(u * 2, 1), .3f); throat = k * 1.25f; jaw = .22f * k; squash += .05f * k; pitch -= 6 * k; if (At(.08f) || At(.55f)) Croak(); break; }
                case Act.EyeLick:
                    {   // frogs really do this
                        float k = Bump(u, .3f); tongue = k > .02f; Rig.Tongue = k; var eye = Rig.EyeL; var cheek = Rig.Rotation * new Vector3(Mathf.Sin(u * 22) * .05f, .045f, .13f); Rig.TongueTip = eye + cheek * Rig.Size; Rig.TongueCurl = -.35f; jaw = .45f * k; shutL = Mathf.SmoothStep(-1, 1, (k - .6f) * 3); roll += 7 * k; break;
                    }
                case Act.Turn: at.y += Mathf.Sin(u * Mathf.PI) * .2f; legs = Bump(u) * .4f; turnTo += side * 34; nextAct = Mathf.Min(nextAct, 1.6f); if (u + dt / Length(act) >= 1) { crouch.V -= 3; padDip.V -= .5f; G.Place.Ripple(pos, .3f); Sfx.At("land", pos, .25f, Style.Voice); } break;
                case Act.Shake: roll += Mathf.Sin(actT * 80) * 13 * Bump(u); shut = Bump(u); if (At(.1f)) Fx.Puff(pos + Vector3.up * .4f, Vector3.up * 1.5f, new Color(.85f, .95f, 1), .4f, 6); break;
                case Act.Nap: { float k = Bump(u, .1f); shut = k; pitch += 9 * k + Mathf.Sin(actT * 1.4f) * 3 * k; squash -= .1f * k - .03f * Mathf.Sin(actT * 1.4f); throat = .15f + .15f * Mathf.Sin(actT * 1.4f); break; }
                case Act.Stretch: { float k = Bump(u, .4f); arms = k; squash += .2f * k; legs = .15f * k; shut = k * .8f; break; }
            }
        }
        void Croak()
        {
            if (Is("Nan")) Sfx.Mumble(1, (char)('a' + Random.Range(0, 26)));
            else Sfx.At("ribbit", pos, .7f, Style.Voice * Random.Range(.94f, 1.06f));
        }

        /// <summary>Eyes: the Red One first, then the job, then you if you are close, else whatever brolly is blowing over.</summary>
        void Look(float dt, Vector3 me)
        {
            if (Frogs.Watch is Vector3 red) { gaze = red; watching = -1; return; }
            if (claim >= 0 && Now != Mode.Offer) { gaze = target; return; }
            float near = (me - drawn).sqrMagnitude;
            if (Now is Mode.Offer or Mode.Present or Mode.Pet || near < 9) { gaze = me; return; }
            if (!Grounded) { gaze = to; return; }
            if ((gazeFor -= dt) < 0)
            {
                gazeFor = Random.Range(1.2f, 3.5f); watching = -1;
                if (Random.value < .3f) gaze = me;
                else if (G.Sky.Aim(Rig.Crown, (Vector3.up * .8f + Quaternion.Euler(0, yaw + Random.Range(-40, 40f), 0) * Vector3.forward).normalized, 9, 1, seen) > 0) watching = seen[0];
                else gaze = drawn + Quaternion.Euler(-Random.Range(0, 25f), yaw + Random.Range(-45, 45f), 0) * Vector3.forward * 10 + Vector3.up * .5f;
            }
            if (watching >= 0) { if (G.Sky.Alive(watching)) gaze = G.Sky.PosOf(watching); else { watching = -1; gazeFor = .4f; } }
        }
        static readonly int[] seen = new int[1];

        // ---------------------------------------------------------------- the tower on her back

        const float Layer = .125f, Tallest = .95f;                   // a brolly, and the highest she can hold a haul up without falling over
        float Thick => Mathf.Min(Layer, Tallest / Mathf.Max(1, Carried));
        readonly Vector2[] off = new Vector2[MaxHaul], vel = new Vector2[MaxHaul]; Vector3 anchor, anchorVel; float hold;

        Vector3 SlotAt(int i) { var o = off[i]; return anchor + new Vector3(o.x, (i + .5f) * Thick * Mathf.Clamp(1 + stack.X * .5f, .55f, 1.5f), o.y); }

        /// <summary>Each brolly hangs on to the one below by a spring, so the top arrives last and overshoots most.</summary>
        void Tower(float dt)
        {
            hold = Mathf.MoveTowards(hold, Now is Mode.Offer or Mode.Present || Now == Mode.Pet && before != Mode.Rest || Now == Mode.Give && !Save.knack ? 1 : 0, dt * 6);
            var want = Vector3.Lerp(Rig.Back, Rig.Crown + Vector3.up * (.16f * Rig.Size), Mathf.SmoothStep(0, 1, hold));
            var was = anchorVel; anchorVel = dt > 0 ? Vector3.Lerp(anchorVel, (want - anchor) / dt, .6f) : anchorVel; anchor = want; stack.Step(0, 190, 9, dt);
            var push = Vector3.ClampMagnitude((anchorVel - was) / Mathf.Max(dt, .004f), 26) + new Vector3(Mathf.Sin(Clock.Now * 2.3f + Index) * .8f, 0, Mathf.Cos(Clock.Now * 1.9f + Index) * .5f);
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / .012f), 1, 8); float h = Mathf.Min(dt / n, .02f); var a = new Vector2(push.x, push.z);
            for (int s = 0; s < n; s++)
                for (int i = 0; i < Carried; i++)
                {
                    Vector2 below = i > 0 ? off[i - 1] : default, bv = i > 0 ? vel[i - 1] : default;
                    vel[i] += ((below - off[i]) * 170 - (vel[i] - bv) * 7 - vel[i] * 1.1f - a * .55f) * h; off[i] += vel[i] * h;
                    var d = off[i] - below; float far = d.magnitude; if (far > .085f) { off[i] = below + d * (.085f / far); vel[i] = Vector2.Lerp(vel[i], bv, .35f); }
                }
            for (int i = 0; i < Carried; i++) if (flip[i] < 1) { flip[i] = Mathf.Min(1, flip[i] + dt / Mathf.Min(.42f, 5 / Speed)); if (flip[i] >= 1) { stack.V -= 2.6f; crouch.V -= 1.3f; vel[i] += new Vector2(Random.Range(-1, 1f), Random.Range(-1, 1f)) * .6f; } }
            for (int i = Carried; i < MaxHaul; i++) { off[i] = i > 0 ? off[i - 1] : default; vel[i] = default; }
        }

        float leap;
        /// <summary>How high she has to jump for you to see her face above the bottom of your view, wherever you are looking.</summary>
        float LeapIntoView(Vector3 eye, float far) => Mathf.Clamp(eye.y + far * Mathf.Tan((G.Player.Pitch - 11) * Mathf.Deg2Rad) - 1, .45f, 2.4f);
        /// <summary>She has held it up long enough for you to have seen it.</summary>
        public bool Shown => Now == Mode.Present && t > .5f;

        /// <summary>Where a brolly is on its way out of the mud, over her head and on to the pile.</summary>
        Vector3 Flying(int i) { float u = flip[i]; return Vector3.Lerp(flipFrom[i], SlotAt(i), Mathf.SmoothStep(0, 1, u)) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * .95f); }

        /// <summary>Queues the tower for BrollyField to draw.</summary>
        public void DrawHaul()
        {
            if (Speed > Web && Now != Mode.Offer && Now != Mode.Present) return;
            for (int i = 0; i < Carried; i++)
            {
                var d = Economy.Kinds[haul[i].Kind]; float seed = Mathf.Repeat(Index * .37f + i * .618f, 1); var below = i > 0 ? off[i - 1] : default; var bend = off[i] - below;
                // folded, lying across her back, handle left and right in turn
                var lie = Quaternion.Euler(bend.y / Layer * 38, Rig.Yaw + (seed - .5f) * 34 + (i % 2) * 180, 0) * Quaternion.Euler(0, 0, 90 + (seed - .5f) * 9) * Quaternion.Euler(0, seed * 360, 0);
                var at = SlotAt(i); float size = d.Size * Mathf.Lerp(.82f, Mathf.Min(.82f, .72f / d.Size), hold);              // held up she shortens her grip: room for the others
                if (flip[i] < 1)
                {
                    float u = flip[i], e = Mathf.SmoothStep(0, 1, u); at = Flying(i);
                    lie = Quaternion.Slerp(Quaternion.Euler(176, seed * 360, 0), lie, e) * Quaternion.Euler(u * (1 - u) * 4 * 200, 0, 0);
                }
                var middle = lie * Vector3.up * (-.28f * size);
                if (i == gift && hold > .5f && flip[i] >= 1)
                {   // the new one stands up, turning and swelling a little, to be admired
                    float beat = Mathf.Max(0, Mathf.Sin(Clock.Now * 5)); lie = Quaternion.Euler(8 * Mathf.Sin(Clock.Now * 3.1f), Clock.Now * 70, 180); middle = Vector3.zero; size = .72f * (1 + .07f * beat * beat); at += Vector3.up * (.34f * size);
                }
                G.Sky.DrawExtra(haul[i].Kind, Matrix4x4.TRS(at - middle, lie, Vector3.one * size), new Vector4(1, 0, seed, 0));
            }
        }
    }
}
