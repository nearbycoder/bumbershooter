using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BumbershooterEditor
{
    /// <summary>
    /// The whole render setup as code: one URP asset, one forward renderer, one post profile. Quality.cs turns the knobs at runtime.
    /// Everything we do not use is switched off here so its shader variants never reach the build.
    /// </summary>
    public static class PipelineSetup
    {
        const string AssetPath = "Assets/Settings/Bumber.asset", RendererPath = "Assets/Settings/BumberRenderer.asset", PostPath = "Assets/Resources/Render/Post.asset";

        public static void Apply()
        {
            Directory.CreateDirectory("Assets/Settings"); Directory.CreateDirectory("Assets/Resources/Render");
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (!renderer)
            {
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset");
                AssetDatabase.CreateAsset(renderer, RendererPath); ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
            }
            renderer.renderingMode = RenderingMode.Forward; renderer.copyDepthMode = CopyDepthMode.AfterOpaques; renderer.depthPrimingMode = DepthPrimingMode.Disabled; renderer.prepassLayerMask = 1 << 8 | 1 << 9;      // Water.Wades, Water.Yours
            EditorUtility.SetDirty(renderer);

            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetPath);
            if (!asset) { asset = UniversalRenderPipelineAsset.Create(renderer); AssetDatabase.CreateAsset(asset, AssetPath); }
            asset.supportsCameraDepthTexture = true; asset.supportsCameraOpaqueTexture = false; asset.supportsHDR = true; asset.msaaSampleCount = 4; asset.renderScale = 1; asset.upscalingFilter = UpscalingFilterSelection.Linear;
            asset.mainLightShadowmapResolution = 2048; asset.shadowDepthBias = 1.2f; asset.shadowNormalBias = .6f;
            asset.useSRPBatcher = true; asset.useAdaptivePerformance = false; asset.colorGradingMode = ColorGradingMode.LowDynamicRange; asset.colorGradingLutSize = 32;
            var so = new SerializedObject(asset);
            void Int(string name, int v) { var p = so.FindProperty(name); if (p == null) { Debug.LogWarning("[PipelineSetup] no " + name); return; } if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0; else p.intValue = v; }
            Int("m_MainLightRenderingMode", (int)LightRenderingMode.PerPixel); Int("m_MainLightShadowsSupported", 1); Int("m_SoftShadowsSupported", 1); Int("m_SoftShadowQuality", (int)SoftShadowQuality.Low);
            Int("m_AdditionalLightsRenderingMode", (int)LightRenderingMode.Disabled); Int("m_AdditionalLightShadowsSupported", 0); Int("m_MixedLightingSupported", 0);
            Int("m_SupportsLightCookies", 0); Int("m_SupportsLightLayers", 0); Int("m_SupportsTerrainHoles", 0); Int("m_EnableLODCrossFade", 0);
            Int("m_ReflectionProbeBlending", 0); Int("m_ReflectionProbeBoxProjection", 0); Int("m_ReflectionProbeAtlas", 0);
            Int("m_SupportDataDrivenLensFlare", 0); Int("m_SupportScreenSpaceLensFlare", 0);
            so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset);

            // instanced materials are made at runtime, so the build cannot see that it needs their variants
            var graphics = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); graphics.FindProperty("m_InstancingStripping").intValue = 2; graphics.ApplyModifiedPropertiesWithoutUndo();
            GraphicsSettings.defaultRenderPipeline = asset;
            int was = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = asset; QualitySettings.vSyncCount = 1; }
            QualitySettings.SetQualityLevel(was, false);
            Post();
        }

        /// <summary>The overrides must exist in an asset, or URP strips their shader variants. Place.cs drives a runtime copy.</summary>
        static void Post()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostPath);
            if (!profile) { profile = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(profile, PostPath); }
            T Get<T>() where T : VolumeComponent { if (profile.TryGet<T>(out var c)) return c; c = profile.Add<T>(false); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, profile); return c; }
            var bloom = Get<Bloom>(); bloom.threshold.Override(.95f); bloom.intensity.Override(.6f); bloom.scatter.Override(.68f); bloom.clamp.Override(8); bloom.maxIterations.Override(5);
            var grade = Get<ColorAdjustments>(); grade.contrast.Override(4); grade.saturation.Override(6); grade.colorFilter.Override(Color.white);
            var split = Get<SplitToning>(); split.shadows.Override(Color.grey); split.highlights.Override(Color.grey); split.balance.Override(0);
            var vignette = Get<Vignette>(); vignette.color.Override(new Color(.1f, .1f, .22f)); vignette.intensity.Override(.2f); vignette.smoothness.Override(.55f);
            var shadows = Get<ShadowsVolumeOverride>(); shadows.maxShadowDistance.Override(45); shadows.cascadeCount.Override(1);             // BShadow in Bumber.hlsl has faded them out by then
            EditorUtility.SetDirty(profile);
        }
    }

    /// <summary>Import rules for the painted world textures (art/world_paint.py). Data, not colour: no sRGB.</summary>
    public sealed class PaintImport : AssetPostprocessor
    {
        public override uint GetVersion() => 3;
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Paint/")) return;
            var t = (TextureImporter)assetImporter; bool sky = assetPath.Contains("sky_"), exact = assetPath.Contains("rings") || assetPath.Contains("ripples");
            t.textureType = TextureImporterType.Default; t.sRGBTexture = false; t.mipmapEnabled = true; t.streamingMipmaps = false; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false;
            t.wrapModeU = TextureWrapMode.Repeat; t.wrapModeV = sky ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.anisoLevel = sky ? 1 : 8;
            t.textureCompression = exact ? TextureImporterCompression.Uncompressed : TextureImporterCompression.CompressedHQ; t.maxTextureSize = 4096;
            foreach (var platform in new[] { "Android", "iPhone", "WebGL" })
            {
                var s = t.GetPlatformTextureSettings(platform); s.overridden = true; s.maxTextureSize = sky ? 2048 : 512; s.textureCompression = t.textureCompression;
                s.format = exact ? TextureImporterFormat.RGBA32 : TextureImporterFormat.Automatic; if (sky && platform == "WebGL") { s.textureCompression = TextureImporterCompression.Compressed; s.crunchedCompression = true; s.compressionQuality = 100; } t.SetPlatformTextureSettings(s);
            }
        }
    }
}
