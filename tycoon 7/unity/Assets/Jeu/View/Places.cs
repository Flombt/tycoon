// Où va chaque cadran au-dessus de la ville : même calcul que `dessiner` de js/view/overlay.js, sans rien dessiner. Overlay.cs dessine le résultat.
using System;
using System.Collections.Generic;

namespace ClesEnMain
{
    public struct Repere { public double x, y, z; }
    public sealed class Places
    {
        public struct Cadran { public double x, y, r, part; public string motif; }
        public struct Doute { public Client c; public double x, y; }
        public readonly List<Cadran> cadrans = new List<Cadran>(); public readonly List<Doute> doutes = new List<Doute>(); public readonly List<double[]> pastilles = new List<double[]>();
        public int perdus;
        readonly Dictionary<int, double[]> tenus = new Dictionary<int, double[]>(); readonly Dictionary<int, double> ecarts = new Dictionary<int, double>();
        CameraRig cam;

        bool Vu(double x, double y, double z, out double px, out double py) { cam.Ecran(x, y, z, out px, out py); return px > -50 && px < cam.w + 50 && py > -60 && py < cam.h + 60; }
        // Le plus petit écart à l'écran entre deux points d'une liste, en mètres : deux cadrans voisins ne se touchent jamais.
        double Ecart(int cle, Func<List<double[]>> points)
        {
            if (ecarts.TryGetValue(cle, out double d)) return d; d = 1e9; var q = new List<double[]>(); foreach (var p in points()) { cam.Ecran(p[0], p[1], p[2], out double u, out double v); q.Add(new[] { u, v }); }
            for (int i = 0; i < q.Count; i++) for (int j = 0; j < i; j++) d = Math.Min(d, Js.Hypot(q[i][0] - q[j][0], q[i][1] - q[j][1]) / cam.zoom);
            return ecarts[cle] = d;
        }
        // Un cadran se pousse de lui-même hors des boutons et des autres cadrans ; trop loin de son sujet, il ne dirait plus rien : on ne le montre pas.
        void Poser(double x, double y, double z, double k, double part, string motif)
        {
            if (!Vu(x, y, z, out double a, out double b)) return; var m = k > 3 ? cam.Placer(a, b, k * 1.1, k * 2.4) : null;
            if (m != null) cadrans.Add(new Cadran { x = m[0], y = m[1], r = k, part = part, motif = k > 7 ? motif : null }); else perdus++;
        }

        // `occupe` : ce que l'écran montre de plus à cette image, la flèche du premier achat et sa bulle.
        public void Calculer(Session s, CameraRig cam, double part, List<Repere> reperes, List<double[]> occupe)
        {
            this.cam = cam; var e = s.e; double t = e.tic + part; cam.places.Clear(); cadrans.Clear(); doutes.Clear(); pastilles.Clear(); perdus = 0; int avant = cam.boites.Count; if (occupe != null) cam.boites.AddRange(occupe);
            double r = Math.Max(10, Math.Min(17, cam.zoom * .95));
            // Hésitation : elle se touche, elle passe la première et ne change pas de place.
            foreach (var c in e.clients) if (c.ph == "doute")
            {
                var p = Site.lieux[c.lieu].unites[c.unite].porte; if (!Vu(p[0] + .2, 3.4, p[1] + .6, out double x, out double y)) continue;
                x = Math.Max(50, Math.Min(cam.w - 50, x)); y = Math.Max(118, Math.Min(cam.h - Math.Max(cam.vhaut, 80) - 50, y - 34)); double[] m = null; if (tenus.TryGetValue(c.id, out var v) && cam.Libre(x + v[0], y + v[1], 46)) m = new[] { x + v[0], y + v[1], 46 };
                if (m != null) cam.places.Add(m); else m = cam.Placer(x, y, 46, 240); if (m == null) cam.places.Add(m = new[] { x, y, 46 }); tenus[c.id] = new[] { m[0] - x, m[1] - y }; doutes.Add(new Doute { c = c, x = m[0], y = m[1] });
            }
            if (tenus.Count > doutes.Count + 20) foreach (int id in new List<int>(tenus.Keys)) if (!doutes.Exists(q => q.c.id == id)) tenus.Remove(id);
            for (int i = 0; i < e.lieux.Count; i++) if (e.lieux[i].fin != 0) { var c = Site.lieux[i].cadre; double h = i == 0 ? 6 : Math.Min(7, c[4]); Poser((c[0] + c[3]) / 2, h, (c[2] + c[5]) / 2, r * 1.35, s.Avancee(i, part), "chantier"); }
            if (e.parkingFin != 0) Poser(0, 3, 27, r * 1.35, s.Avancee(-1, part), "chantier");
            double bs = Ecart(-1, () => { var l = new List<double[]>(); for (int i = 0; i < 4; i++) l.Add(new[] { Session.bureauX[i], 3, 3 }); return l; }) * cam.zoom / 2.24;
            foreach (var c in e.clients)
            {
                double p = (t - c.depuis) / (c.jusqua - c.depuis);
                if (c.ph == "visite") { var U = Site.lieux[c.lieu].unites; var u = U[c.unite].cadran; Poser(u[0], u[1], u[2], Math.Min(r, Ecart(c.lieu, () => { var l = new List<double[]>(); foreach (var q in U) l.Add(q.cadran); return l; }) * cam.zoom / 2.24), p, "visite"); }
                else if (c.ph == "bureau")                         // entre la tête de l'employé et l'enseigne : il ne cache ni l'un ni l'autre
                {
                    cam.Ecran(c.x, 2.2, 2.1, out _, out double tete); cam.Ecran(c.x, 3.36, 1.22, out _, out double enseigne); double k = Math.Min(Math.Min(r * .8, bs), (tete - enseigne) / 2 - 1.5);
                    if (Vu(c.x, 3, 3, out double a, out _)) { var m = k > 3 ? cam.Placer(a, tete - k * 1.1 - 1, k * 1.1, k * 2.4) : null; if (m != null) cadrans.Add(new Cadran { x = m[0], y = m[1], r = k, part = p, motif = k > 7 ? "dossier" : null }); else perdus++; }
                }
                else if (c.ph == "signe") { int k = e.signatures.IndexOf(c.id), n = e.signatures.Count; Poser(11 + (k - (n - 1) / 2.0) * 2.3, e.lieux[1].niveau > 2 ? 9.6 : 6.6, 1, Math.Min(r * .85, 2.2 * cam.zoom / 2.24), p, "signe"); }
            }
            // Une amélioration est possible : une pastille verte, sans texte.
            if (reperes != null) foreach (var q in reperes) if (Vu(q.x, q.y, q.z, out double x, out double y)) { var m = cam.Placer(x, y, 15, 34); if (m != null) pastilles.Add(new[] { m[0], m[1], q.x }); }
            cam.boites.RemoveRange(avant, cam.boites.Count - avant);
        }
    }
}
