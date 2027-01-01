using System;
using UnityEngine;
using static Snowlift.DomainLayout;

namespace Snowlift
{
    // Cours de ski : un cours facultatif avant la descente École ou Bleue.
    [Serializable]
    public sealed class LessonState
    {
        public enum Phase { Gather, Warmup, Down, Climb }
        [Serializable] public struct Coach { public Phase phase; public long until; public float along; }
        public int fare, pupils = 1, coaches = 1;
        public long lost, sold, end;
        public UpgradeAxis building;
        public Coach[] crew = new Coach[3];
        internal LessonState Copy() { var c=(LessonState)MemberwiseClone(); c.crew=(Coach[])crew?.Clone(); return c; }
        internal static readonly UpgradeAxis[] Axes = { UpgradeAxis.Primary, UpgradeAxis.Pupils, UpgradeAxis.Coaches };
        public int Current(UpgradeAxis a) => a==UpgradeAxis.Primary?fare:a==UpgradeAxis.Pupils?pupils:a==UpgradeAxis.Coaches?coaches:0;
        public int Paid(UpgradeAxis a) => Current(a)+(end!=0 && building==a?1:0);
        internal const int WorkTicks = 72;
        internal void Build(UpgradeAxis a,long tick) { building=a; end=tick+WorkTicks; }
        internal void Finish()
        {
            if(building==UpgradeAxis.Primary)fare++; else if(building==UpgradeAxis.Pupils)pupils++; else coaches++;
            end=0;
        }
        public int Seats => pupils+1;
        // Le chalet suit les achats, il ne s'achète pas à part.
        public int Chalet => Tier(fare,pupils,coaches);
        internal int Planned => Tier(Paid(UpgradeAxis.Primary),Paid(UpgradeAxis.Pupils),Paid(UpgradeAxis.Coaches));
        static int Tier(int fare,int pupils,int coaches) => fare<3 ? Math.Min(fare,1) : coaches<2 || fare<5 ? 2 : coaches<3 || fare<8 ? 3 :
            fare<12 || pupils<5 ? 4 : 5;
    }

