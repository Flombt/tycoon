// Épreuves du cœur : aucune image, seulement la ville. Port de tests/rules.js.
using System;
using System.Collections.Generic;
using System.Linq;

namespace ClesEnMain.Tests
{
    static class Rules
    {
        const int HZ = Session.HZ;
        static int bons; static readonly List<string> rates = new List<string>();
        static void Epreuve(string nom, Action f) { try { f(); bons++; } catch (Exception e) { rates.Add(nom + " : " + e.Message); } }
        static void Vrai(bool ok, string m = "faux") { if (!ok) throw new Exception(m); }
        static void Jouer(Session s, double sec, Action<int> chaque = null) { for (int i = 0; i < sec * HZ; i++) { s.Pas(); chaque?.Invoke(i); } }
        static Session Riche() { var s = new Session(); s.e.pieces = 1e15; return s; }
        static Etat Copie(Etat e) => Etat.Lire(e.Texte());
        static string Un(double v) => v.ToString("0.0");
        static bool Construit(Session s) { for (int i = 0; i < Site.lieux.Length; i++) if (s.e.lieux[i].niveau != Site.lieux[i].niveaux.Length) return false; return true; }

        public static void ToutAcheter(Session s)
        {
            for (int i = 0; i < 400; i++)
            {
                bool fait = false;
                void Essai(string q, int k) { var d = s.Deviser(q, k); if (d.refus == "" && s.Acheter(d)) fait = true; }
                Essai("quartier", s.e.quartiers);
                for (int k = 0; k < Site.lieux.Length; k++) { var l = Site.lieux[k]; Essai("niveau", k); if (l.PrixA != null) Essai("a", k); if (l.standing != null) Essai("b", k); }
                Essai("equipe", 0); Essai("honoraires", 0); Essai("parking", 0);
                if (!fait && !s.e.lieux.Any(l => l.fin != 0) && s.e.parkingFin == 0) return;
                Jouer(s, 5);
            }
        }

        // Personne ne reste coincé, aucune promesse ne se perd.
        static void Sain(Session s)
        {
            var e = s.e; var ids = new HashSet<int>(e.clients.Select(c => c.id));
            for (int i = 0; i < e.unites.Count; i++) foreach (var u in e.unites[i]) if (u.e == "reserve") Vrai(ids.Contains(u.client), "bien réservé par un absent, " + Site.lieux[i].nom);
            foreach (var b in e.bureaux) if (b.client != 0) Vrai(ids.Contains(b.client), "bureau pris par un absent");
            foreach (int n in e.signatures) if (n != 0) Vrai(ids.Contains(n), "signature d’un absent");
            var places = e.vehicules.Where(v => v.t == "client" && v.place >= 0).Select(v => v.place).ToList();
            Vrai(new HashSet<int>(places).Count == places.Count, "place de parking promise deux fois");
            foreach (var c in e.clients) Vrai(double.IsFinite(c.s) && (double.IsNaN(c.x) && double.IsNaN(c.z) || double.IsFinite(c.x + c.z)), "position perdue");
            var f = e.clients.Where(c => c.ph == "file").Select(c => c.s).OrderBy(x => x).ToList();
            for (int i = 1; i < f.Count; i++) Vrai(f[i] - f[i - 1] > .5, "deux familles superposées dans la file : " + (f[i] - f[i - 1]).ToString("0.00"));
        }

