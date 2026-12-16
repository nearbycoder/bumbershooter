using System;
using System.Globalization;
using UnityEngine;

namespace Bumbershooter.Dev
{
    /// <summary>Development switches: command line on desktop (-bs-pilot 10), ?pilot=10 in the browser.</summary>
    public static class Args
    {
        static string[] args = Array.Empty<string>(); static string url = "";
        public static void Parse()
        {
            args = Environment.GetCommandLineArgs(); url = Application.absoluteURL ?? "";
            if (Has("pilot") || Has("shots") || Has("stage") || Has("film")) Save.Sandbox = true;
        }
        public static bool Has(string name) => Array.IndexOf(args, "-bs-" + name) >= 0 || url.Contains("?" + name) || url.Contains("&" + name);
        public static string Get(string name, string fallback = "")
        {
            int i = Array.IndexOf(args, "-bs-" + name); if (i >= 0) return i + 1 < args.Length ? args[i + 1] : fallback;
            int q = url.IndexOf("?", StringComparison.Ordinal); if (q < 0) return fallback;
            foreach (var part in url.Substring(q + 1).Split('&')) { var kv = part.Split('='); if (kv[0] == name) return kv.Length > 1 ? Uri.UnescapeDataString(kv[1]) : fallback; }
            return fallback;
        }
        public static float Num(string name, float fallback) => float.TryParse(Get(name), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : fallback;
    }
}
