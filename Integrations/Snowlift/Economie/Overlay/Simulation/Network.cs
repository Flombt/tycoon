using System;
using UnityEngine;
using static Snowlift.StationLayout;

namespace Snowlift
{
    public sealed partial class StationSimulation
    {
        static Facility LiftFacility(int lift) => (Facility)((int)Facility.Turquoise + lift);
        static Facility TrailFacility(int trail) => trail == 0 ? Facility.School :
            (Facility)((int)Facility.Blue + trail - 1);

        static bool LineExists(int lift)
        {
            var path = DomainLayout.Cable(lift);
            if (path == null || path.Length < 4f) return false;
            float unload = DomainLayout.Unload(lift);
            return unload > 0 && unload < path.Length &&
                (path.Position(0) - path.Position(path.Length)).sqrMagnitude < .001f;
        }

        bool LineReady(int lift) => seats.ContainsKey(lift * 100 + 1) && LineExists(lift);

        bool PathExists(int trail)
        {
            var slope = DomainLayout.Slope(trail);
            if (slope == null || slope.Length < 1f || !LineReady(trail == 3 ? 2 : 0)) return false;
            if (trail == 2 && !LineReady(1)) return false;
            var end = slope.Position(slope.Length);
            return end.z < 12f && Math.Abs(end.x) < (trail == 3 ? 18f : 16f);
        }

        public bool RouteOpen(int trail)
        {
            if ((uint)trail >= 4 || (trail >= 2 && Season < 2)) return false;
            if (trail > 0 && ActiveLevel(TrailFacility(trail)) == 0) return false;
            return PathExists(trail);
        }

        bool CanTravel(int trail)
        {
            int lift = trail == 3 ? 2 : 0;
            if (!RouteOpen(trail) || queueSizes[LiftBase + lift] >= Balance.LiftQueueSize) return false;
            // Keep the village flowing while the only run is maintained. The
            // lift queue can still fill but boarding waits for a safe trip.
            if (Snow(trail).Closed && (trail != 0 || RouteOpen(1))) return false;
            if (trail != 2) return true;
            // Une place sur Orange est promise dès le choix de la Rouge. Jusqu'au
            // changement de ligne, cette promesse est portée par le trajet sauvegardé.
            int reserved = queueSizes[LiftBase + 1];
            foreach (var g in s.visitors)
                if (g.trail == 2 && g.lift == 0 && !g.cancelled) reserved++;
            return reserved < Balance.LiftQueueSize;
        }

        bool PlanTrip(Visitor g)
        {
            if (!ChooseDeparture(g, out int chosen)) return false;
            if (g.Direct)
            {
                LeaveQueue(g);
                // Le numéro de piste identifie la sortie village empruntée au retour.
                g.trail = g.firstActivity == Facility.Tow ? 3 : 0;
                if (g.together)
                    foreach (int id in vehicles[g.carId].passengers) clients[id].together = false;
                return true;
            }
            g.trail = chosen;
            g.lift = chosen == 3 ? 2 : 0;
            if (g.together && g.lift == 0)
            {
                // L'espace latéral du quai n'accueille qu'un duo à la fois. Deux duos
                // croisés ne doivent pas y retenir chacun le partenaire de l'autre.
                foreach (var other in s.visitors)
                {
                    if (!other.together || other.carId == g.carId || other.queue != LiftBase ||
                        other.queueOrder != 0) continue;
                    foreach (int id in vehicles[g.carId].passengers) clients[id].together = false;
                    break;
                }
            }
            ReserveQueue(g, LiftBase + g.lift);
            return true;
        }

        public float LiftSpeed(int lift) => s.lines[lift].speed;
        float LineSpeed(int lift, float factor) => DomainLayout.Cable(lift).Length * Balance.Hz * factor /
            (balance.liftInterval[lift] * balance.liftCount[lift]);
        public float LiftMetersPerSecond(int lift) => LineReady(lift) ? LineSpeed(lift,LiftSpeed(lift)) : 0f;
        public float RideSeconds(int lift) => LineReady(lift) ? Duration(lift,LiftSpeed(lift)) : 0f;
        public float PreviewRideSeconds(int lift, int level) =>
            (uint)lift < 3 && level > 0 && level <= AlpineEconomy.SpeedLimit && LineReady(lift)
                ? Duration(lift,Balance.Speed(lift,level)) : 0f;

        float Duration(int lift,float factor)
        {
            if (factor <= 0f) return 0f;
            if (lift == Gondola) return Summit / factor;
            float speed = LineSpeed(lift,factor);
            return DisembarkAt(lift,speed) / speed;
        }

