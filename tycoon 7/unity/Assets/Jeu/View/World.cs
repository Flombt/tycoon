// Compose la ville à partir de l'état de la simulation. Rien ici ne décide : la simulation est lue, jamais modifiée.
// Port de js/view/world.js, sans dépendance à Unity : `Tests -- world` compare chaque image composée au web.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;

namespace ClesEnMain
{
    // Ce que la ville demande au moteur de rendu (Gl.cs), et ce qu'elle lui confie.
    public sealed class Maillage { public string nom; public Forme forme; public double rayon; public bool sansOmbre; public object carte; public readonly List<Instance> lot = new List<Instance>(); }
    [StructLayout(LayoutKind.Sequential)]
    public struct Instance { public float x, y, z, yaw, ex, ey, ez, lit, phase, amp, pose, bras; public uint t0, t1, t2, t3; }
    [StructLayout(LayoutKind.Sequential)]
    public struct Halo { public float x, y, z, taille, r, v, b, cap; }
    public sealed class Lumiere { public double t, nuit, force = 1; public double[] soleil, oeil, lumiere, ciel, sol, fond, marque = { 1, 1, 1 }, feuille = { 1, 1, 1 }; }

    public abstract class Rendu
    {
        public readonly Dictionary<string, Maillage> maillages = new Dictionary<string, Maillage>();
        public readonly List<Maillage> lots = new List<Maillage>(); public readonly List<Halo> halos = new List<Halo>();
        // Un maillage est envoyé une fois ; le sol est remplacé quand la ville grandit.
        public Maillage Envoyer(string nom, Forme f, bool sansOmbre = false)
        {
            if (maillages.TryGetValue(nom, out var vieux)) { Liberer(vieux); lots.Remove(vieux); }
            var m = new Maillage { nom = nom, forme = f, rayon = f.rayon(), sansOmbre = sansOmbre }; Charger(m); lots.Add(m); return maillages[nom] = m;
        }
        public void Commencer() { foreach (var m in lots) m.lot.Clear(); halos.Clear(); }
        public void Poser(Maillage m, in Instance i) => m.lot.Add(i);
        protected abstract void Charger(Maillage m);
        protected abstract void Liberer(Maillage m);
        public abstract void Texte(string nom, string couleur);
        public abstract void Finir(CameraRig cam, Lumiere lum);
    }

    public sealed class Saison { public string feuille, herbe; public string[] champ; public Saison(string f, string h, params string[] c) { feuille = f; herbe = h; champ = c; } }

    public sealed partial class World
    {
        const double A = Site.A, Z0 = Site.Z0, PI = Math.PI;
        public static readonly Saison[] SAISONS =
        {
            new Saison("#6fb544", "#93c95c", "#d9cf74", "#a9cc62", "#c7dc7c"), new Saison("#e0903a", "#b3bf5a", "#d6b45c", "#b99a4e", "#cfc56d"),
            new Saison("#4fa86a", "#86c46e", "#cbd789", "#98c873", "#e2d57f"), new Saison("#f0a7bd", "#9ccf70", "#e8dc8a", "#b5d67a", "#f1c9d3"),
            new Saison("#3f9a86", "#7dbb77", "#bcd68c", "#90c08a", "#d8d790"), new Saison("#c9b13c", "#a9c25c", "#e3c65f", "#c7ae53", "#b7c766")
        };
        static string[] L(params string[] l) => l;
        static double[] V(params double[] l) => l;
        static readonly string[] FACADES = L("#f6d9a8", "#f3b7a0", "#bfdce6", "#f4e6c2", "#cfe0b4", "#e9c4d2", "#f7cf8d", "#d7d0ea"), TOITS = L("#c8553a", "#a9483a", "#5f6f86", "#b8633c", "#7a5a50", "#4e6b74"), PORTES = L("#2f7d86", "#a63d40", "#3f6b45", "#4f5aa0", "#b26a2b", "#6d3f73");
        static readonly string[] PEAUX = L("#f6cfae", "#eab38a", "#c98d62", "#96633f", "#6d4429", "#fbdcc4"), CHEVEUX = L("#2f2420", "#5b3a24", "#8d5a2c", "#d9a94f", "#b7472f", "#1d1c22", "#c9c5c0");
        static readonly string[] HAUTS = L("#e8574b", "#3f8fd0", "#f3b53a", "#52ad72", "#8a62c4", "#f08fb0", "#2fa6a6", "#f7f1e6", "#e07b39", "#44566e"), BAS = L("#3c4a66", "#6a5546", "#2f3a46", "#8b97a8", "#51617a", "#b99a72");
        static readonly string[] AUTOS = L("#e5574a", "#3c86c6", "#f2f0ea", "#f1b63b", "#59aa7a", "#6f7c8c", "#8e67b8", "#2e3a48", "#e9a3a0", "#5cc0c4");
        static readonly string[] CONFETTIS = L("#ef4d6b", "#ffcf3f", "#2eb3a8", "#5b8de0", "#ffffff", "#f58a3c");
        static string De(string[] l, int k) => l[k % l.Length];
        static double Alea(double x, double z) { double s = Math.Sin(x * 127.1 + z * 311.7) * 43758.5453; return s - Math.Floor(s); }
        static double Lisse(double a, double b, double x) { double t = Math.Max(0, Math.Min(1, (x - a) / (b - a))); return t * t * (3 - 2 * t); }
        // Plus de zéro : un bois ; moins : une clairière. Une onde lente, pour de vraies masses.
        static double Bois(double x, double z) => Math.Sin(x * .085 + 1.3) + Math.Sin(z * .097 + x * .03 + .4) + Math.Sin((x - z) * .051) * .8 + Math.Sin(x * .21 - z * .17) * .35;
        // Ce que fait quelqu'un debout : angle du bras gauche, du bras droit, rotation du corps, petit rebond. Sept gestes, puis deux pour le bureau.
        static (double g, double d, double tour, double y) Geste(int g, double t, int h)
        {
            double p = h % 97 * .31, v = .85 + h % 7 * .06, k; double S(double f, double d = 0) => Math.Sin(t * f * v + p + d);
            switch (g)
            {
                case 0: return (.06, -.04, S(.9) * .55, 0);                                                       // regarde autour de soi
                case 1: return (.04, -1.4 + S(5) * .05, -.1 + S(.5) * .14, 0);                                    // consulte son téléphone
                case 2: k = Lisse(.1, .6, S(.8)); return (.08 + S(1.2) * .05, -.12 - 1.6 * k, .28 * k + S(.5, 1) * .12, 0);   // montre quelque chose
                case 3: return (.5, .46, S(1.3) * .17, Math.Abs(S(1.3)) * .03);                                   // mains dans le dos, se balance
                case 4: return (-.75 + S(3.1) * .35, -.8 + S(3.7, 1.9) * .35, S(.7) * .22, 0);                    // parle avec les mains
                case 5: k = Lisse(.3, .7, S(.6)); return (-.1, -.3 - (2.3 + S(8) * .2) * k, S(.55) * .18 - .1, 0);   // salue
                case 6: k = Lisse(.55, .9, S(.5)); return (-.2 - 2.5 * k, .16 - 2.8 * k, .05 + S(.6, 2) * .16, .03 * k);   // s'étire
                case 7: return (-1.02 + S(9) * .13, -1.02 + S(10.3, 2) * .13, S(.6) * .12, 0);                    // tape au clavier
                default: return (-.55, -1.05 + S(2.2) * .28, .08 + S(.45) * .2, 0);                               // écrit, range ses papiers
            }
        }
        static double Bras(double a, double b) => Js.Round(a * 100 + 400) * 1000 + Js.Round(b * 100 + 400);
        static double[] Lin(string hex) { Rvb c = hex; return V(c.r / 255, c.v / 255, c.b / 255); }

