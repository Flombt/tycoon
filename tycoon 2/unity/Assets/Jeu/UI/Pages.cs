using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;

namespace Vallee
{
    // Un morceau de fiche. Une page lit la partie et rend un arbre ; Hud.cs le compare à l'écran et ne change que ce qui diffère.
    public sealed class El
    {
        public string kind = "box", cls = "", text, act, set, hint;
        public int weight = 600;
        public bool repeat, on;
        public double fill = -1, value;
        public List<El> kids = new List<El>();
        public El Do(string action, bool again = false) { act = action; repeat = again; return this; }
        public El Add(params El[] more) { foreach (var e in more) if (e != null) kids.Add(e); return this; }
        public El Add(IEnumerable<El> more) { kids.AddRange(more); return this; }
        public El Also(string c) { cls = (cls + " " + c).Trim(); return this; }
        // Le texte seul, pour les épreuves.
        public IEnumerable<string> Words() { if (kind == "text") yield return text; foreach (var k in kids) foreach (var w in k.Words()) yield return w; }
    }

    public sealed class Settings
    {
        public double musique = 40, effets = 70;
        public bool calme, grand, neige = true, essai, choisi;
        public bool this[string k] => k == "calme" ? calme : k == "grand" ? grand : k == "neige" ? neige : k == "essai" && essai;
        public string Write() => new Js.Writer().Open().Put("musique", musique).Put("effets", effets).Put("calme", calme).Put("grand", grand).Put("neige", neige).Put("essai", essai).Put("choisi", choisi).Close().ToString();
        public static Settings Read(string text)
        {
            var s = new Settings();
            if (text == null) return s;
            try
            {
                var n = Js.Parse(text);
                double Level(string k, double d) => n.Has(k) ? Js.Clamp(n.Num(k), 0, 100) : d;
                bool Yes(string k, bool d) => n.Has(k) ? n.Bool(k) : d;
                return new Settings { musique = Level("musique", 40), effets = Level("effets", 70), calme = Yes("calme", false), grand = Yes("grand", false), neige = Yes("neige", true), essai = Yes("essai", false), choisi = Yes("choisi", false) };
            }
            catch (FormatException) { return s; }
        }
    }

    public static class Fmt
    {
        // Les nombres du web en fr-FR : espace fine insécable entre les milliers, virgule décimale.
        static readonly NumberFormatInfo fr = new NumberFormatInfo { NumberGroupSeparator = "\u202f", NumberDecimalSeparator = ",", NegativeSign = "-", NumberGroupSizes = new[] { 3 } };
        static string Local(double v, int digits) => Math.Round((decimal)v, digits, MidpointRounding.AwayFromZero).ToString("#,##0." + new string('#', digits), fr);
        static string Short(double v, string u) => Local(v, v < 10 ? 2 : v < 100 ? 1 : 0) + " " + u;
        public static string Nombre(double n)
        {
            n = Math.Floor(n);
            return n >= 1e9 ? Short(Math.Floor(n / 1e7) / 100, "Md") : n >= 1e6 ? Short(Math.Floor(n / 1e4) / 100, "M") : n >= 1e5 ? Short(Math.Floor(n / 1e3), "k") : Local(n, 0);
        }
        public static string Un(double v) => Local(v, 1);
        public static string Duree(double s)
        {
            s = Math.Max(0, Js.Round(s));
            return s >= 3600 ? Js.Text(Math.Floor(s / 3600)) + " h " + Js.Text(Math.Floor(s / 60) % 60).PadLeft(2, '0') : s >= 60 ? Js.Text(Math.Floor(s / 60)) + " min" : Js.Text(s) + " s";
        }
    }

