using UnityEngine;

namespace Bumbershooter
{
    /// <summary>The water as an allotment: one fallen brolly to a plot, never on the Stand, the crew, the frogs or your toes.</summary>
    public sealed class BrollyPlots
    {
        const float Plot = .95f; const int Side = 112;        // covers 53 m every way
        readonly bool[] taken = new bool[Side * Side], blocked = new bool[Side * Side]; static Vector2Int[] spiral;

        /// <summary>What stands in each place, as (x, z, radius, height): brollies fly over the tall ones and land on none of them.</summary>
        public static readonly Vector4[][] Things =
        {
            new Vector4[] { new(26, 45, 8, 18), new(-26, 43, 9, 7), new(-7, 37, 4.5f, 0), new(-18.6f, 21.5f, 5, 10), new(20.5f, 19, 5, 10), new(37, 42, 7, 13), new(-39, 49, 7, 13), new(16.5f, 29, 2.5f, 0), new(16.2f, 38, 1.5f, 0), new(-14.6f, 16.5f, 1.2f, 0), new(4, 47, 2, 0), new(-14, 50, 2, 0), new(-15.5f, 28, 1.5f, 0), new(15.2f, 22.5f, 1.5f, 0) },
            new Vector4[] { new(8.5f, 76, 9, 25), new(5.5f, 34, 2, 0), new(-9, 47, 2, 0), new(10, 44, 3, 0) },
            new Vector4[] { new(-24, 37, 10, 9), new(29, 56, 13, 16), new(-5, 54, 3, 13), new(19.5f, 19.5f, 4, 7), new(24, 32, 5, 7), new(-20.5f, 14, 4, 7), new(12, 38, 3.5f, 0), new(-11, 41, 3.5f, 0), new(-8.5f, 33, 1.8f, 0), new(7.5f, 45, 1.8f, 0), new(15, 41, 3, 0), new(16, 28, 2.5f, 0), new(17.6f, 11, 3, 0), new(-15.6f, 21, 1.2f, 0), new(-16.5f, 10, 3, 0), new(-18, 31, 3, 0) },
            new Vector4[] { new(-11, 33, 2, 0), new(15.5f, 31, 3.5f, 0), new(-20, 31, 2, 0), new(22.5f, 38, 2.5f, 0), new(18, 22, 2, 0), new(-15.4f, 19, 1.2f, 0), new(17, 41, 1.2f, 0), new(-15.8f, 12.5f, 2, 0), new(16, 13, 2.5f, 0), new(-15, -14, 3.5f, 0), new(3, -24, 2, 0), new(17, -16, 2.5f, 0), new(-27, -4, 2.5f, 0) },
        };
        int place;

        public BrollyPlots()
        {
            if (spiral != null) return;
            var l = new System.Collections.Generic.List<Vector2Int>(); for (int y = -12; y <= 12; y++) for (int x = -12; x <= 12; x++) if (x * x + y * y <= 150) l.Add(new Vector2Int(x, y));
            l.Sort((a, b) => a.sqrMagnitude - b.sqrMagnitude); spiral = l.ToArray();
        }

        public void Reset(int newPlace)
        {
            place = newPlace; System.Array.Clear(taken, 0, taken.Length); System.Array.Clear(blocked, 0, blocked.Length);
            Block(Vector3.zero, 4.5f); Block(Layout.Stand, 2.8f); Block(Layout.Stand * .5f, 2);
            for (int i = 0; i < 12; i++) { Block(Layout.FrogRest(i), 1.3f); Block(Layout.VaneSpot(i), 1); }
            for (int i = 0; i < 5; i++) Block(Layout.MateSpot(i), 1.5f);
            foreach (var t in Things[place]) Block(new Vector3(t.x, 0, t.y), t.z * .8f + .5f);
        }
        void Block(Vector3 c, float r) { for (int i = 0; i < blocked.Length; i++) if ((Centre(i) - new Vector3(c.x, 0, c.z)).sqrMagnitude < r * r) blocked[i] = true; }
        static Vector3 Centre(int i) => new Vector3((i % Side - Side / 2 + .5f) * Plot, 0, (i / Side - Side / 2 + .5f) * Plot);

        /// <summary>Where a brolly hit up there should come down: under it, kicked on a little, drawn in to between 6 and 45 m from you and on to the open water between the scenery.</summary>
        public Vector3 Find(Vector3 from, Vector3 push, Vector3 player, bool around, out int cell)
        {
            var d = new Vector3(from.x + push.x * 4 - player.x, 0, from.z + push.z * 4 - player.z); if (!around) d.z = Mathf.Max(d.z, Mathf.Abs(d.x) * .35f);
            float far = d.magnitude + .01f, want = Mathf.Max(6, 5 + 42 * Mathf.Pow(Mathf.Clamp01(far / 85), 1.15f) + Random.Range(-4f, 4f)); var p = player + d / far * want;
            if (!around) { float side = place == 1 ? 12.6f : 11 + Mathf.Max(0, p.z) * .45f; p.x = side * (float)System.Math.Tanh(p.x / side); }
            int cx = Mathf.Clamp(Mathf.FloorToInt(p.x / Plot) + Side / 2, 0, Side - 1), cy = Mathf.Clamp(Mathf.FloorToInt(p.z / Plot) + Side / 2, 0, Side - 1);
            for (int k = 0; k < spiral.Length; k++)
            {
                int x = cx + spiral[k].x, y = cy + spiral[k].y; if (x < 0 || y < 0 || x >= Side || y >= Side) continue;
                int i = y * Side + x; if (taken[i] || blocked[i]) continue;
                var c = Centre(i); if ((c - player).sqrMagnitude < 9) continue;
                taken[i] = true; cell = i; return c + new Vector3(Random.Range(-.2f, .2f), 0, Random.Range(-.2f, .2f));
            }
            cell = -1; return new Vector3(p.x, 0, p.z);
        }
        public void Leave(int cell) => taken[cell] = false;
    }
}
