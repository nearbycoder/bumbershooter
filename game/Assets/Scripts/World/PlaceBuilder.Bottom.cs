using UnityEngine;

namespace Bumbershooter
{
    public sealed partial class PlaceBuilder
    {
        /// <summary>Soggy Bottom: a drowned meadow. Windmill on the right, bridge and low sun on the left, reeds all round, a cow who has seen it all.</summary>
        void Bottom()
        {
            // the postcard
            Prop("windmill", 26, 45, 208, 1.2f); Lit(Prop("bridge", -26, 43, 160, 1.15f), .9f, "FFC56A"); Prop("cow_island", -7, 37, 165, 1.15f);
            Prop("willow_0", -18.6f, 21.5f, 150, 1.25f); Prop("willow_1", 20.5f, 19, 235, 1.2f); Boat("punt", 16.5f, 29, 118, 1.1f); Prop("signpost", -14.6f, 16.5f, 200, 1.1f);
            Prop("alder_0", 35, 39, 190, 1.5f); Prop("alder_2", 39, 45, 80, 1.6f); Prop("alder_1", -37, 47, 150, 1.5f); Prop("alder_0", -41, 51, 20, 1.4f); Prop("scarecrow", 16.2f, 38, 170, 1.1f); Prop("haystack", 9, 56, 190, 1.2f); Prop("haystack", 15, 61, 80);
            Prop("cottage_far", -4, 82, 170, 1.5f); Prop("alder_2", -13, 84, 0, 1.8f); Prop("alder_0", 5, 86, 0, 1.7f); Prop("gate", -14, 50, 170, 1.1f); Prop("gate", -21, 61, 150, 1.1f); Prop("stile", 4, 47, 172, 1.1f);
            Prop("stone_2", -15.5f, 28, 200, 1.2f); Prop("stone_0", 15.2f, 22.5f, 60); Prop("stone_1", -14.8f, 10, 100);
            // turning round
            Prop("oak_drowned", 24, -13, 300, 1.15f); Prop("alder_1", 31, -3, 270, 1.4f); Prop("alder_2", 35, 7, 250, 1.5f); Prop("haystack", 29, -24, 320, 1.1f); Prop("gate", 12, -17, 330, 1.1f); Prop("stile", -8, -18, 20, 1.1f);
            Prop("willow_0", -24, -14, 60, 1.2f); Prop("willow_1", -31, 2, 90, 1.2f); Prop("alder_0", -38, 14, 90, 1.5f); Prop("alder_1", -15, -33, 10, 1.4f); Prop("cottage_far", 8, -52, 5, 1.3f); Prop("alder_2", 18, -50, 0, 1.6f); Prop("stone_2", 14, -9, 320, .9f); Prop("stone_0", -14, -7, 40, 1.1f);
            for (int i = 0; i < 9; i++) Prop("alder_" + rng.Next(3), Rnd(-60, 60) + (i % 2 == 0 ? 70 : -70), Rnd(-60, 90), Rnd(0, 360), Rnd(1.5f, 2.1f));
            // reeds: thick at the sides, thin belts further out, so the middle opens like a stage
            const string gold = "reeds_0 reeds_1 reeds_2", green = "rushes_0 rushes_1 rushes_2";
            Bed(gold + " rushes_0", -19.5f, 13, 5, 8, 230, .95f, 1.5f, 1.15f); Bed(gold + " cattail cattail rushes_1", 20, 12.5f, 5.6f, 8, 240, .95f, 1.45f, 1.1f); Bed(gold, -22, 29, 6, 4, 130, 1, 1.5f, 1.1f); Bed(green + " reeds_1 cattail", 24, 28, 7, 5, 140, .9f, 1.4f);
            Bed(gold + " rushes_2", 3, -11, 14, 5, 240, .9f, 1.4f); Bed(green + " cattail", -21, -6, 6, 8, 170, .9f, 1.4f); Bed(gold + " cattail", 24, -5, 7, 8, 190, .9f, 1.4f); Bed(green, -2, 33.5f, 10, 2.2f, 60, .7f, 1.1f); Bed(green + " reeds_0", 3, 45, 17, 4, 130, 1, 1.5f);
            for (int i = 0; i < 14; i++) { float a = i / 14f * Mathf.PI * 2 + Rnd(-.15f, .15f), r = Rnd(48, 74); Bed(gold + " " + green, Mathf.Sin(a) * r, Mathf.Cos(a) * r, Rnd(8, 15), Rnd(3, 6), 70, 1.3f, 2.1f); }
            foreach (var p in new[] { new Vector2(-15.4f, 6.5f), new Vector2(16, 8.5f), new Vector2(15.8f, 3), new Vector2(-16.5f, 1), new Vector2(17.5f, 33), new Vector2(-15, 31.5f), new Vector2(7, 30.5f), new Vector2(-7, -8), new Vector2(9, -6.5f), new Vector2(-2, 41) }) Prop("lily_patch", p.x, p.y, Rnd(0, 360), Rnd(.9f, 1.35f));
            // the land, going up into the weather
            Prop("hill_far_0", -78, 128, 150, 1.1f); Prop("hill_far_1", 74, 132, 205, 1.2f); Prop("hill_far_1", 10, 172, 180, 1.3f); Prop("hill_far_0", 130, 10, 270, 1.2f); Prop("hill_far_1", -140, -10, 90, 1.2f); Prop("hill_far_0", -50, -135, 20, 1.2f); Prop("hill_far_1", 70, -120, 330, 1.3f);
            Ridge(230, -180, 180, 24, 1, .35f, "7FA0A0", "9DB8A8", 3); Ridge(330, -180, 180, 46, .7f, .25f, "8CA4C0", "A6B8CE", 8);
            foreach (var c in new[] { new Vector3(-6.2f, 11.2f, 80), new Vector3(5.5f, 9.8f, -51) }) Smoke(c.x, c.y, c.z, 9, .5f);
        }
    }
}