        // Le garde-corps est relevé 0,46 s avant le virage haut. Les assises extérieures
        // y avancent plus vite que la pince. On libère les voyageurs sur la tangente.
        float DisembarkAt(int lift)
            => DisembarkAt(lift,LiftMetersPerSecond(lift));
        static float DisembarkAt(int lift,float speed)
            => DomainLayout.Unload(lift)-(lift==Gondola ? 0f : .43f*speed);
        public int Boardings(int lift) => s.lines[lift].boardings;
        public int SeatsOffered(int lift) => s.lines[lift].seatsOffered;
        public int FleetSize(int lift) => lift > 0 && Season < 2 ? 0 : balance.liftCount[lift];
        public int SeatTarget(int lift) => Balance.Seats(lift, Balance.Variant(lift, Level(LiftFacility(lift))));
        public int UpdatedChairs(int lift)
        {
            int count = 0, target = Balance.VisualLevel(lift, Level(LiftFacility(lift)));
            foreach (var c in s.chairs) if (c.lift == lift && c.visualLevel == target) count++;
            return count;
        }

        void CreateFleet()
        {
            for (int lift = 0; lift < 3; lift++)
            {
                int count = FleetSize(lift);
                if (count == 0 || !LineExists(lift)) continue;
                var cable = DomainLayout.Cable(lift);
                var line = s.lines[lift];
                line.phase = .43 * cable.Length / count;
                for (int i = 0; i < count; i++)
                {
                    var c = new Chair
                    {
                        id = lift * 100 + i + 1, lift = lift, variant = 1,
                        occupants = new int[Balance.Seats(lift, 1)]
                    };
                    PositionChair(c, i, cable);
                    c.previousPosition = c.position;
                    s.chairs.Add(c); seats.Add(c.id, c);
                }
            }
        }

        void PositionChair(Chair c, int index, RoadPath cable)
        {
            c.previousPosition = c.position;
            double offset = index * (double)cable.Length / balance.liftCount[c.lift];
            c.distance = GuideDistance(c.lift,(s.lines[c.lift].phase + offset) % cable.Length,cable.Length);
            c.position = cable.Position(c.distance);
            c.forward = c.lift==Gondola && (c.distance==0 || c.distance==DomainLayout.Unload(Gondola)) ? Vector3.forward : cable.Direction(c.distance);
        }

        void AdvanceFleet()
        {
            for (int lift = 0; lift < 3; lift++)
            {
                if (FleetSize(lift) == 0 || !LineExists(lift)) continue;
                var line = s.lines[lift];
                line.speed = Mathf.Lerp(line.startSpeed, line.targetSpeed, (Tick - line.rampStart) / (float)Balance.SpeedRamp);
                line.phase = (line.phase + LiftMetersPerSecond(lift) / Balance.Hz) % DomainLayout.Cable(lift).Length;
            }

            for (int i = 0; i < s.chairs.Count; i++)
            {
                Chair c = s.chairs[i];
                float previous = c.distance;
                PositionChair(c, c.id % 100 - 1, DomainLayout.Cable(c.lift));
                if(c.lift==Gondola && c.Count!=0 && c.distance>=DomainLayout.Unload(Gondola))UnloadCabin(c);
                else if (c.Count != 0 && c.distance >= DisembarkAt(c.lift))
                {
                    int total=c.Count,visited=0;
                    for (int seat = 0; seat < c.Capacity; seat++)
                        if (c.occupants[seat] != 0)
                        {
                            int rank=c.lift==1?visited:total-1-visited;
                            Disembark(clients[c.occupants[seat]], c,rank);
                            visited++;
                        }
                }
                // Service the empty chair on its way around the lower bullwheel.
                // A just-purchased change still reaches the next free chair before dispatch.
                bool boarding = c.distance < previous;
                if (!boarding && c.distance < DomainLayout.Workshop(c.lift)) continue;
                var facility = LiftFacility(c.lift);
                int target = Balance.VisualLevel(c.lift, Level(facility));
                if (c.visualLevel != target && c.Count == 0)
                {
                    c.visualLevel = target;
                    c.variant = Balance.Variant(c.lift, target);
                    int count = Balance.Seats(c.lift, c.variant);
                    if (count != c.Capacity) c.occupants = new int[count];
                    Emit(StationEventKind.Replaced, facility, c.id);
                }
                if(boarding) { if(c.lift==Gondola) BoardCabin(c); else Board(c); }
            }
        }