        // Une instance : position, orientation, échelle, éclairage, animation, quatre teintes.
        public static Instance I(double x, double y, double z, double yaw = 0, double e = 1, double ex = 0, double ey = 0, double ez = 0, double lit = 0, double phase = 0, double amp = 0, double pose = 0, string[] t = null, double bras = 0)
        {
            uint T(int k) => t != null && k < t.Length && t[k] != null ? Rvb.Teinte(t[k]) : 0x00ffffffu;
            return new Instance { x = (float)x, y = (float)y, z = (float)z, yaw = (float)yaw, ex = (float)(ex != 0 ? ex : e), ey = (float)(ey != 0 ? ey : e), ez = (float)(ez != 0 ? ez : e), lit = (float)lit, phase = (float)phase, amp = (float)amp, pose = (float)pose, bras = (float)bras, t0 = T(0), t1 = T(1), t2 = T(2), t3 = T(3) };
        }

        sealed class Decor { public Maillage m; public double x, z, r; public Instance f; }
        sealed class Bien { public Maillage m; public double x, z, r, ey; public int lieu, flotte = -1; public long vendu = -1; public Instance f; }
        sealed class Suivi { public double x, z, yaw, ph, pas, porte; public long vu; }
        sealed class Rue { public bool h; public double a, b, k, d; }
        sealed class Particule { public string type, c; public double x, y, z, vx, vy, vz, t, vie, g, e, r; }

        readonly Rendu r; readonly List<Decor> decor = new List<Decor>(); readonly List<Bien> biens = new List<Bien>(); readonly Dictionary<long, Suivi> suivi = new Dictionary<long, Suivi>();
        readonly Dictionary<int, double> bonds = new Dictionary<int, double>(); readonly List<Particule> particules = new List<Particule>(); readonly System.Random hasard = new System.Random();
        List<Rue> rues = new List<Rue>(); readonly List<double[]> lampes = new List<double[]>(); Saison saison; CameraRig cam; long image; string nomEnseigne = "", marque = "#ff5a3c", terrain, cleBiens;
        public readonly List<Volume> volumes = new List<Volume>(); public readonly Lumiere lum = new Lumiere(); public double t, heure = .08; public bool reduit, effets = true;

        // `web` : la ville exacte du navigateur, pour les comparaisons. Sinon la campagne cultivée (Campagne.cs) et la lumière de la vue retournée.
        readonly bool web; double sens => web ? 1 : -1;
        public World(Rendu rendu, bool web = false)
        {
            r = rendu; this.web = web; if (!web) foreach (var k in campagne) Mo(k.Key, k.Value);
            for (int k = 0; k < 8; k++) { int q = k; Mo("arbre" + k, () => Modeles.arbre(q)); }
            for (int k = 0; k < 5; k++) { int q = k; Mo("personne" + k, () => Modeles.personne(q)); }
            for (int k = 0; k < 4; k++) { int q = k; Mo("voiture" + k, () => Modeles.voiture(q)); }
            Mo("camion", Modeles.camion); Mo("tele", Modeles.tele); Mo("car", Modeles.autocar);
            foreach (var k in Modeles.petits) Mo(k.Key, k.Value);
        }
        Maillage Mo(string nom, Func<Forme> f = null) => r.maillages.TryGetValue(nom, out var m) ? m : r.Envoyer(nom, f());
        public void Enseigne(string nom, string couleur) { string k = nom + couleur; if (k == nomEnseigne) return; nomEnseigne = k; marque = couleur; r.Texte(nom, couleur); lum.marque = Lin(couleur); }

