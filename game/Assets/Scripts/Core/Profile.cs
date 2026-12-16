using System;
using System.Collections.Generic;

namespace Bumbershooter
{
    [Serializable] public class FrogSave { public string name = ""; public int style, hop, stack; public bool knack; }
    [Serializable] public class ShooterSave { public int rate, burst, boots, crank; }

    /// <summary>The whole saved game plus every rule for earning and spending. No Unity objects.</summary>
    [Serializable]
    public class Profile
    {
        public int version = 1;
        public int place;
        public double buttons;
        public long total;                                   // brollies ever put in the Stand
        public long[] inStand = new long[12];                // waiting to be cashed in
        public long[] ever = new long[12];
        public int kinds = 1;                                // vanes owned
        public int[] vanes = new int[12];
        public List<FrogSave> frogs = new List<FrogSave>();
        public ShooterSave me = new ShooterSave();
        public List<ShooterSave> mates = new List<ShooterSave>();
        public bool autoBell;
        public int stir;                                     // storm stirs bought in the Eye
        public bool[] met = new bool[12];                    // ceremony done for this kind
        public List<int> calls = new List<int>();            // calls already taken (or declined)
        public List<int> stickers = new List<int>();
        public int pets, shots, misses;
        public double seconds;                               // play time
        public double stay;                                  // and how much of it in this place
        public int tutorial;                                 // next hint step
        public bool finished;                                // seen the ending
        public bool redCaught;
        [NonSerialized] public double puff;                  // 0..1, how far your second wind is open. Never saved

        public static readonly string[] FrogNames = { "Crumpet", "Wellington", "Puddle", "Mildred", "Gherkin", "Sir Damp", "Biscuit", "Tuppence", "Moss", "Dollop", "Pickle", "Twig" };

        public static Profile New()
        {
            var p = new Profile();
            p.frogs.Add(new FrogSave { name = FrogNames[0], style = 0 });
            return p;
        }

        public PlaceDef Place => Economy.Places[place];
        public long InStand { get { long n = 0; for (int i = 0; i < inStand.Length; i++) n += inStand[i]; return n; } }
        public double StandValue { get { double v = 0; for (int i = 0; i < inStand.Length; i++) v += inStand[i] * (double)Economy.Kinds[i].Value; return v; } }
        public double VaneRate(int kind) => kind < kinds ? Economy.VaneRate(vanes[kind]) * Place.Wind * Economy.StirWind(stir) * Economy.Puff(puff) * (finished ? 1 : Economy.Patience(Place, stay)) : 0;
        public double TotalRate { get { double r = 0; for (int i = 0; i < kinds; i++) r += VaneRate(i); return r; } }
        /// <summary>True once only the Red One is left.</summary>
        public bool OnlyRedLeft => !redCaught && total >= Economy.Goal - 1;

        // ---------------------------------------------------------------- banking

        /// <summary>Puts brollies in the Stand. The count stops dead at 999,999: the millionth is the Red One.</summary>
        public int Bank(int kind, int count)
        {
            if (!redCaught)
            {
                long room = Economy.Goal - 1 - total;
                if (room <= 0) return 0;
                if (count > room) count = (int)room;
            }
            bool wasLast = OnlyRedLeft;
            inStand[kind] += count; ever[kind] += count; total += count;
            Events.Banked?.Invoke(kind, count);
            Events.TotalChanged?.Invoke(total);
            if (!wasLast && OnlyRedLeft) Events.LastOne?.Invoke();
            return count;
        }

        public void BankRed()
        {
            if (redCaught) return;
            redCaught = true; total += 1;
            Events.TotalChanged?.Invoke(total);
        }

        public double CashIn()
        {
            double v = StandValue;
            if (v <= 0) return 0;
            Array.Clear(inStand, 0, inStand.Length);
            buttons += v;
            Events.CashedIn?.Invoke(v);
            return v;
        }

        // ---------------------------------------------------------------- shopping

        /// <summary>Price of the next step, or -1 when there is no next step (maxed, or not offered here).</summary>
        public double Price(Purchase p)
        {
            double raw = RawPrice(p);
            return raw < 0 ? -1 : Economy.Tidy(raw);
        }