        // Les deux colonnes de la file s'ouvrent en éventail sans changer de côté.
        // Dans la cabine les premiers arrivés s'installent sur la rangée avant.
        static int BoardingSeat(int lift, int rank, int capacity, bool reverse)
        {
            if (reverse)
            {
                int index = BoardingSeat(lift, rank, capacity, false);
                int width = lift == 2 ? capacity / 2 : capacity;
                return index / width * width + (width - 1 - index % width);
            }
            if (lift == 2)
            {
                if (capacity == 6) return rank switch { 0 => 4, 1 => 5, 2 => 3, 3 => 2, 4 => 0, _ => 1 };
                int row = capacity / 2;
                return (rank < row ? row : 0) + BoardingSeat(0, rank % row, row, false);
            }
            int middle = (capacity - 1) / 2;
            return rank % 2 == 0 ? middle - rank / 2 : middle + (rank + 1) / 2;
        }

        // Les skis sur neige permettent de glisser jusqu'aux repères du quai.
        const float ApproachSpeed = 4.5f;
        static float BoardingSpeed(Visitor g)
        {
            float toReader=Math.Abs(g.position.z-PassReader.Z(g.lift)+.18f);
            if(toReader<.72f)return Mathf.Lerp(1.34f,g.lift==Gondola?Passage:ApproachSpeed,
                Mathf.SmoothStep(0,1,(toReader-.42f)/.30f));
            if(g.lift==Gondola)return Passage;
            float distance = DomainLayout.StartZ(g.lift) - g.position.z;
            return Mathf.Lerp(g.walkSpeed, ApproachSpeed, Mathf.InverseLerp(0, 1.9f, distance));
        }

        Vector3 PlatformPoint(int lift,int rank)
        {
            var goal=BoardingTarget(lift,rank);
            if(lift==Gondola)return goal;
            var g=lines[LiftBase+lift][rank];
            float gate=PassReader.Z(lift);
            if(lift==1 && g.position.z<=gate+.57f)
            {
                // Le garde-corps commence 2,55 m avant le lecteur. Choisir la
                // colonne sur le parvis, la garder jusqu'au-delà du pupitre.
                float entry=gate-2.96f;
                if(g.position.z<entry && goal.z>entry)
                {
                    bool flip=SeatTarget(lift)>2 && (s.lines[lift].boardings&1)!=0;
                    return DomainLayout.Ground(PassReader.X(lift,(rank&1)^(flip?1:0)),entry);
                }
                if(g.position.z>=entry)
                {
                    int aisle=g.position.x<DomainLayout.LineX(lift)?0:1;
                    return DomainLayout.Ground(PassReader.X(lift,aisle),Mathf.Min(goal.z,gate+.63f));
                }
            }
            if(goal.z<gate-.38f || g.position.z>gate+.45f || goal.z<=g.position.z)return goal;
            bool reverse=SeatTarget(lift)>2 && (s.lines[lift].boardings&1)!=0;
            int lane=(rank&1)^(reverse?1:0);
            // Une fois entre les lecteurs, finir la traversée dans la même
            // voie avant de rejoindre la place affectée sur le siège.
            if(g.position.z>gate-1.08f)lane=g.position.x<DomainLayout.LineX(lift)?0:1;
            return DomainLayout.Ground(PassReader.X(lift,lane),Mathf.Min(goal.z,gate+.51f));
        }

        internal static float ApproachWindow(int lift, int seats, float speed)
        {
            if (lift == Gondola || seats < 3 || lift == 1 && seats < 5) return 5.85f;
            float walk = seats >= 7 ? 5.07f : seats >= 5 ? 4.12f : 3.04f;
            return Mathf.Max(5.85f, 3.47f / speed + walk);
        }

