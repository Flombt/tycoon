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
            rates += Nouveaux(tailles);
            return rates;
        }
        // Épreuves 8 à 11 de tests/view.js : cadrans des bureaux, gestes et portières, agence, ouverture vide.
        static Session Complet(uint graine) { var s = Session.Complete(null); s.e.graine = graine; return s; }
        static int Nouveaux((int, int)[] tailles)
        {
            int rates = 0; void Vrai(bool ok, string m) { if (!ok) { rates++; Console.WriteLine("RATÉ  " + m); } }
            {
                int vus = 0, tetes = 0, noms = 0, vides = 0; var pl = new Places();
                foreach (var s in new[] { new Session(null, 5), Complet(11) }) foreach (var (w, h) in tailles) foreach (double z in new[] { .8, 1, 1.5 })
                {
                    var cam = new CameraRig(); cam.Taille(w, h); cam.quartiers = s.e.quartiers; cam.Rentrer(); cam.Aller(0, 3.5, z); cam.Poser(); cam.Calculer(); cam.boites = new List<double[]>();
                    for (int k = 0; k < 60; k++)
                    {
                        for (int i = 0; i < 20; i++) s.Pas(); var C = s.e.clients.ToList(); var P = C.Where(c => c.ph == "bureau").ToList(); s.e.clients.Clear(); s.e.clients.AddRange(P); pl.Calculer(s, cam, .5, null, null); s.e.clients.Clear(); s.e.clients.AddRange(C); var N = pl.cadrans.Where(c => c.motif != "chantier").ToList(); if (P.Count > 0 && N.Count == 0) vides++;
                        foreach (var n in N)
                        {
                            vus++; foreach (var c in P) { cam.Ecran(c.x, 1.85, 2.1, out double tx, out double ty); if (Js.Hypot(tx - n.x, ty - n.y) < n.r + cam.zoom * .2) tetes++; }
                            cam.Ecran(0, 3.42, 1.22, out double ex, out double ey); if (Math.Abs(n.x - ex) < 5.4 * cam.zoom && n.y - n.r < ey - Math.Abs(n.x - ex) * .18 - 1 && n.y + n.r > ey - 1.3 * cam.zoom) noms++;
                        }
                    }
                }
                Vrai(vus > 300 && tetes == 0 && noms == 0 && vides < vus * .1, $"bureaux : {tetes} têtes et {noms} enseignes sous un cadran, {vides} images sans cadran, sur {vus}"); Console.WriteLine($"  bureaux : {vus} cadrans, {tetes} sur un employé, {noms} sur l’enseigne, {vides} images sans cadran");
            }
            {
                (int debout, int figes, int pareils, int ouvert, int images) Un(bool reduit)
                {
                    var s = Complet(11); var r = new RenduMuet(); var v = new World(r) { reduit = reduit }; var cam = new CameraRig(); cam.Taille(486, 864); cam.quartiers = 4; cam.Rentrer(); cam.Aller(0, 3.5, 1); cam.Poser(); cam.Calculer(); int debout = 0, figes = 0, pareils = 0, ouvert = 0;
                    List<Instance> Gens() => r.lots.Where(m => m.nom.StartsWith("personne")).OrderBy(m => m.nom, StringComparer.Ordinal).SelectMany(m => m.lot).ToList();
                    for (int k = 0; k < 40; k++)
                    {
                        for (int i = 0; i < 60; i++) s.Pas(); for (int i = 0; i < 30; i++) v.Dessiner(s, cam, .1, .5);
                        v.Dessiner(s, cam, .03, .5); var avant = Gens(); if (r.lots.Any(m => m.nom == "portiere" && m.lot.Count > 0)) ouvert++; for (int i = 0; i < 10; i++) v.Dessiner(s, cam, .1, .5); var apres = Gens();
                        for (int i = 0; i < avant.Count && i < apres.Count; i++) { var a = avant[i]; var b = apres[i]; if (a.amp != 0 || a.pose != 0 || Js.Hypot(a.x - b.x, a.z - b.z) > .02) continue; debout++; if (a.bras == b.bras && Math.Abs(a.yaw - b.yaw) < .002) figes++; }
                        for (int i = 0; i < avant.Count; i++) for (int q = 0; q < i; q++) { var a = avant[i]; var b = avant[q]; if (a.amp == 0 && b.amp == 0 && a.pose == 0 && b.pose == 0 && Js.Hypot(a.x - b.x, a.z - b.z) < 1.1 && a.bras == b.bras) pareils++; }
                    }
                    return (debout, figes, pareils, ouvert, 40);
                }
                var n = Un(false); var c = Un(true); Vrai(n.debout > 200 && n.figes < n.debout * .02 && n.pareils < n.debout * .01, $"{n.figes} figés et {n.pareils} voisins identiques sur {n.debout}"); Vrai(c.figes > c.debout * .98, $"mouvements réduits : {c.debout - c.figes} bougent encore sur {c.debout}"); Vrai(n.ouvert > 2 && n.ouvert < n.images, $"portières ouvertes sur {n.ouvert} images de {n.images}");
                Console.WriteLine($"  gestes : {n.debout} personnes debout, {n.figes} figées, {n.pareils} voisines identiques ; mouvements réduits : {c.debout - c.figes} en mouvement ; portière ouverte sur {n.ouvert} images de {n.images}");
            }
            {
                // l'agence : un toit en volume dès le départ, un nom lisible, quelque chose de plus à chaque niveau
                var mesures = new List<(double pente, double large, int murs, int toits, int n)>();
                for (int niveau = 1; niveau <= 5; niveau++)
                {
                    var s = Session.Complete(null); s.e.lieux[0].niveau = niveau; var v = new World(new RenduMuet()); v.Adapter(s); var f = v.Biens().First(b => b.lieu == 0 && b.m.nom.StartsWith("agence")).m.forme; double pente = 0, x0 = 1e9, x1 = -1e9; var murs = new HashSet<string>(); var toits = new HashSet<string>();
                    for (int i = 0; i < f.i.Count; i += 3)
                    {
                        int a = f.i[i] * 16, b = f.i[i + 1] * 16, c = f.i[i + 2] * 16; double[] D(int p) => new[] { f.v[p] - f.v[a], f.v[p + 1] - f.v[a + 1], f.v[p + 2] - f.v[a + 2] }; var u = D(b); var w = D(c); double nx = u[1] * w[2] - u[2] * w[1], ny = u[2] * w[0] - u[0] * w[2], nz = u[0] * w[1] - u[1] * w[0], l = Math.Sqrt(nx * nx + ny * ny + nz * nz), y = Math.Abs(ny) / (l > 0 ? l : 1); string t = string.Join(",", f.v.Skip(a + 6).Take(4));
                        if (y > .25 && y < .97 && l > 1) { pente += l / 2; toits.Add(t); } if (y < .05 && l > 1) murs.Add(t); if (f.v[a + 9] == M.SIGNE) foreach (int p in new[] { a, b, c }) { x0 = Math.Min(x0, f.v[p]); x1 = Math.Max(x1, f.v[p]); }
                    }
                    mesures.Add((pente, x1 - x0, murs.Count, toits.Count, f.i.Count));
                }
                double nom = 1e9; foreach (var (w, h) in tailles) { var cam = new CameraRig(); cam.Taille(w, h); cam.Rentrer(); cam.Poser(); nom = Math.Min(nom, mesures[0].large * cam.zoom); }
                Vrai(mesures[0].pente > 60 && mesures[0].toits > 1, $"agence de départ : {mesures[0].pente:0} m² de toit en pente"); Vrai(nom >= 90, $"nom de l’agence : {nom:0} px de large"); Vrai(mesures.All(m => m.murs > 1), "un mur d’une seule teinte"); Vrai(Enumerable.Range(1, 4).All(i => mesures[i].n != mesures[i - 1].n), "un niveau de l’agence n’ajoute rien");
                Console.WriteLine($"  agence : {string.Join(" ; ", mesures.Select(m => $"{m.pente:0} m² en pente, {m.murs} teintes de murs"))} ; nom de {nom:0} px au moins à l’ouverture");
            }
            {
                double pire = 0; int vides = 0, n = 0;
                foreach (var (w, h) in tailles) for (uint g = 1; g <= 12; g++)
                {
                    var s = new Session(null, g * 7919); var cam = new CameraRig(); cam.Taille(w, h); cam.Rentrer(); cam.Poser(); cam.Calculer(); if (s.e.clients.Count == 0 && s.e.vehicules.Count == 0) vides++; n++; double t = 1e9;
                    for (int i = 1; i <= 300 && t > 1e8; i++) { s.Pas(); foreach (var v in s.e.vehicules) if (v.t == "client" && !double.IsNaN(v.x)) { bool tout = true; foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) foreach (double y in new[] { 0, 1.6 }) { cam.Ecran(v.x + a * 2.4, y, v.z + b, out double px, out double py); if (px < 0 || px > w || py < 58 || py > h - 78) tout = false; } if (tout) t = i / (double)Session.HZ; } } pire = Math.Max(pire, t);
                }
                Vrai(vides == n && pire < 5, $"ouverture : {n - vides} parties déjà occupées, première voiture à l’écran en {pire:0.0} s au pire"); Console.WriteLine($"  ouverture : {vides} parties vides sur {n}, première voiture entière à l’écran en {pire:0.0} s au pire");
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
