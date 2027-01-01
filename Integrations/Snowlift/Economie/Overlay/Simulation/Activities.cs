using System;
using UnityEngine;
using static Snowlift.StationLayout;
using static Snowlift.CourseMarks;

namespace Snowlift
{
    [Serializable]
    public sealed class ActivityState
    {
        public int level, line = 1, speed = 1, second, ride = 1, stands;
        public int peak;
        public int size=1, count=1, gates=1, fare=1, terminals=1;
        public long lost, sold, completed, end, release;
        public UpgradeAxis building;
        internal ActivityState Copy() => (ActivityState)MemberwiseClone();
        internal static readonly UpgradeAxis[] Axes = { UpgradeAxis.Primary, UpgradeAxis.Line,
            UpgradeAxis.Speed, UpgradeAxis.SecondDesk, UpgradeAxis.Ride, UpgradeAxis.Stands };
        internal static int Index(UpgradeAxis axis) => Array.IndexOf(Axes,axis);
        public int Current(UpgradeAxis axis) => axis switch
        {
            UpgradeAxis.CabinSize=>size, UpgradeAxis.CabinCount=>count, UpgradeAxis.CableSpeed=>speed,
            UpgradeAxis.CabinQueue=>line, UpgradeAxis.Gates=>gates, UpgradeAxis.CabinFare=>fare, UpgradeAxis.Terminals=>terminals,
            UpgradeAxis.Primary => level, UpgradeAxis.Line => line, UpgradeAxis.Speed => speed,
            UpgradeAxis.SecondDesk => second, UpgradeAxis.Ride => ride, UpgradeAxis.Stands => stands, _ => 0
        };
        public int Paid(UpgradeAxis axis) => Current(axis) + (end != 0 && building == axis ? 1 : 0);
        const int WorkTicks = 72;
        internal float Progress(long tick) => end == 0 ? 1 : Mathf.Clamp01(1 - (end-tick)/(float)WorkTicks);
        internal void Build(UpgradeAxis axis,long tick) { building=axis; end=tick+WorkTicks; }
        internal void Finish()
        {
            switch(building)
            {
                case UpgradeAxis.CabinSize: size++; break;
                case UpgradeAxis.CabinCount: count++; break;
                case UpgradeAxis.CableSpeed: speed++; break;
                case UpgradeAxis.CabinQueue: line++; break;
                case UpgradeAxis.Gates: gates++; break;
                case UpgradeAxis.CabinFare: fare++; break;
                case UpgradeAxis.Terminals: terminals++; break;
                case UpgradeAxis.Primary: level++; break;
                case UpgradeAxis.Line: line++; break;
                case UpgradeAxis.Speed: speed++; break;
                case UpgradeAxis.SecondDesk: second++; break;
                case UpgradeAxis.Ride: ride++; break;
                case UpgradeAxis.Stands: stands++; break;
            }
            end=0;
        }
        public static int Places(int n) => n switch {1=>4,2=>6,3=>8,4=>11,5=>14,_=>0};
        public static int Ticks(int n) => n switch {1=>270,2=>225,3=>180,4=>150,_=>120};
        [NonSerialized] internal bool isSorbiers, surface;
        public int Capacity => level==0 ? 0 : surface ? SurfaceLine.Places[line].Length : isSorbiers ? SorbiersLine.Places(line) : Places(line);
        public int Booth => second>0 ? 3 : speed>2 ? 2 : 1;
        public int Fence => line==1 ? 1 : line<=3 ? 2 : 3;
    }