        Vector3 BoardingTarget(int lift, int rank)
        {
            if(lift==Gondola)return CabinQueue(rank);
            int capacity = SeatTarget(lift);
            // Après un départ impair, inverser les colonnes logiques pour que chaque
            // visiteur reste dans son couloir physique à la progression de la file.
            bool reverse = capacity > 2 && (s.lines[lift].boardings & 1) != 0;
            int column = reverse ? rank ^ 1 : rank;
            var line = lines[LiftBase + lift];
            // Après un départ partiel, deux rangs de la même colonne peuvent
            // viser la même voie avant que le précédent n'ait rejoint sa marque.
            if (lift == 1 && rank >= 2 && line[rank - 2].position.z < DomainLayout.StartZ(lift) - 2.45f &&
                line[rank].position.z > line[rank - 2].position.z - (capacity>=5 ? .56f : .64f))
                return line[rank].position;
            // Une dernière assise isolée ne peut pas prendre les deux membres du groupe.
            // Ne pas avancer le premier au-delà de la barrière s'il doit attendre le suivant.
            bool waitPair = lift == 0 && rank + 1 == capacity && line[rank].together &&
                rank + 1 < line.Count && line[rank + 1].carId == line[rank].carId;
            // Stay behind the guard while a piste is closed, including the
            // passengers queued behind a party waiting for its final lift.
            bool maintenance = false;
            for (int i = 0; i <= rank && i < capacity; i++)
                if (!ReadyTrail(line[i])) { maintenance = true; break; }
            waitPair |= maintenance;
            if (rank < capacity && !waitPair)
            {
                var cable = DomainLayout.Cable(lift);
                float left = cable.Length;
                foreach (var c in s.chairs)
                    if (c.lift == lift && cable.Length - c.distance < left) left = cable.Length - c.distance;
                float speed = LiftMetersPerSecond(lift);
                // Par très faible vitesse, l'arc intérieur peut à lui seul
                // représenter plus de cinq secondes. Inclure la marche depuis
                // le dernier rang, sinon aucun siège ne peut prendre la file.
                bool wide = lift == 0 && capacity >= 3 || lift == 1 && capacity >= 5;
                // Le quatrième rang doit encore franchir le lecteur avant
                // de rejoindre les places extérieures de la banquette.
                float window = ApproachWindow(lift, capacity, speed);
                if (left / speed < window)
                {
                    int slot = BoardingSeat(lift, rank, capacity, reverse);
                    var anchor = DomainLayout.Seat(lift, cable.Position(0), Vector3.forward, slot, capacity);
                    // La pince peut dépasser l'origine d'un pas avant le signal.
                    float guard = Mathf.Clamp(.385f + speed * .123f, .54f, .645f);
                    // Guard the inboard passenger against the last angled facet
                    // of a wide chair. Its corner arrives ahead of the clamp.
                    if(lift!=2)guard=Mathf.Max(guard,Mathf.Min(.646f,.54f+.071f*(DomainLayout.LineX(lift)-anchor.x-.4f)));
                    var g = lines[LiftBase + lift][rank];
                    float approach = DomainLayout.StartZ(lift) - g.position.z;
                    float stop = 3.78f + .43f * (capacity - 2) + (rank / 2) * .63f;
                    if (wide) stop = 5.61f + (rank / 2) * .58f;
                    float lead = slot >= (capacity + 1) / 2 && lift != 2 ? .89f : 1.38f;
                    // A long inboard turn crosses the approach sooner than the outer seat.
                    // Reserve the angular sector as well as the walk to the platform.
                    if(lift!=2 && capacity>=3)
                    {
                        float arc=slot<(capacity+1)/2?3.47f:2.55f;
                        lead=Mathf.Max(lead,arc/speed);
                    }
                    // Le ralentissement à la borne et l'espacement des rangs
                    // consomment une partie de la fenêtre d'embarquement.
                    // Une place libre ne justifie pas de traverser le virage.
                    if (wide && approach > 4.65f)
                        lead += .63f + (rank / 2) * .32f;
                    if (approach >= (wide ? 5.52f : stop - .02f) && left / speed < (approach + guard) / ApproachSpeed + lead)
                    {
                        var wait = DomainLayout.Queue(lift, column);
                        wait.z = DomainLayout.StartZ(lift) - stop;
                        return wait;
                    }
                    if (lift != 2 && anchor.x > DomainLayout.LineX(lift))
                        anchor.x += capacity == 2 ? .54f * Mathf.InverseLerp(1.36f, 3f, approach)
                            : .46f * Mathf.InverseLerp(1.6f, 3f, approach);
                    // Give late arrivals room to skirt the inside of a six-seat
                    // return. Rejoin the assigned centre before the yellow line.
                    if(capacity>=6 && anchor.x<DomainLayout.LineX(lift))
                        anchor.x+=.145f*Mathf.InverseLerp(1.45f,3.54f,approach);
                    // Les ailes de la banquette compacte se rejoignent par
                    // l'extérieur. Une trajectoire directe bute sur le voisin
                    // du rang précédent avant d'atteindre les deux dernières places.
                    if(capacity>=7 && rank>=4)
                        anchor.x+=Mathf.Sign(anchor.x-DomainLayout.LineX(lift))*.55f*
                            Mathf.InverseLerp(-.25f,1.52f,approach);
                    return anchor + Vector3.forward * guard;
                }
            }
            var marker = DomainLayout.Queue(lift, column);
            // The first row left behind must clear the full rotating bench,
            // including the unpaired lane of a three-place chair.
            if(lift!=2 && (rank>=capacity || waitPair))
            {
                float radius=DomainLayout.TurnRadius+capacity*DomainLayout.Pitch(lift,capacity)*.5f+.32f;
                float axis=DomainLayout.TurnRadius-.56f;
                float bound=DomainLayout.StartZ(lift)-Mathf.Sqrt(radius*radius-axis*axis);
                // Keep successive rows separate when the full queue is
                // behind the barrier, even with six-place rotating chairs.
                // Garder le chemin d'arrivée libre même avec six rangées
                // derrière le siège le plus large pendant le damage.
                if (maintenance)
                {
                    float last = DomainLayout.Queue(lift, Balance.LiftQueueSize - 1).z;
                    float pitch = Mathf.Min(.75f, (bound - last) / ((Balance.LiftQueueSize - 1) / 2));
                    bound -= (rank / 2) * pitch;
                }
                marker.z=Mathf.Min(marker.z,bound);
            }
            if (lift == 0 && capacity >= 3 || lift == 1 && capacity >= 5)
                marker.z = Mathf.Min(marker.z, DomainLayout.StartZ(lift) - (lift==1 ? 5.38f : 5.61f) - (rank / 2) * .58f);
            var current = line[rank].position;
            if (line[rank].together && rank == 0) return marker;
            // Une annulation isolée peut encore décaler les deux colonnes.
            if (Math.Abs(current.x - marker.x) > .72f)
            {
                if (rank % 2 == 0 && current.z < marker.z - .01f) marker.x = current.x;
                if (rank % 2 == 1 && line[rank - 1].position.z < marker.z - .05f) return current;
            }
            return marker;
        }

