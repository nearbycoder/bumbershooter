using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Bumbershooter.Dev
{
    /// <summary>
    /// Tries to break the game inside the real player and says how it went: broken saves, quitting and pausing at every bad moment, ten to 240 frames a
    /// second, a cat on the keyboard, a spending spree on the way to the next place, eight hours without a break. Run it with tools/soak.sh; saves go to
    /// a folder of their own. One trial alone: -bs-only name. Hours of the last trial: -bs-hours n.
    /// </summary>
    public sealed class SoakDev
    {
        enum Hands { Nobody, Pilot, Cat }

        readonly Game g; readonly Pilot pilot; readonly Dictionary<string, int> said = new Dictionary<string, int>();
        Hands hands; double beats; int checks, failed; string trial = ""; Intent held; float change;
        Profile P => g.P;
        const string Grumble = "Screen position out of view frustum";          // the mirror's slanted near plane, seen from close to the water: Unity says so and draws it all the same

        public static void Begin(Game g) { if (Args.Has("soak")) new SoakDev(g); }

        SoakDev(Game g)
        {
            this.g = g; Application.logMessageReceived += (what, where, type) => { if (type is LogType.Exception or LogType.Error or LogType.Assert && !what.StartsWith(Grumble)) Fail(what + " " + (where ?? "").Split('\n')[0]); };
            if (Args.Has("back")) { g.StartCoroutine(Back()); return; }
            pilot = new Pilot(g, .7f, true); GameInput.Override = Drive; Quality.Auto = false; g.StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            string only = Args.Get("only"); var all = new (string Name, Func<IEnumerator> Go)[]
            {
                ("saves", Saves), ("mutants", Mutants), ("quit", QuitAnywhere), ("title", TitleAnywhere), ("pause", PauseAnywhere), ("broke", Broke), ("spree", Spree), ("journeys", Journeys),
                ("new", NewOverOld), ("last", Last), ("after", After), ("rates", Rates), ("silent", Silent), ("cat", Cat), ("leaks", Leaks), ("long", Long)
            };
            yield return null; yield return null; g.Cam.enabled = false;
            foreach (var one in all)
            {
                if (only != "" && Array.IndexOf(only.Split(','), one.Name) < 0) continue;
                trial = one.Name; int had = failed, did = checks; float started = Time.realtimeSinceStartup; var stack = new Stack<IEnumerator>(); stack.Push(one.Go());
                while (stack.Count > 0)
                {
                    bool more; try { more = stack.Peek().MoveNext(); } catch (Exception e) { Fail(e.ToString()); break; }
                    if (!more) { stack.Pop(); continue; }
                    if (stack.Peek().Current is IEnumerator inner) { stack.Push(inner); continue; }
                    yield return null;
                }
                Reset(); Debug.Log($"[Soak] {(failed == had ? "ok  " : "BAD ")} {one.Name}: {checks - did} checks, {failed - had} failed, {Time.realtimeSinceStartup - started:0} s");
            }
            Debug.Log($"[Soak] done: {checks} checks, {failed} failed"); Leave();
        }

        // ---------------------------------------------------------------- tools

        void Check(bool good, string what) { checks++; if (!good) Fail(what); }
        void Fail(string what)
        {
            failed++; said.TryGetValue(what, out int n); said[what] = n + 1; if (n < 3) Debug.Log($"[Soak] FAIL {trial}: {what}");
        }
        static void Note(string s) => Debug.Log("[Soak]      " + s);

        Intent Drive()
        {
            beats += Clock.Beat; if (hands == Hands.Nobody || hands == Hands.Pilot && g.State == GameState.Title) return default;
            return hands == Hands.Pilot ? pilot.Think() : Paws();
        }

        /// <summary>Lets the game run for so many seconds of its own time.</summary>
        IEnumerator For(float seconds, float speed = 20) { Clock.Speed = speed; double end = beats + seconds; while (beats < end) yield return null; Clock.Speed = 1; }
        /// <summary>Until something has happened, or it plainly will not.</summary>
        IEnumerator Until(Func<bool> done, string what, float patience = 240, float speed = 20) { Clock.Speed = speed; double end = beats + patience; while (!done() && beats < end) yield return null; Clock.Speed = 1; Check(done(), "never came: " + what); }

        static Profile Make(int place, float up = .35f)
        {
            var p = Profile.New(); p.place = place; p.kinds = p.Place.MaxKinds; while (p.frogs.Count < p.Place.MaxFrogs) p.frogs.Add(new FrogSave { name = Profile.FrogNames[p.frogs.Count], style = p.frogs.Count });
            while (p.mates.Count < p.Place.MaxMates) p.mates.Add(new ShooterSave()); Capture.Upgrade(p, up); for (int i = 0; i < p.kinds; i++) p.met[i] = true;
            p.total = new long[] { 900, 5_000, 20_000, 90_000 }[place]; p.buttons = 200 * Math.Pow(6, place); p.seconds = 600 * place; p.tutorial = 99; return p;
        }
        void Enter(Profile p) { g.P = p; g.Arrive(); g.Play(); hands = Hands.Pilot; }
        void Reset() { hands = Hands.Nobody; Clock.Speed = 1; Clock.Locked = 0; Clock.Slow = 1; g.Ui.Shop.Close(); g.Ui.Pause.Close(); g.Paused = false; g.Sky.Emptying = false; }

        /// <summary>Everything that must be true at any moment.</summary>
        void Sane(string when)
        {
            var copy = JsonUtility.FromJson<Profile>(JsonUtility.ToJson(P)); string was = JsonUtility.ToJson(copy); bool whole = copy.Mend(); Check(whole && (P.redCaught != P.finished || JsonUtility.ToJson(copy) == was), $"{when}: the rules are broken: {was}");
            Check(P.buttons >= 0 && P.buttons < double.PositiveInfinity, $"{when}: buttons {P.buttons}"); Check(P.OnlyRedLeft || g.Sky.Released == g.Sky.Escaped + g.Sky.Fetched + g.Sky.Adrift, $"{when}: umbrellas do not add up: {g.Sky.Released} let go, {g.Sky.Escaped} gone, {g.Sky.Fetched} fetched, {g.Sky.Adrift} about");
            Check(Clock.Slow > 0 && g.Frogs.Count == P.frogs.Count, $"{when}: slow {Clock.Slow}, {g.Frogs.Count} frogs of {P.frogs.Count}");
        }
        /// <summary>What was going on when it went wrong.</summary>
        string Scene() => $"{g.State}, modal {g.Ui.Modal}, holding {g.Player.Holding}, ringing {g.Calls.Ringing}, talking {g.Calls.Talking}, {P.shots} shots, {g.Sky.Flying} in the sky, {g.Sky.Landed} in the mud, {(g.Frogs.Count > 0 ? $"{g.Frogs[0].Now} {g.Frogs[0].Drawn}" : "no frogs")}, watching {Frogs.Watch != null}, you at {g.Player.Pos} looking {g.Player.Aim}, slow {Clock.Slow}";
        /// <summary>A minute with somebody at the controls must bring umbrellas home.</summary>
        IEnumerator Alive(string when, float seconds = 60)
        {
            hands = Hands.Pilot; long was = P.total; double time = P.seconds; yield return For(seconds); bool end = P.OnlyRedLeft || P.redCaught && !P.finished || g.State == GameState.Finale;
            Check(end || g.State is GameState.Playing or GameState.Travelling, $"{when}: state {g.State}"); Check(end || P.seconds > time, $"{when}: the clock stands still"); Check(end || P.total > was, $"{when}: nothing comes home: {Scene()}"); Sane(when);
        }

        /// <summary>The window is shut, and the game is started again.</summary>
        void Restart(string when)
        {
            P.seconds = Math.Round(P.seconds, 2); P.stay = Math.Round(P.stay, 2); g.SendMessage("OnApplicationQuit"); string was = JsonUtility.ToJson(P); g.Ui.Shop.Close(); g.Ui.Pause.Close(); g.Paused = false; var p = Save.Load(); Check(p != null, $"{when}: no save"); if (p == null) return;
            string now = JsonUtility.ToJson(p); Check(now == was || P.redCaught && !P.finished, $"{when}: came back different:\n{was}\n{now}"); g.State = GameState.Title; g.P = p; g.Arrive(); g.Ui.Title.Open();
        }

        // ---------------------------------------------------------------- saves

        IEnumerator Saves()
        {
            string good = JsonUtility.ToJson(Make(2)); foreach (var s in new[] { null, "", "{}", "null", "[]", "hello", "{\"place\":2", good.Substring(0, good.Length / 2), "{\"place\":99,\"frogs\":[{}]}", "{\"place\":-1,\"frogs\":[{}]}", "{\"frogs\":[]}", "{\"frogs\":null}" }) Check(Save.Parse(s) == null, "should not load: " + s);
            void Mended(string s, string what) { var p = Save.Parse(s); Check(p != null, "should load: " + what); if (p == null) return; string a = JsonUtility.ToJson(p); Check(p.Mend() && JsonUtility.ToJson(p) == a, "still crooked: " + what); Enter(p); Sane(what); }
            Mended("{\"frogs\":[{}]}", "hardly anything"); yield return Alive("hardly anything", 90);
            Mended("{\"version\":0,\"place\":1,\"total\":5000,\"inStand\":[1,2,3],\"ever\":[4],\"vanes\":[2],\"met\":[true],\"kinds\":4,\"frogs\":[{\"name\":\"Old\"}]}", "short lists"); yield return Alive("short lists");
            Mended("{\"place\":0,\"kinds\":99,\"total\":-5,\"buttons\":-3,\"vanes\":[99,-4],\"inStand\":[-1],\"frogs\":[{\"hop\":99,\"stack\":-2,\"style\":-7},{},{},{},{},{},{},{},{},{},{},{},{},{},{}],\"mates\":[{\"rate\":99},{},{},{},{},{},{}],\"me\":{\"crank\":77,\"boots\":-1}}", "wild numbers"); yield return Alive("wild numbers");
            Mended("{\"place\":3,\"kinds\":12,\"total\":1000000,\"redCaught\":true,\"finished\":false,\"frogs\":[{}]}", "quit in the middle of the ending"); Check(P.total == Economy.Goal - 1 && !P.redCaught, "the Red One is still to come");
            Mended("{\"place\":3,\"kinds\":12,\"total\":99999999,\"buttons\":1e300,\"frogs\":[{}],\"calls\":[13,13,900,-1],\"stickers\":[5,5]}", "too much"); Check(P.total <= Economy.Goal && P.calls.Count == 1, "too much");

            // the copy from before takes over when the newest is spoilt
            Enter(Make(1)); P.total = 4321; Save.Write(P); P.total = 4400; Save.Write(P); File.WriteAllText(Save.Path, "{\"pla"); var back = Save.Load(); Check(back != null && back.total == 4321, "the backup did not step in"); File.Delete(Save.Path); Check(Save.Load()?.total == 4321, "the backup alone"); yield return null;
        }

        /// <summary>Good saves with a few letters changed: either refused or put right, never a crash.</summary>
        IEnumerator Mutants()
        {
            int kept = 0; const string Junk = "0123456789-.,:{}[]\"e truefalsnN";
            for (int n = 0; n < 3000; n++)
            {
                var s = JsonUtility.ToJson(Make(n % 4, n % 7 / 6f)).ToCharArray(); for (int k = 1 + n % 5; k > 0; k--) s[Random.Range(0, s.Length)] = Junk[Random.Range(0, Junk.Length)];
                var p = Save.Parse(new string(s)); if (p != null) { kept++; string a = JsonUtility.ToJson(p); Check(p.Mend() && JsonUtility.ToJson(p) == a, "mended twice: " + new string(s)); } if (n % 50 == 0) yield return null;
            }
            Note($"{kept} of 3,000 spoilt saves could be put right");
        }

        // ---------------------------------------------------------------- bad moments

        /// <summary>Every moment somebody might pick: what it is called and how to get there.</summary>
        IEnumerable<(string, Func<IEnumerator>)> Moments()
        {
            for (int i = 0; i < 4; i++) { int place = i; yield return ("in " + Economy.Places[i].Name, () => To(place)); }
            yield return ("with the kit open", Kit); yield return ("with a new brolly in hand", Holding); yield return ("while it rings", Ringing); yield return ("on the line", Talking);
            yield return ("on the way up", () => Riding(false)); yield return ("on the way down", () => Riding(true)); yield return ("at 999,999", AtLast);
        }
        IEnumerator To(int place) { Enter(Make(place)); yield return For(20); }
        IEnumerator Kit() { Enter(Make(1)); yield return For(6); hands = Hands.Nobody; g.Ui.Shop.Open(0); yield return For(1, 1); }
        IEnumerator Holding() { var p = Make(0); p.met[0] = false; Enter(p); yield return Until(() => g.Player.Holding >= 0, "a first of its kind", 400, 6); hands = Hands.Nobody; yield return For(.5f, 1); }
        IEnumerator Ringing() { Enter(Make(1)); yield return Until(() => g.Calls.Ringing, "a call"); hands = Hands.Nobody; yield return For(1, 1); }
        IEnumerator Talking() { Enter(Make(1)); yield return For(5); hands = Hands.Nobody; g.Calls.Force(5); yield return For(1.5f, 1); Check(g.Calls.Talking, "on the line"); }
        IEnumerator Riding(bool down)
        {
            Enter(Make(1)); yield return For(5); hands = Hands.Nobody; P.buttons = 1e6; Check(P.Buy(new Purchase(BuyType.MoveOn)), "moving on"); if (!down) { yield return For(.6f, 1); Check(g.Travel.Active && g.Place.Index == 1, "still going up"); yield break; }
            yield return Until(() => g.Place.Index == 2, "the next place", 20, 1); yield return For(1, 1); Check(g.Travel.Active, "still coming down");
        }
        IEnumerator AtLast() { var p = Make(3, .7f); p.total = Economy.Goal - 400; Enter(p); yield return Until(() => P.OnlyRedLeft, "the last but one"); yield return For(8, 2); }

        IEnumerator QuitAnywhere() { foreach (var (when, get) in Moments()) { yield return get(); int place = P.place; Restart(when); yield return For(1, 1); Check(g.State == GameState.Title && !g.Travel.Active && P.place == place && g.Place.Index == place, $"{when}: back at {g.State}, {g.Place.Index} for {P.place}"); g.Play(); yield return Alive(when); Reset(); } }

        IEnumerator TitleAnywhere()
        {
            var leave = typeof(PauseMenu).GetMethod("Leave", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            foreach (var (when, get) in Moments())
            {
                yield return get(); hands = Hands.Nobody; int place = P.place; g.Ui.Shop.Close(); g.Ui.Pause.Open(); yield return For(.4f, 1); leave.Invoke(g.Ui.Pause, null); yield return For(1, 1);
                Check(g.State == GameState.Title && g.Ui.Title.IsOpen && !g.Paused && !g.Travel.Active && g.Place.Index == place, $"{when}: at the title: {g.State}, paused {g.Paused}, travelling {g.Travel.Active}, {g.Place.Index} for {P.place}");
                yield return For(5); Check(g.State == GameState.Title, $"{when}: the title went away by itself"); g.Play(); Check(!g.Ui.Title.IsOpen, $"{when}: the title stays"); yield return Alive(when); Reset();
            }
        }

        IEnumerator PauseAnywhere()
        {
            foreach (var (when, get) in Moments())
            {
                yield return get(); hands = Hands.Nobody; g.Ui.Pause.Open(); Check(g.Paused, when + ": not paused"); string was = JsonUtility.ToJson(P); long out0 = g.Sky.Released; var state = g.State; var at = g.Cam.transform.position;
                yield return For(2, 1); Check(JsonUtility.ToJson(P) == was && g.Sky.Released == out0 && g.State == state, $"{when}: something moved behind the pause"); g.SendMessage("OnApplicationFocus", false); g.SendMessage("OnApplicationFocus", true); g.Ui.Pause.Close(); Check(!g.Paused, when + ": still paused");
                yield return Alive(when); Reset();
            }
            yield return To(1); File.Delete(Save.Path); g.SendMessage("OnApplicationFocus", false); Check(File.Exists(Save.Path), "not saved when you look elsewhere"); File.Delete(Save.Path); g.SendMessage("OnApplicationPause", true); Check(File.Exists(Save.Path), "not saved when put in a pocket");
        }

        // ---------------------------------------------------------------- money

        /// <summary>Not a button, not one upgrade: there is always a way back up, and soon.</summary>
        IEnumerator Broke()
        {
            for (int place = 0; place < 4; place++)
            {
                var p = Make(place, 0); p.buttons = 0; if (place == 0) { p.kinds = 1; p.frogs.RemoveRange(1, p.frogs.Count - 1); p.mates.Clear(); } Enter(p); int bought = 0; Action<Purchase> count = _ => bought++; Events.Bought += count; double from = P.seconds;
                yield return Until(() => bought > 0, "a first purchase in " + p.Place.Name, 90, 10); Note($"broke in {p.Place.Name}: first purchase after {P.seconds - from:0} s"); yield return Alive(p.Place.Name, 120); Check(bought > 4, $"{p.Place.Name}: only {bought} purchases in two minutes"); Events.Bought -= count; Reset();
            }
        }

        /// <summary>Somebody leans on every button in the kit at once, at home and on the way.</summary>
        IEnumerator Spree()
        {
            var types = (BuyType[])Enum.GetValues(typeof(BuyType)); Enter(Make(0, 0)); hands = Hands.Nobody; int moves = 0, buys = 0;
            for (int frame = 0; frame < 900; frame++)
            {
                if (frame % 40 == 0) P.buttons = Math.Pow(10, Random.Range(2f, 13f));
                for (int n = 0; n < 40; n++)
                {
                    var b = new Purchase(types[Random.Range(0, types.Length)], Random.Range(0, 13)); if (b.Type == BuyType.MoveOn && Random.value > .02f) continue; double price = P.Price(b), had = P.buttons; int place = P.place; bool can = P.CanBuy(b), did = P.Buy(b); if (did) buys++;
                    Check(can == did && (price >= 0 || !did) && P.buttons >= 0, $"{b} for {price} with {had}: {did}"); if (did && P.place == place) Check(Math.Abs(had - price - P.buttons) < 1e-3 * Math.Max(1, had * 1e-9), $"{b} cost {had - P.buttons} instead of {price}"); if (P.place != place) moves++;
                }
                if (frame % 60 == 0) Sane("in the middle of it"); yield return null;
            }
            Note($"{buys} purchases, {moves} journeys"); yield return For(20); yield return Alive("after the spree");
            P.buttons = 1e14; while (Any(types)) { } Check(P.vanes[0] == Economy.VaneMax && P.stir == Economy.StirMax && P.frogs.Count == 12 && P.mates.Count == 5, "everything bought"); string wanted = ""; Check(!Shopper.Choose(P, 0, 0, 1, 1, out var more, ref wanted), "nothing left, but the shopper wants " + more); yield return Alive("with everything"); Sane("with everything");
        }
        bool Any(BuyType[] types) { bool any = false; foreach (var t in types) for (int i = 0; i < 12; i++) { var b = new Purchase(t, i); while (P.CanBuy(b)) { P.Buy(b); any = true; } } return any; }

        /// <summary>From place to place without looking round, shopping all the way.</summary>
        IEnumerator Journeys()
        {
            Enter(Make(0)); P.kinds = 1; P.Bank(0, 30); double worth = P.StandValue, had; P.buttons = had = Economy.Places[1].Cost; Check(P.Buy(new Purchase(BuyType.MoveOn)) && Math.Abs(P.buttons - Economy.Places[1].Grant - worth) < .5, $"the Stand was not cashed in on leaving: {P.buttons}");
            for (int round = 0; round < 3; round++)
            {
                Enter(Make(0)); hands = Hands.Nobody;
                for (int place = 1; place < 4; place++)
                {
                    P.buttons = 1e9; Check(P.Buy(new Purchase(BuyType.MoveOn)), "moving on"); yield return For(round * .9f, 1); P.buttons = 1e9;
                    Check(P.Buy(new Purchase(BuyType.VaneUp)) && P.Buy(new Purchase(BuyType.FrogHop)) && P.Buy(new Purchase(BuyType.NewVane)) && P.Buy(new Purchase(BuyType.NewFrog)) && P.Buy(new Purchase(BuyType.NewMate)) || place == 3, "shopping on the way"); if (round == 2) { yield return For(9, 1); Check(g.Place.Index == P.place, "arrived"); }
                }
                yield return For(14, 1); Check(g.State == GameState.Playing && g.Place.Index == 3 && !g.Travel.Active && g.Frogs.Count == P.frogs.Count, $"after three places in a row: {g.State}, {g.Place.Index}, {g.Frogs.Count} frogs"); yield return Alive("after three places in a row"); Reset();
            }
        }

        IEnumerator NewOverOld()
        {
            foreach (int place in new[] { 0, 2, 3 })
            {
                Enter(Make(place, .6f)); yield return For(15); if (place == 2) { P.buttons = 1e9; P.Buy(new Purchase(BuyType.MoveOn)); yield return For(1, 1); } if (place == 3) P.redCaught = P.finished = true; g.State = GameState.Title; g.Ui.Title.Open(); yield return For(1, 1); g.NewGame();
                Check(P.place == 0 && P.total == 0 && P.buttons == 0 && P.frogs.Count == 1 && P.mates.Count == 0 && P.kinds == 1 && !P.finished && P.puff == 0 && g.Place.Index == 0 && g.Sky.Adrift == g.Sky.Released, "not new"); Check(Save.Load()?.total == 0, "the old save is still there"); Check(!g.Calls.RangOut, "Nan remembers");
                yield return For(12, 1); Check(g.State == GameState.Playing, "landed"); yield return Alive("a new game", 120); Reset();
            }
        }

        // ---------------------------------------------------------------- the end and after

        IEnumerator Last()
        {
            yield return AtLast(); Check(P.total == Economy.Goal - 1, $"stopped at {P.total}"); Check(P.Bank(0, 50) == 0 && P.total == Economy.Goal - 1, "more than 999,999"); Restart("at 999,999"); Check(P.OnlyRedLeft, "only the Red One"); yield return For(1, 1); g.Play(); hands = Hands.Pilot;
            double end = beats + 90, most = beats + 900; while (!P.finished && beats < end && beats < most) { if (Frogs.Watch != null || g.State == GameState.Finale) end = beats + 90; yield return null; } Note(P.finished ? "the pilot caught it" : "no ending to play here"); if (!P.finished) yield break;
            yield return Until(() => g.State == GameState.Playing, "the warm day", 300, 1); Check(P.total == Economy.Goal && P.redCaught, $"after the ending: {P.total}"); Sane("after the ending"); P.me.crank = 0; int fired = P.shots; yield return Alive("after the ending", 90); Check(P.shots > fired + 10, $"only {P.shots - fired} shots after the ending");
        }

        IEnumerator After()
        {
            var p = Make(3, 1); p.total = Economy.Goal; p.redCaught = p.finished = true; p.buttons = 1e12; p.stir = Economy.StirMax; for (int i = 0; i < 14; i++) p.calls.Add(i); Enter(p); yield return Alive("a million and more", 120); Check(P.total > Economy.Goal, "still counting"); Restart("a million and more"); Check(P.finished, "still finished"); g.Play(); yield return Alive("again");
            P.buttons = 9e14; P.total = long.MaxValue / 4; for (int i = 0; i < 12; i++) P.inStand[i] = 1_000_000_000; yield return For(5); P.CashIn(); g.Ui.Shop.Open(0); yield return For(3, 1); g.Ui.Shop.Close(); Check(P.buttons > 0, "silly numbers");
        }

        // ---------------------------------------------------------------- time

        /// <summary>The same four minutes at every frame rate: nobody may get more umbrellas for a better machine.</summary>
        IEnumerator Rates()
        {
            float at60 = 0; foreach (int fps in new[] { 60, 10, 15, 24, 30, 120, 240 })
            {
                long got = 0; int shots = 0, n = 0;
                for (int seed = 1; seed <= 2; seed++) foreach (int place in new[] { 0, 2 }) { Random.InitState(seed); Shopper.Dice = new System.Random(seed); var p = Make(place, .3f); Enter(p); Clock.Locked = 1f / fps; long was = P.total; int fired = P.shots; yield return For(60, 1); got += (P.total - was) / (place == 0 ? 1 : 8); shots += P.shots - fired; n++; Sane(fps + " fps"); Reset(); }
                if (fps == 60) at60 = got; Note($"{fps,3} fps: {got,5} umbrellas, {shots / (60f * n):0.00} shots a second"); Check(got > at60 * .75f && got < at60 * 1.3f, $"{fps} fps brings {got}, 60 brings {at60}");
            }
        }

        IEnumerator Silent() { float s = Prefs.Sound, m = Prefs.Tune; Prefs.SetSound(0); Prefs.SetTune(0); yield return To(2); yield return Alive("sound at nought"); Prefs.SetMuted(true); yield return Alive("muted"); Prefs.SetSound(s); Prefs.SetTune(m); }

        Intent Paws()
        {
            if ((change -= Clock.Beat) < 0) { change = Random.Range(.1f, 1.2f); held = new Intent { Move = Random.insideUnitCircle, Look = Random.insideUnitCircle * 6, Fire = Random.value < .6f, Float = Random.value < .3f }; }
            var i = held; bool Hit(float often) => Random.value < often; i.Interact = Hit(.06f); i.Shop = Hit(.012f); i.Cash = Hit(.02f); i.Pause = Hit(.012f); i.Decline = Hit(.01f); return i;
        }
        /// <summary>Nothing lies on top of it: a paw could get there.</summary>
        bool Reaches(Tap t, PointerEventData at)
        {
            var r = (RectTransform)t.transform; at.position = RectTransformUtility.WorldToScreenPoint(null, r.TransformPoint(r.rect.center)); under.Clear(); EventSystem.current.RaycastAll(at, under); return under.Count > 0 && under[0].gameObject.GetComponentInParent<Tap>() == t;
        }
        readonly List<RaycastResult> under = new List<RaycastResult>();
        IEnumerator Cat()
        {
            var act = new PointerEventData(EventSystem.current); int taps = 0, tries = 0, frames = 0, open = 0;
            for (int place = 0; place < 4; place++)
            {
                Enter(Make(place, .2f)); P.calls.Clear(); Array.Clear(P.met, 0, 12); hands = Hands.Cat; Clock.Speed = 3; double end = beats + 240;
                while (beats < end)
                {
                    frames++; if (g.Ui.Modal) open++; if (g.State == GameState.Title && Random.value < .02f) g.Play(); if (Random.value < .02f) P.buttons += 1000 * Math.Pow(6, P.place); if (Random.value < .003f) g.SendMessage("OnApplicationFocus", false);
                    if (g.Ui.Modal && Random.value < .12f) { var all = Object.FindObjectsByType<Tap>(FindObjectsSortMode.None); var t = all[Random.Range(0, all.Length)]; tries++; if (t.IsInteractable() && t.name != "switch" && Reaches(t, act)) { ExecuteEvents.Execute(t.gameObject, act, ExecuteEvents.submitHandler); taps++; } }
                    yield return null;
                }
                Reset(); if (g.State == GameState.Title) g.Play(); yield return For(12, 4); Sane("after the cat"); if (g.State == GameState.Title) g.Play(); yield return Alive("after the cat", 120);
            }
            Quality.Set(1); Note($"{taps} things pressed at random, {tries} tried, some screen open in {open} of {frames} frames");
        }

        IEnumerator Leaks()
        {
            (int, int, int, int, long) Count() { GC.Collect(); return (Resources.FindObjectsOfTypeAll<GameObject>().Length, Resources.FindObjectsOfTypeAll<Mesh>().Length, Resources.FindObjectsOfTypeAll<Material>().Length, Resources.FindObjectsOfTypeAll<Texture>().Length, GC.GetTotalMemory(true) / 1024); }
            (int Objects, int Meshes, int Materials, int Textures, long Memory) first = default, last = default;
            for (int round = 0; round < 6; round++)
            {
                for (int place = 0; place < 4; place++) { Enter(Make(place, .4f)); yield return For(12); g.Ui.Shop.Open(place); yield return For(1, 1); g.Ui.Shop.Close(); yield return For(1, 1); } Enter(Make(0)); yield return For(5); yield return Resources.UnloadUnusedAssets(); last = Count(); if (round == 1) first = last; Note($"round {round}: {last}");
            }
            Check(last.Objects <= first.Objects + 12 && last.Meshes <= first.Meshes + 12 && last.Materials <= first.Materials + 12 && last.Textures <= first.Textures + 6, $"things pile up: {first} then {last}"); Check(last.Memory < first.Memory * 1.1 + 2048, $"memory piles up: {first.Memory} k then {last.Memory} k");
            // and how much a second of ordinary play throws away
            Enter(Make(2, .4f)); yield return For(30); Clock.Speed = 1; Clock.Locked = 1 / 60f; GC.Collect(); hands = Hands.Nobody; long before = GC.GetTotalMemory(false); int swept = GC.CollectionCount(0); for (int i = 0; i < 600; i++) yield return null; Note($"ten seconds of sky and frogs: {(GC.GetTotalMemory(false) - before) / 1024} k of rubbish, {GC.CollectionCount(0) - swept} sweeps");
        }

        /// <summary>First hour: nobody is there. Then somebody who cannot stop.</summary>
        IEnumerator Long()
        {
            float hours = Args.Num("hours", 8); long kept = 0; Enter(Profile.New()); hands = Hands.Nobody;
            for (int hour = 0; hour < hours; hour++)
            {
                if (hour == 1) { var p = Make(3, 1); p.total = Economy.Goal; p.redCaught = p.finished = true; p.stir = Economy.StirMax; Enter(p); }
                float real = Time.realtimeSinceStartup; long was = P.total, left = g.Sky.Released; int frames = Time.frameCount; for (int part = 0; part < 6; part++) { yield return For(600, 60); Sane($"hour {hour + 1}"); }
                Note($"hour {hour + 1}: clock {Clock.Now:0} s, {P.total - was:n0} banked, {g.Sky.Released - left:n0} let go, {(Time.frameCount - frames) / (Time.realtimeSinceStartup - real):0} fps, {GC.GetTotalMemory(true) / 1024:n0} k"); if (hour == 1) kept = GC.GetTotalMemory(true); Check(hour < 2 || GC.GetTotalMemory(true) < kept * 1.1, "memory piles up"); Check(hour == 0 || P.total > was, "nothing comes home any more"); Check(hour > 0 || g.Sky.Released > left, "the sky is empty");
            }
        }

        // ---------------------------------------------------------------- a real restart

        static string Expected => Path.Combine(Save.Folder, "expected.json");
        /// <summary>Leaves with the kit open and the old save gone, so that only what quitting writes is there when the player starts again with -bs-back.</summary>
        void Leave()
        {
            if (Directory.Exists(Save.Folder)) { Enter(Make(3)); P.total = 123_456; g.Ui.Shop.Open(0); g.Paused = true; File.Delete(Save.Path); File.WriteAllText(Expected, JsonUtility.ToJson(P)); }
            Application.Quit();
        }
        IEnumerator Back()
        {
            trial = "restart"; Check(File.Exists(Expected) && JsonUtility.ToJson(P) == File.ReadAllText(Expected), "came back different: " + JsonUtility.ToJson(P)); Check(g.State == GameState.Title && g.Place.Index == 3, "in the right place"); Debug.Log($"[Soak] {(failed == 0 ? "ok  " : "BAD ")} restart: {checks} checks, {failed} failed");
            for (int i = 0; i < 90; i++) yield return null; Application.Quit();            // the engine does not like to be sent away in its first frame
        }
    }
}
