using UnityEngine;

namespace Bumbershooter
{
    /// <summary>A damped spring resting at 0. Kick it, let it settle.</summary>
    public struct Spring
    {
        public float X, V;
        public void Tick(float dt, float stiffness, float damping)
        {   // two half steps keep stiff springs steady at 30 fps
            for (int i = 0; i < 2; i++) { V += (-stiffness * X - damping * V) * dt * .5f; X += V * dt * .5f; }
        }
    }

    /// <summary>
    /// You: wading, looking, floating on your own brolly, reaching for things. Also the camera's weight: bob, breath, lean, recoil,
    /// landing dip. The view model asks <see cref="Launcher"/> to follow the same pose.
    /// </summary>
    public sealed class Player
    {
        /// <summary>Reduce motion: no shake, roll, bob or zoom kicks. Set by the settings.</summary>
        public static bool Calm;

        public Vector3 Pos; public float Yaw, Pitch;
        public Vector3 Vel { get; private set; }
        public Vector3 Eye => Pos + Vector3.up * Layout.EyeHeight;
        public Vector3 Aim => Quaternion.Euler(-Pitch, Yaw, 0) * Vector3.forward;
        /// <summary>Hanging from your own brolly.</summary>
        public bool Floating { get; private set; }
        public bool Airborne => Pos.y > 0 || vy > 0;
        /// <summary>0..1 how hard an updraught is lifting you.</summary>
        public float Lift { get; private set; }
        /// <summary>Kind in your hand (first of its kind, or taken from a frog), or -1.</summary>
        public int Holding { get => holding; set { if (value == holding) return; holding = value; heldFor = 0; HoldingCount = 1; } }
        /// <summary>How many of them.</summary>
        public int HoldingCount = 1;
        /// <summary>Something your next shot would hit is under the reticle.</summary>
        public bool InReach { get; private set; }

        /// <summary>Where the free hand holds a brolly handle (from the eye, full size), its shaft's lean, and how far the hand has gone there, for the launcher's front hand.</summary>
        internal Vector3 GripPos; internal Quaternion GripRot = Quaternion.identity; internal float GripAmount;

        const float Speed = 3.5f, Gravity = 15, HopSpeed = 5.8f, Ceiling = 13;

        float vy, stride, wakeIn, bob, bobSize, lean, open, heldFor, swellIn, playFor; bool wasFloat, stepLeft, firing; int holding = -1, shown = -1, locked = -1; Vector3 lockedDir;
        Spring dip, kickPitch, kickYaw, kickRoll, kickFov, swingX, swingZ;
        Vector3 subject = Layout.Stand, beside; float aside; int coming = -1;            // what you watch while the kit is open
        Transform own, held, body; readonly Transform[] boots = new Transform[2], legs = new Transform[2]; readonly int[] near = new int[1];

        public Player()
        {
            Events.Bought += p =>
            {
                coming = p.Type == BuyType.NewFrog ? Game.I.P.frogs.Count - 1 : -1;
                subject = p.Type switch { BuyType.NewVane => Layout.VaneSpot(Game.I.P.kinds - 1), BuyType.VaneUp => Layout.VaneSpot(p.Index), BuyType.NewMate => Layout.MateSpot(Game.I.P.mates.Count - 1), >= BuyType.MateRate and <= BuyType.MateCrank => Layout.MateSpot(p.Index), _ => Layout.Stand };
            };
        }

        public void Reset()
        {
            Pos = Vel = Vector3.zero; Yaw = 0; Pitch = 8; Holding = -1; vy = open = Lift = playFor = 0; Floating = wasFloat = false;
            dip = kickPitch = kickYaw = kickRoll = kickFov = swingX = swingZ = default; locked = -1;
        }

        /// <summary>The shot's shove on the camera. Strength 1 is two boots.</summary>
        public void Kick(float strength)
        {
            kickPitch.V += 34 * strength; kickYaw.V += Random.Range(-9f, 9f) * strength; kickRoll.V += Random.Range(-26f, 26f) * strength; kickFov.V += 62 * strength;
            if (Floating) Vel -= Aim * (.5f * strength);                                   // boots push back: you can row yourself through the air
        }

