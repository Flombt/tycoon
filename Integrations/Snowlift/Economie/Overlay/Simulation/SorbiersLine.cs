using System;
using System.Collections.Generic;
using UnityEngine;
using static Snowlift.SorbiersMarks;
using static Snowlift.ActivityLayout;
using static Snowlift.UpgradeAxis;

namespace Snowlift
{
    internal static class SorbiersLine
    {
        public const string Name="Les Sorbiers";
        public const float Shift=44f, X=42.2f+Shift, Width=4.7f;
        public static readonly UpgradeAxis[] Axes={Primary,CabinSize,CabinCount,CableSpeed,Terminals,CabinQueue,Gates,CabinFare};
        static readonly int[][] prices={
            new[]{35200},new[]{0,24600,83400},new[]{0,3000,5000,9000,16000},
            new[]{0,6900,15800,36200,71200},new[]{0,5000,14000},new[]{0,1500,2500,4000,7000},
            new[]{0,4000,10000},new[]{0,4000,6000,9000,14000}
        };
        public static int Max(UpgradeAxis axis)
        {
            int i=Array.IndexOf(Axes,axis);
            return i<0?0:prices[i].Length;
        }
        public static int Price(UpgradeAxis axis,int level)=>prices[Array.IndexOf(Axes,axis)][level];
        public static int Seats(int n)=>4+2*n;
        public static int Cars(int n)=>n==1?3:2*n;
        public static int Seconds(int n)=>n==5?34:72-8*n;
        public static int Places(int n)=>n==5?16:4+2*n;
        public static int Readers(int n)=>1<<(n-1);
        public static int Ticket(int n)=>n<=3?65+15*n:50+20*n;
        public static int Fare(int fare,int size,int terminals)=>Ticket(fare)+(size==3?25:10*(size-1))+10*(terminals-1);
        public static int Interest(ActivityState a)=>45+4*(a.count-1)+3*(a.speed-1)+2*(a.line-1)+4*(a.gates-1);
        public static int Model(int n)=>(n+1)/2;
        public static readonly Vector3 Base=new Vector3(X,4.12f,34), Peak=new Vector3(X,27.33f,114);
        public static readonly Vector3 Access=new Vector3(X,4.12f,25.7f);
        public static readonly Vector3 Dock=Base+Offset(GareBas_N1_Embarquement[0]);
        public static readonly Vector3 Exit=Peak+Offset(GareHaut_N1_Debarquement[0]);
        public static Vector3 Desk(int n)=>new Vector3(Shift+(n==1?34.6f:n==2?33.6f:33.3f),4.12f,25.4f);
        public static Vector3 Clerk(int n,int i)=>Desk(n)+Offset((n==1?Caisse_N1_Caissier:n==2?Caisse_N2_Caissier:Caisse_N3_Caissier)[i]);
        public static Vector3 Customer(int n,int i)=>Desk(n)+Offset((n==1?Caisse_N1_Client:n==2?Caisse_N2_Client:Caisse_N3_Client)[i]);
        static Vector3[] Fence(int model)=>model==1?Acces_N1_File:model==2?Acces_N2_File:Acces_N3_File;
        public static int LastMark(int model)=>Fence(model).Length-1;
        public static Vector3 Queue(int model,int i)=>Access+Offset(Fence(model)[i]);
        public static Vector3 Gate(int model,int i)=>Access+Offset((model==1?Acces_N1_Portillon:model==2?Acces_N2_Portillon:Acces_N3_Portillon)[i]);
        public static readonly float[] Towers={54,65,77,90,100};
        public static Vector3 Foot(float z)=>new Vector3(X,DomainLayout.Height(X,z),z);
        // Les trois fûts partagent le même gabarit pour ne jamais soulever une cabine en ligne.
        public static float TowerScale(int n)=>Pylone_N3_Cable_Montee[0].y/
            (n==1?Pylone_N1_Cable_Montee:n==2?Pylone_N2_Cable_Montee:Pylone_N3_Cable_Montee)[0].y;
        static readonly Vector3 bottom=Base+Offset(GareBas_N1_Axe_Poulie[0]),top=Peak+Offset(GareHaut_N1_Axe_Poulie[0]);
        public static readonly RoadPath Up=Strand(true), Down=Strand(false);
        static RoadPath Strand(bool up)
        {
            var p=new List<Vector3>();
            // Quart de poulie depuis le milieu du quai, puis tangente commune aux trois gares.
            void Arc(Vector3 axis,float start)
            {
                for(int i=0;i<=24;i++)
                {
                    float angle=start+Mathf.PI*.5f*i/24;
                    p.Add(axis+DomainLayout.TurnRadius*new Vector3(Mathf.Sin(angle),0,-Mathf.Cos(angle)));
                }
            }
            Arc(up?bottom:top,up?0:Mathf.PI);
            var from=up?Base+Offset(GareBas_N3_Cable_Droit[0]):Peak+Offset(GareHaut_N3_Cable_Gauche[0]);
            p.Add(from);
            // La cabine reste à l’aplomb de sa pince. Le brin repose sur toute
            // la batterie de galets. Arrondir les raccords à chaque extrémité.
            Vector3 support=Vector3.forward*(up?1.77f:-1.77f);
            void Span(Vector3 to)
            {
                float length=Mathf.Abs(to.z-from.z);
                float blend=Mathf.Min(1.6f,.37f*length);
                float Rise(float d)=>d*d/(2*blend);
                int count=Mathf.CeilToInt(blend/.23f);
                for(int i=1;i<=count;i++)Add(blend*i/count);
                for(int i=count;i>=0;i--)Add(length-blend*i/count);
                void Add(float d)
                {
                    float t=(d<=blend?Rise(d):length-blend-Rise(length-d))/(length-blend);
                    p.Add(new Vector3(from.x,Mathf.Lerp(from.y,to.y,t),Mathf.Lerp(from.z,to.z,d/length)));
                }
            }
            for(int i=0;i<Towers.Length;i++)
            {
                var saddle=Foot(Towers[up?i:Towers.Length-1-i])+Offset((up?Pylone_N3_Cable_Montee:Pylone_N3_Cable_Descente)[0]);
                Span(saddle-support);
                from=saddle+support;
                p.Add(from);
            }
            Span(up?Peak+Offset(GareHaut_N3_Cable_Droit[0]):Base+Offset(GareBas_N3_Cable_Gauche[0]));
            Arc(up?top:bottom,up?Mathf.PI*.5f:Mathf.PI*1.5f);
            return new RoadPath(p,0);
        }

