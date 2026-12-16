using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// One-shots and loops by id. Clips live in Resources/Audio/Sfx/&lt;id&gt;_0.. (variants picked at random, never twice running).
    /// Ids are listed in docs/SOUND.md. Unknown ids are silent. CONTRACT (owner: audio agent).
    /// </summary>
    public static class Sfx
    {
        public static float Volume = 1;
        public static void Init() { }
        public static void Tick(float dt) { }
        /// <summary>World sound. Many calls in one frame are merged, so callers never have to count.</summary>
        public static void At(string id, Vector3 pos, float volume = 1, float pitch = 1) { }
        /// <summary>Non-positional sound.</summary>
        public static void Ui(string id, float volume = 1, float pitch = 1) { }
        /// <summary>Keeps a loop running at this volume/pitch; call every frame, stops by itself when you stop calling.</summary>
        public static void Hold(string id, float volume = 1, float pitch = 1) { }
        /// <summary>A syllable of mumbled speech. who: 0 = you, 1 = Nan.</summary>
        public static void Mumble(int who, char letter) { }
    }
}
