using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using UnityEngine.InputSystem.LowLevel;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace MobileTycoon
{
    // Adapted from StationInput and StationControls. Raw mouse samples retain
    // press, movement and release even when delivered in the same frame.
    public sealed class WorldGestures : IDisposable
    {
        enum Edge { Down, Move, Up }

        readonly Queue<(Edge edge, Vector2 point)> mouse = new(32);
        readonly TycoonCamera camera;
        readonly Func<Vector2, bool> blocked;
        readonly Action<Vector2> tap;
        readonly bool mergingWasDisabled;
        bool pressed, dragging, gesture, pinching, owned;
        int finger, firstPinch, secondPinch;
        Vector2 start, previous, midpoint;
        float lastSpread;
        float Slop => Mathf.Max(8, Screen.width * .018f);

        public WorldGestures(TycoonCamera camera, Func<Vector2, bool> blocked, Action<Vector2> tap)
        {
            this.camera = camera;
            this.blocked = blocked;
            this.tap = tap;
            mergingWasDisabled = InputSystem.settings.disableRedundantEventsMerging;
            InputSystem.settings.disableRedundantEventsMerging = true;
            EnhancedTouchSupport.Enable();
            InputSystem.onEvent += ReadSample;
        }

        public void Dispose()
        {
            InputSystem.onEvent -= ReadSample;
            EnhancedTouchSupport.Disable();
            InputSystem.settings.disableRedundantEventsMerging = mergingWasDisabled;
        }

        void ReadSample(InputEventPtr e, InputDevice device)
        {
            if (device is not Mouse m || !m.enabled || (!e.IsA<StateEvent>() && !e.IsA<DeltaStateEvent>())) return;
            bool next = m.leftButton.ReadValueFromEvent(e, out float value) ? value > .5f : pressed;
            if (!pressed && !next) return;
            var point = m.position.ReadValueFromEvent(e, out var p) ? p : m.position.ReadValue();
            mouse.Enqueue((pressed ? (next ? Edge.Move : Edge.Up) : Edge.Down, point));
            pressed = next;
        }

        public void Cancel()
        {
            mouse.Clear();
            pressed = gesture = dragging = pinching = false;
            owned = Touch.activeTouches.Count > 0;
        }

        public void Poll(bool suspended)
        {
            if (suspended) { Cancel(); return; }
            var touches = Touch.activeTouches;
            if (touches.Count == 0) owned = pinching = false;
            else
            {
                mouse.Clear();
                if (owned) return;
                if (touches.Count >= 2)
                {
                    Pinch(touches[0], touches[1]);
                    return;
                }
                if (pinching) return;
                var t = touches[0];
                if (t.phase == Phase.Began)
                {
                    finger = t.touchId;
                    owned = !Begin(t.screenPosition);
                }
                else if (t.touchId == finger)
                {
                    if (t.phase == Phase.Moved) Move(t.screenPosition);
                    else if (t.phase == Phase.Ended) End(t.screenPosition);
                    else if (t.phase == Phase.Canceled) gesture = false;
                }
                return;
            }

            while (mouse.Count > 0)
            {
                var sample = mouse.Dequeue();
                if (sample.edge == Edge.Down) Begin(sample.point);
                else if (sample.edge == Edge.Move) Move(sample.point);
                else End(sample.point);
            }

            var m = Mouse.current;
            if (m == null) return;
            var point = m.position.ReadValue();
            float scroll = m.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > .01f && !blocked(point))
            {
                // Input System normalizes a notch to 1. Native Windows events can still use 120.
                float steps = Mathf.Abs(scroll) >= 12f ? scroll / 120f : scroll;
                camera.Zoom(point, Mathf.Exp(-Mathf.Clamp(steps, -3f, 3f) * .18f));
            }
        }

        void Pinch(Touch a, Touch b)
        {
            if (Ended(a) || Ended(b)) { gesture = false; pinching = true; return; }
            var mid = (a.screenPosition + b.screenPosition) * .5f;
            float spread = Vector2.Distance(a.screenPosition, b.screenPosition);
            bool samePair = (a.touchId == firstPinch && b.touchId == secondPinch) ||
                (a.touchId == secondPinch && b.touchId == firstPinch);
            if (!pinching || !samePair)
            {
                if (blocked(a.screenPosition) || blocked(b.screenPosition)) { owned = true; gesture = false; return; }
                pinching = true;
                gesture = false;
                firstPinch = a.touchId;
                secondPinch = b.touchId;
            }
            else if (lastSpread > 1 && spread > 1)
            {
                camera.Pan(mid - midpoint);
                camera.Zoom(mid, lastSpread / spread);
            }
            midpoint = mid;
            lastSpread = spread;
        }

        static bool Ended(Touch t) => t.phase == Phase.Ended || t.phase == Phase.Canceled;

        bool Begin(Vector2 p)
        {
            gesture = !blocked(p);
            dragging = false;
            previous = start = p;
            return gesture;
        }

        void Move(Vector2 p)
        {
            if (!gesture) return;
            dragging |= (p - start).sqrMagnitude >= Slop * Slop;
            if (!dragging) return;
            camera.Pan(p - previous);
            previous = p;
        }

        void End(Vector2 p)
        {
            if (!gesture) return;
            Move(p);
            gesture = false;
            if (!dragging && !blocked(p)) tap(p);
        }
    }
}