        // ---------------------------------------------------------------- sol
        void Sol(Etat e)
        {
            const string TROT = "#dccfb8", BIT = "#727b86", BORD = "#f6efe1", TRAIT = "#f6f2e6", PAVE = "#e6d6b8";
            var f = new Forme(); int q = e.quartiers; var sa = saison = SAISONS[e.ville % SAISONS.Length]; Rvb herbe = sa.herbe;
            lum.feuille = Lin(sa.feuille);
            f.plat(-420, -420, 420, 420, 0, herbe, M.HERBE);
            if (!web) Collines(f, herbe);
            // champs au loin
            for (int i = 0; web && i < 26; i++)
            {
                double a = i * 2.4, d = 118 + i % 5 * 26, x = Math.Cos(a) * d * 1.15, z = Math.Sin(a) * d - 15; if (Math.Abs(x) < 118 && z > 0 && z < 120 && Math.Abs(x) > 70) continue;
                int n = i; Rvb c = sa.champ[i % 3];
                f.a(x, 0, z, i % 3 * .3 - .3, () => { f.plat(-15, -10, 15, 10, .012, c, M.HERBE, 2); if (n % 2 != 0) for (int k = -4; k <= 4; k++) f.plat(-14, k * 2.1 - .3, 14, k * 2.1 + .3, .02, c.Nuance(.9), M.HERBE); });
            }
            double Demi(double z) => z == Z0 ? 4 : 3.2;
            rues = Layout.RUES.Where(o => o.q < q).Select(o =>
            {
                double[] p = Layout.CARREFOURS[o.a], s = Layout.CARREFOURS[o.b]; bool h = p[1] == s[1];
                return new Rue { h = h, a = h ? Math.Min(p[0], s[0]) : Math.Min(p[1], s[1]), b = h ? Math.Max(p[0], s[0]) : Math.Max(p[1], s[1]), k = h ? p[1] : p[0], d = h ? Demi(p[1]) : 3.2 };
            }).ToList();
            void Bande(Rue o, double d0, double d1, double y, Rvb col, int m, double bout) { if (o.h) f.plat(o.a - bout, o.k - d0, o.b + bout, o.k + d1, y, col, m); else f.plat(o.k - d0, o.a - bout, o.k + d1, o.b + bout, y, col, m); }
            foreach (var o in rues)
            {
                bool bv = o.k == Z0 && o.h; Bande(o, bv ? 8.7 : 7.5, bv ? 7 : 7.5, .03, TROT, M.DALLE, bv ? 0 : 7.5);
                Bande(o, o.d + .28, o.d + .28, .04, BORD, 0, bv ? 0 : 3.48); Bande(o, o.d, o.d, .05, BIT, M.BITUME, bv ? 0 : 3.2);
                for (double s = o.a + 9; s < o.b - 8; s += 3.6)
                {
                    bool passage = false;
                    foreach (var b in Layout.bandes) if (b.passage && b.q < q && (o.h ? Math.Abs((b.x0 + b.x1) / 2 - s - .85) < 2.3 && Math.Min(b.z0, b.z1) < o.k + 4 && Math.Max(b.z0, b.z1) > o.k - 4 : Math.Abs((b.z0 + b.z1) / 2 - s - .85) < 2.3 && Math.Min(b.x0, b.x1) < o.k + 4 && Math.Max(b.x0, b.x1) > o.k - 4)) { passage = true; break; }
                    if (passage) continue;
                    if (o.h) f.plat(s, o.k - .08, s + 1.7, o.k + .08, .06, TRAIT); else f.plat(o.k - .08, s, o.k + .08, s + 1.7, .06, TRAIT);
                }
            }
            // angles arrondis
            foreach (var h in rues) if (h.h) foreach (var v in rues) if (!v.h && v.k >= h.a - .1 && v.k <= h.b + .1 && h.k >= v.a - .1 && h.k <= v.b + .1) foreach (double sx in V(-1, 1)) foreach (double sz in V(-1, 1))
            {
                bool finX = (sx < 0 && v.k <= h.a + .1) || (sx > 0 && v.k >= h.b - .1), finZ = (sz < 0 && h.k <= v.a + .1) || (sz > 0 && h.k >= v.b - .1);
                if (finX || finZ)
                {
                    bool bord = rues.Any(o => o != h && o.h && Math.Abs(o.k - h.k) < .1 && (sx < 0 ? o.b : o.a) == v.k), bord2 = rues.Any(o => o != v && !o.h && Math.Abs(o.k - v.k) < .1 && (sz < 0 ? o.b : o.a) == h.k);
                    if (finX && !bord) continue; if (finZ && !bord2) continue;
                }
                foreach (var (d, y, c, m) in new[] { (.28, .042, BORD, 0), (0.0, .052, BIT, M.BITUME) })
                {
                    double x = v.k + sx * (3.2 + d), z = h.k + sz * (h.d + d), rr = 2.7 - d; var p = new List<double[]> { V(x, z) };
                    for (double i = 0; i <= 7; i++) { double a = i / 7 * PI / 2; p.Add(V(x + sx * rr * (1 - Math.Sin(a)), z + sz * rr * (1 - Math.Cos(a)))); }
                    f.poly(p, y, c, m);
                }
            }
            // le boulevard s'en va vers le sud
            foreach (int cote in new[] { -1, 1 }) foreach (var (d, y, c, m) in new[] { (6.6, .03, TROT, M.DALLE), (4.28, .04, BORD, 0), (4.0, .05, BIT, M.BITUME) })
            {
                double[][] a = Layout.Lointain(cote, d), b = Layout.Lointain(cote, -d);
                for (int i = 0; i < a.Length - 1; i++) f.face(V(a[i][0], y, a[i][1]), V(a[i + 1][0], y, a[i + 1][1]), V(b[i + 1][0], y, b[i + 1][1]), V(b[i][0], y, b[i][1]), V(0, 1, 0), c, m);
            }
            // passages piétons
            foreach (var b in Layout.bandes) if (b.passage && b.q < q)
            {
                bool h = b.z0 == b.z1; double m = h ? (b.x0 + b.x1) / 2 : Math.Abs(b.x0) < .1 ? Z0 : (b.z0 + b.z1) / 2, d = !h && Math.Abs(b.x0) < .1 ? 4 : 3.2;
                if (!rues.Any(o => h ? !o.h && Math.Abs(o.k - m) < 1 && b.z0 > o.a - 1 && b.z0 < o.b + 1 : o.h && Math.Abs(o.k - m) < 1 && b.x0 > o.a - 1 && b.x0 < o.b + 1)) continue;
                for (double s = -d + .35; s < d - .3; s += .98) if (h) f.plat(m + s, b.z0 - 1.15, m + s + .52, b.z0 + 1.15, .062, TRAIT); else f.plat(b.x0 - 1.15, m + s, b.x0 + 1.15, m + s + .52, .062, TRAIT);
            }
            void Poche(double x0, double z0, double x1, double z1) { f.plat(x0 - .2, z0 - .2, x1 + .2, z1 + .2, .053, BORD, 0, .8); f.plat(x0, z0, x1, z1, .055, "#69727d", M.BITUME, .7); }
            for (int i = 0; i < e.lieux.Count; i++) if (e.lieux[i].niveau != 0) foreach (var k in Site.lieux[i].quais) { if (k.cap == 'o') Poche(k.x - 3.2, k.z - 1.15, k.x + 3.2, k.z + 1.2); else Poche(k.x - 1.2, k.z - 3.1, k.x + 1.2, k.z + 3.1); }
            Poche(-16.4, 7.95, -4, 10.1); Poche(7.4, 7.95, 16.6, 10.1);
            // parking
            Layout.Lot(e.parking, out int places, out double demi, out double entree, out double sortie); double bx = demi - 1.35;
            f.plat(entree - 2.4, 20.6, sortie + 2.4, 37.1, .032, TROT, M.DALLE, 1.6); f.plat(entree - 1.95, 21, sortie + 1.95, 34.8, .05, BIT, M.BITUME, 1.4);
            foreach (double x in V(entree, sortie)) { f.plat(x - 1.95, 17.6, x + 1.95, 24, .051, BIT, M.BITUME); for (int k = 0; k < 4; k++) f.plat(x - 1.6 + k * .9, 19.2, x - 1.15 + k * .9, 20.4, .063, TRAIT); }
            f.plat(-1.25, 20.6, 1.25, 25.5, .06, TROT, M.DALLE, .4); f.plat(-1.25, 30.3, 1.25, 37, .06, TROT, M.DALLE, .4); for (int k = 0; k < 5; k++) f.plat(-1.1, 25.8 + k * .95, 1.1, 26.25 + k * .95, .063, TRAIT);
            foreach (double s in V(-1, 1)) for (double x = Layout.LOT.debut - 1.35; x <= demi + .01; x += Layout.LOT.pas) foreach (var (z0, z1) in new[] { (21.2, 25.5), (30.3, 34.6) }) f.plat(s * x - .06, z0, s * x + .06, z1, .06, TRAIT);
            for (int i = places; i < (places + 3) / 4 * 4; i++) { Layout.Place(i, out double px, out bool nord); f.plat(px - 1.22, nord ? 21.3 : 30.4, px + 1.22, nord ? 25.4 : 34.5, .064, BORD, 0, .5); f.plat(px - 1.06, nord ? 21.46 : 30.56, px + 1.06, nord ? 25.24 : 34.34, .072, sa.herbe, M.HERBE, .4); }
            foreach (double s in V(-1, 1)) f.plat(s * (Layout.LOT.debut + bx) / 2 - .8, Layout.LOT.voie - .1, s * (Layout.LOT.debut + bx) / 2 + .8, Layout.LOT.voie + .1, .06, TRAIT);
            // îlot central : parvis, passage, jardin de la fontaine
            f.plat(-8.4, -8, 15, 5.6, .045, PAVE, M.DALLE, .6); f.plat(4.9, -15.2, 7.5, 5.6, .046, PAVE, M.DALLE); f.plat(-5, -15.4, 6, -8, .044, PAVE, M.DALLE, 1.2); f.plat(-15.2, 0, -8, 5.6, .044, herbe.Nuance(1.12), M.HERBE, 1);
            void Chemin(List<double[]> pts, double l2) { for (int i = 1; i < pts.Count; i++) { double x0 = pts[i - 1][0], z0 = pts[i - 1][1], x1 = pts[i][0], z1 = pts[i][1]; f.plat(Math.Min(x0, x1) - l2, Math.Min(z0, z1) - l2, Math.Max(x0, x1) + l2, Math.Max(z0, z1) + l2, .05, PAVE, M.DALLE); } }
            bool Ouvert(string id) { var s = e.lieux[Session.IDX[id]]; return s.niveau > 0 || s.fin != 0; }
            for (int i = 0; i < e.lieux.Count; i++)
            {
                var li = Site.lieux[i]; var s = e.lieux[i]; if (li.role != "bien" || !(s.niveau != 0 || s.fin != 0)) continue; int k = li.niveaux[Math.Max(s.niveau, 1) - 1].places;
                if (li.id != "peniches") foreach (var u in li.unites.Take(k)) Chemin(Pas(u), .72);
            }
            if (Ouvert("garage")) f.plat(-18.9, -15.2, -8.2, -1, .052, BIT, M.BITUME);
            f.plat(-15.3, -30.6, 15.3, -29.3, .044, PAVE, M.DALLE); if (web) f.plat(-15, -47, 15, -38.6, .02, herbe.Nuance(1.09), M.HERBE, 1.5);
            if (Ouvert("lilas")) f.plat(-50, -8, -34, 5.6, .034, herbe.Nuance(1.12), M.HERBE, 1.4);
            if (Ouvert("lofts")) f.plat(28.4, -45, 55.6, -29.3, .034, PAVE, M.DALLE, .8);
            if (Ouvert("villas")) f.plat(-55.5, -51, -28.5, -29.4, .034, herbe.Nuance(1.12), M.HERBE, 1);
            if (Ouvert("tour")) { f.plat(29.4, -82, 54.6, -65.4, .034, PAVE, M.DALLE, 1.2); f.plat(30.4, -81, 34.4, -67, .05, herbe.Nuance(1.09), M.HERBE, .8); f.plat(49.6, -81, 53.6, -67, .05, herbe.Nuance(1.09), M.HERBE, .8); }
            if (Ouvert("chateau"))
            {
                f.plat(-15.4, -90, 15.4, -65.5, .034, herbe.Nuance(1.12), M.HERBE, 1.2); f.plat(-14.6, -75.2, 14.6, -70.4, .044, "#efe2c2", M.DALLE, .6); f.plat(-1.6, -73, 1.6, -65.4, .046, "#efe2c2", M.DALLE);
                foreach (double s2 in V(-1, 1)) { f.plat(Math.Min(s2 * 3, s2 * 12), -69.9, Math.Max(s2 * 3, s2 * 12), -66.1, .06, "#7fb850", M.HERBE, 1.2); f.plat(Math.Min(s2 * 5, s2 * 10), -68.8, Math.Max(s2 * 5, s2 * 10), -67.2, .07, s2 > 0 ? "#f4c04a" : "#e8607a", M.HERBE, .7); }
            }
            // le lac et son quai
            if (q > 2)
            {
                List<double[]> Lac(double k)
                {
                    var l = new List<double[]>();
                    for (double i = 0; i < 56; i++) { double a = i / 56 * 2 * PI, c = Math.Cos(a), s2 = Math.Sin(a), p = 2 / 3.2; l.Add(V(-98 + Math.Sign(c) * Math.Pow(Math.Abs(c), p) * (27 + k + Math.Sin(a * 5) * (c > .5 ? 0 : 1.5)), -33 + Math.Sign(s2) * Math.Pow(Math.Abs(s2), p) * (37 + k))); }
                    return l;
                }
                f.poly(Lac(2.2), .014, "#ead9ac", M.HERBE); f.poly(Lac(0), .025, "#4aa9c9", M.EAU); f.plat(-73.4, -33.5, -69.3, 5, .036, "#d9c6a2", M.DALLE); f.plat(-73.6, -33.5, -73.1, 5, .06, "#a87f52");
            }
            r.Envoyer("sol", f, true);
        }
        static List<double[]> Pas(Unite u) { var p = new List<double[]> { u.trottoir }; p.AddRange(u.via); p.Add(u.porte); return p; }
        static double Seg(double px, double pz, double[] a, double[] b) { double dx = b[0] - a[0], dz = b[1] - a[1], t = Math.Max(0, Math.Min(1, ((px - a[0]) * dx + (pz - a[1]) * dz) / (dx * dx + dz * dz))); return Js.Hypot(a[0] + dx * t - px, a[1] + dz * t - pz); }

