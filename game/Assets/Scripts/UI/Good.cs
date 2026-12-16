using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>A price tag on a string. Lit and bobbing when you can pay; otherwise the paint on it shows how far you are.</summary>
    public sealed class Tag
    {
        const float W = 190, H = 72, Coin = 36;
        static readonly Color poor = Kit.C("efe1c2"), poorInk = Kit.C("7c7390");

        public readonly RectTransform Root;
        readonly Image paper, wash; readonly RectTransform coin; readonly TextMeshProUGUI text; readonly float scale, seed;
        double price = double.NaN; bool lit;

        public Tag(Transform parent, float ax, float ay, float x, float y, float scale = 1)
        {
            this.scale = scale; seed = x * .37f + y * .13f;
            Root = Kit.Box(parent, "tag", ax, ay, x - .33f * W * scale, y, W, H).Pivot(.17f, .5f); Root.Scale(scale);       // swings from its hole
            paper = Kit.Pic(Root, "tag", .5f, .5f, 0, 0);
            wash = Kit.Pic(Root, "tagfill", .5f, .5f, 0, 0); wash.type = Image.Type.Filled; wash.fillMethod = Image.FillMethod.Horizontal;
            coin = Kit.Pic(Root, "btn", 0, .5f, 61, 1, .86f).rectTransform;
            text = Kit.Text(Root, "", 41, Kit.Ink, 0, .5f, 81, 1, 100, 56, Kit.Face.Head, TextAlignmentOptions.Left).Fit(22); text.rectTransform.Pivot(0, .5f);
        }

        public void Set(double price, double have, bool can)
        {
            if (can != lit || double.IsNaN(this.price)) paper.sprite = Kit.Get(can ? "tag_lit" : "tag");
            if (price != this.price)
            {
                this.price = price; Kit.Begin(); Kit.Short(price); Kit.Into(text);
                float w = Mathf.Min(100, text.preferredWidth), left = 44 + (W - 54 - Coin - w) / 2;
                coin.anchoredPosition = new Vector2(left + Coin / 2 - 3, 1); text.rectTransform.anchoredPosition = new Vector2(left + Coin, 1);
            }
            lit = can; paper.color = can ? Color.white : poor; text.color = can ? Kit.Ink : poorInk;
            wash.color = Kit.Sea.Fade(.75f); wash.fillAmount = can || price <= 0 ? 0 : .2f + .78f * Mathf.Clamp01((float)(have / price));
        }
        /// <summary>For the big decision: the wash fills while you hold.</summary>
        public void Hold(float t)
        {
            if (t > 0) { wash.color = Kit.Coral.Fade(.85f); wash.fillAmount = t; } else if (lit) wash.fillAmount = 0;
        }
        public void Tick(float dt)
        {
            bool bob = lit && !Prefs.Calm; float t = Clock.RawNow * 3.4f + seed;
            Root.Turn(-2 + (bob ? Mathf.Sin(t) * 3.2f : 0)); Root.Scale(scale * (bob ? 1.02f + .025f * Mathf.Sin(t * 2) : 1));
        }
    }

    /// <summary>Price tags torn off and stamped PAID: they leap off the pocket and tumble out of the roll, so that the new price can be read at once.</summary>
    public sealed class Scraps
    {
        struct Scrap { public RectTransform Root; public Image Paper, Stamp; public Vector2 At, V; public float Age, Scale, Spin; }
        readonly Scrap[] all = new Scrap[24]; readonly RectTransform sheet; int next;

        public Scraps(Transform parent)
        {
            sheet = Kit.Sheet(parent, "scraps");
            for (int i = 0; i < all.Length; i++)
            {
                var p = Kit.Pic(sheet, "tag_lit", .5f, .5f, 0, 0);
                all[i] = new Scrap { Root = p.rectTransform, Paper = p, Stamp = Kit.Pic(p.transform, "stamp_paid", .5f, .5f, 14, 0, .86f), Age = 9 };
                p.Show(false);
            }
        }
        public void Throw(RectTransform tag)
        {
            ref var s = ref all[next++ % all.Length]; s.Age = 0; s.Scale = tag.lossyScale.x / sheet.lossyScale.x;
            s.At = sheet.InverseTransformPoint(tag.TransformPoint(tag.rect.center)); s.V = new Vector2(Random.Range(220f, 620f), Random.Range(900f, 1200f));
            s.Spin = Random.Range(-420f, 120f);
            s.Root.Turn(-2); s.Root.Show(true); s.Root.SetAsLastSibling(); Place(ref s);
        }
        static void Place(ref Scrap s)
        {
            float hit = Mathf.Clamp01(s.Age / .07f), a = Mathf.Clamp01((.8f - s.Age) * 5); s.Root.anchoredPosition = s.At; s.Root.Scale(s.Scale);
            s.Stamp.transform.Scale(Mathf.Lerp(1.9f, 1, hit));
            s.Paper.color = Color.white.Fade(a); s.Stamp.color = Color.white.Fade(a * hit);
        }
        public void Tick(float dt)
        {
            for (int i = 0; i < all.Length; i++)
            {
                ref var s = ref all[i]; if (s.Age > .8f) continue; s.Age += dt; if (s.Age > .8f) { s.Root.Show(false); continue; }
                if (s.Age > .075f) { s.V.y -= 3000 * dt; s.At += s.V * dt; s.Root.Rotate(0, 0, s.Spin * dt); }
                Place(ref s);
            }
        }
    }

    /// <summary>
    /// One thing for sale in its pocket: picture, name, what it does now and next, a stitch for every level, and a price tag.
    /// The whole pocket is the button; hold it to keep buying.
    /// </summary>
    public sealed class Good
    {
        public enum Kind { Brolly, Unknown, Slot, Wide, Strip, Newcomer }

        public readonly Purchase What; public readonly Tap Tap;
        readonly RectTransform cell, face; readonly Kind kind;
        Image front, full, arrow; RectTransform picture; Tag tag; TextMeshProUGUI now, next; Image[] pips;
        Vector2 picHome; float valueX, valueY, valueRoom, valueFit = 1; int level = -1, newPip = -1; float paidAge = 9, thrown = 9, due, wait, pipSize; Scraps dueTo;
        bool waiting; Bounce pop = new Bounce(0);

        static Profile P => Game.I.P;

        public Good(Purchase what, RectTransform cell, Kind kind, string icon, string name)
        {
            What = what; this.cell = cell; this.kind = kind; float w = cell.sizeDelta.x, h = cell.sizeDelta.y;
            Tap = Tap.On(cell, Buy); Tap.Repeat = () => { if (!P.CanBuy(What)) return false; Buy(); return true; };
            bool flat = kind == Kind.Slot && h < 222;       // a roomy pocket is the small one drawn larger
            float fit = kind is Kind.Wide or Kind.Strip ? 1 : flat ? Mathf.Clamp(Mathf.Min(h / 158, w / 196), 1, 1.25f) : kind == Kind.Slot ? Mathf.Clamp(Mathf.Min(h / 226, w / 236), 1, 1.3f) : h < 250 || kind == Kind.Newcomer ? 1 : Mathf.Clamp(h / 400, 1, 1.4f);
            face = Kit.Box(cell, "face", .5f, .5f, 0, 0, w / fit, h / fit); face.Scale(fit); w /= fit; h /= fit;
            if (flat) Flat(w, h, icon);
            else if (kind == Kind.Slot) Slot(w, h, icon, name);
            else if (kind is Kind.Wide or Kind.Strip) Strip(w, h, icon, name);
            else if (h < 250 || kind == Kind.Newcomer) Side(w, h, icon, name);
            else Tall(w, h, icon, name);
        }

        // ---------------------------------------------------------------- the cuts of pocket

        /// <summary>A tall pocket with the thing looking out of the top: the few things of the first places.</summary>
        void Tall(float w, float h, string icon, string name)
        {
            float front = Mathf.Max(206, h * .47f), s = Mathf.Min(w * .93f, (h - front) * 1.4f);
            Kit.Patch(face, "recess", .5f, 0, 0, h / 2 + 14, w - 8, h - 26); Picture(0, front + s * .36f, s, icon); Pocket(0, front / 2, w, front);
            Label(0, front - 20, Mathf.Min(w - 22, 300), 66, name, 38); Full(0, 50, .95f);
            if (kind == Kind.Brolly) { Values(0, front - 76, 42, w - 48); Pips(0, front * .44f, Mathf.Min(w - 60, 250), Economy.VaneMax); }
            tag = new Tag(face, .5f, 0, 0, kind == Kind.Brolly ? 44 : front / 2 - 22, kind == Kind.Brolly ? 1.08f : 1.2f);
        }
        /// <summary>Picture to the left, words to the right: when there are many. The name runs across the top if there is room for that.</summary>
        void Side(float w, float h, string icon, string name)
        {
            bool low = h < 170, wide = kind != Kind.Newcomer && !low;
            float s = wide ? Mathf.Min(h * .82f, w * .48f) : Mathf.Min(h * .98f, w * .46f), left = -w / 2 + s / 2 + 4, x = s / 2 - 6, tw = w - s - 8;
            Kit.Patch(face, "recess", .5f, 0, 0, h / 2, w - 6, h - 4); Picture(left, h * (wide ? .44f : .56f), s, icon);
            Pocket(left, h * .15f, kind == Kind.Newcomer ? s + 6 : s - 8, h * (wide ? .28f : .34f), 2.1f);
            if (kind == Kind.Newcomer) Label(x, h * .7f, Mathf.Min(tw, 340), low ? 58 : 72, name, low ? 32 : 40);
            else if (wide) Label(0, h - 24, Mathf.Min(w - 30, 330), 60, name, 36); else Label(x, h - 20, tw + 8, 48, name, 30);
            if (kind != Kind.Brolly) { Full(x, h * .3f, .9f); tag = new Tag(face, .5f, 0, x, h * .31f, Mathf.Min(low ? 1 : 1.25f, tw / 182)); return; }
            Values(x, h * .52f, low ? 33 : 38, tw); Pips(left, h * (wide ? .14f : .13f), s - 40, Economy.VaneMax); Full(x, h * .22f, low ? .6f : .74f);
            tag = new Tag(face, .5f, 0, x, low ? 25 : h * .2f, low ? .78f : .92f);
        }
        /// <summary>One upgrade of somebody: picture and name on top, the numbers across the whole width, the tag.</summary>
        void Slot(float w, float h, string icon, string name)
        {
            float s = Mathf.Min(.88f, w / 270), left = -w / 2 + 12 + 56 * s, room = w - 112 * s - 40, top = h - 24 - 56 * s;
            Pocket(0, h / 2, w, h - 2, 1.3f); Icon(icon, left, top, s);
            Kit.Text(face, name, 38, Kit.Cream, .5f, 0, w / 2 - 26 - room / 2, top + 2, room, 48).Fit(20); Values(0, 124, 44, w - 56);
            Pips(0, 88, w - 56, Max(What)); Full(0, 44, .8f); tag = new Tag(face, .5f, 0, 0, 43, Mathf.Min(.98f, (w - 36) / 190));
        }
        /// <summary>The same in a low pocket, when there is a crowd: the picture has to say the name.</summary>
        void Flat(float w, float h, string icon)
        {
            bool column = w < 200 && h > 176; Pocket(0, h / 2, w, h - 2, 1.7f); Icon(icon, column ? 0 : -w / 2 + 48, h - 46, column ? .56f : .64f);
            if (column) Values(0, 104, 36, w - 48); else Values(39, h - 46, 33, w - 112); Pips(0, column ? 76 : h * .5f - 2, w - 50, Max(What)); Full(0, 36, .66f);
            tag = new Tag(face, .5f, 0, 0, 35, .84f);
        }
        /// <summary>A long low pocket: the bell that rings itself, the storm.</summary>
        void Strip(float w, float h, string icon, string name)
        {
            Pocket(0, h / 2, w, h, 1.7f); Icon(icon, -w / 2 + 60, h / 2 + 2, .96f);
            if (kind == Kind.Strip) { Kit.Text(face, name, 31, Kit.Cream, .5f, .5f, 42, 20, w - 124, 38).Fit(20); tag = new Tag(face, .5f, .5f, 44, -23, .84f); return; }
            Kit.Text(face, name, 42, Kit.Cream, 0, .5f, 122, 2, 270, 60, Kit.Face.Head, TextAlignmentOptions.Left).rectTransform.Pivot(0, .5f);
            Values(6, h / 2 + 2, 40, 190); Pips(206, h / 2 + 2, 170, Economy.StirMax); Full(w / 2 - 116, h / 2, .85f); tag = new Tag(face, 1, .5f, -118, 2, 1.06f);
        }

        // ---------------------------------------------------------------- their parts

        void Pocket(float x, float y, float w, float h, float fine = 1)
        {
            front = Kit.Patch(face, "pocket", .5f, 0, x, y, w, h); front.pixelsPerUnitMultiplier = fine;
            var st = Kit.Patch(face, "pocketstitch", .5f, 0, x, y, w, h, true); st.pixelsPerUnitMultiplier = fine; st.color = Color.white.Fade(.75f);
        }
        void Picture(float x, float y, float s, string icon)
        {
            bool open = kind is Kind.Brolly or Kind.Unknown; if (open) s *= Portraits.Wide / 1.06f; picture = Kit.Box(face, "picture", .5f, 0, x, y, s, s);
            var t = open ? Portraits.Brolly(What.Index) : What.Type == BuyType.NewFrog ? Portraits.Frog(P.frogs.Count) : What.Type == BuyType.NewMate ? Portraits.Mate(P.mates.Count) : null;
            if (t) Portraits.Show(picture, t, kind == Kind.Newcomer ? .5f - (y - 30) / s : 0, kind == Kind.Brolly ? Color.white : shade);
            else Kit.Pic(picture, icon ?? "sticker_" + What.Index, .5f, .5f, 0, 0, s / 172).color = kind == Kind.Brolly ? Color.white : shade;
            picHome = picture.anchoredPosition;
        }
        static readonly Color shade = Kit.C("2a2f5c");
        void Icon(string icon, float x, float y, float s)
        {
            picture = Kit.Box(face, "picture", .5f, 0, x, y, 10, 10); picHome = picture.anchoredPosition; Kit.Pic(picture, icon, .5f, .5f, 0, 0, s);
        }
        void Label(float x, float y, float w, float h, string name, float size)
        {
            var l = Kit.Patch(face, "label", .5f, 0, x, y, w, h); l.rectTransform.Turn((What.Index * 53 % 5) - 2);
            Kit.Text(l.transform, name, size, Kit.Ink, .5f, .5f, 0, 1, w - 52, h - 14).Fit(18);
        }
        void Full(float x, float y, float s) { full = Kit.Pic(face, "stamp_full", .5f, 0, x, y, s); full.Show(false); }
        /// <summary>Now, an arrow, and next: kept together in the middle by Centre.</summary>
        void Values(float x, float y, float size, float room)
        {
            valueX = x; valueY = y; valueRoom = room;
            now = Kit.Text(face, "", size, Kit.Cream, .5f, 0, x, y, 10, size + 14, Kit.Face.HeadInk, TextAlignmentOptions.Left); now.rectTransform.Pivot(0, .5f);
            next = Kit.Text(face, "", size, Kit.Butter, .5f, 0, x, y, 10, size + 14, Kit.Face.HeadInk, TextAlignmentOptions.Left); next.rectTransform.Pivot(0, .5f);
            arrow = Kit.Pic(face, "icon_arrow", .5f, 0, x, y, size / 88); arrow.color = Kit.Cream;
        }
        void Centre(bool more)
        {
            float gap = more ? now.fontSize * 1.02f : 0, a = now.preferredWidth, b = more ? next.preferredWidth : 0, k = Mathf.Min(1, valueRoom / (a + gap + b)), left = valueX - (a + gap + b) * k / 2;
            valueFit = k; now.rectTransform.anchoredPosition = new Vector2(left, valueY); now.transform.Scale(k); if (!more) return;
            arrow.rectTransform.anchoredPosition = new Vector2(left + (a + gap / 2) * k, valueY - 1); arrow.transform.Scale(k);
            next.rectTransform.anchoredPosition = new Vector2(left + (a + gap) * k, valueY); next.transform.Scale(k);
        }
        void Pips(float x, float y, float w, int n)
        {
            if (n < 2) return; pips = new Image[n]; float step = Mathf.Min(24, w / n);
            pipSize = Mathf.Clamp(step / 20, .5f, .92f);
            for (int i = 0; i < n; i++) pips[i] = Kit.Pic(face, "pip_off", .5f, 0, x + (i - (n - 1) / 2f) * step, y, pipSize);
        }
        /// <summary>A pocket still sewn shut: whoever goes in here turns up later.</summary>
        public static void Empty(RectTransform cell, Color cloth)
        {
            float w = cell.sizeDelta.x, h = cell.sizeDelta.y; Kit.Patch(cell, "pocket", .5f, .5f, 0, 0, w, h).color = cloth;
            Kit.Patch(cell, "pocketstitch", .5f, .5f, 0, 0, w, h, true).color = Color.white.Fade(.45f);
            Kit.Pic(cell, "sewn", .5f, .5f, 0, -14, Mathf.Min(1.1f, Mathf.Min(w, h - 40) / 290)).color = Color.white.Fade(.4f);
        }
        public void Dye(Color cloth) { if (front) front.color = cloth; }

        // ---------------------------------------------------------------- what it says

        public static int Level(Profile P, Purchase p)
        {
            int i = p.Index; switch (p.Type)
            {
                case BuyType.VaneUp: return P.vanes[i]; case BuyType.FrogHop: return P.frogs[i].hop; case BuyType.FrogStack: return P.frogs[i].stack;
                case BuyType.FrogKnack: return P.frogs[i].knack ? 1 : 0;
                case BuyType.MeBurst: return P.me.burst; case BuyType.MeBoots: return P.me.boots; case BuyType.MeCrank: return P.me.crank;
                case BuyType.Stir: return P.stir;
                case BuyType.MateRate: return P.mates[i].rate; case BuyType.MateBurst: return P.mates[i].burst; case BuyType.MateBoots: return P.mates[i].boots;
                case BuyType.MateCrank: return P.mates[i].crank; default: return 0;
            }
        }
        static int Max(Purchase p)
        {
            switch (p.Type)
            {
                case BuyType.VaneUp: return Economy.VaneMax; case BuyType.FrogHop: return Economy.HopMax; case BuyType.FrogStack: return Economy.StackMax;
                case BuyType.MeBurst: case BuyType.MateBurst: return Economy.BurstMax;
                case BuyType.MeBoots: case BuyType.MateBoots: return Economy.BootsMax; case BuyType.MeCrank: case BuyType.MateCrank: return Economy.CrankMax;
                case BuyType.MateRate: return Economy.RateMax; case BuyType.Stir: return Economy.StirMax; default: return 1;
            }
        }
        /// <summary>What the level is worth, in the number the player can check in the world.</summary>
        void Value(Profile P, int level, bool unit)
        {
            switch (What.Type)
            {
                case BuyType.VaneUp: Kit.Rate(Economy.VaneRate(level) * P.Place.Wind * Economy.StirWind(P.stir)); if (unit) Kit.Put("/s"); break;
                case BuyType.FrogHop: Kit.Rate(Economy.HopSpeed(level)); break;
                case BuyType.FrogStack: Kit.Long(Economy.StackSize(level)); break;
                case BuyType.MeBurst: case BuyType.MateBurst: Kit.Rate(Economy.Burst(level)); break;
                case BuyType.MeBoots: case BuyType.MateBoots: Kit.Long(Economy.Boots(level)); break;
                case BuyType.MeCrank: case BuyType.MateCrank: if (level >= Economy.CrankMax) Kit.Put("Auto"); else { Kit.Put('x'); Kit.Long(Economy.Crank(level)); }
                break;
                case BuyType.MateRate: Kit.Rate(Economy.MateShots(level)); if (unit) Kit.Put("/s"); break;
                case BuyType.Stir: Kit.Put('x'); Kit.Decimal(Economy.StirWind(level), 1); break;
            }
        }

        public void Refresh(Profile P, bool all)
        {
            double price = P.Price(What); int l = kind is Kind.Unknown or Kind.Newcomer ? 0 : Level(P, What); bool max = price < 0;
            if (l != level || all)
            {
                if (!all && l > level) newPip = l - 1; level = l; if (now) Say(P, max);
                if (pips != null) for (int i = 0; i < pips.Length; i++)
                {
                    bool on = i < l; pips[i].sprite = Kit.Get(on ? "pip_on" : "pip_off"); pips[i].color = on ? Kit.Butter : Color.white;
                }
                tag.Root.Show(!max); if (full) full.Show(max); else cell.Show(!max);
            }
            if (!max) tag.Set(price, P.buttons, P.CanBuy(What));
        }
        void Say(Profile P, bool max)
        {
            bool knack = What.Type == BuyType.FrogKnack, more = !max && !knack; next.Show(more); arrow.Show(more);
            Kit.Begin(); if (knack) Kit.Put("Banks alone"); else Value(P, level, max); Kit.Into(now);
            if (more) { Kit.Begin(); Value(P, level + 1, true); Kit.Into(next); }
            Centre(more);
        }

        // ---------------------------------------------------------------- how it behaves

        void Buy() { if (P.Price(What) < 0) { Tap.Shake(); Sfx.Ui("ui_click", .6f, .8f); return; } P.Buy(What); }
        /// <summary>Bought. When a whole tab is bought at once the pockets take turns, a moment after each other.</summary>
        public void Paid(Scraps scraps, float after = 0)
        {
            if (after > 0) { due = after; dueTo = scraps; return; }
            Tap.Jump(); pop.Kick(9); paidAge = 0; if (thrown > .15f) { thrown = 0; scraps.Throw(tag.Root); }
        }
        public void Refuse() { Tap.Shake(); }
        /// <summary>Distance from the roll's left edge, so that pockets pop in as the roll passes.</summary>
        public float Order(Transform roll) => roll.InverseTransformPoint(cell.position).x / 60;
        public void Arrive(float after) { wait = after; waiting = true; cell.localScale = Vector3.zero; }

        public void Tick(float dt)
        {
            if (waiting)
            {
                if ((wait -= dt) > 0) { cell.localScale = new Vector3(.86f, .86f, 1); return; } waiting = false; Tap.Size.Snap(.86f); Tap.Size.Kick(2); pop.Kick(4);
            }
            tag.Tick(dt); thrown += dt; if (due > 0 && (due -= dt) <= 0) Paid(dueTo);
            if (picture && !pop.Still)
            {
                float p = pop.Step(dt, 3.6f, .3f); picture.anchoredPosition = picHome + new Vector2(0, p * 26); picture.Turn(p * 10); picture.Scale(1 + p * .12f);
            }
            if (paidAge < .3f)
            {   // the new number and the new stitch land with a thump
                paidAge = Mathf.Min(.3f, paidAge + dt); float k = 1 - paidAge / .3f; k *= k; if (now) now.transform.Scale(valueFit * (1 + .3f * k));
                if (newPip >= 0 && pips != null) pips[newPip].transform.Scale(1 + 1.6f * k);
            }
        }
    }

    /// <summary>A frog's name on its label: press it and write another. On a pad the press picks the next good name.</summary>
    public static class Namer
    {
        static readonly string[] more = { "Nigel", "Custard", "Brenda", "Trousers", "Plop", "Admiral", "Tweed", "Muriel", "Splosh", "Kevin", "Turnip", "Professor" };

        public static void Build(RectTransform plate, string name, int frog)
        {
            float w = plate.sizeDelta.x; var vp = Kit.Box(plate, "viewport", .5f, .5f, -9, 1, w - 66, 46); vp.gameObject.AddComponent<RectMask2D>();
            var text = Kit.Text(vp, "", 33, Kit.Ink, .5f, .5f, 0, 0, 10, 10); text.rectTransform.Fill(); text.enableAutoSizing = true; text.fontSizeMax = 33;
            text.fontSizeMin = 18; text.richText = false;
            Kit.Pic(plate, "icon_pencil", 1, .5f, -18, 8, .3f); plate.GetComponent<Image>().raycastTarget = true;
            var f = plate.gameObject.AddComponent<TMP_InputField>(); f.textViewport = vp; f.textComponent = text; f.characterLimit = 14;
            f.lineType = TMP_InputField.LineType.SingleLine; f.customCaretColor = true; f.caretColor = Kit.Coral; f.caretWidth = 4;
            f.selectionColor = Kit.Butter.Fade(.8f); f.transition = Selectable.Transition.None; f.richText = false; f.text = name; f.shouldHideMobileInput = true;
            f.onFocusSelectAll = true;
            f.onSelect.AddListener(_ => { if (GameInput.Device == Device.Pad) { string n = more[Random.Range(0, more.Length)]; f.text = n; Keep(frog, n); f.DeactivateInputField(); } });
            f.onEndEdit.AddListener(n => { n = n.Trim(); if (n.Length == 0) { f.text = Game.I.P.frogs[frog].name; return; } Keep(frog, n); });
        }
        static void Keep(int frog, string name)
        {
            var P = Game.I.P; if (frog >= P.frogs.Count || P.frogs[frog].name == name) return; P.frogs[frog].name = name; Game.I.Frogs.Sync(); Stickers.Give("named");
            Sfx.Ui("ribbit");
        }
    }
}
