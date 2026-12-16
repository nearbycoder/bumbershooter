using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>
    /// Owns every screen. Built in code on one root canvas (plus nested canvases for things that move every frame).
    /// Supports capture: Ui.SetCapture(cam) switches the root canvas to Screen Space - Camera on a UI camera so offscreen
    /// renders include the interface.
    /// </summary>
    public sealed class Ui
    {
        public TitleScreen Title; public Hud Hud; public Shop Shop; public Radio Radio; public Ceremony Ceremony; public PauseMenu Pause; public Touch Touch;
        public Hints Hints;
        /// <summary>A screen that wants the mouse/pad is open (shop, pause, title).</summary>
        public bool Modal => Title.IsOpen || Shop.IsOpen || Pause.IsOpen;

        readonly Canvas root; readonly RectTransform safe; readonly Image fade; readonly RectTransform chalk; readonly Image chalkPic; readonly CanvasGroup chalkGroup;
        readonly EventSystem events;
        Camera eye; Rect lastSafe; Vector2 lastSize; Device lastDevice; bool hidden, captured, ducked; Vector2 ringPos, ringSize; GameObject ringOn;

        public Ui()
        {
            Kit.Init(); Prefs.Load(); Stickers.Listen();
            var go = new GameObject("Ui", typeof(RectTransform)) { layer = Kit.Layer }; root = go.AddComponent<Canvas>(); root.renderMode = RenderMode.ScreenSpaceOverlay;
            root.pixelPerfect = false; root.sortingOrder = 100;
            root.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;
            events = new GameObject("Events").AddComponent<EventSystem>(); events.sendNavigationEvents = true;
            var m = events.gameObject.AddComponent<InputSystemUIInputModule>(); m.AssignDefaultActions(); m.deselectOnBackgroundClick = false; m.moveRepeatDelay = .32f;
            m.moveRepeatRate = .09f; Tap.Module = m;
            safe = Kit.Box(root.transform, "safe").Fill(); Measure();
            Hud = new Hud(safe); Hints = new Hints(Hud); Touch = new Touch(safe); Radio = new Radio(safe); Ceremony = new Ceremony(safe); Shop = new Shop(safe);
            Title = new TitleScreen(safe); Pause = new PauseMenu(safe);
            var top = Kit.Sheet(safe, "chalk", 60); chalkPic = Kit.Patch(top, "focus", .5f, .5f, 0, 0, 100, 100); chalk = chalkPic.rectTransform;
            chalk.pivot = new Vector2(.5f, .5f);
            chalkGroup = chalk.Group(); chalkGroup.alpha = 0; chalkGroup.blocksRaycasts = false;
            var over = Kit.Sheet(root.transform, "fade", 90); fade = Kit.Box(over, "fade").Fill(-20, -20, -20, -20).gameObject.AddComponent<Image>();
            fade.raycastTarget = false; fade.gameObject.SetActive(false);
        }

        /// <summary>Size of the safe area in reference units.</summary>
        public Vector2 Size => safe.rect.size;
        /// <summary>From a point on a canvas to viewport space, for effects that end at something on the interface.</summary>
        public Vector2 ToViewport(RectTransform r)
        {
            var p = root.transform.InverseTransformPoint(r.TransformPoint(r.rect.center)); var s = ((RectTransform)root.transform).rect;
            return new Vector2((p.x - s.xMin) / s.width, (p.y - s.yMin) / s.height);
        }

        void Measure()
        {   // scaled by the height; narrow windows by the width; a bit bigger in the hand
            var px = root.pixelRect.size; if (px.y < 1) return; var area = captured ? new Rect(0, 0, px.x, px.y) : Screen.safeArea;
            if (px == lastSize && area == lastSafe && GameInput.Device == lastDevice) return; lastSize = px; lastSafe = area; lastDevice = GameInput.Device;
            float touch = GameInput.Device == Device.Touch ? 1.08f : 1; root.scaleFactor = Mathf.Min(px.y / 1080, px.x / 1400) * touch; root.referencePixelsPerUnit = 100;
            safe.Fill(area.xMin / root.scaleFactor, area.yMin / root.scaleFactor, (px.x - area.xMax) / root.scaleFactor, (px.y - area.yMax) / root.scaleFactor);
        }

        public void Tick(float dt)
        {
            Measure(); Route(); Tap.TickAll(dt);
            Title.Tick(dt); Hints.Tick(dt); Hud.Tick(dt); Touch.Tick(dt); Radio.Tick(dt); Ceremony.Tick(dt); Shop.Tick(dt); Pause.Tick(dt); Ring(dt);
            bool duck = Shop.IsOpen || Radio.IsOpen; if (duck != ducked) { ducked = duck; Music.Duck(duck); }
        }

        /// <summary>Who gets the buttons this frame.</summary>
        void Route()
        {
            var g = Game.I; ref var now = ref GameInput.Now;
            if (now.Pause) { if (Pause.IsOpen) Pause.Close(); else if (Shop.IsOpen) Shop.Close(); else if (Title.IsOpen) Title.Back(); else Pause.Open(); }
            else if (now.Shop && g.State == GameState.Playing && !Pause.IsOpen && !Title.IsOpen && !Naming) { if (Shop.IsOpen) Shop.Close(); else Shop.Open(); }
            if (Modal && now.Interact && !Naming && events.currentSelectedGameObject) ExecuteEvents.Execute(events.currentSelectedGameObject, new BaseEventData(events), ExecuteEvents.submitHandler);
            if (Modal && GameInput.Device != Device.Touch && (!events.currentSelectedGameObject || !events.currentSelectedGameObject.activeInHierarchy)) Select(Pause.IsOpen ? Pause.First : Shop.IsOpen ? Shop.First : Title.First);
        }
        /// <summary>Somebody is typing a frog's name.</summary>
        public bool Naming => events.currentSelectedGameObject && events.currentSelectedGameObject.TryGetComponent<TMPro.TMP_InputField>(out var f) && f.isFocused;
        public void Select(Tap t) { if (t && GameInput.Device != Device.Touch) events.SetSelectedGameObject(t.gameObject); }
        public GameObject Selected => events.currentSelectedGameObject;

        /// <summary>A chalk ring that slides from one thing to the next.</summary>
        void Ring(float dt)
        {
            var on = events.currentSelectedGameObject;
            bool show = on && on.activeInHierarchy && Modal && (!Shop.IsOpen || Shop.Flat || Pause.IsOpen) && GameInput.Device != Device.Touch && on.TryGetComponent<Selectable>(out _) && !Naming;
            chalkGroup.alpha = Mathf.MoveTowards(chalkGroup.alpha, show ? 1 : 0, dt * 9); if (!show) { ringOn = null; return; }
            var r = (RectTransform)on.transform; on.TryGetComponent<Tap>(out var t); var local = chalk.parent.InverseTransformPoint(r.TransformPoint(r.rect.center));
            var size = Vector2.Scale(r.rect.size, r.lossyScale / root.scaleFactor / (captured ? root.transform.lossyScale.x / root.scaleFactor : 1)) + (t ? Vector2.one * (t.Ring * 2 + 24) : new Vector2(54, 30));
            float k = !ringOn || Prefs.Calm ? 1 : 1 - Mathf.Exp(-24 * dt); ringOn = on; ringPos = Vector2.Lerp(ringPos, local, k);
            ringSize = Vector2.Lerp(ringSize, size, k);
            chalkPic.color = !t || t.Paper ? Kit.Coral : Color.white; chalk.anchoredPosition = ringPos;
            chalk.sizeDelta = ringSize + Vector2.one * (Prefs.Calm ? 0 : Kit.Alternate(1.1f) * 3);
        }

        RenderTexture onBlack, onWhite; Material over; Camera world;
        /// <summary>Switches every canvas to a camera of its own, so that offscreen renders can include the interface: call Photograph after cam.Render().</summary>
        public void SetCapture(Camera cam)
        {
            world = cam; var rt = cam.targetTexture; if (!rt) return;
            if (!eye)
            {   // an overlay camera in cam's stack would be simpler, but manual renders skip canvases there
                eye = new GameObject("Ui camera").AddComponent<Camera>(); eye.enabled = false; eye.cullingMask = 1 << Kit.Layer; eye.orthographic = true;
                eye.nearClipPlane = .1f; eye.farClipPlane = 200; eye.transform.position = new Vector3(0, 900, 0); eye.clearFlags = CameraClearFlags.SolidColor;
                eye.allowHDR = eye.allowMSAA = false;
                var d = eye.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false; cam.cullingMask &= ~(1 << Kit.Layer);
                over = new Material(Shader.Find("Bumber/UiOver"));
            }
            if (onBlack) { onBlack.Release(); onWhite.Release(); } onBlack = new RenderTexture(rt.width, rt.height, 24);
            onWhite = new RenderTexture(rt.width, rt.height, 24);
            eye.targetTexture = onBlack; captured = true; Tap.Module.enabled = false; root.renderMode = RenderMode.ScreenSpaceCamera; root.worldCamera = eye;
            root.planeDistance = 100; lastSize = default; Canvas.ForceUpdateCanvases(); Measure();
        }
        /// <summary>Lays the interface over what cam has just rendered.</summary>
        public void Photograph()
        {
            if (hidden || !eye) return; eye.backgroundColor = Color.white; eye.targetTexture = onWhite; eye.Render(); eye.backgroundColor = Color.black;
            eye.targetTexture = onBlack; eye.Render();
            over.SetTexture("_White", onWhite); Graphics.Blit(onBlack, world.targetTexture, over, 0); Graphics.Blit(onBlack, world.targetTexture, over, 1);
        }

        /// <summary>Full-screen fade used by travelling and the finale. 0 clear .. 1 covered.</summary>
        public void Fade(float amount, Color color) { fade.Show(amount > .001f); fade.color = color.Fade(Mathf.Clamp01(amount)); }

        /// <summary>Hides the whole interface (trailer shots, finale).</summary>
        public bool Hidden { get => hidden; set { hidden = value; safe.Show(!value); } }
    }
}
