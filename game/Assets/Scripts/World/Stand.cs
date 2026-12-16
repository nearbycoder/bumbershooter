using UnityEngine;

namespace Bumbershooter
{
    /// <summary>The umbrella stand: bell, flap counter, brollies sticking out of it. CONTRACT (owner: gameplay agent).</summary>
    public sealed class Stand
    {
        public Vector3 Mouth => Layout.Stand + Vector3.up * 1.2f;
        public void Rebuild() { }
        public void Tick(float dt) { }
        /// <summary>Rings the bell and cashes in, with the full fountain of buttons. Safe to call with nothing in it.</summary>
        public void Ring() { Game.I.P.CashIn(); }
    }
}