        // ---------------------------------------------------------------- every frame
        public void Tick(float dt)
        {
            var g = Game.I; var input = GameInput.Now; bool playing = g.State == GameState.Playing, free = playing && !g.Ui.Modal && !g.Finale.OwnsCamera;
            if (playing) playFor += dt;
            if (!free) input = default;
            Look(input); Move(input, dt); Swing(dt); heldFor += dt;
            if (free) Reach(input);
            firing = GameInput.Now.Fire;
        }

        // ---------------------------------------------------------------- looking
        void Look(in Intent input)
        {
            var g = Game.I; var look = input.Look; var eye = Eye; var aim = Aim; float radius = (float)Economy.Burst(g.P.me.burst);
            InReach = g.Sky.Aim(eye, aim, radius, 1, near) > 0;
            if (locked >= 0 && !(g.Sky.Alive(locked) && Vector3.Dot((g.Sky.PosOf(locked) - eye).normalized, aim) > .985f)) locked = -1;
            if (locked < 0 && InReach) { locked = near[0]; lockedDir = (g.Sky.PosOf(locked) - eye).normalized; }
            if (locked >= 0 && GameInput.Override == null) look = Assist(look, (g.Sky.PosOf(locked) - eye).normalized, input.Fire);
            Yaw = Mathf.Repeat(Yaw + look.x + 180, 360) - 180; Pitch = Mathf.Clamp(Pitch + look.y, -80, 86);
        }

        /// <summary>
        /// Helps without being noticed: the view slows a little over a brolly, drifts along with it, and leans in. Only while you are doing
        /// something, and the lean never works against your hand.
        /// </summary>
        Vector2 Assist(Vector2 look, Vector3 to, bool firing)
        {
            float help = GameInput.Device == Device.Touch ? 1 : GameInput.Device == Device.Pad ? .75f : .12f; bool busy = firing || look.sqrMagnitude > 1e-5f;
            Vector2 at = Angles(to), moved = at - Angles(lockedDir); lockedDir = to; var off = at - new Vector2(Yaw, Pitch); off.x = Mathf.DeltaAngle(0, off.x); moved.x = Mathf.DeltaAngle(0, moved.x);
            if (!busy) return look;
            float near = help * Mathf.Clamp01(1 - off.magnitude / 9); var pull = off * Mathf.Min(1, 2.6f * near * Clock.Raw);
            if (Vector2.Dot(look, off) < 0) pull = default;
            return look * (1 - .42f * near) + Vector2.ClampMagnitude(moved, 2) * (.65f * near) + pull;
        }
        static Vector2 Angles(Vector3 d) => new Vector2(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, Mathf.Asin(Mathf.Clamp(d.y, -1, 1)) * Mathf.Rad2Deg);

        // ---------------------------------------------------------------- moving
        void Move(in Intent input, float dt)
        {
            var g = Game.I; var wish = Quaternion.Euler(0, Yaw, 0) * new Vector3(input.Move.x, 0, input.Move.y); bool pressed = input.Float && !wasFloat; wasFloat = input.Float;
            var flat = new Vector3(Vel.x, 0, Vel.z);
            if (!Airborne)
            {
                flat = Vector3.Lerp(flat, wish * Speed, Clock.Ease(wish.sqrMagnitude > .01f ? 6.5f : 5)); Wade(flat, dt);
                if (pressed) { vy = HopSpeed; Fx.Splash(Pos, .9f); g.Place.Ripple(Pos, .8f); Sfx.Ui("splash_m", .7f, 1.1f); dip.V -= 1; }
            }
            else
            {
                if (Floating != input.Float && (Floating || vy < 2.6f)) Open(!Floating);
                Lift = Floating ? Updraught() : 0;
                if (Floating)
                {
                    float up = Mathf.Lerp(-.95f, 6.5f, Lift); if (Lift > 0) up = Mathf.Min(up, (Ceiling + Mathf.Sin(Clock.Now * 1.3f) * .5f - Pos.y) * 1.6f);
                    vy = Mathf.Lerp(vy, up, Clock.Ease(vy > 0 && Lift == 0 ? 3.2f : 2.4f));
                    var wind = g.Place.Wind; wind.y = 0; flat = Vector3.Lerp(flat, wish * 5.2f + wind * .09f, Clock.Ease(1.5f));
                    Sfx.Hold("wind_rise", Mathf.Clamp01(.12f + Lift * .8f + Mathf.Abs(vy) * .05f), .85f + Lift * .35f + vy * .02f);
                    if (Lift > .1f && Random.value < dt * 26) { var a = Random.value * 6.283f; var p = Pos + new Vector3(Mathf.Cos(a), Random.Range(-1.5f, 1), Mathf.Sin(a)) * Random.Range(2.2f, 4.5f); Fx.Streak(p, p + Vector3.up * Random.Range(1.2f, 2.4f), new Color(.9f, .96f, 1, .35f), .045f, .3f); }
                }
                else { vy = Mathf.Max(vy - Gravity * dt, -16); flat = Vector3.Lerp(flat, wish * Speed, Clock.Ease(1.2f)); }
                Pos.y += vy * dt; if (Pos.y <= 0) Land();
            }
            flat = Shore(flat, dt); Vel = flat; Pos += flat * dt; Clear(Layout.Stand, .95f); for (int i = 0; i < g.P.mates.Count; i++) Clear(Layout.MateSpot(i), .75f);
            float k = Mathf.Clamp01(flat.magnitude / Speed); bobSize = Mathf.Lerp(bobSize, Airborne ? 0 : k, Clock.Ease(7)); lean = Mathf.Lerp(lean, -input.Move.x * (Floating ? 4 : 1.5f), Clock.Ease(5));
        }

