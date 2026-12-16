using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BumbershooterEditor
{
    /// <summary>Headless builds for every platform. Driven by tools/unity.sh.</summary>
    public static class Builder
    {
        static string Root => Environment.GetEnvironmentVariable("BS_BUILDS") ?? Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds"));
        static readonly string[] Scenes = { Setup.Scene };

        public static void CompileOnly() { Setup.Apply(); Debug.Log("[Builder] compiled"); }
        public static void Linux() => Build(BuildTarget.StandaloneLinux64, "Linux/Bumbershooter.x86_64");
        public static void Windows() => Build(BuildTarget.StandaloneWindows64, "Windows/Bumbershooter.exe");
        public static void Mac() => Build(BuildTarget.StandaloneOSX, "Mac/Bumbershooter.app");
        public static void Web() => Build(BuildTarget.WebGL, "Web");
        public static void Android() => Build(BuildTarget.Android, "Android/Bumbershooter.apk");
        public static void Ios() { PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK; Build(BuildTarget.iOS, "iOS"); }
        public static void IosSimulator()
        {
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK; PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            try { Build(BuildTarget.iOS, "iOS-Simulator"); } finally { PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK; }
        }

        static void Build(BuildTarget target, string path)
        {
            Setup.Apply();
            var output = Path.Combine(Root, path);
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes, locationPathName = output, target = target, targetGroup = BuildPipeline.GetBuildTargetGroup(target), options = BuildOptions.None });
            Debug.Log($"[Builder] {target} {report.summary.result} errors={report.summary.totalErrors} size={report.summary.totalSize / 1048576f:0.0}MB time={report.summary.totalTime}");
            if (report.summary.result != BuildResult.Succeeded) EditorApplication.Exit(3);
        }
    }
}