    internal static class ActivityLayout
    {
        // Le repère FBX fait face à +Z. Un demi-tour place la façade côté vallée.
        public static Vector3 Origin(Facility f) => f==Facility.Luge?Point(34,-24,-.015f):Point(-50,-22,-.015f);
        // Les deux files s'ouvrent sur le chemin qui descend entre les gradins
        // et la luge. Les visiteurs le suivent également au retour.
        internal const float Lane=47.5f;
        internal static readonly RoadPath LugeReturn=new RoadPath(new[]{
            Point(31.35f,-30.98f,.06f),Point(31.35f,-34.9f,.07f),
            Point(33.05f,-36.45f,.08f),Point(47.54f,-36.45f,.08f),
            Point(Lane+.65f,-35.82f,.07f),Point(Lane+.48f,-34.85f,.07f),
            Point(Lane+.41f,-24.85f,.07f)},1.35f);
        internal static Vector3[] Walkway(Facility f,int fence=1)
        {
            var line=Line(f);
            if(f==Facility.Luge)
            {
                // Rejoindre l'ouverture depuis l'allée devant la file. La grande
                // file s'ouvre à droite, sur la deuxième rangée.
                float x=line.x+(fence switch {1=>-5.1f,2=>-8.55f,_=>1.35f});
                float z=fence==3?line.z-1.04f:line.z;
                return new[]{Point(9.85f,6.6f,.12f),Point(9.85f,-4.95f,.12f),
                    Point(Lane,-4.95f,.07f),Point(Lane,line.z-3.1f,.07f),
                    Point(x,line.z-3.1f,.02f),Point(x,line.z-1.95f,.02f),Point(x,z,.02f)};
            }
            if(f==Facility.Snowpark)
            {
                var route=new System.Collections.Generic.List<Vector3>(BusLayout.WestWalk.Length+5)
                {
                    Point(9.65f,5.2f,.12f),Point(9.65f,3.33f,.12f)
                };
                for (int i=0; i<BusLayout.WestWalk.Length; i++)
                    route.Add(BusLayout.WestWalk[i] + Vector3.forward * (i==0 ? 0 : .18f));
                route.Add(Point(-36.6f,line.z-3.1f,.07f));
                float x=line.x+(fence switch {1=>-5.1f,2=>-8.55f,_=>1.35f});
                float z=fence==3?line.z-1.04f:line.z;
                route.Add(Point(x,line.z-3.1f,.07f));
                route.Add(Point(x,line.z-1.95f,.07f));
                route.Add(Point(x,z,.07f));
                return route.ToArray();
            }
            return new[]{Point(9.85f,6.6f,.12f),Point(9.85f,-4.95f,.12f),
                Point(Lane,-4.95f,.07f),Point(Lane,line.z-3.1f,.07f),
                Point(line.x-3,line.z-3.1f,.07f),Point(line.x-3,line.z-1.95f,.07f)};
        }
        public static Vector3 World(Facility f,Vector3 p) => Origin(f)+Offset(p);
        public static Vector3 Offset(Vector3 p) => new Vector3(-p.x,p.y,-p.z);
        static Vector3[] Pads(Facility f) => f==Facility.Luge?Luge_N1_Place:Snowpark_N1_Place;
        public static Vector3 Booth(Facility f) => World(f,Pads(f)[1]);
        public static Vector3 Line(Facility f) => World(f,Pads(f)[0]);
        public static Vector3 Place(Facility f,int fence,int i) =>
            Line(f)+Offset((fence==1 ? File_N1_Place : fence==2 ? File_N2_Place : File_N3_Place)[i]);
        public static Vector3 Client(Facility f,int booth,int i) =>
            Booth(f)+Offset((f==Facility.Snowpark ? (booth==3 ? GuichetPark_N3_Client : booth==2 ? GuichetPark_N2_Client : GuichetPark_N1_Client) : booth==3 ? GuichetLuge_N3_Client : booth==2 ? GuichetLuge_N2_Client : GuichetLuge_N1_Client)[i]);
        public static Vector3 Agent(Facility f,int booth,int i) =>
            Booth(f)+Offset((f==Facility.Snowpark ? (booth==3 ? GuichetPark_N3_Guichetier : booth==2 ? GuichetPark_N2_Guichetier : GuichetPark_N1_Guichetier) : booth==3 ? GuichetLuge_N3_Guichetier : booth==2 ? GuichetLuge_N2_Guichetier : GuichetLuge_N1_Guichetier)[i]);
        static RoadPath Path(Vector3[] points) => new RoadPath(Array.ConvertAll(points,Offset),.055f);
        static readonly RoadPath[] slides={Path(Luge_N1_Trajet),Path(Luge_N2_Trajet),Path(Luge_N3_Trajet)};
        static readonly RoadPath[] belts={Path(Luge_N1_Tapis),Path(Luge_N2_Tapis),Path(Luge_N3_Tapis)};
        // Profil cubique ajusté sur la bande centrale de chaque modèle, entre les deux repères FBX.
        static readonly RoadPath[] parkBelts={
            ParkBelt(Snowpark_N1_Tapis,1.945f,.749f),
            ParkBelt(Snowpark_N2_Tapis,4.678f,2.030f),
            ParkBelt(Snowpark_N3_Tapis,7.879f,3.587f)
        };
        static RoadPath ParkBelt(Vector3[] ends,float curve,float offset)
        {
            var points=new Vector3[41];
            for(int i=0;i<points.Length;i++)
            {
                float t=i/(float)(points.Length-1);
                points[i]=Vector3.Lerp(ends[0],ends[1],t);
                points[i].y+=t*(1-t)*(curve*t-offset);
            }
            return Path(points);
        }
        static readonly RoadPath[,] runs={
            {Path(Snowpark_N1_LigneSaut),Path(Snowpark_N1_LigneRail),null},
            {Path(Snowpark_N2_LigneSaut),Path(Snowpark_N2_LigneRail),Path(Snowpark_N2_LigneBosses)},
            {JumpRun(),RailRun(),HalfPipe()}
        };
        static readonly RoadPath[,] summit=SummitPaths();
        public static RoadPath Summit(int level,int course) => summit[level-1,course];
        public const float TurnDepth=2.65f;
        static RoadPath[,] SummitPaths()
        {
            var paths=new RoadPath[3,3];
            for(int n=0;n<3;n++)
            {
                var belt=parkBelts[n];
                var top=belt.Position(belt.Length);
                for(int c=0;c<3;c++)
                {
                    if(runs[n,c]==null)continue;
                    var start=runs[n,c].Position(0);
                    // Dépasser le toit et le mât du drapeau avant de prendre le virage.
                    float back=top.z+TurnDepth;
                    float snow=start.y+.055f;
                    paths[n,c]=new RoadPath(new[]{
                        top,new Vector3(top.x,top.y,back),
                        new Vector3(5.35f,snow,back),
                        new Vector3(start.x,snow,back),
                        new Vector3(start.x,snow,top.z+.55f),start
                    },1.35f);
                }
            }
            return paths;
        }
        static RoadPath JumpRun()
        {
            // La ligne importée suit la crête du pipe. Longer son flanc extérieur,
            // puis rejoindre l'axe du tremplin une fois le mur dépassé.
            var line=(Vector3[])Snowpark_N3_LigneSaut.Clone();
            for(int i=0;i<20;i++)
            {
                line[i].x=Mathf.SmoothStep(3.66f,line[i].x,Mathf.InverseLerp(-6.4f,-4f,line[i].z));
                if(i<16)line[i].y=Snowpark_N3_LigneRail[i].y;
            }
            // Garder les skis au-dessus du bord du coussin jusqu'à la réception.
            line[41].y=1.34f;
            line[42].y=1.11f;
            line[43].y=.69f;
            line[44].y=.18f;
            return Path(line);
        }
        static RoadPath RailRun()
        {
            // Le deuxième rail est décalé de 20 cm par rapport au premier.
            var line=(Vector3[])Snowpark_N3_LigneRail.Clone();
            for(int i=30;i<line.Length;i++)
            {
                line[i].x=Mathf.SmoothStep(-3.5f,-3.3f,(i-29)/3f);
                if(i<33 || i>41)continue;
                float dz=line[i].z-2.36f;
                line[i].y=1.82f-.207f*dz*dz;
            }
            // L'extrémité du premier rail dépasse le repère importé.
            // Garder les skis au-dessus du rebord en amorçant la réception.
            line[27].y=2.24f;
            line[28].y=1.86f;
            line[30].y=1.73f;
            line[31].y=1.75f;
            line[32].y=1.67f;
            line[42].y=.32f;
            return Path(line);
        }
        static RoadPath HalfPipe()
        {
            // Le profil longitudinal est celui du fond. Les murs ajoutent le dévers.
            var result=new System.Collections.Generic.List<Vector3>();
            var spine=Snowpark_N3_LigneBosses;
            for(int i=0;i<spine.Length;i++)
            {
                if(i<2 || i>=14)
                {
                    var point=spine[i];
                    if(i<=16)point.x=Mathf.SmoothStep(0,point.x,(i-13)/4f);
                    result.Add(point);
                    continue;
                }
                for(int j=0;j<6;j++)
                {
                    float t=(i-2+j/6f)/12f;
                    var p=Vector3.Lerp(spine[i],spine[i+1],j/6f);
                    float wave=Mathf.Sin(2*Mathf.PI*t);
                    float side=wave*wave*(3-2*Mathf.Abs(wave))*Mathf.Sign(wave);
                    // Le pipe est centré sur x=0, les bosses en aval sur x=-0,75.
                    p.x=side*PipeWidth+Mathf.SmoothStep(0,p.x,(i+j/6f-13)/4f);
                    p.y+=PipeRise*Mathf.Pow(Mathf.Abs(p.x)/PipeWidth,4);
                    result.Add(p);
                }
            }
            return Path(result.ToArray());
        }
        public const float PipeWidth=1.7f,PipeRise=.49f;
        public static RoadPath Slide(Facility f,int n,int course) => f==Facility.Luge?slides[n-1]:runs[n-1,course];
        public static RoadPath Belt(Facility f,int n) => (f==Facility.Luge?belts:parkBelts)[n-1];
    }

