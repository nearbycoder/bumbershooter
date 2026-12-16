using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>The sewing box: sprites from the atlases, text, layout, springs and numbers without garbage. Everything on screen is made here.</summary>
    public static class Kit
    {
        public const int Layer = 5;
        public static readonly Color Ink = C("1c2350"), Cream = C("fcf3dd"), Butter = C("f9cf58"), Coral = C("ef7259"), Red = C("d9432f"), Sea = C("79c9ba"), Leaf = C("86bb5c"), Faded = C("d8c9a6");
        /// <summary>The canvas of the kit roll, dyed for each place.</summary>
        static readonly Color[] cloths = { C("4d8f8c"), C("7d5a96"), C("46699a"), C("b8615f") };
        public static Color Cloth => cloths[Mathf.Clamp(Game.I.P.place, 0, 3)];
        public static UiTheme Theme => Game.I.Place.Theme;

        public static Color C(string hex) { int v = Convert.ToInt32(hex, 16); return new Color32((byte)(v >> 16), (byte)(v >> 8), (byte)v, 255); }
        public static Color Fade(this Color c, float a) { c.a = a; return c; }

        // ---------------------------------------------------------------- pictures

        [Serializable] class Cut { public string name, sheet; public float x, y, w, h, scale, l, b, r, t; }
        [Serializable] class Cuts { public Cut[] items; }
        static Dictionary<string, Cut> cuts; static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static TMP_FontAsset head, body; static Material headInk, bodyInk; static Texture2D cloth;

        public static void Init()
        {
            cuts = new Dictionary<string, Cut>(); sprites.Clear();
            foreach (var c in JsonUtility.FromJson<Cuts>(Resources.Load<TextAsset>("Ui/atlas").text).items) cuts[c.name] = c;
            head = Resources.Load<TMP_FontAsset>("Ui/Fonts/Londrina"); body = Resources.Load<TMP_FontAsset>("Ui/Fonts/Grandstander");
            headInk = Resources.Load<Material>("Ui/Fonts/LondrinaInk"); bodyInk = Resources.Load<Material>("Ui/Fonts/GrandstanderInk");
            cloth = Resources.Load<Texture2D>("Ui/cloth"); cloth.wrapMode = TextureWrapMode.Repeat;
        }

        /// <summary>A picture by the name it has in art/ui. Its size on screen is its drawn size at the 1920 x 1080 reference.</summary>
        public static Sprite Get(string name)
        {
            if (sprites.TryGetValue(name, out var s) && s) return s;
            if (!cuts.TryGetValue(name, out var c)) { Debug.LogError("[Ui] no picture " + name); return sprites[name] = null; }
            s = Sprite.Create(Resources.Load<Texture2D>("Ui/" + c.sheet), new Rect(c.x, c.y, c.w, c.h), new Vector2(.5f, .5f), 100 * c.scale, 0, SpriteMeshType.FullRect, new Vector4(c.l, c.b, c.r, c.t));
            s.name = name; return sprites[name] = s;
        }

        // ---------------------------------------------------------------- building

        /// <summary>An empty holder: anchored at (ax, ay) of its parent, moved by (x, y), centred on its own pivot.</summary>
        public static RectTransform Box(Transform parent, string name, float ax = .5f, float ay = .5f, float x = 0, float y = 0, float w = 0, float h = 0)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform; r.gameObject.layer = Layer; r.SetParent(parent, false);
            return r.At(ax, ay, x, y, w, h);
        }
        public static RectTransform At(this RectTransform r, float ax, float ay, float x, float y)
        {
            r.anchorMin = r.anchorMax = new Vector2(ax, ay); r.anchoredPosition = new Vector2(x, y); return r;
        }
        public static RectTransform At(this RectTransform r, float ax, float ay, float x, float y, float w, float h)
        {
            r.At(ax, ay, x, y); r.sizeDelta = new Vector2(w, h); return r;
        }
        public static RectTransform Pivot(this RectTransform r, float px, float py) { r.pivot = new Vector2(px, py); return r; }
        public static RectTransform Turn(this RectTransform r, float degrees) { r.localRotation = Quaternion.Euler(0, 0, degrees); return r; }
        /// <summary>Fills the parent, minus margins.</summary>
        public static RectTransform Fill(this RectTransform r, float left = 0, float bottom = 0, float right = 0, float top = 0)
        { r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top); return r; }
        public static RectTransform Rect(this Component c) => (RectTransform)c.transform;
        public static void Scale(this Transform t, float s) => t.localScale = new Vector3(s, s, 1);
        public static void Show(this Component c, bool on) { if (c.gameObject.activeSelf != on) c.gameObject.SetActive(on); }

        /// <summary>A picture at its own size (times scale).</summary>
        public static Image Pic(Transform parent, string sprite, float ax, float ay, float x, float y, float scale = 1)
        {
            var i = Box(parent, sprite, ax, ay, x, y).gameObject.AddComponent<Image>(); i.raycastTarget = false; i.Swap(sprite, scale); return i;
        }
        public static void Swap(this Image i, string sprite, float scale = 1)
        {
            i.sprite = Get(sprite); if (i.sprite) { var c = cuts[sprite]; i.rectTransform.sizeDelta = new Vector2(c.w, c.h) / c.scale * scale; }
        }
        /// <summary>A nine-slice of the given size. Edges with stitches are tiled, not stretched.</summary>
        public static Image Patch(Transform parent, string sprite, float ax, float ay, float x, float y, float w, float h, bool tiled = false)
        {
            var i = Box(parent, sprite, ax, ay, x, y, w, h).gameObject.AddComponent<Image>(); i.sprite = Get(sprite); i.raycastTarget = false;
            i.type = tiled ? Image.Type.Tiled : Image.Type.Sliced; i.fillCenter = !tiled; i.pixelsPerUnitMultiplier = 1; return i;
        }
        public static RawImage Canvas(Transform parent)
        {
            var r = Box(parent, "cloth").Fill().gameObject.AddComponent<RawImage>(); r.texture = cloth; r.raycastTarget = false; return r;
        }
        /// <summary>Keeps the weave the same size whatever the size of the cloth.</summary>
        public static void Weave(RawImage cloth, Vector2 size) => cloth.uvRect = new Rect(0, 0, size.x / 256, size.y / 256);

        public enum Face { Head, HeadInk, Body, BodyInk }
        /// <summary>Londrina for headings and numbers, Grandstander for the rest. The Ink faces carry a navy outline for use over the world.</summary>
        public static TextMeshProUGUI Text(Transform parent, string text, float size, Color color, float ax, float ay, float x, float y, float w, float h, Face face = Face.Head, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var t = Box(parent, "text", ax, ay, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            t.font = face <= Face.HeadInk ? head : body; if (face == Face.HeadInk) t.fontSharedMaterial = headInk;
            else if (face == Face.BodyInk) t.fontSharedMaterial = bodyInk;
            t.raycastTarget = false; t.fontSize = size; t.color = color; t.alignment = align; t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow; t.text = text; t.extraPadding = face == Face.HeadInk || face == Face.BodyInk;
            return t;
        }
        public static TextMeshProUGUI Wrap(this TextMeshProUGUI t) { t.textWrappingMode = TextWrappingModes.Normal; return t; }
        /// <summary>Shrinks long words instead of spilling them.</summary>
        public static TextMeshProUGUI Fit(this TextMeshProUGUI t, float min) { t.enableAutoSizing = true; t.fontSizeMax = t.fontSize; t.fontSizeMin = min; return t; }

        /// <summary>A nested canvas, so that what moves every frame does not rebuild what stands still.</summary>
        public static RectTransform Sheet(Transform parent, string name, int order = 0, bool touchable = false)
        {
            var r = Box(parent, name).Fill(); var c = r.gameObject.AddComponent<Canvas>();
            c.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            if (order != 0) { c.overrideSorting = true; c.sortingOrder = order; }
            if (touchable) r.gameObject.AddComponent<GraphicRaycaster>();
            return r;
        }
        public static CanvasGroup Group(this Component c) => c.TryGetComponent<CanvasGroup>(out var g) ? g : c.gameObject.AddComponent<CanvasGroup>();

        // ---------------------------------------------------------------- numbers without strings

        static readonly char[] buf = new char[48]; static int len;
        public static void Begin() => len = 0;
        public static void Put(char c) { if (len < buf.Length) buf[len++] = c; }
        public static void Put(string s) { for (int i = 0; i < s.Length; i++) Put(s[i]); }
        /// <summary>12,345,678</summary>
        public static void Long(double v)
        {
            v = Math.Floor(Math.Max(0, v)); if (v > 9e17) v = 9e17; long n = (long)v; int at = len, digits = 0;
            do { if (digits > 0 && digits % 3 == 0) Put(','); Put((char)('0' + n % 10)); n /= 10; digits++; } while (n > 0);
            Array.Reverse(buf, at, len - at);
        }
        const string Suffix = " kmbt";
        /// <summary>950, 9,999, 12.3k, 1.05m: what Economy.Short says, without the string.</summary>
        public static void Short(double v)
        {
            if (v < 10_000) { Long(v); return; }
            int i = 0; while (v >= 1000 && i < Suffix.Length - 1) { v /= 1000; i++; }
            Decimal(v, v >= 100 ? 0 : v >= 10 ? 1 : 2); Put(Suffix[i]);
        }
        public static void Decimal(double v, int places)
        {
            double f = Math.Pow(10, places), all = Math.Floor(v * f + 1e-6); Long(Math.Floor(all / f)); long frac = (long)(all - Math.Floor(all / f) * f);
            if (frac == 0) return;
            Put('.'); for (int k = places - 1; k >= 0 && frac > 0; k--) { long p = (long)Math.Pow(10, k); Put((char)('0' + frac / p)); frac %= p; }
        }
        /// <summary>0.4, 2.2, 34, 1.2k: a rate or a speed.</summary>
        public static void Rate(double v) { if (v < 10) Decimal(v, 1); else Short(v); }
        public static void Into(TMP_Text t) => t.SetCharArray(buf, 0, len);

        public static float Alternate(float seconds) => Mathf.Sin(Clock.RawNow * Mathf.PI * 2 / seconds);
    }

    /// <summary>A value on a spring. Everything in the interface that moves, moves on one of these: quick, with a tiny overshoot.</summary>
    public struct Bounce
    {
        public float X, V, To;
        public Bounce(float at) { X = To = at; V = 0; }
        /// <summary>speed is in wobbles a second, damp 1 = none of them visible.</summary>
        public float Step(float dt, float speed = 4.5f, float damp = .62f)
        {
            if (Prefs.Calm) damp = 1; float w = speed * Mathf.PI * 2;
            for (int n = Mathf.Max(1, Mathf.CeilToInt(dt / .008f)), i = 0; i < n; i++) { float h = dt / n; V += ((To - X) * w * w - 2 * damp * w * V) * h; X += V * h; }
            return X;
        }
        public void Snap(float at) { X = To = at; V = 0; }
        public void Kick(float v) { if (!Prefs.Calm) V += v; }
        public bool Still => Mathf.Abs(To - X) < .0005f && Mathf.Abs(V) < .005f;
    }
}
