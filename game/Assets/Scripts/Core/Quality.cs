using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// Three steps: 0 Puddle (phones, weak laptops), 1 Pond, 2 Ocean. Picks one at boot, drops a step by itself when frames run long.
    /// Sets render scale, mirror size, rain count, BrollyField.VisualCapPerSecond, shadows, post. CONTRACT (owner: world agent).
    /// </summary>
    public static class Quality
    {
        public static int Level { get; private set; } = 1;
        public static bool Auto = true;
        public static void Init(Camera cam) { }
        public static void Set(int level) { Level = level; }
    }
}
