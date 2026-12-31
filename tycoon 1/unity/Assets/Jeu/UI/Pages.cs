// Les pages de la feuille : bâtiment, parc, usine, carnet, réglages, aide. Port de js/ui/pages.js.
// Une page est une fonction pure : (jeu, vue) → HTML. Les actions passent par l'attribut « do ».
using System;
using System.Collections.Generic;
using System.Linq;
using static Usine.Fmt;

namespace Usine
{
    // Ce qui est ouvert, et ce que la page retient.
    public sealed class View { public string name, pick, tab, then, offer, message; public int index = -1; public BoostQuote quote; public long stamp, ticket; public double age, length; }
    public sealed class Leaf { public string title, icon, side = "", html, foot = ""; public bool locked; }

    public static class Pages
    {
        const int PARC = Layout.PARC;

        static string Stars(int n, int max) => $"<span class='stars{(max > 6 ? " many" : "")}'>{string.Concat(Enumerable.Range(0, max).Select(k => Icon("star", k < n ? "on" : "")))}</span>";
        static string Portrait(string name, string color) => $"<div class='portrait' style='c:{color}'>{Icon(name)}</div>";
        static string Stat(string glyph, string label, string value, string tint) => $"<div class='stat' style='tint:{tint}'><div class='line'>{Icon(glyph)}<b{(value.Length > 5 ? " class='longer'" : value.Length > 4 ? " class='long'" : "")}>{value}</b></div><small>{label}</small></div>";
        static string Price(Quote q) => q.Max ? "Maximum" : $"{Icon("coin")}<b>{Money(q.cost)}</b>";
        static string Cost(Quote q, bool no) => $"<div class='cost {(no ? "no" : "")}'>{Price(q)}</div>";
        static string Change(string a, string b) => b == null ? $"<b>{a}</b>" : $"<b>{a}</b>{Icon("chevron")}<b class='up'>{b}</b>";
        static string Gauge(double percent, string more = "") => $"<div class='gauge {more}'><i style='width:{percent.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}%'/></div>";
        static string Steps(int count, int max)
        {
            string cuts = string.Concat(Enumerable.Range(1, max).Select(k => $"<i class='cut' style='left:{(100.0 * k / max).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture)}%'/>"));
            return Gauge(100.0 * count / max).Replace("</div>", cuts + "</div>");
        }

        // Le seul bouton vert de la page. Grisé, il dit pourquoi.
        public static string BuyButton(Quote q, string verb)
        {
            if (q.Max) return $"<button class='buy max' disabled>{Icon("check")}<b>Niveau maximum</b></button>";
            bool poor = q.reason == "Solde insuffisant";
            if (!q.Available && !poor) return $"<button class='buy grey' disabled><b>{Escape(q.reason)}</b></button>";
            return $"<button class='buy {(poor ? "grey" : "")}' do='buy' kind='{q.kind}' index='{q.index}' level='{q.level}' cost='{q.cost}'><b>{verb}</b><div class='lot'>{Price(q)}</div></button>";
        }

        static string Row(string key, string glyph, string name, Quote q, int count, int max, string values, bool picked) =>
            $"<button class='row {(picked ? "picked" : "")} {(q.Max ? "full" : "")}' do='pick' key='{key}'><div class='glyph'>{Icon(glyph)}</div>"
            + $"<div class='mid'><div class='what1'><strong>{name}</strong>{Steps(count, max)}</div><div class='values'>{values}</div></div>"
            + (q.Max ? $"<div class='cost'>{Icon("check")}</div>" : Cost(q, !q.Available)) + "</button>";

        static readonly Dictionary<string, string> Adds = new Dictionary<string, string>
        {
            ["chassis"] = "Un châssis roulant", ["moteurs"] = "Un moteur", ["carrosserie"] = "Une carrosserie", ["peinture"] = "La couleur", ["habitacle"] = "Les sièges", ["vitrages"] = "Le toit et les vitres",
            ["electronique"] = "Les phares", ["controle"] = "Le certificat qualité", ["soufflerie"] = "L'aileron", ["circuit"] = "Les bandes de course", ["showroom"] = ""
        };
        static string Works(string label, double percent, double left) => $"<div class='works'><div class='works1'>{Icon("machine")}<span>{label}</span></div>{Gauge(Math.Floor(percent))}{(left > 0 ? $"<b>{Duration(left)}</b>" : "")}</div>";
        static string Progress(FactorySession g, int i) { var s = g.state.facilities[i]; string wait = g.WaitingFor(i); return Works(wait != "" ? wait : "Travaux", g.BuildProgress(i) * 100, (s.finishAt - g.Tick) / 30.0); }

