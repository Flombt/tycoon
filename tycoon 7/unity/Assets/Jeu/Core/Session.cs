// La ville entière avance ici, 30 fois par seconde, affichée ou non. Port de js/core/session.js.
// Un piéton n'en bloque jamais un autre, une place promise appartient toujours à quelqu'un,
// un devis n'est payé qu'une fois. L'ordre des tirages au sort fait partie des règles.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ClesEnMain
{
    public sealed class Devis { public string quoi, refus; public int i, rang; public double prix; public bool max; }
    public sealed class DevisBoost { public double prix; }
    public sealed class Nouvelle { public int lieu, unite; public double gain, prime, x, z; public bool neuf; public string nom; public Client client; public Devis devis; }
    public sealed class Accord { public double tele; public int car; }

    public sealed class Session
    {
        public const int HZ = 30, TRANCHES = 12, TRANCHE = 10 * HZ;
        public const double PAS = Site.marche / HZ, ECART = 1.3;
        public static readonly Dictionary<string, int> IDX = Site.lieux.Select((l, i) => (l.id, i)).ToDictionary(p => p.id, p => p.i);
        public static readonly int AGENCE = IDX["agence"], NOTAIRE = IDX["notaire"], GARAGE = IDX["garage"];
        public static readonly int[] BIENS = Enumerable.Range(0, Site.lieux.Length).Where(i => Site.lieux[i].role == "bien").ToArray();
        public static readonly double[] bureauX = { -1, -3.3, 1.3, -5.6, 3.6 };
        public static double BureauX(int i) => bureauX[i];
        public const double BureauZ = 2.1, BureauClient = 4.1;
        public static readonly Trajet FILE_AGENCE = new Trajet(new[] { -6.2, 5.6, 5, 5.6, 5, 12 }), FILE_NOTAIRE = new Trajet(new[] { 11, 2.5, 11, 5.3, 15.3, 5.3, 15.3, -14 });
        // Circulation. Un véhicule est une suite de disques : rayon, puis distance du centre au disque de tête.
        static void Gabarit(string t, out double r, out double nez) { if (t == "car") { r = 1.2; nez = 3.8; } else if (t == "camion") { r = 1.05; nez = 1.9; } else if (t == "tele") { r = 1.05; nez = 1.5; } else { r = .9; nez = 1.2; } }
        const double MAILLE = .9, JEU = .15, FAMILLE = .6;
        const int PATIENCE_AUTO = 12 * HZ, PATIENCE_PIED = 20 * HZ;   // au-delà, on passe avant ceux qui ne sont pas encore engagés
        public static int Patience(Client c) => 95 + c.air % 31;            // secondes de file acceptées : propres à chaque famille, fixées à son arrivée
        const int PORTE = 18; const double ENTREE = -50;                    // pas pour fermer la portière ; d'où arrive la toute première voiture
        public static long Ticks(double s) => (long)Math.Max(1, Js.Round(s * HZ));
        static double[] Inverse(double[] p) { var r = new double[p.Length]; for (int i = 0; i < p.Length; i += 2) { r[i] = p[p.Length - 2 - i]; r[i + 1] = p[p.Length - 1 - i]; } return r; }
        static List<double> Liste(params double[] p) => new List<double>(p);

        public Etat e;
        readonly List<Action<string, Nouvelle>> ecouteurs = new List<Action<string, Nouvelle>>();
        public bool illimite, vitrine;
        bool muet; DevisBoost offert;

        public Session(Etat etat = null, uint graine = 0)
        {
            e = etat ?? Neuf();
            if (graine != 0) e.graine = graine;
            if (etat != null) Verifier(); else Preparer();
        }
        Session(Etat complet, bool _) { e = complet; illimite = vitrine = true; }

        public static Etat Neuf()
        {
            var e = new Etat { schema = Site.schema, site = Site.id, pieces = Site.depart, revenus = new double[TRANCHES], portefeuille = new Portefeuille() };
            foreach (var l in Site.lieux)
            {
                e.lieux.Add(new EtatLieu { id = l.id, niveau = l.ouvert ? 1 : 0 });
                e.unites.Add(Unites(l.role == "bien" && l.ouvert ? l.niveaux[0].places : 0));
            }
            e.bureaux.Add(new Bureau()); e.signatures.Add(0);
            return e;
        }
        public static List<EtatUnite> Unites(int n) { var r = new List<EtatUnite>(); while (r.Count < n) r.Add(new EtatUnite()); return r; }

        // Une ville neuve ouvre prête et vide : la conseillère est à son bureau, personne n'est encore arrivé.
        void Preparer()
        {
            Embaucher(); Flotte();
            var a = e.agents[0]; a.ph = "bureau"; a.bureau = 0; a.x = BureauX(0); a.z = BureauZ; e.bureaux[0].agent = a.id;
        }
        // La vitrine « tout au maximum » montre au contraire une ville déjà pleine de monde.
        void Peupler()
        {
            Embaucher(); muet = true;
            for (int i = 150 * HZ; i > 0; i--) Pas();
            muet = false; Array.Clear(e.revenus, 0, e.revenus.Length);
            foreach (var l in e.lieux) { l.ventes = 0; l.recettes = 0; }
        }

        // Tout construit, pour regarder la fin du jeu. Jamais enregistré.
        public static Session Complete(Etat modele)
        {
            var e = Neuf();
            e.quartiers = 4; e.parking = 10; e.equipe = Site.lieux[AGENCE].equipe.Length + 1; e.honoraires = 5; e.objectif = Site.objectifs.Length; e.note = .95;
            e.nom = modele != null ? modele.nom : ""; e.ville = modele != null ? modele.ville : 0;
            if (modele != null) { e.portefeuille.couleurs = new List<string>(modele.portefeuille.couleurs); e.portefeuille.couleur = modele.portefeuille.couleur; }
            for (int i = 0; i < Site.lieux.Length; i++)
            {
                var l = Site.lieux[i]; var s = e.lieux[i];
                s.niveau = l.niveaux.Length; s.a = s.b = 5;
                if (l.role == "bien") e.unites[i] = Unites(l.niveaux[4].places);
            }
            while (e.bureaux.Count < 5) e.bureaux.Add(new Bureau());
            while (e.signatures.Count < 5) e.signatures.Add(0);
            var r = new Session(e, true);
            r.Flotte(); r.Peupler();
            return r;
        }

        void Verifier()
        {
            void Faux(bool ok, string quoi) { if (!ok) throw new InvalidDataException("Sauvegarde incompatible · " + quoi); }
            bool N(double v, double a, double b) => !double.IsNaN(v) && !double.IsInfinity(v) && v >= a && v <= b;
            Faux(e.schema == Site.schema && e.site == Site.id, "version");
            Faux(N(e.tic, 0, 1e12) && N(e.pieces, 0, 1e18) && N(e.gagne, 0, 1e18) && e.graine > 0, "compteurs");
            Faux(N(e.quartiers, 1, Site.quartiers.Length) && N(e.parking, 1, 10) && N(e.equipe, 1, Site.lieux[AGENCE].equipe.Length + 1) && N(e.honoraires, 1, 5), "domaine");
            Faux(e.lieux.Count == Site.lieux.Length && e.unites.Count == Site.lieux.Length && e.revenus.Length == TRANCHES, "contenu");
            for (int i = 0; i < e.lieux.Count; i++)
            {
                var l = Site.lieux[i]; var s = e.lieux[i];
                Faux(s.id == l.id && N(s.niveau, 0, l.niveaux.Length) && N(s.a, 1, 5) && N(s.b, 1, 5), l.nom);
                if (l.role == "bien") Faux(e.unites[i].Count == (s.niveau > 0 ? l.niveaux[s.niveau - 1].places : 0), "biens de " + l.nom);
            }
            Wallet.Valider(e.portefeuille);
            Faux(e.lieux[AGENCE].niveau > 0 && e.agents.Count <= e.equipe && e.bureaux.Count == Site.lieux[AGENCE].niveaux[e.lieux[AGENCE].niveau - 1].bureaux, "équipe");
            // Les promesses doivent être tenues par des personnes vivantes. Sinon la rue repart vide, la progression reste.
            var vivants = new Dictionary<int, Client>(); foreach (var c in e.clients) vivants[c.id] = c;
            var equipe = new HashSet<int>(e.agents.Select(a => a.id)); var cars = new HashSet<int>(e.vehicules.Select(v => v.id));
            bool sain = vivants.Count == e.clients.Count && equipe.Count == e.agents.Count && cars.Count == e.vehicules.Count;
            var promises = new HashSet<int>();
            for (int i = 0; i < e.unites.Count; i++) for (int k = 0; k < e.unites[i].Count; k++)
            {
                var u = e.unites[i][k];
                if (u.client == 0) continue;
                promises.Add(u.client);
                if (!vivants.TryGetValue(u.client, out var c) || c.lieu != i || c.unite != k) sain = false;
            }
            foreach (var c in e.clients)
            {
                if (c.agent != 0 && !equipe.Contains(c.agent)) sain = false;
                if (c.voiture != 0 && !cars.Contains(c.voiture)) sain = false;
                if (c.place >= 0 && !cars.Contains(c.auto)) sain = false;
                // Une famille qui revient sans acheter ne retient plus de bien : c'est normal, sa voiture la ramène.
                bool revient = c.ph == "retourVoiture" || c.ph == "trajet" && Voiture(c.voiture)?.revient == true;
                if (c.lieu >= 0 && !c.vente && !revient && !promises.Contains(c.id)) sain = false;
                if (c.pts != null && c.pts.p.Any(v => double.IsNaN(v) || double.IsInfinity(v))) sain = false;
            }
            if (!sain) Vider();
        }
        void Vider()
        {
            e.clients.Clear(); e.agents.Clear(); e.vehicules.Clear(); e.car = null;
            foreach (var b in e.bureaux) b.agent = b.client = 0;
            for (int i = 0; i < e.signatures.Count; i++) e.signatures[i] = 0;
            foreach (var us in e.unites) foreach (var u in us) { if (u.client != 0) u.Vider(); u.camion = 0; }
            Embaucher(); Flotte();
        }

        public void Ecouter(Action<string, Nouvelle> f) => ecouteurs.Add(f); public int Ecouteurs => ecouteurs.Count; public void Annoncer(string type, Nouvelle d) => Dire(type, d);   // essais
        void Dire(string type, Nouvelle d = null) { if (muet) return; foreach (var f in ecouteurs) f(type, d); }
        public double Hasard()
        {
            uint x = e.graine; x ^= x << 13; x ^= x >> 17; x ^= x << 5; e.graine = x != 0 ? x : 1;
            return (e.graine & 0xffffff) / (double)0x1000000;
        }

        // ---------------------------------------------------------------- un pas
        public void Pas()
        {
            e.tic++;
            if (e.tic % TRANCHE == 0) e.revenus[(int)(e.tic / TRANCHE % TRANCHES)] = 0;
            Arrivees();
            Travaux();
            Guichets();
            Rouler();
            for (int i = 0; i < e.clients.Count;) if (Avancer(e.clients[i])) i++; else e.clients.RemoveAt(i);
            foreach (var a in e.agents) AvancerAgent(a);
            Biens();
            if (e.car != null) AvancerAutocar();
            if (e.tic % HZ == 0) Objectifs();
            if (e.tic % (120 * HZ) == 0) Wallet.Echantillon(e.portefeuille, ParMinute, Plancher);
        }

        public double Attrait { get { double a = 0; for (int i = 0; i < e.lieux.Count; i++) if (e.lieux[i].niveau > 0) a += Site.lieux[i].attrait * (1 + .15 * (e.lieux[i].niveau - 1)); return a; } }
        public double Demande => 2.9 * (1 + .17 * Attrait) * (.6 + .5 * e.note);     // familles par minute

        void Arrivees()
        {
            if (e.tic >= e.passage)                          // la circulation du boulevard, sans arrêt
            {
                int n = 0; foreach (var w in e.vehicules) if (w.t == "passage") n++;
                var p = n < 5 ? Layout.Passer(Hasard() < .5 ? -1 : 1) : null; bool libre = p == null || EntreeLibre(p);
                if (p != null && libre) NouveauVehicule("passage", new Leg(p, 0));
                e.passage = e.tic + (libre ? Ticks(5 + Hasard() * 11) : HZ);
            }
            if (e.tic < e.prochaine) return;
            int place = PlaceLibre(); bool presque = Garees() >= Site.parking.places[e.parking - 1] * .8;      // presque plein : on vient moins souvent
            e.prochaine = e.tic + Ticks(60 / Demande * (.65 + .7 * Hasard()) * (presque ? 1.25 : 1));
            if (place < 0) { e.complets++; return; }
            // Un autocar arrêté passe d'abord : les familles en voiture patientent tant qu'il n'a pas vidé ses places.
            if (Attendus() >= (e.car == null || !e.car.arrive ? AttenteMax : e.car.reste > 0 ? FileMax : AttenteCar)) return;
            var t = Layout.Garer(place, e.parking);
            if (!EntreeLibre(t)) { e.prochaine = e.tic + 12; return; }
            var v = NouveauVehicule("client", new Leg(t, 0));
            v.place = place;
            if (e.tic < HZ) { while (v.x < ENTREE) { v.s++; Poser(v); } v.v = 8.5; }      // la toute première voiture entre aussitôt à l'écran
        }
        public int Garees() { int n = 0; foreach (var v in e.vehicules) if (v.t == "client" && v.place >= 0) n++; return n; }
        // Personne n'apparaît sur un véhicule qui vient d'entrer.
        bool EntreeLibre(Trajet t) { foreach (var v in e.vehicules) if (v.ph == "route" && (v.x - t.p[0]) * (v.x - t.p[0]) + (v.z - t.p[1]) * (v.z - t.p[1]) < 200) return false; return true; }
        // Le parking se remplit par rangées continues, depuis l'entrée. Le numéro d'une place ne change jamais : une voiture garée ne bouge pas.
        public int PlaceLibre()
        {
            foreach (int i in Layout.Rangees(Site.parking.places[e.parking - 1]))
            {
                bool pris = false;
                foreach (var v in e.vehicules) if (v.t == "client" && v.place == i) { pris = true; break; }
                if (!pris) return i;
            }
            return -1;
        }
        public int Attendus()
        {
            int n = 0;
            foreach (var c in e.clients) if (c.ph == "venir" || c.ph == "rang" || c.ph == "file") n++;
            foreach (var v in e.vehicules) if (v.t == "client" && v.ph == "route" && !v.sort) n++;
            return n;
        }
        const int PLACES = 12;                              // familles qui tiennent dans la file dessinée, sans se superposer
        public int AttenteMax => FileMax + e.lieux[AGENCE].niveau * 2;
        public int AttenteCar => Math.Min(AttenteMax, PLACES);
        public int FileMax => Site.lieux[AGENCE].niveaux[e.lieux[AGENCE].niveau - 1].file;

        Client Famille(int place, int auto)
        {
            double h = Hasard();
            var c = new Client { id = e.numero++, n = h < .3 ? 1 : h < .72 ? 2 : 3, air = (int)Math.Floor(Hasard() * 1e6), place = place, auto = auto, depuis = e.tic };
            e.clients.Add(c);
            return c;
        }

        // ---------------------------------------------------------------- véhicules
        Vehicule NouveauVehicule(string t, Leg leg)
        {
            var v = new Vehicule { id = e.numero++, t = t, legs = new[] { leg }, air = (int)Math.Floor(Hasard() * 1e6) };
            Poser(v); e.vehicules.Add(v);
            return v;
        }
        static void Poser(Vehicule v)
        {
            var l = v.legs[v.i < v.legs.Length ? v.i : v.legs.Length - 1]; Layout.Situer(l.p, v.s, out var o);
            v.x = o.x; v.z = o.z; v.dx = l.r != 0 ? -o.dx : o.dx; v.dz = l.r != 0 ? -o.dz : o.dz;
        }
        // Un véhicule garé repart : il attend que sa manœuvre soit libre.
        void Envoyer(Vehicule v, params Leg[] legs) { v.legs = legs; v.i = 0; v.s = 0; v.v = 0; v.ph = "route"; v.pret = e.tic; }
        // ---------------------------------------------------------------- circulation
        // Chacun réserve ce qu'il lui faut pour s'arrêter ; un piéton engagé réserve la fin de sa traversée.
        // On n'avance que dans un espace libre : personne ne passe donc à travers personne.
        // Tout se recalcule à chaque pas à partir de l'état : rien de plus à sauver.
        class Disques
        {
            public double[] p = new double[64]; public int n; public double x, z, portee;
            public void Mettre(ref int i, double a, double b) { if (i + 2 > p.Length) Array.Resize(ref p, p.Length * 2); p[i++] = a; p[i++] = b; }
        }
        sealed class Zone : Disques { public int m, rang; public Vehicule v; public double r; public long veut; public bool presse; }
        sealed class Traversee : Disques { public bool engage; }
        sealed class Passant { public Marcheur c; public double x, z, dx, dz; }
        readonly List<Zone> zones = new List<Zone>(); readonly List<Traversee> pietons = new List<Traversee>(); readonly List<Passant> bords = new List<Passant>(), marcheurs = new List<Passant>();
        readonly List<Disques> pres = new List<Disques>(); readonly List<int> presN = new List<int>(); int nz, np, nb, nm;
        static T Neuve<T>(List<T> l, int i) where T : new() { while (l.Count <= i) l.Add(new T()); return l[i]; }

        // Point du trajet à `m` mètres devant, prolongé tout droit au bout.
        static void Devant(Vehicule v, double m, out Lieudit ou)
        {
            var p = v.legs[v.i].p; double l = Layout.Longueur(p), u = v.s + m;
            if (u <= l) Layout.Situer(p, u, out ou); else { Layout.Situer(p, l, out ou); ou.x += ou.dx * (u - l); ou.z += ou.dz * (u - l); }
        }
        // Disques occupés : la caisse, puis la distance d'arrêt (n), puis le chemin des prochaines secondes (m).
        // Une marche arrière réserve toute sa manœuvre : elle ne s'interrompt pas au milieu de l'allée.
        static void Reserver(Vehicule v, Zone z)
        {
            Gabarit(v.t, out double r, out double nez); var leg = v.legs[v.i]; bool rec = leg.r != 0; double sx = rec ? -v.dx : v.dx, sz = rec ? -v.dz : v.dz;
            double reste = Layout.Longueur(leg.p) - v.s, bout = nez + (rec || !v.sort && v.t != "passage" ? reste : 1e9);
            double dur = rec ? bout : Math.Min(bout, nez + v.v * v.v / 18 + .3), loin = Math.Min(bout, dur + Math.Max(v.v * 1.6, 8));
            int n = 0; Lieudit o;
            for (double k = nez; k > 0; k -= MAILLE) z.Mettre(ref n, v.x - sx * k, v.z - sz * k);
            for (double m = 0; m < dur; m += MAILLE) { Devant(v, m, out o); z.Mettre(ref n, o.x, o.z); }
            Devant(v, dur, out o); z.Mettre(ref n, o.x, o.z); z.n = n;
            for (double m = dur + MAILLE; m < loin; m += MAILLE) { Devant(v, m, out o); z.Mettre(ref n, o.x, o.z); }
            z.m = n; z.v = v; z.r = r; z.x = v.x; z.z = v.z; z.portee = loin + nez + r; z.veut = v.pret; z.rang = v.t == "passage" ? 0 : 1;
            z.presse = v.gene >= PATIENCE_AUTO || v.pret > 0;
        }
        static bool Touche(double[] p, int n, double x, double z, double d) { d *= d; for (int i = 0; i < n; i += 2) { double ex = p[i] - x, ez = p[i + 1] - z; if (ex * ex + ez * ez < d) return true; } return false; }
        static bool Dedans(Zone z, Disques w, int n, double rayon) { for (int i = 0; i < z.n; i += 2) if (Touche(w.p, n, z.p[i], z.p[i + 1], z.r + rayon + JEU)) return true; return false; }

        // Ceux qui marchent : les engagés réservent leur traversée, ceux qui attendent se rangent au bord.
        void Relever()
        {
            int q = e.quartiers; np = nb = nm = 0;
            foreach (var c in e.clients) if (c.pts != null) ReleverUn(c, c.agent != 0 ? 1.6 : 0, q);
            foreach (var a in e.agents) if (a.pts != null) ReleverUn(a, 0, q);
        }
        void ReleverUn(Marcheur c, double avance, int q)
        {
            Layout.Situer(c.pts, c.s, out var o);
            var w = Neuve(marcheurs, nm++); w.c = c; w.x = o.x; w.z = o.z; w.dx = o.dx; w.dz = o.dz;
            var k = Layout.Coupes(c.pts, q); int i = 0;
            while (i < k.Length && k[i + 1] + .9 < c.s) i += 2;
            if (i >= k.Length) return;
            bool engage = c.s >= k[i] - avance; double fin = k[i + 1];
            for (int j = i + 2; j < k.Length && k[j] - avance <= c.s; j += 2) fin = k[j + 1];
            if (engage && c.att != 0) fin = Math.Min(fin, c.s);
            if (c.att != 0) { var b = Neuve(bords, nb++); Layout.Situer(c.pts, k[i], out o); b.c = c; b.x = o.x; b.z = o.z; }
            if (!engage && !(c.att != 0 && e.tic - c.att >= PATIENCE_PIED)) return;
            var f = Neuve(pietons, np++);
            int n = 0; f.x = w.x; f.z = w.z; f.engage = engage;
            double a = Math.Max(Math.Max(k[i] - avance, engage ? c.s - .9 : 0), 0); f.portee = fin - a + 4;
            for (double s = a; ; s += FAMILLE) { Layout.Situer(c.pts, Math.Min(s, fin), out o); f.Mettre(ref n, o.x, o.z); if (s >= fin) break; }
            f.n = n;
        }
        // Au bord : on attend si un véhicule n'a plus la place de s'arrêter. Ceux qui attendent font la queue.
        bool AuBord(Marcheur c, double avance)
        {
            var k = Layout.Coupes(c.pts, e.quartiers); int i = 0;
            while (i < k.Length && k[i] - avance <= c.s) i += 2;
            if (i >= k.Length) { c.att = 0; return false; }
            double d = k[i] - avance - .35 - c.s;
            if (d > 6) { c.att = 0; return false; }
            Layout.Situer(c.pts, k[i], out var o); double bx = o.x, bz = o.z; int rang = 0;
            for (int j = 0; j < nb; j++) { var b = bords[j]; if (b.c != c && b.c.att != 0 && (c.att == 0 || b.c.att < c.att || b.c.att == c.att && b.c.id < c.id) && Math.Abs(b.x - bx) + Math.Abs(b.z - bz) < 1.5) rang++; }
            if (d > rang * 1.1) return false;
            // Devant le garage les voitures vont au pas : trois secondes suffisent, ensuite on contourne.
            Layout.Situer(c.pts, k[i] + .1, out o); if (c.att != 0 && e.tic - c.att > 3 * HZ && Layout.Manoeuvre(o.x, o.z)) return false;
            bool patient = c.att != 0 && e.tic - c.att >= PATIENCE_PIED; double a = Math.Max(0, k[i] - avance), f = k[i + 1];
            Position(c, out double cx, out double cz);
            for (int j = 0; j < nz; j++)
            {
                var w = zones[j]; int n = w.presse && !patient ? w.m : w.veut != 0 ? 0 : w.n;
                if (i > 0 && Touche(w.p, w.m, cx, cz, w.r + FAMILLE + JEU + .1)) continue;      // devant le garage, sur le chemin d'une voiture : on se dégage
                if (n == 0 || Math.Abs(w.x - bx) > w.portee + f - a + 2 || Math.Abs(w.z - bz) > w.portee + f - a + 2) continue;
                for (double s = a; ; s += FAMILLE)
                {
                    Layout.Situer(c.pts, Math.Min(s, f), out o);
                    if (Touche(w.p, n, o.x, o.z, w.r + FAMILLE + JEU)) { if (c.att == 0) c.att = e.tic; return true; }
                    if (s >= f) break;
                }
            }
            c.att = 0;
            return false;
        }
        static void Position(Marcheur c, out double x, out double z) { if (c is Client k) { x = k.x; z = k.z; } else { var a = (Agent)c; x = a.x; z = a.z; } }
        // Deux familles sur le même chemin au même instant : celle de derrière laisse un pas d'écart, sans jamais s'arrêter.
        bool Serre(Marcheur c)
        {
            Layout.Situer(c.pts, c.s, out var o);
            for (int j = 0; j < nm; j++)
            {
                var w = marcheurs[j]; if (w.c == c || w.c.att != 0 || w.dx * o.dx + w.dz * o.dz < .8) continue;
                double ex = w.x - o.x, ez = w.z - o.z, d = ex * o.dx + ez * o.dz;
                if (d > 1.25 || d < 0 || Math.Abs(ex * o.dz - ez * o.dx) > .5 || d < .01 && w.c.id > c.id) continue;
                return true;
            }
            return false;
        }
        // Deux chemins qui se croisent : celui qui est déjà sur le chemin de l'autre finit de passer.
        // Sinon le boulevard passe avant, puis le plus ancien. Personne ne s'arrête ainsi en travers.
        static bool Cede(Zone z, Zone w)
        {
            if (w.veut != 0) return false;
            bool moi = Dedans(z, w, w.m, w.r), lui = Dedans(w, z, z.m, z.r);
            return moi != lui ? lui : !moi && (w.rang < z.rang || w.rang == z.rang && w.v.id < z.v.id);
        }
        // Prêt à quitter une place : on part quand la manœuvre est libre d'un bout à l'autre.
        // Après douze secondes la place est réservée : ceux qui arrivent s'arrêtent avant, les piétons aussi.
        bool Partir(Vehicule v, Zone z)
        {
            Gabarit(v.t, out double r, out double nez); bool vieux = e.tic - v.pret >= PATIENCE_AUTO; double bout = v.legs[0].r != 0 ? Layout.Longueur(v.legs[0].p) : 9;
            for (double m = 0; ; m += MAILLE)
            {
                Devant(v, Math.Min(m, bout) + nez, out var o);
                for (int j = 0; j < nz; j++)
                {
                    var w = zones[j]; if (w == z || w.veut != 0 && (w.veut > v.pret || w.veut == v.pret && w.v.id > v.id)) continue;
                    if (Touche(w.p, vieux ? w.n : w.m, o.x, o.z, r + w.r + JEU)) return false;
                }
                for (int j = 0; j < np; j++) { var f = pietons[j]; if ((f.engage || !vieux) && Touche(f.p, f.n, o.x, o.z, r + FAMILLE + JEU)) return false; }
                if (m >= bout) return true;
            }
        }
        void Rouler()
        {
            var vs = e.vehicules; bool travaux = e.parkingFin != 0 && e.tic >= e.parkingFin;
            Relever(); nz = 0;
            foreach (var v in vs) if (v.ph == "route" && (v.pret == 0 || e.tic - v.pret >= PATIENCE_AUTO)) Reserver(v, Neuve(zones, nz++));
            for (int i = 0; i < vs.Count; i++)
            {
                var v = vs[i];
                if (v.ph != "route") continue;
                Zone z = null; for (int j = 0; j < nz; j++) if (zones[j].v == v) { z = zones[j]; break; }
                if (v.pret != 0)
                {
                    if (v.t != "camion" && v.t != "tele" && e.tic - v.pret < PORTE || !Partir(v, z)) continue;
                    v.pret = 0; if (v.t == "client") v.liberer = e.tic + 90;
                    if (z == null) z = Neuve(zones, nz++);
                    Reserver(v, z);
                }
                var pts = v.legs[v.i].p; bool rec = v.legs[v.i].r != 0;
                double l = Layout.Longueur(pts), reste = l - v.s, sx = rec ? -v.dx : v.dx, sz = rec ? -v.dz : v.dz;
                double but = rec ? 2.6 : Math.Abs(v.x) > 66 ? 12 : v.t == "agence" ? Allure : v.t == "client" ? 8.5 : 8;
                bool fin = v.i == v.legs.Length - 1 && !v.sort;
                if (travaux && v.t == "client" && !v.sort && v.x < -46 && v.x > -60) but = Math.Min(but, Math.Max(0, (-47 - v.x) * .6));   // attend l'ouverture du parking
                if (fin) but = Math.Min(but, Math.Max(.8, Math.Sqrt(2 * 4 * reste)));
                // dans un virage on ralentit
                Layout.Situer(pts, v.s + 3.5, out var o);
                double vir = (rec ? -1 : 1) * (o.dx * v.dx + o.dz * v.dz);
                if (vir < .97) but = Math.Min(but, 4.4);
                // jusqu'où la voie est-elle libre ?
                Gabarit(v.t, out double r, out double nez); double vise = Math.Min(but, v.v + 1), loin = vise * vise / 7.2 + MAILLE;
                int n = 0, frein = 0; double jeu = v.bloque > 45 ? JEU - .4 : JEU;   // à l'arrêt depuis un moment : on se faufile
                                                                                     // frein : 1 un piéton, 2 un véhicule
                pres.Clear(); presN.Clear();
                if (v.force > 0) v.force--;
                else for (int j = 0; j < nz; j++)
                {
                    var w = zones[j]; double d = w.portee + loin + nez + r + 1;
                    if (w.v == v || Math.Abs(w.x - v.x) > d || Math.Abs(w.z - v.z) > d) continue;
                    if (w.veut != 0 && Dedans(z, w, w.n, w.r)) continue;   // déjà dans la place demandée : on en sort
                    pres.Add(w); presN.Add(Cede(z, w) ? w.m : w.n); n++;
                }
                int nv = n; double scan = rec || fin ? Math.Min(loin, reste) : loin;
                for (int j = 0; j < np; j++) { var f = pietons[j]; double d = f.portee + loin + nez + r + 1; if (Math.Abs(f.x - v.x) < d && Math.Abs(f.z - v.z) < d && (f.engage || !Dedans(z, f, f.n, FAMILLE))) { pres.Add(f); n++; } }
                double libre = loin;
                for (double m = 0; m <= scan && n > 0 && frein == 0; m += MAILLE)
                {
                    Devant(v, m + nez, out o);
                    for (int j = 0; j < n; j++)
                    {
                        var w = pres[j]; if (w == null) continue;
                        var a = j < nv ? (Zone)w : null; bool auto = a != null; double d = r + (auto ? jeu + a.r : JEU + FAMILLE); int nn = auto && m > 0 ? presN[j] : w.n;
                        if (!Touche(w.p, nn, o.x, o.z, m > 0 ? d : r + (auto ? a.r : FAMILLE) - .3)) continue;
                        // déjà l'un dans l'autre : celui qui est derrière attend, l'autre s'en va
                        double av = (w.x - v.x) * sx + (w.z - v.z) * sz;
                        if (m == 0 && auto && (av < .01 && a.v.id > v.id || av < -.01)) { pres[j] = null; continue; }
                        frein = auto ? 2 : 1; libre = Math.Max(0, m - MAILLE); break;
                    }
                }
                if (frein != 0) but = Math.Min(but, libre <= 0 ? 0 : Math.Sqrt(10 * libre) * .85);
                if (but < .25 && v.v < .3) { if (frein == 1) v.gene++; else if (frein == 2 && ++v.bloque > 8 * HZ) { v.bloque = 0; v.force = 45; } } else if (v.v > 1) v.bloque = v.gene = 0;
                v.v = but > v.v ? Math.Min(but, v.v + 4.5 / HZ) : Math.Max(but, v.v - 9.0 / HZ);
                v.s += v.v / HZ;
                if (v.s >= l - .02)
                {
                    if (v.i < v.legs.Length - 1) { v.i++; v.s = 0; v.v = rec ? 0 : v.v; }
                    else { v.s = l; v.v = 0; Poser(v); z.n = z.m = 0; Arrive(v); continue; }
                }
                Poser(v); Reserver(v, z);
            }
            for (int i = vs.Count - 1; i >= 0; i--) if (vs[i].ph == "parti") vs.RemoveAt(i);
        }
        void Arrive(Vehicule v)
        {
            if (v.sort || v.t == "passage") { v.ph = "parti"; return; }
            v.ph = "range";
            if (v.t == "client")
            {
                var c = Famille(v.place, v.id);
                c.pts = new Trajet(Liste(Layout.Descendre(v.place)).Puis(Layout.Pieton(Layout.PORTES.traversee, Layout.PORTES.agence, e.quartiers), 2)); c.s = 0;
            }
            else if (v.t == "agence")
            {
                Client c = null; foreach (var k in e.clients) if (k.voiture == v.id) { c = k; break; }
                if (v.revient)
                {
                    v.revient = false;
                    if (c != null) DescendreGarage(c, v);
                }
                else if (c != null)
                {
                    var l = Site.lieux[c.lieu]; var u = l.unites[c.unite]; var q = l.quais[c.quai];
                    c.ph = "approche"; c.pts = new Trajet(Vers(Liste(Layout.Pieton(q.pied, u.trottoir, e.quartiers)), u)); c.s = 0;
                }
            }
            else if (v.t == "camion") { v.ph = "decharge"; v.fin = e.tic + Ticks(7); }
            else if (v.t == "car") { e.car.arrive = true; e.car.suivant = e.tic + 15; }
            else if (v.t == "tele") Dire("tele");
        }
        // Portière d'un véhicule garé : ouverte tant que quelqu'un en descend ou y monte, fermée avant de rouler.
        public bool Portiere(Vehicule v)
        {
            if (v.ph == "route" || v.ph == "parti") return false;
            foreach (var c in e.clients)
            {
                if (c.pts == null) continue;
                bool sort = c.s < 2.4, monte = Layout.Longueur(c.pts) - c.s < 2.4;
                if (v.t == "client") { if (c.auto == v.id && (c.ph == "venir" && sort || c.ph == "reprise" && monte)) return true; }
                else if (v.t == "car") { if (c.place == -2 && (c.ph == "venir" && sort || c.ph == "reprise" && monte)) return true; }
                else if (c.voiture == v.id && (c.ph == "approche" && sort || (c.ph == "versVoiture" || c.ph == "retourVoiture") && monte)) return true;
            }
            return false;
        }
        // Du trottoir à la porte, et retour.
        static List<double> Vers(List<double> p, Unite u) { foreach (var q in u.via) p.Puis(q); return p.Puis(u.porte); }
        static List<double> Sortie(Unite u) { var p = Liste(u.porte); for (int i = u.via.Length - 1; i >= 0; i--) p.Puis(u.via[i]); return p.Puis(u.trottoir); }
        public void Flotte()
        {
            int n = e.lieux[GARAGE].niveau > 0 ? Site.lieux[GARAGE].niveaux[e.lieux[GARAGE].niveau - 1].voitures : 0;
            for (int k = e.vehicules.Count(v => v.t == "agence"); k < n; k++)
            {
                var b = Layout.BOX(k); var v = NouveauVehicule("agence", new Leg(new Trajet(new[] { b[0] - .01, b[1], b[0], b[1] }), 0));
                v.ph = "range"; v.box = k; v.s = .01; Poser(v);
            }
        }

        // ---------------------------------------------------------------- clients
        bool Avancer(Client c)
        {
            if (c.pts != null)
            {
                if (AuBord(c, c.agent != 0 ? 1.6 : 0)) return true;
                c.s += (c.ph == "reprise" ? PAS * 1.08 : PAS) * (Serre(c) ? .7 : 1);
                double l = Layout.Longueur(c.pts);
                Layout.Situer(c.pts, c.s, out var o); c.x = o.x; c.z = o.z;
                if (c.s < l) return true;
                c.s = l; c.pts = null;
                return Etape(c);
            }
            switch (c.ph)
            {
                case "file": case "fileNotaire":
                {
                    double but = Rang(c) * ECART;
                    if (c.s > but) c.s = Math.Max(but, c.s - PAS * .8);
                    Layout.Situer(c.ph == "file" ? FILE_AGENCE : FILE_NOTAIRE, c.s, out var o); c.x = o.x; c.z = o.z;
                    if (c.ph == "file" && e.tic - c.depuis > Ticks(Patience(c))) Decevoir(c);
                    return true;
                }
                case "bureau": if (e.tic >= c.jusqua) PartirVisiter(c); return true;
                case "visite": if (e.tic >= c.jusqua) Decider(c); return true;
                case "doute": if (e.tic >= c.jusqua) { c.humeur = 0; FinVisite(c, false); } return true;
                case "signe": if (e.tic >= c.jusqua) Signer(c); return true;
                case "reprise": return Etape(c);
            }
            return true;
        }
        // Le rang compte aussi ceux qui marchent encore vers leur place : personne ne se superpose.
        int Rang(Client c)
        {
            bool n = c.ph == "fileNotaire" || c.ph == "rangNotaire"; int r = 0;
            foreach (var d in e.clients) if (d.rang < c.rang && (n ? d.ph == "fileNotaire" || d.ph == "rangNotaire" : d.ph == "file" || d.ph == "rang")) r++;
            return r;
        }
        Vehicule Voiture(int id) { foreach (var v in e.vehicules) if (v.id == id) return v; return null; }
        Agent Conseiller(int id) { foreach (var a in e.agents) if (a.id == id) return a; return null; }
        // Le trajet en cours vient de finir : que fait-on ici ?
        bool Etape(Client c)
        {
            switch (c.ph)
            {
                case "venir": c.rang = e.numero++; c.ph = "rang"; c.depuis = e.tic; VerFile(c, false); return true;
                case "rang": c.ph = "file"; c.s = c.suite; return true;
                case "verBureau": c.ph = "bureau"; c.depuis = e.tic; c.jusqua = e.tic + Ticks(Site.lieux[AGENCE].secondes); return true;
                case "versVoiture":
                {
                    var v = Voiture(c.voiture); var r = Layout.AllerBien(v.box, Site.lieux[c.lieu].quais[c.quai], e.quartiers);
                    Envoyer(v, new Leg(r.recul, 1), new Leg(r.route, 0)); c.ph = "trajet"; return true;
                }
                case "approche": case "marche":
                    c.ph = "visite"; c.depuis = e.tic; c.jusqua = e.tic + Ticks(Site.lieux[c.lieu].visite); e.visites++; return true;
                case "retourVoiture":
                {
                    var v = Voiture(c.voiture);
                    Envoyer(v, new Leg(Layout.Rentrer(v.box, Site.lieux[c.lieu].quais[c.quai], e.quartiers), 0)); v.revient = true; c.ph = "trajet";
                    Dire("demarre", new Nouvelle { x = v.x, z = v.z });
                    return true;
                }
                case "versNotaire": c.rang = e.numero++; c.ph = "rangNotaire"; VerFile(c, true); return true;
                case "rangNotaire": c.ph = "fileNotaire"; c.s = c.suite; return true;
                case "entreNotaire": c.ph = "signe"; c.depuis = e.tic; c.jusqua = e.tic + Ticks(DureeNotaire()); return true;
                case "reprise":
                {
                    if (c.place == -2) { if (e.car != null) e.car.revenus++; return false; }
                    var v = Voiture(c.auto);
                    if (v != null && e.parkingFin != 0 && e.tic >= e.parkingFin) return true;      // une seconde de patience : l'enrobé sèche
                    if (v != null) { Envoyer(v, new Leg(Layout.Reculer(v.place), 1), new Leg(Layout.Quitter(v.place, e.parking), 0)); v.sort = true; }
                    return false;
                }
            }
            return true;
        }
        void VerFile(Client c, bool notaire)
        {
            c.ph = notaire ? "rangNotaire" : "rang";
            var de = notaire ? Layout.PORTES.notaire : Layout.PORTES.agence; var file = notaire ? FILE_NOTAIRE : FILE_AGENCE;
            c.suite = Math.Min(Rang(c) * ECART, Layout.Longueur(file)); Layout.Situer(file, c.suite, out var o);
            c.pts = Layout.Net(Liste(de[0], de[1], o.x, o.z)); c.s = 0;
        }

        // Qui est servi : une famille avance si un conseiller est au bureau et si un bien est libre.
        void Guichets()
        {
            foreach (var v in e.vehicules) if (v.liberer != 0 && e.tic >= v.liberer) { v.place = -1; v.liberer = 0; }
            var tete = Tete("file");
            if (tete != null && tete.s < .4) for (int i = 0; i < e.bureaux.Count; i++)
            {
                var b = e.bureaux[i]; var a = b.agent != 0 ? Conseiller(b.agent) : null;
                if (b.client != 0 || a == null || a.ph != "bureau") continue;
                Choisir(out int l, out int u);
                if (l < 0) break;
                var x = e.unites[l][u]; x.e = "reserve"; x.client = tete.id; x.depuis = e.tic;
                tete.lieu = l; tete.unite = u; tete.agent = a.id; tete.bureau = i; b.client = tete.id;
                tete.ph = "verBureau"; tete.pts = Layout.Net(Liste(tete.x, tete.z, BureauX(i), 4.9, BureauX(i), BureauClient)); tete.s = 0;
                break;
            }
            var n = Tete("fileNotaire");
            if (n != null && n.s < .4) for (int i = 0; i < e.signatures.Count; i++) if (e.signatures[i] == 0)
            {
                e.signatures[i] = n.id; n.ph = "entreNotaire"; n.pts = new Trajet(new[] { n.x, n.z, 11, 1.5 }); n.s = 0; break;
            }
        }
        Client Tete(string ph) { Client t = null; foreach (var c in e.clients) if (c.ph == ph && (t == null || c.rang < t.rang)) t = c; return t; }
        // Le bien libre dans l'ensemble le moins chargé, avec une préférence légère pour les plus beaux.
        void Choisir(out int mieux, out int unite)
        {
            mieux = unite = -1; double score = -9;
            foreach (int i in BIENS)
            {
                var us = e.unites[i]; int libres = 0, k = -1;
                for (int j = 0; j < us.Count; j++) if (us[j].e == "libre") { libres++; if (k < 0 || us[j].depuis < us[k].depuis) k = j; }
                if (libres == 0) continue;
                double s = (double)libres / us.Count + .07 * Math.Log(Site.lieux[i].commission) + Hasard() * .3;
                if (s > score) { score = s; mieux = i; unite = k; }
            }
        }

        void PartirVisiter(Client c)
        {
            var l = Site.lieux[c.lieu]; var u = l.unites[c.unite]; var a = Conseiller(c.agent); double wx = BureauX(c.bureau);
            e.bureaux[c.bureau] = new Bureau();
            a.ph = "suit"; a.client = c.id; a.pts = null; a.bureau = -1;
            var debut = Liste(wx, BureauClient, wx, 4.75).Puis(Layout.PORTES.agenceSortie);
            var pied = Layout.Pieton(Layout.PORTES.agenceSortie, u.trottoir, e.quartiers);
            Vehicule v = null; int q = -1;
            if (Layout.Longueur(new Trajet(pied)) > 45) v = VoitureLibre(c.lieu, out q);
            if (v != null)
            {
                var b = Layout.BOX(v.box);
                v.ph = "attend"; c.voiture = v.id; c.quai = q; c.ph = "versVoiture";
                c.pts = Layout.Net(debut.Puis(Layout.Pieton(Layout.PORTES.agenceSortie, Layout.PORTES.garage, e.quartiers), 2).Puis(new[] { -15.2, b[1], -14.2, b[1] + .9 }));
            }
            else { c.ph = "marche"; c.pts = Layout.Net(Vers(debut.Puis(pied, 2), u)); }
            c.s = 0;
        }
        Vehicule VoitureLibre(int l, out int q)
        {
            q = -1; Vehicule v = null;
            foreach (var k in e.vehicules)
            {
                if (k.t != "agence" || k.ph != "range") continue;
                bool pris = false; foreach (var c in e.clients) if (c.voiture == k.id) { pris = true; break; }
                if (!pris) { v = k; break; }
            }
            if (v == null) return null;
            q = QuaiLibre(l);
            return q < 0 || Layout.AllerBien(v.box, Site.lieux[l].quais[q], e.quartiers) == null ? null : v;
        }
        // Une place dont les voisines sont vides, sinon n'importe laquelle. Un camion attend une place sans voisin : il ne peut pas se glisser entre deux véhicules.
        bool Pris(int l, int i)
        {
            if (i < 0 || i >= Site.lieux[l].quais.Length) return false;
            foreach (var c in e.clients) if (c.lieu == l && c.quai == i) return true;
            foreach (var v in e.vehicules) if (v.t == "camion" && v.lieu == l && v.quai == i) return true;
            return false;
        }
        int QuaiLibre(int l, bool seul = false)
        {
            int secours = -1;
            for (int i = 0; i < Site.lieux[l].quais.Length; i++) if (!Pris(l, i)) { if (!Pris(l, i - 1) && !Pris(l, i + 1)) return i; if (secours < 0) secours = i; }
            return seul ? -1 : secours;
        }
        public double Chance(int i) => Math.Min(1, .6 + .09 * (e.lieux[i].a - 1));
        void Decider(Client c)
        {
            if (e.ventes < 3 && e.ville == 0 || Hasard() < Chance(c.lieu)) { Conclure(c); return; }
            // Une hésitation se rattrape : un appui dans la zone verte emporte la vente, mieux payée.
            c.ph = "doute"; c.depuis = e.tic; c.jusqua = e.tic + Ticks(7); c.zone = .2 + Hasard() * .45;
            var u = Site.lieux[c.lieu].unites[c.unite]; c.x = u.porte[0]; c.z = u.porte[1] + .8;
            Dire("doute", new Nouvelle { client = c, lieu = c.lieu, unite = c.unite });
        }
        public double Aiguille(Client c, double plus = 0) { double t = (e.tic + plus - c.depuis) / 66 % 2; return t > 1 ? 2 - t : t; }
        public bool? Negocier(int id, double plus = 0)
        {
            Client c = null; foreach (var k in e.clients) if (k.id == id) { c = k; break; }
            if (c == null || c.ph != "doute") return null;
            double a = Aiguille(c, plus); bool ok = a >= c.zone - .035 && a <= c.zone + .285;
            if (ok) { c.bonus = 1.25; Conclure(c); } else { c.humeur = -1; FinVisite(c, false); }
            return ok;
        }
        public void Conclure(Client c)
        {
            var u = e.unites[c.lieu][c.unite];
            c.vente = true; c.humeur = 1; u.e = "vendu"; u.client = 0; u.depuis = e.tic; u.fin = e.tic + Ticks(Site.lieux[c.lieu].sejour); u.camion = 1;
            Dire("coeur", new Nouvelle { lieu = c.lieu, unite = c.unite });
            FinVisite(c, true);
        }
        void FinVisite(Client c, bool vendu)
        {
            var l = Site.lieux[c.lieu]; var u = l.unites[c.unite]; var a = Conseiller(c.agent);
            if (!vendu) { var x = e.unites[c.lieu][c.unite]; x.e = "libre"; x.client = 0; x.depuis = e.tic; e.note = Math.Max(.1, e.note - .006); }
            var sortie = Sortie(u);
            if (c.voiture != 0) { c.ph = "retourVoiture"; c.pts = Layout.Net(sortie.Puis(Layout.Pieton(u.trottoir, l.quais[c.quai].pied, e.quartiers), 2)); }
            else
            {
                a.ph = "retour"; a.client = 0; a.s = 1.2;
                a.pts = Layout.Net(new List<double>(sortie).Puis(Layout.Pieton(u.trottoir, Layout.PORTES.agencePorte, e.quartiers), 2).Puis(new[] { 5.1, -1 }));
                c.agent = 0; Suite(c, sortie, u.trottoir);
            }
            c.s = 0;
        }
        void Suite(Client c, List<double> sortie, double[] de)      // chez le notaire, ou retour à la voiture
        {
            if (c.vente) { c.ph = "versNotaire"; c.pts = Layout.Net(sortie.Puis(Layout.Pieton(de, Layout.PORTES.notaire, e.quartiers), 2)); }
            else RentrerChezSoi(c, sortie, de);
        }
        void RentrerChezSoi(Client c, List<double> sortie, double[] de)
        {
            c.ph = "reprise"; c.s = 0; c.lieu = -1; c.unite = -1; c.quai = -1;
            if (c.place == -2) c.pts = Layout.Net(sortie.Puis(Layout.Pieton(de, Layout.PORTES.car, e.quartiers), 2));
            else c.pts = Layout.Net(sortie.Puis(Layout.Pieton(de, Layout.PORTES.traversee, e.quartiers), 2).Puis(Inverse(Layout.Descendre(c.place)), 2));
        }
        void DescendreGarage(Client c, Vehicule v)
        {
            var b = Layout.BOX(v.box); var a = Conseiller(c.agent); var g = Layout.PORTES.garage;
            var sortie = Liste(-14.2, b[1] + .9, -15.2, b[1]).Puis(g);
            if (a != null) { a.ph = "retour"; a.client = 0; a.s = 1.2; a.pts = Layout.Net(new List<double>(sortie).Puis(Layout.Pieton(g, Layout.PORTES.agencePorte, e.quartiers), 2).Puis(new[] { 5.1, -1 })); }
            c.voiture = 0; c.agent = 0; c.quai = -1; c.s = 0;
            Suite(c, sortie, g);
        }
        void Decevoir(Client c)
        {
            e.perdus++; e.note = Math.Max(.1, e.note - .035); c.humeur = -1;
            RentrerChezSoi(c, Liste(c.x, c.z, c.x, Layout.nord), new[] { 3.4, Layout.nord });
            c.pts = Layout.Net(Liste(c.x, c.z).Puis(c.pts.p, 2));
        }
        void Signer(Client c)
        {
            int i = c.lieu; double gain = illimite && vitrine ? 0 : Gain(Commission(i) * c.bonus);
            int k = e.signatures.IndexOf(c.id); if (k >= 0) e.signatures[k] = 0;
            e.pieces += gain; e.gagne += gain; e.ventes++; e.lieux[i].ventes++; e.lieux[i].recettes += gain;
            e.revenus[(int)(e.tic / TRANCHE % TRANCHES)] += e.boost > e.tic ? gain / 2 : gain;
            e.note += (1 - e.note) * .022;
            int u = c.unite;
            RentrerChezSoi(c, Liste(9.6, 1.9, 9.2, 5.6).Puis(Layout.PORTES.notaireSortie), Layout.PORTES.notaireSortie);
            Dire("vente", new Nouvelle { lieu = i, unite = u, gain = gain });
        }

        // ---------------------------------------------------------------- équipe
        public void Embaucher() { while (e.agents.Count < e.equipe) e.agents.Add(new Agent { id = e.numero++, air = (int)Math.Floor(Hasard() * 1e6) }); }
        void AvancerAgent(Agent a)
        {
            if (a.pts != null)
            {
                if (AuBord(a, 0)) return;
                a.s += PAS; Layout.Situer(a.pts, a.s, out var o); a.x = o.x; a.z = o.z;
                if (a.s >= Layout.Longueur(a.pts)) { a.pts = null; a.ph = a.ph == "place" ? "bureau" : "pause"; }
                return;
            }
            if (a.ph != "pause") return;
            int i = e.bureaux.FindIndex(b => b.agent == 0);
            if (i < 0) return;
            e.bureaux[i].agent = a.id; a.bureau = i; a.ph = "place"; a.s = 0;
            a.pts = Layout.Net(Liste(-1, 1.3, BureauX(i), 1.6, BureauX(i), BureauZ));
        }

        // ---------------------------------------------------------------- biens et déménagements
        void Biens()
        {
            int camions = 0;
            foreach (var v in e.vehicules) if (v.t == "camion")
            {
                camions++;
                if (v.ph == "decharge" && e.tic >= v.fin) { Envoyer(v, new Leg(v.suite, 0)); v.sort = true; v.quai = -1; }
            }
            foreach (int i in BIENS)
            {
                var us = e.unites[i];
                for (int k = 0; k < us.Count; k++)
                {
                    var u = us[k];
                    if (u.e != "vendu") continue;
                    if (u.camion != 0 && camions < 5)
                    {
                        int q = QuaiLibre(i, true); var r = q >= 0 ? Layout.Livrer(Site.lieux[i].quais[q], e.quartiers) : null;
                        if (r != null && !EntreeLibre(r.aller)) continue;
                        if (r != null) { var v = NouveauVehicule("camion", new Leg(r.aller, 0)); v.suite = r.retour; v.lieu = i; v.quai = q; v.unite = k; camions++; }
                        if (q >= 0) u.camion = 0;
                    }
                    if (e.tic >= u.fin) { u.Vider(); u.depuis = e.tic; Dire("libre", new Nouvelle { lieu = i, unite = k }); }
                }
            }
        }

        // ---------------------------------------------------------------- travaux
        void Travaux()
        {
            for (int i = 0; i < e.lieux.Count; i++)
            {
                var s = e.lieux[i];
                if (s.fin == 0 || e.tic < s.fin) continue;
                s.fin = 0; s.niveau++;
                var n = Site.lieux[i].niveaux[s.niveau - 1];
                if (Site.lieux[i].role == "bien") while (e.unites[i].Count < n.places) e.unites[i].Add(new EtatUnite { depuis = e.tic });
                if (i == AGENCE) while (e.bureaux.Count < n.bureaux) e.bureaux.Add(new Bureau());
                if (i == NOTAIRE) while (e.signatures.Count < n.bureaux) e.signatures.Add(0);
                if (i == GARAGE) Flotte();
                Dire("ouvert", new Nouvelle { lieu = i, neuf = s.niveau == 1 });
            }
            // Le parking s'étend quand plus personne n'y manœuvre. Ceux qui sont encore loin prennent la nouvelle entrée.
            if (e.parkingFin == 0 || e.tic < e.parkingFin) return;
            foreach (var v in e.vehicules) if (v.t == "client" && v.ph == "route" && v.x > -46 && v.x < 40) return;
            e.parkingFin = 0; e.parking++; e.prochaine = Math.Min(e.prochaine, e.tic + 10);
            foreach (var v in e.vehicules) if (v.t == "client" && v.ph == "route" && !v.sort) v.legs = new[] { new Leg(Layout.Garer(v.place, e.parking), 0) };
            Dire("ouvert", new Nouvelle { lieu = -1 });
        }

        // Un chantier reste à 99 % jusqu'à l'ouverture réelle : le parking attend que plus aucune voiture n'y roule.
        public double Avancee(int i, double plus = 0) { long fin = i < 0 ? e.parkingFin : e.lieux[i].fin, debut = i < 0 ? e.parkingDebut : e.lieux[i].debut; return fin == 0 ? 1 : Math.Max(0, Math.Min(.99, (e.tic + plus - debut) / (double)(fin - debut))); }
        public string Attente(int i) => i < 0 && e.parkingFin != 0 && e.tic >= e.parkingFin ? "Voie occupée" : "";

        // ---------------------------------------------------------------- autocar « portes ouvertes »
        public bool Inviter()
        {
            if (e.car != null) return false;
            var r = Layout.Escale(-10); var v = NouveauVehicule("car", new Leg(r.aller, 0));
            e.car = new Autocar { id = v.id, reste = Wallet.GROUPE, retour = r.retour };
            return true;
        }
        void AvancerAutocar()
        {
            var k = e.car;
            if (!k.arrive) return;
            if (k.reste > 0)
            {
                if (e.tic < k.suivant || Attendus() >= AttenteCar) return;
                var c = Famille(-2, 0);
                c.pts = new Trajet((double[])Layout.Pieton(Layout.PORTES.car, Layout.PORTES.agence, e.quartiers).Clone()); c.s = 0;
                k.reste--; k.suivant = e.tic + Ticks(1.6);
            }
            else if (k.revenus >= Wallet.GROUPE)
            {
                var v = Voiture(k.id);
                if (v != null) { Envoyer(v, new Leg(k.retour, 0)); v.sort = true; }
                e.car = null;
            }
        }
        public void Television(bool arrive)
        {
            Vehicule v = null; foreach (var k in e.vehicules) if (k.t == "tele" && !k.sort) { v = k; break; }
            if (arrive && v == null) { var r = Layout.Escale(12); var w = NouveauVehicule("tele", new Leg(r.aller, 0)); w.suite = r.retour; }
            else if (!arrive && v != null && v.ph == "range") { Envoyer(v, new Leg(v.suite, 0)); v.sort = true; }
        }

        // ---------------------------------------------------------------- économie
        public double CommissionA(int i, int niveau, int standing, int honoraires) =>
            Site.lieux[i].commission * (1 + .3 * (niveau - 1)) * (1 + .15 * (standing - 1)) * (1 + .08 * (honoraires - 1)) * (100 + e.ville * Site.villeGains) / 100;
        public double Commission(int i) { var s = e.lieux[i]; return Js.Arrondi(CommissionA(i, Math.Max(1, s.niveau), s.b, e.honoraires)); }
        public double Gain(double v) => Js.Arrondi(v) * (e.boost > e.tic ? 2 : 1);
        public double DureeNotaire(int v = 0) => Site.lieux[NOTAIRE].secondes * (1 - .11 * ((v != 0 ? v : e.lieux[NOTAIRE].a) - 1));
        // Voitures d'agence : 8 m/s au départ, 13 au dernier réglage du garage.
        public static double AllureA(int a) => 8 + 1.25 * (a - 1);
        public double Allure => AllureA(e.lieux[GARAGE].a);
        double Fenetre => Math.Max(1, Math.Min(e.tic, (TRANCHES - 1) * TRANCHE + e.tic % TRANCHE)) / (60.0 * HZ);
        public double ParMinute { get { double a = 0; foreach (double v in e.revenus) a += v; return a / Fenetre; } }
        public double Plancher => Site.lieux[IDX["tilleuls"]].commission;
        public double Minute => Wallet.Minute(e.portefeuille, ParMinute, Plancher);
        public int Ouverts { get { int n = 0; foreach (var l in e.lieux) if (l.niveau > 0) n++; return n; } }
        public void Compter(out int libres, out int total) { libres = total = 0; foreach (int i in BIENS) { total += e.unites[i].Count; foreach (var u in e.unites[i]) if (u.e == "libre") libres++; } }
        double Saison(double prix, int q) => Js.Arrondi(prix * (100 + e.ville * Site.villePrix * q) / 100);

        // quoi : niveau, a, b, equipe, honoraires, parking, quartier
        public Devis Deviser(string quoi, int i)
        {
            Devis D(int rang, double prix, string refus) => new Devis { quoi = quoi, i = i, rang = rang, prix = prix, refus = refus != "" ? refus : illimite || e.pieces >= prix ? "" : "solde" };
            Devis Fin(int rang) => new Devis { quoi = quoi, i = i, rang = rang, prix = 0, refus = "max", max = true };
            if (quoi == "quartier")
            {
                if (i != e.quartiers || i >= Site.quartiers.Length) return Fin(e.quartiers);
                var q = Site.quartiers[i];
                return D(e.quartiers, Saison(q.prix, i), Ouverts < q.ouverts ? "ouverts" : "");
            }
            if (quoi == "parking") return e.parking >= 10 ? Fin(10) : D(e.parking, Site.parking.prix[e.parking], e.parkingFin != 0 ? "travaux" : "");
            var l = Site.lieux[i]; var s = e.lieux[i];
            if (quoi == "equipe") return e.equipe > l.equipe.Length ? Fin(e.equipe) : D(e.equipe, l.equipe[e.equipe - 1], "");
            if (quoi == "honoraires") return e.honoraires > l.honoraires.Length ? Fin(e.honoraires) : D(e.honoraires, l.honoraires[e.honoraires - 1], "");
            int r = quoi == "niveau" ? s.niveau : quoi == "a" ? s.a : s.b;
            var liste = quoi == "a" ? l.PrixA : l.standing;
            int nb = quoi == "niveau" ? l.niveaux.Length : 1 + (liste?.Length ?? 0);
            if (r >= nb) return Fin(r);
            double p = quoi == "niveau" ? l.niveaux[r].prix : r == 0 ? 0 : liste[r - 1];
            return D(r, Saison(p, l.quartier), l.quartier >= e.quartiers ? "quartier" : quoi == "niveau" && s.fin != 0 ? "travaux" : quoi != "niveau" && s.niveau == 0 ? "ferme" : "");
        }
        // Le devis est recalculé au moment de l'appui : deux appuis ne paient qu'une fois.
        public bool Acheter(Devis vu)
        {
            var d = Deviser(vu.quoi, vu.i);
            if (d.refus != "" || d.rang != vu.rang || d.prix != vu.prix) return false;
            if (!illimite) e.pieces -= d.prix;
            switch (vu.quoi)
            {
                case "quartier": e.quartiers++; break;
                case "parking": e.parkingDebut = e.tic; e.parkingFin = e.tic + Ticks(Site.parking.chantier[e.parking]); break;
                case "equipe": e.equipe++; Embaucher(); break;
                case "honoraires": e.honoraires++; break;
                case "niveau": { var s = e.lieux[vu.i]; s.debut = e.tic; s.fin = e.tic + Ticks(Site.lieux[vu.i].niveaux[s.niveau].chantier); break; }
                case "a": e.lieux[vu.i].a++; break;
                default: e.lieux[vu.i].b++; break;
            }
            Dire("achat", new Nouvelle { devis = d, lieu = d.i });
            return true;
        }

        // Trente minutes de commissions doublées. Seul le devis affiché peut être payé.
        public DevisBoost DeviserBoost() => offert = new DevisBoost { prix = illimite ? 0 : Js.Arrondi(Math.Max(900, e.pieces * .35)) };
        public double BoostReste => Math.Max(0, e.boost - e.tic) / (double)HZ;
        public bool AcheterBoost(DevisBoost d)
        {
            if (d == null || d != offert || BoostReste > 0 || !illimite && e.pieces < d.prix) return false;
            offert = null; if (!illimite) e.pieces -= d.prix;
            e.boost = e.tic + 1800 * HZ;
            return true;
        }

        // ---------------------------------------------------------------- objectifs, villes, absence
        public double Avancement(Objectif b)
        {
            switch (b.type)
            {
                case "ventes": return e.ventes;
                case "equipe": return e.equipe;
                case "parking": return e.parking;
                case "quartiers": return e.quartiers;
                case "etoiles": return Math.Floor(e.note * 50 + .001);
                case "niveau": return e.lieux[IDX[b.cible]].niveau;
            }
            return 0;
        }
        void Objectifs()
        {
            if (e.objectif >= Site.objectifs.Length || vitrine) return;
            var b = Site.objectifs[e.objectif];
            if (Avancement(b) < b.but) return;
            e.objectif++;
            double prime = Prime(b); e.pieces += prime;
            Dire("objectif", new Nouvelle { nom = b.nom, prime = prime });
        }
        public double Prime(Objectif b) => Js.Arrondi(b.prime * (100 + e.ville * Site.villeGains) / 100);
        public bool PeutPartir { get { if (vitrine || e.quartiers < Site.quartiers.Length) return false; foreach (var l in e.lieux) if (l.niveau < 3) return false; return true; } }
        public bool NouvelleVille()
        {
            if (!PeutPartir) return false;
            var g = e; var p = g.portefeuille; long reste = Math.Max(0, g.boost - g.tic);
            p.@base = p.absence = p.typique = 0; Wallet.Refermer(p);
            e = Neuf(); e.graine = g.graine; e.ville = g.ville + 1;
            Preparer();
            e.ventes = g.ventes; e.gagne = g.gagne; e.objectif = g.objectif; e.nom = g.nom; e.portefeuille = p; e.vu = g.vu; e.visites = g.visites;
            if (reste > 0) e.boost = e.tic + reste;
            Dire("ville");
            return true;
        }
        public void Marquer(double utc) => e.vu = Math.Max(e.vu, utc);
        // Une fraction du revenu ordinaire observé, plafonnée à deux heures, créditée une seule fois.
        public double Absence(double utc)
        {
            double gain = 0;
            if (e.vu > 0 && utc > e.vu && e.tic > 60 * HZ && !vitrine)
            {
                double s = Math.Min(Site.absenceMax, utc - e.vu);
                gain = s < 60 ? 0 : Js.Arrondi(Minute / 60 * s * Site.absenceTaux);
                if (e.ventes == 0) gain = 0;
                e.pieces += gain; Wallet.Retour(e.portefeuille, gain, s);
            }
            Marquer(utc);
            return gain;
        }
        public bool EncaisserRetour(double ticket, int fois)
        {
            var p = e.portefeuille;
            if (ticket != p.ticket || p.@base == 0) return false;
            double prix = fois == 3 ? Wallet.PrixTriple(p) : fois == 2 ? Wallet.PrixDouble(p) : 0;
            if (p.joyaux < prix) return false;
            p.joyaux -= prix; e.pieces += p.@base * (fois - 1); p.@base = p.absence = 0;
            return true;
        }
        public bool Echanger(int k, double minute)
        {
            var x = Wallet.ECHANGES[k]; var p = e.portefeuille;
            if (p.joyaux < x.joyaux) return false;
            p.joyaux -= x.joyaux; e.pieces += Js.Arrondi(minute * x.minutes);
            return true;
        }
        public bool Peindre(string id)
        {
            var c = Wallet.COULEURS.First(k => k.id == id); var p = e.portefeuille;
            if (!p.couleurs.Contains(id)) { if (p.joyaux < c.joyaux) return false; p.joyaux -= c.joyaux; p.couleurs.Add(id); }
            p.couleur = id;
            return true;
        }
        public Accord Accepter()                                  // visite spéciale en cours
        {
            var p = e.portefeuille;
            if (p.offre == "tele") { double g = p.prime; e.pieces += g; Wallet.Refermer(p); Television(false); return new Accord { tele = g }; }
            if (p.offre == "car") { if (!Inviter()) return null; Wallet.Refermer(p); return new Accord { car = Wallet.GROUPE }; }
            return null;
        }
    }
}
