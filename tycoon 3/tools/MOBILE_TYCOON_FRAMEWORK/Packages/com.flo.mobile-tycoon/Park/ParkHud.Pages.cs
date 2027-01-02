using System;
using MobileTycoon.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon.Park
{
    public sealed partial class ParkHud
    {
        sealed class Row
        {
            public Upgrade Kind;
            public int Index;
            public VisualElement Card, Details, Price;
            public HudControl Select, Buy;
            public Label Name, Value, Level, Count, Verb, Cost;
            public HudGauge Gauge;
            public ParkOffer Offer;
        }

        Row[] rows;
        Row held;
        Label[] metrics;
        HudStars stars;
        HudPortrait portrait;
        int focusedRow;
        bool repeated;
        double repeatAt, nextBuy;

        static Color Accent(int i) => HudIcon.RGB(i switch { 0 => 0x2092f4, 1 => 0x18ad74, 2 => 0xff8a30, _ => 0x7967e6 });

        internal static HudSymbol Symbol(string icon) => Enum.TryParse(icon, true, out HudSymbol s) ? s : HudSymbol.Ticket;

        bool KartTrack(int index)
        {
            var f = Site.facilities[index];
            return f.role == "activity" && (f.activity ?? "").IndexOf("kart", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        HudSymbol FacilitySymbol(int index)
        {
            var f = Site.facilities[index];
            if (KartTrack(index)) return HudSymbol.Car;
            if (f.role == "food" && f.unit == "repas") return HudSymbol.Meal;
            return Symbol(host.Look(f.id));
        }

        // ------------------------------------------------------------ buildings and car park
        public void ShowFacility(int i)
        {
            origin = page;
            returnOffset = scroll?.scrollOffset ?? default;
            selection = i;
            var f = Site.facilities[i];
            var symbol = FacilitySymbol(i);
            portrait = new HudPortrait(symbol, i % 4);
            Open(Page.Facility, symbol, Site.zones[f.zone].label, f.label, "", portrait);
            sheet.AddToClassList("service");
            sheet.EnableInClassList("long-heading", f.label.Length >= 19);
            focusedRow = 0;
            Rank();
            Recipe(i);
            Metrics(("File", HudSymbol.People), ("Places", HudSymbol.Seats), ("Par min", HudSymbol.Bonus), ("Tarif", HudSymbol.Coin));
            rows = new[] { Build(Upgrade.Level, i, 0, symbol), Build(Upgrade.Speed, i, 1, HudSymbol.Timer), Build(Upgrade.Fare, i, 2, HudSymbol.Fare) };
            followButton = Action("suivre", "Suivre un visiteur", () => host.Follow(i), true);
            draw = DrawFacility;
            DrawFacility();
        }

        HudControl followButton;

        public void ShowParking()
        {
            origin = page;
            returnOffset = scroll?.scrollOffset ?? default;
            selection = 0;
            Open(Page.Parking, HudSymbol.Car, "Entrée", "Parking", "");
            sheet.AddToClassList("service");
            focusedRow = 0;
            Rank();
            Metrics(("Places", HudSymbol.Car), ("Navette", HudSymbol.Shuttle), ("Visiteurs", HudSymbol.People), ("Note", HudSymbol.Sparkles));
            rows = new[] { Build(Upgrade.Parking, 0, 0, HudSymbol.Stall) };
            draw = DrawParking;
            DrawParking();
        }

        public void ShowZone(int k)
        {
            origin = page;
            returnOffset = scroll?.scrollOffset ?? default;
            selection = k;
            var z = Site.zones[k];
            Open(Page.Zone, HudSymbol.Lock, "Terrain", z.label, "À vendre");
            string inside = "";
            foreach (var f in Site.facilities) if (f.zone == k) inside += (inside.Length > 0 ? " · " : "") + f.label;
            Text(body, inside, "lines");
            var state = Text(body, "", "note");
            var buy = Buy("acheter-terrain", "Acheter", out var cost);
            ParkOffer offer = default;
            void Sync()
            {
                offer = Sim.Quote(Upgrade.Zone, k);
                cost.text = Money(Math.Max(0, offer.Cost));
                bool poor = offer.Reason == "Solde insuffisant";
                state.text = offer.Available || poor ? "" : offer.Reason;
                Visible(state, state.text.Length > 0);
                buy.Available = offer.Available;
            }
            zoneBuy = () => { if (host.Purchase(offer)) { origin = Page.None; CloseSheet(); host.ShowLand(k); } };
            draw = Sync;
            Sync();
        }

        Action zoneBuy;

        HudControl Buy(string id, string verb, out Label cost)
        {
            var b = Button(sheet, id, "buy", verb, () => { if (host.Ready) zoneBuy?.Invoke(); });
            b.AddToClassList("bonus-buy");
            Text(b.Face, verb, "action-copy");
            var line = Box(b.Face, "quote-price");
            Icon(line, HudSymbol.Coin, 20);
            cost = Text(line, "", "quote-cost");
            return b;
        }

        void Rank()
        {
            stars = new HudStars();
            rankLine.Add(stars);
            stars.PlaceBehind(caption);
        }

        void Metrics(params (string name, HudSymbol icon)[] what)
        {
            var line = Box(hero, "metrics");
            metrics = new Label[what.Length];
            for (int i = 0; i < what.Length; i++)
            {
                var cell = Box(line, "metric");
                cell.name = "stat-" + i;
                if (i > 0) cell.AddToClassList("metric-divider");
                Text(cell, what[i].name, "metric-key");
                var mark = Box(cell, "metric-mark");
                mark.AddToClassList("tint-" + i);
                Icon(mark, what[i].icon, 23).SetAccent(Accent(i));
                metrics[i] = Text(cell, "", "metric-value");
            }
        }

        void Metric(int i, string text) { metrics[i].text = text; metrics[i].EnableInClassList("dense", text.Length > 6); }

        Row Build(Upgrade kind, int index, int order, HudSymbol symbol)
        {
            var row = new Row { Kind = kind, Index = index };
            string id = "upgrade-" + order;
            row.Card = Box(body, "row-card");
            row.Card.name = "ligne-" + id;
            row.Select = Button(row.Card, "select-" + order, "row-select", "", () => { focusedRow = order; row.Gauge.Pulse(now); draw?.Invoke(); });
            var icon = Box(row.Select.Face, "axis-art");
            icon.AddToClassList("tint-" + order);
            Icon(icon, symbol, 31).SetAccent(Accent(order));
            var text = Box(row.Select.Face, "row-copy");
            row.Details = Box(text, "row-details");
            row.Name = Text(row.Details, "", "row-name");
            var current = Box(row.Details, "current");
            if (kind == Upgrade.Fare) Icon(current, HudSymbol.Coin, 16);
            row.Value = Text(current, "", "row-value");
            row.Gauge = new HudGauge(icon) { name = "progression-" + order };
            text.Add(row.Gauge);
            var label = Box(row.Gauge, "gauge-label");
            row.Level = Text(label, "", "level-text");
            row.Count = Text(label, "", "level-count");
            row.Buy = Button(row.Card, id, "purchase", "", null, () => Press(row, order), inside => Release(row, inside));
            row.Verb = Text(row.Buy.Face, "", "purchase-action");
            row.Price = Box(row.Buy.Face, "purchase-price");
            Icon(row.Price, HudSymbol.Coin, 20);
            row.Cost = Text(row.Price, "", "purchase-value");
            return row;
        }

        bool Press(Row row, int order)
        {
            if (held != null || rows == null || !host.Ready || now < nextBuy) return false;
            held = row;
            focusedRow = order;
            repeated = false;
            repeatAt = now + .32;
            return true;
        }

        void Release(Row row, bool inside)
        {
            if (row != held) return;
            held = null;
            if (inside && !repeated) Purchase(row);
        }

        void Purchase(Row row)
        {
            if (rows == null || !host.Ready || now < nextBuy || !row.Offer.Available) return;
            nextBuy = now + .16;
            host.Purchase(row.Offer);
            row.Gauge.Pulse(now);
            draw?.Invoke();
        }

        // A held button repeats, but every step shows and pays its own price.
        void HoldRow()
        {
            if (rows == null) return;
            if (held != null && now >= repeatAt)
            {
                if (!held.Buy.HasInput || !held.Buy.Available || !host.Ready || swipeId >= 0 && swiping) held.Buy.Cancel();
                else { repeated = true; repeatAt = now + .17; Purchase(held); }
            }
            foreach (var row in rows) row.Gauge.Animate(now, held == row && repeated, Sim.State.reducedMotion, host.Preferences.particles);
        }

        void DrawRow(Row row, int order, string name, string value, string future, int level, int limit, bool works, float progress, bool project, string waitingFor = null)
        {
            var q = row.Offer = Sim.Quote(row.Kind, row.Index);
            bool max = q.Max, poor = q.Reason == "Solde insuffisant", locked = !q.Available && !poor && !works && !max;
            row.Name.text = name;
            // The row says it all, once: today's value, then what the button brings.
            row.Value.text = max ? value : works || value == "" ? future : $"{value} → {future}";
            row.Details.EnableInClassList("dense", name.Length + row.Value.text.Length > 20);
            row.Card.EnableInClassList("active-row", focusedRow == order);
            row.Card.EnableInClassList("construction", project);
            row.Level.text = works ? waitingFor ?? "Travaux" : project ? "Projet" : "Niv. " + level;
            row.Count.text = !works ? $"{level} / {limit}" : waitingFor != null ? "" : Mathf.RoundToInt(progress * 100) + " %";
            row.Gauge.Set(works ? progress : (float)level / limit, now);
            row.Gauge.EnableInClassList("in-progress", works);
            row.Verb.text = max ? "Maximum" : works ? "En cours" : locked ? "Verrouillé" : project ? "Construire" : "Améliorer";
            row.Cost.text = Money(Math.Max(0, q.Cost));
            row.Cost.EnableInClassList("long-price", row.Cost.text.Length > 6);
            Visible(row.Price, !max && !works && !locked);
            row.Buy.Available = q.Available;
            row.Buy.EnableInClassList("done", max);
            row.Buy.EnableInClassList("busy", works);
            row.Select.tooltip = name + " · " + row.Value.text;
            row.Buy.tooltip = row.Verb.text + " · " + name;
        }

        static string Rate(float n) => n >= 100 ? HudText.Coins(Mathf.RoundToInt(n)) : HudText.Decimal(n);

        void DrawFacility()
        {
            int i = selection;
            var f = Site.facilities[i];
            var s = Sim.State.facilities[i];
            int limit = f.levels.Length, level = s.level, next = Math.Min(level + 1, limit);
            bool works = Sim.Building(i), live = level > 0;
            DrawRecipe(i);
            if (!live || works) focusedRow = 0;
            stars.Set(level, limit);
            caption.text = works ? "Travaux" : live ? "Niveau " + level : "À ouvrir";
            portrait.Construction(!live);
            var a = Sim.Now(i);
            Metric(0, live ? $"{Sim.Waiting(i)} / {a.Queue}" : "–");
            Metric(1, live ? $"{Sim.Active(i)} / {a.Slots}" : "–");
            Metric(2, live ? Rate(a.PerMinute) : "–");
            Metric(3, f.fare == 0 ? "Gratuit" : Money(Sim.Income(live ? a.Fare : Sim.Fare(i, 1, 1))));
            var up = Sim.Preview(i, next, s.speed, s.fare);
            string places = up.Slots != a.Slots || level == limit ? "places" : up.Queue != a.Queue ? "file" : "min";
            string waitingFor = !s.draining ? null : f.batch && s.runUntil > Sim.Tick ? "Fin du tour" : "Derniers clients";
            DrawRow(rows[0], 0, live ? "Agrandir" : "Projet", !live ? "" : places == "places" ? level == limit ? a.Slots + " pl." : a.Slots.ToString() : places == "file" ? "File " + a.Queue : Rate(a.PerMinute),
                !live ? up.Slots + (up.Slots > 1 ? " places" : " place") : places == "places" ? up.Slots + " pl." : places == "file" ? up.Queue.ToString() : Rate(up.PerMinute),
                level, limit, works, Sim.BuildProgress(i), !live, waitingFor);
            Visible(rows[1].Card, live && !works);
            Visible(rows[2].Card, live && !works && f.fare > 0);
            Visible(followButton, live);
            if (live && !works)
            {
                int top = f.speedCosts.Length + 1;
                var quick = Sim.Preview(i, level, Math.Min(top, s.speed + 1), s.fare);
                DrawRow(rows[1], 1, f.speedLabel, Rate(a.PerMinute) + (s.speed >= top ? "/min" : ""), Rate(quick.PerMinute), s.speed, top, false, 0, false);
                if (f.fare == 0) return;
                top = f.fareCosts.Length + 1;
                var rich = Sim.Preview(i, level, s.speed, Math.Min(top, s.fare + 1));
                DrawRow(rows[2], 2, f.fareLabel, Money(Sim.Income(a.Fare)), Money(Sim.Income(rich.Fare)), s.fare, top, false, 0, false);
            }
        }

        void DrawParking()
        {
            var levels = Site.parking.levels;
            int level = Sim.State.parkingLevel, limit = levels.Length, next = Math.Min(level + 1, limit);
            var a = levels[level - 1];
            var b = levels[next - 1];
            bool works = Sim.State.parkingAt != 0;
            stars.Set(level, limit);
            stars.style.maxWidth = 136;
            caption.text = works ? "Travaux" : "Niveau " + level;
            Metric(0, a.stalls.ToString());
            Metric(1, a.shuttleSeats > 0 ? a.shuttleSeats + " pl." : "–");
            Metric(2, Sim.Visitors.Count.ToString());
            Metric(3, HudText.Decimal(1 + Sim.State.rating * 4) + " / 5");
            string waitingFor = works && Sim.Tick >= Sim.State.parkingAt ? "Voie occupée" : null;
            DrawRow(rows[0], 0, "Places", a.stalls.ToString(), b.stalls + " places", level, limit, works, Sim.ParkingBuildProgress, false, waitingFor);
        }

        // ------------------------------------------------------------ park list and notebook
        void ShowList(bool journal)
        {
            origin = Page.None;
            if (journal) ShowJournal(); else ShowPlaces();
        }

        internal void OpenPlaces() => ShowList(false);

        void ShowPlaces()
        {
            Open(Page.Places, HudSymbol.Tracks, "Parc", Sim.State.name, "");
            Visible(rankLine, false);
            Visible(hero, false);
            var sync = new System.Collections.Generic.List<Action>();
            var expansion = FirstExpansion(Sim);
            void Entry(string id, HudSymbol symbol, string name, Func<(string state, bool open)> read, Action go)
            {
                var card = Box(body, "trail");
                card.AddToClassList("row-card");
                card.AddToClassList("trail-live");
                Icon(Box(card, "axis-art"), symbol, 30);
                var copy = Box(card, "trail-caption");
                Text(copy, name, "trail-name");
                var state = Text(copy, "", "trail-condition");
                var b = Button(card, "voir-" + id, "open-trail", "Voir " + name, go);
                Text(b.Face, "Voir", "trail-action");
                b.AddToClassList("opened");
                void Sync() { var (text, open) = read(); state.text = text; card.EnableInClassList("construction", !open); }
                sync.Add(Sync);
                Sync();
            }
            void Place(int at)
            {
                var f = Site.facilities[at];
                Entry(f.id, FacilitySymbol(at), f.label, () =>
                {
                    int level = Sim.State.facilities[at].level;
                    if (expansion?.Index == at)
                        return ($"Niv. {level} · {f.levels[level - 1].slots} → {f.levels[level].slots} pl.", true);
                    if (level > 0) return (Sim.Building(at) ? "Travaux" : "Niveau " + level, true);
                    if (f.zone >= Sim.State.zones) return (Site.zones[f.zone].label, false);
                    return (Sim.Building(at) ? "Travaux" : "À ouvrir · " + Money(Math.Max(0, Sim.Quote(Upgrade.Level, at).Cost)), false);
                }, () => host.Select(at));
            }
            // One directory, including future districts. Quote() enforces the land lock.
            for (int i = 0; i < Site.facilities.Length; i++)
                if (Sim.State.facilities[i].level > 0) Place(i);
            Entry("parking", HudSymbol.Car, "Parking", () => (Sim.State.parkingAt != 0 ? "Travaux" : $"Niveau {Sim.State.parkingLevel}", true), () => host.SelectParking());
            // Show one real project on the first screen, even if its district is still locked.
            int next = -1;
            for (int i = 0; i < Site.facilities.Length; i++)
            {
                var f = Site.facilities[i];
                if (f.role != "activity" || Sim.State.facilities[i].level > 0) continue;
                if (next < 0 || f.zone < Site.facilities[next].zone) next = i;
            }
            if (next >= 0) Place(next);
            for (int k = 0; k < Site.zones.Length; k++)
            {
                int zone = k;
                if (zone == Sim.State.zones)
                    Entry("terrain-" + zone, HudSymbol.Lock, Site.zones[zone].label,
                        () => ("Terrain · " + Money(Math.Max(0, Sim.Quote(Upgrade.Zone, zone).Cost)), false), () => host.SelectZone(zone));
                for (int i = 0; i < Site.facilities.Length; i++)
                    if (i != next && Site.facilities[i].zone == zone && Sim.State.facilities[i].level == 0) Place(i);
            }
            draw = () =>
            {
                expansion = FirstExpansion(Sim);
                foreach (var s in sync) s();
            };
        }

        void ShowJournal()
        {
            Open(Page.Journal, HudSymbol.Book, "Bilan", "Carnet", "");
            Visible(rankLine, false);
            var goal = Sim.State.goal < Site.goals.Length ? Site.goals[Sim.State.goal] : null;
            HudGauge gauge = null;
            Label count = null, aim = null, reward = null;
            var card = Box(body, "journal-card");
            aim = Text(card, "", "journal-title");
            gauge = new HudGauge(aim) { name = "objectif" };
            card.Add(gauge);
            var inside = Box(gauge, "gauge-label");
            count = Text(inside, "", "level-text");
            reward = Text(inside, "", "level-count");
            var facts = Box(body, "journal-card");
            Label Fact(HudSymbol icon, string name)
            {
                var line = Box(facts, "journal-line");
                Icon(line, icon, 23);
                Text(line, name, "journal-key");
                return Text(Box(line, "journal-result"), "", "journal-count");
            }
            var income = Fact(HudSymbol.Coin, "Recettes par minute");
            var served = Fact(HudSymbol.Ticket, "Passages");
            var guests = Fact(HudSymbol.People, "Visiteurs dans le parc");
            var note = Fact(HudSymbol.Sparkles, "Note du parc");
            var season = Fact(HudSymbol.Trophy, "Saison");
            var go = Action("saison", "Nouvelle saison", ShowSeason);
            draw = () =>
            {
                goal = Sim.State.goal < Site.goals.Length ? Site.goals[Sim.State.goal] : null;
                Visible(card, goal != null);
                if (goal != null)
                {
                    int done = Math.Min(goal.count, Sim.GoalProgress(goal));
                    aim.text = goal.label;
                    count.text = $"{HudText.Coins(done)} / {HudText.Coins(goal.count)}";
                    reward.text = "+" + Money(goal.reward);
                    gauge.Set(done / (float)goal.count, now);
                }
                income.text = HudText.Coins((long)Math.Round(Sim.IncomePerMinute));
                served.text = HudText.Coins(Sim.State.served);
                guests.text = Sim.Visitors.Count.ToString();
                note.text = HudText.Decimal(1 + Sim.State.rating * 4) + " / 5";
                season.text = (Sim.State.season + 1).ToString();
                Visible(go, Sim.CanStartSeason && !Sim.Showcase);
            };
            draw();
        }

        void ShowSeason()
        {
            Open(Page.Season, HudSymbol.Trophy, "Saison", "Saison " + (Sim.State.season + 2), "");
            origin = Page.Journal;
            Visible(rankLine, false);
            Text(body, $"Recettes +{(Sim.State.season + 1) * Site.season.incomePercent} % à vie.", "goal");
            const string reset = "Parc et parking à reconstruire. Solde de pièces réinitialisé.";
            var consequences = Text(body, reset, "description");
            var go = Action("confirmer-saison", "Commencer", () => { if (host.StartSeason()) { origin = Page.None; CloseSheet(); } });
            Action("annuler-saison", "Annuler", Back, true);
            draw = () =>
            {
                consequences.text = Sim.BoostTicksLeft > 0 ? reset + " Gains ×2 conservés." : reset;
                go.Available = Sim.CanStartSeason;
            };
            draw();
        }

        // ------------------------------------------------------------ double receipts
        void ShowBonus()
        {
            Open(Page.Bonus, HudSymbol.Bonus, "Gains ×2", "Recettes doublées", "30 MINUTES JOUÉES");
            var panel = Box(body, "bonus-panel");
            var clock = Box(panel, "bonus-countdown");
            Icon(clock, HudSymbol.Timer, 26);
            var time = Text(clock, "", "bonus-clock-large");
            var track = Box(panel, "duration-track");
            var fill = Box(track, "duration-fill");
            var quote = Sim.QuoteBoost();
            var buy = Buy("activer-bonus", "Activer", out var cost);
            zoneBuy = () => { if (host.Boost(quote)) nextDraw = 0; };
            draw = () =>
            {
                int left = (Sim.BoostTicksLeft + ParkSession.Hz - 1) / ParkSession.Hz;
                bool on = left > 0;
                Visible(clock, on);
                Visible(track, on);
                Visible(panel, on);
                Visible(buy, !on);
                time.text = Clock(left);
                fill.style.width = Length.Percent(100f * left / 1800);
                cost.text = Money(quote.Price);
                buy.Available = Sim.CanBoost(quote);
            };
            draw();
        }

        // ------------------------------------------------------------ settings
        internal void ShowSettings()
        {
            origin = Page.None;
            host.Deselect();
            Open(Page.Settings, HudSymbol.Settings, "Options", "Réglages", "PRÉFÉRENCES");
            Visible(hero, false);
            var rename = Button(body, "renommer", "option", "Renommer " + Sim.State.name, ShowName);
            Icon(rename.Face, HudSymbol.Tracks, 24);
            var pair = Box(rename.Face, "rename-pair");
            Text(pair, "Renommer le parc", "rename-caption");
            Text(pair, Sim.State.name, "rename-name");
            Icon(rename.Face, HudSymbol.Pencil, 23);
            Volume(true);
            Volume(false);
            var p = host.Preferences;
            Option(body, "mouvements", HudSymbol.Motion, "Mouvements réduits", () => Sim.State.reducedMotion, () => Sim.State.reducedMotion = !Sim.State.reducedMotion);
            Option(body, "texte-agrandi", HudSymbol.Type, "Texte agrandi", () => p.largeText, () => LargeText = p.largeText = !p.largeText);
            Option(body, "particules", HudSymbol.Sparkles, "Particules", () => p.particles, () => p.particles = !p.particles);
            Option(body, "illimite", HudSymbol.Coin, "Argent illimité", () => Sim.Unlimited, () => host.SwitchProfile());
            if (!host.Maximum) Option(body, "offres-carte", HudSymbol.Sparkles, "Offres sur la carte", () => !Sim.Wallet.quiet, Market.ToggleOffers);
            if (TycoonNotifications.Supported && !host.Maximum)
                Option(body, "rappels", HudSymbol.Timer, "Rappels à 18 h 30", () => TycoonNotifications.Enabled,
                    () => TycoonNotifications.SetEnabled(!TycoonNotifications.Enabled), updateWhileOpen: true);
            Option(body, "maximum", HudSymbol.Sparkles, "Tout au maximum", () => host.Maximum, () => host.ToggleMaximum());
            var issue = Text(body, "", "note");
            issue.AddToClassList("error");
            draw = () => { issue.text = host.SaveError; Visible(issue, !string.IsNullOrEmpty(host.SaveError)); };
            draw();
            if (!host.Maximum) Plain("sauver", HudSymbol.Book, "Sauvegarder la partie", () => host.Save(true));
            if (!host.Maximum) Plain("reinitialiser", HudSymbol.Back, "Réinitialiser la progression", ConfirmReset);
            Plain("revoir-aide", HudSymbol.Hand, "Revoir l’aide", () => { Sim.State.hintSeen = false; CloseSheet(); host.Recenter(); });
        }

        void Plain(string id, HudSymbol symbol, string label, Action action)
        {
            var b = Button(body, id, "secondary", label, action);
            Icon(b.Face, symbol, 22);
            Text(b.Face, label, "option-label");
        }

        void Option(VisualElement parent, string id, HudSymbol symbol, string label, Func<bool> read, Action toggle,
            bool updateWhileOpen = false)
        {
            Label state = null;
            void Sync() { bool on = read(); state.text = on ? "Oui" : "Non"; state.EnableInClassList("on", on); }
            var b = Button(parent, id, "option", label, () => { toggle(); host.KeepPreferences(); if (page == Page.Settings) Sync(); });
            Icon(b.Face, symbol, 23);
            Text(b.Face, label, "option-label");
            state = Text(b.Face, "", "switch");
            Sync();
            if (updateWhileOpen) b.schedule.Execute(Sync).Every(250);
        }

        void Volume(bool music)
        {
            var p = host.Preferences;
            var card = Box(body, "audio-card");
            string id = music ? "musique" : "sons", name = music ? "Musique" : "Effets sonores";
            HudControl up = null, down = null;
            Label number = null;
            VisualElement fill = null;
            int Percent() => Mathf.RoundToInt((music ? p.musicVolume : p.effectsVolume) * 100);
            void Move(int step)
            {
                if (step != 0) { float v = Mathf.Clamp(Percent() + 10 * step, 0, 100) / 100f; if (music) p.musicVolume = v; else p.effectsVolume = v; host.KeepPreferences(); }
                int percent = Percent();
                bool silent = !(music ? p.music : p.effects) || percent == 0;
                card.EnableInClassList("silent", silent);
                number.text = (silent ? "Coupé · " : "Volume  ") + percent + " %";
                fill.style.width = Length.Percent(percent);
                up.Available = percent < 100;
                down.Available = percent > 0;
            }
            Option(card, id, music ? HudSymbol.Music : HudSymbol.Audio, name, () => music ? p.music : p.effects, () => { if (music) p.music = !p.music; else p.effects = !p.effects; if (number != null) Move(0); });
            var line = Box(card, "volume-line");
            down = Button(line, "volume-" + id + "-moins", "volume-button", name + ", baisser", () => Move(-1));
            Icon(down.Face, HudSymbol.Minus, 21);
            var meter = Box(line, "volume-meter");
            number = Text(meter, "", "volume-number");
            fill = Box(Box(meter, "duration-track"), "duration-fill");
            up = Button(line, "volume-" + id + "-plus", "volume-button", name + ", augmenter", () => Move(1));
            Icon(up.Face, HudSymbol.Plus, 21);
            Move(0);
        }

        void ConfirmReset()
        {
            Open(Page.Reset, HudSymbol.Back, "Profil", "Repartir à zéro ?", Sim.Unlimited ? "ESSAI" : "PARTIE NORMALE");
            Text(body, "Pièces et améliorations perdues. Joyaux conservés.", "description");
            var cancel = Action("annuler-reset", "Annuler", ShowSettings, true);
            Action("confirmer-reset", "Réinitialiser", () => { if (page == Page.Reset) host.ResetProfile(); }, true).Face.Q<Label>().AddToClassList("error");
            cancel.Focus();
        }

        void ShowName()
        {
            Open(Page.Name, HudSymbol.Pencil, "Enseigne", "Renommer", "NOM DU PARC");
            var field = new TextField { name = "nom-parc", value = Sim.State.name, multiline = false, isDelayed = false, autoCorrection = false };
            field.AddToClassList("station-input");
            body.Add(field);
            var help = Text(body, "", "note");
            var line = Box(sheet, "name-actions");
            HudControl apply = null;
            void Submit()
            {
                if (page != Page.Name || !HudText.TryName(field.value, out string name, out _)) return;
                Sim.State.name = name;
                host.Save(false);
                field.Blur();
                Back();
            }
            void Check()
            {
                bool valid = HudText.TryName(field.value, out _, out string why);
                apply.Available = valid;
                help.text = valid ? $"1 à {HudText.NameLength} caractères" : why;
                help.EnableInClassList("error", !valid);
            }
            apply = Action("valider", "Valider", Submit, false, line);
            Action("annuler", "Annuler", Back, true, line);
            field.RegisterValueChangedCallback(_ => Check());
            field.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter) return;
                e.StopPropagation();
                Submit();
            }, TrickleDown.TrickleDown);
            field.schedule.Execute(() => { if (page == Page.Name) { field.Focus(); field.SelectAll(); } });
            Check();
            UpdateMargins();
        }
    }
}