    public sealed partial class StationSimulation
    {
        internal enum RideStage { Approach, Waiting, Counter, Pickup, Pair, Belt, Summit, Down, Return, Platform, Ascent, ExitCabin, Joining }
        public ActivityState Activity(Facility f) => SurfaceLine.Is(f) ? s.surface[SurfaceLine.Index(f)] : f==Facility.Sorbiers ? s.sorbiers : f==Facility.Luge ? s.luge : f==Facility.Snowpark ? s.park : throw new ArgumentOutOfRangeException(nameof(f));
        public bool ActivityUnlocked(Facility f) => f==Facility.Tow ? Season>=2 && ActiveLevel(Facility.Black)>0 :
            f is Facility.Carpet or Facility.Rope ? Runs(0)>0 || previewSurface || Unlimited && Level(f)>0 : f==Facility.Pool ? PoolUnlocked : f==Facility.Lessons ? LessonsUnlocked : f==Facility.Sorbiers ? Season>=2 && ActiveLevel(Facility.Red)>0 : f==Facility.Snowpark ? Season>=2 : Unlimited || Runs(0)>0;
        public int ActivityFare(Facility f,int level,int ride,int stands=0) =>
            level<=0 ? 0 : f==Facility.Sorbiers ? SorbiersFare : ActivitySale(f,ActivityBase(f,level,ride,stands));
        static int ActivityBase(Facility f,int level,int ride,int stands)
        {
            if(level<=0)return 0;
            if(SurfaceLine.Is(f))return 100*SurfaceLine.Get(f,level).fare;
            int price=f==Facility.Snowpark ? 60<<(level-1) : (15<<(level-1))+(ride==2?5:ride==3?15:0);
            if(f!=Facility.Snowpark)stands=0;
            return checked(price * (100 + 10 * stands));
        }
        static bool At(Visitor g,Facility f) => g.state==VisitState.Activity && g.attraction==f;
        public int ActivityQueue(Facility f)
        {
            int n=0;
            foreach(var g in s.visitors)if(At(g,f) && g.rideStage==RideStage.Waiting)n++;
            return n;
        }
        void FinishActivity(Facility f)
        {
            var a=Activity(f);
            if(a.end==0 || Tick<a.end)return;
            bool access = ChangesAccess(f, a);
            bool counter = a.building is UpgradeAxis.Gates or UpgradeAxis.SecondDesk ||
                a.building == UpgradeAxis.Speed && a.speed == 2 && a.second == 0;
            if (access || counter)
                foreach (var g in s.visitors)
                    if (At(g,f) && (access && InOldAccess(g) || counter &&
                        (g.rideStage == RideStage.Counter || g.rideStage == RideStage.Platform && g.waypoint == 0)))
                    { a.end = Tick + 1; return; }
            // Une livraison ne déplace jamais une luge déjà engagée sur le tracé précédent.
            if(a.building==UpgradeAxis.Primary)
                foreach(var g in s.visitors)
                    if(At(g,f) && g.rideStage>=RideStage.Belt && g.rideStage<=RideStage.Down)
                    { a.end=Tick+1;return; }
            a.Finish();
            if (access) ReconnectAccess(f, a);
            if(f==Facility.Sorbiers && a.building==UpgradeAxis.Primary)s.fleet.Open();
            Emit(StationEventKind.Opened,f,(int)f,0,a.building);
        }

