using UnityEngine;

namespace Bumbershooter
{
    /// <summary>The umbrella stand: swallows brollies, shows off what is in it, rings, and pays out. Also keeps the flap counter and the weathervanes.</summary>
    public sealed class Stand
    {
        Transform root; Joint bell, clapper; Vector3 mouthAt = new Vector3(0, 1.1f, 0);
        Material lamps; static readonly int Glow = Shader.PropertyToID("_Glow");
        readonly FlapBoard board = new FlapBoard(); readonly Vanes vanes = new Vanes();
        Jelly squash, tilt, swing, clap; float tremble, full;
        static Game G => Game.I;
        static readonly Quaternion Facing = Quaternion.LookRotation(new Vector3(-Layout.Stand.x * .72f, 0, -Layout.Stand.z));

        public Vector3 Mouth => root ? root.TransformPoint(mouthAt) : Layout.Stand + Vector3.up * 1.1f;

        public void Rebuild()
        {
            if (!root)
            {
                root = Models.Spawn("stand", null, Layout.Stand); root.rotation = Facing; Water.Wade(root, Water.Yours);
                bell = new Joint(root, "bell"); clapper = new Joint(root, "clapper"); var m = Models.Find(root, "mouth"); if (m) mouthAt = root.InverseTransformPoint(m.position);
                board.Attach(root, Models.Find(root, "board")); BuildLeg();
                lamps = new Material(Models.Toon) { name = "lamps" }; var g = Models.Find(root, "glow"); if (g && g.TryGetComponent<Renderer>(out var r)) r.sharedMaterial = lamps;
            }
            flying = 0; piled = 0; bursts = 0; ringing = -1; System.Array.Clear(owed, 0, owed.Length); board.Jump(G.P.total); Fill(); vanes.Rebuild();
        }

        // ---------------------------------------------------------------- in they go

        struct Flight { public int Kind, Count; public Vector3 From; public float T, Dur, Seed; }
        readonly Flight[] air = new Flight[96]; int flying; readonly int[] owed = new int[12];
        int streak; float streakAge;

        /// <summary>A brolly (bundle) sails from here into the mouth, then Profile.Bank is called when it drops in.</summary>
        public void Throw(int kind, int count, Vector3 from)
        {
            if (flying == air.Length) { owed[kind] += count; return; }
            float far = (Mouth - from).magnitude; air[flying++] = new Flight { Kind = kind, Count = count, From = from, Dur = Mathf.Clamp(.26f + far * .035f, .28f, .75f), Seed = Random.value };
        }

        void Drop(in Flight f)
        {
            owed[f.Kind] += f.Count; latest = f.Kind; streak = streakAge < .9f ? streak + 1 : 0; streakAge = 0;
            squash.V -= 1.1f; tilt.V += (f.Seed - .5f) * 26; tremble = 1;
            Sfx.At("bank", Mouth, .8f, Note(streak)); if (flying < 12) Fx.Ring(Mouth + Vector3.up * .05f, .55f, BrollyLook.Tint(f.Kind));
        }
        int latest = -1;
        /// <summary>Climbs a pentatonic ladder while the streak lasts, two octaves at most.</summary>
        static float Note(int step) { int s = Mathf.Min(step / 2, 10); return Mathf.Pow(2, (s / 5 * 12 + Penta[s % 5]) / 12f) * .84f; }
        static readonly int[] Penta = { 0, 2, 4, 7, 9 };

        // ---------------------------------------------------------------- the heap

        struct Item { public int Kind; public float Seed, Age; }
        const int Upright = 14, Jammed = 44, Leaning = 64, Heap = 92; readonly Item[] pile = new Item[Heap]; int piled;

        static int Visible(long n) => n <= Upright ? (int)n : Mathf.Min(Heap, Upright + Mathf.RoundToInt((Heap - Upright) * (1 - Mathf.Exp(-(n - Upright) / 230f))));

        void Fill()
        {
            int want = Visible(G.P.InStand); if (piled > want) piled = want;
            while (piled < want) { pile[piled] = new Item { Kind = latest >= 0 && G.P.inStand[latest] > 0 ? latest : Pick(), Seed = Mathf.Repeat(piled * .6180f + .13f, 1) }; piled++; latest = -1; }
            if (latest >= 0 && want > 0) { int i = Random.Range(want / 3, want); pile[i].Kind = latest; pile[i].Age = 0; latest = -1; }
        }
        /// <summary>A random brolly out of what is really in there.</summary>
        static int Pick()
        {
            var box = G.P.inStand; double x = Random.value * G.P.InStand; for (int k = 0; k < box.Length; k++) if ((x -= box[k]) < 0) return k; return 0;
        }

