// Cadrans, gains et main d'aide : un calque qui ne prend jamais le clic. Équivalent de js/view/overlay.js.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbitri
{
    public sealed class Overlay
    {
        sealed class Float { public V3 At; public string Text; public double T; public VisualElement Box, Row; public Label Label; public VisualElement Coin; }
        readonly VisualElement layer, ring, hand;
        readonly List<Float> floats = new List<Float>();
        readonly Stack<Float> spare = new Stack<Float>();
        readonly List<DialMark> marks = new List<DialMark>();

        public Overlay(VisualElement layer)
        {
            this.layer = layer;
            ring = Make("touch"); hand = Make("hand"); layer.Add(ring); layer.Add(hand);
            hand.style.position = Position.Absolute; hand.style.backgroundImage = Icons.Get("main"); hand.style.width = hand.style.height = 51.6f;
            hand.style.transformOrigin = new TransformOrigin(Length.Percent(40), Length.Percent(17.2f)); hand.style.rotate = new Rotate(new Angle(-.38f * Mathf.Rad2Deg));
        }
        static VisualElement Make(string cls) { var v = new VisualElement { pickingMode = PickingMode.Ignore }; v.AddToClassList(cls); return v; }
        public void Clear() { while (floats.Count > 0) Drop(0); }
        void Drop(int i) { var f = floats[i]; f.Box.style.display = DisplayStyle.None; spare.Push(f); floats.RemoveAt(i); }

        // un gain part d'un point du décor
        public void Add(V3 at, string text)
        {
            if (floats.Count > 14) Drop(0);
            Float f;
            if (spare.Count > 0) f = spare.Pop();
            else
            {
                f = new Float { Box = Make("float"), Row = Make("float-line"), Coin = Make("coin-mark"), Label = new Label { pickingMode = PickingMode.Ignore } };
                f.Label.AddToClassList("text"); f.Label.style.unityFontDefinition = Dress.Font(800); f.Label.style.color = (Color)new Color32(255, 226, 122, 255);
                f.Label.style.unityTextOutlineColor = new Color(15 / 255f, 24 / 255f, 54 / 255f, .88f); f.Label.style.unityTextOutlineWidth = 1.1f;
                f.Coin.style.backgroundImage = Icons.Get("piece"); f.Row.style.translate = new Translate(Length.Percent(-50), Length.Percent(-50));
                f.Box.Add(f.Row); f.Row.Add(f.Coin); f.Row.Add(f.Label); layer.Add(f.Box);
            }
            f.At = at; f.Text = f.Label.text = text; f.T = 0; f.Box.style.display = DisplayStyle.Flex; floats.Add(f);
        }

        // cadrans dessinés à la dernière image, en pixels de l'interface (contrôles)
        public readonly List<(float x, float y, float r)> Shown = new List<(float, float, float)>();
        public void Draw(Stage stage, World world, CameraRig cam, Vector2? hint, double dt, double time, bool big, bool calm, List<Rect> blocks)
        {
            double k = cam.Scale; Shown.Clear();
            if (k > 12.5)
            {
                world.Dials(marks); double r = Math.Max(9.5, Math.Min(17, k * .46));
                foreach (var d in marks)
                {
                    cam.Project(d.X, d.Y, d.Z, out double x, out double y); if (x < -20 || y < -20 || x > cam.W + 20 || y > cam.H + 20) continue;
                    bool under = false; foreach (var c in blocks) if (x > c.xMin - r && x < c.xMax + r && y > c.yMin - r && y < c.yMax + r) { under = true; break; }
                    if (under) continue;     // jamais à moitié sous un bouton
                    Shown.Add(((float)x, (float)y, (float)r)); stage.Dial(x, y, r, d.F, d.Gold);
                }
            }
            float size = big ? 20 : 16.5f;
            for (int i = 0; i < floats.Count; i++)
            {
                var f = floats[i]; f.T += dt / 1.35; if (f.T >= 1) { Drop(i--); continue; }
                cam.Project(f.At.X, f.At.Y, f.At.Z, out double x, out double y);
                double up = calm ? 14 : 52 * (1 - (1 - f.T) * (1 - f.T)); float s = f.T < .12 && !calm ? (float)(.6 + f.T * 3.4) : 1;
                f.Box.style.translate = new Translate((float)x, (float)(y - up)); f.Box.style.scale = new Scale(new Vector3(s, s, 1)); f.Box.style.opacity = (float)Math.Min(1, (1 - f.T) * 3);
                f.Label.style.fontSize = size; f.Coin.style.width = f.Coin.style.height = size * .983f; f.Coin.style.marginRight = size * .1285f;
            }
            ring.style.display = hand.style.display = hint.HasValue ? DisplayStyle.Flex : DisplayStyle.None;
            if (!hint.HasValue) return;
            float b = calm ? 0 : (float)Math.Abs(Math.Sin(time * 3)) * 9, q = 17 + b * .5f + 1.5f; var p = hint.Value;
            ring.style.left = p.x - q; ring.style.top = p.y - q; ring.style.width = ring.style.height = q * 2; ring.style.borderTopLeftRadius = ring.style.borderTopRightRadius = ring.style.borderBottomLeftRadius = ring.style.borderBottomRightRadius = q;
            hand.style.left = p.x + 7 + b * .5f - 51.6f * .4f; hand.style.top = p.y + 9 + b - 51.6f * .172f;
        }
    }
}
