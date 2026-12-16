using System.Collections.Generic;
using UnityEngine;

namespace Bumbershooter
{
    /// <summary>Rain, mist, leaves on the wind, updraughts and lightning. Almost everything moves in the shaders; this only feeds them.</summary>
    public sealed class Weather
    {
        readonly Place place; readonly Mesh drops, leaves, petals, mist, column, bolt; readonly Material rain, leafMat, mistMat, columnMat, swirlMat, boltMat; readonly Material[] petalMat = new Material[4]; readonly Mesh swirl;
        Vector3 move; float hang, nextStrike, struck = -9, distance; bool thundered = true;
        /// <summary>Light a strike throws on the world this frame (linear rgb).</summary>
        public Vector4 Flash { get; private set; }
        public Vector3 FlashDirection { get; private set; } = Vector3.forward;
        public float FlashPower { get; private set; }

        public Weather(Place p)
        {
            place = p; rain = new Material(Shader.Find("Bumber/Rain")); leafMat = new Material(Shader.Find("Bumber/Petals")); for (int i = 0; i < 4; i++) petalMat[i] = new Material(leafMat);
            drops = Drops(4600); leaves = Leaves(260, 3); petals = Leaves(130, 7);
            mistMat = AirMesh.Material(Color.white, new Vector4(8, .9f, .012f, .004f), 0, 1, false, false, 2960); columnMat = AirMesh.Material(Color.white, new Vector4(1, .5f, -.22f, .02f), .6f, 1, false, true, 3010); columnMat.SetFloat("_Turn", 1); swirlMat = AirMesh.Material(Color.white, new Vector4(1, .6f, -.18f, 0), .25f, .8f, false, true, 2950);
            boltMat = AirMesh.Material(Color.white, Vector4.zero, 1, 0, false, false, 3020);
            var m = new AirMesh(); m.Ring(34, 3.2f, 48, new Color(1, 1, 1, .34f)); m.Ring(62, 7, 48, new Color(1, 1, 1, .5f)); m.Ring(105, 15, 48, new Color(1, 1, 1, .62f)); mist = m.Done("mist");
            column = Column(); swirl = Swirl(); bolt = new Mesh { name = "bolt" };
        }

