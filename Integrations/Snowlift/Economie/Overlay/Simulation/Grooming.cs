using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Snowlift
{
    // One bank of staggered moguls per piste. The save holds the traffic on
    // each patch, not a mesh or the identities of skiers who have already left.
    [Serializable]
    public sealed class Snowpack
    {
        public const int Limit = 24;
        internal const float Start = 6.8f, Pitch = 3.45f;
        internal const int TurnTicks = 32;
        [SerializeField] internal int runs, speed = 1, width = 1, passes, pass, turn;
        [SerializeField] internal float travel;
        // Négatif au départ, zéro pendant les passes, positif au retour.
        // Une ancienne sauvegarde en plein travail reprend directement sur sa voie.
        [SerializeField] internal int route, rest;
        [SerializeField] internal long closedAt;
        [SerializeField] internal int bay, bladeLevel;
        internal const int BoardTicks=96, SwivelTicks=30;
        int Transfer(int trail) => GroomRoute.Ticks(GroomRoute.Access(trail,Clamp(bay-1,0,3)));
        internal int Preparation(int trail) => BoardTicks+Transfer(trail)+SwivelTicks;
        internal int ReturnTicks(int trail) => Transfer(trail)+2*SwivelTicks;
        public bool HeadingOut => route<0;
        public bool HeadingHome => route>0;
        public bool Dismounting => rest>0;
        [SerializeField] internal int[] pressure;
        [NonSerialized] internal int revision;

        public int Runs => runs;
        public bool Closed => runs >= Limit;
        public bool Working => passes > 0;
        public int Pass => pass;
        public int Passes => passes;
        public float Turn => turn / (float)TurnTicks;
        public float Speed => MetersPerSecond(speed) * BladeEfficiency(Working ? bladeLevel : width);
        public static float BladeEfficiency(int level) => 1f+.15f*(level-1);
        public static float MetersPerSecond(int level) => 5 + (level - 1) * 1.25f;
        // Keep the wings clear of the nets and piste markers in tight bends.
        internal static float WorkWidth(int trail) => DomainLayout.Width(trail) - .56f;
        public static float Coverage(int trail, int level) => WorkWidth(trail)*.5f+.24f*(level-1);
        public static float Span(int trail) => DomainLayout.Slope(trail).Length - 2 * Start;
        // Le repère transversal regarde vers l'aval. La droite du conducteur
        // qui monte est donc du côté négatif de ce repère.
        public bool Climbing(int trail) => GroomRoute.FromBase(trail) == (pass == 0);
        public float Distance(int trail) => Start + (Climbing(trail) ? Span(trail)-travel : travel);
        public float Blade(int trail) => Coverage(trail,bladeLevel);
        public float Lane(int trail)
        {
            float shift=(WorkWidth(trail)-Blade(trail))*.5f;
            float d=Distance(trail);
            // Resserrement aux cellules de chronométrage et aux panneaux de départ.
            float clear=Min(d-Start,Start+Span(trail)-d);
            float approach=SmoothStep(.44f,1f,InverseLerp(0,2.4f,clear));
            return shift*approach*(Climbing(trail)?-1:1)*Cos(PI*Turn);
        }

        public float Progress(int trail) => Working ? (pass + travel / Span(trail)) / passes : 0;
        internal static int Count(int trail) => FloorToInt((Span(trail) - 1.6f) / Pitch) * 3;
        internal static float Center(int i) => ridges[i].along;
        internal static float Side(int i) => ridges[i].side;

        internal static Snowpack[] NewSeason()
        {
            var packs = new Snowpack[4];
            for (int i = 0; i < 4; i++) packs[i] = new Snowpack { pressure = new int[Count(i)] };
            return packs;
        }

        internal Snowpack Copy()
        {
            var copy = (Snowpack)MemberwiseClone();
            copy.pressure = (int[])pressure.Clone();
            return copy;
        }

        internal bool Valid(int trail, bool built,bool oldRoutes=false)
        {
            // Mono can retain more precision in Span() than in the persisted single.
            // Only turn and return states allow a 0.01 mm endpoint discrepancy.
            bool atEnd = (turn>0 || route>0) && Abs(travel-Span(trail))<=.00001f;
            if (speed < 1 || speed > 5 || width < 1 || width > 3 || (uint)runs > Limit ||
                rest<0 || rest>BoardTicks || (Working ? rest!=0 : route!=0) ||
                (uint)bay>4 || (uint)bladeLevel>3 ||
                (Working && bladeLevel!=0 && passes!=2) ||
                route < -(bladeLevel==0 || oldRoutes?60*Balance.Hz:Preparation(trail)) ||
                route > (bladeLevel==0 || oldRoutes?60*Balance.Hz:ReturnTicks(trail)) ||
                (route<0 && (pass!=0 || travel!=0 || turn!=0)) ||
                (route>0 && (pass+1!=passes || !atEnd || turn!=0)) ||
                pressure.Length != Count(trail) || (uint)passes > 3 || (uint)turn >= TurnTicks ||
                !(travel >= 0 && (travel <= Span(trail) || atEnd)) ||
                (Working ? !Closed || (uint)pass >= passes || (bladeLevel==0 && passes < 4-width) :
                    pass != 0 || travel != 0 || turn != 0) ||
                (turn > 0 && (pass + 1 >= passes || !atEnd)) ||
                (!built && (runs > 0 || speed > 1 || width > 1))) return false;
            foreach (int value in pressure) if ((uint)value > (built ? 32 : 0)) return false;
            return true;
        }

        // Register each patch only after the tails of the skis have cleared it.
        internal void Track(StationSimulation.Visitor skier, float before, int slalom)
        {
            float d = skier.SlopeDistance;
            const float cleared = 3.24f;
            int row = FloorToInt((d - Start - 2.45f - cleared) / Pitch);
            for (int i = Max(0,3*row); i < Min(pressure.Length,3*row+6); i++)
            {
                float center = Center(i);
                if (before >= center + cleared || d < center + cleared) continue;
                float x = DomainLayout.Lateral(skier.Trail, center, skier.skiLane, skier.Id, slalom);
                float gap = Abs(x - Side(i));
                int weight = gap < .58f ? 3 : gap < 1.15f ? 2 : gap < 1.65f ? 1 : 0;
                if (weight == 0 || pressure[i] == 32) continue;
                pressure[i] = Min(32, pressure[i] + weight);
                revision++;
            }
        }

        // Les pressions d'une rangée alimentent trois crêtes obliques. Les
        // coefficients sont immuables pour la piste et partagés avec les skis.
        readonly struct Ridge
        {
            public readonly float along, side, slope, bow, drift, gain, across, lead, lip;
            public Ridge(int i)
            {
                int row = i / 3, lane = i % 3;
                float sign = (row & 1) == 0 ? 1f : -1f;
                float skew = Sin(1.863f*i + 1.15f);
                float bend = Cos(4.713f*row+.59f*i);
                along = Start + 2.45f + row*Pitch + (lane==1 ? .74f : -.59f)*sign + (lane-1)*.21f
                    + .37f*skew + .16f*Sin(1.34f*row);
                side = (lane-1)*1.17f + .185f*bend + .14f*Sin(1.62f*row);
                slope = -.46f*sign*(lane-1) + .42f*Cos(3.21f*row+.95f*i);
                bow = .26f*bend;
                drift = .11f*Sin(i*3.97f+.814f);
                gain = .505f + .085f*Sin(i*2.4f+.81f) + .057f*Cos(row*1.89f);
                across = 1f/(1.185f + .14f*skew);
                lead = 1f/(1.85f + .23f*bend);
                lip = 1f/(1.29f - .14f*skew);
            }

            public float Sample(float d, float x)
            {
                float v=d-along;
                if (v < -3.1f || v > 2.6f) return 0;
                float offset=x-side+drift*v;
                float u=offset*across;
                float shoulder=1-u*u;
                if (shoulder<=0) return 0;
                v-=offset*(slope + bow*u);
                float t=v*(v<0 ? lead : lip);
                if (t<=-1 || t>=1) return 0;
                float bank=1-t*t;
                // La neige poussée vers le haut dessine une épaule douce
                // et une lèvre plus courte côté aval. Les vallons restent ouverts.
                return shoulder*shoulder * bank*bank * (1f+.24f*t);
            }
        }

        static readonly Ridge[] ridges=Ridges();
        static Ridge[] Ridges()
        {
            int n=0;
            for(int trail=0; trail<4; ++trail) n=Max(n,Count(trail));
            var result=new Ridge[n];
            for(int i=0;i<n;++i)result[i]=new Ridge(i);
            return result;
        }
        internal float Relief(int i) => Max(0,pressure[i]-3)*(ridges[i].gain/29f);
        internal float BeforeGrooming(int trail,float d,float x)
        {
            float margin=DomainLayout.Width(trail)*.5f-Abs(x);
            if(margin<=.17f || d<=Start || d>=Start+Span(trail)) return 0;
            int row=FloorToInt((d-Start-2.45f)/Pitch+.5f);
            float relief=0,wear=0;
            for(int i=Max(0,(row-1)*3), last=Min(pressure.Length,(row+2)*3);i<last;++i)
            {
                if(pressure[i]<=3)continue;
                float h=Relief(i);
                relief+=h*ridges[i].Sample(d,x);
                float gap=Abs(d-ridges[i].along)*.32f;
                if(gap<1)wear=Max(wear,h*(1-gap*gap));
            }
            if(wear==0)return 0;
            float falloff=SmoothStep(0,1,(margin-.17f)/.66f)*
                SmoothStep(0,1,Min(d-Start,Start+Span(trail)-d)/1.45f);
            return (relief-.102f*wear)*falloff;
        }

        internal float Height(int trail,float d,float x)
        {
            float h=BeforeGrooming(trail,d,x);
            return Working ? h*RemainingSnow(trail,d,x) : h;
        }

        // La lame aplanit la neige brassée juste devant les chenilles.
        // Le recouvrement central dépend de la largeur achetée.
        internal float RemainingSnow(int trail, float d, float x)
        {
            if (HeadingOut) return 1;
            if (HeadingHome) return 0;
            float overlap=Blade(trail)-WorkWidth(trail)*.5f;
            float side=Climbing(trail)?x:-x;
            float ahead=(Climbing(trail)?Start+Span(trail)-d:d-Start)-travel;
            float fresh=SmoothStep(0,1,InverseLerp(1.02f,1.58f,ahead));
            if(pass==0)return Max(fresh,SmoothStep(0,1,InverseLerp(overlap-.12f,overlap+.12f,side)));
            return fresh*SmoothStep(0,1,InverseLerp(overlap-.12f,overlap+.12f,-side));
        }

        // Les sauvegardes antérieures comptaient une à trois bandes.
        // Conserver la progression de la mission et sa place dans l'atelier.
        internal void ResumeCircuit(int trail)
        {
            if(!Working || bladeLevel!=0)return;
            bladeLevel=width;
            float distance=Clamp01(Progress(trail))*2;
            passes=2;
            pass=distance>=1?1:0;
            turn=0;
            travel=(distance-pass)*Span(trail);
            route=Clamp(route,-Preparation(trail),ReturnTicks(trail));
        }

        internal void FinishRun(long tick)
        {
            if (!Closed && ++runs == Limit) closedAt = tick;
        }

        internal void Begin()
        {
            bladeLevel=width;
            passes=2;
            rest=0;
            revision++;
        }

        internal float TimeLeft(int trail)
        {
            if(!HeadingHome)return float.PositiveInfinity;
            return (ReturnTicks(trail)-route)/(float)Balance.Hz;
        }

        internal void Advance(int trail,bool roadFree,int bumps)
        {
            if(route<0){route++;return;}
            if(route>0)
            {
                if(++route<=ReturnTicks(trail))return;
                Array.Clear(pressure,0,pressure.Length);
                pass=passes=runs=route=0;
                closedAt=0;
                travel=0;
                rest=BoardTicks;
                revision++;
                return;
            }
            if (turn > 0)
            {
                if (++turn < TurnTicks) return;
                pass++;
                turn = 0;
                travel = 0;
                return;
            }
            float remaining = Span(trail) - travel;
            float ramp = Clamp01(Min(travel, remaining) / 2.6f);
            // Garder les chenilles en appui sur le sommet des bosses aménagées.
            float speedLimit=Speed;
            for(int i=0;i<bumps;i++)
            {
                float gap=Abs(Distance(trail)-DomainLayout.MarkerDistance(trail,i,false));
                if(gap<3.6f)
                    speedLimit=Min(speedLimit,Lerp(3.15f,Speed,SmoothStep(0,1,InverseLerp(.5f,3.6f,gap))));
            }
            travel = Min(Span(trail), travel + Lerp(1.7f, speedLimit, Sqrt(ramp)) / Balance.Hz);
            if (travel < Span(trail)) return;
            if (pass + 1 < passes) { turn = 1; return; }
            if(roadFree)route=1;
        }
    }

    public sealed partial class StationSimulation
    {
        static int TrailNumber(Facility f) => f == Facility.School ? 0 : (int)f - (int)Facility.Blue + 1;
        public Snowpack Snow(int trail) => s.snow[trail];
        public bool AcceptingRuns(int trail) => RouteOpen(trail) && !Snow(trail).Closed;

        internal bool CallGroomer(int trail)
        {
            if (!Unlimited || !AcceptingRuns(trail)) return false;
            Snow(trail).runs = Snowpack.Limit;
            Snow(trail).closedAt = Tick;
            return true;
        }

        // A reservation survives the closure. A lift may resume loading while
        // the machine is finishing if even the fastest trip outlasts the work.
        bool ReadyTrail(Visitor g)
        {
            if (!RouteOpen(g.trail)) return false;
            var snow = Snow(g.trail);
            if (!snow.Closed || (g.trail == 2 && g.lift == 0)) return true;
            // Une fermeture ne doit jamais faire reculer un skieur dans la
            // trajectoire du siège qui arrive. Finir d'abord cette rangée.
            if (!snow.Working && EnteredPlatform(g)) return true;
            return snow.HeadingHome && snow.TimeLeft(g.trail) < PreviewRideSeconds(g.lift, AlpineEconomy.SpeedLimit) - 1f;
        }

        bool EnteredPlatform(Visitor g)
        {
            if (g.state != VisitState.LiftQueue || g.lift == Gondola) return false;
            var line = lines[LiftBase + g.lift];
            int capacity = SeatTarget(g.lift);
            float limit = DomainLayout.StartZ(g.lift) - (g.lift == 0 && capacity >= 3 ? 5.57f : 2.4f);
            int rank = line.IndexOf(g);
            if (rank < 0 || rank >= capacity) return false;
            if (g.together && rank > 0 && line[rank - 1].carId == g.carId) rank--;
            for (int i = rank; i < line.Count && i < capacity; i++)
                if (line[i].position.z > limit) return true;
            return false;
        }

        bool OnMountain(int trail)
        {
            foreach (var g in s.visitors)
            {
                if (g.trail == trail && (trail != 2 || g.lift == 1) && EnteredPlatform(g)) return true;
                if(g.trail==trail && g.state==VisitState.Lesson && !g.completed && g.attraction!=Facility.Rope)return true;
                if (g.trail == trail && !g.cancelled && (trail != 2 || g.lift == 1) && g.state >= VisitState.Boarding &&
                    g.state <= VisitState.Skiing) return true;
                // Une fois engagé dans la jonction, le skieur doit dégager la Bleue avant le damage.
                if (trail==3 && At(g,Facility.Tow) && g.rideStage==RideStage.Down && g.along>SurfaceLine.Get(Facility.Tow,g.model).descent.Length-2)return true;
                if (trail == 1 && At(g, RedLine) && g.rideStage == RideStage.Down &&
                    g.along > SorbiersLine.StopBeforeMerge + .001f) return true;
            }
            return false;
        }

        public int GroomerCount => Math.Max(1,s.groomers);
        public int OpenSlopes
        {
            get
            {
                int n=0;
                for(int i=0;i<4;i++)if(RouteOpen(i))n++;
                return n;
            }
        }
        public int AssignedTrail(int slot)
        {
            for(int i=0;i<4;i++)if(Snow(i).bay==slot+1)return i;
            return -1;
        }
        int FreeBay()
        {
            for(int k=0;k<GroomerCount;k++)if(AssignedTrail(k)<0)return k+1;
            return 0;
        }
        // À la jonction du bas, laisser sortir les derniers skieurs engagés
        // avant de présenter la lame. Les nouveaux départs attendent en amont.
        bool FrontOccupied()
        {
            foreach(var g in s.visitors)
                if(g.OnLink && g.loop==LoopPhase.Approach && g.position.x<21 ||
                   g.IsSkiing && !g.OnLink && g.trail<=1 && g.position.z<12.5f)return true;
            return false;
        }
        bool FrontReserved=>Snow(0).route!=0 || Snow(1).route!=0;

        // Un seul passage piéton coupe la route du col, au pied du jardin.
        // L’engin attend les piétons engagés. Les suivants s’arrêtent sur la rive.
        float GardenCrossing(int trail)
        {
            var snow=Snow(trail);
            if(snow.route==0)return 100;
            var path=GroomRoute.Access(trail,snow.bay-1);
            int k=GroomRoute.Transfer(snow,trail,path,out _);
            float d=GroomRoute.Distance(path,k/(float)GroomRoute.Ticks(path));
            var p=path.Position(d);
            return p.z>2?100:(SurfaceSnow.Middle-p.x)*(snow.HeadingHome?-1:1);
        }
        bool CrossingOccupied(int trail)
        {
            float gap=GardenCrossing(trail);
            if(gap<2.8f || gap>3.32f)return false;
            foreach(var v in s.visitors)
                if(v.state==VisitState.Activity && Abs(v.position.x-SurfaceSnow.Middle)<1 &&
                   Abs(v.position.z+1.45f)<1.76f)return true;
            return false;
        }
        bool WaitAtCrossing(Visitor g)
        {
            if(Abs(g.position.x-SurfaceSnow.Middle)>.58f || g.waypoint>=g.route.Length)return false;
            float z=g.position.z+1.45f;
            if(Abs(z)<1.76f || Abs(z)>1.99f || z*(g.route[g.waypoint].z+1.45f)>0)return false;
            // Laisser libre l'issue de la traversée. Une file qui remonte
            // du virage ne doit jamais s'immobiliser sur la chaussée pendant
            // que l'autre sens attend le passage de la dameuse.
            foreach (var other in s.visitors)
            {
                if (other == g || other.state != VisitState.Activity ||
                    Abs(other.position.x - g.position.x) > .4f) continue;
                float ahead = other.position.z + 1.45f;
                if (z < 0 ? ahead > z && ahead < 2.6f : ahead < z && ahead > -2.6f)
                { g.speed = 0; return true; }
            }
            for(int t=2;t<=3;t++)
            {
                float gap=GardenCrossing(t);
                if(gap>=-2.85f && gap<=5.4f){g.speed=0;return true;}
            }
            return false;
        }
        bool AccessFree()
        {
            for(int i=0;i<4;i++)if(Snow(i).route!=0)return false;
            return true;
        }
        void AdvanceGrooming()
        {
            for(int i=0;i<4;i++)
            {
                var snow=Snow(i);
                if(snow.rest>0 && --snow.rest==0)snow.bay=0;
                if(snow.Working && (i<2 || !CrossingOccupied(i)))
                    snow.Advance(i,AccessFree() && (i>=2 || !FrontOccupied()),BumpsCount(i));
            }
            // La voie d'accès est commune. Les pistes récemment fermées
            // ne doivent pas doubler une file déjà à l'arrêt, notamment la Noire.
            if (!AccessFree()) return;
            int first = -1;
            for (int i = 0; i < 4; i++)
            {
                var snow = Snow(i);
                if (!snow.Closed || snow.Working || snow.Dismounting ||
                    first >= 0 && snow.closedAt >= Snow(first).closedAt) continue;
                if (OnMountain(i) || i < 2 && FrontOccupied()) continue;
                first = i;
            }
            if (first < 0) return;
            int bay = FreeBay();
            if (bay == 0) return;
            var next = Snow(first);
            next.bay = bay;
            next.speed = Snow(0).speed;
            next.width = Snow(0).width;
            next.Begin();
            next.route = -next.Preparation(first);
        }
    }
}
