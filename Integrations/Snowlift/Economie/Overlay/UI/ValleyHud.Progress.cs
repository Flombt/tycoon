using System;
using UnityEngine;
using UnityEngine.UIElements;
using static Snowlift.HudText;

namespace Snowlift
{
    /// Le catalogue et le panneau des pistes consomment exactement la même offre.
    public readonly struct HudOfficeOffer
    {
        public readonly Facility Trail;
        public readonly string Name, Condition, Cost;
        public readonly bool Open, Purchased, Available, Insufficient, Locked;

        public static bool CanBuild(Facility f, int stage) =>
            f == Facility.Blue ? stage >= 16 : (f == Facility.Red || f == Facility.Black) && stage >= 18;

        public HudOfficeOffer(StationSimulation sim, Facility f, int stage)
        {
            if (f < Facility.Blue || f > Facility.Black) throw new ArgumentOutOfRangeException(nameof(f));
            Trail = f;
            Name = f == Facility.Blue ? "Poste des pisteurs" :
                f == Facility.Red ? "Télésiège orange" : "Cabine violette";
            Offer offer = sim.Offer(f);
            Purchased = offer.Level > 0;
            Open = sim.ActiveLevel(f) > 0;
            bool enabled = CanBuild(f, stage);
            Available = !Purchased && enabled && offer.CanBuy && !sim.Pending;
            Insufficient = !Purchased && enabled && offer.Reason == "Solde insuffisant";
            Locked = !Purchased && (!enabled || !offer.CanBuy);
            Cost = Open ? "Régler" : Purchased ? "Travaux" : Cents(offer.PriceCents);
            string link = Service(f);
            string seasonName = f == Facility.Blue ? "Saison 1" : "Saison 2";
            Condition = Open ? "Piste " + link + " ouverte" :
                Purchased ? link + " · En travaux" :
                Insufficient ? link :
                link + " · " + seasonName;
        }
    }

