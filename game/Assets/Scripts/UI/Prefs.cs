using UnityEngine;

namespace Bumbershooter
{
    /// <summary>What the pause menu sets, remembered in PlayerPrefs and pushed to whoever owns it.</summary>
    public static class Prefs
    {
        /// <summary>Reduce motion: no shake, no overshoot, no bobbing. Anyone who moves the camera may read it.</summary>
        public static bool Calm { get; private set; }
        public static float Sound { get; private set; } = 1;
        public static float Tune { get; private set; } = .8f;
        public static bool Muted { get; private set; }
        public static float LookSpeed { get; private set; } = 1;
        public static bool Invert { get; private set; }

        public static void Load()
        {
            Sound = PlayerPrefs.GetFloat("bs.sound", 1); Tune = PlayerPrefs.GetFloat("bs.music", .8f); Muted = PlayerPrefs.GetInt("bs.mute", 0) == 1;
            LookSpeed = PlayerPrefs.GetFloat("bs.look", 1);
            Invert = PlayerPrefs.GetInt("bs.invert", 0) == 1; Calm = PlayerPrefs.GetInt("bs.calm", 0) == 1;
            int q = PlayerPrefs.GetInt("bs.quality", -1); if (q >= 0 && !Dev.Capture.Active) { Quality.Auto = false; Quality.Set(q); }
            Apply();
        }
        static void Apply()
        {
            Sfx.Volume = Muted ? 0 : Sound; Music.Volume = Muted ? 0 : Tune; GameInput.Sensitivity = LookSpeed; GameInput.InvertY = Invert; Player.Calm = Calm;
        }
        static void Keep(string key, float v) { PlayerPrefs.SetFloat("bs." + key, v); Apply(); }
        static void Keep(string key, bool v) { PlayerPrefs.SetInt("bs." + key, v ? 1 : 0); Apply(); }

        public static void SetSound(float v) { Sound = v; Muted = false; Keep("sound", v); Keep("mute", false); }
        public static void SetTune(float v) { Tune = v; Muted = false; Keep("music", v); Keep("mute", false); }
        public static void SetMuted(bool v) { Muted = v; Keep("mute", v); }
        public static void SetLook(float v) { LookSpeed = v; Keep("look", v); }
        public static void SetInvert(bool v) { Invert = v; Keep("invert", v); }
        public static void SetCalm(bool v) { Calm = v; Keep("calm", v); }
        public static void SetQuality(int v) { Quality.Auto = false; Quality.Set(v); PlayerPrefs.SetInt("bs.quality", v); }
    }
}
