using System;

namespace Bumbershooter.Dev
{
    /// <summary>
    /// How a sensible person spends buttons: on whatever holds things up, never hoards, saves only for the next place and the storm, and picks up trifles while saving.
    /// No Unity objects: the pilot and the pacing simulator (tools/econsim) shop with the same head.
    /// </summary>
    public static class Shopper
    {
        public static Random Dice = new Random(7);

        /// <summary>Brollies (drawn ones) all frogs together can bring home a second, roughly.</summary>
        public static double Fetch(Profile p)
        {
            double sum = 0;
            foreach (var f in p.frogs) { double v = Economy.HopSpeed(f.hop), n = Economy.StackSize(f.stack); sum += n / ((30 + n * 5) / v + n * Math.Min(.3, 2.4 / v) + (f.knack ? .1 : 1.5)); }
            return sum;
        }

        /// <summary>
        /// lost: share of the brollies that get away (0..1). mud: seconds of banking that lie about. bundle: real brollies per drawn one. wise: 1 always takes the best, less picks rather at random.
        /// False when there is nothing to buy just now; wanted says what it is saving for.
        /// </summary>
        public static bool Choose(Profile p, double lost, double mud, double bundle, double wise, out Purchase best, ref string wanted)
        {
            best = default; double value = 0, top = 0, purse = p.buttons; for (int k = 0; k < p.kinds; k++) value += p.VaneRate(k) * Economy.Kinds[k].Value;
            double income = value * Math.Min(1, mud > 8 ? .5 : 1.1 - lost); bool seen = p.kinds >= p.Place.MaxKinds;
            var on = new Purchase(BuyType.MoveOn); double next = p.Price(on); if (seen && p.CanBuy(on)) { best = on; return true; }
            if (seen && next > 0 && purse + income * 32 > next) { wanted = "the next place"; purse = Math.Min(purse, next * .1); }                                            // nearly there: save, but for trifles
            var storm = new Purchase(BuyType.Stir); double stir = p.Price(storm); if (stir > 0 && purse >= stir) { best = storm; return true; }
            if (stir > 0 && purse + income * 40 > stir) { wanted = "the storm"; purse = Math.Min(purse, stir * .1); }
            // what cannot keep up with the wind, by the look of things and by what it must come to
            double able = Fetch(p) * bundle / Math.Max(.1, p.TotalRate), fetch = mud > 8 || able < .6 ? 4 : mud > 3 || able < 1 ? 1.5 : .3, shoot = lost > .35 ? 3 : lost > .15 ? 1.2 : .3, sky = lost < .3 && mud < 8 && able > .6 ? 3 : .6;
            Purchase pick = default; double cost = 0, reach = purse < p.buttons ? 0 : income * 18;
            void Try(BuyType t, double worth, int n = 0)
            {   // somebody new is worth waiting for, if it does not take long
                var b = new Purchase(t, n); double c = p.Price(b); if (c < 0 || c > purse + (t is BuyType.NewVane or BuyType.NewFrog or BuyType.NewMate ? reach : 0)) return;
                double s = worth / Math.Max(5, c) * (wise + (1 - wise) * 2 * Dice.NextDouble()); if (s > top) { top = s; pick = b; cost = c; }
            }
            void Look()
            {
                top = 0; Try(BuyType.NewVane, 400 * sky + value * 40); Try(BuyType.AutoBell, 8000 + value * 4);
                for (int k = 0; k < p.kinds; k++) Try(BuyType.VaneUp, 8 * sky * p.VaneRate(k) * Economy.Kinds[k].Value + 2, k);
                for (int k = 0; k < p.frogs.Count; k++) { double v = value * fetch / p.frogs.Count; Try(BuyType.FrogHop, 10 * v + 3, k); Try(BuyType.FrogStack, 18 * v / (1 + p.frogs[k].stack) + 2, k); Try(BuyType.FrogKnack, 9 * v + 40, k); }
                Try(BuyType.NewFrog, 200 + value * fetch * 14); Try(BuyType.NewMate, 600 + value * shoot * 30);
                double w = value * shoot; Try(BuyType.MeCrank, 14 * w + 40); Try(BuyType.MeBoots, 16 * w / (2 + p.me.boots) + 10); Try(BuyType.MeBurst, 5 * w + 10);
                for (int k = 0; k < p.mates.Count; k++) { var m = p.mates[k]; Try(BuyType.MateRate, 18 * w / (1 + m.rate) + 5, k); Try(BuyType.MateCrank, 8 * w + 5, k); Try(BuyType.MateBoots, 16 * w / (2 + m.boots) + 1, k); Try(BuyType.MateBurst, 5 * w + 1, k); }
            }
            Look(); if (top > 0 && cost > purse) { wanted = pick.ToString(); purse = Math.Min(purse, cost * .15); reach = 0; Look(); }
            best = pick; return top > 0;
        }
    }
}
