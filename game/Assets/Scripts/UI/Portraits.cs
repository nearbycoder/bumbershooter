using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>
    /// Little pictures of real things from the world for pockets and labels: one hidden camera on layer 31 takes each portrait once,
    /// then a pass of navy ink is drawn round the edge, so that it belongs to the same storybook as the rest of the interface.
    /// </summary>
    public static class Portraits
    {
        const int Layer = 31, Size = 512;
        /// <summary>Half the height of the picture an open umbrella sits in, in metres: the widest one just fits.</summary>
        public const float Wide = 1.2f;
        static Camera cam; static Material inker; static readonly Dictionary<int, RenderTexture> shots = new Dictionary<int, RenderTexture>();
        static readonly Vector3 Booth = new Vector3(0, 400, 0);      // high and dry: things near the water line are painted wet

        /// <summary>An umbrella of this kind, open or folded. Null when there is no model to photograph yet.</summary>
        public static Texture Brolly(int kind, bool folded = false)
        {
            int key = kind + (folded ? 100 : 0); if (shots.TryGetValue(key, out var rt) && rt && rt.IsCreated()) return rt;
            var holder = Holder(); var t = BrollyLook.Prop(kind, holder); BrollyLook.SetFold(t, folded ? 1 : 0);
            // Model space runs from the handle at -1 to the tip at +0.42. Folded ones hang by their spike, like in the Stand.
            t.localRotation = folded ? Quaternion.Euler(0, 20, 180) : Quaternion.Euler(-14, 24, -13);
            t.localPosition = folded ? new Vector3(0, -.29f, 0) : new Vector3(-.04f, .22f, 0);
            if (kind == 8) t.localScale *= .88f;        // the Jellybell's lip reaches further out than anybody's
            return Shoot(key, holder, folded ? .80f : Wide, 0);
        }
        public static Texture Frog(int style)
        {
            int key = 200 + style; if (shots.TryGetValue(key, out var rt) && rt && rt.IsCreated()) return rt; if (!Models.Has("frog")) return null;
            var holder = Holder(); var f = Models.Spawn("frog", holder, default, 155); var s = FrogStyle.All[style % Cast.FrogStyles];
            Models.Tint(f, s.Skin, s.Belly, s.Spots);
            var head = Models.Find(f, "head"); if (head && Models.Has("hat_" + style)) { var hat = Models.Spawn("hat_" + style, head); hat.rotation = f.rotation; }
            f.localPosition = new Vector3(0, -.31f, 0); return Shoot(key, holder, .42f, 6);
        }
        public static Texture Mate(int i)
        {
            int key = 300 + i; if (shots.TryGetValue(key, out var rt) && rt && rt.IsCreated()) return rt; if (!Models.Has("mate_" + i)) return null;
            var holder = Holder(); var m = Models.Spawn("mate_" + i, holder, default, 176); var b = Bounds(m);
            m.localPosition = new Vector3(0, -(b.max.y - Booth.y) + .36f, 0); return Shoot(key, holder, .44f, 4);
        }
        public static Texture Wellington()
        {
            const int key = 400; if (shots.TryGetValue(key, out var rt) && rt && rt.IsCreated()) return rt; if (!Models.Has("wellington")) return null;
            var holder = Holder(); var m = Models.Spawn("wellington", holder, default, 118); var c = Bounds(m).center - Booth; m.localPosition = -c;
            holder.rotation = Quaternion.Euler(0, 0, 18); return Shoot(key, holder, .44f, 8);
        }

        /// <summary>The same kind lamp for everybody, whatever the weather outside. Place.cs sets these again for the world, we only borrow them.</summary>
        static readonly (int id, Vector4 studio)[] lamps =
        {
            (Shader.PropertyToID("_KeyDir"), new Vector3(-.52f, .62f, -.59f)), (Shader.PropertyToID("_KeyLight"), new Vector4(.92f, .85f, .74f, 1)), (Shader.PropertyToID("_RimLight"), new Vector4(.7f, .75f, .8f, 1)),
            (Shader.PropertyToID("_AmbSky"), new Vector4(.44f, .47f, .52f, 1)), (Shader.PropertyToID("_AmbGround"), new Vector4(.34f, .31f, .32f, 1)), (Shader.PropertyToID("_SunDir"), new Vector4(.5f, .6f, .62f, 0)),
            (Shader.PropertyToID("_Fog"), Vector4.zero), (Shader.PropertyToID("_Flash"), Vector4.zero),
        };
        static readonly Vector4[] weather = new Vector4[lamps.Length];
        static void Studio(bool on)
        {
            for (int i = 0; i < lamps.Length; i++)
            {
                if (on) weather[i] = Shader.GetGlobalVector(lamps[i].id); Shader.SetGlobalVector(lamps[i].id, on ? lamps[i].studio : weather[i]);
            }
        }

        /// <summary>Shows a portrait without its lowest part (a share of the height), so that nothing sticks out beside the pocket somebody sits in.</summary>
        public static void Show(RectTransform box, Texture portrait, float without, Color color)
        {
            var r = box.gameObject.AddComponent<RawImage>(); r.texture = portrait; r.raycastTarget = false; r.color = color; without = Mathf.Clamp01(without);
            float h = box.sizeDelta.y;
            r.uvRect = new Rect(0, without, 1, 1 - without); box.sizeDelta = new Vector2(box.sizeDelta.x, h * (1 - without));
            box.anchoredPosition += new Vector2(0, h * without / 2);
        }

        static Transform Holder() { var h = new GameObject("portrait").transform; h.position = Booth; return h; }
        static Bounds Bounds(Transform t)
        {
            var b = new Bounds(Booth, Vector3.zero); bool any = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>()) { if (any) b.Encapsulate(r.bounds); else b = r.bounds; any = true; } return b;
        }

        static Texture Shoot(int key, Transform holder, float half, float down)
        {
            var parts = holder.GetComponentsInChildren<Renderer>(); if (parts.Length == 0) { Object.Destroy(holder.gameObject); shots[key] = null; return null; }
            foreach (var r in parts) r.gameObject.layer = Layer;
            if (!cam)
            {
                cam = new GameObject("Portrait camera").AddComponent<Camera>(); cam.enabled = false; cam.orthographic = true; cam.cullingMask = 1 << Layer;
                cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.clear; cam.nearClipPlane = .1f; cam.farClipPlane = 12; cam.allowHDR = false;
                var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false;
                inker = new Material(Shader.Find("Bumber/UiInk"));
            }
            cam.transform.rotation = Quaternion.Euler(down, 0, 0); cam.transform.position = Booth - cam.transform.forward * 5; cam.orthographicSize = half;
            var raw = RenderTexture.GetTemporary(Size * 2, Size * 2, 24, RenderTextureFormat.ARGB32); raw.filterMode = FilterMode.Bilinear; cam.targetTexture = raw;
            Studio(true); cam.Render(); Studio(false); cam.targetTexture = null;
            var rt = new RenderTexture(Size, Size, 0, RenderTextureFormat.ARGB32) { useMipMap = true, autoGenerateMips = true, name = "portrait " + key };
            Graphics.Blit(raw, rt, inker);
            RenderTexture.ReleaseTemporary(raw); Object.DestroyImmediate(holder.gameObject); return shots[key] = rt;
        }
    }
}
