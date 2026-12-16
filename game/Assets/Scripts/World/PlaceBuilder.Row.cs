using UnityEngine;

namespace Bumbershooter
{
    public sealed partial class PlaceBuilder
    {
        /// <summary>Chimney Row: a drowned street at dusk, terraces left and right, the town hall at the end of it, every window lit.</summary>
        void Row()
        {
            // the street, closing in towards the clock
            int[] left = { 3, 0, 1, 2, 4, 1, 0 }, right = { 2, 4, 0, 3, 1, 0, 2 }; float z = -2;
            for (int i = 0; i < 7; i++) { float x = 22.5f - i * .8f; Terrace(left[i], -x - Rnd(0, 1.6f), z + Rnd(-.6f, .6f), 90 + Rnd(-7, 7)); Terrace(right[i], x + Rnd(0, 1.6f), z + 3.5f + Rnd(-.6f, .6f), 270 + Rnd(-7, 7)); z += 10.4f; }
            Prop("townhall", 8.5f, 76, 186, 1.45f); Terrace(2, -7, 80, 172); Terrace(3, 23, 79, 200); Terrace(1, -18, 76, 150);
            // behind the rows, higher roofs
            for (int i = 0; i < 6; i++) { Terrace(rng.Next(5), -36 - Rnd(0, 6), 4 + i * 13, 90 + Rnd(-20, 20), 1.15f, Rnd(1.2f, 2.8f)); Terrace(rng.Next(5), 36 + Rnd(0, 6), 8 + i * 13, 270 + Rnd(-20, 20), 1.15f, Rnd(1.2f, 2.8f)); }
            // lamps down both sides, bunting between them
            for (int i = 0; i < 6; i++) { float q = 9 + i * 11; Lit(Prop("lamppost", -15.6f, q, 100, 1.12f), 1.9f, "FFB45E", .6f); Lit(Prop("lamppost", 15.6f, q + 4, 260, 1.12f), 1.9f, "FFB45E", .6f); if (i % 2 == 0) { Prop("bunting", -15.6f, q + 5.5f, 90, 1.65f, 3.5f); Prop("bunting", 15.6f, q + 9.5f, 270, 1.65f, 3.5f); } }
            Prop("washing_1", -18.6f, 27, 128, 1.05f); Prop("washing_0", 18.4f, 31.5f, 236, 1.1f); Prop("washing_1", 20, 52, 220); Prop("bus_top", 18.2f, 20, 196, 1.15f); Lit(Prop("phonebox_top", 16.2f, 11.2f, 235, 1.1f), 1.2f, "FFD58A", .35f); Prop("postbox_top", -14.7f, 13.5f, 140, 1.15f);
            Prop("sign_0", -16.2f, 19.5f, 120, 1.1f); Prop("sign_1", 16.4f, 26, 240, 1.1f); Prop("sign_2", -16, 35, 120, 1.1f); Lit(Boat("boat_row", -16.6f, 23.5f, 40, 1.1f), .9f, "FFC56A", .45f); Boat("bathtub", 5.5f, 34, 215, 1.1f); Boat("bathtub", -9, 47, 160); Lit(Boat("boat_row", 10, 44, 250), .9f, "FFC56A", .45f);
            Prop("weathercock", -23, 18, 130, 1, 7.6f); Prop("chimney_1", -15.8f, 41, 90); Prop("chimney_3", 16, 40, 250); Prop("chimney_2", 15.2f, 62, 220, 1.2f); Prop("chimney_0", -14.8f, 58, 120, 1.1f);
            // turning round: the street goes on, then a square
            Terrace(1, -21, -13, 70); Terrace(2, 22, -11, 290); Terrace(0, -15, -25, 30); Terrace(4, 16, -24, 330); Terrace(3, 1, -31, 2); Terrace(2, -30, -24, 50, 1.1f, 1.5f); Terrace(1, 31, -22, 310, 1.1f, 1.5f); Prop("chimney_0", -8, -16, 20); Prop("chimney_1", 10, -15, 340); Prop("washing_0", 2, -20, 5, 1.1f); Lit(Prop("lamppost", -13, -6, 60, 1.12f), 1.9f, "FFB45E", .6f); Lit(Prop("lamppost", 13.5f, -5, 300, 1.12f), 1.9f, "FFB45E", .6f); Boat("boat_row", -5, -11, 70); Prop("bus_top", 12, -18, 60);
            // the rest of the town, all the way round
            for (int i = 0; i < 9; i++) { float a = i * 40 + 12, r = 118 + i % 2 * 14; Prop("roofs_far", Mathf.Sin(a * Mathf.Deg2Rad) * r, Mathf.Cos(a * Mathf.Deg2Rad) * r, a + 180, 1.5f); }
            Ridge(210, -180, 180, 22, 1.6f, .5f, "5F5C9C", "7C74B0", 5);
            foreach (var p in new[] { new Vector3(-20, 8.8f, 8), new Vector3(21, 8.6f, 33), new Vector3(-19.5f, 8.8f, 50), new Vector3(20, 8.5f, 12), new Vector3(-36, 11, 30), new Vector3(38, 11, 48), new Vector3(2, 9, -30), new Vector3(-9, 9, 81) }) Smoke(p.x, p.y, p.z, Rnd(6, 10), .55f);
            for (int i = 0; i < 6; i++) Prop("pigeon", 17.6f + i * .4f, 20.5f + i * .5f, Rnd(0, 360), 1.1f, 2.1f);
        }

        void Terrace(int i, float x, float z, float yaw, float scale = 1, float lift = 0) => Prop("roof_" + i, x, z, yaw, scale * Rnd(.97f, 1.08f), lift - .15f);
    }
}
