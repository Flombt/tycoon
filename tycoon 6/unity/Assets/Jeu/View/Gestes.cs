// Port de js/view/gestes.js : les gestes de chacun, le store du banc d'essai, le fourgon du plombier. Sans UnityEngine.
using System;
using System.Collections.Generic;

namespace Trone
{
    public enum Geste { Repos, Tourne, Pulverise, Visse, Peint, Branche, Frotte, Couronne, Vanne, Enroule, Cloue, Emballe, Marteau, Pelle, Salut, Porte, Marche }

    // Une pose : les deux bras (lever, écarter), le buste penché, le corps tourné, la tête.
    public struct Attitude { public double g0, g1, d0, d1, penche, tourne, tete, pas, bob; }

    public static class Gestes
    {
        static readonly Dictionary<string, Geste> METIERS = new Dictionary<string, Geste>
        {
            ["moulage"] = Geste.Tourne, ["emaillage"] = Geste.Pulverise, ["chasse"] = Geste.Visse, ["decor"] = Geste.Peint, ["jets"] = Geste.Branche, ["dorure"] = Geste.Frotte, ["royal"] = Geste.Couronne,
            ["essai"] = Geste.Vanne, ["papier"] = Geste.Enroule, ["abattants"] = Geste.Cloue, ["emballage"] = Geste.Emballe,
        };
        static double Creneau(double u, double periode, double duree) { double a = ((u % periode) + periode) % periode, q = a < duree ? Math.Sin(a / duree * Math.PI) : 0; return q * q; }      // un geste de temps en temps

