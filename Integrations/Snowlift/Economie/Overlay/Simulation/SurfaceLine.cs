using System;
using UnityEngine;
using static Snowlift.SurfaceMarks;
using static UnityEngine.Mathf;

namespace Snowlift
{
    internal sealed class SurfaceLine
    {
        public static bool Is(Facility f)=>f>=Facility.Carpet && f<=Facility.Tow;
        public static int Index(Facility f)=>(int)f-(int)Facility.Carpet;
        public static SurfaceLine Get(Facility f,int n)=>all[5*Index(f)+n-1];
        public static readonly Facility[] Types={Facility.Carpet,Facility.Rope,Facility.Tow};
        // Mêmes repères pour les trois couleurs de portique.
        public static readonly Vector3[][] Places={null,TapisAcces_N1_File,TapisAcces_N2_File,TapisAcces_N3_File,TapisAcces_N4_File,TapisAcces_N5_File};
        public static readonly Vector3[][] Gates={null,TapisAcces_N1_Portillon,TapisAcces_N2_Portillon,TapisAcces_N3_Portillon,TapisAcces_N4_Portillon,TapisAcces_N5_Portillon};
        static readonly SurfaceLine[] all={
            new(Facility.Carpet,1,10,0.5f,5,1,2f,710,0,10,
                TapisComplet_N1_Entree,TapisComplet_N1_Sortie,null,null,null,null,
                TapisComplet_N1_Trajet_1),
            new(Facility.Carpet,2,15,0.6f,8,1,1.875f,1140,280,14,
                TapisComplet_N2_Entree,TapisComplet_N2_Sortie,null,null,null,null,
                TapisComplet_N2_Trajet_1),
            new(Facility.Carpet,3,21,0.7f,24,1,1.75f,2130,500,20,
                TapisComplet_N3_Entree,TapisComplet_N3_Sortie,null,null,null,null,
                TapisComplet_N3_Trajet_1,TapisComplet_N3_Trajet_2),
            new(Facility.Carpet,4,28,0.85f,32,1,1.75f,3980,850,28,
                TapisComplet_N4_Entree,TapisComplet_N4_Sortie,null,null,null,null,
                TapisComplet_N4_Trajet_1,TapisComplet_N4_Trajet_2),
            new(Facility.Carpet,5,36,1f,63,1,1.7142857f,6390,1420,40,
                TapisComplet_N5_Entree,TapisComplet_N5_Sortie,null,null,null,null,
                TapisComplet_N5_Trajet_1,TapisComplet_N5_Trajet_2,TapisComplet_N5_Trajet_3),
            new(Facility.Rope,1,12,0.8f,4,1,2.4f,2060,0,12,
                CordeComplete_N1_Entree,CordeComplete_N1_Sortie,CordeComplete_N1_Roues,null,null,null,
                CordeComplete_N1_Trajet_1),
            new(Facility.Rope,2,18,1f,8,1,2f,2580,520,18,
                CordeComplete_N2_Entree,CordeComplete_N2_Sortie,CordeComplete_N2_Roues,null,null,null,
                CordeComplete_N2_Trajet_1),
            new(Facility.Rope,3,26,1.2f,12,1,1.9f,4130,860,26,
                CordeComplete_N3_Entree,CordeComplete_N3_Sortie,CordeComplete_N3_Roues,null,null,null,
                CordeComplete_N3_Trajet_1),
            new(Facility.Rope,4,34,1.5f,32,1,2f,6540,1550,36,
                CordeComplete_N4_Entree,CordeComplete_N4_Sortie,CordeComplete_N4_Roues,null,null,null,
                CordeComplete_N4_Trajet_1,CordeComplete_N4_Trajet_2),
            new(Facility.Rope,5,44,1.8f,68,2,2.4f,10320,2410,50,
                CordeComplete_N5_Entree,CordeComplete_N5_Sortie,CordeComplete_N5_Roues,null,null,null,
                CordeComplete_N5_Trajet_1,CordeComplete_N5_Trajet_2),
            new(Facility.Tow,1,26,1.5f,4,1,6f,14000,0,60,
                TirefesseStation_N1_Entree,TirefesseStation_N1_Sortie,TirefesseStation_N1_Roues,TirefesseStation_N1_Cable,TirefesseStation_N1_Embarquement,TirefesseStation_N1_Lacher,
                TirefesseStation_N1_Trajet_1),
            new(Facility.Tow,2,34,2f,6,1,5.4f,11200,2800,80,
                TirefesseStation_N2_Entree,TirefesseStation_N2_Sortie,TirefesseStation_N2_Roues,TirefesseStation_N2_Cable,TirefesseStation_N2_Embarquement,TirefesseStation_N2_Lacher,
                TirefesseStation_N2_Trajet_1),
            new(Facility.Tow,3,44,2.5f,9,1,4.8f,16800,5040,105,
                TirefesseStation_N3_Entree,TirefesseStation_N3_Sortie,TirefesseStation_N3_Roues,TirefesseStation_N3_Cable,TirefesseStation_N3_Embarquement,TirefesseStation_N3_Lacher,
                TirefesseStation_N3_Trajet_1),
            new(Facility.Tow,4,54,3f,20,2,5.4f,25200,7840,135,
                TirefesseStation_N4_Entree,TirefesseStation_N4_Sortie,TirefesseStation_N4_Roues,TirefesseStation_N4_Cable,TirefesseStation_N4_Embarquement,TirefesseStation_N4_Lacher,
                TirefesseStation_N4_Trajet_1),
            new(Facility.Tow,5,64,3.5f,26,2,4.8f,39200,11200,170,
                TirefesseStation_N5_Entree,TirefesseStation_N5_Sortie,TirefesseStation_N5_Roues,TirefesseStation_N5_Cable,TirefesseStation_N5_Embarquement,TirefesseStation_N5_Lacher,
                TirefesseStation_N5_Trajet_1),
        };
        public readonly Facility type;
        public readonly int level,length,capacity,seats,cost,lineCost,fare,carriers;
        public readonly float speed,gap,radius,halfLoop,board,release;
        public readonly Vector3 origin,access;
        public readonly Vector3[] entry,exit,wheels,cable;
        public readonly Vector3[][] lanes;
        public readonly RoadPath descent;
        public readonly float merge;
        // La deuxième sortie arrive 1,70 m plus à droite. Faire la
        // jonction à son aplomb garde la même courbe pour les skieurs
        // qui étaient déjà sur la descente dans une ancienne partie.
        internal float StartDistance => type == Facility.Rope && lanes.Length > 1 ? 1.7f : 0f;
        internal Vector3 StartPoint => descent.Position(StartDistance);
        public int Trips=>type==Facility.Tow?2:3;
        public string Key=>(type==Facility.Carpet?"TapisComplet":type==Facility.Rope?"CordeComplete":"TirefesseStation")+"_N"+level;
        public string Prefix=>type==Facility.Carpet?"Tapis":type==Facility.Rope?"Corde":"Tirefesse";
        public Vector3 World(Vector3 p)=>origin+p;
        public Quaternion Rotation=>Quaternion.identity;
        public Vector3 Gate(Vector3 p)=>World(access+p);
        // Le virage doit être terminé avant la barrière frontale, y compris au niveau 5.
        public float ForecourtZ => origin.z - 10.69f;
        public Vector3 Mouth(int tier)
        {
            var queue = Places[tier];
            Vector3 p = queue[queue.Length-1];
            p.x += Sign(p.x) * (type == Facility.Tow ? 1.58f : 1.28f);
            return Gate(p);
        }
        public int Interest(int line)=>(type==Facility.Carpet?18:type==Facility.Rope?16:40)+3*(level-1)+4*(line-1);

