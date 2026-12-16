using UnityEngine;

namespace Bumbershooter
{
    /// <summary>Nan's front garden: a red door, slippers, a hand over her eyes, and you coming down under the red umbrella. Everything in the town's own space, along her garden path.</summary>
    public sealed class Meeting
    {
        sealed class Doll
        {
            public readonly Transform At; public readonly Joint Head, ArmR, ArmL, LegR, LegL;
            public Doll(string model, Transform town) { At = Models.Spawn(model, town); Head = new Joint(At, "head"); ArmR = new Joint(At, "armR"); ArmL = new Joint(At, "armL"); LegR = new Joint(At, "legR"); LegL = new Joint(At, "legL"); }
        }
        public const float NanTall = 1.18f, YouTall = 1.12f;
        readonly Mizzle town; readonly Doll nan, you; readonly Transform brolly; readonly Vector3 step; readonly Transform shading; readonly Joint shadeArm;

        /// <summary>The doorstep, in the town's space; +Z leads down the path to the gate.</summary>
        public Vector3 Step => step; public Vector3 Gate => step + new Vector3(0, -.34f, 4.1f);
        public Transform Nan => nan.At; public Transform You => you.At;

        public Meeting(Mizzle m, Transform red)
        {
            town = m; brolly = red; nan = new Doll("nan", m.Root); nan.At.localScale = Vector3.one * NanTall; you = new Doll("you", m.Root); you.At.localScale = Vector3.one * YouTall; var d = m.Root.InverseTransformPoint(m.DoorAt); step = new Vector3(d.x - .47f, d.y, d.z); shading = Models.Spawn("nanarm", nan.At); shadeArm = new Joint(shading, "armS");
        }

        static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));

        /// <summary>Nan, t seconds after the door began to open. up: how far back her head goes, 0..1. shade: hand over the eyes.</summary>
        public void PoseNan(float t, float up, float shade, float glad)
        {
            float walk = S(.9f, 3.6f, t), go = walk * 2.35f, stepping = walk > .01f && walk < .99f ? 1 : 0, shuffle = Mathf.Sin(t * 9.5f) * stepping, breath = Mathf.Sin(Clock.Now * 1.7f);
            float down = go < 1.15f ? 0 : -.17f * Mathf.Min(2, Mathf.Floor((go - 1.15f) / .42f + 1)); nan.At.localPosition = step + new Vector3(0, .02f + down * S(0, 1, 1) + Mathf.Abs(shuffle) * .02f, -1.25f + go); nan.At.localRotation = Quaternion.Euler(0, shuffle * 5 - 6 * shade, shuffle * 2.5f);
            float bounce = glad * Mathf.Max(0, Mathf.Sin(Clock.Now * 6)) * .012f; nan.At.localScale = new Vector3(NanTall, NanTall * (1 + .006f * breath + bounce), NanTall);
            nan.Head.Turn(-30 * up + breath * .8f, 5 * Mathf.Sin(Clock.Now * .6f) * (1 - up), 4 * glad * Mathf.Sin(Clock.Now * 1.3f));
            // her own arm is too short to reach her glasses, so on the way up it becomes one that is not
            bool high = shade > .4f; if (shading.gameObject.activeSelf != high) { shading.gameObject.SetActive(high); nan.ArmR.T.gameObject.SetActive(!high); } nan.ArmR.Turn(-150 * shade + 3 * shuffle, 0, -20 * shade); shadeArm.Turn(70 * (1 - shade) + breath, 0, 10 * (1 - shade));
        }

        /// <summary>You, hanging from the red one by one arm. air: 1 high up, 0 standing on the path. big: from far away it is allowed to be larger than it is.</summary>
        public void PoseYou(Vector3 at, float yaw, float air, float swing, float lookUp, float big)
        {
            float t = Clock.Now, dangle = Mathf.Sin(t * 2.1f) * 12 * air; var rot = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(swing * .7f, 0, 5 * air * Mathf.Sin(t * 1.3f)); you.At.localPosition = at; you.At.localRotation = rot;
            you.LegR.Turn(-16 * air + dangle - swing, 0, -3 * air); you.LegL.Turn(-6 * air - dangle * .8f - swing * .6f, 0, 4 * air); you.Head.Turn(-lookUp, 0, 3 * Mathf.Sin(t * .9f)); you.ArmL.Turn(-10 * air + 4 * Mathf.Sin(t * 1.9f), 0, 18 * air); you.ArmR.Turn(2 * Mathf.Sin(t * 1.3f) * air, 0, 0);
            var grip = new Vector3(.150f, 1.420f, .060f) * YouTall; var lean = rot * Quaternion.Euler(-4, 0, -6 + 4 * Mathf.Sin(t * 1.3f + .4f)); float size = 1.18f * big;
            if (brolly.parent != town.Root) brolly.SetParent(town.Root, false); brolly.localPosition = at + rot * grip + lean * Vector3.up * (size * .95f); brolly.localRotation = lean * Quaternion.Euler(0, -35 + 8 * Mathf.Sin(t * .7f), 0); brolly.localScale = Vector3.one * size; BrollyLook.SetFold(brolly, .02f * Mathf.Sin(t * 2), .3f + .3f * air);
        }
        public void Show(bool nanToo, bool youToo) { if (nan.At.gameObject.activeSelf != nanToo) nan.At.gameObject.SetActive(nanToo); if (you.At.gameObject.activeSelf != youToo) { you.At.gameObject.SetActive(youToo); brolly.gameObject.SetActive(youToo); } }
    }
}
