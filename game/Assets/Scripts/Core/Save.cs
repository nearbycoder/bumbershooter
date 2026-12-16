using System;
using System.IO;
using UnityEngine;

namespace Bumbershooter
{
    /// <summary>One JSON save. A file on desktop and phones, PlayerPrefs (IndexedDB) on the web. Keeps one backup.</summary>
    public static class Save
    {
        const string Key = "bumbershooter.save";
        public static bool Sandbox;                                  // pilot and capture runs never touch the real save
        static string Path => System.IO.Path.Combine(Application.persistentDataPath, "save.json");

        public static bool Exists => !Sandbox && (Application.platform == RuntimePlatform.WebGLPlayer ? PlayerPrefs.HasKey(Key) : File.Exists(Path));

        public static Profile Load()
        {
            if (Sandbox) return null;
            if (Application.platform == RuntimePlatform.WebGLPlayer) return Parse(PlayerPrefs.GetString(Key, "")) ?? Parse(PlayerPrefs.GetString(Key + ".bak", ""));
            try { return (File.Exists(Path) ? Parse(File.ReadAllText(Path)) : null) ?? (File.Exists(Path + ".bak") ? Parse(File.ReadAllText(Path + ".bak")) : null); }
            catch (Exception e) { Debug.LogWarning("[Save] " + e.Message); return null; }
        }

        public static Profile Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var p = JsonUtility.FromJson<Profile>(json);
                if (p == null || p.frogs.Count == 0 || p.place < 0 || p.place >= Economy.Places.Length) return null;
                Array.Resize(ref p.inStand, 12); Array.Resize(ref p.ever, 12); Array.Resize(ref p.vanes, 12); Array.Resize(ref p.met, 12);
                p.kinds = Mathf.Clamp(p.kinds, 1, 12);
                return p;
            }
            catch (Exception e) { Debug.LogWarning("[Save] " + e.Message); return null; }
        }

        public static void Write(Profile p)
        {
            if (Sandbox) return;
            string json = JsonUtility.ToJson(p);
            if (Application.platform == RuntimePlatform.WebGLPlayer)
            {
                if (PlayerPrefs.HasKey(Key)) PlayerPrefs.SetString(Key + ".bak", PlayerPrefs.GetString(Key));
                PlayerPrefs.SetString(Key, json); PlayerPrefs.Save(); return;
            }
            try
            {
                string tmp = Path + ".tmp"; File.WriteAllText(tmp, json);
                if (File.Exists(Path)) { File.Copy(Path, Path + ".bak", true); File.Delete(Path); }
                File.Move(tmp, Path);
            }
            catch (Exception e) { Debug.LogWarning("[Save] " + e.Message); }
        }
    }
}