        static Vector3 Anchor(Chair c, int index) =>
            DomainLayout.Seat(c.lift, c.position, c.forward, index, c.Capacity);

        static bool Ready(Visitor g, Chair c, int seat)
        {
            Vector3 clearance = g.position - Anchor(c, seat);
            return Math.Abs(clearance.x) <= .045f && clearance.z >= .45f && clearance.z <= .65f;
        }

        void Board(Chair c)
        {
            if (c.lift == 1 && !RouteOpen(2) || c.lift == 2 && !RouteOpen(3)) return;
            var line = lines[LiftBase + c.lift];
            s.lines[c.lift].seatsOffered += c.Capacity;
            bool reverse = c.Capacity > 2 && (s.lines[c.lift].boardings & 1) != 0;
            for (int rank = 0; rank < c.Capacity && line.Count != 0; rank++)
            {
                int seat = BoardingSeat(c.lift, rank, c.Capacity, reverse);
                if (c.occupants[seat] != 0) continue;
                Visitor g = line[0];
                if (!ReadyTrail(g) || g.state != VisitState.LiftQueue || g.Gear == GearKind.None) break;
                if (g.together && c.lift == 0)
                {
                    var group = vehicles[g.carId].passengers;
                    var friend = clients[group[0] == g.id ? group[1] : group[0]];
                    if (!friend.cancelled && friend.state < VisitState.Boarding &&
                        (friend.lift == -1 || friend.lift == c.lift))
                    {
                        if (friend.state != VisitState.LiftQueue || !ReadyTrail(friend) || c.Capacity - rank < 2) break;
                        int next = BoardingSeat(c.lift, rank + 1, c.Capacity, reverse);
                        if (!Ready(g, c, seat) || !Ready(friend, c, next)) break;
                        Attach(g, c, seat, false);
                        Attach(friend, c, next, false);
                        rank++;
                        continue;
                    }
                }
                if (!Ready(g, c, seat)) break;
                Attach(g, c, seat, false);
            }
        }

