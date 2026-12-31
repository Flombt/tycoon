// La campagne autour de la ville, et ce qui occupe une parcelle avant qu'on y construise. Propre à la version Unity : le web garde ses prairies.
// Tout est tiré de la position, jamais au hasard : le même champ reste au même endroit d'une partie à l'autre.
// Sans dépendance à Unity, comme World.cs. `web` à vrai redonne exactement la ville du navigateur (Tests -- world).
using System;
using System.Collections.Generic;

namespace ClesEnMain
{
    public sealed partial class World
    {
        sealed class Champ { public string type; public double x, z, w, d; }
        sealed class Bete { public string m; public double x, z, phase; }
        sealed class Tracteur { public double x, z, l, phase; }
        readonly List<Champ> champs = new List<Champ>(); readonly List<Bete> betes = new List<Bete>(); readonly List<Tracteur> tracteurs = new List<Tracteur>(); readonly List<double[]> moulins = new List<double[]>();
        const double LARGE = 24, LONG = 20;                      // taille d'un champ dessiné ; l'échelle l'adapte à sa parcelle
        static readonly string[] CULTURES = { "ble", "verger", "lavande", "pre", "colline", "tournesol", "vigne", "ble", "etang", "pre", "potager", "colline" };

        // Une parcelle pas encore bâtie reste cultivée. Le champ s'en va dès le premier coup de pioche.
        static readonly Dictionary<string, (string type, double x, double z, double w, double d)> FRICHES = new Dictionary<string, (string, double, double, double, double)>
        {
            ["lilas"] = ("potager", -42, -1.6, 14, 11), ["pavillons"] = ("pre", 42, -5.4, 25, 17), ["lofts"] = ("tournesol", 42, -37.4, 25, 13), ["villas"] = ("verger", -42, -40.5, 25, 19),
            ["tour"] = ("vigne", 42, -74.5, 22, 16), ["chateau"] = ("lavande", 0, -77.5, 27, 19)
        };

        double Bosse(Champ c, double x, double z) { double a = (x - c.x) / (c.w * .85), b = (z - c.z) / (c.d * .85); return Forme.Bosse(Math.Sqrt(a * a + b * b), c.w * .28); }
        double Hauteur(double x, double z) { double h = 0; foreach (var c in champs) if (c.type == "colline" && Math.Abs(x - c.x) < c.w && Math.Abs(z - c.z) < c.d) h = Math.Max(h, Bosse(c, x, z)); return h; }
        // Dans un champ (et sa haie), aucun arbre semé au hasard.
        bool Cultive(double x, double z, double marge) { foreach (var c in champs) if (c.type != "colline" && Math.Abs(x - c.x) < c.w / 2 + marge && Math.Abs(z - c.z) < c.d / 2 + marge) return true; return false; }

        void Cultiver(Etat e)
        {
            champs.Clear(); betes.Clear(); tracteurs.Clear(); moulins.Clear();
            for (int i = 0; i < e.lieux.Count; i++) { var l = Site.lieux[i]; if (l.quartier < e.quartiers && e.lieux[i].niveau == 0 && e.lieux[i].fin == 0 && FRICHES.TryGetValue(l.id, out var q)) champs.Add(new Champ { type = q.type, x = q.x, z = q.z, w = q.w, d = q.d }); }
            // des repères reconnaissables de loin : deux fermes et deux moulins
            foreach (var (type, x, z) in new[] { ("ferme", -25.0, 63.0), ("moulin", 27.0, 61.0), ("moulin", -14.0, -121.0), ("ferme", 63.0, -121.0), ("ferme", 118.0, -40.0), ("moulin", -146.0, 78.0) }) { champs.Add(new Champ { type = type, x = x, z = z, w = 22, d = 18 }); if (type == "moulin") moulins.Add(V(x, z)); }
            var loin = new[] { Layout.Lointain(-1, 0), Layout.Lointain(1, 0) };
            for (int a = -11; a <= 11; a++) for (int b = -11; b <= 9; b++)
            {
                double h = Alea(a * 3.7 + 1.3, b * 5.1), h2 = Alea(b * 2.9, a * 4.3 + 7.7), x = a * 28 + (b & 1) * 11 + (h - .5) * 5, z = b * 24 + (h2 - .5) * 4, w = 19 + h * 6, d = 15.5 + h2 * 5;
                // la ville, ses quartiers à venir, le lac et le boulevard restent libres
                if (x + w / 2 > -92 && x - w / 2 < 74 && z + d / 2 > -99 && z - d / 2 < 43) continue; if (x - w / 2 < -66 && x + w / 2 > -132 && z - d / 2 < 14 && z + d / 2 > -82) continue;
                bool pris = false; foreach (var l in loin) for (int i = 1; i < l.Length && !pris; i++) for (int k = 0; k < 9 && !pris; k++) pris = Seg(x + (k % 3 - 1) * w / 2, z + (k / 3 - 1) * d / 2, l[i - 1], l[i]) < 10;
                foreach (var c in champs) if (Math.Abs(c.x - x) < (c.w + w) / 2 + 2.5 && Math.Abs(c.z - z) < (c.d + d) / 2 + 2.5) pris = true;
                if (pris || h * 7.3 % 1 < .3) continue;          // presque un tiers de bois entre les champs
                champs.Add(new Champ { type = CULTURES[(((a * 5 + b * 7) % 12) + 12) % 12], x = x, z = z, w = w, d = d });
            }
        }