        // Emprise au sol des caisses : demi-longueur et demi-largeur. Un chevauchement compte à partir de 45 cm.
        static (double, double) Caisse(string t) => t == "car" ? (4.4, 1.15) : t == "camion" ? (2.9, 1.05) : t == "tele" ? (2.6, 1) : (2.1, .9);
        static bool Emmeles(Vehicule a, Vehicule b)
        {
            var (ha, wa) = Caisse(a.t); var (hb, wb) = Caisse(b.t); double ex = b.x - a.x, ez = b.z - a.z, m = 1e9;
            foreach (var (x, z) in new[] { (a.dx, a.dz), (-a.dz, a.dx), (b.dx, b.dz), (-b.dz, b.dx) }) { double P(double h, double w, Vehicule v) => h * Math.Abs(v.dx * x + v.dz * z) + w * Math.Abs(-v.dz * x + v.dx * z); m = Math.Min(m, P(ha, wa, a) + P(hb, wb, b) - Math.Abs(ex * x + ez * z)); }
            return m > .45;
        }
        // Relève qui passe à travers qui, chaque couple une fois, hors des bords lointains de la carte.
        sealed class Heurts
        {
            public readonly HashSet<(int, int)> pieton = new HashSet<(int, int)>(), auto = new HashSet<(int, int)>();
            static bool Vu(Vehicule v) => Math.Abs(v.x) < 70 && v.z < 45;
            public void Relever(Session s)
            {
                foreach (var v in s.e.vehicules)
                {
                    if (v.ph != "route" || !Vu(v)) continue; var (h, w) = Caisse(v.t);
                    foreach (var c in s.e.clients) if (c.pts != null && !double.IsNaN(c.x)) { double ex = c.x - v.x, ez = c.z - v.z; if (Math.Abs(ex * v.dx + ez * v.dz) < h && Math.Abs(ex * v.dz - ez * v.dx) < w) pieton.Add((v.id, c.id)); }
                    foreach (var k in s.e.vehicules) if (k != v && Vu(k) && Js.Hypot(k.x - v.x, k.z - v.z) < 8 && Emmeles(v, k)) auto.Add((Math.Min(v.id, k.id), Math.Max(v.id, k.id)));
                }
            }
        }

        // Trente minutes à chaque niveau, puis les entrées s'arrêtent : tout le monde doit sortir.
        static Session AuNiveau(int n, uint g)
        {
            var e = Session.Neuf(); int k = Math.Min(n, 5); bool max = n > 5; e.quartiers = new[] { 1, 2, 3, 4, 4 }[k - 1]; e.parking = max ? 10 : new[] { 1, 2, 4, 6, 8 }[k - 1]; e.equipe = max ? 12 : new[] { 1, 3, 5, 7, 9 }[k - 1]; e.honoraires = k; e.objectif = Site.objectifs.Length; e.graine = g;
            for (int i = 0; i < Site.lieux.Length; i++) { var l = Site.lieux[i]; var s = e.lieux[i]; if (l.quartier >= e.quartiers || k == 1 && !l.ouvert) continue; s.niveau = Math.Min(k, l.niveaux.Length); s.a = s.b = k; if (l.role == "bien") e.unites[i] = Session.Unites(l.niveaux[s.niveau - 1].places); }
            e.bureaux.Clear(); while (e.bureaux.Count < Site.lieux[0].niveaux[k - 1].bureaux) e.bureaux.Add(new Bureau()); e.signatures.Clear(); while (e.signatures.Count < Site.lieux[1].niveaux[k - 1].bureaux) e.signatures.Add(0);
            var r = new Session(e); r.Embaucher(); r.Flotte(); return r;
        }