        void Open(bool on)
        {
            Floating = on; Lift = 0; if (!on) { Sfx.Ui("float_close", .8f); return; }
            Sfx.Ui("float_open"); if (Pos.y > .2f) vy = Mathf.Max(vy, 2.6f); else vy = Mathf.Max(vy, 1.5f); kickFov.V += 40; swingX.V += 60; for (int i = 0; i < 10; i++) { var d = Quaternion.Euler(0, i * 36, 0) * Vector3.forward; Fx.Streak(Eye + Vector3.up * .5f + d * .8f, Eye + Vector3.up * .3f + d * Random.Range(1.5f, 2.1f), new Color(.9f, .97f, 1, .8f), .05f, .22f); }      // the rain shaken off it
        }

        void Land()
        {
            float hit = -vy; Pos.y = 0; vy = 0; if (Floating) { Floating = false; Sfx.Ui("float_close", .6f); } Lift = 0; wasFloat = true;
            dip.V -= .9f + hit * .42f; Fx.Splash(Pos + Flat(Aim) * .35f, .7f + hit * .09f); Fx.Ring(Pos, 2.2f + hit * .2f); Game.I.Place.Ripple(Pos, Mathf.Clamp01(.4f + hit * .08f));
            Sfx.Ui(hit > 7 ? "splash_l" : "splash_m", .6f + hit * .03f); Fx.Shake(Mathf.Min(.45f, hit * .035f));
        }

        float Updraught()
        {
            float best = 0; var ups = Game.I.Place.Updraughts;
            for (int i = 0; i < ups.Length; i++) { float dx = Pos.x - ups[i].x, dz = Pos.z - ups[i].z, r = ups[i].y + .8f; best = Mathf.Max(best, Mathf.Clamp01((1 - Mathf.Sqrt(dx * dx + dz * dz) / r) * 3)); }
            return best;
        }

        /// <summary>Footsteps, splashes and the wake you drag behind you.</summary>
        void Wade(Vector3 flat, float dt)
        {
            float v = flat.magnitude; if (v < .25f) { stride = Mathf.Lerp(stride, .5f, Clock.Ease(3)); return; }
            stride += v * dt / 1.05f; bob += v * dt / 1.05f * Mathf.PI;
            if (stride >= 1)
            {
                stride -= 1; stepLeft = !stepLeft; var side = Vector3.Cross(Vector3.up, flat / v); var foot = Pos + side * (stepLeft ? -.16f : .16f) + flat / v * .42f;
                Sfx.Ui("wade", .35f + .12f * v, Random.Range(.92f, 1.1f)); Fx.Splash(foot, .22f + .05f * v); Game.I.Place.Ripple(foot, .4f);
            }
            if ((wakeIn -= dt) < 0) { wakeIn = .26f; Fx.Ripple(Pos + flat / v * .2f, 1.1f + v * .12f); Game.I.Place.Ripple(Pos, .16f + .05f * v); }
        }

