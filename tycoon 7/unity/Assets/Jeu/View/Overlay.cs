// Ce qui flotte au-dessus de la ville : cadrans de service, hésitations, repère d'amélioration possible. Port de js/view/overlay.js.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace ClesEnMain
{
    public sealed class Overlay : VisualElement
    {
        struct Zone { public int id; public double x, y, r; }
        readonly List<Zone> zones = new List<Zone>(); readonly Places places = new Places(); Session s; CameraRig cam; double part, t; List<Repere> reperes; Repere? guide; bool discret, reduit, cache; MeshGenerationContext m; Painter2D g; public int cadrans;
        static Color32 C(int hex, float a = 1) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, (byte)Math.Round(a * 255));
        static readonly Color32 IVOIRE = C(0xfff6df), NUIT = C(0x17304d), OR = C(0xffc93f), CREME = C(0xfff9ec), ENCRE = C(0x17354a), VERT = C(0x1f9d63), BLANC = C(0xffffff);
        public Overlay() { name = "calque"; AddToClassList("plein-ecran"); generateVisualContent += Tracer; conseil.style.display = DisplayStyle.None; conseil.AddToClassList("bulle-guide"); conseil.pickingMode = PickingMode.Ignore; Add(conseil); }
        // Le premier achat proposé dit ce qu'il apporte. Le toucher ouvre la fiche, sans rien dépenser.
        readonly TextElement conseil = new TextElement { text = "Recruter : 2 visites à la fois" };
        public bool SurConseil(double x, double y) { if (guide == null || conseil.resolvedStyle.display == DisplayStyle.None) return false; var b = conseil.worldBound; b.yMax += 56; return b.Contains(V(x, y)); }

        public void Dessiner(Session s, CameraRig cam, double part, List<Repere> reperes, bool discret, Repere? guide, bool reduit, double t, bool cache = false)
        { this.s = s; this.cam = cam; this.part = part; this.reperes = reperes; this.discret = discret; this.guide = guide; this.reduit = reduit; this.t = t; this.cache = cache; MarkDirtyRepaint();
            bool vue = false; if (guide is Repere R && cam.c != null) { cam.Ecran(R.x, R.y, R.z, out double u, out double v); vue = u > 0 && u < cam.w && v > 110 && v < cam.h - 80; }
            conseil.style.display = vue && !cache ? DisplayStyle.Flex : DisplayStyle.None;
            if (guide is Repere G && !float.IsNaN(conseil.layout.width)) { cam.Ecran(G.x, G.y, G.z, out double x, out double y); double l = conseil.layout.width; conseil.style.left = (float)Math.Max(8, Math.Min(cam.w - l - 8, x - l / 2)); conseil.style.top = (float)(y - 56 - conseil.layout.height); }
        }

        static Vector2 V(double x, double y) => new Vector2((float)x, (float)y);
        static Angle An(double a) => Angle.Radians((float)a);
        void Rond(double x, double y, double r, Color32 c) { g.BeginPath(); g.Arc(V(x, y), (float)r, An(0), Angle.Degrees(360)); g.fillColor = c; g.Fill(); }
        void Ligne(params double[] p) { g.MoveTo(V(p[0], p[1])); for (int i = 2; i < p.Length; i += 2) g.LineTo(V(p[i], p[i + 1])); }

        // Cadran doré : 20 unités, anneau ivoire, fond bleu nuit, rempli depuis midi.
        void Cadran(double x, double y, double r, double part, string motif)
        {
            cadrans++; const double P = Math.PI * 2; part = Math.Max(0, Math.Min(1, part));
            Rond(x, y + r * .1, r * 1.08, C(0x081828, .35f)); Rond(x, y, r, IVOIRE); Rond(x, y, r * .82, NUIT);
            if (part > 0) { g.BeginPath(); g.MoveTo(V(x, y)); double a0 = -P / 4, a1 = a0 + P * part; g.LineTo(V(x + Math.Cos(a0) * r * .82, y + Math.Sin(a0) * r * .82)); g.Arc(V(x, y), (float)(r * .82), An(a0), An(a1)); g.ClosePath(); g.fillColor = OR; g.Fill(); }
            g.strokeColor = C(0x17304d, .55f); g.lineWidth = (float)Math.Max(.6, r * .045); g.lineCap = LineCap.Butt; g.BeginPath(); for (int i = 0; i < 20; i++) { double a = i / 20.0 * P; Ligne(x + Math.Cos(a) * r * .62, y + Math.Sin(a) * r * .62, x + Math.Cos(a) * r * .82, y + Math.Sin(a) * r * .82); } g.Stroke();
            Rond(x, y, r * .5, IVOIRE); if (motif != null) Motif(motif, x, y, r * .36);
        }
        void Motif(string m, double x, double y, double r)
        {
            g.lineCap = LineCap.Round; g.lineJoin = LineJoin.Round; g.strokeColor = g.fillColor = NUIT; g.lineWidth = (float)(.3 * r); g.BeginPath(); void L(params double[] p) { var q = new double[p.Length]; for (int i = 0; i < p.Length; i += 2) { q[i] = x + p[i] * r; q[i + 1] = y + p[i + 1] * r; } Ligne(q); }
            if (m == "visite") { L(-.9, 0, 0, -.8, .9, 0); L(-.6, -.1, -.6, .8, .6, .8, .6, -.1); g.Stroke(); }
            else if (m == "signe") { L(-.8, .8, -.5, .1, .5, -.9, .8, -.6, -.2, .5); g.ClosePath(); g.Fill(); }
            else if (m == "chantier") { g.lineWidth = (float)(.42 * r); L(-.7, .8, .3, -.3); g.Stroke(); g.BeginPath(); L(-.3, -.7, .8, .1); g.lineWidth = (float)(.6 * r); g.Stroke(); }
            else { L(-.7, -.4, .7, -.4); L(-.7, .1, .7, .1); L(-.7, .6, .2, .6); g.Stroke(); }
        }
        void Tracer(MeshGenerationContext mgc)
        {
            m = mgc; g = mgc.painter2D; zones.Clear(); cadrans = 0; if (s == null || cache) return;
            var occupe = new List<double[]>(); double gx = 0, gy = 0; bool fleche = false;
            if (guide is Repere G) { cam.Ecran(G.x, G.y, G.z, out gx, out gy); fleche = gx > -50 && gx < cam.w + 50 && gy > -60 && gy < cam.h + 60; if (fleche) occupe.Add(new[] { gx - 19, gy - 52, gx + 19, gy + 4 }); var b = conseil.worldBound; if (conseil.style.display == DisplayStyle.Flex && b.width > 1) occupe.Add(new double[] { b.xMin, b.yMin, b.xMax, b.yMax }); }
            places.Calculer(s, cam, part, discret ? null : reperes, occupe);
            foreach (var c in places.cadrans) Cadran(c.x, c.y, c.r, c.part, c.motif);
            foreach (var q in places.pastilles)
            {
                double x = q[0], y = q[1] + (reduit ? 0 : Math.Sin(t * 3 + q[2]) * 2.5); Rond(x, y + 1.5, 12, C(0x08281e, .35f)); Rond(x, y, 12, BLANC); Rond(x, y, 9.8, VERT);
                g.BeginPath(); Ligne(x, y - 5, x + 5, y + .7, x + 1.9, y + .7, x + 1.9, y + 5, x - 1.9, y + 5, x - 1.9, y + .7, x - 5, y + .7); g.ClosePath(); g.fillColor = BLANC; g.Fill();
            }
            // Hésitation : l'aiguille balaie l'arc, la zone verte emporte la vente.
            foreach (var q in places.doutes) Hesitation(q.c, q.x, q.y);
            if (fleche)
            {
                double x = gx, y = gy - 14 - (reduit ? 0 : Math.Abs(Math.Sin(t * 3.2)) * 9); g.BeginPath(); Ligne(x, y + 14, x - 15, y - 6, x - 6, y - 6, x - 6, y - 24, x + 6, y - 24, x + 6, y - 6, x + 15, y - 6); g.ClosePath();
                g.lineJoin = LineJoin.Round; g.lineWidth = 6; g.strokeColor = BLANC; g.Stroke(); g.fillColor = C(0xe0533a); g.Fill();
            }
        }
        void Hesitation(Client c, double x, double y)
        {
            const double R = 33, a0 = Math.PI * .86, l = Math.PI * 1.28; zones.Add(new Zone { id = c.id, x = x, y = y, r = 46 });
            g.BeginPath(); Ligne(x - 9, y + 26, x, y + 46, x + 9, y + 26); g.ClosePath(); g.fillColor = CREME; g.Fill(); Rond(x, y + 2.5, R + 9, C(0x081828, .28f)); Rond(x, y, R + 8, CREME);
            void Arc(double d, double f, int teinte, LineCap bout) { g.lineWidth = 9; g.lineCap = bout; g.BeginPath(); g.Arc(V(x, y), (float)(R - 1), An(d), An(f)); g.strokeColor = C(teinte); g.Stroke(); }
            Arc(a0, a0 + l, 0xf0b9a8, LineCap.Round); Arc(a0 + l * c.zone, a0 + l * (c.zone + .25), 0x1f9d63, LineCap.Butt);
            double a = a0 + l * s.Aiguille(c, part); g.lineCap = LineCap.Round; g.lineWidth = 5; g.strokeColor = ENCRE; g.BeginPath(); Ligne(x + Math.Cos(a) * 9, y + Math.Sin(a) * 9, x + Math.Cos(a) * (R + 1), y + Math.Sin(a) * (R + 1)); g.Stroke(); Rond(x, y, 8, ENCRE);
            if (Polices.ronde != null) m.DrawText("+25 %", V(x - 15.5, y + 16), 11 * scaledPixelsPerPoint, ENCRE, Polices.ronde);
        }
        // Où est dessinée l'hésitation d'un client (essais).
        public bool Hesite(int id, out Vector2 p) { foreach (var z in zones) if (z.id == id) { p = V(z.x, z.y); return true; } p = default; return false; }
        // Cadrans, hésitations et pastilles qui se touchent ou passent sous l'interface (essais).
        public int Recouvrements() { int n = 0; var L = cam?.places; if (L == null) return 0; for (int a = 0; a < L.Count; a++) { if (L[a][0] < L[a][2] || L[a][0] > cam.w - L[a][2]) n++; foreach (var b in cam.boites) if (L[a][0] + L[a][2] > b[0] + .5 && L[a][0] - L[a][2] < b[2] - .5 && L[a][1] + L[a][2] > b[1] + .5 && L[a][1] - L[a][2] < b[3] - .5) n++; for (int b = 0; b < a; b++) if (Js.Hypot(L[a][0] - L[b][0], L[a][1] - L[b][1]) < L[a][2] + L[b][2] - .5) n++; } return n; }
        // Client hésitant sous le doigt, ou 0.
        public int Sous(double px, double py) { foreach (var z in zones) if (Js.Hypot(z.x - px, z.y - py) < z.r) return z.id; return 0; }
    }
}