        bool TryActivity(Visitor g)
        {
            // Le choix est stable après rechargement et ne consomme aucun tirage du domaine.
            uint draw=unchecked((uint)g.id*2654435761u)>>16;
            if(s.luge.level==0 && s.park.level==0)return false;
            Facility f=s.park.level>0 && (s.luge.level==0 || (draw&256)!=0)?Facility.Snowpark:Facility.Luge;
            var a=Activity(f);
            // Les visiteurs pressés préfèrent une remontée courte.
            int interest=f==Facility.Snowpark?62+10*(a.ride-1):82;
            // Une file accueillante et un service plus rapide convainquent aussi les indécis.
            interest=Math.Min(96,interest+3*(a.speed-1)+3*(a.line-1));
            if(draw%100>=interest)return false;
            if(Incoming(f)>=a.Capacity){a.lost++;return false;}
            g.attraction=f;
            g.rideStage=RideStage.Approach;
            Walk(g,VisitState.Activity,ActivityLayout.Walkway(f,a.Fence));
            return true;
        }

        // Les visites annexes n’utilisent pas les files des forfaits. Elles
        // gardent néanmoins leur rang et laissent de la place dans les allées.
        static bool InPassage(Visitor g) =>
            g.state == VisitState.Activity && g.rideStage is RideStage.Approach or RideStage.Return or RideStage.Summit ||
            g.state == VisitState.Bath && g.bath is PoolStage.Approach or PoolStage.Counter or PoolStage.Enter or PoolStage.Leave ||
            g.state == VisitState.Lesson && g.lessonStage is 0 or 3;