        public static Leaf Facility(FactorySession g, View view)
        {
            int i = view.index; var f = g.site.facilities[i]; var s = g.state.facilities[i]; var now = g.Now(i); var level = g.Offer(Buy.Level, i);
            if (s.level == 0)
            {
                var next = g.Look(i, 1, 1, 1);
                return new Leaf
                {
                    title = f.label, icon = f.id, foot = BuyButton(level, "Construire"),
                    html = $"<div class='hero'>{Portrait(f.id, f.color)}<div class='about'>{Head(f.label)}<div class='sub'>{Adds[f.id]} sur chaque voiture</div></div></div>"
                    + $"<div class='stats'>{Stat("post", "Postes", next.slots.ToString(), "#d7f8e9")}{Stat("clock", "Par min", Fmt.Decimal(next.perMinute), "#ffebcf")}{Stat("coin", "Valeur", "+" + Money(next.fare), "#eae5ff")}</div>"
                    + (g.Building(i) ? Progress(g, i) : "")
                };
            }
            Quote speed = g.Offer(Buy.Speed, i), fare = g.Offer(Buy.Fare, i);
            string pick = view.pick ??= new[] { ("level", level), ("speed", speed), ("fare", fare) }.Where(x => !x.Item2.Max).OrderBy(x => x.Item2.cost).Select(x => x.Item1).FirstOrDefault() ?? "level";
            string Rate(Quote q, int a, int b, int c) => q.Max ? null : Fmt.Decimal(g.Look(i, a, b, c).perMinute);
            string rate = Fmt.Decimal(now.perMinute);
            bool slow = g.Bottleneck == i && f.role != "showroom" && g.OpenCount > 3;
            return new Leaf
            {
                title = f.label, icon = f.id,
                html = $"<div class='hero'>{Portrait(f.id, f.color)}<div class='about'>{Head(f.label)}<div class='sub'><span>{f.stages[s.level - 1]}</span>{(slow ? "<em class='slow'>Freine la chaîne</em>" : "")}</div>{Stars(s.level, f.slots.Length)}</div></div>"
                + $"<div class='stats'>{(i != 0 ? Stat("queue", "File", $"{g.Waiting(i)}/{g.QueueCap(i)}", "#d9eeff") : Stat("cars", "Produites", Money(s.served), "#d9eeff"))}{Stat("post", "Postes", $"{g.Active(i)}/{now.slots}", "#d7f8e9")}{Stat("clock", "Par min", rate, "#ffebcf")}{Stat("coin", "Valeur", "+" + Money(now.fare), "#eae5ff")}</div>"
                + (g.Building(i) ? Progress(g, i) : "")
                + "<div class='rows'>"
                + Row("level", "machine", "Machines", level, s.level, f.slots.Length, Change(rate, Rate(level, s.level + 1, s.speed, s.fare)) + "<small>/min</small>", pick == "level")
                + Row("speed", "crew", f.team, speed, s.speed, f.speedCosts.Length + 1, Change(rate, Rate(speed, s.level, s.speed + 1, s.fare)) + "<small>/min</small>", pick == "speed")
                + Row("fare", "medal", "Qualité", fare, s.fare, f.fareCosts.Length + 1, Change("+" + Money(now.fare), fare.Max ? null : "+" + Money(g.Look(i, s.level, s.speed, s.fare + 1).fare)), pick == "fare")
                + "</div>",
                foot = BuyButton(pick == "level" ? level : pick == "speed" ? speed : fare, pick == "level" ? "Agrandir" : pick == "speed" ? "Former" : "Améliorer")
            };
        }
        static string Head(string label) => $"<div class='h2'><i class='band'/><b>{label}</b></div>";

