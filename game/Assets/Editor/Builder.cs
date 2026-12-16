using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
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
        /// <summary>
        /// Computers read DXT textures, phones ETC2, and a browser unpacks the wrong kind slowly into four to eight times the memory. So the same game is built
        /// twice and the second data file goes beside the first as Web.phone.data.unityweb; the page (WebGLTemplates) fetches one of them. BS_WEB=desktop builds only the first.
        /// The tunes of the places and the ending are a third of the game, so they stay out of both and lie beside it, to be fetched when they are wanted (Tape.cs).
        /// </summary>
        public static void Web()
        {
            try { Carry(Shelf, Aside); Halves(); } finally { Carry(Aside, Shelf); }
            string music = Directory.CreateDirectory(Path.Combine(Root, "Web/StreamingAssets/Music")).FullName;
            foreach (var f in Directory.GetFiles(Shelf, "*.ogg").Where(Tune)) using (var p = System.Diagnostics.Process.Start("ffmpeg", $"-v error -y -i \"{Path.GetFullPath(f)}\" -map 0:a -c:a aac -b:a 96k -movflags +faststart \"{Path.Combine(music, Path.GetFileNameWithoutExtension(f))}.m4a\"")) { p.WaitForExit(); if (p.ExitCode != 0) { Debug.LogError("[Builder] error: ffmpeg could not pack " + f); EditorApplication.Exit(3); return; } }
        }

        const string Shelf = "Assets/Resources/Audio/Music", Aside = "Aside";
        static bool Tune(string file) { string n = Path.GetFileName(file); return n.Contains('_') || n.StartsWith("finale."); }
        static void Carry(string from, string to)
        {
            if (!Directory.Exists(from)) return; Directory.CreateDirectory(to); foreach (var f in Directory.GetFiles(from).Where(Tune)) File.Move(f, Path.Combine(to, Path.GetFileName(f)));
            if (from == Aside) Directory.Delete(Aside); AssetDatabase.Refresh();
        }

        static void Halves()
        {
            bool both = Environment.GetEnvironmentVariable("BS_WEB") != "desktop"; if (both) Build(BuildTarget.WebGL, "WebPhone", (int)WebGLTextureSubtarget.ETC2);
            Build(BuildTarget.WebGL, "Web", (int)WebGLTextureSubtarget.DXT); if (!both) return;
            string F(string build, string file) => Path.Combine(Root, build, "Build", build + "." + file + ".unityweb");
            if (!Metadata(F("Web", "data")).SequenceEqual(Metadata(F("WebPhone", "data")))) { Debug.LogError("[Builder] error: the two web builds have different code, the phone data would not fit"); EditorApplication.Exit(3); return; }
            File.Copy(F("WebPhone", "data"), F("Web", "phone.data"), true); Directory.Delete(Path.Combine(Root, "WebPhone"), true);
        }
        /// <summary>The description of all C# types inside a web data file (the linker shuffles the code itself a little every time, this has to be the same).</summary>
        static byte[] Metadata(string file)
        {
            using var gz = new GZipStream(File.OpenRead(file), CompressionMode.Decompress); using var m = new MemoryStream(); gz.CopyTo(m); m.Position = 16; using var r = new BinaryReader(m);
            for (int end = r.ReadInt32(); m.Position < end;) { int at = r.ReadInt32(), size = r.ReadInt32(); if (Encoding.UTF8.GetString(r.ReadBytes(r.ReadInt32())).EndsWith("global-metadata.dat")) { m.Position = at; return r.ReadBytes(size); } }
            throw new InvalidDataException(file + " has no metadata");
        }
        public static void Android() => Build(BuildTarget.Android, "Android/Bumbershooter.apk");
        public static void Ios() { PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK; Build(BuildTarget.iOS, "iOS"); }
        public static void IosSimulator()
        {
            PlayerSettings.iOS.sdkVersion = iOSSdkVersion.SimulatorSDK; PlayerSettings.iOS.simulatorSdkArchitecture = AppleMobileArchitectureSimulator.ARM64;
            try { Build(BuildTarget.iOS, "iOS-Simulator"); } finally { PlayerSettings.iOS.sdkVersion = iOSSdkVersion.DeviceSDK; }
        }

        static void Build(BuildTarget target, string path, int subtarget = 0)
        {
            if (target != BuildTarget.WebGL) Carry(Aside, Shelf); Setup.Apply(); if (target == BuildTarget.WebGL) { EditorUserBuildSettings.webGLBuildSubtarget = (WebGLTextureSubtarget)subtarget; PlayerSettings.WebGL.debugSymbolMode = Environment.GetEnvironmentVariable("BS_SYMBOLS") == null ? WebGLDebugSymbolMode.Off : WebGLDebugSymbolMode.External; }
            string output = Path.Combine(Root, path), folder = Path.Combine(Root, path.Split('/')[0]); if (Directory.Exists(folder)) Directory.Delete(folder, true);      // or what an older build left behind is shipped with it
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes, locationPathName = output, target = target, targetGroup = BuildPipeline.GetBuildTargetGroup(target), subtarget = subtarget, options = target == BuildTarget.WebGL ? BuildOptions.None : BuildOptions.CompressWithLz4HC });
            Debug.Log($"[Builder] {target} {report.summary.result} errors={report.summary.totalErrors} size={report.summary.totalSize / 1048576f:0.0}MB time={report.summary.totalTime}");
            if (report.summary.result != BuildResult.Succeeded) { EditorApplication.Exit(3); return; }
            Weigh(report);
        }

        /// <summary>What is in it, heaviest first, for docs/PERFORMANCE.md: logs/build-*.log, lines with [Size].</summary>
        static void Weigh(BuildReport report)
        {
            var kinds = new Dictionary<string, ulong>(); var files = new Dictionary<string, ulong>();
            foreach (var pack in report.packedAssets) foreach (var a in pack.contents) { kinds[a.type.Name] = kinds.GetValueOrDefault(a.type.Name) + a.packedSize; files[a.sourceAssetPath] = files.GetValueOrDefault(a.sourceAssetPath) + a.packedSize; }
            var s = new StringBuilder("[Size] before compression, MB\n"); foreach (var k in kinds.OrderByDescending(x => x.Value).Take(12)) s.Append($"[Size] {k.Value / 1048576f,7:0.00}  all {k.Key}\n");
            foreach (var f in files.OrderByDescending(x => x.Value).Take(60)) s.Append($"[Size] {f.Value / 1048576f,7:0.00}  {f.Key}\n"); Debug.Log(s);
        }
    }
}