        // ---------------------------------------------------------------- végétation et mobilier
        void P(string nom, double x, double z, double yaw = 0, double e = 1, double ex = 0, double ey = 0, double ez = 0, double y = 0, string[] t = null)
        {
            var k = Mo(nom); decor.Add(new Decor { m = k, x = x, z = z, r = k.rayon * e + 2, f = I(x, y, z, yaw, e, ex, ey, ez, t: t) });
        }
        void Planter(Etat e)
        {
            decor.Clear(); lampes.Clear(); int q = e.quartiers;
            Layout.Lot(e.parking, out int places, out _, out double entree, out double sortie); var loin = new[] { Layout.Lointain(-1, 0), Layout.Lointain(1, 0) };
            var cadres = Site.lieux.Where((l, i) => l.quartier < q && (e.lieux[i].niveau != 0 || e.lieux[i].fin != 0)).Select(l => l.cadre).ToList();
            var allees = Site.lieux.Where(l => l.quartier < q).SelectMany(l => l.unites.Select(Pas)).ToList();       // là où marchent les visiteurs
            bool Occupe(double x, double z, double r0)
            {
                foreach (var c in allees) for (int i = 1; i < c.Count; i++) if (Seg(x, z, c[i - 1], c[i]) < 1.6) return true;
                foreach (var s in rues) { double d = s.h ? Math.Abs(z - s.k) : Math.Abs(x - s.k), a = s.h ? x : z; if (d < 8.8 + r0 && a > s.a - 9 && a < s.b + 9) return true; }
                if (z > 14 && z < 39 + r0 && x > entree - 3.4 - r0 && x < sortie + 3.4 + r0) return true;
                if (x > -16 && x < 16 && z > -16 && z < 8) return true;
                foreach (var c in cadres) if (x > c[0] - 1.8 - r0 && x < c[3] + 1.8 + r0 && z > c[2] - 2 - r0 && z < c[5] + 2.6 + r0) return true;
                if (Math.Abs(x) > 70) foreach (var l in loin) for (int i = 1; i < l.Length; i++) if (Seg(x, z, l[i - 1], l[i]) < 7.5 + r0) return true;
                if (q > 2) { double a = Math.Pow(Math.Abs((x + 98) / 30), 3.2) + Math.Pow(Math.Abs((z + 33) / 40), 3.2); if (a < 1.05 || x < -68 && x > -76 && z > -36 && z < 8) return true; }
                return false;
            }
            bool Dedans(double x, double z) => x > -30 && x < 30 && z > -48 && z < 40 || q > 1 && x > 14 && x < 70 && z > -46 && z < 10 || q > 2 && x > -70 && x < 0 && z > -53 && z < 10 || q > 3 && x > -30 && x < 70 && z > -92 && z < -30;
            // Un paysage composé : le cœur des bois est dense, la lisière basse, les clairières ouvertes avec leurs rochers.
            void PlanterArbre(double x, double z, double h, double h2, double b)
            {
                bool sapins = Math.Sin(x * .052 - 1) + Math.Sin(z * .061 + 2) > .1; double v = (h * 97 + h2 * 13) % 1;
                int k = b < -.35 ? (v < .6 ? 3 : v < .85 ? 1 : 0) : sapins ? (v < .5 ? 2 : v < .88 ? 6 : 0) : v < .36 ? 0 : v < .58 ? 1 : v < .84 ? 7 : v < .93 ? 2 : 3;
                P("arbre" + k, x, z, h * 6.28, (b < -.35 ? .72 : .9 + Math.Min(.28, Math.Max(0, b) * .16)) + h2 * .42, y: web ? 0 : Math.Max(0, Hauteur(x, z) - .1), t: web ? null : Verdure(x, z));
            }
            if (!web) Peupler(e);
            double bord = web ? 150 : 266.6, sud = web ? 104 : 207.2;       // la même grille, prolongée au-delà de ce que montre le zoom le plus large
            for (double gx = -bord; gx < bord; gx += 4.3) for (double gz = -bord; gz < sud; gz += 4.3)
            {
                double h = Alea(gx, gz), h2 = Alea(gz, gx + 9), x = gx + (h - .5) * 3.4, z = gz + (h2 - .5) * 3.4;
                void Pre() { if (!web && !Cultive(x, z, 1.5) && !Occupe(x, z, .2)) Fleurir(x, z, h); }
                if (Dedans(x, z))
                {
                    if (h * 7.7 % 1 > .3) { Pre(); continue; } if (Occupe(x, z, .4) || !web && Cultive(x, z, 2.2)) continue;
                    double v = (h * 97 + h2 * 13) % 1; P("arbre" + (v < .45 ? 3 : v < .8 ? 0 : 1), x, z, h * 6.28, .72 + h2 * .5, t: web ? null : Verdure(x, z)); continue;
                }
                double b = Bois(x, z);                          // moins de −0,9 : clairière ; plus de 0,4 : cœur du bois
                if (b < -.9) { if (b < -1.35 && h < .1 && !Occupe(x, z, 1.6) && (web || !Cultive(x, z, 2.2))) P("rochers", x, z, h * 60, .8 + h2 * .7, y: web ? 0 : Hauteur(x, z), t: web ? null : Verdure(x, z)); else Pre(); continue; }
                if (b < -.35 && h2 < .3) { Pre(); continue; } if (Occupe(x, z, 0) || !web && Cultive(x, z, 2.2)) continue;
                PlanterArbre(x, z, h, h2, b);
                if (b > .4 && h < .42) { double x2 = x + 1.9 + h, z2 = z + (h2 - .5) * 2.4; if (!Dedans(x2, z2) && !Occupe(x2, z2, 0) && (web || !Cultive(x2, z2, 2.2))) PlanterArbre(x2, z2, h2, h, b); }
            }
            // arbres et lampadaires le long des rues, à l'écart des places et des passages
            var quais = Site.lieux.Where(l => l.quartier < q).SelectMany(l => l.quais).ToList(); var portes = Site.lieux.Where(l => l.quartier < q).SelectMany(l => l.unites.Select(u => u.trottoir)).ToList(); var pas = Layout.bandes.Where(b => b.passage && b.q < q).ToList();
            foreach (var o in rues)
            {
                bool bv = o.h && o.k == Z0; int n = 0;
                for (double s = o.a + 11.5; s < o.b - 9; s += 5.4)
                {
                    n++; foreach (int c in new[] { -1, 1 })
                    {
                        double d = bv ? (c < 0 ? 5.15 : 4.3) : 4.35, x = o.h ? s : o.k + c * d, z = o.h ? o.k + c * d : s;
                        if (quais.Any(k => Js.Hypot(k.x - x, k.z - z) < 4.6) || portes.Any(k => Math.Abs(k[0] - x) < 1.3 && Math.Abs(k[1] - z) < 3)) continue;
                        if (pas.Any(b => x > Math.Min(b.x0, b.x1) - 2 && x < Math.Max(b.x0, b.x1) + 2 && z > Math.Min(b.z0, b.z1) - 2 && z < Math.Max(b.z0, b.z1) + 2)) continue;
                        if (!o.h && o.k == A && c > 0 && z < 0 && z > -16 || bv && c > 0 && (Math.Abs(x - entree) < 3.4 || Math.Abs(x - sortie) < 3.4) || bv && c < 0 && (x > -17.4 && x < -3 || x > 4.4 && x < 17.6)) continue;
                        if ((n + (c > 0 ? 1 : 0)) % 2 != 0) { P("lampadaire", x, z, o.h ? 0 : PI / 2); lampes.Add(V(x, z)); } else P("arbre4", x, z, n, 1.15);
                    }
                }
            }
            // parking
            P("parking", entree - 2.9, 20.9, .1); P("barriere", entree + 2.35, 20.8, 0, 1, -.7, .9, .9);
            for (double x = entree; x <= sortie + .1; x += 2.6) P("arbre3", x, 37.7, x, .85);
            foreach (double s in V(-1, 1)) foreach (double z in V(23.5, 28, 32.5)) P("arbre4", s * (sortie + 3.1), z, z, 1.1);
            for (int i = places; i < (places + 3) / 4 * 4; i++) { Layout.Place(i, out double px, out bool nord); foreach (double d in V(-1.1, 1.1)) P(d < 0 ? "arbre4" : "arbre3", px, (nord ? Layout.LOT.nord : Layout.LOT.sud) + d, i, d < 0 ? 1 : .8); }
            foreach (double z in V(23, 33.4)) { P("lampadaire", -1.05, z, PI / 2); lampes.Add(V(-1, z)); }
            // jardin de la fontaine
            P("fontaine", 0, -11.5); P("banc", -3.8, -11.5, PI / 2); P("banc", 3.6, -11.5, -PI / 2);
            foreach (var (x, z) in new[] { (-6.8, -13.6), (-6.6, -9.4), (10.5, -12.4), (13.6, -10.2), (12.8, -14.0), (-10.8, 3.2), (-13.4, 1.6) }) if (!(x < -8 && z < 0 && e.lieux[Session.GARAGE].niveau != 0)) P("arbre0", x, z, x, .8);
            P("lampadaire", 4.2, -8.6); lampes.Add(V(4.2, -8.6));
            if (e.lieux[Session.GARAGE].niveau == 0) foreach (var (x, z) in new[] { (-13.0, -6.0), (-11, -9.5), (-13.4, -12.8) }) P("arbre1", x, z, x, .85);
            P("velo", -9.4, 4.7, .4); P("banc", -11.8, 4.9, PI);
            // l'aménagement de chaque ensemble se voit le long de sa façade
            for (int i = 0; i < e.lieux.Count; i++)
            {
                var l = Site.lieux[i]; var s = e.lieux[i]; var g = l.facade; if (g == null || s.niveau == 0) continue;
                double x0 = g[0], z0 = g[1], x1 = g[2], z1 = g[3], lg = Js.Hypot(x1 - x0, z1 - z0), ux = (x1 - x0) / lg, uz = (z1 - z0) / lg, yaw = Math.Abs(ux) > .5 ? 0 : PI / 2;
                bool Libre(double x, double z) => !l.unites.Any(u => { var pts = Pas(u); for (int k = 1; k < pts.Count; k++) if (Seg(x, z, pts[k - 1], pts[k]) < 1.25) return true; return Js.Hypot(u.panneau[0] - x, u.panneau[2] - z) < 1.1 && u.panneau[1] < 1; });
                void Poser(string m, double t, double ech = 1, double d = 0) { double x = x0 + ux * lg * t + uz * d, z = z0 + uz * lg * t + ux * d; if (Libre(x, z)) P(m, x, z, yaw, ech); }
                for (int k = 0; k < 4; k++) Poser("arbre4", (k + .5) / 4, .95);
                if (s.a > 1) foreach (double t in V(.06, .3, .46, .7, .94)) Poser("bac", t);
                if (s.a > 2) foreach (double t in V(.18, .58, .82)) { double x = x0 + ux * lg * t, z = z0 + uz * lg * t; if (Libre(x, z)) { P("lampadaire", x, z, yaw); lampes.Add(V(x, z)); } }
                if (s.a > 3) foreach (double t in V(.24, .52, .76)) Poser("banc", t);
                if (s.a > 4) { foreach (double t in l.id == "tour" || l.id == "chateau" ? V(.12, .88) : V(.4)) Poser("statue", t, .9); foreach (double t in V(.2, .8)) Poser("fanions", t, 1, .25); }
            }
            if (e.lieux[Session.IDX["chateau"]].niveau != 0) foreach (double s in V(-1, 1)) for (int k = 0; k < 4; k++) P("arbre2", s * 14.6, -67.5 - k * 2.4, k, .7);
            if (e.lieux[Session.IDX["peniches"]].niveau != 0) foreach (double z in V(-32, -25, -11.6, 3.4)) { P("lampadaire", -70, z, PI / 2); lampes.Add(V(-70, z)); }
            foreach (double z in V(-24.75, -5.25)) if (q > 2) P("banc", -72.4, z, -PI / 2);
        }

