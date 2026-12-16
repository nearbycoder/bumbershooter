using UnityEngine;

namespace Bumbershooter
{
    /// <summary>All throwaway effects. Pooled, instanced, no GameObjects per particle. CONTRACT (owner: gameplay agent).</summary>
    public static class Fx
    {
        public static void Init() { }
        public static void Tick(float dt) { }
        public static void Draw() { }
        public static void Splash(Vector3 pos, float size = 1) { }
        public static void Ring(Vector3 pos, float size = 1, Color? color = null) { }
        public static void Snap(Vector3 pos, Color color, float size = 1) { }
        public static void Puff(Vector3 pos, Vector3 vel, Color color, float size = 1, int count = 6) { }
        public static void Muzzle(Vector3 pos, Vector3 dir, float size = 1) { }
        public static void Streak(Vector3 a, Vector3 b, Color color, float width = .1f, float life = .25f) { }
        public static void Buttons(Vector3 from, int count) { }
        public static void Heart(Vector3 pos) { }
        public static void Confetti(Vector3 pos, int count = 60) { }
        /// <summary>World-space floating number, e.g. "x5".</summary>
        public static void Popup(Vector3 pos, string text, Color color, float size = 1) { }
        /// <summary>Camera kick, 0..1. Read by Player.PlaceCamera.</summary>
        public static void Shake(float amount) { }
        public static void HitStop(float seconds) { }
        public static Vector3 ShakeOffset => Vector3.zero;
        public static float ShakeRoll => 0;
    }
}
