using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>The front of the game: the logo over the real place with Crumpet in front of it, one big label to press, three small ones.</summary>
    public sealed class TitleScreen
    {
        public bool IsOpen { get; private set; }
        public Tap First => ask.gameObject.activeSelf ? no : play;
        readonly RectTransform sheet, logo, boot, corner, ask; readonly RectTransform[] canopy = new RectTransform[2], drip = new RectTransform[9];
        readonly float[] dripAge = new float[9]; readonly Tap play, no; readonly TextMeshProUGUI playText, under; readonly Image sound; readonly CanvasGroup group;
        readonly Tap fresh; readonly Poster star = new Poster(); readonly Touch.Zone poke; float nudge; bool crossed;
        Bounce logoIn = new Bounce(0), playIn = new Bounce(0), bootIn = new Bounce(0), askIn = new Bounce(0); float age, fade;

        public TitleScreen(Transform safe)
        {
            sheet = Kit.Sheet(safe, "title", 40, true); group = sheet.Group(); logo = Kit.Box(sheet, "logo", .5f, 1, 0, -330);
            boot = Kit.Pic(logo, "logo_boot", .5f, .5f, 0, 0).rectTransform; Kit.Pic(logo, "logo", .5f, .5f, 0, 0);
            for (int i = 0; i < 2; i++) canopy[i] = Kit.Pic(logo, "canopy_" + i, .5f, .5f, i == 0 ? -149.8f : 34.2f, -129f, .9f).rectTransform;
            for (int i = 0; i < drip.Length; i++)
            {
                drip[i] = Kit.Pic(logo, "dropfill", .5f, .5f, 0, 0, .2f + i % 3 * .05f).rectTransform; drip[i].GetComponent<Image>().color = Kit.C("bfe6f2");
                dripAge[i] = i * .37f;
            }

            var p = Kit.Box(sheet, "play", .5f, 0, 0, 232, 470, 150); Kit.Pic(p, "slot", .5f, .5f, 0, 0, 1.12f); Kit.Pic(p, "icon_play", 0, .5f, 112, 2, .8f);
            playText = Kit.Text(p, "Play", 74, Kit.Ink, .5f, .5f, 42, 4, 310, 100).Fit(40); play = Tap.On(p, Go); play.Ring = -6; play.Grow = 1.06f;
            under = Kit.Text(sheet, "", 40, Kit.Cream, .5f, 0, 0, 112, 800, 56, Kit.Face.BodyInk);

            float hand = Player.TitleSide; corner = Kit.Box(sheet, "corner", hand > 0 ? 1 : 0, 0, 0, 0);          // the small buttons lie under the Stand, the version under Crumpet
            fresh = Small("icon_new", -364 * hand, Ask); Small("icon_settings", -232 * hand, () => Game.I.Ui.Pause.Open()); sound = Small("icon_sound", -100 * hand, () => { Prefs.SetMuted(!Prefs.Muted); sound.Swap(Prefs.Muted ? "icon_mute" : "icon_sound", .74f); }).transform.GetChild(1).GetComponent<Image>();
            if (Application.platform is RuntimePlatform.WindowsPlayer or RuntimePlatform.LinuxPlayer or RuntimePlatform.OSXPlayer && !Dev.Args.Has("soak"))          // out of the game. Not for the soak test, which presses everything there is
                Small("icon_leave", -100 * hand, Application.Quit).Rect().anchoredPosition += new Vector2(0, 132);
            Kit.Text(sheet, "v" + Application.version, 28, Kit.Cream.Fade(.8f), hand > 0 ? 0 : 1, 0, 24 * hand, 34, 200, 40, Kit.Face.BodyInk, hand > 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Right).rectTransform.Pivot(hand > 0 ? 0 : 1, .5f);
            var her = Kit.Box(sheet, "crumpet", 0, 0, 0, 0, 420, 420); her.gameObject.AddComponent<Hit>().raycastTarget = true; poke = her.gameObject.AddComponent<Touch.Zone>(); her.SetAsFirstSibling();

            ask = Kit.Box(sheet, "ask", .5f, 0, 0, 260, 720, 330); Kit.Patch(ask, "sheet", .5f, .5f, 0, 0, 720, 330); Kit.Pic(ask, "icon_new", 0, 1, 70, -62, .9f);
            Kit.Text(ask, "Start again?", 66, Kit.Ink, .5f, .5f, 20, 78, 600, 90);
            Kit.Text(ask, "Your brollies blow away.", 36, Kit.Ink, .5f, .5f, 0, 14, 640, 50, Kit.Face.Body);
            no = Choice("Keep mine", -164, Kit.Butter, () => Asking(false)); Choice("Start again", 164, Kit.Coral, () => { Asking(false); Game.I.NewGame(); });
            ask.Show(false); sheet.Show(false);
        }
        Tap Small(string icon, float x, System.Action act)
        {
            var r = Kit.Box(corner, icon, 0, 0, x, 84, 116, 116); Kit.Pic(r, "knob", .5f, .5f, 0, 0, .78f); Kit.Pic(r, icon, .5f, .5f, 0, 2, .74f);
            var t = Tap.On(r, act); t.Ring = -6; t.Grow = 1.1f; return t;
        }
        Tap Choice(string words, float x, Color c, System.Action act)
        {
            var r = Kit.Box(ask, words, .5f, .5f, x, -82, 300, 104); Kit.Patch(r, "label", .5f, .5f, 0, 0, 300, 100).color = c;
            Kit.Text(r, words, 44, Kit.Ink, .5f, .5f, 0, 2, 270, 70); var t = Tap.On(r, act); t.Paper = true; return t;
        }

        public void Open()
        {
            IsOpen = true; age = 0; fade = 0; sheet.Show(true); group.blocksRaycasts = true; var P = Game.I.P; bool been = P.total > 0 || P.shots > 0;
            playText.text = P.finished ? "Once more" : been ? "Carry on" : "Play"; Kit.Begin();
            if (been) { Kit.Put(P.Place.Name); Kit.Put(" • "); Kit.Long(P.total); Kit.Put(" brollies"); } Kit.Into(under); fresh.Show(been);
            crossed = Prefs.Muted; sound.Swap(crossed ? "icon_mute" : "icon_sound", .74f); logoIn.Snap(0); logoIn.To = 1; playIn.Snap(0); bootIn.Snap(0); ask.Show(false);
            GameInput.CaptureMouse(false); Music.PlayTitle();
        }
        public void Close() { if (!IsOpen) return; IsOpen = false; group.blocksRaycasts = false; star.Leave(); Music.SetPlace(Game.I.P.place); }
        public void Back() { if (ask.gameObject.activeSelf) Asking(false); }
        /// <summary>Start again? Not without asking.</summary>
        public void Ask() => Asking(true);
        void Asking(bool on) { ask.Show(on); play.Show(!on); under.Show(!on); askIn.Snap(.6f); askIn.To = 1; Game.I.Ui.Select(on ? no : play); }
        void Go() { Sfx.Ui("buy_big"); if (Game.I.P.shots == 0 && Game.I.P.total == 0) Game.I.NewGame(); else Game.I.Play(); }

        static Vector2 Pointer(Vector2 without)
        {
            var m = UnityEngine.InputSystem.Mouse.current; if (m == null || GameInput.Device != Device.Mouse) return without; var at = m.position.ReadValue(); return float.IsNaN(at.x + at.y) ? without : new Vector2(Mathf.Clamp01(at.x / Screen.width), Mathf.Clamp01(at.y / Screen.height));
        }

        public void Tick(float dt)
        {
            var ui = Game.I.Ui; var on = ui.Selected; if (star.On || IsOpen) star.Tick(dt, Pointer(ui.ToViewport(on ? (RectTransform)on.transform : play.Rect())));
            if (!sheet.gameObject.activeSelf) return; age += dt; fade = Mathf.MoveTowards(fade, IsOpen ? 1 : 0, dt * (IsOpen ? 2.5f : 4)); group.alpha = fade; group.interactable = IsOpen && !ui.Pause.IsOpen;          // or the pad wanders off the settings on to 'start again'
            if (crossed != Prefs.Muted) { crossed = Prefs.Muted; sound.Swap(crossed ? "icon_mute" : "icon_sound", .74f); }
            if (!IsOpen && fade <= 0) { sheet.Show(false); return; }
            float l = logoIn.Step(dt, 1.7f, .5f), b = bootIn.Step(dt, 1.5f, .62f), room = Mathf.Min(1, ui.Size.x / 1500); bool still = Prefs.Calm;
            float wide = ui.Size.x, side = wide > 1700 ? -30 * Player.TitleSide : 0;
            if (IsOpen)
            {   // the middle of what the logo leaves free
                float all = ui.Root.pixelRect.width / ui.Root.scaleFactor, hand = Player.TitleSide, cut = hand > 0 ? ui.Notch : all - ui.Notch - wide; star.Show(hand * ((cut + Mathf.Clamp((wide / 2 + side * hand - 520 * room) * .5f + 95, 270, 400)) / all * 2 - 1));
                poke.GetComponent<RectTransform>().anchoredPosition = Vector2.Scale(star.Viewport, ui.Size); if (poke.Pressed) { poke.Pressed = false; star.Poke(); }
            }
            if (IsOpen && !still && (nudge -= dt) < 0) { nudge = 4.5f; if (age > 3) { play.Lean.Kick(64); play.Size.Kick(1.4f); } }            // go on
            if (age > .45f) playIn.To = 1; if (age > .7f) bootIn.To = 1; float out_ = IsOpen ? 0 : 1 - fade;
            logo.anchoredPosition = new Vector2(side, -336 + (1 - l) * 760 + out_ * 500 + (still ? 0 : Mathf.Sin(age * .9f) * 7));
            logo.Turn((1 - l) * -6 + (still ? 0 : Mathf.Sin(age * .7f) * .8f)); logo.Scale(room * .98f);
            for (int i = 0; i < 2; i++) canopy[i].Turn((i == 0 ? -1 : 1) * ((still ? 0 : age * 16) + (1 - l) * 300));
            boot.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-1500, 496, b), Mathf.LerpUnclamped(-260, 128, b) + (still ? 0 : Mathf.Sin(age * 2.1f) * 8));
            boot.Turn(10 + (1 - b) * -30 + (still ? 0 : Mathf.Sin(age * 1.7f) * 4));
            for (int i = 0; i < drip.Length; i++)
            {
                float t = dripAge[i] += dt, fall = Mathf.Max(0, t - .8f); if (fall > 1) { dripAge[i] = -(i * 7 % 5) * .3f; } float x = -470 + (i * 397 % 930);
                drip[i].anchoredPosition = new Vector2(x, (i % 3 == 0 ? 10 : -262) - fall * fall * 620); drip[i].Scale(Mathf.Clamp01(t) * l);
            }
            under.rectTransform.anchoredPosition = new Vector2(side, 112); ask.anchoredPosition = new Vector2(side, 260);
            play.Rect().anchoredPosition = new Vector2(side, Mathf.LerpUnclamped(-160, 232, playIn.Step(dt, 1.9f, .5f)) - out_ * 400); if (!still) play.Lean.To = 0;
            if (ask.gameObject.activeSelf) ask.Scale(askIn.Step(dt, 4, .5f));
        }
    }
}
