using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>
    /// A new name for a frog, on a big label at the very top, where no keyboard made of glass can cover it. Write one, or draw one out of the
    /// hat (which is how it is done on a pad); the tick keeps it.
    /// </summary>
    public sealed class Namer
    {
        static readonly string[] hat = { "Nigel", "Custard", "Brenda", "Trousers", "Plop", "Admiral", "Tweed", "Muriel", "Splosh", "Kevin", "Turnip", "Professor", "Clive", "Pudding", "Doris", "Biscuit", "Sir Hops", "Moss", "Gravy", "Beryl" };

        public bool IsOpen { get; private set; }
        /// <summary>Somebody is writing: letters are letters now, not orders.</summary>
        public bool Writing => IsOpen && entry.isFocused;
        readonly RectTransform sheet, card; readonly CanvasGroup group; readonly TMP_InputField entry; readonly Tap draw, keep; RectTransform sitter;
        Bounce down = new Bounce(0), hop = new Bounce(0); int frog, drawn; string was;

        public Namer(Transform safe)
        {
            sheet = Kit.Sheet(safe, "namer", 30, true); group = sheet.Group(); var dim = Kit.Box(sheet, "dim").Fill(-300, -300, -300, -300).gameObject.AddComponent<Image>(); dim.color = new Color(.07f, .08f, .2f, .5f); Tap.On(dim.rectTransform, () => Close(true), true).Grow = 1;
            card = Kit.Box(sheet, "card", .5f, 1, 0, 0, 1180, 300); Kit.Patch(card, "sheet", .5f, .5f, 0, 0, 1180, 300).raycastTarget = true; Kit.Patch(card, "recess", 0, .5f, 150, 0, 216, 224);
            var line = Kit.Patch(card, "label", 0, .5f, 530, 0, 500, 130); line.raycastTarget = true; var vp = Kit.Box(line.transform, "viewport", .5f, .5f, 0, 2, 440, 92); vp.gameObject.AddComponent<RectMask2D>();
            var text = Kit.Text(vp, "", 68, Kit.Ink, .5f, .5f, 0, 0, 10, 10); text.rectTransform.Fill(); text.Fit(36); text.richText = false;
            entry = line.gameObject.AddComponent<TMP_InputField>(); entry.textViewport = vp; entry.textComponent = text; entry.characterLimit = 14; entry.lineType = TMP_InputField.LineType.SingleLine;
            entry.customCaretColor = true; entry.caretColor = Kit.Coral; entry.caretWidth = 5; entry.selectionColor = Kit.Butter.Fade(.8f); entry.transition = Selectable.Transition.None; entry.richText = false;
            entry.shouldHideMobileInput = entry.onFocusSelectAll = true; entry.onSubmit.AddListener(_ => Close(true)); entry.onValueChanged.AddListener(_ => { if (Writing) Sfx.Ui("ui_move", .4f, 1.2f); });
            entry.onValidateInput = (s, i, c) => text.font.HasCharacter(c, true) ? c : '\0';          // a letter nobody can draw would leave a frog without a name
            draw = Round("icon_hat", 870, Kit.Sea, Draw); keep = Round("icon_tick", 1048, Kit.Butter, () => Close(true)); Next(entry, null, null, draw); Next(draw, null, keep, null); Next(keep, draw, null, null); sheet.Show(false);
        }
        Tap Round(string icon, float x, Color c, System.Action act)
        {
            var r = Kit.Box(card, icon, 0, .5f, x, 0, 160, 160); Kit.Pic(r, "round", .5f, .5f, 0, 0, .66f).color = c; Kit.Pic(r, icon, .5f, .5f, 0, 3, 1.02f); var t = Tap.On(r, act); t.Paper = true; return t;
        }
        /// <summary>Nothing under the card may take the focus.</summary>
        static void Next(Selectable of, Selectable left, Selectable right, Selectable down) => of.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = left, selectOnRight = right, selectOnDown = down };

        public Tap First => draw;
        public void Open(int frog)
        {
            if (IsOpen) return; IsOpen = true; this.frog = frog; var f = Game.I.P.frogs[frog]; sheet.Show(true); group.blocksRaycasts = true; was = f.name; entry.text = was; down.To = 1; drawn = Random.Range(0, hat.Length); Sfx.Ui("ui_open", .8f, 1.3f);
            if (sitter) Object.Destroy(sitter.gameObject); sitter = Kit.Box(card, "sitter", 0, .5f, 150, 14, 232, 232); var face = Portraits.Frog(f.style); if (face) Portraits.Show(sitter, face, .04f, Color.white); else Kit.Pic(sitter, "tab_frogs", .5f, .5f, 0, 0, 1.1f);
            if (GameInput.Device == Device.Pad) Game.I.Ui.Select(draw); else entry.ActivateInputField();
        }
        void Draw() { string n; do n = hat[drawn++ % hat.Length]; while (n == entry.text); entry.DeactivateInputField(); entry.text = n; hop.Kick(12); Sfx.Ui("ribbit", .6f, Random.Range(1.1f, 1.4f)); }

        public void Close(bool keep)
        {
            if (!IsOpen) return; IsOpen = false; group.blocksRaycasts = false; down.To = 0; string n = entry.text.Trim(); entry.DeactivateInputField(); Sfx.Ui("ui_close", .8f, 1.3f); Game.I.Ui.Shop.Named(frog);
            if (!keep || n.Length == 0 || n == was || frog >= Game.I.P.frogs.Count) return; Game.I.P.frogs[frog].name = n; Game.I.Frogs.Sync(); Stickers.Give("named"); Sfx.Ui("ribbit"); Game.I.Ui.Shop.Named(frog);
        }

        public void Tick(float dt)
        {
            if (!sheet.gameObject.activeSelf) return; float d = down.Step(dt, 2.6f, .62f), h = hop.Step(dt, 3.4f, .3f); if (!IsOpen && d < .01f) { sheet.Show(false); return; }
            group.alpha = Mathf.Clamp01(d * 3); card.anchoredPosition = new Vector2(0, Mathf.LerpUnclamped(220, -190, d)); card.Scale(Mathf.Min(1, (Game.I.Ui.Size.x - 40) / 1180)); card.Turn((1 - d) * 7 - .5f);
            sitter.Turn(h * 9); sitter.localScale = new Vector3(1 - h * .06f, 1 + h * .1f, 1);
        }
    }
}
