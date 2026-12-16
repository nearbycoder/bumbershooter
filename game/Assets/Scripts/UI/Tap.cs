using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Bumbershooter
{
    /// <summary>Catches the pointer without drawing anything.</summary>
    public sealed class Hit : Graphic { protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear(); }

    /// <summary>
    /// Anything you can press. Answers on the way down, squashes on a spring, grows a little under focus (mouse, keys and pad share one focus),
    /// and with Repeat keeps going while held, faster and faster. Everything inside its rectangle moves with it.
    /// </summary>
    public sealed class Tap : Selectable, ISubmitHandler, IPointerClickHandler
    {
        public Action Do;
        /// <summary>Keep doing it while held. Returns false to stop (cannot afford any more).</summary>
        public Func<bool> Repeat;
        /// <summary>Hold this long before Do fires at all (for things you cannot take back). 0 = at once.</summary>
        public float HoldFor; public float Holding { get; private set; }
        public Action<bool> Focused;
        /// <summary>Has the focus, or a finger on it.</summary>
        public bool Lit => focus || down;
        public bool Scrolls, Quiet, Paper; public float Grow = 1.035f;
        /// <summary>The chalk ring leaves this much room. On Paper it is drawn in red, because yellow would not show.</summary>
        public float Ring = 4;
        public Bounce Size = new Bounce(1), Lean;

        static readonly List<Tap> live = new List<Tap>(); public static InputSystemUIInputModule Module;
        /// <summary>The focus was last moved by pointing, not by keys or pad.</summary>
        public static bool ByPointer { get; private set; }
        bool down, keyed, focus, fired, touch, spent; float held, next; PointerEventData press;

        /// <summary>Turns a rectangle into something to press.</summary>
        public static Tap On(RectTransform r, Action act, bool quiet = false)
        {
            if (!r.TryGetComponent<Graphic>(out var g)) g = r.gameObject.AddComponent<Hit>(); g.raycastTarget = true;
            var t = r.gameObject.AddComponent<Tap>(); t.transition = Transition.None; t.Do = act; t.Quiet = quiet; return t;
        }

        protected override void OnEnable() { base.OnEnable(); if (Application.isPlaying) live.Add(this); Size.Snap(1); Lean.Snap(0); transform.localScale = Vector3.one; }
        protected override void OnDisable() { base.OnDisable(); live.Remove(this); Drop(); focus = false; }
        void Drop() { down = keyed = fired = false; held = 0; Holding = 0; }

        static bool Finger(PointerEventData e) => e is ExtendedPointerEventData x && x.pointerType == UIPointerType.Touch;
        public override void OnPointerEnter(PointerEventData e)
        {
            base.OnPointerEnter(e); if (IsInteractable() && !Finger(e) && e.IsPointerMoving() && !Game.I.Ui.Namer.Writing)          // not when a pocket slides under a mouse that lies still: the keys may be at work
                { ByPointer = true; EventSystem.current.SetSelectedGameObject(gameObject, e); }
        }
        public override void OnPointerDown(PointerEventData e)
        {
            base.OnPointerDown(e); if (e.button != PointerEventData.InputButton.Left || !IsInteractable()) return;
            down = true; press = e; fired = false; held = 0; next = .34f; touch = Finger(e) && Scrolls; if (touch) next = .42f; Size.To = .92f; if (!touch && HoldFor <= 0) Fire();
        }
        public override void OnPointerUp(PointerEventData e) { base.OnPointerUp(e); spent = fired; Drop(); }
        public override void OnPointerExit(PointerEventData e) { base.OnPointerExit(e); if (down) Drop(); }
        /// <summary>In a scrolling list a finger may only be scrolling, so there the press counts when it is lifted.</summary>
        public void OnPointerClick(PointerEventData e) { if (Finger(e) && Scrolls && HoldFor <= 0 && !e.dragging && !spent) Fire(); }
        public void OnSubmit(BaseEventData e) { if (!IsInteractable()) return; keyed = true; held = 0; next = .34f; if (HoldFor <= 0) Fire(); }
        public override void OnSelect(BaseEventData e)
        {
            base.OnSelect(e); if (e is AxisEventData) ByPointer = false; if (focus) return; focus = true; if (!Quiet) Sfx.Ui("ui_move", .5f); Focused?.Invoke(true);
        }
        public override void OnDeselect(BaseEventData e) { base.OnDeselect(e); focus = keyed = false; Focused?.Invoke(false); }

        void Fire() { fired = true; Size.Snap(.9f); Size.To = 1; Do?.Invoke(); }
        /// <summary>A jump, for when the thing was bought.</summary>
        public void Jump(float v = 5) { Size.Snap(.88f); Size.Kick(v); Lean.Kick(UnityEngine.Random.Range(-90f, 90f)); }
        public void Shake() => Lean.Kick(260);

        public static void TickAll(float dt)
        {
            for (int i = live.Count - 1; i >= 0; i--) if (i < live.Count) live[i].Step(dt);
        }
        /// <summary>Enter or A, and what Ui.Route lets press things too: E and X.</summary>
        static bool Pressed => Module && Module.submit && Module.submit.action.IsPressed() || UnityEngine.InputSystem.Keyboard.current?.eKey.isPressed == true || UnityEngine.InputSystem.Gamepad.current?.buttonWest.isPressed == true;
        void Step(float dt)
        {
            if (keyed && !Pressed) keyed = false;
            if (down && touch && press.dragging) Drop();                                                  // the thumb was only scrolling
            bool on = down || keyed;
            if (on)
            {
                held += dt;
                if (HoldFor > 0) { Holding = Mathf.Min(1, held / HoldFor); if (Holding >= 1 && !fired) Fire(); }
                else if (Repeat != null && held > next && (fired || touch))
                {   // the longer you hold, the faster it goes: 4 a second, then 30
                    next = held + Mathf.Lerp(.2f, .032f, Mathf.InverseLerp(.4f, 2.2f, held)); fired = true; if (!Repeat()) Drop();
                }
            }
            else Holding = Mathf.Max(0, Holding - dt * 4);
            Size.To = on ? .95f : focus ? Grow : 1; Lean.To = 0;
            if (Size.Still && Lean.Still) return;
            float s = Size.Step(dt, 5.5f, .42f); transform.localScale = new Vector3(s, s, 1); transform.localRotation = Quaternion.Euler(0, 0, Lean.Step(dt, 5, .3f));
        }
    }
}
