using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Bumbershooter
{
    /// <summary>
    /// One-shots and loops by id. Clips live in Resources/Audio/Sfx/&lt;id&gt;_0.. (variants picked at random, never twice running).
    /// Ids are listed in docs/SOUND.md. Unknown ids are silent.
    /// Calls are collected during the frame and played in Tick: many of one id become a few louder, spread-out, slightly different voices,
    /// and an id that cannot get a word in saves its energy for the next gap. So a thousand hits a second is rain on a tent, not a siren.
    /// </summary>
    public static class Sfx
    {
        public static float Volume = 1;
        /// <summary>False until the browser lets us make noise (first press). Always true elsewhere.</summary>
        public static bool Awake { get; private set; }

        /// <summary>How one id sits in the mix, plus what has been asked of it since it last sounded.</summary>
        sealed class Sound
        {
            public float Gain, Wobble, Gap, Reach; public int Voices; public bool Tail, Climbs;
            public AudioClip[] Clips = System.Array.Empty<AudioClip>(); public int Last = -1, Live;
            public int Count; public float Best, Energy, Pitch, Next, Heat, Played; public Vector3 Near, Other; public bool Flat;
        }

        // level dB (file loudness is in docs/SOUND.md), pitch spread in %, shortest gap s, voices at once, metres at which it has lost 6 dB
        static readonly Dictionary<string, Sound> table = new Dictionary<string, Sound>
        {
            ["fire"] = S(-2, 2.5f, .05f, 4, 60), ["fire_mate"] = S(-9, 5, .07f, 5, 30), ["crank"] = S(-4, 3, .08f, 2), ["load"] = S(-6, 4, .12f, 2), ["ready"] = S(-17, 1, .15f, 1), ["empty"] = S(-9, 5, .15f, 1),
            ["hit"] = S(2, 5, .055f, 6, 42), ["fwip"] = S(1, 6, .06f, 6, 38), ["thunk"] = S(-5, 6, .07f, 5, 26),
            ["splash_s"] = S(-7, 8, .07f, 4, 22), ["splash_m"] = S(-8, 6, .09f, 3, 26), ["splash_l"] = S(-5, 4, .2f, 2, 34), ["wade"] = S(-12, 7, .16f, 2),
            ["hop"] = S(-6, 7, .07f, 4, 15), ["land"] = S(-5, 7, .07f, 4, 15), ["tongue"] = S(-5, 7, .07f, 4, 15), ["ribbit"] = S(-13, 2, .22f, 2, 18), ["pet"] = S(-8, 3, .5f, 1), ["heart"] = S(-9, 5, .08f, 2),
            ["zoom"] = S(-6, 7, .09f, 3, 18), ["sonic"] = S(-5, 5, .16f, 2, 24),
            ["bank"] = S(-4, .4f, .065f, 8, 22, climbs: true), ["flap"] = S(-6, 5, .045f, 4, 18), ["bell"] = S(-9, .5f, .12f, 2, 30), ["buttons"] = S(-6, 4, .10f, 3, 24), ["button"] = S(-4, 1, .045f, 5, 24),
            ["buy"] = S(-3, 1, .06f, 3), ["buy_big"] = S(-7, 0, .3f, 2), ["refuse"] = S(-5, 3, .12f, 1),
            ["ui_open"] = S(-7, 3, .1f, 1), ["ui_close"] = S(-3, 3, .1f, 1), ["ui_move"] = S(-8, 6, .035f, 2), ["ui_click"] = S(-2, 3, .04f, 2),
            ["ceremony"] = S(-9, 0, 1, 1), ["sticker"] = S(-8, 0, .3f, 2), ["place"] = S(-8, 0, 2, 1), ["ring"] = S(-15, 0, .5f, 1),
            ["radio_on"] = S(-4, 2, .2f, 1), ["radio_off"] = S(-2, 2, .2f, 1), ["radio_hiss"] = S(-27, 0, 0, 1, tail: true), ["voice_you"] = S(-8, 0, 0, 2), ["voice_nan"] = S(-7, 0, 0, 2),
            ["float_open"] = S(-3, 3, .2f, 1, 30), ["float_close"] = S(-4, 3, .2f, 1, 30), ["wind_rise"] = S(-13, 0, 0, 1, tail: true),
            ["curlew"] = S(-12, 3, 5, 1, 90), ["pigeon"] = S(-12, 4, 5, 1, 90), ["gull"] = S(-13, 5, 5, 1, 90), ["clock"] = S(-12, 0, 5, 1, 90),
            ["thunder_far"] = S(-8, 6, .6f, 2, 900), ["thunder_near"] = S(-3, 5, .6f, 2, 900), ["red"] = S(-15, 0, 3, 1, 60), ["last_hit"] = S(-1, 0, 2, 1, 200),
        };
        static Sound S(float level, float wobble, float gap, int voices, float reach = 20, bool tail = false, bool climbs = false) =>
            new Sound { Gain = Db(level), Wobble = wobble / 100, Gap = gap, Voices = voices, Reach = reach, Tail = tail, Climbs = climbs };
        static float Db(float v) => Mathf.Pow(10, v / 20);

        struct Voice { public AudioSource Source; public Sound Sound; public float End, Loud; }
        const int Pool = 24; const float Level = 1.08f;
        static readonly Voice[] voices = new Voice[Pool]; static Sound[] all = System.Array.Empty<Sound>(); static Transform root;
        static readonly Dictionary<string, Loop> held = new Dictionary<string, Loop>(); static readonly List<Loop> loops = new List<Loop>();
        /// <summary>For Dev.AudioDev: clip, volume, pitch, pan -1..1, delay of every voice that starts.</summary>
        public static System.Action<string, float, float, float, float> Heard;
        public static void Report(System.Action<string, float, float, float> tell) { for (int i = 0; i < loops.Count; i++) loops[i].Report(tell); }

        static float now, load, climbAt; static int climb; static Vector3 ear;

        public static void Init()
        {
            Awake = Application.platform != RuntimePlatform.WebGLPlayer; now = load = spoke = nextSyllable = 0; held.Clear(); loops.Clear();
            root = new GameObject("Sfx").transform; all = new Sound[table.Count]; table.Values.CopyTo(all, 0);
            for (int i = 0; i < Pool; i++) { voices[i] = new Voice { Source = Loop.Voice(root, "voice " + i, null) }; var s = voices[i].Source; s.priority = 128; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 900; s.maxDistance = 1000; s.spread = 50; }
            foreach (var s in all) { s.Count = 0; s.Energy = s.Best = s.Next = s.Heat = s.Played = 0; s.Live = 0; s.Last = -1; }

            var found = new Dictionary<string, List<AudioClip>>();
            foreach (var clip in Resources.LoadAll<AudioClip>("Audio/Sfx"))
            {
                int cut = clip.name.LastIndexOf('_'); if (cut < 0) continue;
                string id = clip.name.Substring(0, cut); if (!found.TryGetValue(id, out var list)) found[id] = list = new List<AudioClip>(); list.Add(clip);
            }
            foreach (var kv in found) if (table.TryGetValue(kv.Key, out var s)) { kv.Value.Sort((x, y) => string.CompareOrdinal(x.name, y.name)); s.Clips = kv.Value.ToArray(); }
        }

        // ---------------------------------------------------------------- asking

        /// <summary>World sound. Many calls in one frame are merged, so callers never have to count.</summary>
        public static void At(string id, Vector3 pos, float volume = 1, float pitch = 1)
        {
            if (!table.TryGetValue(id, out var s)) return;
            float d = Vector3.Distance(pos, ear) / s.Reach; Ask(s, volume / (1 + d * Mathf.Sqrt(d)), pitch, pos, false);
        }

        /// <summary>Non-positional sound.</summary>
        public static void Ui(string id, float volume = 1, float pitch = 1) { if (table.TryGetValue(id, out var s)) Ask(s, volume, pitch, ear, true); }

        static void Ask(Sound s, float v, float pitch, Vector3 pos, bool flat)
        {
            if (v < .01f) return;
            s.Count++; s.Energy += v * v;
            if (v > s.Best) { s.Other = s.Count == 1 ? pos : s.Near; s.Near = pos; s.Best = v; s.Pitch = pitch; s.Flat = flat; }
            else if (Random.value * s.Count < 1) s.Other = pos;                                // any of the others, fairly
        }

        /// <summary>Keeps a loop running at this volume/pitch; call every frame, stops by itself when you stop calling.</summary>
        public static void Hold(string id, float volume = 1, float pitch = 1)
        {
            if (!root || !table.TryGetValue(id, out var s) || s.Clips.Length == 0) return;
            if (!held.TryGetValue(id, out var loop)) { held[id] = loop = new Loop(root, s.Clips[0], s.Tail, 8); loops.Add(loop); }
            loop.Want = Mathf.Max(volume, .002f) * s.Gain; loop.Pitch = pitch;
        }

        /// <summary>Pitch that moves a tuned sound (bank, bell, button, ribbit) up the major pentatonic, which fits the music in every place. 0 = as recorded.</summary>
        public static float Note(int step) { int o = Mathf.FloorToInt(step / 5f); return Mathf.Pow(2, (o * 12 + scale[step - o * 5]) / 12f); }
        static readonly int[] scale = { 0, 2, 4, 7, 9 }, chime = { 0, 2, 4, 1, 3, 6, 2, 5, 7, 3 };

        // ---------------------------------------------------------------- talking

        static float nextSyllable, tune, sentence, spoke;
        /// <summary>A syllable of mumbled speech. who: 0 = you, 1 = Nan. Call for every letter that appears: it skips what a mouth could not say.</summary>
        public static void Mumble(int who, char letter)
        {
            letter = char.ToLowerInvariant(letter);
            if (letter == '.' || letter == '?' || letter == '!' || letter == ',') { sentence = 0; nextSyllable = now + .09f; }
            if (letter < 'a' || letter > 'z' || now < nextSyllable || !table.TryGetValue(who == 0 ? "voice_you" : "voice_nan", out var s) || s.Clips.Length == 0) return;
            if (now - spoke > .3f) sentence = 0; spoke = now;
            nextSyllable = now + (who == 0 ? .082f : .104f) * Random.Range(.9f, 1.15f); sentence++;
            tune = Mathf.Clamp(tune + Random.Range(-.05f, .05f), -.07f, .07f);                  // sentences start bright, wander and settle
            Play(s, s.Clips[(letter - 'a') % s.Clips.Length], Random.Range(.8f, 1), 1.07f - Mathf.Min(sentence, 14) * .011f + tune, ear, true, 0);
        }

        // ---------------------------------------------------------------- sounding

        public static void Tick(float dt)
        {
            if (!root) return;
            if (!Awake) Awake = Pressed();
            now += dt; load *= Mathf.Exp(-dt / .16f); ear = Game.I.Cam.transform.position;
            for (int i = 0; i < Pool; i++) if (voices[i].Sound != null && now > voices[i].End) { voices[i].Sound.Live--; voices[i].Sound = null; }
            for (int i = 0; i < all.Length; i++) if (all[i].Count > 0 && now >= all[i].Next) Flush(all[i]);
            for (int i = 0; i < loops.Count; i++) { if (Awake) loops[i].Tick(dt, Volume); loops[i].Want = 0; }
        }

        /// <summary>Turns everything asked of one id into one to three voices.</summary>
        static void Flush(Sound s)
        {
            float crowd = s.Energy / Mathf.Max(s.Best * s.Best, 1e-6f);                         // how many equally loud ones this amounts to
            int n = crowd < 1.6f ? 1 : crowd < 5 ? 2 : 3; float loud = s.Best * Mathf.Min(Mathf.Pow(crowd, .3f), 2.2f) / Mathf.Sqrt(n), pitch = s.Pitch;
            s.Heat = s.Heat * Mathf.Exp((s.Played - now) / 1.5f) + 1; s.Played = now; loud *= Mathf.Pow(1 + s.Heat / 7, -.45f);         // the hundredth in a row is not news
            if (s.Climbs)
            {   // up the scale while it keeps coming, the caller's way or our own, then about like a wind chime: one high note over and over would be a machine
                climb = now - climbAt < .9f ? climb + 1 : 0; climbAt = now; int step = Mathf.Approximately(pitch, 1) ? climb : Mathf.RoundToInt(Mathf.Log(pitch, 2) * 5);
                pitch = Note(step < 7 ? step : 7 - chime[climb % chime.Length]);
            }
            for (int i = 0; i < n && s.Live < s.Voices; i++)
            {
                int k = s.Clips.Length < 2 ? 0 : Random.Range(0, s.Clips.Length - (s.Last >= 0 ? 1 : 0)); if (s.Last >= 0 && k >= s.Last) k++;
                if (k >= s.Clips.Length) break;
                s.Last = s.Clips.Length < 2 ? -1 : k;
                Play(s, s.Clips[k], loud * Random.Range(.86f, 1.05f), pitch * (1 + Random.Range(-s.Wobble, s.Wobble) * (i + 1)), i == 0 ? s.Near : s.Other, s.Flat, i * Random.Range(.014f, .034f));
            }
            s.Next = now + s.Gap * Random.Range(.7f, 1.5f) * (1 + s.Heat / 30); s.Count = 0; s.Energy = s.Best = 0; // uneven gaps: even ones would hum
        }

        static void Play(Sound s, AudioClip clip, float volume, float pitch, Vector3 pos, bool flat, float delay)
        {
            if (!Awake || clip.loadState != AudioDataLoadState.Loaded) return;
            pitch = Mathf.Min(pitch, 3); volume *= s.Gain; load += volume * volume; volume *= Volume * Level * Mathf.Pow(1 + 2 * load, -.3f);   // the limiter: ten times as much going on is 4 dB louder, not 10
            if (volume < .003f) return;
            int best = 0; float least = float.MaxValue;
            for (int i = 0; i < Pool && least > 0; i++) { float left = voices[i].Sound == null ? 0 : voices[i].Loud * (voices[i].End - now); if (left < least) { least = left; best = i; } }
            ref var v = ref voices[best]; float length = clip.length / pitch;
            if (v.Sound != null) { if (least > volume * length) return; v.Sound.Live--; }
            v.Sound = s; v.End = now + delay + length; v.Loud = volume; s.Live++;
            var a = v.Source; a.clip = clip; a.pitch = pitch; a.volume = Mathf.Min(volume, 1);
            a.spatialBlend = flat ? 0 : .75f * Mathf.Clamp01((Vector3.Distance(pos, ear) - 1) / 5); a.transform.position = pos;   // panning only, roll-off is ours
            if (Heard != null) { var to = pos - ear; Heard(clip.name, a.volume, pitch, to.sqrMagnitude < .01f ? 0 : a.spatialBlend * Vector3.Dot(to.normalized, Game.I.Cam.transform.right), delay); }
            if (delay > 0) a.PlayDelayed(delay); else a.Play();
        }

        static bool Pressed() =>
            (Keyboard.current?.anyKey.isPressed ?? false) || (Mouse.current?.leftButton.isPressed ?? false) || (Touchscreen.current?.primaryTouch.press.isPressed ?? false) || (Gamepad.current?.buttonSouth.isPressed ?? false);
    }
}