        bool PassageOccupied(Visitor g, Vector3 target)
        {
            bool waiting = g.state == VisitState.Activity && g.rideStage == RideStage.Waiting ||
                           g.state == VisitState.Bath && g.bath == PoolStage.Waiting;
            if (!waiting && !InPassage(g)) return false;
            var move = target - g.position;
            if (move.sqrMagnitude < .000001f) return false;
            var walkers = Nearby(g);
            for (int i = 0; i < walkers.Count; i++)
            {
                var other = walkers[i];
                if (other == g) continue;
                var delta = other.position - g.position;
                float sq = delta.sqrMagnitude;
                if (sq > .43f || !other.Visible || Vector3.Dot(delta, move) <= 0) continue;
                if (waiting)
                {
                    if (other.attraction == g.attraction && other.state == g.state &&
                        other.rank < g.rank && sq < .30f &&
                        (other.state == VisitState.Bath ? other.bath == PoolStage.Waiting && other.course == g.course
                            : other.rideStage == RideStage.Waiting)) return true;
                    continue;
                }
                // Le dernier rang doit avancer avant que le suivant ne se présente.
                if (g.attraction == other.attraction && g.state == other.state &&
                    (g.state == VisitState.Activity && g.rideStage == RideStage.Approach && other.rideStage == RideStage.Waiting ||
                     g.state == VisitState.Bath && g.bath == PoolStage.Approach && other.bath == PoolStage.Waiting))
                {
                    if (sq < .30f && (other.position - target).sqrMagnitude < .30f) return true;
                    continue;
                }
                // Au sommet, un élève de retour et un arrivant peuvent
                // rejoindre le même départ. Les attendre avant le dernier pas.
                if (g.rideStage == RideStage.Summit && other.rideStage == RideStage.Down &&
                    SurfaceLine.Is(g.attraction) && StartingDescent(other,g.attraction) && g.waypoint + 1 == g.route.Length)
                    return true;
                if (!InPassage(other))
                {
                    if (other.state is VisitState.Inside or VisitState.WalkingToRental or VisitState.WalkingToLift
                        or VisitState.Returning or VisitState.ReturningSkis or VisitState.ToRestaurant
                        or VisitState.LeavingRestaurant)
                    {
                        if (other.waypoint < other.route.Length &&
                            Vector3.Dot(move, other.route[other.waypoint] - other.position) >= 0 &&
                            WaitAtCorner(g, other, target, delta, sq, .4f) && Blocks(g, other)) return true;
                    }
                    continue;
                }
                if (other.waypoint >= other.route.Length)
                {
                    // Le dernier virage du téléski est calculé après le
                    // chemin commun. Le premier garde sa place jusqu'à la file.
                    if (At(g, Facility.Tow) && At(other, Facility.Tow) &&
                        g.rideStage == RideStage.Approach && other.rideStage == RideStage.Approach &&
                        g.linePlace == other.linePlace && (other.position - target).sqrMagnitude < move.sqrMagnitude)
                        return true;
                    // Les postes des bains sont espacés de 63 cm. Le chemin
                    // d'accès passe à 52 cm derrière le client déjà servi.
                    if ((g.bath == PoolStage.Counter || g.bath == PoolStage.Enter) &&
                        other.bath == PoolStage.Counter && other.ready > 0) continue;
                    if (sq < .32f && (other.position - target).sqrMagnitude < .32f) return true;
                    continue;
                }
                var next = other.route[other.waypoint] - other.position;
                float orientation = Vector3.Dot(move, next);
                if (orientation < 0 && orientation * orientation > .6f * move.sqrMagnitude * next.sqrMagnitude)
                    continue;
                if (WaitAtCorner(g, other, target, delta, sq, .43f) && Blocks(g, other)) return true;
            }
            return false;
        }

        bool ActivityMove(Visitor g,Vector3 to,float speed)
        {
            if (PassageOccupied(g, to)) { g.speed = 0; return false; }
            Vector3 from=g.position;
            g.position=Vector3.MoveTowards(from,to,speed*StepSeconds);
            var delta=g.position-from;
            if(delta.sqrMagnitude>.000001f)
            {
                g.distanceWalked+=delta.magnitude;
                g.speed=delta.magnitude*Balance.Hz;
                g.forward=delta.normalized;
            }
            return (to-g.position).sqrMagnitude<.000001f;
        }
        bool WalkLink(Visitor g)
        {
            if (g.state == VisitState.Activity && g.rideStage == RideStage.Approach &&
                ChangesAccess(g.attraction, Activity(g.attraction)) && AtFork(g, Fork(g.attraction, g.route))) return false;
            if(g.waypoint<g.route.Length && ActivityMove(g,g.route[g.waypoint],2.65f))g.waypoint++;
            return g.waypoint>=g.route.Length;
        }

        static Vector3 ParkExit => Point(-11.83f,3.68f,.12f);
        static bool AtParkExit(Visitor g) => g.state == VisitState.Skiing && (g.position - ParkExit).sqrMagnitude < .00001f;

        void ActivityExit(Visitor g)
        {
            bool finished=g.rideStage==RideStage.Down;
            g.rideStage=RideStage.Return;
            g.partner=g.model=0;
            g.bank=0;
            var road=ActivityLayout.Walkway(g.attraction);
            if(g.attraction==Facility.Snowpark)
            {
                // Quitter la réception par le côté extérieur de la file.
                var way=new System.Collections.Generic.List<Vector3>(BusLayout.WestWalk.Length+6);
                float left=finished ? Math.Min(g.position.x,-47.62f) : g.position.x;
                if(finished)way.Add(Point(left,g.position.z,.07f));
                way.Add(Point(left,-34.2f,.07f));
                way.Add(Point(-36.04f,-34.2f,.07f));
                way.Add(Point(-36.04f,.52f,.12f));
                for(int i=BusLayout.WestWalk.Length-2;i>0;i--)
                    way.Add(BusLayout.WestWalk[i]+Vector3.back*.32f);
                // Après le snowpark on se trouve déjà côté ouest.
                // Éviter la double traversée des cinq guichets.
                way.Add(ParkExit);
                Walk(g,VisitState.Activity,way.ToArray());
                return;
            }
            float z=road[3].z-.44f;
            if(finished)
            {
                var way=new System.Collections.Generic.List<Vector3>(ActivityLayout.LugeReturn.Points)
                {
                    Point(ActivityLayout.Lane+.41f,-4.38f,.07f),Point(10.47f,-4.38f,.12f),
                    Point(10.47f,6.28f,.12f),Point(9.45f,6.54f,.12f)
                };
                Walk(g,VisitState.Activity,way.ToArray());
                return;
            }
            // Contourner les coussins d'arrivée avant de rejoindre l'allée.
            // Si la file est pleine, le visiteur repart directement de son entrée.
            var exit=g.position;
            Walk(g,VisitState.Activity,new[]{exit,Point(exit.x,z,.06f),Point(ActivityLayout.Lane+.41f,z,.07f),
                Point(ActivityLayout.Lane+.41f,-4.38f,.07f),Point(10.47f,-4.38f,.12f),
                Point(10.47f,6.28f,.12f),Point(9.45f,6.54f,.12f)});
        }

