// Port de js/view/camera.js : où se pose la caméra et où se posent les cadrans. Sans UnityEngine.
using System;
using System.Collections.Generic;

namespace Trone
{
    public struct Cadre { public double x, y, w, h; public bool plein; }      // plein : une fiche, qui cache ce qui est dessous
    public struct Cadran { public double x, y, part, r; }

    // L'emprise d'un sujet : le rectangle d'écran, en mètres autour de son point au sol, qui contient tout, hauteur comprise.
    public sealed class Emprise
    {
        public double x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9;
        public Emprise Ajouter(double x, double y, double z, double m = 0)
        {
            double[] R = CameraRig.R, U = CameraRig.U; double sx = x * R[0] + z * R[2], sy = x * U[0] + y * U[1] + z * U[2];
            x0 = Math.Min(x0, sx - m); x1 = Math.Max(x1, sx + m); y0 = Math.Min(y0, sy - m); y1 = Math.Max(y1, sy + m); return this;
        }
    }

    public static class Cadrage
    {
        public const double HAUT = 66, BAS = 84;
        // Où se posent les cadrans d'un atelier : au-dessus de la machine, jamais devant ceux qui y travaillent. (le long du tapis, hauteur, vers le fond)
        public static (double u, double y, double w) Chantier(Facility spec, int n) => n == 0 ? (0, 6.6, 5) : spec.lane == "B" ? (0, 5, 2) : (0, 4.9, 10);      // l'atelier royal tourne le dos à la route : son cadran passe côté tapis
        public static (double u, double y, double w) Cycle(Facility spec, int n) => spec.hidden ? (0, 4.6 + n * 0.62, 5) : (0, 4 + n * 0.3, 9.9);
        public static Emprise Atelier(Facility spec, Frame frame, int n, bool travaux)
        {
            var b = new Emprise(); var v = Models.Atelier(spec, Math.Max(1, n)).v; double c = frame.oz, s = frame.ox; void Pose(double u, double y, double w, double m) { var q = frame.World(u, w); b.Ajouter(q.x - frame.x, y, q.z - frame.z, m); }
            for (int k = 0; k < v.Count; k += 10) b.Ajouter(v[k] * c + v[k + 2] * s, v[k + 1], -v[k] * s + v[k + 2] * c);
            if (spec.batch) { var q = Cycle(spec, n); Pose(q.u, q.y, q.w, 1); }                       // le cadran, au plus haut
            if (travaux) { var q = Chantier(spec, n); Pose(q.u, q.y, q.w, 1.2); }
            if (spec.role == "gate") foreach (double x in new[] { 3.4, 13 }) foreach (double z in new[] { 0, 7.6 }) foreach (double y in new[] { 0, 1.8 }) b.Ajouter(x - frame.x, y, z - frame.z);      // le stock et ses porteurs
            return b;
        }
        public static Emprise Quai(int portes)      // les portes ouvertes, un camion devant chacune
        {
            var b = new Emprise(); var l = Yard.Bays; foreach (double x in new[] { l[portes - 1] - 1.9, l[0] + 1.9 }) foreach (double z in new[] { -8.8, 0.4 }) foreach (double y in new[] { 0, 3.4 }) b.Ajouter(x, y, z); return b;
        }
        // Tout le sujet entre les compteurs et la fiche, le plus grand possible.
        public static (double x, double z, double ppm) Cadrer(Emprise b, double ox, double oz, double haut, double w, double H, double @base)
        {
            double a = HAUT + 4, z = haut - 8, ppm = Js.Clamp(Math.Min((z - a) / (b.y1 - b.y0), (w - 16) / (b.x1 - b.x0)), @base * 0.45, @base * 1.25); var m = CameraRig.VersSol((b.x0 + b.x1) / 2, (b.y0 + b.y1) / 2); var d = CameraRig.VersSol(0, (H / 2 - (a + z) / 2) / ppm);
            return (ox + m.x - d.x, oz + m.z - d.z, ppm);
        }
        // Un cadran reste entier à l'écran, hors des compteurs, des boutons et des autres cadrans. Le premier arrivé garde sa place.
        public static List<Cadran> Placer(List<Cadran> l, double w, double H, List<Cadre> obstacles)
        {
            var res = new List<Cadran>();
            foreach (var c in l)
            {
                double r = c.r; if (c.x < -r || c.x > w + r || c.y < 0 || c.y > H - BAS + r || obstacles.Exists(o => o.plein && c.x > o.x && c.x < o.x + o.w && c.y > o.y && c.y < o.y + o.h)) continue;
                (double, double) Dans(double x, double y) => (Js.Clamp(x, r + 4, w - r - 4), Js.Clamp(y, HAUT + r, H - BAS - r));
                Cadre? Gene(double x, double y)
                {
                    foreach (var o in obstacles) if (x + r > o.x && x - r < o.x + o.w && y + r > o.y && y - r < o.y + o.h) return o;
                    foreach (var p in res) if (Js.Hypot(x - p.x, y - p.y) < r + p.r + 2) return new Cadre { x = p.x - p.r, y = p.y - p.r, w = p.r * 2, h = p.r * 2 };
                    return null;
                }
                var (cx, cy) = Dans(c.x, c.y); var g = Gene(cx, cy);
                if (g != null)
                {
                    var essais = new List<(double x, double y)>(); var q = new List<(double a, double b, Cadre g)> { (cx, cy, g.Value) };
                    for (int tour = 0; tour < 3 && essais.Count == 0; tour++)
                    {
                        var suite = new List<(double, double, Cadre)>();
                        foreach (var (a, b, o) in q) foreach (var (u, v) in new[] { (a, o.y - r - 3), (o.x - r - 3, b), (o.x + o.w + r + 3, b), (a, o.y + o.h + r + 3) }) { var n = Dans(u, v); var e = Gene(n.Item1, n.Item2); if (e != null) suite.Add((n.Item1, n.Item2, e.Value)); else essais.Add(n); }
                        q = suite;
                    }
                    if (essais.Count == 0) continue; var mieux = essais[0]; double D((double x, double y) p) => Js.Hypot(p.x - c.x, p.y - c.y); foreach (var p in essais) if (D(p) < D(mieux)) mieux = p; (cx, cy) = mieux;
                }
                res.Add(new Cadran { x = cx, y = cy, part = c.part, r = r });
            }
            return res;
        }
    }
}