        // ---------------------------------------------------------------- bâtiments
        Bien B(int lieu, Maillage m, double x, double y, double z, double yaw = 0, double e = 1, double lit = 0, string[] t = null)
        {
            var b = new Bien { m = m, x = x, z = z, r = m.rayon + 1, lieu = lieu, f = I(x, y, z, yaw, e, lit: lit, t: t), ey = e }; biens.Add(b); return b;
        }
        void Batir(Etat e)
        {
            biens.Clear(); volumes.Clear(); void Vol(int lieu, params double[] c) => volumes.Add(new Volume { lieu = lieu, cadre = c });
            int va = e.lieux[0].niveau, vn = e.lieux[1].niveau, vg = e.lieux[Session.GARAGE].niveau, ig = Session.GARAGE;
            B(0, Mo("agence" + va, () => Modeles.agence(va, -1, -3)), -1, 0, -3, lit: .8); B(1, Mo("notaire" + vn, () => Modeles.notaire(vn, 11, -3)), 11, 0, -3, lit: .8);
            for (int i = 0; i < e.bureaux.Count; i++) B(0, Mo("bureau" + (va > 2 ? 3 : 1), () => Modeles.bureau(va)), Session.BureauX(i), .09, 3.05);
            if (vg != 0) { int k = Site.lieux[ig].niveaux[vg - 1].voitures; B(ig, Mo("garage" + k, () => Modeles.garage(k, -11, -8)), -11, 0, -8, lit: .8); }
            Layout.Lot(e.parking, out _, out _, out double entree, out double sortie);
            Vol(0, -7, 0, -7, 5, new[] { 5.6, 8.1, 7.4, 7.4, 11 }[va - 1], 5); Vol(1, 7.6, 0, -7, 14.6, vn > 2 ? 8 : 6, 4); Vol(-1, entree - 2, 0, 21, sortie + 2, 1.2, 36);
            for (int i = 0; i < e.lieux.Count; i++)
            {
                var s = e.lieux[i]; var l = Site.lieux[i]; if (l.quartier >= e.quartiers) continue;
                void ChantierDe(double w, double h, double d, double x, double y, double z) => B(i, Mo("chantier" + Js.Nombre(w) + Js.Nombre(h), () => Modeles.chantier(w, h, d)), x, y, z);
                if (l.role != "bien")
                {
                    if (s.fin != 0) { if (i == 0) ChantierDe(11, 3, 1.2, -1, va < 2 ? 3.4 : 6.4, -.4); else if (i == 1) ChantierDe(6, 2.5, 1.2, 11, 4.6, -.6); else if (vg == 0) ChantierDe(5, 2.8, 3, -11, 0, -4); else ChantierDe(4, 2.6, 1.6, -10.4, 0, -2.4 - Site.lieux[i].niveaux[vg - 1].voitures * 2.35 + 1); }
                    if (i > 1 && (vg != 0 || s.fin != 0)) Vol(i, l.cadre); continue;
                }
                if (s.niveau == 0 && s.fin == 0) continue;
                var us = e.unites[i]; int st = s.b, n = us.Count; var max = (double[])l.cadre.Clone(); volumes.Add(new Volume { lieu = i, cadre = max });
                for (int k = 0; k < n; k++)
                {
                    var u = us[k]; var d = l.unites[k]; bool v = u.e == "vendu"; int g = k, w; double lit = v ? .78 : .12;
                    switch (l.id)
                    {
                        case "tilleuls": { int f = (int)Js.Round((d.x + 12.5) / 5); w = f % 3; B(i, Mo("maison" + w + st, () => Modeles.maison(w, st)), d.x, 0, d.z, 0, 1, lit, L(FACADES[f], De(TOITS, f), De(PORTES, f))); break; }
                        case "lilas": w = k % 2; B(i, Mo("lilas" + w + st, () => Modeles.etageLilas(w, st)), d.x, .4 + k * 2.7, d.z, 0, 1, lit, L(null, null, "#5a7f8c")); break;
                        case "pavillons":
                            w = g % 2; B(i, Mo("pavillon" + w + st, () => Modeles.pavillon(w, st)), d.x, 0, d.z, 0, 1, lit, L(De(FACADES, g + 2), De(TOITS, g), De(PORTES, g)));
                            B(i, Mo("jardin" + s.a, () => Modeles.jardin(s.a)), d.x, 0, d.z); break;
                        case "villas": w = g % 2; B(i, Mo("villa" + w + st, () => Modeles.villa(w, st)), d.x, 0, d.z, 0, 1, lit, L("#fff", De(L("#8a6a52", "#4f5f6f", "#a97f56"), g), De(L("#e8674d", "#2f9aa0", "#f0b23c"), g))); break;
                        case "lofts": w = (int)Js.Round((d.x - 31) / 4.4) % 3; B(i, Mo("loft" + w + st, () => Modeles.loft(w, st)), d.x, 0, d.z, 0, 1, lit, L(null, null, De(PORTES, g))); break;
                        case "peniches": w = g; B(i, Mo("peniche" + w + st, () => Modeles.peniche(w, st)), -73.8, 0, d.z, 0, 1, lit, L(De(FACADES, g + 3), De(TOITS, g + 2), De(PORTES, g + 1))).flotte = g; break;
                        case "tour": w = k % 2; B(i, Mo("tour" + w + st, () => Modeles.etageTour(w, st)), 42, 4 + k * 3, -67.6, 0, 1, lit); break;
                        case "chateau": w = k == 0 ? 0 : k < 3 ? 1 : 2; B(i, Mo("chateau" + w + st, () => Modeles.chateau(w, st)), d.x, 0, d.z, 0, 1, lit); break;
                    }
                    var p = B(i, Mo(d.banniere ? (v ? "banniereVendu" : "banniere") : v ? "poteauVendu" : "poteau"), d.panneau[0], d.panneau[1], d.panneau[2], l.id == "peniches" ? .5 : 0, d.banniere ? 1 : 1.12); if (v) p.vendu = u.depuis;
                }
                if (l.id == "lilas") { B(i, Mo("baseLilas", Modeles.baseLilas), -42, 0, 3); if (n > 0) B(i, Mo("toitLilas" + (st > 4 ? 5 : st > 3 ? 4 : 1), () => Modeles.toitLilas(st)), -42, .4 + n * 2.7, 3, 0, t: L(null, "#6b7a94", "#5a7f8c")); max[4] = 2.4 + n * 2.7; }
                if (l.id == "tour") { B(i, Mo("halleTour", Modeles.halleTour), 42, 0, -67.6); if (n > 0) B(i, Mo("toitTour" + (st > 4 ? 5 : 1), () => Modeles.toitTour(st)), 42, 4 + n * 3, -67.6); max[4] = 6 + n * 3; }
                if (s.fin != 0)                              // le chantier occupe la place du prochain bien
                    for (int k = n; k < l.niveaux[s.niveau].places; k++)
                    {
                        var d = l.unites[k];
                        switch (l.id)
                        {
                            case "lilas": ChantierDe(13, 2.7, 9, -42, .4 + k * 2.7, 3); break;
                            case "tour": if (k == n) ChantierDe(12.4, 5.6, 11, 42, 4 + k * 3, -67.7); break;
                            case "peniches": B(i, Mo("chantier4-3", () => Modeles.chantier(8, 2.8, 3)), -78, .2, d.z + 1.2); break;
                            case "tilleuls": ChantierDe(4.6, 6, 5, d.x, 0, d.z); break;
                            case "lofts": ChantierDe(4.2, 6.4, 5, d.x, 0, d.z); break;
                            case "pavillons": ChantierDe(5.8, 3.4, 5, d.x, 0, d.z); break;
                            case "villas": ChantierDe(5.6, 5, 5, d.x, 0, d.z); break;
                            case "chateau": ChantierDe(k == 0 ? 7.2 : k < 3 ? 7 : 4.4, 8, 5, d.x, 0, d.z); break;
                        }
                    }
            }
        }