        void Collines(Forme f, Rvb herbe) { foreach (var c in champs) if (c.type == "colline") f.colline(c.x, c.z, c.w * .85, c.d * .85, c.w * .28, herbe.Nuance(1.02), M.HERBE); }

        void Border(Champ c)
        {
            double x0 = c.x - c.w / 2 - .6, x1 = c.x + c.w / 2 + .6, z0 = c.z - c.d / 2 - .6, z1 = c.z + c.d / 2 + .6; int n = 0;
            void Haie(double x, double z) { double h = Alea(x, z); n++; if (h < .28) return; P(h > .93 ? "arbre1" : h > .87 ? "arbre0" : "arbre3", x, z, h * 6, h > .87 ? .8 : .8 + h * .45, t: Verdure(x, z)); }
            for (double x = x0; x <= x1; x += 2.3) { Haie(x, z0); if (c.type != "pre") Haie(x, z1); } for (double z = z0 + 2.3; z < z1; z += 2.3) { Haie(x0, z); Haie(x1, z); }
        }
        // Un vert à soi pour chaque arbre, autour de la couleur de la saison.
        string[] Verdure(double x, double z)
        {
            double h = Alea(x * 1.7 + 3, z * .9), k = .84 + h * .3; Rvb c = saison.feuille; double j = Alea(z, x + 5) - .5; int O(double v) => (int)Math.Max(0, Math.Min(255, Js.Round(v)));
            return L("#" + O(c.r * k * (1 + j * .34)).ToString("x2") + O(c.v * k).ToString("x2") + O(c.b * k * (1 - j * .5)).ToString("x2"));
        }
        void Peupler(Etat e)
        {
            foreach (var c in champs)
            {
                bool ville = c.x > -60 && c.x < 60 && c.z > -90 && c.z < 10; double ex = c.w / LARGE, ez = c.d / LONG, h = Alea(c.x, c.z);
                if (c.type == "colline") { for (int k = 0; k < 7; k++) { double a = k * 2.4 + h * 6, d = .16 + k * .055, x = c.x + Math.Cos(a) * d * c.w, z = c.z + Math.Sin(a) * d * c.d; P(k % 3 == 2 ? "arbre0" : "arbre2", x, z, a, .75 + Alea(x, z) * .4, y: Bosse(c, x, z) - .15, t: Verdure(x, z)); } continue; }
                if (c.type == "verger")
                {
                    P("champ-verger", c.x, c.z, 0, 1, ex, 1, ez); string fruit = De(L("#f3a9bf", "#ffd9e2", "#e8b04a"), (int)(h * 97));
                    for (int a = 0; a < 5; a++) for (int b = 0; b < 4; b++) { double x = c.x + (a - 2) * c.w * .2, z = c.z + (b - 1.5) * c.d * .24; P("arbre0", x, z, a + b, .72, t: L(fruit)); }
                }
                else if (c.type == "ferme" || c.type == "moulin") { P("champ-cour", c.x, c.z, 0, 1, ex, 1, ez); P(c.type, c.x, c.z, 0); if (c.type == "ferme") { for (int k = 0; k < 4; k++) P("meule", c.x + 5.5 + k % 2 * 1.9, c.z + 4 + k / 2 * 1.9, k); betes.Add(new Bete { m = "vache", x = c.x - 6, z = c.z + 6, phase = h * 9 }); } }
                else P("champ-" + c.type, c.x, c.z, 0, 1, ex, 1, ez);
                if (c.type == "ble") { if (h > .45 && !ville) tracteurs.Add(new Tracteur { x = c.x, z = c.z + (h - .7) * 8, l = c.w / 2 - 2, phase = h * 60 }); for (int k = 0; k < 3; k++) P("meule", c.x + (Alea(k, c.x) - .5) * c.w * .7, c.z + c.d / 2 - 1.6, k); }
                if (c.type == "pre") for (int k = 0; k < 6; k++) betes.Add(new Bete { m = h > .5 ? "vache" : "mouton", x = c.x + (Alea(k + .3, c.z) - .5) * c.w * .66, z = c.z + (Alea(c.x, k + .7) - .5) * c.d * .6, phase = k * 1.9 + h * 5 });
                if (c.type == "etang") for (int k = 0; k < 3; k++) betes.Add(new Bete { m = "canard", x = c.x + (k - 1) * 3, z = c.z + (k - 1) * 1.6, phase = k * 2.2 });
                if (!ville) Border(c);
            }
            // Dans une rue déjà ouverte, chaque terrain libre sert de jardin en attendant sa maison.
            string[] usages = L("jardinet", "aire", "piquenique", "serre");
            for (int i = 0; i < e.lieux.Count; i++)
            {
                var l = Site.lieux[i]; var s = e.lieux[i]; if (l.role != "bien" || s.niveau == 0 || l.id != "tilleuls" && l.id != "pavillons" && l.id != "lofts" && l.id != "villas") continue;
                for (int k = l.niveaux[Math.Min(l.niveaux.Length, s.niveau + (s.fin != 0 ? 1 : 0)) - 1].places; k < l.unites.Length; k++) { var u = l.unites[k]; P(usages[(k + i) % 4], u.x, u.z - 2.6); }
            }
        }
        // Une prairie n'est jamais unie : fleurs, touffes et cailloux là où aucun arbre n'a pris.
        void Fleurir(double x, double z, double h) { if (h < .5) P(h < .16 ? "fleurs0" : h < .3 ? "fleurs1" : h < .44 ? "touffe" : "cailloux", x, z, h * 40, .8 + h, y: Hauteur(x, z)); }

