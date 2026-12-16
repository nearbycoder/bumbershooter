using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>
    /// The kit roll: a canvas tool roll that unrolls from the left over the running world. Five tabs (brollies, frogs, crew, ledger,
    /// onward) and a strip with the bell along the bottom. Pages are rebuilt only when something new turns up in them.
    /// </summary>
    public sealed class Shop
    {
        public const int Brollies = 0, Frogs = 1, Crew = 2, Ledger = 3, Onward = 4;
        static readonly string[] names = { "Brollies", "Frogs", "Crew", "Ledger", "Onward" }, pics = { "tab_brollies", "tab_frogs", "tab_crew", "tab_ledger", "tab_onward" };
        const float HemTop = 46, Head = 138, Foot = 132, Edge = 16, End = 84;

        public bool IsOpen { get; private set; }
        /// <summary>How much of the screen the roll covers, in reference units.</summary>
        public float Width { get; private set; } = 1152;

        readonly RectTransform sheet, body, view, inner, foot, end, strap, shade; readonly RawImage cloth; readonly Image hemA, hemB; readonly CanvasGroup all;
        readonly Tap[] tabs = new Tap[5]; readonly RectTransform[] things = new RectTransform[5]; readonly TextMeshProUGUI[] tabText = new TextMeshProUGUI[5];
        readonly Image[] fronts = new Image[5], badges = new Image[5], seams = new Image[5]; readonly Bounce[] lift = new Bounce[5];
        readonly TextMeshProUGUI purse; readonly RectTransform coin; Bounce coinKick = new Bounce(1), strapSwing = new Bounce(0);
        readonly Tap cash, basket, close; readonly TextMeshProUGUI cashText; readonly Image cashFront, basketFront; readonly Cap cashCap, closeCap;
        readonly Good autoBell; readonly Scraps scraps;
        readonly List<Good> goods = new List<Good>(); Bounce open = new Bounce(0); ScrollRect scroll; RectTransform page;
        int tab, builtTab = -1, builtPlace = -1, builtShape; Vector2 builtSize; Device builtDevice; double purseShown = -1, cashShown = -1, poor = -1;
        float badgeIn, tabTurn, turnFrom; Tap first;
        TextMeshProUGUI stickerName; Tap moveOn; Tag moveTag; RectTransform moveCard;

        public Shop(Transform safe)
        {
            sheet = Kit.Sheet(safe, "kit roll", 20, true); all = sheet.Group(); body = Kit.Box(sheet, "body").Fill(0, Edge, 0, Edge);
            shade = Kit.Patch(body, "recess", 0, .5f, 0, 0, 100, 100).rectTransform; shade.GetComponent<Image>().color = new Color(.1f, .1f, .25f, .8f);
            view = Kit.Box(body, "view"); view.anchorMin = Vector2.zero; view.anchorMax = new Vector2(0, 1); view.pivot = new Vector2(0, .5f);
            view.gameObject.AddComponent<RectMask2D>(); view.gameObject.AddComponent<Hit>().raycastTarget = true;
            inner = Kit.Box(view, "inner"); inner.anchorMin = Vector2.zero; inner.anchorMax = new Vector2(0, 1); inner.pivot = new Vector2(0, .5f);
            cloth = Kit.Canvas(inner);
            hemA = Hem(1); hemB = Hem(0);

            var head = Kit.Box(inner, "head"); head.anchorMin = new Vector2(0, 1); head.anchorMax = Vector2.one; head.pivot = new Vector2(.5f, 1);
            head.sizeDelta = new Vector2(0, Head); head.anchoredPosition = new Vector2(0, -HemTop);
            var patch = Kit.Patch(head, "label", 0, .5f, 152, -14, 254, 100); coin = Kit.Pic(patch.transform, "purse", 0, .5f, 40, 4, .68f).rectTransform;
            purse = Kit.Text(patch.transform, "0", 48, Kit.Ink, 0, .5f, 84, 1, 152, 70, Kit.Face.Head, TextAlignmentOptions.Left).Fit(24);
            purse.rectTransform.Pivot(0, .5f);
            for (int i = 0; i < 5; i++)
            {
                int at = i; var r = Kit.Box(head, "tab", 0, 0, 0, 62, 148, 124); lift[i] = new Bounce(0); tabs[i] = Tap.On(r, () => Turn(at)); tabs[i].Ring = -8;
                var clip = Kit.Box(r, "clip").Fill(-10, 18, -10, -60); clip.gameObject.AddComponent<RectMask2D>();
                things[i] = Kit.Pic(clip, pics[i], .5f, 0, 0, 10, .72f).rectTransform; things[i].Pivot(.5f, .5f);
                fronts[i] = Kit.Patch(r, "pocket", .5f, 0, 0, 34, 158, 88); fronts[i].pixelsPerUnitMultiplier = 1.5f;
                seams[i] = Kit.Patch(r, "pocketstitch", .5f, 0, 0, 34, 158, 88, true); seams[i].pixelsPerUnitMultiplier = 1.5f; seams[i].color = Color.white.Fade(.75f);
                tabText[i] = Kit.Text(r, names[i], 31, Kit.Cream, .5f, 0, 0, 32, 140, 44); badges[i] = Kit.Pic(r, "btn", 1, 0, -16, 66, .95f); badges[i].Show(false);
            }

            page = Kit.Box(inner, "page");
            foot = Kit.Box(inner, "foot"); foot.anchorMin = Vector2.zero; foot.anchorMax = new Vector2(1, 0); foot.pivot = new Vector2(.5f, 0);
            foot.sizeDelta = new Vector2(0, Foot); foot.anchoredPosition = new Vector2(0, HemTop);
            var c = Kit.Box(foot, "cash", 0, .5f, 282, -2, 516, 116); cashFront = Kit.Patch(c, "pocket", .5f, .5f, 0, 0, 516, 116);
            cashFront.pixelsPerUnitMultiplier = 1.7f; Seam(c, 516); Kit.Pic(c, "icon_bell", 0, .5f, 66, 4, 1.06f);
            Kit.Text(c, "Cash in", 42, Kit.Cream, 0, .5f, 178, -5, 130, 56);
            var label = Kit.Patch(c, "label", 0, .5f, 338, -5, 184, 78); Kit.Pic(label.transform, "btn", 0, .5f, 38, 1, 1.05f);
            cashText = Kit.Text(label.transform, "0", 44, Kit.Ink, .5f, .5f, 20, 1, 112, 56).Fit(24); cashCap = new Cap(c, 1, .5f, -48, -5, .84f); cash = Tap.On(c, Cash);
            var bell = Kit.Box(foot, "auto bell", 0, .5f, 684, -2, 270, 116);
            autoBell = new Good(new Purchase(BuyType.AutoBell), bell, Good.Kind.Strip, "icon_autobell", "Rings itself");
            var b = Kit.Box(foot, "basket", 1, .5f, -120, -2, 226, 116); basketFront = Kit.Patch(b, "pocket", .5f, .5f, 0, 0, 226, 116);
            basketFront.pixelsPerUnitMultiplier = 1.7f; Seam(b, 226); Kit.Pic(b, "icon_all", 0, .5f, 62, 4, .98f);
            Kit.Text(b, "Buy it all", 36, Kit.Cream, .5f, .5f, 46, -5, 100, 84).Wrap().lineSpacing = -18; basket = Tap.On(b, BuyAll);

            scraps = new Scraps(body); end = Kit.Patch(body, "rollend", 0, .5f, 0, 0, 150, 100).rectTransform;
            strap = Kit.Pic(end, "strap", .5f, .62f, 4, 0, 1).rectTransform.Pivot(.5f, .93f);
            var x = Kit.Box(body, "close", 0, 1, 0, -62, 100, 100); Kit.Patch(x, "label", .5f, .5f, 0, 0, 96, 92); Kit.Pic(x, "icon_close", .5f, .5f, 0, 2, .62f);
            close = Tap.On(x, Close); closeCap = new Cap(x, .5f, 0, 0, -38, .72f);
            sheet.Show(false);

            Events.Bought += Bought; Events.Refused += Refused; Events.CashedIn += _ => { coinKick.Kick(3); };
        }
        static void Seam(RectTransform pocket, float w)
        {
            var st = Kit.Patch(pocket, "pocketstitch", .5f, .5f, 0, 0, w, 116, true); st.pixelsPerUnitMultiplier = 1.7f; st.color = Color.white.Fade(.7f);
        }
        Image Hem(float ay)
        {
            var h = Kit.Patch(inner, "hem", .5f, ay, 0, 0, 100, 52); h.type = Image.Type.Tiled; h.fillCenter = true; h.rectTransform.anchorMin = new Vector2(0, ay);
            h.rectTransform.anchorMax = new Vector2(1, ay); h.rectTransform.pivot = new Vector2(.5f, ay); h.rectTransform.sizeDelta = new Vector2(0, 52); return h;
        }

        // ---------------------------------------------------------------- opening and closing

        public void Open(int tab = -1)
        {
            if (tab >= 0) this.tab = tab; if (IsOpen) { Build(); return; }
            IsOpen = true; sheet.Show(true); all.blocksRaycasts = true; GameInput.CaptureMouse(false); Sfx.Ui("ui_open"); poor = -1; builtTab = -1; Build(); open.To = 1;
            strapSwing.Kick(-110); for (int i = 0; i < goods.Count; i++) goods[i].Arrive(.10f + .012f * goods[i].Order(inner));
            if (Game.I.Ui.Hints != null && Game.I.Ui.Hints.Teaching) FocusCheapest(); else Game.I.Ui.Select(first);
        }
        public void Close()
        {
            if (!IsOpen) return; IsOpen = false; all.blocksRaycasts = false; open.To = 0; strapSwing.Kick(90); Sfx.Ui("ui_close"); Save.Write(Game.I.P);
            if (Game.I.State == GameState.Playing) GameInput.CaptureMouse(true); Game.I.Ui.Select(null);
        }
        public Tap First => first;
        /// <summary>The cloth lies still enough to point at things on it.</summary>
        public bool Flat => IsOpen && open.X > .8f;
        public Vector2 PurseViewport => Game.I.Ui.ToViewport(coin);

        public void Turn(int to)
        {
            bool same = to == tab; turnFrom = to > tab ? 1 : -1; tab = to; if (same && builtTab == to) return; Sfx.Ui("ui_click"); tabTurn = 1; Build();
            for (int i = 0; i < goods.Count; i++) goods[i].Arrive(.008f * goods[i].Order(inner)); if (GameInput.Device != Device.Touch) Game.I.Ui.Select(tabs[to]);
        }
        void Cash() { if (Game.I.P.StandValue <= 0) { cash.Shake(); Sfx.Ui("refuse"); return; } Game.I.Stand.Ring(); cash.Jump(3); }

        // ---------------------------------------------------------------- buying

        void Bought(Purchase p)
        {
            if (!IsOpen) return; bool big = p.Type is BuyType.NewFrog or BuyType.NewMate or BuyType.NewVane or BuyType.AutoBell or BuyType.Stir;
            if (!quiet) Sfx.Ui(big ? "buy_big" : "buy", 1, 1 + .03f * Good.Level(Game.I.P, p)); if (!quiet) coinKick.Kick(-2.5f);
            if (quiet && !bulk.Contains(p)) bulk.Add(p); if (!quiet) foreach (var g in goods) if (g.What.Equals(p)) g.Paid(scraps);
            if (autoBell.What.Equals(p)) autoBell.Paid(scraps);
            if (p.Type == BuyType.MoveOn) return;
            if (Shape() != builtShape) { Build(); foreach (var g in goods) if (g.What.Type != p.Type && Newest(g.What, p)) g.Arrive(0); } poor = -1;
        }
        static bool Newest(Purchase g, Purchase p)
        {
            var P = Game.I.P;
            return p.Type == BuyType.NewVane ? g.Type == BuyType.VaneUp && g.Index == P.kinds - 1 : p.Type == BuyType.NewFrog ? g.Index == P.frogs.Count - 1 : p.Type == BuyType.NewMate && g.Index == P.mates.Count - 1 && g.Type >= BuyType.MateRate;
        }
        void Refused(Purchase p)
        {
            if (!IsOpen) return; Sfx.Ui("refuse"); foreach (var g in goods) if (g.What.Equals(p)) g.Refuse(); if (autoBell.What.Equals(p)) autoBell.Refuse();
        }

        bool quiet; readonly List<Purchase> shelf = new List<Purchase>(), bulk = new List<Purchase>();
        void BuyAll()
        {   // cheapest first, so that the buttons go furthest
            var P = Game.I.P; int n = 0, turn = 0; quiet = true; bulk.Clear();
            for (; n < 400; n++)
            {
                Shelf(P, tab, shelf); int best = -1; double low = double.MaxValue;
                for (int i = 0; i < shelf.Count; i++) { double c = P.Price(shelf[i]); if (c >= 0 && c < low) { low = c; best = i; } }
                if (best < 0 || low > P.buttons) break; P.Buy(shelf[best]);
            }
            quiet = false; if (n == 0) { basket.Shake(); Sfx.Ui("refuse"); } else { basket.Jump(); coinKick.Kick(-4); Sfx.Ui("buy_big"); }
            foreach (var g in goods) if (bulk.Contains(g.What)) g.Paid(scraps, .01f + .055f * turn++);
        }

        /// <summary>Everything that tab sells right now, whether you can pay or not. Moving on is never included.</summary>
        static void Shelf(Profile P, int tab, List<Purchase> to)
        {
            to.Clear(); void Add(BuyType t, int i = 0) => to.Add(new Purchase(t, i));
            if (tab == Brollies) { for (int i = 0; i < P.kinds; i++) Add(BuyType.VaneUp, i); Add(BuyType.NewVane); Add(BuyType.Stir); }
            if (tab == Frogs)
            {
                for (int i = 0; i < P.frogs.Count; i++) { Add(BuyType.FrogHop, i); Add(BuyType.FrogStack, i); Add(BuyType.FrogKnack, i); } Add(BuyType.NewFrog);
            }
            if (tab == Crew)
            {
                Add(BuyType.MeBurst); Add(BuyType.MeBoots); Add(BuyType.MeCrank);
                for (int i = 0; i < P.mates.Count; i++) { Add(BuyType.MateRate, i); Add(BuyType.MateBurst, i); Add(BuyType.MateBoots, i); Add(BuyType.MateCrank, i); }
                Add(BuyType.NewMate);
            }
        }
        static readonly List<Purchase> scan = new List<Purchase>();
        static double Cheapest(Profile P, int tab, double above)
        {
            double low = -1; if (tab == Onward) { double c = P.Price(new Purchase(BuyType.MoveOn)); return c > above ? c : -1; }
            Shelf(P, tab, scan); for (int i = 0; i < scan.Count; i++) { double c = P.Price(scan[i]); if (c > above && (low < 0 || c < low)) low = c; } return low;
        }
        /// <summary>The cheapest thing you cannot pay for yet, -1 when there is none.</summary>
        public static double NextPrice(Profile P)
        {
            double low = -1; for (int t = 0; t < 5; t++) { if (t == Ledger) continue; double c = Cheapest(P, t, P.buttons); if (c > 0 && (low < 0 || c < low)) low = c; }
            return low;
        }

        void FocusCheapest()
        {
            Good best = null;
            foreach (var g in goods) if (g.Tap && Game.I.P.CanBuy(g.What) && (best == null || Game.I.P.Price(g.What) < Game.I.P.Price(best.What))) best = g;
            Game.I.Ui.Select(best != null ? best.Tap : first);
        }

        // ---------------------------------------------------------------- pages

        int Shape() { var P = Game.I.P; return P.kinds + P.frogs.Count * 100 + P.mates.Count * 10000 + P.place * 100000 + P.stickers.Count * 1000000; }

        void Build()
        {
            var ui = Game.I.Ui; var P = Game.I.P; var size = ui.Size; int shape = Shape(); bool hand = GameInput.Device == Device.Touch;
            if (builtTab == tab && builtShape == shape && builtSize == size && builtDevice == GameInput.Device) return;
            bool samePage = builtTab == tab && builtSize == size; float at = samePage && scroll ? scroll.verticalNormalizedPosition : 1;
            string keep = samePage && ui.Selected && ui.Selected.TryGetComponent<Tap>(out var was) && goods.Exists(g => g.Tap == was) ? goods.Find(g => g.Tap == was).What.ToString() : null;
            builtTab = tab; builtShape = shape; builtSize = size; builtDevice = GameInput.Device;

            Width = hand ? size.x - 118 : Mathf.Max(1120, size.x * .6f); inner.sizeDelta = new Vector2(Width + 90, 0); Kit.Weave(cloth, new Vector2(Width + 90, size.y));
            cloth.color = Kit.Cloth;
            float room = Width - End, pitch = (room - 290) / 5; var pocket = Color.Lerp(Kit.Cloth, Color.white, .16f);
            for (int i = 0; i < 5; i++)
            {
                tabs[i].Rect().anchoredPosition = new Vector2(290 + pitch * (i + .5f), 62);
                tabs[i].Rect().sizeDelta = new Vector2(Mathf.Clamp(pitch - 14, 148, 250), 124);
                fronts[i].rectTransform.sizeDelta = seams[i].rectTransform.sizeDelta = new Vector2(Mathf.Clamp(pitch - 4, 158, 260), 88);
                fronts[i].color = i == tab ? Color.Lerp(Kit.Cloth, Color.white, .5f) : Color.Lerp(Kit.Cloth, Kit.Ink, .12f);
                tabText[i].color = i == tab ? Kit.Ink : Kit.Cream;
            }
            cashFront.color = basketFront.color = pocket; autoBell.Dye(pocket); foot.sizeDelta = new Vector2(-(90 + End), Foot);
            foot.anchoredPosition = new Vector2(-(90 + End) / 2, HemTop); bool bulk = P.place >= 2; basket.Show(bulk);

            Object.Destroy(page.gameObject); goods.Clear(); scroll = null; first = null; moveOn = null; stickerName = null; moveCard = null;
            float w = room - 24, h = size.y - Edge * 2 - HemTop * 2 - Head - Foot; page = Kit.Box(inner, "page", 0, 0, 24 + w / 2, HemTop + Foot + h / 2, w, h);
            page.SetSiblingIndex(foot.GetSiblingIndex());
            switch (tab)
            {
                case Brollies: BuildBrollies(P, w, h); break; case Frogs: BuildFrogs(P, w, h); break; case Crew: BuildCrew(P, w, h); break;
                case Ledger: BuildLedger(P, w, h); break; default: BuildOnward(P, w, h); break;
            }
            foreach (var g in goods) { g.Dye(pocket); g.Refresh(P, true); if (scroll) g.Tap.Scrolls = true; } autoBell.Refresh(P, true);
            if (scroll) scroll.verticalNormalizedPosition = at; if (!first) first = goods.Count > 0 ? goods[0].Tap : tabs[tab]; poor = -1;
            if (keep != null) foreach (var g in goods) if (g.What.ToString() == keep) { ui.Select(g.Tap); break; }
        }
        Good Add(Purchase p, RectTransform cell, Good.Kind kind, string icon, string name) { var g = new Good(p, cell, kind, icon, name); goods.Add(g); return g; }

        void BuildBrollies(Profile P, float w, float h)
        {
            int n = P.Place.MaxKinds, cols = w < Broad || n <= 6 ? 3 : n <= 9 ? 5 : 6, rows = Mathf.CeilToInt(n / (float)cols); float top = 0;
            bool stir = P.place >= Economy.StirPlace;
            if (stir) { top = 100; Add(new Purchase(BuyType.Stir), Kit.Box(page, "stir", .5f, 1, 0, -47, w - 12, 94), Good.Kind.Wide, "icon_stir", "Stir the storm"); }
            float cw = w / cols, ch = (h - top) / rows;
            for (int i = 0; i < n; i++)
            {
                var cell = Kit.Box(page, "vane", 0, 1, cw * (i % cols + .5f), -top - ch * (i / cols + .5f), Mathf.Min(cw - 12, 480), ch - 12); var d = Economy.Kinds[i];
                if (i < P.kinds) Add(new Purchase(BuyType.VaneUp, i), cell, Good.Kind.Brolly, null, d.Name);
                else if (i == P.kinds) Add(new Purchase(BuyType.NewVane, i), cell, Good.Kind.Unknown, null, "Who's this?");
                else Good.Empty(cell, Color.Lerp(Kit.Cloth, Color.white, .06f));
            }
        }

        /// <summary>A scrolling page when it is taller than the roll.</summary>
        RectTransform Long(float w, float h, float tall)
        {
            if (tall <= h + 1) return page; page.gameObject.AddComponent<Hit>().raycastTarget = true; var vp = Kit.Box(page, "view").Fill(-10, 0, -10, 0);
            vp.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(0, 26);
            var c = Kit.Box(vp, "long", .5f, 1, 0, 0, w, tall).Pivot(.5f, 1); scroll = page.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false;
            scroll.viewport = vp; scroll.content = c; scroll.scrollSensitivity = 60; scroll.decelerationRate = .08f; scroll.elasticity = .08f; return c;
        }

        /// <summary>One row for each of them: as tall as there is room for, and scrolling when it gets crowded.</summary>
        static float Row(float h, int n) => Mathf.Clamp(h / n, 160, 300);
        /// <summary>A cell of those lists. From Broad upwards (phones) they stand two abreast.</summary>
        static RectTransform Cell(Transform list, string name, int i, float w, float row, bool add)
        {
            int cols = w < Broad ? 1 : 2; float cw = w / cols, own = add ? Mathf.Min(620, cw - 12) : cw - 12;
            return Kit.Box(list, name, 0, 1, i % cols * cw + 6 + own / 2, -row * (i / cols + .5f), own, row - 10);
        }
        const float Broad = 1700;
        /// <summary>Where the list ends and bare cloth begins somebody had time to embroider.</summary>
        void Embroider(string what, int n, bool add, float w, float h, float row)
        {
            if (scroll) return; int cols = w < Broad ? 1 : 2, last = n - 1;
            float cw = w / cols, left = last % cols * cw + (add ? Mathf.Min(620, cw) : cw), top = row * (last / cols);
            float Room(float x, float y) => Mathf.Min(1.1f, Mathf.Min((w - x - 30) / 420, (h - y - 16) / 300));
            if (Room(0, top + row) > Room(left, top)) { left = 0; top += row; }
            float k = Room(left, top); if (k < .5f) return;
            Kit.Pic(page, what, 0, 1, (left + w) / 2, -(top + h) / 2, k).color = Color.white.Fade(.34f);
        }

        void BuildFrogs(Profile P, float w, float h)
        {
            bool more = P.frogs.Count < P.Place.MaxFrogs; int n = P.frogs.Count + (more ? 1 : 0), rows = w < Broad ? n : (n + 1) / 2; float ch = Row(h, rows);
            var c = Long(w, h, ch * rows);
            for (int i = 0; i < n; i++)
            {
                bool add = i == P.frogs.Count; var cell = Cell(c, "frog", i, w, ch, add);
                if (add) { Add(new Purchase(BuyType.NewFrog, i), cell, Good.Kind.Newcomer, "tab_frogs", "One more frog"); continue; }
                float face = Mathf.Clamp(ch * .95f, 190, 240); Sitter(cell, Portraits.Frog(P.frogs[i].style), "tab_frogs", face, P.frogs[i].name, i);
                for (int k = 0; k < 3; k++) Add(new Purchase(BuyType.FrogHop + k, i), Slot(cell, face, k, 3), Good.Kind.Slot, slotPics[k], slotNames[k]);
            }
            Embroider("sewn_frog", n, more, w, h, ch);
        }
        static readonly string[] slotPics = { "icon_hop", "icon_stack", "icon_knack", "icon_rate", "icon_burst", "icon_boots", "icon_crank" }, slotNames = { "Hop", "Stack", "Knack", "Rate", "Burst", "Boots", "Crank" };
        static RectTransform Slot(RectTransform row, float face, int i, int of)
        {
            float w = (row.sizeDelta.x - face) / of; return Kit.Box(row, "slot", 0, .5f, face + w * (i + .5f), 0, w - 4, row.sizeDelta.y);
        }

        void BuildCrew(Profile P, float w, float h)
        {
            bool more = P.mates.Count < P.Place.MaxMates; int n = 1 + P.mates.Count + (more ? 1 : 0), rows = w < Broad ? n : (n + 1) / 2; float ch = Row(h, rows);
            var c = Long(w, h, ch * rows);
            for (int i = 0; i < n; i++)
            {
                int m = i - 1; bool me = i == 0, add = m == P.mates.Count; var cell = Cell(c, "mate", i, w, ch, add);
                if (add) { Add(new Purchase(BuyType.NewMate, m), cell, Good.Kind.Newcomer, "tab_crew", Cast.Mates[m] + "?"); continue; }
                float face = Mathf.Clamp(ch * .9f, 176, 220);
                Sitter(cell, me ? Portraits.Wellington() : Portraits.Mate(m), me ? "tab_crew" : "sticker_19", face, me ? "You" : Cast.Mates[m], -1);
                for (int k = me ? 1 : 0; k < 4; k++) Add(new Purchase((me ? BuyType.MeBurst - 1 : BuyType.MateRate) + k, me ? 0 : m), Slot(cell, face, me ? k - 1 : k, me ? 3 : 4), Good.Kind.Slot, slotPics[3 + k], slotNames[3 + k]);
            }
            Embroider("sewn_boot", n, more, w, h, ch);
        }

        /// <summary>Somebody's portrait looking out of their own pocket, name on a label. Frogs can be renamed.</summary>
        void Sitter(RectTransform cell, Texture face, string fallback, float w, string name, int frog)
        {
            float h = cell.sizeDelta.y; var r = Kit.Box(cell, "face", 0, .5f, w / 2, 0, w - 6, h); Kit.Patch(r, "recess", .5f, .5f, 0, 0, w - 8, h - 4);
            float s = Mathf.Min(w * .95f, h * .92f);
            if (face) Portraits.Show(Kit.Box(r, "portrait", .5f, .5f, 0, 18, s, s), face, .5f - (h / 2 + 18 - 60) / s, Color.white);
            else Kit.Pic(r, fallback, .5f, .5f, 0, 20, s / 190);
            var front = Kit.Patch(r, "pocket", .5f, 0, 0, 40, w - 4, 84); front.pixelsPerUnitMultiplier = 1.4f; front.color = Color.Lerp(Kit.Cloth, Color.white, .16f);
            var plate = Kit.Patch(r, "label", .5f, 0, 0, 40, w - 22, 60);
            if (frog < 0) { Kit.Text(plate.transform, name, 34, Kit.Ink, .5f, .5f, 0, 1, w - 74, 44).Fit(20); return; }
            Namer.Build(plate.rectTransform, name, frog);
        }

        void BuildLedger(Profile P, float w, float h)
        {
            var l = Kit.Patch(page, "page_l", .5f, .5f, -w / 4 + 1, 0, w / 2 + 8, h); var r = Kit.Patch(page, "page_r", .5f, .5f, w / 4 - 1, 0, w / 2 + 8, h);
            float pw = w / 2 - 70, row = (h - 130) / 12;
            Kit.Text(l.transform, "Brought home", 42, Kit.Red, .5f, 1, -6, -46, pw, 50); long total = 0;
            for (int i = 0; i < 12; i++)
            {
                float y = -84 - row * (i + .5f); bool met = P.met[i] || P.ever[i] > 0; var t = met || i < P.kinds ? Portraits.Brolly(i) : null;
                float s = Mathf.Min(58, row * 1.25f); total += P.ever[i];
                if (t)
                {
                    var p = Kit.Box(l.transform, "pic", 0, 1, 66, y, s, s).gameObject.AddComponent<RawImage>(); p.texture = t; p.raycastTarget = false;
                    if (!met) p.color = Kit.Ink.Fade(.8f);
                }
                else if (met) Kit.Pic(l.transform, "sticker_" + i, 0, 1, 66, y, s / 190);
                Kit.Text(l.transform, met ? Economy.Kinds[i].Name : "? ? ?", 32, met ? Kit.Ink : Kit.Faded, 0, 1, 104, y, pw - 150, row, Kit.Face.Head, TextAlignmentOptions.Left).Fit(20).rectTransform.Pivot(0, .5f);
                if (met)
                {
                    var c = Kit.Text(l.transform, "", 34, Kit.Ink, 1, 1, -44, y, 130, row, Kit.Face.Head, TextAlignmentOptions.Right); c.rectTransform.Pivot(1, .5f);
                    Kit.Begin(); Kit.Long(P.ever[i]); Kit.Into(c);
                }
                var line = Kit.Patch(l.transform, "rule", .5f, 1, 0, y - row / 2, pw + 10, 10); line.color = Color.white.Fade(.6f);
            }
            int cols = 5; float cell = Mathf.Min((w / 2 - 60) / cols, (h - 150) / 5), x0 = -cell * 2;
            Kit.Text(r.transform, "Stickers", 42, Kit.Red, .5f, 1, 4, -46, pw, 50);
            for (int i = 0; i < Stickers.All.Length; i++)
            {
                int at = i; bool has = Stickers.Has(i);
                var b = Kit.Box(r.transform, "sticker", .5f, 1, x0 + cell * (i % cols) + 4, -84 - cell * (i / cols + .5f), cell, cell);
                Kit.Pic(b, has ? "sticker_" + i : "sticker_gap", .5f, .5f, 0, 0, cell / 178 * (has ? 1.04f : .92f)).rectTransform.Turn((i * 37 % 17) - 8);
                var tap = Tap.On(b, () => Name(at, has)); tap.Ring = -12; tap.Paper = true; tap.Focused = on => { if (on) Name(at, has); }; if (i == 0) first = tap;
            }
            stickerName = Kit.Text(r.transform, "", 34, Kit.Ink, .5f, 0, 4, 44, pw, 46, Kit.Face.Body);
        }
        void Name(int i, bool has) { if (stickerName) stickerName.text = has ? Stickers.All[i].Name : "Not yet"; }

        void BuildOnward(Profile P, float w, float h)
        {
            // Two by two like postcards in an album; on a phone all in a line. A thread runs from each to the next, sewn as far as you have come.
            bool line = w >= Broad; float s = line ? Mathf.Min(w / 4 / 520, h / 430) : Mathf.Min(w / 2 / 530, h / 2 / 362); first = null; var at = new Vector2[4];
            for (int i = 0; i < 4; i++)
                at[i] = line ? new Vector2((i - 1.5f) * w / 4, i % 2 == 0 ? h * .12f : -h * .12f) : new Vector2(i % 2 == 0 ? -w / 4 : w / 4, i < 2 ? h / 4 : -h / 4);
            for (int i = 0; i < 3; i++)
            {
                var d = at[i + 1] - at[i]; bool sewn = i < P.place; var t = Kit.Patch(page, sewn ? "stitch_on" : "stitch_off", .5f, .5f, 0, 0, d.magnitude, 18, true);
                t.fillCenter = true; t.rectTransform.anchoredPosition = (at[i] + at[i + 1]) / 2; t.rectTransform.Turn(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                t.color = sewn ? Kit.Butter : Kit.Cream;
            }
            for (int i = 0; i < 4; i++)
            {
                bool been = i <= P.place, next = i == P.place + 1;
                var c = Kit.Box(page, "card", .5f, .5f, at[i].x, at[i].y, 500 * s, 340 * s).Turn(new[] { -2.2f, 1.6f, 1.9f, -1.4f }[i]);
                var face = Kit.Pic(c, been || next ? "card_" + i : "card_back", .5f, .5f, 0, 0, s);
                if (been && i < P.place) { face.color = new Color(.86f, .84f, .84f); Kit.Pic(c, "postmark", 1, 1, -92 * s, -78 * s, 1.15f * s); }
                if (i == P.place)
                {
                    var here = Kit.Patch(c, "label", 0, 0, 116, 44, 200, 62); Kit.Text(here.transform, "You are here", 30, Kit.Ink, .5f, .5f, 0, 1, 180, 44);
                    Kit.Pic(c, "pin", .5f, 1, 0, -14, 1.1f);
                }
                if (!next) continue;
                moveCard = c; moveOn = Tap.On(c, () => { if (Game.I.P.Buy(new Purchase(BuyType.MoveOn))) Sfx.Ui("buy_big"); }); moveOn.HoldFor = .95f; moveOn.Ring = -8;
                first = moveOn; moveTag = new Tag(c, 1, 0, -122, 40, 1.24f);
                var stay = Kit.Patch(c, "label", 0, 0, 128, 90, 250, 60); Kit.Text(stay.transform, "Friends come too", 30, Kit.Ink, .5f, .5f, 0, 1, 226, 44);
                var go = Kit.Patch(c, "label", 0, 0, 118, 38, 230, 60); Kit.Text(go.transform, "Upgrades don't", 30, Kit.Red, .5f, .5f, 0, 1, 206, 44);
            }
        }

        // ---------------------------------------------------------------- every frame

        public void Tick(float dt)
        {
            if (!IsOpen && open.X < .004f) { if (sheet.gameObject.activeSelf) { sheet.Show(false); open.Snap(0); } return; }
            if (IsOpen) Build(); var P = Game.I.P; var size = Game.I.Ui.Size;
            float o = open.Step(dt, IsOpen ? 2.3f : 3.2f, IsOpen ? .72f : 1), reach = Mathf.Max(0, o) * Width, thick = Mathf.Lerp(1.9f, 1, Mathf.Clamp01(o));
            view.sizeDelta = new Vector2(reach, 0); end.sizeDelta = new Vector2(150, size.y - Edge * 2 + 56); end.localScale = new Vector3(thick, 1, 1);
            end.anchoredPosition = new Vector2(reach - 230 * (1 - Mathf.Clamp01(o * 4)), 0); shade.sizeDelta = new Vector2(reach + 60, size.y - Edge * 2 + 34);
            shade.anchoredPosition = new Vector2(reach / 2, -12);
            strap.localScale = new Vector3(1 / thick, 1, 1); strapSwing.To = Mathf.Clamp(-open.V * 7, -26, 26);
            strap.Turn(Mathf.Clamp(strapSwing.Step(dt, 1.3f, .3f), -34, 34));
            close.Show(IsOpen); close.Rect().anchoredPosition = new Vector2(reach + (GameInput.Device == Device.Touch ? 40 : 118), -62); closeCap.Set(Glyph.Shop);
            closeCap.Root.Show(GameInput.Device != Device.Touch);

            tabTurn = Mathf.MoveTowards(tabTurn, 0, dt * 5);
            page.anchoredPosition = new Vector2(24 + page.sizeDelta.x / 2 + (Prefs.Calm ? 0 : 90 * turnFrom * tabTurn * tabTurn), HemTop + Foot + page.sizeDelta.y / 2);
            scraps.Tick(dt);
            for (int i = 0; i < 5; i++)
            {
                lift[i].To = i == tab ? 1 : 0;
                if (!lift[i].Still)
                {
                    float l = lift[i].Step(dt, 4, .42f); things[i].anchoredPosition = new Vector2(0, 20 + 34 * l); things[i].Scale(1 + .1f * l);
                }
                else if (things[i].anchoredPosition.y < 15) things[i].anchoredPosition = new Vector2(0, 20);
            }

            double shown = Game.I.Ui.Hud.Shown;
            if (shown != purseShown) { purseShown = shown; Kit.Begin(); if (shown < 1e7) Kit.Long(shown); else Kit.Short(shown); Kit.Into(purse); }
            coinKick.X = Mathf.Clamp(coinKick.X, .75f, 1.25f); coin.Scale(coinKick.Step(dt, 4.5f, .35f));
            double v = P.StandValue; if (v != cashShown) { cashShown = v; Kit.Begin(); Kit.Short(v); Kit.Into(cashText); } cashCap.Set(Glyph.Cash);
            cashCap.Root.Show(GameInput.Device != Device.Touch);
            if (poor != P.buttons) { poor = P.buttons; foreach (var g in goods) g.Refresh(P, false); autoBell.Refresh(P, false); }
            foreach (var g in goods) g.Tick(dt); autoBell.Tick(dt);
            if ((badgeIn -= dt) < 0)
            {
                badgeIn = .25f;
                for (int i = 0; i < 5; i++)
                {
                    if (i == Ledger) continue; double c = i == Onward ? P.Price(new Purchase(BuyType.MoveOn)) : Cheapest(P, i, -.5);
                    badges[i].Show(c >= 0 && c <= P.buttons);
                }
                double least = tab == Onward ? -1 : Cheapest(P, tab, -.5); basketFront.transform.parent.Group().alpha = least >= 0 && least <= P.buttons ? 1 : .55f;
            }
            if (!Prefs.Calm) for (int i = 0; i < 5; i++) badges[i].transform.Scale(.95f + .1f * Mathf.Sin(Clock.RawNow * 5 + i));
            if (moveOn)
            {
                var p = new Purchase(BuyType.MoveOn); bool can = P.CanBuy(p); moveOn.HoldFor = can ? .95f : 0; moveTag.Set(P.Price(p), P.buttons, can);
                moveTag.Hold(moveOn.Holding); moveTag.Tick(dt);
                if (moveOn.Holding > 0 && !Prefs.Calm) moveCard.Turn(1.6f + Mathf.Sin(Clock.RawNow * 60) * moveOn.Holding * 1.6f);
            }
            if (scroll && GameInput.Device != Device.Touch) Follow(dt);
        }

        /// <summary>Scrolls the list so that what keys or pad have chosen stays in sight.</summary>
        void Follow(float dt)
        {
            var on = Game.I.Ui.Selected; if (!on || Tap.ByPointer || !on.transform.IsChildOf(scroll.content)) return; var r = (RectTransform)on.transform;
            var c = scroll.content;
            float y = -c.InverseTransformPoint(r.TransformPoint(r.rect.center)).y, half = r.rect.height / 2 + 8, view = scroll.viewport.rect.height, now = c.anchoredPosition.y, to = now;
            if (y - half < now) to = y - half; else if (y + half > now + view) to = y + half - view;
            if (to != now)
            {
                c.anchoredPosition = new Vector2(0, Mathf.Lerp(now, Mathf.Clamp(to, 0, c.sizeDelta.y - view), 1 - Mathf.Exp(-16 * dt))); scroll.velocity = Vector2.zero;
            }
        }
    }
}
