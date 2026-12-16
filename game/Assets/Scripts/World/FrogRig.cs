using System.Collections.Generic;
using UnityEngine;

namespace Bumbershooter
{
    /// <summary>A damped spring: the jelly in every frog, pile and bell.</summary>
    public struct Jelly
    {
        public float X, V;
        /// <summary>Small sub-steps keep it calm at low frame rates and under the pilot's fast forward.</summary>
        public void Step(float target, float stiffness, float damping, float dt)
        {
            int n = Mathf.Clamp(Mathf.CeilToInt(dt / .012f), 1, 10); float h = Mathf.Min(dt / n, .02f);
            for (; n > 0; n--) { V += ((target - X) * stiffness - V * damping) * h; X += V * h; }
        }
    }

    /// <summary>A moving part of a model, turned in the holder's space (x: nod forward, y: turn right, z: lean left) whatever way it was exported. Make it before anything moves.</summary>
    public readonly struct Joint
    {
        public readonly Transform T; readonly Quaternion before, after;
        public Joint(Transform holder, string name)
        {
            T = Models.Find(holder, name); before = after = Quaternion.identity; if (!T) return;
            before = Quaternion.Inverse(T.parent.rotation) * holder.rotation; after = Quaternion.Inverse(before) * T.localRotation;
        }
        public void Turn(float x, float y = 0, float z = 0) { if (T) T.localRotation = before * Quaternion.Euler(x, y, z) * after; }
    }