        // Reconstruit seulement ce qui a changé.
        public void Adapter(Session s)
        {
            var e = s.e; string neuf = e.ville + "/" + e.quartiers + "/" + e.parking + "/" + string.Join(",", e.lieux.Select(l => l.niveau + "." + l.a + "." + l.b + "." + (l.fin != 0 ? 1 : 0)));
            string cle = neuf + "/" + string.Join(",", e.unites.Select(us => string.Concat(us.Select(u => u.e == "vendu" ? '1' : '0'))));
            if (neuf != terrain) { terrain = neuf; if (!web) Cultiver(e); Sol(e); Planter(e); }
            if (cle != cleBiens) { cleBiens = cle; Batir(e); }
        }
        // Tout ce qui se voit d'un lieu, toits, clôture et clients compris, au niveau actuel et à celui qu'on bâtit ; −1 : le parking.
        public double[] Cadre(Session s, int i)
        {
            if (i < 0) { Layout.Lot(s.e.parking, out _, out _, out double entree, out double sortie); return new[] { entree - 2, 0, 21, sortie + 2, 2.6, 36 }; }
            var l = Site.lieux[i]; var q = s.e.lieux[i]; var c = (double[])l.cadre.Clone(); int k = q.niveau + (q.fin != 0 ? 1 : 0), n = l.niveaux[Math.Max(1, Math.Min(l.niveaux.Length, k)) - 1].places;
            c[4] = l.id switch { "agence" => new[] { 5.9, 8.3, 10, 10, 14.3 }[Math.Max(1, k) - 1], "notaire" => k > 4 ? 11.6 : 8.9, "tilleuls" => 9.2, "lilas" => 7 + n * 2.7, "garage" => 4, "pavillons" => 5.9, "lofts" => 8.2, "peniches" => 5, "villas" => 6.5, "tour" => 11.2 + n * 3, _ => 16.4 };
            c[0] -= .9; c[2] -= .3; c[3] += l.id == "peniches" ? 4 : .7; c[5] += l.id == "notaire" ? 5 : 1.9; return c;
        }
        public IEnumerable<(int lieu, Maillage m, Instance f)> Biens() { foreach (var b in biens) yield return (b.lieu, b.m, b.f); }
        public void Bondir(int lieu) => bonds[lieu] = t;

