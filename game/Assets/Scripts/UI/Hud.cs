using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bumbershooter
{
    public enum Glyph { None, Move, Look, Fire, Interact, Shop, Cash, Float, Decline }

    /// <summary>What you see while playing: purse, count on its thread, raindrop reticle, one prompt, and what waits in the Stand. Nothing else.</summary>
    public sealed class Hud
    {
        readonly RectTransform root; readonly CanvasGroup group;

        public Hud(Transform safe)
        {
            root = Kit.Sheet(safe, "hud", 1); group = root.Group(); group.blocksRaycasts = false;
            BuildPurse(); BuildCount(); BuildReticle(); BuildPrompt(); BuildFan(); BuildSticker(); BuildPlaceCard(safe);
            Events.CashedIn += Cashed; Events.Banked += (_, n) => { recent += n; fanDirty = true; }; Events.TotalChanged += n => { countKick.Kick(2.4f); };
            Events.PlaceChanged += _ => { shown = Game.I.P.buttons; fanDirty = true; shownTotal = -1; };
            Events.Bought += _ => { shownTarget = Game.I.P.buttons; hold = 0; };
        }

        public void Tick(float dt)
        {
            var g = Game.I; bool on = g.State == GameState.Playing && !g.Ui.Title.IsOpen && !g.Ui.Pause.IsOpen; TickPlaceCard(dt);
            group.alpha = Mathf.MoveTowards(group.alpha, on ? 1 : 0, dt * 4); root.Show(group.alpha > 0); if (group.alpha <= 0) { prompted = false; return; }
            TickPurse(g, dt); TickCount(g, dt); TickReticle(g, dt); TickPrompt(dt); TickFan(g, dt); TickSticker(dt);
        }

        // ---------------------------------------------------------------- purse

        RectTransform purse, coin, gain; TextMeshProUGUI money, gainText; Bounce coinKick = new Bounce(1), purseIn = new Bounce(0); double shown, shownTarget, gained;
        float hold, tickIn, spin, gainAge = 9; bool counting;
        void BuildPurse()
        {
            purse = Kit.Sheet(root, "purse").At(0, 1, 0, 0, 10, 10); var b = Kit.Pic(purse, "purse", 0, 1, 76, -74, .84f); coin = b.rectTransform;
            money = Kit.Text(purse, "0", 68, Kit.Cream, 0, 1, 138, -72, 400, 90, Kit.Face.HeadInk, TextAlignmentOptions.Left); money.rectTransform.Pivot(0, .5f);
            gainText = Kit.Text(purse, "", 42, Kit.Butter, 0, 1, 144, -132, 400, 60, Kit.Face.HeadInk, TextAlignmentOptions.Left);
            gain = gainText.rectTransform.Pivot(0, .5f); gainText.alpha = 0;
        }
        void Cashed(double v) { hold = Clock.RawNow + 2.6f; gained += v; }
        /// <summary>Buttons arrive: the purse counts up and bounces.</summary>
        public void PurseKick()
        {
            hold = 0; coinKick.Kick(Mathf.Min(6, 8 - coinKick.V)); spin = 420;
            if (gained > 0) { Kit.Begin(); Kit.Put('+'); Kit.Short(gained); Kit.Into(gainText); gainAge = 0; gained = 0; }
        }
        /// <summary>Screen position of the purse in viewport space, target of the button fountain.</summary>
        public Vector2 PurseViewport => Game.I.Ui.Shop.IsOpen ? Game.I.Ui.Shop.PurseViewport : Game.I.Ui.ToViewport(coin);
        /// <summary>The number in the purse right now, still counting; the kit roll shows the same one.</summary>
        public double Shown => shown;
        void TickPurse(Game g, float dt)
        {
            if (hold > 0 && Clock.RawNow > hold) PurseKick();
            shownTarget = hold > 0 ? shown : g.P.buttons; double gap = shownTarget - shown; bool moving = System.Math.Abs(gap) > .5;
            if (moving)
            {
                double step = gap * (1 - Mathf.Exp((gap > 0 ? -4.5f : -11) * dt)); if (System.Math.Abs(step) < 1) step = System.Math.Sign(gap);
                shown += System.Math.Abs(step) > System.Math.Abs(gap) ? gap : step; Kit.Begin(); Kit.Long(shown); Kit.Into(money);
                if (gap > 0 && (tickIn -= dt) < 0) { tickIn = .055f; Sfx.Ui("button", .35f, 1 + Mathf.Clamp01((float)(shown / shownTarget)) * .6f); coinKick.Kick(1.2f); }
            }
            else if (counting || shown != shownTarget) { shown = shownTarget; Kit.Begin(); Kit.Long(shown); Kit.Into(money); }
            counting = moving;
            float s = Mathf.Min(1.3f, coinKick.Step(dt, 4.5f, .34f)); coin.Scale(s); spin = Mathf.Lerp(spin, 0, 1 - Mathf.Exp(-3 * dt)); coin.Turn(-spin);
            money.transform.Scale(1 + (s - 1) * .5f);
            if (gainAge < 2)
            {
                gainAge += dt; gain.anchoredPosition = new Vector2(144, -132 - 14 * Mathf.Exp(-9 * gainAge));
                gainText.alpha = Mathf.Clamp01(Mathf.Min(gainAge * 9, (1.9f - gainAge) * 3));
            }
            purseIn.To = g.Ui.Shop.IsOpen || g.Finale.Running ? 1 : 0; if (!purseIn.Still) purse.anchoredPosition = new Vector2(-520 * purseIn.Step(dt, 2.6f, .9f), 0);
        }

        // ---------------------------------------------------------------- the count

        const float ThreadWidth = 560;
        RectTransform count, needle, thread, goal; TextMeshProUGUI number, rate; Image sewn;
        Bounce countKick = new Bounce(1), aside = new Bounce(0), sewnTo = new Bounce(0); long shownTotal = -1; double recent, perSecond;
        float rateIn, rateSeen, fitted, beside;
        int rateShown = -1;
        void BuildCount()
        {
            count = Kit.Sheet(root, "count").At(.5f, 1, 0, 0, 10, 10); number = Kit.Text(count, "0", 104, Kit.Cream, .5f, 1, 0, -66, 700, 120, Kit.Face.HeadInk);
            thread = Kit.Box(count, "thread", .5f, 1, 0, -140, ThreadWidth, 20); var off = Kit.Patch(thread, "stitch_off", 0, .5f, 0, 0, ThreadWidth, 18, true);
            off.fillCenter = true; off.rectTransform.Pivot(0, .5f);
            sewn = Kit.Patch(thread, "stitch_on", 0, .5f, 0, 0, 10, 18, true); sewn.fillCenter = true; sewn.rectTransform.Pivot(0, .5f); sewn.color = Kit.Butter;
            goal = Kit.Pic(thread, "red", 1, .5f, 38, 6, .78f).rectTransform; needle = Kit.Pic(thread, "needle", 0, .5f, 0, 0, .74f).rectTransform.Pivot(.11f, .5f);
            rate = Kit.Text(count, "", 38, Kit.Butter, .5f, 1, 0, -184, 300, 50, Kit.Face.HeadInk); rate.alpha = 0;
        }
        /// <summary>Brollies coming home a second, lately.</summary>
        public double Rate => perSecond;
        /// <summary>0 at nothing, 1 at a million, each power of ten the same length of thread.</summary>
        public static float Progress(long total) => Mathf.Clamp01(Mathf.Log10(1 + total) / 6);
        void TickCount(Game g, float dt)
        {
            if (shownTotal != g.P.total)
            {   // big jumps roll up instead of flipping
                long gap = g.P.total - shownTotal;
                shownTotal = shownTotal < 0 || gap < 0 || gap < 4 ? g.P.total : shownTotal + System.Math.Max(1, (long)(gap * (1 - Mathf.Exp(-12 * dt)))); Kit.Begin();
                Kit.Long(shownTotal); Kit.Into(number); sewnTo.To = Progress(shownTotal);
            }
            countKick.X = Mathf.Min(countKick.X, 1.16f); number.transform.Scale(countKick.Step(dt, 5, .5f));
            if (!sewnTo.Still || needle.anchoredPosition.x == 0)
            {
                float x = Mathf.Max(0, sewnTo.Step(dt, 1.6f, .7f)) * (ThreadWidth - 66); sewn.rectTransform.sizeDelta = new Vector2(x, 18);
                needle.anchoredPosition = new Vector2(x + 2, 1); needle.Turn(Mathf.Clamp(sewnTo.V * 40, -12, 12));
            }
            if (!Prefs.Calm) goal.Turn(8 * Kit.Alternate(3.2f));
            aside.To = g.Ui.Shop.IsOpen ? 1 : 0;
            if (!aside.Still || fitted != g.Ui.Size.x || beside != g.Ui.Shop.Width)
            {
                fitted = g.Ui.Size.x; beside = g.Ui.Shop.Width; float full = Mathf.Clamp((fitted - 700) / 1000, .6f, 1);            // a squarish screen leaves less sky between purse and pause
                float k = aside.Step(dt, 2.4f, .85f), room = fitted - beside; count.anchoredPosition = new Vector2(k * (beside * .5f + 10), 0);
                count.Scale(Mathf.Lerp(full, Mathf.Min(full, room / 800), k)); bool hide = room < 290; count.Group().alpha = hide ? 1 - k : 1;
            }
            if ((rateIn -= dt) < 0)
            {
                rateIn = .5f; perSecond = perSecond * .6 + recent / .5 * .4; recent = 0; int r = (int)System.Math.Round(perSecond); if (r > 1) rateSeen = 1.6f;
                if (r != rateShown && r > 1) { rateShown = r; Kit.Begin(); Kit.Put('+'); Kit.Short(r); Kit.Put("/s"); Kit.Into(rate); }
            }
            rateSeen -= dt; rate.alpha = Mathf.MoveTowards(rate.alpha, rateSeen > 0 ? 1 : 0, dt * 3);
        }

        // ---------------------------------------------------------------- reticle

        RectTransform reticle; Image dropFill, flare; readonly Image[] boot = new Image[2]; Bounce punch = new Bounce(1), open = new Bounce(0); int barrels = 2, look;
        bool near; readonly int[] one = new int[1]; Ribs ribs;
        void BuildReticle()
        {
            reticle = Kit.Sheet(root, "reticle").At(.5f, .5f, 0, 0, 10, 10); flare = Kit.Pic(reticle, "flare", .5f, .5f, 0, 0, .72f); flare.color = Kit.Butter.Fade(0);
            dropFill = Kit.Pic(reticle, "dropfill", .5f, .5f, 0, 12, .62f); dropFill.type = Image.Type.Filled; dropFill.fillMethod = Image.FillMethod.Vertical;
            dropFill.fillOrigin = 0; dropFill.color = Kit.C("bfe6f2").Fade(.5f);
            Kit.Pic(reticle, "drop", .5f, .5f, 0, 12, .62f); Kit.Pic(reticle, "dropspot", .5f, .5f, 0, 0, .8f);
            for (int i = 0; i < 2; i++) boot[i] = Kit.Pic(reticle, "boot_tiny", .5f, .5f, -17 + i * 35, -50, .8f);
            ribs = Ribs.On(reticle);
        }
        void TickReticle(Game g, float dt)
        {
            bool on = !g.Ui.Modal && !g.Launcher.Hidden && g.Player.Holding < 0 && !g.Finale.Lowered; reticle.Show(on); if (!on) return;
            int n = g.Launcher.InBarrels; if (n < barrels) { punch.Snap(1.28f); punch.To = 1; } else if (n > barrels) punch.Kick(3);
            if (n != barrels) { barrels = n; for (int i = 0; i < 2; i++) boot[i].Swap(i < n ? "boot_tiny" : "boot_gone", .8f); }
            ribs.Tick(g.Wind, dt); if ((++look & 3) == 0) near = g.Sky.Aim(g.Player.Eye, g.Player.Aim, Mathf.Max(2, (float)Economy.Burst(g.P.me.burst)), 1, one) > 0;
            open.To = near && n > 0 ? 1 : 0; float o = open.Step(dt, 5, .5f); flare.color = Kit.Butter.Fade(Mathf.Clamp01(o)); flare.transform.Scale(.72f + .28f * o);
            flare.rectTransform.Turn(o * 22);
            dropFill.fillAmount = Mathf.Lerp(.14f, .72f, g.Launcher.Loaded);
            dropFill.color = (g.Launcher.Loaded >= 1 ? Kit.C("bfe6f2") : Kit.Butter).Fade(g.Launcher.Loaded >= 1 ? .42f : .8f); reticle.Scale(punch.Step(dt, 5, .45f));
        }

        // ---------------------------------------------------------------- prompt

        RectTransform promptBox, strip; Cap cap; TextMeshProUGUI promptText; Bounce promptIn = new Bounce(0), promptUp = new Bounce(0); string promptWords = ""; Glyph promptGlyph; bool prompted;
        float promptGone;
        void BuildPrompt()
        {
            promptBox = Kit.Sheet(root, "prompt").At(.5f, 0, 0, 150, 10, 10); strip = Kit.Patch(promptBox, "strip", .5f, .5f, 30, 0, 300, 92).rectTransform;
            promptText = Kit.Text(strip, "", 42, Kit.Ink, 0, .5f, 64, 2, 600, 60, Kit.Face.Head, TextAlignmentOptions.Left); promptText.rectTransform.Pivot(0, .5f);
            cap = new Cap(promptBox, .5f, .5f, 0, 0, 1.05f); promptBox.Show(false);
        }
        /// <summary>One small prompt near the bottom: a key/button/touch glyph plus at most three words. Call every frame it should show.</summary>
        public void Prompt(Glyph glyph, string words)
        {
            prompted = true; if (words == promptWords && glyph == promptGlyph && promptIn.To > 0) return; if (promptIn.To > 0) promptIn.Kick(3);
            promptWords = words; promptGlyph = glyph; promptText.text = words;
        }
        public bool Prompted => prompted;
        /// <summary>What the free hand could do right now ("Take"), or null. On a touch screen the hand button says it.</summary>
        public string Offer => promptGone < .1f && promptGlyph == Glyph.Interact && !Busy ? promptWords : null;
        /// <summary>The wireless is asking for the same key: one question at a time.</summary>
        static bool Busy => Game.I.Ui.Radio.Ringing;
        void TickPrompt(float dt)
        {
            promptGone = prompted ? 0 : promptGone + dt;
            bool want = promptGone < .1f && !Game.I.Ui.Modal && !(promptGlyph == Glyph.Interact && (Busy || GameInput.Device == Device.Touch));
            if (want && promptIn.To == 0) Sfx.Ui("ui_move", .35f, 1.2f); promptIn.To = want ? 1 : 0; prompted = false; float s = promptIn.Step(dt, 5, .5f);
            promptUp.To = Mathf.Max(0, Game.I.Ui.Radio.Top - 90); promptBox.Show(s > .02f);
            if (s <= .02f) { promptUp.Snap(promptUp.To); return; } promptBox.anchoredPosition = new Vector2(0, 150 + promptUp.Step(dt, 2.6f, .75f));
            cap.Set(promptGlyph); float w = promptText.preferredWidth, lap = cap.Wide ? 0 : 34, all = cap.Width * 1.05f + w + 100 - lap;
            strip.sizeDelta = new Vector2(w + 120, 92); strip.anchoredPosition = new Vector2(all / 2 - (w + 120) / 2, -2);
            cap.Root.anchoredPosition = new Vector2(-all / 2 + cap.Width * .52f, 2 + (Prefs.Calm ? 0 : 3 * Kit.Alternate(1.2f))); promptBox.Scale(s);
        }

        // ---------------------------------------------------------------- what waits in the Stand

        const int Fan = 7; RectTransform fan, plate; readonly RawImage[] folded = new RawImage[Fan]; readonly Bounce[] foldedIn = new Bounce[Fan];
        readonly int[] foldedKind = new int[Fan]; TextMeshProUGUI worth; Cap bell; CanvasGroup bellIn; Bounce fanIn = new Bounce(0), plateKick = new Bounce(1);
        bool fanDirty = true, buys, hand; float wantIn, fanWait; double worthShown = -1;
        void BuildFan()
        {
            fan = Kit.Sheet(root, "stand").At(1, 0, -170, 60, 10, 10);
            for (int i = 0; i < Fan; i++)
            {
                var r = Kit.Box(fan, "brolly", .5f, 0, 0, 10, 230, 230).Pivot(.5f, .04f); folded[i] = r.gameObject.AddComponent<RawImage>();
                folded[i].raycastTarget = false; foldedKind[i] = -1; r.Show(false);
            }
            plate = Kit.Patch(fan, "label", .5f, 0, 0, 12, 240, 84).rectTransform; Kit.Pic(plate, "btn", 0, .5f, 44, 1, 1.15f);
            worth = Kit.Text(plate, "0", 46, Kit.Ink, .5f, .5f, 22, 1, 160, 70).Fit(28); bell = new Cap(fan, .5f, 0, -142, 14, .8f); bellIn = bell.Root.Group();
            bellIn.alpha = 0;
        }
        void TickFan(Game g, float dt)
        {
            double v = g.P.StandValue; bool any = v > 0 && !g.Finale.Running; fanIn.To = any && !g.Ui.Shop.IsOpen && !(hand && g.Ui.Ceremony.IsOpen) ? 1 : 0; float s = fanIn.Step(dt, 3.4f, .55f); fan.Show(s > .01f);
            if (s <= .01f) return; fan.Scale(hand ? s * .86f * g.Ui.Grip : s);
            if (hand != (GameInput.Device == Device.Touch)) { hand = !hand; fanDirty = true; if (!hand) fan.At(1, 0, -170, 60); } if (hand) fan.At(1, 1, -226 * g.Ui.Grip, -232 * g.Ui.Grip);        // phones: under the bell
            fanWait -= dt; if (fanDirty && fanWait < 0) { fanDirty = false; fanWait = .2f; Arrange(g.P); }
            if (v != worthShown && any) { if (v > worthShown) plateKick.Kick(1.6f); worthShown = v; Kit.Begin(); Kit.Short(v); Kit.Into(worth); }
            if ((wantIn -= dt) < 0) { wantIn = .3f; double need = Shop.NextPrice(g.P); buys = any && need > 0 && g.P.buttons + v >= need; }
            plate.Scale(plateKick.Step(dt, 4.5f, .4f) * (buys && !Prefs.Calm ? 1 + .045f * Mathf.Max(0, Kit.Alternate(.9f)) : 1)); bell.Set(Glyph.Cash);
            bellIn.alpha = Mathf.MoveTowards(bellIn.alpha, buys && GameInput.Device != Device.Touch && !g.P.autoBell && !(promptIn.To > 0 && promptGlyph == Glyph.Cash) ? 1 : 0, dt * 4);
            for (int i = 0; i < Fan; i++) if (foldedKind[i] >= 0 && !foldedIn[i].Still) folded[i].transform.Scale(foldedIn[i].Step(dt, 4, .45f));
        }
        /// <summary>Up to seven umbrellas, shared out fairly between the kinds that are waiting.</summary>
        void Arrange(Profile p)
        {
            long all = p.InStand; int show = hand ? 0 : (int)System.Math.Min(Fan, all), at = 0;
            for (int k = 0; k < 12 && at < show; k++)
            {
                if (p.inStand[k] == 0) continue; int n = Mathf.Max(1, Mathf.RoundToInt(show * (float)p.inStand[k] / all));
                for (; n > 0 && at < show; n--) Put(at++, k, show);
            }
            for (; at < Fan; at++) { foldedKind[at] = -1; folded[at].Show(false); }
        }
        void Put(int i, int kind, int of)
        {
            var r = folded[i]; float wide = Mathf.Min(38, 4 + of * 6), a = of < 2 ? 4 : Mathf.Lerp(wide, -wide, i / (of - 1f)); r.rectTransform.Turn(a); r.Show(true);
            if (foldedKind[i] == kind) return;
            foldedKind[i] = kind; var t = Portraits.Brolly(kind, true); r.texture = t; r.enabled = t; foldedIn[i] = new Bounce(.4f) { To = 1 };
        }

        // ---------------------------------------------------------------- stickers

        const float Stay = 2.5f, Read = 1.2f;
        RectTransform sticker, stickerLabel; Image stickerPic; readonly Image[] under = new Image[3]; TextMeshProUGUI stickerName, stickerMore; readonly List<int> stickers = new List<int>();
        float stickerAge = -1, stickerRest; int dealt; Vector2 stickerAt, away; bool slapped; Bounce stickerKick = new Bounce(1), labelIn = new Bounce(0);
        void BuildSticker()
        {
            sticker = Kit.Sheet(root, "sticker", 45).At(1, 1, -170, -200, 10, 10); for (int i = 0; i < 3; i++) under[i] = Kit.Pic(sticker, "sticker_0", .5f, .5f, 0, 0, 1.2f);
            stickerLabel = Kit.Patch(sticker, "label", .5f, .5f, 0, -128, 300, 80).rectTransform.Turn(2); stickerName = Kit.Text(stickerLabel, "", 36, Kit.Ink, .5f, .5f, 0, 1, 260, 60).Fit(22);
            stickerMore = Kit.Text(stickerLabel, "", 32, Kit.Cream, .5f, 0, 0, -18, 300, 44, Kit.Face.BodyInk); stickerPic = Kit.Pic(sticker, "sticker_0", .5f, .5f, 0, 0, 1.35f); sticker.Show(false);
        }
        /// <summary>Slaps a sticker on the corner of the screen, then files it in the ledger. Several at once come as one fan.</summary>
        public void Sticker(int index) => stickers.Add(index);
        void TickSticker(float dt)
        {
            var ui = Game.I.Ui; bool touch = GameInput.Device == Device.Touch, room = !ui.Title.IsOpen && !ui.Ceremony.IsOpen && !card.gameObject.activeSelf && !ui.Namer.IsOpen && !(touch && ui.Shop.IsOpen);
            if (stickerAge < 0)
            {
                if (!room) stickerRest = Mathf.Max(stickerRest, 1); if ((stickerRest -= dt) > 0 || stickers.Count == 0) return; dealt = stickers.Count; int top = stickers[dealt - 1]; stickerPic.Swap("sticker_" + top, 1.35f);
                for (int i = 0; i < 3; i++) { under[i].Show(i < dealt - 1); if (i < dealt - 1) under[i].Swap("sticker_" + stickers[dealt - 2 - i], 1.2f); under[i].transform.localScale = Vector3.zero; }
                stickerName.text = Stickers.All[top].Name; Kit.Begin(); if (dealt > 1) { Kit.Put("and "); Kit.Long(dealt - 1); Kit.Put(" more"); } Kit.Into(stickerMore); stickerAge = 0; slapped = false; sticker.Show(true);
                if (touch) { sticker.At(0, 1, 0, 0); stickerAt = new Vector2(186, -300); } else { sticker.At(1, 1, 0, 0); stickerAt = new Vector2(-170, ui.Shop.IsOpen ? -390 : -200); }       // phones have their buttons on the right
            }
            stickerAge += dt; if (!room && stickerAge < Stay) { if (stickerAge < Read) dealt = 0; stickerAge = Stay; } float t = stickerAge;
            if (t < .22f)
            {
                float k = t / .22f; stickerPic.transform.Scale(Mathf.Lerp(3.2f, .92f, k * k)); stickerPic.rectTransform.Turn(Mathf.Lerp(-50, -8, k)); stickerPic.color = Color.white.Fade(k * 2); sticker.anchoredPosition = stickerAt; stickerLabel.localScale = Vector3.zero; return;
            }
            if (!slapped) { slapped = true; Sfx.Ui("sticker"); stickerKick.Snap(.86f); stickerKick.To = 1; labelIn.Snap(0); labelIn.To = 1; stickerPic.color = Color.white; }
            float s = stickerKick.Step(dt, 4.5f, .35f), l = t > .3f ? labelIn.Step(dt, 4.5f, .5f) : 0, leave = Mathf.Clamp01((t - Stay) / .5f); leave *= leave; stickerPic.transform.Scale(s * (1 - leave * .8f)); stickerPic.rectTransform.Turn(-8 + leave * 300); stickerLabel.Scale(l * (1 - leave));
            for (int i = 0; i < 3; i++) { float a = (90 + (i - 1) * 52) * Mathf.Deg2Rad; under[i].transform.Scale(Mathf.Clamp01(l) * (1 - leave)); under[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * (62 * l); under[i].rectTransform.Turn((i - 1) * -19); }
            if (leave <= 0) return; if (ui.Shop.IsOpen && !touch) { var v = ui.ToViewport(ui.Shop.TabAt(Shop.Ledger)); away = new Vector2((v.x - 1) * ui.Size.x, (v.y - 1) * ui.Size.y) - stickerAt; } else away = new Vector2(touch ? -460 : 120 - ui.Size.x, touch ? 0 : -500);
            sticker.anchoredPosition = stickerAt + away * leave + new Vector2(0, Mathf.Sin(leave * 3.1f) * 120);          // into the ledger, or off to where the roll lives
            if (leave >= 1) { stickers.RemoveRange(0, Mathf.Min(dealt, stickers.Count)); stickerAge = -1; stickerRest = 4; sticker.Show(false); }
        }

        // ---------------------------------------------------------------- the place's name across the sky

        RectTransform card; Image swash; TextMeshProUGUI greet; readonly List<TextMeshProUGUI> letters = new List<TextMeshProUGUI>(); int lettersUsed;
        float cardAge = -1; bool painted;
        void BuildPlaceCard(Transform safe)
        {   // on its own, because it is there while you are still hanging from the umbrella and the rest of this is not
            card = Kit.Sheet(safe, "place card", 2).At(.5f, 1, 0, -380, 10, 10); swash = Kit.Pic(card, "swash", .5f, .5f, 0, -8, 1.25f); swash.type = Image.Type.Filled;
            swash.fillMethod = Image.FillMethod.Horizontal; greet = Kit.Text(card, "Greetings from", 50, Kit.Butter, .5f, .5f, -250, 124, 500, 70, Kit.Face.BodyInk);
            greet.rectTransform.Turn(4); card.Show(false);
        }
        /// <summary>Arriving: the place's name painted across the sky for three seconds, like the front of a postcard.</summary>
        public void PlaceCard(string name)
        {
            name = name.ToUpperInvariant(); while (letters.Count < name.Length) letters.Add(Kit.Text(card, "", 190, Kit.Cream, .5f, .5f, 0, 0, 10, 10, Kit.Face.HeadInk));
            lettersUsed = name.Length;
            for (int i = 0; i < letters.Count; i++) { letters[i].Show(i < lettersUsed); if (i < lettersUsed) letters[i].text = name[i].ToString(); }
            painted = false; cardAge = Game.I.State == GameState.Travelling ? -1.5f : 0; card.Show(true); swash.fillAmount = greet.alpha = 0;      // first let the cloud clear
            for (int i = 0; i < lettersUsed; i++) letters[i].alpha = 0;
        }
        /// <summary>Letters can only be measured on screen.</summary>
        void Paint()
        {
            painted = true; float x = 0;
            for (int i = 0; i < lettersUsed; i++) { float w = letters[i].text == " " ? 62 : letters[i].preferredWidth + 7; home[i] = new Vector2(x + w / 2, 0); x += w; }
            for (int i = 0; i < lettersUsed; i++) home[i].x -= x / 2;
            greet.rectTransform.anchoredPosition = new Vector2(-x / 2 + 190, 138); swash.color = Kit.Theme.Accent.Fade(.92f);
            swash.rectTransform.sizeDelta = new Vector2(x + 240, 330);
        }
        readonly Vector2[] home = new Vector2[24];
        void TickPlaceCard(float dt)
        {
            if (!card.gameObject.activeInHierarchy || Game.I.Ui.Pause.IsOpen) return; if (!painted) Paint(); cardAge += dt; if (cardAge < 0) return;
            float t = cardAge, leave = Mathf.Clamp01((t - 3.1f) / .9f); if (t > 4.2f) { card.Show(false); return; }
            swash.fillAmount = leave > 0 ? 1 - leave : Mathf.SmoothStep(0, 1, t / .45f); swash.fillOrigin = leave > 0 ? 1 : 0;
            greet.alpha = Mathf.Clamp01((t - .35f) * 4) * (1 - leave * 2);
            for (int i = 0; i < lettersUsed; i++)
            {
                float at = t - .18f - i * .045f, k = Mathf.Clamp01(at / .3f), pop = 1 + 1.9f * Mathf.Pow(k - 1, 3) + .9f * Mathf.Pow(k - 1, 2), out_ = Mathf.Clamp01(leave * 1.9f - i * .05f);
                out_ *= out_; var r = letters[i].rectTransform;
                r.anchoredPosition = home[i] + new Vector2(out_ * 900, Mathf.Sin(t * 2.6f + i * .7f) * (Prefs.Calm ? 0 : 5) + out_ * (120 + i * 23 % 90));
                r.Scale(Mathf.Max(0, pop) * (1 - out_ * .5f)); r.Turn((i % 2 == 0 ? -3 : 3) + (1 - k) * 40 - out_ * 160); letters[i].alpha = k * (1 - out_);
            }
        }
    }
}
