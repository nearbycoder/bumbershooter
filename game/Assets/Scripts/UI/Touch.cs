using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>
    /// On-screen controls: a stick that appears under the left thumb, the view under the right one, a big boot, an umbrella above it,
    /// kit and bell at the top right, and one more button when there is something to take. Fills GameInput.Screen.
    /// </summary>
    public sealed class Touch
    {
        /// <summary>One button or area under one finger.</summary>
        public sealed class Zone : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler
        {
            public bool Held, Pressed; public Vector2 Start, At, Delta; int finger = -999;
            public void OnPointerDown(PointerEventData e) { if (Held) return; finger = e.pointerId; Held = Pressed = true; Start = At = e.position; }
            public void OnDrag(PointerEventData e) { if (e.pointerId != finger) return; At = e.position; Delta += e.delta; }
            public void OnPointerUp(PointerEventData e) { if (e.pointerId == finger) { Held = false; finger = -999; } }
            void OnDisable() { Held = Pressed = false; Delta = default; finger = -999; }
        }
        sealed class Round { public RectTransform R; public Zone Z; public Image Back; public Bounce S = new Bounce(1); }

        readonly RectTransform sheet, ring, knob, low, high; readonly Zone stick, view; readonly Round fire, up, kit, bell, take, pause; readonly TMPro.TextMeshProUGUI takeText;
        string said; readonly CanvasGroup ringGroup; float takeSeen, here; Bounce takeIn = new Bounce(0);
        const float Reach = 105, DegreesPerScreen = 150;

        public Touch(Transform safe)
        {
            sheet = Kit.Sheet(safe, "touch", 3, true); stick = Area(0, .42f); view = Area(.42f, 1);
            ring = Kit.Pic(sheet, "ring", 0, 0, 250, 250, .92f).rectTransform; ringGroup = ring.Group(); knob = Kit.Pic(ring, "knob", .5f, .5f, 0, 0, .9f).rectTransform;
            low = Kit.Box(sheet, "low", 1, 0); high = Kit.Box(sheet, "high", 1, 1);
            fire = Button("icon_boot", -186, 190, 1.16f, 1.5f, Kit.Coral, low); up = Button("icon_float", -184, 424, .72f, .92f, Kit.Sea, low);
            take = Button("icon_hand", -420, 150, .76f, .98f, Kit.Butter, low); var strip = Kit.Patch(take.R, "strip", .5f, 1, 0, 26, 210, 74);
            takeText = Kit.Text(strip.transform, "", 38, Kit.Ink, .5f, .5f, 0, 2, 170, 54).Fit(24);
            kit = Button("icon_roll", -92, -88, .62f, .86f, Kit.Cream, high); bell = Button("icon_bell", -226, -88, .62f, .86f, Kit.Cream, high);
            pause = Button("icon_pause", -350, -80, .46f, .6f, Kit.Cream, high); sheet.Show(false);
        }
        Zone Area(float from, float to)
        {
            var r = Kit.Box(sheet, "area"); r.anchorMin = new Vector2(from, 0); r.anchorMax = new Vector2(to, 1); r.offsetMin = r.offsetMax = Vector2.zero;
            r.gameObject.AddComponent<Hit>().raycastTarget = true; return r.gameObject.AddComponent<Zone>();
        }
        Round Button(string icon, float x, float y, float size, float pic, Color c, RectTransform corner)
        {
            var b = new Round { R = Kit.Box(corner, icon, .5f, .5f, x, y, 240 * size, 240 * size) }; b.Back = Kit.Pic(b.R, "round", .5f, .5f, 0, 0, size); b.Back.color = c;
            Kit.Pic(b.R, icon, .5f, .5f, 0, 4, pic); b.R.gameObject.AddComponent<Hit>().raycastTarget = true; b.Z = b.R.gameObject.AddComponent<Zone>(); return b;
        }

        public void Tick(float dt)
        {
            var g = Game.I; bool on = GameInput.Device == Device.Touch && !g.Ui.Modal && g.State == GameState.Playing; sheet.Show(on); ref var s = ref GameInput.Screen;
            s = default; if (!on) { here = 0; return; }
            if (here < 1) { here = Prefs.Calm ? 1 : Mathf.MoveTowards(here, 1, Clock.Raw * 2.6f); float away = Mathf.Pow(1 - Mathf.Clamp01(here * 1.5f - .5f), 3); low.anchoredPosition = new Vector2(away * 720, 0); high.anchoredPosition = new Vector2(0, away * 220); }          // once the roll is out of the way
            float px = g.Ui.Root.pixelRect.height, grip = g.Ui.Grip, unit = g.Ui.Root.scaleFactor * grip, home = 250 * grip; low.Scale(grip); high.Scale(grip); ring.Scale(grip);
            if (stick.Held)
            {
                if (stick.Pressed && RectTransformUtility.ScreenPointToLocalPointInRectangle(sheet, stick.Start, g.Ui.Root.worldCamera, out var at)) ring.anchoredPosition = at - sheet.rect.min;
                var d = (stick.At - stick.Start) / (Reach * unit);
                if (d.sqrMagnitude > 1) d.Normalize(); knob.anchoredPosition = d * Reach; s.Move = d; stick.Pressed = false;
            }
            else
            {
                knob.anchoredPosition = Vector2.Lerp(knob.anchoredPosition, Vector2.zero, 1 - Mathf.Exp(-18 * dt));
                ring.anchoredPosition = Vector2.Lerp(ring.anchoredPosition, new Vector2(home, home), 1 - Mathf.Exp(-9 * dt));
            }
            ringGroup.alpha = Mathf.MoveTowards(ringGroup.alpha, stick.Held ? 1 : .55f, dt * 5);
            // The boot also steers while it is held, so one thumb can aim and fire.
            s.Look = (view.Delta + fire.Z.Delta) / px * DegreesPerScreen * GameInput.Sensitivity;          // GameInput turns it upside down
            view.Delta = fire.Z.Delta = default; s.Fire = fire.Z.Held; s.Float = up.Z.Held;
            s.Shop = Once(kit); s.Cash = Once(bell); s.Pause = Once(pause); s.Interact = Once(take); var radio = g.Ui.Radio; s.Interact |= radio.TappedYes;
            s.Decline = radio.TappedNo; radio.TappedYes = radio.TappedNo = false; string offer = g.Ui.Hud.Offer;
            if (offer != null && offer != said) takeText.text = said = offer;
            takeSeen = offer != null ? .25f : takeSeen - dt; takeIn.To = takeSeen > 0 ? 1 : 0; float k = takeIn.Step(dt, 4, .5f); take.R.Show(k > .03f); Press(fire, dt);
            Press(up, dt); Press(kit, dt); Press(bell, dt); Press(pause, dt); Press(take, dt, k);
        }
        static bool Once(Round b) { bool p = b.Z.Pressed; b.Z.Pressed = false; return p; }
        static void Press(Round b, float dt, float k = 1)
        {
            b.S.To = b.Z.Held ? .88f : 1; b.R.Scale(b.S.Step(dt, 5, .4f) * k); b.Back.color = b.Back.color.Fade(b.Z.Held ? 1 : .92f);
        }
    }
}
