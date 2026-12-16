using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>The picture of a button on whatever the player is holding: key cap, mouse, pad button or finger.</summary>
    public sealed class Cap
    {
        public readonly RectTransform Root; readonly Image img; readonly TextMeshProUGUI word; Glyph glyph = (Glyph)(-1); Device device; readonly Image[] dots = new Image[4];
        public float Width { get; private set; }
        /// <summary>A picture with bits sticking out at the sides: nothing may tuck under it.</summary>
        public bool Wide { get; private set; }

        public Cap(Transform parent, float ax, float ay, float x, float y, float scale = 1)
        {
            Root = Kit.Box(parent, "cap", ax, ay, x, y); Root.Scale(scale); img = Kit.Patch(Root, "key", .5f, .5f, 0, 0, 84, 84);
            word = Kit.Text(Root, "", 34, Kit.Ink, .5f, .5f, 0, 4, 120, 60);
            for (int d = 0; d < 4; d++) { float a = d * 90 * Mathf.Deg2Rad; dots[d] = Kit.Pic(Root, "dropspot", .5f, .5f, Mathf.Sin(a) * 18, 3 + Mathf.Cos(a) * 18, .9f); dots[d].Show(false); }      // top, right, bottom, left
        }

        static readonly string[] keys = { "", "WASD", "", "", "E", "Tab", "R", "Space", "X" }, pads = { "", "", "", "RT", "X", "B", "Y", "LT", "" };
        static readonly string[] touches = { "finger", "finger", "finger", "icon_boot", "icon_hand", "icon_roll", "icon_bell", "icon_float", "icon_close" };
        public void Set(Glyph g)
        {
            if (g == glyph && device == GameInput.Device) return; glyph = g; device = GameInput.Device; int i = (int)g; word.text = "";
            Wide = device == Device.Mouse && g == Glyph.Look;
            // other makers print other things on the four buttons: show which of them it is, not a letter
            int face = device != Device.Pad || Xbox ? -1 : g == Glyph.Cash ? 0 : g == Glyph.Shop ? 1 : g == Glyph.Interact ? 3 : -1;
            for (int d = 0; d < 4; d++) { dots[d].Show(face >= 0); dots[d].color = Kit.Ink.Fade(d == face ? 1 : .22f); }
            if (device == Device.Touch) Pic(touches[i], g is Glyph.Move or Glyph.Look ? .9f : .95f);
            else if (device == Device.Pad)
            {
                if (g == Glyph.Move || g == Glyph.Look) Pic("stick", 1); else if (g == Glyph.Decline) Pic("dpad", 1);
                else { Pic(g == Glyph.Fire || g == Glyph.Float ? "trigger" : "pad", 1); word.text = face >= 0 ? "" : pads[i]; }
            }
            else if (g == Glyph.Fire) Pic("mouse_fire", .9f);
            else if (g == Glyph.Look) Pic("mouse_look", .9f);
            else
            {
                img.type = Image.Type.Sliced; img.sprite = Kit.Get("key"); Width = keys[i].Length > 1 ? 52 + keys[i].Length * 19 : 88;
                img.rectTransform.sizeDelta = new Vector2(Width, 90); word.text = keys[i];
            }
        }
        static bool Xbox { get { var p = UnityEngine.InputSystem.Gamepad.current; if (p == null) return true; string id = (p.layout + p.description.interfaceName + p.description.product).ToLowerInvariant(); return id.Contains("xinput") || id.Contains("xbox") || id.Contains("045e"); } }
        void Pic(string name, float scale) { img.type = Image.Type.Simple; img.Swap(name, scale); Width = img.rectTransform.sizeDelta.x; }
    }
}