        static Mesh Drops(int n)
        {
            var r = new System.Random(5); float F() => (float)r.NextDouble(); var v = new Vector3[n * 4]; var q = new Vector4[n * 4]; var t = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                var p = new Vector3(F(), F(), F()); float seed = F(), layer = i % 10 < 2 ? 0 : i % 10 < 6 ? 1 : 2; int a = i * 4, b = i * 6;
                for (int k = 0; k < 4; k++) { v[a + k] = p; q[a + k] = new Vector4(k == 0 || k == 3 ? -1 : 1, k < 2 ? 0 : 1, seed, layer); }
                t[b] = a; t[b + 1] = a + 1; t[b + 2] = a + 2; t[b + 3] = a; t[b + 4] = a + 2; t[b + 5] = a + 3;
            }
            var m = new Mesh { name = "rain", vertices = v }; m.SetUVs(0, q); m.triangles = t; m.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f); return m;
        }

        /// <summary>Ovals with a pointed tip and a fold down the middle.</summary>
        static Mesh Leaves(int n, int seed)
        {
            var r = new System.Random(seed); float F() => (float)r.NextDouble(); var shape = new[] { new Vector3(0, -.05f, 0), new Vector3(0, -1, .1f), new Vector3(-.66f, -.62f, .3f), new Vector3(-1, -.02f, .5f), new Vector3(-.6f, .6f, .3f), new Vector3(0, 1.1f, .2f), new Vector3(.6f, .6f, .3f), new Vector3(1, -.02f, .5f), new Vector3(.66f, -.62f, .3f) };
            var v = new Vector3[n * 9]; var q = new Vector4[n * 9]; var t = new int[n * 24];
            for (int i = 0; i < n; i++) { var p = new Vector3(F(), F(), F()); float s = F(); int a = i * 9; for (int k = 0; k < 9; k++) { v[a + k] = p; q[a + k] = new Vector4(shape[k].x, shape[k].y, shape[k].z, s); } for (int k = 0; k < 8; k++) { t[i * 24 + k * 3] = a; t[i * 24 + k * 3 + 1] = a + 1 + k; t[i * 24 + k * 3 + 2] = a + 1 + (k + 1) % 8; } }
            var m = new Mesh { name = "leaves", vertices = v }; m.SetUVs(0, q); m.triangles = t; m.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f); return m;
        }

        /// <summary>Five broad pale brush strokes winding up, unit radius at the foot.</summary>
        static Mesh Column()
        {
            var a = new AirMesh(); const int n = 40;
            for (int s = 0; s < 5; s++)
            {
                var l = new List<Vector3>(); var r = new List<Vector3>();
                for (int i = 0; i < n; i++) { float k = i / (n - 1f), an = s * 1.2566f + k * (5.2f + s * .5f), rad = .72f + .75f * k * k + .07f * Mathf.Sin(k * 9 + s), y = .02f + k * (9 + s); var p = new Vector3(Mathf.Cos(an) * rad, y, Mathf.Sin(an) * rad); float w = .25f + 1.5f * Mathf.Sin(k * Mathf.PI * .7f) * (.7f + .15f * s); l.Add(p + Vector3.up * w); r.Add(p - Vector3.up * w); }
                a.Strip(l, r, k => new Color(1, 1, 1, Mathf.Sin(Mathf.PI * Mathf.Pow(k, .6f)) * .42f), 2.2f);
            }
            return a.Done("updraught");
        }

        /// <summary>Foam arms winding in towards the foot of an updraught, flat on the water.</summary>
        static Mesh Swirl()
        {
            var a = new AirMesh(); const int n = 26;
            for (int s = 0; s < 5; s++)
            {
                var l = new List<Vector3>(); var r = new List<Vector3>();
                for (int i = 0; i < n; i++) { float k = i / (n - 1f), an = s * Mathf.PI * 2 / 5 + k * 3.6f, rad = .12f + 1.05f * k, w = .035f + .075f * Mathf.Sin(k * Mathf.PI); var d = new Vector3(Mathf.Cos(an), 0, Mathf.Sin(an)); l.Add(d * (rad - w) + Vector3.up * .02f); r.Add(d * (rad + w) + Vector3.up * .02f); }
                a.Strip(l, r, k => new Color(1, 1, 1, Mathf.Sin(Mathf.PI * Mathf.Pow(k, .8f)) * .85f), 2);
            }
            return a.Done("swirl");
        }

        public void Reset() { struck = -9; move = Vector3.zero; thundered = true; nextStrike = Clock.Now + 5; mistMat.SetVector(Paint, new Vector4(8, .9f, place.Index == 2 ? .05f : .012f, .004f)); Flash = Vector4.zero; FlashPower = 0; Colours(leafMat, Scraps[place.Index]); foreach (var m in petalMat) Colours(m, Petal[place.Index]); }

        static readonly string[][] Scraps = { new[] { "E8B23A", "D9763C", "9DB04A" }, new[] { "E58A4E", "F0D3A8", "B7607E" }, new[] { "F4EDE6", "8FB6A6", "F08CB4" }, new[] { "FFD9A0", "FFB0B4", "FFF4E0" } };
        static readonly string[][] Petal = { new[] { "FFE08A", "FFFFFF", "FFB86B" }, new[] { "FFC98A", "FFF0D8", "FF9E8A" }, new[] { "FFB3D0", "FFFFFF", "BFE6DA" }, new[] { "FFE7A8", "FFFFFF", "FFB8C8" } };

        public void Tick(float dt)
        {
            float still = place.Clearing; hang = place.Stage != null ? 0 : Mathf.MoveTowards(hang, Mathf.SmoothStep(0, 1, still * 1.4f), dt * .7f); var fall = Fall; move += fall * (dt * (1 - hang)) + new Vector3(0, -.05f * dt * hang, 0); if (move.y < -40000) move = Vector3.zero;      // hours on, floats get coarse; nobody sees one frame of rain jump
            float age = Clock.Now - struck; FlashPower = 0;
            if (age < 1.1f)
            {   // two stabs and a glow that dies away inside the cloud
                float f = Mathf.Exp(-age * 16) + (age > .11f ? Mathf.Exp(-(age - .11f) * 9) * .9f : 0) + (age > .34f ? Mathf.Exp(-(age - .34f) * 6) * .4f : 0); if (Player.Calm) f = .22f * Mathf.Sin(age / 1.1f * Mathf.PI); FlashPower = f * 2.4f; float l = f * Mathf.Lerp(1.3f, .55f, distance); Flash = new Vector4(l * .92f, l * .86f, l, 1);
            }
            else Flash = Vector4.zero;
            if (!thundered && age > .5f + distance * 2.4f) { thundered = true; Sfx.At(distance > .45f ? "thunder_far" : "thunder_near", Game.I.Cam.transform.position + FlashDirection * 30, 1 - distance * .45f, Random.Range(.92f, 1.06f)); }
            if (place.Index == 2 && still < .3f && Clock.Now > nextStrike) Strike();
        }

        Vector3 Fall => place.Wind * .42f + Vector3.down * 10.5f;

        /// <summary>A flash somewhere in front (mostly), a bolt if it is close, thunder when the sound gets here.</summary>
        public void Strike()
        {
            struck = Clock.Now; nextStrike = Clock.Now + Random.Range(8f, 21f); thundered = false; distance = Mathf.Pow(Random.value, 1.4f); float yaw = (Random.value < .75f ? Game.I.Player.Yaw : 180) + Random.Range(-48f, 48f);
            FlashDirection = Mood.Direction(new Vector2(yaw, Random.Range(10f, 26f))); Bolt(Mood.Direction(new Vector2(yaw, 0)) * Mathf.Lerp(150, 330, distance));
        }

        readonly List<Vector3> boltL = new List<Vector3>(), boltR = new List<Vector3>();
        void Bolt(Vector3 foot)
        {
            var a = new AirMesh(); var across = new Vector3(foot.z, 0, -foot.x).normalized; float top = foot.magnitude * .56f;
            void Fork(Vector3 from, float down, float width, float lean, int deep)
            {
                boltL.Clear(); boltR.Clear(); var p = from; int n = Mathf.Max(5, (int)(down / top * 26)); Vector3 branch = default; float left = 0;
                for (int i = 0; i < n; i++) { float w = width * (1 - .55f * i / n); boltL.Add(p - across * w); boltR.Add(p + across * w); if (i == n / 3) { branch = p; left = down * (1 - i / (float)n) * .5f; } p += Vector3.down * (down / (n - 1)) + across * (Random.Range(-1f, 1f) * top * .032f + lean * down / n); }
                a.Strip(boltL, boltR, k => new Color(5.5f, 4.6f, 6, deep == 2 ? Mathf.Clamp01(k * 4) : 1), 1); if (deep > 0) Fork(branch, left, width * .5f, Random.value < .5f ? -.5f : .6f, deep - 1);
            }
            Fork(foot + Vector3.up * top, top, foot.magnitude * .0048f, Random.Range(-.2f, .2f), 2); var done = a.Done("bolt"); bolt.Clear(); bolt.vertices = done.vertices; bolt.uv = done.uv; bolt.uv2 = done.uv2; bolt.colors = done.colors; bolt.triangles = done.triangles; bolt.RecalculateBounds(); Object.Destroy(done);
        }

        public void Draw(Camera cam, bool rainOnly)
        {
            var m = place.Now; var rp = new RenderParams(rain) { layer = Water.Layer, worldBounds = new Bounds(cam.transform.position, Vector3.one * 200) }; int i = place.Index;
            float share = Mathf.Max(m.Rain, hang * (place.Clearing < .98f ? .35f : 0)) * Quality.Density;
            if (share > .005f) { var f = Fall; rain.SetVector(Move, new Vector4(move.x, move.y, move.z, hang)); rain.SetVector(FallId, f); var c = m.RainColor.linear; c.a = share; rain.SetVector(Tint, c); Graphics.RenderMesh(rp, drops, 0, Matrix4x4.identity); }
            if (rainOnly) return;

            leafMat.SetVector(Amount, new Vector4((.35f + .65f * place.Gust) * Quality.Density, i == 3 ? .13f : .10f)); rp.material = leafMat; rp.layer = 0; Graphics.RenderMesh(rp, leaves, 0, Matrix4x4.identity);

            var mc = Color.Lerp(m.Low, m.Haze, .55f).linear; mc.a = m.Mist; mistMat.SetVector(Tint, mc); rp.material = mistMat; rp.layer = Water.Layer; Graphics.RenderMesh(rp, mist, 0, Matrix4x4.identity);

            var glow = Color.Lerp(m.Glow, Color.white, .45f).linear; glow.a = .9f; columnMat.SetVector(Tint, glow); glow.a = .8f; swirlMat.SetVector(Tint, glow); int n = 0;
            foreach (var u in place.Updraughts)
            {
                var at = Matrix4x4.TRS(new Vector3(u.x, 0, u.z), Quaternion.Euler(0, -Clock.Now * 46, 0), new Vector3(u.y, 1, u.y));
                rp.material = columnMat; rp.layer = 0; Graphics.RenderMesh(rp, column, 0, at); rp.material = swirlMat; rp.layer = Water.Layer; Graphics.RenderMesh(rp, swirl, 0, Matrix4x4.TRS(new Vector3(u.x, 0, u.z), Quaternion.Euler(0, -Clock.Now * 70, 0), new Vector3(u.y * 1.25f, 1, u.y * 1.25f)));
                var p = petalMat[n++]; p.SetVector(ColumnId, new Vector4(u.x, u.y, u.z, 13)); p.SetVector(Amount, new Vector4(1, .19f)); rp.material = p; rp.layer = 0; Graphics.RenderMesh(rp, petals, 0, Matrix4x4.identity);
            }
            float age = Clock.Now - struck; if (age < .55f && distance < .85f && (age < .07f || age > .11f || Player.Calm)) { var t = Color.white; t.a = Mathf.Clamp01(1.1f - age * 2); boltMat.SetVector(Tint, t); rp.material = boltMat; rp.layer = 0; Graphics.RenderMesh(rp, bolt, 0, Matrix4x4.identity); }
        }

        static void Colours(Material m, string[] hex) { m.SetVector(A, Mood.Hex(hex[0]).linear); m.SetVector(B, Mood.Hex(hex[1]).linear); m.SetVector(C, Mood.Hex(hex[2]).linear); }
        static readonly int Move = Shader.PropertyToID("_Move"), FallId = Shader.PropertyToID("_Fall"), Tint = Shader.PropertyToID("_Tint"), Amount = Shader.PropertyToID("_Amount"), Paint = Shader.PropertyToID("_Paint"), ColumnId = Shader.PropertyToID("_Column"), A = Shader.PropertyToID("_A"), B = Shader.PropertyToID("_B"), C = Shader.PropertyToID("_C");
    }
}
