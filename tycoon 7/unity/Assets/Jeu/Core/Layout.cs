// Trajets : trottoirs pour les piétons, voies orientées pour les véhicules. Port de js/core/layout.js.
using System;
using System.Collections.Generic;
using System.Linq;

namespace ClesEnMain
{
    public struct Lieudit { public double x, z, dx, dz; }     // position et direction rendues par Situer

    public static class Layout
    {
        const double A = Site.A, B = Site.B, C = Site.C, D = Site.D, Z0 = Site.Z0, S1 = Site.S1, S2 = Site.S2, TR = Site.TROTTOIR, POCHE = Site.POCHE;

        // ------------------------------------------------------------------ lignes
        public static double Longueur(Trajet t)
        {
            if (t.mesure) return t.l;
            var p = t.p; double l = 0;
            for (int i = 2; i < p.Length; i += 2) l += Js.Hypot(p[i] - p[i - 2], p[i + 1] - p[i - 1]);
            t.l = l; t.mesure = true;
            return l;
        }
        // Position et direction à une distance donnée.
        public static void Situer(Trajet t, double s, out Lieudit o)
        {
            var p = t.p; int n = p.Length, i = 2; double bas = 0;
            if (t.k != 0 && s >= t.kb) { i = t.k; bas = t.kb; }
            for (; i < n; i += 2)
            {
                double dx = p[i] - p[i - 2], dz = p[i + 1] - p[i - 1], l = Math.Sqrt(dx * dx + dz * dz);
                if (l < 1e-6) continue;
                if (s - bas <= l || i == n - 2)
                {
                    double u = Math.Max(0, Math.Min(1, (s - bas) / l));
                    o.x = p[i - 2] + dx * u; o.z = p[i - 1] + dz * u; o.dx = dx / l; o.dz = dz / l;
                    t.k = i; t.kb = bas;
                    return;
                }
                bas += l;
            }
            o.x = p[0]; o.z = p[1]; o.dx = 0; o.dz = 1;
        }
        public static Trajet Net(List<double> p)                  // retire les points confondus
        {
            var r = new List<double>(p.Count) { p[0], p[1] };
            for (int i = 2; i < p.Count; i += 2)
                if (Js.Hypot(p[i] - r[r.Count - 2], p[i + 1] - r[r.Count - 1]) > .03) { r.Add(Js.Fixe(p[i], 2)); r.Add(Js.Fixe(p[i + 1], 2)); }
            if (r.Count < 4) { r.Add(r[0]); r.Add(r[1] + .01); }
            return new Trajet(r);
        }
        public static List<double> Suite(params double[] p) => new List<double>(p);
        // Ajoute un trajet au bout d'un autre ; `saut` retire ses premiers nombres.
        public static List<double> Puis(this List<double> r, IList<double> p, int saut = 0) { for (int i = saut; i < p.Count; i++) r.Add(p[i]); return r; }

        // ------------------------------------------------------------------ piétons
        struct Lien { public int v; public double l; public int q; }
        sealed class Noeud { public double x, z; public readonly List<Lien> liens = new List<Lien>(); }
        public sealed class Bande { public double x0, z0, x1, z1; public int q; public bool passage; public List<double[]> points; }
        static readonly List<Noeud> noeuds = new List<Noeud>();
        static readonly Dictionary<string, int> cle = new Dictionary<string, int>();
        static string Dixieme(double x) => (x < 0 ? "-" : "") + (long)Math.Round(Math.Abs(Js.Fixe(x, 1)) * 10);
        static int Point(double x, double z)
        {
            string k = Dixieme(x) + "/" + Dixieme(z);
            if (!cle.TryGetValue(k, out int i)) { i = noeuds.Count; cle[k] = i; noeuds.Add(new Noeud { x = x, z = z }); }
            return i;
        }
        // Une bande droite de trottoir. Les accès des bâtiments s'y raccordent ensuite.
        public static readonly List<Bande> bandes = new List<Bande>();
        static void Trottoir(double x0, double z0, double x1, double z1, int q, bool passage = false) =>
            bandes.Add(new Bande { x0 = x0, z0 = z0, x1 = x1, z1 = z1, q = q, passage = passage, points = new List<double[]> { new[] { x0, z0 }, new[] { x1, z1 } } });