        SurfaceLine(Facility type,int level,int length,float speed,int capacity,int seats,float gap,int cost,int lineCost,int fare,
            Vector3[] entry,Vector3[] exit,Vector3[] wheels,Vector3[] cable,Vector3[] load,Vector3[] unload,params Vector3[][] lanes)
        {
            this.type=type;this.level=level;this.length=length;this.speed=speed;this.capacity=capacity;this.seats=seats;
            this.gap=gap;this.cost=cost;this.lineCost=lineCost;this.fare=fare;
            this.entry=entry;this.exit=exit;this.wheels=wheels;this.cable=cable;this.lanes=lanes;
            bool tow=type==Facility.Tow;
            radius=tow?cable[0].x:.62f;
            origin=tow?new Vector3(-50,.14f,14):SurfaceSnow.Base(type,length);
            access=new Vector3(tow?radius*.6f:type==Facility.Rope && level<=3?.95f:0,0,tow?-5.2f:-4.3f);
            if(tow)
            {
                var path=new Vector3[lanes[0].Length+1];
                lanes[0].CopyTo(path,0);
                path[0]=load[0];path[path.Length-1]=unload[0];lanes[0]=path;
            }
            carriers=Max(2,RoundToInt(2*(length+PI*radius)/gap));
            halfLoop=carriers*gap*.5f;
            // Le groupe à deux se met en ligne au-delà de la poulie basse.
            // Le lâcher des poignées précède le carter de la poulie haute.
            board=tow?ClampPoint(load[0]):type==Facility.Rope?(seats==2?1.86f:1.26f):0;
            release=tow?ClampPoint(unload[0]):type==Facility.Rope?length-1.42f:length;
            descent=SurfaceSnow.Descent(type,length,level);
            if(tow)
            {
                var slope=DomainLayout.Slope(3);
                var end=descent.Position(descent.Length);
                float best=float.MaxValue;
                for(float d=0;d<slope.Length;d+=.05f)
                {
                    var p=slope.Position(d);
                    float dist=(p.x-end.x)*(p.x-end.x)+(p.z-end.z)*(p.z-end.z);
                    if(dist<best){best=dist;merge=d;}
                }
            }
        }
        // La pince est en avant du skieur. Le bras seul est à 34° de la verticale.
        float ClampPoint(Vector3 p)
        {
            float z=p.z;
            for(int i=0;i<10;i++)z=p.z+.25f+(Height(cable,z)-p.y-.575f)*.6745085f;
            return z;
        }
        public static float Height(Vector3[] path,float z)
        {
            int a=0,b=path.Length-1;
            while(b-a>1){int m=(a+b)/2;if(z<path[m].z)b=m;else a=m;}
            return Lerp(path[a].y,path[b].y,InverseLerp(path[a].z,path[b].z,z));
        }
        public float RiderZ(float z)
        {
            if(type==Facility.Rope)return z-.31f;
            if(type!=Facility.Tow)return z;
            float top=Height(cable,z)-.575f;
            float y=z-2.5f;
            for(int i=0;i<6;i++)y=z-.25f-(top-Height(lanes[0],y))*.6745085f;
            return Clamp(y,.75f,length-3.1f);
        }
        public Vector3 Rider(int lane,int seat,float z)
        {
            var path=lanes[lane];
            float x=path[0].x;
            if (seats == 2 && type == Facility.Tow) x += seat == 0 ? -.32f : .32f;
            float y=Height(path,z);
            if(type==Facility.Rope)y=SurfaceSnow.East(length,z)+.045f;
            return World(new Vector3(x,y,z));
        }
        // La corde double transporte les deux clients l'un derrière l'autre.
        // Chacun saisit une poignée depuis l'extérieur de la boucle, sans
        // traverser le câble ni contourner la poulie par l'intérieur.
        public int Handles => type == Facility.Rope ? seats : 1;
        double Offset(int side) => Handles == 2 ? side * (double)gap * .5 : 0;
        public float Phase(long tick,int slot,int side=0)=>
            (float)(((double)tick*speed/Balance.Hz+slot*(double)gap+Offset(side))%(2*halfLoop));
        public int AtBoard(long tick,int side=0)
        {
            double s=((double)tick*speed/Balance.Hz+Offset(side)-board)%(2*halfLoop);
            int i=(int)Math.Floor(s/gap);
            return (carriers-i)%carriers;
        }
    }
}
