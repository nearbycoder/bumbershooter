using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// The Red One, the silence at 999,999 and the ending. This is the running order; the parts are RedOne, Errand, Eruption, Mizzle, CloudSea, Meeting and Shots.
    /// Until the song is over it has not happened: leave halfway and you come back to one red umbrella in an empty sky.
    /// </summary>
    public sealed class Finale
    {
        enum Act { None, Hush, Coming, Waiting, Shot, Falling, Fetched, Yours, Song, Credits }

        const float Ahead = 12, Height = 7, Near = 7, Flight = 2.5f, FirstPass = 240, SkipHold = 1.3f;
        const string Seen = "bs.ending";

        readonly RedOne red = new RedOne(); readonly Farewell farewell = new Farewell(); Errand errand; Eruption eruption; Shots shots; Held held; Transform boot;
        Act act; float t, passAt, passT = -1, passSide = 1, unseen, skip; Vector3 anchor, hover, foot, hitAt, bootFrom, heading = Vector3.forward, bootAt, bootWas; Quaternion struck; int bootColor; bool quiet, sounded, banked, erupted, firing = true; float lastSong, raw; int asked = -9, frame = -1;
        static Game G => Game.I;

        // ---------------------------------------------------------------- what the others may ask

        /// <summary>The ending holds the camera: nobody else moves it, the launcher stays down.</summary>
        public bool OwnsCamera => act is Act.Shot or Act.Song or Act.Credits;
        /// <summary>No shooting just now, there is something to look at.</summary>
        public bool Lowered => act is Act.Hush or Act.Coming or Act.Falling or Act.Fetched or Act.Yours || act == Act.Shot && t > .45f;
        /// <summary>One boot, and the ending decides when it flies.</summary>
        public bool HoldsFire => act is Act.Waiting or Act.Shot;
        /// <summary>It is here, whatever it wants.</summary>
        public bool Passing => passT >= 0;
        /// <summary>Whatever your hand reaches for now is the Red One.</summary>
        public bool Reaching => act is Act.Fetched or Act.Yours;
        /// <summary>Anything of the ending going on.</summary>
        public bool Running => act != Act.None;
        /// <summary>What Crumpet looks up at once she has nothing left to fetch.</summary>
        internal Vector3 Eyes => held != null ? held.Brolly.position : G.Player.Eye;
        /// <summary>It is waiting for you to press something.</summary>
        internal bool Asks => Time.frameCount - asked < 3;
        /// <summary>Seconds into the song, or -1.</summary>
        internal float Song => act is Act.Song ? lastSong : -1;

        public Finale() { Events.LastOne += () => { if (act == Act.None) Begin(Act.Hush); }; Events.PlaceChanged += _ => { if (act != Act.None) Clean(); Leave(); float s = (float)G.P.seconds; passAt = Mathf.Clamp(passAt, s + 100, s + 300); if (G.P.finished && !G.P.calls.Contains(Calls.Stinger)) parasol = 3.2f; }; passAt = FirstPass; }

        void Begin(Act a) { act = a; t = 0; }
        void Ask(Glyph g, string words) { asked = Time.frameCount; G.Ui.Hud.Prompt(g, words); }
        static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        // ---------------------------------------------------------------- the running order

        public void Tick(float dt)
        {
            var p = G.P; raw = Time.frameCount == frame ? 0 : Clock.Raw; frame = Time.frameCount;      // however often the world steps in a frame, real time passes once
            if (G.State == GameState.Title) { if (act != Act.None) { Clean(); Undo(); G.Arrive(); } if (Passing) Leave(); if (p.finished) G.Place.Clearing = 1; return; }
            if (act == Act.None)
            {
                if (p.finished) { G.Place.Clearing = 1; Visit(dt); return; }
                if (p.redCaught) { Undo(); G.Stand.Rebuild(); }
                if (p.OnlyRedLeft && G.State == GameState.Playing) Begin(Act.Hush); else { Visit(dt); return; }
            }
            t += dt;
            switch (act)
            {
                case Act.Hush: Hush(dt); break;
                case Act.Coming: Come(dt); break;
                case Act.Waiting: Wait(dt); break;
                case Act.Shot: Fly(dt); break;
                case Act.Falling: Fall(); break;
                case Act.Fetched: errand.Tick(dt); Watch(red.Pos); Take(); break;
                case Act.Yours: Yours(dt); break;
                case Act.Song: Sing(dt); break;
                case Act.Credits: Roll(dt); break;
            }
        }

        /// <summary>Everyone looks at it.</summary>
        void Watch(Vector3? at) { Frogs.Watch = at; G.Crew.Watch = at; }

        // ---------------------------------------------------------------- A. it passes by

        void Visit(float dt)
        {
            var p = G.P; bool free = G.State == GameState.Playing && !G.Ui.Modal && !G.Ui.Ceremony.IsOpen && G.Player.Holding < 0 && !G.Calls.Talking && !G.Calls.Ringing;
            if (!Passing)
            {
                if (p.finished || p.place < 1 || p.seconds < Mathf.Max(FirstPass, passAt) || !free) return;
                passT = 0; passSide = Random.value < .7f ? 1 : -1; anchor = G.Player.Pos; red.Appear(anchor + RedOne.Pass(p.place, 0, passSide, out _)); unseen = 0;
            }
            if (G.State != GameState.Playing) { Leave(); return; }
            passT += dt; float u = passT / RedOne.Length(p.place); anchor = Vector3.Lerp(anchor, G.Player.Pos, Clock.Ease(.8f)); red.Fly(anchor + RedOne.Pass(p.place, u, passSide, out float bow), dt, bow, G.Player.Eye);
            float near = Mathf.InverseLerp(48, 12, (red.Pos - G.Player.Eye).magnitude); Sfx.Hold("red", near, 1); Watch(red.Pos); G.Boots.Shy = red.Pos; G.Boots.ShyRadius = 4.5f;
            if (near > .8f && Vector3.Dot((red.Pos - G.Player.Eye).normalized, G.Player.Aim) > .82f && (unseen += dt) > .5f) Stickers.Give("red");
            if (u >= 1) { passAt = (float)p.seconds + Random.Range(180f, 300f); Leave(); }
        }
        /// <summary>For the stage manager: it comes now.</summary>
        internal void Summon() { passT = 0; anchor = G.Player.Pos; passSide = 1; red.Appear(anchor + RedOne.Pass(Mathf.Max(1, G.P.place), 0, 1, out _)); }
        void Leave() { if (!Passing) return; passT = -1; red.Hide(); Watch(null); G.Boots.Shy = null; }

        // ---------------------------------------------------------------- B. 999,999

        void Hush(float dt)
        {
            if (!quiet) { quiet = true; Leave(); G.Sky.Emptying = true; farewell.Begin(G.Player.Pos); }
            Still(dt); if (t > 4 && G.P.calls.Contains(Calls.LastOne) && !G.Calls.Talking) { Begin(Act.Coming); hover = Hover(); red.Appear(RedOne.Down(0, hover)); }
        }
        /// <summary>The rain stops where it is.</summary>
        void Still(float dt) { farewell.Gather(G.Player.Pos); G.Place.Clearing = Mathf.MoveTowards(G.Place.Clearing, .62f, dt * .09f); G.Place.Quiet = Mathf.MoveTowards(G.Place.Quiet, 1, dt * .11f); }

        // ---------------------------------------------------------------- C. it comes down, and you get one shot

        Vector3 Hover() { var at = G.Player.Pos + heading * Ahead; at.y = Height; return at; }
        void Come(float dt)
        {
            Still(dt); hover = Vector3.Lerp(hover, Hover(), Clock.Ease(1)); float u = t / RedOne.Descent; red.Fly(RedOne.Down(Mathf.Min(1, u), hover), dt, 0, default, 40 * (1 - u)); Watch(red.Pos); Sfx.Hold("red", .25f + .75f * u);
            if (u >= 1) Begin(Act.Waiting);
        }

        void Wait(float dt)
        {
            var eye = G.Player.Eye; var to = (red.Pos - eye).normalized; float seen = Vector3.Dot(to, G.Player.Aim); Still(dt); Sfx.Hold("red", .8f);
            // turn your back on it and it drifts round to where you can see it
            unseen = seen < .72f ? unseen + dt : 0; if (unseen > 2.5f) heading = Vector3.Slerp(heading, Quaternion.Euler(0, G.Player.Yaw, 0) * Vector3.forward, Clock.Ease(.7f)).normalized;
            hover = Vector3.Lerp(hover, Hover(), Clock.Ease(.9f)); red.Fly(RedOne.Wait(t, hover, out float bow), dt, bow, eye, 9); Watch(red.Pos);
            bool press = GameInput.Now.Fire && !firing && !G.Ui.Modal; firing = GameInput.Now.Fire; if (G.Ui.Modal) return;
            if (t > 10 && seen > .72f) Ask(Glyph.Fire, "Go on, then");
            if (!press || !G.Launcher.Ready || t < .6f) return;
            if (seen < .80f) { Sfx.Ui("load", .5f, .8f); return; }                               // not over there
            bootColor = G.Launcher.Single(); bootFrom = bootAt = bootWas = G.Launcher.Muzzle; hitAt = red.Pos; struck = red.Rot; foot = G.Player.Pos + Flat(hitAt - G.Player.Pos).normalized * Near; foot.y = 0; foot = G.Sky.Open(foot); sounded = false; Begin(Act.Shot);
            if (!boot) boot = Models.Spawn("boot", null, default, 0, 1.15f); boot.gameObject.SetActive(true); Models.Tint(boot, Boots.Rubber[bootColor], Boots.Sole[bootColor], Color.white);
        }

        /// <summary>t runs in real seconds here: the world is slow, the story is not.</summary>
        void Fly(float dt)
        {
            t += raw - dt; float k = t / Flight; Clock.Slow = k < 1 ? Mathf.Lerp(1, .13f, S(0, .3f, t)) : Mathf.Lerp(.13f, .5f, S(.7f, 1.5f, t - Flight)); Watch(red.Pos);
            if (k < 1)
            {
                red.Fly(RedOne.Wait(10 + t * .12f, hover, out _), dt, 0, default, 4); hitAt = red.Pos; struck = red.Rot; float e = Mathf.Lerp(k, k * k * (3 - 2 * k), .35f); bootWas = bootAt; bootAt = Vector3.Lerp(bootFrom, hitAt, e) + Vector3.up * (1.3f * Mathf.Sin(e * Mathf.PI));
                var way = hitAt - bootFrom; boot.SetPositionAndRotation(bootAt, Quaternion.LookRotation(way) * Quaternion.Euler(k * 560, k * 60, 20)); Fx.Stroke(bootAt - (bootAt - bootWas).normalized * .25f, bootAt - (bootAt - bootWas).normalized * (1.9f * S(0, .2f, k)), new Vector4(1, .97f, .9f, .5f), .16f, .3f); return;
            }
            if (!sounded)
            {
                sounded = true; Sfx.Ui("last_hit"); Fx.Snap(hitAt, BrollyLook.Tint(Cast.Red), 1.7f); Fx.Smack(hitAt - (hitAt - bootFrom).normalized * .4f, 1.5f); GameInput.Rumble(1, 1, .35f);
                for (int i = 0; i < 9; i++) { var d = Quaternion.AngleAxis(i * 40, hitAt - bootFrom) * Vector3.up; Fx.Streak(hitAt + d * .9f, hitAt + d * (1.9f + i % 3 * .5f), new Color(1, .93f, .8f), .05f, .22f); }
            }
            float a = t - Flight; bootAt += new Vector3(0, 2.2f - 5 * a, 0) * raw * .6f - (hitAt - bootFrom).normalized * (raw * 1.1f); boot.position = bootAt; boot.Rotate(220 * raw, 90 * raw, 0);
            red.Wear(hitAt + (hitAt - bootFrom).normalized * (.5f * (1 - Mathf.Exp(-a * 5))), Quaternion.AngleAxis(-26 * (1 - Mathf.Exp(-a * 5)), Vector3.Cross(Vector3.up, hitAt - bootFrom)) * struck, RedOne.Size * (1 + .12f * Mathf.Exp(-a * 8)), Mathf.Clamp(a * 1.15f - .12f, -.15f, .55f), 1, Mathf.Exp(-a * 5));
            if (a < 1.05f) return; hitAt = red.Pos; struck = red.Rot; Begin(Act.Falling); G.Player.Yaw = Yaw(hitAt); G.Player.Pitch = Pitch(hitAt); sounded = false;
        }
        float Yaw(Vector3 at) { var d = at - G.Player.Eye; return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; }
        float Pitch(Vector3 at) => Mathf.Asin((at - G.Player.Eye).normalized.y) * Mathf.Rad2Deg;

        void Fall()
        {
            Clock.Slow = Mathf.MoveTowards(Clock.Slow, 1, raw * .7f); float k = t / RedOne.Falling; Watch(red.Pos);
            if (boot && boot.gameObject.activeSelf) { bootAt += new Vector3(-heading.x, -7 * t, -heading.z) * Clock.Dt; boot.position = bootAt; boot.Rotate(260 * Clock.Dt, 0, 0); if (bootAt.y < 0) { boot.gameObject.SetActive(false); Fx.Splash(bootAt, .8f); G.Place.Ripple(bootAt, .7f); Sfx.At("splash_m", bootAt, .6f); } }
            if (k < 1)
            {   // your eyes go with it, unless you would rather look elsewhere
                red.Fall(k, hitAt, foot, struck); float pull = Clock.Ease(3) * (1 - Mathf.Clamp01(GameInput.Now.Look.magnitude * 3)); G.Player.Yaw += Mathf.DeltaAngle(G.Player.Yaw, Yaw(red.Pos)) * pull; G.Player.Pitch += (Pitch(red.Pos) - G.Player.Pitch) * pull; return;
            }
            if (!sounded) { sounded = true; Sfx.At("thunk", foot); Sfx.At("splash_s", foot); Fx.Splash(foot, 1.1f); Fx.Ring(foot, 1.8f); G.Place.Ripple(foot, 1); Clock.Slow = 1; }
            red.Stand(t - RedOne.Falling, foot); if (t < RedOne.Falling + 1.2f || G.Frogs.Count == 0) return;
            errand = new Errand(G.Frogs[0], red, foot); Begin(Act.Fetched);
        }

        // ---------------------------------------------------------------- D. the same gesture as the first minute

        void Take()
        {
            if (!errand.Offers || G.Ui.Modal) return; var to = errand.Face + Vector3.up * .4f - G.Player.Eye; float seen = Vector3.Dot(to.normalized, G.Player.Aim); if (seen < .45f || to.magnitude > 9) return;
            if (GameInput.Now.Interact) { GameInput.Now.Interact = false; Grab(); return; }
            Ask(Glyph.Interact, "Take");
        }
        void Grab() { errand.Taken(); Sfx.Ui("take"); held = new Held(red.Prop); foreach (var x in red.Prop.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = Water.Layer; Watch(null); Begin(Act.Yours); firing = true; }

        void Yours(float dt)
        {
            errand?.Tick(dt); Still(dt); if (G.Ui.Modal) return; bool press = GameInput.Now.Interact || GameInput.Now.Fire && !firing; firing = GameInput.Now.Fire;
            if (t < .9f) return; if (!press) { Ask(Glyph.Interact, "Open it"); return; } GameInput.Now.Interact = false; Open();
        }

        // ---------------------------------------------------------------- E, F, G. the song

        void Open()
        {
            Begin(Act.Song); lastSong = ahead = silent = 0; banked = erupted = false; G.State = GameState.Finale; Music.PlayFinale(); eruption ??= new Eruption(); shots ??= new Shots(red.Prop, held); shots.Start(); Sfx.Ui("float_open"); G.Boots.Reset();
        }
        float ahead, silent;
        void Sing(float dt)
        {
            if (Music.FinaleTime > 0) silent = 0; else if ((silent += raw) > 4) ahead += raw;      // the band never turned up: go on without
            float song = (Music.FinaleTime >= 0 ? Music.FinaleTime : lastSong - ahead + raw) + ahead; float was = lastSong; lastSong = Mathf.Max(song, lastSong); errand?.Tick(dt);
            G.Place.Clearing = Mathf.MoveTowards(G.Place.Clearing, song > 9 ? .8f : .62f, raw * .12f); G.Place.Quiet = Mathf.MoveTowards(G.Place.Quiet, .42f, raw * .45f);   // the sun is being saved for later
            Clock.Slow = song > Music.FinaleBreath && song < Music.FinaleErupt ? Mathf.Lerp(1, .03f, S(0, .4f, song - Music.FinaleBreath)) : 1;
            if (!banked && song > Shots.Counts) { banked = true; G.P.BankRed(); Stickers.Give("red"); }
            if (!erupted && song >= Music.FinaleErupt) { erupted = true; errand = null; if (song < Music.FinaleErupt + 1) shots.Burst(); }
            if (shots.Tick(was, lastSong, eruption)) Home();
            if (Skips()) Home();
        }

        /// <summary>Seen it before? Hold the button.</summary>
        bool Skips()
        {
            if (PlayerPrefs.GetInt(Seen, 0) == 0) return false; bool on = (GameInput.Now.Float || UnityEngine.InputSystem.Touchscreen.current?.primaryTouch.press.isPressed == true) && !G.Ui.Modal; skip = Mathf.MoveTowards(skip, on ? 1 : 0, raw / (on ? SkipHold : .4f)); G.Ui.Credits.Skip(skip); if (skip < 1) return false; skip = 0; G.Ui.Credits.Skip(0); return true;
        }

        // ---------------------------------------------------------------- H. credits, a parasol, and a warm day

        /// <summary>From here on it has happened.</summary>
        void Home()
        {
            if (!banked) { banked = true; G.P.BankRed(); Stickers.Give("red"); } var p = G.P; p.finished = true; p.place = Economy.Places.Length - 1; for (int i = 0; i <= Calls.LastOne; i++) if (!p.calls.Contains(i)) p.calls.Add(i); Save.Write(p); Events.Finished?.Invoke(); G.Ui.Radio.Close();
            if (shots.Arrived) { Begin(Act.Credits); G.Ui.Credits.Open(); shots.Credits(); } else Free();
        }
        void Roll(float dt)
        {
            shots.Circle(t); PlayerPrefs.SetInt(Seen, 1); if (G.Ui.Credits.Done || Skips()) Free();
        }
        void Free()
        {
            PlayerPrefs.SetInt(Seen, 1); PlayerPrefs.Save(); G.Ui.Credits.Close(); Clean(); G.Arrive(); G.Place.Clearing = 1; G.State = GameState.Playing; GameInput.CaptureMouse(true); passAt = float.MaxValue; G.Ui.Fade(1, Color.white); white = 1; if (!G.P.calls.Contains(Calls.Stinger)) parasol = 3.2f;
        }
        float white, parasol;

        // ---------------------------------------------------------------- tidying up

        void Undo() { var p = G.P; if (p.finished || !p.redCaught) return; p.redCaught = false; p.total = Economy.Goal - 1; }
        void Clean()
        {
            Begin(Act.None); if (G.State == GameState.Finale) G.State = GameState.Playing; Clock.Slow = 1; held?.LetGo(); held = null; errand = null; shots?.Destroy(); shots = null; foreach (var x in red.Prop.GetComponentsInChildren<Transform>(true)) x.gameObject.layer = 0; red.Hide(); if (boot) boot.gameObject.SetActive(false); Watch(null); G.Boots.Shy = null; G.Place.Stage = null; G.Place.Quiet = 0; G.Ui.Credits.Close(); if (G.Ui.Radio.Bare) G.Ui.Radio.Close(); heading = Vector3.forward; firing = true; quiet = false; G.Cam.fieldOfView = 65;
            if (G.Ui.Hud != null) G.Ui.Fade(0, Color.white);
        }

        // ---------------------------------------------------------------- pictures

        /// <summary>After the cameras are set: whatever of the ending is not a GameObject. And the white that is left over from the credits.</summary>
        public void Draw()
        {
            if (white > 0) { white = Mathf.Max(0, white - Clock.Raw * .45f); G.Ui.Fade(Mathf.SmoothStep(0, 1, white), Color.white); }
            if (parasol > 0 && G.P.finished && G.State == GameState.Playing && !G.Paused && (parasol -= Clock.Raw) <= 0) G.Calls.Force(Calls.Stinger);
            if (act is Act.Hush or Act.Coming or Act.Waiting) farewell.Draw(); else if (act == Act.Song || act == Act.Credits) shots.Draw(lastSong, eruption);
        }

        /// <summary>True while the ending holds the camera.</summary>
        public bool PlaceCamera(Transform cam)
        {
            if (act == Act.Song || act == Act.Credits) return shots.Place(cam);
            if (act is not (Act.Shot or Act.Falling or Act.Yours)) return false;
            if (act == Act.Yours) G.Player.GripAmount = 0;
            G.Player.PlaceCamera();
            if (act == Act.Yours) { Hold(cam); return true; }
            // the gentlest of hands under your chin: both of them in the picture, the boot and where it is going
            float e = act == Act.Shot ? S(.25f, 1.5f, t) : 1 - S(0, .9f, t); if (e <= 0) return true; float after = act == Act.Shot ? S(Flight, Flight + .8f, t) : 1; var eye = G.Player.Eye; var mark = Vector3.Lerp(Vector3.Lerp(bootAt, hitAt, .62f), red.Pos, after);
            var at = eye + (hitAt - eye) * (.20f * e) + Vector3.up * (.25f * e) + Vector3.Cross(Vector3.up, (hitAt - eye).normalized) * (-.9f * e); cam.SetPositionAndRotation(at, Quaternion.Slerp(cam.rotation, Quaternion.LookRotation(mark - at), e)); G.Cam.fieldOfView = Mathf.Lerp(G.Cam.fieldOfView, 40, e); return true;
        }

        /// <summary>Shut, in your fist, at the side of your view, as light as a stick.</summary>
        void Hold(Transform cam)
        {
            float rise = Mathf.Clamp01(t / .55f); rise = 1 + (rise - 1) * (rise - 1) * (2.2f * (rise - 1) + 1.2f); var grip = cam.rotation * new Vector3(-.30f, Mathf.Lerp(-1.1f, -.36f, rise) + .012f * Mathf.Sin(Clock.Now * 1.5f), .92f); var shaft = cam.rotation * Quaternion.Euler(6 + 2 * Mathf.Sin(Clock.Now * .9f), 0, -15 + 30 * (1 - rise));
            held.Place(cam.position, grip, shaft, 40 + 60 * (1 - rise), .82f, 1, .12f, Mathf.Max(0, .4f - t) * .5f);
        }

        // ---------------------------------------------------------------- for the stage manager

        internal void StageRed() { G.P.redCaught = false; G.P.total = Economy.Goal - 1; if (!G.P.calls.Contains(Calls.LastOne)) G.P.calls.Add(Calls.LastOne); Clean(); Events.TotalChanged?.Invoke(G.P.total); Begin(Act.Hush); t = 5; }
        /// <summary>Straight to some second of the song.</summary>
        internal void StageSong(float second)
        {
            StageRed(); G.Sky.Emptying = true; red.Appear(default); G.Place.Clearing = .62f; errand = new Errand(G.Frogs[0], red, G.Player.Pos + Vector3.forward * 5); Grab(); Open(); ahead = second; lastSong = Mathf.Max(0, second - .001f); if (second > Music.FinaleErupt) { erupted = true; errand = null; }
        }
        internal bool Over => act == Act.None && G.P.finished;
    }
}