        public const double nord = Z0 - 7.2, sud = Z0 + 5.6;      // trottoirs du boulevard

        static double[] Raccorder(double x, double z)
        {
            Bande mieux = null; double dist = .3;
            foreach (var b in bandes)
            {
                double lx = b.x1 - b.x0, lz = b.z1 - b.z0, l2 = lx * lx + lz * lz;
                double t = Math.Max(0, Math.Min(1, ((x - b.x0) * lx + (z - b.z0) * lz) / l2));
                double d = Js.Hypot(b.x0 + lx * t - x, b.z0 + lz * t - z);
                if (d < dist) { dist = d; mieux = b; }
            }
            if (mieux == null) throw new InvalidOperationException("Accès hors trottoir " + x + " " + z);
            mieux.points.Add(new[] { x, z });
            return new[] { x, z };
        }
        public static class PORTES { public static double[] agence, agenceSortie, agencePorte, notaire, notaireSortie, garage, car, traversee; }

        static Layout()
        {
            // tour de l'îlot central, puis façades des îlots voisins, quartier par quartier
            Trottoir(A - TR, nord, A + TR, nord, 0, true); Trottoir(A + TR, nord, B - TR, nord, 0); Trottoir(B - TR, nord, B + TR, nord, 0, true);
            Trottoir(-56, nord, A - TR, nord, 0); Trottoir(B + TR, nord, 55.6, nord, 1);
            Trottoir(A + TR, nord, A + TR, S1 + TR, 0); Trottoir(B - TR, nord, B - TR, S1 + TR, 0);
            Trottoir(A + TR, S1 + TR, B - TR, S1 + TR, 0);
            Trottoir(A - TR, nord, A - TR, S1 + TR, 0); Trottoir(A - TR, S1 + TR, A + TR, S1 + TR, 0, true);
            Trottoir(A + TR, S1 + TR, A + TR, S1 - TR, 0, true); Trottoir(B - TR, S1 + TR, B - TR, S1 - TR, 0, true);
            Trottoir(A + TR, S1 - TR, B - TR, S1 - TR, 0);
            Trottoir(0, nord, 0, sud, 0, true);
            // le passage entre l'agence et le notaire, puis la traversée vers la rue des Tilleuls
            Trottoir(6.2, nord, 6.2, S1 + TR, 0); Trottoir(6.2, S1 + TR, 6.2, S1 - TR, 0, true);
            // Les Jardins
            Trottoir(B + TR, nord, B + TR, S1 + TR, 1); Trottoir(B - TR, S1 + TR, B + TR, S1 + TR, 1, true); Trottoir(B + TR, S1 + TR, D - TR, S1 + TR, 1);
            Trottoir(B - TR, S1 - TR, B + TR, S1 - TR, 1, true); Trottoir(B + TR, S1 - TR, D - TR, S1 - TR, 1); Trottoir(B + TR, S1 + TR, B + TR, S1 - TR, 1, true);
            Trottoir(D - TR, nord, D - TR, S1 + TR, 1); Trottoir(D - TR, S1 + TR, D - TR, S1 - TR, 1, true);
            Trottoir(B + TR, -7, D - TR, -7, 1);
            // Le Lac
            Trottoir(A - TR, S1 - TR, A + TR, S1 - TR, 2, true); Trottoir(A - TR, S1 + TR, A - TR, S1 - TR, 2, true);
            Trottoir(C + TR, S1 - TR, A - TR, S1 - TR, 2); Trottoir(C + TR, S1 + TR, A - TR, S1 + TR, 2); Trottoir(C + TR, S1 + TR, C + TR, S1 - TR, 2, true);
            Trottoir(C + TR, nord, C + TR, S1 + TR, 2); Trottoir(C - TR, nord, C + TR, nord, 2, true); Trottoir(C - TR, S1 + TR, C + TR, S1 + TR, 2, true);
            Trottoir(C - TR, nord, C - TR, -31, 2);
            Trottoir(C + TR, S1 - TR, C + TR, -40.8, 2); Trottoir(C + TR, -40.8, A - TR, -40.8, 2); Trottoir(A - TR, S1 - TR, A - TR, -40.8, 2);
            // Les Hauteurs
            Trottoir(A + TR, S1 - TR, A + TR, S2 + TR, 3); Trottoir(B - TR, S1 - TR, B - TR, S2 + TR, 3); Trottoir(A + TR, S2 + TR, B - TR, S2 + TR, 3);
            Trottoir(A + TR, S2 + TR, A + TR, S2 - TR, 3, true); Trottoir(B - TR, S2 + TR, B - TR, S2 - TR, 3, true); Trottoir(A + TR, S2 - TR, B - TR, S2 - TR, 3);
            Trottoir(B - TR, S2 - TR, B + TR, S2 - TR, 3, true); Trottoir(B + TR, S2 - TR, D - TR, S2 - TR, 3);
            Trottoir(B + TR, S1 - TR, B + TR, S2 + TR, 3); Trottoir(B - TR, S2 + TR, B + TR, S2 + TR, 3, true); Trottoir(B + TR, S2 + TR, B + TR, S2 - TR, 3, true);

            PORTES.agence = Raccorder(3.4, nord); PORTES.agenceSortie = Raccorder(6.2, 4.75); PORTES.agencePorte = Raccorder(6.2, -1); PORTES.notaire = Raccorder(11, nord);
            PORTES.notaireSortie = Raccorder(8.6, nord); PORTES.garage = Raccorder(A + TR, -8); PORTES.car = Raccorder(-10, nord); PORTES.traversee = Raccorder(0, sud);
            foreach (var l in Site.lieux) foreach (var u in l.unites) Raccorder(u.trottoir[0], u.trottoir[1]);
            foreach (var l in Site.lieux) foreach (var q in l.quais)
            {
                // du bord de la voiture vers le trottoir le plus proche
                q.pied = q.cap == 'o' ? new[] { q.x, S1 - POCHE == q.z ? S1 - TR : S2 - TR } : new[] { q.cap == 's' ? q.x - 2.1 : q.x + 2.1, q.z };
                Raccorder(q.pied[0], q.pied[1]);
            }
            // Deux trottoirs qui se touchent partagent un point.
            foreach (var h in bandes) if (h.z0 == h.z1) foreach (var v in bandes) if (v.x0 == v.x1)
            {
                if (v.x0 < Math.Min(h.x0, h.x1) - .01 || v.x0 > Math.Max(h.x0, h.x1) + .01 || h.z0 < Math.Min(v.z0, v.z1) - .01 || h.z0 > Math.Max(v.z0, v.z1) + .01) continue;
                h.points.Add(new[] { v.x0, h.z0 }); v.points.Add(new[] { v.x0, h.z0 });
            }
            foreach (var b in bandes)
            {
                int axe = Math.Abs(b.x1 - b.x0) > Math.Abs(b.z1 - b.z0) ? 0 : 1;
                b.points = b.points.OrderBy(p => p[axe]).ToList();          // tri stable, comme Array.sort
                for (int i = 1; i < b.points.Count; i++)
                {
                    int a = Point(b.points[i - 1][0], b.points[i - 1][1]), c = Point(b.points[i][0], b.points[i][1]);
                    if (a == c) continue;
                    double l = Js.Hypot(noeuds[a].x - noeuds[c].x, noeuds[a].z - noeuds[c].z);
                    noeuds[a].liens.Add(new Lien { v = c, l = l, q = b.q }); noeuds[c].liens.Add(new Lien { v = a, l = l, q = b.q });
                }
            }
        }

