using System;
using System.Collections.Generic;
using UnityEngine;
using static Snowlift.StationLayout;

namespace Snowlift
{
    public sealed partial class StationSimulation
    {
        public enum BusState { Arriving, Opening, Unloading, Closing, Leaving }

        [Serializable]
        public sealed class Coach
        {
            [SerializeField] internal int id, delivered;
            [SerializeField] internal long lastDrop;
            [SerializeField] internal bool school, reward;
            [SerializeField] internal BusState state;
            [SerializeField] internal long since;
            [SerializeField] internal int[] passengers;
            [SerializeField] internal Vector3 position, previousPosition, forward;
            [SerializeField] internal float distance, speed, door;

            public int Id => id;
            public int Visitors => passengers.Length;
            public int Delivered => delivered;
            public bool IsCharter => Visitors == CharterGroupSize || reward;
            public bool School => school;
            public BusState State => state;
            public Vector3 Position => position;
            public Vector3 PreviousPosition => previousPosition;
            public Vector3 Forward => forward;
            public float DistanceTravelled => distance;
            public float Speed => speed;
            public float DoorOpen => door;
            public IReadOnlyList<int> Passengers => passengers;
            internal Coach Copy()
            {
                var copy = (Coach)MemberwiseClone();
                copy.passengers = (int[])passengers.Clone();
                return copy;
            }
        }

        [Serializable]
        public sealed class BusNetwork
        {
            [SerializeField] internal bool paid, nextSchool, charterRequested;
            [SerializeField] internal int school, shuttle, rate, seed;
            [SerializeField] internal long openAt, lastStart;
            [SerializeField] internal int arrived, departed, delivered, returned;
            [SerializeField] internal int charterId, charterTurn, rewardSeats;
            [SerializeField] internal int[] charterStarts = new int[Departures.Length];
            // Une liste vide survit à la sérialisation Unity sans créer de véhicule fantôme.
            [SerializeField] internal List<Coach> coaches = new List<Coach>(1);

            internal BusNetwork Copy()
            {
                var copy = (BusNetwork)MemberwiseClone();
                copy.coaches = coaches.ConvertAll(c => c.Copy());
                copy.charterStarts = charterStarts == null ? null : (int[])charterStarts.Clone();
                return copy;
            }
        }

        public const int BusPassengerLimit = 48;
        public const int CharterGroupSize = 200;
        public const int RewardGroupSize = Tycoon.Commerce.GuestWallet.CoachSize;
        internal const int LegacyRewardGroupSize = Tycoon.Commerce.GuestWallet.LegacyCoachSize;
        bool CharterBayFree => !s.bus.charterRequested && !CharterStopInUse && s.wallet.queue == 0;
        internal bool CanReserveReward => BusStopReady && CharterBayFree;
        const int BusPlatformLimit = 12;
        public Coach Bus => s.bus.coaches.Count == 0 ? null : s.bus.coaches[0];
        public bool BusStopReady => s.bus.paid && s.bus.openAt == 0;
        public float BusStopRemaining => Math.Max(0, s.bus.openAt - Tick) / (float)Balance.Hz;
        public float BusStopProgress => !s.bus.paid ? 0f : BusStopReady ? 1f :
            Mathf.Clamp01(1f - (s.bus.openAt - Tick) / (float)Balance.BusStopTicks);
        public int BusIntervalSeconds => BusStopReady ? balance.busSeconds[s.bus.rate - 1] : 0;
        public int BusGroupSize(bool school) => GroupSize(school, school ? s.bus.school : s.bus.shuttle);
        public int BusArrived => s.bus.arrived;
        public int BusDeparted => s.bus.departed;
        public int BusDelivered => s.bus.delivered;
        public int BusReturned => s.bus.returned;
        public int BusPassengers => BusDelivered - BusReturned + (Bus == null ? 0 : Bus.Visitors - Bus.Delivered);
        // Les trois compteurs sont reconstruits avec les autres liens à la reprise.
        int charterVisitors, charterWaiting, returningBusVisitors;
        public bool CharterStopInUse => charterVisitors > 0;
        const int MaxCoachTurn = 5;
        public int ReceptionCount { get; private set; }
        bool yieldToCar, yieldToCoach;
        int rentalAdmissions;

