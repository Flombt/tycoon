// Caméra orthographique inclinée à 46°, tournée de 11,5°. Port de js/view/camera.js, dans le repère du web
// La profondeur monte vers le haut à droite de l'écran, 28 pixels pour 100, comme dans les autres jeux ; le web montait à gauche (`web`).
// (x à l'est, y en haut, z au sud) : la matrice de vue va droit à l'écran, rien n'est donc en miroir.
using System;
using System.Collections.Generic;

namespace ClesEnMain
{
    public sealed class Volume { public int lieu; public double[] cadre; }

    public sealed class CameraRig
    {
        const double E = 46 * Math.PI / 180;
        readonly double Y; readonly double[] O, D, H;
        // `web` : lacet du navigateur, pour les comparaisons. Tout le reste du cadrage est le même calcul des deux côtés.
        public CameraRig(bool web = false)
        {
            Y = (web ? -11.5 : 11.5) * Math.PI / 180; O = new[] { Math.Sin(Y) * Math.Cos(E), Math.Sin(E), Math.Cos(Y) * Math.Cos(E) }; D = new[] { Math.Cos(Y), 0, -Math.Sin(Y) }; H = Croix(O, D);
        }
        static readonly double[][] BORNES = { new double[] { -30, 30, -36, 34 }, new double[] { -32, 52, -42, 34 }, new double[] { -84, 54, -46, 34 }, new double[] { -86, 56, -84, 34 } };
        // Ce qui est ouvert dans une ville neuve : l'agence, le notaire, les deux premières maisons et le parking.
        static readonly double[][] DEPART = { new[] { -7.3, 0, 5 }, new[] { -7.3, 4.6, -7 }, new[] { -5.2, 5.4, -39.2 }, new[] { 5.3, 5.4, -39.2 }, new[] { -5.2, 9.2, -34.6 }, new[] { 5.3, 9.2, -34.6 }, new double[] { 15, 0, 6 }, new[] { 14.6, 6.4, -7 }, new[] { -9.6, 0, 36 }, new[] { 9.6, 0, 36 } };
        const double HAUT = 64, BAS = 80;                    // place prise en haut par les compteurs, en bas par les boutons

        public double x, vx, z = 6, vz = 6, zoom = 13, vzoom = 13, w = 1, h = 1, haut, vhaut, @base, elanX, elanY, rayon, lx, ly;
        public int quartiers = 1; public double accueilX = 0, accueilZ = 3.5, ouverture = 1; public double[] sujet; public List<double[]> boites = new List<double[]>(), places = new List<double[]>(); public Func<double[]> suit; public double[] c;
        public double[] vp;                                  // matrice du web, colonne par colonne

        public static double[] Croix(double[] a, double[] b) => new[] { a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0] };
        public static double[] Unit(double[] a) { double l = Js.Hypot(a[0], a[1], a[2]); return new[] { a[0] / l, a[1] / l, a[2] / l }; }
        // Projection orthographique dans un repère (droite, haut, vers l'œil) centré sur un point.
        public static double[] Orthographique(double[] d, double[] h, double[] o, double[] c, double lx, double ly, double pres)
        {
            double P(double[] v) => v[0] * c[0] + v[1] * c[1] + v[2] * c[2];
            return new[] { d[0] / lx, h[0] / ly, -o[0] / pres, 0, d[1] / lx, h[1] / ly, -o[1] / pres, 0, d[2] / lx, h[2] / ly, -o[2] / pres, 0, -P(d) / lx, -P(h) / ly, P(o) / pres, 1 };
        }