        static readonly Dictionary<long, double[]> memoire = new Dictionary<long, double[]>();
        // Plus court chemin sur les trottoirs ouverts (q = nombre de quartiers ouverts). Le tableau rendu est partagé : ne pas le modifier.
        public static double[] Pieton(double[] de, double[] vers, int q)
        {
            int a = Point(de[0], de[1]), b = Point(vers[0], vers[1]);
            long k = ((long)a << 32) | ((long)b << 8) | (long)q;
            if (memoire.TryGetValue(k, out var vuDeja)) return vuDeja;
            int n = noeuds.Count;
            var dist = new double[n]; var prec = new int[n]; var vu = new bool[n];
            for (int i = 0; i < n; i++) { dist[i] = double.PositiveInfinity; prec[i] = -1; }
            dist[a] = 0;
            for (;;)
            {
                int u = -1; double m = double.PositiveInfinity;
                for (int i = 0; i < n; i++) if (!vu[i] && dist[i] < m) { m = dist[i]; u = i; }
                if (u < 0 || u == b) break;
                vu[u] = true;
                foreach (var e in noeuds[u].liens) if (e.q < q && dist[u] + e.l < dist[e.v]) { dist[e.v] = dist[u] + e.l; prec[e.v] = u; }
            }
            if (double.IsPositiveInfinity(dist[b])) return null;
            var pas = new List<int>();
            for (int i = b; i >= 0; i = prec[i]) pas.Add(i);
            pas.Reverse();
            var pts = new double[pas.Count * 2];
            for (int i = 0; i < pas.Count; i++) { pts[i * 2] = noeuds[pas[i]].x; pts[i * 2 + 1] = noeuds[pas[i]].z; }
            memoire[k] = pts;
            return pts;
        }

