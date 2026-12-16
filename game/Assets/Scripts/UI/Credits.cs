using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>The credits: the logo, then cards let down on a string in a bulldog clip, each with a sticker. Few, short, and true. Also the little thread that fills while you hold a button to skip.</summary>
    public sealed class Credits
    {
        public bool IsOpen { get; private set; }
        /// <summary>All of them have been and gone.</summary>
        public bool Done { get; private set; }

        readonly struct Card
        {
            public readonly float At, For, Size, High; public readonly string Small, Big, Under; public readonly int Sticker; public readonly Color Ink;
            public Card(float at, float length, string small, string big, string under, float size, int sticker, Color ink, float high) { At = at; For = length; Small = small; Big = big; Under = under; Size = size; Sticker = sticker; Ink = ink; High = high; }
        }
        static readonly Card[] cards =
        {
            new Card(2.2f, 7, "", "", "", 0, 0, default, 0),
            new Card(10.2f, 4.8f, "Made by", "Nearby", "", 150, 24, Kit.Coral, 330),
            new Card(16, 6, "Inspired by the feel of", "One Billion Ducks", "by Kukatoo", 92, 20, Kit.C("2f8f86"), 372),
            new Card(23, 5, "No umbrellas", "were harmed", "", 118, 2, Kit.Coral, 330),
            new Card(29, 6.4f, "Crumpet", "as herself", "", 128, 17, Kit.C("4f9a3c"), 330),
        };
        const float Length = 37, Rope = 250, Wide = 640, SkipWide = 250;

        readonly RectTransform sheet, logo, boot, card, paper, skip, thread; readonly RectTransform[] canopy = new RectTransform[2]; readonly Image sticker; readonly TextMeshProUGUI big, small, under; readonly Cap key;
        Bounce swing = new Bounce(0), drop = new Bounce(0), stuck = new Bounce(0); float t, skipping; int shown = -1;

        public Credits(Transform safe)
        {
            sheet = Kit.Sheet(safe, "credits", 12); logo = Kit.Box(sheet, "logo", 0, .5f); boot = Kit.Pic(logo, "logo_boot", .5f, .5f, 0, 0).rectTransform; Kit.Pic(logo, "logo", .5f, .5f, 0, 0);
            for (int i = 0; i < 2; i++) canopy[i] = Kit.Pic(logo, "canopy_" + i, .5f, .5f, i == 0 ? -149.8f : 34.2f, -129f, .9f).rectTransform;
            card = Kit.Box(sheet, "card", 0, 1); var rope = Kit.Pic(card, "white", .5f, .5f, 0, -Rope / 2 + 160); rope.rectTransform.sizeDelta = new Vector2(7, Rope + 320); rope.color = Kit.C("a87b4a");
            paper = Kit.Patch(card, "page_l", .5f, .5f, 0, 0, Wide, 330).rectTransform; Kit.Pic(card, "clip", .5f, .5f, 0, -Rope - 34);
            small = Kit.Text(paper, "", 46, Kit.Ink, .5f, .5f, 0, 78, Wide - 60, 60, Kit.Face.Body); big = Kit.Text(paper, "", 110, Kit.Coral, .5f, .5f, 0, 0, Wide - 70, 160).Fit(60); under = Kit.Text(paper, "", 44, Kit.Ink, .5f, .5f, 0, -100, Wide - 60, 60, Kit.Face.Body);
            sticker = Kit.Pic(paper, "sticker_17", 1, 0, -30, 34, 1.15f);
            skip = Kit.Box(sheet, "skip", 1, 0, -232, 84); key = new Cap(skip, 0, .5f, -SkipWide / 2 - 34, 6, .7f); Kit.Text(skip, "Hold to skip", 38, Color.white, .5f, .5f, 8, 10, SkipWide, 50, Kit.Face.BodyInk); var line = Kit.Pic(skip, "white", .5f, .5f, 0, 0); line.color = Kit.Butter; thread = line.rectTransform.Pivot(0, .5f); thread.anchoredPosition = new Vector2(8 - SkipWide / 2, -24); sheet.Show(false);
        }

        public void Open() { IsOpen = true; Done = false; t = 0; shown = -1; sheet.Show(true); logo.Show(false); card.Show(false); }
        public void Close() { IsOpen = Done = false; skipping = 0; sheet.Show(false); }
        /// <summary>0..1 how long the button has been held.</summary>
        public void Skip(float k) => skipping = k;

        public void Tick(float dt)
        {
            bool skips = skipping > .01f && !Game.I.Paused; if (sheet.gameObject.activeSelf != (IsOpen || skips)) sheet.Show(IsOpen || skips); if (!sheet.gameObject.activeSelf) return;
            skip.Show(skips); if (skips) { key.Set(Glyph.Float); thread.sizeDelta = new Vector2(SkipWide * skipping, 9); }
            if (!IsOpen) { logo.Show(false); card.Show(false); return; } if (Game.I.Paused) return;
            t += dt; Done = t > Length; int at = -1; for (int i = 0; i < cards.Length; i++) if (t >= cards[i].At && t < cards[i].At + cards[i].For + .5f) at = i;
            if (at != shown) { shown = at; logo.Show(at == 0); card.Show(at > 0); if (at >= 0) Hang(at); } if (at < 0) return;
            bool off = t > cards[at].At + cards[at].For; if (off && drop.To > 0) { drop.To = 0; Sfx.Ui("ui_close", .6f); }
            float d = off ? drop.Step(dt, 1.5f, 1) : drop.Step(dt, 1.35f, .52f), s = swing.Step(dt, .42f, .09f), x = Mathf.Min(540, Game.I.Ui.Size.x * .3f), room = Mathf.Min(1, x / 480), n = Clock.RawNow;
            if (at == 0)
            {
                logo.anchoredPosition = new Vector2(x, 60 + (1 - d) * 900); logo.Turn((1 - d) * -8 + s * 3); logo.Scale(.86f * room); for (int i = 0; i < 2; i++) canopy[i].Turn((i == 0 ? -1 : 1) * (Prefs.Calm ? 0 : n * 16 + (1 - d) * 200)); boot.anchoredPosition = new Vector2(496 - (1 - d) * 700, 128 + Mathf.Sin(n * 2.1f) * 8); boot.Turn(10 + Mathf.Sin(n * 1.7f) * 4); return;
            }
            card.anchoredPosition = new Vector2(x, (1 - d) * 860); card.Turn(s * 6 + (Prefs.Calm ? 0 : Kit.Alternate(4.8f) * 1.1f)); card.Scale(room); if (t > cards[at].At + .95f && stuck.To == 0) { stuck.Snap(1.7f); stuck.To = 1; sticker.Show(true); Sfx.Ui("button", .9f); swing.Kick(.35f); } if (stuck.To > 0) sticker.transform.Scale(1.15f * stuck.Step(dt, 3.2f, .5f));
        }

        void Hang(int i)
        {
            drop.Snap(0); drop.To = 1; swing.Snap(0); swing.Kick(i % 2 == 0 ? 2.6f : -2.6f); stuck.Snap(0); sticker.Show(false); Sfx.Ui("ui_open", .7f); if (i == 0) return;
            var c = cards[i]; bool three = c.Under.Length > 0; paper.sizeDelta = new Vector2(Wide, c.High); paper.anchoredPosition = new Vector2(0, -Rope - 72 - c.High / 2); small.text = c.Small; big.text = c.Big; big.fontSizeMax = big.fontSize = c.Size; big.color = c.Ink; under.text = c.Under;
            small.rectTransform.anchoredPosition = new Vector2(0, three ? 88 : 72); big.rectTransform.anchoredPosition = new Vector2(0, three ? 0 : -26); sticker.Swap("sticker_" + c.Sticker, 1.15f); sticker.rectTransform.anchoredPosition = new Vector2(14, 4); sticker.transform.localRotation = Quaternion.Euler(0, 0, i % 2 == 0 ? 11 : -9);
        }
    }
}
