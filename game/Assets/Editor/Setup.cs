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
            PlayerSettings.runInBackground = true;
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true; PlayerSettings.allowedAutorotateToLandscapeRight = true;
            foreach (var t in new[] { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.WebGL })
                PlayerSettings.SetApplicationIdentifier(t, "com.nearbycoder.bumbershooter");

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.iOS.targetOSVersionString = "15.0";

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;          // GitHub Pages sends no Content-Encoding
            PlayerSettings.WebGL.nameFilesAsHashes = false;
            PlayerSettings.WebGL.dataCaching = true;
            if (Directory.Exists("Assets/WebGLTemplates/Bumbershooter")) PlayerSettings.WebGL.template = "PROJECT:Bumbershooter";

            if (!File.Exists(Scene))
            {
                EditorSceneManager.SaveScene(EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single), Scene);
                AssetDatabase.Refresh();
            }
            PipelineSetup.Apply();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            AssetDatabase.SaveAssets();
        }
    }

    /// <summary>Import rules for the generated art and sound. Nothing is set by hand.</summary>
    public sealed class ImportRules : AssetPostprocessor
    {
        void OnPreprocessModel()
        {
            if (!assetPath.Contains("/Resources/Models/")) return;
            var m = (ModelImporter)assetImporter;
            m.bakeAxisConversion = true; m.globalScale = 1; m.useFileScale = true; m.materialImportMode = ModelImporterMaterialImportMode.None;
            m.animationType = ModelImporterAnimationType.None; m.importAnimation = false; m.importCameras = false; m.importLights = false; m.importBlendShapes = false;
            m.addCollider = false; m.isReadable = true; m.meshCompression = ModelImporterMeshCompression.Off; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.None;
        }

        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("/Resources/Audio/")) return;
            var a = (AudioImporter)assetImporter; bool music = assetPath.Contains("/Music/");
            var s = a.defaultSampleSettings;
            s.loadType = music ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = music ? .45f : .6f; s.preloadAudioData = true;
            a.defaultSampleSettings = s; a.loadInBackground = false;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Resources/Ui/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Sprite; t.mipmapEnabled = true; t.alphaIsTransparency = true; t.wrapMode = TextureWrapMode.Clamp; t.textureCompression = TextureImporterCompression.CompressedHQ;
        }
    }
}
