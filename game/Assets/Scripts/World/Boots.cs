using UnityEngine;

namespace Bumbershooter
{
    /// <summary>
    /// Boots in flight. A boot with a target rides a curve that ends exactly on the brolly, so it cannot miss a living one; the rest are
    /// thrown wide and plop into the water. Whoever is hit by a boot sends it spinning off to splash down.
    /// </summary>
    public sealed class Boots
    {
        public const int Max = 700;
        const int Room = 420;                                          // spent boots give way once this many are in the air
        const float Gravity = 17;

        /// <summary>Something boots bend away from (the Red One). Story code sets it each frame, null to clear.</summary>
        public Vector3? Shy; public float ShyRadius = 6;
        public int InAir => count;

        struct Boot
        {
            public Vector3 P0, Bend, To, Pos, Vel, Axis; public float T, Life, Turn, Roll, Rate, Scale; public int Target, Shot; public byte Color; public bool Mine, Loose;
        }
        /// <summary>One of your own shots, until its last homing boot is down.</summary>
        struct Shot { public int Pending, Folded, Key; }

        readonly Boot[] all = new Boot[Max]; int count, shotCursor, shotKey = 1;
        readonly Shot[] shots = new Shot[32]; readonly int[] ids = new int[64];
        Batch near, far;

        /// <summary>Wellies come in odd pairs. Rubber, then sole and trim.</summary>
        public static readonly Color[] Rubber = { Hex(0x3F9E6A), Hex(0xFFC23D), Hex(0x4F7FD6), Hex(0xFF8A4A), Hex(0xB565B0), Hex(0x3FBDB0) };
        public static readonly Color[] Sole = { Hex(0xF4E3C1), Hex(0x6E4128), Hex(0xF2B233), Hex(0xFFF3DC), Hex(0xF2C6A0), Hex(0x2B3150) };
        static Color Hex(int c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
        static readonly Vector4[] rubber = new Vector4[6], sole = new Vector4[6];
        static readonly Vector4 Warm = new Vector4(1, .72f, .36f, .62f), Pale = new Vector4(.95f, .9f, .8f, .4f);

        public void Reset()
        {
            count = 0; System.Array.Clear(shots, 0, shots.Length); Shy = null;
            if (near != null) return;
            for (int i = 0; i < 6; i++) { rubber[i] = Rubber[i].linear; sole[i] = Sole[i].linear; }
            Mesh a = Models.MeshOf("boot"), b = Models.MeshOf("boot_far"); if (!a) a = Stub(); if (!b) b = a;
            var rubberMat = new Material(Models.Toon) { name = "Boots", enableInstancing = true }; rubberMat.SetFloat("_Glow", .34f);              // they fly against the light: lift them out of their own shadow
            near = new Batch(a, rubberMat, "_KeyA", "_KeyB", true); far = new Batch(b, rubberMat, "_KeyA", "_KeyB");
        }
        static Mesh Stub() { var g = GameObject.CreatePrimitive(PrimitiveType.Cube); var m = Object.Instantiate(g.GetComponent<MeshFilter>().sharedMesh); Object.Destroy(g); var v = m.vertices; for (int i = 0; i < v.Length; i++) v[i] *= .3f; m.vertices = v; return m; }

        // ---------------------------------------------------------------- firing
        /// <summary>One shot: count boots leave origin around dir, each homing on its own brolly within radius metres of the aim line; the rest fly wide and splash.</summary>
        public void Fire(Vector3 origin, Vector3 dir, float radius, int count, bool mine) => Fire(origin, origin, dir, radius, count, mine, Random.Range(0, 6));

        /// <summary>The same, aimed from the eye but leaving from the bell. color is the rubber of the first boot out.</summary>
        public void Fire(Vector3 eye, Vector3 bell, Vector3 dir, float radius, int count, bool mine, int color)
        {
            var sky = Game.I.Sky; int hits = sky.Aim(eye, dir, radius, Mathf.Min(count, ids.Length), ids, !mine), shot = -1;
            if (mine)
            {
                var p = Game.I.P; p.shots++; if (hits == 0) p.misses++;
                else { shot = shotCursor = (shotCursor + 1) % shots.Length; shots[shot] = new Shot { Pending = hits, Key = ++shotKey }; }
            }
            var side = Vector3.Cross(Vector3.up, dir).normalized; var up = Vector3.Cross(dir, side); float turn = Random.value * 6.283f; if (mine) sky.Rock(eye, dir, radius);
            for (int i = 0; i < count; i++)
            {
                // golden angle: any number of boots fills the bell evenly
                float a = turn + i * 2.4f, r = Mathf.Sqrt((i + .5f) / count); var fan = side * (Mathf.Cos(a) * r) + up * (Mathf.Sin(a) * r);
                if (i < hits)
                {
                    float dist = Vector3.Distance(sky.PosOf(ids[i]), bell), life = Mathf.Clamp(.15f + dist * .0066f, .18f, .5f) * Random.Range(.94f, 1.06f);
                    if (!Place(mine)) { Land(ids[i], dir, mine, shot, sky.PosOf(ids[i])); Fx.Streak(bell, sky.PosOf(ids[i]), new Color(1, .85f, .6f, .7f), .22f, .16f); continue; }
                    sky.Mark(ids[i], life + .12f);
                    all[this.count++] = new Boot { P0 = bell, Pos = bell, Bend = (dir + fan * .16f) * (dist * .5f) + Vector3.up * (dist * .05f), To = sky.PosOf(ids[i]), Life = life, Target = ids[i], Shot = shot, Mine = mine, Color = (byte)((color + i) % 6), Axis = Tumble(dir), Roll = Random.value * 360, Rate = Random.Range(1000, 1500), Scale = 1 };
                }
                else if (Place(mine && i < 8))
                    all[this.count++] = new Boot { P0 = bell, Pos = bell, Vel = (dir + fan * (.1f + radius * .016f)).normalized * Random.Range(30, 40) + Vector3.up * 2, Loose = true, Shot = -1, Mine = mine, Color = (byte)((color + i) % 6), Axis = Tumble(dir), Roll = Random.value * 360, Rate = Random.Range(700, 1300), Scale = 1 };
            }
        }
        /// <summary>Heel over toe, with a little wobble of its own.</summary>
        static Vector3 Tumble(Vector3 dir) => (Vector3.Cross(Vector3.up, dir).normalized + Random.insideUnitSphere * .3f).normalized;

        /// <summary>Makes sure a slot is free, dropping a spent boot if it has to. False when the air really is full.</summary>
        bool Place(bool important)
        {
            if (count < (important ? Max : Max - 60)) return true;
            for (int n = 0; n < 24; n++) { int i = Random.Range(0, count); if (all[i].Loose) { all[i] = all[--count]; return true; } }
            return false;
        }

        // ---------------------------------------------------------------- flying
        public void Tick(float dt)
        {
            var sky = Game.I.Sky;
            for (int i = count - 1; i >= 0; i--)
            {
                ref var b = ref all[i]; b.T += dt; b.Turn += b.Rate * dt * Mathf.Min(1, b.T * 9);                 // leaves toe first, then starts to tumble
                if (b.Loose)
                {
                    b.Vel.y -= Gravity * dt; b.Pos += b.Vel * dt; b.Pos = Around(b.Pos, ref b.Vel);
                    if (b.Pos.y > 0 && (count < Room || b.T < .5f)) continue;
                    if (b.Pos.y <= 0) { Fx.Splash(b.Pos, .55f); Game.I.Place.Ripple(b.Pos, .35f); Sfx.At("splash_s", b.Pos, .6f, Random.Range(.9f, 1.15f)); }
                    all[i] = all[--count]; continue;
                }
                bool alive = sky.Alive(b.Target); if (alive) b.To = sky.Predict(b.Target, Mathf.Max(0, b.Life - b.T)); if (b.T < b.Life) { var was = b.Pos; b.Pos = Around(At(b, b.T), ref was); continue; }
                Vector3 end = alive ? sky.PosOf(b.Target) : b.To, along = (end - At(b, b.Life - .03f)).normalized;
                Land(b.Target, along, b.Mine, b.Shot, end);
                b.Loose = true; b.Shot = -1; b.Pos = end; b.Scale = Size(end);
                b.Vel = alive ? new Vector3(-along.x * 4, Random.Range(4, 8), -along.z * 4) + Random.insideUnitSphere * 3 : along * 26;
                b.Axis = Random.onUnitSphere; b.Rate = Random.Range(700, 1600); b.T = .2f;
            }
        }

        /// <summary>Where a homing boot is at time t: a curve that starts along the barrel and bends onto wherever its brolly will be.</summary>
        static Vector3 At(in Boot b, float t)
        {
            float s = Mathf.Clamp01(t / b.Life); s *= 1.22f - .22f * s;                       // quick out of the bell, easing onto the target
            var c = b.P0 + b.Bend; return Vector3.Lerp(Vector3.Lerp(b.P0, c, s), Vector3.Lerp(c, b.To, s), s);
        }

        /// <summary>The Red One: everything slides round it as if it stood in a stream.</summary>
        Vector3 Around(Vector3 p, ref Vector3 vel)
        {
            if (!Shy.HasValue) return p;
            var d = p - Shy.Value; float m = d.magnitude; if (m >= ShyRadius || m < .001f) return p;
            var n = d / m; vel -= n * Mathf.Min(0, Vector3.Dot(vel, n)); return Shy.Value + n * Mathf.Lerp(ShyRadius * .62f, ShyRadius, m / ShyRadius);
        }

        void Land(int id, Vector3 push, bool mine, int shot, Vector3 at)
        {
            int n = Game.I.Sky.Hit(id, push, mine); if (n > 0) { Fx.Smack(at); if (!mine) Sfx.At("hit", at, .5f, Random.Range(.92f, 1.08f)); }
            if (shot < 0) return;
            ref var s = ref shots[shot]; s.Pending--;
            if (n > 0)
            {
                int was = s.Folded; s.Folded += n; float big = Mathf.Min(1, s.Folded / 14f);
                Sfx.At("hit", at, 1, Mathf.Pow(2, Mathf.Min(was, 14) * 2 / 12f));                                    // each further hit a whole tone up
                if (s.Folded > 1) { Fx.Combo(s.Key, Beside(at), s.Folded, Color.Lerp(new Color(1, .82f, .3f), new Color(1, .45f, .3f), big), .9f + .6f * big); if (was > 0 && s.Folded <= 12) Fx.HitStop(.022f + .004f * s.Folded); }
                else if (s.Pending == 0) Fx.HitStop(.03f);
                Fx.Shake(.06f);
            }
            if (s.Pending == 0) { if (s.Folded > 0) Events.ShotLanded?.Invoke(s.Folded); else Game.I.P.misses++; }
        }

        /// <summary>Up and left of a hit, clear of the launcher and the reticle.</summary>
        static Vector3 Beside(Vector3 at)
        {
            var cam = Game.I.Cam.transform; var p = cam.InverseTransformPoint(at); if (p.z < 1) return at;
            return cam.TransformPoint(new Vector3(Mathf.Min(p.x / p.z, 0) - .08f, Mathf.Max(p.y / p.z, -.02f) + .1f, 1) * p.z);
        }

        // ---------------------------------------------------------------- drawing
        float Size(Vector3 p) => 1.1f + Mathf.Max(0, Vector3.Distance(p, Game.I.Cam.transform.position) - 3) * .062f;
        public void Draw()
        {
            var eye = Game.I.Cam.transform.position;
            for (int i = 0; i < count; i++)
            {
                ref var b = ref all[i]; float d = Vector3.Distance(b.Pos, eye), s = Mathf.Min(Size(b.Pos), .16f + .27f * d); Vector3 dir, tail; float wear, width;
                // never bigger than your fist, however close, and never a boot in your face
                if (!b.Mine || b.T > .3f) s *= Mathf.SmoothStep(.15f, 1, d / (b.Loose ? 10 : 4.5f));
                if (b.Loose) { float v = b.Vel.magnitude; dir = v > .1f ? b.Vel / v : Vector3.forward; tail = b.Pos - b.Vel * Mathf.Min(.05f, b.T); wear = Mathf.Clamp01(.25f + b.T * .6f); width = .07f; }
                else { tail = At(b, Mathf.Max(0, b.T - .055f)); dir = b.Pos - tail; float m = dir.magnitude; dir = m > .01f ? dir / m : Vector3.forward; wear = .1f; width = .115f; }
                if (wear < .9f && b.T > .02f) Fx.Stroke(tail, b.Pos, b.Mine ? Warm : Pale, width * s * Mathf.Sqrt(s), wear);
                float stretch = Mathf.Max(0, 1 - b.T * 8), pop = Mathf.Min(1, .55f + b.T * 9); var scale = new Vector3(1 - .28f * stretch, 1 - .28f * stretch, 1 + .7f * stretch) * (s * pop);
                var rot = Quaternion.AngleAxis(b.Turn, b.Axis) * Quaternion.LookRotation(-dir, Vector3.up) * Quaternion.Euler(0, 0, b.Roll);       // the model's toe points at -Z
                (d < 16 ? near : far).Add(Matrix4x4.TRS(b.Pos, rot, scale), rubber[b.Color], sole[b.Color]);
            }
            near.Flush(); far.Flush();
        }
    }
}
