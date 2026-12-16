using UnityEngine;

namespace Bumbershooter
{
    /// <summary>Nan's calls: what triggers them, what is said, and the typewriter that says it. The words are in docs/STORY.md.</summary>
    public sealed class Calls
    {
        sealed class Call
        {
            public int Place; public long Total = -1; public float After = -1;      // by count, or by seconds after arriving
            public bool Here;                                                       // only makes sense in its own place
            public bool Must;                                                       // opens by itself, cannot be declined
            public string[] Lines;                                                  // first letter: N Nan, Y you
        }

        public const int LastOne = 13, Stinger = 14;
        static readonly Call[] All =
        {
            new Call { Place = 0, Total = 7, Lines = new[] { "N Is this thing on?", "Y Hello, Nan.", "N Have you found mine yet? Red one. Patched.", "Y Not yet. There's a lot up there today.", "N How many's a lot?", "Y About a million.", "N Well. You'd best get on, then." } },
            new Call { Place = 0, Total = 75, Lines = new[] { "N Mrs Plum wants hers back. It's a yellow one.", "Y They're nearly all yellow ones, Nan.", "N Hers has a bite out of it.", "Y Why has it got a bite out of it?", "N It was a very long christening." } },
            new Call { Place = 0, Total = 400, Lines = new[] { "N Your grandad sewed a patch on mine every year.", "N Bit of curtain. Bit of tie. Anniversaries.", "Y How many patches?", "N Forty-one. It's more patch than brolly.", "Y I'll find it.", "N I know you will, petal. Wear a vest." } },
            new Call { Place = 0, Total = 1200, Here = true, Lines = new[] { "N Wind's turned. They're all off down Chimney Row.", "Y Is everyone all right down there?", "N They're on their roofs. Somebody's brought a trombone.", "Y I'll go and look.", "N Take the frog." } },
            new Call { Place = 1, After = 25, Here = true, Lines = new[] { "Y Everyone's waving, Nan.", "N Wave back. It costs nothing.", "Y The water's up to the bedroom windows.", "N Eleven years. You'd think it'd get bored." } },
            new Call { Place = 1, Total = 5000, Lines = new[] { "Y Nan? The day it started raining.", "N What about it?", "N …", "Y Nothing. Bad line.", "N Mm." } },
            new Call { Place = 1, Total = 8000, Lines = new[] { "Y Nan, it was me.", "N What was you?", "Y The red one. You said hold it tight. I was seven.", "Y I let go. And then it started raining.", "N …", "N Eat something, petal. I'll ring you later." } },
            new Call { Place = 2, After = 25, Here = true, Lines = new[] { "N Where are you now? It sounds like a washing machine.", "Y Gale Point. The ferry's on its side.", "N That ferry was always lazy." } },
            new Call { Place = 2, Total = 20000, Lines = new[] { "Y I saw it. It went right round me, like it knew me.", "N It would. Very nosy, that umbrella.", "Y If I get it back, maybe the rain stops.", "N …", "N Oh, petal. Is that what you've been carrying?" } },
            new Call { Place = 2, Total = 38000, Lines = new[] { "N It rained the day I got married.", "N It rained the day your mum was born, and the day we lost your grandad.", "N It isn't cross with you. It's weather.", "Y It's been eleven years, Nan.", "N It's a lot of weather." } },
            new Call { Place = 3, After = 25, Here = true, Lines = new[] { "Y Nan. There's sun up here.", "N …", "N What's it like?", "Y Warm. It's really quiet.", "N Tell me slowly." } },
            new Call { Place = 3, Total = 250000, Lines = new[] { "N He never once opened it in the rain, you know.", "Y Grandad? What was it for, then?", "N So I could find him. Station. Market. Seaside.", "N I'd look up, and there it'd be. One red dot." } },
            new Call { Place = 3, Total = 500000, Lines = new[] { "Y That's half a million.", "N Show-off.", "Y They all belong to somebody.", "N Course they do. That's what they're for." } },
            new Call { Place = 3, Total = Economy.Goal - 1, Must = true, Lines = new[] { "Y Nan. There's only one left.", "N Is it red?", "Y It's red.", "N Then go on, petal. I'll put the kettle on." } },
            new Call { Place = 9, Must = true, Lines = new[] { "N Petal? It's ever so bright.", "N You couldn't find me a parasol?" } },
        };

        const float Gap = 40, Patience = 24, LettersPerSecond = 27;

