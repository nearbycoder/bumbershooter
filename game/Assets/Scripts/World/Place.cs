using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Bumbershooter
{
    /// <summary>Colours the UI borrows from the current place.</summary>
    public struct UiTheme { public Color Paper, PaperDark, Ink, Accent, AccentInk, Good; }

    /// <summary>
    /// The scenery: sky dome, mirror water, weather, props, light, fog and post for one of the four places (DESIGN.md).
    /// The palettes are in Mood.cs, the props in PlaceBuilder*.cs.
    /// </summary>
    public sealed class Place
    {
        public int Index { get; private set; }
        public UiTheme Theme { get; private set; }
        /// <summary>World wind in m/s. Mostly +X. Gusts with time.</summary>
        public Vector3 Wind { get; private set; } = new Vector3(6, 0, 0);
        /// <summary>0 calm .. 1 full gust, for foliage, sound and flutter.</summary>
        public float Gust { get; private set; }
        /// <summary>Columns of rising air (x, radius, z). Standing in one lifts a floating player.</summary>
        public Vector3[] Updraughts { get; private set; } = { new Vector3(-9, 2.2f, 14), new Vector3(12, 2.2f, 17) };
        public Transform Root { get; private set; }
        /// <summary>The finale and the last-one moment: 0 = normal weather, 1 = rain stopped, sky clearing, sun through.</summary>
        public float Clearing { get; set; }
        /// <summary>0..1 the world holds its breath for the last one: darker, cooler, so that red is the brightest thing there is.</summary>
        public float Quiet { get; set; }
        /// <summary>The ending happens somewhere else: while set, the sky wears this mood (it may change every frame) and StageBank's painted clouds, and of the place itself only rain is drawn, and water if Flooded.</summary>
        public Mood Stage; public int StageBank; public bool Flooded;
        /// <summary>What the sky, light and weather look like right now (a blend of the two moods of the place).</summary>
        public Mood Now { get; } = new Mood();

        readonly Water water; readonly Weather weather; readonly Foliage foliage = new Foliage(); readonly PlaceBuilder builder;
        readonly Material sky; readonly Mesh dome, below; readonly Texture2D[] banks = new Texture2D[4]; readonly Light sun;
        readonly VolumeProfile post; readonly Bloom bloom; readonly ColorAdjustments grade; readonly SplitToning split;
        Mood wet, dry; float dressed = -1, hushed; int dressedLevel; float travelled; float gustAt, gustLen = 5, gustPeak; float filmed = -1;

        public Place()
        {
            water = new Water(); weather = new Weather(this); builder = new PlaceBuilder(foliage);
            sky = new Material(Shader.Find("Bumber/Sky")); sky.SetTexture("_Ceil", Resources.Load<Texture2D>("Paint/ceiling")); dome = Dome(-5, 90); below = Dome(-90, -5);
            Shader.SetGlobalTexture("_BPaint", Resources.Load<Texture2D>("Paint/brush"));
            sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadowStrength = 1; Quality.Sun(sun);
            post = Object.Instantiate(Resources.Load<VolumeProfile>("Render/Post")); post.TryGet(out bloom); post.TryGet(out grade); post.TryGet(out split);
            var v = new GameObject("Post").AddComponent<Volume>(); v.isGlobal = true; v.profile = post;
        }

        public void Build(int index)
        {
            Index = index; Clearing = Quiet = 0; travelled = 0; if (Root) { Root.gameObject.SetActive(false); Object.Destroy(Root.gameObject); } Root = new GameObject("Place").transform;
            wet = Mood.Of(index); dry = Mood.Clear(wet, index); dressed = filmed = -1;
            Updraughts = index switch { 0 => new[] { new Vector3(-13, 2.2f, 20), new Vector3(13.5f, 2.2f, 19) }, 1 => new[] { new Vector3(-12, 2.2f, 17), new Vector3(12.5f, 2.2f, 20) }, 2 => new[] { new Vector3(-12.5f, 2.4f, 18), new Vector3(13, 2.4f, 16), new Vector3(1, 2.4f, 24) }, _ => new[] { new Vector3(-12, 2.6f, 16), new Vector3(12, 2.6f, 18), new Vector3(-16, 2.6f, -6) } };
            Theme = Themes[index]; foliage.Clear(); builder.Build(index, Root, wet); water.Reset(); weather.Reset(); Dress();
        }

        static Color H(string s) => Mood.Hex(s);
        static readonly UiTheme[] Themes =
        {
            new UiTheme { Paper = H("FBF1D9"), PaperDark = H("E9D6AC"), Ink = H("2A3550"), Accent = H("F2A932"), AccentInk = H("33220F"), Good = H("2F9C86") },
            new UiTheme { Paper = H("FFF0DC"), PaperDark = H("EBCDBE"), Ink = H("2E2A5C"), Accent = H("FF9B54"), AccentInk = H("3A1A1E"), Good = H("4B9C9A") },
            new UiTheme { Paper = H("F6EEF0"), PaperDark = H("D9CBD8"), Ink = H("2C2B4E"), Accent = H("F56F9E"), AccentInk = H("3A0F28"), Good = H("2F9A8C") },
            new UiTheme { Paper = H("FFF8EA"), PaperDark = H("F3DCC8"), Ink = H("4A3560"), Accent = H("F5B63E"), AccentInk = H("40230F"), Good = H("6BAF8E") },
        };

        public void Tick(float dt)
        {
            // gusts come every so often, rise fast and die slowly; a little breath underneath
            float t = Clock.Now; if (t > gustAt + gustLen) { gustAt = t + Random.Range(1.5f, 6); gustLen = Random.Range(3.5f, 7); gustPeak = Random.Range(.45f, 1); }
            float k = Mathf.Clamp01((t - gustAt) / gustLen), blow = k <= 0 ? 0 : Mathf.Min(1, k * 4) * Mathf.Pow(1 - k, .7f) * gustPeak;
            Gust = Mathf.Lerp(Gust, Mathf.Clamp01(blow + .12f + .1f * Mathf.Sin(t * .7f) + .3f * (float)Game.I.P.puff), 1 - Mathf.Exp(-3 * dt));
            float turn = Mathf.Sin(t * .11f) * .16f; float speed = Now.WindBase + Now.WindGust * Gust; Wind = new Vector3(Mathf.Cos(turn) * speed, 0, Mathf.Sin(turn) * speed); travelled = Mathf.Repeat(travelled + speed * dt, 100000);
            if (Stage == null && (dressed != Clearing || hushed != Quiet || dressedLevel != Quality.Level)) Dress();
            builder.Tick(dt, this); weather.Tick(dt);
            if (Quality.MirrorLines > 0) filmed = -1; else if (Mathf.Abs(filmed - Clearing) > (Clearing is 0 or 1 ? .001f : .12f)) { filmed = Clearing; Air(); foliage.Draw(Game.I.Cam); Troupe.DrawFar(); water.Film(); }
        }

        public void Draw()
        {
            var cam = Game.I.Cam; Quality.Tick(); bool away = Stage != null; if (away) Dress(); Air();
            if (away && !Flooded) Graphics.RenderMesh(new RenderParams(sky) { worldBounds = new Bounds(cam.transform.position, Vector3.one * 1900) }, below, 0, Matrix4x4.identity);
            if (!away || Flooded) water.Draw(cam); else water.Rest(); if (!away) foliage.Draw(cam); weather.Draw(cam, away);
        }

        /// <summary>What every shader wants to know this frame, and the sky itself.</summary>
        void Air()
        {
            var cam = Game.I.Cam; var m = Now; var w = Wind; float speed = w.magnitude;
            Shader.SetGlobalVector(Id.Time, new Vector4(Clock.Now, travelled, 1 - Clearing * .6f, Clearing)); Shader.SetGlobalVector(Id.Wind, new Vector4(w.x / speed, w.z / speed, speed, Gust));
            Shader.SetGlobalVector(Id.Flash, weather.Flash); var at = weather.FlashDirection; sky.SetVector(Id.FlashAt, new Vector4(at.x, at.y, at.z, weather.FlashPower));
            float turn = Clock.Now * m.Drift; sky.SetVector(Id.Drift, new Vector4(turn, Index == 3 ? 0 : -travelled * .0011f, travelled * .0002f, m.CeilingScale)); water.Turn(turn);
            Graphics.RenderMesh(new RenderParams(sky) { worldBounds = new Bounds(cam.transform.position, Vector3.one * 1900) }, dome, 0, Matrix4x4.identity);
        }

        Texture2D Bank(int i) => banks[i] ? banks[i] : banks[i] = Resources.Load<Texture2D>("Paint/sky_" + i);

        /// <summary>Sends the blended mood to the shaders. Only when something changed.</summary>
        void Dress()
        {
            bool away = Stage != null; dressed = away ? -1 : Clearing; dressedLevel = Quality.Level; var m = Now; if (away) m.Blend(Stage, Stage, 0); else { m.Blend(wet, dry, Mathf.SmoothStep(0, 1, Clearing)); if (Quiet > 0) m.Hush(Quiet); hushed = Quiet; } var bank = Bank(away ? StageBank : Index);
            void C(int id, Color c, float a = 1, float power = 1) { var l = c.linear; Shader.SetGlobalVector(id, new Vector4(l.r * power, l.g * power, l.b * power, a)); }
            void S(int id, Color c) => sky.SetVector(id, c.linear);
            C(Id.Top, m.Top); C(Id.Mid, m.Mid); C(Id.Low, m.Low); C(Id.Haze, m.Haze); C(Id.Glow, m.Glow, m.GlowTight);
            Vector3 s = Mood.Direction(m.Sun), k = Mood.Direction(m.Key); Shader.SetGlobalVector(Id.SunDir, new Vector4(s.x, s.y, s.z, m.GlowWide)); Shader.SetGlobalVector(Id.KeyDir, k); sun.transform.rotation = Quaternion.LookRotation(-k);
            C(Id.KeyLight, m.KeyColor, 1, m.KeyPower); C(Id.AmbSky, m.AmbientSky, 1, m.AmbientPower); C(Id.AmbGround, m.AmbientGround, 1, m.AmbientPower * .8f); C(Id.Ao, m.AoTint, 1, .55f); C(Id.Rim, m.Rim, 1, m.RimPower);
            Shader.SetGlobalVector(Id.Fog, new Vector4(1 / m.FogMetres, m.FogFall, m.FogMost, m.FogClear));
            S(Id.CloudLit, m.CloudLit); S(Id.CloudLitB, m.CloudLitB); S(Id.CloudBody, m.CloudBody); S(Id.CloudShade, m.CloudShade); sky.SetTexture(Id.Bank, bank);
            sky.SetVector(Id.Cover, new Vector4(m.Bank, m.Ceiling, m.CloudHaze, m.Stars)); sky.SetVector(Id.Extra, new Vector4(m.Rays, m.FarRain, m.CloudLight, m.Swirl));
            water.Dress(m, bank); builder.Dress(m);
            bloom.intensity.value = m.Bloom; bloom.maxIterations.value = 3 + Quality.Level; grade.contrast.value = m.Contrast; grade.saturation.value = m.Saturation; split.shadows.value = m.ShadowTone; split.highlights.value = m.LightTone;
        }

        /// <summary>A brolly, boot, frog or player touched the water: ripple.</summary>
        public void Ripple(Vector3 pos, float strength) => water.Ripple(pos, strength);
        public void Lightning() => weather.Strike();

        static Mesh Dome(float low, float high)
        {
            const int cols = 96, rows = 24; var v = new Vector3[(cols + 1) * (rows + 1)]; var uv = new Vector2[v.Length]; var t = new int[cols * rows * 6]; int n = 0;
            for (int r = 0; r <= rows; r++) for (int c = 0; c <= cols; c++) { float a = (c / (float)cols - .5f) * Mathf.PI * 2, e = Mathf.Lerp(low, high, r / (float)rows) * Mathf.Deg2Rad; int i = r * (cols + 1) + c; v[i] = new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e)); uv[i] = new Vector2(c / (float)cols, 0); }
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) { int i = r * (cols + 1) + c, j = i + cols + 1; t[n++] = i; t[n++] = j; t[n++] = i + 1; t[n++] = i + 1; t[n++] = j; t[n++] = j + 1; }
            return new Mesh { name = "sky", vertices = v, uv = uv, triangles = t, bounds = new Bounds(Vector3.zero, Vector3.one * 2000) };
        }

        static class Id
        {
            static int P(string s) => Shader.PropertyToID(s);
            public static readonly int Time = P("_BTime"), Wind = P("_BWind"), Flash = P("_Flash"), FlashAt = P("_FlashAt"), Drift = P("_Drift"), Top = P("_SkyTop"), Mid = P("_SkyMid"), Low = P("_SkyLow"), Haze = P("_SkyHaze"), Glow = P("_SunGlow"), SunDir = P("_SunDir"), KeyDir = P("_KeyDir"),
                KeyLight = P("_KeyLight"), AmbSky = P("_AmbSky"), AmbGround = P("_AmbGround"), Ao = P("_AoTint"), Rim = P("_RimLight"), Fog = P("_Fog"), CloudLit = P("_CloudLit"), CloudLitB = P("_CloudLitB"), CloudBody = P("_CloudBody"), CloudShade = P("_CloudShade"), Bank = P("_Bank"), Cover = P("_Cover"), Extra = P("_Extra");
        }
    }
}
