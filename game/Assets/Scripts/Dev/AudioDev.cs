using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Bumbershooter.Dev
{
    /// <summary>
    /// Ears for captures. Films are frame-locked, sound cards are not, so a take writes down every voice, stem and bed against the film's clock
    /// and audio/film.py plays that list back sample for sample:
    ///   tools/shot.sh OUT "place=2;wait=8;do=Dev.AudioDev.Rec;film=gale,12;do=Dev.AudioDev.Cut"   then   .venv/bin/python audio/film.py OUT
    /// which adds the sound to OUT/gale.mp4. Captures are always silent on the machine they run on.
    /// </summary>
    public sealed class AudioDev : MonoBehaviour
    {
        static AudioDev take; static int takes;
        StreamWriter list; float t;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Hush() { Args.Parse(); if (Args.Has("shots") && !Application.isEditor) AudioListener.volume = 0; }

        /// <summary>Starts a take: sound_0.txt, sound_1.txt .. beside the pictures.</summary>
        public static void Rec()
        {
            Cut(); take = new GameObject("AudioDev").AddComponent<AudioDev>(); take.list = new StreamWriter(Path.Combine(Args.Get("shots", "."), $"sound_{takes++}.txt"));
            Sfx.Heard = (clip, volume, pitch, pan, delay) => take.Line('v', take.t + delay, clip, volume, pitch, pan);
        }

        public static void Cut()
        {
            if (!take) return; Sfx.Heard = null; take.Line('e', take.t, "end", 0, 0, 0); take.list.Dispose(); Debug.Log($"[Capture] sound {takes - 1} {take.t:0.00}s"); Destroy(take.gameObject); take = null;
        }

        void Line(char kind, float at, string clip, float a, float b, float c) => list.WriteLine(string.Format(CultureInfo.InvariantCulture, "{0} {1:0.0000} {2} {3:0.00000} {4:0.0000} {5:0.0000}", kind, at, clip, a, b, c));
        void Tell(string clip, float into, float volume, float pitch) => Line('m', t, clip, volume, into, pitch);
        Action<string, float, float, float> tell;

        void LateUpdate() { tell ??= Tell; Music.Report(tell); Sfx.Report(tell); t += Clock.Raw; }

        // ---------------------------------------------------------------- listening to the real thing

        /// <summary>-bs-live place,seconds[,finale] : plays that place in real time, records what the sound engine really mixes into live.wav in the working folder, quits.
        /// Proves schedules, seams and levels. The speakers stay silent.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Live() { if (Args.Has("live")) new GameObject("live").AddComponent<LiveRun>(); }

        sealed class LiveRun : MonoBehaviour
        {
            IEnumerator Start()
            {
                yield return null; var a = Args.Get("live").Split(','); var g = Game.I; Save.Sandbox = true; g.P = Profile.New(); g.P.place = int.Parse(a[0]); g.P.kinds = g.P.place * 3 + 3; Capture.Upgrade(g.P, .6f);
                var tap = g.Cam.gameObject.AddComponent<Tap>(); g.Arrive(); g.Play(); double end = AudioSettings.dspTime + double.Parse(a[1], CultureInfo.InvariantCulture);
                if (a.Length > 2) { while (AudioSettings.dspTime < end - 125) yield return null; Music.Hush(3); while (AudioSettings.dspTime < end - 118) yield return null; Music.PlayFinale(); }
                while (AudioSettings.dspTime < end) yield return null;
                tap.Save("live.wav"); Application.Quit(); System.Diagnostics.Process.GetCurrentProcess().Kill();
            }
        }

        /// <summary>Sits behind the listener, keeps a copy and passes on silence.</summary>
        sealed class Tap : MonoBehaviour
        {
            readonly float[] kept = new float[48000 * 2 * 240]; int n;
            void OnAudioFilterRead(float[] data, int channels) { for (int i = 0; i < data.Length; i++) { if (n < kept.Length) kept[n++] = data[i]; data[i] = 0; } }
            public void Save(string path)
            {
                int rate = AudioSettings.outputSampleRate, size = n * 4; using var w = new BinaryWriter(File.Create(path));
                w.Write(0x46464952); w.Write(36 + size); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16); w.Write((short)3); w.Write((short)2); w.Write(rate); w.Write(rate * 8); w.Write((short)8); w.Write((short)32); w.Write(0x61746164); w.Write(size);
                for (int i = 0; i < n; i++) w.Write(kept[i]); Debug.Log($"[Capture] live {n / 2f / rate:0.0}s");
            }
        }

        /// <summary>Nan rings about the patches: wireless, static and two people mumbling.</summary>
        public static void Nan() => Game.I.Calls.Force(2);

        /// <summary>Hits, snaps, thunks and banking swelling from one a second to thousands over twenty seconds: must end as rain on a tent.</summary>
        public static void Patter() => new GameObject("patter").AddComponent<Patterer>();
        sealed class Patterer : MonoBehaviour
        {
            float t; readonly float[] owed = new float[5]; static readonly string[] ids = { "fire", "hit", "fwip", "thunk", "bank" };
            void Update()
            {
                t += Clock.Raw; float rate = Mathf.Pow(3000, Mathf.Clamp01(t / 20)); if (t > 24) { Destroy(gameObject); return; }
                for (int k = 0; k < ids.Length; k++)
                {
                    owed[k] += Clock.Raw * (k == 0 ? Mathf.Min(rate, 4) : rate);
                    for (; owed[k] >= 1; owed[k]--) Sfx.At(ids[k], k == 0 ? new Vector3(.3f, 1.4f, .6f) : k == 4 ? Layout.Stand : new Vector3(UnityEngine.Random.Range(-40f, 40), k == 3 ? 0 : 15, UnityEngine.Random.Range(14f, 60)));
                }
            }
        }
    }
}
