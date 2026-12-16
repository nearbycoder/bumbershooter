using System;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BumbershooterEditor
{
    /// <summary>Crumpet on every shelf: app icons, launch pictures and house colours. The pictures come from art/ui/icon/build.sh.</summary>
    public static class Icons
    {
        const string Dir = "Assets/Settings/Icons/";
        static readonly Color House = new Color32(43, 49, 80, 255);
        static Texture2D Art(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + name + ".png") ?? throw new BuildFailedException($"{Dir}{name}.png is missing: run art/ui/icon/build.sh");

        public static void Apply()
        {
            Texture2D full = Art(EditorUserBuildSettings.activeBuildTarget == BuildTarget.StandaloneOSX ? "icon_mac" : "icon"), small = Art("icon_small"), ios = Art("icon_ios"), launch = Art("launch");
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { full }, IconKind.Any);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, Array.ConvertAll(PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application), n => n <= 48 ? small : full), IconKind.Application);
            Fill(NamedBuildTarget.iOS, _ => new[] { ios });
            Fill(NamedBuildTarget.Android, i => i.maxLayerCount == 2 ? new[] { Art("banner_back"), Art("banner_front") } : new[] { Art("icon_android_back"), Art("icon_android_front"), Art("icon_android_mono") });

            PlayerSettings.SplashScreen.backgroundColor = House;
            PlayerSettings.Android.splashScreenScale = AndroidSplashScreenScale.ScaleToFill;
            PlayerSettings.iOS.SetiPhoneLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative); PlayerSettings.iOS.SetiPadLaunchScreenType(iOSLaunchScreenType.ImageAndBackgroundRelative);
            foreach (iOSLaunchScreenImageType t in Enum.GetValues(typeof(iOSLaunchScreenImageType))) PlayerSettings.iOS.SetLaunchScreenImage(launch, t);
            var all = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);          // these have no setters
            all.FindProperty("androidSplashScreen").objectReferenceValue = launch;
            foreach (var p in new[] { "iOSLaunchScreen", "iOSLaunchScreeniPad" }) { all.FindProperty(p + "BackgroundColor").colorValue = House; all.FindProperty(p + "FillPct").floatValue = 100; }
            all.FindProperty("submitAnalytics").boolValue = false;          // nothing phones anywhere, says the website
            all.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Every kind and size a platform asks for. The kinds come from the editor, so a platform that is not installed is skipped.</summary>
        static void Fill(NamedBuildTarget target, Func<PlatformIcon, Texture2D[]> art)
        {
            foreach (var kind in PlayerSettings.GetSupportedIconKinds(target))
            {
                var icons = PlayerSettings.GetPlatformIcons(target, kind);
                foreach (var i in icons) i.SetTextures(art(i));
                PlayerSettings.SetPlatformIcons(target, kind, icons);
            }
        }
    }

    /// <summary>Icons are read pixel for pixel: never squeezed, never mipped.</summary>
    public sealed class IconRules : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Contains("/Settings/Icons/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Default; t.mipmapEnabled = false; t.isReadable = true; t.alphaIsTransparency = true; t.npotScale = TextureImporterNPOTScale.None; t.wrapMode = TextureWrapMode.Clamp; t.textureCompression = TextureImporterCompression.Uncompressed; t.maxTextureSize = 2048;
        }
    }
}
