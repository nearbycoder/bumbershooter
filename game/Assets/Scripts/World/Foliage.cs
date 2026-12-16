using System.Collections.Generic;
using UnityEngine;

namespace Bumbershooter
{
    /// <summary>Plants by the hundred: one instanced draw per patch and species, swaying in the shader with the gusts that cross the water.</summary>
    public sealed class Foliage
    {
        const int Slice = 400;
        sealed class Patch { public Mesh Mesh; public Matrix4x4[] At; public int Count; public Bounds Box; public bool Near; }
        readonly List<Patch> patches = new List<Patch>(); readonly Material mat = new Material(Shader.Find("Bumber/Foliage")) { enableInstancing = true };
        readonly Dictionary<string, List<Matrix4x4>> sown = new Dictionary<string, List<Matrix4x4>>();

        public void Clear() { patches.Clear(); sown.Clear(); }

        /// <summary>Plants one. name is a model with a single mesh; missing models are skipped.</summary>
        public void Sow(string name, Vector3 at, float yaw, float scale, float tall = 1)
        {
            if (!sown.TryGetValue(name, out var list)) sown[name] = list = new List<Matrix4x4>();
            list.Add(Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), new Vector3(scale, scale * tall, scale)));
        }

        /// <summary>Call after the last Sow: sorts plants into patches by direction, so the ones behind you cost nothing.</summary>
        public void Settle()
        {
            foreach (var pair in sown)
            {
                var source = Resources.Load<GameObject>("Models/" + pair.Key); var filter = source ? source.GetComponentInChildren<MeshFilter>() : null; if (!filter) continue;
                var mesh = filter.sharedMesh; var turn = Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0)) * filter.transform.localToWorldMatrix;
                float Sector(Matrix4x4 m) => Mathf.Floor((Mathf.Atan2(m.m03, m.m23) / Mathf.PI + 1) * 4) * 1000 + Mathf.Sqrt(m.m03 * m.m03 + m.m23 * m.m23);
                var all = pair.Value; all.Sort((a, b) => Sector(a).CompareTo(Sector(b)));
                for (int s = 0; s < all.Count;)
                {
                    int e = s; float sector = Mathf.Floor(Sector(all[s]) / 1000); while (e < all.Count && e - s < Slice && Mathf.Floor(Sector(all[e]) / 1000) == sector) e++;
                    var p = new Patch { Mesh = mesh, At = all.GetRange(s, e - s).ToArray(), Count = e - s, Box = new Bounds(all[s].GetColumn(3), Vector3.one) };
                    for (int i = 0; i < p.Count; i++) p.At[i] *= turn;
                    foreach (var m in p.At) { var c = (Vector3)m.GetColumn(3); p.Box.Encapsulate(c + Vector3.one * 2); p.Box.Encapsulate(c + new Vector3(-2, 4, -2)); }
                    // shuffled, so a lower density thins a patch evenly
                    for (int i = p.Count - 1; i > 0; i--) { int j = Random.Range(0, i + 1); (p.At[i], p.At[j]) = (p.At[j], p.At[i]); }
                    patches.Add(p); s = e;
                }
            }
            sown.Clear();
        }

        public void Draw(Camera cam)
        {
            var rp = new RenderParams(mat) { receiveShadows = true, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off };
            foreach (var p in patches) { rp.worldBounds = p.Box; Graphics.RenderMeshInstanced(rp, p.Mesh, 0, p.At, Mathf.Max(1, (int)(p.Count * Quality.Density))); }
        }
    }
}
