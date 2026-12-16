using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Finger = UnityEngine.InputSystem.TouchPhase;

namespace Bumbershooter.Dev
{
    /// <summary>
    /// Fingers, a keyboard and a pad that are not there, fed through the Input System like real ones, so that films prove the whole way
    /// from the glass to the game: do=Dev.HandDev.Thumbs;film=thumbs,9. Every scene runs beside the film. Fingertips are drawn.
    /// Phones for it to hold: do=Dev.HandDev.Iphone | Android | Small | Ipad, after res=.
    /// </summary>
    public static class HandDev
    {
        static Game G => Game.I; static Ui U => G.Ui;
        static Touchscreen glass; static Gamepad pad; static Keyboard keys; static readonly Image[] tips = new Image[3]; static readonly Vector2[] last = new Vector2[3]; static RectTransform bezel;

        // ---------------------------------------------------------------- phones

        /// <summary>6.1 inches, notch on the left, home bar below, 460 dots an inch.</summary>
        public static void Iphone() { Wear(141, 63, 141, 460); Black(0, .5f, 45, 0, 110, 520); Black(.5f, 0, 0, 26, 620, 15); }
        /// <summary>6.1 inches, 2340 x 1080, a camera in a hole.</summary>
        public static void Android() { Wear(96, 0, 0, 422); Black(0, .5f, 52, 0, 62, 62); }
        /// <summary>1280 x 720, nothing cut out of it.</summary>
        public static void Small() => Wear(0, 0, 0, 241);
        public static void Ipad() { Wear(0, 40, 0, 264); Black(.5f, 0, 0, 18, 640, 10); }
        /// <summary>Back to a desk and a screen.</summary>
        public static void Away() { Ui.Pretend = null; Ui.PretendDpi = 0; if (bezel) Object.Destroy(bezel.gameObject); }
        static void Wear(float left, float bottom, float right, float dpi)
        {
            var px = ((RectTransform)U.Root.transform).rect.size * U.Root.scaleFactor; Ui.Pretend = new Rect(left, bottom, px.x - left - right, px.y - bottom); Ui.PretendDpi = dpi;
            GameInput.Device = Device.Touch; Plug(); if (bezel) Object.Destroy(bezel.gameObject); bezel = Kit.Sheet(U.Root.transform, "bezel", 900);
        }
        static void Black(float ax, float ay, float x, float y, float w, float h)
        {
            float u = U.Root.scaleFactor; var i = Kit.Box(bezel, "cut", ax, ay, x / u, y / u, w / u, h / u).gameObject.AddComponent<Image>(); i.sprite = Kit.Get("white"); i.color = Color.black; i.raycastTarget = false;
        }

        // ---------------------------------------------------------------- devices

        static void Plug()
        {
            if (glass != null) return; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; glass = InputSystem.AddDevice<Touchscreen>(); Tap.Module.enabled = true;
        }
        static void Run(IEnumerator scene) { Plug(); Tap.Module.enabled = true; G.StartCoroutine(scene); }
        static IEnumerator Rest(float seconds) { for (float t = 0; t < seconds; t += Clock.Raw) yield return null; }

        static Vector2 Screen => ((RectTransform)U.Root.transform).rect.size * U.Root.scaleFactor;
        static Vector2 On(RectTransform r, float x = .5f, float y = .5f)
        {
            var v = U.ToViewport(r); var size = Vector2.Scale(r.rect.size, (Vector2)r.lossyScale / U.Root.transform.lossyScale.x) * U.Root.scaleFactor; return Vector2.Scale(v, Screen) + Vector2.Scale(size, new Vector2(x - .5f, y - .5f));
        }
        static Vector2 Spot(float x, float y) => Vector2.Scale(new Vector2(x, y), Screen);
        static RectTransform Named(string path) { var g = GameObject.Find(path); if (!g) Debug.LogError("[Hand] nothing called " + path); return g ? (RectTransform)g.transform : (RectTransform)U.Root.transform; }

