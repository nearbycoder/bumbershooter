using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// The song in pictures. Opening and eruption through your own eyes, then the town in shots cut on the bar lines of docs/SOUND.md,
    /// then a red front door. Every picture is a function of the second you are hearing, so it can be paused, jumped into and filmed.
    /// </summary>
    public sealed class Shots
    {
        /// <summary>When the board turns over to a million.</summary>
        public const float Counts = 7.1f;
        const float Bar = 2.45f, Lift = Music.FinaleErupt + Bar, Cut = Music.FinaleErupt + 4 * Bar, Alone = Music.FinaleCloud + 5.2f, Sun = Music.FinaleSun, Gold = 2.6725f, Door = Music.FinaleDoor, End = 118;
        static readonly Vector3 There = new Vector3(0, 0, -240); const float SeaLevel = 60, Floating = SeaLevel + 23;

        static Game G => Game.I;
        readonly Transform red; readonly Held held; readonly Mizzle town; readonly CloudSea sea; readonly Meeting meet; readonly Mood mix = new Mood(), grey = Grey(), white = White(), gold = Golden();
        Vector3 pos, from; Quaternion rot; float fov = 65, now, yaw0, pitch0, drift; Vector2 look; bool away, inside; int line = -1; Transform hidden; readonly bool[] done = new bool[12];

        public bool Arrived => away;

        public Shots(Transform red, Held held)
        {
            this.red = red; this.held = held; town = new Mizzle(); sea = new CloudSea(There + Vector3.up * SeaLevel); meet = new Meeting(town, red); meet.Show(false, false); red.gameObject.SetActive(true); red.SetParent(null, false);
        }
        public void Destroy() { if (red) { red.SetParent(null, false); red.gameObject.SetActive(false); } town.Destroy(); sea.Destroy(); if (hidden) hidden.gameObject.SetActive(true); }

        static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        static float E(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * x * (x * (x * 6 - 15) + 10); }

        // ---------------------------------------------------------------- moods

        static Color H(string s) => Mood.Hex(s);
        static Mood Grey()
        {
            var m = new Mood(); m.Blend(Mood.Of(0), Mood.Of(0), 0); m.Top = H("6F8B9C"); m.Mid = H("9FB5BE"); m.Low = H("D3D8D2"); m.Haze = H("D9DAD0"); m.Glow = H("F3E3C0"); m.Sun = new Vector2(150, 16); m.Key = new Vector2(-40, 44); m.Rain = 1; m.Ceiling = .9f; m.FogMetres = 260; m.FogMost = .9f; m.FogFall = 0; m.FogClear = 14;
            m.KeyColor = H("FFEBCB"); m.KeyPower = .95f; m.AmbientSky = H("B3C8D4"); m.AmbientGround = H("93A09A"); m.AmbientPower = .8f; m.Bloom = .5f; m.GlowPower = 2; return m;
        }
        static Mood White()
        {
            var m = new Mood(); m.Blend(Grey(), Grey(), 0); m.Top = H("E6ECF0"); m.Mid = H("F2F3F1"); m.Low = H("FBF7EE"); m.Haze = H("FDF8EC"); m.Glow = H("FFF6DC"); m.Bank = m.Ceiling = m.Rays = m.FarRain = 0; m.FogMetres = 17; m.FogMost = 1; m.FogClear = 3; m.Rain = .12f; m.KeyColor = H("FFF8E8"); m.KeyPower = .7f; m.AmbientSky = H("EDF1F4"); m.AmbientGround = H("E4DED8"); m.AmbientPower = 1; m.Contrast = 2; m.Bloom = .9f; return m;
        }
        static Mood Golden()
        {
            var m = new Mood(); m.Blend(Mood.Of(3), Mood.Of(3), 0); m.Top = H("2F8FD0"); m.Mid = H("7CC8E8"); m.Low = H("FFE3B4"); m.Haze = H("FFD08E"); m.Glow = H("FFC266"); m.Sun = new Vector2(38, 17); m.GlowWide = .6f; m.GlowTight = .85f; m.Bank = .34f; m.Ceiling = 0; m.CloudHaze = .4f; m.Rays = .5f; m.Swirl = .2f; m.Rain = 0; m.Drift = .001f;
            m.CloudLit = H("FFF6E0"); m.CloudLitB = H("FFE0B4"); m.CloudBody = H("FFCFA8"); m.CloudShade = H("B79AD0"); m.Key = new Vector2(28, 31); m.KeyColor = H("FFDDA0"); m.KeyPower = 1.7f; m.AmbientSky = H("B4D2F0"); m.AmbientGround = H("E8AEB4"); m.AmbientPower = .62f; m.AoTint = H("8E6CC4"); m.Rim = H("FFE2A0"); m.RimPower = 1.1f;
            m.FogMetres = 900; m.FogFall = 0; m.FogMost = .6f; m.FogClear = 90; m.Bloom = .8f; m.Contrast = 13; m.Saturation = 16; m.GlowPower = .7f; return m;
        }

        // ---------------------------------------------------------------- through your own eyes

        public void Start() { var c = G.Cam.transform; pos = from = G.Player.Eye; rot = c.rotation; yaw0 = G.Player.Yaw; pitch0 = G.Player.Pitch; fov = 65; held.Visible = true; }

        /// <summary>The first cough of it.</summary>
        public void Burst()
        {
            var m = G.Stand.Mouth; Fx.Shake(.9f); Fx.Ring(m, 4); Fx.Ring(Layout.Stand, 6); Fx.Splash(Layout.Stand + new Vector3(.9f, 0, 0), 2.4f); Fx.Splash(Layout.Stand + new Vector3(-.9f, 0, .3f), 2.4f); Fx.Buttons(m, 150); Fx.Confetti(m + Vector3.up, 90); G.Place.Ripple(Layout.Stand, 2.5f); Sfx.At("buttons", m); Sfx.At("splash_l", m); G.Crew.Cheer(); GameInput.Rumble(1, 1, .6f);
        }

        static readonly Vector3 Spot = new Vector3(1, 0, .9f);      // the best seat in the house: right in front of the Stand
        static float Rise(float t) { t = Mathf.Max(0, t - Lift); return t < 2 ? .55f * t * t : 2.2f + 2.2f * (t - 2) + .62f * (t - 2) * (t - 2); }

        void Eyes(float t)
        {
            look = Vector2.ClampMagnitude((look + (G.Ui.Modal ? default : GameInput.Now.Look)) * Mathf.Exp(-.5f * Clock.Raw), 34);
            // it opens over the whole of your view; while there is nothing but cloth to see, you are walked to your seat
            if (!inside && t > 2.2f) { inside = true; G.Player.Pos = Spot; G.Player.Yaw = 0; }
            float up = Rise(t), n = t - Lift, lift = Mathf.Min(1, up * .3f), over = E(5.5f, 7, t), haul = E(15.5f, 17.4f, t); var eye = inside ? Spot + Vector3.up * Layout.EyeHeight : from; var stand = Layout.Stand - Spot; float there = Mathf.Atan2(stand.x, stand.z) * Mathf.Rad2Deg - 4;
            float yaw = Mathf.LerpAngle(yaw0, 0, E(0, 1.9f, t)), pitch = Mathf.Lerp(pitch0, 50, E(.1f, 2, t)); pitch = Mathf.Lerp(pitch, 5, over); yaw = Mathf.LerpAngle(yaw, there, E(5.4f, 7, t));
            pitch = Mathf.Lerp(pitch, 27, E(15.45f, 16.6f, t)); pitch = Mathf.Lerp(pitch, -33, E(18.3f, 20.4f, t)); pitch = Mathf.Lerp(pitch, 38, E(21.5f, 24, t)); yaw = Mathf.LerpAngle(yaw, there - 16, E(21.5f, 24.2f, t));
            pos = eye + new Vector3(Mathf.Sin(n * .8f) * .9f * lift - 1.2f * lift, up + Mathf.Sin(t * 1.3f) * .012f, -1.6f * lift); rot = Quaternion.Euler(-Mathf.Clamp(pitch + look.y, -80, 86), yaw + look.x, Mathf.Sin(n * 1.1f) * 3.4f * lift) * Quaternion.Euler(0, 0, Fx.ShakeRoll); pos += rot * Fx.ShakeOffset; fov = 65 + 9 * S(Lift, Lift + 1, t) - 15 * S(Counts, Music.FinaleBreath + .5f, t) * (1 - E(15.4f, 15.65f, t));
            G.Player.Pos = new Vector3(pos.x, 0, pos.z);

            // the umbrella: up out of the fist, open, between you and the sun so the light comes through every patch, then over your head with its hem showing
            float bloom = t - .55f, fold = bloom < 0 ? 1 : Mathf.Exp(-3.4f * bloom) * Mathf.Cos(bloom * 7.5f), close = E(.5f, 1.9f, t) * (1 - over); var view = Quaternion.Euler(-Mathf.Lerp(pitch + look.y * .8f, look.y * .2f, over), yaw + look.x * .85f, 0);
            var grip = Vector3.Lerp(new Vector3(-.30f, -.36f, .92f), new Vector3(0, -.25f, .045f), close); var lean = Quaternion.Slerp(Quaternion.Euler(6, 0, -15), Quaternion.Euler(74, 0, 0), close);
            grip = Vector3.Lerp(grip, Vector3.Lerp(new Vector3(-.42f, .16f, .74f), new Vector3(-.45f, .42f, .52f), haul), over); lean = Quaternion.Slerp(lean, Quaternion.Euler(Mathf.Lerp(13, -13, haul), 0, 7 + 3 * Mathf.Sin(t * 1.4f)), over);
            held.Place(pos, view * grip, view * lean, Mathf.Lerp(40 + 155 * close + 5 * t, 150, over), Mathf.Lerp(Mathf.Lerp(.82f, .98f, close), .95f, over), fold, .35f + .3f * lift);
            Company(t);
        }

        /// <summary>You are not the only one who gets picked up.</summary>
        void Company(float t)
        {
            for (int i = 0; i < G.Frogs.Count; i++)
            {
                float a = t - Lift - .25f - i * .17f; var r = G.Frogs[i].Rig; if (a <= 0) { r.Gaze = G.Stand.Mouth + Vector3.up * 2; continue; } var home = r.Pos; float up = Float(a, i); r.Pos = home + new Vector3(Mathf.Sin(a * .9f + i) * .8f * Mathf.Min(1, a), up, Mathf.Cos(a * .7f + i * 2) * .5f * Mathf.Min(1, a));
                r.Arms = 1; r.Legs = .45f + .3f * Mathf.Sin(a * 4 + i); r.Roll = Mathf.Sin(a * 1.6f + i) * 9; r.ShutL = r.ShutR = -1; r.Jaw = .35f; r.Pitch = -8; r.Gaze = a < 2 ? r.Pos + Vector3.up * 8 : pos; r.Squash = 1.1f; r.Apply(Clock.Dt);
            }
            for (int i = 0; G.Crew.Body(i); i++)
            {
                float a = t - Lift - .6f - i * .22f; if (a <= 0) continue; var b = G.Crew.Body(i); float up = Float(a, i + 4) * 1.05f, s = Mathf.Sin(a * 1.4f + i); b.position += new Vector3(s * .5f, up, 0); b.rotation = Quaternion.Euler(8 * Mathf.Sin(a * 2 + i), b.eulerAngles.y + a * 14, 8 * s);
            }
        }
        /// <summary>What they hang from.</summary>
        void Brollies(float t)
        {
            static Vector4 Pop(float a, float seed) => new Vector4(Mathf.Exp(-6 * a) * Mathf.Cos(a * 12), 0, seed % 1, .7f);
            for (int i = 0; i < G.Frogs.Count; i++) { float a = t - Lift - .25f - i * .17f; if (a > 0) G.Sky.DrawExtra((i * 5 + 3) % 12, Eruption.Basis(G.Frogs[i].Rig.Crown + Vector3.up * 1.02f, (Vector3.up + new Vector3(Mathf.Sin(a * 1.6f + i) * .16f, 0, 0)).normalized, i * 2 + a * .4f, 1.02f), Pop(a, i * .13f)); }
            for (int i = 0; G.Crew.Body(i); i++) { float a = t - Lift - .6f - i * .22f; var b = G.Crew.Body(i); if (a > 0) G.Sky.DrawExtra((i * 7 + 1) % 12, Eruption.Basis(b.position + b.up * 2.15f, b.up, i + a * .3f, 1.25f), Pop(a, i * .23f)); }
        }
        static float Float(float a, int i) => (a < 2 ? .5f * a * a : 2 + 2 * (a - 2) + .5f * (a - 2) * (a - 2)) * (.82f + .07f * ((i * 3) % 5));

        // ---------------------------------------------------------------- somewhere else

        /// <summary>The place you stood in is put away; from here the sky is ours.</summary>
        void Leave()
        {
            away = true; held.Visible = false; foreach (var x in red.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = 0; hidden = G.Place.Root; hidden.gameObject.SetActive(false); G.Place.Stage = mix; town.Visible = true; meet.Show(false, false); G.Sky.Reset(); G.Boots.Reset();
        }

        /// <summary>Looks from one point to another.</summary>
        void Aim(Vector3 eye, Vector3 at, float width, float roll = 0) { pos = eye; rot = Quaternion.LookRotation(at - eye) * Quaternion.Euler(0, 0, roll); fov = width; }
        void Wear(Mood a, Mood b, float k, int bank) { mix.Blend(a, b, k); G.Place.StageBank = bank; }
        Vector3 T(float x, float y, float z) => town.Root.TransformPoint(new Vector3(x, y, z));
        float Once(int i) { if (done[i]) return 0; done[i] = true; return 1; }

        static float Climb(float t) { t -= Cut + Bar; return -1.9f + (t < 0 ? 0 : t < 4 ? .32f * t * t : 5.12f + 2.56f * (t - 4) + .12f * (t - 4) * (t - 4)); }

        void Town(float t)
        {
            if (!away) Leave(); var p = G.Place; p.Flooded = t < Cut + 9 * Bar; drift = t * 1.4f; town.Gathered = 1; town.Pouring = 0; town.Lamps = 1; town.DoorOpen = 0; town.Tidy = false; town.Room = 1;
            if (t < Cut + 3 * Bar)
            {   // from the water: the whole sodden town, and it lets go
                float k = (t - Cut) / (3 * Bar), shake = S(Cut + .9f, Cut + Bar, t) * (1 - S(Cut + Bar, Cut + 2 * Bar, t)); town.Gathered = S(Cut - 5, Cut + 2, t); town.Pouring = S(Cut + Bar - .4f, Cut + Bar + .8f, t); Stand(Climb(t), shake * .5f); Wear(grey, grey, 0, 0);
                Aim(There + new Vector3(-20 + 8 * k, 1.5f + 1.2f * k, 41 - 2 * k), There + new Vector3(1, 12 + 7 * k, 0), 62 + 2 * k); Wake(t);
            }
            else if (t < Cut + 5 * Bar)
            {   // under the edge of it: roots, pipes, water, the whole weight of the place going up past you
                float k = (t - Cut - 3 * Bar) / (2 * Bar); town.Pouring = .42f; Stand(11 + 13 * k + 6 * k * k, .1f); Wear(grey, grey, 0, 0); mix.AmbientGround = H("C6CFC8"); mix.AmbientPower = 1.15f; Aim(There + new Vector3(-17 + 5 * k, 1.6f + 1.2f * k, 21 - 4 * k), town.Root.position + new Vector3(3, -3 - 2 * k, 2), 72, 9 - 7 * k);
            }
            else if (t < Cut + 7 * Bar)
            {   // close past the roofs, everybody out on them
                float k = (t - Cut - 5 * Bar) / (2 * Bar); town.Pouring = .5f; Stand(42 + 7 * k, .1f); Wear(grey, white, .12f, 0); float over = Mathf.Sin(Mathf.PI * Mathf.Pow(k, .8f)); Aim(T(Mathf.Lerp(-13, 11.5f, k), 7 + 4.2f * over - .3f * k, Mathf.Lerp(16.5f, 13.6f, k)), T(Mathf.Lerp(-5, 9.2f, k), 5.4f + .9f * over, Mathf.Lerp(7, 6.6f, k)), 42, 3 - 6 * k);
            }
            else if (t < Cut + 9 * Bar)
            {   // up among the handles, looking down the strings
                town.Tidy = true;
                float k = (t - Cut - 7 * Bar) / (2 * Bar); town.Pouring = .35f; Stand(58 + 8 * k, .1f); Wear(grey, white, .16f + .1f * k, 0); Aim(T(7 - 5 * k, 27 - 2 * k, 13 - 4 * k), T(-1 + 2 * k, 3, 0), 70, 20 * k - 8);
            }
            else if (t < Music.FinaleCloud)
            {   // and up, into the grey
                float k = (t - Cut - 9 * Bar) / Bar; Stand(70 + 6 * k, .1f); town.Pouring = .2f; Wear(grey, white, .35f + .5f * k, 0); Aim(T(-24, 13 + 3 * k, 30), T(0, 20 + 9 * k, 0), 60, 0);
            }
            else if (t < Sun) Cloud(t);
            else if (t < Door) Above(t);
            else Garden(t);
            town.Pose(town.Root.position, town.Root.rotation);
        }

        /// <summary>Puts the town at a height; it hangs, so it is never quite level.</summary>
        void Stand(float y, float shudder)
        {
            float n = Clock.Now; var j = new Vector3(Mathf.Sin(n * 37), Mathf.Sin(n * 43) * .6f, Mathf.Cos(n * 31)) * (shudder * .35f); town.Root.SetPositionAndRotation(There + new Vector3(Mathf.Sin(n * .33f) * .5f, y, 0) + j, Quaternion.Euler(Mathf.Sin(n * .5f) * 1.1f, 0, Mathf.Sin(n * .39f) * 1.5f));
        }

        /// <summary>What the flood has to say about it.</summary>
        void Wake(float t)
        {
            float go = t - Cut - Bar; if (go < -1.4f || go > 4.2f || Clock.Dt <= 0) return; float strong = go < 0 ? .35f : Mathf.Lerp(1, .5f, go / 4.2f);
            if (go >= 0 && Once(0) > 0) { Fx.Shake(.6f); Sfx.Ui("splash_l", 1, .55f); for (int i = 0; i < 22; i++) { float a = i * .2856f; Fx.Splash(There + new Vector3(Mathf.Cos(a) * 18, 0, Mathf.Sin(a) * 14.5f), 2 + i % 3 * .45f); } }
            for (int i = 0; i < 2; i++) if (Random.value < Clock.Dt * 22) { float a = Random.value * 6.283f; var at = There + new Vector3(Mathf.Cos(a) * 18, 0, Mathf.Sin(a) * 14.5f) * Random.Range(.85f, 1.12f); Fx.Splash(at, Random.Range(1.3f, 2.4f) * strong); Fx.Ripple(at, 7 * strong); }
        }

        void Cloud(float t)
        {   // nothing but white, and the colours of the ones beside you
            float k = (t - Music.FinaleCloud) / (Sun - Music.FinaleCloud); Stand(Floating, .05f); bool alone = t > Alone; meet.Show(false, alone); drift = t * 3;
            Wear(white, white, 0, 0); mix.FogMetres = Mathf.Lerp(26, 12, S(0, .5f, k)); mix.Rain = .12f * (1 - S(.1f, .5f, k)); if (!alone) { Aim(T(-21 + 10 * k, 24 + 3 * k, 25 - 8 * k), T(2, 27 + 5 * k, -6), 62, 3 * k); return; }
            // and one of them has you under it. Somewhere above there is light
            float w = (k - .48f) / .52f, warm = S(.15f, 1, w); var you = new Vector3(27, 46 + 2.4f * w, 13); meet.PoseYou(you, 118, 1, 9 * Mathf.Sin(t * 1.5f), 26 + 10 * w, 1.08f); Aim(T(you.x + 4.9f - .7f * w, you.y + .5f - .9f * w, you.z - 3.9f + 1.6f * w), T(you.x - .3f, you.y + 2.1f + .5f * w, you.z + .5f), 50, -2);
            mix.FogClear = 7; mix.Top = Color.Lerp(mix.Top, H("FFE3A2"), warm); mix.Mid = Color.Lerp(mix.Mid, H("FFE8B4"), warm); mix.Low = Color.Lerp(mix.Low, H("FFF0CC"), warm * .8f); mix.Haze = Color.Lerp(mix.Haze, H("FFF0CE"), warm); mix.KeyColor = Color.Lerp(mix.KeyColor, H("FFDDA0"), warm); mix.KeyPower = .7f + .8f * warm; mix.Key = new Vector2(150, 62);
        }
        /// <summary>The others, on their way up past you.</summary>
        void Others(float t)
        {
            for (int i = 0; i < 30; i++)
            {
                float s = i * .618034f % 1, q = i * .754877f % 1, z = 4.5f + 17 * s, x = (q - .5f) * 2 * z, high = z * .66f + 1.5f, y = Mathf.Lerp(-high, high, (i * .5698f + t * (1.1f + q) * .5f / high) % 1), a = t * 1.3f + i * 2; if (z < 8) x += x < 0 ? -2.2f : 2.2f;
                G.Sky.DrawExtra(i * 5 % 12, Eruption.Basis(pos + rot * new Vector3(x, y, z), new Vector3(Mathf.Sin(a) * .2f, 1, Mathf.Cos(a * .8f) * .2f).normalized, i + t * .3f, .95f + .4f * q), new Vector4(0, 0, s, .6f));
            }
        }

        void Above(float t)
        {   // out. Wide, long, and for once nobody says anything. The glow is behind it, the light is where it looks best
            float s = t - Sun; Wear(white, gold, S(-.1f, 1.2f, s), s < .25f ? 0 : 3); town.Lamps = .5f; meet.Show(false, false); town.Room = s < 4 * Gold ? 2.4f : 1;
            if (s < 4 * Gold)
            {
                float k = s / (4 * Gold), y = Mathf.Lerp(Floating - 52, Floating, 1 - Mathf.Pow(1 - Mathf.Clamp01(s / 9.6f), 2.1f)), a = (207 - 38 * E(0, 1.1f, k)) * Mathf.Deg2Rad; Stand(y, 0); mix.Key = new Vector2(a * Mathf.Rad2Deg - 66, 30); town.Pouring = .5f * (1 - k); Aim(There + new Vector3(Mathf.Sin(a) * (104 - 18 * k), SeaLevel + 10 + 8 * k, Mathf.Cos(a) * (104 - 18 * k)), There + new Vector3(0, SeaLevel + 27 + 11 * E(0, 1, k), 0), 46);
            }
            else if (s < 6 * Gold) { float k = (s - 4 * Gold) / (2 * Gold); Stand(Floating, 0); Aim(T(Mathf.Lerp(13.6f, 11.4f, k), 6.5f + .5f * k, Mathf.Lerp(10, 12.4f, k)), T(Mathf.Lerp(9.6f, 8.8f, k), 5.7f, 6.6f), 36); }
            else { float k = (s - 6 * Gold) / (2 * Gold), e = E(-.15f, 1.1f, k); Stand(Floating, 0); Aim(T(Mathf.Lerp(13, 1.5f, e), Mathf.Lerp(20, 7.5f, e), Mathf.Lerp(56, 33, e)), T(Mathf.Lerp(0, -.2f, e), Mathf.Lerp(8, 3.6f, e), Mathf.Lerp(0, 11, e)), 42); }
        }

        // ---------------------------------------------------------------- the garden

        static readonly string[] Lines = { "N Oh. <i>There</i> you are.", "Y Hello, Nan. I found it.", "N I can see that.", "N It's stopped raining." };
        static readonly float[] When = { 98.45f, 104.2f, 107.9f, 111.1f };

        void Garden(float t)
        {
            Wear(gold, gold, 0, 3); town.Lamps = .5f; Stand(Floating, 0); float d = t - Door; town.DoorOpen = E(1.3f, 3.1f, d) + .03f * Mathf.Exp(-Mathf.Max(0, d - 3) * 3) * Mathf.Sin(Mathf.Max(0, d - 3) * 9); var step = meet.Step; var gate = meet.Gate; meet.Show(d > 1.2f, t > 91);
            float up = S(88.6f, 90.4f, t) * (1 - .55f * S(99.5f, 104, t)), shade = S(88.3f, 89.4f, t) * (1 - S(101.8f, 103, t)); meet.PoseNan(d - 1.3f, up, shade, S(99, 100, t));
            // you: a dot in the sky, then a figure, then two odd wellies on the path
            float fall = Mathf.Clamp01((t - 91.3f) / (103.4f - 91.3f)), e = 1 - Mathf.Pow(1 - fall, 2.1f), air = 1 - S(.965f, 1, fall); var you = gate + new Vector3(Mathf.Sin(fall * 9) * 7 * (1 - fall) + 10 * (1 - e), 0, 0) + Vector3.Lerp(new Vector3(0, 44, 62), Vector3.zero, e);
            meet.PoseYou(you, 180 + 20 * Mathf.Sin(fall * 7) * air, air, 10 * Mathf.Sin(t * 1.5f) * air, Mathf.Lerp(-8, 6, S(103, 105, t)), 1 + 1.4f * (1 - e)); if (fall >= 1 && Once(1) > 0) { Fx.Puff(T(gate.x, gate.y, gate.z), Vector3.up * .5f, new Color(1, .95f, .85f, .7f), .8f, 7); Sfx.Ui("land", .5f); }

            var n = meet.Nan.localPosition;
            if (t < 88.3f) { float k = (t - Door) / 6; Aim(T(step.x + 1.5f - 1.1f * k, step.y + 1.35f, step.z + 7.4f - 1.7f * k), T(step.x + .05f, step.y + 1.2f, step.z), 32); }
            else if (t < 91.3f) { float k = (t - 88.3f) / 3; Aim(T(n.x + 1.6f - .3f * k, n.y + .8f, n.z + 2.9f), T(n.x, n.y + 1.28f, n.z), 30); }
            else if (t < 98.3f) { Aim(T(n.x + .40f, n.y + 1.02f, step.z + .10f), T(you.x, you.y + 1.6f, you.z), 56); rot *= Quaternion.Euler(4, -3, 0); }
            else if (t < 101.7f) { float k = (t - 98.3f) / 3.4f; Aim(T(n.x + .7f, n.y + 1.0f, n.z + 2.3f - .25f * k), T(n.x - .05f, n.y + 1.3f, n.z), 30); }
            else { float k = E(101.7f, 119, t); var mid = (gate + n) * .5f; Aim(T(mid.x + 6.4f + 2.4f * k, mid.y + 1.15f + .9f * k, mid.z + 1.6f + 1.4f * k), T(mid.x, mid.y + 1.35f + .4f * k, mid.z), 40); }
            Talk(t); Hop(t);
        }

        void Talk(float t)
        {
            int at = -1; for (int i = 0; i < When.Length; i++) if (t >= When[i]) at = i; var radio = G.Ui.Radio; if (at < 0) return; string s = Lines[at]; bool nan = s[0] == 'N'; string text = s.Substring(2), plain = at == 0 ? "Oh. There you are." : text;
            if (at != line) { if (line < 0) radio.Open(true); line = at; heard = 0; } float age = t - When[at]; int letters = Mathf.Min(plain.Length, (int)(age * (at == 0 ? 11 : 17))); for (; heard < letters; heard++) if (char.IsLetter(plain[heard]) && heard % 2 == 0) Sfx.Mumble(nan ? 1 : 0, char.ToLowerInvariant(plain[heard]));
            radio.Line(nan, text, letters);
        }
        int heard;

        /// <summary>Crumpet knows where the kettle is.</summary>
        void Hop(float t)
        {
            if (G.Frogs.Count == 0) return; var r = G.Frogs[0].Rig; float a = t - 112.2f; if (a < 0) { r.Pos = There + Vector3.down * 40; r.Apply(0); return; }
            const float beat = .62f; int i = (int)(a / beat); float u = a / beat - i; Vector3 P(int k) { var g = meet.Gate; float z = g.z + 1.4f - k * .95f; var s = meet.Step; float y = z > s.z + 1.6f ? g.y : z > s.z + .2f ? Mathf.Lerp(s.y, g.y, (z - s.z - .2f) / 1.4f) : s.y; return T(s.x - .25f + .2f * Mathf.Sin(k * 2), y, z); }
            float f = Mathf.Clamp01((u - .3f) / .7f); r.Pos = Vector3.Lerp(P(i), P(i + 1), f) + Vector3.up * (1.5f * f * (1 - f)); r.Yaw = 180; r.Pitch = f > 0 ? -30 * (1 - 2 * f) : -6; r.Roll = 0; r.Squash = f > 0 ? 1.08f : 1 - .3f * Mathf.Sin(u / .3f * Mathf.PI); r.Smear = 1; r.Legs = f > 0 && f < .8f ? 1 : 0; r.Arms = f > 0 ? -.6f : 0; r.Jaw = 0; r.ShutL = r.ShutR = 0; r.Tongue = 0; r.Gaze = r.Pos + Vector3.back * 5; r.Apply(Clock.Dt);
            if (u < .1f && i != hopped) { hopped = i; if (i < 8) Sfx.Ui("hop", .5f); }
        }
        int hopped = -1;

        // ---------------------------------------------------------------- credits

        Vector3 lastPos; Quaternion lastRot; float lastFov;
        public void Credits() { lastPos = pos; lastRot = rot; lastFov = fov; }
        /// <summary>Round and round the sunny town while the names go by.</summary>
        public void Circle(float t)
        {
            G.Ui.Radio.Close(); Garden(End + t); float k = E(0, 7, t), a = (20 + t * 3.1f) * Mathf.Deg2Rad, d = Mathf.Lerp(40, 118, k); mix.Key.x = Mathf.Max(28, a * Mathf.Rad2Deg - 42); var eye = There + new Vector3(Mathf.Sin(a) * d, Floating + 4 + 8 * k, Mathf.Cos(a) * d); Aim(eye, There + new Vector3(0, Floating + 17, 0), 50);
            var side = rot * Vector3.right; rot = Quaternion.LookRotation(There + new Vector3(0, Floating + 17, 0) - side * (27 * k) - eye); pos = Vector3.Lerp(lastPos, pos, k); rot = Quaternion.Slerp(lastRot, rot, E(0, 5, t)); fov = Mathf.Lerp(lastFov, 50, k); town.Pose(town.Root.position, town.Root.rotation); now = End + t;
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>Moves everything to second t of the song. True when the story has been told.</summary>
        public bool Tick(float was, float t, Eruption eruption)
        {
            now = t; var ui = G.Ui; float light = Mathf.Max(1 - Mathf.Abs(t - Cut) / .05f, Mathf.Max(0, 1 - Mathf.Abs(t - Sun) / .9f)); ui.Fade(t > Music.FinaleCloud ? light * .9f : 0, Color.white);
            if (t < Cut) Eyes(t); else Town(t); return t >= End;
        }
        public void Draw(float t, Eruption eruption)
        {
            if (!away) { if (now >= Music.FinaleErupt) { eruption.Draw(now - Music.FinaleErupt, G.Stand.Mouth, pos); Brollies(now); } return; }
            town.Draw(drift, pos, now > Door && now < End); if (now >= Sun) sea.Draw(); else if (now > Alone) Others(now);
        }
        public bool Place(Transform cam) { cam.SetPositionAndRotation(pos, rot); G.Cam.fieldOfView = fov; return true; }
    }
}
