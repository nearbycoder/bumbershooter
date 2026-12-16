using System;

namespace Bumbershooter
{
    /// <summary>The round stickers in the ledger. Each has a picture (sticker_i), a name and a test; they listen to Events and stick themselves in.</summary>
    public static class Stickers
    {
        public sealed class Def { public string Id, Name; public Func<Profile, bool> Test; public long Count; }
        public static Def[] All { get; } = Make();

        static Def[] Make()
        {
            var all = new Def[25]; int n = 0;
            for (int k = 0; k < 12; k++) { int kind = k; all[n++] = new Def { Id = Economy.Kinds[k].Id, Name = Economy.Kinds[k].Name, Test = p => p.met[kind] }; }
            void Total(string id, string name, long count) => all[n++] = new Def { Id = id, Name = name, Count = count, Test = p => p.total >= count };
            void Deed(string id, string name, Func<Profile, bool> test = null) => all[n++] = new Def { Id = id, Name = name, Test = test };
            Total("100", "First hundred", 100); Total("1000", "A wet thousand", 1_000); Total("10k", "Ten thousand", 10_000); Total("100k", "Hundred thousand", 100_000);
            Total("million", "All of them", 1_000_000);
            Deed("pet", "Good frog", p => p.pets > 0); Deed("frogs", "Full pond", p => p.frogs.Count >= 12); Deed("crew", "All hands", p => p.mates.Count >= 5);
            Deed("five", "Five in one"); Deed("midair", "Mid-air"); Deed("named", "Named and known"); Deed("red", "That red one");
            Deed("ringout", "Sorry, Nan", _ => Game.I.Calls.RangOut);
            return all;
        }

        public static void Listen()
        {
            Events.TotalChanged += _ => Look(); Events.Bought += _ => Look(); Events.FirstOfKind += k => Give(k); Events.FrogPetted += _ => Give("pet");
            Events.ShotLanded += n => { if (n >= 5) Give("five"); if (n > 0 && Game.I.Player.Floating) Give("midair"); };
        }

        static void Look()
        {   // a jump over several round numbers only shows the biggest
            var p = Game.I.P; int best = -1;
            for (int i = 0; i < All.Length; i++) if (All[i].Count > 0 && All[i].Test(p) && !p.stickers.Contains(i)) { if (best >= 0) p.stickers.Add(best); best = i; }
            if (best >= 0) Give(best); for (int i = 0; i < All.Length; i++) if (All[i].Count == 0 && i >= 12 && All[i].Test != null && All[i].Test(p)) Give(i);
        }

        /// <summary>For the deeds that nobody announces: "named", "red".</summary>
        public static void Give(string id) { for (int i = 0; i < All.Length; i++) if (All[i].Id == id) Give(i); }
        static void Give(int i)
        {
            var p = Game.I.P; if (p.stickers.Contains(i)) return; p.stickers.Add(i); Game.I.Ui.Hud.Sticker(i); Events.StickerEarned?.Invoke(i);
        }
        public static bool Has(int i) => Game.I.P.stickers.Contains(i);
    }
}
