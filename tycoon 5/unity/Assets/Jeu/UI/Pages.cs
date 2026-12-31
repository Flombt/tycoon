// Contenu des feuilles : des nœuds calculés depuis la partie, sans aucune décision de prix. Équivalent de js/ui/pages.js.
using System;
using System.Collections.Generic;
using System.Linq;
using static Orbitri.Node;
using static Orbitri.Numbers;

namespace Orbitri
{
    // Une feuille ouverte : son nom, le bâtiment montré, l'onglet, et la confirmation déjà donnée.
    public sealed class Page { public string Name; public int What = Orbitri.What.None; public bool Tab, Sure; }

    public sealed class Pages
    {
        const string NB = "\u202F";
        static readonly Site S = Site.Main;
        readonly Main app;
        public readonly Dictionary<string, Quote> Quotes = new Dictionary<string, Quote>();
        public BoostQuote BoostQuote;
        public long Rate;
        public bool Sure;
        public Pages(Main app) { this.app = app; }
        Session Game => app.Game;

        public string Title(Page p)
        {
            switch (p.Name)
            {
                case "usine": return app.Options.name;
                case "fiche": return What.Line(p.What) ? S.Lines[p.What].Mat : p.What == What.Dock ? "Arrivages" : p.What == What.Scanner ? "Tri" : p.What == What.Pad ? "Expéditions" : "Rebuts";
                case "boost": return "Gains ×2"; case "carnet": return "Carnet"; case "gems": return "Joyaux"; case "retour": return "Bon retour"; case "reglages": return "Réglages";
                case "epave": return "Épave en vue"; case "orbite": return "Nouvelle orbite"; case "aide": return "Aide"; case "effacer": return "Réinitialiser";
            }
            return "";
        }
        public List<Node> Content(Page p)
        {
            Quotes.Clear();
            switch (p.Name)
            {
                case "fiche": return Fiche(p.What); case "usine": return Usine(); case "boost": return Boost(); case "carnet": return Carnet(p.Tab); case "gems": return Gems(); case "retour": return Retour();
                case "epave": return Epave(); case "orbite": return Orbite(); case "reglages": return Reglages(); case "effacer": return Effacer(); default: return Aide();
            }
        }

        // ------------------------------------------------------------- pièces communes
        static Node Price(long n) => E("price-line", I("coin", 1.15f), T("price", n != 0 ? Num(n) : "Gratuit"));
        static Node Pic(UnityEngine.Texture2D t, string more = "") => E("pic " + more, P("shot", t));
        static Node Stars(int n, int of)
        {
            var row = E("stars"); int on = of > 5 ? (n + 1) / 2 : n;
            for (int i = 0; i < Math.Min(5, of); i++) { var s = I("star", 1.2f, "#fff"); s.Class += i < on ? " star on" : " star"; row.Add(s); }
            return row.Add(T("rank", "Niveau " + n));
        }
        static Node Stat(Node icon, string v, string t) { icon.Size = 1.45f; return E("stat", icon, T("figure", v), T("unit", t)); }
        // rangées de cases égales, écartées par la feuille de style
        static Node Grid(string cls, int columns, IEnumerable<Node> cells)
        {
            var list = cells.ToList(); var o = E(cls);
            for (int i = 0; i < list.Count; i += columns) { var line = E("line"); for (int k = 0; k < columns; k++) line.Add(i + k < list.Count ? list[i + k] : E("void")); o.Add(line); }
            return o;
        }
        static Node Bar(double percent, string left, string right) => E("bar", E("level").Width(percent), E("scales", T("scale", left), T("scale", right)));
        static string Key(Quote q) => q.Kind + ":" + (q.What == What.None ? "" : q.What.ToString());