        // Chacun a son rythme, son décalage et sa main : deux voisins ne font jamais le même geste au même instant.
        // « Mouvements réduits » ralentit tout et garde un tiers de l'ampleur.
        public static Attitude Pose(Geste geste, int n, double t, bool calme)
        {
            double k = calme ? 0.3 : 1, u = t * (0.84 + (n * 3 % 5) * 0.08) * (calme ? 0.4 : 1) + n * 1.9; double s(double v, double a) => Math.Sin(u * v) * a * k; double c(double v, double a) => Math.Cos(u * v) * a * k;
            var o = new Attitude { g1 = 0.12, d1 = -0.12, tete = Math.Sin(u * 0.7 + n * 2) * 0.16 * k, bob = Math.Sin(u * 2.4) * 0.012 * k };
            void Met(double g0, double g1, double d0, double d1, double penche = 0, double tourne = 0) { o.g0 = g0; o.g1 = g1; o.d0 = d0; o.d1 = d1; o.penche = penche; o.tourne = tourne; }
            switch (geste)
            {
                case Geste.Tourne: Met(-1.15 + s(5, 0.18), 0.3 + c(5, 0.18), -1.15 - s(5, 0.18), -0.3 + c(5, 0.18), 0.17 + s(2.5, 0.04)); break;
                case Geste.Pulverise: Met(-0.35, 0.05, -1.5 + s(5.2, 0.12), -0.05 + s(2.6, 0.5), 0.05, s(2.6, 0.24)); break;
                case Geste.Visse: Met(-1.4, 0.34, -1.2 + s(4, 0.1), -0.25 + s(11, 0.28), 0.2 + s(1.6, 0.06)); break;
                case Geste.Peint: Met(-0.85, 0.42, -1.5 + s(3.2, 0.5), -0.18 + c(1.6, 0.2), 0.06, s(1.1, 0.1)); break;
                case Geste.Branche: Met(-1.6 + s(7, 0.24), 0.36, -1 + s(5.3, 0.3), -0.36, 0.16, s(1.7, 0.08)); break;
                case Geste.Frotte: Met(-1, 0.24, -1.25 + s(8, 0.16), -0.1 + c(8, 0.36), 0.14 + s(4, 0.03)); break;
                case Geste.Couronne: Met(-2.2 + s(2.2, 0.35), 0.26, -1.35 + s(4.4, 0.3), -0.3 + c(2.2, 0.16), 0.04 - s(2.2, 0.07), s(1.1, 0.14)); break;
                case Geste.Vanne: Met(-1.3 + c(3, 0.14), 0.16 + s(3, 0.48), -1.3 - c(3, 0.14), -0.16 + s(3, 0.48), 0.08, s(3, 0.1)); break;
                case Geste.Enroule: Met(-1.1 + s(5, 0.5), 0.12, -1.1 + c(5, 0.5), -0.12, 0.08); break;
                case Geste.Cloue: Met(-0.95, 0.32, -1.1 - Math.Abs(Math.Sin(u * 4.6)) * 0.95 * k, -0.12, 0.14); break;
                case Geste.Emballe: Met(-1.05, -0.2 + s(3.4, 0.5), -1.05, 0.2 - s(3.4, 0.5), 0.15, s(1.7, 0.14)); break;
                case Geste.Marteau: Met(-1.5 + s(10, 0.8), 0.12, -0.5, -0.12, 0.08); break;
                case Geste.Pelle: Met(-0.9 + s(4, 0.45), 0.25, -0.9 + s(4, 0.45), -0.12, 0.18 - s(4, 0.16), c(2, 0.18)); break;
                case Geste.Salut: Met(-2.7 + s(8, 0.25), -0.15, -0.1, -0.12); break;
                case Geste.Porte: o.pas = s(9, 0.6); Met(-1.35, 0.12, -1.35, -0.12, -0.05); break;
                case Geste.Marche: { double w = s(9, 1); o.pas = w * 0.6; o.bob = Math.Abs(c(9, 1)) * 0.05; Met(w * 0.6, 0.12, -w * 0.6, -0.12); break; }
                default:
                    switch (n % 5)                                                                                                     // personne n'attend au garde-à-vous
                    {
                        case 0: Met(-1 + s(1.2, 0.05), 0.75, -0.9 - s(1.2, 0.05), -0.75, -0.03, s(0.5, 0.2)); break;                                                 // bras croisés
                        case 1: { double e = Creneau(u, 7, 2.4) * k; Met(0.15, -0.5, -0.1 - 2.4 * e, -0.12 - 0.2 * e, 0, s(0.45, 0.35)); break; }                     // main sur la hanche, puis au casque
                        case 2: Met(-1.25, 0.45, -1.15 + s(3.1, 0.14), -0.42 + s(6.3, 0.07), 0.12); o.tete = s(0.6, 0.3); break;                                     // note sur son carnet
                        case 3: { double e = Creneau(u, 8, 3) * k; Met(-2.7 * e, 0.12 - 0.3 * e, -2.7 * e, -0.12 + 0.3 * e, -0.1 * e, s(0.6, 0.12)); break; }          // s'étire
                        default: Met(0.5 + s(1.1, 0.06), 0.3, 0.5 - s(1.1, 0.06), -0.3, 0.04, s(0.7, 0.4)); break;                                                   // mains dans le dos, regarde la chaîne
                    }
                    break;
            }
            if (n % 2 == 1 && geste != Geste.Marche && geste != Geste.Repos) { double a = o.g0, b = o.g1; o.g0 = o.d0; o.g1 = -o.d1; o.d0 = a; o.d1 = -b; o.tourne = -o.tourne; }      // une personne sur deux est gauchère
            return o;
        }
        public static Geste Metier(Facility spec, bool actif) => !actif ? Geste.Repos : spec.hidden ? Geste.Pelle : METIERS[spec.id];

        // La composition du paysage : bois serrés, lisières de buissons, clairières fleuries, rochers groupés. a : le tirage, b : lequel des deux arbres.
        static double Pente(double x, double a, double b) { double q = Js.Clamp((x - a) / (b - a), 0, 1); return q * q * (3 - 2 * q); }
        public static string Plante(double x, double z, double a, double b)
        {
            double bois = Math.Sin(x * 0.11 + 1.3) + Math.Sin(z * 0.13 - 0.7) + Math.Sin((x + z) * 0.07), foret = Pente(bois, -0.1, 0.9), lisiere = Math.Max(0, 1 - Math.Abs(bois + 0.05) / 0.75), pre = (1 - foret) * Pente(Math.Sin(x * 0.31) + Math.Sin(z * 0.27 + 1), 0.35, 0.9), roc = Pente(Math.Sin(x * 0.23 + 4) + Math.Sin(z * 0.19 + 2), 1.25, 1.6);
            double A = 0.05 + 0.75 * foret, B = A + 0.05 + 0.36 * lisiere, F = B + 0.03 + 0.5 * pre * (1 - lisiere), R = F + 0.35 * roc; return a < A ? b < 0.55 ? "arbreA" : "arbreB" : a < B ? "buisson" : a < F ? "fleur" : a < R ? "rocher" : null;
        }

