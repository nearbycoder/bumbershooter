using UnityEngine;
using UnityEngine.Rendering;

namespace Bumbershooter
{
    /// <summary>Collects instances of one mesh and draws them in slices of 511 with two (or three) vectors each. Never allocates after construction.</summary>
    public sealed class Batch
    {
        const int Slice = 511;
        readonly Mesh mesh; readonly int idA, idB; readonly MaterialPropertyBlock block = new MaterialPropertyBlock(); RenderParams rp;
        readonly Matrix4x4[] m = new Matrix4x4[Slice]; readonly Vector4[] a = new Vector4[Slice], b = new Vector4[Slice]; int n;

        public Batch(Mesh mesh, Material mat, string a, string b, bool shadows = false)
        {
            this.mesh = mesh; idA = Shader.PropertyToID(a); idB = Shader.PropertyToID(b);
            rp = new RenderParams(mat) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 600), matProps = block, shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = false };
        }
        public void Add(in Matrix4x4 matrix, in Vector4 va, in Vector4 vb) { m[n] = matrix; a[n] = va; b[n] = vb; if (++n == Slice) Flush(); }
        public void Flush()
        {
            if (n == 0 || !mesh) { n = 0; return; }                // a model that has not been made yet
            block.SetVectorArray(idA, a); block.SetVectorArray(idB, b); Graphics.RenderMeshInstanced(rp, mesh, 0, m, n); n = 0;
        }
    }

    /// <summary>
    /// All throwaway effects: one pool of painted quads (atlas from art/fx_atlas.py), drawn back to front in one
    /// call, plus coat buttons and popups. No GameObjects, no allocation. Shapes wear away like dry paint instead of fading out.
    /// </summary>
    public static class Fx
    {
        enum Shape : byte { CrownA, CrownB, Foam, Ripple, PuffA, PuffB, Star, Rays, Streak, Heart, Scrap, Splat, Times = 26, Plus = 27, Drop = 28, Bead = 29, Chip = 30, Rag = 31 }
        enum Pose : byte { Face, Fly, Flat, Stand, Tumble, Line }        // towards you, along its speed, on the water, upright, tumbling free, from Pos to Pos + Vel

        struct Bit
        {
            public Vector3 Pos, Vel, Axis; public Vector4 Color;             // linear colour, a = opacity
            public float Age, Life, Size, Grow, Width, Rot, Spin, Drag, Fall, Ink, Glow;   // Age < 0: waiting. Width: across / along. Ink: shadow tone, Wet = water, -1 pale .. 0 coloured .. 1 navy
            public Shape Shape; public Pose Pose;
        }
        struct Coin { public Vector3 Pos, Vel, Axis, From; public Vector4 A, B; public float Age, Turn, Rate, Leave; public int Kind; }
        struct Pop { public Vector3 Pos; public ulong Glyphs; public int Len, Key; public Vector4 Color; public float Age, Life, Size, Punch; }

        const int Max = 2600, MaxCoins = 220, MaxPops = 24, Buckets = 96;
        static readonly Bit[] bits = new Bit[Max]; static int count;
        static readonly Coin[] coins = new Coin[MaxCoins]; static int coinCount;
        static readonly Pop[] pops = new Pop[MaxPops];
        static readonly int[] bucketOf = new int[Max], order = new int[Max], starts = new int[Buckets + 1];
        static Quads quads; static readonly Batch[] coinBatches = new Batch[4];
        static float trauma, stop; static bool stopping; static Vector3 camPos, camRight, camUp, camFwd;

        const float Vapour = -1, Wet = -1.5f;                                             // Ink of everything that is steam (soft all through, half sky) or water (takes the sky's colours)
        static readonly Vector4 Ink = new Vector4(.02f, .028f, .085f, 1);
        static Vector4 foam = new Vector4(.55f, .74f, .80f, 1), steam = new Vector4(.9f, .88f, .84f, .5f);
        static readonly Color32[] CoinColors = { new Color32(255, 190, 46, 255), new Color32(255, 205, 80, 255), new Color32(255, 176, 38, 255), new Color32(246, 104, 84, 255), new Color32(52, 178, 172, 255), new Color32(255, 243, 220, 255), new Color32(255, 196, 60, 255) };

        public static void Init()
        {
            count = coinCount = 0; trauma = stop = 0; stopping = false; System.Array.Clear(pops, 0, MaxPops);
            var mat = new Material(Shader.Find("Bumber/Fx")) { name = "Fx", mainTexture = Resources.Load<Texture2D>("Fx/atlas") };
            quads = new Quads(mat, Max + 400);
            var shine = new Material(Models.Toon) { name = "Buttons", enableInstancing = true }; shine.SetFloat("_Glow", .5f);                     // money never sits in its own shadow
            for (int i = 0; i < 4; i++) coinBatches[i] = new Batch(Models.MeshOf("button_" + i), shine, "_KeyA", "_KeyB");
        }

        // ---------------------------------------------------------------- the painted effects
        /// <summary>Size 1 is a brolly or a frog landing. Crown, drops, foam ring and the ripple that outruns it.</summary>
        public static void Splash(Vector3 pos, float size = 1)
        {
            pos.y = 0; float far = Far(pos), s = size * far; bool busy = count > Max * .6f;
            Add(R01 < .5f ? Shape.CrownA : Shape.CrownB, Pose.Stand, pos, default, foam, 1.2f * s, 1.4f, Rnd(.36f, .48f), ink: Wet).Width = (R01 < .5f ? -1 : 1) * Rnd(1.1f, 1.35f);
            Add(Shape.Foam, Pose.Flat, pos + Vector3.up * .03f, default, foam, .9f * s, 2.5f, .75f, rot: R360, ink: Wet);
            if (!busy) Add(Shape.Ripple, Pose.Flat, pos + Vector3.up * .02f, default, foam, .9f * s, 4.2f, 1.15f, rot: R360, ink: Wet).Age = -.1f;
            for (int i = busy ? 2 : 4 + (int)(4 * Mathf.Min(size, 2)); i > 0; i--)
            {
                float a = Random.value * 6.283f, o = Rnd(.5f, 2.1f) * Mathf.Sqrt(s), up = Rnd(2.6f, 5.2f) * Mathf.Sqrt(s);
                Add(Shape.Drop, Pose.Fly, pos + new Vector3(Mathf.Cos(a), .3f, Mathf.Sin(a)) * (.14f * s), new Vector3(Mathf.Cos(a) * o, up, Mathf.Sin(a) * o), foam, Rnd(.09f, .19f) * s, .7f, 1.4f, fall: 13, ink: Wet);
            }
        }

        /// <summary>A foam ring running over the water.</summary>
        public static void Ring(Vector3 pos, float size = 1, Color? color = null)
        {
            pos.y = .025f; var c = color.HasValue ? Lin(color.Value) : foam;
            Add(Shape.Foam, Pose.Flat, pos, default, c, .5f * size, 2.6f, .7f, rot: R360); Add(Shape.Ripple, Pose.Flat, pos, default, c, .6f * size, 3.6f, 1, rot: R360).Age = -.08f;
        }
        /// <summary>One thin ripple: wading, drips.</summary>
        public static void Ripple(Vector3 pos, float size) { pos.y = .02f; Add(Shape.Ripple, Pose.Flat, pos, default, new Vector4(foam.x, foam.y, foam.z, .75f), .35f * size, 3.6f, 1.05f, rot: R360, ink: Wet); }

        /// <summary>A canopy snapping shut: white-hot star, dabs of shaken rain, and a ring of torn cloth in its colour.</summary>
        public static void Snap(Vector3 pos, Color color, float size = 1)
        {
            float s = size * Far(pos); var c = Lin(color); var hot = Vector4.Lerp(c, Vector4.one, .3f); hot.w = 1; bool busy = count > Max * .6f; float turn = R360;
            if (!busy) Add(Shape.Star, Pose.Face, pos, default, Ink, 2.15f * s, 1.5f, .14f, rot: turn).Glow = 1;                    // drawn round in ink, so it reads against any sky
            Add(Shape.Star, Pose.Face, pos, default, hot, 1.9f * s, 1.5f, .13f, rot: turn).Glow = 1;
            Add(Shape.Rays, Pose.Face, pos, default, hot, 1.7f * s, 2.4f, .28f, rot: R360).Glow = .8f;
            for (int i = busy ? 3 : 7; i > 0; i--)
            {
                var d = (camRight * Mathf.Cos(i * .9f + s) + camUp * Mathf.Sin(i * .9f + s) + Random.insideUnitSphere * .45f) * Rnd(5, 8.5f) * Mathf.Sqrt(s);
                ref var b = ref Add(i % 2 == 0 ? Shape.Scrap : Shape.Rag, Pose.Tumble, pos + d * .05f, d + Vector3.up * 1.5f, c, Rnd(.26f, .44f) * s, .85f, Rnd(.7f, 1.1f), rot: R360, spin: Rnd(300, 800), drag: 3.4f, fall: 6); b.Axis = Random.onUnitSphere;
            }
            for (int i = busy ? 1 : 4; i > 0; i--) Add(Shape.Drop, Pose.Fly, pos, Random.onUnitSphere * Rnd(3, 6) * Mathf.Sqrt(s), foam, Rnd(.1f, .17f) * s, .6f, .8f, fall: 12, ink: Wet);
        }

        /// <summary>Only the torn cloth of it: for brollies that burst by the dozen.</summary>
        public static void Shreds(Vector3 pos, Color color, float size = 1)
        {
            float s = size * Far(pos); var c = Lin(color);
            for (int i = 0; i < 3; i++) { var d = Random.onUnitSphere * (Rnd(3, 6) * Mathf.Sqrt(s)); ref var b = ref Add(i == 0 ? Shape.Scrap : Shape.Rag, Pose.Tumble, pos, d + Vector3.up * 2, c, Rnd(.26f, .44f) * s, .85f, Rnd(.7f, 1.1f), rot: R360, spin: Rnd(300, 800), drag: 3, fall: 6); b.Axis = Random.onUnitSphere; }
        }

        /// <summary>A boot meeting cloth, before the snap: a small fat star.</summary>
        public static void Smack(Vector3 pos, float size = 1) { Add(Shape.Star, Pose.Face, pos, default, new Vector4(1, .93f, .75f, 1), .9f * size * Far(pos), 1.7f, .1f, rot: R360).Glow = 1; }

        public static void Puff(Vector3 pos, Vector3 vel, Color color, float size = 1, int count = 6)
        {
            var c = Lin(color);
            c.w *= .62f; for (int i = 0; i < count; i++) Add(i % 2 == 0 ? Shape.PuffA : Shape.PuffB, Pose.Face, pos + Random.insideUnitSphere * (.12f * size), vel * Rnd(.6f, 1.2f) + Random.insideUnitSphere * (.7f * size), c, Rnd(.2f, .32f) * size, 2.3f, Rnd(.3f, .55f), rot: R360, spin: Rnd(-70, 70), drag: 3, fall: -.6f).Ink = Vapour;
        }

        /// <summary>Steam ring, spray and a bright smack out of a brass bell. Size 1 is two boots.</summary>
        public static void Muzzle(Vector3 pos, Vector3 dir, float size = 1)
        {
            var side = Vector3.Cross(dir, Vector3.up).normalized; var up = Vector3.Cross(side, dir); int n = 6 + (int)(2 * Mathf.Min(size, 2));
            ref var star = ref Add(Shape.Star, Pose.Face, pos + dir * .05f, dir * 2, new Vector4(1, .62f, .12f, 1), .3f * Mathf.Min(size, Player.Calm ? .5f : 1), 1.25f, .05f, rot: R360); star.Glow = 1;
            for (int i = 0; i < n; i++)
            {
                float a = (i + Random.value * .4f) / n * 6.283f; var o = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                Add(i % 2 == 0 ? Shape.PuffA : Shape.PuffB, Pose.Face, pos + o * (.13f * size), o * Rnd(1.6f, 2.6f) * size + dir * Rnd(.2f, .8f), steam, Rnd(.07f, .12f) * Mathf.Min(size, 1.2f), 2.2f, Rnd(.12f, .22f), rot: R360, spin: Rnd(-200, 200), drag: 8, fall: -.8f, ink: Vapour);
                if (i % 2 == 0) Add(Shape.Drop, Pose.Fly, pos, dir * Rnd(6, 13) + o * Rnd(.8f, 3.2f) * size, foam, Rnd(.02f, .045f) * size, .5f, Rnd(.2f, .36f), drag: 2, fall: 9, ink: Wet);
            }
        }

        /// <summary>One brush stroke from a to b that dries up where it began.</summary>
        public static void Streak(Vector3 a, Vector3 b, Color color, float width = .1f, float life = .25f) { ref var s = ref Add(Shape.Streak, Pose.Line, a, b - a, Lin(color), 1, 1, life); s.Width = width; s.Glow = .5f; }
        /// <summary>The same for this frame only (boot trails). color is linear, wear 0..1 is how dry the stroke is.</summary>
        public static void Stroke(Vector3 a, Vector3 b, in Vector4 color, float width, float wear)
        {
            var d = b - a; float len = d.magnitude; if (len < .01f) return;
            quads.Add(Along((a + b) * .5f, d / len, len, width), color, new Vector4((int)Shape.Streak, wear, .1f, .6f));
        }

        /// <summary>A shiny bubble, this frame only.</summary>
        public static void Bubble(Vector3 pos, float size, Color color) => quads.Add(Basis(pos, camRight * size, camUp * size), Lin(color), new Vector4((int)Shape.Bead, 0, -.5f, .2f));

        public static void Heart(Vector3 pos) { for (int i = 0; i < 3; i++) { ref var b = ref Add(Shape.Heart, Pose.Face, pos + Random.insideUnitSphere * .16f, new Vector3(Rnd(-.35f, .35f), Rnd(.9f, 1.4f), Rnd(-.2f, .2f)), new Vector4(.92f, .2f, .26f, 1), Rnd(.13f, .24f), 1.25f, Rnd(.9f, 1.3f), rot: Rnd(-18, 18), spin: Rnd(-25, 25), drag: 1.1f); b.Age = -i * .11f; b.Glow = .35f; } }

        public static void Confetti(Vector3 pos, int count = 60)
        {
            for (int i = 0; i < count; i++)
            {
                var v = Random.insideUnitSphere * 2.6f + Vector3.up * Rnd(3.5f, 8);
                ref var b = ref Add(i % 3 == 0 ? Shape.Rag : Shape.Chip, Pose.Tumble, pos + v * .04f, v, Lin(BrollyLook.Tint(i % 12)), Rnd(.07f, .14f), 1, Rnd(1.5f, 2.8f), rot: R360, spin: Rnd(250, 800), drag: 2.1f, fall: 4.5f); b.Axis = Random.onUnitSphere; b.Age = -Random.value * .08f;
            }
        }

        // ---------------------------------------------------------------- coat buttons
        /// <summary>Buttons fountain out, bounce on the water, then fly home to the purse. Any count; draws a pleasing number of them.</summary>
        public static void Buttons(Vector3 from, int count)
        {
            int n = Mathf.Min(Mathf.Clamp(count, 1, 12 + (int)(8 * Mathf.Log(Mathf.Max(1, count), 2))), MaxCoins - coinCount);
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * 6.283f, o = Rnd(.5f, 2.4f); var rgb = Lin(CoinColors[Random.Range(0, CoinColors.Length)]);
                coins[coinCount++] = new Coin { Pos = from, Vel = new Vector3(Mathf.Cos(a) * o, Rnd(4.6f, 8), Mathf.Sin(a) * o), Axis = Random.onUnitSphere, A = rgb, B = rgb * .7f, Turn = R360, Rate = Rnd(400, 1100), Kind = Random.Range(0, 4), Age = -i * .55f / n, Leave = Rnd(.75f, 1.15f) };
            }
        }
        static void TickCoins(float dt)
        {
            if (coinCount == 0) return;
            var cam = Game.I.Cam; var purse = Game.I.Ui.Hud.PurseViewport; var home = cam.ViewportToWorldPoint(new Vector3(purse.x, purse.y, .9f));
            for (int i = coinCount - 1; i >= 0; i--)
            {
                ref var c = ref coins[i]; c.Age += dt; if (c.Age < 0) continue;
                c.Turn += c.Rate * dt;
                if (c.Age < c.Leave)
                {
                    c.Vel.y -= 17 * dt; c.Pos += c.Vel * dt;
                    if (c.Pos.y < .05f && c.Vel.y < 0) { c.Pos.y = .05f; c.Vel = new Vector3(c.Vel.x * .6f, -c.Vel.y * .48f, c.Vel.z * .6f); if (c.Vel.y > 1) { Ripple(c.Pos, .6f); Sfx.At("button", c.Pos, .35f, Rnd(.9f, 1.2f)); } }
                    c.From = c.Pos; continue;
                }
                float k = (c.Age - c.Leave) / .42f; if (k >= 1) { Game.I.Ui.Hud.PurseKick(); Sfx.Ui("button", .5f, 1 + .25f * Mathf.Repeat(Clock.Now * 3, 1)); coins[i] = coins[--coinCount]; continue; }
                float e = k * k * (2 - k); var bend = c.From + (Vector3.up * 1.4f + c.Vel * .12f); c.Pos = Vector3.Lerp(Vector3.Lerp(c.From, bend, e), Vector3.Lerp(bend, home, e), e);
            }
        }
        static void DrawCoins()
        {
            for (int i = 0; i < coinCount; i++)
            {
                ref var c = ref coins[i]; if (c.Age < 0) continue;
                float k = Mathf.Clamp01((c.Age - c.Leave) / .42f), s = Mathf.Lerp(2.7f, .42f, k * k) * Mathf.Min(1, .3f + c.Age * 8); var rot = Quaternion.AngleAxis(c.Turn, c.Axis);
                coinBatches[c.Kind].Add(Matrix4x4.TRS(c.Pos, rot, new Vector3(s, s, s)), c.A, c.B);
                float wink = Mathf.Abs(Vector3.Dot(rot * Vector3.forward, camFwd)); if (wink > .93f && i % 3 == 0) { float g = (wink - .93f) * 3.4f * s; quads.Add(Basis(c.Pos - camFwd * .05f, camRight * g, camUp * g), new Vector4(1, .95f, .75f, 1), new Vector4((int)Shape.Star, 0, 0, 1)); }
            }
            for (int i = 0; i < 4; i++) coinBatches[i].Flush(); quads.Flush();
        }

        // ---------------------------------------------------------------- popups
        /// <summary>World-space floating number, e.g. "x5". Knows digits, x and +.</summary>
        public static void Popup(Vector3 pos, string text, Color color, float size = 1)
        {
            ulong g = 0; int n = 0; for (int i = 0; i < text.Length && n < 8; i++) { char ch = text[i]; int code = ch >= '0' && ch <= '9' ? ch - '0' : ch == 'x' || ch == 'X' ? 10 : ch == '+' ? 11 : -1; if (code >= 0) g |= (ulong)code << (n++ * 8); }
            Post(0, pos, g, n, Lin(color), size);
        }
        /// <summary>The running "x7" of one shot: call again with the same key and it jumps to the new number.</summary>
        public static void Combo(int key, Vector3 pos, int n, Color color, float size)
        {
            ulong g = 0; int len = 0; for (int v = n; v > 0 && len < 7; v /= 10) { g = g << 8 | (uint)(v % 10); len++; }
            bool running = false; for (int i = 0; i < MaxPops; i++) running |= pops[i].Key == key && pops[i].Len > 0;
            if (!running) for (int i = 0; i < MaxPops; i++) if (pops[i].Key != 0 && pops[i].Len > 0)                 // a new tally pushes the older ones up and out
            { ref var p = ref pops[i]; p.Pos += camUp * (Vector3.Distance(p.Pos, camPos) * .085f * p.Size); p.Age = Mathf.Max(p.Age, p.Life * .5f); p.Size *= .8f; }
            Post(key, pos, g << 8 | 10, len + 1, Lin(color), size);
        }
        static void Post(int key, Vector3 pos, ulong glyphs, int len, Vector4 color, float size)
        {
            int at = 0; for (int i = 0; i < MaxPops; i++) { if (key != 0 && pops[i].Key == key && pops[i].Len > 0) { at = i; pos = Vector3.Lerp(pops[i].Pos, pos, .3f); break; } if (pops[i].Len == 0 || pops[at].Len > 0 && pops[i].Age > pops[at].Age) at = i; }
            pops[at] = new Pop { Key = key, Pos = pos, Glyphs = glyphs, Len = len, Color = color, Size = size, Life = .85f, Punch = 1 };
        }
        static void TickPops(float dt) { for (int i = 0; i < MaxPops; i++) if (pops[i].Len > 0) { ref var p = ref pops[i]; p.Age += dt; p.Punch *= Mathf.Exp(-13 * dt); p.Pos.y += dt * 2.4f * Mathf.Exp(-3 * p.Age) * (1 + Vector3.Distance(p.Pos, camPos) * .03f); if (p.Age > p.Life) p.Len = 0; } }
        static void DrawPops()
        {
            for (int i = 0; i < MaxPops; i++)
            {
                ref var p = ref pops[i]; if (p.Len == 0) continue;
                float d = Vector3.Dot(p.Pos - camPos, camFwd); if (d < .5f) continue; float pull = Mathf.Min(1, 1.3f / d);       // painted on the air in front of everything but your hands
                float grow = p.Age < .05f ? p.Age / .05f : 1, s = p.Size * (.5f + d * .108f) * grow * (1 + .55f * p.Punch * Mathf.Cos(p.Age * 34)), wear = Mathf.Clamp01((p.Age / p.Life - .7f) / .3f); s *= pull; float step = .46f * s; var at = camPos + (p.Pos - camPos) * pull;
                float tilt = Mathf.Sin(p.Age * 30) * 9 * p.Punch, ca = Mathf.Cos((tilt + 5) * Mathf.Deg2Rad), sa = Mathf.Sin((tilt + 5) * Mathf.Deg2Rad); Vector3 r = camRight * ca + camUp * sa, u = camUp * ca - camRight * sa;
                for (int k = 0; k < p.Len; k++) { int g = (int)(p.Glyphs >> (k * 8) & 255); quads.Add(Basis(at + r * ((k - (p.Len - 1) * .5f) * step) - camFwd * (.004f * k), r * s, u * s), p.Color, new Vector4(16 + g, wear, 1, 2)); }
            }
        }

        // ---------------------------------------------------------------- shake and hit-stop
        /// <summary>Camera kick, 0..1. Read by Player.PlaceCamera.</summary>
        public static void Shake(float amount) => trauma = Mathf.Min(1, trauma + amount);
        static float Jitter(float row) => (Mathf.PerlinNoise(Clock.RawNow * 23, row) - .5f) * 2 * trauma * trauma * (Player.Calm ? 0 : 1);
        public static Vector3 ShakeOffset => new Vector3(Jitter(1), Jitter(2), 0) * .09f;
        public static float ShakeRoll => Jitter(3) * 3.2f;

        /// <summary>Holds the world for a blink. Counts in wristwatch time and always lets go; never touches a slow motion somebody else started.</summary>
        public static void HitStop(float seconds)
        {
            if (Player.Calm || !stopping && Clock.Slow < .999f) return;
            stop = Mathf.Max(stop, Mathf.Min(seconds, .07f)); stopping = true; Clock.Slow = Held;
        }
        const float Held = .06f;

        // ---------------------------------------------------------------- simulation
        public static void Tick(float dt)
        {
            if (stopping && (stop -= Clock.Beat) <= 0) { stopping = false; if (Mathf.Approximately(Clock.Slow, Held)) Clock.Slow = 1; }
            trauma = Mathf.Max(0, trauma - Clock.Beat * 1.9f);
            for (int i = count - 1; i >= 0; i--)
            {
                ref var b = ref bits[i]; b.Age += dt; if (b.Age < 0) continue;
                if (b.Age >= b.Life) { bits[i] = bits[--count]; continue; }
                if (b.Pose == Pose.Line || b.Pose == Pose.Flat) continue;
                b.Vel.y -= b.Fall * dt; if (b.Drag > 0) b.Vel *= Mathf.Exp(-b.Drag * dt); b.Pos += b.Vel * dt; b.Rot += b.Spin * dt;
                if (b.Pos.y > 0 || b.Vel.y > 0) continue;
                if (b.Shape == Shape.Drop) { bool mark = b.Size > .1f && i % 3 == 0; var at = b.Pos; float size = b.Size; bits[i] = bits[--count]; if (mark) Ripple(at, size * 5); }
                else if (b.Pose == Pose.Tumble) { b.Pos.y = .02f; b.Vel = default; b.Spin = 0; b.Axis = Vector3.right; b.Rot = 90; }            // cloth and confetti settle on the water
            }
            TickCoins(dt); TickPops(dt);
        }

        // ---------------------------------------------------------------- drawing
        public static void Draw()
        {
            var t = Game.I.Cam.transform; camPos = t.position; camRight = t.right; camUp = t.up; camFwd = t.forward;
            Sort();
            for (int n = 0; n < count; n++)
            {
                ref var b = ref bits[order[n]]; if (b.Age < 0) continue;
                float k = b.Age / b.Life, ease = 1 - (1 - k) * (1 - k), s = b.Size * Mathf.LerpUnclamped(1, b.Grow, ease) * Mathf.Min(1, .35f + b.Age * 16), w = b.Width, wear = Mathf.Clamp01((k - .42f) / .58f);
                Matrix4x4 m;
                switch (b.Pose)
                {
                    case Pose.Line: { float len = b.Vel.magnitude; if (len < .01f) continue; m = Along(b.Pos + b.Vel * .5f, b.Vel / len, len, w * (1 - .5f * k)); wear = k; break; }
                    case Pose.Fly: { float v = b.Vel.magnitude; if (v < .01f) continue; m = Along(b.Pos, b.Vel / v, s * (1 + Mathf.Min(v * .12f, 2.2f)), s); break; }
                    case Pose.Flat: { float c = Mathf.Cos(b.Rot), q = Mathf.Sin(b.Rot); m = Basis(b.Pos, new Vector3(c * s, 0, q * s), new Vector3(-q * s, 0, c * s)); break; }
                    case Pose.Stand: { float h = s * (1 - .25f * k * k); var r = new Vector3(camRight.x, 0, camRight.z).normalized; m = Basis(b.Pos + Vector3.up * (h * .43f), r * (s * w), Vector3.up * h); break; }
                    case Pose.Tumble: m = Matrix4x4.TRS(b.Pos, Quaternion.AngleAxis(b.Rot, b.Axis), new Vector3(s, s * w, s)); break;
                    default: { float a = b.Rot * Mathf.Deg2Rad, c = Mathf.Cos(a) * s, q = Mathf.Sin(a) * s; m = Basis(b.Pos, camRight * c + camUp * q, camUp * c - camRight * q); break; }
                }
                quads.Add(m, b.Color, new Vector4((int)b.Shape, wear, b.Ink, b.Glow));
            }
            DrawPops(); quads.Flush(); DrawCoins();
        }

        /// <summary>Back to front in one counting pass over logarithmic depth slices. What lies on the water goes first.</summary>
        static void Sort()
        {
            System.Array.Clear(starts, 0, Buckets + 1);
            for (int i = 0; i < count; i++)
            {
                ref var b = ref bits[i]; float d = Vector3.Dot(b.Pos - camPos, camFwd);
                int k = b.Pose == Pose.Flat ? 0 : Mathf.Clamp(Buckets - 1 - (int)(Mathf.Log(Mathf.Max(d, .3f) + 1) * 20), 1, Buckets - 1); bucketOf[i] = k; starts[k + 1]++;
            }
            for (int k = 1; k <= Buckets; k++) starts[k] += starts[k - 1];
            for (int i = 0; i < count; i++) order[starts[bucketOf[i]]++] = i;
        }

        // ---------------------------------------------------------------- small change
        static Bit spare;
        static ref Bit Add(Shape shape, Pose pose, Vector3 pos, Vector3 vel, Vector4 color, float size, float grow, float life, float rot = 0, float spin = 0, float drag = 0, float fall = 0, float ink = 0)
        {
            int i = count < Max ? count++ : -1; ref var b = ref (i < 0 ? ref spare : ref bits[i]);
            b = new Bit { Shape = shape, Pose = pose, Pos = pos, Vel = vel, Color = color, Size = size, Grow = grow, Life = life, Rot = rot, Spin = spin, Drag = drag, Fall = fall, Ink = ink, Width = 1 }; return ref b;
        }
        static Matrix4x4 Basis(Vector3 p, Vector3 x, Vector3 y) { var z = -camFwd; return new Matrix4x4(new Vector4(x.x, x.y, x.z, 0), new Vector4(y.x, y.y, y.z, 0), new Vector4(z.x, z.y, z.z, 0), new Vector4(p.x, p.y, p.z, 1)); }
        static Matrix4x4 Along(Vector3 mid, Vector3 dir, float len, float width) { var side = Vector3.Cross(dir, mid - camPos); side = side.sqrMagnitude > 1e-8f ? side.normalized : camUp; return Basis(mid, dir * len, side * width); }
        static Vector4 Lin(Color c) { var l = c.linear; return new Vector4(l.r, l.g, l.b, c.a); }
        static float R01 => Random.value; static float R360 => Random.value * 360;
        static float Rnd(float a, float b) => Random.Range(a, b);
        /// <summary>Things far away are painted bigger, so a hit at fifty metres still reads.</summary>
        static float Far(Vector3 p) => 1 + Mathf.Max(0, Vector3.Distance(p, camPos) - 10) * .022f;
    }
}