        // Bouton vert et prix ; gris avec le même prix quand la caisse ne suffit pas.
        Node Buy(Quote q, string word = "Améliorer", string wide = "")
        {
            string key = Key(q); Quotes[key] = q;
            if (q.Reason == "max") return T("badge", "Max");
            if (q.Reason == "works") return T("badge", "Travaux\n<size=80%>" + Time(Game.WorksLeft(q.What)));
            return E("buy" + (q.Reason != null ? " off" : app.Lead ? " lead" : "") + wide, T("verb", word), Price(q.Cost)).Do("buy", key);
        }
        Node Step(Quote q, string icon, string name, string val, string next, int n, int of, string word = "Améliorer")
        {
            bool max = q.Reason == "max";
            return E("row" + (max ? " max" : "") + (app.Chosen == Key(q) ? " sel" : ""), I(icon, 2.1f),
                E("mid", T("name", name), T("val", val + (!max && next != null && next != val ? $" <color=#2f8d1d>→ {next}</color>" : "")), Bar(n / (double)of * 100, "Niv. " + n, n + " / " + of)), Buy(q, word));
        }
        static string Plural(long n, string one) => one + (n > 1 ? "s" : "");

        // ------------------------------------------------------------- bâtiment
        List<Node> Fiche(int what)
        {
            var G = Game; var s = G.State; var W = app.World; bool line = What.Line(what); var f = G.Of(what); int of = what == What.Dock ? 10 : 5, lv = f.Level, up = Math.Min(of, lv + 1);
            string name = line ? S.Lines[what].Name : what == What.Dock ? S.Dock.Name : what == What.Scanner ? S.Scanner.Name : what == What.Pad ? S.Pad.Name : S.Burner.Name;
            Quote Q(string kind) => G.Quote(kind, what);
            var o = new List<Node>(); Node stats; var rows = new List<Node>();
            Node H2() => E("h2-line", E("under"), T("h2", name));
            Node Four(params Node[] n) => Grid("stats", app.Options.big ? 2 : 4, n);
            if (line && lv == 0)
            {
                o.Add(E("head", Pic(W.Photo(what, 1)), E("mid", H2(), E("stars", T("rank flat", S.Lines[what].Mat)))));
                o.Add(Four(Stat(I("fare", 0), Num(G.Income(G.Fare(what, 1, 1))), "par objet"), Stat(I("speed", 0), Dec(60 / G.Seconds(what, 1)), "par min"), Stat(I("machine", 0), S.Slots[0].ToString(), "machine"), Stat(I("clock", 0), Dec(G.Seconds(what, 1)) + NB + "s", "durée")));
                o.Add(Buy(Q("level"), "Installer", " wide"));
                return o;
            }
            o.Add(E("head", Pic(W.Photo(what, Math.Max(1, lv))), E("mid", H2(), Stars(lv, of))));
            if (line)
            {
                var l = s.Lines[what];
                stats = Four(Stat(I("fare", 0), Num(G.Income(G.Fare(what))), "par objet"), Stat(I("speed", 0), Dec(G.LineRate(what)), "par min"), Stat(I("mat" + what, 0, S.Lines[what].Color), Dec(G.Per(l.Sold)), "triés/min"), Stat(I("stack", 0), l.Hop.Count + "/" + S.Hopper[lv - 1], "en attente"));
                bool more = S.Slots[up - 1] > S.Slots[lv - 1];
                string Slots(int n) => more ? S.Slots[n - 1] + " " + Plural(S.Slots[n - 1], "machine") : Num(G.Income(G.Fare(what, n, l.Fare))) + " par objet";
                rows.Add(Step(Q("level"), "level", "Agrandir", Slots(lv), Slots(up), lv, of));
                rows.Add(Step(Q("speed"), "speed", "Cadence", Dec(G.Seconds(what)) + NB + "s", Dec(G.Seconds(what, f.Speed + 1)) + NB + "s", f.Speed, 10));
                rows.Add(Step(Q("fare"), "fare", "Valeur", Num(G.Income(G.Fare(what))), Num(G.Income(G.Fare(what, lv, f.Fare + 1))), f.Fare, 10));
            }
            else if (what == What.Dock)
            {
                var D = S.Dock; string V(int n) => D.Bays[n - 1] + " " + Plural(D.Bays[n - 1], "barge") + " × " + D.Load[n - 1];
                stats = Four(Stat(I("barge", 0), D.Bays[lv - 1].ToString(), Plural(D.Bays[lv - 1], "barge")), Stat(I("stack", 0), D.Load[lv - 1].ToString(), "par barge"), Stat(I("speed", 0), Dec(G.DockRate()), "par min"), Stat(I("belt", 0), s.Belt.Count.ToString(), "sur le tapis"));
                rows.Add(Step(Q("level"), "level", "Agrandir", V(lv), V(up), lv, of));
            }
            else if (what == What.Scanner)
            {
                stats = Four(Stat(I("speed", 0), Dec(G.ScanRate(), 0), "par min"), Stat(I("stack", 0), s.Belt.Count(b => b.K == 0).ToString(), "en attente"), Stat(I("check", 0, "#7CE0B6"), Num(s.Sorted), "recyclés"), Stat(I("hand", 0), Num(s.Hand), "à la main"));
                rows.Add(Step(Q("level"), "level", "Agrandir", Dec(G.ScanRate(), 0) + " / min", Dec(G.ScanRate(up, f.Speed), 0) + " / min", lv, of));
                rows.Add(Step(Q("speed"), "speed", "Cadence", Dec(G.ScanRate(), 0) + " / min", Dec(G.ScanRate(lv, f.Speed + 1), 0) + " / min", f.Speed, 10));
            }
            else if (what == What.Pad)
            {
                var D = S.Pad; string V(int n) => D.Pads[n - 1] + " " + Plural(D.Pads[n - 1], "fusée") + " × " + D.Cap[n - 1]; string Pay(int n) => "+" + Js.Round(D.FareGain * (n - 1) * 100) + NB + "%";
                stats = Four(Stat(I("rocket", 0), D.Pads[lv - 1].ToString(), Plural(D.Pads[lv - 1], "fusée")), Stat(I("stack", 0), D.Cap[lv - 1].ToString(), "par fusée"), Stat(I("speed", 0), Dec(G.PadRate()), "par min"), Stat(I("fare", 0), Pay(f.Fare), "contrats"));
                rows.Add(Step(Q("level"), "level", "Agrandir", V(lv), V(up), lv, of));
                rows.Add(Step(Q("fare"), "fare", "Contrats", Pay(f.Fare), Pay(f.Fare + 1), f.Fare, 10));
            }
            else
            {
                double k = 1 + s.Season * S.Season.Income / 100.0; string V(int n) => Num(S.Burner.Pay[n - 1] * k) + " par rebut";
                stats = Four(Stat(I("fare", 0), Num(G.BurnPay()), "par rebut"), Stat(I("fire", 0), Num(s.Burnt), "brûlés"), Stat(I("speed", 0), Dec(s.Lines.Sum(l => G.Per(l.Lost))), "par min"), Stat(I("coin", 0), Num(s.Burnt != 0 ? G.IncomePerMinute : 0), "recette/min"));
                rows.Add(Step(Q("level"), "level", "Agrandir", V(lv), V(up), lv, of));
            }
            o.Add(stats); o.AddRange(rows);
            return o;
        }

