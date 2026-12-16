using UnityEngine;

namespace Bumbershooter
{
    /// <summary>The game's only clock. Works the same live, sped up by the pilot, and in frame-locked capture.</summary>
    public static class Clock
    {
        public static float Dt { get; private set; }        // world time step (slow motion and pilot speed included)
        public static float Raw { get; private set; }       // UI time step
        public static float Now { get; private set; }       // world time since start
        public static float RawNow { get; private set; }
        public static float Slow = 1;                        // 1 = normal. Fx.HitStop and the finale lower it
        public static float Speed = 1;                       // pilot fast forward
        public static float Locked;                          // > 0: every frame is exactly this long (capture)

        public static void Advance()
        {
            Raw = Locked > 0 ? Locked : Mathf.Min(Time.unscaledDeltaTime, .05f);
            Dt = Raw * Slow * Speed;
            RawNow += Raw; Now += Dt;
        }
        /// <summary>Frame-rate independent smoothing factor: Lerp(a, b, Clock.Ease(12)).</summary>
        public static float Ease(float sharpness) => 1 - Mathf.Exp(-sharpness * Dt);
        public static float EaseRaw(float sharpness) => 1 - Mathf.Exp(-sharpness * Raw);
    }
}
