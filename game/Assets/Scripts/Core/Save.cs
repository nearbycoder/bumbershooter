using System;
using System.IO;
using UnityEngine;

namespace Bumbershooter
{
    /// <summary>One JSON save. A file on desktop and phones, PlayerPrefs (IndexedDB) on the web. Keeps one backup.</summary>
    public static class Save
    {
        public static bool Sandbox;                                  // pilot and capture runs never touch the real save
        public static string Folder => Dev.Args.Has("soak") ? Dev.Args.Get("soak") : null;      // the soak test keeps its own somewhere else
        static string Key => Folder == null ? "bumbershooter.save" : "bumbershooter.soak";
        public static string Path => System.IO.Path.Combine(Folder ?? Application.persistentDataPath, "save.json");

        public static bool Exists => !Sandbox && (Application.platform == RuntimePlatform.WebGLPlayer ? PlayerPrefs.HasKey(Key) : File.Exists(Path));

        public static Profile Load()
        {
            if (Sandbox) return null;
            if (Application.platform == RuntimePlatform.WebGLPlayer) return Parse(PlayerPrefs.GetString(Key, "")) ?? Parse(PlayerPrefs.GetString(Key + ".bak", ""));
            return From(Path) ?? From(Path + ".bak");
        }
        static Profile From(string at) { try { return File.Exists(at) ? Parse(File.ReadAllText(at)) : null; } catch (Exception e) { Debug.LogWarning("[Save] " + e.Message); return null; } }

        public static Profile Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try
            {
                var p = JsonUtility.FromJson<Profile>(json); return p != null && p.Mend() ? p : null;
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