        public static Leaf Parc(FactorySession g)
        {
            var p = g.site.parking; var s = g.state; var q = g.Offer(Buy.Parking, 0); var next = s.parkingLevel < p.levels.Length ? p.levels[s.parkingLevel] : null; double left = (s.parkingAt - g.Tick) / 30.0;
            return new Leaf
            {
                title = p.label, icon = "parc", foot = BuyButton(q, "Agrandir"),
                html = $"<div class='hero'>{Portrait("parc", "#4a5663")}<div class='about'>{Head(p.label)}<div class='sub'><span>Les voitures finies attendent ici leur client</span></div>{Stars(s.parkingLevel, p.levels.Length)}</div></div>"
                + $"<div class='stats'>{Stat("cars", "En stock", $"{g.Stock}/{g.StallCount}", "#d9eeff")}{Stat("coin", "Par voiture", Money(g.CarValue), "#eae5ff")}{Stat("queue", "Clients/min", Fmt.Decimal(g.ClientsPerMinute), "#ffebcf")}</div>"
                + (s.parkingAt != 0 ? Works("Travaux", g.ParkingProgress * 100, left) : "")
                + $"<div class='rows'>{Row("parking", "parc", "Places", q, s.parkingLevel, p.levels.Length, Change(g.StallCount.ToString(), next?.stalls.ToString()), true)}</div>"
            };
        }

        const string Dot = "<i class='dot'/>";
        // La prochaine étape importante : station à construire, sinon terrain, sinon millésime.
        public sealed class Step { public string icon, color, label, note, act; public int index; public Quote quote; }
        public static Step Next(FactorySession g)
        {
            var s = g.state; if (g.showcase) return null;
            for (int i = 0; i < g.n; i++)
            {
                var f = g.site.facilities[i]; if (s.facilities[i].level > 0 || g.Building(i)) continue;
                if (f.zone >= s.zones) break;
                return new Step { icon = f.id, color = f.color, label = f.label, act = "open", index = i, quote = g.Offer(Buy.Level, i) };
            }
            if (s.zones < g.site.zones.Length) return new Step { icon = "land", color = "#5dba5a", label = g.site.zones[s.zones].label, act = "land", index = s.zones, quote = g.Offer(Buy.Zone, s.zones) };
            return new Step { icon = "trophy", color = "#8e4ec6", label = $"Millésime {s.season + 2}", act = "page", note = g.CanStartSeason ? "Prêt à lancer" : $"{s.facilities.Count(f => f.level >= 3)}/{g.n} au niveau 3" };
        }
        // Prix si seul l'argent manque, sinon la condition.
        public static string Terms(Step n) => n.note != null ? $"<small>{n.note}</small>" : n.quote.Available || n.quote.reason == "Solde insuffisant" ? $"<div class='price'>{Icon("coin")}<b>{Money(n.quote.cost)}</b></div>" : $"<small>{Escape(n.quote.reason)}</small>";

        static long Later(FactorySession g, int zone, long cost) => cost * (100 + g.state.season * g.site.pricePercent * zone) / 100;
        static string Need(FactorySession g, int k) { var z = g.site.zones[k]; return g.OpenCount < z.needOpen ? $"Avec {z.needOpen} bâtiments ouverts ({g.OpenCount}/{z.needOpen})" : k > g.state.zones ? "Après " + g.site.zones[k - 1].label : "Nouveau terrain"; }

        // La fiche d'un terrain : ce qu'il apporte, avant de l'acheter.
        public static Leaf Land(FactorySession g, View view)
        {
            int k = view.index; var z = g.site.zones[k]; var q = g.Offer(Buy.Zone, k); bool mine = k < g.state.zones;
            string rows = string.Concat(g.site.facilities.Select((f, i) => f.zone != k ? "" : $"<div class='item'>{Portrait(f.id, f.color)}<div class='what'><strong>{f.label}</strong><small>{(Adds[f.id] != "" ? Adds[f.id] : "Les ventes")}, +{Money(g.Look(i, 1, 1, 1).fare)} par voiture</small></div><div class='end'><div class='cost no'>{Icon("coin")}<b>{Money(Later(g, k, f.costs[0]))}</b></div></div></div>"));
            return new Leaf
            {
                title = "Terrain", icon = "land", foot = mine ? "" : k > g.state.zones ? $"<button class='buy grey' disabled><b>{Escape(q.reason)}</b></button>" : BuyButton(q, "Acheter"),
                html = $"<div class='hero'>{Portrait("land", "#5dba5a")}<div class='about'>{Head(z.label)}<div class='sub'><span>{(mine ? "À vous" : Need(g, k))}</span></div></div></div><div class='h3'>À y construire</div><div class='list'>{rows}</div>"
            };
        }