        /// <summary>No wall at the edge of the world: a swell rolls in and walks you back.</summary>
        Vector3 Shore(Vector3 flat, float dt)
        {
            var out2 = new Vector3(Pos.x, 0, Pos.z); float r = out2.magnitude, over = r - (Layout.WalkRadius - (Airborne ? -1.5f : 1.5f)); if (over <= 0) return flat;
            var n = out2 / r; float pushing = Mathf.Max(0, Vector3.Dot(flat, n)); flat -= n * (pushing * Mathf.Clamp01(over / 1.5f)); flat -= n * (over * over * 9 * dt);
            if ((swellIn -= dt) < 0 && !Airborne && over > .6f) { swellIn = 1.5f; dip.V += .55f; flat -= n * 1.8f; var side = Vector3.Cross(Vector3.up, n); for (int i = -3; i <= 3; i++) Fx.Splash(Pos + n * (3.4f - Mathf.Abs(i) * .25f) + side * (i * 1.1f), 1.5f - Mathf.Abs(i) * .2f); Fx.Ring(Pos + n * 2.6f, 4); Game.I.Place.Ripple(Pos + n * 2.4f, 1.4f); Sfx.Ui("splash_m", .6f, .85f); }
            return flat;
        }
        void Clear(Vector3 c, float r) { float dx = Pos.x - c.x, dz = Pos.z - c.z, d = dx * dx + dz * dz; if (d >= r * r || d < 1e-5f || Pos.y > 2.2f) return; d = Mathf.Sqrt(d); Pos.x = c.x + dx / d * r; Pos.z = c.z + dz / d * r; }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v.normalized; }

        /// <summary>Everything loose: camera springs, and the pendulum you make under your brolly.</summary>
        void Swing(float dt)
        {
            dip.Tick(dt, 90, 12); kickPitch.Tick(dt, 190, 19); kickYaw.Tick(dt, 190, 19); kickRoll.Tick(dt, 160, 15); kickFov.Tick(dt, 210, 22);
            var local = Quaternion.Euler(0, -Yaw, 0) * Vel; swingX.V += local.z * (Floating ? 9 : 0) * dt; swingZ.V += local.x * (Floating ? 9 : 0) * dt; swingX.Tick(dt, 9, 2.2f); swingZ.Tick(dt, 9, 2.2f);
            open = Mathf.MoveTowards(open, Floating ? 1 : 0, dt * (Floating ? 5.5f : 8));
        }

        // ---------------------------------------------------------------- reaching for things
        /// <summary>Calls has already eaten the press if the wireless wanted it (it ticks first). Then the brolly in your hand, a frog, the Stand.</summary>
        void Reach(in Intent input)
        {
            var g = Game.I; if (g.Finale.Reaching) return; if (input.Cash) g.Stand.Ring();
            if (holding >= 0)
            {
                if (heldFor < .9f) return;
                if (input.Interact || input.Fire && !firing) { g.Stand.Throw(holding, HoldingCount, Eye + GripPos * Launcher.Small); Holding = -1; g.Ui.Ceremony.Close(); Sfx.Ui("load", .5f, 1.2f); } else g.Ui.Hud.Prompt(Glyph.Interact, "Pop it in");
                return;
            }
            Vector3 eye = Eye, aim = Aim; if (input.Interact && (g.Frogs.Interact(eye, aim) || g.Stand.Interact(eye, aim))) return;
            if (g.Calls.Ringing) return;                           // that key is the wireless's now
            string words = g.Frogs.Offer(eye, aim) ?? g.Stand.Offer(eye, aim); if (words != null) g.Ui.Hud.Prompt(Glyph.Interact, words);
        }

