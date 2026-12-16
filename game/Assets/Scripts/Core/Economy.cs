using System;

namespace Bumbershooter
{
    /// <summary>What can be bought. Index means: kind for VaneUp, frog for Frog*, mate for Mate*.</summary>
    public enum BuyType
    {
        VaneUp, NewVane,
        FrogHop, FrogStack, FrogKnack, NewFrog,
        MeBurst, MeBoots, MeCrank,
        MateRate, MateBurst, MateBoots, MateCrank, NewMate,
        AutoBell, Stir, MoveOn
    }

    public readonly struct Purchase : IEquatable<Purchase>
    {
        public readonly BuyType Type;
        public readonly int Index;
        public Purchase(BuyType type, int index = 0) { Type = type; Index = index; }
        public bool Equals(Purchase o) => Type == o.Type && Index == o.Index;
        public override bool Equals(object o) => o is Purchase p && Equals(p);
        public override int GetHashCode() => ((int)Type * 397) ^ Index;
        public override string ToString() => $"{Type}[{Index}]";
    }

    public sealed class KindDef
    {
        public string Id, Name;
        public int Value;          // buttons each
        public double VaneCost;    // price of the vane that calls this kind
        public int Place;          // first place it can be bought in
        public float Size = 1f;    // canopy radius in metres
        public float Speed = 1f;   // drift speed multiplier
        public float Flutter = 1f; // how much it dances
        public float Glow;         // emissive strength
    }

    public sealed class PlaceDef
    {
        public string Id, Name;
        public double Cost;        // price of moving here
        public double Stay;        // minutes that most people need here
        public double Grant;       // buttons in your pocket on arrival
        public double Wind;        // supply multiplier
        public double Dear = 1;    // what frogs, boots and friends ask for their upgrades up here, against Soggy Bottom
        public int MaxKinds, MaxFrogs, MaxMates;
    }

    /// <summary>Every price, rate and cap in the game. No Unity objects: the pacing simulator compiles this file too.</summary>
    public static class Economy
    {
        public const long Goal = 1_000_000;
        public const double AutoBellCost = 15_000;
        public const int AutoBellPlace = 2;
        /// <summary>The Eye only: stir the storm. Every level multiplies all supply.</summary>
        public const int StirMax = 15, StirPlace = 3;
        public static double StirWind(int level) => Math.Pow(1.17, level);
        public static double StirPrice(int level) => 400_000 * Math.Pow(1.23, level);

        public static readonly KindDef[] Kinds =
        {
            new KindDef { Id = "marigold", Name = "Common Marigold", Value = 5,   VaneCost = 0,      Place = 0, Size = .95f },
            new KindDef { Id = "pinstripe", Name = "Pinstripe Gent", Value = 10,  VaneCost = 300,    Place = 0, Size = 1.05f, Flutter = .7f },
            new KindDef { Id = "seaside",  Name = "Seaside Stripe",  Value = 16,  VaneCost = 1_200,    Place = 0, Size = 1.25f, Speed = .9f },
            new KindDef { Id = "cocktail", Name = "Cocktail Sprig",  Value = 24,  VaneCost = 2_000,  Place = 1, Size = .62f, Speed = 1.35f, Flutter = 1.5f },
            new KindDef { Id = "dotty",    Name = "Polka Dotty",     Value = 34,  VaneCost = 4_000,  Place = 1, Size = 1f },
            new KindDef { Id = "toadstool",Name = "Toadstool",       Value = 46,  VaneCost = 7_500,  Place = 1, Size = 1.1f, Speed = .85f, Flutter = 1.3f },
            new KindDef { Id = "parasol",  Name = "Frilly Parasol",  Value = 60,  VaneCost = 16_000, Place = 2, Size = 1.1f, Speed = .8f },
            new KindDef { Id = "stormcap", Name = "Stormcap",        Value = 76,  VaneCost = 32_000, Place = 2, Size = 1.15f, Speed = 1.3f, Flutter = 1.6f, Glow = .35f },
            new KindDef { Id = "jellybell",Name = "Jellybell",       Value = 94,  VaneCost = 60_000, Place = 2, Size = 1.05f, Speed = .75f, Glow = .6f },
            new KindDef { Id = "glass",    Name = "Stained Glass",   Value = 114, VaneCost = 150_000,Place = 3, Size = 1.2f, Glow = .7f },
            new KindDef { Id = "peacock",  Name = "Peacock",         Value = 136, VaneCost = 320_000,Place = 3, Size = 1.3f, Glow = .3f },
            new KindDef { Id = "nightsky", Name = "Night Sky",       Value = 160, VaneCost = 600_000,Place = 3, Size = 1.35f, Speed = .9f, Glow = .8f },
        };

