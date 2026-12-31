// Le contenu de la fiche bleue, page par page. Mêmes chaînes que js/ui/hud.js : Balises.cs en fait des éléments à l'écran.
// Sans dépendance à Unity : `Tests -- pages` compare chaque page au web, caractère par caractère.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using I = ClesEnMain.Icons;

namespace ClesEnMain
{
    public sealed class Reglages { public double musique = 40, effets = 70; public bool reduit, grand, particules = true, essai; }
    public sealed class Page { public string t, o; public int i; public double minute; public DevisBoost d; }
    public sealed class Maillon { public int i; public string nom, ico, v, conseil; public double p; }
    public interface IJeu { Session s { get; } string couleur { get; } bool essai { get; } Reglages reglages { get; } string etatSauvegarde { get; } }

    public sealed class Pages
    {
        readonly IJeu j; public Page page; Session s => j.s;
        public Pages(IJeu jeu) { j = jeu; }

        // ---------------------------------------------------------------- nombres et durées
        static readonly (double, string)[] UNITES = { (1e12, " T"), (1e9, " Md"), (1e6, " M"), (1e3, " k") };
        static string Nb(string v) => v.Replace('.', ',');
        static string N(double v) => Js.Nombre(v);
        public static string Argent(double v)
        {
            v = Math.Floor(v + 1e-6);
            if (v < 10000) { string t = N(v); return v >= 1000 ? t.Substring(0, t.Length - 3) + "\u202f" + t.Substring(t.Length - 3) : t; }
            foreach (var (u, n) in UNITES) if (v >= u)
            {
                double k = v / u; int d = k >= 100 ? 0 : k >= 10 ? 1 : 2; double f = Math.Pow(10, d); string t = Js.TexteFixe(Math.Floor(k * f + 1e-6) / f, d);
                if (d > 0) t = t.TrimEnd('0').TrimEnd('.'); return Nb(t) + n;
            }
            return "0";
        }
        public static string Duree(double s)
        {
            long t = (long)Math.Max(0, Math.Ceiling(s));
            return t >= 3600 ? t / 3600 + " h " + (t % 3600 / 60).ToString("00") : t >= 60 ? t / 60 + " min " + (t < 600 ? (t % 60).ToString("00") : "") : t + " s";
        }
        static string Texte(string s) => s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
        static string Pc(double v) => N(Js.Round(v));
        static string Etoiles(double n, double max) { var b = new StringBuilder("<span class=\"etoiles\" aria-label=\"Niveau " + N(n) + " sur " + N(max) + "\">"); for (int i = 0; i < Math.Min(5, max); i++) b.Append("<i class=\"" + (i < n / max * 5 - .01 ? "on" : "") + "\">" + I.etoile + "</i>"); return b + "</span>"; }
        static string Jauge(double p) => "<div class=\"jauge\"><b style=\"width:" + Pc(Math.Max(0, Math.Min(1, p)) * 100) + "%\"></b></div>";
        static bool Non(Devis d) => !string.IsNullOrEmpty(d.refus);
        public static readonly Dictionary<string, string> PHASES = new Dictionary<string, string>
        {
            ["venir"] = "Arrive à l’agence", ["rang"] = "Prend place dans la file", ["file"] = "Attend un conseiller", ["verBureau"] = "Va au bureau", ["bureau"] = "Raconte son projet", ["versVoiture"] = "Va à la voiture", ["trajet"] = "En route", ["approche"] = "Arrive devant le bien",
            ["marche"] = "Va visiter à pied", ["visite"] = "Visite", ["doute"] = "Hésite…", ["retourVoiture"] = "Rejoint la voiture", ["versNotaire"] = "File chez le notaire", ["rangNotaire"] = "Attend le notaire", ["fileNotaire"] = "Attend le notaire", ["entreNotaire"] = "Entre chez le notaire", ["signe"] = "Signe l’acte", ["reprise"] = "Rentre chez soi"
        };

