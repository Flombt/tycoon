using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon.Park
{
    /// La touche appartient au panneau, même si le contrôle disparaît ou perd le focus.
    /// Annuler un geste n'est pas une levée. Une répétition système reste donc sans effet.
    public sealed class HudActivationKeys
    {
        int held, neutral;
        public bool Any => held != 0;

        static int Mask(KeyCode key) => key switch
        {
            KeyCode.Space => 1,
            KeyCode.Return => 2,
            KeyCode.KeypadEnter => 4,
            _ => 0
        };

        public static bool Accepts(KeyCode key) => Mask(key) != 0;

        public bool Press(KeyCode key, bool freshDown)
        {
            int mask = Mask(key);
            if (mask == 0) return false;
            // Une levée a pu se perdre hors de la fenêtre. Il faut alors avoir vu
            // la touche au repos ET un nouveau front physique avant de la réarmer.
            if (freshDown)
            {
                held &= ~neutral;
                neutral = 0;
            }
            bool first = held == 0;
            held |= mask;
            neutral &= ~mask;
            return first;
        }

        public void Release(KeyCode key)
        {
            int mask = Mask(key);
            held &= ~mask;
            neutral &= ~mask;
        }

        public void Observe(KeyCode key, bool pressed, bool released)
        {
            if (released) Release(key);
            else if (!pressed) neutral |= held & Mask(key);
        }
    }

    /// Surface immobile. Seul le contenu en relief s'enfonce à l'appui.
    /// Pas de Clickable en parallèle, ce qui exclut le double clic synthétique après un toucher.
    internal sealed class HudControl : VisualElement
    {
        public readonly VisualElement Face;
        // Drawn lines and notches the text must stay clear of, in the coordinates of the face.
        internal readonly List<Func<Rect>> Ornaments = new List<Func<Rect>>();
        readonly Action action;
        readonly Func<bool> begin;
        readonly Action<bool> end;
        int source = -1;
        KeyCode key;
        Vector2 start;
        bool active;
        bool available = true;
        public bool HasKey => key != KeyCode.None;
        public bool HasInput => source >= 0 || HasKey;
        public bool Available
        {
            get => available;
            set
            {
                if (available == value) return;
                available = value;
                focusable = value;
                EnableInClassList("muted", !value);
            }
        }

        public HudControl(string id, string appearance, Action action,
            Func<bool> begin = null, Action<bool> end = null)
        {
            name = id;
            focusable = true;
            tabIndex = 0;
            this.action = action;
            this.begin = begin;
            this.end = end;
            AddToClassList("control");
            AddToClassList(appearance);
            Face = new VisualElement { pickingMode = PickingMode.Ignore };
            Face.AddToClassList("face");
            Add(Face);
            var focus = new VisualElement { pickingMode = PickingMode.Ignore };
            focus.AddToClassList("focus-ring");
            Add(focus);
            RegisterCallback<PointerDownEvent>(PointerDown);
            RegisterCallback<PointerMoveEvent>(PointerMove);
            RegisterCallback<PointerUpEvent>(PointerUp);
            RegisterCallback<PointerCancelEvent>(e => { if (e.pointerId == source) Cancel(); });
            RegisterCallback<PointerCaptureOutEvent>(e => { if (e.pointerId == source) Cancel(); });
            RegisterCallback<BlurEvent>(_ => Cancel());
            RegisterCallback<NavigationSubmitEvent>(e =>
            {
                e.StopPropagation();
                if (!HasKey) Activate();
            });
            RegisterCallback<KeyDownEvent>(KeyDown);
            RegisterCallback<KeyUpEvent>(KeyUp);
            RegisterCallback<DetachFromPanelEvent>(_ => Cancel());
        }

        public void Cancel()
        {
            if (source < 0 && key == KeyCode.None && !active) return;
            Finish(false);
        }

        public bool Activate()
        {
            if (active || !available || key != KeyCode.None || source >= 0) return false;
            Start();
            bool accepted = active;
            Finish(true);
            return accepted;
        }

        void KeyDown(KeyDownEvent e)
        {
            if (!HudActivationKeys.Accepts(e.keyCode)) return;
            e.StopPropagation();
            if (key != KeyCode.None || source >= 0) return;
            // Une touche refusée ne doit pas redémarrer à cause de la répétition de l'OS.
            key = e.keyCode;
            Start();
        }

        void KeyUp(KeyUpEvent e)
        {
            if (key == KeyCode.None || key != e.keyCode) return;
            e.StopPropagation();
            Finish(true);
        }

        void Start()
        {
            active = available && (begin == null || begin());
            EnableInClassList("pressed", active);
        }

        void PointerDown(PointerDownEvent e)
        {
            if (e.button != 0 || !e.isPrimary || source >= 0 || key != KeyCode.None) return;
            e.StopPropagation();
            if (!available) return;
            Focus();
            source = e.pointerId;
            start = e.position;
            this.CapturePointer(source);
            Start();
        }

        void PointerMove(PointerMoveEvent e)
        {
            if (source != e.pointerId) return;
            e.StopPropagation();
            if (!Inside(e.position)) Cancel();
        }

        void PointerUp(PointerUpEvent e)
        {
            if (source != e.pointerId || e.button != 0) return;
            e.StopPropagation();
            Finish(Inside(e.position));
        }

        bool Inside(Vector2 point) =>
            worldBound.Contains(point) && !HudPointer.Moved(point.x - start.x, point.y - start.y);

        void Finish(bool inside)
        {
            bool selected = active;
            active = false;
            int id = source;
            source = -1;
            key = KeyCode.None;
            RemoveFromClassList("pressed");
            if (id >= 0 && this.HasPointerCapture(id)) this.ReleasePointer(id);
            if (!selected) return;

            if (end != null) end(inside);
            else if (inside && available) action?.Invoke();
        }

    }
}