    // L’action proposée est calculée sur la partie active, y compris les objectifs
    // réalisés en avance. La seule décision financière reste celle de la fiche cible.
    internal readonly struct HudJournalGoal
    {
        internal enum Route { Service, Office, Trails, Season, Watch, Plaque }
        public readonly string Heading, Button, Advice;
        public readonly UpgradeAxis Axis;
        public readonly Route Destination;
        public readonly Facility Target;

        HudJournalGoal(string heading, string button, Route destination, Facility target = default,
            UpgradeAxis axis = UpgradeAxis.Primary, string advice = null)
        {
            Heading = heading;
            Button = button;
            Destination = destination;
            Target = target;
            Axis = axis;
            Advice = advice;
        }

        // Les relevés d'attente fluctuent à chaque embarquement. Laisser au
        // joueur huit secondes pour lire le conseil sans viser un bouton mobile.
        internal sealed class Recommendation
        {
            long until;
            HudJournalGoal pinned, pending;
            long since;
            internal HudJournalGoal Stable(StationSimulation game, HudJournalGoal fresh)
            {
                if (fresh.Advice == null) pending = default;
                else if (pending.Advice == null || pending.Target != fresh.Target || pending.Axis != fresh.Axis)
                {
                    pending = fresh;
                    since = game.Tick;
                }
                // Une brève pointe dans une file ne doit pas remplacer l'Office.
                // En ouvrant le carnet, présenter immédiatement l'état observé.
                if (pinned.Destination == Route.Office && pinned.Heading == fresh.Heading &&
                    fresh.Advice != null && game.Tick - since < 3 * Balance.Hz / 2)
                    return pinned;

                if (pinned.Advice != null && until > game.Tick)
                {
                    if (fresh.Target == pinned.Target && fresh.Axis == pinned.Axis &&
                        fresh.Advice != null) return pinned = fresh;

                    var budget = new HudInvestment(game);
                    var current = game.Offer(pinned.Target,pinned.Axis);
                    // Le chantier vient d'être financé, la fiche a changé ou la
                    // dépense retarderait directement l'objectif. Rendre la main.
                    if (budget.Visible && !game.Pending && current.CanBuy &&
                        (budget.FirstChoice || budget.Next.MissingCents >= current.PriceCents &&
                        (!budget.Compare || budget.Alternative.MissingCents >= current.PriceCents)))
                    {
                        string note = HudInvestment.OfferText(game,current);
                        return new HudJournalGoal(pinned.Heading, pinned.Button, Route.Service,
                            pinned.Target, pinned.Axis, "Attente récente  ·  " + note);
                    }
                }
                pinned = fresh;
                until = game.Tick + 8 * Balance.Hz;
                return fresh;
            }
        }

        public static HudJournalGoal Next(StationSimulation sim, int stage, bool canFollow, bool canShowPlaque)
        {
            if (!sim.FirstSale)
                return new HudJournalGoal("Observer la première vente", "Voir les guichets", Route.Service, Facility.Tickets);
            if (stage >= 20)
            {
                var plan = new HudInvestment(sim);
                if (plan.Suggest(sim,out var option,out string reason))
                {
                    string button = option.Facility switch
                    {
                        Facility.Parking => "Voir le parking",
                        Facility.Rental => "Voir le chalet",
                        Facility.Tickets => "Voir les guichets",
                        _ => option.Axis == UpgradeAxis.Primary ? "Voir les sièges" : "Voir la vitesse"
                    };
                    string aim = plan.FirstChoice ? "Améliorer un service" :
                        plan.Compare ? "Ouvrir la Rouge ou la Noire" : "Ouvrir la " + HudInvestment.Name(plan.Next.Facility);
                    return new HudJournalGoal(aim, button, Route.Service, option.Facility, option.Axis,
                        reason + "  ·  " + HudInvestment.OfferText(sim, option));
                }
            }
            if (!sim.Upgraded)
                return new HudJournalGoal("Améliorer un service", "Voir les guichets", Route.Service, Facility.Tickets);
            if (stage < 16)
                return new HudJournalGoal("Observer la fréquentation", "Voir le parking", Route.Service, Facility.Parking);

            HudJournalGoal Work(string goal) => new HudJournalGoal(goal, "Voir les chantiers", Route.Office);
            if (sim.Level(Facility.Blue) == 0) return Work("Ouvrir la Bleue");
            if (sim.ActiveLevel(Facility.Blue) == 0) return Work("Bleue en travaux");

            HudJournalGoal Observe(string goal, int trail)
            {
                var target = Facility.Blue + trail - 1;
                bool watch = canFollow && new TrailTraffic(sim, trail).Leader > 0;
                return new HudJournalGoal(goal, (watch ? "Suivre sur " : "Voir ") + Trail(trail),
                    watch ? Route.Watch : Route.Service, target);
            }

            if (sim.Season == 1)
            {
                if (sim.Offer(Facility.Season).CanBuy)
                    return stage >= 19
                        ? new HudJournalGoal("Objectifs de saison atteints", "Ouvrir la haute vallée", Route.Season)
                        : new HudJournalGoal("Objectifs de saison atteints", "Voir les pistes", Route.Trails);
                if (sim.Families < 3)
                {
                    // La vitesse, le tarif, le stock et l’arrêt de bus comptent aussi.
                    if (sim.Improved(Facility.Tickets) == 0)
                        return new HudJournalGoal("Améliorer les guichets", "Voir les guichets", Route.Service, Facility.Tickets);
                    if (sim.Improved(Facility.Parking) == 0)
                        return new HudJournalGoal("Améliorer le parking", "Voir le parking", Route.Service, Facility.Parking);
                    if (sim.Improved(Facility.Rental) == 0)
                        return new HudJournalGoal("Améliorer la location", "Voir le chalet", Route.Service, Facility.Rental);
                    return new HudJournalGoal("Améliorer le télésiège", "Voir les Mélèzes", Route.Service, Facility.Turquoise);
                }
                return sim.SeasonRuns(1) < 8 ? Observe("8 descentes sur la Bleue", 1) :
                    new HudJournalGoal("50 descentes cette saison", "Voir les pistes", Route.Trails);
            }

            bool red = sim.Level(Facility.Red) > 0, black = sim.Level(Facility.Black) > 0;
            if (!red || !black) return Work(!red && !black ? "Ouvrir la Rouge ou la Noire" :
                red ? "Ouvrir la Noire" : "Ouvrir la Rouge");
            if (sim.ActiveLevel(Facility.Red) == 0 || sim.ActiveLevel(Facility.Black) == 0)
                return Work("Ouverture des pistes");
            if (sim.Complete)
                return new HudJournalGoal("Domaine complet", canShowPlaque ? "Voir la plaque au chalet" : "Continuer", Route.Plaque);
            // Après le prestige, les descentes de la première saison restent acquises.
            int next = sim.Runs(1) < 10 ? 1 : sim.Runs(2) < 10 ? 2 : 3;
            return Observe("10 descentes par piste payante", next);
        }
    }

