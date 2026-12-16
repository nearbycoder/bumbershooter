using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// The game's only clock. Works the same live, sped up by the pilot, and in frame-locked capture. A frame holds one world step, or a few
    /// when frames run long (a phone at 8 fps still keeps good time) or the pilot is in a hurry: no step is ever longer than LongestStep.
    /// </summary>
    public static class Clock
    {
        public static float Dt { get; private set; }        // world time step (slow motion and pilot speed included)
        public static float Beat { get; private set; }      // the same step without slow motion: what a wristwatch says
        public static float Raw { get; private set; }       // UI time step
        public static float Now { get; private set; }       // world time since start
        public static float RawNow { get; private set; }
        public static bool First { get; private set; }       // the first world step of this frame: the camera has moved since the last one
        public static float Slow = 1;                        // 1 = normal. Fx.HitStop and the finale lower it
        public static float Speed = 1;                       // pilot fast forward
        public static float Locked;                          // > 0: every frame is exactly this long (capture)

        const float LongestStep = .034f, LongestFrame = .13f; const int MostSteps = 64;
        static int steps, at; static double now;             // a float alone would stutter after some hours

        public static void Advance()
        {
            float frame = Locked > 0 ? Locked : Mathf.Min(Time.unscaledDeltaTime, LongestFrame); Raw = Mathf.Min(frame, .05f); RawNow += Raw;
            float all = Mathf.Min(frame * Speed, LongestStep * MostSteps); steps = Mathf.Max(1, Mathf.CeilToInt(all / LongestStep - .01f)); Beat = all / steps; at = 0; First = true;
        }
        /// <summary>Starts the next world step of this frame. False when the frame is used up.</summary>
        public static bool Step() { First = at == 0; if (at++ >= steps) return false; Dt = Beat * Slow; Now = (float)(now += Dt); return true; }

        /// <summary>Frame-rate independent smoothing factor: Lerp(a, b, Clock.Ease(12)).</summary>
        public static float Ease(float sharpness) => 1 - Mathf.Exp(-sharpness * Dt);
        public static float EaseRaw(float sharpness) => 1 - Mathf.Exp(-sharpness * Raw);
    }
}
