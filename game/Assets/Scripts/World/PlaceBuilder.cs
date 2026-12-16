using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Bumbershooter
{
    /// <summary>
    /// Puts the props of a place together. This half is the toolbox: spawning by name, gluing everything still into a few meshes,
    /// and the moving parts (sails, vanes, socks, cloth, lamps, clock hands, things that bob). The four compositions are in PlaceBuilder.*.cs.
    /// </summary>
    public sealed partial class PlaceBuilder
    {
        enum Move { Spin, Swing, Nod, Vane, Sock, Bob, Hand, Float, Beam }
        /// <summary>Axis: what it turns round, in its parent's space. For vanes and socks: where it points at rest, in the world.</summary>
        struct Mover { public Transform T; public Move How; public Vector3 At, Axis; public Quaternion Rest; public float A, B, Seed; }

        readonly Foliage plants; readonly List<Mover> movers = new List<Mover>(); readonly List<MeshFilter> still = new List<MeshFilter>(); readonly List<Mesh> made = new List<Mesh>();
        readonly Material glow, cloth, leaf, halo, smoke, shaft, beam; Transform root; AirMesh halos, plumes, rays; System.Random rng;

        public PlaceBuilder(Foliage f)
        {
            plants = f; glow = new Material(Models.Toon) { name = "Toon glow" }; glow.SetFloat("_Wet", 0); glow.SetFloat("_Glow", 1); cloth = new Material(Models.Toon) { name = "Toon cloth" }; cloth.SetFloat("_Sway", 1); cloth.SetFloat("_Cull", 0);
            leaf = new Material(Models.Toon) { name = "Toon leaf" }; leaf.SetFloat("_Leaf", 1); leaf.SetFloat("_Wet", .35f); leaf.SetFloat("_Cull", 0);
            halo = AirMesh.Material(Color.white, new Vector4(1, 1, 0, 0), 1, 0, true, true, 3030); smoke = AirMesh.Material(Color.white, new Vector4(.6f, .5f, -.11f, .01f), 0, 1, false, true, 2970); shaft = AirMesh.Material(Color.white, new Vector4(.25f, 1.3f, .004f, .02f), 1, .8f, false, false, 3035); beam = AirMesh.Material(Color.white, Vector4.zero, 1, 0, false, false, 3025);
        }

        public void Build(int index, Transform into, Mood mood)
        {
            root = into; glow.SetFloat("_Glow", 1); movers.Clear(); still.Clear(); foreach (var m in made) Object.Destroy(m); made.Clear(); rng = new System.Random(1234 + index); halos = new AirMesh(); plumes = new AirMesh(); rays = new AirMesh();
            switch (index) { case 0: Bottom(); break; case 1: Row(); break; case 2: Gale(); break; default: Eye(); break; }
            Glue(); plants.Settle(); Soft("halos", halos, halo); Soft("smoke", plumes, smoke); Soft("shafts", rays, shaft);
        }

        public void Dress(Mood m) { glow.SetFloat("_Glow", m.GlowPower); Troupe.Lamps(m.GlowPower); halo.SetVector("_Tint", new Vector4(1, 1, 1, Mathf.Clamp01(m.GlowPower * .4f))); }

        // ---------------------------------------------------------------- spawning
        float Rnd(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static Color Hex(string h) => Mood.Hex(h);

        /// <summary>
        /// A model by name. yaw 0 = it looks at +Z, away from you; 180 = it faces you. Parts find their own motion by name.
        /// moving: something will move the whole thing, so it is not glued to the scenery. Null while the model does not exist.
        /// </summary>
        Transform Prop(string name, float x, float z, float yaw = 180, float scale = 1, float y = 0, bool moving = false)
        {
            if (!Models.Has(name)) return null;
            var t = Models.Spawn(name, root, new Vector3(x, y, z), yaw, scale);
            foreach (var f in t.GetComponentsInChildren<MeshFilter>())
            {
                string n = f.name; var r = f.GetComponent<MeshRenderer>(); r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; bool part = true;
                if (n.StartsWith("glow")) { r.sharedMaterial = glow; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                else if (n.StartsWith("cloth")) r.sharedMaterial = cloth;
                else if (name.StartsWith("willow") || name.StartsWith("alder")) r.sharedMaterial = leaf;
                else part = n == "sails" || n == "vane" || n == "sock" || n == "head" || n == "tail" || n == "swing" || n == "pendulum" || n.StartsWith("lamp") || n.StartsWith("clockhand");
                if (n == "sails") Turn(t, f, Move.Spin, 9); else if (n == "vane") Turn(t, f, Move.Vane, 1); else if (n == "sock") Turn(t, f, Move.Sock, 1);
                else if (n == "head") Turn(t, f, Move.Nod, 38, up: true); else if (n == "tail") Turn(t, f, Move.Swing, 24); else if (n == "pendulum") Turn(t, f, Move.Swing, 12);
                else if (n == "swing" || n == "cloth_swing" || n == "cloth_sign") Turn(t, f, Move.Swing, 9); else if (n.StartsWith("clockhand")) Turn(t, f, Move.Hand, n.EndsWith("m") ? 6 : .5f);
                if (!moving && (!part && r.sharedMaterial == Models.Toon || r.sharedMaterial == glow)) still.Add(f);
            }
            return t;
        }

        void Turn(Transform holder, MeshFilter f, Move how, float a, bool up = false)
        {
            var t = f.transform; var axis = how == Move.Vane ? holder.right : how == Move.Sock ? -holder.right : Quaternion.Inverse(t.parent.rotation) * (up ? Vector3.up : holder.forward);
            movers.Add(new Mover { T = t, How = how, Axis = axis, Rest = how == Move.Vane || how == Move.Sock ? t.rotation : t.localRotation, A = a, Seed = Rnd(0, 50) });
        }
        void Add(Transform t, Move how, float a, float b = 0) => movers.Add(new Mover { T = t, How = how, At = t.localPosition, Rest = t.localRotation, A = a, B = b, Seed = Rnd(0, 50) });

        /// <summary>A floating prop that bobs and leans (a = metres up and down, lean = degrees).</summary>
        Transform Boat(string name, float x, float z, float yaw, float scale = 1, float a = .05f, float lean = 2.5f, float y = 0) { var t = Prop(name, x, z, yaw, scale, y, true); if (t) Add(t, Move.Bob, a, lean); return t; }

        /// <summary>Hangs in the air and turns slowly (the Eye).</summary>
        Transform Drift(string name, float x, float y, float z, float yaw, float scale, float a = .7f) { var t = Prop(name, x, z, yaw, scale, y, true); if (t) Add(t, Move.Float, a, Rnd(3, 7)); return t; }

        void Halo(float x, float y, float z, float size, string hex, float strength = .5f) { var c = Hex(hex).linear; c.a = strength; halos.Halo(new Vector3(x, y, z), size, c); }

        /// <summary>Glow round everything on a prop that shines (parts called glow* or lamp*).</summary>
        Transform Lit(Transform t, float size, string hex, float strength = .5f)
        {
            if (t) foreach (var r in t.GetComponentsInChildren<MeshRenderer>()) if (r.name.StartsWith("glow") || r.name.StartsWith("lamp")) { var c = r.bounds.center; Halo(c.x, c.y, c.z, size, hex, strength); }
            return t;
        }

        /// <summary>Chimney smoke, leaning with the wind.</summary>
        void Smoke(float x, float y, float z, float high = 7, float strength = .5f) { var c = Color.Lerp(Hex("FFF4E8"), Hex("B9A8CC"), .5f).linear; c.a = strength; plumes.Plume(new Vector3(x, y, z), new Vector3(high * .75f, high, 0), .22f, high * .2f, c); }

        void Soft(string name, AirMesh mesh, Material mat) { if (mesh.Empty) return; var m = mesh.Done(name); made.Add(m); Static(name, m, mat); }

        Transform Static(string name, Mesh mesh, Material mat)
        {
            var g = new GameObject(name); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; return g.transform;
        }

        // ---------------------------------------------------------------- planting
        /// <summary>An oval bed of plants. Keeps out of the middle, where brollies land.</summary>
        void Bed(string names, float x, float z, float rx, float rz, int count, float small = .8f, float big = 1.25f, float tall = 1)
        {
            var list = names.Split(' ');
            for (int i = 0; i < count; i++)
            {
                float a = Rnd(0, Mathf.PI * 2), d = Mathf.Sqrt(Rnd(0, 1)), px = x + Mathf.Cos(a) * d * rx, pz = z + Mathf.Sin(a) * d * rz; if (Mathf.Abs(px) < 13.6f && pz > -2.5f && pz < 27 || px * px + pz * pz < 9) continue;
                plants.Sow(list[rng.Next(list.Length)], new Vector3(px, -.05f, pz), Rnd(0, 360), Rnd(small, big) * (1.12f - .3f * d), tall * Rnd(.88f, 1.15f));
            }
        }

        // ---------------------------------------------------------------- far away
        /// <summary>A painted line of hills, woods or cloud far off: a curved curtain with a rounded top. yaws in degrees.</summary>
        void Ridge(float radius, float from, float to, float height, float bumps, float rough, string low, string high, int seed)
        {
            int n = Mathf.Max(8, (int)((to - from) * 1.1f)); const int rows = 6; var v = new List<Vector3>(); var nrm = new List<Vector3>(); var c = new List<Color>(); var t = new List<int>(); Color a = Hex(low), b = Hex(high);
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n, yaw = Mathf.Lerp(from, to, k), ends = Mathf.SmoothStep(0, 1, Mathf.Min(k, 1 - k) * 5), x = yaw * bumps * .05f + seed * 17.3f; var d = new Vector3(Mathf.Sin(yaw * Mathf.Deg2Rad), 0, Mathf.Cos(yaw * Mathf.Deg2Rad));
                float h = height * ends * (.35f + .65f * Mathf.PerlinNoise(x, seed)) * (1 + rough * (Mathf.PerlinNoise(x * 6.1f, seed + 4) - .5f) + rough * .5f * (Mathf.PerlinNoise(x * 17, seed + 9) - .5f));
                for (int r = 0; r < rows; r++) { float u = r / (rows - 1f), up = Mathf.Sin(u * Mathf.PI * .5f); v.Add(d * (radius + (1 - Mathf.Cos(u * Mathf.PI * .5f)) * height * 2.2f) + Vector3.up * (-.6f + (h + .6f) * up)); nrm.Add((-d * (1 - u * .8f) + Vector3.up * (.25f + u)).normalized); var q = Color.Lerp(a, b, u * u * .8f + .2f * Mathf.PerlinNoise(x * 9, u * 3)); q.a = .6f + .4f * u; c.Add(q); }
            }
            for (int i = 0; i < n; i++) for (int r = 0; r < rows - 1; r++) { int q = i * rows + r, e = q + rows; t.Add(q); t.Add(q + 1); t.Add(e); t.Add(e); t.Add(q + 1); t.Add(e + 1); }
            var m = new Mesh { name = "ridge" }; m.SetVertices(v); m.SetNormals(nrm); m.SetColors(c); m.SetTriangles(t, 0); made.Add(m); Troupe.Take(Static("ridge", m, Models.Toon), false);
        }

        // ---------------------------------------------------------------- gluing
        /// <summary>Everything that never moves becomes a few meshes, what is far away sorted by direction. What moves goes to the Troupe. So a whole town is a dozen draw calls.</summary>
        void Glue()
        {
            var groups = new Dictionary<int, List<CombineInstance>>();
            foreach (var f in still)
            {
                var p = f.transform.position; int key = f.GetComponent<MeshRenderer>().sharedMaterial == glow ? 16 : p.sqrMagnitude < 45 * 45 ? 0 : 8 + (int)((Mathf.Atan2(p.x, p.z) / Mathf.PI + 1) * 4) % 8; if (!groups.TryGetValue(key, out var list)) groups[key] = list = new List<CombineInstance>();
                for (int s = 0; s < f.sharedMesh.subMeshCount; s++) list.Add(new CombineInstance { mesh = f.sharedMesh, subMeshIndex = s, transform = f.transform.localToWorldMatrix }); f.GetComponent<MeshRenderer>().enabled = false; Object.Destroy(f.gameObject.GetComponent<MeshRenderer>()); Object.Destroy(f);
            }
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>()) Troupe.Take(r, r.transform.position.sqrMagnitude < 36 * 36);
            foreach (var pair in groups)
            {
                var m = new Mesh { name = "glued " + pair.Key, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; m.CombineMeshes(pair.Value.ToArray(), true, true); made.Add(m); bool shines = pair.Key >= 16;
                if (shines) { var seeds = new List<Vector2>(m.vertexCount); foreach (var c in pair.Value) { var at = c.transform.GetPosition(); float s = Mathf.Repeat(at.x * .137f + at.y * .71f + at.z * .319f, 1); for (int i = 0, n = c.mesh.vertexCount; i < n; i++) seeds.Add(new Vector2(s, 0)); } if (seeds.Count == m.vertexCount) m.SetUVs(1, seeds); }
                var t = Static(m.name, m, shines ? glow : Models.Toon); if (pair.Key >= 8) t.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; else Water.Wade(t);
            }
            still.Clear();
        }

        // ---------------------------------------------------------------- moving
        static float Heading(Vector3 v) => Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg;
        public void Tick(float dt, Place place)
        {
            float t = Clock.Now, gust = place.Gust; var wind = place.Wind; float to = Mathf.Atan2(wind.x, wind.z) * Mathf.Rad2Deg;
            for (int i = 0; i < movers.Count; i++)
            {
                var m = movers[i]; float s = m.Seed; if (!m.T) continue;
                switch (m.How)
                {
                    case Move.Spin: m.B += dt * m.A * (1 + gust * 2.2f); m.T.localRotation = Quaternion.AngleAxis(m.B, m.Axis) * m.Rest; movers[i] = m; break;
                    case Move.Hand: m.B += dt * m.A; m.T.localRotation = Quaternion.AngleAxis(m.B, m.Axis) * m.Rest; movers[i] = m; break;
                    case Move.Swing: m.T.localRotation = Quaternion.AngleAxis(Mathf.Sin(t * 2.1f + s) * m.A * (.35f + gust * .8f) + Mathf.Sin(t * 3.7f + s * 2) * m.A * .3f, m.Axis) * m.Rest; break;
                    case Move.Nod: m.B = Mathf.Lerp(m.B, (Mathf.PerlinNoise(Mathf.Floor(t / 4.5f + s), s) * 2 - 1) * m.A, Clock.Ease(1.6f)); m.T.localRotation = Quaternion.AngleAxis(m.B, m.Axis) * m.Rest; movers[i] = m; break;      // looks round, thinks about it, looks somewhere else
                    case Move.Vane: m.T.rotation = Quaternion.AngleAxis(to + 180 - Heading(m.Axis) + Mathf.Sin(t * 1.3f + s) * (6 + 14 * gust) + Mathf.Sin(t * 4.1f + s) * 4 * gust, Vector3.up) * m.Rest; break;
                    case Move.Sock: m.T.rotation = Quaternion.AngleAxis(to + Mathf.Sin(t * 1.7f + s) * 9 - Heading(m.Axis), Vector3.up) * Quaternion.AngleAxis(Mathf.Lerp(30, -2, gust) + Mathf.Sin(t * 5 + s) * 4, Vector3.Cross(Vector3.up, m.Axis)) * m.Rest; break;
                    case Move.Beam: m.T.localRotation = Quaternion.Euler(0, t * m.A, 0); break;
                    case Move.Bob: m.T.localPosition = m.At + Vector3.up * (Mathf.Sin(t * 1.15f + s) * m.A); m.T.localRotation = m.Rest * Quaternion.Euler(Mathf.Sin(t * .9f + s * 2) * m.B, Mathf.Sin(t * .23f + s) * m.B * 1.5f, Mathf.Sin(t * 1.25f + s * 3) * m.B * 1.2f); break;
                    case Move.Float: m.T.localPosition = m.At + new Vector3(Mathf.Sin(t * .21f + s) * m.A * .6f, Mathf.Sin(t * .47f + s) * m.A, Mathf.Cos(t * .17f + s) * m.A * .6f); m.T.localRotation = m.Rest * Quaternion.Euler(Mathf.Sin(t * .31f + s) * m.B, Mathf.Sin(t * .09f + s) * m.B * 3, Mathf.Cos(t * .27f + s) * m.B); break;
                }
            }
        }
    }
}