    public sealed partial class ValleyHud
    {
        struct Recent
        {
            public bool bonus;
            public Facility service;
            public int level, unit;
            public UpgradeAxis axis;
            public long amount;
        }
        // Un historique de session borné pour chaque profil, indépendamment du nombre de crans.
        readonly Recent[] recent = new Recent[3];
        readonly string[] lastSale = new string[3];
        bool MaximumMode => host is StationEntrance station && station.MaximumMode;
        int Profile => MaximumMode ? 2 : sim.Unlimited ? 1 : 0;
        Facility? trailToReveal;
        public event Action<Facility> TrailPaid;
        public event Action TrailsRequested;
        public event Action OfficeRequested;
        public event Action PlaqueRequested;
        public event Action<int> VisitorRequested;

        void WatchTrail(int trail)
        {
            if ((page != Page.Trails && page != Page.Journal) || sim != host.Simulation ||
                !sim.RouteOpen(trail) || VisitorRequested == null) return;
            var traffic=new TrailTraffic(sim,trail);
            if(traffic.Leader<=0) return;
            Close();
            VisitorRequested.Invoke(traffic.Leader);
        }

        void OnEvent(StationEvent e)
        {
            minute.Record(e);
            switch (e.Kind)
            {
                case StationEventKind.Arrived:
                case StationEventKind.Boarded:
                case StationEventKind.Ticket:
                case StationEventKind.LessonPaid:
                case StationEventKind.Meal:
                case StationEventKind.Rental:
                case StationEventKind.Descent:
                    if (e.AmountCents <= 0) return;
                    if (now - receiptAt >= .35) receiptAt = now;
                    string kind = e.Kind switch
                    {
                        StationEventKind.Arrived => "Parking", StationEventKind.Boarded => "Montée",
                        StationEventKind.LessonPaid => "Cours", StationEventKind.Meal => "Repas", StationEventKind.Ticket => "Forfait", StationEventKind.Rental => "Location",
                        _ => "Descente"
                    };
                    lastSale[Profile] = kind + "  +" + Cents(e.AmountCents);
                    break;
                case StationEventKind.Bought:
                    recent[Profile] = new Recent { service = e.Facility, level = e.Level, amount = -e.AmountCents,
                        axis = e.Axis, unit = e.Unit };
                    if (HudGesture.IsContinuous(e.Facility, e.Axis) && Selected == e.Facility &&
                        SelectedAxis == e.Axis && SelectedUnit == e.Unit && !gesture.Repeating) AnnounceLevel();
                    if (e.Axis == UpgradeAxis.Primary && e.Facility >= Facility.Blue && e.Facility <= Facility.Black &&
                        (page == Page.Trails || page == Page.Office))
                    {
                        if (host.FollowId <= 0 && !host.ReducedMotion && TrailPaid != null)
                        {
                            Close();
                            TrailPaid.Invoke(e.Facility);
                        }
                        trailToReveal = e.Facility;
                    }
                    break;
                case StationEventKind.Replaced:
                    // Le siège vide vient effectivement de changer de gabarit à la gare.
                    if (Selected != e.Facility) return;
                    break;
                case StationEventKind.Refused:
                    if (!string.IsNullOrEmpty(sim.LastReason)) ShowMessage(sim.LastReason);
                    break;
                case StationEventKind.Opened:
                    if (trailToReveal == e.Facility)
                    {
                        trailToReveal = null;
                        if (page == Page.Trails || page == Page.Office) Close();
                        if (!IsOpen && host.FollowId <= 0) ShowMessage("Piste " + Service(e.Facility) + " ouverte");
                    }
                    break;
                case StationEventKind.Season:
                    recent[Profile] = default;
                    lastSale[Profile] = null;
                    break;
                default: return;
            }
            dirty = true;
        }

