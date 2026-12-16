using UnityEngine;

namespace Bumbershooter
{
    /// <summary>One small prompt at a time, each only until it was done once. Profile.tutorial is the next step.</summary>
    public sealed class Hints
    {
        const int Look = 0, Fire = 1, Fetch = 2, Ring = 3, Open = 4, Buy = 5, Float = 6, Done = 7;
        readonly Hud hud; float wait = 1.2f, floated;

        public Hints(Hud hud)
        {
            this.hud = hud;
            Events.CashedIn += _ => { if (Step <= Ring) Next(Open); }; Events.Bought += _ => { if (Step <= Buy) Next(Float); };
        }
        static int Step => Game.I.P.tutorial;
        void Next(int step) { Game.I.P.tutorial = step; wait = .8f; }
        /// <summary>The kit roll points at the first affordable pocket while this is true.</summary>
        public bool Teaching => Step == Buy;

        public void Tick(float dt)
        {
            var g = Game.I; if (g.State != GameState.Playing || Step >= Done) return;
            if (Step == Open && g.Ui.Shop.IsOpen) Next(Buy);
            if (Step == Look && g.Player.Pitch > 17) Next(Fire); if (Step <= Fire && GameInput.Now.Fire && !g.Ui.Modal) Next(Fetch);       // knows it already
            if (g.Ui.Modal || g.Ui.Radio.IsOpen || g.Ui.Ceremony.IsOpen) return; if ((wait -= dt) > 0) return;
            switch (Step)
            {
                case Look: Say(Glyph.Look, "Look up"); break;
                case Fire: if (g.Sky.Flying > 0) Say(Glyph.Fire, "Fire"); break;
                case Fetch: if (g.P.total > 0) Next(Ring); break;
                case Ring: if (g.P.StandValue > 0) Say(Glyph.Cash, "Ring the bell"); break;
                case Open: if (g.P.buttons >= 5) Say(Glyph.Shop, "Open the kit"); break;
                case Buy: Next(g.Ui.Shop.IsOpen ? Buy : Open); break;
                case Float:
                    if (g.Player.Floating && (floated += dt) > .6f) { Next(Done); break; }
                    foreach (var u in g.Place.Updraughts) if (new Vector2(u.x - g.Player.Pos.x, u.z - g.Player.Pos.z).sqrMagnitude < 36)
                    {
                        Say(Glyph.Float, "Hold to float"); break;
                    }
                    break;
            }
        }
        void Say(Glyph g, string words) { if (!hud.Prompted) hud.Prompt(g, words); }
    }
}