        void Attach(Visitor g, Chair c, int seat, bool seeded)
        {
            // Un signal rejoué ou un second candidat ne peut ni voler l'assise ni rouvrir une visite.
            if ((uint)seat >= c.Capacity || g.chairId >= 0 || c.occupants[seat] != 0 || g.cancelled ||
                g.lift != c.lift || (!g.hasSkis && !g.HasSnowboard) || !RouteOpen(g.trail) ||
                (!seeded && (g.state != VisitState.LiftQueue || g.queue != LiftBase + c.lift))) return;
            if (!seeded)
            {
                CountWait(g); LeaveQueue(g); s.lines[c.lift].boardings++;
            }
            c.occupants[seat] = g.id;
            // Le passage sur Orange ne remplace pas le confort acquis sur Turquoise.
            if (c.lift == 0) g.seatComfortCents = SeatComfortCents(Level(Facility.Turquoise));
            g.chairId = c.id; g.seat = seat; g.segment++;
            g.state = seeded ? VisitState.Riding : VisitState.Boarding;
            g.phaseStart = Tick; g.phaseOrigin = g.position;
            g.phaseTarget = Anchor(c, seat);
            g.transition = seeded ? 1f : 0f;
            if (seeded)
            {
                g.position = g.previousPosition = Anchor(c, seat);
                g.forward = c.forward;
            }
            else Credit(g.id, StationEventKind.Boarded, LiftFacility(c.lift), FareCents(LiftFacility(c.lift)));
        }

        void ReleaseSeat(Visitor g)
        {
            if (g.chairId < 0) return;
            var c = seats[g.chairId];
            if (c.occupants[g.seat] == g.id) c.occupants[g.seat] = 0;
            g.chairId = -1; g.seat = -1;
        }

        void Disembark(Visitor g, Chair c,int rank)
        {
            if (g.state != VisitState.Riding || g.chairId != c.id) return;
            g.phaseOrigin = Anchor(c, g.seat);
            g.phaseTarget = DomainLayout.Exit(c.lift) + Vector3.right *
                Mathf.Clamp(g.phaseOrigin.x - DomainLayout.LineX(c.lift), -2.10f, 2.10f);
            if (c.lift == 2)
                g.phaseTarget += Vector3.forward * (g.seat < c.Capacity / 2 ? -.47f : .47f);
            g.skiLane = (g.seat % 3 - 1) * .83f;
            // Stagger entry to the shared turn only after everyone is clear.
            int delay = c.lift==2 ? g.seat/3*Balance.Hz : c.lift==0 && g.trail==2 ? 29 + rank*15 : Mathf.RoundToInt((TurnPoint(c.Capacity,c.lift)-1.8f)*7.6f)+1+rank*15;
            g.trailAt = Tick + Balance.UnloadingTicks + delay;
            if(c.lift!=2)g.route=ApronPath(g,c.Capacity);
            g.waypoint=0;
            g.state = VisitState.Unloading;
            g.phaseStart = Tick; g.transition = 0; g.segment++;
            ReleaseSeat(g);
            Emit(StationEventKind.Unloaded, LiftFacility(c.lift), g.id);
        }

        void Ride(Visitor g)
        {
            if(g.lift==Gondola){RideCabin(g);return;}
            if (g.state == VisitState.Unloading)
            {
                g.transition = Mathf.Clamp01((Tick - g.phaseStart) / (float)Balance.UnloadingTicks);
                float progress=g.transition;
                if(g.lift!=2)
                {
                    // Start at the tangent speed of this particular seat, even on an
                    // outer curve. Blend out towards the skier's own pace on the apron.
                    float delta=g.phaseTarget.z-g.phaseOrigin.z;
                    float lineSpeed=LiftMetersPerSecond(g.lift);
                    float arc=g.phaseOrigin.z>=DomainLayout.EndZ(g.lift)-.09f?
                        1f+(g.phaseOrigin.x-DomainLayout.LineX(g.lift))/DomainLayout.TurnRadius:1f;
                    float interval=Balance.UnloadingTicks*StepSeconds/Mathf.Max(.01f,delta);
                    float enter=Mathf.Clamp(1f-1.026f*lineSpeed*arc*interval,0,.68f);
                    float leave=Mathf.Clamp(1f-3.98f*interval,-.38f,.16f);
                    float rest=1-progress;
                    progress+=progress*rest*(leave*progress-enter*rest);
                }
                g.position = Vector3.Lerp(g.phaseOrigin, g.phaseTarget, progress);
                g.forward = Vector3.forward;
                if (g.transition < 1f) return;
                int count=g.lift==0 ? g.trail==2 ? 1 : 14 : 7;
                var exit=g.lift==2 ? new[] { SlopePoint(g,0) } :
                    g.route==null || g.route.Length!=count ? ApronPath(g,SeatTarget(g.lift)) : g.route;
                Walk(g, VisitState.ToSlope, exit);
                return;
            }
            var c = seats[g.chairId];
            g.transition = Mathf.Clamp01((Tick - g.phaseStart) / (float)Balance.BoardingTicks);
            if (g.state == VisitState.Riding || g.transition >= 1f)
            {
                g.transition = 1;
                g.state = VisitState.Riding;
                g.position = Anchor(c, g.seat);
            }
            else
            {
                // Rattrapage par l'avant dans le repère mobile de la banquette. La pente
                // initiale compense sa vitesse, puis la vitesse relative s'annule à l'assise.
                Vector3 gap = g.phaseOrigin - g.phaseTarget;
                float travel = LiftMetersPerSecond(c.lift) * (Balance.BoardingTicks * StepSeconds);
                float slope = Mathf.Clamp(travel / Mathf.Max(.001f, gap.z), 1f, 3f);
                float t = g.transition, rest = 1 - t;
                g.position = Anchor(c, g.seat) + gap * (rest * rest * (1f + (2f - slope) * t));
            }
            g.forward = c.forward;
        }

