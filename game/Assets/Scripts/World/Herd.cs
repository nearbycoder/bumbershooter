using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bumbershooter
{
    /// <summary>
    /// Figures that come in numbers (frogs, lily pads, weathervanes) are built from the same few parts. Their own renderers stay silent and every
    /// part is drawn once for all of them: nine frogs are nine draw calls instead of eighty, in the picture, in the mirror and in the shadows.
    /// </summary>
    public static class Herd
    {
        const int Most = 32;
        sealed class Kin { public Mesh Mesh; public RenderParams With; public readonly Matrix4x4[] At = new Matrix4x4[Most]; public readonly Vector4[] A = new Vector4[Most], B = new Vector4[Most], C = new Vector4[Most]; public int N; }
        sealed class Figure { public Transform Root; public Material Skin; public Vector4 A, B, C; public readonly List<Transform> Parts = new List<Transform>(); public readonly List<Kin> Kin = new List<Kin>(); }
        static readonly List<Figure> figures = new List<Figure>(); static readonly Dictionary<Mesh, Kin> kins = new Dictionary<Mesh, Kin>(); static readonly List<Kin> all = new List<Kin>();
        static readonly int KeyA = Shader.PropertyToID("_KeyA"), KeyB = Shader.PropertyToID("_KeyB"), KeyC = Shader.PropertyToID("_KeyC");

        /// <summary>From now on these parts are drawn with their kind. Colours follow the skin, or stay as Models.Tint left them. Hide the whole figure, not a part of it. wades: it stands in the water, see Water.Wades.</summary>
        public static void Take(Transform root, Material skin = null, bool wades = false)
        {
            var f = new Figure { Root = root, Skin = skin }; MaterialPropertyBlock tint = null;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh; if (!mesh || mesh.subMeshCount != 1) continue;
                if (!skin && tint == null) { r.GetPropertyBlock(tint = new MaterialPropertyBlock()); f.A = tint.GetVector(KeyA); f.B = tint.GetVector(KeyB); f.C = tint.GetVector(KeyC); }
                if (!kins.TryGetValue(mesh, out var kin)) { kins[mesh] = kin = new Kin { Mesh = mesh, With = new RenderParams(Models.Toon) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 600), matProps = new MaterialPropertyBlock(), shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, layer = wades ? Water.Wades : 0 } }; all.Add(kin); }
                r.enabled = false; f.Parts.Add(r.transform); f.Kin.Add(kin);
            }
            figures.Add(f);
        }

        public static void Draw()
        {
            for (int i = figures.Count - 1; i >= 0; i--)
            {
                var f = figures[i]; if (!f.Root) { figures.RemoveAt(i); continue; }
                if (!f.Root.gameObject.activeInHierarchy) continue;
                if (f.Skin) { f.A = f.Skin.GetColor(KeyA).linear; f.B = f.Skin.GetColor(KeyB).linear; f.C = f.Skin.GetColor(KeyC).linear; }
                for (int p = 0; p < f.Parts.Count; p++)
                {
                    var k = f.Kin[p]; if (k.N == Most) Flush(k);
                    k.At[k.N] = f.Parts[p].localToWorldMatrix; k.A[k.N] = f.A; k.B[k.N] = f.B; k.C[k.N++] = f.C;
                }
            }
            for (int i = 0; i < all.Count; i++) if (all[i].N > 0) Flush(all[i]);
        }

        static void Flush(Kin k)
        {
            var b = k.With.matProps; b.SetVectorArray(KeyA, k.A); b.SetVectorArray(KeyB, k.B); b.SetVectorArray(KeyC, k.C); Graphics.RenderMeshInstanced(k.With, k.Mesh, 0, k.At, k.N); k.N = 0;
        }
    }
}