        // ---------------------------------------------------------------- lecture de la partie (js/main.js)
        public static bool Pret(Session s, int i)
        {
            if (i < 0) return !Non(s.Deviser("parking", 0)); string role = Site.lieux[i].role;
            foreach (string k in role == "accueil" ? new[] { "niveau", "equipe", "honoraires" } : role == "bien" ? new[] { "niveau", "a", "b" } : new[] { "niveau", "a" }) if (!Non(s.Deviser(k, i))) return true;
            return false;
        }
        static int Plein(Session s)
        {
            int k = Session.BIENS[0]; double m = -1;
            foreach (int i in Session.BIENS) { var u = s.e.unites[i]; if (u.Count == 0) continue; double p = u.Count(x => x.e != "libre") / (double)u.Count; if (p > m) { m = p; k = i; } }
            return k;
        }
        // Charge de chaque étape : la plus pleine freine toutes les autres.
        public static Maillon[] Chaine(Session s)
        {
            var e = s.e; int n = Site.parking.places[e.parking - 1], pris = e.vehicules.Count(v => v.t == "client" && v.place >= 0), file = e.clients.Count(c => c.ph == "file"), m = s.FileMax, occ = e.agents.Count(a => a.ph == "suit"), sg = e.signatures.Count, att = e.signatures.Count(x => x != 0) + e.clients.Count(c => c.ph == "fileNotaire");
            s.Compter(out int libres, out int total);
            return new[]
            {
                new Maillon { i = -1, nom = "Parking", ico = I.parking, p = pris / (double)n, v = pris + "/" + n, conseil = "Le parking est plein : des familles passent leur chemin." },
                new Maillon { i = 0, nom = "Conseillers", ico = I.valise, p = file > m / 2.0 ? 1 : occ / (double)e.agents.Count * .8, v = occ + "/" + e.agents.Count, conseil = "La file s’allonge : recrute un conseiller ou ajoute un bureau." },
                new Maillon { i = Plein(s), nom = "Biens", ico = I.maison, p = 1 - libres / (double)total, v = libres + " libres", conseil = "Presque tout est vendu : agrandis un ensemble." },
                new Maillon { i = 1, nom = "Notaire", ico = I.plume, p = Math.Min(1, att / (sg * 1.5)), v = att + "/" + sg, conseil = "On attend pour signer : agrandis l’étude." }
            };
        }