        /// <summary>Where the i-th brolly of the heap sits, in the Stand's own space (front is +Z). Nothing in front climbs as high as the counter.</summary>
        static void Place(int i, float seed, float size, out Vector3 at, out Quaternion rot, out float fold)
        {
            float turn = i * 2.39996f, r2 = Mathf.Repeat(seed * 7.31f, 1), r3 = Mathf.Repeat(seed * 13.7f, 1); fold = 1;
            float a = (Mathf.Repeat(turn * .159155f, 1) - .5f) * 280 * Mathf.Deg2Rad; var o = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); var across = new Vector3(o.z, 0, -o.x);      // never at the back, the post is there
            Vector3 handle;                                          // which way the handle points
            if (i < Upright)
            {   // ends down in the mouth, handles out
                float r = Mathf.Sqrt((i + .5f) / Upright); o = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)); handle = (Vector3.up + o * (r * .34f + r2 * .08f)).normalized; at = o * (r * .36f) + Vector3.up * (1.64f + r3 * .14f - r * .1f) - handle * size;
            }
            else if (i < Jammed)
            {   // jammed in sideways between the others, every other one the wrong way round, some giving up on being shut
                float k = (i - Upright) / (float)(Jammed - Upright), up = (Mathf.Lerp(6, 26, Mathf.Abs(Mathf.Sin(a))) + r2 * 14 - k * 10) * Mathf.Deg2Rad; var way = o * Mathf.Cos(up) + Vector3.up * Mathf.Sin(up) + across * (r3 - .5f) * .5f; way.Normalize();
                bool wrong = i % 2 == 0; handle = wrong ? -way : way; at = o * .06f + Vector3.up * (1.1f + k * .14f) + way * (wrong ? .86f * size : .34f * size); if (wrong && Mathf.Abs(a) > 1.2f && i % 3 == 0) { fold = .62f + r3 * .2f; at += o * .14f - Vector3.up * .22f; }
            }
            else if (i < Leaning)
            {   // leaning against the foot, ends in the mud
                handle = (Vector3.up - o * (.5f + r2 * .22f) + across * (r3 - .5f) * .6f).normalized; at = o * (.95f + r2 * .22f) + Vector3.up * -.16f + handle * (BrollyLook.TipY * size); if (i % 6 == 2) fold = .62f;
            }
            else
            {   // and the rest has simply fallen off and floats about
                float yaw = seed * 720; handle = Quaternion.Euler(r2 * 10 - 7, yaw, 0) * Vector3.forward; at = o * (1.15f + r3 * .62f) + Vector3.up * (.03f + .025f * Mathf.Sin(Clock.Now * 1.7f + seed * 30)) - handle * (.25f * size); if (i % 5 == 1) fold = .5f;
            }
            rot = Quaternion.FromToRotation(Vector3.up, -handle) * Quaternion.Euler(0, seed * 360, 0);
        }

        const float PropSize = .74f;
        static float Size(int kind) => Mathf.Lerp(1, Economy.Kinds[kind].Size, .4f) * PropSize;

        // ---------------------------------------------------------------- out they come

        struct Burst { public int Kind; public Vector3 At, Vel; public Quaternion Rot; public float T, Pop, Size; public int Buttons; }
        readonly Burst[] burst = new Burst[Heap]; int bursts; float ringing = -1; int payout;

        /// <summary>Rings the bell and cashes in, with the full fountain of buttons. Safe to call with nothing in it. Works from any distance.</summary>
        public void Ring()
        {
            swing.V += 900; clap.V -= 1500; sinceKick = 0; Sfx.At("bell", Mouth + Vector3.up); double v = G.P.CashIn(); autoIn = AutoEvery;
            if (v <= 0) { tilt.V += 30; return; }
            if (!G.P.autoBell && v < 1e4) Fx.Popup(Mouth + Vector3.up * 1.9f, "+" + (long)v, new Color(1, .84f, .3f), Mathf.Min(1.5f, 1 + .12f * Mathf.Log10((float)v)));
            squash.V -= 7.5f; ringing = 0; payout = Mathf.Clamp(Mathf.RoundToInt(10 + 11 * Mathf.Log((float)v / 5 + 1, 2)), 12, 190);
        }

        void Erupt()
        {
            squash.V += 15; Fx.Shake((G.P.autoBell ? .05f : .16f) * Near); Fx.Ring(Mouth, 1.8f); Sfx.At("buttons", Mouth);
            bursts = piled; int share = Mathf.Max(1, payout / Mathf.Max(1, Mathf.Min(piled, 16)));
            for (int i = 0; i < piled; i++)                       // up in one bloom, then one after the other goes pop
            {
                var p = pile[i]; float size = Size(p.Kind); Place(i, p.Seed, size, out var at, out var rot, out _); var up = root.rotation * rot * Vector3.down; float a = p.Seed * 6.283f;
                burst[i] = new Burst { Kind = p.Kind, At = root.TransformPoint(at), Rot = root.rotation * rot, Size = size, Pop = .28f + i * Mathf.Min(.045f, .8f / piled), Buttons = i < 16 ? share : 0, Vel = up * Random.Range(1.5f, 3.5f) + Vector3.up * Random.Range(3.2f, 6.5f) + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 1.6f };
            }
            piled = 0;
        }
        float Near => Mathf.InverseLerp(26, 3, (G.Player.Pos - Layout.Stand).magnitude);

        // ---------------------------------------------------------------- the automatic bell: a boot on a hinge that kicks it
        const float AutoEvery = 4, KickTime = .07f; Transform leg; float autoIn = AutoEvery, sinceKick = 9, legSide = 1;

        void BuildLeg()
        {
            if (!bell.T) return; var at = root.InverseTransformPoint(bell.T.position); legSide = Mathf.Sign(at.x);
            leg = new GameObject("leg").transform; leg.SetParent(root, false); leg.localPosition = at + new Vector3(-.31f * legSide, -.62f, .07f);
            var brass = new Color(.85f, .63f, .25f); var rod = new GameObject("rod"); rod.transform.SetParent(leg, false); rod.AddComponent<MeshRenderer>().sharedMaterial = Models.Toon;
            rod.AddComponent<MeshFilter>().sharedMesh = Shapes.Lathe(brass, 8, new Vector2(0, -.05f), new Vector2(.042f, -.04f), new Vector2(.048f, 0), new Vector2(.036f, .04f), new Vector2(.016f, .06f), new Vector2(.014f, .2f), new Vector2(.024f, .215f), new Vector2(.024f, .235f), new Vector2(.014f, .25f), new Vector2(.016f, .36f));
            var boot = Models.Spawn("boot", leg, new Vector3(0, .42f, 0), 0, .8f); boot.localRotation = Quaternion.LookRotation(Vector3.left * legSide, Vector3.down);
            var rubber = new Material(Models.Toon) { name = "bell boot" }; rubber.SetColor("_KeyA", Boots.Rubber[3].linear); rubber.SetColor("_KeyB", new Color(1, .9f, .7f).linear); foreach (var r in boot.GetComponentsInChildren<Renderer>()) r.sharedMaterial = rubber;
        }

        /// <summary>Hangs, winds up when the time comes, kicks so that the toe meets the bell as it rings, and dangles out.</summary>
        void SwingLeg(float dt)
        {
            if (!leg) return; bool on = G.P.autoBell; if (leg.gameObject.activeSelf != on) leg.gameObject.SetActive(on); if (!on) return; sinceKick += dt;
            float angle = 126 - 66 * Mathf.Exp(-3.2f * sinceKick) * Mathf.Cos(sinceKick * 11) + 30 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.9f, .15f, autoIn)); if (autoIn < KickTime) angle = Mathf.Lerp(60, 156, autoIn / KickTime);
            leg.localRotation = Quaternion.Euler(0, 0, -legSide * angle);
        }

        // ---------------------------------------------------------------- every frame

        public void Tick(float dt)
        {
            if (!root) return; var P = G.P;
            if (P.autoBell && P.InStand > 0 && (autoIn -= dt) < 0) Ring(); SwingLeg(dt);

            streakAge += dt; bool any = false;
            for (int i = flying - 1; i >= 0; i--) { air[i].T += dt / air[i].Dur; if (air[i].T >= 1) { Drop(air[i]); air[i] = air[--flying]; } }
            for (int k = 0; k < owed.Length; k++) if (owed[k] > 0) { P.Bank(k, owed[k]); owed[k] = 0; any = true; }
            if (ringing < 0 && (any || piled != Visible(P.InStand))) Fill();
            if (ringing >= 0 && (ringing += dt) > .085f) { ringing = -1; Erupt(); Fill(); }
            for (int i = 0; i < piled; i++) pile[i].Age += dt;
            for (int i = bursts - 1; i >= 0; i--)
            {
                ref var b = ref burst[i]; b.T += dt; b.Vel.y -= 9 * dt; b.Vel *= 1 - 1.2f * dt; b.At += b.Vel * dt; b.Rot = Quaternion.Slerp(b.Rot, Quaternion.Euler(b.Vel.z * 6, b.T * 300, -b.Vel.x * 6), 1 - Mathf.Exp(-8 * dt));
                if (b.T < b.Pop) continue;
                if (b.Buttons > 0) { Fx.Buttons(b.At, b.Buttons); Fx.Snap(b.At, BrollyLook.Tint(b.Kind), .5f); Sfx.At("button", b.At, .6f, .9f + b.T * .6f); } else Fx.Shreds(b.At, BrollyLook.Tint(b.Kind), .6f);
                burst[i] = burst[--bursts];
            }

            tremble = Mathf.Max(0, tremble - dt * 3.2f); squash.Step(0, 240, 11, dt); tilt.Step(0, 180, 8, dt); swing.Step(0, 120, 2.6f, dt); clap.Step(swing.X * .4f, 260, 4, dt);
            float s = Mathf.Clamp(1 + squash.X * .42f, .62f, 1.5f), w = 1 / Mathf.Sqrt(s); root.localScale = new Vector3(w, s, w); root.rotation = Facing * Quaternion.Euler(tilt.X * .4f, 0, Mathf.Clamp(tilt.X, -9, 9));
            bell.Turn(0, 0, Mathf.Clamp(swing.X, -58, 58)); clapper.Turn(0, 0, Mathf.Clamp(clap.X - swing.X * .6f, -34, 34));
            board.Tick(dt, P.total, root); lamps.SetFloat(Glow, .9f + 1.6f * board.Lamps); full = Mathf.InverseLerp(60, 600, P.InStand); vanes.Tick(dt); DrawPile();
        }

        /// <summary>Queues all that is not a GameObject: the counter's flaps, the heap, the ones sailing in, the ones bursting out.</summary>
        public void DrawPile()
        {
            if (!root) return; board.Draw(); var sky = G.Sky; float n = Clock.Now; var m = root.localToWorldMatrix;
            for (int i = 0; i < piled; i++)
            {
                var p = pile[i]; float size = Size(p.Kind), pop = Mathf.Clamp01(p.Age / .22f); Place(i, p.Seed, size, out var at, out var rot, out float fold);
                float shiver = i < Leaning ? (tremble * tremble * (i < Upright ? 2.5f : 5.5f) + full) * Mathf.Sin(n * 47 + p.Seed * 40) : 0; rot = Quaternion.Euler(shiver, 0, shiver * .7f * Mathf.Cos(p.Seed * 30)) * rot;
                at += rot * Vector3.up * -(1 - pop) * .5f; size *= 1 + Mathf.Sin(pop * Mathf.PI) * .12f;
                sky.DrawExtra(p.Kind, m * Matrix4x4.TRS(at, rot, Vector3.one * size), new Vector4(fold - .03f * Mathf.Sin(n * 2 + p.Seed * 9), (1 - pop) * .12f, p.Seed, 0));
            }
            var mouth = Mouth;
            for (int i = 0; i < flying; i++)
            {
                var f = air[i]; float u = f.T, size = Size(f.Kind), far = (mouth - f.From).magnitude; var at = Vector3.Lerp(f.From, mouth + Vector3.up * (.36f - .5f * u * u), u) + Vector3.up * (4 * u * (1 - u) * Mathf.Min(1.1f, .3f + far * .09f));
                // ends point down, whatever it does on the way
                var spin = Quaternion.Euler(0, f.Seed * 360, 180) * Quaternion.Euler((1 - u) * (1 - u) * (f.Seed > .5f ? 560 : -560), 0, 0);
                sky.DrawExtra(f.Kind, Matrix4x4.TRS(at, spin, Vector3.one * size * (1 - .45f * u * u * u)), new Vector4(1, 0, f.Seed, 0));
            }
            for (int i = 0; i < bursts; i++)
            {
                var b = burst[i]; float open = Mathf.Clamp01(b.T / .14f), end = Mathf.InverseLerp(b.Pop, b.Pop - .09f, b.T); open = 1 - Mathf.Pow(1 - open, 3) + Mathf.Sin(open * Mathf.PI) * .25f;
                sky.DrawExtra(b.Kind, Matrix4x4.TRS(b.At, b.Rot, Vector3.one * (b.Size * Mathf.Lerp(.15f, 1.05f, end))), new Vector4(Mathf.Max(0, 1 - open), 1 - end, .5f, 1));
            }
        }

        // ---------------------------------------------------------------- you and it

        /// <summary>"Ring" when the player is close and looking at it, else null.</summary>
        public string Offer(Vector3 eye, Vector3 aim)
        {
            if (G.P.InStand <= 0 && flying == 0) return null; var to = Layout.Stand + Vector3.up * 1.3f - eye; float far = to.magnitude;
            return far < 8.5f && Vector3.Dot(to, aim) > far * (far < 3 ? .8f : .95f) ? "Ring" : null;
        }
        public bool Interact(Vector3 eye, Vector3 aim) { if (Offer(eye, aim) == null) return false; Ring(); return true; }
    }
}
