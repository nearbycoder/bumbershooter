using System;
using System.Collections;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Bumbershooter.Dev
{
    /// <summary>
    /// Stages moments and photographs or films them without a window:
    ///   tools/shot.sh OUTDIR "place=1;kinds=5;up=.5;wait=6;shot=row;shop=0;wait=.5;shot=shop"
    /// Commands (separated by ;):
    ///   new | title | play        fresh profile / open the title / leave the title (implied by place=)
    ///   place=0..3  kinds=n frogs=n mates=n total=n give=n  up=0..1 (all upgrades to that fraction) finished
    ///   look=yaw,pitch  pos=x,z  cam=x,y,z,yaw,pitch[,fov] | cam=off   (free camera)
    ///   fire=sec  float=sec  wait=sec  speed=x  quality=0..2  ui=0|1  res=WxH
    ///   shop=tab|off  pause  ceremony=kind  call=index  last (999,999)  finale[=second of the song]
    ///   do=Type.Method[:text]     any static method, for one-off staging, with an optional string for it
    ///   until=Type.Method[:text]  waits (a minute of film at most) until that static bool method says yes
    ///   shot=name                 PNG
    ///   film=name,sec[,fps]       MP4 (frame-locked, with sound when the audio module allows)
    /// With ?stage in the browser or -bs-stage the game runs live and takes the same commands (no shot, film, res) from outside: tools/web.mjs, or -bs-stage "place=2;up=1".
    /// </summary>
    public sealed class Capture : MonoBehaviour
    {
        public static bool Active { get; private set; }
        public static bool FreeCam { get; private set; }
        public static bool Firing { get; private set; }
        static bool floating;
        static Vector3 freePos; static Quaternion freeRot;
        Game g; string dir; RenderTexture rt; Texture2D tex; int w = 1920, h = 1080;

        public static void Begin(Game game)
        {
            bool live = Args.Has("stage"); if (!live && !Args.Has("shots")) return;
            Active = true; var c = game.gameObject.AddComponent<Capture>(); c.g = game; c.dir = live ? null : Args.Get("shots"); if (!live) Directory.CreateDirectory(c.dir);
        }

        IEnumerator Start()
        {
            if (dir == null) { Stage(Args.Get("stage")); yield break; }
            Clock.Locked = 1 / 60f; Quality.Auto = false;
            Surface(); yield return null; yield return null;
            string script = Args.Get("script"); if (script.StartsWith("@")) script = File.ReadAllText(script.Substring(1));
            yield return Run(script);
            Debug.Log("[Capture] done"); Application.Quit();
            if (Application.isBatchMode) { yield return null; Process.GetCurrentProcess().Kill(); }
        }

        /// <summary>Live: what a page or the command line asks for while the game goes on.</summary>
        public void Stage(string script) => StartCoroutine(Run(script));

        IEnumerator Run(string script)
        {
            foreach (var raw in script.Split(new[] { ';', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string line = raw.Trim(); if (line.Length == 0 || line[0] == '#') continue;
                int e = line.IndexOf('='); string cmd = e < 0 ? line : line.Substring(0, e), v = e < 0 ? "" : line.Substring(e + 1);
                IEnumerator run = null;
                try { run = Do(cmd, v); } catch (Exception x) { Debug.LogError($"[Capture] {line}: {x}"); }
                if (run != null) yield return run; else yield return null;
            }
        }

        void Surface()
        {
            if (rt) rt.Release(); rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; rt.Create();
            tex = new Texture2D(w, h, TextureFormat.RGB24, false); g.Cam.targetTexture = rt; g.Cam.aspect = (float)w / h; g.Ui.SetCapture(g.Cam);
        }

        static float F(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
        static int N(string s) => int.Parse(s, CultureInfo.InvariantCulture);

        IEnumerator Do(string cmd, string v)
        {
            var P = g.P;
            switch (cmd)
            {
                case "new": g.P = Profile.New(); g.Arrive(); break;
                case "title": g.State = GameState.Title; g.Ui.Title.Open(); break;
                case "play": g.Play(); break;
                case "place": P.place = N(v); P.kinds = Mathf.Max(P.kinds, P.place * 3 + 1); while (P.frogs.Count < Mathf.Max(1, P.place * 3)) AddFrog(P); while (P.mates.Count < Mathf.Min(5, P.place * 2 - 1)) P.mates.Add(new ShooterSave()); g.Arrive(); if (g.State == GameState.Title) g.Play(); break;
                case "kinds": P.kinds = N(v); break;
                case "frogs": while (P.frogs.Count < N(v)) AddFrog(P); g.Frogs.Sync(); break;
                case "mates": while (P.mates.Count < N(v)) P.mates.Add(new ShooterSave()); g.Crew.Sync(); break;
                case "total": P.total = long.Parse(v); Events.TotalChanged?.Invoke(P.total); break;
                case "give": P.buttons = double.Parse(v, CultureInfo.InvariantCulture); break;
                case "met": for (int i = 0; i < 12; i++) P.met[i] = true; break;
                case "up": Upgrade(P, F(v)); break;
                case "finished": P.finished = true; break;
                case "look": { var a = v.Split(','); g.Player.Yaw = F(a[0]); g.Player.Pitch = F(a[1]); break; }
                case "pos": { var a = v.Split(','); g.Player.Pos = new Vector3(F(a[0]), 0, F(a[1])); break; }
                case "cam":
                    if (v == "off") { FreeCam = false; g.Cam.fieldOfView = 65; break; }
                    { var a = v.Split(','); FreeCam = true; freePos = new Vector3(F(a[0]), F(a[1]), F(a[2])); freeRot = Quaternion.Euler(-F(a[4]), F(a[3]), 0); if (a.Length > 5) g.Cam.fieldOfView = F(a[5]); }
                    break;
                case "fire": Firing = true; yield return Wait(F(v)); Firing = false; break;
                case "float": floating = true; yield return Wait(F(v)); floating = false; break;
                case "wait": yield return Wait(F(v)); break;
                case "speed": Clock.Speed = F(v); break;
                case "quality": Quality.Set(N(v)); break;
                case "ui": g.Ui.Hidden = v == "0"; break;
                case "res": { var a = v.Split('x'); w = N(a[0]); h = N(a[1]); Surface(); break; }
                case "shop": if (v == "off") g.Ui.Shop.Close(); else g.Ui.Shop.Open(N(v)); break;
                case "pause": g.Ui.Pause.Open(); break;
                case "ceremony": g.Player.Holding = N(v); g.Ui.Ceremony.Open(N(v)); Events.FirstOfKind?.Invoke(N(v)); break;
                case "last": StoryDev.Last(); break;
                case "finale": StoryDev.Finale(v); break;
                case "call": g.Calls.Force(N(v)); break;
                case "do": Call(v); break;
                case "until": for (int n = 3600; n > 0 && !(bool)Call(v); n--) yield return null; break;
                case "shot": yield return new WaitForEndOfFrame(); Grab(); File.WriteAllBytes(Path.Combine(dir, v + ".png"), tex.EncodeToPNG()); Debug.Log("[Capture] shot " + v); break;
                case "film": { var a = v.Split(','); yield return Film(a[0], F(a[1]), a.Length > 2 ? N(a[2]) : 30); break; }
                default: Debug.LogError("[Capture] unknown command " + cmd); break;
            }
        }

        /// <summary>Runs "Dev.WorldDev.Strike" or "Dev.TrailerDev.Seed:7".</summary>
        public static object Call(string what)
        {
            int c = what.IndexOf(':'), d = (c < 0 ? what : what.Substring(0, c)).LastIndexOf('.'); string type = what.Substring(0, d), name = c < 0 ? what.Substring(d + 1) : what.Substring(d + 1, c - d - 1);
            var m = (Type.GetType("Bumbershooter." + type) ?? Type.GetType(type)).GetMethod(name, System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            return m.Invoke(null, m.GetParameters().Length == 0 ? null : new object[] { c < 0 ? "" : what.Substring(c + 1) });
        }

        static void AddFrog(Profile p) => p.frogs.Add(new FrogSave { name = Profile.FrogNames[p.frogs.Count % 12], style = p.frogs.Count });

        public static void Upgrade(Profile p, float f)
        {
            for (int i = 0; i < p.kinds; i++) p.vanes[i] = Mathf.RoundToInt(Economy.VaneMax * f);
            foreach (var x in p.frogs) { x.hop = Mathf.RoundToInt(Economy.HopMax * f); x.stack = Mathf.RoundToInt(Economy.StackMax * f); x.knack = f > 0; }
            void S(ShooterSave s) { s.burst = Mathf.RoundToInt(Economy.BurstMax * f); s.boots = Mathf.RoundToInt(Economy.BootsMax * f); s.crank = Mathf.RoundToInt(Economy.CrankMax * f); s.rate = Mathf.RoundToInt(Economy.RateMax * f); }
            S(p.me); foreach (var m in p.mates) S(m);
        }

        IEnumerator Wait(float seconds) { if (Clock.Locked <= 0) { for (float t = 0; t < seconds; t += Clock.Raw) yield return null; yield break; } for (int n = Mathf.Max(1, Mathf.RoundToInt(seconds / Clock.Locked)); n > 0; n--) yield return null; }

        void Grab()
        {
            g.Cam.targetTexture = rt; g.Cam.Render(); g.Ui.Photograph();
            var was = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0, false); tex.Apply(false); RenderTexture.active = was;
        }

        IEnumerator Film(string name, float seconds, int fps)
        {
            float was = Clock.Locked; Clock.Locked = 1f / fps;
            var ff = Process.Start(new ProcessStartInfo("ffmpeg", $"-y -v error -f rawvideo -pix_fmt rgb24 -s {w}x{h} -r {fps} -i - -vf vflip -c:v libx264 -preset medium -crf 16 -pix_fmt yuv420p \"{Path.Combine(dir, name + ".mp4")}\"") { RedirectStandardInput = true, UseShellExecute = false });
            var o = ff.StandardInput.BaseStream;
            for (int n = Mathf.RoundToInt(seconds * fps); n > 0; n--)
            {
                yield return new WaitForEndOfFrame(); Grab();
                var raw = tex.GetRawTextureData(); o.Write(raw, 0, raw.Length); yield return null;
            }
            o.Close(); ff.WaitForExit(); Clock.Locked = was; Debug.Log("[Capture] film " + name);
        }

        /// <summary>Called by Player.PlaceCamera last, so a staged camera always wins.</summary>
        public static bool TakeCamera(Transform cam) { if (!FreeCam) return false; cam.SetPositionAndRotation(freePos, freeRot); return true; }
        /// <summary>Moves the free camera by hand, every frame if you like.</summary>
        public static void Hold(Vector3 at, Quaternion turn) { FreeCam = true; freePos = at; freeRot = turn; }
        public static bool Floating => floating;
    }
}