    /// <summary>What makes each of the twelve herself: colours, size and temperament. The hat has the same number.</summary>
    public readonly struct FrogStyle
    {
        public readonly Color Skin, Belly, Spots;
        public readonly float Size, Voice, Sleepy, Chatty, Curious, Bouncy;
        FrogStyle(uint skin, uint belly, uint spots, float size, float voice, float sleepy, float chatty, float curious, float bouncy)
        { Skin = Hex(skin); Belly = Hex(belly); Spots = Hex(spots); Size = size; Voice = voice; Sleepy = sleepy; Chatty = chatty; Curious = curious; Bouncy = bouncy; }
        static Color Hex(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        public static readonly FrogStyle[] All =
        {
            new FrogStyle(0x7CC548, 0xFFF0B8, 0x3E8B3F, 1.18f, 1.00f, .3f, .8f, 1.0f, .8f),   // Crumpet: keen, a bit proud
            new FrogStyle(0x2FA39B, 0xDDF7DC, 0x11656E, 1.10f, 1.08f, .2f, .4f, .6f, 1.0f),   // Wellington: ready for anything
            new FrogStyle(0x6FB4EE, 0xF7FBFF, 0x3468BF, 1.02f, 1.22f, .5f, .6f, .9f, .6f),    // Puddle: dreamy
            new FrogStyle(0xF28DA0, 0xFFF0DE, 0xC24A6C, 1.26f, .86f, .7f, 1.0f, .4f, .3f),    // Mildred: has opinions
            new FrogStyle(0x56802F, 0xDDE08A, 0x9CBB4C, .96f, 1.30f, .1f, .5f, 1.0f, 1.0f),   // Gherkin: never still
            new FrogStyle(0x5560B5, 0xE4E1FB, 0xF2C24E, 1.22f, .78f, .6f, .3f, .3f, .2f),     // Sir Damp: dignified
            new FrogStyle(0xE3A052, 0xFFEFC9, 0x86502F, 1.06f, 1.12f, .8f, .5f, .5f, .4f),    // Biscuit: warm and sleepy
            new FrogStyle(0xEC6B3E, 0xFFDCA0, 0x9C3323, .92f, 1.40f, .0f, .7f, .8f, 1.2f),    // Tuppence: fastest, by her own account
            new FrogStyle(0x96A33F, 0xEDEBB0, 0x52702F, 1.34f, .70f, 1.0f, .2f, .3f, .1f),    // Moss: large, slow to wake
            new FrogStyle(0xF6EBD3, 0xFFFFF6, 0xE8676C, 1.12f, .95f, .5f, .7f, .7f, .7f),     // Dollop
            new FrogStyle(0xC3DD3A, 0xFBFFC4, 0x8450A8, .98f, 1.18f, .3f, 1.0f, .8f, .9f),    // Pickle: loud
            new FrogStyle(0x8E4F86, 0xF9D2BC, 0xEF9457, .88f, 1.50f, .2f, .3f, 1.2f, .9f),    // Twig: small, royal
        };
    }

    /// <summary>One frog's skeleton, face and tongue. Takes a pose and wears it; knows nothing about fetching.</summary>
    public sealed class FrogRig
    {
        public readonly Transform Root, Hat;
        public readonly float Size;
        readonly Joint body, eyeL, eyeR, lidL, lidR, thighL, thighR, shinL, shinR, footL, footR, armL, armR, jaw;
        readonly Transform back, head, throat;
        readonly Material skin; static Mesh ball;
        Vector2 eyes;

        // the pose, set every frame before Apply
        public Vector3 Pos; public float Yaw, Pitch, Roll;
        /// <summary>Height factor (width makes up for it) and the smear along the way she is flying.</summary>
        public float Squash = 1, Smear = 1;
        /// <summary>0 folded under, 1 kicked out behind.</summary>
        public float Legs;
        /// <summary>-1 swept back, 0 resting, 1 holding something over her head.</summary>
        public float Arms;
        /// <summary>Lids: -1 astonished, 0 her usual smug self, 1 shut.</summary>
        public float ShutL, ShutR; public float Jaw, Throat;
        public Vector3 Gaze;
        public bool Visible { set => Root.gameObject.SetActive(value); }

        // tongue
        public float Tongue;                  // 0 in .. 1 out
        public Vector3 TongueTip; public float TongueCurl;
        readonly Mesh tongueMesh; readonly GameObject tongueObject; readonly List<Vector3> tv = new List<Vector3>(), tn = new List<Vector3>();
        const int Rings = 12, Sides = 7;

        public FrogRig(int style, float size, int hat)
        {
            var s = FrogStyle.All[style]; Size = size;
            Root = Models.Spawn("frog"); Root.name = "frog " + style;
            skin = new Material(Models.Toon) { name = "frog " + style }; Paint(s.Skin, s.Belly, s.Spots);
            foreach (var r in Root.GetComponentsInChildren<Renderer>()) r.sharedMaterial = skin;
            body = new Joint(Root, "body"); jaw = new Joint(Root, "jaw");
            eyeL = new Joint(Root, "eyeL"); eyeR = new Joint(Root, "eyeR"); lidL = new Joint(Root, "lidL"); lidR = new Joint(Root, "lidR");
            thighL = new Joint(Root, "thighL"); thighR = new Joint(Root, "thighR"); shinL = new Joint(Root, "shinL"); shinR = new Joint(Root, "shinR");
            footL = new Joint(Root, "footL"); footR = new Joint(Root, "footR"); armL = new Joint(Root, "armL"); armR = new Joint(Root, "armR");
            back = Models.Find(Root, "back"); head = Models.Find(Root, "head");

            Hat = Models.Spawn("hat_" + hat); Hat.name = "hat";
            if (Models.Has("hat_" + hat)) Troupe.Take(Hat); else Hat.gameObject.SetActive(false);

            throat = new GameObject("throat").transform; throat.SetParent(body.T ? body.T : Root, false);
            throat.gameObject.AddComponent<MeshFilter>().sharedMesh = ball ? ball : ball = Shapes.Ball(new Color(0, 1, 0), .15f); throat.gameObject.AddComponent<MeshRenderer>().sharedMaterial = skin; Herd.Take(Root, skin);

            tongueMesh = new Mesh { name = "tongue" }; tongueMesh.MarkDynamic();
            tongueObject = new GameObject("tongue"); tongueObject.AddComponent<MeshFilter>().sharedMesh = tongueMesh; tongueObject.AddComponent<MeshRenderer>().sharedMaterial = Models.Toon;
            tongueObject.SetActive(false); BuildTongue();
        }

        public void Paint(Color a, Color b, Color c) { skin.SetColor("_KeyA", a); skin.SetColor("_KeyB", b); skin.SetColor("_KeyC", c); }

        public void Destroy()
        {
            Object.Destroy(Root.gameObject); Object.Destroy(Hat.gameObject); Object.Destroy(tongueObject); Object.Destroy(tongueMesh); Object.Destroy(skin);
        }

        public Quaternion Rotation => Root.rotation;
        public Vector3 Mouth => Root.TransformPoint(0, .255f, .16f);
        public Vector3 Back => back ? back.position : Root.TransformPoint(0, .42f, -.1f);
        public Vector3 Crown => head ? head.position : Root.TransformPoint(0, .55f, 0);
        public Vector3 EyeL => eyeL.T ? eyeL.T.position : Crown;

        public void Apply(float dt)
        {
            var rot = Quaternion.Euler(Pitch, Yaw, Roll); var pivot = Vector3.up * (.22f * Size);
            float wide = 1 / Mathf.Sqrt(Mathf.Max(.2f, Squash)), thin = 1 / Mathf.Sqrt(Smear);
            Root.localScale = new Vector3(wide * thin, Squash * thin, wide * Smear) * Size;
            Root.SetPositionAndRotation(Pos + pivot - rot * pivot, rot);

            var to = Quaternion.Inverse(rot) * (Gaze - Crown);
            var want = new Vector2(Mathf.Clamp(Mathf.Atan2(to.x, Mathf.Max(.05f, to.z)) * Mathf.Rad2Deg, -42, 42), Mathf.Clamp(Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -28, 34));
            eyes = Vector2.Lerp(eyes, want, 1 - Mathf.Exp(-20 * dt));
            eyeL.Turn(-eyes.y, eyes.x); eyeR.Turn(-eyes.y, eyes.x);
            lidL.Turn(ShutL * (ShutL < 0 ? 24 : 66)); lidR.Turn(ShutR * (ShutR < 0 ? 24 : 66)); jaw.Turn(Jaw * 30);

            float e = Legs;
            thighL.Turn(e * 138, -e * 12); thighR.Turn(e * 138, e * 12); shinL.Turn(-e * 138); shinR.Turn(-e * 138); footL.Turn(e * 112); footR.Turn(e * 112);
            float arm = Arms < 0 ? -Arms * 80 : -Arms * 165;
            armL.Turn(arm, 0, Arms > 0 ? -Arms * 16 : 0); armR.Turn(arm, 0, Arms > 0 ? Arms * 16 : 0);

            float puff = Mathf.Clamp(Throat, 0, 1.4f); throat.localScale = new Vector3(1.04f, .8f, .84f) * (.55f + .42f * puff); throat.position = Root.TransformPoint(0, .205f - puff * .016f, .11f + puff * .075f);

            if (Hat.gameObject.activeSelf && !HatLoose) { Hat.SetPositionAndRotation(Crown, rot); Hat.localScale = Root.localScale; }
            DrawTongue();
        }
        /// <summary>The hat has been left behind and is somebody else's problem for a moment.</summary>
        public bool HatLoose;

        // ---------------------------------------------------------------- the tongue: one soft tube bent along a curve

        void BuildTongue()
        {
            var tris = new int[(Rings - 1) * Sides * 6]; var colors = new Color32[Rings * Sides]; int q = 0;
            for (int r = 0; r < Rings - 1; r++)
                for (int s = 0; s < Sides; s++)
                {
                    int a = r * Sides + s, b = r * Sides + (s + 1) % Sides;
                    tris[q++] = a; tris[q++] = b; tris[q++] = a + Sides; tris[q++] = b; tris[q++] = b + Sides; tris[q++] = a + Sides;
                }
            for (int i = 0; i < colors.Length; i++) { tv.Add(Vector3.zero); tn.Add(Vector3.up); colors[i] = Color32.Lerp(new Color32(206, 48, 84, 255), new Color32(250, 92, 134, 255), (i / Sides) / (Rings - 1f)); }
            tongueMesh.SetVertices(tv); tongueMesh.SetNormals(tn); tongueMesh.colors32 = colors; tongueMesh.triangles = tris;
        }

        void DrawTongue()
        {
            bool on = Tongue > .01f; if (tongueObject.activeSelf != on) tongueObject.SetActive(on); if (!on) return;
            Vector3 a = Mouth, c = Vector3.Lerp(a, TongueTip, Tongue), along = c - a; float len = Mathf.Max(.01f, along.magnitude);
            var b = (a + c) * .5f + Vector3.up * (TongueCurl * Mathf.Min(len, 1.2f));
            float thin = Size * Mathf.Lerp(.05f, .03f, Mathf.Clamp01(len / 2)); var side = Vector3.Cross(Vector3.up, along).normalized; if (side.sqrMagnitude < .5f) side = Root.right;
            for (int r = 0; r < Rings; r++)
            {   // rings crowd towards the round tip
                float k = r / (Rings - 1f), u = 1 - (1 - k) * (1 - k * .75f); var p = Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(b, c, u), u); var d = (Vector3.Lerp(b, c, u) - Vector3.Lerp(a, b, u)).normalized;
                var up = Vector3.Cross(d, side).normalized; float tip = Mathf.SmoothStep(0, 1, (u - .7f) / .2f), past = Mathf.Max(0, (u - .9f) / .1f), end = Mathf.Max(.04f, Mathf.Sqrt(1 - past * past));
                float w = thin * (1 + tip * 1.5f) * end, h = thin * (.62f + tip * .7f) * end;
                for (int s = 0; s < Sides; s++)
                {
                    float an = s * Mathf.PI * 2 / Sides; var n = side * Mathf.Cos(an) + up * Mathf.Sin(an); int i = r * Sides + s;
                    tv[i] = p + side * (Mathf.Cos(an) * w) + up * (Mathf.Sin(an) * h); tn[i] = (n * (1.02f - past) + d * past).normalized;
                }
            }
            tongueMesh.SetVertices(tv); tongueMesh.SetNormals(tn); tongueMesh.bounds = new Bounds((a + c) * .5f, Vector3.one * (len * 2 + 1));
        }
    }

