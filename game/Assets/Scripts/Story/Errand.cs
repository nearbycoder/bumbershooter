using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// The last thing she fetches. Crumpet does it exactly as she did her first: hop by hop at her very first speed, tongue, over her head, back to you, sits, holds it up.
    /// Borrows the real frog's rig and poses it after she has posed herself.
    /// </summary>
    public sealed class Errand
    {
        enum Do { Look, Hop, Reach, Yank, Hold, Sit }
        const float Reachable = 1.3f;
        readonly Frog frog; readonly RedOne red; readonly Vector3 foot; Do now; Vector3 pos, from, to, dest, tongueEnd; float t, dur, height, yaw, blink = 2, squashV, squashX, lead = 1; bool back, carries;
        static Game G => Game.I;

        public Errand(Frog f, RedOne r, Vector3 at) { frog = f; red = r; foot = at; pos = f.Drawn; pos.y = 0; yaw = f.Rig.Yaw; now = Do.Look; dur = 1.5f; }

        /// <summary>She sits in front of you and has held it up long enough.</summary>
        public bool Offers => now == Do.Hold && t > .7f;
        public Vector3 Face => pos + Vector3.up * .7f;
        public void Taken() { now = Do.Sit; t = 0; squashV += 3; carries = false; }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        Vector3 Spot { get { var p = G.Player; var d = Flat(foot - p.Pos); if (d.sqrMagnitude < .01f) d = Vector3.forward; return p.Pos + Quaternion.Euler(0, -7, 0) * d.normalized * 2.7f; } }

        void Go(Vector3 where) { dest = where; Next(); }
        void Next()
        {
            float v = (float)Economy.HopSpeed(0), far = Flat(dest - pos).magnitude; int n = Mathf.Max(1, Mathf.RoundToInt(far / 1.55f)); from = pos; to = pos + Flat(dest - pos) / n; float len = far / n;
            height = len * .27f + .14f; now = Do.Hop; t = 0; dur = Mathf.Max(.42f, len / v); lead = -lead; Sfx.At("hop", pos, .6f, frog.Style.Voice);
        }

        public void Tick(float dt)
        {
            t += dt; if (t < dur || now is Do.Hold or Do.Sit) { Pose(dt); return; }
            switch (now)
            {
                case Do.Look: { var d = Flat(foot - pos); Go(foot - d.normalized * Reachable); break; }
                case Do.Hop:
                    pos = to; squashV -= 3.2f; Fx.Splash(pos, .42f); G.Place.Ripple(pos, .5f); Sfx.At("land", pos, .6f, frog.Style.Voice);
                    if (Flat(dest - pos).magnitude > .2f) Next();
                    else if (!back) { now = Do.Reach; t = 0; dur = .42f; Sfx.At("tongue", pos, .9f, frog.Style.Voice); }
                    else if (Flat(Spot - pos).magnitude > 1.6f) Go(Spot);
                    else { now = Do.Hold; t = 0; Sfx.At("ribbit", pos, 1, frog.Style.Voice); }
                    break;
                case Do.Reach: now = Do.Yank; t = 0; dur = .62f; carries = true; Fx.Splash(foot, .9f); G.Place.Ripple(foot, .7f); break;
                case Do.Yank: back = true; Go(Spot); break;
            }
            Pose(0);
        }

        void Pose(float dt)
        {
            var r = frog.Rig; var me = G.Player.Pos + Vector3.up * 1.5f; float u = Mathf.Clamp01(t / dur), n = Clock.Now, squash = 1, smear = 1, pitch = 0, roll = 0, legs = 0, arms = 0, jaw = 0, throat = Mathf.Max(0, Mathf.Sin(n * 2.6f)) * .2f; var at = pos; var face = Flat((back ? me : foot) - pos); r.TongueCurl = .1f; r.Tongue = 0; var gaze = back ? me : foot + Vector3.up * .6f;
            switch (now)
            {
                case Do.Look: squash = 1 + .05f * Mathf.Sin(n * 2); if (t > .8f) { squash -= .12f * Mathf.Sin((t - .8f) / .7f * Mathf.PI); pitch = -5; } break;
                case Do.Hop:
                {
                    const float ground = .34f; var d = Flat(to - from); float len = Mathf.Max(.01f, d.magnitude); face = d;
                    if (u < ground) { float k = u / ground, down = Mathf.SmoothStep(0, 1, k / .75f), up = Mathf.Clamp01((k - .8f) / .2f); at = from; squash = 1 - .34f * down * (1 - up) + .2f * up; pitch = -10 * down * (1 - up) - 24 * up; legs = up * .55f; arms = -.4f * down; }
                    else
                    {
                        float a = (u - ground) / (1 - ground), slope = height * 4 * (1 - 2 * a) / len; at = Vector3.Lerp(from, to, a) + Vector3.up * (4 * height * a * (1 - a)); squash = 1 - .1f * Mathf.Sin(a * Mathf.PI); smear = 1 + .22f * Mathf.Sin(Mathf.Min(1, a * 1.5f) * Mathf.PI);
                        pitch = -Mathf.Atan(slope) * Mathf.Rad2Deg * .85f; legs = a < .12f ? .55f + a / .12f * .45f : 1 - Mathf.SmoothStep(0, 1, (a - .58f) / .34f); arms = a < .55f ? -1 : Mathf.Lerp(-1, .28f, (a - .55f) / .35f); roll = lead * 5 * Mathf.Sin(a * Mathf.PI);
                    }
                    break;
                }
                case Do.Reach: { jaw = 1; float k = Mathf.Min(1, u * 1.7f); r.Tongue = 1 - Mathf.Pow(1 - k, 3); r.TongueTip = tongueEnd = foot + Vector3.up * .55f; r.TongueCurl = .25f * Mathf.Max(0, 1 - u * 2); squash = 1 - .18f * Mathf.Sin(k * 1.57f); pitch = 11 * Mathf.Min(1, u * 2) - 14 * Mathf.Max(0, u * 2 - 1); break; }
                case Do.Yank: jaw = 1; pitch = Mathf.Lerp(-3, -24, Mathf.SmoothStep(0, 1, u * 2.4f)) + 20 * Mathf.Max(0, u * 2 - 1); squash = Mathf.Lerp(.84f, 1.18f, Mathf.Min(1, u * 1.8f)); arms = -.5f * u; if (u < .5f) tongueEnd = red.Pos; r.TongueTip = tongueEnd; r.Tongue = Mathf.Clamp01((1 - u) * 1.9f); break;
                case Do.Hold:
                {   // proud: up tall, both arms, and a small impatient bounce every so often
                    arms = 1; squash = 1.07f + Mathf.Sin(n * 3) * .015f; pitch = -6; float past = Mathf.Repeat(t, 2.7f), k = past / .46f;
                    if (t > 2 && k < 1) { at.y += .3f * 4 * k * (1 - k); legs = .4f * Mathf.Sin(k * Mathf.PI); if (past + dt >= .46f) { squashV -= 2.4f; G.Place.Ripple(pos, .4f); Sfx.At("land", pos, .4f, frog.Style.Voice); } } break;
                }
                case Do.Sit: gaze = G.Finale.Eyes; pitch = -7; squash = 1.02f + Mathf.Sin(n * 2) * .02f; break;
            }
            for (int i = 0; i < 2; i++) { squashV += (-260 * squashX - 13 * squashV) * dt * .5f; squashX += squashV * dt * .5f; }
            if ((blink -= dt) < -.16f) blink = Random.Range(1.6f, 4.5f);
            yaw = Mathf.LerpAngle(yaw, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg, 1 - Mathf.Exp(-9 * dt)); float lids = blink < 0 ? Mathf.Sin(-blink / .16f * Mathf.PI) : -.6f;
            r.Pos = at; r.Yaw = yaw; r.Pitch = pitch; r.Roll = roll; r.Squash = Mathf.Clamp(squash + squashX * .5f, .45f, 1.5f); r.Smear = smear; r.Legs = legs; r.Arms = arms; r.Jaw = jaw; r.ShutL = r.ShutR = lids; r.Throat = throat; r.Gaze = gaze; r.Apply(dt);
            if (carries) Carry(u, r);
        }

        /// <summary>The red one on its way over her head, lying across her back, or held up to be looked at.</summary>
        void Carry(float u, FrogRig r)
        {
            const float size = 1.02f; var lie = Quaternion.Euler(0, yaw + 14, 0) * Quaternion.Euler(0, 0, 97); Quaternion rot; Vector3 middle;
            if (now == Do.Yank)
            {
                float e = Mathf.SmoothStep(0, 1, u); rot = Quaternion.Slerp(RedOne.Stuck, lie, e) * Quaternion.Euler(u * (1 - u) * 800, 0, 0); middle = Vector3.Lerp(foot + Vector3.up * .45f, r.Back + Vector3.up * .08f, e) + Vector3.up * (Mathf.Sin(u * Mathf.PI) * 1.15f);
            }
            else if (now == Do.Hold)
            {
                float e = Mathf.SmoothStep(0, 1, t / .4f); var stand = Quaternion.Euler(7 * Mathf.Sin(Clock.Now * 2.6f), Clock.Now * 45, 180); rot = Quaternion.Slerp(lie, stand, e); middle = Vector3.Lerp(r.Back + Vector3.up * .08f, r.Crown + Vector3.up * (.20f * r.Size + .30f * size), e);
            }
            else { rot = lie * Quaternion.Euler(4 * Mathf.Sin(Clock.Now * 9), 0, 0); middle = r.Back + Vector3.up * .08f; }
            red.Wear(middle - rot * Vector3.up * (-.28f * size), rot, Mathf.Lerp(RedOne.Size, size, now == Do.Yank ? u : 1), 1, .15f);
        }
    }
}
