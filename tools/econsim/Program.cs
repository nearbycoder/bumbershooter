// Pacing simulator: the real Economy, Profile and Shopper with a fast model of sky, mud, shooters and frogs, fitted to what the Pilot does in the game.
//   tools/econsim.sh [skill]          one game, told minute by minute
//   tools/econsim.sh table [games]    every kind of player side by side, averaged over that many games each
//   tools/econsim.sh odd              people who buy the cheapest, the dearest, anything, or frogs before all else
// It is a compass, not a judge: after changing a number, let the Pilot play it (tools/pilot.sh).
using System;
using System.Collections.Generic;
using System.Linq;
using Bumbershooter;
using Bumbershooter.Dev;

/// <summary>One player's whole game.</summary>
sealed class Run
{
    const double Dt = .1, Cap = 70;                                                        // drawn brollies a second at middling quality
    static readonly double[] airs = { 22.5, 17.4, 13.3, 38 }, near = { .50, .16, .012, .0055 };        // per place: seconds in the sky, how thick it is round the reticle
    readonly Profile p = Profile.New(); readonly Random dice; readonly double skill; readonly bool tell;
    readonly double[] sky = new double[40]; double mineRate, crewRate, drift, fly, early, mud, lost, ribs, owed, left, t, shop = 14, hands, lastBuy, buyIn, visit, bankRate, arrived, firstAt; bool shopping, busy; long then;
    public readonly double[] Place = new double[4], Longest = new double[4], Exit = new double[4]; public readonly int[] Waits = new int[4], Buys = new int[4];
    public readonly double[,] Limit = new double[4, 3]; public double First, Kind2, Frog2, Mate1, Done, EndRate; public bool Stuck;
    int place => p.place;

    public Run(double skill, int seed, bool tell) { this.skill = skill; this.tell = tell; dice = new Random(seed); Shopper.Dice = new Random(seed * 31 + 5); }

    double Mult => Math.Max(1, p.TotalRate / Math.Min(Cap, 2500 / airs[place]));
    double Vary(double v) => v * (.75 + .5 * dice.NextDouble());

    /// <summary>Brollies folded by one shot into a sky of so many drawn ones.</summary>
    double Hits(double burst, int boots, double aim, double of) { double x = Math.Min(1, fly / 2) + of * near[place] * burst * burst; return aim * boots * (1 - Math.Exp(-x / boots)) ; }
    /// <summary>Friends only shoot what has been past you: from half its way on, one sooner, another later.</summary>
    double Past(int second) => Math.Clamp(((second + .5) / airs[place] - .5) / .4, 0, 1);

    public Run Play()
    {
        while (!p.OnlyRedLeft && t < 4 * 3600) Step();
        Stuck = !p.OnlyRedLeft; Done = t; Place[3] = t - arrived; Exit[3] = p.total; return this;
    }

