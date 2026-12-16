using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Random = UnityEngine.Random;

namespace Bumbershooter.Dev
{
    /// <summary>
    /// The film crew for tools/media.sh and tools/trailer.sh. Shots are written in those scripts, this only knows how to hold a camera, give cues and
    /// stand in for the weather, so a shot can be changed without building the game again. Seconds count from Action. do=Dev.TrailerDev.X:text
    ///   Set                                nobody phones, no stickers, no hints, all kinds met          Seed:7
    ///   Cam:0,x,y,z,X,Y,Z,fov|3,...        eye, what it looks at, lens; eased from one to the next, steady at both ends
    ///   Sway:sec,x,y,z,X,Y,Z,fov,dx,dy,dz  the same spot, drifting by dx,dy,dz and back every so many seconds: films that loop
    ///   Follow:frog0,x,y,z,fov,ease[,up[,1]]   beside somebody: frog n, mark (the brolly that was picked) or lone. 1: x points to where frog 0 will come from
    ///   Cue:1.5,Dev.TrailerDev.Pull        calls something later                                        Action   Cut
    ///   Aloft:frog,count  Laden:frog,count   (until=) she is in mid leap with a load / she carries that many
    ///   Lonely:x0,x1,y0,y1,z0,z1           (until=) picks a flying brolly inside that box as the mark
    ///   Aim[:ease]  Hunt  Pull  Trigger    first person: eyes on the mark / on the thickest sky, one shot, finger down or up
    ///   Boot:x,y,z                         one boot for the mark, out of nowhere
    ///   Lone:kind,size,sec,x,y,z,X,Y,Z     one umbrella sails from here to there. The Red One is 12, and everybody looks
    ///   Booth:file,what,index,pitch,yaw,roll,half,up,fold|legs,...   a cut-out on a clear background, see Booth
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class TrailerDev : MonoBehaviour
    {
        static TrailerDev on; static TrailerDev I => on ? on : on = new GameObject("TrailerDev").AddComponent<TrailerDev>();
        static Game G => Game.I;
        static float[] Nums(string s) { var a = s.Split(','); var f = new float[a.Length]; for (int i = 0; i < a.Length; i++) f[i] = float.Parse(a[i], NumberStyles.Float, CultureInfo.InvariantCulture); return f; }
        static Vector3 V(float[] f, int at) => new Vector3(f[at], f[at + 1], f[at + 2]);

        float age; bool rolling; readonly List<(float at, string what)> cues = new List<(float, string)>();
        int mark = -1; static readonly int[] ids = new int[64];

        // ---------------------------------------------------------------- the set
        static void Set()
        {
            var p = G.P; p.tutorial = 99; for (int i = 0; i < 40; i++) { if (!p.calls.Contains(i)) p.calls.Add(i); if (i < Stickers.All.Length && !p.stickers.Contains(i)) p.stickers.Add(i); }
            for (int i = 0; i < 12; i++) p.met[i] = true;
        }
        static void Seed(string n) => Random.InitState(int.Parse(n));
        static void Vanes(string levels) { var f = Nums(levels); for (int i = 0; i < f.Length && i < 12; i++) G.P.vanes[i] = (int)f[i]; G.Sky.Reset(); }
        static void Speed(string x) => Clock.Speed = Nums(x)[0];
        static void Frogs(string hopStackKnack) { var f = Nums(hopStackKnack); foreach (var s in G.P.frogs) { s.hop = (int)f[0]; s.stack = (int)f[1]; s.knack = f[2] > 0; } }
        static void Crew(string rateBurstBootsCrank) { var f = Nums(rateBurstBootsCrank); foreach (var s in G.P.mates) { s.rate = (int)f[0]; s.burst = (int)f[1]; s.boots = (int)f[2]; s.crank = (int)f[3]; } }
        static void Me(string burstBootsCrank) { var f = Nums(burstBootsCrank); var s = G.P.me; s.burst = (int)f[0]; s.boots = (int)f[1]; s.crank = (int)f[2]; }
        static void Total(string n) { G.P.total = long.Parse(n); Events.TotalChanged?.Invoke(G.P.total); G.Stand.Rebuild(); }
        static void Throw(string kindCountFrom) { var f = Nums(kindCountFrom); G.Stand.Throw((int)f[0], (int)f[1], V(f, 2)); }
        static void Fill(string each) { for (int k = 0; k < G.P.kinds; k++) G.P.inStand[k] += long.Parse(each); G.Stand.Rebuild(); }
        static void Buy(string what) { var a = what.Split(','); var b = new Purchase((BuyType)Enum.Parse(typeof(BuyType), a[0]), a.Length > 1 ? int.Parse(a[1]) : 0); G.P.buttons += G.P.Price(b); G.P.Buy(b); }
        static void Open(string tab) => G.Ui.Shop.Open(int.Parse(tab));
        /// <summary>Opens or shuts your own brolly without the script having to wait.</summary>
        static void Hang() => hanging = !hanging; static bool hanging;
        /// <summary>(until=) frog n carries this many.</summary>
        static bool Laden(string frogCount) { var f = Nums(frogCount); return G.Frogs[(int)f[0]].Carried >= (int)f[1]; }
        /// <summary>(until=) frog n is at the top of a leap, carrying at least this many.</summary>
        static bool Aloft(string frogCount) { var f = Nums(frogCount); var g = G.Frogs[(int)f[0]]; return g.Now == Frog.Mode.Hop && g.Drawn.y > .75f && g.Carried >= (int)f[1]; }

        // ---------------------------------------------------------------- takes
        static void Action() { I.age = 0; I.rolling = true; AudioDev.Rec(); }
        static void Cut() { AudioDev.Cut(); I.rolling = false; I.cues.Clear(); I.keys = null; I.sway = null; I.who = null; I.lone = null; GameInput.Override = null; Clock.Speed = 1; G.Boots.Shy = null; Bumbershooter.Frogs.Watch = null; G.Crew.Watch = null; }
        static void Cue(string s) { int c = s.IndexOf(','); I.cues.Add((Nums(s.Substring(0, c))[0], s.Substring(c + 1))); }

        void Update()
        {
            if (rolling) age += Clock.Raw;
            for (int i = 0; i < cues.Count; i++) if (rolling && age >= cues[i].at) { var c = cues[i]; cues.RemoveAt(i--); Capture.Call(c.what); }
        }
        void LateUpdate() { Sail(); Move(); Tag(); }           // Sail: the field forgets its extra brollies at every step

        // ---------------------------------------------------------------- the camera
        float[][] keys;
        static void Sway(string s) { I.sway = Nums(s); I.keys = null; I.who = null; I.Move(); }
        float[] sway;
        static void Cam(string s) { I.sway = null; var all = s.Split('|'); I.keys = new float[all.Length][]; for (int i = 0; i < all.Length; i++) I.keys[i] = Nums(all[i]); I.who = null; I.Move(); }
        void Move()
        {
            if (sway != null)
            {
                var d = new Vector3(sway[8], sway[9], sway[10]) * Mathf.Sin(age / sway[0] * 2 * Mathf.PI); Vector3 eye = V(sway, 1) + d; G.Cam.fieldOfView = sway[7]; Capture.Hold(eye, Quaternion.LookRotation(V(sway, 4) + d * .4f - eye)); return;
            }
            if (keys == null) return; int i = 0; while (i < keys.Length - 2 && age > keys[i + 1][0]) i++;
            var a = keys[i]; var b = keys[Mathf.Min(i + 1, keys.Length - 1)]; float span = b[0] - a[0], k = span > 0 ? Mathf.Clamp01((age - a[0]) / span) : 0; bool first = i == 0, last = i >= keys.Length - 2;
            if (first && last) k = k * k * (3 - 2 * k) * .75f + k * .25f; else if (first) k = k * k * (1.6f - .6f * k); else if (last) k = 1 - (1 - k) * (1 - k);
            Look(Vector3.Lerp(V(a, 1), V(b, 1), k), Vector3.Lerp(V(a, 4), V(b, 4), k), Mathf.Lerp(a[7], b[7], k));
        }
        /// <summary>A camera on a tripod in two feet of water: breathes a little.</summary>
        void Look(Vector3 eye, Vector3 at, float fov)
        {
            float t = Clock.RawNow; G.Cam.fieldOfView = fov;
            Capture.Hold(eye, Quaternion.LookRotation(at - eye) * Quaternion.Euler(Mathf.Sin(t * .83f) * .12f, Mathf.Sin(t * .61f + 1) * .14f, Mathf.Sin(t * .47f + 2) * .18f));
        }

        string who; Vector3 off, along, eyeNow, atNow; float lens, ease, high; bool fresh;
        static void Follow(string s)
        {
            int c = s.IndexOf(','); var f = Nums(s.Substring(c + 1)); var i = I; i.who = s.Substring(0, c); i.keys = null; i.sway = null; i.off = V(f, 0); i.lens = f[3]; i.ease = f[4]; i.high = f.Length > 5 ? f[5] : 0; i.along = Vector3.right; i.fresh = true;
            if (f.Length > 6 && f[6] > 0) { var d = G.Frogs[0].Drawn - G.Sky.PosOf(i.mark); d.y = 0; i.along = d.normalized; }
            i.Tag();
        }
        void Tag()
        {
            if (who == null) return; Vector3 p;
            if (who.StartsWith("frog")) { var f = G.Frogs[int.Parse(who.Substring(4))]; p = f.Drawn; p.y = .25f + p.y * .4f; }
            else if (who == "lone") p = loneAt; else { p = G.Sky.PosOf(mark); p.y = Mathf.Max(p.y, .55f); }
            p.y += high; var want = p + along * off.x + Vector3.up * off.y + new Vector3(-along.z, 0, along.x) * off.z; want.y = Mathf.Max(want.y, .22f);
            eyeNow = fresh ? want : Vector3.Lerp(eyeNow, want, Clock.Ease(ease)); atNow = fresh ? p : Vector3.Lerp(atNow, p, Clock.Ease(ease * 1.6f)); fresh = false; eyeNow.y = Mathf.Max(eyeNow.y, .22f); Look(eyeNow, atNow, lens);
        }

        // ---------------------------------------------------------------- one umbrella, one boot
        /// <summary>Picks the flying brolly nearest the middle of a box as the mark. False while there is none.</summary>
        static bool Lonely(string box)
        {
            var f = Nums(box); int n = G.Sky.Aim(G.Player.Eye, Quaternion.Euler(-20, 0, 0) * Vector3.forward, 60, 64, ids); float best = 1e9f; I.mark = -1;
            for (int i = 0; i < n; i++)
            {
                var p = G.Sky.PosOf(ids[i]); if (p.x < f[0] || p.x > f[1] || p.y < f[2] || p.y > f[3] || p.z < f[4] || p.z > f[5]) continue;
                float d = Mathf.Abs(p.x - (f[0] + f[1]) / 2) + Mathf.Abs(p.z - (f[4] + f[5]) / 2); if (d < best) { best = d; I.mark = ids[i]; }
            }
            return I.mark >= 0;
        }
        static void Boot(string from)
        {
            var at = V(Nums(from), 0); var to = G.Sky.PosOf(I.mark); G.Boots.Fire(at, (to - at).normalized, .4f, 1, true);
        }

        static bool pull, trigger;
        static void Pull() => pull = true;
        static void Trigger() => trigger = !trigger;
        static void Aim(string how)
        {
            float ease = how == "" ? 5 : Nums(how)[0]; pull = trigger = false;
            GameInput.Override = () =>
            {
                var i = new Intent { Fire = pull || trigger, Float = hanging || Capture.Floating }; pull = false; if (I.mark < 0 || !G.Sky.Alive(I.mark)) return i;
                var p = G.Player; var d = G.Sky.PosOf(I.mark) + G.Sky.VelOf(I.mark) * .12f - p.Eye; i.Look = new Vector2(Mathf.DeltaAngle(p.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg - p.Pitch) * Clock.EaseRaw(ease); return i;
            };
        }
        /// <summary>Somebody who can play: goes from crowd to crowd inside the view given as yaw, pitch, and shoots when the trigger is down.</summary>
        static void Hunt(string view)
        {
            var v = view == "" ? new float[] { 0, 24 } : Nums(view); trigger = true; I.mark = -1; float stay = 0;
            GameInput.Override = () =>
            {
                var p = G.Player; var i = new Intent { Float = hanging || Capture.Floating }; stay -= Clock.Raw;
                if (I.mark < 0 || !G.Sky.Alive(I.mark) || stay < 0)
                {
                    stay = .8f; int n = G.Sky.Aim(p.Eye, Quaternion.Euler(-v[1], v[0], 0) * Vector3.forward, 10, 64, ids); float best = -1e9f; I.mark = -1;
                    for (int k = 0; k < n; k++) { var to = G.Sky.PosOf(ids[k]) - p.Eye; int near = 0; for (int q = 0; q < n; q++) if ((G.Sky.PosOf(ids[q]) - G.Sky.PosOf(ids[k])).sqrMagnitude < 9) near++; float s = near * 3 - to.magnitude * .15f - Vector3.Angle(to, p.Aim) * .1f; if (s > best) { best = s; I.mark = ids[k]; } }
                }
                if (I.mark < 0) return i; var d = G.Sky.PosOf(I.mark) + G.Sky.VelOf(I.mark) * .12f - p.Eye; var off = new Vector2(Mathf.DeltaAngle(p.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg), Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg - p.Pitch);
                i.Look = off * Clock.EaseRaw(7); i.Fire = trigger && off.magnitude < 5; return i;
            };
        }

        float[] lone; Vector3 loneAt, loneWas; float loneAge;
        static void Lone(string s) { var i = I; i.lone = Nums(s); i.loneAt = i.loneWas = V(i.lone, 3); i.loneAge = 0; }
        /// <summary>Crosses with a lazy swoop, leans into its own speed and swings like a bell.</summary>
        void Sail()
        {
            if (lone == null) return; loneAge += Clock.Dt; int kind = (int)lone[0]; float size = lone[1], k = loneAge / lone[2], t = loneAge; Vector3 a = V(lone, 3), b = V(lone, 6), along = (b - a).normalized;
            loneWas = loneAt; loneAt = Vector3.LerpUnclamped(a, b, k) + Vector3.up * (Mathf.Sin(k * 6.283f) * 1.1f + Mathf.Sin(t * 1.9f) * .22f) + along * (Mathf.Sin(t * .9f) * .5f); var v = (loneAt - loneWas) / Mathf.Max(Clock.Dt, 1e-4f);
            var up = new Vector3(v.x * .07f + Mathf.Sin(t * 1.35f) * .22f, 1, v.z * .05f + Mathf.Sin(t * 1.1f + 2) * .24f - .12f).normalized;
            G.Sky.DrawExtra(kind, Matrix4x4.TRS(loneAt, Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, t * 16, 0), Vector3.one * size), new Vector4(Mathf.Sin(t * 2.3f) * .03f, 0, .37f, .55f));
            if (kind == Cast.Red) { Bumbershooter.Frogs.Watch = loneAt; G.Crew.Watch = loneAt; }
        }

        // ---------------------------------------------------------------- cut-outs
        static Camera studio;
        const int Layer = 31; static readonly Vector3 Stage = new Vector3(0, 520, 0);
        static readonly (int id, Vector4 lit)[] lamps =
        {
            (Shader.PropertyToID("_KeyDir"), new Vector3(-.52f, .62f, -.59f)), (Shader.PropertyToID("_KeyLight"), new Vector4(.95f, .87f, .74f, 1)), (Shader.PropertyToID("_RimLight"), new Vector4(.7f, .75f, .8f, 1)),
            (Shader.PropertyToID("_AmbSky"), new Vector4(.46f, .49f, .54f, 1)), (Shader.PropertyToID("_AmbGround"), new Vector4(.36f, .32f, .33f, 1)), (Shader.PropertyToID("_SunDir"), new Vector4(.5f, .6f, .62f, 0)),
            (Shader.PropertyToID("_Fog"), Vector4.zero), (Shader.PropertyToID("_Flash"), Vector4.zero),
        };

        /// <summary>
        /// Photographs one thing on nothing: file,what,index,pitch,yaw,roll,half,up[,more]. what is brolly (more: fold), frog (more: legs,squash,arms,jaw,shut,tongue),
        /// or any model by name. half is half the picture in metres, up what its middle looks at. Taken on black and on white, so glass and glow come out right.
        /// </summary>
        static void Booth(string s)
        {
            var a = s.Split(','); string what = a[1]; int index = int.Parse(a[2]); float N(int i, float other = 0) => i < a.Length ? Nums(a[i])[0] : other;
            var set = new GameObject("booth").transform; set.position = Stage; FrogRig rig = null; var turn = Quaternion.Euler(N(3), N(4), N(5));
            if (what == "brolly") { var b = BrollyLook.Prop(index, set); BrollyLook.SetFold(b, N(8), .15f); b.localRotation = turn; }
            else if (what == "frog")
            {
                rig = new FrogRig(index, 1, index) { Pos = Stage, Pitch = N(3), Yaw = N(4), Roll = N(5), Legs = N(8), Squash = N(9, 1), Arms = N(10), Jaw = N(11), ShutL = N(12), ShutR = N(12), Tongue = N(13) > 0 ? 1 : 0 };
                var ahead = Quaternion.Euler(0, rig.Yaw, 0) * Vector3.forward; rig.Gaze = Stage + ahead * 5 + Vector3.up * .5f; rig.TongueTip = Stage + ahead * N(13) + Vector3.up * .3f; rig.TongueCurl = .25f; for (int i = 0; i < 40; i++) rig.Apply(.05f);
            }
            else { var m = Models.Spawn(what, set); m.localRotation = turn; Models.Tint(m, Boots.Rubber[index], Boots.Sole[index], Color.white); }
            if (rig != null) foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if ((r.bounds.center - Stage).sqrMagnitude < 9) { r.gameObject.layer = Layer; if (r.name != "tongue") r.enabled = true; }          // frogs are drawn by the Herd: here they sit for themselves
            foreach (var r in set.GetComponentsInChildren<Renderer>()) r.gameObject.layer = Layer;
            if (!studio)
            {
                studio = new GameObject("booth camera").AddComponent<Camera>(); studio.enabled = false; studio.orthographic = true; studio.cullingMask = 1 << Layer; studio.clearFlags = CameraClearFlags.SolidColor; studio.nearClipPlane = .1f; studio.farClipPlane = 12; studio.allowHDR = false;
                var d = studio.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false;
            }
            studio.orthographicSize = N(6); studio.transform.rotation = Quaternion.Euler(what == "brolly" ? 0 : 6, 0, 0); studio.transform.position = Stage + Vector3.up * N(7) - studio.transform.forward * 5;
            var was = new Vector4[lamps.Length]; for (int i = 0; i < lamps.Length; i++) { was[i] = Shader.GetGlobalVector(lamps[i].id); Shader.SetGlobalVector(lamps[i].id, lamps[i].lit); }
            var dark = Take(Color.black); var light = Take(Color.white); for (int i = 0; i < lamps.Length; i++) Shader.SetGlobalVector(lamps[i].id, was[i]);
            var c = dark.GetPixels32(); var w = light.GetPixels32();
            for (int i = 0; i < c.Length; i++)
            {
                int gone = Mathf.Clamp((w[i].r - c[i].r + w[i].g - c[i].g + w[i].b - c[i].b) / 3, 0, 255), alpha = 255 - gone; float up = alpha > 0 ? 255f / alpha : 0;
                c[i] = new Color32((byte)Mathf.Min(255, c[i].r * up), (byte)Mathf.Min(255, c[i].g * up), (byte)Mathf.Min(255, c[i].b * up), (byte)alpha);
            }
            dark.SetPixels32(c); File.WriteAllBytes(Path.Combine(Args.Get("shots"), a[0] + ".png"), dark.EncodeToPNG()); Destroy(dark); Destroy(light); DestroyImmediate(set.gameObject); rig?.Destroy();
        }
        static Texture2D Take(Color back)
        {
            const int size = 1400; var rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 8); studio.targetTexture = rt; studio.backgroundColor = back; studio.Render(); studio.targetTexture = null;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false); var was = RenderTexture.active; RenderTexture.active = rt; t.ReadPixels(new Rect(0, 0, size, size), 0, 0, false); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); return t;
        }
    }
}