        // ------------------------------------------------------------------ voies
        public static readonly Dictionary<string, double[]> CARREFOURS = new Dictionary<string, double[]>
        {
            ["W"] = new[] { -75, Z0 }, ["C0"] = new[] { C, Z0 }, ["A0"] = new[] { A, Z0 }, ["B0"] = new[] { B, Z0 }, ["D0"] = new[] { D, Z0 }, ["E"] = new[] { 75, Z0 },
            ["C1"] = new[] { C, S1 }, ["A1"] = new[] { A, S1 }, ["B1"] = new[] { B, S1 }, ["D1"] = new[] { D, S1 }, ["A2"] = new[] { A, S2 }, ["B2"] = new[] { B, S2 }, ["D2"] = new[] { D, S2 }
        };
        public sealed class Rue { public string a, b; public int q; public Rue(string a, string b, int q) { this.a = a; this.b = b; this.q = q; } }
        public static readonly Rue[] RUES =
        {
            new Rue("W", "C0", 0), new Rue("C0", "A0", 0), new Rue("A0", "B0", 0), new Rue("B0", "D0", 0), new Rue("D0", "E", 0),
            new Rue("A0", "A1", 0), new Rue("A1", "B1", 0), new Rue("B0", "B1", 0),
            new Rue("B1", "D1", 1), new Rue("D0", "D1", 1),
            new Rue("A1", "C1", 2), new Rue("C0", "C1", 2),
            new Rue("A1", "A2", 3), new Rue("B1", "B2", 3), new Rue("A2", "B2", 3), new Rue("B2", "D2", 3), new Rue("D1", "D2", 3)
        };
        struct Arc
        {
            public string u, v;
            public Arc(string u, string v) { this.u = u; this.v = v; }
            public string Nom => u + "," + v;
        }
        static double Decal(Arc a) => CARREFOURS[a.u][1] == Z0 && CARREFOURS[a.v][1] == Z0 ? 1.9 : 1.6;
        static void Dir(Arc a, out double dx, out double dz, out double l)
        {
            double[] p = CARREFOURS[a.u], q = CARREFOURS[a.v];
            l = Js.Hypot(q[0] - p[0], q[1] - p[1]); dx = (q[0] - p[0]) / l; dz = (q[1] - p[1]) / l;
        }
        // La droite de la marche est à un quart de tour : (x, z) -> (-z, x).

        sealed class Etape { public double cout; public Arc arc; public Etape de; }
        static readonly Dictionary<string, List<Arc>> routes = new Dictionary<string, List<Arc>>();
        // Itinéraire en voies orientées, sans demi-tour.
        static List<Arc> Itineraire(Arc depart, Arc arrivee, int q)
        {
            string k = depart.Nom + ">" + arrivee.Nom + "@" + q;
            if (routes.TryGetValue(k, out var deja)) return deja;
            string but = arrivee.Nom;
            var file = new List<Etape> { new Etape { arc = depart } }; var vus = new HashSet<string>();
            Etape trouve = null;
            while (file.Count > 0)
            {
                file = file.OrderBy(e => e.cout).ToList();
                var cour = file[0]; file.RemoveAt(0);
                string nom = cour.arc.Nom;
                if (cour.de != null && nom == but) { trouve = cour; break; }
                if (cour.de != null && vus.Contains(nom)) continue;
                if (cour.de != null) vus.Add(nom);
                string u = cour.arc.u, v = cour.arc.v;
                foreach (var r in RUES) if (r.q < q)
                {
                    string w = r.a == v && r.b != u ? r.b : r.b == v && r.a != u ? r.a : null;
                    if (w == null) continue;
                    var suivant = new Arc(v, w); Dir(suivant, out _, out _, out double l);
                    file.Add(new Etape { cout = cour.cout + l, arc = suivant, de = cour });
                }
            }
            List<Arc> liste = null;
            if (trouve != null) { liste = new List<Arc>(); for (var c = trouve; c != null; c = c.de) liste.Insert(0, c.arc); }
            routes[k] = liste;
            return liste;
        }

