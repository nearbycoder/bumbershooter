using UnityEngine;

namespace Bumbershooter
{
    public sealed partial class PlaceBuilder
    {
        /// <summary>The Eye: cloud water, a ring of cloud, and bits of Mizzle that never came down.</summary>
        void Eye()
        {
            Drift("door", -11, 1.1f, 33, 165, 1.5f, .35f); Drift("stairs", 15.5f, .6f, 31, 205, 1.7f, .3f); Drift("island_1", -27, 11, 52, 160, 2.6f, 1.2f); Drift("island_0", 27, 14, 60, 190, 2.8f, 1.3f);
            Lit(Prop("lamppost", -15.4f, 19, 140, 1.15f), 2.1f, "FFD08A", .5f); Lit(Prop("lamppost", 17, 41, 230, 1.15f), 2.1f, "FFD08A", .5f); Drift("clock_floating", -20, 4.2f, 31, 140, 1.7f, .6f); Drift("bath_floating", 18, 5.4f, 22, 225, 1.5f, .5f); Drift("piano", 22.5f, 2.2f, 38, 215, 1.6f, .5f);
            Drift("bed", -21, 8.6f, 25, 130, 1.5f, .7f); Drift("teatable", -15.8f, .35f, 12.5f, 120, 1.15f, .12f); Drift("bicycle", 9, 17, 58, 250, 2.2f, 1); Drift("roof_1", -42, 21, 74, 160, 1.3f, 1.6f); Drift("roof_3", 46, 25, 70, 215, 1.3f, 1.6f); Drift("phonebox_top", 5, 6, 66, 190, 1.7f, .9f); Boat("boat_row", 16, 13, 250, 1.1f);
            // behind you
            Drift("island_0", -22, 9, -36, 30, 2.4f, 1.2f); Drift("townhall", 26, 16, -62, 330, 1.2f, 1.8f); Drift("stairs", -15, 1, -14, 40, 1.5f, .4f); Drift("bed", 17, 5, -16, 320, 1.5f, .6f); Drift("door", 3, 2, -24, 5, 1.5f, .5f); Drift("bath_floating", -27, 5, -4, 80, 1.5f, .6f); Drift("clock_floating", 29, 7, -6, 280, 1.7f, .6f); Drift("chimney_2", 34, 11, 14, 260, 1.5f, .8f); Drift("roof_0", -44, 17, 8, 90, 1.25f, 1.3f); Lit(Prop("lamppost", 14.5f, -7, 300, 1.15f), 2.1f, "FFD08A", .5f);
            // clouds you could sit on: near ones low and small, then bigger and bigger towards the wall
            for (int i = 0; i < 64; i++)
            {
                float ring = i < 14 ? Rnd(27, 40) : i < 34 ? Rnd(48, 72) : Rnd(84, 108), a = i * 137.5f + Rnd(-9, 9), x = Mathf.Sin(a * Mathf.Deg2Rad) * ring, z = Mathf.Cos(a * Mathf.Deg2Rad) * ring; if (i < 34 && Mathf.Abs(x) < 13 && z > 0) continue;
                Prop("cloud_" + (i < 14 ? 2 + rng.Next(3) : rng.Next(5)), x, z, a + 180 + Rnd(-30, 30), i < 14 ? Rnd(.8f, 1.3f) : i < 34 ? Rnd(1.3f, 2.2f) : Rnd(2.6f, 4.6f), -.25f);
            }
            for (int i = 0; i < 16; i++) { float a = i * 137.5f + 40, r = Rnd(45, 90); Drift("cloud_" + (2 + rng.Next(3)), Mathf.Sin(a * Mathf.Deg2Rad) * r, Rnd(12, 34), Mathf.Cos(a * Mathf.Deg2Rad) * r, a, Rnd(1.2f, 2.4f), 1.5f); }
            // light pouring down the middle
            for (int i = 0; i < 11; i++) { float a = i * 137.5f * Mathf.Deg2Rad, r = Rnd(26, 64); var foot = new Vector3(Mathf.Sin(a) * r, 0, Mathf.Cos(a) * r); var c = Hex(i % 3 == 0 ? "FFC6B8" : "FFE3A6").linear; c.a = Rnd(.10f, .2f); rays.Shaft(foot * .35f + Vector3.up * 88, foot, Rnd(2, 5), Rnd(6, 13), c); }
        }
    }
}