        public bool TryCallCharter()
        {
            if (!CharterBayFree) return false;
            if (Bus == null) StartCharter();
            else s.bus.charterRequested = true;
            return true;
        }

        void StartCharter(int size = CharterGroupSize)
        {
            StartCoach(false, size);
            Bus.reward = size <= LegacyRewardGroupSize;
            s.bus.rewardSeats = Bus.reward ? size : 0;
            s.bus.charterId = Bus.Id;
            Array.Clear(s.bus.charterStarts, 0, Departures.Length);
            charterVisitors = charterWaiting = size;
            s.bus.charterTurn = 0;
            s.bus.charterRequested = false;
        }

        int BusLevel(UpgradeAxis axis) => axis switch
        {
            UpgradeAxis.BusStop => s.bus.paid ? 1 : 0, UpgradeAxis.SchoolBus => s.bus.school,
            UpgradeAxis.Shuttle => s.bus.shuttle, UpgradeAxis.BusRate => s.bus.rate, _ => 0
        };

        static int GroupSize(bool school, int level) => level == 0 ? 0 : level + (school ? 7 : 5);
        int BusEffect(UpgradeAxis axis, int level) => axis switch
        {
            UpgradeAxis.BusStop => 1,
            UpgradeAxis.BusRate => balance.busSeconds[level - 1],
            _ => GroupSize(axis == UpgradeAxis.SchoolBus, level)
        };

        void BuyBusUpgrade(UpgradeAxis axis, int target)
        {
            var network = s.bus;
            switch (axis)
            {
                case UpgradeAxis.BusStop:
                    network.paid = true;
                    network.openAt = Tick + Balance.BusStopTicks;
                    break;
                case UpgradeAxis.SchoolBus:
                    if (network.school == 0) network.nextSchool = true;
                    network.school = target;
                    break;
                case UpgradeAxis.Shuttle: network.shuttle = target; break;
                case UpgradeAxis.BusRate: network.rate = target; break;
            }
        }

        void DispatchBus()
        {
            var network = s.bus;
            if (!ArrivalsEnabled || (network.lastStart != 0 &&
                Tick - network.lastStart < BusIntervalSeconds * Balance.Hz)) return;
            bool school = network.school > 0 && network.nextSchool;
            int count = BusGroupSize(school);
            if (BusPassengers + count > BusPassengerLimit) return;
            // Le quai tampon peut contenir toute une vague, même avec tous les guichets pleins.
            // La prochaine course patiente au dépôt, jamais devant la sortie des voyageurs.
            foreach (var g in s.visitors) if (g.state == VisitState.BusPlatform) return;

            StartCoach(school, count);
            network.nextSchool = !school;
        }

        void StartCoach(bool school, int count)
        {
            var network = s.bus;
            var coach = new Coach
            {
                id = s.nextId++, school = school, passengers = new int[count], since = Tick,
                position = BusLayout.Path.Position(0), previousPosition = BusLayout.Path.Position(0),
                forward = Vector3.forward
            };
            network.lastStart = Tick;
            network.coaches.Add(coach);
            if (network.seed == 0) network.seed = s.rng ^ 747131;
            for (int i = 0; i < count; i++)
            {
                bool own = school ? i % 4 == 3 : i % 2 == 0;
                var g = new Visitor
                {
                    id = s.nextId++, busId = coach.id, schoolBus = school,
                    state = VisitState.InBus, equipped = own, hasSkis = own, forward = Vector3.right,
                    coat = 2 + Next(ref network.seed, 5), walkSpeed = 1.65f + Next(ref network.seed, 38) * .01f
                };
                coach.passengers[i] = g.id;
                clients.Add(g.id, g);
                s.visitors.Add(g);
            }
        }

