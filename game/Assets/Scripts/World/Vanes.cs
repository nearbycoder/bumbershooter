using System.Collections.Generic;
using UnityEngine;

namespace Bumbershooter
{
    /// <summary>One weathervane for every kind of brolly you have called, spinning faster the harder its wind blows.</summary>
    public sealed class Vanes
    {
        sealed class Vane { public Transform Root; public Joint Arrow; public float Angle, Boost, Rise; public Jelly Hop, Lean; public Vector3 At; }
        readonly List<Vane> list = new List<Vane>(); int place = -1; Profile builtFor;
        static Game G => Game.I;

        public Vanes() => Events.Bought += p => { if (p.Type == BuyType.VaneUp && p.Index < list.Count) Cheer(list[p.Index], p.Index); };

        public void Rebuild()
        {
            if (builtFor != G.P || place != G.P.place) { foreach (var v in list) Object.Destroy(v.Root.gameObject); list.Clear(); builtFor = G.P; place = G.P.place; while (list.Count < G.P.kinds) Add(1); }
        }

        static float Yaw(int k) => 160 + k * 67 % 45;                // the letters face you, none quite straight

        void Add(float risen)
        {
            int k = list.Count; var at = Layout.VaneSpot(k); var v = new Vane { At = at, Root = Models.Spawn("vane", null, at, Yaw(k)), Rise = risen }; v.Arrow = new Joint(v.Root, "arrow"); v.Angle = k * 47;
            var tint = BrollyLook.Tint(k); Models.Tint(v.Root, tint, tint, tint); Herd.Take(v.Root, wades: true); list.Add(v);
            if (risen < 1) { Fx.Splash(at, 2); G.Place.Ripple(at, 1); Cheer(v, k); }
        }

        static void Cheer(Vane v, int kind) { v.Hop.V += 9; v.Boost = 1; v.Lean.V += 60; Fx.Ring(v.At + Vector3.up * .1f, 1.6f, BrollyLook.Tint(kind)); Fx.Puff(v.At + Vector3.up * 3.2f, Vector3.up * 2, BrollyLook.Tint(kind), 1, 10); Sfx.At("button", v.At, .8f, 1 + kind * .04f); }

        public void Tick(float dt)
        {
            while (list.Count < G.P.kinds) Add(0);
            float gust = (.7f + G.Place.Gust * .6f) * (float)Economy.Puff(G.P.puff);
            for (int i = 0; i < list.Count; i++)
            {
                var v = list[i]; v.Rise = Mathf.MoveTowards(v.Rise, 1, dt * 1.4f); v.Boost = Mathf.Max(0, v.Boost - dt * .9f); v.Hop.Step(0, 120, 7, dt); v.Lean.Step(0, 70, 5, dt);
                float speed = Mathf.Min(1500, 34 * Mathf.Pow(1.5f, G.P.vanes[i])) * gust + 1300 * v.Boost * v.Boost; v.Angle = Mathf.Repeat(v.Angle + speed * dt * (i % 2 == 0 ? 1 : -1), 360);
                float up = 1 - Mathf.Pow(1 - v.Rise, 3); v.Root.position = v.At + Vector3.up * (Mathf.Max(-.1f, v.Hop.X) + (up - 1) * 3.6f); float shake = speed * .0016f;
                v.Root.rotation = Quaternion.Euler(Mathf.Sin(Clock.Now * 31 + i) * shake, Yaw(i), v.Lean.X + Mathf.Sin(Clock.Now * 1.3f + i * 2) * 1.5f + Mathf.Cos(Clock.Now * 27 + i) * shake);
                v.Arrow.Turn(0, v.Angle);
            }
        }
    }
}