        // ---------------------------------------------------------------- the camera and what hangs on it
        /// <summary>Puts the camera at the eye with bob, lean, recoil and shake. Not called while a film, the finale or a journey holds the camera.</summary>
        public void PlaceCamera()
        {
            var g = Game.I; var cam = g.Cam.transform; float calm = Calm ? .15f : 1, t = Clock.Now;
            var turn = Quaternion.Euler(0, Yaw, 0); float step = Mathf.Sin(bob);
            var eye = Eye + turn * new Vector3(Mathf.Cos(bob) * .035f * bobSize, 0, 0) * calm + Vector3.up * ((-Mathf.Abs(step) * .055f * bobSize + Mathf.Sin(t * 1.15f) * .008f) * calm + dip.X * (Calm ? .4f : 1));
            float hang = open * calm;
            var rot = Quaternion.Euler(-Pitch - (kickPitch.X + Mathf.Sin(t * 1.15f + .6f) * .16f - swingX.X * .25f * hang) * calm, Yaw + (kickYaw.X + Mathf.Sin(t * .73f) * .12f) * calm, (lean + kickRoll.X * .35f + step * .35f * bobSize - swingZ.X * .5f * hang) * calm + Fx.ShakeRoll);
            eye += rot * Fx.ShakeOffset; float fov = 65 + (kickFov.X + Lift * 5 + open * 2) * calm;

            float swoop = g.State == GameState.Title ? 0 : Mathf.SmoothStep(0, 1, Mathf.Clamp01(playFor / 1.5f));
            if (swoop < 1 && g.State != GameState.Travelling) { TitlePose(out var tp, out var tr); eye = Vector3.Lerp(tp, eye, swoop) + Vector3.up * (Mathf.Sin(swoop * Mathf.PI) * .3f); rot = Quaternion.Slerp(tr, rot, swoop); fov = Mathf.Lerp(52, fov, swoop); }
            g.Launcher.Follow(eye, rot, bob, bobSize * calm, swoop); rot = Aside(eye, rot, fov);
            Hands(eye, rot, turn);
            cam.SetPositionAndRotation(eye, rot); g.Cam.fieldOfView = fov;
        }

        /// <summary>With the kit roll over half the view you turn to what you are buying for: the Stand and its frogs, the frog on her way, a mate, a vane.</summary>
        Quaternion Aside(Vector3 eye, Quaternion rot, float fov)
        {
            var g = Game.I; float covered = g.Ui.Shop.Width / Mathf.Max(1, g.Ui.Size.x); bool on = g.Ui.Shop.IsOpen && covered < .85f; if (!on && aside <= 0) { subject = Layout.Stand; coming = -1; return rot; }
            var at = coming >= 0 && coming < g.Frogs.Count && g.Frogs[coming].Now == Frog.Mode.Arrive ? g.Frogs[coming].Drawn : subject; beside = aside <= 0 ? at : Vector3.Lerp(beside, at, 1 - Mathf.Exp(-5 * Clock.Raw));
            aside = Mathf.MoveTowards(aside, on ? 1 : 0, Clock.Raw * 1.8f); var d = beside - eye;
            float off = Mathf.Atan(covered * g.Cam.aspect * Mathf.Tan(fov * .5f * Mathf.Deg2Rad)) * Mathf.Rad2Deg, yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg - off;
            return Quaternion.Slerp(rot, Quaternion.Euler(2, yaw, 0), Mathf.SmoothStep(0, 1, aside));
        }

        /// <summary>Behind the title: breathing low over the water, looking up at the sky, the Stand clear of the logo on its own side (TitleSide: 1 right, -1 left). Poster.cs sits Crumpet down on the other.</summary>
        public static readonly float TitleSide = Layout.Stand.x < 0 ? -1 : 1; public static readonly Vector3 TitleEye = Layout.Stand + new Vector3(-3.6f * TitleSide, .62f, -5.5f); public static float TitleYaw => TitleSide;
        static void TitlePose(out Vector3 pos, out Quaternion rot)
        {
            float t = Clock.Now * .09f; pos = TitleEye + new Vector3(Mathf.Sin(t) * .16f, Mathf.Sin(t * 1.7f) * .04f, Mathf.Cos(t * .8f) * .12f);
            rot = Quaternion.Euler(-9 - Mathf.Sin(t * 1.3f) * .7f, TitleYaw - Mathf.Sin(t) * 1.8f, Mathf.Sin(t * .9f) * .5f);
        }