        void QueueActivity(Visitor g, ActivityState a)
        {
            int before=0,busy=0;
            foreach(var v in s.visitors)
            {
                if(!At(v,g.attraction))continue;
                if(v.rideStage==RideStage.Waiting && v.rank<g.rank)before++;
                if (v.rideStage == RideStage.Counter)
                {
                    // L'unique couloir du snowpark passe devant la caisse
                    // de gauche. Ne pas la remplir à contre-courant du départ.
                    busy |= g.attraction == Facility.Snowpark && v.window == 1 ? 3 : 1 << v.window;
                }
                // Un client encore dans le sas d'accès au tapis doit
                // quitter le comptoir avant que le suivant n'y entre.
                if (v.rideStage == RideStage.Pickup &&
                    (v.position - ActivityLayout.Client(v.attraction, a.Booth, v.window)).sqrMagnitude < .49f)
                    busy |= 1 << v.window;
            }
            int i=Math.Max(before,g.linePlace);
            var place=ActivityLayout.Place(g.attraction,a.Fence,i);
            if(a.Fence==3 && i==6)
            {
                // Entre les places 8 et 7, contourner le bout de la corde centrale.
                var previous=ActivityLayout.Place(g.attraction,a.Fence,7);
                var bend=(previous+place)*.5f+Vector3.left*.55f;
                if(g.position.z<bend.z){ActivityMove(g,bend,2.15f);return;}
            }
            if(!ActivityMove(g,place,2.15f))return;
            g.forward=Vector3.right;
            if(i>before){g.linePlace--;return;}
            if (g.attraction == Facility.Snowpark)
                foreach (var other in Nearby(g))
                    if (At(other, Facility.Snowpark) && other.rideStage == RideStage.Pickup &&
                        (other.position - place).sqrMagnitude < 3.24f) return;
            if (a.end != 0 && (a.building == UpgradeAxis.SecondDesk ||
                a.building == UpgradeAxis.Speed && a.speed == 2 && a.second == 0)) return;
            if(before>0 || (busy&1)!=0 && (a.second==0 || (busy&2)!=0))return;
            g.window=(busy&1)==0?0:1;
            g.rideStage=RideStage.Counter;
            g.ready=0;
            if(g.attraction==Facility.Snowpark)
            {
                var place0=ActivityLayout.Place(g.attraction,a.Fence,0);
                Walk(g,VisitState.Activity,new[]{place0+new Vector3(.35f,0,.82f)});
            }
        }