        static void Courbe(List<double> pts, double x0, double z0, double cx, double cz, double x1, double z1, int n = 7)
        {
            for (int i = 0; i <= n; i++)
            {
                double t = (double)i / n, a = (1 - t) * (1 - t), b = 2 * t * (1 - t), c = t * t;
                pts.Add(a * x0 + b * cx + c * x1); pts.Add(a * z0 + b * cz + c * z1);
            }
        }
        static double[] SurVoie(Arc arc, double s)
        {
            var p = CARREFOURS[arc.u]; Dir(arc, out double dx, out double dz, out _); double o = Decal(arc);
            return new[] { p[0] + dx * s + -dz * o, p[1] + dz * s + dx * o };
        }
        // Abscisse d'un point le long d'une voie
        static double Abscisse(Arc arc, double x, double z) { var p = CARREFOURS[arc.u]; Dir(arc, out double dx, out double dz, out _); return (x - p[0]) * dx + (z - p[1]) * dz; }

        // Tracé complet entre deux abscisses de voies, virages arrondis.
        static List<double> Rouler(Arc arc0, double s0, Arc arc1, double s1, int q)
        {
            var pts = new List<double>().Puis(SurVoie(arc0, s0));
            var voies = arc0.Nom == arc1.Nom && s1 > s0 ? new List<Arc> { arc0 } : Itineraire(arc0, arc1, q);
            if (voies == null) return null;
            for (int i = 1; i < voies.Count; i++)
            {
                Arc a = voies[i - 1], b = voies[i]; var n = CARREFOURS[a.v];
                Dir(a, out double dax, out double daz, out _); Dir(b, out double dbx, out double dbz, out _);
                double rax = -daz, raz = dax, rbx = -dbz, rbz = dbx, oa = Decal(a), ob = Decal(b);
                if (Math.Abs(dax * dbx + daz * dbz) > .9) { pts.Puis(SurVoie(b, 0)); continue; }
                const double recul = 5.6;
                double px = n[0] - dax * recul + rax * oa, pz = n[1] - daz * recul + raz * oa;
                double qx = n[0] + dbx * recul + rbx * ob, qz = n[1] + dbz * recul + rbz * ob;
                Courbe(pts, px, pz, n[0] + rax * oa + rbx * ob, n[1] + raz * oa + rbz * ob, qx, qz);
            }
            return pts.Puis(SurVoie(arc1, s1));
        }

        // Le boulevard tourne vers le sud au-delà de la ville : les voitures arrivent et partent hors de vue.
        public const double RAYON = 40; const double ANGLE = 75 * Math.PI / 180;
        public static double[][] Lointain(double cote, double off)          // points de la limite de la ville vers l'extérieur
        {
            var pts = new List<double[]>(); double x0 = 75 * cote, r = RAYON;
            for (int i = 0; i <= 12; i++)
            {
                double a = ANGLE * i / 12;
                pts.Add(new[] { x0 + cote * Math.Sin(a) * r, Z0 + (1 - Math.Cos(a)) * r, a });
            }
            var f = pts[12];
            pts.Add(new[] { f[0] + cote * Math.Cos(ANGLE) * 50, f[1] + Math.Sin(ANGLE) * 50, ANGLE });
            // décalage perpendiculaire (vers le sud ou l'intérieur du virage)
            return pts.Select(p => new[] { p[0] - cote * Math.Sin(p[2]) * off, p[1] + Math.Cos(p[2]) * off }).ToArray();
        }
        static List<double> Plat(IEnumerable<double[]> l) { var r = new List<double>(); foreach (var p in l) { r.Add(p[0]); r.Add(p[1]); } return r; }
        static List<double> Venir(double cote) => Plat(Lointain(cote, cote < 0 ? 1.9 : -1.9).Reverse());   // vers la ville
        static List<double> Partir(double cote) => Plat(Lointain(cote, cote > 0 ? 1.9 : -1.9));             // hors de la ville

