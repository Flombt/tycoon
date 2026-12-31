// La caméra de js/view/world.js : une vue inclinée sans perspective, en pixels logiques (ceux du web). Sans UnityEngine.
using System;

namespace Trone
{
    public sealed class CameraRig
    {
        const double PITCH = 46 * Math.PI / 180, YAW = -11.5 * Math.PI / 180;
        static readonly double sa = Math.Sin(YAW), ca = Math.Cos(YAW), sp = Math.Sin(PITCH), cp = Math.Cos(PITCH);
        // Axes de l'écran : droite, haut, vers le fond.
        public static readonly double[] R = { ca, 0, -sa }, U = { sa * sp, cp, ca * sp }, F = { sa * cp, -sp, ca * cp };

        public const double X0 = 0, Z0 = 9.5;      // centre de la vue de départ : tout ce qui est ouvert y tient
        public double x = X0, z = Z0, ppm = 18, tx = X0, tz = Z0, tp = 18;      // centre visé et pixels par mètre ; t : où elle va
        public double w = 1, H = 1, dpr = 1, @base;
        public bool moved;
        public int suivi, zones = 1;

        public void Taille(double w, double h, double dpr)
        {
            this.w = w; H = h; this.dpr = dpr;
            double b = Js.Clamp(Math.Min(w / 31.5, h / 42), 10, 26);
            if (@base == 0) ppm = tp = b; else if (@base != b) tp = ppm *= b / @base;
            @base = b;
        }
        public (double x, double y) Ecran(double px, double y, double pz)
        {
            double dx = px - x, dz = pz - z;
            return (w / 2 + (dx * R[0] + dz * R[2]) * ppm, H / 2 - (dx * U[0] + y * U[1] + dz * U[2]) * ppm);
        }
        public static Pt VersSol(double a, double b) { double y = b / sp; return new Pt(a * ca + y * sa, -a * sa + y * ca); }      // décalage d'écran en mètres → sol
        public Pt Sol(double px, double py, double y = 0) { var q = VersSol((px - w / 2) / ppm, (H / 2 - py) / ppm - y * cp); return new Pt(x + q.x, z + q.z); }

        double X1 => zones > 2 ? 36 : 13;
        double Z1 => zones == 1 ? 31 : zones == 2 ? 53 : 58;
        void Borner(double nx, double nz) { x = tx = Js.Clamp(nx, -13, X1); z = tz = Js.Clamp(nz, -12, Z1); moved = true; }
        public void Glisser(double dx, double dy) { var q = VersSol(-dx / ppm, dy / ppm); Borner(x + q.x, z + q.z); suivi = 0; }
        public void Zoomer(double k) => Zoomer(k, w / 2, H / 2);
        public void Zoomer(double k, double px, double py)
        {
            var a = Sol(px, py); ppm = tp = Js.Clamp(ppm * k, @base * 0.42, @base * 2.6);
            var q = Sol(px, py); Borner(x + a.x - q.x, z + a.z - q.z);
        }
        public void Viser(double px, double pz, double py, double p) { var o = VersSol(0, (H / 2 - py) / p); tx = px - o.x; tz = pz - o.z; tp = p; }
        public void Cadrer(Emprise b, double ox, double oz, double haut) => (tx, tz, tp) = Cadrage.Cadrer(b, ox, oz, haut, w, H, @base);
        public void Recentrer() { Viser(X0, Z0, H / 2, @base); moved = false; suivi = 0; }
        public void Avancer(double k) { x += (tx - x) * k; z += (tz - z) * k; ppm += (tp - ppm) * k; }
        public bool Vu(double px, double pz, double m = 3)
        {
            double dx = px - x, dz = pz - z;
            return Math.Abs(dx * R[0] + dz * R[2]) < w / 2 / ppm + m && Math.Abs(dx * U[0] + dz * U[2]) < H / 2 / ppm + m * 1.6;
        }
    }
}