    // Ce qu'une page a le droit de lire.
    public sealed class Desk
    {
        public Session session;
        public Settings settings = new Settings();
        public string profile = "normale", choice = "level";
        public BoostQuote quote;
        public bool whole;   // la version Unity : la fiche Parc montre tout ce qui existe, l'ouvert d'abord
    }
    public sealed class Page { public string title; public List<El> body = new List<El>(); public Page(string t, params El[] e) { title = t; body.AddRange(e.Where(x => x != null)); } }

    // Le contenu de chaque fiche : js/ui/pages.js.
    public static class Pages
    {
        const int HZ = Session.HZ;
        static readonly Dictionary<string, string> TINTS = new Dictionary<string, string> { { "activity", "lilas" }, { "field", "foret" }, { "pack", "foret" }, { "entrance", "sable" }, { "drink", "sable" }, { "food", "sable" }, { "shop", "lilas" }, { "toilet", "ciel" } };
        static readonly Regex MACHINES = new Regex("^(Machines|Moteur|Mécanisme|Surfaceuse|Fours|Treuils?)");
        public static El Box(string cls, params El[] kids) => new El { cls = cls }.Add(kids);
        public static El T(string cls, string text, int weight = 600) => new El { kind = "text", cls = cls, text = text, weight = weight };
        public static El I(string cls, string icon) => new El { kind = "icon", cls = cls, text = icon };
        static El B(string text) => T("b", text, 800);
        static El Small(string text) => T("small", text, 700);
        static string N(double v) => Fmt.Nombre(v);

        static El Stars(int n, int max) => Box("etoiles").Add(Enumerable.Range(0, max).Select(i => I("etoile", i < n ? "etoile" : "vide")));
        static El Prix(double c) => Box("prix", I("jeton", "piece"), T("", N(c), 800));
        static El Flocons(double c) => Box("prix", I("jeton", "flocon"), T("", Js.Text(c), 800));
        static El Fini(string text) => T("fini", text, 800);
        static El Bouton(string cls, string text, params El[] more) => Box("achat " + cls, T("verbe", text, 800)).Add(more);
        static El Neutre(string text, string act) => Box("neutre", T("verbe", text, 800)).Do(act);
        static El Titre(string text) => T("titre", text, 800);
        static El Texte(string text) => Box("carte", T("texte", text));

        // Le bouton d'un devis. Un solde trop court le grise, sans jamais afficher ce qui manque. Un chantier fini dit qui il attend.
        static El Achat(Quote o, string verb, double progress = 0, string wait = "")
        {
            if (o.Max) return Fini("Maximum");
            if (o.reason == "Travaux en cours") return Bouton("gris", "Travaux", Box("prix", T("", wait.Length > 0 ? wait : Js.Text(Js.Round(progress * 100)) + " %", 800))).Do("rien");
            if (o.reason.Length > 0 && o.reason != Session.Short) return Bouton("gris", verb, Prix(o.cost)).Do("refus");
            return Bouton(o.reason.Length > 0 ? "gris" : "", verb, Prix(o.cost)).Do("acheter:" + o.kind + ":" + o.index, true);
        }
        static El Barre(double part) => Box("jauge", new El { cls = "plein", fill = Js.Round(part * 100) });
        static El[] Jauge(string label, double a, double b) => new[] { Small((label + " " + N(a) + " / " + N(b)).Trim()), Barre(a / b) };
        static El Mesure(string label, string value, bool better = false) => Box(better ? "mesure mieux" : "mesure", T("small", label, 700), T("b", value, 800));
        static El Heros(string tint, string icon, El[] beside, params El[] measures) => Box("carte heros", Box("tete", I("portrait " + tint, icon), Box("cote", beside)), measures.Length > 0 ? Box("mesures", measures) : null);
        static El Legende(string text) => T("legende", text);
        static El H2(string text) => T("h2", text, 800);
        static El Trait() => Box("trait");
        static El Ligne(string tint, string icon, El[] middle, El right = null) => Box("ligne", I("vignette " + tint, icon), Box("milieu-ligne", middle), right);