        // ------------------------------------------------------------------ parking
        public static class LOT { public const double nord = 23.3, voie = 27.9, sud = 32.5, bord = Layout.sud, fond = 35.9, pas = 2.7, debut = 2.95; }
        public static void Place(int i, out double x, out bool auNord) { int k = i >> 2, s = (i & 1) != 0 ? -1 : 1; x = s * (LOT.debut + k * LOT.pas); auNord = (i & 2) == 0; }
        // Les n places ouvertes, rangée nord puis rangée sud, chacune de l'entrée vers la sortie.
        static readonly Dictionary<int, int[]> rangs = new Dictionary<int, int[]>();
        public static int[] Rangees(int n)
        {
            if (rangs.TryGetValue(n, out var r)) return r; double X(int i) { Place(i, out double x, out _); return x; } bool Nord(int i) => (i & 2) == 0;
            return rangs[n] = Enumerable.Range(0, n).OrderBy(i => Nord(i) ? 0 : 1).ThenBy(X).ToArray();
        }
        public static void Lot(int niveau, out int places, out double demi, out double entree, out double sortie)
        {
            places = Site.parking.places[niveau - 1]; double col = Math.Ceiling(places / 4.0);
            demi = LOT.debut + (col - 1) * LOT.pas + 1.35; entree = -(demi + 2.6); sortie = demi + 2.6;
        }
        static List<double> Virage(int i)                                    // de la voie vers la place, vers l'est
        {
            Place(i, out double x, out bool n);
            double zz = n ? LOT.nord : LOT.sud, bord = n ? 25.4 : 30.4; var pts = new List<double>();
            Courbe(pts, x - 4.4, LOT.voie, x, LOT.voie, x, bord, 7);
            pts.Add(x); pts.Add(zz);
            return pts;
        }
        public static Trajet Garer(int i, int niveau)
        {
            Lot(niveau, out _, out _, out double entree, out _); double v = Z0 + 1.9; var pts = Venir(-1);
            Courbe(pts, entree - 3.6, v, entree, v, entree, v + 3.6, 6);
            Courbe(pts, entree, LOT.voie - 2.6, entree, LOT.voie, entree + 2.6, LOT.voie, 6);
            var w = Virage(i);
            if (w[0] < entree + 2.6) w[0] = Math.Max(w[0], entree + 2.6);
            return Net(pts.Puis(w));
        }
        static List<double> Rebours(List<double> v) { var r = new List<double>(v.Count); for (int k = v.Count - 2; k >= 0; k -= 2) { r.Add(v[k]); r.Add(v[k + 1]); } return r; }
        public static Trajet Reculer(int i) => Net(Rebours(Virage(i)));
        public static Trajet Quitter(int i, int niveau)
        {
            Lot(niveau, out _, out _, out _, out double sortie); Place(i, out double x, out _); double v = Z0 + 1.9;
            var pts = Suite(x - 4.4, LOT.voie);
            Courbe(pts, sortie - 2.6, LOT.voie, sortie, LOT.voie, sortie, LOT.voie - 2.6, 6);
            Courbe(pts, sortie, v + 3.6, sortie, v, sortie + 3.6, v, 6);
            return Net(pts.Puis(Partir(1)));
        }
        public static double[] Descendre(int i)                              // de la voiture au passage piéton
        {
            Place(i, out double px, out bool n); double x = px + 1.35;
            return n ? new[] { x, LOT.nord + .4, x, sud, 0, sud } : new[] { x, LOT.sud - .4, x, LOT.fond, 0, LOT.fond, 0, sud };
        }

