using UnityEngine;

namespace Bumbershooter
{
    /// <summary>Every umbrella in the sky and in the mud. CONTRACT (owner: gameplay agent).</summary>
    public sealed class BrollyField
    {
        /// <summary>Most umbrellas released a second; supply above this is bundled (see Mult). Set by Quality.</summary>
        public static float VisualCapPerSecond = 60;
        public int Flying { get; private set; }
        public int Landed { get; private set; }
        public int Mult { get; private set; } = 1;
        public void Reset() { }
        public void Tick(float dt) { }
        public void Draw() { }
        /// <summary>Last-one moment and finale: everything in the sky sails away, nothing new arrives.</summary>
        public bool Emptying { get; set; }
    }
}