        public static Page Make(string page, int arg, Desk g)
        {
            switch (page)
            {
                case "batiment": return Batiment(g, arg);
                case "parking": return Parking(g);
                case "parc": return Parc(g);
                case "carnet": return Carnet(g);
                case "saison": return Saison(g);
                case "double": return Double(g);
                case "flocons": return Gems(g);
                case "traineau": return Traineau(g);
                case "chorale": return Chorale(g);
                case "retour": return Retour(g);
                case "reglages": return Reglages(g);
                case "effacer": return new Page("Réinitialiser", Texte("Cette vallée" + (g.profile == "essai" ? " d’essai" : "") + " sera effacée et une nouvelle partie commencera. Cette action est définitive."), Box("duo", Neutre("Garder ma vallée", "page:reglages"), Bouton("rouge large", "Effacer").Do("effacer")));
                case "aide": return Aide();
                default: throw new ArgumentException("fiche inconnue : " + page);
            }
        }
        static Page Batiment(Desk g, int i)
        {
            var s = g.session;
            var f = s.site.facilities[i];
            var st = s.state.facilities[i];
            Quote level = s.Quote("level", i), speed = s.Quote("speed", i), fare = s.Quote("fare", i);
            Preview now = st.level > 0 ? s.Now(i) : s.See(i, 1, 1, 1), next = now;
            string pick = g.choice;
            var chosen = pick == "speed" ? speed : pick == "fare" ? fare : level;
            if (st.level > 0 && !chosen.Max) next = s.See(i, st.level + (pick == "level" ? 1 : 0), st.speed + (pick == "speed" ? 1 : 0), st.fare + (pick == "fare" ? 1 : 0));
            El M(string label, double a, double b, Func<double, string> fmt) => Mesure(label, fmt(b > a ? b : a), b > a);
            bool field = f.role == "field";
            var hero = Heros(TINTS[f.role], f.icon, new[] { H2(f.label), Trait(), Stars(st.level, f.levels.Length) },
                st.level > 0 ? Mesure("File", s.lines[i].Count + " / " + Math.Max(next.queue, now.queue), next.queue > now.queue) : Mesure("File", now.queue.ToString()),
                M(field ? "Sapins" : "Places", now.slots, next.slots, N), M("Par min", now.perMinute, next.perMinute, Fmt.Un), M("Tarif", now.fare, next.fare, N));
            if (st.level == 0) return new Page("À ouvrir", hero, Texte(TEXTES[f.id]), Large(Achat(level, "Ouvrir", s.BuildProgress(i), s.Awaited(i))));
            El Row(string kind, string icon, string title, int a, int b, Quote q, string verb)
            {
                var r = Ligne(kind == "level" ? "sable" : kind == "speed" ? "ciel" : "foret", icon, new[] { B(title) }.Concat(Jauge("Niv.", a, b)).ToArray(), Achat(q, verb, s.BuildProgress(i), s.Awaited(i))).Do("choisir:" + kind);
                return pick == kind ? r.Also("choisie") : r;
            }
            return new Page(s.site.zones[f.zone].label, hero,
                Row("level", "agrandir", field ? "Rangs" : "Bâtiment", st.level, f.levels.Length, level, "Agrandir"),
                Row("speed", field ? "sapin" : "equipe", f.speedLabel, st.speed, f.speedCosts.Length + 1, speed, field ? "Soigner" : MACHINES.IsMatch(f.speedLabel) ? "Équiper" : "Recruter"),
                Row("fare", "piece", f.fareLabel, st.fare, f.fareCosts.Length + 1, fare, "Améliorer"),
                Box("duo", Neutre("Suivre un visiteur", "suivre:" + i), Neutre("Tout le parc", "page:parc")));
        }
        static Page Parking(Desk g)
        {
            var s = g.session; var st = s.state; var p = s.site.parking;
            var l = p.levels[st.parkingLevel - 1];
            var next = st.parkingLevel < p.levels.Length ? p.levels[st.parkingLevel] : null;
            int seats = l.shuttleSeats;
            bool more = next != null && next.shuttleSeats > seats;
            int shown = more ? next.shuttleSeats : seats;
            return new Page("Arrivées",
                Heros("ciel", "parking", new[] { H2("Parking"), Trait(), Stars((int)Js.Round(st.parkingLevel / 2.0), 5) },
                    Mesure("Places", (next ?? l).stalls.ToString(), next != null), Mesure("Navette", shown == 0 ? "Non" : shown.ToString(), more), Mesure("Visiteurs", st.visitors.Count.ToString()), Mesure("Note", Fmt.Un(st.rating * 5))),
                Ligne("ciel", "parking", new[] { B("Voitures garées : " + st.cars.Count(c => c.phase == CarPhase.garee)) }.Concat(Jauge("Niv.", st.parkingLevel, p.levels.Length)).ToArray(), Achat(s.Quote("parking", 0), "Agrandir", s.ParkingProgress)).Also("choisie"),
                seats > 0 ? Ligne("sable", "navette", new[] { B("Navette du village"), Small("Toutes les " + Js.Text(l.shuttleSeconds) + " secondes") }, Fini(seats + " places")) : null,
                Neutre("Tout le parc", "page:parc"));
        }
        // Ce qu'il reste de plus proche à découvrir : un bâtiment d'un quartier ouvert, ou le prochain terrain.
        public static (string kind, int index) Next(Session s)
        {
            var st = s.state; var site = s.site;
            int best = -1;
            for (int i = 0; i < site.facilities.Count; i++) if (site.facilities[i].zone < st.zones && !s.Raised(i) && (best < 0 || s.Quote("level", i).cost < s.Quote("level", best).cost)) best = i;
            if (st.zones < site.zones.Length && (best < 0 || s.OpenCount >= site.zones[st.zones].needOpen && s.Quote("zone", st.zones).cost < s.Quote("level", best).cost)) return ("zone", st.zones);
            return best < 0 ? (null, -1) : ("level", best);
        }
        // Ce qu'un bâtiment rapporte dès l'ouverture, au tarif de départ.
        public static string Gain(Session s, int i) => "+ " + N(s.See(i, 1, 1, 1).fare) + (s.site.facilities[i].role == "field" ? " par sapin" : " par visiteur");
        // La prochaine étape, toujours à l'écran : son nom, puis son prix ou sa condition réelle. La toucher ouvre une fiche, sans rien dépenser.
        public static El Etape(Session s)
        {
            var (kind, i) = Next(s);
            if (kind == null) return null;
            var o = s.Quote(kind, i);
            bool zone = kind == "zone", wait = zone && s.OpenCount < s.site.zones[i].needOpen;
            string label = zone ? s.site.zones[i].label : s.site.facilities[i].label;
            return Box(o.Open ? "touche etape prete" : "touche etape", I("picto", zone ? "terrain" : s.site.facilities[i].icon), Box("pile", T("petit-texte", "Prochaine étape", 700), T("", label, 800),
                wait ? T("petit-texte", "Bâtiments ouverts " + s.OpenCount + " / " + s.site.zones[i].needOpen, 700) : Prix(o.cost))).Do(zone ? "page:parc" : "batiment:" + i);
        }
        // Tout ce qui existe, chacun une fois : l'ouvert d'abord, puis ce qui s'achète, puis les terrains à venir.
        static Page Tout(Desk g)
        {
            var s = g.session; var st = s.state; var site = s.site;
            var page = new Page("Parc");
            var all = Enumerable.Range(0, site.facilities.Count).ToList();
            var next = Next(s);
            El Row(int i, El[] middle, El right)
            {
                var f = site.facilities[i];
                var r = Ligne(TINTS[f.role], f.icon, middle, right);
                r.kids[0].Do("batiment:" + i); r.kids[1].Do("batiment:" + i);
                return r;
            }
            page.body.Add(Titre("Ouverts · " + s.OpenCount + " / " + all.Count));
            foreach (int i in all.Where(s.Raised)) page.body.Add(Row(i, new[] { B(site.facilities[i].label) }.Concat(Jauge("Niv.", st.facilities[i].level, site.facilities[i].levels.Length)).ToArray(), Achat(s.Quote("level", i), "Agrandir", s.BuildProgress(i), s.Awaited(i))));
            var lot = Ligne("ciel", "parking", new[] { B("Parking") }.Concat(Jauge("Niv.", st.parkingLevel, site.parking.levels.Length)).ToArray(), Achat(s.Quote("parking", 0), "Agrandir", s.ParkingProgress));
            lot.kids[0].Do("page:parking"); lot.kids[1].Do("page:parking");
            page.body.Add(lot);
            var closed = all.Where(i => site.facilities[i].zone < st.zones && !s.Raised(i)).OrderBy(i => s.Quote("level", i).cost).ToList();
            if (closed.Count > 0) page.body.Add(Titre("À ouvrir"));
            foreach (int i in closed)
            {
                var r = Row(i, new[] { B(site.facilities[i].label), Small(Gain(s, i)) }, Achat(s.Quote("level", i), "Ouvrir"));
                page.body.Add(next == ("level", i) ? r.Also("choisie") : r);
            }
            for (int k = st.zones; k < site.zones.Length; k++)
            {
                var z = site.zones[k];
                bool first = k == st.zones;
                page.body.Add(Titre(first ? "Prochain terrain" : "Plus tard"));
                var land = Ligne("foret", "terrain", new[] { B(z.label), Small(s.OpenCount < z.needOpen ? "Bâtiments ouverts " + s.OpenCount + " / " + z.needOpen : first ? site.facilities.Count(f => f.zone == k) + " bâtiments à découvrir" : "Après " + site.zones[k - 1].label) },
                    first ? Achat(s.Quote("zone", k), "Acheter") : Bouton("gris", "Terrain", Prix(s.SeasonCost(z.cost, k))).Do("refus"));
                page.body.Add(next == ("zone", k) ? land.Also("choisie") : land);
                foreach (int i in all.Where(i => site.facilities[i].zone == k)) page.body.Add(Ligne(TINTS[site.facilities[i].role], site.facilities[i].icon, new[] { B(site.facilities[i].label), Small("Avec " + z.label) }, Achat(s.Quote("level", i), "Ouvrir")).Also("avenir"));
            }
            return page;
        }
        // Le prochain bâtiment d'abord, puis le parking, puis chaque quartier.
        static Page Parc(Desk g)
        {
            if (g.whole) return Tout(g);
            var s = g.session; var st = s.state; var site = s.site;
            var page = new Page("Parc");
            var all = Enumerable.Range(0, site.facilities.Count).ToList();
            El Row(int i, El[] middle, El right)
            {
                var f = site.facilities[i];
                var r = Ligne(TINTS[f.role], f.icon, middle, right);
                r.kids[0].Do("batiment:" + i); r.kids[1].Do("batiment:" + i);
                return r;
            }
            var closed = all.Where(i => site.facilities[i].zone < st.zones && !s.Raised(i)).OrderBy(i => s.Quote("level", i).cost).ToList();
            if (closed.Count > 0) page.body.Add(Titre("À ouvrir"));
            for (int k = 0; k < closed.Count; k++)
            {
                int i = closed[k];
                var f = site.facilities[i];
                var r = Row(i, new[] { B(f.label), Small(site.zones[f.zone].label) }, Achat(s.Quote("level", i), "Ouvrir"));
                page.body.Add(k == 0 ? r.Also("choisie") : r);
            }
            if (st.zones < site.zones.Length)
            {
                var z = site.zones[st.zones];
                page.body.Add(Titre("Prochain terrain"));
                page.body.Add(Ligne("foret", "terrain", new[] { B(z.label), Small(s.OpenCount < z.needOpen ? "Bâtiments ouverts " + s.OpenCount + " / " + z.needOpen : site.facilities.Count(f => f.zone == st.zones) + " bâtiments à découvrir") }, Achat(s.Quote("zone", st.zones), "Acheter")));
            }
            page.body.Add(Titre("Arrivées"));
            var lot = Ligne("ciel", "parking", new[] { B("Parking") }.Concat(Jauge("Niv.", st.parkingLevel, site.parking.levels.Length)).ToArray(), Achat(s.Quote("parking", 0), "Agrandir", s.ParkingProgress));
            lot.kids[0].Do("page:parking"); lot.kids[1].Do("page:parking");
            page.body.Add(lot);
            for (int k = 0; k < st.zones; k++)
            {
                var list = all.Where(i => site.facilities[i].zone == k && s.Raised(i)).ToList();
                if (list.Count == 0) continue;
                page.body.Add(Titre(site.zones[k].label));
                foreach (int i in list) page.body.Add(Row(i, new[] { B(site.facilities[i].label) }.Concat(Jauge("Niv.", st.facilities[i].level, site.facilities[i].levels.Length)).ToArray(), Achat(s.Quote("level", i), "Agrandir", s.BuildProgress(i), s.Awaited(i))));
            }
            return page;
        }
        static Page Carnet(Desk g)
        {
            var s = g.session; var st = s.state; var w = st.wallet;
            var page = new Page("Carnet", Heros("sable", "livre", new[] { H2(st.name.Length > 0 ? st.name : s.site.title), Trait(), Stars((int)Js.Round(st.rating * 5), 5) },
                Mesure("Par minute", N(s.IncomePerMinute)), Mesure("Sapins", N(st.trees)), Mesure("Visiteurs", st.visitors.Count.ToString()), Mesure("Note", Fmt.Un(st.rating * 5))));
            if (st.goal < s.site.goals.Length)
            {
                var goal = s.site.goals[st.goal];
                double n = Math.Min(goal.count, s.GoalProgress(goal));
                page.body.Add(Titre("Objectif " + (st.goal + 1) + " sur " + s.site.goals.Length));
                page.body.Add(Ligne("sable", "cible", new[] { B(goal.label), Small(N(n) + " / " + N(goal.count)), Barre(n / goal.count) }, Fini("+ " + N(goal.reward) + (goal.gems > 0 ? "\n+ " + goal.gems + " flocons" : ""))).Also("choisie"));
            }
            else page.body.Add(Ligne("sable", "etoile", new[] { B("Tous les objectifs sont atteints") }));
            bool claimed = w.dailyClaim >= w.day && w.day > 0;
            page.body.Add(Titre("Cadeau du jour"));
            page.body.Add(Ligne("lilas", "cadeau", new[] { B(claimed ? "Déjà ouvert aujourd’hui" : Wallet.Daily + " flocons"), Small(w.GiftReady ? "Prêt à ouvrir" : claimed ? "Revient demain" : "Temps de jeu " + w.activeToday / 60 + " / 5 min") },
                w.GiftReady ? Bouton("flocon", "Ouvrir", Flocons(Wallet.Daily)).Do("cadeau") : null));
            bool ready = s.CanStartSeason;
            page.body.Add(Titre("Saison " + (st.season + 1)));
            page.body.Add(Ligne("ciel", "calendrier", new[] { B("Nouvel hiver"), Small(ready ? "Recettes + " + (st.season + 1) * s.site.incomePercent + " % au total" : "Bâtiments au niveau 3 : " + st.facilities.Count(f => f.level >= 3) + " / " + st.facilities.Length) },
                ready && !s.showcase ? Bouton("or", "Préparer").Do("page:saison") : null));
            return page;
        }
        // Ce que le nouvel hiver apporte au total, ce qu'il efface, ce qu'il garde.
        public static string NouvelHiver(Session s) => "Recettes : + " + (s.state.season + 1) * s.site.incomePercent + " % au total, pour toujours. Bâtiments, terrains, parking et pièces repartent de zéro. Flocons et objectifs atteints restent à vous" + (s.BoostLeft > 0 ? ", gains ×2 en cours compris." : ".");
        static Page Saison(Desk g) => new Page("Nouvel hiver", Texte(NouvelHiver(g.session)),
            Box("duo", Neutre("Plus tard", "page:carnet"), Bouton("or large", "Commencer l’hiver " + (g.session.state.season + 2)).Do("saison")));
        static Page Double(Desk g)
        {
            var s = g.session;
            long left = s.BoostLeft;
            return new Page("Gains ×2", Heros("sable", "double", new[] { H2("Recettes doublées"), Trait(), Legende("Pendant 30 minutes de jeu") }),
                left > 0 ? Box("carte grande", T("gros", Fmt.Duree(left / (double)HZ), 800)) : Bouton("or large" + (s.CanBoost(g.quote) ? "" : " gris"), "Doubler", Prix(g.quote?.price ?? 0)).Do("double"));
        }
        static Page Gems(Desk g)
        {
            var w = g.session.state.wallet;
            double minute = g.session.StandardMinute;
            var page = new Page("Flocons", Box("carte grande", I("gros-jeton", "flocon-bleu"), T("gros", Js.Text(w.gems), 800)));
            for (int k = 0; k < Wallet.Exchanges.Length; k++)
            {
                var (m, c) = Wallet.Exchanges[k];
                page.body.Add(Ligne("sable", "piece", new[] { B(N(m * minute) + " pièces"), Small(m + " minutes de recettes") }, Bouton("flocon" + (w.gems < c ? " gris" : ""), "Échanger", Flocons(c)).Do("echange:" + k + ":" + Js.Text(minute))));
            }
            page.body.Add(Ligne("lilas", "cadeau", new[] { B("Gagner des flocons"), Small("Cadeau du jour et objectifs de terrain") }, Bouton("", "Carnet").Do("page:carnet")));
            return page;
        }
        static El Somme(double v) => Box("carte grande", I("gros-jeton", "piece"), T("gros", "+ " + N(v), 800));
        static Page Traineau(Desk g)
        {
            var w = g.session.state.wallet;
            return new Page("Traîneau", Heros("lilas", "traineau", new[] { H2("Le Père Noël passe !"), Trait(), Legende("Il laisse un cadeau au-dessus du hameau") }), Somme(w.offerCash), Bouton("large", "Attraper le cadeau").Do("offre:traineau:" + w.shownAt));
        }
        static Page Chorale(Desk g) => new Page("Chorale", Heros("ciel", "bonnet", new[] { H2("La chorale arrive"), Trait(), Legende("Le Grand Traîneau dépose " + Wallet.CoachSize + " chanteurs") }),
            Texte("Chacun paie son entrée, visite la vallée et repart du même endroit."), Bouton("large", "Accueillir la chorale").Do("offre:chorale:" + g.session.state.wallet.shownAt));
        static Page Retour(Desk g)
        {
            var w = g.session.state.wallet;
            double t = w.TriplePrice;
            return new Page("Bon retour !", Heros("foret", "sapin", new[] { H2("La vallée a travaillé"), Trait(), Legende("Absence comptée : " + Fmt.Duree(w.absenceSeconds)) }), Somme(w.baseCash),
                Bouton("large", "Continuer").Do("retour:1:" + w.ticket), Bouton("flocon large" + (w.gems < t ? " gris" : ""), "Tripler", Flocons(t)).Do("retour:3:" + w.ticket));
        }
        static Page Reglages(Desk g)
        {
            var r = g.settings;
            bool show = g.session.showcase;
            El Range(string k, string icon, string label, double v) => Box("reglage", I("picto", icon), T("b large-texte", label, 800), new El { kind = "range", cls = "glissiere", set = k, value = v });
            El On(string icon, string label, string act, bool v) => Box("reglage" + (v ? " actif" : ""), I("picto", icon), T("b large-texte", label, 800), Box("bascule", Box("bouton-bascule"))).Do(act);
            El Go(string act, string icon, string label) => Box("reglage", I("picto", icon), T("b large-texte", label, 800)).Do(act);
            return new Page("Réglages",
                Box("reglage", I("picto", "crayon"), new El { kind = "input", cls = "champ", set = "nom", text = g.session.state.name, hint = "Nom de la vallée" }),
                Range("musique", "note", "Musique", r.musique), Range("effets", "son", "Effets", r.effets),
                On("calme", "Mouvements réduits", "regler:calme", r.calme), On("texte", "Texte agrandi", "regler:grand", r.grand), On("neige", "Neige qui tombe", "regler:neige", r.neige),
                On("infini", "Argent illimité", "essai", g.profile == "essai"), On("traineau", "Offres sur la carte", "offres", !g.session.state.wallet.quiet),
                Go("maximum", "etoile", show ? "Revenir à ma vallée" : "Tout au maximum"), show ? null : Go("sauver", "disque", "Sauvegarder"), show ? null : Go("page:effacer", "poubelle", "Réinitialiser"), Go("page:aide", "aide", "Revoir l’aide"));
        }
        static Page Aide()
        {
            El Step(string icon, string tint, string title, string text) => Ligne(tint, icon, new[] { B(title), Small(text) });
            return new Page("Aide", Step("personne", "sable", "Les familles arrivent", "Entrée, activités, coupe du sapin, filet, boutique : chaque étape rapporte des pièces."),
                Step("agrandir", "foret", "Touchez un bâtiment", "Plus de places, une équipe plus rapide ou un meilleur tarif."), Step("liste", "ciel", "Ouvrez le Parc", "La liste donne le prochain bâtiment et le prochain terrain."),
                Step("parking", "ciel", "Agrandissez le parking", "Sans place libre, les voitures passent sans s’arrêter."), Step("etoile", "lilas", "Dressez le Grand Sapin", "Il attend au bout de la vallée, avec son manège en spirale."), Bouton("large", "C’est parti").Do("fermer"));
        }
        static El Large(El b) => b.cls.StartsWith("achat") ? b.Also("large") : b;