        void Vivre()
        {
            double q = reduit ? 0 : t;
            foreach (var b in betes)
            {
                double a = q * .11 + b.phase, x = b.x + Math.Sin(a) * 1.3, z = b.z + Math.Cos(a * .7) * .9; if (!cam.Visible(x, z, 3)) continue;
                r.Poser(Mo(b.m), I(x, .04, z, Math.Atan2(Math.Cos(a), -Math.Sin(a * .7) * .5), b.m == "canard" ? 1.4 : 1.15));
            }
            foreach (var w in tracteurs)
            {
                double l = w.l * 2, d = (q * 1.7 + w.phase * 3) % (l * 2); bool retour = d > l; double x = w.x - w.l + (retour ? l * 2 - d : d); if (cam.Visible(x, w.z, 4)) r.Poser(Mo("tracteur"), I(x, .3, w.z, retour ? -PI / 2 : PI / 2, 1.1));
            }
            // L'angle des ailes passe par le réglage d'amplitude des membres : le nuanceur tourne la pièce autour de son axe.
            foreach (var m in moulins) if (cam.Visible(m[0], m[1], 14)) r.Poser(Mo("ailes"), I(m[0] + 1.1, 0, m[1] + 3.7, PI / 2 + .3, 3.2, phase: PI / 2, amp: (q * .7 + m[0]) % (2 * PI) + .001));
        }

