using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// Moving on: your brolly pops open, the wind takes you up into the cloud, and down you go into somewhere new: a long swoop over the whole place,
    /// boots skimming the water, one last little hop, and you are standing in it.
    /// Starts by itself when MoveOn is bought. Land() plays only the second half, which is how a new game begins.
    /// </summary>
    public sealed class Travel
    {
        const float Rise = 3.3f, Hold = .45f, Fall = 6.9f;
        static readonly Color Cloud = new Color(.93f, .93f, .95f);
        /// <summary>The way down, at eye height. Ends exactly where you will stand.</summary>
        static readonly Vector3[] way = { new Vector3(-38, 46, -60), new Vector3(-28, 34, -50), new Vector3(-9, 20, -41), new Vector3(8, 9.5f, -29), new Vector3(8.5f, 3.4f, -16.5f), new Vector3(3.6f, 1.66f, -8.2f), new Vector3(.7f, 2.7f, -2.9f), new Vector3(0, 1.6f, 0), new Vector3(-.2f, 1.2f, 1.6f) };

        float t = -1, skim, turn; bool arrived; Vector3 start, pos, vel; float startYaw, startPitch, open; Quaternion rot;
        static Game G => Game.I;

        public bool Active => t >= 0;

        public Travel() { Events.Bought += p => { if (p.Type == BuyType.MoveOn) Leave(); }; }

        void Leave()
        {
            G.Ui.Shop.Close(); Begin(); arrived = false; t = 0; start = G.Player.Eye; startYaw = G.Player.Yaw; startPitch = G.Player.Pitch; pos = start; open = 0;
            Sfx.Ui("float_open"); Fx.Splash(G.Player.Pos, 2); Fx.Ring(G.Player.Pos, 3); G.Place.Ripple(G.Player.Pos, 1.4f); Fx.Shake(.2f); G.Crew.Cheer(); for (int i = 0; i < G.Frogs.Count; i++) G.Frogs[i].Cheer(.3f + i * .07f);
        }
        public void Land() { Begin(); arrived = true; t = Rise + Hold; open = 1; G.Ui.Fade(1, Cloud); Glide(0); G.Ui.Hud.PlaceCard(G.P.Place.Name); Sfx.Ui("place"); }
        void Begin() { G.State = GameState.Travelling; G.Launcher.Hidden = true; skim = 0; vel = default; }

        static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

        public void Tick(float dt)
        {
            if (!Active) return; t += dt; Sfx.Hold("wind_rise", Mathf.Clamp01(.3f + vel.magnitude * .03f), .9f + Mathf.Clamp(vel.magnitude * .012f, 0, .4f)); var was = pos;
            if (t < Rise)
            {   // a tug at the arm, a look down at everybody, and up
                float k = t / Rise, up = Mathf.Max(0, t - .18f); open = Mathf.Clamp01(t * 4.5f); pos = start + new Vector3(.55f * up * up, .5f * Mathf.Sin(Mathf.Min(1, t * 2.4f) * Mathf.PI * .5f) + 1.1f * up * up * (1 + up * .75f), -.4f * up * up);
                rot = Quaternion.Euler(Mathf.Lerp(-startPitch, 42, S(.10f, .48f, k)) - 78 * S(.60f, .94f, k), startYaw + 22 * k * k, Mathf.Sin(t * 2.2f) * 4); G.Ui.Fade(S(.74f, .97f, k), Cloud); Rush(was, dt); return;
            }
            if (!arrived)
            {   // the hitch of building a world hides in the white
                arrived = true; t = Rise; open = 1; G.Ui.Fade(1, Cloud); G.Arrive(); Save.Write(G.P); Glide(0); G.Ui.Hud.PlaceCard(G.P.Place.Name); Sfx.Ui("place"); return;
            }
            float f = Mathf.Clamp01((t - Rise - Hold) / Fall); G.Ui.Fade(1 - S(0, .24f, f), Cloud); Glide(f); if (f > 0) Rush(was, dt);
            float feet = pos.y - Layout.EyeHeight; if (feet < .28f && f > .4f && f < .93f && (skim -= dt) < 0)
            {   // toes in
                skim = .07f; var at = new Vector3(pos.x, 0, pos.z) + rot * Vector3.forward * .5f; Fx.Splash(at, .75f); Fx.Ripple(at, 1.6f); G.Place.Ripple(at, .8f); Sfx.Ui("wade", .7f, 1.25f);
            }
            if (f < 1) return;
            t = -1; G.State = GameState.Playing; G.Launcher.Hidden = false; G.Ui.Fade(0, Cloud); G.Player.Ground(); Fx.Splash(Vector3.forward * .6f, 2.2f); Fx.Ring(Vector3.zero, 2.6f); G.Place.Ripple(Vector3.zero, 1.5f); Fx.Shake(.3f); Sfx.Ui("float_close"); Sfx.At("splash_m", G.Player.Pos); GameInput.Rumble(.5f, .3f, .2f);
        }

        /// <summary>How fast that was, and the air you went through.</summary>
        void Rush(Vector3 was, float dt)
        {
            if (dt <= 0) return; vel = Vector3.Lerp(vel, (pos - was) / dt, 1 - Mathf.Exp(-6 * dt)); float v = vel.magnitude; if (v < 5 || Random.value > dt * v * 1.6f) return;
            var ahead = vel / v; var side = Quaternion.AngleAxis(Random.Range(0, 360f), ahead) * Vector3.Cross(ahead, Vector3.up).normalized; var p = pos + ahead * Random.Range(4f, 9f) + side * Random.Range(1.6f, 4); Fx.Streak(p, p - ahead * (v * .12f), new Color(.95f, .98f, 1, .4f), .03f, .25f);
        }

        /// <summary>f 0..1 of the way down: first the whole place from above, then across the water with your toes in it.</summary>
        void Glide(float f)
        {
            var p = G.Player; int last = way.Length - 3; float u = Mathf.Lerp(f, 1 - (1 - f) * (1 - f), .35f) * last; pos = Along(u); var ahead = Along(Mathf.Min(last, u + .5f)) - pos; var centre = new Vector3(1.6f, 1.2f + 2.2f * f, 9);
            var look = Quaternion.LookRotation(Vector3.Slerp((centre - pos).normalized, ahead.sqrMagnitude > .01f ? new Vector3(ahead.x, ahead.y * .4f, ahead.z).normalized : Vector3.forward, .30f * S(0, .2f, f))); float bend = Mathf.DeltaAngle(Yaw(Along(u + .35f) - pos), Yaw(pos - Along(Mathf.Max(0, u - .35f)))); turn = f <= 0 ? bend : Mathf.Lerp(turn, bend, Clock.Ease(4));
            rot = Quaternion.Slerp(look * Quaternion.Euler(0, 0, Mathf.Clamp(turn * .3f, -15, 15)), Quaternion.Euler(-p.Pitch, p.Yaw, 0), S(.80f, 1, f));
        }
        static float Yaw(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        static Vector3 Along(float u)
        {
            int i = Mathf.Clamp((int)u, 0, way.Length - 4); u -= i; Vector3 a = way[i], b = way[i + 1], c = way[i + 2], d = way[i + 3]; return .5f * (2 * b + (c - a) * u + (2 * a - 5 * b + 4 * c - d) * (u * u) + (3 * b - a - 3 * c + d) * (u * u * u));
        }

        public bool PlaceCamera(Transform cam) { if (!Active) return false; G.Player.Ride(pos, rot, vel, open); cam.SetPositionAndRotation(pos, rot); G.Cam.fieldOfView = 65 + Mathf.Clamp(vel.magnitude * .35f, 0, 9) * (Player.Calm ? 0 : 1); return true; }
    }
}