        /// <summary>Your own brolly overhead, your legs, and whatever is in your free hand. Brollies in the hand share the launcher's small, near scale.</summary>
        void Hands(Vector3 eye, Quaternion rot, Quaternion turn)
        {
            float dt = Clock.Dt;
            if (!own) { own = BrollyLook.Prop(Cast.Own); Unmirrored(own); Dress(); }
            bool up = open > .01f; if (own.gameObject.activeSelf != up) own.gameObject.SetActive(up);
            if (up)
            {
                float pop = open < 1 ? 1 - Mathf.Cos(open * 7.5f) * (1 - open) : 1; var hang = turn * Quaternion.Euler(swingX.X * 1.3f - 6, 0, -swingZ.X * 1.3f + 9); var grip = turn * new Vector3(Mathf.Max(-.72f, -.345f * Game.I.Cam.aspect), .37f, .6f) + hang * (Vector3.down * (.5f * (1 - open) + 1.5f * (1 - GripAmount)));
                own.SetPositionAndRotation(eye + (grip + hang * (Vector3.up * (OwnSize * .93f))) * Launcher.Small, hang * Quaternion.Euler(0, 205, 0)); own.localScale = Vector3.one * (OwnSize * Launcher.Small); BrollyLook.SetFold(own, Mathf.Clamp(1 - pop, 0, 1.1f), .5f + Lift * .5f);
                GripPos = grip; GripRot = hang;
            }
            Legs(eye, turn);
            if (shown != holding) { if (held) Object.Destroy(held.gameObject); held = holding >= 0 ? BrollyLook.Prop(holding) : null; if (held) Unmirrored(held); shown = holding; }
            if (held)
            {   // comes up shut in your fist, a twirl, then blooms towards you so you see the pattern
                float rise = Back(Mathf.Clamp01(heldFor / .4f)), k = Mathf.Clamp01((heldFor - .32f) / .55f), bloom = k <= 0 ? 0 : 1 - Mathf.Exp(-5 * k) * Mathf.Cos(k * 9); float kind = Economy.Kinds[Mathf.Min(holding, 11)].Size, size = .74f * Mathf.Sqrt(kind);
                var place = new Vector3(Mathf.Lerp(-.34f, -.02f, k), Mathf.Lerp(-.75f, .04f, rise) + Mathf.Sin(Clock.Now * 1.4f) * .012f, Mathf.Lerp(1, 1.55f, k)); var tilt = rot * Quaternion.Euler(Mathf.Lerp(8, -52, Mathf.SmoothStep(0, 1, k)), 0, Mathf.Lerp(14, 4 + Mathf.Sin(Clock.Now * .9f) * 2.5f, k)); var spin = Quaternion.Euler(0, heldFor * 26 + 420 * (1 - Mathf.Exp(-heldFor * 4)), 0);
                held.SetPositionAndRotation(eye + rot * place * Launcher.Small, tilt * spin); held.localScale = Vector3.one * (size * Launcher.Small); BrollyLook.SetFold(held, Mathf.Clamp(1 - bloom, -.08f, 1), .25f, Mathf.Max(0, 1 - Mathf.Abs(heldFor - .38f) * 11) * .45f);
                GripPos = rot * place + tilt * (Vector3.down * (.86f * size)); GripRot = tilt;
            }
            GripAmount = Mathf.MoveTowards(GripAmount, up && Floating || held ? 1 : 0, dt * 8);
        }
        const float OwnSize = .92f;
        static void Unmirrored(Transform t) { foreach (var r in t.GetComponentsInChildren<Transform>(true)) r.gameObject.layer = Water.Layer; }