        // ------------------------------------------------------------- toute l'usine
        // Tout ce qui existe, une seule fois : la prochaine étape, ce qui tourne, puis le reste avec sa vraie condition.
        // Le web montre la même matière dans un autre ordre, sans les lignes des modules fermés.
        List<Node> Usine()
        {
            var G = Game; var s = G.State; var W = app.World; var o = new List<Node>();
            Node Lock(long cost) => E("need", I("lock", 1.3f), T("need-word", Num(cost)));
            Node Module(int z)
            {
                var q = G.Quote("zone"); bool near = z == s.Zones, need = !near || q.Reason == "need"; var mid = E("mid", T("name", S.Zones[z].Name));
                if (need) mid.Add(Bar(Math.Min(1, G.OpenCount / (double)S.Zones[z].Need) * 100, "Lignes", G.OpenCount + " / " + S.Zones[z].Need));
                return E("row", I("map", 2.1f), mid, need ? Lock(near ? q.Cost : G.ModuleCost(z)) : Buy(q, "Ouvrir"));
            }
            Node Project(int i)
            {
                bool shut = S.Lines[i].Zone >= s.Zones; var q = G.Quote("level", i);
                return E("row", Pic(W.Photo(i, 1)), E("mid", T("name", S.Lines[i].Name), T("val", shut ? S.Zones[S.Lines[i].Zone].Name : S.Lines[i].Mat + ", " + Num(G.Income(G.Fare(i, 1, 1))) + " par objet")), shut ? Lock(q.Cost) : Buy(q, "Installer"));
            }
            Node Row(int what, string name, int lv, params string[] kinds)
            {
                bool can = kinds.Any(k => G.Quote(k, what).Reason == null), all = kinds.All(k => G.Quote(k, what).Reason == "max");
                var row = E("row" + (all ? " max" : ""), Pic(W.Photo(what, lv)), E("mid", T("name", name), T("val", "Niveau " + lv))).Do("fiche", what.ToString());
                return all ? row.Add(T("badge", "Max")) : can ? row.Add(E("up", I("level", 1.5f))) : row;
            }

            int next = 0; while (next < S.Lines.Length && (s.Lines[next].Level > 0 || S.Lines[next].Zone >= s.Zones)) next++;
            bool line = next < S.Lines.Length, module = !line && s.Zones < S.Zones.Length;
            o.Add(T("part", "Prochaine étape"));
            o.Add(line ? Project(next) : module ? Module(s.Zones) : E("row", I("planet", 2.1f), E("mid", T("name", "Nouvelle orbite"), T("val", S.Planets[(s.Season + 1) % 4])), E("up", I(G.CanLeave ? "level" : "lock", 1.5f))).Do("orbite"));

            o.Add(T("part", "En service"));
            for (int i = S.Lines.Length - 1; i >= 0; i--) if (s.Lines[i].Level > 0) o.Add(Row(i, S.Lines[i].Name, s.Lines[i].Level, "level", "speed", "fare"));
            o.Add(Row(What.Dock, S.Dock.Name, s.Dock.Level, "level")); o.Add(Row(What.Scanner, S.Scanner.Name, s.Scanner.Level, "level", "speed"));
            o.Add(Row(What.Pad, S.Pad.Name, s.Pad.Level, "level", "fare")); o.Add(Row(What.Burner, S.Burner.Name, s.Burner.Level, "level"));

            var later = new List<Node>();
            for (int z = 0; z < S.Zones.Length; z++)
            {
                if (z >= s.Zones && !(module && z == s.Zones)) later.Add(Module(z));
                for (int i = 0; i < S.Lines.Length; i++) if (S.Lines[i].Zone == z && s.Lines[i].Level == 0 && i != next) later.Add(Project(i));
            }
            if (later.Count > 0) { o.Add(T("part", "Projets")); o.AddRange(later); }
            return o;
        }