        // ---------------------------------------------------------------- lumière : une journée de huit minutes
        void Eclairer(double dt)
        {
            t += dt; heure = (heure + dt / 480) % 1;
            double h = heure, nuit = Lisse(.64, .74, h) * (1 - Lisse(.93, 1, h)), soir = Lisse(.5, .64, h) * (1 - Lisse(.68, .75, h)) + Lisse(.9, .96, h) * (1 - Lisse(.97, 1, h)) + (1 - Lisse(0, .06, h)) * .5, az = -.75 + (nuit > .5 ? .5 : h / .7 * .5);
            double[] Mel(double[] j, double[] s, double[] n) { var o = new double[3]; for (int i = 0; i < 3; i++) { double a = j[i] + (s[i] - j[i]) * Math.Min(1, soir); o[i] = a + (n[i] - a) * nuit; } return o; }
            lum.t = t % 3600; lum.nuit = nuit; lum.soleil = CameraRig.Unit(V(Math.Sin(az) * .8 * sens, .95 - .25 * soir * (1 - nuit), Math.Cos(az) * .8)); lum.oeil = V(-.14 * sens, .72, .68);
            lum.lumiere = Mel(V(1.30, 1.17, .95), V(1.42, .86, .50), V(.20, .27, .50)); lum.ciel = Mel(V(.42, .50, .62), V(.44, .39, .52), V(.17, .22, .40)); lum.sol = Mel(V(.34, .32, .25), V(.34, .26, .23), V(.09, .10, .17));
            lum.force = 1; lum.fond = Mel(V(.55, .74, .42), V(.55, .5, .32), V(.08, .13, .16));
        }

        // ---------------------------------------------------------------- une image
        // Un personnage garde sa propre orientation, adoucie d'une image à l'autre.
        const long CONSEILLER = 1L << 40, VOITURE = 2L << 40;
        Suivi Lisser(long id, double x, double z, double yaw, double dt, bool net)
        {
            if (!suivi.TryGetValue(id, out var a)) suivi[id] = a = new Suivi { x = x, z = z, yaw = yaw };
            double k = 1 - Math.Exp(-(net ? 40 : 10) * dt); a.vu = image; if (Js.Hypot(a.x - x, a.z - z) > 4) { a.x = x; a.z = z; a.yaw = yaw; }
            double ax = a.x, az = a.z; a.x += (x - a.x) * k; a.z += (z - a.z) * k; a.pas = Js.Hypot(a.x - ax, a.z - az) / Math.Max(dt, .001); a.ph = (a.ph + a.pas * dt * 4.1) % (2 * PI); double d = yaw - a.yaw; d -= Js.Round(d / (2 * PI)) * 2 * PI; a.yaw += d * (1 - Math.Exp(-11 * dt)); return a;
        }
        void Humain(string modele, Suivi a, double dx, double dz, double y, double e, double phase, double amp, double pose, string[] t, double bras = 0, double tour = 0)
        {
            double c = Math.Cos(a.yaw), s = Math.Sin(a.yaw), x = a.x + dx * c + dz * s, z = a.z + dz * c - dx * s;
            if (cam.Visible(x, z, 2)) r.Poser(Mo(modele), I(x, y, z, a.yaw + tour, e, phase: phase, amp: amp, pose: pose, t: t, bras: bras));
        }
        // `g0` : premier geste de la famille quand elle attend. Deux voisins n'ont jamais le même.
        void Famille(Client c, double x, double z, double yaw, bool marche, double dt, int pose, int g0)
        {
            var a = Lisser(c.id, x, z, yaw, dt, marche); int h = c.air; bool glisse = !marche && a.pas > .5; double ph = marche ? c.s * 4.1 : glisse ? a.ph : 0;
            for (int k = 0; k < c.n; k++)
            {
                int g = h / (k * 7 + 1); bool enfant = k == 2; double y = .05, bras = 0, tour = 0; if (!marche && !glisse && pose == 0) { var m = Geste((g0 + k) % 7, reduit ? 0 : t, h + k * 31); bras = Bras(m.g, m.d); tour = m.tour; y = .05 + m.y; } if (pose == 1 && !reduit) y = .05 + Math.Abs(Math.Sin(t * 7 + k)) * .22;
                double dx = k == 0 ? (c.n > 1 ? -.36 : 0) : k == 1 ? .4 : 0, dz = k == 0 ? 0 : k == 1 ? -.12 : marche ? -.85 : -.62;
                Humain("personne" + (enfant ? 0 : k == 1 ? 1 : (h >> 6) % 3), a, dx, dz, y, (enfant ? .78 : 1.16) - (k == 1 ? .05 : 0), ph + k * 2.1, marche || glisse ? .75 : 0, pose, L(De(HAUTS, g), De(BAS, g >> 3), De(PEAUX, h >> 4), De(CHEVEUX, (g >> 2) + k)), bras, tour);
            }
        }
        void Conseiller(Agent a, double x, double z, double yaw, bool marche, double dt, double s, int g)
        {
            var b = Lisser(CONSEILLER + a.id, x, z, yaw, dt, marche); var m = marche ? default : Geste(g, reduit ? 0 : t, a.air + a.id * 13); Humain("personne" + (3 + a.air % 2), b, 0, 0, .05 + m.y, 1.16, s * 4.1, marche ? .75 : 0, 0, L(null, "#34425c", De(PEAUX, a.air >> 3), De(CHEVEUX, a.air >> 5)), marche ? 0 : Bras(m.g, m.d), m.tour);
        }
        // La portière du côté où la famille descend : elle s'ouvre et se ferme en une demi-seconde.
        void Porte(Vehicule v, Suivi a, bool ouverte, double dt)
        {
            double k = a.porte = Math.Max(0, Math.Min(1, a.porte + (ouverte ? dt : -dt) * 2.2)); if (k == 0) return;
            bool car = v.t == "car"; double dx = car ? -1.22 : .88, dz = car ? 4.1 : .72, c = Math.Cos(a.yaw), s = Math.Sin(a.yaw); string teinte = v.t == "agence" ? marque : car ? "#17a0a5" : De(AUTOS, v.air >> 2);
            r.Poser(Mo("portiere"), I(a.x + dx * c + dz * s, car ? 1.05 : .88, a.z + dz * c - dx * s, a.yaw + (car ? -1 : 1) * (PI / 2 - 1.15 * k * k * (3 - 2 * k)) + (car ? PI : 0), 1, 1, car ? 1.9 : 1, 1, t: L(teinte)));
        }

