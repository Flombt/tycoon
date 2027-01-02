// Calcule Assets/Jeu/Config/Prices.cs : le vrai moteur joue un parcours idéal, chaque prix vaut
// le revenu observé à ce moment multiplié par l'attente visée. Port de tests/prices.js.
using System;
using System.Collections.Generic;
using System.Linq;

namespace ClesEnMain.Tests
{
    static class PriceMaker
    {
        sealed class Pas { public double pos; public string quoi; public int i, rang; }
        public static int Ecrire(string[] a)
        {
            const int HZ = Session.HZ; var I = Session.IDX;
            double Arg(int k, double v) => a.Length > k ? double.Parse(a[k]) : v;
            double DEBUT = Arg(1, 13), FIN = Arg(2, 104), COURBE = Arg(3, .7), QUARTIER = Arg(4, 1.3), PREMIER = Site.depart * .75, VENTES = Arg(5, 1.5);
            var plan = new List<Pas>();
            void Met(double pos, string quoi, int i, int rang) => plan.Add(new Pas { pos = pos, quoi = quoi, i = i, rang = rang });
            void Suite(string quoi, int i, params double[] v) { for (int k = 0; k < v.Length; k++) Met(v[k], quoi, i, k + 1); }
            Suite("equipe", I["agence"], .004, .03, .085, .16, .25, .34, .44, .54, .64, .75, .86);
            Suite("niveau", I["agence"], .05, .2, .42, .68); Suite("honoraires", I["agence"], .035, .24, .5, .8);
            Suite("niveau", I["notaire"], .075, .28, .52, .78); Suite("a", I["notaire"], .045, .22, .47, .74);
            Suite("parking", 0, .012, .04, .09, .17, .26, .37, .5, .65, .82);
            double[] Q = { 0, .13, .36, .64 };
            for (int q = 1; q <= 3; q++) Met(Q[q], "quartier", q, q);
            var ouvre = new (string, double)[] { ("tilleuls", -.03), ("lilas", .022), ("garage", Q[1] + .035), ("pavillons", Q[1] + .008), ("lofts", Q[1] + .07), ("peniches", Q[2] + .008), ("villas", Q[2] + .07), ("tour", Q[3] + .008), ("chateau", Q[3] + .08) };
            foreach (var (id, b) in ouvre)
            {
                int i = I[id]; var l = Site.lieux[i]; double k = Math.Min(1, (1 - b) / .42);
                double[] X(params double[] v) => v.Select(x => b + x * k).ToArray();
                if (!l.ouvert) Met(b, "niveau", i, 0);
                Suite("niveau", i, X(.055, .13, .24, .38)); Suite("a", i, X(.037, .1, .2, .33));
                if (l.standing != null) Suite("b", i, X(.046, .115, .22, .355));
            }
            plan = plan.OrderBy(p => p.pos).ToList();
            var s = new Session { illimite = true }; var prix = new List<(string, List<double>)>(); var gains = new List<double>();
            int sec = 0; double vu = s.e.gagne;
            void Avancer(int n) { for (int k = 0; k < n; k++) { for (int j = 0; j < HZ; j++) s.Pas(); gains.Add(s.e.gagne - vu); vu = s.e.gagne; sec++; } }
            double Arr(double v) { double p = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1); return Math.Max(150, Js.Round(v / p * 2) / 2 * p); }
            // Un achat coûte nettement plus qu'une seule vente (une fois et demie la vente moyenne du moment), sauf le tout premier.
            var ventes = new List<double> { Site.lieux[I["tilleuls"]].commission }; s.Ecouter((t, d) => { if (t == "vente") { ventes.Add(d.gain); if (ventes.Count > 12) ventes.RemoveAt(0); } });
            double Vente() { double x = 0; foreach (double g in ventes) x += g; return x / ventes.Count; }
            Avancer(20);
            foreach (var p in plan)
            {
                double attente = DEBUT + (FIN - DEBUT) * Math.Pow(p.pos, COURBE); var f = gains.Skip(Math.Max(0, gains.Count - 300)).ToList();
                double somme = 0; foreach (double g in f) somme += g;
                double rythme = Math.Max(11, somme / f.Count);
                string c = p.quoi + (p.quoi == "parking" || p.quoi == "quartier" ? "" : ":" + Site.lieux[p.i].id);
                int o = prix.FindIndex(x => x.Item1 == c); if (o < 0) { o = prix.Count; prix.Add((c, new List<double>())); }
                var liste = prix[o].Item2; double v = Arr(rythme * attente * (p.quoi == "quartier" ? QUARTIER : 1));
                v = p == plan[0] ? PREMIER : Math.Max(v, Arr(VENTES * Vente()));
                if (liste.Count > 0) v = Math.Max(v, Arr(liste[liste.Count - 1] * 1.3));
                liste.Add(v);
                Avancer((int)Js.Round(attente));
                for (int k = 0; k < 200 && s.Deviser(p.quoi, p.i).refus != ""; k++) Avancer(1);
                if (!s.Acheter(s.Deviser(p.quoi, p.i))) throw new Exception("Plan bloqué : " + p.quoi + " " + p.i);
            }
            string tete = "// Parcours idéal : " + plan.Count + " achats en " + Js.Round(sec / 60.0) + " minutes, revenu final " + Js.Round(s.ParMinute) + " par minute.";
            string corps = string.Join(",\n", prix.Select(x => "            [\"" + x.Item1 + "\"] = new double[] { " + string.Join(", ", x.Item2.Select(Js.Nombre)) + " }"));
            Console.WriteLine(tete); Console.WriteLine(corps);
            bool pareil = prix.Count == Prices.PRIX.Count && prix.All(x => Prices.PRIX.TryGetValue(x.Item1, out var v) && v.SequenceEqual(x.Item2));
            Console.WriteLine(pareil ? "OK : barème identique à Config/Prices.cs" : "À REVOIR : barème différent de Config/Prices.cs");
            return pareil ? 0 : 1;
        }
    }
}
