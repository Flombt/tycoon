using System;
using static Snowlift.HudText;

namespace Snowlift
{
    /// Toutes les lignes de la fiche sont issues d'une seule offre. Un poste physique
    /// de guichet et son numéro visible ne sont pas interchangeables.
    public readonly struct HudServiceInfo
    {
        public readonly string Name, Capacity, Heading, Observation, ServiceTime, Offer, Count;
        public readonly string Action, Cost, Footnote, OfferLabel, FutureRate;
        public readonly bool Available, Insufficient, Continuous;
        public bool Monetary => Axis == UpgradeAxis.Fare || Axis == UpgradeAxis.Bumps || Axis == UpgradeAxis.Slalom;
        public readonly int Level, Unit;
        public readonly UpgradeAxis Axis;
        public readonly float Fraction;

        public static int AxisCount(Facility f) => SurfaceLine.Is(f) ? 2 : f==Facility.Pool ? PoolState.Axes.Length : f==Facility.Sorbiers ? SorbiersLine.Axes.Length : f == Facility.Snowpark ? 6 : f == Facility.Luge ? 5 : f == Facility.Rental ? 4 : 3;

        public static UpgradeAxis AxisAt(Facility f, int index) => f==Facility.Pool ? PoolState.Axes[index] : f==Facility.Lessons ? LessonState.Axes[index] : f==Facility.Sorbiers ? SorbiersLine.Axes[index] : Balance.IsActivity(f) ? ActivityState.Axes[index] : f == Facility.Rental && index == 3
            ? UpgradeAxis.Stock : Balance.IsTrail(f)
            ? index == 0 ? UpgradeAxis.Fare : index == 1 ? UpgradeAxis.Bumps : index == 2 ? UpgradeAxis.Slalom :
                index == 3 ? UpgradeAxis.GroomSpeed : UpgradeAxis.GroomWidth
            : index == 0 ? UpgradeAxis.Primary : index == 1 ? UpgradeAxis.Speed : UpgradeAxis.Fare;

        public static string AxisName(Facility f, UpgradeAxis axis) => axis switch
        {
            UpgradeAxis.Primary when SurfaceLine.Is(f) => Service(f),
            UpgradeAxis.Line when SurfaceLine.Is(f) => "File d’attente",
            UpgradeAxis.Primary when f==Facility.Pool => "Bâtiment",
            UpgradeAxis.PoolPlaces => "Places dans l’eau", UpgradeAxis.PoolTime => "Temps de bain", UpgradeAxis.PoolHeat => "Eau chaude",
            UpgradeAxis.PoolDesks => "Caisses", UpgradeAxis.PoolQueue => "File d’attente",
            UpgradeAxis.Primary when f==Facility.Lessons => "Tarif du cours",
            UpgradeAxis.Coaches => "Moniteurs", UpgradeAxis.Pupils => "Élèves par cours",
            UpgradeAxis.CabinSize=>"Cabines", UpgradeAxis.CabinCount=>"Nombre", UpgradeAxis.CableSpeed=>"Câble",
            UpgradeAxis.CabinQueue=>"File d’attente", UpgradeAxis.Gates=>"Portillons", UpgradeAxis.CabinFare=>"Billet", UpgradeAxis.Terminals=>"Gares",
            UpgradeAxis.Speed => "Vitesse",
            UpgradeAxis.Fare => Balance.IsTrail(f) ? "Gains" : "Tarif",
            UpgradeAxis.Bumps => "Bosses",
            UpgradeAxis.GroomSpeed => "Vitesse",
            UpgradeAxis.GroomWidth => "Largeur",
            UpgradeAxis.Slalom => "Slalom",
            UpgradeAxis.Stock => "Stock",
            UpgradeAxis.Stands => "Gradins",
            UpgradeAxis.BusStop => "Arrêt de bus",
            UpgradeAxis.SchoolBus => "Car scolaire",
            UpgradeAxis.Shuttle => "Navette",
            UpgradeAxis.BusRate => "Rythme des bus",
            _ => f == Facility.Tickets || f == Facility.Rental ? "Postes" : "Places"
        };

        public static int GateNumber(int physical)
        {
            return (uint)physical < StationLayout.GateCount ? StationLayout.GateOrdinal(physical) + 1 : 0;
        }

        static string Queue(int waiting, bool compact = false)
        {
            if (waiting == 0) return "Aucune attente";
            if (waiting == 1) return "1 visiteur attend";
            if (waiting >= 10) return waiting + " en attente";
            return waiting + (compact ? " visiteurs en file" : " visiteurs attendent");
        }

        static string TicketWait(StationSimulation sim, int gate)
        {
            string price = "Tarif " + Cents(sim.FareCents(Facility.Tickets, gate)) + " pièces";
            return sim.Admitted == 0 ? price :
                price + " · Attente moy. " + HudText.Decimal(sim.MeanWait(sim.TicketQueue(gate))) + " s";
        }

        static string Conditions(StationSimulation sim, Facility f, int gate)
        {
            if (f == Facility.Restaurant) return sim.ReservedMeals + " / " + sim.RestaurantSeats + " places";
            if (f == Facility.Parking) return sim.FreeSpaces + " / " + sim.Capacity + " libres";
            if (f == Facility.Tickets) return "Guichet " + GateNumber(gate) + " · " + sim.TicketWaiting(gate) + " en file";
            if (f == Facility.Rental) return sim.RentalWaiting + " en file";
            if (Balance.IsLift(f)) return sim.LiftWaiting((int)f - (int)Facility.Turquoise) + " en file";
            int runs = sim.Runs(f == Facility.School ? 0 : (int)f - (int)Facility.Blue + 1);
            return Wallet(runs) + (runs == 1 ? " descente" : " descentes");
        }

        static string Basis(Facility f) => f switch
        {
            Facility.Parking => "Par voiture",
            Facility.Tickets => "Par forfait",
            Facility.Restaurant => "Par repas", Facility.Rental => "Par location",
            Facility.Turquoise or Facility.Orange or Facility.Violet => "Par voyageur",
            _ => "À l’arrivée"
        };

        internal static string SeatGoal(int level)
        {
            if (level >= Balance.UpgradeLimit) return "Express · " + Balance.Seats(0, level) + " places";
            if (level >= 300) return "Express au niv. 400";
            int goal = (level / 100 + 1) * 100;
            int price = Balance.StepCostCents(Facility.Turquoise, UpgradeAxis.Primary, goal - 1);
            return Balance.Seats(0, goal) + " places au niv. " + goal +
                "\nGros palier : " + Cents(price) + " pièces";
        }

        public HudServiceInfo(StationSimulation sim, Facility f)
            : this(sim, f, AxisAt(f, 0), f == Facility.Tickets ? StationLayout.GateIndex(0) : 0) { }

        public HudServiceInfo(StationSimulation sim, Facility f, UpgradeAxis axis, int physicalGate = 0)
        {
            Axis = axis;
            int gate = f == Facility.Tickets && sim.GateBuilt(physicalGate)
                ? physicalGate : StationLayout.GateIndex(0);
            Unit = f == Facility.Tickets && axis != UpgradeAxis.Primary ? gate : 0;
            Offer offer = sim.Offer(f, axis, Unit);
            Level = offer.Level;
            int level = Level, active = sim.ActiveLevel(f, axis, Unit), next = offer.Target;
            int maximum = Balance.MaxLevel(f, axis);
            bool building = level > active, done = !building && level == maximum;
            Continuous = HudGesture.IsContinuous(f, axis);
            Available = offer.CanBuy;
            Insufficient = offer.MissingCents > 0 && offer.Reason == "Solde insuffisant";
            Name = Service(f);
            string category = f switch
            {
                Facility.Restaurant => "TERRASSE", Facility.Tickets => "FORFAITS", Facility.Rental => "CHALET", Facility.Parking => "ACCÈS",
                Facility.Turquoise => "TÉLÉSIÈGE", Facility.Orange => "TÉLÉSIÈGE",
                Facility.Violet => "TÉLÉCABINE", _ => "PISTE"
            };
            Heading = category + "  ·  NIV. " + active + (Continuous ? "" : " SUR " + maximum);
            Capacity = f == Facility.Tickets ? sim.GateCount + (sim.GateCount == 1 ? " ouvert" : " ouverts") :
                f == Facility.Rental ? "· " + sim.RentalCount + (sim.RentalCount == 1 ? " poste" : " postes") : "";
            string observation = "", time = "", detail = "", action = "", footer = "", rate = "";
            string phase = done ? "En service" : "Après travaux";
            int lift = (int)f - (int)Facility.Turquoise;
            int target = building || done ? level : next;
            if (Balance.IsGrooming(axis))
            {
                string unit = axis == UpgradeAxis.GroomSpeed ? " m/s" : " m";
                observation = "Dameuse · " + AxisName(f, axis);
                time = HudText.Decimal((float)sim.Effect(f, axis, 0, active)) + unit;
                detail = HudText.Decimal((float)sim.Effect(f, axis, 0, target)) + unit;
                rate = axis == UpgradeAxis.GroomSpeed ? "Vitesse de damage" : "Aller-retour";
                phase = done ? "Maximum" : "Après achat";
                action = "Améliorer";
                footer = "Entretien après " + Snowpack.Limit + " descentes";
            }
            else if (!Continuous)
            {
                switch (f)
                {
                    case Facility.Tickets:
                        int waiting = sim.TicketWaiting(gate);
                        int speed = sim.Level(f, UpgradeAxis.Speed, gate);
                        observation = sim.GateCount == 1 && speed == 1 ? Queue(waiting) : Conditions(sim, f, gate);
                        time = Duration(sim.Effect(f, UpgradeAxis.Speed, gate, speed)) +
                            (speed == 1 ? " par forfait" : " / forfait");
                        detail = target + " guichets ouverts";
                        int additional = StationLayout.GateIndex(target - 1);
                        rate = done ? "Tous en service" :
                            "Forfait à " + Cents(sim.FareCents(f, additional)) + " pièces";
                        action = "Ouvrir le guichet " + target;
                        footer = TicketWait(sim, gate);
                        break;
                    case Facility.Restaurant:
                        var row = new HudRowInfo(sim, f, (int)axis);
                        observation = Conditions(sim, f, 0);
                        time = row.Value;
                        detail = row.Forecast;
                        action = row.Action;
                        footer = "Repas servis · " + sim.Meals;
                        break;
                    case Facility.Rental:
                        if (axis == UpgradeAxis.Stock)
                        {
                            int skis = sim.StockCapacity(GearKind.Skis, target);
                            int boards = sim.StockCapacity(GearKind.Snowboard, target);
                            observation = sim.StockAvailable(GearKind.Skis) + " paires libres";
                            time = sim.StockAvailable(GearKind.Snowboard) + " planches libres";
                            detail = skis + " paires et " + boards + " planches";
                            phase = done ? "Capacité" : "Après achat";
                            rate = "Planche à " + Cents(sim.RentalPriceCents(GearKind.Snowboard)) + " pièces";
                            action = "Agrandir le stock";
                            footer = sim.StockBlocked ? "Le matériel est entièrement loué" : Queue(sim.RentalWaiting, true);
                            break;
                        }
                        observation = Queue(sim.RentalWaiting, true);
                        time = Duration(sim.Effect(f, UpgradeAxis.Speed, 0, sim.Level(f, UpgradeAxis.Speed))) +
                            (sim.Level(f, UpgradeAxis.Speed) == 1 ? " par location" : " / location");
                        detail = done ? "Remise ouverte" : target == 3 ?
                            Duration(sim.ServiceSeconds(f, target)) + " par location" :
                            (int)sim.Effect(f, axis, 0, target) + " postes ouverts";
                        rate = "Location à " + Cents(sim.PreviewFareCents(f, axis, 0, target)) + " pièces";
                        action = target == 2 ? "Ajouter un comptoir" : target == 3 ? "Ouvrir l’atelier" : "Ouvrir la remise";
                        footer = "Tarif " + Cents(sim.FareCents(f)) + " pièces" + (sim.Rentals == 0 ? "" :
                            " · Attente moy. " + HudText.Decimal(sim.MeanWait(f)) + " s");
                        break;
                    case Facility.Parking:
                        int total = sim.Capacity, used = sim.Occupied;
                        observation = sim.FreeSpaces + " / " + total + " libres";
                        time = Wallet(sim.Refused) + " refus";
                        int spaces = sim.ParkingCapacity(target);
                        detail = spaces + " places au total";
                        rate = done ? "Sous-sol agrandi" : (spaces - total) + " places de plus";
                        action = target == GarageLayout.Level ? "Ouvrir le sous-sol" : target > GarageLayout.Level ? "Agrandir le sous-sol" : target == 4 ? "Ouvrir l’aire B" : target == 5 ? "Agrandir l’aire B" : "Agrandir le parking";
                        footer = used * 2 <= total ? "Il reste encore de la place." :
                            total == used ? "Le parking est complet." :
                            total - used == 1 ? "1 place disponible" : (total - used) + " places disponibles";
                        break;
                    default:
                        int future = (int)sim.Effect(f, axis, 0, target);
                        var fleet = new HudLiftCapacity(sim, f);
                        observation = "Places · " + fleet.OnLine;
                        time = HudText.Decimal(sim.RideSeconds(lift)) + " s de trajet";
                        phase = done ? fleet.Installing ? "Commande" : "En service" : "Après achat";
                        detail = future + " places";
                        rate = f == Facility.Orange ? "Par siège" : "Par cabine";
                        action = "Passer à " + future + " places";
                        footer = fleet.Installing ? fleet.Progress(false) : "Câble " + Factor(sim.LiftSpeed(lift));
                        break;
                }
            }
            else
            {
                action = "Améliorer";
                bool reached = HudGesture.Milestone(level);
                int goal = HudGesture.Goal(level);
                footer = done ? "Tous les paliers sont atteints" :
                    reached ? "Palier " + level + " atteint · Prochain " + Balance.NextMilestone(level) :
                    "Maintiens pour accélérer · Palier " + goal;
                observation = Conditions(sim, f, gate);
                time = f == Facility.Tickets ? "Niveau " + level : Basis(f);
                if (axis == UpgradeAxis.Primary)
                {
                    var fleet = new HudLiftCapacity(sim, f);
                    observation = "Places · " + fleet.OnLine + " · " + sim.LiftWaiting(lift) + " en file";
                    time = HudText.Decimal(sim.RideSeconds(lift)) + " s de trajet";
                    detail = SeatGoal(level);
                    if (fleet.Installing) footer = fleet.Progress(false);
                    else if (done) footer = "Ligne express ouverte";
                }
                else if (axis == UpgradeAxis.Speed)
                {
                    bool cable = Balance.IsLift(f);
                    if (f != Facility.Tickets)
                        time = cable ? "Vitesse du câble" : f == Facility.Parking ? "Entre arrivées" : "Par location";
                    string Speed(double v) => cable ? Factor(v) : Duration(v);
                    string current = Speed(sim.Effect(f, axis, Unit, level));
                    detail = done ? current : current + " → " + Speed(sim.Effect(f, axis, Unit, next));
                }
                else
                {
                    if (axis == UpgradeAxis.Bumps || axis == UpgradeAxis.Slalom)
                    {
                        int trail = f == Facility.School ? 0 : (int)f - (int)Facility.Blue + 1;
                        int n = axis == UpgradeAxis.Bumps ? sim.BumpsCount(trail) : sim.SlalomCount(trail);
                        int purchased = (int)sim.Effect(f, axis, Unit, level);
                        int upcoming = level == 1 ? 2 : Balance.NextMilestone(level);
                        int future = (int)sim.Effect(f, axis, Unit, upcoming);
                        string obstacle = axis == UpgradeAxis.Bumps ? " bosse" : " porte";
                        observation = n + obstacle + (n > 1 ? "s" : "");
                        time = n < purchased ? purchased + " après pose" :
                            done ? "Piste équipée" : future + " au niv. " + upcoming;
                        if (n < purchased && done) footer = "Pose dès que la voie est libre";
                    }
                    long current = sim.FareCents(f, Unit);
                    long futureFare = sim.PreviewFareCents(f, axis, Unit, target);
                    detail = done ? Cents(current) : Cents(current) + " → " + Cents(futureFare);
                }
            }

            Observation = observation;
            ServiceTime = time;
            Offer = detail;
            OfferLabel = phase;
            FutureRate = rate;
            Count = Continuous ? HudGesture.Count(level) + " / " + HudGesture.Span(level) :
                building ? (int)(sim.Progress(f) * 100) + " %" : "";
            Fraction = Continuous ? HudGesture.Count(level) / (float)HudGesture.Span(level) :
                building ? sim.Progress(f) : level / (float)maximum;
            if (building)
            {
                action = "Travaux en cours";
                footer = "Payé · Ouverture dans " + ConstructionTime(sim.Remaining(f));
            }
            else if (done) action = "Niveau maximal";
            else if (!offer.CanBuy) footer = Insufficient ? "" : offer.Reason;
            Footnote = footer;
            Action = action;
            Cost = building || done ? "" : Cents(offer.PriceCents);
        }
    }
}
