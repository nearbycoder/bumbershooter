using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Bumbershooter
{
    /// <summary>
    /// Three steps: 0 Puddle (older phones, weak laptops), 1 Pond (phones, browsers), 2 Ocean. Picks one at boot, drops a step by itself when frames run long.
    /// Sets render scale, mirror size, rain count, BrollyField.VisualCapPerSecond, shadows, smoothing.
    /// </summary>
    public static class Quality
    {
        public static int Level { get; private set; } = 1;
        public static bool Auto = true;
        /// <summary>Height of the mirror image in pixels, 0 = no mirror.</summary>
        public static int MirrorLines { get; private set; }
        /// <summary>0..1 share of rain, reeds, leaves and petals to draw.</summary>
        public static float Density { get; private set; } = 1;
        static Camera cam; static UniversalAdditionalCameraData extra; static float slow, settle; static Light sun;

        public static void Init(Camera c)
        {
            cam = c; cam.nearClipPlane = .06f; cam.farClipPlane = 1000; cam.fieldOfView = 65; cam.allowHDR = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            extra = cam.GetUniversalAdditionalCameraData(); extra.renderPostProcessing = true; extra.requiresColorOption = CameraOverrideOption.Off; extra.dithering = true;
            bool phone = Application.isMobilePlatform, weak = phone && SystemInfo.systemMemorySize < 5500 || Application.platform == RuntimePlatform.WebGLPlayer && SystemInfo.graphicsMemorySize < 3000 || SystemInfo.graphicsShaderLevel < 35;
            Set(weak ? 0 : phone || Application.platform == RuntimePlatform.WebGLPlayer ? 1 : 2);
        }

        /// <summary>The one directional light, made by Place.</summary>
        public static void Sun(Light light) { sun = light; Set(Level); }

        public static void Set(int level)
        {
            Level = Mathf.Clamp(level, 0, 2); settle = 4; slow = 0;
            MirrorLines = new[] { Application.isMobilePlatform ? 0 : 270, 540, 810 }[Level]; Density = new[] { .4f, .75f, 1 }[Level]; BrollyField.VisualCapPerSecond = new[] { 40, 70, 130 }[Level];
            if (sun) sun.shadows = Level == 0 ? LightShadows.None : LightShadows.Soft;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
            {
                urp.renderScale = new[] { .75f, 1, 1 }[Level]; urp.msaaSampleCount = new[] { 2, 2, 4 }[Level]; urp.supportsCameraDepthTexture = Level > 0; urp.shadowDistance = Level == 2 ? 48 : 36; urp.mainLightShadowmapResolution = Level == 2 ? 2048 : 1024;
            }
            QualitySettings.lodBias = Level == 0 ? .7f : 1.2f;
        }

        /// <summary>Call once a frame. Off-screen targets have no multisampling of their own, so they get smoothed afterwards; long frames step the level down.</summary>
        public static void Tick()
        {
            if (!cam) return;
            var want = cam.targetTexture && cam.targetTexture.antiAliasing < 2 && Level > 0 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None;
            if (extra.antialiasing != want) { extra.antialiasing = want; extra.antialiasingQuality = AntialiasingQuality.High; }
            if (!Auto || Level == 0 || Clock.Locked > 0 || !Application.isFocused) return;
            if (settle > 0) { settle -= Clock.Raw; return; }
            slow = Mathf.Clamp(slow + (Clock.Raw > 1 / 42f ? Clock.Raw : -Clock.Raw * .7f), 0, 6); if (slow > 3) Set(Level - 1);
        }
    }
}