        public void Taille(double w, double h)
        {
            double avant = @base; bool chez = avant != 0 && !Partie && sujet == null && suit == null; this.w = w; this.h = h; @base = Math.Max(9, Math.Min(w / 30, h / 40));
            var q = Montrer(DEPART, 0, HAUT + 6, BAS, 0, @base); accueilX = q[0]; accueilZ = q[1]; ouverture = q[2] / @base;
            if (avant != 0 && avant != @base) { vzoom *= @base / avant; zoom *= @base / avant; }
            Borner(); Cadrer(); if (chez) { Rentrer(); Poser(); }
        }
        void Borner()
        {
            var b = BORNES[quartiers - 1]; vx = Math.Max(b[0], Math.Min(b[1], vx)); vz = Math.Max(b[2], Math.Min(b[3], vz));
            vzoom = Math.Max(@base * .34, Math.Min(@base * 2.6, vzoom));
        }
        // Un déplacement en pixels devient un déplacement au sol.
        public void Glisser(double px, double py)
        {
            sujet = null; double a = -px / zoom, b = -py / zoom / Math.Sin(E); vx += D[0] * a + Math.Sin(Y) * b; vz += D[2] * a + Math.Cos(Y) * b; x = vx; z = vz; Borner(); x = vx; z = vz;
        }
        public void Zoomer(double k, double px, double py)
        {
            sujet = null; var a = Sol(px, py); vzoom *= k; Borner(); zoom = vzoom; var b = Sol(px, py); vx += a[0] - b[0]; vz += a[1] - b[1]; Borner(); x = vx; z = vz;
        }
        public void Aller(double x, double z, double zoom = 0) { sujet = null; vx = x; vz = z; if (zoom != 0) vzoom = @base * zoom; elanX = elanY = 0; Borner(); }
        public void Rentrer() { suit = null; Aller(accueilX, accueilZ, ouverture); }
        // Montre un volume en entier entre les compteurs du haut et la fiche du bas, hauteur comprise.
        public void Viser(double[] cadre) { suit = null; elanX = elanY = 0; sujet = cadre; Cadrer(); }
        public void Cadrer()
        {
            var k = sujet; if (k == null) return; var P = new double[8][]; for (int i = 0; i < 8; i++) P[i] = new[] { k[(i & 1) != 0 ? 3 : 0], k[(i & 2) != 0 ? 4 : 1], k[(i & 4) != 0 ? 5 : 2] };
            var q = Montrer(P, vhaut, HAUT, 36, 0, @base * 1.25); vx = q[0]; vz = q[1]; vzoom = q[2];
        }
        // La vue qui montre des points dans la partie libre de l'écran : bande de `haut` pixels en haut, `bas` en bas, en plus de la fiche.
        double[] Montrer(double[][] P, double fiche, double haut, double bas, double mini, double maxi)
        {
            double u0 = 1e9, u1 = -1e9, v0 = 1e9, v1 = -1e9;
            foreach (var p in P) { double a = p[0] * D[0] + p[2] * D[2], b = p[0] * H[0] + p[1] * H[1] + p[2] * H[2]; u0 = Math.Min(u0, a); u1 = Math.Max(u1, a); v0 = Math.Min(v0, b); v1 = Math.Max(v1, b); }
            double zoom = Math.Max(mini, Math.Min(Math.Min(maxi, (w - 24) / (u1 - u0)), Math.Max(60, h - fiche - haut - bas) / (v1 - v0))), u = (u0 + u1) / 2, v = (v0 + v1) / 2 + (haut - bas) / 2 / zoom, d = D[0] * H[2] - D[2] * H[0];
            return new[] { (u * H[2] - D[2] * v) / d, (D[0] * v - u * H[0]) / d, zoom };
        }
        // Une place pour un cadran de rayon r près de (x, y) : ni sous l'interface, ni sur un autre cadran. Rien s'il faut s'éloigner de plus de `loin`.
        public bool Libre(double x, double y, double r)
        {
            if (x < r + 2 || x > w - r - 2 || y < r + 2 || y > h - r - 2) return false;
            foreach (var b in boites) if (x + r > b[0] && x - r < b[2] && y + r > b[1] && y - r < b[3]) return false;
            foreach (var p in places) if (Js.Hypot(p[0] - x, p[1] - y) < p[2] + r) return false;
            return true;
        }
        public double[] Placer(double x, double y, double r, double loin)
        {
            double[] m = null; double d = loin; void Voir(double a, double b) { double l = Js.Hypot(a - x, b - y); if (l <= d && (m == null || l < d) && Libre(a, b, r)) { d = l; m = new[] { a, b, r }; } }
            Voir(x, y);
            if (m == null)
            {
                var X = new List<double> { x, r + 2, w - r - 2 }; var Z = new List<double> { y, r + 2, h - r - 2 }; foreach (var b in boites) { X.Add(b[0] - r - .5); X.Add(b[2] + r + .5); Z.Add(b[1] - r - .5); Z.Add(b[3] + r + .5); }
                foreach (var p in places) { double e = p[2] + r + .5; Voir(p[0], p[1] - e); Voir(p[0], p[1] + e); Voir(p[0] - e, p[1]); Voir(p[0] + e, p[1]); double t = Js.Hypot(x - p[0], y - p[1]); if (t > .01) Voir(p[0] + (x - p[0]) / t * e, p[1] + (y - p[1]) / t * e); }
                foreach (var a in X) Voir(a, y); foreach (var b in Z) Voir(x, b);
            }
            if (m != null) places.Add(m); return m;
        }
        public void Poser() { x = vx; z = vz; zoom = vzoom; }
        public bool Partie => Js.Hypot(vx - accueilX, vz - accueilZ) > 5 || Math.Abs(vzoom / @base / ouverture - 1) > .3;
        public void Avancer(double dt, bool doux)
        {
            if (suit != null) { sujet = null; var p = suit(); if (p != null) { vx = p[0]; vz = p[1]; Borner(); } else suit = null; }
            if (elanX != 0 || elanY != 0) { Glisser(elanX * dt, elanY * dt); double q = Math.Exp(-5 * dt); elanX *= q; elanY *= q; if (Js.Hypot(elanX, elanY) < 12) elanX = elanY = 0; }
            double k = doux ? 1 - Math.Exp(-7 * dt) : 1; x += (vx - x) * k; z += (vz - z) * k; zoom += (vzoom - zoom) * k; haut += (vhaut - haut) * k;
        }
        // `haut` : pixels couverts par une fiche en bas. Le point visé reste au milieu de la partie visible.
        public void Calculer()
        {
            lx = w / 2 / zoom; ly = h / 2 / zoom; double m = haut / 2 / zoom;
            c = new[] { x - H[0] * m, -H[1] * m, z - H[2] * m };
            vp = Orthographique(D, H, O, c, lx, ly, 260); rayon = Math.Min(170, Js.Hypot(lx, ly / Math.Sin(E)) + 7 + m);
        }
        public void Ecran(double x, double y, double z, out double px, out double py)
        {
            double a = x - c[0], b = y - c[1], q = z - c[2]; px = w / 2 + (a * D[0] + q * D[2]) * zoom; py = h / 2 - (a * H[0] + b * H[1] + q * H[2]) * zoom;
        }
        double[] RayonDe(double px, double py)
        {
            double a = (px - w / 2) / zoom, b = (h / 2 - py) / zoom; var q = c ?? new[] { x, 0, z };
            return new[] { q[0] + D[0] * a + H[0] * b, q[1] + D[1] * a + H[1] * b, q[2] + D[2] * a + H[2] * b };
        }
        public double[] Sol(double px, double py) { Calculer(); var p = RayonDe(px, py); double t = -p[1] / O[1]; return new[] { p[0] + O[0] * t, p[2] + O[2] * t }; }
        public bool Visible(double x, double z, double r)
        {
            double a = x - this.c[0], q = z - this.c[2], b = -this.c[1]; return Math.Abs(a * D[0] + q * D[2]) < lx + r && Math.Abs(a * H[0] + b * H[1] + q * H[2]) < ly + r;
        }
        // Le volume le plus proche de l'œil sous le doigt.
        public Volume Toucher(double px, double py, List<Volume> volumes)
        {
            var p = RayonDe(px, py); Volume mieux = null; double loin = double.NegativeInfinity;
            foreach (var v in volumes)
            {
                double t0 = -1e9, t1 = 1e9;
                for (int i = 0; i < 3; i++) { if (Math.Abs(O[i]) < 1e-6) continue; double u = (v.cadre[i] - p[i]) / O[i], q = (v.cadre[i + 3] - p[i]) / O[i]; t0 = Math.Max(t0, Math.Min(u, q)); t1 = Math.Min(t1, Math.Max(u, q)); }
                if (t0 <= t1 && t1 > loin) { loin = t1; mieux = v; }
            }
            return mieux;
        }
    }
}
