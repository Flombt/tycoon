// Compose la ville sans la dessiner et en tire une empreinte, à comparer à celle du web (Tests/ville.js).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace ClesEnMain.Tests
{
    sealed class RenduMuet : Rendu
    {
        protected override void Charger(Maillage m) { } protected override void Liberer(Maillage m) { } public override void Texte(string nom, string couleur) { } public override void Finir(CameraRig cam, Lumiere lum) { }
    }
    static class WorldTest
    {
        static uint Empreinte(ReadOnlySpan<byte> o) { uint h = 2166136261; foreach (byte b in o) h = (h ^ b) * 16777619; return h; }
        static void Jouer(Session s, int sec) { for (int i = 0; i < sec * Session.HZ; i++) s.Pas(); }
        static void Image(string nom, Session s, World v, RenduMuet r, CameraRig cam)
        {
            for (int k = 0; k < 6; k++) { s.Pas(); cam.Avancer(1 / 30.0, true); v.Dessiner(s, cam, 1 / 30.0, .5); }
            Console.WriteLine("# " + nom + " sol " + r.maillages["sol"].forme.n + " " + ModelsTest.Empreinte(r.maillages["sol"].forme) + " vue " + string.Join(" ", cam.vp.Take(3).Select(x => Js.Nombre((float)x))));
            foreach (var m in r.lots.Where(m => m.lot.Count > 0 && m.nom != "sol").OrderBy(m => m.nom, StringComparer.Ordinal)) Console.WriteLine(m.nom + " " + m.lot.Count + " " + Empreinte(MemoryMarshal.AsBytes<Instance>(m.lot.ToArray())));
            Console.WriteLine("halos " + r.halos.Count + " " + Empreinte(MemoryMarshal.AsBytes<Halo>(r.halos.ToArray())));
            Console.WriteLine("volumes " + string.Join(" ", v.volumes.Select(q => q.lieu + ":" + string.Join(",", q.cadre.Select(Js.Nombre)))));
            Console.WriteLine("lumiere " + string.Join(" ", v.lum.soleil.Concat(v.lum.lumiere).Concat(v.lum.ciel).Concat(v.lum.sol).Concat(v.lum.fond).Concat(v.lum.feuille).Append(v.lum.nuit).Select(x => Js.Nombre((float)x))));
        }
        // Ce qui n'existe que dans la version Unity : le sens de la vue, la campagne, les parcelles en attente.
        public static int Vue()
        {
            int rates = 0; void Vrai(bool ok, string m) { if (!ok) { rates++; Console.WriteLine("RATÉ  " + m); } }
            var cam = new CameraRig(); cam.Taille(486, 864);
            double Sens() { cam.Calculer(); cam.Ecran(0, 0, 0, out double x, out double y); cam.Ecran(0, 0, -20, out double x2, out double y2); return (x2 - x) / (y - y2) * 100; }
            cam.Rentrer(); cam.Poser(); double a = Sens(); cam.Zoomer(.01, 243, 400); double b = Sens(); cam.Rentrer(); cam.Poser(); double c = Sens(); Vrai(Math.Abs(a - 28.3) < .2 && Math.Abs(a - b) + Math.Abs(b - c) < 1e-6, $"orientation {a:0.0} {b:0.0} {c:0.0}"); Console.WriteLine($"  profondeur : {a:0.0} pixels à droite pour 100 de montée, à l'ouverture, au dézoom et au recentrage");
            rates += Ecrans();
            foreach (var (nom, f) in World.campagne) { var m = f(); Vrai(m.n > 0 && m.v.All(double.IsFinite), nom + " : valeur absente"); Vrai(m.i.All(i => i >= 0 && i < m.n), nom + " : indice hors du maillage"); }
            for (int q = 1; q <= 4; q++) foreach (bool plein in new[] { false, true })
            {
                var s = plein ? Session.Complete(null) : new Session(); s.e.quartiers = Math.Max(q, plein ? 4 : 1); var r = new RenduMuet(); var v = new World(r); var g = new CameraRig(); g.Taille(486, 864); g.quartiers = s.e.quartiers; g.Rentrer(); g.Poser(); v.Dessiner(s, g, .03, .5);
                // aucun objet du décor sur la chaussée ni sur le chemin d'une porte
                int sur = 0; string qui = ""; foreach (var (nom, x, z) in v.Decors()) if (v.SurRoute(x, z) && nom != "barriere") { sur++; qui = nom + " " + x.ToString("0") + "," + z.ToString("0"); }
                Vrai(sur == 0, $"quartier {q} : {sur} objets sur la route, dont {qui}");
                // aucune grande zone nue : chaque carré de 16 m que la caméra peut montrer porte quelque chose
                var plan = v.Decors().ToList(); int nus = 0, tous = 0; for (double x = -190; x < 170; x += 16) for (double z = -200; z < 150; z += 16) { if (v.Occupee(s.e, x + 8, z + 8)) continue; tous++; if (!plan.Any(p => p.x > x - 2 && p.x < x + 18 && p.z > z - 2 && p.z < z + 18 || p.nom.StartsWith("champ-") && Math.Abs(p.x - x - 8) < 12 && Math.Abs(p.z - z - 8) < 10)) nus++; }
                Vrai(nus == 0, $"quartier {q} : {nus} carrés nus sur {tous}"); if (!plein || q == 4) Console.WriteLine($"  {(plein ? "ville complète" : "quartiers ouverts : " + q)} : {plan.Count} objets, {plan.Select(p => p.nom).Distinct().Count()} sortes, {nus} carrés nus sur {tous}");
            }
            Console.WriteLine(rates == 0 ? "OK : vue et campagne" : rates + " ratée(s)"); return rates == 0 ? 0 : 1;
        }
        // Mêmes contrôles que tests/view.js, avec le lacet de la version Unity : fiches, première vue, cadrans.
        static int Ecrans()
        {
            int rates = 0; void Vrai(bool ok, string m) { if (!ok) { rates++; Console.WriteLine("RATÉ  " + m); } } var tailles = new[] { (486, 864), (390, 844), (360, 640), (1280, 800) };
            double[] Bornes(World v, CameraRig cam, Func<int, string, bool> garde)
            {
                double u0 = 1e9, v0 = 1e9, u1 = -1e9, v1 = -1e9; foreach (var (lieu, m, f) in v.Biens()) if (garde(lieu, m.nom)) { double co = Math.Cos(f.yaw), si = Math.Sin(f.yaw); for (int i = 0; i < m.forme.v.Count; i += 16) { double a = m.forme.v[i] * f.ex, b = m.forme.v[i + 1] * f.ey, c = m.forme.v[i + 2] * f.ez; cam.Ecran(f.x + a * co + c * si, f.y + b, f.z - a * si + c * co, out double px, out double py); u0 = Math.Min(u0, px); u1 = Math.Max(u1, px); v0 = Math.Min(v0, py); v1 = Math.Max(v1, py); } }
                return new[] { u0, v0, u1, v1 };
            }
            double pire = 1e9; string qui = "";
            for (int i = 0; i < Site.lieux.Length; i++) for (int n = 1; n <= Site.lieux[i].niveaux.Length; n++) foreach (bool fin in new[] { false, true })
            {
                var l = Site.lieux[i]; if (fin && n == l.niveaux.Length) continue; var s = Session.Complete(null); var q = s.e.lieux[i]; q.niveau = n; if (fin) { q.fin = s.e.tic + 300; q.debut = s.e.tic; } if (l.niveaux[0].places > 0) while (s.e.unites[i].Count > l.niveaux[n - 1].places) s.e.unites[i].RemoveAt(s.e.unites[i].Count - 1);
                var v = new World(new RenduMuet()); v.Adapter(s);
                foreach (var (w, h) in tailles) foreach (double part in new[] { Math.Min(.7, 330.0 / h), Math.Min(.7, 450.0 / h) }) { var cam = new CameraRig(); cam.Taille(w, h); cam.quartiers = 4; cam.vhaut = h * part; cam.Viser(v.Cadre(s, i)); cam.Poser(); cam.haut = cam.vhaut; cam.Calculer(); var b = Bornes(v, cam, (k, nom) => k == i); double m = new[] { b[0], b[1] - 58, w - b[2], h - cam.vhaut - 26 - b[3] }.Min(); if (m < pire) { pire = m; qui = $"{l.id} {n}{(fin ? " en travaux" : "")} à {w}×{h}"; } }
            }
            Vrai(pire >= 0, $"un lieu dépasse de {-pire:0} px : {qui}"); Console.WriteLine($"  fiche : au pire {pire:0} px de marge ({qui})");
            foreach (var (w, h) in tailles)
            {
                var s = new Session(); var v = new World(new RenduMuet()); v.Adapter(s); var cam = new CameraRig(); cam.Taille(w, h); cam.Rentrer(); cam.Poser(); cam.Calculer(); var b = Bornes(v, cam, (k, nom) => k >= 0 && s.e.lieux[k].niveau > 0 && !nom.StartsWith("poteau")); Layout.Lot(1, out _, out _, out double en, out double so);
                foreach (var (x, z) in new[] { (en - 1.5, 22.0), (so + 1.5, 22.0), (en - 1.5, 35.0), (so + 1.5, 35.0) }) { cam.Ecran(x, 0, z, out double px, out double py); b[0] = Math.Min(b[0], px); b[2] = Math.Max(b[2], px); b[3] = Math.Max(b[3], py); }
                Vrai(b[0] >= 0 && b[2] <= w && b[1] >= 58 && b[3] <= h - 78, $"départ à {w}×{h} : {string.Join(" ", b.Select(x => x.ToString("0")))}"); Vrai(cam.zoom >= (w == 360 ? 8.3 : 9), $"personnages trop petits à {w}×{h} : {cam.zoom:0.0}"); Console.WriteLine($"  départ à {w}×{h} : {cam.zoom:0.0} px par mètre, de {b[1]:0} à {b[3]:0}");
            }
            {
                var s = Session.Complete(null); Jouer(s, 60); var pl = new Places(); int vus = 0, mal = 0, perdus = 0;
                foreach (var (w, h) in tailles) foreach (var (cx, cz, z) in new (double, double, double)[] { (0, 3.5, 1), (0, 0, .62), (40, -16, .62), (-52, -18, .62), (14, -66, .62), (0, -20, .34), (-42, 0, 1.3), (42, -70, .8) })
                {
                    var cam = new CameraRig(); cam.Taille(w, h); cam.quartiers = 4; cam.Aller(cx, cz, z); cam.Poser(); cam.Calculer(); cam.boites = new List<double[]> { new double[] { w - 230, 12, w - 14, 58 }, new double[] { 14, h - 78, w - 14, h - 14 }, new double[] { 14, h - 148, 200, h - 90 }, new double[] { w - 64, h - 140, w - 14, h - 90 } };
                    for (int k = 0; k < 40; k++) { for (int i = 0; i < 9; i++) s.Pas(); pl.Calculer(s, cam, .5, new List<Repere> { new Repere { x = 0, y = 5, z = 0 }, new Repere { x = 1, y = 5, z = 0 } }, null); perdus += pl.perdus; var L = cam.places; vus += L.Count; for (int a = 0; a < L.Count; a++) { if (L[a][0] < L[a][2] || L[a][0] > w - L[a][2] || L[a][1] < L[a][2] || L[a][1] > h - L[a][2] || cam.boites.Any(b => L[a][0] + L[a][2] > b[0] + .01 && L[a][0] - L[a][2] < b[2] - .01 && L[a][1] + L[a][2] > b[1] + .01 && L[a][1] - L[a][2] < b[3] - .01)) mal++; for (int b = 0; b < a; b++) if (Js.Hypot(L[a][0] - L[b][0], L[a][1] - L[b][1]) < L[a][2] + L[b][2] - .01) mal++; } }
                }
                Vrai(vus > 1000 && mal == 0, $"cadrans : {mal} recouvrements sur {vus}"); Console.WriteLine($"  cadrans : {vus} posés, {mal} recouvrement, {perdus} sans place");
            }
            return rates;
        }
        public static int Ecrire()
        {
            foreach (var (nom, complet) in new[] { ("depart", false), ("complet", true) })
            {
                var s = complet ? Session.Complete(null) : new Session(); var r = new RenduMuet(); var v = new World(r, true); var cam = new CameraRig(true); cam.Taille(486, 864); cam.quartiers = s.e.quartiers; cam.Rentrer(); cam.Poser();
                Image(nom, s, v, r, cam); Jouer(s, 60); Image(nom + " 60 s", s, v, r, cam); cam.Aller(-20, -20, .4); v.heure = .8; Jouer(s, 40); Image(nom + " nuit", s, v, r, cam);
                if (!complet) { s.e.pieces = 1e7; foreach (int i in new[] { 0, 1, 2, 3 }) { var d = s.Deviser("niveau", i); if (d.refus == null || d.refus == "") s.Acheter(d); } Image("chantiers", s, v, r, cam); }
                string Ar(IEnumerable<double> a) => string.Join(" ", a.Select(x => Js.Nombre((float)x))); var pl = new Places();
                foreach (var (w, h) in new[] { (486, 864), (360, 640), (1280, 800) })
                {
                    var c = new CameraRig(true); c.Taille(w, h); c.quartiers = 4; Console.WriteLine("ouverture " + Ar(new[] { c.accueilX, c.accueilZ, c.ouverture })); c.vhaut = h * .5;
                    for (int i = -1; i < s.e.lieux.Count; i++) { c.Viser(v.Cadre(s, i)); Console.WriteLine("fiche " + i + " " + Ar(new[] { c.vx, c.vz, c.vzoom }.Concat(v.Cadre(s, i)))); }
                    c.vhaut = 0; c.Rentrer(); for (int k = 0; k < 6; k++) { c.Poser(); c.Calculer(); Jouer(s, 3); c.boites = new List<double[]> { new double[] { w - 230, 12, w - 14, 58 }, new double[] { 0, h - 78, w, h } }; List<double[]> occupe = null; if (k % 2 == 1) { c.Ecran(-1, 5, 0, out double gx, out double gy); occupe = new List<double[]> { new[] { gx - 19, gy - 52, gx + 19, gy + 4 } }; } pl.Calculer(s, c, .5, new List<Repere> { new Repere { x = 0, y = 5, z = 0 }, new Repere { x = 1, y = 5, z = 0 } }, occupe); Console.WriteLine("cadrans " + pl.perdus + " " + Ar(c.places.SelectMany(q => q))); }
                }
                s.e.ville = 3; Jouer(s, 60); v.heure = .6; Image(nom + " autre saison", s, v, r, cam);
            }
            return 0;
        }
    }
}