    void Step()
    {
        t += Dt; p.seconds = t; p.stay = t - arrived; double mult = Mult, s = p.TotalRate / mult;
        // the sky, second by second of its way past you; swept clean, the next ones come early
        double hurry = fly < 6 && early < (mud > 9 ? 70 : 14) ? 4 : early > 0 && fly > 8 ? .6 : 1; early += s * Dt * (hurry - 1); sky[0] += s * Dt * hurry; if ((drift += Dt) >= 1) { drift -= 1; int last = (int)airs[place] - 1; lost += (sky[last] / Math.Max(1, s) - lost) / 12; for (int i = last; i > 0; i--) sky[i] = sky[i - 1]; sky[0] = 0; }
        fly = 0; double old = 0; for (int i = 0; i < sky.Length; i++) { fly += sky[i]; old += sky[i] * Past(i); }
        // you
        double folded = 0; if (busy && (hands -= Dt) <= 0) { busy = false; hands = 0; } else if (hands > 2) busy = true;
        if (!shopping && !busy)
        {
            double crank = Economy.Crank(p.me.crank), cycle = (double.IsInfinity(crank) ? 0 : Economy.CrankSeconds / crank) + 2 * Economy.ShotGap + (double.IsInfinity(crank) ? .26 : 1.35 - .7 * skill), shots = Dt * 2 / cycle;
            double n = Hits(Economy.Burst(p.me.burst), Economy.Boots(p.me.boots), .75 + .22 * skill, fly); folded += shots * n;
            ribs = Math.Min(8.6, ribs * Math.Exp(-Dt / Economy.PuffSeconds) + shots * Math.Min(1, n) * (n > 1.4 ? 1.5 : 1)); p.puff = Math.Min(1, ribs / 8);
        }
        // your friends
        double theirs = 0; foreach (var m in p.mates) { double crank = Economy.Crank(m.crank), cycle = 2 / Economy.MateShots(m.rate) + (double.IsInfinity(crank) ? 0 : Economy.CrankSeconds / crank); theirs += Dt * 2 / cycle * Hits(Economy.Burst(m.burst), Economy.Boots(m.boots), .38, old * .05); }
        folded = Math.Min(fly, folded); theirs = Math.Min(old, theirs); mineRate += (folded / Dt - mineRate) * Dt / 8; crewRate += (theirs / Dt - crewRate) * Dt / 8; for (int i = 0; i < sky.Length; i++) { double gone = Math.Min(sky[i], sky[i] * folded / Math.Max(1e-9, fly) + sky[i] * Past(i) * theirs / Math.Max(1e-9, old)); sky[i] -= gone; mud += gone; }
        // the frogs: whole trips there and back, on average
        double fetch = 0, way = p.total < 120 ? 3.5 : Math.Max(5, 21 / Math.Sqrt(1 + mud / p.frogs.Count / 5));                     // the more lies about, the nearer the nearest
        foreach (var f in p.frogs)
        {
            double v = Economy.HopSpeed(f.hop) * (p.total == 0 ? 1.8 : 1), n = Math.Min(Economy.StackSize(f.stack), Math.Max(1, mud / p.frogs.Count)), between = Math.Min(18, 40 / Math.Sqrt(Math.Max(1, mud)));
            double trip = (2 * way + (n - 1) * between) / v + n * Math.Min(.3, 2.4 / v) + (f.knack ? Math.Min(.1, 4 / v) : 1.5); if (!f.knack && hands > 4) continue; double part = Dt / trip; fetch += n / trip;
            if (!f.knack && mud >= 1 && !shopping) hands += part * 2.1;                    // she waits for you to take them
        }
        double got = Math.Min(mud, fetch * Dt); mud -= got; owed += got * mult; int whole = (int)owed; owed -= whole; bankRate += (got * mult / Dt - bankRate) * Dt / 8;
        double tot = p.TotalRate; for (int k = 0; k < p.kinds && whole > 0; k++) { double share = whole * p.VaneRate(k) / tot; int c = k == p.kinds - 1 ? whole : Math.Min(whole, (int)(share + dice.NextDouble())); whole -= c; tot -= p.VaneRate(k); if (c > 0) p.Bank(k, c); }

        double lies = mud * mult / Math.Max(.3, bankRate); Limit[place, lies > 8 ? 0 : lost > .25 ? 1 : 2] += Dt;
        if (shopping) Shop(lost, lies); else if ((shop -= Dt) < 0) { p.CashIn(); shopping = true; visit = 0; buyIn = .9; left = 1.6; shop = 26 - 17 * skill; }
        else if (p.autoBell && (int)(t / 5) != (int)((t - Dt) / 5)) p.CashIn();
        if (tell && (int)(t / 60) != (int)((t - Dt) / 60)) { Console.WriteLine($"{T(t)}  {p.Place.Id,-6} total {p.total,9:n0} +{p.total - then,7:n0}  wind {p.TotalRate,7:0.0}/s x{mult:0.#}  banked {bankRate,7:0.0}/s  lost {lost * 100,3:0}%  sky {fly,4:0}  mud {lies,4:0}s  me {mineRate:0.0}/s  crew {crewRate,4:0.0}/s  ribs {ribs:0.0}  buttons {Economy.Short(p.buttons),6}  hop {p.frogs.Max(f => f.hop)} stack {p.frogs.Max(f => f.stack)} vane {p.vanes.Max()} crank {p.me.crank} boots {p.me.boots} burst {p.me.burst} rate {(p.mates.Count > 0 ? p.mates.Max(m => m.rate) : 0)} stir {p.stir}"); then = p.total; }
        EndRate = p.TotalRate;
    }