        internal const int SpacingTicks = 12;
        const int DoorTicks = 12, ClearTicks = 15;
        const int ApproachTicks = 202, DecelerationTicks = 90;
        const float CoachCruise = BusLayout.StopDistance * Balance.Hz / (ApproachTicks - .5f * DecelerationTicks);

        void AdvanceBus()
        {
            var network = s.bus;
            if (network.openAt != 0 && network.openAt <= Tick)
            {
                network.openAt = 0;
                network.shuttle = network.rate = 1;
                Emit(StationEventKind.Opened, Facility.Parking, 0, 0, UpgradeAxis.BusStop);
            }
            var coach = Bus;
            if (coach == null)
            {
                if (s.wallet.queue > 0 && !CharterStopInUse)
                {
                    StartCharter(s.wallet.queue);
                    s.wallet.queue = 0;
                }
                else if (network.charterRequested) StartCharter();
                else if (BusStopReady && !CharterStopInUse) DispatchBus();
                return;
            }
            coach.previousPosition = coach.position;
            long time = Tick - coach.since;
            var axis = coach.school ? UpgradeAxis.SchoolBus : UpgradeAxis.Shuttle;
            switch (coach.state)
            {
                case BusState.Arriving:
                {
                    // Croisière puis décélération uniforme jusqu'au repère, sans correction de pose finale.
                    float left = ApproachTicks - time;
                    float distance = left >= DecelerationTicks ? CoachCruise * time / Balance.Hz :
                        BusLayout.StopDistance - CoachCruise * left * left / (2 * DecelerationTicks * Balance.Hz);
                    coach.speed = (distance - coach.distance) * Balance.Hz;
                    coach.distance = distance;
                    coach.position = BusLayout.Path.Position(distance);
                    if (time < ApproachTicks) return;
                    coach.speed = 0;
                    coach.state = BusState.Opening;
                    coach.since = Tick;
                    network.arrived++;
                    // Passage unique Arriving → Opening, déjà persisté dans la sauvegarde.
                    // Une recette groupée, même si les portes restent ouvertes à la reprise.
                    int fare = coach.IsCharter ? 0 : BusFareCents(coach.school, BusLevel(axis));
                    Credit(coach.id, StationEventKind.BusArrived, Facility.Parking,
                        checked(coach.Visitors * fare), axis: axis);
                    return;
                }
                case BusState.Opening:
                    coach.door = Mathf.SmoothStep(0f,1f,time/(float)DoorTicks);
                    if (time < DoorTicks) return;
                    coach.state = BusState.Unloading;
                    coach.since = Tick;
                    return;
                case BusState.Unloading:
                    if (coach.delivered < coach.Visitors)
                    {
                        if (coach.IsCharter)
                        {
                            if (time == 0 || Tick - coach.lastDrop < SpacingTicks && coach.delivered > 0) return;
                            coach.lastDrop = Tick;
                        }
                        else if (time < coach.delivered * SpacingTicks + 1) return;
                        var g = clients[coach.passengers[coach.delivered++]];
                        g.previousPosition = g.position = BusLayout.Door;
                        if (coach.IsCharter)
                        {
                            Walk(g, VisitState.BusReception, BusLayout.EntryWalk());
                            ReceptionCount++;
                        }
                        else Walk(g, VisitState.BusPlatform, new[] {
                            Point(-18.85f, BusLayout.Door.z, .12f), Point(-18.8f, FootwayZ, .12f) });
                        network.delivered++;
                    }
                    else if (coach.IsCharter ? Tick - coach.lastDrop >= ClearTicks :
                        time >= (coach.Visitors - 1) * SpacingTicks + 1 + ClearTicks)
                    {
                        coach.state = BusState.Closing;
                        coach.since = Tick;
                    }
                    return;
                case BusState.Closing:
                    coach.door = 1f - Mathf.SmoothStep(0f,1f,time/(float)DoorTicks);
                    if (time < DoorTicks) return;
                    coach.state = BusState.Leaving;
                    coach.since = Tick;
                    return;
                case BusState.Leaving:
                {
                    // L'essieu reste à allure réduite jusqu'au dégagement du porte-à-faux arrière.
                    float limit = coach.distance < BusLayout.TurnEnd + 3.2f ? 3.4f : CoachCruise;
                    float next = Mathf.Min(limit, coach.speed + 2.5f * StepSeconds);
                    coach.distance = Mathf.Min(BusLayout.Path.Length, coach.distance + (coach.speed + next) * .5f * StepSeconds);
                    coach.speed = next;
                    coach.position = BusLayout.Path.Position(coach.distance);
                    coach.forward = BusLayout.Path.Direction(coach.distance);
                    if (coach.distance < BusLayout.Path.Length) return;
                    network.coaches.Clear();
                    network.departed++;
                    Emit(StationEventKind.BusDeparted, Facility.Parking, coach.id, 0, axis);
                    return;
                }
            }
        }