        // Pour les contrôles : où est posé chaque objet du décor, et ce qui appartient déjà à la ville.
        public IEnumerable<(string nom, double x, double z)> Decors() { foreach (var d in decor) yield return (d.m.nom, d.x, d.z); }
        public bool SurRoute(double x, double z)
        {
            foreach (var s in rues) if ((s.h ? Math.Abs(z - s.k) : Math.Abs(x - s.k)) < s.d && (s.h ? x : z) > s.a && (s.h ? x : z) < s.b) return true;
            foreach (int c in new[] { -1, 1 }) { var l = Layout.Lointain(c, 0); for (int i = 1; i < l.Length; i++) if (Seg(x, z, l[i - 1], l[i]) < 4) return true; } return false;
        }
        public bool Occupee(Etat e, double x, double z)
        {
            foreach (var s in rues) if ((s.h ? Math.Abs(z - s.k) : Math.Abs(x - s.k)) < 17 && (s.h ? x : z) > s.a - 17 && (s.h ? x : z) < s.b + 17) return true; if (Math.Abs(x) > 60) foreach (int c in new[] { -1, 1 }) { var l = Layout.Lointain(c, 0); for (int i = 1; i < l.Length; i++) if (Seg(x, z, l[i - 1], l[i]) < 18) return true; }
            if (Math.Abs(x) < 34 && z > 8 && z < 50) return true; return e.quartiers > 2 && x > -140 && x < -60 && z > -86 && z < 18;
        }

