using UnityEngine;

namespace Bumbershooter.Dev
{
    /// <summary>Stages interface moments for tools/shot.sh: do=Dev.UiDev.Rich and so on.</summary>
    public static class UiDev
    {
        static Game G => Game.I; static Profile P => G.P;

        public static void Touch() => GameInput.Device = Device.Touch;
        public static void Pad() => GameInput.Device = Device.Pad;
        public static void Mouse() => GameInput.Device = Device.Mouse;
        public static void Taught() => P.tutorial = 7;
        /// <summary>A Stand with a fair mix waiting in it.</summary>
        public static void Waiting() { for (int i = 0; i < P.kinds; i++) P.Bank(i, 3 + i * 2 % 5); }
        public static void Bank() => P.Bank(Random.Range(0, P.kinds), Random.Range(1, 4) * (P.place > 1 ? 37 : 1));
        public static void Cash() { P.CashIn(); G.Ui.Hud.PurseKick(); }
        public static void Busy()
        {
            P.total = 842_317; P.buttons = 3_481_220;
            for (int i = 0; i < P.kinds; i++) { P.inStand[i] = 900 + i * 377; P.ever[i] = 9_000 + i * 12_345 % 70_000; P.met[i] = true; }
            Events.TotalChanged?.Invoke(P.total); Events.Banked?.Invoke(0, 1);
        }
        public static void Stickers() { for (int i = 0; i < Bumbershooter.Stickers.All.Length; i++) if (i % 4 != 2 && !P.stickers.Contains(i)) P.stickers.Add(i); }
        public static void StickerNow() => G.Ui.Hud.Sticker(20);
        public static void Card() => G.Ui.Hud.PlaceCard(P.Place.Name);
        public static void Ring() => G.Ui.Radio.Ring(true);
        public static void Nan1() { G.Ui.Radio.Ring(false); G.Ui.Radio.Open(); Say(true, "Hers has a bite out of it.", 1); }
        public static void Nan2() => Say(false, "Why has it got a bite out of it?", .7f);
        public static void Nan3() => Say(true, "…", 1);
        public static void Nan4() => Say(true, "It rained the day your mum was born, and the day we lost your grandad.", 1);
        static void Say(bool nan, string s, float part) => G.Ui.Radio.Line(nan, s, (int)(s.Length * part));
        public static void Hang() => G.Ui.Radio.Close();
        public static void BuyHop() => P.Buy(new Purchase(BuyType.FrogHop));
        public static void BuyVane() => P.Buy(new Purchase(BuyType.VaneUp));
        public static void NewVane() => P.Buy(new Purchase(BuyType.NewVane));
        public static void NewFrog() => P.Buy(new Purchase(BuyType.NewFrog));
        public static void Down() => Walk(UnityEngine.EventSystems.MoveDirection.Down);
        public static void Right() => Walk(UnityEngine.EventSystems.MoveDirection.Right);
        static void Walk(UnityEngine.EventSystems.MoveDirection d)
        {
            var on = G.Ui.Selected; if (!on) return;
            UnityEngine.EventSystems.ExecuteEvents.Execute(on, new UnityEngine.EventSystems.AxisEventData(UnityEngine.EventSystems.EventSystem.current) { moveDir = d }, UnityEngine.EventSystems.ExecuteEvents.moveHandler);
        }
        public static void Press() => UnityEngine.EventSystems.ExecuteEvents.Execute(G.Ui.Selected, new UnityEngine.EventSystems.BaseEventData(UnityEngine.EventSystems.EventSystem.current), UnityEngine.EventSystems.ExecuteEvents.submitHandler);
        static UnityEngine.EventSystems.PointerEventData finger; static GameObject under;
        /// <summary>A finger goes down on whatever has the focus, and stays there until LetGo.</summary>
        public static void Hold()
        {
            finger = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current); under = G.Ui.Selected;
            UnityEngine.EventSystems.ExecuteEvents.Execute(under, finger, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
        }
        public static void LetGo() => UnityEngine.EventSystems.ExecuteEvents.Execute(under, finger, UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
        /// <summary>Garbage and time of a hundred frames of the interface as it stands, canvases included, into the log.</summary>
        public static void Cost()
        {
            for (int i = 0; i < 5; i++) { G.Ui.Tick(1 / 60f); Canvas.ForceUpdateCanvases(); }
            long was = System.GC.GetTotalMemory(false); var w = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 100; i++) G.Ui.Tick(1 / 60f); w.Stop();
            long got = System.GC.GetTotalMemory(false) - was; var c = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 20; i++) { G.Ui.Tick(1 / 60f); Canvas.ForceUpdateCanvases(); } c.Stop();
            Debug.Log($"[Ui] 100 frames: {got} bytes, {w.Elapsed.TotalMilliseconds / 100:0.000} ms a tick, {c.Elapsed.TotalMilliseconds / 20:0.000} ms with canvases, {(G.Ui.Shop.IsOpen ? "shop " + G.Ui.Shop.Width : "hud")}");
        }
        public static void All() => GameObject.Find("basket").GetComponent<Tap>().Do();
        public static void RingBell() => G.Stand.Ring();
        public static void AskNew() { P.total = 12_480; P.shots = 1; G.Ui.Title.Open(); G.Ui.Title.Ask(); }
        public static void Unpause() => G.Ui.Pause.Close();
    }
}
