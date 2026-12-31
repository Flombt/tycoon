// Port de js/ui/pages.js : chaque page est une fonction pure de la partie. Aucun prix n'est recalculé ici.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static Trone.N;

namespace Trone
{
    public sealed class Page { public string titre; public List<N> corps; }

    public static class Pages
    {
        static readonly CultureInfo CI = CultureInfo.InvariantCulture;
        static string Entier(double n)
        {
            string t = Math.Floor(n).ToString("F0", CI), o = ""; for (int k = 0; k < t.Length; k++) { if (k > 0 && (t.Length - k) % 3 == 0) o += '\u202f'; o += t[k]; } return o;
        }
        public static string Nb(double n)
        {
            if (n < 1e6) return Entier(n);
            var (v, u) = n >= 1e12 ? (1e12, "T") : n >= 1e9 ? (1e9, "Md") : (1e6, "M"); return (Math.Floor(n / v * 100) / 100).ToString("0.##", CI).Replace('.', ',') + "\u202f" + u;
        }
        public static string Pieces(double n) => Nb(n) + (n < 2 ? " pièce" : " pièces");
        public static string Dec(double n) => (Js.Round(n * 10) / 10).ToString("0.#", CI).Replace('.', ',');
        public static string Duree(double s) => s >= 3600 ? $"{Math.Floor(s / 3600)} h {Math.Floor(s % 3600 / 60):00}" : s >= 60 ? $"{Math.Floor(s / 60)} min" : $"{Math.Ceiling(s)} s";
        static N Etoiles(int n) => D("etoiles", Enumerable.Range(1, 5).Select(k => Ic("etoile", k <= n ? "on" : "")).ToArray());
        static string Kind(Kind k) => k.ToString().ToLowerInvariant();

        // Un seul bouton d'achat pour tout le jeu : vert, gris avec le même prix, doré au maximum, ou la vraie raison.
        static N Bouton(Session s, Quote q, string verbe)
        {
            if (q.Max) return D("acheter max", T("", "Max", 800, 115));
            if (q.reason != null && !q.Poor) return D("acheter attente", T("centre", q.reason, 800, 115));
            return B("acheter" + (q.Poor ? " pauvre" : ""), $"achat={Kind(q.kind)}:{q.index}", $"{verbe}, {Nb(q.cost)} pièces", T("", verbe, 800, 115), s.unlimited ? D("prix", N.Nb("", "Gratuit", 800, 115)) : D("prix", N.Nb("", Nb(q.cost), 800, 115), Ic("piece")));
        }
        static N Agir(string classes, string act, string verbe, string prix, string icone) => B("acheter " + classes, "act=" + act, verbe, T("", verbe, 800, 115), prix == null ? null : D("prix", N.Nb("", prix, 800, 115), icone == null ? null : Ic(icone)));
        static N Mesure((string ic, string v, string l) m, int k) => D("mesure", Ic(m.ic, "c" + k), N.Nb("valeur", m.v, 800), T("legende", m.l));
        static N Hero(string vig, string nom, string niv, int? n, (string, string, string)[] mesures, N chip = null) => D("hero",
            D("qui", Vig(vig), D("bloc-nom", T("h2", nom, 800, 110), D("tiret"), n == null ? null : Etoiles(n.Value), D("niv", T("", niv), chip))),
            D("mesures", mesures.Select(Mesure).ToArray()));
        static N Petit(string t, bool nb = false) => D("petit", T("", t, 600, 125, nb));
        static N Ligne(string ic, int c, string nom, string avant, string apres, int niv, int max, N b) => D("ligne", Ic(ic, "c" + c),
            D("txt", T("nom", nom, 800, 115), D("petit", N.Nb("", avant + (apres == null ? "" : "\u00a0→")), apres == null ? null : N.Nb("em", apres, 800)), Jauge(niv / (double)max), Petit($"Niv. {niv} / {max}", true)), b);
        static N Sature(Session s, int k) => s.MissRate(k) > 0.1 ? T("chip", "Saturé", 800) : null;
        static N Dore() => D("anneau");
        static N Texte(string nom, params N[] suite) => D("txt", new[] { T("nom", nom, 800, 115) }.Concat(suite).ToArray());
        static N Large(string classes, string cle, string texte, string icone = null) => B("large " + classes, cle, texte, icone == null ? null : Ic(icone), T("", texte, 800));
        static N P(string t) => T("centre para", t);
        static N Bloc(string h2, params N[] suite) => D("bloc", new[] { h2 == null ? null : T("h2", h2, 700) }.Concat(suite).ToArray());