        void AdvanceActivity(Visitor g)
        {
            var f=g.attraction;
            if(SurfaceLine.Is(f)){AdvanceSurface(g);return;}
            if(f==Facility.Sorbiers){AdvanceSorbiers(g);return;}
            var a=Activity(f);
            var origin=ActivityLayout.Origin(f);
            switch(g.rideStage)
            {
                case RideStage.Approach:
                    if(!WalkLink(g))return;
                    int count=ActivityQueue(f);
                    if(count>=a.Capacity){a.lost++;ActivityExit(g);return;}
                    a.peak=Math.Max(a.peak,count+1);
                    g.rank=++s.nextQueue;
                    g.rideStage=RideStage.Waiting;
                    g.linePlace=ActivityState.Places(a.Fence==1?1:a.Fence==2?3:5)-1;
                    break;
                case RideStage.Waiting: QueueActivity(g,a);break;
                case RideStage.Counter:
                    if(f==Facility.Snowpark && !WalkLink(g))return;
                    if(f==Facility.Luge && a.second>0 && g.window==0)
                    {
                        // Sortir tout droit avant de tourner vers le guichet de gauche.
                        var exit=ActivityLayout.Place(f,a.Fence,0)+new Vector3(.10f,0,1.04f);
                        if(g.position.z<exit.z){ActivityMove(g,exit,2.15f);return;}
                    }
                    if(!ActivityMove(g,ActivityLayout.Client(f,a.Booth,g.window),2.15f))return;
                    g.forward=Vector3.forward;
                    if(g.ready==0)g.ready=Tick+ActivityState.Ticks(a.speed);
                    if(Tick<g.ready || a.end!=0 && a.building==UpgradeAxis.Primary)return;
                    if (f == Facility.Snowpark)
                        foreach (var other in Nearby(g))
                            if (At(other,f) && (other.rideStage == RideStage.Pickup ||
                                other.rideStage == RideStage.Counter && other.window < g.window)) return;
                    g.model=a.ride;
                    a.sold++;
                    Credit(g.id,StationEventKind.ActivityTicket,f,ActivityFare(f,a.level,g.model,a.stands),0,UpgradeAxis.Primary);
                    g.rideStage=RideStage.Pickup;
                    if(f==Facility.Snowpark)
                    {
                        var pull=origin+ActivityLayout.Belt(f,a.level).Position(0);
                        Walk(g,VisitState.Activity,new[]{Point(pull.x,-29.78f,.04f)});
                    }
                    else if (g.window == 1)
                        Walk(g,VisitState.Activity,new[]{Point(g.position.x,-31.29f,.04f)});
                    break;
                case RideStage.Pickup:
                case RideStage.Pair:
                    Dispatch(g,a,origin);
                    break;
                case RideStage.Belt:
                case RideStage.Summit:
                case RideStage.Down:
                    if(g.partner<0)return; // le conducteur avance exactement les deux occupants
                    RideCourse(g,a,origin);
                    break;
                case RideStage.Return:
                    // Attendre sur le bord de l'allée, jamais au milieu
                    // du virage. Un skieur peut rejoindre la sortie de la
                    // Bleue pendant la traversée. Finir alors de la dégager.
                    if (g.waypoint == g.route.Length - 1 && g.waypoint > 0 &&
                        (g.position - g.route[g.waypoint - 1]).sqrMagnitude < .00001f)
                        foreach (var v in Nearby(g))
                            if (v != g && FirstReturn(v) && (g.route[g.waypoint] - v.position).sqrMagnitude < .55f &&
                                Blocks(g, v)) return;
                    if (WalkLink(g))
                    {
                        if (g.Direct) FinishFirstActivity(g);
                        else { g.attraction = default; AfterSlope(g); }
                    }
                    break;
            }
        }

        void Dispatch(Visitor g,ActivityState a,Vector3 origin)
        {
            var f=g.attraction;
            var bottom=origin+ActivityLayout.Belt(f,a.level).Position(0);
            if(f==Facility.Snowpark)
            {
                if(!WalkLink(g))return;
                // S'aligner devant le portillon avant de monter, sans traverser son montant.
                var entry=bottom+Vector3.back*.94f;
                entry.y=origin.y+.04f;
                if(g.position.z<=entry.z && g.position!=entry){ActivityMove(g,entry,2.15f);return;}
                int crossing=Mathf.CeilToInt((bottom-entry).magnitude/(2.15f*StepSeconds));
                if(Tick+crossing-1<a.release ||
                    a.end!=0 && a.building==UpgradeAxis.Primary)return;
                if(!ActivityMove(g,bottom,2.15f))return;
            }
            else if (g.rideStage == RideStage.Pickup &&
                (!WalkLink(g) || !ActivityMove(g,bottom+Vector3.back*(g.window*.52f),2.15f))) return;
            if(f==Facility.Luge && g.model==3)
                foreach(var v in s.visitors)
                    if(At(v,f) && v.model!=3 && v.rideStage>=RideStage.Belt && v.rideStage<=RideStage.Down)return;
            if(Tick<a.release || a.end!=0 && a.building==UpgradeAxis.Primary)return;
            if(f==Facility.Luge && g.model==2)
            {
                Visitor partner=null;
                foreach(var v in s.visitors)
                    if(v!=g && At(v,f) && v.rideStage==RideStage.Pair){partner=v;break;}
                if(partner==null)
                {
                    if(g.rideStage!=RideStage.Pair){g.ready=Tick+Balance.Hz*12;g.rideStage=RideStage.Pair;}
                    if(Tick<g.ready)return; // un dernier passager peut toujours partir seul
                }
                else {g.partner=partner.id;partner.partner=-g.id;}
            }
            a.release=Tick+Balance.Hz*3;
            g.course=f==Facility.Snowpark?(int)(g.rank%(a.level==1?2:3)):0;
            g.rideStage=RideStage.Belt;
            g.along=0;
            g.position=bottom;
            g.forward=ActivityLayout.Belt(f,a.level).Direction(0);
            SyncPair(g);
        }

        void SyncPair(Visitor g)
        {
            if(g.partner<=0)return;
            var v=clients[g.partner];
            v.position=g.position+g.forward*(LugeDuo_Siege[1].z-LugeDuo_Siege[0].z);
            v.forward=g.forward;v.bank=g.bank;v.rideStage=g.rideStage;v.along=g.along;
        }

