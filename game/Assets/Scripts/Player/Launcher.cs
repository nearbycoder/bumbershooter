namespace Bumbershooter
{
    /// <summary>The Wellington, in your hands: fire, recoil, crank, boots going in. CONTRACT (owner: gameplay agent).</summary>
    public sealed class Launcher
    {
        public bool Hidden;                                    // ceremony, finale
        /// <summary>0..1 crank progress, 1 = loaded. The HUD reticle shows it.</summary>
        public float Loaded { get; private set; } = 1;
        public int InBarrels { get; private set; } = 2;
        public void Tick(float dt) { }
    }
}
