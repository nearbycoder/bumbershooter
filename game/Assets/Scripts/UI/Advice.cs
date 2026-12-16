using System;
using System.Collections.Generic;
using UnityEngine;

namespace Bumbershooter
{
    /// <summary>What a friend who can count would buy next: whatever loosens the tightest spot (empty sky, full sky, full mud) for the fewest buttons. Never said, only lit.</summary>
    public static class Advice
    {
        static string saving = "";
        /// <summary>The thing to buy next, or false when it is better to save (or there is nothing). The same head as the pilot's and the pacing simulator's.</summary>
        public static bool Find(out Purchase best)
        {
            var g = Game.I; return Dev.Shopper.Choose(g.P, g.Sky.Lost, g.Sky.Landed * (double)g.Sky.Bundled / Math.Max(.3, g.Ui.Hud.Rate), g.Sky.Bundled, 1, out best, ref saving);
        }
        public static int Tab(BuyType t) => t switch
        {
            BuyType.VaneUp or BuyType.NewVane or BuyType.Stir => Shop.Brollies, BuyType.FrogHop or BuyType.FrogStack or BuyType.FrogKnack or BuyType.NewFrog => Shop.Frogs, BuyType.MoveOn => Shop.Onward, BuyType.AutoBell => -1, _ => Shop.Crew
        };
    }

    /// <summary>The firefly that lives in the kit roll. She sits on whatever is worth buying next, on its tab if that is another page, and lights it up.</summary>
    public sealed class Firefly
    {
        readonly RectTransform sheet, root; readonly RectTransform[] wing = new RectTransform[2]; readonly UnityEngine.UI.Image halo; readonly CanvasGroup group;
        Vector2 at, v; float age, glow; bool placed;

        public Firefly(Transform parent)
        {
            sheet = Kit.Sheet(parent, "firefly"); group = sheet.Group(); group.blocksRaycasts = false; group.alpha = 0; root = Kit.Box(sheet, "glim");
            halo = Kit.Pic(root, "dotsoft", .5f, .5f, 0, -8, 2.6f); halo.color = Kit.C("ffe07a");
            for (int i = 0; i < 2; i++) { wing[i] = Kit.Pic(root, "glim_wing", .5f, .5f, i == 0 ? 8 : -8, 6).rectTransform.Pivot(.06f, .3f); wing[i].localScale = new Vector3(i == 0 ? 1 : -1, 1, 1); }
            Kit.Pic(root, "glim", .5f, .5f, 0, 0);
        }
        /// <summary>Flies to a spot on the sheet (world position); null: puts her lantern out.</summary>
        public void Tick(float dt, Vector3? target)
        {
            age += dt; group.alpha = Mathf.MoveTowards(group.alpha, target.HasValue ? 1 : 0, dt * 5); if (!target.HasValue) { if (group.alpha <= 0) placed = false; return; }
            var to = (Vector2)sheet.InverseTransformPoint(target.Value); if (!placed) { placed = true; at = to + new Vector2(140, 160); v = default; }
            bool calm = Prefs.Calm; var off = to - at; float far = off.magnitude;
            if (!calm) to += new Vector2(Mathf.Sin(age * 2.3f) * 7 + Mathf.Sin(age * 5.1f) * 3, Mathf.Sin(age * 3.1f) * 8) + (far > 90 ? new Vector2(-off.y, off.x) * .35f : default);          // a curve on the way, a hover when there
            for (int i = 0; i < 2; i++) { float h = dt / 2; v += ((to - at) * 60 - v * 13) * h; at += v * h; }
            if (calm) at = to; root.anchoredPosition = at; root.Turn(Mathf.Clamp(-v.x * .03f, -24, 24)); float flap = calm ? 0 : Mathf.Sin(age * 70) * 34;
            wing[0].Turn(flap); wing[1].Turn(-flap); glow = calm ? .34f : .32f + .12f * Mathf.Sin(age * 3.3f); halo.color = halo.color.Fade(glow);
        }
        /// <summary>Somebody took her advice.</summary>
        public void Cheer() { if (!Prefs.Calm) v += new Vector2(UnityEngine.Random.Range(-500f, 500f), 900); }
    }
}
