// Port de tests/economy.js : le vrai moteur est joué, les prix en sortent, sept joueurs les jugent.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Trone.Tests
{
    public static class Economy
    {
        const int HZ = Session.HZ;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        // Les seuils de l'original.
        const double Premier = 20, Achats3 = 8, Sec10 = 90, SecMax = 210, Zone2Min = 3, Zone2Max = 25, DureeMin = 1.5, DureeMax = 6, Profils = 1.5, Absence = 60;

        struct Achat { public Kind kind; public int i, n; public double r; }

        static List<Achat> Ordre(SiteSpec s)      // un hall s'ouvre quand le précédent a deux paliers de recul, les crans se glissent entre
        {
            var l = new List<Achat>(); const int Z = 2;
            for (int i = 0; i < s.facilities.Length; i++)
            {
                var f = s.facilities[i]; double fin = 0.02 * i, avant = f.role == "work" ? 0 : 0.15;
                for (int n = f.openLevel; n < f.levels.Length; n++) l.Add(new Achat { kind = Kind.Level, i = i, n = n, r = f.zone * Z + n + fin - avant });
                for (int n = 0; n < 4; n++)
                {
                    l.Add(new Achat { kind = Kind.Speed, i = i, n = n, r = f.zone * Z + 0.55 + n + fin });
                    l.Add(new Achat { kind = Kind.Fare, i = i, n = n, r = f.zone * Z + 0.8 + n + fin });
                }
            }
            for (int z = 1; z < s.zones.Length; z++) l.Add(new Achat { kind = Kind.Zone, i = z, n = z, r = z * Z - 0.02 });
            double last = (s.zones.Length - 1) * Z + 3; int N = s.parking.levels.Length;
            for (int n = 1; n < N; n++) l.Add(new Achat { kind = Kind.Parking, i = 0, n = n, r = 0.9 + (last - 0.9) * (n - 1) / (N - 1) });
            return l.OrderBy(a => a.r).ToList();      // tri stable, comme en JavaScript
        }
        static double Rond(double v)
        {
            if (v < 20) return Math.Max(1, Math.Floor(v));
            double e = Math.Floor(Math.Log10(v)), pas = v < 100 ? 5 : Math.Pow(10, e - 1) * (v / Math.Pow(10, e) >= 5 ? 5 : 1);
            return Math.Floor(v / pas) * pas;
        }
        static double Precedent(SiteSpec s, Achat a)
        {
            int n = a.n - 1; if (n < 0) return 0;
            switch (a.kind)
            {
                case Kind.Level: return s.facilities[a.i].levels[n].cost;
                case Kind.Speed: return s.facilities[a.i].speedCosts[n];
                case Kind.Fare: return s.facilities[a.i].fareCosts[n];
                case Kind.Zone: return s.zones[n].cost;
                default: return s.parking.levels[n].cost;
            }
        }
        static void Poser(SiteSpec s, Achat a, double prix)
        {
            switch (a.kind)
            {
                case Kind.Level: s.facilities[a.i].levels[a.n].cost = prix; break;
                case Kind.Speed: s.facilities[a.i].speedCosts[a.n] = prix; break;
                case Kind.Fare: s.facilities[a.i].fareCosts[a.n] = prix; break;
                case Kind.Zone: s.zones[a.i].cost = prix; break;
                default: s.parking.levels[a.n].cost = prix; break;
            }
        }

        // Le barème est calculé et jugé sur une usine déjà en route, aux camions réguliers : le rythme d'une vraie partie ne change aucun prix. « economy » juge le vrai jeu.
        static SiteSpec Rodage(SiteSpec s, double secondes) { s.warmSeconds = secondes; s.trafic = new Trafic { plein = 1, vide = 1 }; return s; }

        // Le joueur de référence achète dans l'ordre. Chaque prix est ce qu'il a gagné pendant l'attente voulue.
        static Prix Tarifer(double heures, double courbe)
        {
            var s = Site.Neuf(); var o = Ordre(s); int n = o.Count; const double debut = 7;
            var poids = o.Select((_, k) => Math.Pow((k + 1) / (double)n, courbe)).ToArray();
            double ampleur = Math.Max(1, (heures * 3600 - debut * n) / Js.Sum(poids));
            s.startingCoins = 60; Rodage(s, 80);
            var j = new Session(s); int dernier = j.Tick;
            for (int k = 0; k < n; k++)
            {
                var a = o[k];
                double attente = debut + ampleur * poids[k], fare = a.kind == Kind.Zone ? 60 * a.i : a.kind == Kind.Parking ? 12 * a.n : s.facilities[a.i].fare;
                double plancher = Math.Max(Precedent(s, a) * 1.18, fare * 3), limite = j.Tick + (attente * 6 + 600) * HZ, part = k == 0 ? 0.45 : 0.97;
                while (true)
                {
                    bool libre = a.kind == Kind.Parking ? j.state.parkingAt == 0 : a.kind == Kind.Zone || !j.Building(a.i);
                    if (libre && (k == 0 || j.Tick - dernier >= attente * HZ) && Rond(j.Coins * part) >= plancher) break;
                    if (j.Tick > limite) throw new Exception($"Économie bloquée : {a.kind} {a.i} {a.n} {j.Coins} pièces, {j.IncomePerMinute}/min");
                    if (j.state.goal < s.goals.Length) s.goals[j.state.goal].reward = Rond(Math.Max(10, j.IncomePerMinute / 60 * 18));
                    j.Step();
                }
                Poser(s, a, Rond(j.Coins * part));
                var q = j.QuoteOf(a.kind, a.i);
                if (!j.Buy(q)) throw new Exception($"Achat refusé : {a.kind} {a.i} {a.n} {q.reason}");
                dernier = j.Tick;
            }
            return Site.Relever(s);
        }

        public static List<Quote> Offres(Session j)
        {
            var l = new List<Quote>();
            for (int i = 0; i < j.site.facilities.Length; i++) { l.Add(j.QuoteOf(Kind.Level, i)); l.Add(j.QuoteOf(Kind.Speed, i)); l.Add(j.QuoteOf(Kind.Fare, i)); }
            for (int z = 1; z < j.site.zones.Length; z++) l.Add(j.QuoteOf(Kind.Zone, z));
            l.Add(j.QuoteOf(Kind.Parking));
            return l;
        }
        static double Gain(Session j, Quote o)
        {
            if (o.kind == Kind.Zone || o.kind == Kind.Parking) return j.IncomePerMinute * 0.3;
            var f = j.state.facilities[o.index]; var a = j.Now(o.index);
            var b = j.Preview(o.index, f.level + (o.kind == Kind.Level ? 1 : 0), f.speed + (o.kind == Kind.Speed ? 1 : 0), f.fare + (o.kind == Kind.Fare ? 1 : 0));
            double sold = j.SalesPerMinute(o.index), full = sold > 0.7 * a.perMinute ? 1 : 0.15;
            return sold * (b.fare - a.fare) + Math.Max(0, b.perMinute - a.perMinute) * b.fare * full + (f.level > 0 ? 0 : b.fare * Math.Min(b.perMinute, 8));
        }
        static Quote Par(List<Quote> l, Func<Quote, double> f)      // le premier des plus petits, comme un tri stable
        {
            Quote m = null; double v = 0;
            foreach (var q in l) { double c = f(q); if (m == null || c < v) { m = q; v = c; } }
            return m;
        }
        static Quote Choisir(Session j, string profil, Func<double> alea)
        {
            var tout = Offres(j); var o = tout.FindAll(x => x.Available);
            double Retour(Quote x) => x.cost / Math.Max(0.01, Gain(j, x));
            if (o.Count == 0) return null;
            switch (profil)
            {
                case "rentable": { var m = Par(tout.FindAll(x => x.Available || x.Poor), Retour); return m.Available ? m : (m.cost - j.Coins) / Math.Max(1, j.IncomePerMinute) < 1 ? null : Par(o, Retour); }
                case "batisseur": return Par(o, x => (x.kind == Kind.Zone ? 0 : x.kind == Kind.Level ? 1 + x.level * 0.1 : 3) * 1e12 + x.cost);
                case "obstine": return Par(o, x => (x.kind == Kind.Zone ? 50 : x.kind == Kind.Parking ? 40 : x.index) * 1e12 + x.cost);
                case "distrait": return o[(int)Math.Floor(alea() * o.Count)];
                case "maladroit": return Par(o, x => -Retour(x));
                default: return Par(o, x => x.cost);
            }
        }

        sealed class Bilan
        {
            public string profil; public double premier = -1; public int achats, achats3; public double[] zones = { 0, -1, -1 }; public double fin = -1; public int sec10, sec; public double secA, revenu10, absence;
            public List<string> erreurs = new List<string>(); public double revenuFin, note, parMin; public int stock; public List<KeyValuePair<string, double>> manques;
            public override string ToString()
            {
                string N(double v) => Json.Number(v);
                string L<T>(IEnumerable<T> l) => string.Join(",", l);
                return "{" + $"\"profil\":\"{profil}\",\"premier\":{N(premier)},\"achats\":{achats},\"achats3\":{achats3},\"zones\":[{L(zones.Select(N))}],\"fin\":{N(fin)},\"sec10\":{sec10},\"sec\":{sec},\"secA\":{N(secA)}," +
                    $"\"revenu10\":{N(revenu10)},\"absence\":{N(absence)},\"erreurs\":[{L(erreurs.Select(e => "\"" + e + "\""))}],\"revenuFin\":{N(revenuFin)},\"note\":{N(note)},\"parMin\":{N(parMin)},\"stock\":{stock}," +
                    "\"manques\":{" + L(manques.Select(m => $"\"{m.Key}\":{N(m.Value)}")) + "}}";
            }
        }
        static double Fixe(double v, int n) => (double)Math.Round(decimal.Parse(v.ToString("F25", Inv), Inv), n, MidpointRounding.AwayFromZero);      // toFixed : à égalité, au-dessus

        static Bilan Partie(SiteSpec site, string profil, int pas, int heures)
        {
            var j = new Session(site); long seed = 7; int sec = 0; double utc = 1e6;
            var b = new Bilan { profil = profil };
            double Alea() => (seed = seed * 16807 % 2147483647) / 2147483647.0;
            for (int t = 0; t < heures * 3600 * HZ; t++)
            {
                j.Step();
                if (t % HZ == 0)
                {
                    sec = Offres(j).Exists(o => o.Available) ? 0 : sec + 1;
                    if (sec > b.sec) { b.sec = sec; b.secA = Fixe(t / 1800.0, 1); }
                    if (t < 600 * HZ) b.sec10 = b.sec;
                }
                if (t == 600 * HZ) b.revenu10 = Js.Round(j.IncomePerMinute);
                if (profil == "absent" && t > 0 && t % (240 * HZ) == 0)      // quatre minutes de jeu, une heure et demie dehors, vraie sauvegarde
                {
                    j.CreditAbsence(utc);
                    double r = j.IncomePerMinute;
                    j = new Session(site, Json.Copy(j.state));
                    utc += 5400;
                    double c = j.CreditAbsence(utc);
                    if (j.CreditAbsence(utc) != 0 || j.CreditAbsence(utc - 9999) != 0) b.erreurs.Add("absence créditée deux fois");
                    b.absence = Math.Max(b.absence, r > 0 ? c / r : 0);
                }
                if (t % (pas * HZ) != 0) continue;
                for (int n = 0; n < 6; n++)
                {
                    var c = Choisir(j, profil, Alea);
                    if (c == null) break;
                    double avant = j.Coins;
                    if (j.Buy(c))
                    {
                        b.achats++; if (t < 180 * HZ) b.achats3++; if (b.premier < 0) b.premier = t / (double)HZ;
                        if (c.kind == Kind.Zone) b.zones[c.index] = Fixe(t / 1800.0, 1);
                        if (avant - j.Coins != c.cost) b.erreurs.Add("prix affiché différent du prix payé");
                        if (j.Buy(c)) b.erreurs.Add("double toucher payé deux fois");
                    }
                    if (profil == "distrait" || profil == "maladroit") break;
                }
                if (Offres(j).TrueForAll(o => o.Max)) { b.fin = Fixe(t / 1800.0, 1); break; }
            }
            for (int k = 0; k < 300 * HZ; k++) j.Step();
            b.revenuFin = Js.Round(j.IncomePerMinute); b.note = Fixe(j.Stars, 2); b.parMin = Fixe(j.SalesPerMinute(j.gate), 1); b.stock = j.stock.Count;
            b.manques = j.site.facilities.Select((f, i) => new KeyValuePair<string, double>(f.id, Fixe(j.MissRate(i), 2))).Where(x => x.Value > 0).ToList();
            return b;
        }
        static readonly (string nom, int pas)[] JOUEURS = { ("actif", 2), ("rentable", 2), ("batisseur", 3), ("obstine", 3), ("distrait", 40), ("maladroit", 8), ("absent", 3) };
        // Chaque joueur a sa propre partie : ils jouent en parallèle, le résultat ne dépend pas de l'ordre.
        static Bilan[] Jouer(SiteSpec site) => JOUEURS.AsParallel().AsOrdered().Select(x => Partie(site, x.nom, x.pas, 9)).ToArray();

        static List<string> Juger(Bilan[] B)
        {
            var d = new List<string>(); var a = B[0];
            string F1(double v) => v.ToString("F1", Inv);
            foreach (var b in B)
            {
                string n = b.profil; double large = n == "obstine" || n == "maladroit" || n == "absent" ? 1.6 : 1;
                foreach (var e in b.erreurs) d.Add($"{n} : {e}");
                if (b.fin < 0) d.Add($"{n} : partie jamais terminée");
                if (n != "distrait" && n != "absent" && b.premier > Premier) d.Add($"{n} : premier achat à {Json.Number(b.premier)} s");
                if (b.sec10 > Sec10) d.Add($"{n} : {b.sec10} s sans achat possible dans les dix premières minutes");
                if (b.sec > SecMax * large) d.Add($"{n} : {b.sec} s sans achat possible vers {Json.Number(b.secA)} min");
                if (b.absence > Absence) d.Add($"{n} : une absence rapporte {Json.Number(b.absence)} min");
            }
            if (a.achats3 < Achats3) d.Add($"seulement {a.achats3} achats en trois minutes");
            if (a.zones[1] < Zone2Min || a.zones[1] > Zone2Max) d.Add($"deuxième hall à {Json.Number(a.zones[1])} min");
            if (a.fin / 60 < DureeMin || a.fin / 60 > DureeMax) d.Add($"progression complète en {F1(a.fin / 60)} h");
            var f = B.Where(b => b.profil != "absent" && b.fin > 0).Select(b => b.fin).ToArray();
            if (f.Length > 0 && f.Max() / f.Min() > Profils) d.Add($"un style va {F1(f.Max() / f.Min())} fois plus vite qu'un autre");
            if (a.note < 3.2) d.Add($"satisfaction finale {Json.Number(a.note)}");
            return d;
        }

        public static bool Prix()
        {
            double heures = 3, courbe = 1.1; Prix best = null; List<string> defauts = null;
            for (int k = 0; k < 7; k++)
            {
                var prix = Tarifer(heures, courbe); var B = Jouer(Rodage(Site.Poser(Site.Neuf(), prix), 106)); var d = Juger(B);
                if (best == null || d.Count < defauts.Count) { best = prix; defauts = d; }
                if (d.Count == 0) break;
                if (d.Exists(x => x.Contains("sans achat"))) { courbe = Math.Max(0.6, courbe - 0.12); heures *= 0.93; }
                else if (d.Exists(x => x.Contains("progression"))) heures *= B[0].fin / 60 < 1.5 ? 1.15 : 0.85; else courbe -= 0.08;
            }
            Console.Write(Source(best, defauts));
            return defauts.Count == 0;
        }
        static string Source(Prix p, List<string> defauts)
        {
            string L(double[] l) => "new double[] { " + string.Join(", ", l.Select(Json.Number)) + " }";
            var ids = Site.Neuf().facilities; var b = new StringBuilder();
            b.Append("// Généré par « dotnet run --project Tests -- prices ». Corriger la source (Config/Site.cs ou Tests/Economy.cs), jamais ce fichier.\n");
            b.Append($"// Défauts restants : {(defauts.Count > 0 ? string.Join(" ; ", defauts) : "aucun")}\n");
            b.Append("namespace Trone\n{\n    public static class Prices\n    {\n        public static readonly Prix Table = new Prix\n        {\n");
            b.Append($"            depart = {Json.Number(p.depart)},\n            ateliers = new[]\n            {{\n");
            for (int i = 0; i < ids.Length; i++) b.Append($"                new PrixAtelier {{ niveaux = {L(p.ateliers[i].niveaux)}, vitesse = {L(p.ateliers[i].vitesse)}, tarif = {L(p.ateliers[i].tarif)} }}, // {ids[i].id}\n");
            b.Append($"            }},\n            quai = {L(p.quai)},\n            zones = {L(p.zones)},\n            objectifs = {L(p.objectifs)},\n        }};\n    }}\n}}\n");
            return b.ToString();
        }
        public static bool Jouer()
        {
            var B = Jouer(Site.Courant); foreach (var b in B) Console.WriteLine(b);
            var d = Juger(B); Console.WriteLine(d.Count > 0 ? "DÉFAUTS\n" + string.Join("\n", d) : "Économie : aucune règle enfreinte");
            return d.Count == 0;
        }

        // Une partie achetée d'un bout à l'autre, son état brut écrit toutes les vingt secondes : la même que tests/states du jeu web.
        public static void Etats()
        {
            var j = new Session(Site.Courant, null, true);
            for (int t = 0; t < 900 * HZ; t++)
            {
                if (t % (3 * HZ) == 0) { var o = Offres(j).FindAll(x => x.Available); if (o.Count > 0) j.Buy(o[(int)(t / 90.0 * 7 % o.Count)]); }
                j.Step();
                if (t % (20 * HZ) == 0) Console.WriteLine(Json.Write(j.state));
            }
            Console.WriteLine(Json.Write(Session.Complete(Site.Courant).state));
        }
    }
}