        internal Vector3 SlopePoint(Visitor g, float distance) =>
            DomainLayout.RunPoint(g.trail, distance, g.skiLane, g.id, BumpsCount(g.trail), SlalomCount(g.trail), Snow(g.trail));

        void PlaceOnSlope(Visitor g, RoadPath path)
        {
            g.position = SlopePoint(g, g.slopeDistance);
            // Une paire de skis de 1,26 m reste tangente à la neige entre talon et spatule.
            var before = SlopePoint(g, Mathf.Max(0, g.slopeDistance - .63f));
            var after = SlopePoint(g, Mathf.Min(path.Length, g.slopeDistance + .63f));
            g.forward = (after - before).normalized;
        }

        // La sauvegarde repère toujours le skieur sur l'axe du ruban. Un même pas axial
        // donne des trajets différents à l'intérieur et à l'extérieur du virage.
        // Corriger l'avance par la corde réellement parcourue, à l'échelle d'un seul tick.
        float SkiAdvance(Visitor g, RoadPath path, float step)
        {
            float start = g.slopeDistance;
            float low = 0, high = path.Length - start;
            float trial = Mathf.Min(step, high);
            bool bounded = false;
            for (int i = 0; i < 20; i++)
            {
                float d = Mathf.Min(path.Length, start + trial);
                var p = SlopePoint(g, d);
                float chord = (p - g.position).magnitude;
                if (Math.Abs(chord - step) < .00001f) return d;
                if (chord < step)
                {
                    if (d >= path.Length) return path.Length;
                    low = trial;
                }
                else { high = trial; bounded = true; }
                // L'estimation proportionnelle suffit dans la plupart des virages.
                // En épingle, réduire l'intervalle par dichotomie dès qu'il est borné.
                float next = trial * step / Mathf.Max(.000001f, chord);
                if (!bounded) trial = Mathf.Min(high, i < 4 ? next : 1.35f * trial);
                else trial = i < 4 && next > low && next < high ? next : (low + high) * .5f;
            }
            return Mathf.Min(path.Length, start + low);
        }

        void StartDescent(Visitor g)
        {
            var f = TrailFacility(g.trail);
            g.bumpsLevel = Level(f, UpgradeAxis.Bumps);
            g.slalomLevel = Level(f, UpgradeAxis.Slalom);
            g.trailPriceCents = ArrivalCents(f, g.seatComfortCents);
            g.state = VisitState.Skiing;
        }

