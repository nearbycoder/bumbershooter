using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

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

    /// <summary>
    /// Mouse + keyboard, pad and touch in one place. Nothing else reads a device.
    /// Keyboard: WASD or arrows, Space, E, Tab or Q, R, Esc or P, X; without a mouse I J K L look and F fires.
    /// </summary>
    public static class GameInput
    {
        public static Intent Now;
        public static Device Device = Device.Mouse;
        public static System.Func<Intent> Override;          // the pilot drives through this
        /// <summary>Filled every frame by the on-screen controls (UI/Touch.cs); Poll uses it while Device is Touch.</summary>
        public static Intent Screen;
        public static float Sensitivity = 1; public static bool InvertY;

        const float DegreesPerCount = .075f, PadYaw = 190, PadPitch = 120;
        static bool wanted, held, swallow, dry; static int lockFrames;       // wanted: the world asks for the pointer. held: we had it last frame. dry: the A that shut the menu is not a hop
        static float touchAt = -9, lostAt = -9, rumbleLeft; static Vector2 padLook;

        public static void Init()
        {
            Now = Screen = default; wanted = held = swallow = false; touchAt = lostAt = -9; rumbleLeft = 0; padLook = default;
            Device = Application.isMobilePlatform ? Device.Touch : Device.Mouse;
        }

        public static void Poll()
        {
            if (Override != null) { Now = Override(); return; }
            var i = new Intent(); Keyboard kb = Keyboard.current; Mouse mouse = Mouse.current; Gamepad pad = Gamepad.current;
            Notice(kb, mouse, pad, Touchscreen.current); Rumbling(pad);
            if (Device == Device.Touch) i = Screen;
            if (kb != null) Keys(kb, ref i);
            if (mouse != null && Device == Device.Mouse) Pointer(mouse, ref i);
            if (pad != null) Pad(pad, ref i);
            i.Move = Vector2.ClampMagnitude(i.Move, 1); if (InvertY) i.Look.y = -i.Look.y;
            if (Dev.Capture.Active) { i.Fire |= Dev.Capture.Firing; i.Float |= Dev.Capture.Floating; }
            Now = i;
        }

        /// <summary>For one more world step in the same frame: what is held stays held, nothing is pressed or turned twice.</summary>
        public static void Again() => Now = Override != null ? Override() : new Intent { Move = Now.Move, Fire = Now.Fire, Float = Now.Float };

        /// <summary>True while the mouse belongs to the world (pointer locked). UI screens release it.</summary>
        public static void CaptureMouse(bool on)
        {
            wanted = on; dry = on; if (Application.isBatchMode) return;
            if (!on) { Lock(false); held = false; } else if (Mouse.current != null && Device != Device.Touch) { Lock(true); swallow = true; }
        }
        static void Lock(bool on) { Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None; Cursor.visible = !on; lockFrames = 0; }

        /// <summary>A short buzz on the pad. Does nothing anywhere else.</summary>
        public static void Rumble(float low, float high, float seconds)
        {
            if (Device != Device.Pad || Gamepad.current == null || Player.Calm) return;
            Gamepad.current.SetMotorSpeeds(low, high); rumbleLeft = seconds;
        }
        static void Rumbling(Gamepad pad) { if (rumbleLeft > 0 && (rumbleLeft -= Clock.Raw) <= 0) pad?.SetMotorSpeeds(0, 0); }

        // ---------------------------------------------------------------- which device
        /// <summary>Switches only on a deliberate act, so a drifting stick or the mouse events a browser makes up after a touch never flip the prompts.</summary>
        static void Notice(Keyboard kb, Mouse mouse, Gamepad pad, Touchscreen touch)
        {
            if (touch != null && touch.primaryTouch.press.isPressed) { touchAt = Clock.RawNow; Device = Device.Touch; return; }
            if (pad != null && (pad.leftStick.ReadValue().sqrMagnitude > .16f || pad.rightStick.ReadValue().sqrMagnitude > .16f || pad.rightTrigger.isPressed || pad.leftTrigger.isPressed
                || pad.buttonSouth.isPressed || pad.buttonEast.isPressed || pad.buttonWest.isPressed || pad.buttonNorth.isPressed || pad.startButton.isPressed || pad.dpad.IsPressed())) { Device = Device.Pad; return; }
            if (Clock.RawNow - touchAt < 1) return;
            if (kb != null && kb.anyKey.isPressed || mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 9 || mouse.leftButton.isPressed)) Device = Device.Mouse;
        }

        // ---------------------------------------------------------------- devices
        static float Axis(KeyControl minus, KeyControl plus) => (plus.isPressed ? 1 : 0) - (minus.isPressed ? 1 : 0);
        /// <summary>Somebody is giving a frog a name: letters are letters, not orders.</summary>
        static bool Writing { get { var events = UnityEngine.EventSystems.EventSystem.current; var on = events ? events.currentSelectedGameObject : null; return on && on.TryGetComponent<TMPro.TMP_InputField>(out var name) && name.isFocused; } }
        static void Keys(Keyboard k, ref Intent i)
        {
            if (Writing) { i.Pause |= k.escapeKey.wasPressedThisFrame; return; }
            i.Move += new Vector2(Mathf.Clamp(Axis(k.aKey, k.dKey) + Axis(k.leftArrowKey, k.rightArrowKey), -1, 1), Mathf.Clamp(Axis(k.sKey, k.wKey) + Axis(k.downArrowKey, k.upArrowKey), -1, 1));
            i.Look += new Vector2(Axis(k.jKey, k.lKey) * 110, Axis(k.kKey, k.iKey) * 75) * (Clock.Raw * Sensitivity);
            i.Fire |= k.fKey.isPressed; i.Float |= k.spaceKey.isPressed; i.Interact |= k.eKey.wasPressedThisFrame; i.Cash |= k.rKey.wasPressedThisFrame;
            i.Shop |= k.tabKey.wasPressedThisFrame && !k.altKey.isPressed || k.qKey.wasPressedThisFrame; i.Pause |= k.escapeKey.wasPressedThisFrame && Clock.RawNow - lostAt > .3f || k.pKey.wasPressedThisFrame; i.Decline |= k.xKey.wasPressedThisFrame;
        }

        static void Pointer(Mouse m, ref Intent i)
        {
            bool locked = Cursor.lockState == CursorLockMode.Locked, down = m.leftButton.isPressed;
            if (wanted && !Application.isBatchMode)
            {
                // Browsers let go of the pointer on Esc without telling us about the key, and only give it back on a click.
                if (held && !locked) { i.Pause = true; held = false; lostAt = Clock.RawNow; }
                else if (locked) held = lockFrames > 10;                  // a browser may still refuse in the first moments after Esc: not a reason to pause again
                else if (m.leftButton.wasPressedThisFrame) { Lock(true); swallow = true; }
            }
            if (!down) swallow = false;
            if (!locked) { lockFrames = 0; return; }
            var d = m.delta.ReadValue();
            if (++lockFrames > 2 && (Application.platform != RuntimePlatform.WebGLPlayer || d.sqrMagnitude < 500 * 500)) i.Look += d * (DegreesPerCount * Sensitivity);       // the first deltas after locking, and rare browser spikes, are junk
            i.Fire |= down && !swallow;
        }

        static void Pad(Gamepad g, ref Intent i)
        {
            i.Move += Curve(g.leftStick.ReadValue(), 1.3f);
            // Fine near the middle, quick at the rim, and the last bit of speed builds up over a moment so a flick stays controllable.
            var stick = Curve(g.rightStick.ReadValue(), 2.1f); padLook = Vector2.Lerp(padLook, stick, Clock.EaseRaw(stick.sqrMagnitude > padLook.sqrMagnitude ? 14 : 40));
            i.Look += new Vector2(padLook.x * PadYaw, padLook.y * PadPitch) * (Clock.Raw * Sensitivity);
            i.Fire |= g.rightTrigger.ReadValue() > .25f || g.rightShoulder.isPressed; bool south = g.buttonSouth.isPressed; dry &= south; i.Float |= south && !dry || g.leftTrigger.ReadValue() > .25f;
            i.Interact |= g.buttonWest.wasPressedThisFrame; i.Cash |= g.buttonNorth.wasPressedThisFrame; i.Shop |= g.buttonEast.wasPressedThisFrame;
            i.Pause |= g.startButton.wasPressedThisFrame; i.Decline |= g.dpad.down.wasPressedThisFrame;
        }
        static Vector2 Curve(Vector2 v, float power)
        {
            float m = v.magnitude; if (m < .14f) return default;
            return v / m * Mathf.Pow(Mathf.Clamp01((m - .14f) / .8f), power);
        }
    }
}