        // ------------------------------------------------------------------ garage et places en bordure
        public static double[] BOX(int i) => new[] { -11.6, -2.4 - i * 2.35 };
        static readonly Arc NORD = new Arc("A0", "A1"), SUD = new Arc("A1", "A0");
        static List<double> EntrerBox(int i, bool versNord)
        {
            var b = BOX(i); var pts = new List<double>(); double x = SurVoie(versNord ? NORD : SUD, 0)[0], avance = versNord ? 4.2 : -4.2;
            Courbe(pts, x, b[1] + avance, x, b[1], x + 4.2, b[1], 7);
            pts.Add(b[0]); pts.Add(b[1]);
            return pts;
        }
        static Arc ArcQuai(Quai q)
        {
            if (q.cap == 'n') return q.x > 0 ? new Arc("B0", "B1") : NORD;
            if (q.cap == 's') return q.x < -40 ? new Arc("C1", "C0") : SUD;
            if (q.z < S1 - 20) return q.x > 22 ? new Arc("D2", "B2") : new Arc("B2", "A2");
            return q.x > 22 ? new Arc("D1", "B1") : q.x < -22 ? new Arc("A1", "C1") : new Arc("B1", "A1");
        }
        static void Accoster(List<double> pts, Arc arc, double s, double qx, double qz)    // glisse de la voie vers la place
        {
            double[] a = SurVoie(arc, s - 8), b = SurVoie(arc, s - 1.2); Dir(arc, out double dx, out double dz, out _);
            pts.Puis(a);
            for (int i = 1; i <= 6; i++)
            {
                double t = i / 6.0, e = t * t * (3 - 2 * t), bx = qx - dx * 1.2, bz = qz - dz * 1.2;
                pts.Add(a[0] + (b[0] - a[0]) * t + (bx - b[0]) * e); pts.Add(a[1] + (b[1] - a[1]) * t + (bz - b[1]) * e);
            }
            pts.Add(qx); pts.Add(qz);
        }
        static List<double> Deboiter(double qx, double qz, Arc arc, double s)               // l'inverse
        {
            double[] c = SurVoie(arc, s + 8), b = SurVoie(arc, s + 1.2); Dir(arc, out double dx, out double dz, out _); var pts = Suite(qx, qz);
            for (int i = 0; i <= 6; i++)
            {
                double t = i / 6.0, e = 1 - t * t * (3 - 2 * t), bx = qx + dx * 1.2, bz = qz + dz * 1.2;
                pts.Add(b[0] + (c[0] - b[0]) * t + (bx - b[0]) * e); pts.Add(b[1] + (c[1] - b[1]) * t + (bz - b[1]) * e);
            }
            return pts;
        }

