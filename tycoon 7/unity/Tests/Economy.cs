// Fait jouer la partie entière à un profil et juge le rythme. Port de tests/economy.js.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ClesEnMain.Tests
{
    static class Economy
    {
        const int HZ = Session.HZ;
        sealed class Profil { public int pause; public double tape; public bool epargne, un, hasard; }
        static readonly Dictionary<string, Profil> PROFILS = new Dictionary<string, Profil>
        {
            ["actif"] = new Profil { pause = 1, tape = .55 }, ["econome"] = new Profil { pause = 1, epargne = true }, ["tranquille"] = new Profil { pause = 20 },
            ["obstine"] = new Profil { pause = 2, tape = .3, un = true }, ["hasard"] = new Profil { pause = 3, tape = .2, hasard = true }
        };
        static List<Devis> Offres(Session s)
        {
            var r = new List<Devis> { s.Deviser("parking", 0), s.Deviser("equipe", 0), s.Deviser("honoraires", 0) };
            if (s.e.quartiers < 4) r.Add(s.Deviser("quartier", s.e.quartiers));
            for (int i = 0; i < Site.lieux.Length; i++) { var l = Site.lieux[i]; r.Add(s.Deviser("niveau", i)); if (l.PrixA != null) r.Add(s.Deviser("a", i)); if (l.standing != null) r.Add(s.Deviser("b", i)); }
            r.RemoveAll(d => d.max);
            return r;
        }
        static string N(double v) => Js.Nombre(v);

        public static string Jouer(string nom, double heures, uint graine)
        {
            var p = PROFILS[nom]; var s = new Session(null, graine); double max = heures * 3600;
            int premier = -1, achats3 = 0, achats10 = 0, sec10 = 0, pire = 0, secA = 0, n = 0, dernier = 0; double fin = -1;
            var quartiers = new List<double>(); var revenus = new List<string>(); var creux = new List<string>(); var essai = new HashSet<Client>();
            s.Ecouter((t, d) => { if (t == "doute") essai.Add(d.client); });
            for (int sec = 0; sec < max; sec++)
            {
                for (int k = 0; k < HZ; k++) s.Pas();
                if (p.tape > 0) for (int k = 0; k < s.e.clients.Count; k++) { var c = s.e.clients[k]; if (essai.Contains(c) && s.e.tic - c.depuis > 60) { essai.Remove(c); if (s.Hasard() < p.tape) { c.bonus = 1.25; s.Conclure(c); } } }
                if (sec == 600 || sec % 1800 == 1799) revenus.Add("[" + N(Js.Round(sec / 60.0)) + "," + N(Js.Round(s.ParMinute)) + "]");
                if (sec % p.pause != 0) continue;
                for (int tour = 0; tour < 12; tour++)
                {
                    var o = Offres(s); var possible = o.Where(x => x.refus == "").ToList();
                    if (possible.Count == 0) break;
                    Devis d;
                    if (p.hasard) d = possible[(int)Math.Floor(s.Hasard() * possible.Count)];
                    else
                    {
                        var q = o.OrderBy(x => x.prix).FirstOrDefault(x => x.quoi == "quartier");
                        if (q != null && q.refus == "solde" && s.e.pieces > q.prix * .5 && p.epargne) break;
                        d = p.un ? possible.OrderByDescending(x => x.i == 2 ? 1 : 0).ThenBy(x => x.prix).First() : possible.OrderBy(x => x.prix).First();
                    }
                    if (!s.Acheter(d)) break;
                    if (premier < 0) premier = sec;
                    int vide = sec - dernier; dernier = sec; n++;
                    if (vide > 140) creux.Add("[" + N(Js.Round(sec / 60.0)) + "," + vide + ",\"" + d.quoi + ":" + d.i + "\"," + N(d.prix) + "," + N(Js.Round(s.ParMinute)) + "," + (d.quoi == "quartier" ? "\"\"" : o.Count.ToString()) + "]");
                    if (sec < 180) achats3++;
                    if (sec < 600) { achats10++; sec10 = Math.Max(sec10, vide); }
                    if (vide > pire) { pire = vide; secA = (int)Js.Round(sec / 60.0); }
                    if (d.quoi == "quartier") quartiers.Add(Js.Fixe(sec / 60.0, 1));
                }
                if (Offres(s).Count == 0) { fin = Js.Fixe(sec / 60.0, 1); break; }
            }
            double note = Js.Fixe(s.e.note * 5, 2);
            string b = "{\"profil\":\"" + nom + "\",\"premier\":" + premier + ",\"achats3\":" + achats3 + ",\"achats10\":" + achats10 + ",\"sec10\":" + sec10 + ",\"sec\":" + pire + ",\"secA\":" + secA +
                ",\"quartiers\":[" + string.Join(",", quartiers.Select(N)) + "],\"fin\":" + N(fin) + ",\"revenus\":[" + string.Join(",", revenus) + "],\"n\":" + n + ",\"creux\":[" + string.Join(",", creux) +
                "],\"note\":" + N(note) + ",\"ventes\":" + s.e.ventes + ",\"perdus\":" + s.e.perdus + ",\"complets\":" + s.e.complets + ",\"visites\":" + s.e.visites + ",\"reste\":" + Offres(s).Count + "}";
            var D = new List<string>(); void Juge(bool ok, string m) { if (!ok) D.Add(m); }
            Juge(fin > 0, "la partie ne se termine pas"); Juge(premier <= 20, "premier achat à " + premier + " s");
            Juge(sec10 <= 90 * (nom == "actif" ? 1 : 1.6), sec10 + " s sans achat avant dix minutes"); Juge(pire <= 210, pire + " s sans achat vers " + secA + " min");
            if (nom == "actif")
            {
                Juge(achats3 >= 5, achats3 + " achats en trois minutes"); Juge(fin >= 90 && fin <= 360, "durée " + N(fin) + " min");
                Juge(quartiers.Count > 0 && quartiers[0] >= 3 && quartiers[0] <= 25, "deuxième quartier trop tôt ou trop tard");
            }
            Juge(note >= 3.2, "note " + N(note));
            return b + "\n" + (D.Count > 0 ? "À REVOIR " + nom + " : " + string.Join(" | ", D) : "OK " + nom);
        }
        public static int Un(string nom, double heures, uint graine) { string r = Jouer(nom, heures, graine); Console.WriteLine(r); return r.Contains("À REVOIR") ? 1 : 0; }
        // Les cinq façons de jouer, en parallèle. Port de tests/all-profiles.sh.
        public static int Tous(double heures)
        {
            Session.Neuf(); Layout.Chaussee(0, 0, 1);
            int r = 0; foreach (string t in PROFILS.Keys.Select(k => Un1(k, heures))) { Console.WriteLine(t); if (t.Contains("À REVOIR")) r = 1; }
            return r;
        }
        static string Un1(string k, double h) => Jouer(k, h, 2463534242);
    }
}
