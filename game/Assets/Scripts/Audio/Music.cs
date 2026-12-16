namespace Bumbershooter
{
    /// <summary>Layered music per place plus the rain bed. CONTRACT (owner: audio agent).</summary>
    public static class Music
    {
        public static float Volume = .8f;
        /// <summary>0 quiet start .. 1 sky full of brollies: brings layers in.</summary>
        public static float Intensity;
        /// <summary>0..1 how hard it rains, fades the rain bed.</summary>
        public static float Rain = 1;
        public static void Init() { }
        public static void Tick(float dt) { }
        public static void SetPlace(int place) { }
        /// <summary>Softer and filtered while the kit roll is open or Nan is talking.</summary>
        public static void Duck(bool on) { }
        /// <summary>Everything fades to a single held note / silence (999,999).</summary>
        public static void Hush(float seconds) { }
        public static void PlayFinale() { }
        public static void PlayTitle() { }
    }
}
