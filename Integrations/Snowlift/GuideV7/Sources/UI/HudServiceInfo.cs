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

        // Les indices de sauvegarde sont immuables. Seul l’ordre des cartes change.
        public static int AxisCount(Facility f) => f switch
        {
            Facility.Pisteurs or Facility.SpruceTow => 1,
            Facility.Sorbiers => 8, Facility.Pool or Facility.Snowpark => 7,
            Facility.Luge => 6, Facility.Lessons or Facility.Rental => 4, _ => 3
        };

        public static UpgradeAxis AxisAt(Facility f, int index)
        {
            if (Balance.IsSeparateProject(f)) return UpgradeAxis.Primary;
            if (index == 0) return UpgradeAxis.Fare;
            if (f == Facility.Pool) return PoolState.Axes[index - 1];
            if (f == Facility.Lessons) return LessonState.Axes[index - 1];
            if (f == Facility.Sorbiers) return SorbiersLine.Axes[index - 1];
            if (Balance.IsActivity(f)) return ActivityState.Axes[index - 1];
            if (Balance.IsTrail(f)) return index == 1 ? UpgradeAxis.Bumps : UpgradeAxis.Slalom;
            if (index == 3 && f == Facility.Rental) return UpgradeAxis.Stock;
            return index == 1 ? UpgradeAxis.Primary : UpgradeAxis.Speed;
        }

        public static string AxisName(Facility f, UpgradeAxis axis) => axis switch
        {
            UpgradeAxis.Primary when SurfaceLine.Is(f) || Balance.IsSeparateProject(f) => Service(f),
            UpgradeAxis.Line when SurfaceLine.Is(f) => "File d’attente",
            UpgradeAxis.Primary when f==Facility.Pool => "Bâtiment",
            UpgradeAxis.PoolPlaces => "Places dans l’eau", UpgradeAxis.PoolTime => "Temps de bain", UpgradeAxis.PoolHeat => "Eau chaude",
            UpgradeAxis.PoolDesks => "Caisses", UpgradeAxis.PoolQueue => "File d’attente",
            UpgradeAxis.Primary when f==Facility.Lessons => "Chalet",
            UpgradeAxis.Coaches => "Moniteurs", UpgradeAxis.Pupils => "Élèves par cours",
            UpgradeAxis.CabinSize=>"Cabines", UpgradeAxis.CabinCount=>"Nombre", UpgradeAxis.CableSpeed=>"Vitesse",
            UpgradeAxis.CabinQueue=>"File d’attente", UpgradeAxis.Gates=>"Portillons", UpgradeAxis.CabinFare=>"Billet", UpgradeAxis.Terminals=>"Gares",
            UpgradeAxis.Speed => "Vitesse",
            UpgradeAxis.Fare => "Niveau",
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
            UpgradeAxis.Primary when f == Facility.Turquoise || f == Facility.Orange => "Sièges",
            _ => f == Facility.Tickets || f == Facility.Rental ? "Postes" : "Places"
        };

        public static int GateNumber(int physical)
        {
            return (uint)physical < StationLayout.GateCount ? StationLayout.GateOrdinal(physical) + 1 : 0;
        }

        public HudServiceInfo(StationSimulation sim, Facility f)
            : this(sim, f, sim.ActiveLevel(f)==0 && !Balance.IsTrail(f) ? UpgradeAxis.Primary : AxisAt(f, 0), f == Facility.Tickets ? StationLayout.GateIndex(0) : 0) { }

        public HudServiceInfo(StationSimulation sim, Facility f, UpgradeAxis axis, int physicalGate = 0)
        {
            Axis = axis;
            int gate = f != Facility.Tickets ? 0 : sim.GateBuilt(physicalGate) ? physicalGate : StationLayout.GateIndex(0);
            Unit = f == Facility.Tickets && axis != UpgradeAxis.Primary ? gate : 0;
            Offer offer = sim.Offer(f, axis, Unit);
            Level = offer.Level;
            int active = sim.ActiveLevel(f, axis, Unit);
            bool building = Level > active, done = !building && Level == Balance.MaxLevel(f, axis);
            Continuous = HudGesture.IsContinuous(f, axis);
            Available = offer.CanBuy;
            Insufficient = offer.MissingCents > 0 && offer.Reason == "Solde insuffisant";
            Name = Service(f);
            Heading = AxisName(f, axis) + " · Niv. " + active;
            int index = HudRowInfo.Index(sim, f, axis, gate);
            var row = index >= 0 ? new HudRowInfo(sim, f, index, axis == UpgradeAxis.Fare) : default;
            Capacity = Balance.IsLift(f) ? new HudLiftCapacity(sim, f).OnLine :
                f == Facility.Tickets ? sim.GateCount.ToString() : f == Facility.Rental ? sim.RentalCount.ToString() : "";
            Observation = row.Name ?? AxisName(f,axis);
            ServiceTime = row.Value ?? "";
            Offer = row.Forecast ?? "";
            OfferLabel = building ? "Travaux" : done ? "Maximum" : "Après achat";
            FutureRate = row.Caption ?? "";
            Count = row.Count ?? "";
            Fraction = row.Fill;
            Footnote = Insufficient || Available || done ? "" : offer.Reason;
            Action = building ? "Travaux en cours" : done ? "Niveau maximal" : row.Action ?? "Améliorer";
            Cost = building || done ? "" : row.Price ?? Cents(offer.PriceCents);
        }
    }
}
