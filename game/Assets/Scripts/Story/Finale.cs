using UnityEngine;

namespace Bumbershooter
{
    /// <summary>The Red One, the silence at 999,999 and the ending. (owner: story)</summary>
    public sealed class Finale
    {
        public bool OwnsCamera => false;
        public void Tick(float dt) { }
        /// <summary>True while the ending holds the camera.</summary>
        public bool PlaceCamera(Transform cam) => false;
    }
}