        bool Choose(Facility f)
        {
            if (host.Simulation != sim || sim.Season != season || !gesture.Begin(f, now))
                return false;
            dirty = true;
            return gesture.End(true);
        }

        // Les services repartent à zéro à la saison suivante, pas le tutoriel.
        bool BeforeFirstUpgrade => sim.Season == 1 && !sim.Upgraded;

        public bool OfficeHasOffer
        {
            get
            {
                // La pastille et sa zone tactile attendent le premier achat.
                if (BeforeFirstUpgrade || sim.Pending) return false;
                for (int i = 0; i < 3; i++)
                {
                    Facility f = Facility.Blue + i;
                    if (HudOfficeOffer.CanBuild(f, host.Stage) && sim.Offer(f).CanBuy) return true;
                }
                return false;
            }
        }

        public bool ChooseConstruction(Facility f)
        {
            if ((page != Page.Office && page != Page.Trails) ||
                !HudOfficeOffer.CanBuild(f, host.Stage) || sim != host.Simulation) return false;
            var offer = new HudOfficeOffer(sim, f, host.Stage);
            if (offer.Open)
            {
                ShowService(f);
                host.FocusFacility(f);
                return true;
            }
            if (!offer.Available || !Choose(f)) return false;
            // Une deuxième touche peut tomber avant le pas de simulation.
            // Rendre les autres actions indisponibles dès l'envoi du devis.
            draw?.Invoke();
            return true;
        }

        void ActivityLinks()
        {
            void Link(Facility f)
            {
                if(f==Facility.Pool ? sim.Season<StationSimulation.PoolSeason : f!=Facility.Sorbiers && !sim.ActivityUnlocked(f))return;
                var entry=Button(body,"loisirs-"+f,"secondary",Service(f),()=>
                {
                    ShowService(f);
                    host.FocusFacility(f);
                });
                Icon(entry.Face,f==Facility.Pool?HudSymbol.Pool:f==Facility.Sorbiers?HudSymbol.RedCabin:HudSymbol.Tracks,23);
                var text=Text(entry.Face,"","option-label");
                draw+=()=>text.text=Service(f)+" · "+(!sim.ActivityUnlocked(f)?f==Facility.Pool?sim.Offer(f).Reason:"Ouvrir la Rouge":sim.Level(f)==0 ?
                    (sim.Unlimited?"Gratuit":Cents(sim.Offer(f).PriceCents)+" pièces") : "Niv. "+(f==Facility.Lessons?sim.Lessons.Chalet:sim.Level(f)));
            }
            Link(Facility.Luge);
            Link(Facility.Lessons);
            Link(Facility.Snowpark);
            Link(Facility.Sorbiers);
            foreach(var ride in SurfaceLine.Types)Link(ride);
            Link(Facility.Pool);
        }

        public void ShowOffice()=>ShowOffice(0);
        public void ShowOffice(int priority)
        {
            if (host.FollowId > 0) host.StopFollowing();
            Open(Page.Office, HudSymbol.Office, "CHANTIERS   /   SAISON " + sim.Season, "Office du tourisme");
            sheet.AddToClassList("office");
            if(priority>=1 && priority<=3)AddTrailRow(priority,true);
            for (int i = 1; i <= 3; i++) if(i!=priority)AddTrailRow(i, true);
            ActivityLinks();
            draw();
        }