        // Les groupes spéciaux entrent dans le hall au rythme de la porte du car.
        // Le quai conserve l'ordre de sortie du hall. Le rang zéro et les
        // identifiants conservent aussi l'ordre des anciennes sauvegardes.
        static bool EarlierOnPlatform(Visitor a, Visitor b) =>
            a.rank < b.rank || a.rank == b.rank && a.id < b.id;

        // Quand la location est complète, orienter les visiteurs déjà équipés
        // vers les ventes disponibles. Garder l'ordre dans les deux groupes.
        // Aucun rang au guichet n'est réservé pendant le séjour sous l'abri.
        void PrepareAdmissions()
        {
            yieldToCar = yieldToCoach = false;
            rentalAdmissions = int.MaxValue;
            if (charterWaiting == 0) return;
            Visitor head = null, inside = null, equipped = null, tail = null;
            int onPlatform = 0, toRent = 0;
            bool carReady = false, needsRental = false, entering = false;
            foreach (var g in s.visitors)
            {
                if (g.WaitingInShelter)
                {
                    inside ??= g;
                    if (g.equipped) equipped ??= g;
                }
                else if (g.state == VisitState.BusReception &&
                    (g.position - BusLayout.Reception).sqrMagnitude < .32f) entering = true;
                if (!g.equipped && (g.state == VisitState.BusPlatform ||
                    g.state >= VisitState.WalkingToGate && g.state <= VisitState.Paying)) toRent++;
                if (g.state == VisitState.BusPlatform)
                {
                    if (head == null || EarlierOnPlatform(g, head)) head = g;
                    if (tail == null || EarlierOnPlatform(tail, g)) tail = g;
                    onPlatform++;
                }
                if (!carReady && g.state == VisitState.InCar && vehicles.TryGetValue(g.carId, out var car) &&
                    car.state == DriveState.Parked && Tick >= car.releaseAt)
                {
                    if (g.equipped) carReady = true;
                    else needsRental = true;
                }
            }
            // Les voyageurs en route et aux guichets comptent aussi. Une
            // place libérée au chalet ne peut promettre deux admissions.
            rentalAdmissions = -toRent;
            for (int desk = 0; desk < RentalCount; desk++)
                rentalAdmissions += Balance.DeskQueueSize - queueSizes[RentalBase + desk];
            bool carTurn = s.bus.charterTurn >= (GateCount == 1 ? MaxCoachTurn : 2);
            int reservedForCar = carTurn && !carReady && needsRental ? 1 : 0;
            if (inside != null && !inside.equipped && rentalAdmissions <= reservedForCar) inside = equipped;
            if (inside != null && !entering && onPlatform < 7 && (tail == null || tail.position.x >= -15.24f))
            {
                if (!inside.equipped) rentalAdmissions--;
                inside.rank = ++s.nextQueue;
                Walk(inside, VisitState.BusPlatform, BusLayout.ExitWalk());
                ReceptionCount--;
            }
            // Sans alternance, les identifiants des 200 passagers passent devant
            // toutes les voitures garées après eux (ou inversement).
            carReady |= needsRental && rentalAdmissions > 0;
            if (!carReady || head == null || head.busId != s.bus.charterId ||
                (head.position - BusLayout.Platform(0)).sqrMagnitude > .000001f) return;
            // Un seul guichet au départ. Réserver au moins une admission
            // sur six aux voitures, puis une sur trois dès le deuxième poste.
            yieldToCar = carTurn;
            yieldToCoach = !yieldToCar;
        }

