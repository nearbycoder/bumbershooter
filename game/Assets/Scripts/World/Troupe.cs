using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bumbershooter
{
    /// <summary>
    /// Everything that moves and exists only once (friends, hats, boats, drifting islands, shop signs) in one or two draw calls. The models keep their
    /// transforms but not their renderers: their meshes are copied into one, every corner remembers its part, and Bumber/Toon (_PUPPET) puts it where that part is now.
    /// For things that come in numbers there is Herd.
    /// </summary>
    public sealed class Troupe
    {
        const int Most = 64;                                              // parts in one draw: 3 rows each, 3 kB, less than any GLES3 chip allows
        struct Part { public Transform At; public Mesh Mesh; public float Glow, Sway; }
        sealed class Act { public Mesh Mesh; public RenderParams With; public int First, Count; public readonly Vector4[] Rows = new Vector4[Most * 3]; }
        struct Corner { public Vector3 P, N; public Color32 C; public Vector4 Q; }       // Q: flicker seed, glow, sway, part

        /// <summary>Near: casts shadows and stands in the water. Far: neither.</summary>
        static readonly Troupe near = new Troupe { wades = true }, far = new Troupe();
        static readonly int Bones = Shader.PropertyToID("_Bones"), GlowId = Shader.PropertyToID("_Glow"), SwayId = Shader.PropertyToID("_Sway"), LeafId = Shader.PropertyToID("_Leaf");
        readonly List<Part> parts = new List<Part>(); readonly List<Act> acts = new List<Act>(); bool wades, stale; static Material mat;

        /// <summary>From now on these are drawn with the troupe, until somebody destroys them. Plain, glowing and cloth parts come along, anything else keeps its renderer.</summary>
        public static void Take(Transform root, bool close = true)
        {
            if (root) foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true)) Take(r, close);
        }
        public static void Take(MeshRenderer r, bool close)
        {
            var m = r.sharedMaterial; var mesh = r.GetComponent<MeshFilter>().sharedMesh; if (!r.enabled || !mesh || !m || m.shader != Models.Toon.shader || m.GetFloat(LeafId) > 0) return;
            var t = close ? near : far; t.parts.Add(new Part { At = r.transform, Mesh = mesh, Glow = m.GetFloat(GlowId) > 0 ? 1 : 0, Sway = m.GetFloat(SwayId) }); t.stale = true; r.enabled = false;
        }

        /// <summary>How brightly the lamps of this place burn.</summary>
        public static void Lamps(float power) { Ready(); mat.SetFloat(GlowId, power); }
        static void Ready() { if (mat) return; mat = new Material(Models.Toon) { name = "Troupe" }; mat.EnableKeyword("_PUPPET"); }

        public static void Draw() { far.Show(); near.Show(); }
        /// <summary>Only the scenery, for the still panorama (Water.Film).</summary>
        public static void DrawFar() => far.Show();

        void Show()
        {
            if (!stale) for (int i = 0; i < parts.Count; i++) if (!parts[i].At) { stale = true; break; }
            if (stale) Rehearse();
            foreach (var a in acts)
            {
                for (int i = 0, n = 0; i < a.Count; i++)
                {
                    var t = parts[a.First + i].At; if (!t.gameObject.activeInHierarchy) { a.Rows[n++] = default; a.Rows[n++] = default; a.Rows[n++] = default; continue; }
                    var m = t.localToWorldMatrix; a.Rows[n++] = m.GetRow(0); a.Rows[n++] = m.GetRow(1); a.Rows[n++] = m.GetRow(2);
                }
                a.With.matProps.SetVectorArray(Bones, a.Rows); Graphics.RenderMesh(a.With, a.Mesh, 0, Matrix4x4.identity);
            }
        }

        static readonly List<Corner> corners = new List<Corner>(); static readonly List<int> tris = new List<int>(), one = new List<int>(); static readonly List<Vector3> p = new List<Vector3>(), n = new List<Vector3>(); static readonly List<Color32> c = new List<Color32>();
        void Rehearse()
        {
            stale = false; Ready(); parts.RemoveAll(x => !x.At); foreach (var a in acts) Object.Destroy(a.Mesh); acts.Clear();
            for (int first = 0; first < parts.Count; first += Most)
            {
                var act = new Act { First = first, Count = Mathf.Min(Most, parts.Count - first), With = new RenderParams(mat) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 600), matProps = new MaterialPropertyBlock(), shadowCastingMode = wades ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, layer = wades ? Water.Wades : 0 } };
                corners.Clear(); tris.Clear();
                for (int i = 0; i < act.Count; i++)
                {
                    var part = parts[first + i]; var m = part.Mesh; m.GetVertices(p); m.GetNormals(n); m.GetColors(c); int from = corners.Count; var at = part.At.position; float seed = Mathf.Repeat(at.x * .137f + at.y * .71f + at.z * .319f, 1); bool both = part.Sway > 0;
                    for (int side = 0; side < (both ? 2 : 1); side++)            // cloth has two sides: a copy that looks the other way
                    {
                        for (int v = 0; v < p.Count; v++) corners.Add(new Corner { P = p[v], N = side == 0 ? n[v] : -n[v], C = v < c.Count ? c[v] : new Color32(255, 255, 255, 255), Q = new Vector4(seed, part.Glow, part.Sway, i) });
                        for (int s = 0; s < m.subMeshCount; s++) { m.GetTriangles(one, s); for (int k = 0; k < one.Count; k += 3) { tris.Add(from + one[k]); tris.Add(from + one[k + 1 + side]); tris.Add(from + one[k + 2 - side]); } }
                        from = corners.Count;
                    }
                }
                var mesh = act.Mesh = new Mesh { name = "troupe" }; mesh.SetVertexBufferParams(corners.Count, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4));
                mesh.SetVertexBufferData(corners, 0, 0, corners.Count); mesh.indexFormat = corners.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16; mesh.SetTriangles(tris, 0, false); mesh.bounds = act.With.worldBounds; mesh.UploadMeshData(true); acts.Add(act);
            }
        }
    }
}
