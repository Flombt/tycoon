using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Snowlift
{
    public sealed partial class StationSimulation
    {
        public StationSave Export() => s.Copy();

        // On valide une copie avant d'en faire la partie active. Aucune commande ni animation passée
        // ne fait partie de la sauvegarde. Les trajets routiers se reconstruisent à partir des clés.
        public static StationSimulation Restore(StationSave save, Balance balance = null)
        {
            if (save == null || save.version < 1 || save.version > StationSave.CurrentVersion)
                throw new InvalidDataException("Version de station absente ou inconnue");
            try
            {
                // Dans l’édition Épicéas, la boucle occupait le douzième index.
                // Ici elle est intégrée à la Bleue. Ne pas convertir son achat
                // ni ses réglages en luge par erreur.
                if (save.version == 10 && save.levels?.Length == 13)
                    save = save.WithoutUnusedExtension();
                bool old = save.version == 1;
                bool beforeBarriers = save.version < 4;
                bool beforeBus = save.version < 5;
                if (!beforeBus) Require(save.bus?.coaches != null, "Réseau routier incomplet");
                if (!beforeBarriers)
                    Require(save.barrierCars != null && save.barrierCars.Count <= 3 && (uint)save.garageArm <= ArmTicks &&
                        save.armTicks?.Length == 2 && (uint)save.armTicks[0] <= ArmTicks &&
                        (uint)save.armTicks[1] <= ArmTicks, "État des barrières invalide");
                bool legacyLayout = !old && save.version < 9 && save.levels?.Length == 11;
                int count = old ? 10 : legacyLayout ? 11 : StationSave.Facilities, queues = old ? 9 : save.version < 13 && save.served?.Length == 10 ? 10 : StationSave.Queues;
                Require(save.levels?.Length == count && save.active?.Length == count &&
                    save.durations?.Length == count && save.ends?.Length == count && save.lines?.Length == 3 &&
                    save.served?.Length == queues && save.waitTicks?.Length == queues && save.runs?.Length == 4 &&
                    save.seasonRuns?.Length == 4 && save.tick >= 0 && save.coinsCents >= 0 && save.spentCents >= 0 &&
                    save.earnedCents >= 0 && save.observedTicks >= 0 && save.observedTicks <= 120 * Balance.Hz &&
                    save.observedTicks <= save.tick && save.lastUtc >= 0 && save.sequence >= 0 &&
                    save.nextQueue >= 0 && save.lastProcessed >= 0 && save.lastProcessed <= save.nextCommand &&
                    save.nextId > 0 && (uint)save.nextDeparture < Departures.Length, "Données de station incomplètes");
                if(save.regulars!=null)
                {
                    Require(save.regulars.Count<=12,"Trop de visiteurs fidèles");
                    foreach(var r in save.regulars)
                        Require(r.id>0 && r.id<save.nextId && (uint)r.coat<7 && r.visits>0 &&
                            r.visits<save.nextId && r.pace>0 && r.pace<4,"Habitué invalide");
                }
                Require((save.bonusLength == 0 || save.bonusLength == BonusDurationTicks) &&
                    save.bonusThrough >= 0 && save.bonusThrough - save.tick <=
                    (save.bonusLength == 0 ? PreviousBonusDuration : save.bonusLength), "Durée du bonus invalide");
                Require(save.bonusPeakCents >= 0 && (save.bonusOfferUntil == 0 ||
                    save.tick >= FirstBonusAt && save.bonusOfferUntil >= FirstBonusAt + OfferWindow &&
                    save.bonusOfferUntil - save.tick <= OfferWindow && save.bonusThrough <= save.tick),
                    "Offre de bonus invalide");
                if (save.version >= 8)
                {
                    Require(save.snow?.Length == 4, "État de neige absent");
                    for (int i = 0; i < 4; i++)
                        Require(save.snow[i]?.pressure != null &&
                            save.snow[i].closedAt >= 0 && save.snow[i].closedAt <= save.tick &&
                            (save.snow[i].Closed || save.snow[i].closedAt == 0) &&
                            save.snow[i].Valid(i, save.active[(int)TrailFacility(i)] > 0, save.version<14),
                            "État de neige invalide");
                }
                bool alpine19 = save.version == StationSave.SeparateProjectsVersion &&
                    save.activityRanks?.Length == StationSave.Alpine19ActivityCount;
                bool previousEconomy = save.version < StationSave.CurrentVersion && !alpine19;
                if (save.version < StationSave.CurrentVersion) save = save.WithActivityRanks(alpine19);
                Require(save.activityRanks?.Length == StationSave.ServiceCount - StationSave.Facilities &&
                    Array.TrueForAll(save.activityRanks,v=>(uint)v<Balance.UpgradeLimit), "Niveaux des activités invalides");
                if (old) save = save.UpgradeFromV1();
                if (legacyLayout)
                {
                    Require(save.increments?.Length == 56 && save.serviceRemainders?.Length == 14,
                        "Anciens axes incomplets");
                    save = save.AddRestaurant();
                }
                if (!old && save.version < 13) save = save.AddFifthGate();
                Require((uint)save.coinFraction < 100 && (uint)save.spentFraction < 100 &&
                    (uint)save.earnedFraction < 100 && save.increments?.Length == StationSave.AxisSlots &&
                    save.serviceRemainders?.Length == StationSave.AxisWidth, "Montants ou axes invalides");
                Require((uint)save.guideAidStops <= 15 && (save.guideAidUsed & ~save.guideAidStops)==0,
                    "Aides de la visite invalides");
                foreach (int value in save.serviceRemainders)
                    Require((uint)value < TimeScale, "Durée résiduelle invalide");
                if (previousEconomy) save = ConvertGuideEconomy(save);
                for (int i = 0; i < save.increments.Length; i++)
                {
                    if (save.increments[i] == 0) continue;
                    var axis = (UpgradeAxis)(1 + i / StationSave.AxisWidth);
                    int slot = i % StationSave.AxisWidth;
                    var f = slot < StationSave.Facilities ? (Facility)slot : Facility.Tickets;
                    Require((uint)save.increments[i] < Balance.MaxLevel(f, axis) && Supported(f, axis, 0) &&
                        save.active[(int)f] > 0, "Amélioration sans équipement");
                }
                for (int i = 0; i < StationSave.Facilities; i++)
                {
                    int min = i == (int)Facility.Restaurant || i >= 6 && i <= 8 ? 0 : 1;
                    Require(save.active[i] >= min && save.levels[i] >= save.active[i] &&
                        save.levels[i] <= Balance.MaxLevel((Facility)i) && save.levels[i] - save.active[i] <= 1,
                        "Niveau hors limites");
                    var f = (Facility)i;
                    bool building = save.active[i] < save.levels[i];
                    Require(save.durations[i] >= 0 && (building ?
                        (f <= Facility.Rental || f == Facility.Restaurant || Balance.IsTrail(f)) && save.ends[i] > save.tick &&
                        save.ends[i] - save.tick <= save.durations[i] : save.ends[i] == 0), "Chantier incohérent");
                }
                Require(save.levels[(int)Facility.Season] > 1 ||
                    (save.levels[(int)Facility.Red] == 0 && save.levels[(int)Facility.Black] == 0),
                    "Piste de haute vallée en première saison");
                long total = 0;
                for (int i = 0; i < 4; i++)
                {
                    total += save.seasonRuns[i];
                    Require(save.seasonRuns[i] >= 0 && save.seasonRuns[i] <= save.runs[i] &&
                        total <= int.MaxValue, "Compteur de piste invalide");
                }
                var sim = new StationSimulation(seedStation: false, unlimited: save.unlimited, balance: balance);
                for (int lift=0;lift<3;lift++)
                {
                    var f=LiftFacility(lift);
                    int gate=AlpineEconomy.Required(f,UpgradeAxis.Primary,save.levels[(int)f]-1);
                    Require(1+save.increments[Index(f,UpgradeAxis.Fare,0)]>=gate,"Capacité non débloquée");
                }
                sim.ResetLinks();
                sim.s = old ? save : save.Copy();
                if (save.version < StationSave.SeparateProjectsVersion || alpine19) sim.MigrateBlueProjects();
                sim.ValidateBlueProjects();
                if (save.version < 17) sim.s.wallet = new Tycoon.Commerce.GuestWallet();
                Require(sim.s.wallet != null && (uint)sim.s.wallet.queue <= LegacyRewardGroupSize,
                    "Commande de visiteurs incohérente");
                sim.s.wallet.Validate();
                sim.s.lessons ??= new LessonState();
                sim.s.pool ??= new PoolState();
                if(save.version<12 || save.surface==null || save.surface.Length==0)sim.s.surface=StationSave.NewSurface();
                else Require(save.surface?.Length==3,"Remontées incomplètes");
                if (save.version < 11)
                {
                    sim.s.sorbiers = new ActivityState { isSorbiers = true };
                    sim.s.fleet = new SorbiersFleet();
                }
                if (old) sim.RecoverV1Bonuses();
                if (previousEconomy) sim.RetuneGuideLifts();
                if (sim.s.version < 3) sim.RecoverEquipment();
                if (beforeBus)
                {
                    sim.s.bus = new BusNetwork();
                    sim.s.version = StationSave.CurrentVersion;
                }
                Require(sim.s.stockLevel >= 1 && sim.s.stockLevel <= Balance.MaxLevel(Facility.Rental, UpgradeAxis.Stock)
                    && (uint)sim.s.rentalRotation < 3 && (uint)sim.s.legacySkiLimit <= GearLimit,
                    "Niveau de stock invalide");
                Require(sim.s.installedBumps.Length == 4 && sim.s.installedSlalom.Length == 4,
                    "Plan des obstacles incomplet");
                for (int i = 0; i < 4; i++)
                {
                    int bumps = ObstacleCount(sim.Level(TrailFacility(i), UpgradeAxis.Bumps));
                    int gates = ObstacleCount(sim.Level(TrailFacility(i), UpgradeAxis.Slalom));
                    Require((uint)sim.BumpsCount(i) <= bumps && (uint)sim.SlalomCount(i) <= gates,
                        "Obstacle sans amélioration");
                    if (sim.BumpsCount(i) < bumps || sim.SlalomCount(i) < gates) sim.markersPending = true;
                }
                if ((save.version == 5 || save.version == 6) && sim.Season > 1)
                    sim.AdaptLegacySlopes(save.version);
                if(save.version<10 && sim.Season>1)sim.AdaptGondolaDeparture(save.version);
                if(save.version<6 && sim.Season>1)sim.AdaptLegacyCabins();
                if(save.version>=5 && save.version<7)sim.RealignCoach();
                if (save.version < 8)
                {
                    sim.s.snow = Snowpack.NewSeason();
                    sim.MigrateApproach();
                }
                if (save.version < 13) sim.RealignTicketLanes();
                if (save.version < 14) sim.RealignValley();
                sim.s.version=StationSave.CurrentVersion;
                sim.RebuildLinks();
                Require((uint)sim.s.groomers<=4 && sim.GroomerCount<=sim.OpenSlopes,"Flotte de damage invalide");
                for(int i=0;i<4;i++)
                {
                    var pack=sim.Snow(i);
                    // Conserver les meilleurs équipements des anciens ateliers par piste.
                    sim.Snow(0).speed=Math.Max(sim.Snow(0).speed,pack.speed);
                    sim.Snow(0).width=Math.Max(sim.Snow(0).width,pack.width);
                    if(pack.Working && pack.bay==0)
                    {
                        if(sim.FreeBay()==0)sim.s.groomers=sim.GroomerCount+1;
                        pack.bay=sim.FreeBay();
                    }
                    pack.ResumeCircuit(i);
                    Require(pack.bay<=sim.GroomerCount && (pack.Working || pack.Dismounting ?
                        pack.bay>0 && sim.AssignedTrail(pack.bay-1)==i : pack.bay==0),"Place de dameuse invalide");
                }
                for (int i = 0; i < 4; i++)
                    Require(!sim.Snow(i).Working || !sim.s.visitors.Exists(v => v.trail == i && v.IsSkiing), "Dameuse sur piste occupée");
                sim.ValidateBus();
                // Une partie sauvegardée dans l'ancien virage reprend à la
                // même abscisse, sans bond à la première image ni nouveau gain.
                foreach(var g in sim.s.visitors)
                {
                    if(!g.IsSkiing || g.trail!=2 || g.position.z>22)continue;
                    var path=DomainLayout.Slope(2);
                    if((sim.SlopePoint(g,g.slopeDistance)-g.position).sqrMagnitude<.000001f)continue;
                    sim.PlaceOnSlope(g,path);
                    g.previousPosition=g.position;
                }
                sim.RealignRestaurant();
                sim.RealignHighReturns();
                sim.ValidateRestaurant();
                sim.ValidateLessons();
                sim.ValidatePool();
                sim.ValidateLink();
                sim.ValidateActivity(Facility.Luge);
                sim.ValidateActivity(Facility.Snowpark);
                sim.ValidateSorbiers();
                sim.ValidateSurface();
                if (save.version < 16) sim.RealignRope();
                // Les anciens carnets validaient aussi une simple ouverture de piste.
                // La saison suivante a remis les services à zéro, son historique reste intact.
                if (sim.Season == 1 && save.version < StationSave.SeparateProjectsVersion)
                    sim.s.upgraded = sim.Level(Facility.Restaurant) > 0 || sim.Families > 0 || Array.Exists(sim.s.increments, n => n > 0) ||
                        Array.Exists(sim.s.snow, pack => pack.speed > 1 || pack.width > 1);
                if (beforeBarriers)
                {
                    // Une ancienne partie peut être reprise au milieu du passage d'une voiture.
                    sim.s.version = StationSave.CurrentVersion;
                    sim.s.armTicks = new int[] { sim.NeedsArm(0) ? ArmTicks : 0, sim.NeedsArm(1) ? ArmTicks : 0 };
                }
                return sim;
            }
            catch (Exception ex) when (ex is NullReferenceException || ex is ArgumentException ||
                ex is IndexOutOfRangeException || ex is KeyNotFoundException || ex is OverflowException)
            {
                throw new InvalidDataException("Liens de station incomplets", ex);
            }
        }

        const int GuideUpgradeLimit = 400;

        static int GuideMarkers(int level) =>
            level <= 1 ? 0 : 1 + Math.Min(4, level / 25) + Math.Max(0, level / 100 - 1);

        // Seuls les trajets interrompus sous le Guide pouvaient porter ces primes.
        static bool LegacySeatComfort(int amount) =>
            amount <= 449 || amount <= 24490 && amount % 10 == 0;

        static StationSave ConvertGuideEconomy(StationSave original)
        {
            var save = original.Copy();
            for (int i = 0; i < save.increments.Length; ++i)
            {
                int rank = save.increments[i];
                if (rank == 0) continue;
                var axis = (UpgradeAxis)(1 + i / StationSave.AxisWidth);
                int subject = i % StationSave.AxisWidth;
                var f = subject < StationSave.Facilities ? (Facility)subject : Facility.Tickets;
                if (axis == UpgradeAxis.Speed && rank > 0 && rank < GuideUpgradeLimit && Supported(f, axis, 0))
                    save.increments[i] = Math.Min(rank, Balance.MaxLevel(f, axis) - 1);
                if ((axis == UpgradeAxis.Bumps || axis == UpgradeAxis.Slalom) &&
                    rank > 0 && rank < GuideUpgradeLimit && Balance.IsTrail(f))
                    save.increments[i] = GuideMarkers(rank + 1);
            }

            int primary = save.levels[(int)Facility.Turquoise];
            Require(primary >= 1 && primary <= GuideUpgradeLimit && save.active[(int)Facility.Turquoise] == primary,
                "Ancienne remontée des Mélèzes invalide");
            int seatsRank = primary >= 300 ? 5 : primary >= 200 ? 3 : primary >= 100 ? 2 : 1;
            save.levels[(int)Facility.Turquoise] = save.active[(int)Facility.Turquoise] = seatsRank;
            for (int lift = 0; lift < 3; lift++)
            {
                var f = LiftFacility(lift);
                int fare = Index(f, UpgradeAxis.Fare, 0);
                int owned = save.levels[(int)f];
                Require(owned >= 1 && owned <= Balance.MaxLevel(f) && (uint)save.increments[fare] < GuideUpgradeLimit,
                    "Ancienne capacité invalide");
                int earned = lift == 0 ? primary - 1 : 0;
                int gate = AlpineEconomy.Required(f, UpgradeAxis.Primary, owned - 1);
                save.increments[fare] = Math.Max(save.increments[fare], Math.Max(earned, gate - 1));
            }

            foreach (var chair in save.chairs)
            {
                int rank = chair.lift == Gondola ? (chair.Capacity - 2) / 2 : chair.Capacity - 1;
                Require((uint)chair.lift < 3 && rank >= 1 && Balance.Seats(chair.lift, rank) == chair.Capacity,
                    "Ancienne assise invalide");
                // Garder les indices des passagers et la phase. La flotte converge à vide.
                chair.visualLevel = chair.variant = rank;
            }
            foreach (var guest in save.visitors)
            {
                if (guest.bumpsLevel > 0 && guest.bumpsLevel <= GuideUpgradeLimit)
                    guest.bumpsLevel = 1 + GuideMarkers(guest.bumpsLevel);
                if (guest.slalomLevel > 0 && guest.slalomLevel <= GuideUpgradeLimit)
                    guest.slalomLevel = 1 + GuideMarkers(guest.slalomLevel);
            }
            return save;
        }

        void RetuneGuideLifts()
        {
            for (int lift = 0; lift < s.lines.Length; ++lift)
            {
                var line = s.lines[lift];
                line.startSpeed = line.speed;
                line.targetSpeed = Balance.Speed(lift, Level(LiftFacility(lift), UpgradeAxis.Speed));
                line.rampStart = Tick;
            }
        }

        // V18 and earlier sold Blue, the patrol post and Épicéas as one bundle.
        // Unbundle only the ownership: no debit, revenue or duplicate command.
        void MigrateBlueProjects()
        {
            int blue = (int)Facility.Blue;
            s.pisteurs = s.spruceTow = new StationSave.MountainProject
            {
                paid = s.levels[blue], active = s.active[blue],
                duration = s.durations[blue], end = s.ends[blue]
            };
        }

        void ValidateBlueProjects()
        {
            foreach (var f in new[] { Facility.Pisteurs, Facility.SpruceTow })
            {
                var p = Project(f);
                Require((uint)p.paid <= 1 && (uint)p.active <= p.paid && p.duration >= 0 &&
                    (p.paid != p.active ? p.duration > 0 && p.end > Tick && p.end - Tick <= p.duration
                        : p.end == 0), "Chantier de montagne incohérent");
            }
            int blue = (int)Facility.Blue;
            Require(s.spruceTow.paid <= s.levels[blue] && s.spruceTow.active <= s.active[blue] &&
                (s.spruceTow.end == 0 || s.spruceTow.end >= s.ends[blue]),
                "Téléski des Épicéas sans piste Bleue");
        }

        // Conserver les paiements en cours et raccorder les trajets au nouveau parvis.
        void RealignTicketLanes()
        {
            foreach (var g in s.visitors)
            {
                if ((uint)g.gate >= StationLayout.GateCount) continue;
                float lane = StationLayout.LaneX(g.gate);
                if (g.state == VisitState.WalkingToGate && g.route.Length > 0)
                    g.route[g.route.Length - 1].x = lane;
                else if (g.state == VisitState.Queueing || g.state == VisitState.Paying || g.state == VisitState.Inside)
                {
                    g.position.x = g.previousPosition.x = lane;
                    if (g.state == VisitState.Inside && g.route.Length > 0) g.route[0].x = lane;
                }
                else if (!g.rented && g.waypoint == 0 && g.route.Length > 0 &&
                    (g.state == VisitState.WalkingToRental || g.state == VisitState.WalkingToLift))
                    g.position.x = g.previousPosition.x = g.route[0].x = lane;
            }
        }

        // En v1, les moteurs et le prix du forfait dépendaient des seuls bâtiments.
        // On rétablit ces avantages une fois, sans recalculer les paiements déjà engagés.
        void RecoverV1Bonuses()
        {
            s.increments[Index(Facility.Turquoise, UpgradeAxis.Speed, 0)] = Math.Min(AlpineEconomy.SpeedLimit - 1, Level(Facility.Turquoise) - 1);
            if (Level(Facility.Orange) >= 3)
                s.increments[Index(Facility.Orange, UpgradeAxis.Speed, 0)] = AlpineEconomy.SpeedLimit - 1;
            int desks = ActiveLevel(Facility.Tickets);
            if (desks >= 3)
                for (int gate = 0; gate < 3; gate++)
                {
                    s.increments[Index(Facility.Tickets, UpgradeAxis.Fare, gate)] = 120 * (desks - 2);
                    if (desks == 4) s.increments[Index(Facility.Tickets, UpgradeAxis.Speed, gate)] = AlpineEconomy.SpeedLimit - 1;
                }
            foreach (var g in s.visitors)
                if (g.state == VisitState.Skiing) StartDescent(g);
        }

        static void Require(bool good, string message)
        {
            if (!good) throw new InvalidDataException(message);
        }

        static bool Valid(Vector3 p) => p.sqrMagnitude < 1000000f;

        void ValidateVisit(Visitor g, HashSet<long> orders)
        {
            foreach (var point in g.route) Require(Valid(point), "Trajet invalide");
            bool ticket = g.state >= VisitState.WalkingToGate && g.state <= VisitState.Paying;
            bool rental = g.state == VisitState.Inside && g.Gear == GearKind.None ||
                g.state >= VisitState.WalkingToRental && g.state <= VisitState.Renting;
            if (g.firstActivity != default)
            {
                Require(Balance.IsActivity(g.firstActivity) && Activity(g.firstActivity).level > 0 &&
                    g.paid && !g.cancelled && g.lift == -1, "Premier départ invalide");
                if (g.Direct)
                    Require(g.Gear != GearKind.None && g.queue == -1 &&
                        (g.state == VisitState.Inside && g.attraction == default ||
                         g.attraction == g.firstActivity && (g.state == VisitState.Activity ||
                          g.state == VisitState.Lesson && g.attraction == Facility.Rope ||
                          g.IsSkiing && g.attraction is Facility.Tow or Facility.Sorbiers)),
                        "Réservation de départ incohérente");
            }
            bool approach = g.state == VisitState.Inside && !rental && !g.Direct ||
                g.state == VisitState.WalkingToLift || g.state == VisitState.LiftQueue;
            int queue = ticket ? TicketQueue(g.gate) : rental ? RentalBase + g.desk :
                approach ? LiftBase + g.lift : -1;
            Require(g.queue == queue && (!ticket || GateBuilt(g.gate)) &&
                (!rental || g.paid && (uint)g.desk < RentalCount), "Réservation incohérente");
            bool service = g.state == VisitState.Paying || g.state == VisitState.Renting;
            bool inLine = service || g.state == VisitState.Queueing ||
                g.state == VisitState.RentalQueue || g.state == VisitState.LiftQueue;
            Require(inLine ? g.queueOrder > 0 && g.queueOrder <= s.nextQueue && orders.Add(g.queueOrder) &&
                g.queuedAt >= 0 && g.queuedAt <= Tick : g.queueOrder == 0, "Rang de file incohérent");
            // Une vente peut être terminée alors que la file suivante reste pleine.
            if (service)
                Require(g.serviceTicks > 0 && g.price > 0 && g.finishAt > 0 &&
                    (ticket ? g.paid : g.rented) == (Tick >= g.finishAt), "Vente incohérente");
            if(g.state==VisitState.Lesson && g.attraction==Facility.Rope)return;
            if(g.IsSkiing && g.attraction==Facility.Tow)return;
            if(g.IsSkiing && g.attraction==Facility.Sorbiers)
            {
                Require(g.paid && (g.completed || g.Direct) && !g.cancelled && g.Gear!=GearKind.None && g.trail==1 &&
                    g.rideStage==RideStage.Joining && g.slopeDistance>=SorbiersLine.Merge && s.sorbiers.level>0,"Retour de la télécabine invalide");
                return;
            }
            if (approach || g.state == VisitState.Lesson || g.state >= VisitState.Boarding && g.state <= VisitState.Skiing)
                Require(g.paid && !g.cancelled && !g.completed && g.Gear != GearKind.None &&
                    RouteOpen(g.trail) && (g.trail == 3 ? g.lift == 2 :
                    g.lift == 0 || g.trail == 2 && g.lift == 1), "Parcours de visite invalide");
        }

        void AdaptLegacySlopes(int version)
        {
            RoadPath red = null, black = null;
            foreach (var g in s.visitors)
            {
                // La version 6 terminait la marche au centre de la Noire.
                // Rejoindre à pied le point de départ de la voie déjà réservée.
                if (version == 6 && g.lift == Gondola && g.trail == 3 && g.state == VisitState.ToSlope &&
                    g.waypoint == 0 && g.route.Length == 1 &&
                    (g.route[0] - DomainLayout.Slope(3).Position(0)).sqrMagnitude < .000001f)
                    g.route[0] = SlopePoint(g, 0);
                if (!g.IsSkiing || (g.trail != 2 && g.trail != 3)) continue;
                var path = DomainLayout.Slope(g.trail);
                float d = g.slopeDistance;
                Require(d >= 0 && Valid(g.position), "Position du skieur invalide");
                // Les dernières stations de version 6 utilisaient déjà le tracé définitif.
                if (d <= path.Length && (SlopePoint(g, d) - g.position).sqrMagnitude < .000001f) continue;
                var old = g.trail == 2 ? (red ??= DomainLayout.EarlierSlope(2, version))
                                       : (black ??= DomainLayout.EarlierSlope(3, version));
                Require(d <= old.Length && (old.Position(d) - g.position).sqrMagnitude < 9f,
                    "Position du skieur invalide");
                // Garder la fraction de descente sans déclencher le paiement pendant la lecture.
                g.slopeDistance = Mathf.Min(path.Length, d / old.Length * path.Length);
                PlaceOnSlope(g, path);
                g.previousPosition = g.position;
            }
        }

        // Les Arolles ont gardé le même cycle de 84 s. La phase est stockée
        // en mètres, donc on conserve la fraction de tour et le manifeste.
        void AdaptGondolaDeparture(int version)
        {
            var cable = DomainLayout.Cable(Gondola);
            var line = s.lines[Gondola];
            // Certaines parties de préparation portent un ancien numéro malgré
            // un câble déjà à jour. Ne jamais leur imposer un second décalage.
            if (version >= 6 && !s.chairs.Exists(c => c.lift == Gondola &&
                !OnCable(c, cable, DomainLayout.Unload(Gondola)))) return;

            var previous = DomainLayout.EarlierGondola(out float high);
            Require(line.phase >= 0 && line.phase < previous.Length, "Phase de cabine invalide");
            if (version >= 6)
                foreach (var c in s.chairs)
                    if (c.lift == Gondola)
                        Require(OnCable(c, previous, high), "Ancienne position de cabine incohérente");
            line.phase = line.phase / previous.Length * cable.Length;
            foreach (var c in s.chairs)
            {
                if (c.lift != Gondola) continue;
                PositionChair(c, c.id % 100 - 1, cable);
                c.previousPosition = c.position;
            }
            var shift = cable.Position(0) - previous.Position(0);
            foreach (var g in s.visitors)
            {
                if (g.lift != Gondola) continue;
                if (g.state == VisitState.WalkingToLift && g.route.Length > 0)
                    g.route[g.route.Length - 1] = LiftEntrance(g);
                else if (g.state == VisitState.LiftQueue || g.state == VisitState.Boarding)
                {
                    g.position += shift;
                    g.previousPosition += shift;
                    if (g.state == VisitState.Boarding)
                    {
                        g.phaseOrigin += shift;
                        g.phaseTarget += shift;
                    }
                }
                else if (version >= 6 && g.IsRiding)
                {
                    var c = s.chairs.Find(chair => chair.id == g.chairId);
                    Require(c != null && c.lift == Gondola && (uint)g.seat < c.Capacity, "Cabine absente");
                    g.previousPosition = g.position = Anchor(c, g.seat);
                }
            }
        }

        bool OnCable(Chair c, RoadPath cable, float unload)
        {
            if (!(c.distance >= 0 && c.distance <= cable.Length) || !Valid(c.position)) return false;
            double offset = (c.id % 100 - 1) * (double)cable.Length / FleetSize(c.lift);
            double phase = (s.lines[c.lift].phase + offset) % cable.Length;
            float expected = c.lift == Gondola ? CabinDistance(phase, cable.Length, unload) : (float)phase;
            double diff = Math.Abs(c.distance - expected);
            return Math.Min(diff, cable.Length - diff) < .005 &&
                (c.position - cable.Position(c.distance)).sqrMagnitude < .0001f;
        }

        void RebuildLinks()
        {
            int[] fleet = new int[3];
            foreach (var c in s.chairs)
            {
                Require((uint)c.lift < 3 && c.id / 100 == c.lift && c.id % 100 > 0 &&
                    c.visualLevel >= 1 && c.visualLevel <= Level(LiftFacility(c.lift)) &&
                    c.visualLevel == Balance.VisualLevel(c.lift, c.visualLevel) &&
                    c.variant == Balance.Variant(c.lift, c.visualLevel) &&
                    c.id % 100 <= FleetSize(c.lift) && c.occupants.Length == Balance.Seats(c.lift, c.variant),
                    "Véhicule de remontée invalide");
                Require(OnCable(c, DomainLayout.Cable(c.lift), DomainLayout.Unload(c.lift)), "Phase de siège incohérente");
                seats.Add(c.id, c); fleet[c.lift]++;
            }
            for (int lift = 0; lift < 3; lift++)
            {
                var line = s.lines[lift];
                Require(fleet[lift] == FleetSize(lift) && line.phase >= 0 &&
                    line.phase < DomainLayout.Cable(lift).Length && line.speed > 0 && line.speed < 2 &&
                    line.startSpeed > 0 && line.startSpeed < 2 && line.targetSpeed > 0 && line.targetSpeed < 2 &&
                    line.rampStart >= 0 && line.rampStart <= Tick && line.boardings >= 0 && line.seatsOffered >= 0,
                    "Flotte incomplète");
            }
            Require((s.preferredTrail == -1 || RouteOpen(s.preferredTrail)) &&
                (uint)s.preferredParking < ActiveLevel(Facility.Parking), "Priorité incohérente");
            bool[] queued = new bool[3];
            foreach (var c in s.barrierCars)
            {
                int area = c.EntranceArea;
                Require(c.slot == -1 && area <= CurrentEntrance && !queued[area] &&
                    c.id > 0 && c.id < s.nextId && c.passengers.Length >= 1 && c.passengers.Length <= 4 &&
                    (uint)c.paint < 7 && (uint)c.slotDraw < (1 << 24) && (uint)c.approachTicks <= BrakeTicks &&
                    c.state == (c.approachTicks == BrakeTicks ? DriveState.Waiting : DriveState.Approaching),
                    "Voiture en attente invalide");
                float t = c.approachTicks / (float)BrakeTicks;
                Vector3 start = ApproachStart(area);
                var p = Vector3.Lerp(start, BarrierStop(area), t * (2f - t));
                Require((p - c.position).sqrMagnitude < .00001f && (c.forward - Vector3.forward).sqrMagnitude < .0001f &&
                    Math.Abs(c.routeDistance - (p.z - start.z)) < .001f &&
                    Math.Abs(c.distanceTravelled - c.routeDistance) < .001f, "Approche incohérente");
                queued[area] = true;
                vehicles.Add(c.id, c);
            }
            foreach (var c in s.cars)
            {
                Require(StationLayout.SlotOpen(c.slot, ActiveLevel(Facility.Parking)) && occupied[c.slot] == null &&
                    c.id > 0 && c.id < s.nextId && Valid(c.position) && c.passengers.Length >= 1 &&
                    c.passengers.Length <= 4 && (uint)c.paint < 7, "Place ou voiture invalide");
                Require((uint)c.approachTicks <= BrakeTicks + 84 && (c.approachTicks == 0 ||
                    c.state == DriveState.Arriving) && (c.state != DriveState.Arriving ||
                    (!queued[0] || c.slot >= 16) && (!queued[1] || c.slot >= 32)), "Deux voitures sur la même voie d'entrée");
                vehicles.Add(c.id, c); occupied[c.slot] = c;
                if (c.state == DriveState.Parked)
                {
                    Require((c.position - StationLayout.Bay(c.slot)).sqrMagnitude < .0001f, "Place incohérente");
                    parked++;
                }
                else
                {
                    c.route = RouteFor(c);
                    Require(moving == null && c.route != null && c.routeDistance >= 0 &&
                        c.routeDistance <= c.route.Length &&
                        (c.position - c.route.Position(c.routeDistance)).sqrMagnitude < .0001f,
                        "Voie commune en conflit");
                    moving = c;
                }
            }

            int busVisitors = 0;
            var orders = new HashSet<long>();
            foreach (var g in s.visitors)
            {
                if (g.ByBus)
                {
                    busVisitors++;
                    if (g.state == VisitState.InShelter) returningBusVisitors++;
                    if (g.busId == s.bus.charterId)
                    {
                        charterVisitors++;
                        if (g.state is VisitState.InBus or VisitState.BusReception or VisitState.BusPlatform) charterWaiting++;
                        if (g.state == VisitState.BusReception) ReceptionCount++;
                    }
                }
                bool group = g.ByBus ? g.carId == 0 && !g.together &&
                    g.state != VisitState.InCar && g.state != VisitState.BackInCar :
                    vehicles.ContainsKey(g.carId) && g.state != VisitState.BusReception && !g.schoolBus && (g.state <= VisitState.BackInCar || g.state >= VisitState.ToRestaurant);
                Require(g.id > 0 && g.id < s.nextId && !vehicles.ContainsKey(g.id) &&
                    group && Valid(g.position) && (uint)g.coat < 7 &&
                    (uint)g.state <= (uint)VisitState.BusReception && g.queue >= -1 && g.queue < lines.Length &&
                    g.waypoint >= 0 && g.waypoint <= g.route.Length && g.lift >= -1 && g.lift < 3 &&
                    g.trail >= -1 && g.trail < 4 && g.walkSpeed > 0 &&
                    g.price >= 0 && g.trailPriceCents >= 0 && g.bumpsLevel > 0 && g.slalomLevel > 0 &&
                    g.bumpsLevel <= AlpineEconomy.MarkerLimit && g.slalomLevel <= AlpineEconomy.MarkerLimit, "Visite invalide");
                ValidateVisit(g, orders);
                // Les sauvegardes antérieures ne promettaient aucune prime aux visites en cours.
                int comfort = g.seatComfortCents;
                Require(comfort == 0 || (g.trail >= 0 && g.trail < 3 && comfort > 0 &&
                    LegacySeatComfort(comfort)),
                    "Prime de confort invalide");
                if (g.IsSkiing)
                    Require(g.trail >= 0 && g.slopeDistance >= 0 && g.slopeDistance <= DomainLayout.Slope(g.trail).Length,
                        "Position du skieur invalide");
                clients.Add(g.id, g);
                RebuildLoan(g);
                if (g.queue >= 0)
                {
                    queueSizes[g.queue]++;
                    Require(queueSizes[g.queue] <= QueueCapacity(g.queue),
                        "File saturée");
                    if (g.queueOrder != 0) lines[g.queue].Add(g);
                }
                if(g.lift==Gondola && (g.IsRiding || g.state==VisitState.Boarding || g.state==VisitState.Unloading))
                {
                    Require(seats.TryGetValue(g.cabinChair,out var boat) && boat.lift==Gondola &&
                        (uint)g.cabinSeat<boat.Capacity && (uint)g.cabinOrder<boat.Capacity &&
                        (uint)g.exitOrder<boat.Capacity && (g.state==VisitState.Unloading ||
                        g.cabinChair==g.chairId && g.cabinSeat==g.seat), "Manifeste de cabine incohérent");
                }
                if (g.state == VisitState.Riding || g.state == VisitState.Boarding)
                {
                    Chair c = seats[g.chairId];
                    Require(c.occupants[g.seat] == g.id && g.lift == c.lift && g.queue == -1, "Assise invalide");
                }
                else Require(g.chairId == -1 && g.seat == -1, "Assise non libérée");
            }
            foreach (var line in lines)
            {
                line.Sort((a, b) => a.queueOrder.CompareTo(b.queueOrder));
                for (int i = 1; i < line.Count; i++)
                    Require(line[i].state != VisitState.Paying && line[i].state != VisitState.Renting,
                        "Service hors tête de file");
            }
            var passengers = new HashSet<int>();
            foreach (var c in vehicles.Values)
            {
                int returned = 0;
                foreach (int id in c.passengers)
                {
                    Visitor g = clients[id];
                    Require(passengers.Add(id) && g.carId == c.id, "Passager en double");
                    Require(!g.together || c.Visitors == 2, "Duo incomplet");
                    if (c.slot == -1 || c.state == DriveState.Arriving)
                        Require((g.state == VisitState.InCar || g.state == VisitState.BackInCar) &&
                            !g.paid && !g.rented && g.queue == -1 && g.loanNumber == 0, "Passager déjà admis");
                    if (g.state == VisitState.BackInCar) returned++;
                }
                Require(returned == c.returned && (returned == c.Visitors ||
                    c.state != DriveState.Reversing && c.state != DriveState.Leaving), "Retour de groupe incomplet");
            }
            Require(passengers.Count + busVisitors == clients.Count, "Groupe incomplet");
            foreach (var c in s.chairs)
                for (int i = 0; i < c.Capacity; i++)
                {
                    int id = c.occupants[i];
                    if (id == 0) continue;
                    Require(clients[id].chairId == c.id && clients[id].seat == i, "Assise en double");
                }
            // L'expiration de la fenêtre retire les lignes de tête dans l'ordre des ventes.
            long arrival=0;
            foreach(long tick in s.freeArrivals)
            {
                Require(tick>=arrival && tick<=Tick && tick>Tick-60*Balance.Hz,"Arrivée hors fenêtre");
                arrival=tick;
            }
            long declined=0;
            foreach(long tick in s.recentRefusals)
            {
                Require(tick>=declined && tick<=Tick && tick>Tick-60*Balance.Hz,"Refus hors fenêtre");
                declined=tick;
            }
            long previous = 0, amount = 0;
            foreach (var receipt in s.receipts)
            {
                Require((uint)receipt.unit<StationLayout.GateCount && (uint)receipt.serviceKey<=StationSave.ServiceCount && receipt.tick >= previous && receipt.tick <= Tick && receipt.tick > Tick - 120 * Balance.Hz &&
                    receipt.amountCents > 0 && (uint)receipt.fraction < 100 &&
                    (!receipt.doubled || (receipt.amountCents & 1) == 0), "Recette invalide");
                amount = checked(amount + receipt.amountCents);
                previous = receipt.tick;
            }
        }
    }
}
