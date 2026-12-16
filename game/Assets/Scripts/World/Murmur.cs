using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// The rest of the million: clouds of umbrellas far off over the hills, folding and unfolding like starlings. Nobody can reach them and
    /// nothing knows about them, they are weather. In the Eye they go round and round with the wall. Gone for good when the sky empties.
    /// </summary>
    public sealed class Murmur
    {
        const int Flocks = 9, Each = 90, Kinds = 4;
        readonly Matrix4x4[][] at = new Matrix4x4[Kinds][]; readonly Vector4[][] inst = new Vector4[Kinds][]; readonly int[] n = new int[Kinds]; readonly Vector3[] own = new Vector3[Each];
        int place; float here;

        public Murmur()
        {
            for (int k = 0; k < Kinds; k++) { at[k] = new Matrix4x4[Flocks * Each]; inst[k] = new Vector4[Flocks * Each]; }
            for (int i = 0; i < Each; i++) { float y = 1 - (i + .5f) * 2 / Each, r = Mathf.Sqrt(1 - y * y) * (.55f + .45f * Mathf.Repeat(i * .7548f, 1)), a = i * 2.39996f; own[i] = new Vector3(Mathf.Cos(a) * r, y * .8f, Mathf.Sin(a) * r); }
        }
        public void Reset(int newPlace) { place = newPlace; here = 1; }

        public void Draw(Camera cam, bool leaving)
        {
            here = Mathf.MoveTowards(here, leaving ? 0 : 1, Clock.Dt / 7); if (here <= 0) return;
            float t = Clock.Now; var eye = cam.transform.position; var look = cam.transform.forward; int each = Quality.Level == 0 ? Each / 2 : Each; System.Array.Clear(n, 0, Kinds);
            for (int f = 0; f < Flocks; f++)
            {
                // each cloud wanders along the horizon with the wind and comes round again behind your back
                float way = Mathf.Repeat(t * (place == 3 ? .011f : .0045f) * (1 + f * .13f) + f * .618f, 1), yaw = (way - .5f) * 2 * Mathf.PI, far = place == 3 ? 124 + f * 8 : 180 + f % 3 * 22, wide = 17 + f * 3.4f, p = f * 2.1f;
                var mid = new Vector3(Mathf.Sin(yaw) * far, (place == 3 ? 46 + f * 9 : 36 + f * 2 % 7 * 11) + 6 * Mathf.Sin(t * .11f + p), Mathf.Cos(yaw) * far); var along = new Vector3(Mathf.Cos(yaw), 0, -Mathf.Sin(yaw)); if (Vector3.Dot((mid - eye).normalized, look) < .2f) continue;
                for (int i = 0; i < each; i++)
                {
                    // a ball of points pulled long, pinched and turned inside out by three slow waves
                    var o = own[i]; float wave = Mathf.Sin(t * .31f + p + o.x * 2.6f), pinch = .62f + .38f * Mathf.Sin(t * .23f + p * 1.7f + o.x * 3.1f + o.z), seed = Mathf.Repeat(i * .6180f + f * .37f, 1);
                    var pos = mid + along * (o.x * wide * 1.9f) + Vector3.up * ((o.y * pinch + wave * .42f) * wide * .62f) + new Vector3(along.z, 0, -along.x) * (o.z * wide * pinch);
                    int k = (i + f) % Kinds; float size = (.95f + .45f * seed) * Mathf.Clamp01(here * 1.6f - seed * .6f); if (size <= 0) continue;
                    var tilt = Quaternion.Euler(Mathf.Sin(t * .9f + seed * 40) * 24, seed * 360 + t * 14 * (seed - .5f), Mathf.Cos(t * .8f + seed * 23) * 24 - 10);
                    at[k][n[k]] = Matrix4x4.TRS(pos + Vector3.up * ((1 - here) * (1 - here) * 90), tilt, new Vector3(size, size, size)); inst[k][n[k]++] = new Vector4(0, 0, seed, .5f);
                }
            }
            for (int k = 0; k < Kinds; k++) if (n[k] > 0) BrollyLook.Draw(k == 3 ? 0 : place * 3 + k, 0, at[k], inst[k], 0, n[k]);
        }
    }
}