    public sealed partial class StationSimulation
    {
        // Le délai de 30 s part du premier élève arrivé.
        const int GatherTicks=30*Balance.Hz, WarmupTicks=20*Balance.Hz;
        const float LessonSpeed=1.6f, ClimbSpeed=1.3f, LessonGap=1.35f;
        // Une trace par moniteur : son poste, puis les plots communs entre les deux pistes.
        // Les quatre plots, le refuge, le poste et les deux trajets partagent
        // le même repère. La file d'arrivée contourne le slalom par l'amont.
        internal static Vector3 SchoolPoint(float x,float z)=>Ground(x+23,z+18);
        // Déporter le bas du slalom vers l'ouest pour laisser passer les
        // spatules devant le filet de la corde. Les plots suivent le même arc.
        internal static Vector3 SlalomPoint(Vector3 p)
        {
            float t=Mathf.InverseLerp(61.2f,58.4f,p.z);
            return Ground(p.x-Mathf.SmoothStep(0,.82f,t),p.z);
        }
        internal static Vector3 Lodge=>SchoolPoint(15.6f,50.45f);
        internal static readonly Vector3[] Cones={
            SlalomPoint(SchoolPoint(16.6f,43.5f)),SlalomPoint(SchoolPoint(18.15f,41.4f)),
            SlalomPoint(SchoolPoint(17.6f,40)),SlalomPoint(SchoolPoint(18.3f,38.3f))};
        internal static readonly RoadPath LessonAccess=Curve(7.7f,55.8f,10.4f,58.55f,14,59.4f,17.1f,59.48f,
            20,60.04f,26,61.7f,32,63.4f,36,65.58f);
        internal static readonly RoadPath LessonExit=Curve(40.18f,55,38.92f,54.82f,37.89f,56.8f,37.7f,58.98f,
            34.1f,60.02f,30,59.63f,26,57.8f,21,57.02f,16.3f,55.8f,12,55.6f,9.3f,54.1f);
        internal static Vector3 LessonPost(int coach) => SchoolPoint(15.57f+1.65f*coach,44.4f);
        internal static Vector3 LessonPlace(int coach,int place) =>
            SchoolPoint(15.15f+1.65f*coach+(place%2)*.84f,45.35f+(place/2)*.75f);
        static RoadPath LessonTrack(int coach)
        {
            var points=new System.Collections.Generic.List<Vector3>{LessonPost(coach)};
            if(coach==0)points.Add(SchoolPoint(16.85f,44.01f));
            points.AddRange(new[]{SchoolPoint(17.7f,43.1f),SchoolPoint(17f,41.5f),SchoolPoint(18.9f,39.8f),
                SchoolPoint(17f,38.4f),SchoolPoint(18f,37f)});
            // Conserver les abscisses et la cadence des groupes en cours.
            return new RoadPath(new RoadPath(points,.055f),SlalomPoint);
        }
        internal static readonly RoadPath[] lessonPaths={LessonTrack(0),LessonTrack(1),LessonTrack(2)};
        static RoadPath ReturnTrack(int i)
        {
            var points=new System.Collections.Generic.List<Vector3>{LessonPost(i)};
            if(i==2)points.Add(SchoolPoint(18.35f,43.55f));
            if(i>0)points.Add(SchoolPoint(16.58f,44.12f));
            points.AddRange(new[]{SchoolPoint(15.9f,43.6f), SchoolPoint(16.1f,41.5f),
                SchoolPoint(15.9f,39), SchoolPoint(16.6f,37.2f), SchoolPoint(17.55f,36.16f)});
            return new RoadPath(new RoadPath(points,.16f),SlalomPoint);
        }
        internal static readonly RoadPath[] lessonReturns={ReturnTrack(0),ReturnTrack(1),ReturnTrack(2)};
        public int CurrentPupils
        {
            get { int n=0; foreach(var v in s.visitors) if(v.lesson!=0)n++; return n; }
        }
        public LessonState Lessons => s.lessons;
        public bool LessonsUnlocked => Unlimited || ActiveLevel(Facility.Blue)>0;
        // Barème provisoire, en pièces de saison 1. Au dernier niveau, 32 à 396
        // pièces selon les deux axes Gains, soit 48 à 594 en saison 2.
        static readonly int[] lessonFares={0,3,4,5,6,8,10,12,15,18,22,27,32};
        const int FullLessonFare=396;
        public int LessonFare(int level)=>level<=0?0:ActivitySale(Facility.Lessons,LessonBase(level));
        int LessonBase(int level)
        {
            // Les deux pistes ont le même poids. Utiliser leurs points de progression
            // pour suivre les paliers, sans dépendre des recettes ni des bonus en cours.
            int points=Points(ActiveLevel(Facility.School,UpgradeAxis.Fare))
                      +Points(ActiveLevel(Facility.Blue,UpgradeAxis.Fare));
            int maximum=2*Points(Balance.UpgradeLimit);
            int baseFare=lessonFares[lessonFares.Length-1];
            long denominator=baseFare*maximum;
            long scale=denominator+(FullLessonFare-baseFare)*points;
            int cents=(int)((100L*lessonFares[level]*scale+denominator/2)/denominator);
            return cents;
        }
        int LessonCount(int coach){int n=0;foreach(var v in s.visitors)if(v.lesson==coach+1)n++;return n;}
        int LessonReady(int coach){int n=0;foreach(var v in s.visitors)if(v.lesson==coach+1 && v.lessonStage==1)n++;return n;}

