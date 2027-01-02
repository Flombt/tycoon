using System;
using static Snowlift.HudText;

namespace Snowlift
{
    /// L’arrêt et les voitures partagent la parcelle, jamais les offres ou les compteurs.
    public static class HudTransit
    {
        public const int RowCount = 4;
        public static UpgradeAxis AxisAt(int index) => index switch
        {
            0 => UpgradeAxis.BusStop, 1 => UpgradeAxis.Shuttle, 2 => UpgradeAxis.SchoolBus,
            3 => UpgradeAxis.BusRate, _ => throw new ArgumentOutOfRangeException(nameof(index))
        };

        public static int Index(UpgradeAxis axis) => axis switch
        {
            UpgradeAxis.BusStop => 0, UpgradeAxis.Shuttle => 1,
            UpgradeAxis.SchoolBus => 2, UpgradeAxis.BusRate => 3, _ => -1
        };

        public static bool Shown(StationSimulation sim, int index) =>
            (uint)index < RowCount && (sim.BusStopReady ? index != 0 : index == 0);

        public static UpgradeAxis First(StationSimulation sim) =>
            sim.BusStopReady ? UpgradeAxis.Shuttle : UpgradeAxis.BusStop;

        public static string TicketRates(StationSimulation sim)
        {
            int min = int.MaxValue, max = 0;
            for (int i = 0; i < sim.GateCount; i++)
            {
                int fare = sim.FareCents(Facility.Tickets, StationLayout.GateIndex(i));
                min = Math.Min(min, fare);
                max = Math.Max(max, fare);
            }
            return min == max ? "Forfait " + Cents(min) + " pièces" :
                "Forfaits de " + Cents(min) + " à " + Cents(max);
        }

        public static string ServiceState(StationSimulation sim) => ServiceState(sim, out _);

        internal static string ServiceState(StationSimulation sim, out bool blocked)
        {
            blocked = false;
            if (sim.Bus == null && sim.CharterStopInUse)
                return sim.ReceptionCount > 0 ? "À l’accueil · " + sim.ReceptionCount : "Groupe en visite";
            if (!sim.BusStopReady && sim.Bus == null) return sim.BusStopRemaining > 0 ? "Pose de l’abri" : "Voie prioritaire à gauche";
            var vehicle = sim.Bus;
            if (vehicle == null)
            {
                if (!sim.ArrivalsEnabled) return "Service en attente";
                int minimum = sim.BusGroupSize(false);
                int school = sim.BusGroupSize(true);
                if (school != 0) minimum = Math.Min(minimum, school);
                blocked = true;
                if (sim.BusPassengers + minimum > StationSimulation.BusPassengerLimit) return "Accueil saturé";
                for (int i = 0; i < sim.Visitors.Count; i++)
                    if (sim.Visitors[i].State == StationSimulation.VisitState.BusPlatform) return "Quai occupé";
                blocked = false;
                return school > 0 ? "Les lignes alternent" : "Quai libre";
            }
            // Un achat en pleine approche ne change pas le groupe déjà en route.
            string name = vehicle.IsCharter ? "Bus spécial" : vehicle.School ? "Car" : "Navette";
            string load = vehicle.Visitors.ToString();
            return name + " · " + (vehicle.State switch
            {
                StationSimulation.BusState.Arriving => load + " à bord",
                StationSimulation.BusState.Opening => "à quai",
                StationSimulation.BusState.Unloading => vehicle.Delivered + "/" + load + " au sol",
                StationSimulation.BusState.Closing => "fermeture",
                _ => "départ"
            });
        }
    }

