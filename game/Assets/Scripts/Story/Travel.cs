using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// Moving on: your brolly pops open, the wind takes you up into the cloud, and sets you down somewhere new.
    /// Starts by itself when MoveOn is bought. Land() plays only the second half, which is how a new game begins.
    /// </summary>
    public sealed class Travel
    {
        const float Rise = 3.1f, Hold = .45f, Fall = 4.6f;
        static readonly Color Cloud = new Color(.93f, .93f, .95f);
        static readonly Vector3 From = new Vector3(-9, 30, -34);

        float t = -1; bool arrived; Vector3 start; float startYaw, startPitch; Transform brolly; Vector3 pos; Quaternion rot;

        public bool Active => t >= 0;

        public Travel() { Events.Bought += p => { if (p.Type == BuyType.MoveOn) Leave(); }; }

        void Leave()
        {
            var g = Game.I; g.Ui.Shop.Close(); Begin(); arrived = false; t = 0;
            start = g.Player.Eye; startYaw = g.Player.Yaw; startPitch = g.Player.Pitch;
            Sfx.Ui("float_open"); Fx.Splash(g.Player.Pos, 2);
        }

        public void Land() { Begin(); arrived = true; t = Rise + Hold; Game.I.Ui.Fade(1, Cloud); Place(0); Game.I.Ui.Hud.PlaceCard(Game.I.P.Place.Name); Sfx.Ui("place"); }

        void Begin()
        {
            var g = Game.I; g.State = GameState.Travelling; g.Launcher.Hidden = true;
            if (!brolly) brolly = BrollyLook.Prop(Cast.Own);
            brolly.gameObject.SetActive(true);
        }

        public void Tick(float dt)
        {
            if (!Active) return;
            var g = Game.I; t += dt; Sfx.Hold("wind_rise", .9f);
            if (t < Rise)
            {
                float k = t / Rise, up = k * k * k;
                pos = start + new Vector3(6 * up, 70 * up, -4 * up) + Vector3.up * Mathf.Sin(Mathf.Min(1, t * 2.4f) * Mathf.PI * .5f) * .5f;
                rot = Quaternion.Euler(Mathf.Lerp(-startPitch, 34, Mathf.SmoothStep(0, 1, k * 1.6f)) - 60 * Mathf.SmoothStep(.6f, 1, k), startYaw + 14 * k, Mathf.Sin(t * 2.2f) * 4);
                g.Ui.Fade(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.68f, .97f, k)), Cloud);
                Hang(Mathf.Clamp01(t * 5));
                return;
            }
            if (!arrived)
            {
                arrived = true; t = Rise; g.Ui.Fade(1, Cloud); g.Arrive(); Save.Write(g.P); Place(0);
                g.Ui.Hud.PlaceCard(g.P.Place.Name); Sfx.Ui("place"); return;                       // the hitch of building a world hides in the white
            }
            float f = Mathf.Clamp01((t - Rise - Hold) / Fall);
            g.Ui.Fade(1 - Mathf.SmoothStep(0, 1, f * 3.2f), Cloud); Place(f);
            if (f < 1) return;
            t = -1; g.State = GameState.Playing; g.Launcher.Hidden = false; brolly.gameObject.SetActive(false); g.Ui.Fade(0, Cloud);
            Fx.Splash(g.Player.Pos + Vector3.forward * .6f, 2.2f); g.Place.Ripple(g.Player.Pos, 1.5f); Fx.Shake(.35f); Sfx.Ui("float_close"); Sfx.At("splash_m", g.Player.Pos);
        }

        /// <summary>The way down: a long curve that ends exactly at the player's eye, looking where the player will look.</summary>
        void Place(float f)
        {
            var p = Game.I.Player; float e = 1 - Mathf.Pow(1 - f, 2.6f), sway = (1 - f) * Mathf.Sin(f * 9);
            pos = Vector3.Lerp(From, p.Eye, e) + new Vector3(sway * 2.2f, 0, 0);
            rot = Quaternion.Slerp(Quaternion.Euler(24, 13, -6), Quaternion.Euler(-p.Pitch, p.Yaw, 0), Mathf.SmoothStep(0, 1, f)) * Quaternion.Euler(0, 0, sway * 5);
            Hang(1 - Mathf.InverseLerp(.96f, 1, f));
        }

        void Hang(float open)
        {
            brolly.position = pos + rot * new Vector3(.12f, 0, .22f) + Vector3.up * .95f; brolly.rotation = Quaternion.Slerp(Quaternion.identity, rot, .35f);
            BrollyLook.SetFold(brolly, 1 - open, .6f);
        }

        public bool PlaceCamera(Transform cam) { if (!Active) return false; cam.SetPositionAndRotation(pos, rot); return true; }
    }
}