    void Shop(double lost, double lies)
    {
        left -= Dt; visit += Dt; buyIn -= Dt; if (left < 0 || visit > 9) { shopping = false; return; }
        while (buyIn <= 0)
        {
            string wanted = ""; if (!(Odd == null ? Shopper.Choose(p, lost, lies, Mult, skill, out var b, ref wanted) : Fancy(out b))) { buyIn = 9; return; }
            int was = place; if (!p.Buy(b)) { buyIn = 9; return; }
            double gap = t - lastBuy; Longest[was] = Math.Max(Longest[was], gap); if (gap > 45) Waits[was]++; Buys[was]++; lastBuy = t; if (First == 0) First = t;
            buyIn += place >= 2 ? .05 : Math.Max(.12, .4 - visit * .06); left = Math.Max(left, .9);
            if (b.Type == BuyType.NewVane && Kind2 == 0) Kind2 = t; if (b.Type == BuyType.NewFrog && Frog2 == 0) Frog2 = t; if (b.Type == BuyType.NewMate && Mate1 == 0) Mate1 = t;
            if (tell && b.Type is BuyType.NewVane or BuyType.NewMate or BuyType.MoveOn or BuyType.AutoBell or BuyType.Stir or BuyType.NewFrog && tell) Console.WriteLine($"{T(t)}  {b,-12} total {p.total,9:n0}  buttons {Economy.Short(p.buttons),6}{(gap > 45 ? $"  after {gap:0} s" : "")}");
            if (place == was) continue;
            Place[was] = t - arrived; Exit[was] = p.total; arrived = t; Array.Clear(sky); for (int i = 0; i < airs[place] - 1; i++) sky[i] = p.TotalRate * .9; mud = ribs = lost = 0; shop = 8; shopping = false; return;
        }
    }
    /// <summary>People who do not shop sensibly, and do or do not save for the next place. Every one of them has to get there too.</summary>
    public static readonly string[] Oddities = { "cheapest first", "dearest first", "anything", "brollies first", "frogs first", "boots first" }; public string Odd; public bool Dreamy;
    static readonly BuyType[] single = { BuyType.NewVane, BuyType.NewFrog, BuyType.NewMate, BuyType.MeCrank, BuyType.MeBoots, BuyType.MeBurst, BuyType.AutoBell, BuyType.Stir, BuyType.MoveOn };
    bool Fancy(out Purchase pick)
    {
        pick = default; double top = double.MinValue; Purchase best = default;
        if (!Dreamy) { var on = new Purchase(BuyType.MoveOn); double fare = p.Price(on); if (fare >= 0 && p.kinds >= p.Place.MaxKinds && p.buttons + bankRate * 5 * Economy.Kinds[p.kinds - 1].Value * .25 * 45 > fare) { pick = on; return p.CanBuy(on); } }
        void Try(BuyType type, int n = 0)
        {
            var b = new Purchase(type, n); double c = p.Price(b); if (c < 0 || c > p.buttons) return; int shelf = type is BuyType.VaneUp or BuyType.NewVane or BuyType.Stir ? 0 : type is BuyType.FrogHop or BuyType.FrogStack or BuyType.FrogKnack or BuyType.NewFrog ? 1 : 2;
            double s = Odd == Oddities[1] ? c : Odd == Oddities[2] ? dice.NextDouble() : -c; for (int i = 0; i < 3; i++) if (Odd == Oddities[3 + i] && shelf == i) s += 1e15; if (s > top) { top = s; best = b; }
        }
        foreach (var t in single) Try(t); for (int i = 0; i < p.kinds; i++) Try(BuyType.VaneUp, i); for (int i = 0; i < p.frogs.Count; i++) { Try(BuyType.FrogHop, i); Try(BuyType.FrogStack, i); Try(BuyType.FrogKnack, i); } for (int i = 0; i < p.mates.Count; i++) { Try(BuyType.MateRate, i); Try(BuyType.MateCrank, i); Try(BuyType.MateBoots, i); Try(BuyType.MateBurst, i); }
        pick = best; return top > double.MinValue;
    }
    public static string T(double s) => $"{(int)s / 60,3}:{(int)s % 60:00}";
}

