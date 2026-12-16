using UnityEngine;

namespace Bumbershooter
{
    /// <summary>Where everything stands, in metres. Water is y = 0, the player starts at the origin facing +Z.</summary>
    public static class Layout
    {
        public const float EyeHeight = 1.6f;
        public const float WalkRadius = 24;                       // a swell pushes you back beyond this
        public static readonly Vector3 Stand = new Vector3(2.6f, 0, 4.2f);
        /// <summary>Frogs rest on lily pads to the right of the Stand, in two shallow arcs.</summary>
        public static Vector3 FrogRest(int i) => new Vector3(4.6f + (i % 6) * 1.25f, 0, 4.4f + (i % 6) * .28f + (i / 6) * 1.35f);
        /// <summary>Mates stand on their own perch (barrel, crate, tub, step ladder, bollard) to the left.</summary>
        public static Vector3 MateSpot(int i) => new Vector3(-3.6f - i * 1.9f, 0, 5.2f + (i % 2) * 1.5f - i * .25f);
        /// <summary>One weathervane per kind owned, in two rows behind the crew, against the sky.</summary>
        public static Vector3 VaneSpot(int i) => new Vector3(-5.5f - (i % 6) * 1.7f, 0, 12f + (i / 6) * 2.4f - (i % 6) * .35f);
        public const float PerchHeight = .55f;
        /// <summary>Brollies cross this box, left to right with the wind. Landing spots fall in front of the player.</summary>
        public const float SkyHalfWidth = 85, SkyNear = 14, SkyFar = 62, SkyLow = 7, SkyHigh = 30;
    }

    public static class Cast
    {
        public static readonly string[] Mates = { "Dot", "Barnaby", "Mrs Plum", "Ozzie", "The Captain" };
        public const int Red = 12, Own = 13;                      // extra brolly looks after the twelve kinds
        public const int FrogStyles = 12;
    }
}