        public void Dessiner(Session s, CameraRig camera, double dt, double part)
        {
            var e = s.e; Lieudit o; cam = camera; image++; cam.Calculer(); Adapter(s); Eclairer(dt);
            r.Commencer(); r.Poser(r.maillages["sol"], I(0, 0, 0));
            foreach (var d in decor) if (cam.Visible(d.x, d.z, d.r + 3)) r.Poser(d.m, d.f);
            foreach (var d in biens)
            {
                if (!cam.Visible(d.x, d.z, d.r + 5)) continue; double k = 1;
                if (bonds.TryGetValue(d.lieu, out double b)) { double q = (t - b) / .7; if (q < 1) k = 1 + Math.Sin(q * PI * 3) * .1 * (1 - q); else bonds.Remove(d.lieu); }
                if (d.vendu >= 0) { double q = (e.tic - d.vendu) / 12.0; if (q >= 0 && q < 1) k *= .4 + .6 * q + Math.Sin(q * PI) * .35; }
                d.f.ey = (float)(d.ey * k); if (d.flotte >= 0 && !reduit) d.f.y = (float)(.05 + Math.Sin(t * 1.1 + d.flotte * 2) * .07);
                r.Poser(d.m, d.f);
            }
            const double PASM = Site.marche / 30;
            foreach (var c in e.clients)
            {
                bool marche = false; double x = c.x, z = c.z, yaw = 0; int pose = 0;
                if (c.pts != null) { marche = c.att == 0; Layout.Situer(c.pts, Math.Min(Layout.Longueur(c.pts), c.s + (marche ? part * PASM : 0)), out o); x = o.x; z = o.z; yaw = Math.Atan2(o.dx, o.dz); }     // arrêté au bord d'une voie, on se tient debout
                else if (c.ph == "bureau") yaw = PI; else if (c.ph == "file") yaw = c.s < 11.2 ? PI + .5 : PI; else if (c.ph == "fileNotaire") yaw = c.s < 2.8 ? PI : -PI / 2;
                else if (c.ph == "doute") { x += .2; z += .5; pose = c.humeur > 0 ? 1 : 0; } else continue;
                if (double.IsNaN(x)) continue;
                int g = (c.ph == "file" || c.ph == "fileNotaire" ? (int)Js.Round(c.s / Session.ECART) : c.ph == "bureau" ? c.bureau + 1 : c.id) * 3;
                Famille(c, x, z, yaw, marche, dt, c.ph == "versNotaire" && c.s < 3.4 ? 1 : pose, g);
                Agent a = null; if (c.agent != 0) foreach (var q in e.agents) if (q.id == c.agent) { a = q; break; }
                if (a != null && a.ph == "suit")             // le conseiller ouvre la marche
                {
                    if (c.pts != null) { Layout.Situer(c.pts, Math.Min(Layout.Longueur(c.pts), c.s + 1.5), out o); Conseiller(a, o.x + o.dz * .5, o.z - o.dx * .5, Math.Atan2(o.dx, o.dz), marche, dt, c.s + .4, (g + 3) % 7); }
                    else if (c.ph == "doute") Conseiller(a, x + 1.1, z - .1, -.9, false, dt, 0, 4);
                }
            }
            foreach (var a in e.agents)
            {
                if (a.ph == "suit") continue;
                if (a.pts != null) { Layout.Situer(a.pts, a.s + (a.att != 0 ? 0 : part * PASM), out o); Conseiller(a, o.x, o.z, Math.Atan2(o.dx, o.dz), a.att == 0, dt, a.s, a.id % 7); } else if (a.ph == "bureau") Conseiller(a, a.x, a.z, 0, false, dt, 0, a.bureau < e.bureaux.Count && e.bureaux[a.bureau].client != 0 ? 7 : 8);
            }
            // le reste de l'équipe reste visible derrière les bureaux
            int n = 0; foreach (var a in e.agents) if (a.ph == "pause" && a.pts == null && n < 3) { Conseiller(a, 3.9 - n * .9, 1.55, .3 - n * .3, false, dt, 0, n == 0 ? 4 : n == 1 ? 1 : 3); n++; }
            foreach (var v in e.vehicules)
            {
                double x = v.x, z = v.z, dx = v.dx, dz = v.dz;
                if (v.ph == "route") { var leg = v.i < v.legs.Length ? v.legs[v.i] : v.legs[v.legs.Length - 1]; Layout.Situer(leg.p, Math.Min(Layout.Longueur(leg.p), v.s + v.v * part / 30), out o); x = o.x; z = o.z; dx = leg.r != 0 ? -o.dx : o.dx; dz = leg.r != 0 ? -o.dz : o.dz; }
                var a = Lisser(VOITURE + v.id, x, z, Math.Atan2(dx, dz), dt, true); if (!cam.Visible(a.x, a.z, 9)) continue;
                r.Poser(Mo(v.t == "agence" ? "voiture3" : v.t == "camion" ? "camion" : v.t == "tele" ? "tele" : v.t == "car" ? "car" : "voiture" + v.air % 3), I(a.x, .05, a.z, a.yaw, t: L(De(AUTOS, v.air >> 2))));
                Porte(v, a, s.Portiere(v), dt);
                if (v.ph == "route" && lum.nuit > .02) Lueur(a.x + Math.Sin(a.yaw) * 2, .09, a.z + Math.Cos(a.yaw) * 2, 5, .5, .42, .26, Math.Atan2(Math.Sin(a.yaw), Math.Cos(a.yaw)));
                if (v.ph == "decharge") { var u = Site.lieux[v.lieu].unites[v.unite]; double k = t * .5 % 1, px = a.x + (u.trottoir[0] - a.x) * k, pz = a.z + (u.trottoir[1] - a.z) * k; r.Poser(Mo("carton"), I(px, .3 + Math.Sin(k * PI) * .9, pz, t * 2)); }
            }
            if (e.quartiers > 2) for (int k = 0; k < 4; k++) { double a = t * .06 + k * .35; r.Poser(Mo("canard"), I(-90 + Math.Cos(a) * (6 + k), .05, -34 + Math.Sin(a) * 20, -a + PI, 1.5)); }
            if (lum.nuit > .02) { foreach (var l in lampes) if (cam.Visible(l[0], l[1], 5)) Lueur(l[0], .08, l[1], 5.2, .72, .47, .19, 10); Lueur(-1, .12, 4, 9, .55, .38, .18, 10); Lueur(11, .12, 3.4, 5, .42, .30, .15, 10); }
            if (!web) Vivre();
            Animer(dt);
            r.Finir(cam, lum);
            if (image % 240 == 0) foreach (var k in suivi.Where(p => p.Value.vu < image - 60).Select(p => p.Key).ToList()) suivi.Remove(k);
        }
        void Lueur(double x, double y, double z, double taille, double a, double b, double c, double cap) => r.halos.Add(new Halo { x = (float)x, y = (float)y, z = (float)z, taille = (float)taille, r = (float)a, v = (float)b, b = (float)c, cap = (float)cap });

        // ---------------------------------------------------------------- particules
        public void Jet(string type, double x, double y, double z, int n, double haut = 4, double force = 2, double vie = 1.4, double g = 9, double e = 1, double large = 0, double etale = 0)
        {
            if (!effets) return; double H() => hasard.NextDouble();
            for (int i = 0; i < n && particules.Count < 260; i++)
            {
                double a = H() * 6.28, f = H() * force;
                particules.Add(new Particule { type = type, x = x + Math.Cos(a) * large * H(), y = y, z = z + Math.Sin(a) * large * H(), vx = Math.Cos(a) * f, vy = haut * (.6 + H() * .6), vz = Math.Sin(a) * f, t = -etale * i, vie = vie * (.8 + H() * .4), g = g, e = e, c = CONFETTIS[i % 6], r = a });
            }
        }
        public void Fete(int l)
        {
            var c = l >= 0 && l < Site.lieux.Length ? Site.lieux[l].cadre : Site.parking.cadre;
            Jet("confetti", (c[0] + c[3]) / 2, Math.Min(9, c[4] * .7), c[5] - 1, reduit ? 12 : 46, large: (c[3] - c[0]) / 3, force: 3, haut: 6, vie: 1.9, g: 7); Jet("fumee", (c[0] + c[3]) / 2, .4, c[5], 7, large: 3, haut: .8, vie: .8, g: 0, e: .8);
        }
        void Animer(double dt)
        {
            var P = particules;
            for (int i = P.Count - 1; i >= 0; i--)
            {
                var p = P[i]; p.t += dt; if (p.t < 0) continue; if (p.t > p.vie) { P[i] = P[P.Count - 1]; P.RemoveAt(P.Count - 1); continue; }
                p.vy -= p.g * dt; p.x += p.vx * dt; p.y = Math.Max(.1, p.y + p.vy * dt); p.z += p.vz * dt; double k = p.t / p.vie, e = p.e * (p.type == "fumee" ? (.5 + k) * (1 - k) * 2 : Math.Min(1, (1 - k) * 3) * Math.Min(1, p.t * 9));
                r.Poser(Mo(p.type), I(p.x, p.y, p.z, p.type == "coeur" ? -.2 * sens + Math.Sin(p.t * 4) * .3 : p.r + p.t * 7, e != 0 ? e : 1, t: L(p.c)));
            }
        }
    }
}
