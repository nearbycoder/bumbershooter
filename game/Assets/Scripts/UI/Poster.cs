using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// Crumpet on the cover: close by on her lily pad, under a marigold, with the whole wet place behind her. She watches the pointer, croaks
    /// when poked, and dives in when you press Play, whereupon the marigold blows away too. Her own pad in the world stays empty until then.
    /// </summary>
    public sealed class Poster
    {
        const float Away = 2.95f, Size = 1.24f, Brolly = .78f;
        FrogRig rig; Transform pad, brolly; Vector3 home; float age, blink, blinkIn = 2, look, lookIn = 1, joy, dive = -1, plip, placed; Vector3 gaze; Bounce crouch = new Bounce(0), sway = new Bounce(0); int watched;

        public bool On => rig != null;
        /// <summary>Sits her down at x across the whole screen (-1 left edge .. 1 right edge).</summary>
        public void Show(float x)
        {
            var g = Game.I; if (g.Frogs == null || g.Frogs.Count == 0) return; x *= .4877f * g.Cam.aspect; if (rig == null) Build(); if (placed == x && dive < 0) return; placed = x; dive = -1;
            home = Player.TitleEye + Quaternion.Euler(0, Player.TitleYaw, 0) * new Vector3(x * Away, 0, Away); home.y = 0; brolly.gameObject.SetActive(true); pad.gameObject.SetActive(true); Hide(true);
        }
        void Build()
        {
            rig = new FrogRig(Game.I.P.frogs[0].style % Cast.FrogStyles, Size, Game.I.P.frogs[0].style % Cast.FrogStyles); pad = Models.Spawn("lilypad", null, default, 30, 1.5f); brolly = BrollyLook.Prop(0); brolly.localScale = Vector3.one * Brolly; age = 0;
        }
        public void Leave() { if (rig != null && dive < 0) { dive = 0; Sfx.Ui("ribbit", .8f, 1.1f); } }
        public void Poke() { if (rig == null || dive >= 0) return; joy = 1; crouch.Kick(-6); sway.Kick(5); Sfx.Ui("ribbit", .9f, Random.Range(.94f, 1.12f)); Fx.Heart(rig.Crown + Vector3.up * .15f); Game.I.Place.Ripple(home, .8f); }
        void Gone() { rig.Destroy(); rig = null; Object.Destroy(pad.gameObject); Object.Destroy(brolly.gameObject); placed = 0; if (dive < .8f) Hide(false); }
        /// <summary>There is only one Crumpet.</summary>
        static void Hide(bool on) { var r = Game.I.Frogs.Count > 0 ? Game.I.Frogs[0].Rig : null; if (r == null) return; r.Visible = !on; r.Hat.gameObject.SetActive(!on); }

        public Vector2 Viewport => Game.I.Cam.WorldToViewportPoint(home + Vector3.up * .5f);

        /// <summary>at: what she might look at, in viewport space.</summary>
        public void Tick(float dt, Vector2 at)
        {
            if (rig == null) return; var g = Game.I; age += dt; if (g.State != GameState.Title && dive < 0) dive = 0; if (g.State == GameState.Travelling) { Gone(); return; }
            bool calm = Prefs.Calm; float n = age, side = Player.TitleSide, squash = 1 + Mathf.Sin(n * 2.1f) * .022f + crouch.Step(dt, 2.6f, .3f) * .1f, legs = 0, arms = .34f, jaw = 0, throat = Mathf.Max(0, Mathf.Sin(n * 2.6f)) * .24f, pitch = -4, roll = sway.Step(dt, 1.5f, .25f) * 6; var pos = home + Vector3.up * (.06f + Mathf.Sin(n * 1.1f) * .012f);
            var eye = g.Cam.transform.position; float facing = Mathf.Atan2(eye.x - home.x, eye.z - home.z) * Mathf.Rad2Deg + 16 * side;
            if (joy > 0) { joy = Mathf.Max(0, joy - dt * 1.6f); float u = 1 - joy; pos.y += Mathf.Sin(Mathf.Clamp01(u * 1.3f) * Mathf.PI) * .22f; legs = .5f * Mathf.Sin(Mathf.Clamp01(u * 1.3f) * Mathf.PI); throat = 1.1f * joy; jaw = .5f * joy; if (joy == 0) crouch.Kick(-4); }
            if (dive >= 0)
            {   // a crouch, a leap past the camera's corner, and a splash
                float was = dive; dive += dt; float u = Mathf.Clamp01((dive - .16f) / .62f); if (dive < .16f) squash -= .3f * dive / .16f; else { pos += Quaternion.Euler(0, facing + 40 * side, 0) * Vector3.forward * (u * 1.5f) + Vector3.up * (2.6f * u * (1 - u) - .75f * u * u); legs = Mathf.Clamp01(u * 4); arms = -.8f * u; pitch = Mathf.Lerp(-30, 55, u); squash = 1.1f; jaw = .7f; }
                if (dive > .78f && was <= .78f) { var wet = new Vector3(pos.x, 0, pos.z); Fx.Splash(wet, 1.2f); g.Place.Ripple(wet, 1.6f); Sfx.Ui("land", .8f); }
                if (dive > .8f && was <= .8f) { rig.Visible = false; rig.Hat.gameObject.SetActive(false); Hide(false); } if (dive > 2.4f) { Gone(); return; }
            }

            // ---- eyes: the pointer, you, or whatever flies past
            if ((lookIn -= dt) < 0) { look = Random.value; lookIn = Random.Range(1.4f, 3.2f); watched = look > .62f && g.Sky.Aim(rig.Crown, (eye - home + Vector3.up * 3).normalized, 14, 1, seen) > 0 ? seen[0] : -1; }
            var ray = g.Cam.ViewportPointToRay(at); gaze = dive >= 0 ? eye : watched >= 0 && g.Sky.Alive(watched) ? g.Sky.PosOf(watched) : look < .3f ? eye : ray.GetPoint(1.5f);
            if ((blinkIn -= dt) < 0) { blink = 1; blinkIn = Random.value < .25f ? .18f : Random.Range(1.6f, 4.8f); } blink = Mathf.Max(0, blink - dt * 6.5f); float shut = Mathf.Max(Mathf.Sin(blink * Mathf.PI), joy * .9f);
            rig.Pos = pos; rig.Yaw = facing; rig.Pitch = pitch; rig.Roll = roll + (calm ? 0 : Mathf.Sin(n * .8f) * 1.5f); rig.Squash = squash; rig.Legs = legs; rig.Arms = arms; rig.Jaw = jaw; rig.Throat = throat; rig.ShutL = rig.ShutR = shut - (dive >= 0 ? .8f : .15f) * (1 - shut); rig.Gaze = gaze; rig.Apply(dt);
            pad.position = home + Vector3.up * (.048f + Mathf.Sin(n * 1.1f) * .012f); pad.rotation = Quaternion.Euler(roll * .3f, 30, Mathf.Sin(n * .9f) * 1.2f);
            var lean = Quaternion.Euler(0, facing, 0) * Quaternion.Euler(-9, 0, -15 * side + (calm ? 0 : Mathf.Sin(n * 1.3f) * 1.6f) + roll); brolly.rotation = lean * Quaternion.Euler(0, 20, 0); brolly.position = pad.position + Quaternion.Euler(0, facing, 0) * new Vector3(-.34f * side, .06f, -.04f) + lean * (Vector3.up * Brolly); if (dive > .16f) { float u = dive - .16f; brolly.position += new Vector3(-.5f * u * side, 1.5f * u * u, 2.2f * u * u); brolly.rotation *= Quaternion.Euler(u * 30, u * 160, 0); } BrollyLook.SetFold(brolly, 0, dive > 0 ? .9f : .3f);          // and there goes another one
            if ((plip -= dt) < 0) { plip = Random.Range(.25f, .6f); float a = Random.value * Mathf.PI * 2; g.Place.Ripple(home + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * .85f, .22f); }      // it drips off the rim
        }
        static readonly int[] seen = new int[1];
    }
}
