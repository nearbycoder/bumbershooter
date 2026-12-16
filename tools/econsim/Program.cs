// Pacing simulator: plays the real Economy/Profile rules with a rough model of supply, aim and frog trips.
// tools/econsim.sh [skill 0..1]
using System;
using System.Collections.Generic;
using System.Linq;
using Bumbershooter;

static class P
{
    static double skill = .7;
    static void Main(string[] a)
    {
        if (a.Length > 0) skill = double.Parse(a[0]);
        var p = Profile.New();
        double t = 0, dt = .5, sky = 2, down = 0, lastBuy = 0, maxGap = 0, placeStart = 0; int buys = 0, buysHere = 0;
        var gaps = new List<double>(); double lastReport = 0;
        double shopT = 0;
        while (t < 3 * 3600 && !p.OnlyRedLeft)
        {
            t += dt;
            double S = p.TotalRate;
            double airTime = 13;                       // seconds a brolly is in range
            sky = Math.Min(sky + S * dt, S * airTime + 2);
            double mult = Math.Max(1, S / 60);
            double vis = sky / mult;
            // shots: everyone fires bursts of Barrels then cranks
            double Shots(double gap, double crank) => Economy.Barrels / (Economy.Barrels * gap + (double.IsInfinity(crank) ? 0 : Economy.CrankSeconds / crank));
            double Hits(double burst, int boots, double acc)
            {
                double density = vis / (95 * 30);       // brollies per square metre of sky seen side on
                double inBurst = acc * (1 + density * Math.PI * burst * burst);
                return Math.Min(boots, inBurst) * Math.Min(1, vis / 1.5);
            }
            bool shopping = shopT > 0; shopT -= dt;
            double mine = shopping ? 0 : Shots(Math.Max(Economy.ShotGap, p.me.crank >= 5 ? .16 : .45), Economy.Crank(p.me.crank)) * Hits(Economy.Burst(p.me.burst), Economy.Boots(p.me.boots), skill);
            double theirs = 0;
            foreach (var m in p.mates) theirs += Math.Min(Economy.MateShots(m.rate), Shots(1 / Economy.MateShots(m.rate), Economy.Crank(m.crank))) * Hits(Economy.Burst(m.burst), Economy.Boots(m.boots), .75);
            double folded = Math.Min(sky, (mine + theirs) * mult * dt);
            sky -= folded; down += folded;
            // frogs
            double fetch = 0;
            foreach (var f in p.frogs)
            {
                double v = Economy.HopSpeed(f.hop); int cap = Economy.StackSize(f.stack);
                double visDown = Math.Max(1, down / mult);
                double n = Math.Min(cap, visDown);
                double between = Math.Min(20, 45 / Math.Sqrt(visDown));
                double trip = (2 * (p.total < 40 ? 16 : 24) + (n - 1) * between) / v + n * Math.Min(.18, 2 / v) + (f.knack ? .1 : 1.2);
                fetch += n * mult / trip;
            }
            double got = Math.Min(down, fetch * dt); down -= got;
            int k = p.kinds; double tot = p.TotalRate;
            acc += got; int whole = (int)acc; acc -= whole;
            for (int i = 0; i < k && whole > 0; i++) { int c = (int)Math.Round(whole * p.VaneRate(i) / tot); if (i == k - 1) c = whole; c = Math.Min(c, whole); whole -= c; if (c > 0) p.Bank(i, c); }
            p.seconds += dt;
            // the player opens the kit roll every so often, cashes in and buys what helps the bottleneck
            if (t - lastLook > (p.place == 0 && t < 240 ? 12 : 16) || p.autoBell && t - lastLook > 12)
            {
                lastLook = t; p.CashIn(); int n = 0;
                while (n < 12 && Choose(p, sky / Math.Max(1, S * airTime), down / Math.Max(1, fetch), out var b))
                {
                    int was = p.place; if (!p.Buy(b)) break; n++; buys++; buysHere++;
                    gaps.Add(t - lastBuy); maxGap = Math.Max(maxGap, t - lastBuy); lastBuy = t;
                    if (b.Type is BuyType.NewVane or BuyType.NewMate or BuyType.MoveOn or BuyType.AutoBell or BuyType.Stir || b.Type == BuyType.NewFrog)
                        Console.WriteLine($"{T(t)}  {b,-14} total {p.total,9:n0}  buttons {Economy.Short(p.buttons)}");
                    if (p.place != was) { Console.WriteLine($"---- {p.Place.Name} after {T(t - placeStart)} here, {buysHere} buys, longest wait {maxGap:0}s"); placeStart = t; maxGap = 0; buysHere = 0; sky = 2; down = 0; }
                }
                shopT = 2 + n * .5;
            }
            if (t - lastReport > 120) { lastReport = t; Console.WriteLine($"{T(t)}     supply {S:0.0}/s shoot {(mine + theirs) * mult:0.0}/s fetch {fetch:0.0}/s | banked {p.total:n0} | hop {string.Join(",", p.frogs.Select(f => f.hop))} vanes {string.Join(",", p.vanes.Take(p.kinds))}"); }
        }
        Console.WriteLine($"==== 999,999 at {T(t)}; last place took {T(t - placeStart)}; {buys} buys, longest wait here {maxGap:0}s");
    }
    static double acc, lastLook;
    static string T(double s) => $"{(int)s / 60,2}:{(int)s % 60:00}";

