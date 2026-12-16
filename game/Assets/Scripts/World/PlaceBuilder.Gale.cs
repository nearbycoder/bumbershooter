using UnityEngine;

namespace Bumbershooter
{
    public sealed partial class PlaceBuilder
    {
        /// <summary>Gale Point: sea flats in a storm. The pier runs out on the left, the ferry lies on its side on the right, the lighthouse does its best.</summary>
        void Gale()
        {
            Lit(Prop("pier", -24, 37, 76, 1.15f), 2.2f, "FFB86A", .3f); Lit(Prop("ferry", 29, 56, 196, 1.35f), 1.6f, "FFC56A", .12f); Prop("mast", -5, 54, 170, 1.3f);
            Prop("hut_0", 19.5f, 19.5f, 238, 1.05f); Prop("hut_2", 23, 27.5f, 240, 1.05f); Prop("hut_1", 25.5f, 36, 232, 1.05f); Prop("hut_3", -20.5f, 14, 112, 1.05f); Prop("icecream_kiosk", 17.6f, 11, 250, 1.1f);
            Prop("windsock", -15.6f, 21, 160, 1.25f); Prop("windsock", 16.2f, 32, 200, 1.25f); Prop("windsock", 9, 63, 180, 1.4f); Prop("windbreak", -17, 8.5f, 110, 1.1f); Prop("windbreak", 16.8f, 24.5f, 236); Prop("windbreak", -18, 31, 140, 1.1f);
            Prop("groyne", 12, 38, 120, 1.2f); Prop("groyne", -11, 41, 62, 1.2f); Prop("rope_posts", 15.8f, 15.5f, 250); Prop("rope_posts", -15.8f, 26.5f, 80); Prop("deckchair", -15.2f, 12, 150, 1.15f); Prop("deckchair", -16.6f, 10.8f, 135, 1.15f); Prop("anchor", 15.2f, 7, 220, 1.1f);
            Lit(Boat("buoy", -8.5f, 33, 180, 1.2f, .16f, 9), 1.8f, "FF8A6A", .6f); Lit(Boat("buoy", 7.5f, 45, 160, 1.2f, .18f, 10), 1.8f, "FF8A6A", .6f); Lit(Boat("buoy", -2, 76, 160, 1.6f, .2f, 10), 2.2f, "FF8A6A", .6f);
            Prop("rock_0", -32, 24, 130, 1.5f); Prop("rock_1", 15, 41, 200, 1.3f); Prop("rock_2", 38, 41, 200, 1.5f); Prop("rock_0", 41, 70, 160, 2.2f); Prop("rock_2", -14, 66, 100, 1.6f); Prop("rock_1", -15, 2, 60);
            Prop("seagull", 15, 13.2f, 250, 1.15f, 1.1f); Prop("seagull", -15.4f, 24.2f, 120, 1.15f, .9f); Prop("seagull", -14.9f, 33.8f, 150, 1.1f, .9f);
            // turning round
            Prop("hut_1", -17, -12, 55, 1.05f); Prop("hut_2", -7.5f, -18, 25, 1.05f); Prop("hut_0", 3, -20, 358, 1.05f); Prop("hut_3", 13, -17, 330, 1.05f); Prop("windbreak", 20, -7, 290, 1.1f); Prop("windsock", -13, -5, 60, 1.25f); Prop("groyne", -24, 0, 170, 1.1f); Prop("rock_2", 25, -18, 300, 1.4f); Prop("rock_0", -30, -20, 60, 1.6f); Prop("deckchair", 14, -6, 300, 1.15f); Lit(Boat("buoy", 34, 4, 250, 1.3f, .16f, 9), 1.8f, "FF8A6A", .6f); Prop("mast", 40, -12, 260, 1.2f);
            // cliffs, the lighthouse, hills of sea mist
            var light = Prop("cliff_1", 76, 118, 208, 1.5f); Prop("cliff_0", -92, 112, 146, 1.5f); Prop("cliff_0", -120, -20, 80, 1.5f); Prop("cliff_1", 60, -118, 330, 1.4f); Prop("cliff_0", 126, -10, 275, 1.4f); Prop("cliff_0", -50, -120, 20, 1.5f);
            Ridge(250, -180, 180, 26, 1.1f, .4f, "5C6A8E", "7A86A4", 12); if (light) Beam(light);
        }

        /// <summary>Two arms of light going round the lighthouse on the cliff.</summary>
        void Beam(Transform cliff)
        {
            var at = cliff.position + Vector3.up * 30; foreach (var r in cliff.GetComponentsInChildren<MeshRenderer>()) if (r.name.StartsWith("glow") || r.name.StartsWith("lamp")) at = r.bounds.center;
            var a = new AirMesh(); foreach (float s in new[] { 1f, -1f }) a.Strip(new[] { new Vector3(0, .9f, 0), new Vector3(0, 5, s * 60), new Vector3(0, 11, s * 150) }, new[] { new Vector3(0, -.9f, 0), new Vector3(0, -5, s * 60), new Vector3(0, -11, s * 150) }, k => new Color(1, .86f, .62f, .55f * (1 - k) * (1 - k)));
            var m = a.Done("beam"); made.Add(m); var t = Static("beam", m, beam); t.localPosition = at; Add(t, Move.Beam, 34); Halo(at.x, at.y, at.z, 9, "FFD9A0", .8f);
        }
    }
}