        static string GroomingStatus(Snowpack snow, int trail) => !snow.Working ? "Fermeture · En attente" :
            snow.HeadingOut ? "Départ du hangar" : snow.HeadingHome ? "Retour au hangar" :
            "Damage · " + (snow.Pass + 1) + " / " + snow.Passes + " · " + (int)(100 * snow.Progress(trail)) + " %";

        public void ShowTrails()
        {
            if (host.Stage < 16) return;
            Open(Page.Trails, HudSymbol.Tracks, "DOMAINE   /   SAISON " + sim.Season, "Pistes");
            for (int i = 1; i <= 3; i++) AddTrailRow(i, false);
            ActivityLinks();
            var school = Button(body, "piste-0", "secondary", "Régler la piste École",
                () => { ShowService(Facility.School); host.FocusFacility(Facility.School); });
            Icon(school.Face, HudSymbol.School, 22);
            var status = Text(school.Face, "", "option-label");
            draw += () => status.text = "École · " + (sim.Snow(0).Closed ? GroomingStatus(sim.Snow(0), 0) : "Accès gratuit");
            draw();
            TrailsRequested?.Invoke();
        }

        void AddTrailRow(int trail, bool office)
        {
            Facility f = Facility.Blue + trail - 1;
            var row = Box(body, "trail");
            var symbol = office ? (trail == 1 ? HudSymbol.Rescue : trail == 2 ? HudSymbol.Orange : HudSymbol.Cabin) :
                (trail == 1 ? HudSymbol.Blue : trail == 2 ? HudSymbol.Red : HudSymbol.Black);
            var mark = Box(row, "axis-art");
            mark.AddToClassList("tint-" + (trail == 1 ? 0 : trail == 2 ? 2 : 3));
            Icon(mark, symbol, office ? 33 : 28);
            var caption = Box(row, "trail-caption");
            var name = Text(caption, "", "trail-name");
            var condition = Text(caption, "", "trail-condition");
            HudControl watch=null;
            if(!office)
            {
                watch=Button(row,"suivre-piste-"+trail,"watch-trail","Suivre un visiteur sur "+Trail(trail),()=>WatchTrail(trail));
                Text(watch.Face,"Suivre","watch-label");
            }
            var purchase = Button(row, (office ? "office-" : "piste-") + trail, "open-trail", "",
                () => ChooseConstruction(f));
            var action = Text(purchase.Face, "", "trail-action");
            var price = Box(purchase.Face, "trail-price");
            var padlock = Icon(price, HudSymbol.Lock, 15);
            var coin = Icon(price, HudSymbol.Coin, 18);
            var value = Text(price, "", "cost");
            draw += () =>
            {
                var offer = new HudOfficeOffer(sim, f, host.Stage);
                purchase.Available = !sim.Pending && (offer.Open || offer.Available);
                purchase.EnableInClassList("opened", offer.Open);
                purchase.EnableInClassList("locked-trail", offer.Locked);
                Visible(padlock, offer.Locked && !offer.Insufficient);
                Visible(coin, !offer.Purchased);
                Visible(action, !offer.Purchased);
                action.text = office && trail==1 ? "Construire" : "Ouvrir";
                name.text = office ? offer.Name : Service(f);
                value.text = offer.Cost;
                string route = office ? Service(f) + " · " : "";
                condition.text = offer.Open ? (office ? offer.Condition :
                    Wallet(sim.Runs(trail)) + (sim.Runs(trail) == 1 ? " descente" : " descentes")) :
                    offer.Purchased ? route + "Ouverture dans " + ConstructionTime(sim.Remaining(f)) :
                    offer.Insufficient ? (office ? offer.Condition : "") :
                    !HudOfficeOffer.CanBuild(f, host.Stage) && (trail == 1 || sim.Season >= 2) ?
                        route + "À venir" :
                    offer.Locked ? route + (sim.Season < 2 && trail > 1 ? "Saison 2" : sim.Offer(f).Reason) :
                    office ? offer.Condition : "+" + Cents(sim.FareCents(f)) + " par descente";
                if(watch!=null)
                {
                    Visible(watch,offer.Open);
                    row.EnableInClassList("trail-live",offer.Open);
                    var traffic=offer.Open?new TrailTraffic(sim,trail):default;
                    watch.Available=!sim.Pending && traffic.Leader>0;
                    if(traffic.Count>0) condition.text=traffic.Count+" en route";
                    else if(offer.Open && sim.Runs(trail)==0)condition.text="En attente";
                }
                if (offer.Open && sim.Snow(trail).Closed)
                    condition.text = GroomingStatus(sim.Snow(trail), trail);
                condition.EnableInClassList("error", false);
                purchase.tooltip = (offer.Open ? "Régler " : "Ouvrir ") + Trail(trail) +
                    (offer.Purchased ? "" : ", " + value.text + " pièces") +
                    (condition.text.Length == 0 ? "" : ", " + condition.text);
            };
        }