        public static readonly float Merge=FindMerge();
        public static readonly float StopBeforeMerge=DomainLayout.SorbiersRun.Length-2.85f;
        static float FindMerge()
        {
            float best=0,min=float.MaxValue;
            var p=DomainLayout.SorbiersRun.Position(DomainLayout.SorbiersRun.Length);
            for(float d=12;d<25;d+=.01f)
            {
                float sq=(DomainLayout.Slope(1).Position(d)-p).sqrMagnitude;
                if(sq<min){min=sq;best=d;}
            }
            return best;
        }

        static readonly Vector3[][] Walkways = { null, Walkway(1), Walkway(2), Walkway(3) };
        public static Vector3[] Approach => Walkways[1];
        public static Vector3[] ApproachFor(int line) => Walkways[Model(line)];
        static Vector3[] Walkway(int model)
        {
            var result=new List<Vector3>{new Vector3(9.85f,.12f,6.6f),new Vector3(9.85f,.12f,-4.95f),
                new Vector3(X-1,.06f,-4.95f),new Vector3(X-1,.06f,11),new Vector3(X-4.2f,.06f,12)};
            // Le côté ouvert change avec le serpentin. Le contourner par le bas
            // et entrer par la dernière marque, même quand la file est vide.
            var tail=Queue(model,LastMark(model));
            float side=tail.x+Mathf.Sign(tail.x-X)*1.24f;
            void Via(float x,float z) => result.Add(new Vector3(x,DomainLayout.Height(x,z)+.07f,z));
            for(int z=13;z<=18;z++) Via(X-4.2f,z);
            int steps=Mathf.CeilToInt(Mathf.Abs(side-(X-4.2f)));
            for(int k=1;k<=steps;k++) Via(Mathf.Lerp(X-4.2f,side,k/(float)steps),18.6f);
            for(float z=19.3f;z<tail.z-.45f;z+=.55f) Via(side,z);
            result.Add(new Vector3(side,tail.y,tail.z));
            return result.ToArray();
        }
    }