        double RawPrice(Purchase p)
        {
            int i = p.Index;
            switch (p.Type)
            {
                case BuyType.VaneUp: return i < kinds && vanes[i] < Economy.VaneMax ? Economy.VanePrice(i, vanes[i]) : -1;
                case BuyType.NewVane: return kinds < Place.MaxKinds ? Economy.Kinds[kinds].VaneCost : -1;
                case BuyType.FrogHop: return i < frogs.Count && frogs[i].hop < Economy.HopMax ? Place.Dear * Economy.HopPrice(frogs[i].hop) : -1;
                case BuyType.FrogStack: return i < frogs.Count && frogs[i].stack < Economy.StackMax ? Place.Dear * Economy.StackPrice(frogs[i].stack) : -1;
                case BuyType.FrogKnack: return i < frogs.Count && !frogs[i].knack ? Place.Dear * Economy.KnackPrice : -1;
                case BuyType.NewFrog: return frogs.Count < Place.MaxFrogs ? Economy.FrogCosts[frogs.Count] : -1;
                case BuyType.MeBurst: return me.burst < Economy.BurstMax ? Place.Dear * Economy.BurstPrice(me.burst) : -1;
                case BuyType.MeBoots: return me.boots < Economy.BootsMax ? Place.Dear * Economy.BootsPrice(me.boots) : -1;
                case BuyType.MeCrank: return me.crank < Economy.CrankMax ? Place.Dear * Economy.CrankPrice(me.crank + 1) : -1;
                case BuyType.MateRate: return i < mates.Count && mates[i].rate < Economy.RateMax ? Place.Dear * Economy.MateRatePrice(mates[i].rate) : -1;
                case BuyType.MateBurst: return i < mates.Count && mates[i].burst < Economy.BurstMax ? Place.Dear * Economy.BurstPrice(mates[i].burst) : -1;
                case BuyType.MateBoots: return i < mates.Count && mates[i].boots < Economy.BootsMax ? Place.Dear * Economy.BootsPrice(mates[i].boots) : -1;
                case BuyType.MateCrank: return i < mates.Count && mates[i].crank < Economy.CrankMax ? Place.Dear * Economy.CrankPrice(mates[i].crank) : -1;
                case BuyType.NewMate: return mates.Count < Place.MaxMates ? Economy.MateCosts[mates.Count] : -1;
                case BuyType.AutoBell: return !autoBell && place >= Economy.AutoBellPlace ? Economy.AutoBellCost : -1;
                case BuyType.Stir: return place >= Economy.StirPlace && stir < Economy.StirMax ? Economy.StirPrice(stir) : -1;
                case BuyType.MoveOn: return place + 1 < Economy.Places.Length ? Economy.Places[place + 1].Cost : -1;
                default: return -1;
            }
        }

        public bool CanBuy(Purchase p) { double c = Price(p); return c >= 0 && buttons >= c; }

        /// <summary>Pays and applies. MoveOn only pays and flips the place; Game does the travelling.</summary>
        public bool Buy(Purchase p)
        {
            if (!CanBuy(p)) { Events.Refused?.Invoke(p); return false; }
            buttons -= Price(p);
            int i = p.Index;
            switch (p.Type)
            {
                case BuyType.VaneUp: vanes[i]++; break;
                case BuyType.NewVane: kinds++; break;
                case BuyType.FrogHop: frogs[i].hop++; break;
                case BuyType.FrogStack: frogs[i].stack++; break;
                case BuyType.FrogKnack: frogs[i].knack = true; break;
                case BuyType.NewFrog: frogs.Add(new FrogSave { name = FrogNames[frogs.Count % FrogNames.Length], style = frogs.Count }); break;
                case BuyType.MeBurst: me.burst++; break;
                case BuyType.MeBoots: me.boots++; break;
                case BuyType.MeCrank: me.crank++; break;
                case BuyType.MateRate: mates[i].rate++; break;
                case BuyType.MateBurst: mates[i].burst++; break;
                case BuyType.MateBoots: mates[i].boots++; break;
                case BuyType.MateCrank: mates[i].crank++; break;
                case BuyType.NewMate: mates.Add(new ShooterSave()); break;
                case BuyType.AutoBell: autoBell = true; break;
                case BuyType.Stir: stir++; break;
                case BuyType.MoveOn: Travel(); break;
            }
            Events.Bought?.Invoke(p);
            return true;
        }