        // Le store d'une cabine du banc d'essai : 1 fermé. Baissé pendant l'essai seulement, relevé pour laisser entrer et sortir la cuvette.
        public const double Avant = 0.82, Large = 1.64, Haut = 3, Bas = 0.5, Temps = 8;
        public static double Store(Item it, double tick, bool calme) { if (it == null || it.Phase != Phase.Work) return 0; double q = Math.Min(tick - it.since, it.until - tick) / Temps; return calme ? q > 0 ? 1 : 0 : Js.Clamp(q, 0, 1); }
    }

    // Le fourgon du plombier : il arrive par la route, se gare, repart par la route. Une offre reprise d'une sauvegarde le trouve déjà garé.
    public sealed class Visite
    {
        static double[] P(double x, double z) => new[] { x, z };
        static IEnumerable<double[]> Arc(double R, bool retour = false) { for (int k = 0; k <= 10; k++) { double a = (retour ? 10 - k : k) / 10.0 * Math.PI / 2; yield return P(-34 - R * Math.Cos(a), -42 + R * Math.Sin(a)); } }
        static Line Chemin(double rayon, params object[] o) { var l = new List<double[]>(); foreach (var e in o) if (e is double[] p) l.Add(p); else l.AddRange((IEnumerable<double[]>)e); return new Line(l, rayon); }
        static readonly double G = Yard.Guest;
        static readonly Line VIENT = Chemin(2.4, P(-56.4, -78), Arc(22.4), P(G, -19.6), P(G, -4.4)), RECULE = Chemin(0, P(G, -4.4), P(G, -7.6)),
            PART = Chemin(2.4, P(G, -7.6), P(G, -5), P(-18.4, -5), P(-18.4, -16.5), P(-26, -16.5), Arc(25.5, true), P(-59.5, -78));
        static readonly double[][] DEGAGE = { P(G, -10), P(-18.4, -6), P(-18.4, -11.6) };

        public string etat; public double depuis = 9; double d;
        public Visite(bool present) { etat = present ? "la" : ""; }
        static Line Ligne(string e) => e == "vient" ? VIENT : e == "recule" ? RECULE : PART;

        // libre(x, z) : personne à moins de quatre mètres de ce point. Le fourgon s'arrête plutôt que de couper la route.
        public void Avancer(double dt, bool present, Func<double, double, bool> libre)
        {
            depuis += dt;
            if (etat == "") { if (present && libre(-56.4, -78) && libre(-56.4, -73)) { etat = "vient"; d = 0; } return; }
            if (etat == "la") { if (!present && depuis > 1 && Array.TrueForAll(DEGAGE, p => libre(p[0], p[1]))) { etat = "recule"; d = 0; } return; }
            var l = Ligne(etat); double reste = l.length - d, v = etat == "recule" ? 2.5 : etat == "vient" ? Math.Min(10, 1 + reste * 0.9) : Math.Min(11, 2 + d * 0.7);
            var q = l.At(d); var e = l.At(Math.Min(l.length, d + 4.4)); if (etat != "recule" && reste > 5 && !libre(e.x + q.dx * 0.4, e.z + q.dz * 0.4)) return;
            d += v * dt; if (d < l.length) return;
            d = 0; depuis = 0; etat = etat == "vient" ? "la" : etat == "recule" ? "part" : "";
        }
        public Pose? Ou()
        {
            if (etat == "") return null; if (etat == "la") return new Pose { x = G, z = -4.4, dx = 0, dz = 1 };
            var q = Ligne(etat).At(d); if (etat == "recule") { q.dx = -q.dx; q.dz = -q.dz; } return q;
        }
    }
}