        public static int Tout()
        {
            Epreuve("première vente avant trois minutes, sans rien acheter", () =>
            {
                long pire = 0; for (uint g = 1; g <= 20; g++) { var s = new Session(null, g * 7919); long t = -1; s.Ecouter((k, _) => { if (k == "vente" && t < 0) t = s.e.tic; }); Jouer(s, 180); Vrai(t > 0, "aucune vente, tirage " + g); pire = Math.Max(pire, t); }
                Console.WriteLine("  première vente à " + Un(pire / (double)HZ) + " s au plus");
            });
            Epreuve("vingt minutes sans rien acheter", () => { var s = new Session(); Jouer(s, 1200, i => { if (i % 300 == 0) Sain(s); }); Vrai(s.e.ventes > 15, s.e.ventes + " ventes"); });
            Epreuve("ville complète, vingt minutes, personne de bloqué", () =>
            {
                var s = Riche(); ToutAcheter(s); Vrai(Construit(s), "tout n’est pas construit");
                var vus = new Dictionary<int, int>();
                Jouer(s, 1200, i => { if (i % 150 != 0) return; Sain(s); foreach (var c in s.e.clients) { if (!vus.ContainsKey(c.id)) vus[c.id] = i; Vrai(i - vus[c.id] < 420 * HZ, "client bloqué : " + c.ph); } });
                Vrai(s.ParMinute > 0); Console.WriteLine("  ville complète : " + Js.Round(s.ParMinute) + " par minute");
            });
            Epreuve("ville au maximum, quatre tirages : personne ne passe à travers personne, rien ne reste bloqué", () =>
            {
                foreach (uint g in new uint[] { 1, 77777, 123456789, 3999999999 })
                {
                    var s = Session.Complete(null); var arret = new Dictionary<int, int>(); var h = new Heurts(); s.e.graine = g; long pire = 0, attente = 0, pied = 0; int car = 0, fin = 0;
                    Jouer(s, 600, i =>
                    {
                        if (i == 3000) Vrai(s.Inviter(), "autocar"); if (i % 90 == 0) Sain(s); h.Relever(s); if (s.e.car != null) car = i; else if (car != 0 && fin == 0) fin = i;
                        foreach (var v in s.e.vehicules) { int n = v.ph == "route" && v.pret == 0 && v.v < .05 ? (arret.TryGetValue(v.id, out int k) ? k : 0) + 1 : 0; arret[v.id] = n; if (n > pire) pire = n; if (v.pret != 0) attente = Math.Max(attente, s.e.tic - v.pret); }
                        foreach (var c in s.e.clients) if (c.att != 0 && c.pts != null) pied = Math.Max(pied, s.e.tic - c.att);
                    });
                    string F(long n) => Js.TexteFixe(n / (double)HZ, 1);
                    Console.WriteLine("  tirage " + g + " : à travers un piéton " + h.pieton.Count + ", véhicules emmêlés " + h.auto.Count + ", arrêt " + F(pire) + " s, place quittée après " + F(attente) + " s, piéton au bord " + F(pied) + " s, autocar " + F(fin - 3000) + " s, " + s.e.ventes + " ventes");
                    Vrai(h.pieton.Count <= 8, h.pieton.Count + " piétons traversés"); Vrai(h.auto.Count <= 8, h.auto.Count + " véhicules emmêlés");
                    Vrai(pire <= 10 * HZ, "arrêté " + F(pire) + " s"); Vrai(attente <= 30 * HZ, "garé " + F(attente) + " s"); Vrai(pied <= 20 * HZ, "au bord " + F(pied) + " s"); Vrai(fin != 0 && fin - 3000 < 360 * HZ, "autocar bloqué"); Vrai(s.e.perdus == 0, s.e.perdus + " clients perdus");
                }
            });
            Epreuve("ville du départ : aucun heurt en vingt minutes", () => { foreach (uint g in new uint[] { 1, 77777 }) { var s = new Session(null, g); var h = new Heurts(); Jouer(s, 1200, _ => h.Relever(s)); Vrai(h.pieton.Count == 0 && h.auto.Count == 0, h.pieton.Count + " piétons, " + h.auto.Count + " véhicules"); } });
            Epreuve("partie neuve et nouvelle ville : prêtes et vides, puis une voiture en moins de cinq secondes", () =>
            {
                int Vide(Session s, string quoi)
                {
                    var e = s.e; Vrai(e.tic == 0 && e.clients.Count == 0 && e.vehicules.Count == 0 && e.ventes == 0 && e.visites == 0 && e.gagne == 0 && e.car == null && e.revenus.All(v => v == 0), quoi + " déjà commencée");
                    Vrai(e.pieces == Site.depart && e.unites.All(us => us.All(u => u.e == "libre")), quoi + " entamée"); Vrai(e.bureaux[0].agent == e.agents[0].id && e.agents[0].ph == "bureau", "personne au bureau");
                    int t = 0; while (t < 5 * HZ && !e.vehicules.Any(v => v.t == "client" && v.x > -16)) { s.Pas(); t++; } Vrai(t < 5 * HZ, "première voiture trop tard"); return t;
                }
                int pire = 0; for (uint g = 1; g <= 60; g++) pire = Math.Max(pire, Vide(new Session(null, g * 7919), "partie"));
                var r = Riche(); ToutAcheter(r); Vrai(r.e.ventes > 0 && r.e.gagne > 0); Vrai(r.NouvelleVille()); r.e.ventes = r.e.visites = 0; r.e.gagne = 0; Vide(r, "ville");
                Console.WriteLine("  première voiture devant l’agence à " + Un(pire / (double)HZ) + " s");
            });
            Epreuve("premier achat proposé : gagnant à trois minutes", () =>
            {
                int mieux = 0;
                for (uint g = 1; g <= 20; g++)
                {
                    (double gagne, int file) Branche(bool achat) { var s = new Session(null, g * 104729); if (achat) Vrai(s.Acheter(s.Deviser("equipe", 0))); int f = 0; Jouer(s, 180, _ => { foreach (var c in s.e.clients) if (c.ph == "file") f++; }); return (s.e.gagne, f); }
                    var a = Branche(false); var b = Branche(true); if (b.gagne > a.gagne || b.gagne == a.gagne && b.file < a.file) mieux++;
                }
                Vrai(mieux >= 18, mieux + " tirages sur 20"); Console.WriteLine("  le conseiller fait mieux dans " + mieux + " tirages sur 20");
            });
            Epreuve("au départ, seul le premier achat coûte moins qu’une vente et demie", () =>
            {
                var s = new Session(); double v = s.Commission(2);
                for (int i = 0; i < Site.lieux.Length; i++) { var l = Site.lieux[i]; var r = new List<Devis> { s.Deviser("niveau", i) }; if (l.PrixA != null) r.Add(s.Deviser("a", i)); if (l.standing != null) r.Add(s.Deviser("b", i)); if (i == 0) { r.Add(s.Deviser("parking", 0)); r.Add(s.Deviser("honoraires", 0)); } foreach (var d in r) Vrai(d.max || d.prix >= 1.5 * v, l.nom + " " + d.quoi + " à " + d.prix + " pour une vente à " + v); }
                Vrai(s.Deviser("equipe", 0).prix <= Site.depart);
            });
            Epreuve("trente minutes aux niveaux 1, 2, 3, 5 et maximal : on arrive toujours, on repart toujours", () =>
            {
                foreach (var (n, g) in new[] { (1, 11u), (2, 12u), (3, 13u), (5, 14u), (6, 15u), (6, 999983u) })
                {
                    var s = AuNiveau(n, g); var e = s.e; var ne = new Dictionary<int, long>(); int vu = e.numero, arr = 0, t = 0; long trou = 0, pire = 0, sejour = 0;
                    void Suivre() { foreach (var c in e.clients) { if (!ne.ContainsKey(c.id)) ne[c.id] = e.tic; sejour = Math.Max(sejour, e.tic - ne[c.id]); } }
                    Jouer(s, 1800, i =>
                    {
                        if (n > 2 && i % (400 * HZ) == 200 * HZ) s.Inviter(); if (i % 90 == 0) Sain(s); Suivre();
                        bool neuf = e.vehicules.Any(v => v.id >= vu && v.t == "client") || e.clients.Any(c => c.id >= vu && c.place == -2); vu = e.numero; if (neuf) arr++;
                        trou = neuf || s.PlaceLibre() < 0 || s.Attendus() >= (e.car != null && e.car.arrive ? s.AttenteCar : s.AttenteMax) ? 0 : trou + 1; pire = Math.Max(pire, trou);
                    });
                    e.prochaine = (long)1e12; while (t < 900 * HZ && (e.clients.Count > 0 || e.car != null || e.vehicules.Any(v => v.t == "client"))) { s.Pas(); Suivre(); t++; }
                    Console.WriteLine("  niveau " + (n > 5 ? "maximal" : n.ToString()) + " : " + arr + " arrivées, " + Js.TexteFixe(pire / (double)HZ, 1) + " s au plus sans arrivée quand il y a de la place, séjour le plus long " + Js.TexteFixe(sejour / (double)HZ, 0) + " s, sortie en " + Js.TexteFixe(t / (double)HZ / 60, 1) + " min");
                    Vrai(pire <= 45 * HZ, "niveau " + n + ", " + pire / HZ + " s sans arrivée"); Vrai(sejour <= 420 * HZ, "séjour sans fin"); Vrai(t < 900 * HZ, "niveau " + n + " : encore " + e.clients.Count + " clients après quinze minutes");
                }
            });
            Epreuve("patience : propre à chaque famille, gardée par la sauvegarde, départ à pied", () =>
            {
                var s = AuNiveau(3, 5); var e = s.e; var d = new HashSet<int>(); var vus = new HashSet<int>(); foreach (var a in e.agents) a.ph = "absent"; foreach (var b in e.bureaux) b.agent = 0;
                Jouer(s, 420, _ => { foreach (var c in e.clients) { d.Add(Session.Patience(c)); if (c.ph == "reprise" && c.pts != null && vus.Add(c.id)) { Vrai(Js.Hypot(c.pts.p[0] - c.x, c.pts.p[1] - c.z) < .3, "départ en sautant"); Vrai(c.lieu < 0 && c.agent == 0, "réservation gardée"); } } });
                Vrai(vus.Count > 2, vus.Count + " départs"); Vrai(d.Count > 4, "même patience pour tous"); Vrai(d.All(p => p >= 95 && p <= 125)); var r = new Session(Copie(e)); for (int i = 0; i < e.clients.Count; i++) Vrai(Session.Patience(r.e.clients[i]) == Session.Patience(e.clients[i]));
            });
            Epreuve("portière : ouverte pour descendre et monter, fermée en roulant", () =>
            {
                var s = AuNiveau(3, 9); int sorties = 0, montees = 0; var portes = new HashSet<int>();
                Jouer(s, 600, i =>
                {
                    if (i == 3000) s.Inviter();
                    foreach (var v in s.e.vehicules)
                    {
                        bool o = s.Portiere(v); Vrai(!o || v.ph != "route", "portière ouverte en roulant"); if (v.t != "client") continue;
                        if (o && !portes.Contains(v.id)) { if (s.e.clients.Any(c => c.auto == v.id && c.ph == "venir")) sorties++; else montees++; } if (o) portes.Add(v.id); else portes.Remove(v.id);
                        if (v.sort && v.v > 0) Vrai(!s.e.clients.Any(c => c.auto == v.id), "parti sans son client");
                    }
                });
                Vrai(sorties > 5 && montees > 5, sorties + " descentes, " + montees + " montées");
            });
            Epreuve("parking : rangées continues depuis l’entrée, sans déplacer une voiture garée", () =>
            {
                (double x, bool nord) P(int i) { Layout.Place(i, out double x, out bool nord); return (x, nord); }
                foreach (int n in Site.parking.places)
                {
                    var p = Layout.Rangees(n).Select(P).ToList(); Vrai(Layout.Rangees(n).Distinct().Count() == n); for (int i = 1; i < n; i++) Vrai(p[i - 1].nord && !p[i].nord || p[i].nord == p[i - 1].nord && p[i].x > p[i - 1].x, "rangée mêlée");
                    foreach (bool nord in new[] { true, false }) { var x = p.Where(q => q.nord == nord).Select(q => q.x).ToList(); for (int i = 1; i < x.Count; i++) Vrai(x[i] - x[i - 1] < 6, "trou dans la rangée, " + n + " places"); }
                }
                var s = AuNiveau(2, 3); Jouer(s, 200); var r = new Session(Copie(s.e)); string F(Etat e) => string.Join(" ", e.vehicules.Where(v => v.ph == "range").Select(v => v.id + "," + v.place + "," + v.x + "," + v.z)); Vrai(F(r.e) == F(s.e) && F(s.e) != "");
            });
            Epreuve("premier choix : un achat ne rend pas les autres possibles", () =>
            {
                List<Devis> Offres(Session s) { var r = new List<Devis> { s.Deviser("parking", 0), s.Deviser("equipe", 0), s.Deviser("honoraires", 0) }; for (int i = 0; i < Site.lieux.Length; i++) { var l = Site.lieux[i]; r.Add(s.Deviser("niveau", i)); if (l.PrixA != null) r.Add(s.Deviser("a", i)); if (l.standing != null) r.Add(s.Deviser("b", i)); } return r.Where(d => d.refus == "").ToList(); }
                var s = new Session(); var o = Offres(s); Vrai(o.Any(d => d.quoi == "equipe"), "le premier conseil n’est pas à portée");
                foreach (var d in o) { var t = new Session(Copie(s.e)); Vrai(t.Acheter(d)); int n = Offres(t).Count; Vrai(n <= 2, d.quoi + d.i + " laisse " + n + " achats"); }
            });
            Epreuve("travaux : 99 % jusqu’à l’ouverture, puis le niveau suivant se paie", () =>
            {
                var s = Riche(); int vu = 0, plein = 0;
                for (int k = 0; k < 4; k++)
                {
                    Vrai(s.Acheter(s.Deviser("parking", 0))); int n = s.e.parking;
                    Jouer(s, 90, _ => { if (s.e.parkingFin == 0) return; if (s.Avancee(-1) > .99) plein++; if (s.e.tic >= s.e.parkingFin) { vu++; Vrai(s.Attente(-1) == "Voie occupée", "rien n’est dit"); } else Vrai(s.Attente(-1) == ""); });
                    Vrai(s.e.parking == n + 1, "pas ouvert"); Vrai(s.Deviser("parking", 0).refus == "", "niveau suivant fermé");
                }
                Vrai(plein == 0, "jauge pleine avant l’ouverture"); Vrai(vu > 0, "aucune attente observée");
            });
            Epreuve("un devis ne se paie qu’une fois", () => { var s = Riche(); var d = s.Deviser("equipe", 0); double a = s.e.pieces; Vrai(s.Acheter(d)); Vrai(!s.Acheter(d)); Vrai(s.e.pieces == a - d.prix); });
            Epreuve("pas d’achat sans argent", () => { var s = new Session(); s.e.pieces = 0; Vrai(s.Deviser("equipe", 0).refus == "solde"); Vrai(!s.Acheter(s.Deviser("equipe", 0))); Vrai(s.e.equipe == 1); });
            Epreuve("sauver et reprendre à tout moment donne la même ville", () =>
            {
                var s = Riche(); ToutAcheter(s);
                for (int k = 0; k < 12; k++)
                {
                    Jouer(s, 7.3); var r = new Session(Copie(s.e)); Vrai(r.e.clients.Count == s.e.clients.Count, "la rue a été vidée");
                    var t = new Session(Copie(s.e)); Jouer(r, 20); Jouer(t, 20); Vrai(r.e.Texte() == t.e.Texte(), "suites différentes");
                }
                var q = new Session(Copie(s.e)); Jouer(q, 60); Jouer(s, 60); Vrai(q.e.gagne == s.e.gagne, "la reprise diverge : " + q.e.gagne + " / " + s.e.gagne);
            });
            Epreuve("une famille qui revient sans acheter survit à la reprise", () =>
            {
                var s = Riche(); ToutAcheter(s); foreach (var l in s.e.lieux) l.a = 1; int vus = 0;
                Jouer(s, 900, _ => { if (vus > 60 || !s.e.clients.Any(c => !c.vente && (c.ph == "retourVoiture" || c.ph == "trajet" && s.e.vehicules.Any(v => v.id == c.voiture && v.revient)))) return; vus++; Vrai(new Session(Copie(s.e)).e.clients.Count == s.e.clients.Count, "la rue a été vidée"); });
                Vrai(vus > 0, "cas jamais rencontré");
            });
            Epreuve("une rue abîmée repart vide sans perdre la progression", () =>
            {
                var s = Riche(); ToutAcheter(s); Jouer(s, 60); var e = Copie(s.e); e.vehicules.Clear(); var r = new Session(e);
                Vrai(r.e.pieces == s.e.pieces && r.e.quartiers == 4); Jouer(r, 240, i => { if (i % 90 == 0) Sain(r); }); Vrai(r.e.ventes > s.e.ventes, "plus aucune vente");
            });
            Epreuve("écriture coupée : la révision précédente est relue", () =>
            {
                Ecriture(new MagasinMemoire());
                string dossier = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "cles-en-main-" + Guid.NewGuid().ToString("N"));
                try { Ecriture(new MagasinDossier(dossier)); } finally { if (System.IO.Directory.Exists(dossier)) System.IO.Directory.Delete(dossier, true); }
            });
            Epreuve("absence : 0, 29, 30, 120 et 480 minutes", () =>
            {
                var s = new Session(); Jouer(s, 300); const double u = 1.7e9; s.Marquer(u);
                (double, Session) G(double min) { var r = new Session(Copie(s.e)); return (r.Absence(u + min * 60), r); }
                Vrai(G(0).Item1 == 0); var (a, ra) = G(29); var (b, rb) = G(30); var (c, _) = G(120); var (d, rd) = G(480);
                Vrai(a > 0 && ra.e.portefeuille.@base == 0, "29 min"); Vrai(b >= a && rb.e.portefeuille.@base == b, "30 min"); Vrai(c == d, "plafond de deux heures");
                Vrai(rd.Absence(u + 480 * 60) == 0, "crédité deux fois"); Vrai(rd.Absence(u) == 0, "horloge reculée");
                rd.e.portefeuille.joyaux = 100; double p = rd.e.pieces, t = rd.e.portefeuille.ticket;
                Vrai(rd.EncaisserRetour(t, 3)); Vrai(rd.e.pieces == p + 2 * d); Vrai(!rd.EncaisserRetour(t, 3), "triplé deux fois");
            });
            Epreuve("négociation : dedans on vend mieux, dehors on perd, une seule fois", () =>
            {
                var s = new Session(); s.e.ventes = 10; int gagne = 0; var test = new HashSet<Client>(); s.Ecouter((t, d) => { if (t == "doute") test.Add(d.client); });
                Jouer(s, 1500, _ =>
                {
                    foreach (var c in s.e.clients) if (test.Contains(c) && c.ph == "doute" && s.e.tic - c.depuis > 20)
                    {
                        bool dans = s.Aiguille(c) >= c.zone && s.Aiguille(c) <= c.zone + .25;
                        if (!dans && s.e.tic - c.depuis <= 150) continue;
                        test.Remove(c); var r = s.Negocier(c.id); Vrai(r == dans, "zone");
                        if (r == true) { gagne++; Vrai(c.bonus == 1.25); }
                        Vrai(s.Negocier(c.id) == null, "rejouable"); break;
                    }
                });
                Vrai(gagne > 3, gagne + " réussies");
            });
            Epreuve("recettes ×2 : prix affiché, une seule fois", () => { var s = Riche(); var d = s.DeviserBoost(); Vrai(s.AcheterBoost(d)); Vrai(!s.AcheterBoost(d)); Vrai(s.Gain(100) == 200); Jouer(s, 1801); Vrai(s.Gain(100) == 100); });
            Epreuve("ville suivante : les gains ×2 gardent leur temps", () => { var s = Riche(); ToutAcheter(s); Vrai(s.AcheterBoost(s.DeviserBoost())); Jouer(s, 100); double r = s.BoostReste; Vrai(s.NouvelleVille()); Vrai(s.BoostReste == r && r > 1600, s.BoostReste + " s au lieu de " + r); Vrai(s.Gain(100) == 200); });
            Epreuve("argent illimité : rien n’est débité", () => { var s = new Session(); double p = s.e.pieces = 5; s.illimite = true; foreach (var (q, i) in new[] { ("equipe", 0), ("parking", 0), ("niveau", 2), ("honoraires", 0) }) Vrai(s.Acheter(s.Deviser(q, i)), q); Vrai(s.AcheterBoost(s.DeviserBoost())); Vrai(s.e.pieces == p, "solde " + s.e.pieces); });
            Epreuve("visites spéciales : télévision et autocar", () =>
            {
                var s = new Session(); Jouer(s, 200); var p = s.e.portefeuille; string vu = "";
                for (int i = 0; i < 400 && vu == ""; i++) if (Wallet.Carte(p, s.ParMinute, s.e.car == null) == "debut") vu = p.offre;
                Vrai(vu == "tele", vu); s.Television(true); Jouer(s, 60); double a = s.e.pieces; var r = s.Accepter(); Vrai(r.tele > 0 && s.e.pieces == a + r.tele); Vrai(s.Accepter() == null);
                Jouer(s, 90); Vrai(!s.e.vehicules.Any(v => v.t == "tele"), "camionnette restée");
                Vrai(s.Inviter()); Vrai(!s.Inviter()); Jouer(s, 700, i => { if (i % 90 == 0) Sain(s); }); Vrai(s.e.car == null, "autocar bloqué");
            });
            Epreuve("ville suivante : on garde ses gains, ses joyaux et son nom", () =>
            {
                var s = Riche(); ToutAcheter(s); s.e.nom = "Test"; Vrai(s.PeutPartir); double j = s.e.portefeuille.joyaux, avant = s.CommissionA(2, 1, 1, 1); Vrai(s.NouvelleVille());
                Vrai(s.e.ville == 1 && s.e.nom == "Test" && s.e.portefeuille.joyaux == j && s.e.pieces == Site.depart); Vrai(Math.Abs(s.CommissionA(2, 1, 1, 1) / avant - 1.5) < .01);
                Jouer(s, 120); Sain(s); new Session(Copie(s.e)); Vrai(!s.NouvelleVille());
            });
            Epreuve("vitrine : tout est construit et rien ne se gagne", () => { var s = Session.Complete(null); Vrai(Construit(s)); double p = s.e.pieces; Jouer(s, 300, i => { if (i % 90 == 0) Sain(s); }); Vrai(s.e.pieces == p); Vrai(!s.PeutPartir); });
            Epreuve("chaque bien est accessible à pied et par la route", () =>
            {
                foreach (var l in Site.lieux) if (l.role == "bien")
                {
                    int q = l.quartier + 1;
                    foreach (var u in l.unites) Vrai(Layout.Pieton(Layout.PORTES.agenceSortie, u.trottoir, q) != null, l.nom + " à pied");
                    foreach (var k in l.quais) { Vrai(Layout.Livrer(k, q) != null, l.nom + " camion"); Vrai(Layout.AllerBien(0, k, Math.Max(2, q)) != null, l.nom + " voiture"); Vrai(Layout.Rentrer(0, k, Math.Max(2, q)) != null, l.nom + " retour"); }
                }
            });
            Epreuve("prix toujours croissants", () =>
            {
                void C(IEnumerable<double> v, string n) { var l = v.ToList(); for (int i = 1; i < l.Count; i++) Vrai(l[i] > l[i - 1], n); }
                foreach (var l in Site.lieux) { C(l.niveaux.Select(n => n.prix), l.nom); if (l.deco != null) C(l.deco, l.nom); if (l.standing != null) C(l.standing, l.nom); }
                C(Site.parking.prix, "parking"); C(Site.quartiers.Select(q => q.prix), "quartiers");
            });
            foreach (string r in rates) Console.WriteLine("RATÉ  " + r);
            Console.WriteLine(bons + " épreuves réussies, " + rates.Count + " ratée(s)");
            return rates.Count == 0 ? 0 : 1;
        }

        static void Ecriture(IMagasin m)
        {
            var a = new Archive(m, "normal"); var s = new Session(); Vrai(a.Ecrire(s.e)); double avant = s.e.pieces; s.e.pieces = 777; Vrai(a.Ecrire(s.e));
            var b = new Archive(m, "normal"); Vrai(b.Lire(e => new Session(e)).e.pieces == 777); string cle = "cles-en-main/normal/" + b.active; m.Ecrire(cle, m.Lire(cle).Substring(0, 400));
            var c = new Archive(m, "normal"); Vrai(c.Lire(e => new Session(e)).e.pieces == avant); Vrai(c.reparee);
            m.Ecrire("cles-en-main/normal/0", "x"); m.Ecrire("cles-en-main/normal/1", "y"); var d = new Archive(m, "normal"); Vrai(d.Lire(e => new Session(e)) == null && d.illisible);
            Vrai(m.Lire("cles-en-main/normal/illisible-0") == "x", "copie perdue");
        }
    }
}