        static void Touch(int id, Finger phase, Vector2 at)
        {
            if (phase == Finger.Began) last[id] = at;
            InputSystem.QueueStateEvent(glass, new TouchState { touchId = id + 1, phase = phase, position = at, delta = at - last[id], pressure = 1 }); last[id] = at; Draw(id, phase != Finger.Ended, at);
        }
        static void Draw(int id, bool on, Vector2 at)
        {
            if (!tips[id]) { tips[id] = Kit.Pic(Kit.Sheet(U.Root.transform, "tip " + id, 901), "ring", 0, 0, 0, 0, .62f); tips[id].color = new Color(1, 1, 1, .9f); }
            tips[id].Show(on); tips[id].rectTransform.anchoredPosition = at / U.Root.scaleFactor;
        }
        /// <summary>One finger down, along a line, and up again.</summary>
        static IEnumerator Drag(int id, Vector2 from, Vector2 to, float seconds, float after = 0, bool flick = false)
        {
            Touch(id, Finger.Began, from); yield return null;
            for (float t = 0; t < seconds; t += Clock.Raw) { float k = Mathf.Clamp01(t / seconds); Touch(id, Finger.Moved, Vector2.Lerp(from, to, flick ? k * k : Mathf.SmoothStep(0, 1, k))); yield return null; }
            for (float t = 0; t < after; t += Clock.Raw) { Touch(id, Finger.Moved, to); yield return null; }
            Touch(id, Finger.Ended, to); yield return null;
        }
        static IEnumerator Poke(Vector2 at, float seconds = .07f, int id = 0) => Drag(id, at, at, 0, seconds);

        // ---------------------------------------------------------------- scenes with thumbs

        /// <summary>Walks with the left, looks with the right, fires, fires while looking, floats.</summary>
        public static void Thumbs() => Run(ThumbsScene());
        static IEnumerator ThumbsScene()
        {
            yield return Rest(.3f); G.StartCoroutine(Drag(0, Spot(.16f, .3f), Spot(.2f, .5f), .5f, 2.2f)); yield return Rest(.5f);
            yield return Drag(1, Spot(.72f, .5f), Spot(.6f, .68f), .7f, .1f); yield return Drag(1, Spot(.6f, .5f), Spot(.66f, .56f), .5f);
            var boot = Named("low/icon_boot"); yield return Poke(On(boot), .08f, 1); yield return Rest(.4f); yield return Drag(1, On(boot), On(boot) + Spot(-.05f, .06f), 1, .9f);
            yield return Rest(.2f); yield return Poke(On(Named("low/icon_float")), .12f, 1); yield return Rest(.1f); yield return Poke(On(Named("low/icon_float")), 1.3f, 1);
        }
        /// <summary>Two fingers pull the view apart, three come down at once: nothing may happen.</summary>
        public static void Pinch() => Run(PinchScene());
        static IEnumerator PinchScene()
        {
            yield return Rest(.2f); G.StartCoroutine(Drag(0, Spot(.5f, .5f), Spot(.3f, .4f), .8f, .2f)); yield return Drag(1, Spot(.55f, .5f), Spot(.75f, .62f), .8f, .2f); yield return Rest(.3f);
            G.StartCoroutine(Drag(0, Spot(.3f, .4f), Spot(.5f, .5f), .6f)); G.StartCoroutine(Drag(2, Spot(.2f, .5f), Spot(.2f, .55f), .6f)); yield return Drag(1, Spot(.75f, .6f), Spot(.55f, .5f), .6f);
        }
        /// <summary>Opens the roll, holds a pocket down, rings, throws the list, holds a pocket in it, flicks to the next tab and back, closes.</summary>
        public static void ShopVisit() => Run(ShopScene());
        static IEnumerator ShopScene()
        {
            yield return Rest(.3f); yield return Poke(On(Named("high/icon_roll"))); yield return Rest(.9f); yield return Poke(On(U.Shop.TabAt(0))); yield return Rest(.5f);
            yield return Told("hold", Poke(On(Named("page/list/vane"), .62f, .3f), 1.5f)); yield return Rest(.4f); yield return Poke(On(Named("thumb/icon_bell"))); yield return Rest(.8f); yield return Poke(On(U.Shop.TabAt(1))); yield return Rest(.7f);
            yield return Drag(0, Spot(.5f, .3f), Spot(.5f, .62f), .2f, 0, true); yield return Rest(1.2f); yield return Drag(0, Spot(.5f, .45f), Spot(.5f, .6f), .4f, .25f); yield return Rest(.4f);
            yield return Drag(0, On(Named("page/bar"), .5f, .4f), On(Named("page/bar"), .5f, .9f), .5f, .1f); yield return Rest(.3f);
            yield return Told("hold in the list", Poke(Spot(.46f, .5f), 1.5f)); yield return Rest(.3f); yield return Drag(0, Spot(.62f, .5f), Spot(.3f, .51f), .22f, 0, true); yield return Rest(.9f);
            yield return Drag(0, Spot(.3f, .5f), Spot(.62f, .51f), .22f, 0, true); yield return Rest(.8f); yield return Poke(On(Named("thumb/icon_close")));
        }
        /// <summary>What a gesture cost, in the log: proof that it bought something.</summary>
        static IEnumerator Told(string what, IEnumerator gesture) { double had = G.P.buttons; yield return gesture; Debug.Log($"[Hand] {what}: {had:0} -> {G.P.buttons:0} buttons"); }

