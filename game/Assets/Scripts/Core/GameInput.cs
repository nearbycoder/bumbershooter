using UnityEngine;

namespace Bumbershooter
{
    public enum Device { Mouse, Pad, Touch }

    /// <summary>One frame of intent, whoever made it: a person, or the pilot.</summary>
    public struct Intent
    {
        public Vector2 Move;       // -1..1, x right, y forward
        public Vector2 Look;       // degrees this frame, x right, y up
        public bool Fire;          // held
        public bool Float;         // held: hop, then hang from your own brolly
        public bool Interact, Shop, Cash, Pause, Decline;   // pressed this frame
    }

    /// <summary>Mouse + keyboard, pad and touch in one place. Nothing else reads a device.</summary>
    public static class GameInput
    {
        public static Intent Now;
        public static Device Device = Device.Mouse;
        public static System.Func<Intent> Override;          // the pilot drives through this
        /// <summary>Filled every frame by the on-screen controls (UI/Touch.cs); Poll uses it while Device is Touch.</summary>
        public static Intent Screen;
        public static float Sensitivity = 1; public static bool InvertY;

        public static void Init() { }
        public static void Poll() { if (Override != null) Now = Override(); }
        /// <summary>True while the mouse belongs to the world (pointer locked). UI screens release it.</summary>
        public static void CaptureMouse(bool on) { }
    }
}