        static List<Node> One(Node n) => new List<Node> { n };
        List<Node> Boost()
        {
            var G = Game; double left = G.BoostLeft; var pic = E("pic", I("ticket", 5));
            if (left > 0) return One(E("hero", pic, E("sum", I("clock", 2), T("total", Time(left)))));
            var q = BoostQuote ??= G.QuoteBoost(); bool ok = G.CanBoost(q);
            return One(E("hero", pic, E("sum", T("total", "30 min")), E("buy wide" + (ok ? "" : " off"), T("verb", "Doubler les gains"), Price(q.Price)).Do("double")));
        }
        List<Node> Carnet(bool finds)
        {
            var G = Game; var s = G.State; var o = new List<Node>();
            o.Add(E("sky", I("planet", 2.7f), E("mid", T("name", S.Planets[s.Season % 4]), Bar(G.Clean * 100, "Ciel nettoyé", Percent(G.Clean * 100)))));
            o.Add(E("tabs", E("choice" + (finds ? "" : " on"), T("tab-word", "Objectifs")).Do("tab", ""), E("choice" + (finds ? " on" : ""), T("tab-word", $"Trouvailles {G.FindCount}/16")).Do("tab", "1")));
            if (finds)
            {
                o.Add(Grid("finds", app.Options.big ? 3 : 4, S.Finds.Select((f, i) =>
                {
                    long n = s.Finds[i]; var cell = E("find" + (n > 0 ? "" : " no"), P("shot", app.World.Photo("find", i)), T("find-word", n > 0 ? f.Name : "?"));
                    return n > 1 ? cell.Add(T("times", "×" + n)) : cell;
                })));
                return o;
            }
            int from = Math.Max(0, Math.Min(s.Goal, S.Goals.Length - 4));
            for (int i = from; i < Math.Min(S.Goals.Length, from + 5); i++)
            {
                var g = S.Goals[i]; bool done = i < s.Goal; long n = Math.Min(g.Count, G.Progress(g)); var row = E("row" + (done ? " done" : i == s.Goal ? " sel" : ""));
                if (done) row.Add(E("tick", I("check", 1.4f)));
                var mid = E("mid", T("name", g.Text)); if (i == s.Goal) mid.Add(Bar(n / (double)g.Count * 100, "", Num(n) + " / " + Num(g.Count)));
                o.Add(row.Add(mid, E("gain", I("coin", 1.3f), T("gain-word", Num(g.Reward)))));
            }
            if (s.Goal > 0) o.Add(E("row done", E("tick", I("check", 1.4f)), E("mid", T("name", "Objectifs atteints")), T("gain-word", s.Goal + " / " + S.Goals.Length)));
            return o;
        }
        List<Node> Gems()
        {
            var w = Game.State.Wallet; bool ready = w.GiftReady, taken = w.Day != 0 && w.Claimed == w.Day; if (Rate == 0) Rate = Game.Minute; var o = new List<Node>();
            var mid = E("mid", T("name", "Cadeau du jour")); if (!ready && !taken) mid.Add(Bar(w.Active / (double)Wallet.PLAY * 100, "En jeu", Time(Wallet.PLAY - w.Active)));
            o.Add(E("row", I("gift", 2.1f), mid, ready ? E("act", I("gem", 1.3f), T("act-word", "+" + Wallet.DAILY)).Do("gift") : taken ? E("tick", I("check", 1.4f)) : E("gain", I("gem", 1.3f), T("gain-word", Wallet.DAILY.ToString()))));
            for (int k = 0; k < Wallet.Exchanges.Length; k++)
            {
                var e = Wallet.Exchanges[k];
                o.Add(E("row", I("coin", 2.1f), E("mid", T("name", Num(e.Minutes * Rate)), T("val", e.Minutes + " min de recettes")), E("buy" + (w.Gems < e.Gems ? " off" : ""), T("verb", "Échanger"), E("price-line", I("gem", 1.15f), T("price", e.Gems.ToString()))).Do("swap", k.ToString())));
            }
            return o;
        }
        List<Node> Retour()
        {
            var w = Game.State.Wallet; long n = w.Triple; bool ok = w.Gems >= n;
            return One(E("hero", Pic(app.World.Photo(What.Pad, Game.State.Pad.Level)), T("p", $"<line-height=125%>Pendant {Time(w.Away)}, la station a gagné"), E("sum", I("coin", 2), T("total", Num(w.Base))),
                E("pair", E("act plain", T("act-word", "Récupérer")).Do("take", "1"), E("buy" + (ok ? "" : " off"), T("verb", "Tripler"), E("price-line", I("gem", 1.15f), T("price", n.ToString()))).Do("take", "3"))));
        }
        List<Node> Epave() => One(E("hero", Pic(app.World.Photo("wreck"), "broad"), E("sum", I("stack", 2), T("total", S.Wreck.Size + " objets")), E("act wide", T("act-word", "Remorquer")).Do("tow")));
        List<Node> Orbite()
        {
            var G = Game; var s = G.State; int n = s.Lines.Count(l => l.Level >= S.Season.Level); var o = E("hero", E("pic", I("planet", 5)), E("sum", T("total", S.Planets[(s.Season + 1) % 4])), T("p", $"<line-height=125%>Bonus total sur les gains : <b>+{(s.Season + 1) * S.Season.Income}{NB}%</b>.\nPièces, lignes, modules et niveaux repartent de zéro ; les prix passent à +{(s.Season + 1) * S.Season.Price}{NB}%.\nTrouvailles, joyaux, objectifs et gains ×2 en cours restent."));
            if (!G.CanLeave) o.Add(E("row", E("mid", T("name", "Lignes au niveau " + S.Season.Level), Bar(n / 7.0 * 100, "", n + " / 7"))));
            else if (Sure) o.Add(E("pair", E("act plain", T("act-word", "Rester")).Do("usine"), E("act warn", T("act-word", "Tout quitter")).Do("leave")));
            else o.Add(E("act wide", T("act-word", "Changer d’orbite")).Do("sure"));
            return One(o);
        }
        List<Node> Reglages()
        {
            var p = app.Options;
            Node Switch(bool on, string text, string act, string k) => E("row set", T("set-word", text), E("switch" + (on ? " on" : ""), E("track", E("knob"))).Do(act, k));
            Node Range(string k, string text, float v) { var r = new Node { Kind = Kind.Range, Class = "range", Value = v }.Do("range", k); return E("row set", T("set-word", text), r); }
            Node Button(string title, string cls, string word, string act) => E("row set", T("set-word", title), E(cls, T("act-word", word)).Do(act));
            return new List<Node>
            {
                E("row set", T("set-word", "Nom de la station"), new Node { Kind = Kind.Field, Class = "entry", Text = p.name }), Range("music", "Musique", (float)p.music), Range("effects", "Effets", (float)p.effects),
                Switch(p.calm, "Mouvements réduits", "flip", "calm"), Switch(p.big, "Texte agrandi", "flip", "big"), Switch(p.particles, "Particules", "flip", "particles"), Switch(p.unlimited, "Argent illimité", "flip", "unlimited"), Switch(p.offers, "Offres sur la carte", "flip", "offers"),
                Switch(app.Showcase, "Tout au maximum", "showcase", ""), Button("Sauvegarde", "act", app.SaveFailed ? "Échec" : app.SavedNow ? "Enregistrée" : "Enregistrer", "save"), Button("Partie", "act warn", "Réinitialiser", "effacer"), Button("Comment jouer", "act plain", "Aide", "aide"),
            };
        }
        List<Node> Effacer() => One(E("hero", T("p", $"<line-height=125%>La partie{(app.Options.unlimited ? " d’essai" : "")} repart de zéro.\nLes réglages sont conservés."), E("pair", E("act plain", T("act-word", "Annuler")).Do("reglages"), E("act warn", T("act-word", "Tout effacer")).Do("wipe"))));
        List<Node> Aide()
        {
            Node R(Node icon, string text) { icon.Size = 2.1f; return E("row", icon, E("mid", T("help-word", text))); }
            return new List<Node>
            {
                R(I("hand", 0), "Touchez un objet coloré sur le tapis pour le sauver : il vaut autant qu’en machine."), R(I("level", 0), "Touchez une machine pour l’améliorer. Restez appuyé sur le bouton vert pour enchaîner."),
                R(I("plant", 0), "Usine installe de nouvelles lignes et ouvre des modules."), R(I("rocket", 0), "L’argent arrive quand la fusée décolle : pleine, ou après un court moment sans chargement."),
                R(I("star", 0, "#FFC93C"), $"Attrapez les trouvailles qui brillent : +1{NB}% de gains chacune."), R(I("planet", 0), "Plus vous triez, plus le ciel de la planète se dégage."),
            };
        }
    }
}
