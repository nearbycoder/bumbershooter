using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// Where everything stands, in metres. Water is y = 0, the player starts at the origin facing +Z.
    /// Seen from there: the Stand and the frogs on the left, the crew and the weathervanes on the right, your hands in front of them,
    /// and the middle left open for the sky and for what falls out of it.
    /// </summary>
    public static class Layout
    {
        public const float EyeHeight = 1.6f;
        public const float WalkRadius = 24;                       // a swell pushes you back beyond this
        public static readonly Vector3 Stand = new Vector3(-3.7f, 0, 5.7f);

        /// <summary>A lily pad for every frog, in the order they join: the first ones sit where you see their faces, the rest fill up the corners.</summary>
        static readonly Vector3[] pads =
        {
            new(-1.5f, 0, 5.0f), new(-5.7f, 0, 6.9f), new(-1.8f, 0, 7.0f), new(-5.6f, 0, 4.3f), new(-3.0f, 0, 8.5f), new(-2.9f, 0, 3.4f),
            new(-7.3f, 0, 5.7f), new(-1.2f, 0, 9.0f), new(-7.4f, 0, 8.4f), new(-4.6f, 0, 10.1f), new(-7.1f, 0, 3.2f), new(-2.5f, 0, 10.7f),
        };
        public static Vector3 FrogRest(int i) => pads[i % pads.Length];

        /// <summary>Mates stand on their own perch (barrel, crate, tub, step ladder, bollard) and flank you, two on the right, one far left, the others at your shoulders.</summary>
        static readonly Vector3[] perches = { new(6.3f, 0, 8.6f), new(-8.8f, 0, 10.6f), new(9.0f, 0, 9.0f), new(-8.6f, 0, 1.2f), new(8.6f, 0, 3.6f) };
        public static Vector3 MateSpot(int i) => perches[i % perches.Length];

        /// <summary>One weathervane per kind owned, in two rows behind the crew, against the sky.</summary>
        public static Vector3 VaneSpot(int i) => new Vector3(4.9f + (i % 6) * 1.75f, 0, 13.4f + (i / 6) * 2.4f - (i % 6) * .35f);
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