        // La liste de l'usine : ce qui tourne d'abord, puis tout ce qui viendra, avec son prix ou sa condition.
        public static Leaf Usine(FactorySession g)
        {
            var s = g.state; int slow = g.Bottleneck; var facilities = g.site.facilities;
            string Line(int i)
            {
                var f = facilities[i]; var st = s.facilities[i]; var q = g.Offer(Buy.Level, i);
                bool can = q.Available || g.Offer(Buy.Speed, i).Available || g.Offer(Buy.Fare, i).Available;
                string end = g.Building(i) ? $"<div class='tag'>{Icon("machine")}<b>{(g.WaitingFor(i) is string wait && wait != "" ? wait : Duration((st.finishAt - g.Tick) / 30.0))}</b></div>"
                    : st.level != 0 ? $"<div class='rate'><b>{Fmt.Decimal(g.Now(i).perMinute)}</b><small>/min</small></div>{(slow == i && g.OpenCount > 3 ? "<em class='slow'>Le plus lent</em>" : "")}" : Cost(q, !q.Available);
                return $"<button class='item' do='open' index='{i}' key='f{i}'>{Portrait(f.id, st.level != 0 ? f.color : "#9fb0c4")}<div class='what'><strong>{f.label}</strong>{(st.level != 0 ? Stars(st.level, f.slots.Length) : $"<small>{(q.reason != null && q.reason.StartsWith("Ouvrir") ? Escape(q.reason) : Adds[f.id])}</small>")}</div><div class='end'>{end}</div>{(can ? Dot : "")}</button>";
            }
            bool Runs(int i) => s.facilities[i].level > 0 || g.Building(i);
            string List(string head, string rows, bool first = false) => rows == "" ? "" : $"<div class='h3 {(first ? "first" : "")}'>{head}</div><div class='list'>{rows}</div>";
            string parc = $"<button class='item' do='open' index='{PARC}' key='parc'>{Portrait("parc", "#4a5663")}<div class='what'><strong>Parc de livraison</strong>{Stars(s.parkingLevel, g.site.parking.levels.Length)}</div><div class='end'><div class='rate'><b>{g.Stock}/{g.StallCount}</b></div></div>{(g.Offer(Buy.Parking, 0).Available ? Dot : "")}</button>";
            string html = List("Ouverts", string.Concat(facilities.Select((f, i) => Runs(i) ? Line(i) : "")) + parc, true)
                + List("À construire", string.Concat(facilities.Select((f, i) => !Runs(i) && f.zone < s.zones ? Line(i) : "")));
            for (int k = s.zones; k < g.site.zones.Length; k++)
            {
                var z = g.site.zones[k]; var q = g.Offer(Buy.Zone, k); var inside = facilities.Where(f => f.zone == k).Select(f => f.label);
                html += (k == s.zones ? "<div class='h3'>Terrains à venir</div>" : "") + $"<button class='land' do='land' index='{k}' key='z{k}'>{Portrait("land", k == s.zones ? "#5dba5a" : "#9fb0c4")}<div class='what'><strong>{z.label}</strong><small>{string.Join(", ", inside)}</small><small>{Need(g, k)}</small></div><div class='end'><div class='cost {(q.Available ? "" : "no")}'>{Icon("coin")}<b>{Money(Later(g, k, z.cost))}</b></div></div>{(q.Available ? Dot : "")}</button>";
            }
            return new Leaf { title = "Usine", icon = "factory", html = html };
        }

        public static Leaf Carnet(FactorySession g)
        {
            var s = g.state; var goal = s.goal < g.site.goals.Length ? g.site.goals[s.goal] : null; double n = goal != null ? Math.Min(goal.count, g.GoalProgress(goal)) : 0;
            string Show(double v) => goal.kind == "stars" ? Fmt.Decimal(v / 10) : Money(v);
            var done = g.site.goals.Take(s.goal).Reverse().Select(d => $"<div class='li'>{Icon("check")}<span>{d.label}</span></div>");
            return new Leaf
            {
                title = "Carnet", icon = "book",
                html = (goal != null ? $"<div class='goal'><div class='num'><b>{s.goal + 1}</b></div><div class='grow'><strong>{goal.label}</strong>{Gauge(n / goal.count * 100, "big").Replace("</div>", $"<b>{Show(n)} / {Show(goal.count)}</b></div>")}</div><div class='cost'>{Icon("coin")}<b>{Money(goal.reward)}</b></div></div>"
                        : $"<div class='goal'><div class='num'>{Icon("trophy")}</div><div class='grow'><strong>Tous les objectifs sont atteints</strong></div></div>")
                + $"<div class='stats'>{Stat("cars", "Vendues", Money(s.served), "#d9eeff")}{Stat("coin", "Par minute", Money(g.IncomePerMinute), "#eae5ff")}</div><div class='stats next'>{Stat("star", "Réputation", Fmt.Decimal(s.rating * 5), "#ffebcf")}{Stat("queue", "Clients perdus", Money(s.lost), "#ffe0dc")}</div>"
                + $"<div class='season'>{Portrait("trophy", "#8e4ec6")}<div class='grow'><strong>Millésime {s.season + 1}</strong><small>{(g.CanStartSeason ? $"Repartir à neuf, avec +{(s.season + 1) * g.site.incomePercent}\u202f% de revenus au total" : "Prochain millésime : tous les bâtiments au niveau 3")}</small></div>{(g.CanStartSeason && !g.showcase ? "<button class='plain gold' do='season'><b>Lancer</b></button>" : $"<b class='count'>{s.facilities.Count(f => f.level >= 3)}/{g.n}</b>")}</div>"
                + (s.goal > 0 ? $"<div class='h3'>Objectifs atteints</div><div class='done'>{string.Concat(done)}</div>" : "")
            };
        }

