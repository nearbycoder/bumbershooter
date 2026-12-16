using UnityEngine;

namespace Bumbershooter.Dev
{
    /// <summary>One-off staging for capture scripts: do=Dev.ShootDev.Splashes and so on.</summary>
    public static class ShootDev
    {
        static Game G => Game.I;
        static Vector3 Front(float x, float z) => G.Player.Pos + Quaternion.Euler(0, G.Player.Yaw, 0) * new Vector3(x, 0, z);

        static bool trigger, lift;
        /// <summary>Holds or lets go of the trigger while a film runs.</summary>
        static void Trigger() => trigger = !trigger;
        static void Lift() => lift = !lift;
        static void Splashes() { for (int i = 0; i < 4; i++) Fx.Splash(Front(-3 + i * 2, 5 + i), .5f + i * .5f); Fx.Ring(Front(3, 4), 2); }
        static void Snaps() { for (int i = 0; i < 5; i++) Fx.Snap(Front(-6 + i * 3, 10) + Vector3.up * 4, BrollyLook.Tint(i * 2), 1); }
        static void Popups() { Fx.Popup(Front(-2, 8) + Vector3.up * 3, "x5", new Color(1, .8f, .3f)); Fx.Popup(Front(2, 8) + Vector3.up * 3, "+1234", new Color(1, .5f, .35f), 1.2f); }
        static void Party() { Fx.Confetti(Front(0, 5) + Vector3.up, 80); Fx.Heart(Front(-1.5f, 4) + Vector3.up); Fx.Puff(Front(2, 4) + Vector3.up, Vector3.up, new Color(.95f, .93f, .88f)); }
        static void Money() => Fx.Buttons(Layout.Stand + Vector3.up * 1.2f, 90);
        /// <summary>The real beginning: down out of the cloud with nothing in your pockets.</summary>
        static void NewGame() => G.NewGame();
        static void Hold() { G.Player.Holding = 2; }
        static void Cheer() => G.Crew.Cheer();
        static void NewMate() { G.P.mates.Add(new ShooterSave()); Events.Bought?.Invoke(new Purchase(BuyType.NewMate)); }
        static void Walk() => GameInput.Override = () => new Intent { Move = new Vector2(.25f, 1), Fire = trigger || Capture.Firing, Float = lift || Capture.Floating };
        static void Pan() => GameInput.Override = () => new Intent { Look = new Vector2(Mathf.Sin(Clock.Now * 2.2f) * 1.6f, Mathf.Cos(Clock.Now * 1.7f) * .4f), Fire = trigger || Capture.Firing, Float = lift || Capture.Floating };
        static void Stand() => GameInput.Override = () => new Intent { Fire = trigger || Capture.Firing, Float = lift || Capture.Floating };
        /// <summary>Looks from the sky down to the toes and back.</summary>
        static void Nod() => GameInput.Override = () => new Intent { Look = new Vector2(0, -Mathf.Sin(Clock.Now * 1.2f) * 1.1f), Float = lift, Fire = trigger };
        /// <summary>Logs real milliseconds and managed bytes per frame over the next five seconds of play.</summary>
        static void Meter()
        {
            var count = (System.Func<long>)System.Delegate.CreateDelegate(typeof(System.Func<long>), typeof(System.GC).GetMethod("GetAllocatedBytesForCurrentThread"));
            var inner = GameInput.Override; int frames = 0; long start = count(); var watch = System.Diagnostics.Stopwatch.StartNew(); double worst = 0, last = 0;
            GameInput.Override = () =>
            {
                double ms = watch.Elapsed.TotalMilliseconds; worst = System.Math.Max(worst, ms - last); last = ms;
                if (++frames == 300) { GameInput.Override = inner; Debug.Log($"[Capture] {ms / frames:0.0} ms a frame, worst {worst:0.0}, {(count() - start) / frames} bytes a frame, boots {G.Boots.InAir}, flying {G.Sky.Flying}"); }
                return inner?.Invoke() ?? default;
            };
        }
        static void Press() { var inner = GameInput.Override; GameInput.Override = () => { GameInput.Override = inner; var i = inner?.Invoke() ?? default; i.Interact = true; return i; }; }
        static void Shy() => G.Boots.Shy = G.Player.Eye + G.Player.Aim * 22;
        static void MoveOn() { G.P.buttons = 1e12; G.P.kinds = Mathf.Max(G.P.kinds, G.P.Place.MaxKinds); G.P.Buy(new Purchase(BuyType.MoveOn)); }
        /// <summary>Straight for the edge of the world.</summary>
        static void Leave() => GameInput.Override = () => new Intent { Move = new Vector2(0, 1) };
        static void Stop() => GameInput.Override = null;
        /// <summary>Turns to the thickest patch of sky and follows it, like somebody who can play.</summary>
        static void Hunt()
        {
            var ids = new int[1]; int target = -1;
            GameInput.Override = () =>
            {
                var p = G.Player; var i = new Intent { Fire = trigger || Capture.Firing, Float = lift || Capture.Floating };
                if (target < 0 || !G.Sky.Alive(target)) target = G.Sky.Aim(p.Eye, Quaternion.Euler(-24, Mathf.Clamp(p.Yaw, -40, 40), 0) * Vector3.forward, 12, 1, ids) > 0 ? ids[0] : -1;
                if (target < 0) return i;
                var d = (G.Sky.PosOf(target) + G.Sky.VelOf(target) * .1f - p.Eye).normalized; float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, pitch = Mathf.Asin(d.y) * Mathf.Rad2Deg;
                i.Look = new Vector2(Mathf.DeltaAngle(p.Yaw, yaw), pitch - p.Pitch) * Clock.EaseRaw(9); i.Fire &= i.Look.magnitude < 1.2f; return i;
            };
        }
        static void Lots() { for (int i = 0; i < 12; i++) G.Boots.Fire(G.Player.Eye, Quaternion.Euler(-30, -40 + i * 7, 0) * Vector3.forward, 14, 60, false); Debug.Log($"[Capture] boots in air {G.Boots.InAir}"); }
    }
}
