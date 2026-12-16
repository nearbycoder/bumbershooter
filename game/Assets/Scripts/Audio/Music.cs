using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// Layered music per place plus the weather beds. Four stems of one piece play in step and fade in with Intensity, always from a bar line
    /// and over two bars. It follows the game by itself (title, place, sky, shop, weather); the story asks for Hush and PlayFinale.
    /// The score and its band live in audio/score.py and audio/music.py.
    /// </summary>
    public static class Music
    {
        public static float Volume = .8f;
        /// <summary>0 quiet start .. 1 sky full of brollies: brings layers in. Worked out here every frame.</summary>
        public static float Intensity;
        /// <summary>0..1 fades the rain bed. How hard each place rains comes from its Mood, and Clearing stops it.</summary>
        public static float Rain = 1;

        // Big moments of the finale, in seconds of FinaleTime. Bars and beats in docs/SOUND.md.
        public const float FinaleBreath = 13.0f, FinaleErupt = 15.4f, FinaleCloud = 49.7f, FinaleSun = 60.5f, FinaleDoor = 82.3f, FinaleThere = 95.0f, FinaleHome = 102.5f, FinaleEnd = 109.5f;
        /// <summary>Seconds into the finale, -1 when it is not playing. Follows what you hear, and the game clock in frame-locked captures.</summary>
        public static float FinaleTime { get; private set; } = -1;

        /// <summary>One piece: bars x seconds per bar is the loop, the file carries a ring-out after that.</summary>
        sealed class Piece { public string Name; public int Stems, Bars, Phrase; public double Bar, Loop; public float Gain; }
        static Piece Stems(string name, int bars, double bar, int phrase = 8) => new Piece { Name = name, Stems = 4, Bars = bars, Phrase = phrase, Bar = bar, Loop = bars * bar, Gain = 1 };
        static readonly Piece[] places = { Stems("bottom", 24, 240 / 92.0), Stems("row", 32, 2.4), Stems("gale", 64, 120 / 116.0, 16), Stems("eye", 32, 240 / 108.0) };
        static readonly Piece title = new Piece { Name = "title", Stems = 1, Bar = 240 / 84.0, Loop = 16 * 240 / 84.0, Gain = 1 };
        static readonly Piece last = new Piece { Name = "last", Stems = 1, Bar = 5, Loop = 20, Gain = .9f };
        static readonly Piece finale = new Piece { Name = "finale", Stems = 1, Bar = 1, Loop = 0, Gain = 1.5f };

        const float RingOut = 4;        // seconds every file carries after its loop
        const float Level = .6f;        // files are mastered to -16 LUFS so they survive encoding; in the game they sit under the boots

        /// <summary>A piece being played: two sources per stem take turns, each pass scheduled on the audio clock while the last one rings out.</summary>
        sealed class Deck
        {
            public readonly Piece P; public float Fade, FadeTo = 1, FadeRate = 1, Hold; public bool Dead;
            readonly AudioSource[] src; readonly Tape[] load; readonly float[] gain = new float[4], want = new float[4];
            double start = -1; int pass = -1, bar = -1, lost;

            public Deck(Piece p, float delay)
            {
                P = p; Hold = delay; src = new AudioSource[p.Stems * 2]; load = new Tape[p.Stems];
                for (int i = 0; i < p.Stems; i++) { load[i] = new Tape(p.Stems > 1 ? p.Name + "_" + (i + 1) : p.Name); src[i * 2] = Loop.Voice(root, p.Name + i, null); src[i * 2 + 1] = Loop.Voice(root, p.Name + i, null); }
            }

            public bool Playing => start >= 0;
            public float Time => Playing ? (float)((Halted ? haltAt : napAt >= 0 ? napAt : Now) - start) : -1;
            public bool Halted; double haltAt, napAt = -1;
            /// <summary>The pause menu in the middle of the ending: the band waits with the pictures.</summary>
            public void Halt(bool on)
            {
                if (!Playing || on == Halted) return; Wake(); Halted = on; if (on) haltAt = Now; else start += Now - haltAt;
                foreach (var s in src) if (on) s.Pause(); else s.UnPause();
            }
            /// <summary>The browser tab slept in the middle of the ending: the song stands still where you left it until the audio clock has caught up, and goes on from there.</summary>
            public void Nap(double at) { if (!Playing || Halted || Dead || napAt >= 0) return; napAt = at; foreach (var s in src) s.Stop(); }
            public void Wake() { if (napAt < 0) return; start += Now - napAt; napAt = -1; if (!Dead) Queue(pass, start); }

            bool Ready()
            {
                for (int i = 0; i < load.Length; i++)
                {
                    if (!load[i].Done) return false; var c = load[i].Clip;
                    if (!c)
                    {   // lost on the way: ask for that one again, a little later each time. The ending does not wait, it goes on without a band
                        if (P.Loop > 0 && lost++ < 20) { load[i] = new Tape(P.Stems > 1 ? P.Name + "_" + (i + 1) : P.Name); Hold = Mathf.Min(3 * lost, 20); } else Dead = true; return false;
                    }
                    if (c.loadState != AudioDataLoadState.Loaded) return false; src[i * 2].clip = src[i * 2 + 1].clip = c;
                }
                return true;
            }

            public void Tick(float dt, float master)
            {
                if (Dead) return;
                Fade = Mathf.MoveTowards(Fade, FadeTo, dt * FadeRate); if (FadeTo <= 0 && Fade <= 0) { Free(); return; }
                double dsp = Now;
                if (!Playing) { Hold -= dt; if (Hold > 0 || !Sfx.Awake || !Ready()) return; start = dsp + .1; Queue(0, start); }
                if (P.Loop > 0)
                {
                    double next = start + (pass + 1) * P.Loop;
                    if (dsp > next + P.Loop) { start += Math.Floor((dsp - start) / P.Loop) * P.Loop; pass = -1; next = start; }      // the tab slept: pick up where we would be
                    if (dsp > next - 2) Queue(pass + 1, next);
                }
                int now = Math.Max(0, (int)((dsp - start) / P.Bar)); if (now != bar) { bar = now; Arrange(); }
                for (int i = 0; i < P.Stems; i++)
                {
                    gain[i] = Mathf.MoveTowards(gain[i], want[i], dt / (float)(2 * P.Bar)); float g = gain[i], duck = i >= 2 ? ducked * ducked : ducked;
                    Set(src[i * 2], g * (2 - g) * Fade * duck * master * P.Gain); Set(src[i * 2 + 1], src[i * 2].volume);
                }
            }

            /// <summary>For Dev.AudioDev: every stem sounding now, where it is and how loud.</summary>
            public void Report(Action<string, float, float, float> tell)
            {
                if (!Playing || Dead) return; double t = Now - start;
                for (int i = 0; i < P.Stems; i++) if (src[i * 2].volume > 0) { if (P.Loop <= 0) tell(src[i * 2].clip.name, (float)t, src[i * 2].volume, 1); else { double into = t % P.Loop; tell(src[i * 2].clip.name, (float)into, src[i * 2].volume, 1); if (t > P.Loop && into < RingOut) tell(src[i * 2].clip.name, (float)(into + P.Loop), src[i * 2].volume, 1); } }
            }

            static void Set(AudioSource s, float v) { if (Mathf.Abs(s.volume - v) > .0005f) s.volume = v; }

            void Queue(int n, double at)
            {
                pass = n; double late = Now - at;
                for (int i = 0; i < P.Stems; i++) { var s = src[i * 2 + (n & 1)]; s.Stop(); if (s.clip && late >= s.clip.length) continue; if (late > 0) { s.time = (float)late; s.Play(); } else { s.time = 0; s.PlayScheduled(AudioSettings.dspTime - late); } }
            }

            /// <summary>On every bar line: who plays next. Layers come and go by the size of the sky, and take turns resting so the tune stays welcome.
            /// Under a small sky the tune still looks in: its first phrase opens every other round, the very first one included.</summary>
            void Arrange()
            {
                if (P.Stems == 1) { want[0] = gain[0] = 1; return; }
                int round = bar / P.Bars % 4, inside = bar % P.Bars; bool full = Intensity > .85f, look = round % 2 == 0 && inside < P.Phrase; want[0] = 1; if (bar == 0) gain[0] = .5f;
                want[1] = On(1, .10f); want[2] = round == 2 && !full ? 0 : On(2, .30f); want[3] = look ? 1 : round == 1 && !full ? 0 : On(3, .46f); if (look && inside == 0) gain[3] = Mathf.Max(gain[3], .7f);
            }
            float On(int i, float above) => Intensity > (want[i] > 0 ? above - .06f : above) ? 1 : 0;

            public void In(float seconds) { FadeTo = 1; FadeRate = 1 / Mathf.Max(.05f, seconds); }
            public void Out(float seconds) { FadeTo = 0; FadeRate = 1 / Mathf.Max(.05f, seconds); }
            void Free()
            {
                Dead = true; foreach (var s in src) { s.Stop(); s.clip = null; UnityEngine.Object.Destroy(s.gameObject); }
                if (deck?.P != P && ending?.P != P) foreach (var l in load) l.Free();
            }
        }

        enum Mode { Place, Title, Hush, Finale }
        static Transform root; static Mode mode;
        static double beat, lastDsp, lastReal, upBy, uneven = -1; static float stuck;
        /// <summary>The clock the band plays to: the sound card's, or the game's own when that one is not running (frame-locked films, machines without sound).</summary>
        static double Now => beat;
        static void Count(float dt)
        {
            double dsp = AudioSettings.dspTime, gone = dsp - lastDsp, real = Time.realtimeSinceStartupAsDouble, slept = real - lastReal, was = beat; lastReal = real; stuck = gone == 0 ? stuck + dt : 0; bool dead = Clock.Locked > 0 || stuck > .3f;
            beat += dead ? dt : gone; lastDsp = dsp; Silent = Clock.Locked > 0;
            if (Silent || mode != Mode.Finale) { uneven = -1; return; }
            if (slept > .6) { uneven = real; upBy = real + 4; ending?.Nap(was); }                // a hidden tab still gets a frame a second, or none at all
            else if (uneven >= 0) { if (gone > slept * 2 + .06) uneven = real; if (real - uneven > .5 || real > upBy) { uneven = -1; ending?.Wake(); } }
        }
        /// <summary>Frame-locked capture: nothing reaches the sound card, Dev.AudioDev writes down what would have played.</summary>
        public static bool Silent { get; private set; } static int place; static Deck deck, ending; static readonly List<Deck> leaving = new List<Deck>(); static float neighbour = 20;
        static float ducked = 1, hold = 1; static bool duckAsked;

        // ---------------------------------------------------------------- weather beds

        sealed class Bed { public string Id; public ResourceRequest Load; public Loop Loop; public float Gain, Want; }
        static readonly Bed[] beds = { B("rain_soft", .34f), B("rain_hard", .40f), B("rain_roof", .30f), B("wind_low", .34f), B("wind_high", .22f), B("marsh", .34f), B("harbour", .36f), B("eye_air", .36f) };
        static Bed B(string id, float gain) => new Bed { Id = id, Gain = gain };

        public static void Init()
        {
            root = new GameObject("Music").transform; lastDsp = AudioSettings.dspTime; stuck = 0; mode = Mode.Place; place = 0; deck = ending = null; leaving.Clear(); FinaleTime = -1; Intensity = 0; ducked = hold = 1; duckAsked = false;
            foreach (var b in beds) { b.Load = null; b.Loop = null; b.Want = 0; }
        }

        // ---------------------------------------------------------------- asking

        public static void SetPlace(int index) { place = index; if (mode != Mode.Title) { mode = Mode.Place; StopFinale(1.5f); } }
        public static void PlayTitle() { mode = Mode.Title; StopFinale(1.5f); }
        /// <summary>Softer while the kit roll is open or Nan is talking: drums and tune step back furthest.</summary>
        public static void Duck(bool on) => duckAsked = on;

        /// <summary>Everything fades to a single held note (999,999). Also gets the finale ready, so PlayFinale starts at once.</summary>
        public static void Hush(float seconds)
        {
            mode = Mode.Hush; Swap(last, seconds, seconds * .5f); if (ending == null) ending = new Deck(finale, float.MaxValue);
        }

        public static void PlayFinale()
        {
            mode = Mode.Finale; FinaleTime = 0; if (deck != null) { deck.Out(1.2f); leaving.Add(deck); deck = null; }
            if (ending == null || ending.Playing) { StopFinale(.3f); FinaleTime = 0; ending = new Deck(finale, 0); }
            ending.Hold = 0; ending.Fade = 1;
        }

        static void StopFinale(float seconds) { if (ending != null) { ending.Out(seconds); leaving.Add(ending); ending = null; } FinaleTime = -1; }

        static void Swap(Piece p, float fade, float delay)
        {
            if (deck != null && deck.P == p) return;
            if (deck != null) { deck.Out(fade); leaving.Add(deck); }
            for (int i = 0; i < leaving.Count; i++) if (leaving[i].P == p && !leaving[i].Dead) { deck = leaving[i]; leaving.RemoveAt(i); deck.In(fade); return; }      // still fading out: turn round
            deck = new Deck(p, delay) { FadeRate = 1 / Mathf.Max(.05f, fade) };
        }

        // ---------------------------------------------------------------- every frame

        public static void Tick(float dt)
        {
            if (!root) return; var g = Game.I; Count(dt);
            if (g.State == GameState.Title && mode != Mode.Title) PlayTitle(); else if (g.State == GameState.Playing && mode == Mode.Title) mode = Mode.Place;
            if (mode == Mode.Place && g.State == GameState.Playing && g.P.OnlyRedLeft) Hush(6);                                      // 999,999, also when a save is opened there
            if (mode == Mode.Place) Swap(places[place], deck == null || deck.P == title ? 2.5f : 3.5f, deck == null ? .3f : deck.P == title ? 1 : 2.6f);
            else if (mode == Mode.Title) Swap(title, 2, .4f);

            Feel(g, dt);
            bool quiet = duckAsked || g.Paused || g.Ui.Shop.IsOpen || g.Ui.Pause.IsOpen || g.Calls.Talking; ducked = Mathf.MoveTowards(ducked, quiet && mode != Mode.Finale ? .55f : 1, dt * 1.2f);
            float master = Volume * Level; deck?.Tick(dt, master);
            for (int i = leaving.Count - 1; i >= 0; i--) { leaving[i].Tick(dt, master); if (leaving[i].Dead) leaving.RemoveAt(i); }

            if (mode == Mode.Finale)
            {
                ending.Tick(dt, master); ending.Halt(g.Paused); FinaleTime = ending.Dead ? FinaleTime + (g.Paused ? 0 : dt) : Mathf.Max(0, ending.Time);      // no file, no band, but the ending still has its clock
                if (FinaleTime > FinaleEnd + 8) { mode = Mode.Place; StopFinale(1); }          // credits and free play: the sunny Eye, everyone in
            }
            Weather(g, dt);
        }

        /// <summary>How big the sky feels: how fast it fills compared with the day you arrived here, and how much is up there now.</summary>
        static void Feel(Game g, float dt)
        {
            double fresh = Economy.VaneRate(0) * g.P.kinds * g.P.Place.Wind, rate = Math.Max(g.P.TotalRate, fresh);
            float grown = (float)(Math.Log(rate / Math.Max(fresh, .01)) / Math.Log(30)), crowd = Mathf.Clamp01(g.Sky.Flying / 260f), want = g.P.finished || g.P.OnlyRedLeft ? 1 : Mathf.Clamp01(.08f + .62f * grown + .4f * Mathf.Sqrt(crowd));
            Intensity = Mathf.Lerp(Intensity, want, 1 - Mathf.Exp(-dt * .5f));
        }

        /// <summary>For Dev.AudioDev: name, seconds into the file, volume and pitch of everything continuous.</summary>
        public static void Report(Action<string, float, float, float> tell) { deck?.Report(tell); if (mode == Mode.Finale) ending?.Report(tell); foreach (var d in leaving) d.Report(tell); foreach (var b in beds) b.Loop?.Report(tell); }

        static void Weather(Game g, float dt)
        {
            var p = g.Place; float dry = 1 - p.Clearing, wet = Rain * Mathf.Sqrt(p.Now.Rain) * dry, gust = p.Gust, calm = mode == Mode.Hush ? .5f : 1;
            hold = Mathf.MoveTowards(hold, mode != Mode.Finale ? 1 : FinaleTime < FinaleBreath - 3 ? .3f : FinaleTime < FinaleErupt ? 0 : .4f, dt / 2.5f);      // the sky listens to the music box, and then holds its breath
            beds[0].Want = Mathf.Sqrt(wet) * (1 - .4f * wet); beds[1].Want = Mathf.SmoothStep(0, 1, (wet - .4f) / .6f); beds[2].Want = place == 1 ? wet : 0;
            beds[3].Want = (.35f + .65f * gust) * (place == 2 ? 1 : .7f) * calm * Mathf.Lerp(.4f, 1, dry); beds[4].Want = gust * gust * (place == 2 ? 1 : place == 3 ? .5f : .3f) * calm * dry;
            beds[5].Want = place == 0 ? calm * dry : 0; beds[6].Want = place == 2 ? calm * dry : 0; beds[7].Want = place == 3 ? calm : 0;
            float duck = (.6f + .4f * ducked) * hold;
            if (mode == Mode.Place && !g.Calls.Talking && (neighbour -= dt) < 0)
            {
                neighbour = UnityEngine.Random.Range(13f, 38f); float a = UnityEngine.Random.Range(-1.2f, 1.2f);
                string who = place == 0 ? "curlew" : place == 1 ? (UnityEngine.Random.value < .25f ? "clock" : "pigeon") : place == 2 ? "gull" : null;
                if (who != null) Sfx.At(who, new Vector3(Mathf.Sin(a) * 60, 12, Mathf.Cos(a) * 60), calm * (.7f + .3f * dry));
            }
            foreach (var b in beds)
            {
                if (b.Loop == null)
                {
                    if (b.Want < .01f) continue; if (b.Load == null) b.Load = Resources.LoadAsync<AudioClip>("Audio/Music/Beds/" + b.Id);
                    if (!b.Load.isDone || !b.Load.asset) continue; b.Loop = new Loop(root, (AudioClip)b.Load.asset, true, .8f);
                }
                b.Loop.Want = b.Want < .01f ? 0 : b.Want * b.Gain; if (Sfx.Awake) b.Loop.Tick(dt, Sfx.Volume * 1.4f * duck);
            }
        }
    }
}
