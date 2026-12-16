using System;

namespace Bumbershooter
{
    /// <summary>Things that happened, for anyone who cares (sound, HUD, story, stickers). Raised on the main thread.</summary>
    public static class Events
    {
        public static Action<Purchase> Bought;
        public static Action<Purchase> Refused;                 // tried to buy, too poor or capped
        public static Action<int, int> Banked;                  // kind, count (count = bundles included)
        public static Action<double> CashedIn;                  // buttons gained
        public static Action<int> FirstOfKind;                  // a kind reached your hand for the first time
        public static Action<int> PlaceChanged;                 // after the new place is built
        public static Action<long> TotalChanged;                // new grand total
        public static Action<int> ShotLanded;                   // brollies folded by one of *your* shots
        public static Action<int> FrogPetted;                   // frog index
        public static Action<int> StickerEarned;                // sticker index
        public static Action<int> CallStarted, CallEnded;       // call index
        public static Action LastOne;                           // 999,999: the sky empties
        public static Action Finished;                          // the ending has played

        /// <summary>Domain reload is off in the editor, so listeners have to be dropped by hand.</summary>
        public static void Clear()
        {
            Bought = null; Refused = null; Banked = null; CashedIn = null; FirstOfKind = null; PlaceChanged = null; TotalChanged = null;
            ShotLanded = null; FrogPetted = null; StickerEarned = null; CallStarted = null; CallEnded = null; LastOne = null; Finished = null;
        }
    }
}