        // ---------------------------------------------------------------- pages
        sealed class Rang { public Devis d; public string ico, titre, av, ap, verbe; public double reste; public string attend; public bool fort; }
        static string Ligne(Rang l)
        {
            var d = l.d; bool choisi = !Non(d) && l.fort;
            string fin = d.refus == "travaux" ? "<span class=\"etat\">" + I.marteau + "<em>" + (string.IsNullOrEmpty(l.attend) ? Duree(l.reste) : l.attend) + "</em></span>" : d.max ? "<span class=\"max\">Max</span>" : d.refus == "quartier" || d.refus == "ferme" ? "<span class=\"etat\">" + I.cadenas + "</span>"
                : $"<button class=\"payer\" data-a=\"achat:{d.quoi}:{d.i}:{d.rang}\" data-repete=\"1\" {(Non(d) ? "disabled" : "")}><small>{l.verbe}</small><b>{I.piece}{Argent(d.prix)}</b></button>";
            return $"<article class=\"carte ligne {(choisi ? "choisi" : "")}\"><span class=\"ico\">{l.ico}</span><div class=\"dit\"><h3>{l.titre}</h3><p>{(d.max ? $"<strong class=\"or\">{l.av}</strong>" : $"{l.av} <i>→</i> <strong>{l.ap}</strong>")}</p></div>{fin}</article>";
        }
        string Entete(string metier, string nom, double n, double max, List<(string, string, string)> stats) =>
            $"<article class=\"carte tete\"><span class=\"portrait\">{I.Portrait(metier, j.couleur)}</span><div><h3><u>{metier}</u></h3>{Etoiles(n, max)}{Jauge(n / max)}</div><ul>{string.Concat(stats.Select(q => $"<li>{q.Item1}<b>{q.Item2}</b><small>{q.Item3}</small></li>"))}</ul></article>";
        string Avis => Nb(Js.TexteFixe(s.e.note * 5, 1));

        (string titre, string html) PageLieu(int i)
        {
            var e = s.e; var L = new List<Rang>(); var stats = new List<(string, string, string)>(); void St(string a, object b, string c) => stats.Add((a, b.ToString(), c));
            if (i < 0)
            {
                int np = Site.parking.places[e.parking - 1], pris = e.vehicules.Count(v => v.t == "client" && v.place >= 0); var d = s.Deviser("parking", 0);
                St(I.parking, pris + "/" + np, "Occupées"); St(I.personne, Nb(Js.TexteFixe(s.Demande, 1)), "Par minute"); St(I.voiture, e.complets, "Complet"); St(I.etoile, Avis, "Avis");
                return ("Parking", Entete("Voiturier", "Parking", e.parking, 10, stats) + Ligne(new Rang { d = d, ico = I.parking, titre = "Agrandir", av = np.ToString(), ap = (e.parking < Site.parking.places.Length ? Site.parking.places[e.parking].ToString() : "undefined") + " places", verbe = "Agrandir", reste = (e.parkingFin - e.tic) / (double)Session.HZ, attend = s.Attente(-1), fort = true }));
            }
            var l = Site.lieux[i]; var q = e.lieux[i]; var n = q.niveau > 0 ? l.niveaux[q.niveau - 1] : new Niveau(); var m = q.niveau < l.niveaux.Length ? l.niveaux[q.niveau] : new Niveau(); var dn = s.Deviser("niveau", i);
            int Attente(string ph) => e.clients.Count(c => c.ph == ph); void Lg(Devis d, string ico, string titre, object av, object ap, string verbe) => L.Add(new Rang { d = d, ico = ico, titre = titre, av = av.ToString(), ap = ap.ToString(), verbe = verbe });
            if (l.role == "accueil")
            {
                s.Compter(out int libres, out _); St(I.personne, Attente("file") + "/" + n.file, "En attente"); St(I.valise, e.agents.Count, "Conseillers"); St(I.etoile, Avis, "Avis"); St(I.maison, libres, "Biens libres");
                Lg(s.Deviser("equipe", i), I.valise, "Conseillers", e.equipe, e.equipe + 1, "Recruter"); Lg(dn, I.bureau, "Bureaux", n.bureaux, m.bureaux, "Agrandir"); Lg(s.Deviser("honoraires", i), I.pourcent, "Honoraires", "+" + (e.honoraires - 1) * 8 + " %", "+" + e.honoraires * 8 + " %", "Négocier");
            }
            else if (l.role == "notaire")
            {
                string T(int v) => Nb(Js.TexteFixe(s.DureeNotaire(v), 1)) + " s";
                St(I.personne, Attente("fileNotaire"), "En attente"); St(I.plume, e.signatures.Count(x => x != 0) + "/" + n.bureaux, "Signatures"); St(I.chrono, T(q.a), "Par acte"); St(I.cle, e.ventes, "Ventes");
                Lg(dn, I.plume, "Études", n.bureaux, m.bureaux, "Agrandir"); Lg(s.Deviser("a", i), I.chrono, "Temps par acte", T(q.a), T(q.a + 1), "Équiper");
            }
            else if (l.role == "garage")
            {
                string T(int v) => Pc(Session.AllureA(v) * 3.6) + " km/h"; var f = e.vehicules.Where(v => v.t == "agence").ToList();
                St(I.voiture, f.Count, "Voitures"); St(I.cle, f.Count(v => v.ph != "range"), "En visite"); St(I.moteur, T(q.a), "Allure"); St(I.chrono, f.Count(v => v.ph == "range"), "Au garage");
                Lg(dn, I.voiture, "Voitures", n.voitures, m.voitures, q.niveau > 0 ? "Acheter" : "Construire"); if (q.niveau > 0) Lg(s.Deviser("a", i), I.moteur, "Moteurs", T(q.a), T(q.a + 1), "Régler");
            }
            else
            {
                var us = e.unites[i]; string C(int nv, int b) => Argent(Js.Arrondi(s.CommissionA(i, nv, b, e.honoraires))); string P(int v) => Pc(Math.Min(1, .6 + .09 * (v - 1)) * 100) + " %";
                St(I.maison, us.Count(u => u.e == "libre") + "/" + us.Count, "À vendre"); St(I.piece, Argent(s.Commission(i)), "Commission"); St(I.coeur, P(q.a), "Coup de cœur"); St(I.cle, q.ventes, "Ventes");
                Lg(dn, I.maison, l.bien, n.places, m.places, q.niveau > 0 ? "Agrandir" : "Construire");
                if (q.niveau > 0) { Lg(s.Deviser("b", i), I.lustre, "Standing", C(q.niveau, q.b), C(q.niveau, q.b + 1), "Rénover"); Lg(s.Deviser("a", i), I.coeur, "Coup de cœur", P(q.a), P(q.a + 1), "Aménager"); }
            }
            var bon = L.Where(k => !Non(k.d)).OrderBy(k => k.d.prix).FirstOrDefault(); if (bon != null) bon.fort = true; foreach (var k in L) { k.reste = (q.fin - e.tic) / (double)Session.HZ; k.attend = s.Attente(i); }
            return (l.nom, Entete(l.metier, l.bien ?? l.nom, q.niveau, l.niveaux.Length, stats) + string.Concat(L.Select(Ligne)));
        }
        (string, string) PageQuartiers()
        {
            var e = s.e; var h = new StringBuilder();
            for (int k = 0; k < Site.quartiers.Length; k++)
            {
                var q = Site.quartiers[k];
                if (k > e.quartiers) { h.Append($"<article class=\"carte ligne ferme\"><span class=\"ico\">{I.cadenas}</span><div class=\"dit\"><h3>{q.nom}</h3></div></article>"); continue; }
                if (k == e.quartiers) { var d = s.Deviser("quartier", k); int o = Math.Min(s.Ouverts, q.ouverts); h.Append($"<article class=\"carte neuf {(Non(d) ? "" : "choisi")}\"><div class=\"ligne\"><span class=\"ico\">{I.quartiers}</span><div class=\"dit\"><h3>{q.nom}</h3><p>{o}/{q.ouverts} lieux ouverts</p>{Jauge(o / (double)q.ouverts)}</div><button class=\"payer\" data-a=\"achat:quartier:{k}:{d.rang}\" {(Non(d) ? "disabled" : "")}><small>Ouvrir</small><b>{I.piece}{Argent(d.prix)}</b></button></div></article>"); continue; }
                string Bouton(int i, string nom, int n, int max, string ico, bool pret) => $"<button class=\"lieu\" data-a=\"lieu:{i}\"><span class=\"ico\">{ico}</span><span>{nom}</span>{(n > 0 ? Etoiles(n, max) : "<em>À construire</em>")}{(pret ? "<i class=\"puce on\"></i>" : "")}</button>";
                h.Append($"<article class=\"carte\"><h3><u>{q.nom}</u></h3><div class=\"lieux\">");
                for (int i = 0; i < Site.lieux.Length; i++) { var l = Site.lieux[i]; if (l.quartier == k) h.Append(Bouton(i, l.nom, e.lieux[i].niveau, l.niveaux.Length, l.role == "accueil" ? I.bureau : l.role == "notaire" ? I.plume : l.role == "garage" ? I.voiture : I.maison, Pret(s, i))); }
                h.Append((k > 0 ? "" : Bouton(-1, "Parking", e.parking, 10, I.parking, Pret(s, -1))) + "</div></article>");
            }
            return ("Quartiers", h.ToString());
        }
        static string Onglet(string o, string k, string n) => $"<button data-a=\"onglet:{k}\" class=\"{(o == k ? "on" : "")}\">{n}</button>";
        (string, string) PageCarnet(string o)
        {
            var e = s.e; var h = new StringBuilder($"<div class=\"onglets\">{Onglet(o, "objectifs", "Objectifs")}{Onglet(o, "activite", "Activité")}{Onglet(o, "ville", "Villes")}</div>");
            if (o == "objectifs")
            {
                var L = Site.objectifs.Skip(e.objectif).Take(4).ToList();
                if (L.Count == 0) h.Append($"<article class=\"carte ligne choisi\"><span class=\"ico\">{I.oui}</span><div class=\"dit\"><h3>Tous les objectifs sont atteints</h3></div></article>");
                for (int k = 0; k < L.Count; k++)
                {
                    var b = L[k]; double a = Math.Min(b.but, s.Avancement(b)); string F(double v) => b.type == "etoiles" ? Nb(N(v / 10)) : N(v);
                    h.Append($"<article class=\"carte ligne {(k > 0 ? "suite" : "choisi")}\"><span class=\"ico\">{(k > 0 ? I.cadenas : I.etoile)}</span><div class=\"dit\"><h3>{b.nom}</h3>{(k > 0 ? "" : Jauge(a / b.but) + $"<p>{F(a)}/{F(b.but)}</p>")}</div><span class=\"prime\">{I.piece}{Argent(s.Prime(b))}</span></article>");
                }
                h.Append($"<p class=\"note\">{Math.Min(e.objectif, Site.objectifs.Length)}/{Site.objectifs.Length} objectifs</p>");
            }
            else if (o == "activite")
            {
                var c = Chaine(s); var pire = c.Aggregate((a, b) => b.p >= a.p ? b : a);
                h.Append($"<article class=\"carte tete seul\"><ul><li>{I.piece}<b>{Argent(s.ParMinute)}</b><small>Par minute</small></li><li>{I.cle}<b>{e.ventes}</b><small>Ventes</small></li><li>{I.etoile}<b>{Avis}</b><small>Avis</small></li><li>{I.personne}<b>{e.perdus}</b><small>Partis</small></li></ul></article>");
                h.Append($"<article class=\"carte\"><h3><u>Le parcours client</u></h3><div class=\"chaine\">{string.Concat(c.Select(k => $"<button data-a=\"lieu:{k.i}\" class=\"{(k == pire && k.p > .8 ? "plein" : "")}\"><span class=\"ico\">{k.ico}</span><span>{k.nom}</span>{Jauge(k.p)}<b>{k.v}</b></button>"))}</div>{(pire.p > .8 ? $"<p class=\"conseil\">{pire.conseil}</p>" : "<p class=\"conseil bon\">Tout s’enchaîne bien.</p>")}</article>");
            }
            else
            {
                string V(int k) => Site.villes[k % Site.villes.Length]; bool pret = s.PeutPartir; int faits = e.lieux.Count(l => l.niveau >= 3);
                h.Append($"<article class=\"carte tete seul\"><div><h3><u>{V(e.ville)}</u></h3><p>Commissions +{N(e.ville * Site.villeGains)} % au total</p></div></article><article class=\"carte {(pret ? "choisi" : "")}\"><div class=\"ligne\"><span class=\"ico\">{I.valise}</span><div class=\"dit\"><h3>{V(e.ville + 1)}</h3><p>Commissions <strong>+{N((e.ville + 1) * Site.villeGains)} % au total</strong></p></div><button class=\"payer simple\" data-a=\"page:partir\" {(pret ? "" : "disabled")}>Partir</button></div><p class=\"petit\">Quartiers ouverts {e.quartiers}/{Site.quartiers.Length} · Lieux au niveau 3 : {faits}/{e.lieux.Count}</p>{Jauge((e.quartiers / (double)Site.quartiers.Length + faits / (double)e.lieux.Count) / 2)}</article>");
            }
            return ("Carnet", h.ToString());
        }
        (string, string) PageBoutique(string o)
        {
            var p = s.e.portefeuille; bool pret = Wallet.CadeauPret(p); var h = new StringBuilder($"<div class=\"onglets\">{Onglet(o, "pieces", "Pièces")}{Onglet(o, "couleurs", "Couleurs")}</div>");
            if (o == "pieces")
            {
                h.Append($"<article class=\"carte ligne {(pret ? "choisi" : "")}\"><span class=\"ico\">{I.cadeau}</span><div class=\"dit\"><h3>Cadeau du jour</h3>{(pret || p.cadeau >= p.jour ? "" : Jauge(p.actif / Wallet.JEU))}{(p.cadeau >= p.jour && p.jour != 0 ? "<p>Déjà ouvert</p>" : "")}</div><button class=\"payer gemme\" data-a=\"cadeau\" {(pret ? "" : "disabled")}><small>Ouvrir</small><b>{I.joyau}+{N(Wallet.CADEAU)}</b></button></article>");
                for (int k = 0; k < Wallet.ECHANGES.Length; k++) { var x = Wallet.ECHANGES[k]; h.Append($"<article class=\"carte ligne\"><span class=\"ico\">{I.piece}</span><div class=\"dit\"><h3>{Argent(Js.Arrondi(page.minute * x.minutes))}</h3><p>{x.minutes} min de recettes</p></div><button class=\"payer gemme\" data-a=\"echange:{k}\" {(p.joyaux < x.joyaux ? "disabled" : "")}><small>Échanger</small><b>{I.joyau}{N(x.joyaux)}</b></button></article>"); }
            }
            else
            {
                h.Append("<div class=\"couleurs\">");
                foreach (var c in Wallet.COULEURS) { bool a = p.couleurs.Contains(c.id), on = p.couleur == c.id; h.Append($"<button class=\"carte {(on ? "choisi" : "")}\" data-a=\"couleur:{c.id}\" {(!a && p.joyaux < c.joyaux ? "disabled" : "")}><i style=\"background:{c.teinte}\"></i><span>{c.nom}</span><b>{(on ? I.oui : a ? "Choisir" : I.joyau + N(c.joyaux))}</b></button>"); }
                h.Append("</div>");
            }
            return ("Boutique", h.ToString());
        }
        (string, string) PageBoost()
        {
            double r = s.BoostReste; if (r == 0 && page.d == null) page.d = s.DeviserBoost(); var v = page.d;
            return ("Gains ×2", $"<article class=\"carte centre\"><span class=\"grand\">{I.ticket}</span><h3>Commissions doublées</h3><p>{(r != 0 ? "Encore " + Duree(r) : "30 minutes")}</p>{(r != 0 ? Jauge(r / 1800) : $"<button class=\"payer large\" data-a=\"boost\" {(!s.illimite && s.e.pieces < v.prix ? "disabled" : "")}><small>Lancer</small><b>{I.piece}{Argent(v.prix)}</b></button>")}</article>");
        }
        (string, string) PageRetour()
        {
            var p = s.e.portefeuille; string K(int n, double prix) => $"<button class=\"payer gemme\" data-a=\"retour:{n}\" {(p.joyaux < prix ? "disabled" : "")}><small>×{n} · {Argent(p.@base * n)}</small><b>{I.joyau}{N(prix)}</b></button>";
            return ("Bon retour", $"<article class=\"carte centre\"><span class=\"grand\">{I.lune}</span><p>{Duree(Math.Floor(p.absence / 60) * 60)} d’absence</p><h3 class=\"gros\">{I.piece}+{Argent(p.@base)}</h3><button class=\"payer large simple\" data-a=\"retour:1\">Encaisser</button><div class=\"deux\">{K(2, Wallet.PrixDouble(p))}{K(3, Wallet.PrixTriple(p))}</div></article>");
        }
        (string, string) PageReglages()
        {
            var r = j.reglages; string B(string c, string n, bool on) => $"<button class=\"reglage\" data-a=\"bascule:{c}\" role=\"switch\" aria-checked=\"{(on ? "true" : "false")}\"><span>{n}</span><i class=\"{(on ? "on" : "")}\"></i></button>"; string V(string c, string n, double v) => $"<label class=\"reglage\"><span>{n}</span><input type=\"range\" min=\"0\" max=\"100\" step=\"5\" data-c=\"{c}\" value=\"{N(v)}\"><output>{N(v)} %</output></label>";
            return ("Réglages", $"<article class=\"carte\"><label class=\"reglage\"><span>Nom de l’agence</span><input type=\"text\" maxlength=\"22\" data-c=\"nom\" placeholder=\"Clés en Main\" value=\"{Texte(s.e.nom)}\" autocomplete=\"off\" {(s.vitrine ? "disabled" : "")}></label>{V("musique", "Musique", r.musique)}{V("effets", "Effets sonores", r.effets)}{B("reduit", "Mouvements réduits", r.reduit)}{B("grand", "Texte agrandi", r.grand)}{B("particules", "Particules", r.particules)}{B("offres", "Offres sur la carte", !s.e.portefeuille.discret)}</article>\n        "
                + $"<article class=\"carte\">{B("illimite", "Argent illimité", j.essai)}{B("vitrine", "Tout au maximum", s.vitrine)}<p class=\"petit\">{(s.vitrine ? "Vitrine : rien n’est enregistré. Appuie encore pour retrouver ta partie." : j.essai ? "Partie d’essai, enregistrée à part." : "Ta partie reste intacte dans les deux cas.")}</p></article>\n        "
                + $"<article class=\"carte\"><p class=\"petit\" id=\"etat-sauvegarde\">{j.etatSauvegarde}</p><div class=\"deux\"><button class=\"secondaire\" data-a=\"page:aide\">Aide</button><button class=\"secondaire rouge\" data-a=\"page:effacer\">Recommencer</button></div></article>");
        }
        static (string, string) PageAide()
        {
            string L(string i, string t) => $"<li>{i}<span>{t}</span></li>";
            return ("Aide", $"<article class=\"carte\"><ul class=\"aide\">{L(I.personne, "Touche un lieu pour l’améliorer. Maintiens le bouton pour enchaîner.")}{L(I.coeur, "Un client hésite ? Touche le cadran quand l’aiguille est dans le vert : la vente rapporte 25 % de plus.")}{L(I.plume, "La commission tombe à la signature, chez le notaire.")}{L(I.carnet, "Carnet, Activité : la jauge la plus pleine ralentit toute l’agence.")}{L(I.voiture, "Au garage, les voitures emmènent les clients aux visites éloignées.")}{L(I.lune, "Jeu fermé, l’agence gagne encore un peu, jusqu’à deux heures.")}</ul></article>");
        }
        static (string, string) PageEffacer() => ("Recommencer", "<article class=\"carte centre\"><h3>Effacer cette partie ?</h3><p>L’agence, l’argent et les joyaux seront perdus.</p><div class=\"deux\"><button class=\"secondaire\" data-a=\"page:reglages\">Garder</button><button class=\"secondaire rouge plein\" data-a=\"effacer\">Tout effacer</button></div></article>");
        (string, string) PagePartir() { var e = s.e; return (Site.villes[(e.ville + 1) % Site.villes.Length], $"<article class=\"carte centre\"><span class=\"grand\">{I.valise}</span><h3>Ouvrir une agence ici ?</h3><p><strong>Commissions +{N((e.ville + 1) * Site.villeGains)} % au total</strong>{(e.ville != 0 ? $", contre +{N(e.ville * Site.villeGains)} % aujourd’hui" : "")}</p><p>Tu gardes : nom, joyaux, couleurs, objectifs{(s.BoostReste != 0 ? " et gains ×2 en cours" : "")}.</p><p>Tu recommences : argent, équipe, honoraires, parking, quartiers et tous les lieux.</p><button class=\"payer large simple\" data-a=\"partir\" {(s.PeutPartir ? "" : "disabled")}>Partir</button></article>"); }

        public (string titre, string html) Composer() => page.t switch
        {
            "lieu" => PageLieu(page.i), "quartiers" => PageQuartiers(), "carnet" => PageCarnet(page.o), "boutique" => PageBoutique(page.o), "boost" => PageBoost(), "retour" => PageRetour(),
            "reglages" => PageReglages(), "aide" => PageAide(), "effacer" => PageEffacer(), "partir" => PagePartir(), _ => throw new ArgumentException("page inconnue : " + page.t)
        };
    }
}
