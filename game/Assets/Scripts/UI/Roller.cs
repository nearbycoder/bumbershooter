using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>A page under a thumb: up and down it scrolls and glides, sideways it turns to the next tab. The wheel gives it a push instead of a jump; a mouse never drags it.</summary>
    public sealed class Roller : ScrollRect
    {
        /// <summary>Flicked sideways: +1 for the page on the right.</summary>
        public Action<int> Turn;
        /// <summary>How far the page is being pulled aside right now, in pixels.</summary>
        public float Pull { get; private set; }
        const float Glide = .16f, Wheel = .012f;
        bool across, scrolls; int finger = int.MinValue;

        public void Set(bool tall) { scrolls = tall; horizontal = false; vertical = tall; inertia = true; decelerationRate = Glide; elasticity = .09f; scrollSensitivity = 0; }
        static bool ByHand(PointerEventData e) => e is UnityEngine.InputSystem.UI.ExtendedPointerEventData x && x.pointerType == UnityEngine.InputSystem.UI.UIPointerType.Touch;

        public override void OnInitializePotentialDrag(PointerEventData e) { if (scrolls && ByHand(e)) base.OnInitializePotentialDrag(e); }
        public override void OnBeginDrag(PointerEventData e)
        {
            if (!ByHand(e) || finger != int.MinValue) return; finger = e.pointerId; var d = e.position - e.pressPosition; across = Mathf.Abs(d.x) > Mathf.Abs(d.y) * 1.2f; decelerationRate = Glide;
            if (!across && scrolls) base.OnBeginDrag(e);
        }
        public override void OnDrag(PointerEventData e)
        {
            if (e.pointerId != finger) return; if (across) Pull = e.position.x - e.pressPosition.x; else if (scrolls) base.OnDrag(e);
        }
        public override void OnEndDrag(PointerEventData e)
        {
            if (e.pointerId != finger) return; finger = int.MinValue; if (!across) { if (scrolls) base.OnEndDrag(e); return; }
            float far = Pull; Pull = 0; if (Mathf.Abs(far) > Game.I.Ui.Mm * 9) Turn?.Invoke(far < 0 ? 1 : -1);
        }
        public override void OnScroll(PointerEventData e) { if (!scrolls) return; decelerationRate = Wheel; velocity += new Vector2(0, -e.scrollDelta.y * 120); }
        protected override void OnDisable() { finger = int.MinValue; Pull = 0; base.OnDisable(); }
    }
}
