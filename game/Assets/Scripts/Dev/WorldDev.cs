using System.Text;
using UnityEngine;

namespace Bumbershooter.Dev
{
    /// <summary>Staging helpers for tools/shot.sh: do=Dev.WorldDev.X</summary>
    public static class WorldDev
    {
        /// <summary>Lists every model with its parts and size (Unity space, before it is turned).</summary>
        static void Sizes()
        {
            foreach (var m in Resources.LoadAll<GameObject>("Models"))
            {
                var s = new StringBuilder("[Capture] model " + m.name + ": "); Bounds all = default; bool first = true; int tris = 0;
                foreach (var f in m.GetComponentsInChildren<MeshFilter>(true)) { var b = f.sharedMesh.bounds; b.center = Vector3.Scale(b.center, f.transform.lossyScale) + f.transform.position; b.size = Vector3.Scale(b.size, f.transform.lossyScale); if (first) all = b; else all.Encapsulate(b); first = false; tris += (int)f.sharedMesh.GetIndexCount(0) / 3; }
                foreach (var t in m.GetComponentsInChildren<Transform>(true)) s.Append(t.name).Append(' '); Debug.Log(s.Append($"| x {all.min.x:0.0}..{all.max.x:0.0} y {all.min.y:0.0}..{all.max.y:0.0} z {all.min.z:0.0}..{all.max.z:0.0} tris {tris}"));
            }
        }
        static void Strike() => Game.I.Place.Lightning();
        static void Clear() => Game.I.Place.Clearing = 1;
        static void Half() => Game.I.Place.Clearing = .5f;
        static void Wet() => Game.I.Place.Clearing = 0;
        /// <summary>What phones get: no mirror, the water reflects the painted sky only.</summary>
        static void Phone() { Quality.Set(0); typeof(Quality).GetProperty(nameof(Quality.MirrorLines)).SetValue(null, 0); Game.I.Place.Clearing = .001f; }

        /// <summary>What one frame costs, to the log: every camera rendered on its own with the GPU waited for, the best of many (other things run on this machine).</summary>
        static void Time() => new GameObject("timer").AddComponent<Timer>();

        sealed class Timer : MonoBehaviour
        {
            System.Collections.IEnumerator Start()
            {
                var one = new Texture2D(1, 1, TextureFormat.RGB24, false); var line = new StringBuilder($"[Capture] quality {Quality.Level}:"); var clock = new System.Diagnostics.Stopwatch();
                foreach (var c in FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (!c.targetTexture) continue; float best = 1e9f, cpu = 1e9f;
                    for (int i = 0; i < 40; i++)
                    {
                        yield return new WaitForEndOfFrame(); Sync(); clock.Restart(); c.Render(); float a = (float)clock.Elapsed.TotalMilliseconds; Sync(); best = Mathf.Min(best, (float)clock.Elapsed.TotalMilliseconds); cpu = Mathf.Min(cpu, a);
                        void Sync() { RenderTexture.active = c.targetTexture; one.ReadPixels(new Rect(0, 0, 1, 1), 0, 0); RenderTexture.active = null; }
                    }
                    line.Append($" {c.name} {c.targetTexture.width}x{c.targetTexture.height} {best:0.00} ms (submit {cpu:0.00})");
                }
                Debug.Log(line.Append(" ").Append(SystemInfo.graphicsDeviceName)); Destroy(gameObject);
            }
        }
    }
}