    /// <summary>The few simple meshes that are easier to make in code than in Blender. Vertex coloured like the rest.</summary>
    public static class Shapes
    {
        public static Mesh Ball(Color c, float r) => Lathe(c, 16, new Vector2(0, -r), new Vector2(.5f, -.866f) * r, new Vector2(.866f, -.5f) * r, new Vector2(r, 0), new Vector2(.866f, .5f) * r, new Vector2(.5f, .866f) * r, new Vector2(0, r));

        /// <summary>Spins (radius, height) pairs round Y, smooth shaded.</summary>
        public static Mesh Lathe(Color color, int seg, params Vector2[] profile)
        {
            int n = profile.Length, w = seg + 1; var v = new Vector3[n * w]; var nrm = new Vector3[n * w]; var c = new Color[n * w]; var t = new int[(n - 1) * seg * 6]; int q = 0;
            for (int i = 0; i < n; i++)
            {
                var d = profile[Mathf.Min(i + 1, n - 1)] - profile[Mathf.Max(i - 1, 0)]; var slope = new Vector2(d.y, -d.x).normalized;
                for (int k = 0; k < w; k++)
                {
                    float a = k * Mathf.PI * 2 / seg, x = Mathf.Cos(a), z = Mathf.Sin(a);
                    v[i * w + k] = new Vector3(x * profile[i].x, profile[i].y, z * profile[i].x); nrm[i * w + k] = new Vector3(x * slope.x, slope.y, z * slope.x); c[i * w + k] = color;
                    if (i < n - 1 && k < seg) { int p = i * w + k; t[q++] = p; t[q++] = p + w; t[q++] = p + 1; t[q++] = p + 1; t[q++] = p + w; t[q++] = p + w + 1; }
                }
            }
            var m = new Mesh { name = "lathe", vertices = v, normals = nrm, colors = c, triangles = t }; m.RecalculateBounds(); return m;
        }
    }
}