        /// <summary>Look down: striding through the water, or dangling over it.</summary>
        void Legs(Vector3 eye, Quaternion turn)
        {
            bool seen = Airborne || Pitch < -18; if (body.gameObject.activeSelf != seen) body.gameObject.SetActive(seen); if (!seen) return;
            float air = Mathf.Clamp01(Pos.y * 2.5f), t = Clock.Now; body.SetPositionAndRotation(eye + Vector3.down * (Layout.EyeHeight + .3f * (1 - air)) - turn * Vector3.forward * .17f, turn);
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1 : 1, kick = Mathf.Sin(t * 2.6f + i * 2.1f) * 7 * open, step = Mathf.Sin(bob) * s * 24 * bobSize * (1 - air);
                legs[i].localRotation = Quaternion.Euler((-34 + swingX.X * 2.4f + kick + Mathf.Clamp(vy * 2.5f, -14, 10)) * air + step, 0, (swingZ.X * 2 + s * 2.5f) * air);
                boots[i].localRotation = Quaternion.Euler((30 + kick * 1.4f - Mathf.Clamp(vy * 3, -18, 8)) * air + Mathf.Max(0, step) * .6f, s * 9, 0);
            }
        }
        /// <summary>Carried by the wind from one place to the next: the same brolly, hand and legs, wherever Travel says you are.</summary>
        internal void Ride(Vector3 eye, Quaternion rot, Vector3 vel, float opened)
        {
            Pos = eye - Vector3.up * Layout.EyeHeight; Floating = true; open = opened; vy = vel.y; var flat = Quaternion.Euler(0, rot.eulerAngles.y, 0); var along = Quaternion.Inverse(flat) * vel; float dt = Clock.Dt; swingX.V += along.z * 1.3f * dt; swingZ.V += along.x * 2.2f * dt; swingX.Tick(dt, 9, 2.2f); swingZ.Tick(dt, 9, 2.2f);
            Game.I.Launcher.Follow(eye, rot, 0, 0, 1); Hands(eye, rot, flat);
        }
        /// <summary>The ride is over: two boots on the bottom, and the brolly folds itself away.</summary>
        internal void Ground() { Pos = Vector3.zero; Vel = Vector3.zero; Floating = false; wasFloat = true; vy = Lift = 0; dip.V -= 3.4f; playFor = 9; }

        /// <summary>Nobody is behind these eyes now: the camera is somewhere else.</summary>
        internal void PutAway() { if (own) own.gameObject.SetActive(false); if (body) body.gameObject.SetActive(false); if (held) Object.Destroy(held.gameObject); held = null; shown = -1; GripAmount = 0; }
        static float Back(float k) { k -= 1; return 1 + k * k * (2.4f * k + 1.4f); }

        /// <summary>What you see of yourself when you look down in the air: the hem of your mac, two legs, two wellies.</summary>
        void Dress()
        {
            body = new GameObject("you").transform; var mac = new GameObject("mac"); mac.transform.SetParent(body, false);
            mac.AddComponent<MeshFilter>().sharedMesh = Turned(new[] { new Vector2(.01f, 1.34f), new Vector2(.13f, 1.3f), new Vector2(.19f, 1.16f), new Vector2(.21f, 1), new Vector2(.25f, .82f), new Vector2(.31f, .66f), new Vector2(.315f, .645f), new Vector2(.29f, .66f), new Vector2(.2f, .9f) }, new Color(.95f, .7f, .2f), new Color(.8f, .5f, .14f)); mac.AddComponent<MeshRenderer>().sharedMaterial = Models.Toon;
            var shank = Turned(new[] { new Vector2(.085f, 0), new Vector2(.08f, -.2f), new Vector2(.072f, -.46f) }, new Color(.25f, .3f, .48f), new Color(.18f, .22f, .4f));
            for (int i = 0; i < 2; i++)
            {
                legs[i] = new GameObject("leg").transform; legs[i].SetParent(body, false); legs[i].localPosition = new Vector3(i == 0 ? -.12f : .12f, .8f, .16f);
                var l = new GameObject("shank"); l.transform.SetParent(legs[i], false); l.AddComponent<MeshFilter>().sharedMesh = shank; l.AddComponent<MeshRenderer>().sharedMaterial = Models.Toon;
                boots[i] = Models.Spawn("boot", legs[i], new Vector3(0, -.52f, .03f)); Models.Tint(boots[i], Boots.Rubber[0], Boots.Sole[0], Color.white);
            }
            Unmirrored(body);
        }
        static Mesh Turned(Vector2[] line, Color top, Color foot)
        {
            const int seg = 20; int n = line.Length; var v = new Vector3[n * (seg + 1)]; var c = new Color[v.Length]; var t = new int[(n - 1) * seg * 6];
            for (int i = 0; i < n; i++) for (int k = 0; k <= seg; k++) { float a = k * 6.2832f / seg, wave = 1 + (n > 4 && i > 3 ? .05f * Mathf.Sin(a * 5) : 0); v[i * (seg + 1) + k] = new Vector3(Mathf.Cos(a) * line[i].x * wave, line[i].y, Mathf.Sin(a) * line[i].x * wave); c[i * (seg + 1) + k] = Color.Lerp(top, foot, i / (n - 1f)); }
            for (int i = 0, o = 0; i < n - 1; i++) for (int k = 0; k < seg; k++) { int p = i * (seg + 1) + k, q = p + seg + 1; t[o++] = p; t[o++] = p + 1; t[o++] = q; t[o++] = p + 1; t[o++] = q + 1; t[o++] = q; }
            var m = new Mesh { vertices = v, colors = c, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }
    }
}