        /// <summary>Nan is on the line (not merely ringing).</summary>
        public bool Talking { get; private set; }
        public bool Ringing { get; private set; }
        public int Current { get; private set; } = -1;
        /// <summary>Set when Nan rang and nobody picked up (a sticker likes that).</summary>
        public bool RangOut { get; private set; }

        float quiet = 12, ringing, here, letters, hold; int line, spoken;

        public Calls() { Events.PlaceChanged += _ => { here = 0; RangOut = false; if (Ringing || Talking) Hang(false); }; }

        /// <summary>Starts a call now, whatever its trigger says (the ending uses this).</summary>
        public void Force(int index) { if (Ringing || Talking) Hang(false); Current = index; PickUp(); }

        public void Tick(float dt)
        {
            var g = Game.I; here += dt; quiet += dt; if (g.Ui.Shop.IsOpen) return;          // the kit lies over the wireless: she waits
            if (Talking) { Talk(g, dt); return; }
            if (Ringing) { Ring(g, dt); return; }
            if (g.Ui.Modal || g.Ui.Ceremony.IsOpen || g.Player.Holding >= 0) return;
            int next = Next(g.P); if (next < 0 || quiet < (All[next].Must ? 3 : Gap)) return;
            Current = next; ringing = 0;
            if (All[next].Must) { PickUp(); return; }
            Ringing = true; g.Ui.Radio.Ring(true);
        }

        int Next(Profile p)
        {
            if (p.OnlyRedLeft) return p.calls.Contains(LastOne) ? -1 : LastOne;                // everything else can wait
            if (Game.I.Finale.Passing) return -1;
            for (int i = 0; i < All.Length; i++)
            {
                var c = All[i]; if (c.Place > p.place || (c.Here && c.Place != p.place) || p.calls.Contains(i)) continue;
                if (c.Total >= 0 ? p.total >= c.Total : here > c.After) return i;
            }
            return -1;
        }

        void Ring(Game g, float dt)
        {
            ringing += dt; Sfx.Hold("ring");
            if (GameInput.Now.Interact) { GameInput.Now.Interact = false; PickUp(); }
            else if (GameInput.Now.Decline || ringing > Patience) { RangOut |= ringing > Patience; GameInput.Now.Decline = false; Sfx.Ui("radio_off"); Hang(true); }
        }

        void PickUp()
        {
            var g = Game.I; Ringing = false; Talking = true; line = 0; letters = 0; spoken = 0; hold = .35f;
            g.Ui.Radio.Ring(false); g.Ui.Radio.Open(); Music.Duck(true); Sfx.Ui("radio_on"); Events.CallStarted?.Invoke(Current);
        }

        void Talk(Game g, float dt)
        {
            Sfx.Hold("radio_hiss", .5f);
            var all = All[Current].Lines; string s = all[line]; bool nan = s[0] == 'N'; string text = s.Substring(2);
            if (text == "…") { letters = 1; if (hold <= 0) hold = 1.4f; }
            bool skip = GameInput.Now.Decline; if (skip) GameInput.Now.Decline = false;         // Interact stays free: you can work while you talk
            if (letters < text.Length)
            {
                if (hold > 0) hold -= dt;
                else
                {
                    letters += LettersPerSecond * dt; if (skip) letters = text.Length;
                    int now = Mathf.Min((int)letters, text.Length);
                    for (; spoken < now; spoken++)
                    {
                        char c = text[spoken];
                        if (char.IsLetter(c) && spoken % 2 == 0 && !skip) Sfx.Mumble(nan ? 1 : 0, char.ToLowerInvariant(c));
                        if ((c == '.' || c == '?' || c == ',') && spoken < text.Length - 1) { hold = c == ',' ? .14f : .34f; letters = spoken + 1; spoken++; break; }   // breathe
                    }
                }
                g.Ui.Radio.Line(nan, text, Mathf.Min((int)letters, text.Length));
                if (letters >= text.Length) hold = 1f + text.Length * .022f;
                return;
            }
            g.Ui.Radio.Line(nan, text, text.Length);
            hold -= dt; if (hold > 0 && !skip) return;
            line++; letters = 0; spoken = 0; hold = .22f;
            if (line >= all.Length) { Sfx.Ui("radio_off"); Hang(true); }
        }

        void Hang(bool done)
        {
            var g = Game.I; int was = Current; bool talked = Talking;
            if (done && was >= 0 && !g.P.calls.Contains(was)) g.P.calls.Add(was);
            Ringing = Talking = false; Current = -1; quiet = 0; g.Ui.Radio.Ring(false); g.Ui.Radio.Close(); Music.Duck(false);
            if (talked) Events.CallEnded?.Invoke(was);
        }
    }
}
