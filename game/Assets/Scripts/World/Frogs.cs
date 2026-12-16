using UnityEngine;

namespace Bumbershooter
{
    /// <summary>The frogs. CONTRACT (owner: gameplay agent).</summary>
    public sealed class Frogs
    {
        /// <summary>Matches the frogs to the profile (new frog, new place, new name).</summary>
        public void Sync() { }
        public void Tick(float dt) { }
        public void Draw() { }
        public Transform Body(int i) => null;
    }
}