        void AdvanceBusPlatform(Visitor g)
        {
            if (g.waypoint < g.route.Length) { Follow(g); return; }
            int rank = 0;
            foreach (var other in s.visitors)
            {
                if (other.state == VisitState.BusPlatform && EarlierOnPlatform(other, g)) rank++;
            }
            if (!Move(g, BusLayout.Platform(rank)) || rank != 0 || yieldToCar) return;
            int gate = ChooseDesk(false);
            if (gate < 0) return;
            if (g.busId == s.bus.charterId)
            {
                charterWaiting--;
                s.bus.charterTurn = Math.Min(MaxCoachTurn, s.bus.charterTurn + 1);
            }
            yieldToCoach = false;
            g.gate = gate;
            ReserveQueue(g, TicketQueue(gate));
            float z = FootwayZ + .45f;
            Walk(g, VisitState.WalkingToGate, new[] {
                Point(-10.4f, FootwayZ, .12f), Point(-9.1f, z, .12f), Point(LaneX(gate), z, .12f) });
        }

        const float CoachReturnZ = 2.75f;
        static bool CrossingBehindGates(Visitor g) =>
            (g.ByBus && g.state == VisitState.Returning || g.state == VisitState.ToRestaurant) &&
            !g.rented && !g.cancelled &&
            g.trail < 2 && g.waypoint == 2;

        static bool YieldAtBusCrossing(Visitor g, Visitor other)
        {
            // À la sortie du quai, la diagonale vers le guichet coupe le retour des voitures.
            bool incoming = g.ByBus && g.state == VisitState.WalkingToGate;
            var east = incoming ? g : other;
            var down = incoming ? other : g;
            if (east.ByBus && east.state == VisitState.WalkingToGate && down.state == VisitState.Returning &&
                Math.Abs(down.position.x - WestExitX) < .02f)
            {
                float across = WestExitX - east.position.x;
                float along = down.position.z - (FootwayZ + .24f);
                if (incoming ? across >= .55f && across < .83f && Math.Abs(along) < .55f :
                    along >= .55f && along < .83f && Math.Abs(across) < .55f) return true;
            }
            bool crossing = CrossingBehindGates(g);
            if (!crossing && !CrossingBehindGates(other)) return false;
            var west = crossing ? g : other;
            var up = crossing ? other : g;
            // Garder le coude libre pendant que le premier tourne ou attend au dernier guichet.
            if (!crossing && up.state == VisitState.Returning && up.waypoint == 1 &&
                up.position.x > 9.6f && up.position.z > CoachReturnZ && west.position.x > 9.1f)
                return true;
            // Après le virage du guichet ouest, la diagonale des Mélèzes
            // traverse encore le retour au car. Attendre avant le virage
            // quand la traversée est occupée, même si le piéton est arrêté.
            if (up.state == VisitState.WalkingToLift && !up.rented && up.lift == 0 &&
                up.waypoint == 1 && up.route.Length > 1 && up.route[0].z < CoachReturnZ)
            {
                float x = Mathf.Lerp(up.route[0].x, up.route[1].x,
                    Mathf.InverseLerp(up.route[0].z, up.route[1].z, CoachReturnZ));
                float across = west.position.x - x;
                float before = CoachReturnZ - up.position.z;
                return crossing ? across >= .55f && across < .83f && Math.Abs(before) < .44f :
                    before >= .44f && Math.Abs(across) < .55f;
            }
            if (up.state != VisitState.Inside && ((up.state != VisitState.WalkingToRental &&
                up.state != VisitState.WalkingToLift) || up.waypoint != 0)) return false;
            float dx = west.position.x - up.position.x;
            float dz = CoachReturnZ - up.position.z;
            // Un visiteur peut être arrêté au débouché du portillon par la file de location.
            // Celui qui pénètre le premier dans ce carré finit de le traverser.
            return crossing ? dx >= .52f && dx < .83f && Math.Abs(dz) < .52f
                : dz >= .52f && dz < .83f && Math.Abs(dx) < .52f;
        }

