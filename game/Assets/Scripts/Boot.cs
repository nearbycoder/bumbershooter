using UnityEngine;

namespace Bumbershooter
{
    /// <summary>The only thing in the scene. Nothing to wire up by hand.</summary>
    public static class Boot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Go() { if (!Game.I) new GameObject("Game").AddComponent<Game>(); }
    }
}