        public static readonly PlaceDef[] Places =
        {
            new PlaceDef { Id = "bottom", Name = "Soggy Bottom", Cost = 0,       Grant = 0,      Wind = .65, Stay = 15, MaxKinds = 3,  MaxFrogs = 3,  MaxMates = 1 },
            new PlaceDef { Id = "row",    Name = "Chimney Row",  Cost = 6_000,   Grant = 5_000,  Wind = 1.0, Stay = 12, Dear = 1.6, MaxKinds = 6,  MaxFrogs = 5,  MaxMates = 3 },
            new PlaceDef { Id = "gale",   Name = "Gale Point",   Cost = 18_000,  Grant = 18_000, Wind = 1.7, Stay = 14, Dear = 1.5, MaxKinds = 9,  MaxFrogs = 9,  MaxMates = 5 },
            new PlaceDef { Id = "eye",    Name = "The Eye",      Cost = 110_000, Grant = 160_000, Wind = 1.8, Stay = 19, Dear = 5, MaxKinds = 12, MaxFrogs = 12, MaxMates = 5 },
        };

        public static readonly double[] FrogCosts = { 0, 100, 600, 1_600, 3_200, 6_400, 10_000, 16_000, 24_000, 36_000, 52_000, 75_000 };
        public static readonly double[] MateCosts = { 550, 1_600, 4_800, 12_000, 24_000 };

        // ---- supply ----
        public const int VaneMax = 9;
        public static double VaneRate(int level) => .4 * Math.Pow(1.5, level);          // brollies a second, before wind
        public static double VanePrice(int level) => 20 * Math.Pow(2, level);           // for the Common Marigold
        /// <summary>The finer the brolly, the dearer its vane: every kind pays for itself equally fast.</summary>
        public static double VanePrice(int kind, int level) => VanePrice(level) * Kinds[kind].Value / Kinds[0].Value;

        /// <summary>Your own good shooting whips the wind up (SecondWind): open goes from 0 to 1.</summary>
        public const double PuffMost = 1, PuffSeconds = 13;             // how much more it blows at full stretch; after so long without a hit a third is left
        public static double Puff(double open) => 1 + PuffMost * open;

        /// <summary>The wind loses patience: whoever is still in a place when most have moved on gets more of it every minute, so that shopping badly costs you some time and never the game.</summary>
        public static double Patience(PlaceDef place, double stayed) => Math.Clamp(Math.Pow(1.2, stayed / 60 - place.Stay), 1, 6);

        // ---- frogs ----
        public const int HopMax = 17, StackMax = 9;
        public static double HopSpeed(int level) => 2.2 * Math.Pow(1.6, level);         // metres a second
        public static double HopPrice(int level) => 5 * Math.Pow(2, level);
        public static int StackSize(int level) => 1 + level;
        public static double StackPrice(int level) => 30 * Math.Pow(1.7, level);
        public const double KnackPrice = 40;

        // ---- shooting (you and your mates) ----
        public const int BurstMax = 10, BootsMax = 18, CrankMax = 5, RateMax = 15;
        public static double Burst(int level) => 2 * Math.Pow(1.2, level);              // metres either side of the aim line
        public static double BurstPrice(int level) => 100 * Math.Pow(2, level);
        public static int Boots(int level) => 2 + level;
        public static double BootsPrice(int level) => 100 * Math.Pow(1.8, level);
        /// <summary>Crank speed multiplier; the last level never needs cranking again.</summary>
        public static double Crank(int level) => level >= CrankMax ? double.PositiveInfinity : Math.Pow(2, level);
        public static double CrankPrice(int level) => 60 * Math.Pow(2, level);
        public static double MateShots(int level) => .5 + .75 * level;                  // shots a second
        public static double MateRatePrice(int level) => 20 * Math.Pow(1.7, level);

        public const int Barrels = 2;
        public const double CrankSeconds = 1.7;      // time to crank in two fresh boots at speed 1
        public const double ShotGap = .28;           // fastest you can pull the trigger

        /// <summary>Rounds prices to something a shopkeeper would say.</summary>
        public static double Tidy(double v)
        {
            if (v < 20) return Math.Round(v); if (v < 100) return Math.Round(v / 5) * 5;
            double step = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1);
            return Math.Round(v / step) * step;
        }

        static readonly string[] Suffix = { "", "k", "m", "b", "t" };
        /// <summary>Short number: 950, 1.2k, 34k, 1.05m.</summary>
        public static string Short(double v)
        {
            if (v < 10_000) return Math.Floor(v).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
            int i = 0;
            while (v >= 1000 && i < Suffix.Length - 1) { v /= 1000; i++; }
            string f = v >= 100 ? "0" : v >= 10 ? "0.#" : "0.##";
            return (Math.Floor(v * 100) / 100).ToString(f, System.Globalization.CultureInfo.InvariantCulture) + Suffix[i];
        }
        public static string Long(double v) => Math.Floor(v).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