        bool TryLesson(Visitor g)
        {
            var a=s.lessons;
            if(a.fare==0 || (uint)g.trail>1 || (g.lift!=0 && g.attraction!=Facility.Rope) || g.tookLesson)return false;
            uint draw=unchecked((uint)g.id*2246822519u)>>16;
            // Une nouvelle occasion à l’arrivée de la corde ou des Épicéas.
            if(g.attraction==Facility.Rope)draw+=37;
            else if(g.loop==LoopPhase.Traverse)draw+=61;
            // La corde est aussi un départ direct. Une partie de ses clients
            // préfère redescendre aussitôt, sans rejoindre le cours collectif.
            int interest = (g.attraction == Facility.Rope ? 30 : 40) +
                5 * (a.pupils - 1) + 10 * (a.coaches - 1);
            if (draw % 100 >= interest) return false;
            int best=-1,size=-1;
            for(int i=0;i<a.coaches;i++)
            {
                if(a.crew[i].phase!=LessonState.Phase.Gather)continue;
                int n=LessonCount(i);
                if(a.crew[i].until!=0 && Tick>=a.crew[i].until)continue;
                if(n<a.Seats && n>size){best=i;size=n;}
            }
            if(best<0){a.lost++;return false;}
            g.lesson=best+1;g.lessonStage=0;g.linePlace=size;
            g.tookLesson=true;
            Walk(g,VisitState.Lesson,ToClass(g));
            return true;
        }

        static Vector3[] ToClass(Visitor g)
        {
            var place=LessonPlace(g.lesson-1,g.linePlace);
            var path=new System.Collections.Generic.List<Vector3>();
            if(g.attraction==Facility.Rope)
            {
                path.Add(Ground(47.54f,62.12f));path.Add(Ground(44.45f,63.65f));
                path.Add(Ground(44.2f,65.58f));
            }
            else if(g.loop==LoopPhase.Traverse)
            {
                // Contourner le bout du filet des Épicéas avant de traverser le col.
                path.Add(Ground(31.48f,56.34f));path.Add(Ground(31.48f,57.85f));
                path.Add(Ground(33.72f,58.56f));path.Add(Ground(34.85f,60.9f));
                path.Add(Ground(36,65.58f));
            }
            else
            {
                for(float d=1;d<LessonAccess.Length;d+=1.3f)path.Add(LessonAccess.Position(d));
                path.Add(LessonAccess.Position(LessonAccess.Length));
            }
            // Deux sens de circulation entre le chalet et le dernier rang.
            // Chaque élève entre par le côté de sa colonne.
            float row = g.attraction == Facility.Rope ? 65.65f : 65.24f;
            float side = place.x + (g.linePlace % 2 == 0 ? -.405f : .405f);
            path.Add(Ground(path[path.Count - 1].x, row));
            path.Add(Ground(side, row));
            path.Add(Ground(side, place.z));
            path.Add(place);
            return path.ToArray();
        }

        static Vector3[] OutOfClass(Visitor g)
        {
            if(g.attraction==Facility.Rope)return new[]{Ground(41.24f,55.25f),Ground(41.24f,57.4f),Ground(42.66f,57.4f),Ground(43.1f,60.6f),
                Ground(45.4f,61.4f),SurfaceLine.Get(Facility.Rope,g.model).StartPoint};
            var path=new System.Collections.Generic.List<Vector3>();
            float end=g.loop==LoopPhase.Traverse?12.8f:g.trail==0?LessonExit.Length-1.6f:LessonExit.Length-9.2f;
            for(float d=1;d<end;d+=1.1f)path.Add(LessonExit.Position(d));
            if(g.loop==LoopPhase.Traverse)
            {
                path.Add(Ground(30.8f,59.64f));
                path.Add(Ground(30.85f,58.47f));
            }
            return path.ToArray();
        }

        bool LessonMove(Visitor g,Vector3 target,float speed)
        {
            if(ActivityMove(g,target,speed))return true;
            g.position=Ground(g.position.x,g.position.z);
            return false;
        }