static class Sim
{
    static void Main(string[] a)
    {
        if (a.Length > 0 && a[0] == "table") { Table(a.Length > 1 ? int.Parse(a[1]) : 12); return; }
        if (a.Length > 0 && a[0] == "odd") { foreach (bool dreamy in new[] { false, true }) foreach (string odd in Run.Oddities) { var all = Enumerable.Range(1, 8).Select(n => new Run(.6, n, false) { Odd = odd, Dreamy = dreamy }.Play()).ToList(); Console.WriteLine($"{odd + (dreamy ? ", never saves" : ""),-28} {string.Join(" ", Enumerable.Range(0, 4).Select(i => $"{all.Average(r => r.Place[i]) / 60,5:0.0}"))}  whole {all.Average(r => r.Done) / 60,5:0.0} min, longest wait {string.Join(" ", Enumerable.Range(0, 4).Select(i => $"{all.Average(r => r.Longest[i]),3:0}"))} s, left with {string.Join(" ", Enumerable.Range(0, 3).Select(i => $"{all.Average(r => r.Exit[i]),7:n0}"))}{(all.Any(r => r.Stuck) ? "  STUCK" : "")}"); } return; }
        double skill = a.Length > 0 ? double.Parse(a[0], System.Globalization.CultureInfo.InvariantCulture) : .7; var r = new Run(skill, a.Length > 1 ? int.Parse(a[1]) : 1, true).Play();
        Console.WriteLine($"==== 999,999 at {Run.T(r.Done)}: {string.Join(", ", Enumerable.Range(0, 4).Select(i => $"{Economy.Places[i].Name} {r.Place[i] / 60:0.0} min (longest wait {r.Longest[i]:0} s, left with {r.Exit[i]:n0})"))}");
    }

    static void Table(int games)
    {
        Console.WriteLine("skill  first   frog 2  kind 2  friend | minutes in each place   |  whole | longest wait in each | waits > 45 s | left each place with            | at the end | fetch/shoot/wind %, place by place");
        foreach (double skill in new[] { .4, .5, .6, .75, .95 })
        {
            var all = Enumerable.Range(1, games).Select(s => new Run(skill, s, false).Play()).ToList(); double Mean(Func<Run, double> f) => all.Average(f); string Four(Func<Run, int, double> f, string shape) => string.Join(" ", Enumerable.Range(0, 4).Select(i => string.Format(System.Globalization.CultureInfo.InvariantCulture, shape, Mean(r => f(r, i)))));
            string limits = string.Join("  ", Enumerable.Range(0, 4).Select(i => string.Join("/", Enumerable.Range(0, 3).Select(k => $"{100 * Mean(r => r.Limit[i, k] / Math.Max(1, r.Place[i])):0}"))));
            Console.WriteLine($" {skill:0.00} {Run.T(Mean(r => r.First))}  {Run.T(Mean(r => r.Frog2))}  {Run.T(Mean(r => r.Kind2))}  {Run.T(Mean(r => r.Mate1))} | {Four((r, i) => r.Place[i] / 60, "{0,5:0.0}")} | {Mean(r => r.Done) / 60,6:0.0} | {Four((r, i) => r.Longest[i], "{0,4:0}")}  | {Four((r, i) => r.Waits[i], "{0:0.0}")} | {Four((r, i) => r.Exit[i], "{0,7:n0}")} | {Mean(r => r.EndRate),6:n0}/s | {limits}{(all.Any(r => r.Stuck) ? "  STUCK" : "")}");
        }
    }
}