    public readonly partial struct HudRowInfo
    {
        public HudRowInfo(StationSimulation sim, UpgradeAxis busAxis)
        {
            int index = HudTransit.Index(busAxis);
            if (!HudTransit.Shown(sim, index)) throw new ArgumentOutOfRangeException(nameof(busAxis));
            BlockReason = "";
            owner = sim;
            service = Facility.Parking;
            season = sim.Season;
            Gate = Unit = 0;
            Axis = busAxis;
            var quote = sim.Offer(service, Axis);
            Level = quote.Level;
            Maximum = Balance.MaxLevel(service, Axis);
            int active = sim.ActiveLevel(service, Axis);
            bool stop = Axis == UpgradeAxis.BusStop;
            bool rate = Axis == UpgradeAxis.BusRate;
            bool school = Axis == UpgradeAxis.SchoolBus;
            Construction = Continuous = false;
            Building = stop && Level > active;
            Complete = !Building && Level == Maximum;
            Insufficient = !Building && !Complete && quote.MissingCents > 0 && quote.Reason == "Solde insuffisant";
            Available = quote.CanBuy && !sim.Pending;
            MissingCents = Insufficient ? quote.MissingCents : 0;
            GuideAidCents = 0;
            PriceCents = Building || Complete ? 0 : quote.PriceCents;
            Price = Building || Complete ? "" : Cents(PriceCents);
            Missing = "";
            Name = stop ? "Arrêt" : rate ? "Rythme" : school ? "Car scolaire" : "Navette";
            Action = Complete ? "Maximum" : Building ? "Travaux" : stop ? "Construire" :
                school && active == 0 ? "Ouvrir" : rate ? "Améliorer" : "Agrandir";
            Caption = Building ? "Payé" : stop ? "À bâtir" : school && active == 0 ? "Fermé" : "Niv. " + active;
            Fill = Building ? sim.BusStopProgress : active / (float)Maximum;
            Count = Building ? (int)(100 * Fill) + " %" : active + " / " + Maximum;
            if (stop)
            {
                float remaining = Building ? sim.BusStopRemaining : Balance.BusStopTicks / (float)Balance.Hz;
                Value = ConstructionTime(remaining);
                int group = (int)sim.Effect(service, UpgradeAxis.Shuttle, 0, 1);
                int seconds = (int)sim.Effect(service, UpgradeAxis.BusRate, 0, 1);
                Forecast = Building ? "Ouverture dans " + Value :
                    group + " places · intervalle min. " + seconds + " s";
            }
            else
            {
                int current = rate ? sim.BusIntervalSeconds : sim.BusGroupSize(school);
                int next = (int)sim.Effect(service, Axis, 0, quote.Target);
                string unit = rate ? " s" : "";
                Value = active == 0 ? "+" + next : current + unit + (Complete ? "" : " → " + next + unit);
                string subject = rate ? "Intervalle minimal" : school ? "Car scolaire" : "Navette";
                Forecast = subject + " · " + (active == 0 ? next.ToString() : Value) + (rate ? "" : " places");
            }
        }

        public bool MatchesBus(StationSimulation sim, int index)
        {
            if (!Available || sim != owner || season != sim.Season || sim.Pending ||
                !HudTransit.Shown(sim, index) || HudTransit.AxisAt(index) != Axis) return false;
            var quote = sim.Offer(Facility.Parking, Axis);
            return quote.CanBuy && quote.Level == Level && quote.PriceCents == PriceCents;
        }
    }

    public readonly partial struct HudPageInfo
    {
        public HudPageInfo(StationSimulation sim, HudRowInfo row)
        {
            LiftChanging = false;
            Name = "Arrêt de bus";
            Category = "Accès";
            Rank = sim.ActiveLevel(Facility.Parking, row.Axis);
            RankCount = row.Maximum;
            Current = row.Axis == UpgradeAxis.BusStop ? row.Building ? "En travaux" : "À construire" :
                row.Name + (row.Complete ? " · max." : "");
            Quality = HudTransit.ServiceState(sim, out bool blocked);
            Preview = row.Forecast;
            if (row.Axis != UpgradeAxis.BusRate)
            {
                bool school = row.Axis == UpgradeAxis.SchoolBus;
                int level = row.Axis == UpgradeAxis.BusStop ? 0 : Rank;
                int next = sim.BusFareCents(school, row.Complete ? level : level + 1);
                string current = level == 0 || row.Complete ? "" : Cents(sim.BusFareCents(school, level)) + " → ";
                Preview += "\n" + current + Cents(next) + " pièces par passager";
            }
            Description = "";
            Hint = blocked ? Quality :
                sim.LiftWaiting(0) >= 4 ? "File aux Mélèzes · " + sim.LiftWaiting(0) + " en attente" : "";
            First = new HudMetric("Arrivées", Wallet(sim.BusArrived), HudSymbol.BusStop);
            Second = new HudMetric("Déposés", Wallet(sim.BusDelivered), HudSymbol.People);
            Third = new HudMetric("Retours", Wallet(sim.BusReturned), HudSymbol.Back);
            Fourth = new HudMetric("Actifs", sim.CharterStopInUse ? sim.BusPassengers.ToString() :
                sim.BusPassengers + "/" + StationSimulation.BusPassengerLimit, HudSymbol.Coat);
        }
    }
}