        /// <summary>Writes a new name on the first frog's label with one finger.</summary>
        public static void Rename() => Run(RenameScene());
        static IEnumerator RenameScene()
        {
            yield return Rest(.3f); if (!U.Shop.IsOpen) { yield return Poke(On(Named("high/icon_roll"))); yield return Rest(.9f); } yield return Poke(On(U.Shop.TabAt(1))); yield return Rest(.7f);
            yield return Poke(On(Named("face/label"))); yield return Rest(.9f); yield return Poke(On(Named("card/icon_hat"))); yield return Rest(.6f); yield return Poke(On(Named("card/icon_hat"))); yield return Rest(.8f);
            yield return Poke(On(Named("card/icon_tick"))); yield return Rest(.9f); Debug.Log("[Hand] renamed: " + G.P.frogs[0].name);
        }

        // ---------------------------------------------------------------- keys and pad

        /// <summary>A whole visit with the keyboard alone: open, walk, buy, hold to buy, ring, another tab, buy, rename, close.</summary>
        public static void Keys() => Run(KeysScene());
        static IEnumerator KeysScene()
        {
            if (keys == null) keys = InputSystem.AddDevice<Keyboard>(); yield return Rest(.4f); yield return Type(Key.Tab); yield return Rest(.9f); yield return Type(Key.Digit1); yield return Rest(.4f); yield return Type(Key.DownArrow);
            yield return Told("enter", Type(Key.Enter)); yield return Rest(.4f); yield return Type(Key.RightArrow); yield return Told("enter held", Type(Key.Enter, 1.4f)); yield return Rest(.4f); yield return Told("R", Type(Key.R)); yield return Rest(.6f);
            yield return Type(Key.UpArrow); yield return Type(Key.UpArrow); yield return Type(Key.Digit2); yield return Rest(.5f); yield return Type(Key.DownArrow); yield return Told("enter", Type(Key.Enter)); for (int i = 0; i < 3; i++) yield return Type(Key.LeftArrow);
            yield return Type(Key.Enter); yield return Rest(.9f); yield return Type(Key.DownArrow); yield return Type(Key.Escape); yield return Rest(.6f); yield return Type(Key.Tab); yield return Rest(.8f); Debug.Log($"[Hand] closed: {!U.Shop.IsOpen}");
        }
        static IEnumerator Type(Key k, float seconds = .07f) { InputSystem.QueueStateEvent(keys, new KeyboardState(k)); yield return Rest(seconds); InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return Rest(.16f); }

        /// <summary>The same with a pad alone: B opens and closes, shoulders leaf, the cross walks, A buys, Y rings, a frog gets a name out of the hat.</summary>
        public static void Pad() => Run(PadScene());
        static IEnumerator PadScene()
        {
            if (pad == null) pad = InputSystem.AddDevice<Gamepad>(); yield return Rest(.4f); yield return Push(GamepadButton.East); yield return Rest(.9f); for (int i = 0; i < 4; i++) yield return Push(GamepadButton.LeftShoulder); yield return Push(GamepadButton.DpadDown);
            yield return Told("A", Push(GamepadButton.South)); yield return Rest(.4f); yield return Push(GamepadButton.DpadRight); yield return Told("A held", Push(GamepadButton.South, 1.4f)); yield return Rest(.4f); yield return Told("Y", Push(GamepadButton.North)); yield return Rest(.6f);
            yield return Push(GamepadButton.RightShoulder); yield return Rest(.5f); yield return Push(GamepadButton.DpadDown); yield return Told("A", Push(GamepadButton.South)); for (int i = 0; i < 3; i++) yield return Push(GamepadButton.DpadLeft); yield return Rest(.2f);
            yield return Push(GamepadButton.South); yield return Rest(.9f); yield return Push(GamepadButton.South); yield return Rest(.5f); yield return Push(GamepadButton.DpadRight); yield return Push(GamepadButton.South); yield return Rest(.8f); Debug.Log("[Hand] renamed: " + G.P.frogs[0].name);
            yield return Push(GamepadButton.East); yield return Rest(.8f); Debug.Log($"[Hand] closed: {!U.Shop.IsOpen}");
        }
        static IEnumerator Push(GamepadButton b, float seconds = .07f) { InputSystem.QueueStateEvent(pad, new GamepadState(b)); yield return Rest(seconds); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Rest(.16f); }
    }
}
