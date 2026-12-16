using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace BumbershooterEditor
{
    /// <summary>Project settings as code, applied before every build, so a fresh clone builds the same thing.</summary>
    public static class Setup
    {
        public const string Scene = "Assets/Scenes/Main.unity";

        [MenuItem("Bumbershooter/Apply project settings")]
        public static void Apply()
        {
            PlayerSettings.companyName = "Nearby";
            PlayerSettings.productName = "Bumbershooter";
            PlayerSettings.bundleVersion = File.Exists("../VERSION") ? File.ReadAllText("../VERSION").Trim() : "1.0.0";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.runInBackground = true; PlayerSettings.resizableWindow = true; PlayerSettings.forceSingleInstance = true;      // two copies would save over each other
            PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true; PlayerSettings.allowedAutorotateToLandscapeRight = true;
            foreach (var t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.WebGL })
                PlayerSettings.SetApplicationIdentifier(t, "com.nearbycoder.bumbershooter");

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.iOS.targetOSVersionString = "15.0";

            // the engine, the packages and the libraries are many times bigger than the game: keep only what is called (our own code: Assets/link.xml)
            PlayerSettings.stripEngineCode = true; foreach (var t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.WebGL }) PlayerSettings.SetManagedStrippingLevel(t, t == NamedBuildTarget.Standalone ? ManagedStrippingLevel.Medium : ManagedStrippingLevel.High);      // High breaks engine modules on CoreCLR
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.WebGL, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.enableFrameTimingStats = true;               // Dev/PerfDev.cs reads them

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;          // GitHub Pages sends no Content-Encoding
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.dataCaching = true; PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            PlayerSettings.WebGL.wasm2023 = true;                       // exceptions and SIMD the browser knows itself: every browser since spring 2023, and C# runs a good deal faster
            EditorUserBuildSettings.SetPlatformSettings("WebGL", "CodeOptimization", "runtimespeed");
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLCore });
            if (Directory.Exists("Assets/WebGLTemplates/Bumbershooter")) PlayerSettings.WebGL.template = "PROJECT:Bumbershooter";

            if (!File.Exists(Scene))
            {
                EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), Scene);
                AssetDatabase.Refresh();
            }
            Icons.Apply();
            PipelineSetup.Apply();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            AssetDatabase.SaveAssets();
        }
    }

    /// <summary>Import rules for the generated art and sound. Nothing is set by hand.</summary>
    public sealed class ImportRules : AssetPostprocessor
    {
        public override uint GetVersion() => 6;                         // count up when a rule changes, or nothing is imported again

        void OnPreprocessModel()
        {
            if (!assetPath.Contains("/Resources/Models/")) return;
            var m = (ModelImporter)assetImporter;
            m.bakeAxisConversion = true; m.globalScale = 1; m.useFileScale = true; m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.animationType = ModelImporterAnimationType.None; m.importAnimation = false; m.importCameras = false; m.importLights = false; m.importBlendShapes = false;
            m.addCollider = false; m.isReadable = true; m.meshCompression = ModelImporterMeshCompression.Low; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.None;
        }

        /// <summary>Models.cs dresses them. Unity's default material would drag its own big shader into every build.</summary>
        void OnPostprocessModel(GameObject model) { if (assetPath.Contains("/Resources/Models/")) foreach (var r in model.GetComponentsInChildren<Renderer>()) r.sharedMaterials = new Material[r.sharedMaterials.Length]; }

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Audio/")) return;
            var a = (AudioImporter)assetImporter; bool music = assetPath.Contains("/Music/");
            var s = a.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = music ? .45f : .6f; s.preloadAudioData = true;
            a.defaultSampleSettings = s; a.loadInBackground = false;
            // A browser plays a compressed clip through an audio element that starts when it likes, and four stems must start together: unpacked, they do to the sample.
            s.loadType = AudioClipLoadType.DecompressOnLoad; s.compressionFormat = AudioCompressionFormat.AAC; s.quality = .01f; a.SetOverrideSampleSettings(BuildTargetGroup.WebGL, s);
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Ui/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Sprite; t.mipmapEnabled = true; t.alphaIsTransparency = true; t.wrapMode = TextureWrapMode.Clamp; t.textureCompression = TextureImporterCompression.CompressedHQ;
            foreach (var platform in new[] { "Android", "iPhone", "WebGL" })
            {   // drawn at twice the size they are shown at: smaller files are worth more than the last grain of paper
                var s = t.GetPlatformTextureSettings(platform); s.overridden = true; s.maxTextureSize = 2048; s.format = TextureImporterFormat.Automatic; s.textureCompression = TextureImporterCompression.Compressed;
                s.crunchedCompression = platform == "WebGL"; s.compressionQuality = platform == "WebGL" ? 85 : 100; t.SetPlatformTextureSettings(s);
            }
        }
    }
}
