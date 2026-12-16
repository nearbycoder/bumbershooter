using UnityEngine;

namespace Bumbershooter
{
    /// <summary>Boots in flight. CONTRACT (owner: shoot agent).</summary>
    public sealed class Boots
    {
        /// <summary>One shot: count boots leave origin around dir, each homing on its own brolly within radius metres of the aim line; the rest fly wide and splash.</summary>
        public void Fire(Vector3 origin, Vector3 dir, float radius, int count, bool mine) { }
        public void Reset() { } public void Tick(float dt) { } public void Draw() { }
    }
}
