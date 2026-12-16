using UnityEngine;

namespace Bumbershooter
{
    /// <summary>The frogs. CONTRACT (owner: frogs agent).</summary>
    public sealed class Frogs
    {
        /// <summary>Matches the frogs to the profile (new frog, new place, new name).</summary>
        public void Sync() { }
        public void Tick(float dt) { }
        public void Draw() { }
        public Transform Body(int i) => null;
        /// <summary>What Interact would do for someone looking along aim: "Take" (a waiting frog's brollies), "Pet", or null.</summary>
        public string Offer(Vector3 eye, Vector3 aim) => null;
        /// <summary>Does it. True when the press was used.</summary>
        public bool Interact(Vector3 eye, Vector3 aim) => false;
    }
}