        static string Toggle(string key, string name, bool on, string note = "") => $"<button class='setting {(on ? "checked" : "")}' do='toggle' key='{key}'><div class='grow'><strong>{name}</strong>{(note != "" ? $"<small>{note}</small>" : "")}</div><i class='switch'/></button>";
        static string Slider(string key, string name, double v) { int p = (int)Js.Round(v * 100); return $"<div class='setting'><strong>{name}</strong><range key='{key}' value='{p}'/><span class='output'>{p}\u202f%</span></div>"; }
        public static Leaf Reglages(FactorySession g, Main game)
        {
            var o = game.settings;
            return new Leaf
            {
                title = "Réglages", icon = "gear",
                html = "<div class='settings'>"
                + $"<button class='setting' do='rename'><strong>Nom de l'usine</strong><b class='value'>{Escape(g.state.name ?? g.site.title)}</b></button>"
                + Slider("music", "Musique", o.music) + Slider("effects", "Effets", o.effects)
                + Toggle("reduced", "Mouvements réduits", o.reduced) + Toggle("large", "Texte agrandi", o.large) + Toggle("particles", "Particules", o.particles)
                + Toggle("unlimited", "Argent illimité", o.unlimited, "Partie d’essai séparée")
                + Toggle("offers", "Offres sur la carte", !g.state.wallet.quiet)
                + Toggle("showcase", "Tout au maximum", g.showcase, "Vitrine, jamais enregistrée")
                + $"<button class='setting' do='save'><div class='grow'><strong>Enregistrer</strong><small>{game.SaveNote()}</small></div><div class='value'>{Icon("check")}</div></button>"
                + $"<button class='setting' do='page' page='aide'><strong>Aide</strong><div class='value'>{Icon("chevron")}</div></button>"
                + "<button class='setting danger' do='reset'><strong>Recommencer l'usine</strong></button></div>"
            };
        }
        static string Tip(string icon, string text) => $"<div class='help1'>{Icon(icon)}<p>{text}</p></div>";
        public static Leaf Aide() => new Leaf
        {
            title = "Aide", icon = "help",
            html = "<div class='help'>"
            + Tip("chassis", "Chaque voiture passe par toutes les stations ouvertes. Une station de plus, c'est une pièce de plus et une voiture plus chère.")
            + Tip("clock", "La station la plus lente fixe le rythme. La liste <strong>Usine</strong> la signale.")
            + Tip("parc", "Les voitures finies attendent au parc. Un parc plein arrête la chaîne ; un parc vide fait patienter les clients.")
            + Tip("star", "Un client servi augmente la réputation. Un client qui repart déçu la baisse, et il en vient moins.")
            + Tip("clock", "En votre absence, l'usine rapporte 20\u202f% de son revenu, pendant deux heures au plus.")
            + Tip("target", "Glisser pour se déplacer, pincer ou faire tourner la molette pour zoomer, toucher un bâtiment pour l'ouvrir.") + "</div>"
        };

        public static Leaf Of(View v, FactorySession g, Main game) => v.name switch
        {
            "facility" => Facility(g, v), "parc" => Parc(g), "usine" => Usine(g), "terrain" => Land(g, v), "carnet" => Carnet(g), "reglages" => Reglages(g, game), "aide" => Aide(), _ => throw new ArgumentException("Page inconnue : " + v.name)
        };
    }
}