        void Ski(Visitor g)
        {
            if(g.OnLink){AdvanceLink(g);return;}
            // Sur la piste voisine, ralentir juste en amont du chemin réservé.
            if(g.trail<=1 && FrontReserved && g.position.z<12.93f){g.speed=0;return;}
            RoadPath path = DomainLayout.Slope(g.trail);
            float remaining = path.Length - g.slopeDistance;
            float max = (6.4f + g.trail * 1.2f) *
                (1f - (.08f * (g.bumpsLevel - 1) + .07f * (g.slalomLevel - 1)) / (AlpineEconomy.MarkerLimit - 1));
            float accelerating = Mathf.Sqrt(Press*Press + g.slopeDistance * 4.1f);
            float braking = Mathf.Sqrt(.81f + 4.6f * remaining);
            float target = Mathf.Min(max, Mathf.Min(accelerating, braking));
            var previous = g.position;
            float before = g.slopeDistance;
            if (g.trail <= 1 && remaining < 14f)
            {
                // Dans le couloir de freinage la Bleue, l'École et le départ
                // des Épicéas convergent. Garder la sortie du virage libre
                // jusqu'à ce que le skieur précédent ait quitté la jonction.
                float room = remaining;
                float limit = target * target;
                foreach (var other in Nearby(g))
                {
                    if (other == g || other.trail > 1) continue;
                    if (other.IsSkiing && !other.OnLink)
                    {
                        float left = DomainLayout.Slope(other.trail).Length - other.slopeDistance;
                        if (left > remaining || left == remaining && other.id > g.id) continue;
                        if (other.trail == g.trail)
                        {
                            // Le skieur de tête avance lui aussi. Ne pas freiner
                            // un duo qui descend à allure égale sur deux voies.
                            float gap = remaining - left - 1.18f;
                            room = Mathf.Min(room, gap);
                            float follow = other.speed + 3f * Mathf.Max(0, gap);
                            limit = Mathf.Min(limit, follow * follow);
                        }
                        else if (left < 3.2f)
                        {
                            room = Mathf.Min(room, remaining - 3.25f);
                            limit = Mathf.Min(limit, 4.6f * (remaining - 3.25f));
                        }
                    }
                    else if (FirstReturn(other) && other.trail == g.trail)
                    {
                        // Au déchaussage sur la même voie, laisser s'éloigner
                        // le marcheur sans immobiliser le suivant à trois mètres.
                        if ((other.position - g.position).sqrMagnitude < .64f) room = 0;
                    }
                    else if (FirstReturn(other) && other.position.z > 7.24f && other.position.x > 8f ||
                             other.loop == LoopPhase.Approach && other.linkDistance < 2.1f)
                    {
                        room = Mathf.Min(room, remaining - 3.25f);
                        limit = Mathf.Min(limit, 4.6f * (remaining - 3.25f));
                    }
                }
                if (room < remaining && room <= .001f) { g.speed = 0; return; }
                if (room < remaining) target = Mathf.Sqrt(Mathf.Max(0, limit));
                g.slopeDistance = Mathf.Min(g.slopeDistance + room, SkiAdvance(g, path, target * StepSeconds));
            }
            else g.slopeDistance = SkiAdvance(g, path, target * StepSeconds);
            var trick=new SnowTrick(g,BumpsCount(g.trail));
            if(!trick.Air(g.slopeDistance))Snow(g.trail).Track(g, before, SlalomCount(g.trail));
            PlaceOnSlope(g, path);
            g.speed = (g.position - previous).magnitude * Balance.Hz;
            if(g.attraction!=Facility.Tow && g.attraction!=Facility.Sorbiers && trick.Active && before<trick.end && g.slopeDistance>=trick.end)
                Credit(g.id,StationEventKind.Trick,TrailFacility(g.trail),100);
            if (g.slopeDistance < path.Length) return;
            if(g.attraction==Facility.Tow){EndSurfaceRun(g);return;}
            if(g.attraction==Facility.Sorbiers)
            {
                s.sorbiers.completed++;
                g.attraction=default;
                g.rideStage=default;
                g.model=g.course=g.linePlace=g.window=0;
                g.along=g.bank=0;
                if (g.Direct) FinishFirstActivity(g);
                else if(!TryActivity(g))AfterSlope(g);
                return;
            }
            if(g.completed)return;
            if(g.trail==1 && g.loop==LoopPhase.Encore)
            {
                g.loop=LoopPhase.Finished;
                s.extraRuns++;
            }
            else if(g.trail==1 && TryLink(g))
            {
                Snow(1).FinishRun(Tick);
                return;
            }
            g.completed = true;
            s.runs[g.trail]++; s.seasonRuns[g.trail]++;
            Snow(g.trail).FinishRun(Tick);
            Credit(g.id, StationEventKind.Descent, TrailFacility(g.trail), g.trailPriceCents);
            if (g.trail < 2 && (TrySorbiers(g) || TryActivity(g))) return;
            AfterSlope(g);
        }

        void AfterSlope(Visitor g)
        {
            g.state = VisitState.Skiing;
            if (!g.rented) { ReturnToCar(g); return; }
            if (AtParkExit(g))
            {
                Walk(g, VisitState.ReturningSkis, new[] {
                    Point(-11.4f,3.72f,.12f), Point(-4.95f,3.72f,.12f),
                    Point(-4.95f,7.34f,.12f), Point(-4.2f,7.77f,.12f) });
                return;
            }
            // En saison 2, garder les piétons à l'est de l'arrivée École,
            // puis laisser 48 cm au client qui a déjà rendu ses skis.
            Walk(g, VisitState.ReturningSkis, g.trail >= 2
                ? HighReturn()
                : new[] { Point(Season > 1 ? 8.15f : 7.5f, 5.65f, .12f),
                    Point(-3.72f, 5.65f, .12f),
                    Point(-3.72f, 7.04f, .12f), Point(-4.2f, 7.77f, .12f) });
        }
    }
}
