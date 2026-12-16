using System;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using TMPro;
using Unity.Profiling;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Bumbershooter.Dev
{
    /// <summary>
    /// What a frame costs and who spends it. -bs-perf on the command line, ?perf in the browser: a sheet of numbers in the corner, the same in the
    /// log every five seconds, and a line with the culprits for every frame over 50 ms. -bs-free: do not wait for the screen. -bs-slow MS / ?slow=MS burns that much of every frame, less at
    /// lower quality, to watch Quality step down; with stuck it stays the same whatever Quality does. Game.cs calls Frame once and Lap after each system; both return at once when nobody asked.
    /// </summary>
    public static class PerfDev
    {
        const int Most = 48; const float Hitch = 50;
        static readonly string[] names = new string[Most]; static readonly double[] now = new double[Most], sum = new double[Most], worst = new double[Most]; static int used;
        static bool on, stuck; static float slow, logIn = 5; static long mark, began, heap, garbage; static int frames, total; static double all, longest, longestEver;
        static readonly FrameTiming[] timing = new FrameTiming[1]; static double gpu, render; static int timed; static ProfilerRecorder draws, passes, tris; static TextMeshProUGUI sheet;
        static double Ms(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;

        public static void Begin()
        {
            on = Args.Has("perf"); slow = Args.Num("slow", 0); stuck = Args.Has("stuck"); if (!on) return; if (Args.Has("free")) QualitySettings.vSyncCount = 0;
            mark = began = Stopwatch.GetTimestamp(); ProfilerRecorder R(string s) => ProfilerRecorder.StartNew(ProfilerCategory.Render, s); draws = R("Draw Calls Count"); passes = R("SetPass Calls Count"); tris = R("Triangles Count");
            Debug.Log($"[Perf] {SystemInfo.graphicsDeviceName} | {SystemInfo.graphicsDeviceType} | vram {SystemInfo.graphicsMemorySize} MB, ram {SystemInfo.systemMemorySize} MB, {SystemInfo.processorCount} threads, shader level {SystemInfo.graphicsShaderLevel}, mobile {Application.isMobilePlatform}, started in {Time.realtimeSinceStartup:0.0} s");
        }

        /// <summary>Everything since the last Lap (or Frame) was spent by this one.</summary>
        public static void Lap(string name)
        {
            if (!on) return; long t = Stopwatch.GetTimestamp(); int i = 0; while (i < used && names[i] != name) i++; if (i == used) { if (used == Most) return; names[used++] = name; }
            now[i] += Ms(t - mark); mark = t;
        }

        /// <summary>First thing in a frame: closes the books on the last one.</summary>
        public static void Frame()
        {
            if (slow > 0) { long until = Stopwatch.GetTimestamp() + (long)(slow * (stuck ? 1 : Quality.Work) * Stopwatch.Frequency / 1000); while (Stopwatch.GetTimestamp() < until) { } }
            if (!on) return; Lap("engine"); double ms = Ms(mark - began); began = mark; total++;
            if (ms > Hitch) { var s = new StringBuilder($"[Perf] frame {total} took {ms:0} ms:"); for (int n = 0; n < 5; n++) { int top = 0; for (int i = 1; i < used; i++) if (now[i] > now[top]) top = i; if (now[top] < 3) break; s.Append($" {names[top]} {now[top]:0}"); now[top] = -now[top]; } Debug.Log(s); if (total > 3) longestEver = Math.Max(longestEver, ms); }
            for (int i = 0; i < used; i++) { double v = Math.Abs(now[i]); sum[i] += v; worst[i] = Math.Max(worst[i], v); now[i] = 0; }
            long h = GC.GetTotalMemory(false); if (h > heap) garbage += h - heap; heap = h; frames++; all += ms; longest = Math.Max(longest, ms);
            FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, timing) > 0) { gpu += timing[0].gpuFrameTime; render += timing[0].cpuRenderThreadFrameTime; timed++; }
            if (frames >= 30 && all > 500) Show();
        }

        static void Show()
        {
            var s = new StringBuilder(); var c = CultureInfo.InvariantCulture; double busy = 0; for (int i = 0; i < used; i++) if (names[i] != "engine") busy += sum[i];
            s.AppendFormat(c, "{0:0.0} ms  {1:0} fps  worst {2:0}  ours {3:0.00}  gpu {4:0.00}  render {5:0.00}\n", all / frames, 1000 * frames / all, longest, busy / frames, timed > 0 ? gpu / timed : 0, timed > 0 ? render / timed : 0);
            s.AppendFormat(c, "quality {0}  draws {1}  passes {2}  tris {3:0}k  garbage {4:0.0} kB/frame  sky {5}x{6} mud {7}\n", Quality.Level, draws.LastValue, passes.LastValue, tris.LastValue / 1000.0, garbage / 1024.0 / frames, Game.I.Sky.Flying, Game.I.Sky.Mult, Game.I.Sky.Landed);
            for (int i = 0; i < used; i++) if (sum[i] / frames > .004 || worst[i] > 1) s.AppendFormat(c, "{0} {1:0.00} ({2:0.0})   ", names[i], sum[i] / frames, worst[i]);
            if (!sheet) { var r = Kit.Sheet(GameObject.Find("Ui").transform, "perf", 95); sheet = Kit.Text(r, "", 22, Color.white, 0, 0, 480, 120, 920, 200, Kit.Face.BodyInk, TextAlignmentOptions.BottomLeft).Wrap(); }
            sheet.text = s.ToString(); if ((logIn -= (float)all / 1000) < 0) { logIn = 5; Debug.Log("[Perf] " + s.ToString().Replace("\n", " | ")); }
            Array.Clear(sum, 0, Most); Array.Clear(worst, 0, Most); frames = timed = 0; garbage = 0; all = longest = gpu = render = 0;
        }

        /// <summary>Shortens the log and forgets the first frames: do=Dev.PerfDev.Fresh before something worth timing, Longest after it.</summary>
        static void Fresh() => longestEver = 0;
        /// <summary>Every renderer that is switched on, heaviest first: what the camera, the mirror and the shadows have to go through.</summary>
        static void Tally()
        {
            var all = UnityEngine.Object.FindObjectsByType<MeshRenderer>(); var lines = new System.Collections.Generic.List<(long, string)>();
            foreach (var r in all) { if (!r.enabled || r.forceRenderingOff || !r.TryGetComponent<MeshFilter>(out var f) || !f.sharedMesh) continue; long n = 0; for (int i = 0; i < f.sharedMesh.subMeshCount; i++) n += f.sharedMesh.GetIndexCount(i) / 3; string path = r.name; for (var t = r.transform.parent; t; t = t.parent) if (t.name != "turn") path = t.name + "/" + path; lines.Add((n, $"{n,7}  {(r.isVisible ? "seen" : "    ")}  {r.shadowCastingMode,-3}  {r.sharedMaterial?.shader.name,-12} layer {r.gameObject.layer}  {path}")); }
            lines.Sort((a, b) => b.Item1.CompareTo(a.Item1)); foreach (var l in lines) Debug.Log("[Tally] " + l.Item2);
        }
        static void Longest() => Debug.Log($"[Perf] longest frame since: {longestEver:0} ms (0 = none over {Hitch:0})");
    }
}