        // Les trois lignes gardent leur place et leur pictogramme quand le compteur
        // change. La coche complète le contraste de couleur pour les objectifs atteints.
        Action<int> JournalCounter(VisualElement card, int index, HudSymbol symbol, string label, int limit)
        {
            var row = Box(card, "journal-line");
            var art = Box(row, "metric-mark");
            art.AddToClassList("tint-" + (index == 1 ? 0 : index));
            Icon(art, symbol, 21);
            Text(row, label, "journal-key");
            var result = Box(row, "journal-result");
            var check = Icon(result, HudSymbol.Check, 16);
            var count = Text(result, "", "journal-count");
            count.name = "carnet-critere-" + index;
            int previous = -1;
            return value =>
            {
                value = Math.Min(value, limit);
                if (previous == value) return;
                previous = value;
                count.text = value + " / " + limit;
                Visible(check, value >= limit);
                result.EnableInClassList("achieved", value >= limit);
            };
        }

        Action JournalCounters()
        {
            if (host.Stage < 16)
            {
                var parking = Text(body, "", "lines");
                return () => parking.text = host.Stage == 15 ?
                    $"Parking  {sim.Occupied} / {sim.Capacity}" + (sim.BusStopReady ?
                        $"\nBus  ·  Arrivées  {sim.BusArrived}  ·  Départs  {sim.BusDeparted}" : "") :
                    $"Parking  {sim.Occupied} / {sim.Capacity}  ·  En file aux guichets  {sim.Waiting}";
            }
            var card = Box(body, "journal-card");
            if (sim.Season == 1)
            {
                var total = JournalCounter(card, 1, HudSymbol.Tracks, "Descentes", 50);
                var blue = JournalCounter(card, 2, HudSymbol.Blue, "Dont sur la Bleue", 8);
                var services = JournalCounter(card, 3, HudSymbol.Plus, "Services améliorés", 3);
                return () =>
                {
                    total(sim.Descents);
                    blue(sim.SeasonRuns(1));
                    services(sim.Families);
                };
            }
            var first = JournalCounter(card, 1, HudSymbol.Blue, "Bleue", 10);
            var second = JournalCounter(card, 2, HudSymbol.Red, "Rouge", 10);
            var third = JournalCounter(card, 3, HudSymbol.Black, "Noire", 10);
            var hint = Text(card, "", "journal-tip");
            return () =>
            {
                first(sim.Runs(1));
                second(sim.Runs(2));
                third(sim.Runs(3));
                hint.text = sim.Complete ? "Ta plaque est au chalet. La station reste ouverte." :
                    "10 descentes sur chaque piste payante, toutes saisons confondues.";
            };
        }

        void JournalOffice()
        {
            if (page != Page.Journal || sim != host.Simulation || season != sim.Season) return;
            if (OfficeRequested != null) OfficeRequested.Invoke();
            else ShowOffice();
        }

