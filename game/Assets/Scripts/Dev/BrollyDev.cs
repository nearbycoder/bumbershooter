using UnityEngine;

namespace Bumbershooter.Dev
{
    /// <summary>
    /// Stages umbrellas for the camera: do=Dev.BrollyDev.LineupBelow, LineupSide, HalfBelow, HalfSide, ShutSide, Far, Close0 .. Close13, Strike.
    /// </summary>
    public sealed class BrollyDev : MonoBehaviour
    {
        static BrollyDev i; static BrollyDev I => i ? i : i = new GameObject("BrollyDev").AddComponent<BrollyDev>();
        System.Action<float> act; float age;
        void Update() { age += Clock.Dt; act?.Invoke(age); }
        static void Play(System.Action<float> a) { Game.I.P.kinds = 0; Game.I.Sky.Reset(); Game.I.Ui.Hidden = true; I.act = a; I.age = 0; }
        public static void Off() { I.act = null; }
        /// <summary>Sends the crew and the frogs home, to watch the weather undisturbed.</summary>
        public static void Alone() { var g = Game.I; g.P.mates.Clear(); g.P.frogs.Clear(); g.Crew.Sync(); g.Frogs.Sync(); }

        /// <summary>Moves the capture's free camera (needs a cam= command first).</summary>
        static void Camera(Vector3 at, Quaternion turn)
        {
            const System.Reflection.BindingFlags f = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic;
            typeof(Capture).GetField("freePos", f).SetValue(null, at); typeof(Capture).GetField("freeRot", f).SetValue(null, turn);
        }

        static void One(int k, Vector3 p, Quaternion r, float fold, float flutter = .6f, float size = 1, float flash = 0) => Game.I.Sky.DrawExtra(k, Matrix4x4.TRS(p, r, Vector3.one * size), new Vector4(fold, flash, k * .618f % 1, flutter));
        static float SizeOf(int k) => k < 12 ? Economy.Kinds[k].Size : 1.1f;

        /// <summary>All fourteen in two rows of seven, filling the view of a camera at the origin looking up by pitch.</summary>
        static void Rows(float fold, float pitch, System.Func<int, Quaternion> pose, bool trueSize = true)
        {
            var cam = Game.I.Cam.transform;
            Play(t => { for (int k = 0; k < 14; k++) { var p = cam.TransformPoint(new Vector3((k % 7 - 3) * 2.75f, (k < 7 ? 1 : -1) * 2.35f + .35f, 13.5f)); One(k, p, cam.rotation * pose(k), fold, .6f, trueSize ? SizeOf(k) : 1); } });
        }
        /// <summary>The same fourteen forty metres off: can you still tell them apart?</summary>
        public static void Far() { var cam = Game.I.Cam.transform; Play(t => { for (int k = 0; k < 14; k++) One(k, cam.TransformPoint(new Vector3((k % 7 - 3) * 4.4f, (k < 7 ? 1 : -1) * 2.4f, 40)), cam.rotation * (k % 2 == 0 ? Below(k) : Side(k)), 0, .6f, SizeOf(k)); }); }
        static Quaternion Below(int k) => Quaternion.Euler(48, 0, 6) * Quaternion.Euler(0, k * 31, 0);
        static Quaternion Side(int k) => Quaternion.Euler(16, 0, -8) * Quaternion.Euler(0, 12, 0);
        public static void LineupBelow() => Rows(0, 0, Below);
        public static void LineupSide() => Rows(0, 0, Side);
        public static void HalfBelow() => Rows(.5f, 0, Below);
        public static void HalfSide() => Rows(.5f, 0, Side);
        public static void ShutSide() => Rows(1, 0, Side);
        public static void Opening() { var cam = Game.I.Cam.transform; Play(t => { for (int k = 0; k < 14; k++) One(k, cam.TransformPoint(new Vector3((k % 7 - 3) * 2.75f, (k < 7 ? 1 : -1) * 2.35f + .35f, 13.5f)), cam.rotation * Side(k), k / 13f * 1.6f - .5f); }); }

        static int closeKind; static void Close(int k) { closeKind = k; var cam = Game.I.Cam.transform; Play(t => { One(closeKind, cam.TransformPoint(new Vector3(-1.15f, .1f, 3.1f)), cam.rotation * Below(0), 0); One(closeKind, cam.TransformPoint(new Vector3(1.35f, .25f, 3.3f)), cam.rotation * Quaternion.Euler(-32, 0, -10), 0); One(closeKind, cam.TransformPoint(new Vector3(0.1f, .1f, 3.0f)), cam.rotation * Side(0), 1); }); }
        public static void Close0() => Close(0); public static void Close1() => Close(1); public static void Close2() => Close(2); public static void Close3() => Close(3); public static void Close4() => Close(4); public static void Close5() => Close(5); public static void Close6() => Close(6);
        public static void Close7() => Close(7); public static void Close8() => Close(8); public static void Close9() => Close(9); public static void Close10() => Close(10); public static void Close11() => Close(11); public static void Close12() => Close(12); public static void Close13() => Close(13);

