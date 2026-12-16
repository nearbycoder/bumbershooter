using System.Globalization;
using UnityEngine;

namespace Bumbershooter.Dev
{
    /// <summary>Stage hands for the story: the Capture commands last, finale[=second] and call=N, and a few things for do=.</summary>
    public static class StoryDev
    {
        static Game G => Game.I;

        /// <summary>One before the last one, and then that one goes in.</summary>
        public static void Last() { G.P.total = Economy.Goal - 2; Events.TotalChanged?.Invoke(G.P.total); G.P.Bank(0, 1); }
        /// <summary>The umbrella opens, or any later second of the song.</summary>
        public static void Finale(string second) => G.Finale.StageSong(second.Length > 0 ? float.Parse(second, CultureInfo.InvariantCulture) : 0);
        /// <summary>The Red One comes down now.</summary>
        static void Red() => G.Finale.StageRed();
        static void Pass() => G.Finale.Summon();
        static void NewGame() => G.NewGame();
        /// <summary>On to the next place, paid for.</summary>
        static void Move() { G.P.buttons = 1e15; if (!G.P.Buy(new Purchase(BuyType.MoveOn))) Debug.LogWarning("[Story] nowhere to go"); }
        static void Seen() { PlayerPrefs.SetInt("bs.ending", 1); }
        static void Unseen() { PlayerPrefs.DeleteKey("bs.ending"); }
        static void Pause() => G.Ui.Pause.Open();
        static void Resume() => G.Ui.Pause.Close();
        /// <summary>Back to the title, the way the pause menu does it.</summary>
        static void Quit() { G.Ui.Pause.Open(); G.Ui.Pause.Close(); Save.Write(G.P); G.State = GameState.Title; G.Ui.Title.Open(); }
        /// <summary>As if the game had just been started, from what would be in the file.</summary>
        static void Reload() { G.P = Save.Parse(JsonUtility.ToJson(G.P)); G.Arrive(); }
        static void Calm() => Player.Calm = true;
        static void Hold() => GameInput.Override = () => new Intent { Float = true };
        static void Say() => Debug.Log($"[Story] state {G.State} song {G.Finale.Song:0.0} total {G.P.total} red {G.P.redCaught} finished {G.P.finished} clearing {G.Place.Clearing:0.00} stage {G.Place.Stage != null} slow {Clock.Slow} music {Music.FinaleTime:0.0} calls {string.Join(",", G.P.calls)} running {G.Finale.Running}");

        /// <summary>Somebody who follows the Red One with their eyes, and shoots and takes when told to.</summary>
        static void Watcher() => GameInput.Override = () => Attend(press, take, false);
        /// <summary>The same, but does what the prompts say after a moment, all the way to the end.</summary>
        static void Obey() => GameInput.Override = () => Attend(false, false, true);

        internal static Intent Attend(bool fire, bool grab, bool obey)
        {
            var i = new Intent { Fire = fire, Interact = grab }; take = false; if (G.State != GameState.Playing) return i;
            var p = G.Player; var d = ((Frogs.Watch ?? p.Eye + Quaternion.Euler(-14, Mathf.Sin(Clock.Now * .3f) * 18, 0) * Vector3.forward * 10) - p.Eye).normalized;
            i.Look = Vector2.ClampMagnitude(new Vector2(Mathf.DeltaAngle(p.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), Mathf.Asin(d.y) * Mathf.Rad2Deg - p.Pitch) * Clock.EaseRaw(2.6f), 2.2f);
            if (obey && G.Finale.Asks && (waited += Clock.Raw) > 1.6f) { waited = 0; i.Interact = G.Finale.Reaching; i.Fire = !i.Interact; }
            return i;
        }
        static bool press, take;
        static void Fire() => press = !press;
        static void Take() => take = true;
        static float waited;
    }
}
