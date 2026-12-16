using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// A recording that goes round for ever. The files end in a second (Tail) that overlaps their own beginning at equal power, so the
    /// seam does not depend on codec padding, which browsers add. Short exact loops have no tail and simply loop.
    /// </summary>
    public sealed class Loop
    {
        public const float Tail = 1;
        /// <summary>Where the loudness is heading. Moves there smoothly, starts and stops the sources by itself.</summary>
        public float Want, Pitch = 1;
        readonly AudioSource a, b; readonly bool tail; readonly float speed; AudioSource on; float level, at, set = 1, pos; double heard;

        public Loop(Transform root, AudioClip clip, bool tail, float speed = 5)
        {
            this.tail = tail; this.speed = speed; a = on = Voice(root, clip.name, clip); b = tail ? Voice(root, clip.name, clip) : a; a.loop = !tail;
        }

        /// <summary>A plain 2D source nobody else will steal.</summary>
        public static AudioSource Voice(Transform root, string name, AudioClip clip)
        {
            var s = new GameObject(name).AddComponent<AudioSource>(); s.transform.SetParent(root, false);
            s.playOnAwake = false; s.spatialBlend = 0; s.dopplerLevel = 0; s.priority = 0; s.clip = clip; s.volume = 0; return s;
        }

        public void Tick(float dt, float master)
        {
            if (!(Want >= 0)) Want = 0; level = Mathf.Lerp(level, Want, 1 - Mathf.Exp(-speed * dt));      // one bad number would silence it for good
            if (Want <= 0 && level < .002f) { if (level > 0) { level = 0; a.Stop(); b.Stop(); } return; }
            if (level < .0001f || on.clip.loadState != AudioDataLoadState.Loaded) return;
            float period = on.clip.length - (tail ? Tail : 0); at = (at + dt * Pitch) % period;
            double now = AudioSettings.dspTime; pos += (float)(now - heard) * Pitch; heard = now;   // counted here: asking a source for its time makes browsers complain, every frame
            if (!on.isPlaying) Start(Random.value * .8f * period);                            // every visit starts somewhere else
            else if (tail && pos >= period) { on = on == a ? b : a; Start(pos % period); }
            a.volume = b.volume = level * master; if (Pitch != set) a.pitch = b.pitch = set = Pitch;      // browsers grumble at every pitch they are told
        }

        void Start(float from) { pos = from; on.time = from; on.Play(); }

        /// <summary>For Dev.AudioDev: name, seconds into the file, volume, pitch. Keeps its own count, because films run off the sound card's clock.</summary>
        public void Report(System.Action<string, float, float, float> tell)
        {
            if (level < .0001f) return; tell(on.clip.name, at, a.volume, Pitch); if (tail && at < Tail) tell(on.clip.name, at + on.clip.length - Tail, a.volume, Pitch);
        }
    }
}