        // ---------------------------------------------------------------- the real thing
        static readonly int[] ids = new int[64];
        /// <summary>Folds whatever is closest to the middle of the view, once.</summary>
        public static void Hit1() => Hit(1, 3); public static void Hit12() => Hit(12, 9);
        static void Hit(int n, float radius) { var c = Game.I.Cam.transform; int k = Game.I.Sky.Aim(c.position, c.forward, radius, n, ids); for (int j = 0; j < k; j++) Game.I.Sky.Hit(ids[j], c.forward * .9f, true); }
        /// <summary>Keeps hitting for as long as the capture runs: about rate a second, anywhere in the sky.</summary>
        public static void Barrage() { float owe = 0; I.act = t => { owe += Clock.Dt * 60; while (owe >= 1) { owe--; if (Game.I.Sky.Crowd(Random.value, out var p, out _)) { var from = Game.I.Player.Eye; int k = Game.I.Sky.Aim(from, (p - from).normalized, 3, 1, ids); if (k > 0) worth += Game.I.Sky.Hit(ids[0], (p - from).normalized, false); } } }; worth = 0; }
        static long worth;
        /// <summary>Pulls everything out of the mud and checks that not one brolly got lost in a bundle (call it a few seconds after Off).</summary>
        public static void Harvest() { long got = 0; int n = 0; while (Game.I.Sky.ClaimNearest(default, out int id, out _)) { got += Game.I.Sky.Take(id).Count; n++; } Debug.Log($"[BrollyDev] [Capture] hit {worth}, picked {got} in {n} pulls"); }
        /// <summary>Film of one brolly, close up: waits for a good one, folds it, walks the camera down with it.</summary>
        public static void Strike()
        {
            int id = -1; float hit = 1e9f; Vector3 aim = default, eye = default; var g = Game.I; g.Cam.fieldOfView = 38; g.Ui.Hidden = true;
            I.act = t =>
            {
                if (id < 0) for (int j = g.Sky.Aim(g.Player.Eye, Quaternion.Euler(-30, 0, 0) * Vector3.forward, 14, 60, ids) - 1; j >= 0; j--) if (g.Sky.PosOf(ids[j]) is var q && q.z < 26) { id = ids[j]; hit = t + 1.1f; aim = q; eye = q + new Vector3(2.5f, -3.2f, -6.5f); }
                if (id < 0) return; var p = g.Sky.PosOf(id); bool up = g.Sky.Alive(id);
                if (t > hit) { hit = 1e9f; g.Sky.Hit(id, new Vector3(.3f, .2f, .9f), true); }
                var want = up ? p + new Vector3(2.5f, -3.2f, -6.5f) : new Vector3(p.x + 1.6f, Mathf.Max(1.1f, p.y * .55f), p.z - 5.5f);
                eye = Vector3.Lerp(eye, want, Clock.Ease(up ? 9 : 7)); aim = Vector3.Lerp(aim, Vector3.Max(p, new Vector3(-99, .62f, -99)), Clock.Ease(up ? 12 : 16)); Camera(eye, Quaternion.LookRotation(aim - eye));
            };
            I.age = 0;
        }
        public static void Empty() => Game.I.Sky.Emptying = true;
        public static void Stir(string level) => Game.I.P.stir = int.Parse(level);
        public static void Report() => Debug.Log($"[BrollyDev] flying {Game.I.Sky.Flying} landed {Game.I.Sky.Landed} mult {Game.I.Sky.Mult}");
        /// <summary>How far off Predict is after half a second and after a whole one, in metres.</summary>
        public static void Foretell()
        {
            var sky = Game.I.Sky; int n = sky.Aim(Game.I.Player.Eye, Quaternion.Euler(-25, 0, 0) * Vector3.forward, 60, 64, ids); var half = new Vector3[n]; var full = new Vector3[n]; for (int j = 0; j < n; j++) { half[j] = sky.Predict(ids[j], .5f); full[j] = sky.Predict(ids[j], 1); }
            string Off(Vector3[] said) { float sum = 0, most = 0; int live = 0; for (int j = 0; j < n; j++) if (sky.Alive(ids[j])) { float d = (sky.PosOf(ids[j]) - said[j]).magnitude; sum += d; most = Mathf.Max(most, d); live++; } return $"mean {sum / Mathf.Max(1, live):0.000} worst {most:0.000}"; }
            for (int t = 0; t < 30; t++) sky.Tick(1 / 60f); string a = Off(half); for (int t = 0; t < 30; t++) sky.Tick(1 / 60f); Debug.Log($"[BrollyDev] [Capture] predict .5 s: {a}; 1 s: {Off(full)} over {n}");
        }
        /// <summary>Times a full frame of work.</summary>
        public static void Clocked()
        {
            var sky = Game.I.Sky; var w = new System.Diagnostics.Stopwatch(); double Ms(int n, System.Action a) { w.Restart(); for (int j = 0; j < n; j++) a(); return w.Elapsed.TotalMilliseconds / n; }
            Report(); double tick = Ms(60, () => sky.Tick(1 / 60f)), draw = Ms(60, sky.Draw), aim = Ms(600, () => sky.Aim(Game.I.Player.Eye, Quaternion.Euler(-20 - 20 * Random.value, Random.Range(-40, 40), 0) * Vector3.forward, 12, 20, ids)), claim = Ms(600, () => { if (sky.ClaimNearest(Random.insideUnitSphere * 40, out int id, out _)) sky.Unclaim(id); });
            Debug.Log($"[BrollyDev] [Capture] ms: tick {tick:0.000} draw {draw:0.000} aim {aim:0.0000} claim {claim:0.0000}"); Report();
        }
    }
}