        public static Page De(Main j, string nom, int k)
        {
            var o = new List<N>(); string titre;
            switch (nom) { case "atelier": titre = Atelier(j, k, o); break; case "quai": titre = Quai(j, o); break; case "usine": titre = Usine(j, o); break; case "carnet": titre = Carnet(j, o); break; case "saison": titre = Saison(j, o); break;
                case "gains": titre = Gains(j, o); break; case "retour": titre = Retour(j, o); break; case "video": titre = Video(j, o); break; default: titre = Reglages(j, o); break; }
            return new Page { titre = titre, corps = o };
        }

        static string Atelier(Main j, int k, List<N> o)
        {
            var s = j.s; var spec = s.site.facilities[k]; var f = s.state.facilities[k]; int n = f.level, max = spec.levels.Length;
            if (n == 0)
            {
                o.Add(Hero(spec.id, spec.label, f.finishAt != 0 ? "Travaux en cours" : "À construire", 0, Mesurer(s, k, s.Preview(k, 1, 1, 1), 0)));
                if (f.finishAt == 0) o.Add(D("ligne dore", Dore(), Ic("niveau", "c0"), Texte(spec.label), Bouton(s, s.QuoteOf(Trone.Kind.Level, k), "Construire")));
                return "Atelier";
            }
            var now = s.Now(k);
            string up = n < max ? $"{s.Preview(k, n + 1, f.speed, f.fare).slots}" : null, v = f.speed < 5 ? Dec(s.Preview(k, n, f.speed + 1, f.fare).perMinute) : null, t = f.fare < 5 ? Nb(s.Income(s.Preview(k, n, f.speed, f.fare + 1).fare)) : null;
            o.Add(Hero(spec.id, spec.label, $"Niveau {n}", n, Mesurer(s, k, now, s.Waiting(k)), f.finishAt != 0 ? T("chip bleu", "Travaux", 800) : Sature(s, k)));
            o.Add(Ligne("niveau", 0, "Agrandir", $"{now.slots} {(now.slots > 1 ? "places" : "place")}", up, n, max, Bouton(s, s.QuoteOf(Trone.Kind.Level, k), "Agrandir")));
            o.Add(Ligne("vitesse", 1, spec.speedLabel, $"{Dec(now.perMinute)} / min", v, f.speed, 5, Bouton(s, s.QuoteOf(Trone.Kind.Speed, k), "Améliorer")));
            o.Add(Ligne("tarif", 2, spec.fareLabel, Nb(s.Income(now.fare)), t, f.fare, 5, Bouton(s, s.QuoteOf(Trone.Kind.Fare, k), "Améliorer")));
            o.Add(Large("", $"act=suivre:{k}", "Suivre une cuvette", "oeil"));
            return "Atelier";
        }
        static string Quai(Main j, List<N> o)
        {
            var s = j.s; int n = s.state.parking, max = s.site.parking.levels.Length; var d = s.Dock();
            o.Add(Hero("quai", s.site.parking.label, $"Niveau {n}", (int)Math.Ceiling(n / 2.0), new[] { ("camion", $"{d.bays}", d.bays > 1 ? "Portes" : "Porte"), ("places", $"{d.load}", "Par camion"), ("cadence", Dec(s.Demand()), "Par min"), ("file", $"{s.stock.Count}", "En stock") }, s.state.parkingAt != 0 ? T("chip bleu", "Travaux", 800) : null));
            o.Add(Ligne("camion", 0, "Agrandir le quai", $"{Dec(s.Demand(n))} / min", n < max ? Dec(Math.Max(s.Demand(n), s.Demand(n + 1))) : null, n, max, Bouton(s, s.QuoteOf(Trone.Kind.Parking), "Agrandir")));
            o.Add(B("ligne", $"page=atelier:{s.gate}", s.site.facilities[s.gate].label, Vig("expedition"), Texte(s.site.facilities[s.gate].label, Petit($"Niveau {s.state.facilities[s.gate].level}"))));
            return "Quai";
        }
        static string Usine(Main j, List<N> o)
        {
            var s = j.s; var st = s.state; int z = st.zones;
            o.Add(Hero("royal", st.name, st.season != 0 ? $"Saison {st.season + 1}" : s.site.zones[z - 1].label, null, new[] { ("piece", Nb(s.IncomePerMinute), "Pièces / min"), ("camion", Dec(s.SalesPerMinute(s.gate)), "Livrées / min"), ("halls", $"{s.OpenCount}/{s.site.facilities.Length}", "Ateliers"), ("etoile", Dec(s.Stars), "Note") }));
            if (z < s.site.zones.Length) { var q = s.QuoteOf(Trone.Kind.Zone, z); o.Add(D("ligne" + (q.Available ? " dore" : ""), q.Available ? Dore() : null, Ic("halls", "c3"), Texte(s.site.zones[z].label, Petit($"{s.site.facilities.Count(f => f.zone == z)} ateliers · {Nb(s.SeasonCost(s.site.zones[z].cost, z))} pièces", true)), Bouton(s, q, "Construire"))); }
            if (s.CanStartSeason) o.Add(Large("or", "page=saison", "Nouvelle saison"));
            o.Add(D("ligne", B("ouvrir", "page=quai", s.site.parking.label, Vig("quai"), Texte(s.site.parking.label, Petit($"Niveau {st.parking}"))), Bouton(s, s.QuoteOf(Trone.Kind.Parking), "Agrandir")));
            // D'abord ce qui est ouvert, puis ce qu'on peut construire, puis les halls à venir : tout ce qui existe est ici.
            for (int n = -1; n < s.site.zones.Length; n++)
            {
                var hall = n < 0 ? null : s.site.zones[n]; bool Ici(int k) => n < 0 ? st.facilities[k].level > 0 : s.site.facilities[k].zone == n && st.facilities[k].level == 0;
                if (!Enumerable.Range(0, s.site.facilities.Length).Any(Ici)) continue;
                o.Add(T("titre", n < 0 ? "Ateliers ouverts" : n < z ? $"À construire · {hall.label}" : $"{hall.label} · {Nb(s.SeasonCost(hall.cost, n))} pièces, {hall.needOpen} ateliers ouverts", 800));
                for (int k = 0; k < s.site.facilities.Length; k++)
                {
                    if (!Ici(k)) continue; var f = s.site.facilities[k]; var a = st.facilities[k]; var chip = a.level > 0 ? Sature(s, k) : null; if (chip != null) chip.graisse = 800;
                    bool batir = a.level == 0 && n < z; o.Add(D("ligne" + (batir ? " dore" : ""), batir ? Dore() : null, B("ouvrir", $"page=atelier:{k}", f.label, Vig(f.id), Texte(f.label, D("petit", T("", a.level > 0 ? $"Niveau {a.level} · {Pieces(s.Income(s.Fare(k, a.level, a.fare)))}" : $"+{Pieces(s.Income(s.Fare(k, 1, 1)))} par cuvette"), chip))), Bouton(s, s.QuoteOf(Trone.Kind.Level, k), a.level > 0 ? "Agrandir" : "Construire")));
                }
            }
            return "Usine";
        }
        static string Carnet(Main j, List<N> o)
        {
            var s = j.s; var st = s.state; var g = s.GoalNow; var w = st.wallet;
            if (g != null) o.Add(D("hero", D("qui", Vig("carnet"), D("bloc-nom large-nom", T("h2", g.label, 800, 110), D("tiret"), Jauge(s.GoalProgress(g) / g.count), D("niv", N.Nb("", Avance(s, g))))), D("recompense", Ic("piece"), N.Nb("", Nb(g.reward), 800))));
            else o.Add(D("hero", T("h2", "Tous les objectifs sont atteints", 800, 110)));
            foreach (var q in s.site.goals.Skip(st.goal + 1).Take(2)) o.Add(D("ligne", Ic("horloge", "c3"), Texte(q.label), D("prix4", N.Nb("", Nb(q.reward), 800), Ic("piece"))));
            bool recu = w.dailyClaim == w.day && w.day != 0;
            o.Add(D("ligne", Ic("cadeau"), Texte("Cadeau du jour", recu ? Petit("Reçu") : D("petit plein", Jauge(w.activeToday / (double)Wallet.PlaySeconds))), Wallet.GiftReady(w) ? Agir("", "cadeau", "Recevoir", "5", "joyau") : D("acheter attente", T("centre", recu ? "Demain" : Duree(Wallet.PlaySeconds - w.activeToday), 800, 115))));
            o.Add(T("titre", "Registre", 800));
            o.Add(D("ligne", Ic("camion", "c0"), Texte("Cuvettes livrées"), N.Nb("fort", Nb(st.served), 900)));
            o.Add(D("ligne", Ic("piece"), Texte("Pièces gagnées"), N.Nb("fort", Nb(st.earned), 900)));
            o.Add(D("ligne", Ic("etoile", "c2"), Texte("Note des clients"), N.Nb("fort", $"{Dec(s.Stars)} / 5", 900)));
            if (s.CanStartSeason) o.Add(Large("or", "page=saison", "Nouvelle saison"));
            return "Carnet";
        }
        static string Saison(Main j, List<N> o)
        {
            var s = j.s;
            o.Add(Bloc($"Saison {s.state.season + 2}", D("gros", T("", $"Recettes +{(s.state.season + 1) * s.site.season.incomePercent} %", 800)), s.state.season == 0 ? null : P($"Bonus total, contre +{s.state.season * s.site.season.incomePercent} % aujourd’hui."), P("Repart de zéro : pièces, ateliers, halls, quai, objectifs."), P("Gardé : joyaux, nom, Gains ×2 en cours."), P("Hall Confort et Aile Royale coûtent un peu plus cher.")));
            o.Add(D("rang", Large("", "act=fermer", "Plus tard"), Large("or", "act=saison", "Commencer"))); return "Saison";
        }
        static string Gains(Main j, List<N> o)
        {
            var s = j.s; var w = s.state.wallet; var q = j.devis; double taux = s.StandardMinute; int reste = s.BoostLeft;
            o.Add(Bloc("Gains ×2", D("gros", Ic("x2"), T("", reste != 0 ? Duree(reste / (double)Session.HZ) : "30 min", 800)), reste != 0 ? Jauge(reste / (double)Session.BOOST) : Agir("plein" + (s.CanBoost(q) ? "" : " pauvre"), "boost", "Activer", s.unlimited ? "Gratuit" : Nb(q.price), s.unlimited ? null : "piece")));
            o.Add(T("titre", "Comptoir", 800));
            for (int k = 0; k < Wallet.Exchanges.Length; k++) { var e = Wallet.Exchanges[k]; o.Add(D("ligne", Ic("piece"), D("txt", N.Nb("nom", $"{Nb(e.minutes * taux)} pièces", 800, 115), Petit($"{e.minutes} min de recette")), Agir("violet" + (w.gems < e.gems ? " pauvre" : ""), $"echange:{k}", "Échanger", $"{e.gems}", "joyau"))); }
            if (s.unlimited && !s.showcase) foreach (int p in Wallet.Packs) o.Add(D("ligne", Ic("joyau"), D("txt", N.Nb("nom", $"{p} joyaux", 800, 115), D("petit", T("chip bleu", "Essai", 800))), Agir("bleu", $"pack:{p}", "Ajouter", null, null)));
            return "Gains";
        }
        static string Retour(Main j, List<N> o)
        {
            var w = j.s.state.wallet; int p = Wallet.TriplePrice(w);
            o.Add(Bloc($"L’usine a tourné {Duree(w.absenceSeconds)}", D("gros", Ic("piece"), N.Nb("", "+" + Nb(w.baseCash), 800))));
            o.Add(Agir("bleu", "video", "Vidéo démo ×2", Nb(w.baseCash * 2), "piece")); o.Add(Agir("violet" + (w.gems < p ? " pauvre" : ""), "tripler", "Tripler ×3", $"{p}", "joyau")); o.Add(Large("", "act=garder", "Garder mes gains")); return "Retour";
        }
        static string Video(Main j, List<N> o) { o.Add(Bloc("Vidéo démo", D("gros", N.Nb("", $"{Math.Ceiling(j.video)} s", 800)), Jauge(1 - j.video / 5))); o.Add(Large("", "act=couper", "Annuler")); return "Vidéo démo"; }
        static string Reglages(Main j, List<N> o)
        {
            var p = j.prefs; var s = j.s;
            if (j.confirme) { o.Add(Bloc("Réinitialiser l’usine ?", P("Perdu : pièces, ateliers, halls, quai, objectifs" + (s.state.season == 0 ? "." : $" et bonus de saison (+{s.state.season * s.site.season.incomePercent} %).")), P("Gardé : joyaux, nom, Gains ×2 en cours."))); o.Add(D("rang", Large("", "act=annuler", "Annuler"), Large("rouge", "act=reset", "Réinitialiser"))); return "Réglages"; }
            void On(string k, bool v, string l, string ic) => o.Add(D("ligne", Ic(ic, "c0"), Texte(l), B("choix" + (v ? " oui" : ""), $"act=pref:{k}", l, D("bille"))));
            void Vol(string k, int v, string l) => o.Add(D("ligne", Ic(k, "c1"), Texte(l), D("pas", B("moins", $"act=vol:{k}:-10", "Baisser : " + l, Ic("moins")), N.Nb("combien", $"{v} %", 800), B("plus-b", $"act=vol:{k}:10", "Monter : " + l, Ic("plus")))));
            o.Add(D("bloc", Saisie(s.state.name))); Vol("musique", p.musique, "Musique"); Vol("effets", p.effets, "Effets");
            On("calme", p.calme, "Mouvements réduits", "calme"); On("grand", p.grand, "Texte agrandi", "texte"); On("particules", p.particules, "Particules", "etoile"); On("illimite", p.illimite, "Argent illimité", "piece"); On("offres", p.offres, "Offres sur la carte", "carte");
            o.Add(Large("or", "act=max", s.showcase ? "Revenir à ma partie" : "Tout au maximum")); o.Add(Large("clair", "act=sauver", "Sauvegarder")); o.Add(Large("", "act=aide", "Revoir l’aide")); o.Add(Large("rouge", "act=demander", "Réinitialiser"));
            return "Réglages";
        }
        static (string, string, string)[] Mesurer(Session s, int k, Apercu p, int file) => new[] { k == s.source ? ("file", Nb(s.state.facilities[k].served), "Moulées") : ("file", $"{file}/{p.queue}", k == s.gate ? "Stock" : "File"), ("places", $"{p.slots}", k == s.gate ? "Porteurs" : "Places"), ("cadence", Dec(p.perMinute), "Par min"), ("tarif", Nb(s.Income(p.fare)), "Tarif") };
        static string Avance(Session s, Goal g) => g.kind == "stars" ? $"{Dec(s.Stars)} / {(g.count / 10.0).ToString(CI)}" : $"{Nb(Math.Min(g.count, s.GoalProgress(g)))} / {Nb(g.count)}";
    }
}
