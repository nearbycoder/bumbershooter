using System.Collections.Generic;
using UnityEngine;

namespace Bumbershooter
{
    /// <summary>Loads Blender models by name from Resources/Models and gives them the toon material.</summary>
    public static class Models
    {
        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
        static Material toon;
        public static Material Toon => toon ? toon : toon = new Material(Shader.Find("Bumber/Toon")) { name = "Toon", enableInstancing = true };

        public static bool Has(string name) => Load(name);
        static GameObject Load(string name)
        {
            if (!cache.TryGetValue(name, out var m) || !m) cache[name] = m = Resources.Load<GameObject>("Models/" + name);
            return m;
        }

        /// <summary>
        /// A holder with the model inside it. Move, turn and scale the holder, never the model root.
        /// Blender models face -Z in Unity, so the model is turned to make the holder's +Z its front.
        /// A missing model becomes a small magenta-free grey capsule so the game still runs.
        /// </summary>
        public static Transform Spawn(string name, Transform parent = null, Vector3 pos = default, float yaw = 0, float scale = 1)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(parent, false);
            holder.localPosition = pos; holder.localRotation = Quaternion.Euler(0, yaw, 0); holder.localScale = Vector3.one * scale;
            var prefab = Load(name);
            var turn = new GameObject("turn").transform; turn.SetParent(holder, false); turn.localRotation = Quaternion.Euler(0, 180, 0);
            if (prefab)
            {
                var m = Object.Instantiate(prefab, turn); m.name = name;
                foreach (var r in m.GetComponentsInChildren<Renderer>())
                {
                    var mats = new Material[r.sharedMaterials.Length]; for (int i = 0; i < mats.Length; i++) mats[i] = Toon;
                    r.sharedMaterials = mats;
                }
            }
            else
            {
                var f = GameObject.CreatePrimitive(PrimitiveType.Capsule); Object.Destroy(f.GetComponent<Collider>());
                f.transform.SetParent(turn, false); f.transform.localPosition = Vector3.up * .5f; f.transform.localScale = Vector3.one * .5f;
                f.GetComponent<Renderer>().sharedMaterial = Toon;
            }
            return holder;
        }

        public static Mesh MeshOf(string name, string child = null)
        {
            var p = Load(name); if (!p) return null;
            foreach (var f in p.GetComponentsInChildren<MeshFilter>(true)) if (child == null || f.name == child) return f.sharedMesh;
            return null;
        }

        public static Transform Find(Transform root, string name)
        {
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++) { var t = Find(root.GetChild(i), name); if (t) return t; }
            return null;
        }

        static readonly int KeyA = Shader.PropertyToID("_KeyA"), KeyB = Shader.PropertyToID("_KeyB"), KeyC = Shader.PropertyToID("_KeyC");
        /// <summary>Recolours the key-coloured parts of a model (see DESIGN.md, vertex colour convention).</summary>
        public static void Tint(Transform root, Color a, Color b, Color c)
        {
            var block = new MaterialPropertyBlock();
            foreach (var r in root.GetComponentsInChildren<Renderer>(true)) { r.GetPropertyBlock(block); block.SetColor(KeyA, a); block.SetColor(KeyB, b); block.SetColor(KeyC, c); r.SetPropertyBlock(block); }
        }
    }
}