        void AdvanceLesson(Visitor g)
        {
            switch(g.lessonStage)
            {
                case 0:
                    if(g.waypoint<g.route.Length && LessonMove(g,g.route[g.waypoint],3.2f))g.waypoint++;
                    if(g.waypoint>=g.route.Length)
                    {
                        g.lessonStage=1;
                        g.forward=Vector3.back;
                        g.speed=0;
                        ref var group=ref Lessons.crew[g.lesson-1];
                        if(group.until==0)group.until=Tick+GatherTicks;
                    }
                    break;
                case 2:
                    var c=s.lessons.crew[g.lesson-1]; var track=lessonPaths[g.lesson-1];
                    float d=c.along-LessonGap*(g.linePlace+1);
                    // Former la file progressivement au lieu d'empiler tous les élèves au poste.
                    if(d<0)
                    {
                        var origin=LessonPlace(g.lesson-1,g.linePlace);
                        float delay=Vector3.Distance(origin,track.Position(0))/(LessonSpeed*1.5f);
                        if(-d<=delay*LessonSpeed)LessonMove(g,track.Position(0),LessonSpeed*1.5f);
                        return;
                    }
                    d=Math.Min(d,track.Length);
                    LessonMove(g,track.Position(d),LessonSpeed*1.5f);
                    if(d<track.Length || (g.position-track.Position(track.Length)).sqrMagnitude>.000001f)return;
                    g.lessonStage=3;g.lesson=0;s.lessons.sold++;
                    Walk(g,VisitState.Lesson,OutOfClass(g));
                    Credit(g.id,StationEventKind.LessonPaid,Facility.Lessons,LessonFare(s.lessons.fare),0,UpgradeAxis.Primary);
                    break;
                case 3:
                    if(g.waypoint<g.route.Length)
                    {
                        if (g.attraction == Facility.Rope && WaitAtSummit(g)) return;
                        var next=g.route[g.waypoint];
                        if(LessonMove(g,Ground(next.x,next.z),2.65f))g.waypoint++;
                        return;
                    }
                    if(g.attraction==Facility.Rope)
                    {
                        foreach (var other in Nearby(g))
                            if (StartingDescent(other,Facility.Rope)) return;
                        g.lessonStage=0;g.rideStage=RideStage.Down;g.along=JoinedDistance(g,SurfaceLine.Get(Facility.Rope,g.model));
                        g.state=VisitState.Activity;
                        return;
                    }
                    if(g.loop==LoopPhase.Traverse)
                    {
                        var p=SpruceWay.Summit.Position(4.5f);
                        if(!LessonMove(g,p,2.65f))return;
                        g.lessonStage=0;g.linkDistance=4.5f;g.state=VisitState.Skiing;
                        return;
                    }
                    float join=g.trail==0?4f:10.4f;
                    var merge=SlopePoint(g,join);
                    // Dégager l'arrivée avant de céder la priorité sur la piste.
                    if((g.position-merge).sqrMagnitude<2.25f)
                        foreach(var v in s.visitors)
                            if(v.state==VisitState.Skiing && v.trail==g.trail &&
                                v.slopeDistance>join-5 && v.slopeDistance<join+1.5f)return;
                    if(!ActivityMove(g,merge,2.65f))return;
                    g.lessonStage=0;
                    StartDescent(g);
                    g.slopeDistance=join;
                    g.segment++;
                    break;
            }
        }