        static readonly Dictionary<string, string> TEXTES = new Dictionary<string, string> {
            { "accueil", "Les familles achètent leur entrée." }, { "epicea", "On y coupe son sapin soi-même, puis il repousse." }, { "filet", "Le sapin passe dans l’entonnoir et ressort bien serré, prêt pour le toit de la voiture." },
            { "chocolat", "Une tasse fumante pour réchauffer les visiteurs avant la coupe." }, { "couronnes", "La première activité : chacun tresse sa couronne avant de choisir son sapin." }, { "nordmann", "Des sapins plus fournis, vendus plus cher." },
            { "gaufres", "Pour les petites faims de l’après-midi." }, { "boules", "Les visiteurs repartent avec des boules pour décorer leur sapin." }, { "toilettes", "Un vrai confort : la note de la vallée s’en ressent." },
            { "manege", "Un tour part quand il est plein, ou deux secondes après la dernière montée." }, { "patinoire", "Trois tours de glace autour du sapin central." }, { "auberge", "Un vrai repas au chaud, pour les longues visites." },
            { "verrerie", "Chacun souffle sa propre boule devant le four." }, { "argente", "Les grands sapins bleus, les plus recherchés." }, { "train", "Le petit train fait deux fois le tour de la colline." },
            { "pere-noel", "Une photo avec le Père Noël, et un mot à l’oreille." }, { "grand-sapin", "Quinze mètres de haut. Les nacelles montent en spirale jusqu’à l’étoile." } };
    }
}
