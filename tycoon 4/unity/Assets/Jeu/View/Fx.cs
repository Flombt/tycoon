// Pièces qui volent vers le portefeuille, montants, confettis, par-dessus toute l'interface (portage de js/view/fx.js).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Thock
{
    public sealed class Fx : VisualElement
    {
        struct Coin { public float x, y, mx, my, t, d; public Vector2 to; public int i; public Action<int> done; public bool gem; }
        struct Word { public float x, y, size, t; public string value; public Color color; }
        struct Paper { public float x, y, vx, vy, a, w, s, t; public Color c; }
        struct Ring { public float x, y, t; public Color c; }
        readonly List<Coin> coins = new List<Coin>(); readonly List<Word> texts = new List<Word>(); readonly List<Paper> paper = new List<Paper>(); readonly List<Ring> rings = new List<Ring>(); readonly List<Txt> labels = new List<Txt>();
        readonly Prefs prefs; readonly System.Random dice = new System.Random(); public float w, h; bool veil, shown;
        static readonly Color[] MIX = { Css.Hex("#ffd23c"), Css.Hex("#ff5f7e"), Css.Hex("#3fd0c0"), Css.Hex("#5b8cff"), Css.Hex("#fff4dd") }; static readonly Color BACK = Css.Hex("#c67d0d"), FACE = Css.Hex("#ffce3a"), LIGHT = Css.Hex("#fff0a8"), GEM = Css.Hex("#22c3d6"), EDGE = Css.Hex("#0d5b78");
        public Fx(Prefs prefs) { this.prefs = prefs; pickingMode = PickingMode.Ignore; usageHints = UsageHints.DynamicTransform; generateVisualContent += Paint; for (int i = 0; i < 27; i++) { var t = new Txt("", "fx-text"); t.style.position = Position.Absolute; t.style.display = DisplayStyle.None; t.usageHints = UsageHints.DynamicTransform; labels.Add(t); Add(t); } }
        float R() => (float)dice.NextDouble();
        public void Fly(Vector2 from, Vector2 to, int n, Action<int> done, bool gem = false)
        {
            if (!prefs.particles) { done?.Invoke(0); return; }
            for (int i = 0; i < n && coins.Count < 90; i++) { float a = R() * 6.28f, r = 20 + R() * 46; coins.Add(new Coin { x = from.x, y = from.y, mx = from.x + Mathf.Cos(a) * r * 1.6f, my = from.y + Mathf.Sin(a) * r - 40, to = to, t = -i * 0.035f, d = 0.62f + R() * 0.2f, i = i, done = done, gem = gem }); }
        }
        public void Text(Vector2 p, string value, float size = 18, string color = "#fff6d8") { if (texts.Count > 26) texts.RemoveAt(0); texts.Add(new Word { x = p.x + (R() - 0.5f) * 14, y = p.y, value = value, size = size, color = Css.Hex(color) }); }
        // Le montant d'une vente ordinaire s'efface le temps de passer sur une étiquette ou un compteur : il ne recouvre jamais leur texte
        public List<(double x0, double y0, double x1, double y1)> busy; public int covered;
        bool Covers(in Word t, float y) { if (t.size >= 20 || busy == null) return false; float a = t.value.Length * t.size * 0.42f + 2, b = t.size * 0.8f; foreach (var r in busy) if (t.x + a > r.x0 && t.x - a < r.x1 && y + b > r.y0 && y - b < r.y1) { covered++; return true; } return false; }
        public void Circle(Vector2 p, string color) => rings.Add(new Ring { x = p.x, y = p.y, c = Css.Hex(color) });
        public void Confetti(int n = 110, Color[] colors = null)
        {
            if (!prefs.particles) return; colors = colors ?? MIX;
            for (int i = 0; i < n; i++) paper.Add(new Paper { x = w * (0.5f + (R() - 0.5f) * 0.3f), y = h * 0.42f, vx = (R() - 0.5f) * 900, vy = -260 - R() * 620, c = colors[i % colors.Length], a = R() * 6, w = (R() - 0.5f) * 16, s = 6 + R() * 7 });
        }
        public int Alive => coins.Count + texts.Count + paper.Count + rings.Count;

        // veil : une fenêtre est ouverte, seuls les confettis passent devant
        public void Frame(float dt, bool veil)
        {
            this.veil = veil; bool any = Alive > 0;
            for (int i = rings.Count - 1; i >= 0; i--) { var r = rings[i]; r.t += dt * 2.2f; if (r.t > 1) rings.RemoveAt(i); else rings[i] = r; }
            for (int i = 0; i < coins.Count; i++) { var c = coins[i]; c.t += dt; if (c.t >= c.d) { coins.RemoveAt(i--); c.done?.Invoke(c.i); } else coins[i] = c; }
            for (int i = 0; i < texts.Count; i++) { var t = texts[i]; t.t += dt; if (t.t > 0.95f) texts.RemoveAt(i--); else texts[i] = t; }
            for (int i = 0; i < paper.Count; i++)
            {
                var p = paper[i]; p.t += dt; if (p.t > 3 || p.y > h + 20) { paper.RemoveAt(i--); continue; }
                p.vy += 900 * dt; p.vx *= 1 - 1.6f * dt; p.vy *= 1 - 1.2f * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.a += p.w * dt; paper[i] = p;
            }
            for (int i = 0; i < labels.Count; i++)
            {
                var e = labels[i]; if (i >= texts.Count || veil) { if (e.style.display != DisplayStyle.None) e.style.display = DisplayStyle.None; continue; }
                var t = texts[i]; float k = t.t / 0.95f, s = t.size * (k < 0.12f ? 0.5f + k / 0.12f * 0.65f : 1.15f - Mathf.Min(0.15f, (k - 0.12f) * 1.2f)), y = t.y - 58 * (1 - (1 - k) * (1 - k));
                if (Covers(t, y)) { e.style.display = DisplayStyle.None; continue; }
                e.style.display = DisplayStyle.Flex; e.Say(t.value); e.style.color = t.color; e.style.opacity = k > 0.65f ? (1 - k) / 0.35f : 1; e.style.translate = new Translate(new Length(t.x - 100, LengthUnit.Pixel), new Length(y - 20, LengthUnit.Pixel)); e.style.scale = new Scale(new Vector2(s / 24, s / 24));
            }
            if (any || shown) MarkDirtyRepaint(); shown = any;
        }

        static void Oval(Painter2D p, float x, float y, float rx, float ry, Color c)
        {
            const float k = 0.5523f; float a = rx * k, b = ry * k; p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(x + rx, y)); p.BezierCurveTo(new Vector2(x + rx, y + b), new Vector2(x + a, y + ry), new Vector2(x, y + ry)); p.BezierCurveTo(new Vector2(x - a, y + ry), new Vector2(x - rx, y + b), new Vector2(x - rx, y));
            p.BezierCurveTo(new Vector2(x - rx, y - b), new Vector2(x - a, y - ry), new Vector2(x, y - ry)); p.BezierCurveTo(new Vector2(x + a, y - ry), new Vector2(x + rx, y - b), new Vector2(x + rx, y)); p.Fill();
        }
        void Paint(MeshGenerationContext g)
        {
            var p = g.painter2D;
            foreach (var r in rings) { var c = r.c; c.a = 1 - r.t; p.strokeColor = c; p.lineWidth = 7 * (1 - r.t); p.BeginPath(); p.Arc(new Vector2(r.x, r.y), 14 + 90 * (1 - Mathf.Pow(1 - r.t, 3)), 0, 360); p.Stroke(); }
            if (!veil) foreach (var c in coins)
                {
                    if (c.t < 0) continue; float k = c.t / c.d, e = k * k * (3 - 2 * k), u = 1 - e, px = u * u * c.x + 2 * u * e * c.mx * 1.02f + e * e * c.to.x, py = u * u * c.y + 2 * u * e * c.my + e * e * c.to.y, s = 9 * (k < 0.15f ? k / 0.15f : 1), q = Mathf.Abs(Mathf.Cos(c.t * 13 + c.i)); if (s <= 0.01f) continue;
                    if (c.gem) { p.fillColor = GEM; p.strokeColor = EDGE; p.lineWidth = 1.5f; p.BeginPath(); p.MoveTo(new Vector2(px, py + s)); p.LineTo(new Vector2(px - s, py - s * 0.2f)); p.LineTo(new Vector2(px - s * 0.5f, py - s * 0.8f)); p.LineTo(new Vector2(px + s * 0.5f, py - s * 0.8f)); p.LineTo(new Vector2(px + s, py - s * 0.2f)); p.ClosePath(); p.Fill(); p.Stroke(); }
                    else { Oval(p, px, py + 1.5f, s * (0.35f + 0.65f * q), s, BACK); Oval(p, px, py, s * (0.35f + 0.65f * q) * 0.92f, s * 0.92f, FACE); if (q > 0.02f) Oval(p, px - s * 0.2f * q, py - s * 0.25f, s * 0.28f * q, s * 0.3f, LIGHT); }
                }
            foreach (var o in paper)
            {
                float ca = Mathf.Cos(o.a), sa = Mathf.Sin(o.a), fy = Mathf.Cos(o.t * 9 + o.w), z = o.s / 2, r = 2.5f; if (Mathf.Abs(fy) < 0.02f) continue; Vector2 V(float x, float y) { y *= fy; return new Vector2(o.x + x * ca - y * sa, o.y + x * sa + y * ca); }
                p.fillColor = o.c; p.BeginPath(); p.MoveTo(V(-z + r, -z)); p.LineTo(V(z - r, -z)); p.QuadraticCurveTo(V(z, -z), V(z, -z + r)); p.LineTo(V(z, z - r)); p.QuadraticCurveTo(V(z, z), V(z - r, z)); p.LineTo(V(-z + r, z)); p.QuadraticCurveTo(V(-z, z), V(-z, z - r)); p.LineTo(V(-z, -z + r)); p.QuadraticCurveTo(V(-z, -z), V(-z + r, -z)); p.Fill();
            }
        }
    }
}