        void ReturnByBus(Visitor g)
        {
            var route = new List<Vector3>(8);
            void Via(float x, float z) => route.Add(Point(x,z,.12f));
            switch (g.state)
            {
                case VisitState.LeavingRestaurant:
                    break;
                case VisitState.BusReception:
                case VisitState.BusPlatform:
                    Via(g.position.x, -3.85f);
                    break;
                case VisitState.WalkingToGate:
                case VisitState.Queueing:
                case VisitState.Paying:
                    if (g.state != VisitState.WalkingToGate)
                        Via(LaneX(g.gate) + .65f, g.position.z);
                    Via(g.state == VisitState.WalkingToGate ? g.position.x : LaneX(g.gate) + .65f, FootwayZ - .66f);
                    Via(WestExitX, FootwayZ - .66f);
                    Via(WestExitX, -3.85f);
                    break;
                case VisitState.Skiing when AtParkExit(g):
                    Via(-13f,-3.85f);
                    break;
                case VisitState.Skiing when g.trail < 2:
                    // Boucler par l'arrière des guichets vers l'abri sans retraverser le quai.
                    Via(9.65f, 5.2f);
                    Via(9.65f, CoachReturnZ);
                    Via(WestExitX, CoachReturnZ);
                    Via(WestExitX, -3.85f);
                    break;
                case VisitState.Skiing:
                    route.Add(HighExit);
                    Via(-13f,-3.85f);
                    break;
                case VisitState.Bath:
                    Via(-13f,-3.85f);
                    break;
                default:
                    if (g.state == VisitState.Inside) Via(LaneX(g.gate), 2.15f);
                    if (g.state == VisitState.RentalQueue || g.state == VisitState.Renting)
                    {
                        float x = RentalPoint(g.desk).x + .69f;
                        Via(x,g.position.z);
                        Via(x,3.33f);
                    }
                    else Via(g.state == VisitState.ReturningSkis ? -4.2f : g.position.x,3.33f);
                    Via(WestExitX, 3.33f);
                    Via(WestExitX, -3.85f);
                    break;
            }
            // Laisser le couloir de retour au parking (z=-3,85) à sens
            // unique. Les passagers venant des guichets tournent plus tôt.
            if (route.Count > 0 && route[route.Count - 1].x == WestExitX && !g.cancelled)
                route[route.Count - 1] = Point(WestExitX, -3.43f, .12f);
            Via(-14.65f, BusLayout.Shelter.z);
            route.Add(BusLayout.Shelter);
            Walk(g, VisitState.Returning, route.ToArray());
        }

        void EnterShelter(Visitor g)
        {
            g.state = VisitState.InShelter;
            g.finishAt = Tick + Balance.Hz;
            returningBusVisitors++;
            s.bus.returned++;
            Emit(StationEventKind.Returned, Facility.Parking, g.id, 0,
                g.schoolBus ? UpgradeAxis.SchoolBus : UpgradeAxis.Shuttle);
        }

        // L'abri cache la zone de correspondance. Aucun visiteur n'est retiré sur le trottoir.
        void RetireBusPassengers()
        {
            for (int i = s.visitors.Count-1; i >= 0; i--)
            {
                var g = s.visitors[i];
                if (g.state != VisitState.InShelter || Tick < g.finishAt ||
                    (Bus != null && Bus.Id == g.busId)) continue;
                if (g.busId == s.bus.charterId) charterVisitors--;
                returningBusVisitors--;
                clients.Remove(g.id);
                s.visitors.RemoveAt(i);
            }
        }
    }
}
