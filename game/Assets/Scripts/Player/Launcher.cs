using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// The Wellington, in your hands: fire, recoil, crank, boots going in. Everything that moves hangs on a spring. The view model is
    /// built small and close to the eye so it never pokes through the world; it keeps the size it has on screen.
    /// </summary>
    public sealed class Launcher
    {
        public bool Hidden;                                    // ceremony, finale
        /// <summary>0..1 crank progress, 1 = loaded. The HUD reticle shows it.</summary>
        public float Loaded { get; private set; } = 1;
        public int InBarrels { get; private set; } = Economy.Barrels;
        /// <summary>The middle of the bell's mouth in the world, as last drawn.</summary>
        public Vector3 Muzzle { get; private set; }
        /// <summary>Somewhere new, or back from the ending: both barrels full and nothing half done.</summary>
        public Launcher() => Events.PlaceChanged += _ => { InBarrels = Economy.Barrels; Loaded = seated[0] = seated[1] = 1; cranking = false; gap = wait = 0; };

        internal const float Small = .6f;                      // size of the view model, see summary
        const float Girth = .62f;                              // of the launcher and the hands next to the files they came in
        static readonly Vector3 Rest = new Vector3(.44f, -.345f, .57f), Mouth = new Vector3(0, .05f, .5f), Knob = new Vector3(-.114f, .12f, -.028f), CrankAt = new Vector3(-.078f, .05f, .05f);

        Transform rig, gun, crank, bell, dial, rear, front; readonly Transform[] boot = new Transform[2]; Quaternion crankRest, dialRest; readonly Vector3[] bootAt = new Vector3[2];
        readonly int[] color = { 0, 1 }; readonly float[] seated = { 1, 1 }, seatedV = { 0, 0 };           // each boot: 0 gone .. 1 home, springs past it on the way in
        Spring back, up, roll, flare, needle, jolt; Vector2 sway, swayV; Vector3 drift;
        float gap, wait, turn, spin, whirr, crankT, lower = 1, crankHand; int clicks, loaded; bool cranking, stale, followed;

        // ---------------------------------------------------------------- working it
        bool Busy { get { var g = Game.I; return Hidden || g.State != GameState.Playing || g.Ui.Modal || g.Ui.Ceremony.IsOpen || g.Player.Holding >= 0 || g.Finale.OwnsCamera || g.Finale.Lowered; } }

        public void Tick(float dt)
        {
            if (!rig) Build();
            if (Clock.First) { if (!followed) { rig.gameObject.SetActive(false); Muzzle = Game.I.Player.Eye + Game.I.Player.Aim * .5f; Game.I.Player.PutAway(); } followed = false; }
            var me = Game.I.P.me; double speed = Economy.Crank(me.crank); bool endless = double.IsInfinity(speed), busy = Busy; gap = Mathf.Max(gap - dt, -dt);             // what a frame overshoots comes off the next wait, so every frame rate shoots alike
            lower = Mathf.MoveTowards(lower, busy ? 1 : 0, dt * (busy ? 4 : 3.2f));
            if (endless) { if (InBarrels < Economy.Barrels || cranking) { cranking = false; Seat(0); Seat(1); InBarrels = Economy.Barrels; } Loaded = 1; }
            else if (InBarrels == 0 && !cranking && (wait -= dt) <= 0) { cranking = true; crankT = 0; clicks = loaded = 0; Crank(-wait, (float)speed); }
            else if (cranking) Crank(dt, (float)speed);
            if (!GameInput.Now.Fire) stale = false; else if (busy) stale = true;                  // the press that closed a screen is not a shot
            bool firing = !busy && !stale && lower < .35f && GameInput.Now.Fire && !Game.I.Finale.HoldsFire;
            if (firing && gap <= 0 && InBarrels > 0 && !cranking) Shoot(me, endless);

            float hum = endless ? firing ? 1 : .08f : 0; spin = Mathf.Lerp(spin, hum, Clock.Ease(hum > spin ? 9 : 2.5f)); turn += spin * 2600 * dt;
            back.Tick(dt, 340, 21); up.Tick(dt, 250, 17); roll.Tick(dt, 260, 15); flare.Tick(dt, 900, 24); needle.Tick(dt, 420, 9); jolt.Tick(dt, 420, 20);
            for (int i = 0; i < 2; i++) for (int half = 0; half < 2 && seated[i] > 0; half++) { seatedV[i] += (900 * (1 - seated[i]) - 30 * seatedV[i]) * dt * .5f; seated[i] += seatedV[i] * dt * .5f; }
            if (spin > .3f && (whirr -= dt) < 0) { whirr = .085f; Sfx.Ui("crank", .25f * spin, 1.5f + .5f * spin); }
            if (spin > .3f) { needle.V += Random.Range(-260, 320) * dt * 10 * spin; jolt.V += Random.Range(-1f, 1f) * dt * 26; }
        }

        void Shoot(ShooterSave me, bool endless)
        {
            var g = Game.I; int n = g.Sky.BootsOut(me.boots), side = InBarrels == 2 ? 0 : 1; float big = Mathf.Sqrt(me.boots / (float)Economy.BootsMax), size = 1 + big * .5f; var dir = g.Player.Aim;
            g.Boots.Fire(g.Player.Eye, Muzzle, dir, (float)Economy.Burst(me.burst), n, true, color[side]);
            Fx.Muzzle(Muzzle + g.Player.Vel * Clock.Dt, dir, (.95f + big * .35f) * Small); Fx.Shake(.16f + big * .16f);
            Sfx.Ui("fire", .9f + big * .1f, Random.Range(.96f, 1.05f) * (1 - big * .12f));
            InBarrels--; seated[side] = 0; Loaded = InBarrels / (float)Economy.Barrels; gap += (float)Economy.ShotGap; wait = .1f;
            float k = endless ? .62f : 1; back.V -= 3.3f * size * k; up.V += 235 * size * k; roll.V += Random.Range(-150f, 150f) * k + (side == 0 ? -40 : 40); flare.V += 9.5f * size; needle.V += 2300; jolt.V += Random.Range(-.4f, .4f);
            g.Player.Kick((.85f + big * .65f) * k); GameInput.Rumble(.35f + big * .4f, .6f, .09f + big * .06f);
            if (endless) { color[side] = Random.Range(0, 6); Seat(side); InBarrels = Economy.Barrels; Loaded = 1; }
        }

        /// <summary>Up and loaded, ready for a single shot.</summary>
        internal bool Ready => lower < .35f && InBarrels > 0 && !cranking;
        /// <summary>The last shot of all: one barrel jumps, and the ending throws the boot itself. Returns its colour.</summary>
        internal int Single()
        {
            int side = InBarrels == 2 ? 0 : 1; InBarrels--; seated[side] = 0; wait = 1e9f; back.V -= 3.3f; up.V += 235; roll.V += side == 0 ? -60 : 60; flare.V += 9.5f; needle.V += 2300;
            Fx.Muzzle(Muzzle, Game.I.Player.Aim, .95f * Small); Sfx.Ui("fire"); Game.I.Player.Kick(.85f); GameInput.Rumble(.6f, .8f, .2f); return color[side];
        }

        /// <summary>One wind of the handle: the hand goes over, two turns, a boot on each, and back to the fore-end with a ting.</summary>
        void Crank(float dt, float speed)
        {
            crankT += dt * speed / (float)Economy.CrankSeconds; Loaded = Mathf.Clamp01(crankT);
            float k = Mathf.Clamp01((crankT - .1f) / .74f); int now = (int)(k * 4);
            if (now > clicks) { clicks = now; jolt.V += .5f; roll.V -= 26; Sfx.Ui("crank", .55f, Mathf.Pow(speed, .18f) * Random.Range(.96f, 1.05f)); }
            turn = 720 * Mathf.SmoothStep(0, 1, k);
            if (loaded < 1 && crankT > .46f || loaded < 2 && crankT > .78f) { int i = loaded++; color[i] = Next(color[0], color[1]); Seat(i); InBarrels = loaded; Sfx.Ui("load", .7f, (i == 0 ? .95f : 1.08f) * Mathf.Pow(speed, .1f)); Fx.Puff(Muzzle, rig.forward * .3f, new Color(.95f, .93f, .88f, .8f), .16f, 2); }
            if (crankT < 1) return;
            cranking = false; InBarrels = Economy.Barrels; Loaded = 1; turn = 0; gap = Mathf.Min(gap, (1 - crankT) * (float)Economy.CrankSeconds / speed); needle.V += 700; Sfx.Ui("ready", .6f);
        }
        static int Next(int a, int b) { int c = Random.Range(0, 6); while (c == a || c == b) c = (c + 1) % 6; return c; }
        void Seat(int i) { if (seated[i] <= 0) seated[i] = .01f; seatedV[i] = 14; flare.V -= 3; jolt.V -= .35f; if (boot[i]) Models.Tint(boot[i], Boots.Rubber[color[i]], Boots.Sole[color[i]], Color.white); }

        // ---------------------------------------------------------------- the view model
        void Build()
        {
            rig = new GameObject("launcher").transform; rig.localScale = Vector3.one * Small; gun = Models.Spawn("wellington", rig);
            crank = Part("crank", out crankRest); bell = Models.Find(gun, "bell"); dial = Part("dialhand", out dialRest);
            for (int i = 0; i < 2; i++) { boot[i] = Models.Find(gun, i == 0 ? "bootL" : "bootR"); if (boot[i]) bootAt[i] = gun.InverseTransformPoint(boot[i].position); Seat(i); }
            rear = Models.Spawn("hand", gun, new Vector3(0, -.01f, -.035f)); front = Models.Spawn("hand", rig); front.localScale = new Vector3(-1, 1, 1);
            var shader = Shader.Find("Bumber/FxHero"); var metal = new Material(shader) { name = "Wellington" }; var cloth = new Material(shader) { name = "Hand" }; cloth.SetFloat("_Metal", 0);
            Wear(gun, metal); Wear(rear, cloth); Wear(front, cloth); foreach (var t in rig.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = Water.Layer;      // no reflection of a floating launcher
            for (int i = 0; i < 2; i++) if (boot[i]) Wear(boot[i], cloth);
        }
        static void Wear(Transform t, Material m) { foreach (var r in t.GetComponentsInChildren<Renderer>()) { var all = r.sharedMaterials; for (int i = 0; i < all.Length; i++) all[i] = m; r.sharedMaterials = all; } }
        Transform Part(string name, out Quaternion rest) { var t = Models.Find(gun, name); rest = t ? Quaternion.Inverse(gun.rotation) * t.rotation : Quaternion.identity; return t; }
        /// <summary>Turns a part in the launcher's own axes (x right, y up, z to the bell), whatever axes its file came with.</summary>
        void Turn(Transform t, Quaternion by, Quaternion rest) { if (t) t.rotation = gun.rotation * by * rest; }

        /// <summary>Called by Player with the final eye pose, after everything that moves the camera.</summary>
        internal void Follow(Vector3 eye, Quaternion look, float bob, float bobSize, float shown)
        {
            if (!rig) return; followed = true;
            var p = Game.I.Player; bool show = shown > .02f && (lower < .999f || p.GripAmount > 0); if (rig.gameObject.activeSelf != show) rig.gameObject.SetActive(show); float dt = Mathf.Min(Clock.Raw, .05f), calm = Player.Calm ? .3f : 1;
            // it trails behind the turn of your head and catches up with a little overshoot
            var want = Vector2.ClampMagnitude(GameInput.Now.Look * .55f, 5); swayV += ((want - sway) * 150 - swayV * 17) * dt; sway += swayV * dt;
            var local = Quaternion.Inverse(look) * p.Vel; drift = Vector3.Lerp(drift, new Vector3(local.x * -.006f, Mathf.Clamp(p.Airborne ? -.012f : 0, -.03f, .03f), local.z * -.004f), 1 - Mathf.Exp(-6 * dt));
            float gone = Mathf.SmoothStep(0, 1, Mathf.Max(lower, 1 - shown)), t = Clock.Now, grip = p.GripAmount;
            crankHand = Mathf.MoveTowards(crankHand, cranking && crankT < .88f || spin > .25f ? 1 : 0, Clock.Dt * 9); float over = Mathf.SmoothStep(0, 1, crankHand) * (1 - grip);

            var pos = Rest + drift + new Vector3(Mathf.Cos(bob) * .011f * bobSize - sway.x * .0032f, -Mathf.Abs(Mathf.Sin(bob)) * .016f * bobSize + Mathf.Sin(t * 1.15f + .9f) * .0032f * calm - sway.y * .0028f, 0)
                + new Vector3(over * -.018f - back.X * .28f, over * .022f + grip * .02f + back.X * .12f, back.X) + new Vector3(.06f, -.52f, -.1f) * gone + new Vector3(jolt.X * .02f, jolt.X * .03f, 0);
            var rot = Quaternion.Euler(-9 - up.X - sway.y * .55f + gone * 48 + Mathf.Sin(t * 1.15f) * .35f * calm, -7 + sway.x * .75f - over * 3.5f, -4 + roll.X * .5f - sway.x * .9f - over * 13 - grip * 7 + Mathf.Cos(bob) * 1.1f * bobSize);
            rig.SetPositionAndRotation(eye, look); gun.localPosition = pos; gun.localRotation = rot;
            Muzzle = gun.TransformPoint(Mouth);
            if (!show) return;

            float f = Mathf.Clamp(flare.X, -.35f, .6f);
            if (bell) bell.localScale = Vector3.one * (1 + f);
            float fat = 1 + Mathf.Max(0, -back.X) * .35f; gun.localScale = new Vector3(fat, fat, 1 + Mathf.Clamp(back.X, -.3f, .1f) * .7f) * Girth;          // the springs take the shove: short and fat, then long
            Turn(crank, Quaternion.Euler(turn, 0, 0), crankRest);
            Turn(dial, Quaternion.AngleAxis(Mathf.Clamp(Mathf.Lerp(-95, 35, Loaded) + needle.X * .9f, -140, 140), Quaternion.Euler(-52, 0, 0) * Vector3.down), dialRest);
            for (int i = 0; i < 2; i++)
            {
                if (!boot[i]) continue; float s = seated[i]; bool there = s > .005f; if (boot[i].gameObject.activeSelf != there) boot[i].gameObject.SetActive(there); if (!there) continue;
                boot[i].position = gun.TransformPoint(bootAt[i] + Vector3.forward * (-.16f * (1 - s) + f * .03f)); boot[i].localScale = Vector3.one * Mathf.Clamp(.5f + .5f * s, .5f, 1.15f);
            }
            PlaceFront(over, grip);
        }

        /// <summary>The front hand: on the fore-end, on the crank's knob, or up on the handle of a brolly.</summary>
        void PlaceFront(float over, float grip)
        {
            var p = Game.I.Player; Vector3 at = gun.TransformPoint(new Vector3(0, -.012f, .225f)); var rot = gun.rotation;
            if (over > 0)
            {
                at = Vector3.Lerp(at, gun.TransformPoint(CrankAt + Quaternion.Euler(turn, 0, 0) * (Knob - CrankAt)), over);
                rot = Quaternion.Slerp(rot, gun.rotation * Quaternion.Euler(-34, 22, 12), over);
            }
            if (grip > 0)
            {
                float e = Mathf.SmoothStep(0, 1, grip); at = Vector3.Lerp(at, rig.position + p.GripPos * Small, e) - rig.up * (e * (1 - e) * .5f);       // dips out of sight on the way
                rot = Quaternion.Slerp(rot, p.GripRot * Quaternion.Euler(0, -72, 0) * Quaternion.Euler(-90, 0, 0), e);
            }
            front.SetPositionAndRotation(at, rot); front.localScale = new Vector3(-1, 1, 1) * (Girth + .12f * grip);
        }
    }
}
