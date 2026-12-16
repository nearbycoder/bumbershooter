using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bumbershooter
{
    /// <summary>
    /// The town, hung by strings from one enormous umbrella that is made of umbrellas. Knows how to be lifted, how to pour, who waves,
    /// and how to open its one red door. Where it is and who looks at it is decided in Shots.
    /// Its own space: street level at y 0, Nan's door facing +Z.
    /// </summary>
    public sealed class Mizzle
    {
        public const float Rim = 21, Top = 42, Wide = 32;                 // the big umbrella: where its edge and its crown are, and how far it reaches
        public readonly Transform Root; readonly Material glow, cloth, pour, strings, frost; readonly Transform door; readonly Quaternion doorShut; readonly Joint[] arms = new Joint[6]; readonly Joint hour, minute; readonly Transform vane; readonly MeshRenderer pond; readonly Quaternion vaneRest;
        readonly Mesh falls, lines; Matrix4x4 canopy; Vector3 sway;

        struct One { public Vector3 P, Up; public float Yaw, Size, Seed; public int Kind; }
        readonly One[] dome; readonly One[] loose; readonly List<Mesh> made = new List<Mesh>();

        /// <summary>0 dry .. 1 the whole flood running off it.</summary>
        public float Pouring; /// <summary>How much of the dome is there, 0..1: they come from all over to lift it.</summary>
        public float Gathered = 1; /// <summary>0 shut .. 1 wide open.</summary>
        public float DoorOpen; /// <summary>0 shade .. 1 the lamps are lit.</summary>
        public float Lamps = 1;
        /// <summary>The few that hang low are tucked away, for a clear view down.</summary>
        public bool Tidy;
        /// <summary>How much room the lens wants around it, 1 is enough.</summary>
        public float Room = 1;
        public Vector3 DoorAt => door.position;

        // gores of the big umbrella: warm, cool, warm, cool, all the way round
        static readonly int[] Cool = { 4, 1, 2, 6, 4, 7, 6, 7, 8, 8, 10, 11 };
        static readonly int[] Gores = { 0, 4, 3, 2, 9, 4, 5, 0, 4, 3, 10, 5 };

        public Mizzle()
        {
            Root = new GameObject("Mizzle").transform; var town = Models.Spawn("mizzle", Root); var r = new System.Random(7); float F() => (float)r.NextDouble();
            glow = new Material(Models.Toon) { name = "Mizzle glow" }; glow.SetFloat("_Wet", 0); cloth = new Material(Models.Toon) { name = "Mizzle cloth" }; cloth.SetFloat("_Sway", 1); cloth.SetFloat("_Cull", 0);
            pour = new Material(Shader.Find("Bumber/FinalePour")); strings = new Material(Shader.Find("Bumber/FinaleString")); strings.SetVector("_Tint", Mood.Hex("F3E2BE").linear); frost = new Material(Models.Toon) { name = "Mizzle water" }; frost.SetColor("_Color", Mood.Hex("CFEFF4"));
            foreach (var m in town.GetComponentsInChildren<MeshRenderer>()) { if (m.name.StartsWith("glow")) { m.sharedMaterial = glow; m.shadowCastingMode = ShadowCastingMode.Off; } else if (m.name.StartsWith("cloth")) m.sharedMaterial = cloth; else if (m.name == "water") { m.sharedMaterial = frost; pond = m; } }
            door = Models.Find(town, "nansdoor"); doorShut = door ? door.localRotation : Quaternion.identity; for (int i = 0; i < 6; i++) arms[i] = new Joint(town, "wave_" + i); hour = new Joint(town, "clockhand_h"); minute = new Joint(town, "clockhand_m"); vane = Models.Find(town, "vane"); if (vane) vaneRest = vane.rotation;

            int n = Mathf.RoundToInt(Mathf.Lerp(1400, 3000, Mathf.InverseLerp(.4f, 1, Quality.Density))); dome = new One[n]; float big = Mathf.Sqrt(3000f / n);
            for (int i = 0; i < n; i++)
            {   // sunflower seeds on a dome, in gores, with a scalloped hem and no two at the same height
                float k = Mathf.Sqrt((i + .5f) / n), a = i * 2.39996f, gore = Mathf.Repeat(a / 6.28318f, 1) * 12, across = Mathf.Abs(gore % 1 - .5f) * 2, hem = 1 - .07f * (1 - across) * k * k, deep = F(), y = Rim + (Top - Rim) * Mathf.Pow(1 - k * k, .62f) - 1.6f * (1 - across) * k + (deep - .6f) * 3.4f;
                var o = new Vector3(Mathf.Cos(a) * k * Wide * hem, y, Mathf.Sin(a) * k * Wide * hem); var up = new Vector3(o.x, 26 * (1.05f - k * .75f), o.z).normalized + new Vector3(F() - .5f, F() - .5f, F() - .5f) * .7f;
                if (i % 46 == 45) { o.x *= .74f; o.z *= .74f; o.y = Mathf.Lerp(14, 24, F()); up = Vector3.up + up * .2f; }      // a few hang lower, where there is room
                int kind = F() < .2f ? r.Next(12) : Gores[(int)gore % 12]; dome[i] = new One { P = o, Up = up.normalized, Yaw = F() * 6.28f, Size = Mathf.Lerp(1.5f, 2.7f, F()) * big, Seed = F(), Kind = kind };
            }
            loose = new One[Mathf.RoundToInt(n * .16f)];      // the ones still on their way, in five long streams. P: wander round the stream, Up.x: which, Up.y: how far along
            for (int i = 0; i < loose.Length; i++) loose[i] = new One { P = new Vector3(F() - .5f, F() - .5f, F() - .5f) * 2, Up = new Vector3(i % 5, (i + F()) / loose.Length, 0), Yaw = F() * 6.28f, Size = Mathf.Lerp(1.1f, 1.9f, F()), Seed = F(), Kind = r.Next(12) };

            var ends = new List<Vector3>(); foreach (var t in town.GetComponentsInChildren<Transform>()) if (t.name.StartsWith("mizzle_anchor")) ends.Add(Root.InverseTransformPoint(t.position));
            made.Add(lines = Lines(ends, r)); made.Add(falls = Falls(town, r)); Root.gameObject.SetActive(false);
        }

        public bool Visible { set => Root.gameObject.SetActive(value); }
        public void Destroy() { foreach (var m in made) Object.Destroy(m); Object.Destroy(Root.gameObject); Object.Destroy(glow); Object.Destroy(cloth); Object.Destroy(pour); Object.Destroy(strings); Object.Destroy(frost); }

        // ---------------------------------------------------------------- what hangs, and what runs off

        /// <summary>A rope up from every ring on every roof to a knot, and from the knot a string to each umbrella that pulls there.</summary>
        Mesh Lines(List<Vector3> ends, System.Random r)
        {
            var v = new List<Vector3>(); var along = new List<Vector3>(); var k = new List<Vector4>(); var t = new List<int>();
            void Line(Vector3 a, float wa, Vector3 b, float wb, float width, float bow, int steps)
            {
                var d = (b - a).normalized; for (int i = 0; i <= steps; i++) { float u = i / (float)steps; var p = Vector3.Lerp(a, b, u); for (int s = -1; s <= 1; s += 2) { v.Add(p); along.Add(d); k.Add(new Vector4(s, width, Mathf.Lerp(wa, wb, u), bow * 4 * u * (1 - u))); } if (i > 0) { int q = v.Count - 4; t.Add(q); t.Add(q + 1); t.Add(q + 3); t.Add(q); t.Add(q + 3); t.Add(q + 2); } }
            }
            var pulls = new List<int>[ends.Count]; for (int e = 0; e < ends.Count; e++) pulls[e] = new List<int>();
            for (int i = 0; i < dome.Length; i += 4)
            {
                int best = -1; float bd = 1e9f; for (int e = 0; e < ends.Count; e++) { float x = dome[i].P.x * .56f - ends[e].x, z = dome[i].P.z * .5f - ends[e].z, d = x * x + z * z + pulls[e].Count * 1.5f; if (d < bd) { bd = d; best = e; } } if (best >= 0) pulls[best].Add(i);
            }
            for (int e = 0; e < ends.Count; e++)
            {
                if (pulls[e].Count == 0) continue; var mid = Vector3.zero; foreach (int i in pulls[e]) mid += dome[i].P; mid /= pulls[e].Count; var knot = Vector3.Lerp(ends[e], mid, .5f + .12f * (float)r.NextDouble()); Line(ends[e], 0, knot, .75f, .024f, .5f, 6);
                foreach (int i in pulls[e]) Line(knot, .75f, dome[i].P - dome[i].Up * (dome[i].Size * .95f), 1, .009f, .3f, 2);
            }
            var m = new Mesh { name = "strings", indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(along); m.SetUVs(0, k); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.up * 20, Vector3.one * 160); return m;
        }

        /// <summary>Sheets of water off the edge all the way round, and drops off everything underneath.</summary>
        Mesh Falls(Transform town, System.Random r)
        {
            float F() => (float)r.NextDouble(); const int ring = 64; var edge = new Vector3[ring]; var under = new List<Vector3>(); var body = Models.Find(town, "body"); var mesh = body && body.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
            for (int i = 0; i < ring; i++) { float a = i * 6.28318f / ring; edge[i] = new Vector3(Mathf.Cos(a) * 17, -.8f, Mathf.Sin(a) * 14); }
            if (mesh && mesh.isReadable)
            {
                var far = new float[ring];
                foreach (var q in mesh.vertices) { var p = Root.InverseTransformPoint(body.TransformPoint(q)); if (p.y < -1.2f && p.y > -20 && r.Next(26) == 0) under.Add(p); if (p.y > .4f || p.y < -2.6f) continue; int i = (int)Mathf.Repeat(Mathf.Atan2(p.z, p.x) / 6.28318f * ring + .5f, ring); float d = p.x * p.x + p.z * p.z; if (d > far[i]) { far[i] = d; edge[i] = p; } }
            }
            var v = new List<Vector3>(); var side = new List<Vector3>(); var k = new List<Vector4>(); var t = new List<int>(); const int steps = 12;
            for (int i = 0; i < ring; i++)
            {
                if (i % 7 == 5) continue; Vector3 a = edge[i], b = edge[(i + 1) % ring], p = (a + b) * .5f, d = (b - a).normalized; float half = Mathf.Min(1.9f, (b - a).magnitude * Mathf.Lerp(.3f, .85f, F())), seed = F(); int first = v.Count;
                for (int s = 0; s <= steps; s++) { float u = s / (float)steps; u *= u; for (int c = -1; c <= 1; c++) { v.Add(p + Vector3.up * -.1f); side.Add(-d); k.Add(new Vector4(c, u, seed, half)); } }
                for (int s = 0; s < steps; s++) for (int c = 0; c < 2; c++) { int q = first + s * 3 + c; t.Add(q); t.Add(q + 1); t.Add(q + 4); t.Add(q); t.Add(q + 4); t.Add(q + 3); }
            }
            foreach (var p in under) { float seed = F(); int q = v.Count; for (int c = 0; c < 4; c++) { v.Add(p); side.Add(Vector3.right); k.Add(new Vector4(c == 0 || c == 3 ? -1 : 1, c < 2 ? -1 : 1, seed, -1)); } t.Add(q); t.Add(q + 1); t.Add(q + 2); t.Add(q); t.Add(q + 2); t.Add(q + 3); }
            var m = new Mesh { name = "falls", indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetNormals(side); m.SetUVs(0, k); m.SetTriangles(t, 0); m.bounds = new Bounds(Vector3.down * 20, Vector3.one * 160); return m;
        }

        // ---------------------------------------------------------------- every frame

        static float S(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        internal static float Clear(Vector3 at, Vector3 eye, float none, float all) { at -= eye; float d = at.x * at.x + at.y * at.y + at.z * at.z; return d >= all * all ? 1 : d <= none * none ? 0 : (Mathf.Sqrt(d) - none) / (all - none); }

        /// <summary>Puts the town somewhere, tilted a little, and lets everybody on it do what they do.</summary>
        public void Pose(Vector3 at, Quaternion tilt)
        {
            float t = Clock.Now; Root.SetPositionAndRotation(at, tilt); sway = new Vector3(Mathf.Sin(t * .41f) * 1.1f, Mathf.Sin(t * .63f) * .5f, Mathf.Cos(t * .36f) * .9f); canopy = Matrix4x4.TRS(at + sway, Quaternion.Slerp(tilt, Quaternion.identity, .6f) * Quaternion.Euler(Mathf.Sin(t * .36f) * 1.6f, Mathf.Sin(t * .2f) * 2, Mathf.Sin(t * .45f) * 1.6f), Vector3.one);
            for (int i = 0; i < 6; i++) arms[i].Turn(-18 + 12 * Mathf.Sin(t * 1.1f + i), 0, 26 * Mathf.Sin(t * (6.2f + i * .37f) + i * 2) * (.6f + .4f * Mathf.Sin(t * .7f + i * 1.9f)));
            minute.Turn(0, 0, t * 24); hour.Turn(0, 0, t * 2); if (vane) vane.rotation = Quaternion.AngleAxis(28 * Mathf.Sin(t * .8f) + 40 * Mathf.Sin(t * .23f), Vector3.up) * tilt * vaneRest;
            if (door) door.localRotation = Quaternion.AngleAxis(-112 * DoorOpen, door.parent.InverseTransformDirection(tilt * Vector3.up)) * doorShut;
        }

        /// <summary>drift: how far the latecomers have come. eye: nobody gets into the lens. calm: only cool colours, so that one red one can be seen.</summary>
        public void Draw(float drift, Vector3 eye, bool calm)
        {
            if (pond) pond.enabled = Pouring <= 0; glow.SetFloat("_Glow", 1.7f * Lamps); strings.SetMatrix("_Canopy", canopy); pour.SetVector("_Pour", new Vector4(Pouring, 1, 42, Mathf.Clamp01(Pouring * 1.6f)));
            var m = Root.localToWorldMatrix; var rp = new RenderParams(strings) { worldBounds = new Bounds(Root.position, Vector3.one * 260), layer = Water.Layer }; if (Gathered > .6f) Graphics.RenderMesh(rp, lines, 0, m);
            if (Pouring > .01f) { rp.material = pour; Graphics.RenderMesh(rp, falls, 0, m); }

            var sky = Game.I.Sky; float t = Clock.Now, gust = Game.I.Place.Gust; var q = canopy.rotation; Vector3 o = canopy.GetColumn(3), ax = q * Vector3.right, ay = q * Vector3.up, az = q * Vector3.forward; bool all = Gathered >= 1; float breath = 1 + .012f * Mathf.Sin(t * .9f);
            for (int i = 0; i < dome.Length; i++)
            {
                ref var b = ref dome[i]; float a = t * (.9f + b.Seed * .7f) + b.Seed * 40, bob = Mathf.Sin(a), wave = Mathf.Sin(t * 1.25f + b.P.x * .12f + b.P.z * .07f); Vector3 p = b.P, up = b.Up; p.x *= breath; p.z *= breath; p.y += bob * .22f + wave * .5f; up.x += bob * .09f; up.z += Mathf.Cos(a * 1.1f) * .09f; float size = b.Size, yaw = b.Yaw + Mathf.Sin(a * .4f) * .25f;
                if (!all) { float k = S(0, 1, Gathered * 1.7f - b.Seed * .7f); if (k <= 0) continue; size *= Mathf.Min(1, k * 3); float away = (1 - k) * (1 - k); p += new Vector3(p.x * .8f - 60, 22 + 30 * b.Seed, p.z * .8f - 30) * away; yaw += away * 5; }
                up /= Mathf.Sqrt(up.x * up.x + up.y * up.y + up.z * up.z);
                var at = o + ax * p.x + ay * p.y + az * p.z; size *= Clear(at, eye, 1.4f, 3.6f); if (size <= 0 || Tidy && i % 46 == 45) continue;
                sky.DrawExtra(calm ? Cool[b.Kind] : b.Kind, Eruption.Basis(at, ax * up.x + ay * up.y + az * up.z, yaw, size), new Vector4(.04f * wave, 0, b.Seed, .45f + .3f * gust));
            }
            for (int i = 0; i < loose.Length; i++)
            {
                ref var b = ref loose[i]; float u = Mathf.Repeat(b.Up.y + drift * .0045f, 1), a = t * (.7f + b.Seed * .5f) + b.Seed * 50, turn = b.Up.x * 1.2566f + u * 4.4f, far = Wide * Mathf.Lerp(3.6f, .9f, 1 - (1 - u) * (1 - u)), loosely = Mathf.Lerp(11, 4, u);
                var at = o + new Vector3(Mathf.Cos(turn) * far, Mathf.Lerp(-9, Rim + 5, u * u * (3 - 2 * u)) + Mathf.Sin(u * 9 + b.Up.x * 2) * 5, Mathf.Sin(turn) * far) + b.P * loosely; float size = b.Size * Mathf.Min(1, Mathf.Min(u, 1 - u) * 14) * Clear(at, eye, 7 * Room, 14 * Room); if (size <= 0) continue;
                sky.DrawExtra(calm ? Cool[b.Kind] : b.Kind, Eruption.Basis(at, new Vector3(Mathf.Sin(a * 1.3f) * .22f - Mathf.Sin(turn) * .25f, 1, Mathf.Cos(a) * .2f + Mathf.Cos(turn) * .25f).normalized, b.Yaw + t * .15f * (b.Seed - .5f), size), new Vector4(0, 0, b.Seed, .6f));
            }
        }
    }
}
