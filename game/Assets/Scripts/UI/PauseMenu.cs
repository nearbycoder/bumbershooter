using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>A sheet of paper on a bulldog clip: carry on, sliders that are buttons on a thread, press studs, three sizes of water, the door.</summary>
    public sealed class PauseMenu
    {
        public bool IsOpen { get; private set; }
        public Tap First => carry;
        readonly RectTransform sheet, board; readonly Image dim; readonly Tap carry, leave; readonly TextMeshProUGUI carryText; readonly Image[] waters = new Image[3];
        readonly Image[] ring = new Image[3]; readonly Switch invert, calm, full; readonly Slide sound, music, look; Bounce down = new Bounce(0); float fade;
        bool fromTitle;

        public PauseMenu(Transform safe)
        {
            sheet = Kit.Sheet(safe, "pause", 50, true); dim = Kit.Box(sheet, "dim").Fill(-200, -200, -200, -200).gameObject.AddComponent<Image>();
            dim.color = Color.clear;
            board = Kit.Box(sheet, "board", .5f, .5f, 0, 0, 900, 930); Kit.Patch(board, "sheet", .5f, .5f, 0, 0, 900, 930); Kit.Pic(board, "clip", .5f, 1, 0, -8);
            var c = Kit.Box(board, "carry", .5f, 1, 0, -142, 470, 128); Kit.Pic(c, "slot", .5f, .5f, 0, 0, 1); Kit.Pic(c, "icon_play", 0, .5f, 112, 2, .68f);
            carryText = Kit.Text(c, "Carry on", 60, Kit.Ink, .5f, .5f, 40, 4, 270, 84).Fit(34); carry = Tap.On(c, Close); carry.Ring = -6;
            sound = new Slide(board, "icon_sound", "Sound", -258, 0, 1, Prefs.Sound, Prefs.SetSound, true);
            music = new Slide(board, "icon_music", "Music", -340, 0, 1, Prefs.Tune, Prefs.SetTune, false);
            look = new Slide(board, "icon_look", "Look speed", -422, .2f, 3, Prefs.LookSpeed, Prefs.SetLook, false);
            invert = new Switch(board, "icon_invert", "Upside-down look", -506, -205, Prefs.Invert, Prefs.SetInvert);
            calm = new Switch(board, "icon_calm", "Keep it calm", -506, 205, Prefs.Calm, Prefs.SetCalm);
            full = new Switch(board, "icon_full", "Full screen", -592, -205, Screen.fullScreen, v => Screen.fullScreen = v);
            var l = Kit.Box(board, "leave", .5f, 1, 205, -592, 390, 92); Kit.Patch(l, "label", .5f, .5f, 0, 0, 376, 88).color = Kit.C("f6c9b8");
            Kit.Pic(l, "icon_leave", 0, .5f, 62, 2, .7f); Kit.Text(l, "Back to title", 34, Kit.Ink, .5f, .5f, 34, 1, 230, 50).Fit(24); leave = Tap.On(l, Leave);
            string[] names = { "Puddle", "Pond", "Ocean" };
            for (int i = 0; i < 3; i++)
            {
                int q = i; var w = Kit.Box(board, "water", .5f, 1, (i - 1) * 262, -760, 240, 178); ring[i] = Kit.Patch(w, "label", .5f, .5f, 0, 0, 240, 178);
                waters[i] = Kit.Pic(w, "quality_" + i, .5f, .5f, 0, 18, 1.12f); Kit.Text(w, names[i], 34, Kit.Ink, .5f, 0, 0, 36, 200, 44);
                Tap.On(w, () => { Prefs.SetQuality(q); Sfx.Ui("ui_click"); Wet(); }).Ring = 0;
            }
            foreach (var t in board.GetComponentsInChildren<Tap>()) t.Paper = true;
            sheet.Show(false);
        }

        public void Open()
        {
            if (IsOpen) return; IsOpen = true; fromTitle = Game.I.Ui.Title.IsOpen; if (!fromTitle) { Game.I.Paused = true; Save.Write(Game.I.P); } sheet.Show(true);
            sheet.Group().blocksRaycasts = true; carryText.text = fromTitle ? "All done" : "Carry on"; leave.Show(!fromTitle);
            sound.Show(Prefs.Sound); music.Show(Prefs.Tune); full.Set(Screen.fullScreen); Wet(); down.To = 1; GameInput.CaptureMouse(false); Sfx.Ui("ui_open", .8f, 1.2f);
            Game.I.Ui.Select(carry);
        }
        public void Close()
        {
            if (!IsOpen) return; IsOpen = false; PlayerPrefs.Save(); sheet.Group().blocksRaycasts = false; down.To = 0; Sfx.Ui("ui_close", .8f, 1.2f);
            if (fromTitle) { Game.I.Ui.Select(Game.I.Ui.Title.First); return; }
            Game.I.Paused = false; if (!Game.I.Ui.Shop.IsOpen && Game.I.State != GameState.Title) GameInput.CaptureMouse(true);
        }
        void Leave() { Close(); Save.Write(Game.I.P); Game.I.State = GameState.Title; Game.I.Ui.Title.Open(); }
        void Wet()
        {
            for (int i = 0; i < 3; i++)
            {
                bool on = Quality.Level == i; ring[i].color = on ? Kit.Butter : Kit.C("f3e8cf"); waters[i].color = on ? Color.white : new Color(.82f, .82f, .86f, .9f);
            }
        }

        public void Tick(float dt)
        {
            if (!sheet.gameObject.activeSelf) return; fade = Mathf.MoveTowards(fade, IsOpen ? 1 : 0, dt * 6); dim.color = new Color(.07f, .08f, .2f, .5f * fade);
            float d = down.Step(dt, 2.4f, .62f); if (!IsOpen && d < .01f && fade <= 0) { sheet.Show(false); return; }
            float fit = Mathf.Min(1, Game.I.Ui.Size.y / 1000); board.Scale(fit); board.anchoredPosition = new Vector2(0, -14 + (1 - d) * 1150);
            board.Turn((1 - d) * -9 - .6f); sound.Tick(dt); music.Tick(dt); look.Tick(dt); invert.Tick(dt); calm.Tick(dt); full.Tick(dt);
        }

        /// <summary>A coat button on a thread. Drag it, or nudge it with left and right.</summary>
        sealed class Slide
        {
            readonly float low, high; readonly System.Action<float> set; readonly Slider slider; readonly RectTransform knob, sewn; bool muting;
            Bounce spin = new Bounce(0);
            public Slide(RectTransform board, string icon, string name, float y, float low, float high, float now, System.Action<float> set, bool blip)
            {
                this.low = low; this.high = high; this.set = set; Kit.Pic(board, icon, 0, 1, 92, y, .74f);
                Kit.Text(board, name, 36, Kit.Ink, 0, 1, 146, y, 230, 50, Kit.Face.Body, TextAlignmentOptions.Left).rectTransform.Pivot(0, .5f);
                var r = Kit.Box(board, "slide", 0, 1, 602, y, 440, 70); r.gameObject.AddComponent<Hit>().raycastTarget = true;
                Kit.Patch(r, "thread", .5f, .5f, 0, 0, 440, 20).color = Kit.C("cfc3a4"); var fill = Kit.Patch(r, "thread", 0, .5f, 0, 0, 10, 20); fill.color = Kit.Coral;
                sewn = fill.rectTransform.Pivot(0, .5f);
                var area = Kit.Box(r, "area").Fill(30, 0, 30, 0); knob = Kit.Box(area, "knob", 0, .5f, 0, 0, 0, 0);
                var button = Kit.Pic(knob, "purse", .5f, .5f, 0, 0, .56f); button.raycastTarget = true; slider = r.gameObject.AddComponent<Slider>();
                slider.transition = Selectable.Transition.None; slider.handleRect = knob; slider.minValue = 0; slider.maxValue = 1;
                slider.value = Mathf.InverseLerp(low, high, now);
                slider.onValueChanged.AddListener(v => { if (muting) return; set(Mathf.Lerp(low, high, v)); spin.Kick(4); Sfx.Ui("button", .6f, .8f + v * .6f); if (blip) Sfx.Ui("hit", .5f); });
            }
            public void Show(float v) { muting = true; slider.value = Mathf.InverseLerp(low, high, v); muting = false; }
            public void Tick(float dt)
            {
                sewn.sizeDelta = new Vector2(30 + slider.value * 380, 20); bool on = Game.I.Ui.Selected == slider.gameObject; spin.To = 0;
                float s = spin.Step(dt, 4, .35f); knob.Turn(-slider.value * 360); knob.Scale((on ? 1.2f : 1) + s * .1f);
            }
        }

        /// <summary>A press stud on a ribbon: snapped to the right is on.</summary>
        sealed class Switch
        {
            bool on; readonly Image track; readonly RectTransform stud; Bounce x = new Bounce(0);
            public Switch(RectTransform board, string icon, string name, float y, float cx, bool now, System.Action<bool> set)
            {
                var r = Kit.Box(board, "switch", .5f, 1, cx, y, 390, 82); Kit.Pic(r, icon, 0, .5f, 50, 1, .66f);
                Kit.Text(r, name, 32, Kit.Ink, 0, .5f, 92, 1, 176, 70, Kit.Face.Body, TextAlignmentOptions.Left).Fit(22).Wrap().rectTransform.Pivot(0, .5f);
                track = Kit.Pic(r, "track", 1, .5f, -62, -2, .78f); stud = Kit.Pic(track.transform, "stud", .5f, .5f, 0, 2, 1.1f).rectTransform;
                Tap.On(r, () => { Set(!on); set(on); Sfx.Ui("ui_click", 1, on ? 1.2f : .9f); }).Ring = -8; Set(now); x.Snap(x.To);
            }
            public void Set(bool v) { on = v; x.To = v ? 1 : 0; }
            public void Tick(float dt)
            {
                float t = x.Step(dt, 5, .5f); stud.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-28, 28, t), 2);
                track.color = Color.Lerp(Kit.C("d8ccb0"), Kit.Leaf, t);
            }
        }
    }
}
