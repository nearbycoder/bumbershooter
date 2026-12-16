using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// Why your own boots matter however many friends you have. Every shot of yours that folds something opens a rib of the canopy round the reticle,
    /// and the further it is open the harder the wind blows: at full stretch the sky brings twice as many. Stop shooting and it folds up again.
    /// </summary>
    public sealed class SecondWind
    {
        public const int Ribs = 8, Lessons = 20;        // not a word about it before so many umbrellas are home: the first minutes have enough to show
        /// <summary>How many ribs are open, 0..8, going up and down smoothly.</summary>
        public float Open { get; private set; }
        /// <summary>All eight, and the weather knows it.</summary>
        public bool Full { get; private set; }
        float want;

        public SecondWind()
        {
            Events.ShotLanded += n => { if (Game.I.State == GameState.Playing) want = Mathf.Min(Ribs + .6f, want + (n > Game.I.Sky.Mult ? 1.5f : 1)); };
            Events.PlaceChanged += _ => { Open = want = 0; Full = false; Game.I.P.puff = 0; };
        }

        public void Tick(float dt)
        {
            var g = Game.I; bool resting = g.State != GameState.Playing || g.Ui.Modal || g.Player.Holding >= 0; int was = (int)(Open + .02f);      // nobody is punished for shopping
            if (!resting) want *= Mathf.Exp(-dt / (float)Economy.PuffSeconds);
            if (g.P.total < Lessons) { g.P.puff = Mathf.Min(1, want / Ribs); return; }
            Open = Mathf.MoveTowards(Open, Mathf.Min(want, Ribs), dt * 9); g.P.puff = Open / Ribs; int now = (int)(Open + .02f);
            if (now > was && !Full) Sfx.Ui("button", .5f, Sfx.Note(now - 4));
            if (!Full && now >= Ribs) { Full = true; Sfx.Ui("float_open", .7f, 1.15f); Sweep(); } else if (Full && Open < Ribs - 1.2f) Full = false;
            if (Full && !resting) { Sfx.Hold("wind_rise", .35f, .9f); if (Random.value < dt * 9) Gust(Random.Range(-1f, 1)); }
        }

        /// <summary>The moment it is all the way open: one long breath across the whole view.</summary>
        static void Sweep() { for (int i = 0; i < 26; i++) Gust(i / 12.5f - 1); }
        /// <summary>A stroke of wind through the sky in front of you.</summary>
        static void Gust(float side)
        {
            var p = Game.I.Player; var at = p.Eye + Quaternion.Euler(-p.Pitch + Random.Range(-16f, 16), p.Yaw + side * 42, 0) * Vector3.forward * Random.Range(11f, 24); if (at.y < 1) return;
            Fx.Streak(at, at + new Vector3(Random.Range(3.5f, 7), Random.Range(-.4f, .5f), Random.Range(-.6f, .6f)), new Color(.95f, .98f, 1, .4f), .06f, Random.Range(.25f, .45f));
        }
    }
}
