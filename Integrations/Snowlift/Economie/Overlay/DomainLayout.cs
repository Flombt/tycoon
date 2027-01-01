using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Snowlift
{
    // Référentiel commun du relief, des rubans, des ancrages et du réseau.
    // Les abscisses sont des distances parcourues en mètres dans l'espace.
    public static class DomainLayout
    {
        public const float SeatPitch = .80f, Drop = 3.32f, TurnRadius = 3.22f;
        public const float CabinAisle=2.88f, CabinPitch=.79f, BenchOffset=.86f;
        public const float PatrolX=15.3f, PatrolZ=62.25f;
        public static readonly string[] TrailNames = { "École", "Bleue", "Rouge", "Noire" };
        public static readonly string[] TrailKeys = { "ecole", "bleue", "rouge", "noire" };
        public static readonly string[] LiftNames = { "Les Mélèzes", "La Crête", "Les Arolles" };
        public static float StartZ(int lift) => lift == 1 ? 69.6f : lift == 2 ? 25f : 18f;
        public static float EndZ(int lift) => lift == 1 ? 97 : 54;
        public static float LineX(int lift) => lift == 2 ? -29f : 4.4f;
        public static float CenterX(int lift) => LineX(lift) + (lift == 2 ? TurnRadius : -TurnRadius);
        public static float Width(int trail) => trail == 0 ? 4.25f : trail == 1 ? 4.65f : 4.74f;

        static readonly float[] unloads = new float[3];
        static readonly RoadPath[] cables = { MakeCable(0), MakeCable(1), MakeCable(2) };
        static readonly RoadPath[] slopes = {
            Curve(7.7f,55.8f, 10.1f,52.4f, 10.6f,47, 13.5f,41, 10.1f,34, 12.8f,28, 9.6f,22, 12.2f,16, 11,11.8f, 9.4f,9),
            Curve(7.7f,55.8f, 16,56, 25,50, 21,43, 29,35, 22.5f,27, 24,19, 18,12, 12,9.3f, 9.4f,9),
            new RoadPath(Curve(1.42f,103.37f, -3.88f,103.81f, -8.36f,102.08f, -12,95, -7.2f,88, -16,80, -8.9f,72, -17.7f,59, -14.1f,48,
                -17.4f,39, -14.5f,31, -17.5f,23, -14.3f,17.4f, -15.2f,12.4f, -13.6f,9.45f), RedFinish),
            Curve(-32.7f,55.8f, -38,52, -34.8f,46, -40,39, -35,32, -39,26, -37.5f,18, -36.8f,12, -32.9f,4.7f, -24,4.16f, -19.3f,4.23f, -16.9f,4.49f)
        };
        // Le couloir entre la grande terrasse (-17,46) et le stock (-12,84)
        // se termine droit. Le dernier virage est terminé avant le chrono.
        const float FinishX = -15.21f;
        static Vector3 RedFinish(Vector3 p)
        {
            if (p.z >= 21.8f) return p;
            p.x = Lerp(p.x, FinishX, SmoothStep(0,1,InverseLerp(21.8f,16.9f,p.z)));
            return p;
        }

        public static float SnowHalfWidth(int trail,float d)
        {
            float half=Width(trail)*.5f;
            return trail==2 ? Lerp(half,1.88f,SmoothStep(0,1,InverseLerp(20,15.2f,Slope(trail).Position(d).z))) : half;
        }

        public static RoadPath Cable(int lift) => (uint)lift < cables.Length ? cables[lift] : null;
        public static RoadPath Slope(int trail) => (uint)trail < slopes.Length ? slopes[trail] : null;
        // Tracés de préparation. Construits uniquement à la lecture d'un ancien
        // skieur de haute vallée dont le point ne coïncide plus avec la piste.
        internal static RoadPath EarlierSlope(int trail, int version)
        {
            if (trail == 2)
                return Curve(1.42f,103.37f, -2,102.4f, -12,95, -7.2f,88, -16,80, -8.9f,72, -17.7f,59, -14.1f,48,
                    -17.4f,39, -14.5f,31, -17.5f,23, -14.3f,17.4f, -15.2f,12.4f, -13,7);
            return version == 5
                ? Curve(-32.7f,55.8f, -38,52, -34.8f,46, -40,39, -35,32, -39,26, -34,18, -31.1f,13, -22.5f,9, -13,7)
                : Curve(-32.7f,55.8f, -38,52, -34.8f,46, -40,39, -35,32, -39,26, -37.5f,18, -36.8f,12,
                    -32.9f,5.25f, -24,4.86f, -17.7f,5.28f, -13,7);
        }
        public static float Unload(int lift) => unloads[lift];
        // Under the lower cowl at the beginning of the return turn, clear of the queue.
        public static float Workshop(int lift) => Cable(lift).Length-TurnRadius*2.39f;
        // The turning bench swings farther as extra places are added.
        public static float ExitDepth(int places,int lift=0)
        {
            float depth = 4.25f+(Min(6,places)-2)*(6.21f-4.25f)/4;
            return lift==1 ? Max(5.49f,depth) : depth;
        }

        // L'écartement des deux brins et les pylônes sont fixes. Le modèle
        // huit places est une banquette compacte de 4,80 m, pas une extension
        // traversant le brin du retour. Les cabines ont deux rangs de quatre.
        public static float Pitch(int lift, int capacity) =>
            lift == 2 || capacity <= 6 ? SeatPitch : 6 * SeatPitch / capacity;
        public static Vector3 Exit(int lift) => Ground(LineX(lift),EndZ(lift)+1.8f);
        public static Vector3 Queue(int lift, int rank)
        {
            if(lift==2)return Ground(LineX(lift)-CabinAisle,StartZ(lift)-rank*CabinPitch);
            float x = LineX(lift) + (rank % 2 == 0 ? -.56f : .56f);
            return Ground(x, StartZ(lift) - 2.45f - (rank / 2) * 1.02f);
        }

        public static Vector3 Seat(int lift, Vector3 cablePosition, Vector3 forward, int seat, int capacity)
        {
            var right = Vector3.Cross(Vector3.up, forward).normalized;
            var center = cablePosition - Drop * Vector3.up;
            int row = lift == 2 ? capacity / 2 : capacity;
            center += right * ((seat % row - (row - 1) * .5f) * Pitch(lift,capacity));
            if (lift == 2) center += Vector3.Cross(right,Vector3.up) * (seat >= row ? BenchOffset : -BenchOffset);
            return center;
        }

        // Les emplacements restent stables. Un achat ajoute un seul obstacle sans
        // recentrer ceux déjà franchis ou approchés. Le premier se trouve à mi-pente.
        static readonly int[] runs = { 3, 6, 1, 5, 0, 7, 2, 4 };
        const float UsefulPart=.72f;
        public static float MarkerDistance(int trail,int index,bool slalom)
        {
            float part=(slalom?7-runs[index]+.75f:runs[index]+.25f)/8f;
            return Slope(trail).Length*((1f-UsefulPart)*.5f+part*UsefulPart);
        }
        public static float MarkerInfluence(int trail,bool slalom)
        {
            return Min(Slope(trail).Length*UsefulPart/8f*(slalom ? .48f : .36f),slalom?3.2f:1.75f);
        }
        public static float GateCenter(int index)
        {
            return (runs[index]&1)==0?-.44f:.44f;
        }
        public static float ProfileArc(float t) => Abs(t)>=1?0:(1f+Cos(PI*t))*.5f;
        public static float MoundHeight(float along,float transverse,int trail)
        {
            float edge=Width(trail)*.5f;
            if (Abs(along)>=1) return 0;
            float u=transverse/edge;
            float taper=SmoothStep(0,1,(edge-.17f-Abs(transverse))/.76f);
            // Crête cintrée, épaule amont longue et sortie plus ramassée.
            float crest=.17f+.21f*u-.34f*u*u;
            float t=(along-crest)/(along<crest?1+crest:1-crest);
            return (.535f-.155f*u*u)*ProfileArc(t)*taper;
        }
        public static Vector3 TrailDirection(int trail,float d)
        {
            var path=Slope(trail);
            float r=trail==0?1.35f:2.8f;
            return (path.Position(d+r)-path.Position(d-r)).normalized;
        }
        internal static float Lateral(int trail,float distance,float lane,int id,int slalom)
        {
            float drift=.27f*Sin(distance*.48f+id*1.6f);
            // Redresser les trois voies de freinage avant le déchaussage.
            if(trail==2)drift*=SmoothStep(0,1,(Slope(2).Length-distance)/5.7f);
            float across=lane+drift;
            for(int i=0;i<slalom;i++)
            {
                float t=(distance-MarkerDistance(trail,i,true))/MarkerInfluence(trail,true);
                if(Abs(t)<1)across+=(GateCenter(i)-.74f*drift)*ProfileArc(t);
            }
            float spread=SmoothStep(0,1,Clamp01(distance/3.15f));
            across=trail==3 ? Lerp(.76f*lane,across,spread) : across*spread;
            return across;
        }

        public static Vector3 RunPoint(int trail,float distance,float lane,int id,int bumps,int slalom,Snowpack snow=null)
        {
            var path=Slope(trail);
            var p=path.Position(distance);
            Vector3 right=Vector3.Cross(Vector3.up,TrailDirection(trail,distance)).normalized;
            float across=Lateral(trail,distance,lane,id,slalom);
            // Sur le plat de la Bleue, déchausser à l'est du retour à pied.
            // Garder les trois voies séparées jusqu'au dernier pas de glisse.
            if(trail==1 && distance>path.Length-6f)
                p.x+=1.45f*SmoothStep(0,1,(distance-path.Length+6f)/6f);
            var q=p+right*across;
            q=Ground(q.x,q.z);
            for(int i=0;i<bumps;i++)
            {
                float t=(distance-MarkerDistance(trail,i,false))/MarkerInfluence(trail,false);
                if(Abs(t)<1)q.y+=MoundHeight(t,across,trail);
            }
            if(snow!=null)q.y+=snow.Height(trail,distance,across);
            return q;
        }

        static RoadPath MakeCable(int lift) => MakeCable(lift, StartZ(lift), Ground, out unloads[lift]);
        internal static RoadPath EarlierGondola(out float unload) => MakeCable(2, 18f,
            (x,z) => new Vector3(x, NaturalHeight(x,z)+.14f, z), out unload);

        static RoadPath MakeCable(int lift, float z0, Func<float,float,Vector3> ground, out float unload)
        {
            float z1 = EndZ(lift), x0 = CenterX(lift);
            float side = LineX(lift) - x0;
            Vector3 bottom = ground(x0,z0) + Vector3.up*Drop;
            Vector3 top = ground(x0,z1) + Vector3.up*Drop;
            // Une ligne brisée tendue entre les galets. Au passage des quais les
            // deux tronçons sont plats et tangents aux demi-tours de poulie.
            Vector3[] spine = {
                bottom, bottom + Vector3.forward * 1.65f,
                ground(x0,z0+7f) + Vector3.up * (Drop+3.45f),
                ground(x0,(z1+z0)/2) + Vector3.up * (Drop+4.4f),
                ground(x0,z1-8f) + Vector3.up * (Drop+3.35f),
                top - Vector3.forward * 1.65f, top
            };
            var points = new List<Vector3>(90);
            foreach (var p in spine) points.Add(p + Vector3.right*side);
            unload = new RoadPath(points,0).Length;
            void Arc(Vector3 axis,float sign)
            {
                for(int i=1;i<=36;i++)
                {
                    float a=PI*i/36;
                    points.Add(axis+sign*new Vector3(side*Cos(a),0,TurnRadius*Sin(a)));
                }
            }
            Arc(top,1);
            for(int i=spine.Length-2;i>=0;i--) points.Add(spine[i]-Vector3.right*side);
            Arc(bottom,-1);
            return new RoadPath(points,0);
        }

        public static readonly RoadPath SorbiersRun=Curve(78.5f,113.5f,70,114.3f,62,111,54,102,46,99,36,92,
            33,86,23,80,18,72,22.8f,64,22,57.5f,24.2f,51.2f);

        internal static RoadPath Curve(params float[] xz)
        {
            var points = new List<Vector3>();
            int count=xz.Length/2;
            Vector2 Control(int i)
            {
                int k=Clamp(i,0,count-1)*2;
                return new Vector2(xz[k],xz[k+1]);
            }
            for(int i=0;i<count-1;i++)
            {
                Vector2 a=Control(i-1),b=Control(i),c=Control(i+1),d=Control(i+2);
                int steps=CeilToInt((c-b).magnitude/.35f);
                for(int j=0;j<steps;j++)
                {
                    float t=(float)j/steps;
                    Vector2 p=.5f*(2*b+(c-a)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);
                    points.Add(Ground(p.x,p.y));
                }
            }
            points.Add(Ground(xz[xz.Length-2],xz[xz.Length-1]));
            return new RoadPath(points,0);
        }

        // Bosses arrondies sur les trois parties larges, hors du raccord avec la Bleue.
        internal static float SorbiersRoll(float d,float lateral)
        {
            float t=d/SorbiersRun.Length;
            float u=(t<.345f?t-.24f:t<.55f?t-.45f:t-.65f)*SorbiersRun.Length;
            float v=lateral+(t<.345f?-.32f:t<.55f?.36f:0);
            float h=Max(0,1-u*u/10.24f-v*v/3.24f);
            return .34f*h*h;
        }

        // Emprise constructible libre de 20 × 18 m. Pas de bâtiment ni de tarif à ce stade.
        public static Vector3 Baths=>new Vector3(-70,2.4f,18);
        public const int GroundHalfWidth=180, SnowSouth=-266, SnowNorth=336;
        public const int SnowColumns=GroundHalfWidth+1;

        // Replats du village et du palier, pentes adoucies à leurs extrémités.
        public static float Height(float x, float z)
        {
            float y = NaturalHeight(x,z);
            // Le col des débutants et les deux gares des Sorbiers.
            if(x>38 && z>12)
            {
                // Le nez de la cabine dépasse la pince de 1,27 m en sortie de gare.
                // Laisser le replat se prolonger sous le début de la montée.
                float bottom=Min(Min((z-12)/8,(52.7f-z)/7.6f),Min((98-x)/4,(x-74)/4));
                y=Lerp(y,4.12f,SmoothStep(0,1,bottom));
                float top=Min(Min((z-95)/12,(139-z)/14),(115-x)/12);
                y=Lerp(y,27.33f,SmoothStep(0,1,(x-68)/10)*SmoothStep(0,1,top));
            }
            // La clairière des bains domine le snowpark, avec un accès par le sud-est.
            if(x< -52 && x> -95 && z>1 && z<45)
            {
                float w=SmoothStep(0,1,Min(Min((x+95)/10,(-52-x)/7),Min((z-1)/7,(45-z)/12)));
                y=Lerp(y,Baths.y,w);
            }
            // Replat sous le quai et les deux brins des Arolles. Le raccord
            // rejoint la pente avant les bords de la Noire et de la Rouge.
            if (x <= -33 || x >= -19 || z <= 21 || z >= 34) return y;
            float across = SmoothStep(0,1,Min(x+33,-19-x));
            float apron = 1-SmoothStep(0,1,InverseLerp(StartZ(2)+3,34,z));
            return Lerp(y,-.02f,across*apron);
        }

        static float NaturalHeight(float x, float z)
        {
            float y = -.02f + Rise(z,21,49,10) + Rise(z,70,94,13.4f);
            float rim = SmoothStep(0,1,InverseLerp(0,25,x<0?-x-43:x-103));
            // Le jardin est une clairière du village, même avant le premier achat.
            if(x< -35)rim*=1-SmoothStep(0,1,Min((8-z)/7,(x+86)/12));
            float summit = SmoothStep(0,1,InverseLerp(103,131,z));
            // Contreforts du col nord, à pente douce sur la piste de service.
            if(z>104) summit*=Lerp(1,.26f,SmoothStep(0,1,(z-104)/12));
            return y + (rim + summit) * (7.2f + 3.1f*Sin(.18f*z+.15f*x) + 2.7f*Cos(x*.19f-z*.09f));
        }

        public static Vector3 Ground(float x,float z) => new Vector3(x,Height(x,z)+.14f,z);
        static float Rise(float z,float a,float b,float height)
        {
            const float edge=3f;
            float t=Clamp(z-a,0,b-a);
            float d=b-a-t;
            float h=t<edge ? t*t/(2*edge) : d<edge ? b-a-edge-d*d/(2*edge) : t-edge*.5f;
            return height*h/(b-a-edge);
        }
    }
}