    [Serializable]
    public sealed class SorbiersCar
    {
        public double phase;
        public int size=1;
        public int Capacity=>SorbiersLine.Seats(size);
        public bool AtBase=>phase<.1;
        public bool AtPeak=>phase>=1.1 && phase<1.2;
        public float Door
        {
            get
            {
                if(!AtBase && !AtPeak)return 0;
                float t=(float)(AtBase?phase:phase-1.1);
                return Mathf.SmoothStep(0,1,Mathf.Min(t,.1f-t)/.014f);
            }
        }
        public void Pose(out Vector3 floor,out Quaternion rotation)
        {
            bool up=phase<1.1;
            var path=up?SorbiersLine.Up:SorbiersLine.Down;
            float t=Mathf.Clamp01((float)(phase-(up?.1:1.2)));
            const float ramp=.068f;
            float rest=1-t;
            float d=path.Length*(t<ramp?t*t/(2*ramp):rest<ramp?1-ramp-rest*rest/(2*ramp):t-ramp*.5f)/(1-ramp);
            var grip=path.Position(d);
            var tangent=Vector3.ProjectOnPlane(path.Position(d+.13f)-path.Position(d-.13f),Vector3.up);
            if(d<.01f)tangent=up?Vector3.right:Vector3.left;
            // Horizontal tangent. Remain usable in the headless economy simulator.
            float yaw=.5f*(Mathf.Atan2(tangent.x,tangent.z)+Mathf.PI);
            rotation=new Quaternion(0,Mathf.Sin(yaw),0,Mathf.Cos(yaw));
            floor=grip-rotation*_N1_Pince[0];
        }
        public Vector3 Seat(int i,out Vector3 facing)
        {
            Pose(out var origin,out var rotation);
            var mark=(size==1?_N1_Place:size==2?_N2_Place:_N3_Place)[i];
            facing=rotation*(mark.z>0?Vector3.back:Vector3.forward);
            return origin+rotation*mark-Vector3.up*.465f;
        }
        internal SorbiersCar Copy()=>(SorbiersCar)MemberwiseClone();
    }

    [Serializable]
    public sealed class SorbiersFleet
    {
        public List<SorbiersCar> cars=new List<SorbiersCar>();
        public int owned=1,selected;
        public bool mix;
        internal SorbiersFleet Copy()
        {
            var result=(SorbiersFleet)MemberwiseClone();
            result.cars=cars.ConvertAll(c=>c.Copy());
            return result;
        }
        internal void Open()
        {
            for(int i=0;i<3;i++)cars.Add(new SorbiersCar{phase=(3-i)%3*2.2/3});
        }
        internal void Advance(ActivityState a)
        {
            int n=cars.Count;
            int goal=SorbiersLine.Cars(a.count);
            bool adding=n<goal;
            double step=StationSimulation.StepSeconds/SorbiersLine.Seconds(a.speed);
            double pitch=2.2/goal;
            double lead=cars[0].phase;
            bool aligned=true;
            // Resserrement progressif sur la ligne. Le créneau libre rejoint ensuite le quai.
            for(int i=0;i<n;i++)
            {
                var car=cars[i];
                double delta=lead-pitch*i-car.phase;
                delta-=Math.Round(delta/2.2)*2.2;
                if(Math.Abs(delta)>.001)aligned=false;
                double change=car.AtBase || car.AtPeak?0:Math.Max(-step*.26,Math.Min(step*.26,delta));
                car.phase+=step+change;
                if(car.phase>=2.2){car.phase-=2.2;car.size=a.size;}
            }
            double slot=n*pitch;
            if(adding && aligned && lead<slot && lead+step>=slot)
                cars.Add(new SorbiersCar{phase=lead+step-slot,size=a.size});
        }
    }
}