        // ---------------------------------------------------------------- modèles
        public static readonly Dictionary<string, Func<Forme>> campagne = new Dictionary<string, Func<Forme>>
        {
            ["champ-ble"] = () => { var f = new Forme(); f.plat(-12, -10, 12, 10, .03, "#d8b25a"); for (int k = 0; k < 10; k++) f.b(-11.6, .03, -9.6 + k * 1.94, 11.6, .62, -8.2 + k * 1.94, k % 2 == 0 ? "#ecc75a" : "#e2b94c", 0, .22); return f; },
            ["champ-lavande"] = () => { var f = new Forme(); f.plat(-12, -10, 12, 10, .03, "#c9ab7a"); for (int k = 0; k < 9; k++) { f.b(-11.5, .03, -9.4 + k * 2.14, 11.5, .3, -8.1 + k * 2.14, "#7ba05a"); f.b(-11.5, .3, -9.3 + k * 2.14, 11.5, .72, -8.2 + k * 2.14, k % 2 == 0 ? "#9a78d6" : "#8b69c9", 0, .3); } return f; },
            ["champ-tournesol"] = () => { var f = new Forme(); f.plat(-12, -10, 12, 10, .03, "#a98d58"); for (int k = 0; k < 8; k++) { double z = -9 + k * 2.4; f.b(-11.5, .03, z, 11.5, .95, z + 1.2, "#5f9a3e", 0, .15); for (int i = 0; i < 16; i++) { f.boule(-11 + i * 1.46, 1.12, z + .7 + i % 2 * .15, .42, .3, .36, "#f7c52e", 0, 0, 6, 3); f.boule(-11 + i * 1.46, 1.24, z + .92 + i % 2 * .15, .17, .2, .16, "#6b4423", 0, 0, 5, 3); } } return f; },
            ["champ-vigne"] = () => { var f = new Forme(); f.plat(-12, -10, 12, 10, .03, "#d2b783"); for (int k = 0; k < 8; k++) { double z = -9 + k * 2.45; for (int i = 0; i < 7; i++) f.b(-11.2 + i * 3.7, 0, z - .06, -11.06 + i * 3.7, 1.35, z + .06, "#8d6a45"); for (int i = 0; i < 12; i++) f.boule(-10.6 + i * 1.92, .92, z, .98, .42, .4, i % 3 == 0 ? "#6da144" : "#5b8f3b", 0, 1, 6, 4); } return f; },
            ["champ-verger"] = () => { var f = new Forme(); f.plat(-12, -10, 12, 10, .03, "#a5d06a", M.HERBE, 1); for (int k = 0; k < 4; k++) f.plat(-11.4, -7.9 + k * 4.8, 11.4, -6.5 + k * 4.8, .04, "#c5d987", M.HERBE, .5); return f; },
            ["champ-potager"] = () =>
            {
                var f = new Forme(); f.plat(-12, -10, 12, 10, .03, "#c9a874", 0, .8); string[] C = L("#6fae45", "#e2574a", "#f0a03c", "#7e5bb0", "#8cc152", "#e9d25a");
                for (int a = 0; a < 3; a++) for (int b = 0; b < 4; b++) { double x = -11 + a * 7.6, z = -9 + b * 4.7; f.b(x, 0, z, x + 6.4, .35, z + 3.3, "#8a6141"); for (int i = 0; i < 4; i++) for (int j = 0; j < 2; j++) f.boule(x + .9 + i * 1.55, .55, z + .85 + j * 1.6, .55, .4, .55, i % 2 == 0 ? "#5f9f42" : C[(a * 2 + b) % 6], 0, 1, 6, 3); }
                return f;
            },
            ["champ-pre"] = () =>
            {
                var f = new Forme(); f.plat(-12, -10, 12, 10, .03, "#9fd45f", M.HERBE, .8); void Pieu(double x, double z) => f.b(x - .1, 0, z - .1, x + .1, 1.15, z + .1, "#fbf3e2");
                for (int i = 0; i <= 8; i++) { Pieu(-12 + i * 3, 10); Pieu(-12 + i * 3, -10); } for (int i = 1; i < 7; i++) { Pieu(-12, -10 + i * 2.86); Pieu(12, -10 + i * 2.86); }
                foreach (double y in V(.45, .85)) { foreach (double z in V(-10, 10)) f.b(-12, y, z - .05, 12, y + .14, z + .05, "#fbf3e2"); foreach (double x in V(-12, 12)) f.b(x - .05, y, -10, x + .05, y + .14, 10, "#fbf3e2"); }
                f.b(5, 0, -8.6, 8.4, .6, -7.6, "#8d6a45"); f.plat(5.15, -8.45, 8.25, -7.75, .52, "#4aa9c9", M.EAU); return f;
            },
            ["champ-etang"] = () =>
            {
                var f = new Forme(); void Rive(double k, double y, Rvb c, int m) { var p = new List<double[]>(); for (int i = 0; i < 40; i++) { double a = i / 40.0 * 2 * PI, q = 1 + Math.Sin(a * 3 + 1) * .1 + Math.Sin(a * 5) * .05; p.Add(V(Math.Cos(a) * 10.4 * q * k, Math.Sin(a) * 8.4 * q * k)); } f.poly(p, y, c, m); }
                Rive(1.08, .02, "#e2d3a0", M.HERBE); Rive(.96, .035, "#4aa9c9", M.EAU); for (int k = 0; k < 16; k++) { double a = k * .41 + (k > 8 ? 2 : 0), x = Math.Cos(a) * 10, z = Math.Sin(a) * 8; f.b(x - .06, 0, z - .06, x + .06, 1.5, z + .06, "#5f8f43"); f.b(x - .12, 1.4, z - .12, x + .12, 1.9, z + .12, "#7a5230"); }
                f.b(-1, .05, 5.6, .8, .35, 10.2, "#b98a54"); for (int k = 0; k < 6; k++) f.disque(-5 + k * 1.7, .06, -3 + k % 3 * 1.5, .6, .6, 8, "#69b04c"); return f;
            },
            ["champ-cour"] = () => { var f = new Forme(); f.plat(-12, -10, 12, 10, .03, "#e0c894", 0, 2); return f; },
            ["ferme"] = () =>
            {
                var f = new Forme(); f.b(-8, 0, -6.5, 1, 4, .5, "#c8493a"); f.toit(-8, 4, -6.5, 1, 3.2, .5, 'x', .5, "#6a4a40", "#c8493a"); f.b(-5.2, 0, .5, -1.8, 3.1, .62, "#fbf3e2"); f.b(-4.9, 0, .6, -3.6, 2.8, .72, "#a63b30"); f.b(-3.4, 0, .6, -2.1, 2.8, .72, "#a63b30"); foreach (double x in V(-7.3, .1)) f.b(x - .4, 1.4, .5, x + .4, 2.4, .6, "#fff", M.VITRE);
                f.cyl(3.6, 0, -4.6, 1.5, 1.5, 6.6, 14, "#d9dde0"); f.boule(3.6, 6.6, -4.6, 1.5, 1.1, 1.5, "#b8402f", 0, 0, 14, 8);
                f.b(6, 0, -5.6, 10.4, 2.8, -.8, "#f6e2b8"); f.toit(6, 2.8, -5.6, 10.4, 1.9, -.8, 'z', .4, "#c8653a", "#f6e2b8"); f.b(7.7, 0, -.8, 8.7, 2, -.68, "#2f7d86"); return f;
            },
            ["moulin"] = () =>
            {
                var f = new Forme(); f.cyl(0, 0, 0, 3.3, 2.2, 8.4, 16, "#fff6e6"); f.cyl(0, 8.4, 0, 2.6, .1, 2.4, 16, "#c8553a"); f.b(-.7, 0, 3, .7, 2.2, 3.35, "#2f7d86"); f.b(-.5, 4.6, 2.3, .5, 5.8, 2.9, "#fff", M.VITRE); f.a(0, 0, 0, .3, () => f.b(-.22, 7.75, 1.6, .22, 8.2, 3.9, "#6a4a40"));
                f.b(5, 0, -4, 9.4, 2.6, 0, "#f6e2b8"); f.toit(5, 2.6, -4, 9.4, 1.7, 0, 'x', .4, "#c8553a", "#f6e2b8"); for (int k = 0; k < 4; k++) f.boule(-6 + k * 1.1, .45, 4 + k % 2 * .9, .55, .5, .4, "#efe0bd", 0, 0, 7, 4); return f;
            },
            ["ailes"] = () =>
            {
                var f = new Forme(); f.membre(4, 2.49, () => { for (int k = 0; k < 4; k++) { double a = k * PI / 2, c = Math.Cos(a), s = Math.Sin(a); double[] Q(double u, double v) => V(0, 2.49 + u * s + v * c, u * c - v * s); f.face(Q(.1, -.05), Q(2.3, -.05), Q(2.3, .05), Q(.1, .05), V(-1, 0, 0), "#7a5230"); f.face(Q(.5, .05), Q(2.3, .05), Q(2.3, .52), Q(.5, .4), V(-1, 0, 0), "#fffaf0"); } f.b(-.1, 2.37, -.12, .02, 2.61, .12, "#5a3f34"); }); return f;
            },
            ["meule"] = () => { var f = new Forme(); f.cyl(0, 0, 0, .85, .85, 1.15, 12, "#e6c35c"); f.disque(0, 1.17, 0, .5, .5, 10, "#d3aa45"); return f; },
            ["mouton"] = () => { var f = new Forme(); foreach (double x in V(-.24, .24)) foreach (double z in V(-.4, .4)) f.b(x - .07, 0, z - .07, x + .07, .45, z + .07, "#3f3a3a"); f.boule(0, .78, 0, .5, .44, .72, "#fffaf0", 0, 1, 8, 5); f.boule(0, 1.02, .78, .2, .24, .27, "#3f3a3a", 0, 0, 6, 4); f.boule(0, 1.2, .64, .24, .17, .2, "#fffaf0", 0, 0, 6, 4); return f; },
            ["vache"] = () => { var f = new Forme(); foreach (double x in V(-.32, .32)) foreach (double z in V(-.62, .62)) f.b(x - .1, 0, z - .1, x + .1, .7, z + .1, "#f4ece0"); f.b(-.48, .62, -.95, .48, 1.5, .9, "#fffaf0", 0, .12); f.b(-.5, .95, -.5, .5, 1.52, .15, "#8a5636", 0, .1); f.b(-.28, 1.15, .88, .28, 1.75, 1.45, "#8a5636", 0, .08); f.b(-.2, 1.12, 1.4, .2, 1.42, 1.6, "#f2c1b0"); foreach (double x in V(-.32, .22)) f.b(x, 1.72, 1, x + .1, 1.95, 1.1, "#efe6cf"); return f; },
            ["tracteur"] = () => { var f = new Forme(); foreach (double x in V(-.85, .85)) { f.boule(x, .85, -.7, .24, .85, .85, "#2c3138", 0, 0, 12, 8); f.boule(x, .85, -.7, .27, .36, .36, "#f3c33f", 0, 0, 8, 5); f.boule(x * .85, .5, 1.25, .18, .5, .5, "#2c3138", 0, 0, 10, 6); } f.b(-.5, .7, -.4, .5, 1.45, 1.8, "#3c9a5b", 0, .1); f.b(-.62, .9, -1.3, .62, 1.5, -.2, "#358a51"); f.b(-.55, 1.5, -1.2, .55, 2.4, -.15, "#fff", M.VITRE); f.b(-.7, 2.4, -1.35, .7, 2.55, 0, "#fffaf0"); f.b(.3, 1.4, 1.1, .42, 2.2, 1.22, "#2c3138"); return f; },
            ["fleurs0"] = () => Bouquet("#ff8fa8", "#ffffff", "#ffd34a"), ["fleurs1"] = () => Bouquet("#b48bef", "#ffe27a", "#ffffff"),
            ["touffe"] = () => { var f = new Forme(); for (int k = 0; k < 7; k++) { double a = k * .9, x = Math.Cos(a) * .22, z = Math.Sin(a) * .2; f.tri(V(x - .09, 0, z), V(x + .09, 0, z), V(x * 2.2, .5 + k % 3 * .12, z * 2), V(0, .7, .7), k % 2 == 0 ? "#7dbb4c" : "#94cb5d"); } return f; },
            ["cailloux"] = () => { var f = new Forme(); f.boule(0, .1, 0, .42, .3, .36, "#c9c6bd", 0, 1, 6, 4); f.boule(.5, .06, .22, .24, .17, .22, "#b5b2a8", 0, 1, 6, 4); return f; },
            ["jardinet"] = () => { var f = new Forme(); f.plat(-1.9, -2.6, 1.9, 2.4, .05, "#d6bd8c", 0, .3); foreach (double z in V(-1.6, .1, 1.6)) { f.b(-1.6, 0, z - .5, 1.6, .32, z + .5, "#8a6141"); for (int i = 0; i < 5; i++) f.boule(-1.25 + i * .62, .48, z, .26, .24, .3, z < 0 ? "#6fae45" : z < 1 ? "#e2574a" : "#f0a03c", 0, 1, 6, 3); } f.b(1.2, 0, -3.4, 2.1, 1.7, -2.7, "#b98a54"); f.toit(1.2, 1.7, -3.4, 2.1, .5, -2.7, 'x', .15, "#4e6b74", "#b98a54"); return f; },
            ["aire"] = () => { var f = new Forme(); f.plat(-2, -2.6, 2, 2.4, .05, "#f0dca6", 0, .6); foreach (double x in V(-1.5, 1.5)) { f.b(x - .06, 0, -1.9, x + .06, 2.2, -1.78, "#e8503a"); f.b(x - .06, 0, -.7, x + .06, 2.2, -.58, "#e8503a"); } f.b(-1.6, 2.15, -1.32, 1.6, 2.3, -1.16, "#e8503a"); foreach (double x in V(-.7, .7)) { f.b(x - .32, .6, -1.4, x + .32, .68, -1.08, "#3f8fd0"); foreach (double q in V(-.28, .28)) f.b(x + q - .02, .68, -1.26, x + q + .02, 2.15, -1.22, "#5a6470"); } f.b(-1.4, 0, .7, -.6, 1.3, 1.4, "#ffc93f"); f.face(V(-.6, 1.3, .75), V(1.3, .1, .75), V(1.3, .1, 1.35), V(-.6, 1.3, 1.35), V(.5, .8, 0), "#3f8fd0"); return f; },
            ["piquenique"] = () => { var f = new Forme(); f.plat(-1.7, -1.6, 1.7, 1.6, .05, "#a9d86e", M.HERBE, .6); f.b(-1.1, .68, -.45, 1.1, .78, .45, "#b98a54"); foreach (double x in V(-.8, .8)) f.b(x - .08, 0, -.35, x + .08, .7, .35, "#8d6a45"); foreach (double z in V(-1, .75)) f.b(-1.1, .38, z, 1.1, .46, z + .28, "#b98a54"); f.cyl(0, .78, 0, .05, .05, 1.7, 6, "#fffaf0"); f.cyl(0, 2.2, 0, 1.6, .05, .7, 10, "#e8503a"); return f; },
            ["serre"] = () => { var f = new Forme(); f.b(-1.6, 0, -2.4, 1.6, 1.4, 2, "#fff", M.VITRE); f.toit(-1.6, 1.4, -2.4, 1.6, .9, 2, 'z', .06, "#d9f0f2", "#d9f0f2"); foreach (double z in V(-2.4, -.2, 2)) foreach (double x in V(-1.62, 1.54)) f.b(x, 0, z - .05, x + .08, 1.45, z + .05, "#fffaf0"); f.b(-.45, 0, 2, .45, 1.3, 2.08, "#2f9d63"); for (int i = 0; i < 3; i++) f.boule(-1.2 + i * .5, .25, 2.7, .22, .25, .22, i % 2 == 0 ? "#ef4d6b" : "#ffcf3f", 0, 1, 6, 3); return f; }
        };
        static Forme Bouquet(params string[] c) { var f = new Forme(); for (int k = 0; k < 9; k++) { double a = k * 2.4, d = .15 + k * .11, x = Math.Cos(a) * d, z = Math.Sin(a) * d; f.b(x - .02, 0, z - .02, x + .02, .3, z + .02, "#6aa84a"); f.boule(x, .34, z, .12, .08, .12, c[k % 3], 0, 0, 5, 3); } return f; }
    }
}
