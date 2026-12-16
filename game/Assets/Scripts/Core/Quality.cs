using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Bumbershooter
{
    /// <summary>
    /// Three steps: 0 Puddle (older phones, weak laptops), 1 Pond (phones, browsers), 2 Ocean. Picks one at boot, drops a step by itself when frames run long,
    /// and below the last step draws the world in fewer and fewer lines. Sets lines, mirror size, rain count, BrollyField.VisualCapPerSecond, shadows, smoothing.
    /// </summary>
    public static class Quality
    {
        public static int Level { get; private set; } = 1;
        public static bool Auto = true;
        /// <summary>Height of the mirror image in pixels, 0 = no mirror: the water shows a still panorama of the place (Water.Film).</summary>
        public static int MirrorLines { get; private set; }
        /// <summary>0..1 share of rain, reeds, leaves and petals to draw.</summary>
        public static float Density { get; private set; } = 1;
        /// <summary>Share of a full picture at level 2 that has to be painted now, roughly. For the pretended slowness of Dev.PerfDev.</summary>
        public static float Work => (Level == 2 ? 1 : Level == 1 ? .7f : .45f) * thin * thin;
        static Camera cam; static UniversalAdditionalCameraData extra; static float slow, settle, usual, first, before, at = -99, thin = 1; static int tall, top; static bool floor; static Light sun;
        // graphics chips as drivers and browsers name them: drawn by the processor or long retired, then those that live on a thin laptop's memory
        static readonly string[] Feeble = { "swiftshader", "llvmpipe", "basic render", "mali-4", "mali-t", "mali-g3", "mali-g5", "adreno (tm) 3", "adreno (tm) 4", "adreno (tm) 5", "adreno (tm) 6", "powervr" },
            Modest = { "intel", "radeon(tm) graphics", "radeon graphics", "radeon(tm) r", "radeon(tm) vega", "radeon vega" };

        public static void Init(Camera c)
        {
            cam = c; cam.nearClipPlane = .06f; cam.farClipPlane = 1000; cam.fieldOfView = 65; cam.allowHDR = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            extra = cam.GetUniversalAdditionalCameraData(); extra.renderPostProcessing = true; extra.requiresColorOption = CameraOverrideOption.Off; extra.dithering = true;
            if (Application.platform is RuntimePlatform.Android or RuntimePlatform.IPhonePlayer) Application.targetFrameRate = 60;      // they draw 30 a second unless told otherwise
            Set(Guess());
            if (Dev.Args.Has("quality")) { Auto = false; Set((int)Dev.Args.Num("quality", 1)); }                    // -bs-quality 0, ?quality=0
        }

        /// <summary>From the little a machine tells about itself. A browser knows neither memory nor, in some cases, the chip.</summary>
        static int Guess()
        {
            bool phone = Application.isMobilePlatform, web = Application.platform == RuntimePlatform.WebGLPlayer; string chip = SystemInfo.graphicsDeviceName.ToLowerInvariant(); bool Among(string[] names) => Array.Exists(names, chip.Contains);
            if (Among(Feeble) || !web && phone && SystemInfo.systemMemorySize < (chip.Contains("apple") ? 3500 : 5500)) return 0;
            int level = phone || web ? 1 : 2; return Among(Modest) && !chip.Contains("arc") || web && phone && !chip.Contains("apple") ? level - 1 : level;
        }

        /// <summary>The one directional light, made by Place.</summary>
        public static void Sun(Light light) { sun = light; Set(Level); }

        public static void Set(int level)
        {
            Level = Mathf.Clamp(level, 0, 2); settle = 4; slow = 0; if (Level > 0) thin = 1;
            MirrorLines = new[] { 0, 540, 810 }[Level]; Density = new[] { .4f, .75f, 1 }[Level]; BrollyField.VisualCapPerSecond = new[] { 40, 70, 130 }[Level];
            if (sun) sun.shadows = Level == 0 ? LightShadows.None : LightShadows.Soft;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                tall = Screen.height; urp.renderScale = Mathf.Clamp(new[] { 810f, 1080, 1620 }[Level] * thin / Mathf.Max(tall, 1), .25f, Level == 0 ? .75f * thin : 1); urp.msaaSampleCount = new[] { 2, 2, 4 }[Level]; urp.supportsCameraDepthTexture = Level > 0; urp.mainLightShadowmapResolution = Level == 2 ? 2048 : 1024;
            }
            QualitySettings.lodBias = Level == 0 ? .7f : 1.2f;
        }

        /// <summary>Call once a frame. Off-screen targets have no multisampling of their own, so they get smoothed afterwards; long frames step the level down.</summary>
        public static void Tick()
        {
            if (!cam) return;
            var want = cam.targetTexture && cam.targetTexture.antiAliasing < 2 && Level > 0 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
            if (extra.antialiasing != want) { extra.antialiasing = want; extra.antialiasingQuality = AntialiasingQuality.High; }
            if (tall != Screen.height) { float keep = settle; Set(Level); settle = keep; }
            if (!Auto || floor || Clock.Locked > 0 || !Application.isFocused) return;
            float ms = Time.unscaledDeltaTime * 1000; if (ms > 500) return;                                                 // the machine's time, not the game's. A loading pause says nothing
            usual = Mathf.Lerp(usual, ms, .05f); if (settle > 0) { settle -= ms / 1000; return; }
            slow = Mathf.Clamp(slow + (ms > 40 ? ms * 2 : ms > 24 ? ms : -ms * .7f) / 1000, 0, 6); if (slow < 3) return;
            bool again = Time.unscaledTime - at < 12; at = Time.unscaledTime; if (!again) { first = usual; top = Level; }        // only what follows a step shortly says whether the step was any good
            else if (Level == 0 && usual > first * .93f) { floor = true; Set(top); return; }                                  // nothing helped: the screen or the browser allows no more, so at least it looks well
            else if (thin < 1 && usual > before * .93f) { floor = true; thin /= .8f; Set(0); return; }                        // fewer lines were no help: it is not the graphics chip that is slow
            before = usual; if (Level > 0) Set(Level - 1); else { thin *= .8f; floor = thin < .6f; Set(0); }
            Debug.Log($"[Quality] frames of {usual:0} ms: {Level}, {thin:0.00} of its lines");
        }
    }
}