        /// <summary>New place: the wind knocks every upgrade back to the start. Kinds, frogs, friends and the bell stay, and what is in the Stand is cashed in on the way out.</summary>
        void Travel()
        {
            CashIn(); place++; stay = 0;
            Array.Clear(vanes, 0, vanes.Length);
            foreach (var f in frogs) { f.hop = 0; f.stack = 0; f.knack = false; }
            me = new ShooterSave();
            for (int i = 0; i < mates.Count; i++) mates[i] = new ShooterSave();
            buttons += Place.Grant;
        }

        // ---------------------------------------------------------------- repairs

        /// <summary>Whatever an old, broken or hand-made save says, afterwards the rules hold again. False when there is nobody in it to play with.</summary>
        public bool Mend()
        {
            if (frogs == null || frogs.Count == 0 || place < 0 || place >= Economy.Places.Length) return false;
            Array.Resize(ref inStand, 12); Array.Resize(ref ever, 12); Array.Resize(ref vanes, 12); Array.Resize(ref met, 12);
            buttons = Sane(buttons); seconds = Sane(seconds); stay = Sane(stay); kinds = Math.Clamp(kinds, 1, Place.MaxKinds); stir = Math.Clamp(stir, 0, Economy.StirMax);
            for (int i = 0; i < 12; i++) { inStand[i] = Math.Clamp(inStand[i], 0, Economy.Goal * 10); ever[i] = Math.Max(ever[i], inStand[i]); vanes[i] = Math.Clamp(vanes[i], 0, Economy.VaneMax); }
            if (frogs.Count > Place.MaxFrogs) frogs.RemoveRange(Place.MaxFrogs, frogs.Count - Place.MaxFrogs);
            for (int i = 0; i < frogs.Count; i++)
            {
                var f = frogs[i] ??= new FrogSave { style = i }; if (string.IsNullOrEmpty(f.name)) f.name = FrogNames[i % FrogNames.Length];
                f.style = Math.Max(0, f.style); f.hop = Math.Clamp(f.hop, 0, Economy.HopMax); f.stack = Math.Clamp(f.stack, 0, Economy.StackMax);
            }
            mates ??= new List<ShooterSave>(); if (mates.Count > Place.MaxMates) mates.RemoveRange(Place.MaxMates, mates.Count - Place.MaxMates);
            me = Fit(me); for (int i = 0; i < mates.Count; i++) mates[i] = Fit(mates[i]);
            calls = Once(calls); stickers = Once(stickers); pets = Math.Max(0, pets); shots = Math.Max(0, shots); misses = Math.Max(0, misses); tutorial = Math.Max(0, tutorial);
            finished &= redCaught; redCaught = finished;                                   // the ending is all or nothing: left half way, it starts again at 999,999
            total = finished ? Math.Max(total, Economy.Goal) : Math.Clamp(total, 0, Economy.Goal - 1);
            return true;
        }
        static double Sane(double v) => v > 0 && v < 1e15 ? v : v >= 1e15 ? 1e15 : 0;         // NaN is neither
        static ShooterSave Fit(ShooterSave s)
        {
            s ??= new ShooterSave(); s.rate = Math.Clamp(s.rate, 0, Economy.RateMax); s.burst = Math.Clamp(s.burst, 0, Economy.BurstMax);
            s.boots = Math.Clamp(s.boots, 0, Economy.BootsMax); s.crank = Math.Clamp(s.crank, 0, Economy.CrankMax); return s;
        }
        static List<int> Once(List<int> list) { var kept = new List<int>(); if (list != null) foreach (int i in list) if (i >= 0 && i < 64 && !kept.Contains(i)) kept.Add(i); return kept; }
    }
}
