using System.Text;
using UnityEngine;

namespace Bumbershooter.Dev
{
    /// <summary>Staging for frogs, Stand and vanes: tools/shot.sh OUT "place=0;do=Dev.FrogDev.Rain;wait=4;shot=x".</summary>
    [DefaultExecutionOrder(100)]
    public sealed class FrogDev : MonoBehaviour
    {
        Vector3 eye, look; int follow = -1; float side;
        /// <summary>A camera that trots along beside the first frog (or the third).</summary>
        public static void Follow() { On.follow = 0; On.side = 2.6f; On.eye = default; }
        public static void FollowFar() { On.follow = 0; On.side = 5.5f; On.eye = default; }
        public static void Follow2() { On.follow = 2; On.side = 2.6f; On.eye = default; }
        public static void Unfollow() { On.follow = -1; }
        void LateUpdate()
        {
            if (follow < 0 || follow >= G.Frogs.Count) return; var f = G.Frogs[follow]; var at = f.Drawn; at.y = .3f + at.y * .35f;
            var want = at + new Vector3(-.45f, .28f, -1).normalized * side; bool cut = eye == default; eye = cut ? want : Vector3.Lerp(eye, want, Clock.Ease(7)); look = cut ? at : Vector3.Lerp(look, at, Clock.Ease(9));
            G.Cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look + Vector3.up * .15f - eye)); G.Cam.fieldOfView = 42;
        }

        static FrogDev on; float perSecond = 1.2f, owed; static readonly int[] ids = new int[1];
        static FrogDev On => on ? on : on = new GameObject("FrogDev").AddComponent<FrogDev>();
        static Game G => Game.I;

        /// <summary>Folds brollies out of the sky by itself, so frogs have work without anybody shooting.</summary>
        public static void Rain() { On.perSecond = 1.2f; }
        public static void Pour() { On.perSecond = 8; }
        public static void Flood() { On.perSecond = 60; }
        public static void Dry() { On.perSecond = 0; }
        void Update()
        {
            for (owed += perSecond * Clock.Dt; owed >= 1; owed--)
            {
                var dir = new Vector3(Random.Range(-.75f, .75f), Random.Range(.18f, .75f), 1).normalized;
                if (G.Sky.Aim(G.Player.Eye, dir, 14, 1, ids) > 0) G.Sky.Hit(ids[0], dir * .2f, true);
            }
        }

        public static void Met() { for (int i = 0; i < 12; i++) G.P.met[i] = true; }
        public static void Press() { if (G.Player.Holding >= 0) { G.Frogs.PopIn(); return; } if (!G.Frogs.Interact(G.Player.Eye, (Vector3.up * .3f + G.Frogs[0].Drawn - G.Player.Eye).normalized)) G.Stand.Interact(G.Player.Eye, G.Player.Aim); }
        public static void Pet() { G.Frogs[0].Stroke(); }
        public static void Ring() => G.Stand.Ring();
        public static void AutoBell() { G.P.autoBell = true; }
        public static void Bank() { for (int i = 0; i < 12; i++) { int k = i % G.P.kinds; G.Stand.Throw(k, 1, Layout.Stand + new Vector3(Random.Range(-4, 4f), .5f, Random.Range(2, 6f))); } }
        public static void Heap() { for (int k = 0; k < G.P.kinds; k++) G.P.Bank(k, 60); }
        public static void Thousands() { for (int k = 0; k < G.P.kinds; k++) G.P.Bank(k, 4321); }
        public static void NewFrog() { G.P.buttons += 1e6; G.P.Buy(new Purchase(BuyType.NewFrog)); }
        public static void Hop() { G.P.buttons += 1e7; G.P.Buy(new Purchase(BuyType.FrogHop, 0)); }
        public static void Vane() { G.P.buttons += 1e7; if (!G.P.Buy(new Purchase(BuyType.NewVane))) G.P.Buy(new Purchase(BuyType.VaneUp, 0)); }
        static void Level(int hop, int stack, bool knack) { foreach (var f in G.P.frogs) { f.hop = hop; f.stack = stack; f.knack = knack; } }
        public static void Slow() => Level(0, 9, false); public static void Level3() => Level(3, 4, true); public static void Level5() => Level(5, 6, true); public static void Level8() => Level(8, 8, true); public static void Level11() => Level(11, 9, true); public static void Level12() => Level(12, 9, true); public static void Level17() => Level(17, 9, true);
        public static void Sonic() { foreach (var f in G.P.frogs) { f.hop = 10; f.stack = 5; f.knack = true; } Hop(); }
        public static void Names() { string[] n = { "Prince", "Disco", "Tiny", "Boing", "Nan" }; for (int i = 0; i < G.P.frogs.Count && i < n.Length; i++) G.P.frogs[i].name = n[i]; G.Frogs.Sync(); }
        public static void Red() { Frogs.Watch = Frogs.Watch == null ? new Vector3(-9, 13, 26) : new Vector3(16, 11, 22); }
        public static void Hold() { Game.I.Paused = !Game.I.Paused; }
        public static void Tilt() => All(1);
        public static void Yawn() => All(2);
        public static void Croak() => All(3);
        public static void EyeLick() => All(4);
        public static void Nap() => All(7);
        static void All(int act) { for (int i = 0; i < G.Frogs.Count; i++) G.Frogs[i].Do(act); }

        /// <summary>Prints how the frog and stand models are put together.</summary>
        public static void Dump() { var s = new StringBuilder("[FrogDev]\n"); Walk(s, G.Frogs.Body(0), 0); var st = GameObject.Find("stand"); if (st) Walk(s, st.transform, 0); Debug.Log(s); }
        static void Walk(StringBuilder s, Transform t, int depth)
        {
            var f = t.GetComponent<MeshFilter>(); s.Append(' ', depth * 2).Append(t.name).Append("  p").Append(t.localPosition.ToString("F3")).Append(" r").Append(t.localEulerAngles.ToString("F1")).Append(" s").Append(t.localScale.ToString("F2"));
            if (f && f.sharedMesh) s.Append("  mesh ").Append(f.sharedMesh.bounds.center.ToString("F3")).Append(" ext ").Append(f.sharedMesh.bounds.extents.ToString("F3")).Append(' ').Append(f.sharedMesh.vertexCount).Append('v'); s.Append('\n');
            for (int i = 0; i < t.childCount; i++) Walk(s, t.GetChild(i), depth + 1);
        }
    }
}