    static bool Choose(Profile p, double skyFull, double backlog, out Purchase best)
    {
        best = default; double bestScore = 0; double value = 0, rate = p.TotalRate; for (int i = 0; i < p.kinds; i++) value += p.VaneRate(i) * Economy.Kinds[i].Value;
        void Try(Purchase b, double worth) { double c = p.Price(b); if (c < 0 || c > p.buttons) return; double s = worth / Math.Max(5, c); if (s > bestScore) { bestScore = s; bestP = b; } }
        bestP = default;
        double next = p.place + 1 < Economy.Places.Length ? Economy.Places[p.place + 1].Cost : double.MaxValue;
        // leave as soon as it is affordable and this place is mostly seen
        if (p.kinds >= p.Place.MaxKinds && p.CanBuy(new Purchase(BuyType.MoveOn))) { best = new Purchase(BuyType.MoveOn); return true; }
        bool saving = p.kinds >= p.Place.MaxKinds && p.buttons + value * 60 > next;
        if (saving) return false;
        double needFetch = backlog > 8 ? 4 : backlog > 2 ? 1.5 : .3, needShoot = skyFull > .6 ? 3 : skyFull > .3 ? 1.2 : .3, needSky = skyFull < .5 && backlog < 8 ? 3 : .6;
        Try(new Purchase(BuyType.NewVane), 400 * needSky + value * 40); Try(new Purchase(BuyType.AutoBell), 8000); Try(new Purchase(BuyType.Stir), value * 60);
        for (int i = 0; i < p.kinds; i++) Try(new Purchase(BuyType.VaneUp, i), 8 * needSky * p.VaneRate(i) * Economy.Kinds[i].Value + 2);
        for (int i = 0; i < p.frogs.Count; i++) { double v = value * needFetch / p.frogs.Count; Try(new Purchase(BuyType.FrogHop, i), 10 * v + 3); Try(new Purchase(BuyType.FrogStack, i), 7 * v + 2); Try(new Purchase(BuyType.FrogKnack, i), 9 * v + 40); }
        Try(new Purchase(BuyType.NewFrog), 200 + value * needFetch * 14); Try(new Purchase(BuyType.NewMate), 600 + value * needShoot * 30);
        double w = value * needShoot;
        Try(new Purchase(BuyType.MeCrank), 14 * w + 40); Try(new Purchase(BuyType.MeBoots), 6 * w + 10); Try(new Purchase(BuyType.MeBurst), 5 * w + 10);
        for (int i = 0; i < p.mates.Count; i++) { Try(new Purchase(BuyType.MateRate, i), 9 * w + 5); Try(new Purchase(BuyType.MateCrank, i), 8 * w + 5); Try(new Purchase(BuyType.MateBoots, i), 5 * w); Try(new Purchase(BuyType.MateBurst, i), 5 * w); }
        best = bestP; return bestScore > 0;
    }
    static Purchase bestP;
}
