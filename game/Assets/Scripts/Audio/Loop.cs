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
        readonly AudioSource a, b; readonly bool tail; readonly float speed; AudioSource on; float level, at;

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
            level = Mathf.Lerp(level, Want, 1 - Mathf.Exp(-speed * dt));
            if (Want <= 0 && level < .002f) { if (level > 0) { level = 0; a.Stop(); b.Stop(); } return; }
            if (level < .0001f || on.clip.loadState != AudioDataLoadState.Loaded) return;
            float period = on.clip.length - (tail ? Tail : 0); at = (at + dt * Pitch) % period;
            if (!on.isPlaying) { on.time = Random.value * .8f * period; on.Play(); }          // every visit starts somewhere else
            else if (tail && on.time >= period) { float past = on.time - period; on = on == a ? b : a; on.time = past; on.Play(); }
            a.volume = b.volume = level * master; a.pitch = b.pitch = Pitch;
        }

        /// <summary>For Dev.AudioDev: name, seconds into the file, volume, pitch. Keeps its own count, because films run off the sound card's clock.</summary>
        public void Report(System.Action<string, float, float, float> tell)
        {
            if (level < .0001f) return; tell(on.clip.name, at, a.volume, Pitch); if (tail && at < Tail) tell(on.clip.name, at + on.clip.length - Tail, a.volume, Pitch);
        }
    }
}
