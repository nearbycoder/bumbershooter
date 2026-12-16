using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>Nan on the wind-up wireless: the set hops up buzzing at the bottom left; lines appear in paper bubbles, hers from the left, yours from the right. Dumb widget: Calls drives it.</summary>
    public sealed class Radio
    {
        sealed class Bubble
        {
            public RectTransform Root, Paper, Tail; public TextMeshProUGUI Text; public CanvasGroup Group; public bool Nan;
            public Bounce In = new Bounce(0), Y = new Bounce(0); public float Width, Height; public int Letters = -1;
        }
        public bool IsOpen { get; private set; }
        public bool Bare { get; private set; }
        /// <summary>Wants the free hand: nothing else may ask for it now.</summary>
        public bool Ringing => ringing;
        /// <summary>A finger pressed an answer on the screen this frame; Touch passes it on.</summary>
        public bool TappedYes, TappedNo;
        /// <summary>How high the bubbles reach from the bottom of the screen, 0 without any: other things keep above.</summary>
        public float Top { get; private set; }

        const float Bottom = 64, Wide = 800, RingEvery = 1.2f, RingFor = .62f;
        readonly RectTransform sheet, set, key, hand, aerial, asks; readonly CanvasGroup group; readonly Image buzzA, buzzB; readonly Cap yes, no, skip;
        readonly Bubble[] bubbles = new Bubble[2]; readonly Image[] dots = new Image[3];
        Bounce up = new Bounce(0), hop = new Bounce(0), ask = new Bounce(0); bool ringing; float ringAge, talk; int current = -1; string line;

        public Radio(Transform safe)
        {
            sheet = Kit.Sheet(safe, "wireless", 10, true); group = sheet.Group(); set = Kit.Box(sheet, "set", 0, 0, 176, -220);
            aerial = Kit.Pic(set, "aerial", .5f, .5f, 78, 112).rectTransform.Pivot(.5f, .04f); key = Kit.Pic(set, "windkey", .5f, .5f, 146, -18).rectTransform;
            Kit.Pic(set, "wireless", .5f, .5f, 0, 0); hand = Kit.Pic(set, "dialhand", .5f, .5f, 56, 23, .9f).rectTransform;
            buzzA = Kit.Pic(set, "buzz", .5f, .5f, 180, 100, .9f); buzzB = Kit.Pic(set, "buzz", .5f, .5f, -146, 104, .8f);
            buzzB.transform.localScale = new Vector3(-1, 1, 1);
            asks = Kit.Box(sheet, "asks", 0, 0, 372, 120); Strip("Answer", 50, Color.white, () => TappedYes = true);
            Strip("Not now", -50, Kit.C("efe1c2"), () => TappedNo = true);
            yes = new Cap(asks, 0, .5f, 14, 52); no = new Cap(asks, 0, .5f, 14, -48); skip = new Cap(sheet, 0, 0, 52, 52, .62f);
            for (int i = 0; i < 2; i++)
            {
                var v = bubbles[i] = new Bubble { Root = Kit.Box(sheet, "bubble", 0, 0) }; v.Group = v.Root.Group();
                v.Paper = Kit.Patch(v.Root, "bubble", .5f, .5f, 0, 0, 100, 100).rectTransform; Tap.On(v.Paper, () => TappedNo = IsOpen, true).Grow = 1;
                v.Tail = Kit.Pic(v.Root, "tail", .5f, .5f, 0, 0).rectTransform;
                v.Text = Kit.Text(v.Paper, "", 40, Kit.Ink, .5f, .5f, 0, 2, 100, 100, Kit.Face.Body, TextAlignmentOptions.Left).Wrap(); v.Text.lineSpacing = -8;
                v.Root.Show(false);
            }
            for (int i = 0; i < 3; i++) dots[i] = Kit.Pic(sheet, "dropspot", 0, 0, 0, 0, 1.6f); sheet.Show(false);
        }
        void Strip(string words, float y, Color paper, System.Action act)
        {
            var r = Kit.Box(asks, words, 0, .5f, 140, y, 262, 92); Kit.Patch(r, "strip", .5f, .5f, 0, 0, 262, 92).color = paper;
            Kit.Text(r, words, 42, Kit.Ink, .5f, .5f, 14, 2, 190, 60); Tap.On(r, act, true);
        }

        /// <summary>The wireless pops up buzzing; the player can take it (Interact) or not (Decline).</summary>
        public void Ring(bool on)
        {
            if (on == ringing) return; ringing = on; ask.To = on ? 1 : 0;
            if (on) { Bare = false; sheet.Show(true); ringAge = 0; Clear(); up.To = 1; ask.Snap(0); ask.To = 1; } else if (!IsOpen) up.To = 0;
        }
        /// <summary>bare: no set and no skipping, just what people say to each other's faces.</summary>
        public void Open(bool bare = false) { Bare = bare; IsOpen = true; ringing = false; sheet.Show(true); up.To = 1; ask.To = 0; hop.Kick(10); Clear(); }
        /// <summary>Shows a line; letters = how many are visible so far (typewriter is driven by Calls).</summary>
        public void Line(bool nan, string text, int letters)
        {
            if (text != line || current < 0 || bubbles[current].Nan != nan) { line = text; Push(nan, text); }
            var b = bubbles[current]; if (letters != b.Letters) { b.Letters = letters; b.Text.maxVisibleCharacters = letters; talk = .12f; }
        }
        public void Close() { if (!IsOpen) return; IsOpen = false; up.To = 0; line = null; current = -1; for (int i = 0; i < 2; i++) bubbles[i].In.To = 0; }
        void Clear() { line = null; current = -1; for (int i = 0; i < 2; i++) { bubbles[i].In.Snap(0); bubbles[i].Root.Show(false); } }

        void Push(bool nan, string text)
        {
            int old = current; current = current < 0 ? 0 : 1 - current; var b = bubbles[current]; b.Nan = nan; b.Letters = -1; bool silence = text == "…";
            b.Text.text = silence ? "" : text;
            float room = Mathf.Min(Wide, Edge - Left - 60); b.Text.rectTransform.sizeDelta = new Vector2(room - 110, 400);
            var size = silence ? new Vector2(96, 44) : b.Text.GetPreferredValues(text, room - 110, 400);
            b.Width = Mathf.Clamp(size.x + 104, 170, room); b.Height = size.y + 62; b.Paper.sizeDelta = new Vector2(b.Width, b.Height);
            b.Text.rectTransform.sizeDelta = new Vector2(b.Width - 96, b.Height - 40);
            var paper = nan ? Color.white : Kit.C("cfe9df"); b.Paper.GetComponent<Image>().color = paper; b.Tail.GetComponent<Image>().color = paper;
            b.Tail.localScale = new Vector3(nan ? 1 : -1, 1, 1);
            b.Tail.anchoredPosition = new Vector2((b.Width / 2 + 3) * (nan ? -1 : 1), -b.Height / 2 + 42); b.Root.Show(true); b.In.Snap(.2f); b.In.To = 1;
            b.Y.Snap(Bottom + b.Height / 2 - 40); b.Y.To = Bottom + b.Height / 2;
            if (old >= 0) { bubbles[old].Y.To = Bottom + b.Height + 8 + bubbles[old].Height / 2; bubbles[old].Root.SetAsFirstSibling(); }
        }
        /// <summary>How far right your own lines reach.</summary>
        static float Edge => Finger ? Game.I.Ui.Size.x - 420 * Game.I.Ui.Grip : Mathf.Min(Game.I.Ui.Size.x - 420, 1290);
        static bool Finger => GameInput.Device == Device.Touch;
        /// <summary>In the hand the whole call sits between the two thumbs.</summary>
        static float Left => Finger ? 330 + 270 * Game.I.Ui.Grip : 330;

        public void Tick(float dt)
        {
            if (!sheet.gameObject.activeSelf) return; float u = up.Step(dt, 2.2f, .55f), t = Clock.RawNow;
            if (up.To == 0 && u < .01f && !ringing) { sheet.Show(false); return; }
            bool finger = Finger, buzz = false; float left = Left; bool title = Game.I.Ui.Title.IsOpen; group.alpha = title ? 0 : 1; group.blocksRaycasts = group.interactable = finger && !title;
            if (ringing)
            {
                float was = Mathf.Repeat(ringAge, RingEvery); ringAge += dt; float at = Mathf.Repeat(ringAge, RingEvery); buzz = at < RingFor; if (at < was) hop.Kick(11);
            }
            talk -= dt; bool nan = talk > 0 && current >= 0 && bubbles[current].Nan;
            float shake = Prefs.Calm ? 0 : buzz ? Mathf.Sin(ringAge * 74) * 4.5f : nan ? Mathf.Sin(t * 46) * 1.4f : 0, h = hop.Step(dt, 3, .3f);

            set.anchoredPosition = new Vector2(left - 138, Mathf.LerpUnclamped(-260, 152, u) + Mathf.Max(-8, h * 26)); set.Turn(shake + h * 3);
            set.localScale = new Vector3(1 - h * .04f, 1 + h * .05f, 1);
            aerial.Turn(-8 + shake * 2.4f + h * 14); key.Turn(IsOpen ? t * 60 : 0); hand.Turn(talk > 0 ? Mathf.Sin(t * 17) * 34 : 30);
            buzzA.color = buzzB.color = Color.white.Fade(buzz ? 1 : 0);
            float a = ask.Step(dt, 3, .6f); asks.Show(a > .02f);
            if (a > .02f) { asks.anchoredPosition = new Vector2(left + (finger ? 64 : 42), finger ? 140 : 120); asks.Scale(finger ? a * 1.28f : a); yes.Set(Glyph.Interact); no.Set(Glyph.Decline); yes.Root.Show(!finger); no.Root.Show(!finger); }
            set.Show(!Bare); skip.Root.Show(IsOpen && !Bare && !finger); if (IsOpen) skip.Set(Glyph.Decline);

            bool quiet = current >= 0 && line == "…"; float edge = Edge; Top = 0;
            for (int i = 0; i < 2; i++)
            {
                var b = bubbles[i]; if (!b.Root.gameObject.activeSelf) continue; float s = b.In.Step(dt, 4, .5f), y = b.Y.Step(dt, 3.4f, .8f); bool now = i == current;
                b.Root.anchoredPosition = new Vector2(b.Nan ? left + b.Width / 2 + 24 : edge - b.Width / 2, y); b.Root.Scale(Mathf.Max(0, s) * (now ? 1 : .94f));
                b.Group.alpha = Mathf.MoveTowards(b.Group.alpha, now || !IsOpen ? 1 : .86f, dt * 5);
                if (b.In.To == 0) { if (s < .02f) b.Root.Show(false); } else Top = Mathf.Max(Top, b.Y.To + b.Paper.sizeDelta.y / 2);
            }
            for (int i = 0; i < 3; i++)
            {
                dots[i].Show(quiet); if (!quiet) continue;
                dots[i].rectTransform.anchoredPosition = bubbles[current].Root.anchoredPosition + new Vector2(-30 + i * 30, Mathf.Max(0, Mathf.Sin(t * 5 - i * .8f)) * 9);
                dots[i].transform.SetAsLastSibling();
            }
        }
    }
}