        void RideCourse(Visitor g,ActivityState a,Vector3 origin)
        {
            var f=g.attraction;
            var slope=ActivityLayout.Slide(f,a.level,g.course);
            if(g.rideStage==RideStage.Summit)
            {
                if(f==Facility.Snowpark)
                {
                    var summit=ActivityLayout.Summit(a.level,g.course);
                    g.along=Math.Min(summit.Length,g.along+2.05f*StepSeconds);
                    g.position=origin+summit.Position(g.along);
                    g.forward=summit.Direction(g.along);
                    if(g.along<summit.Length)return;
                }
                else if(!ActivityMove(g,origin+slope.Position(0),2.05f)){SyncPair(g);return;}
                foreach(var v in s.visitors)
                    if(At(v,f) && v.rideStage==RideStage.Down && v.partner>=0 &&
                        (v.along<3.6f || f==Facility.Luge && v.model<3 && g.model==3))return;
                g.rideStage=RideStage.Down;
                g.along=0;
            }
            bool down=g.rideStage==RideStage.Down;
            var path=down?slope:ActivityLayout.Belt(f,a.level);
            float velocity=f==Facility.Snowpark ? (down?4.7f:1.28f*(1+.25f*(a.ride-1))) :
                down ? (g.model==3?5f:4f) : 1.28f;
            g.along=Math.Min(path.Length,g.along+velocity*StepSeconds);
            g.position=origin+path.Position(g.along);
            g.forward=path.Direction(g.along);
            float turn=Vector3.Cross(path.Direction(g.along-.48f),path.Direction(g.along+.48f)).y;
            g.bank=down ? Mathf.Clamp(-turn*22,-17,17) : 0;
            SyncPair(g);
            if(g.along<path.Length)return;
            if(!down)
            {
                g.rideStage=RideStage.Summit;
                if(f==Facility.Snowpark)g.along=0;
                return;
            }
            if(g.partner>0){ActivityExit(clients[g.partner]);a.completed++;}
            a.completed++;
            ActivityExit(g);
        }

        void ValidateActivity(Facility f)
        {
            var a=Activity(f);
            foreach(var axis in ActivityState.Axes)
                Require(a.Current(axis)>=(axis is UpgradeAxis.Primary or UpgradeAxis.SecondDesk or UpgradeAxis.Stands ? 0 : 1)
                    && a.Paid(axis)<=Balance.MaxLevel(f,axis),"Niveau d’attraction invalide");
            Require(a.Paid(UpgradeAxis.Stands)<=a.level,"Gradins au-dessus du niveau du parc");
            Require((f!=Facility.Snowpark || Season==2 || a.Paid(UpgradeAxis.Primary)==0) && (a.end==0 || a.end>Tick && ActivityState.Index(a.building)>=0) &&
                a.lost>=0 && a.completed>=0 && a.sold>=a.completed && ActivityQueue(f)<=a.Capacity &&
                (a.second==0 || a.level>=2),"Attraction incohérente");
            foreach(var g in s.visitors)
            {
                if(g.state!=VisitState.Activity)continue;
                Require(Balance.IsActivity(g.attraction),"Destination inconnue");
                if(g.attraction!=f)continue;
                bool onboard=g.rideStage>=RideStage.Pickup && g.rideStage<=RideStage.Down;
                Require(!onboard || g.model>0 && g.model<=a.ride,"Modèle absent");
                Require(g.rideStage!=RideStage.Waiting || g.rank>0 && g.rank<=s.nextQueue &&
                    g.linePlace<(a.Fence==1?4:a.Fence==2?8:14),"Rang invalide");
                Require(g.partner==0 || f==Facility.Luge && g.rideStage>=RideStage.Belt &&
                    g.rideStage<=RideStage.Down,"Duo invalide");
                Require(a.level>0 && g.paid && (g.completed || g.Direct) && !g.cancelled && (uint)g.trail<2 &&
                    (uint)g.rideStage<=(uint)RideStage.Return && (uint)g.window<=a.second &&
                    (uint)g.course<(a.level==1?2:3) && g.along>=0 && g.along<200 && (uint)g.linePlace<14 &&
                    (g.partner==0 || clients.TryGetValue(Math.Abs(g.partner),out var other) && other!=g &&
                    At(other,f) && other.partner==(g.partner<0?g.id:-g.id) && g.model==2),"Parcours de loisir incohérent");
                if(f==Facility.Snowpark && g.rideStage==RideStage.Summit)
                {
                    // L'ancien trajet direct conservait la distance du tapis pendant toute la traversée.
                    var path=ActivityLayout.Summit(a.level,g.course);
                    var origin=ActivityLayout.Origin(f);
                    if((origin+path.Position(g.along)-g.position).sqrMagnitude>.001f)
                    {
                        float t=Mathf.InverseLerp(path.Position(0).x,path.Position(path.Length).x,g.position.x-origin.x);
                        g.along=t*path.Length;
                        g.position=origin+path.Position(g.along);
                        g.forward=path.Direction(g.along);
                    }
                }
            }
        }
    }
}