        // Voiture d'agence : box -> place en bordure du bien. Deux temps : marche arrière puis route.
        public sealed class Aller { public double l; public Trajet recul, route; }
        public static Aller AllerBien(int box, Quai q, int ouverts)
        {
            Arc arc = ArcQuai(q); double s = Abscisse(arc, q.x, q.z); Aller mieux = null;
            for (int sens = 0; sens < 2; sens++)
            {
                var vir = EntrerBox(box, sens == 0); Arc depart = sens == 0 ? NORD : SUD; double s0 = Abscisse(depart, vir[0], vir[1]);
                var route = Rouler(depart, s0, arc, s - 8, ouverts);
                if (route == null) continue;
                double l = Longueur(new Trajet(route));
                if (mieux == null || l < mieux.l)
                {
                    var arr = Rebours(vir); Accoster(route, arc, s, q.x, q.z);
                    mieux = new Aller { l = l, recul = Net(arr), route = Net(route) };
                }
            }
            return mieux;
        }
        public static Trajet Rentrer(int box, Quai q, int ouverts)
        {
            Arc arc = ArcQuai(q); double s = Abscisse(arc, q.x, q.z), ml = 0; Trajet mieux = null;
            for (int sens = 0; sens < 2; sens++)
            {
                var vir = EntrerBox(box, sens == 0); Arc but = sens == 0 ? NORD : SUD; double s1 = Abscisse(but, vir[0], vir[1]);
                var route = Rouler(arc, s + 8, but, s1, ouverts);
                if (route == null) continue;
                double l = Longueur(new Trajet(route));
                if (mieux == null || l < ml) { ml = l; mieux = Net(Deboiter(q.x, q.z, arc, s).Puis(route).Puis(vir)); }
            }
            return mieux;
        }
        // Camion de déménagement : depuis l'ouest, puis vers la sortie la plus proche.
        public sealed class AllerRetour { public Trajet aller, retour; }
        public static AllerRetour Livrer(Quai q, int ouverts)
        {
            Arc arc = ArcQuai(q); double s = Abscisse(arc, q.x, q.z); var route = Rouler(new Arc("W", "C0"), 1, arc, s - 8, ouverts);
            if (route == null) return null;
            var pts = Venir(-1).Puis(route); Accoster(pts, arc, s, q.x, q.z);
            List<double> fin = null; double fl = 0;
            for (int k = 0; k < 2; k++)
            {
                Arc but = k == 0 ? new Arc("D0", "E") : new Arc("C0", "W"); Dir(but, out _, out _, out double lb);
                var r = Rouler(arc, s + 8, but, lb - 1, ouverts);
                if (r == null) continue;
                double l = Longueur(new Trajet(r));
                if (fin == null || l < fl) { fl = l; fin = Deboiter(q.x, q.z, arc, s).Puis(r).Puis(Partir(k == 0 ? 1 : -1)); }
            }
            return fin == null ? null : new AllerRetour { aller = Net(pts), retour = Net(fin) };
        }
        // Arrêt devant l'agence, côté nord du boulevard (autocar, équipe de télévision).
        public static AllerRetour Escale(double x)
        {
            double qz = Z0 - 5.1; Arc arc = new Arc("B0", "A0"); double s = Abscisse(arc, x, qz);
            var pts = Venir(1).Puis(Rouler(new Arc("E", "D0"), 1, arc, s - 8, 1)); Accoster(pts, arc, s, x, qz);
            return new AllerRetour { aller = Net(pts), retour = Net(Deboiter(x, qz, arc, s).Puis(Rouler(arc, s + 8, new Arc("C0", "W"), 12, 1)).Puis(Partir(-1))) };
        }
        public static Trajet Passer(int cote)                                // circulation de passage
        {
            double z = Z0 + (cote < 0 ? 1.9 : -1.9);
            return Net(Venir(cote).Puis(Suite(75 * cote, z, -75 * cote, z)).Puis(Partir(-cote)));
        }

        public static bool Chaussee(double x, double z, int q)
        {
            if (z > Z0 - 4 && z < Z0 + 4) return true;
            if (Math.Abs(z - LOT.voie) < 2.3 && Math.Abs(x) < 24) return true;
            for (int i = 0; i < RUES.Length; i++)
            {
                if (RUES[i].q >= q) continue;
                double[] p = rueA[i] ??= CARREFOURS[RUES[i].a], r = rueB[i] ??= CARREFOURS[RUES[i].b];
                if (x > Math.Min(p[0], r[0]) - 3.2 && x < Math.Max(p[0], r[0]) + 3.2 && z > Math.Min(p[1], r[1]) - 3.2 && z < Math.Max(p[1], r[1]) + 3.2) return true;
            }
            return false;
        }
        // Devant les boxes du garage, les voitures d'agence coupent le trottoir.
        public static bool Manoeuvre(double x, double z) => x > -18.9 && x < -12.4 && z > -15.2 && z < -.9;
        // Où un trajet à pied croise des véhicules : [début, fin, début, fin…]. Mesuré une fois par trajet, hors sauvegarde.
        // Devant le garage on peut s'arrêter partout : le passage est coupé en morceaux de deux mètres.
        public static double[] Coupes(Trajet p, int q)
        {
            if (p.c != null && p.cq == q) return p.c;
            double l = Longueur(p), debut = 0; var r = new List<double>(); bool dedans = false;
            for (double s = 0; ; s += .25)
            {
                double u = Math.Min(s, l); Situer(p, u, out var ou);
                bool g = Manoeuvre(ou.x, ou.z), d = g || Chaussee(ou.x, ou.z, q);
                if (d != dedans) { r.Add(u); dedans = d; debut = u; } else if (g && u - debut >= 2 && u < l) { r.Add(u); r.Add(u); debut = u; }
                if (s >= l) break;
            }
            if (dedans) r.Add(l);
            p.c = r.ToArray(); p.cq = q;
            return p.c;
        }
        static readonly double[][] rueA = new double[17][], rueB = new double[17][];
    }
}