        void Locate(HudJournalGoal goal)
        {
            if (page != Page.Journal || sim != host.Simulation || season != sim.Season) return;
            switch (goal.Destination)
            {
                case HudJournalGoal.Route.Office: JournalOffice(); return;
                case HudJournalGoal.Route.Trails: ShowTrails(); return;
                case HudJournalGoal.Route.Season: ShowSeason(); return;
                case HudJournalGoal.Route.Plaque:
                    Close();
                    PlaqueRequested?.Invoke();
                    return;
                case HudJournalGoal.Route.Watch:
                    WatchTrail(1 + (int)goal.Target - (int)Facility.Blue);
                    if (page != Page.Journal) return;
                    // Le dernier skieur peut avoir terminé depuis l’affichage du bouton.
                    break;
            }
            ShowService(goal.Target);
            if (Selected == goal.Target)
            {
                if (goal.Advice != null) SelectAxis(goal.Axis);
                host.FocusFacility(goal.Target);
            }
        }

        public void ShowJournal()
        {
            if (host.Stage < 14) return;
            Open(Page.Journal, HudSymbol.Book, "SAISON " + sim.Season, "Carnet");
            sheet.AddToClassList("journal-home");
            Label goal = Text(body, "", "goal");
            goal.name = "carnet-objectif";
            var budget = host.Stage >= 20 ? JournalBudget() : null;
            var counters = JournalCounters();
            var shortcuts = Box(body, "journal-shortcuts");
            HudControl office = null;
            if (host.Stage >= 16)
            {
                office = Button(shortcuts, "carnet-office", "secondary", "Chantiers à l’office du tourisme", JournalOffice);
                Icon(office.Face, HudSymbol.Office, 27);
                Text(office.Face, " Office", "action-copy");
            }
            if (host.Stage >= 15)
            {
                var line = Button(shortcuts, "carnet-bus", "secondary", "Parking, arrêt de bus", () =>
                {
                    ShowBusStop();
                    if (BusStopOpen) host.FocusFacility(Facility.Parking);
                });
                Icon(line.Face, HudSymbol.Shuttle, 28);
                Text(line.Face, " Arrêt de bus", "action-copy");
            }
            var stats = Button(body, "carnet-statistiques", "secondary", "Statistiques", ShowStatistics);
            Icon(stats.Face, HudSymbol.Statistics, 26);
            Text(stats.Face, "  Statistiques", "action-copy");
            HudJournalGoal next = default;
            var suggestion = host.Stage >= 20 ? new HudJournalGoal.Recommendation() : null;
            var locate = Button(sheet, "localiser", "buy", "", () => Locate(next));
            var caption = Text(locate.Face, "", "action-copy");
            var advice = host.Stage >= 20 ? Text(locate.Face, "", "budget-tip") : null;
            if (advice != null) advice.name = "conseil-service";

            draw = () =>
            {
                if (!locate.HasInput)
                {
                    var current = HudJournalGoal.Next(sim, host.Stage, VisitorRequested != null, PlaqueRequested != null);
                    next = suggestion?.Stable(sim, current) ?? current;
                }
                budget?.Invoke();
                if (advice != null)
                {
                    locate.EnableInClassList("funding-action", !sim.Unlimited && new HudInvestment(sim).Visible);
                    Visible(advice, next.Advice != null);
                    advice.text = next.Advice ?? "";
                }
                goal.text = next.Heading;
                caption.text = locate.tooltip = next.Button;
                if (office != null) Visible(office, host.Stage >= 20 || next.Destination != HudJournalGoal.Route.Office);
                counters();
            };
            draw();
        }