        void ValidateLessons()
        {
            var a=Lessons;
            Require(a.crew?.Length==3 && a.lost>=0 && a.sold>=0, "Équipe de moniteurs invalide");
            foreach(var axis in LessonState.Axes)
                Require(a.Current(axis)>=(axis==UpgradeAxis.Primary?0:1) &&
                    a.Current(axis)<=Balance.MaxLevel(Facility.Lessons,axis) && a.Paid(axis)<=Balance.MaxLevel(Facility.Lessons,axis),
                    "Niveau de cours invalide");
            Require((a.fare!=0 || a.pupils==1 && a.coaches==1) &&
                (a.Paid(UpgradeAxis.Primary)==0 || LessonsUnlocked) &&
                (a.end==0 || a.end>Tick && a.end-Tick<=LessonState.WorkTicks &&
                Array.IndexOf(LessonState.Axes,a.building)>=0 && (a.fare>0 || a.building==UpgradeAxis.Primary)),
                "Chantier de cours invalide");
            var places=new int[3];
            foreach(var g in s.visitors)
            {
                if(g.state!=VisitState.Lesson)
                {
                    Require(g.lesson==0 && g.lessonStage==0,"Élève hors cours");
                    continue;
                }
                Require(a.fare>0 && (g.lift==0 || g.attraction==Facility.Rope) && (uint)g.trail<2 && (uint)g.lessonStage<=3,
                    "Itinéraire de cours invalide");
                if(g.lessonStage==3)
                {
                    Require(g.lesson==0,"Cours déjà payé");
                    continue;
                }
                int coach=g.lesson-1;
                Require((uint)coach<a.coaches && (uint)g.linePlace<a.Seats &&
                    (places[coach] & 1<<g.linePlace)==0,"Place ou moniteur de cours invalide");
                places[coach]|=1<<g.linePlace;
                var phase=a.crew[coach].phase;
                Require(g.lessonStage switch
                {
                    0 => phase==LessonState.Phase.Gather && g.waypoint<g.route.Length,
                    1 => phase==LessonState.Phase.Gather || phase==LessonState.Phase.Warmup,
                    _ => phase==LessonState.Phase.Down
                },"Phase de cours incohérente");
            }
            for(int i=0;i<3;i++)
            {
                var c=a.crew[i];
                Require(c.until>=0 && c.until<=Tick+GatherTicks && c.along>=0 &&
                    (a.fare>0 && i<a.coaches || c.phase==LessonState.Phase.Gather && places[i]==0) &&
                    (c.phase switch
                    {
                        LessonState.Phase.Gather => c.along==0 && (c.until!=0)==(LessonReady(i)>0),
                        LessonState.Phase.Warmup => c.along==0 && places[i]!=0 && c.until>0,
                        LessonState.Phase.Down => c.along<=lessonPaths[i].Length+LessonGap*a.Seats+1,
                        LessonState.Phase.Climb => places[i]==0 && c.along<=lessonReturns[i].Length,
                        _ => false
                    }),"État du moniteur invalide");
            }
        }

        void AdvanceCoaches()
        {
            var a=s.lessons;
            if(a.end!=0 && Tick>=a.end){a.Finish();Emit(StationEventKind.Opened,Facility.Lessons,(int)Facility.Lessons,0,a.building);}
            if(a.fare==0)return;
            for(int i=0;i<a.coaches;i++)
            {
                ref var c=ref a.crew[i];
                switch(c.phase)
                {
                    case LessonState.Phase.Gather:
                        int n=LessonCount(i),ready=LessonReady(i);
                        // Attendre ceux qui arrivent encore, sans accepter un élève de plus.
                        if(n>0 && ready==n && (n>=a.Seats || Tick>=c.until)){c.phase=LessonState.Phase.Warmup;c.until=Tick+WarmupTicks;}
                        break;
                    case LessonState.Phase.Warmup:
                        if(Tick<c.until)break;
                        bool free=true;
                        for(int j=0;j<a.coaches;j++)
                            if(j!=i && a.crew[j].phase==LessonState.Phase.Down && a.crew[j].along<LessonGap*(a.Seats+3))free=false;
                        if(!free)break;
                        c.phase=LessonState.Phase.Down;c.along=0;
                        foreach(var v in s.visitors)if(v.lesson==i+1)v.lessonStage=2;
                        break;
                    case LessonState.Phase.Down:
                        c.along+=LessonSpeed*StepSeconds;
                        if(LessonCount(i)==0){c.phase=LessonState.Phase.Climb;c.along=lessonReturns[i].Length;}
                        break;
                    case LessonState.Phase.Climb:
                        c.along-=ClimbSpeed*StepSeconds;
                        if(c.along<=0)c=default;
                        break;
                }
            }
        }
    }
}
