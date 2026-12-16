using UnityEngine;

namespace Bumbershooter
{
    /// <summary>The umbrella stand: bell, flap counter, brollies sticking out of it. CONTRACT (owner: frogs agent).</summary>
    public sealed class Stand
    {
        public Vector3 Mouth => Layout.Stand + Vector3.up * 1.2f;
        public void Rebuild() { }
        public void Tick(float dt) { }
        /// <summary>A brolly (bundle) sails from here into the mouth, then Profile.Bank is called when it drops in.</summary>
        public void Throw(int kind, int count, Vector3 from) { Game.I.P.Bank(kind, count); }
        /// <summary>Rings the bell and cashes in, with the full fountain of buttons. Safe to call with nothing in it. Works from any distance.</summary>
        public void Ring() { Game.I.P.CashIn(); }
        /// <summary>"Ring" when the player is close and looking at it, else null.</summary>
        public string Offer(Vector3 eye, Vector3 aim) => null;
        public bool Interact(Vector3 eye, Vector3 aim) => false;
    }
}