        void ShowStatistics()
        {
            if (page != Page.Journal || sim != host.Simulation || season != sim.Season) return;
            Open(Page.Statistics, HudSymbol.Statistics, "SAISON " + sim.Season, "Statistiques");
            Label queues = host.Stage >= 15 ? Text(body, "", "description") : null;
            if (queues != null) queues.name = "files-actuelles";
            Label activity = Text(body, "", "description");
            Label totals = Text(body, "", "lines");
            Label lifetime = sim.Season > 1 ? Text(body, "", "lines") : null;
            if (lifetime != null) lifetime.name = "carnet-a-vie";
            Label operations = Text(body, "", "lines");
            ActionButton("retour-carnet", "Retour", ShowJournal, true);
            draw = () =>
            {
                if (queues != null) queues.text = new HudWaitingLine(sim).Caption;
                if (lifetime != null) lifetime.text = "Descentes à vie\nÉcole  " + Coins(sim.Runs(0)) +
                    "  ·  Bleue  " + Coins(sim.Runs(1)) + "\nRouge  " + Coins(sim.Runs(2)) + "  ·  Noire  " + Coins(sim.Runs(3));
                activity.text = $"Forfaits {sim.Admitted}  ·  Locations {sim.Rentals}  ·  Descentes {sim.Descents}";
                totals.text = "Recettes  " + Cents(sim.EarnedCents) + " pièces\n" +
                    "Rythme récent  " + HudText.Decimal(sim.IncomePerMinute) + " pièces/min";
                Recent purchase = recent[Profile];
                string receipt = !string.IsNullOrEmpty(lastSale[Profile]) ? "Dernière vente  ·  " + lastSale[Profile] : "";
                string debit = purchase.bonus ? "Bonus ×2  ·  " + StationSimulation.BonusMinutes + " min  −" + Cents(purchase.amount) :
                    purchase.level <= 0 ? "" : "Achat  ·  " + Service(purchase.service) +
                    (purchase.service == Facility.Tickets && purchase.axis != UpgradeAxis.Primary ?
                        " " + HudServiceInfo.GateNumber(purchase.unit) : "") +
                    (purchase.axis != UpgradeAxis.Primary ? " · " + HudServiceInfo.AxisName(purchase.service, purchase.axis) : "") +
                    (purchase.service < Facility.Blue || purchase.axis != UpgradeAxis.Primary ? " niv. " + purchase.level : "") +
                    (sim.Unlimited ? "" : "  −" + Cents(purchase.amount));
                operations.text = receipt + (receipt != "" && debit != "" ? "\n" : "") + debit;
                Visible(operations, operations.text.Length > 0);
            };
            draw();
        }

        void ShowSeason()
        {
            if (host.Stage < 19 || sim != host.Simulation || sim.Season != 1 || sim.Pending ||
                !sim.Offer(Facility.Season).CanBuy) return;
            Open(Page.Season, HudSymbol.Peaks, "SAISON 2  ·  PASSAGE DÉFINITIF", "Haute vallée");
            var summary = Box(hero, "season-summary");
            summary.name = "saison-resume";
            Text(summary, "Recettes ×1,5 · Sans frais", "season-profit");
            void Fact(HudSymbol symbol, int tint, string heading, string copy)
            {
                var line = Box(summary, "season-fact");
                var badge = Box(line, "metric-mark");
                badge.AddToClassList("tint-" + tint);
                Icon(badge, symbol, 19);
                var labels = Box(line, "season-labels");
                Text(labels, heading, "season-heading");
                Text(labels, copy, "season-copy");
            }
            Fact(HudSymbol.Check, 1, "Tu gardes", "Tes pistes et ton carnet");
            Fact(HudSymbol.Back, 2, "Repart à zéro", sim.Unlimited ? "Tes bâtiments" : "Tes pièces et tes bâtiments");
            var bonusLeft = Text(summary, "", "season-bonus");
            bonusLeft.name = "saison-bonus";
            HudControl accept = null;
            accept = ActionButton("confirmer-saison", "Ouvrir la haute vallée", () =>
            {
                if (Choose(Facility.Season)) accept.Available = false;
            });
            ActionButton("garder-saison", "Garder cette saison", ShowJournal, true);
            draw = () =>
            {
                int seconds = HudBonus.Seconds(sim.BonusTicksLeft);
                Visible(bonusLeft, seconds > 0);
                bonusLeft.text = seconds > 0 ? "Bonus ×2 conservé · " + HudBonus.Clock(seconds) : "";
                accept.Available = !sim.Pending && sim.Offer(Facility.Season).CanBuy;
            };
            draw();
        }
    }
}
