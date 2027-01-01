using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Snowlift.DomainLayout;

namespace Snowlift
{
    // Échantillonnage sur la diagonale du versant. L'union des empreintes précède
    // le dessin des rives. Une seule face par demi-case, même à quatre branches.
    internal sealed class SnowNetwork
    {
        internal static readonly Facility[] Branches={Facility.Lessons,Facility.Sorbiers,Facility.Blue,Facility.Red,Facility.Black,
            Facility.Pisteurs,Facility.SpruceTow};
        // Accès piéton derrière le palier haut, hors du départ des deux pistes.
        internal static readonly RoadPath PatrolApproach=Curve(8.7f,58.4f,10.75f,59.05f,12.45f,59.25f,14.14f,59.9f);
        const int Scale=4, West=-88, South=-44, Columns=204*Scale, Rows=184*Scale;
        const float Step=1f/Scale, Halo=1.05f;
        struct Sample
        {
            public int cell,vertex;
            public float edge,along,across,tracks,clearance;
        }
        // Table dense d'indices, données seulement sur les bandes parcourues.
        readonly int[] index=new int[Columns*Rows];
        Sample[] samples=new Sample[32768];
        float[] scratch=new float[32768];
        int used;
        readonly List<Vector3> points=new();
        readonly List<Vector4> fields=new();
        readonly List<Vector2> rims=new();
        readonly List<int> faces=new();
        readonly List<Vector3> lights=new();
        readonly List<Vector3> candidates=new();
        internal IReadOnlyList<Vector3> Lights=>lights;

        static Vector3 Position(int i)=>new Vector3(West+(i%Columns)*Step,0,South+(i/Columns)*Step);
        static int Cell(Vector3 p)=>RoundToInt((p.x-West)*Scale)+Columns*RoundToInt((p.z-South)*Scale);
        static float Ease(float a,float b,float x)=>SmoothStep(0,1,InverseLerp(a,b,x));
        static Vector3 P(float x,float z)=>new Vector3(x,0,z);
        internal static float BusLoopClearance(Vector3 p)
        {
            float x=p.x-(BusLayout.InX-BusLayout.Radius);
            float z=p.z-BusLayout.TurnZ;
            return Sqrt(x*x+z*z)-BusLayout.Radius-BusLayout.TurnOutside;
        }

        // Distance signée à un segment de rayon variable. Les coordonnées des
        // chenilles restent en mètres, y compris dans les courbes et sur les pentes.
        void Segment(Vector3 a,Vector3 b,float ra,float rb,float from,float to,
            float inkA=0,float inkB=0,bool piste=false)
        {
            a.y=b.y=0;
            var axis=b-a;
            float sq=axis.sqrMagnitude;
            if(sq<.000001f)return;
            float range=Max(ra,rb)+(piste?1.65f:Halo);
            int x0=FloorToInt((Min(a.x,b.x)-range-West)*Scale),x1=CeilToInt((Max(a.x,b.x)+range-West)*Scale);
            int z0=FloorToInt((Min(a.z,b.z)-range-South)*Scale),z1=CeilToInt((Max(a.z,b.z)+range-South)*Scale);
            if(x0<2 || x1>=Columns-2 || z0<2 || z1>=Rows-2)
                throw new System.ArgumentOutOfRangeException(nameof(a),"Chemin hors du domaine "+a);
            float inv=1/sq,limit=range*range;
            for(int z=z0;z<=z1;z++)
            {
                float dz=South+z*Step-a.z;
                for(int x=x0;x<=x1;x++)
                {
                    int cell=z*Columns+x,k=index[cell];
                    if(piste && k==0)continue;
                    float dx=West+x*Step-a.x;
                    float t=Clamp01((dx*axis.x+dz*axis.z)*inv);
                    float u=dx-t*axis.x,v=dz-t*axis.z,dist=u*u+v*v;
                    if(dist>limit)continue;
                    float gap=ra+(rb-ra)*t-Sqrt(dist);
                    if(piste)
                    {
                        samples[k].clearance=Min(samples[k].clearance,-gap);
                        continue;
                    }
                    if(k==0)
                    {
                        if(++used==samples.Length)System.Array.Resize(ref samples,used*2);
                        index[cell]=k=used;
                        samples[k]=new Sample{cell=cell,edge=-10,clearance=10,vertex=-1};
                    }
                    ref var node=ref samples[k];
                    if(gap<=node.edge)continue;
                    node.edge=gap;
                    node.tracks=inkA+(inkB-inkA)*t;
                    node.across=Sqrt(dist)*(dx*axis.z-dz*axis.x<0?-1:1);
                    node.along=from+(to-from)*t;
                }
            }
        }

        void Road(RoadPath path,float width,float start=0,float end=float.MaxValue,
            System.Func<float,float> radius=null,System.Func<float,float> ink=null,bool piste=false)
        {
            end=Min(end,path.Length);
            float step=piste?.54f:ink!=null?.32f:.48f;
            int n=CeilToInt((end-start)/step);
            var a=path.Position(start);
            float r=radius?.Invoke(start)??width,m=ink?.Invoke(start)??0,d=start;
            for(int i=1;i<=n;i++)
            {
                float e=Lerp(start,end,i/(float)n),s=radius?.Invoke(e)??width,l=ink?.Invoke(e)??0;
                var b=path.Position(e);
                Segment(a,b,r,s,d,e,m,l,piste);
                a=b;d=e;r=s;m=l;
            }
        }
        void Link(Vector3 a,Vector3 b,float radius)=>Segment(a,b,radius,radius,0,0);
        void Walk(RoadPath path,float radius)
        {
            Road(path,radius);
            for(float d=4.2f;d<path.Length-3;d+=8.35f)
            {
                var p=path.Position(d)+Vector3.Cross(Vector3.up,path.Direction(d)).normalized*(radius+.29f);
                if(p.z< -8 || p.x< -51)candidates.Add(p);
            }
        }

        void Service(int first,bool split,int garages)
        {
            var main=GroomRoute.Access(first,0);
            bool high=first==2;
            float start=high?3.55f+GroomRoute.Spacing*(garages-1)+1.55f:2.5f;
            var spur=GroomRoute.Access(first+1,0);
            float fork=0;
            if(split)
            {
                // Commencer dans le tronc commun, sans retracer toute la crête.
                while(fork<Min(main.Length,spur.Length) &&
                    (main.Position(fork)-spur.Position(fork)).sqrMagnitude<.25f)fork+=.2f;
                Lane(spur,fork,true);
            }
            Lane(main,start,false);
            void Lane(RoadPath way,float begin,bool branch)
            {
                float Marks(float d)
                {
                    float fade=Ease(begin+(branch?2.45f:1),begin+(branch?4:2.3f),d)*Ease(1.95f,4.2f,way.Length-d);
                    if(split && !branch)fade*=Ease(2.42f,4.06f,Abs(d-fork));
                    if(high && split)
                    {
                        var delta=way.Position(d)-main.Position(fork);
                        fade*=Ease(2.94f,4.52f,delta.magnitude);
                    }
                    if(high && !branch)
                    {
                        var p=way.Position(d);
                        if(p.z<0)fade*=Ease(1.42f,2.52f,Abs(p.x-SurfaceSnow.Middle));
                    }
                    return fade;
                }
                Road(way,1.15f,begin,ink:Marks);
                if(!high)return;
                for(float d=begin+9;d<way.Length-5;d+=9)
                {
                    if(split && !branch && Abs(d-fork)<5)continue;
                    var p=way.Position(d)+Vector3.Cross(Vector3.up,way.Direction(d)).normalized*1.48f;
                    if(p.z>17)candidates.Add(p);
                }
            }
        }

        void Beginner(SurfaceLine line,int tier,bool together)
        {
            bool tow=line.type==Facility.Tow,carpet=line.type==Facility.Carpet;
            var path=line.descent;
            float Radius(float d)=>tow?1.8f:carpet?SmoothStep(1.58f,2.1f,(d-5)/5):2.1f;
            Road(path,2.1f,radius:Radius);
            var top=path.Position(0);
            foreach(var exit in line.exit)
            {
                var pos=line.World(exit);
                if(tow)Segment(pos,top,1.17f,1.8f,0,0);
                else
                {
                    var elbow=P(pos.x,top.z);
                    Link(pos,elbow,1.04f);
                    Link(elbow,top,1.12f);
                }
            }
            for(float d=3;d<path.Length-3;d+=5.8f)
            {
                var p=path.Position(d);
                if(together && !tow && (carpet && p.z<49 || !carpet && Abs(p.z-49)<4))continue;
                var side=Vector3.Cross(Vector3.up,path.Direction(d)).normalized;
                for(int sign=-1;sign<=1;sign+=2)candidates.Add(p+sign*side*(Radius(d)+.35f));
            }

            var queue=SurfaceLine.Places[tier];
            var mouth=line.Mouth(tier);
            if(tow)
            {
                // Un seuil large suit la rangée basse. L'entrée s'ouvre
                // progressivement depuis l'allée, du côté de l'entrée réelle.
                float outside=Sign(queue[queue.Length-1].x);
                float landingZ=Max(1.37f,mouth.z-.83f);
                float otherSide=line.origin.x+line.access.x-outside*3.46f;
                Link(P(mouth.x,landingZ),P(otherSide,landingZ),1.13f);
                Segment(P(mouth.x,1.08f),mouth,.78f,1.12f,0,0);
                var entry=Curve(mouth.x+outside*4.7f,1.22f,
                    mouth.x+outside*2.55f,Lerp(1.25f,landingZ,.48f),
                    mouth.x+outside*.68f,landingZ+.06f,mouth.x,mouth.z);
                Road(entry,1.12f,radius:d=>Lerp(.76f,1.12f,Ease(0,entry.Length*.78f,d)));
                return;
            }
            const float middle=SurfaceSnow.Middle,walk=SurfaceSnow.WalkZ;
            float x=line.origin.x,z=line.ForecourtZ;
            var corner=P(x,walk);
            Link(P(middle,walk),corner,.96f);
            Link(corner,P(x,z),.94f);
            // Le parvis suit la largeur réelle du tourniquet.
            float span=Abs(queue[queue.Length-1].x)+.9f;
            Link(P(x+line.access.x-span,z),P(x+line.access.x+span,z),.93f);
            Link(P(x+line.access.x-span,z+.76f),P(x+line.access.x+span,z+.76f),.89f);
            Link(P(mouth.x,z),mouth,.86f);
        }

        void Layout(StationSimulation game,SurfaceSnow ground,IReadOnlyList<SurfaceLine> runs)
        {
            bool Open(Facility f)=>game.ActiveLevel(f)>0;
            bool high=Open(Facility.Red)||Open(Facility.Black);
            bool cabin=Open(Facility.Sorbiers);
            // Au tournant des navettes, le sol naturel reste praticable sans
            // ajouter un contour serré entre le goudron et la piste.
            Walk(Curve(-38.3f,.83f,-50,.83f,-56,.83f,-59,2,-61,5.75f,-63.7f,7.45f,
                -67.2f,6.74f,-71.7f,6.44f,-78,6.44f),.88f);
            var front=new List<Vector3>{P(9.85f,4),P(9.85f,-4.95f),P(cabin?SorbiersLine.X-1:56,-4.95f)};
            if(cabin)
            {
                front.Add(P(SorbiersLine.X-1,10.8f));
                front.Add(P(SorbiersLine.X-4.2f,12.4f));
                front.Add(P(SorbiersLine.X-4.2f,20.8f));
                Link(P(SorbiersLine.X-4.2f,20.8f),P(SorbiersLine.X-4.2f,22),1.98f);
                var exit=SorbiersLine.Exit;
                var join=SorbiersRun.Position(0);
                var landing=Curve(exit.x,exit.z,82.4f,exit.z,80.52f,118.25f,78.86f,116.15f,join.x,join.z);
                Road(landing,1.85f,radius:d=>Lerp(1.57f,2.25f,Ease(3f,landing.Length,d)));
            }
            Walk(new RoadPath(front,2.25f),1.06f);
            if(Open(Facility.Snowpark))
            {
                var p=ActivityLayout.Line(Facility.Snowpark);
                Walk(new RoadPath(new[]{P(-36.6f,-1.7f),P(-36.6f,p.z-3.1f),P(p.x-3,p.z-3.1f),P(p.x-3,p.z-1.6f)},2.3f),.94f);
            }
            if(Open(Facility.Luge))
            {
                Road(ActivityLayout.LugeReturn,.89f);
                var walk=ActivityLayout.Walkway(Facility.Luge,game.Activity(Facility.Luge).Fence);
                Walk(new RoadPath(new[]{walk[2],walk[3],walk[4],walk[5],walk[6]},2.3f),.94f);
                if(game.Activity(Facility.Luge).Fence==3)
                    Link(walk[5],P(walk[2].x,walk[5].z),1f);
            }
            if(Open(Facility.Lessons))
            {
                Road(StationSimulation.LessonAccess,.92f);
                Road(StationSimulation.LessonExit,.89f);
                Road(Curve(34,54.7f,31.48f,56.34f,31.48f,57.85f,33.72f,58.56f,34.85f,60.9f,36,65.58f,40,65.58f,44.2f,65.58f,
                    44.45f,63.65f,46,61.55f,47.5f,60.4f),.91f);
                // Aire commune des trois groupes. La sortie se recourbe vers
                // l'ouest avant le filet du fil neige, à droite du dernier plot.
                Link(P(37.55f,64),P(42.35f,64),2.08f);
                Link(P(38.1f,62.5f),P(41.8f,62.5f),1.49f);
                Link(P(35.3f,61.27f),P(44.6f,61.27f),1.67f);
                var slalom=Curve(40.3f,62.8f,40.12f,60.9f,39.73f,58.4f,39.45f,56.35f,39.87f,54.86f);
                Road(slalom,1.62f,radius:d=>Lerp(1.96f,1.37f,Ease(4.16f,7.18f,d)));
            }
            if(Open(Facility.Pisteurs))Walk(PatrolApproach,.77f);
            Service(0,Open(Facility.Blue),game.GroomerCount);
            if(high)Service(2,true,game.GroomerCount);
            if(ground.Garden)
            {
                Link(P(56,-4.95f),P(56,SurfaceSnow.WalkZ),.97f);
                Segment(P(56,SurfaceSnow.WalkZ),P(56,6.45f),1.34f,2.1f,0,0);
            }
            foreach(var line in runs)
                Beginner(line,game.Activity(line.type).line,ground.carpet>0 && ground.rope>0);

            // Les pistes déformables gardent leur propre damage. Atténuer le
            // contour et les empreintes des voies qui s'y engagent.
            for(int i=0;i<4;i++)
            {
                if(i==1 && !Open(Facility.Blue) || i==2 && !Open(Facility.Red) || i==3 && !Open(Facility.Black))continue;
                int trail=i;
                Road(Slope(i),0,radius:d=>SnowHalfWidth(trail,d),piste:true);
            }
            if(cabin)Road(SorbiersRun,SorbiersLine.Width*.5f,piste:true);
            if(Open(Facility.SpruceTow))
            {
                Road(SpruceWay.Spur,1.02f,piste:true);
                Road(SpruceWay.Summit,1.46f,piste:true);
            }
        }

        float Edge(int cell)=>samples[index[cell]].edge;

        internal void Build(Mesh mesh,Vector3[] terrain,StationSimulation game,SurfaceSnow ground,IReadOnlyList<SurfaceLine> runs)
        {
            for(int k=1;k<=used;k++)index[samples[k].cell]=0;
            used=0;
            points.Clear();fields.Clear();rims.Clear();faces.Clear();candidates.Clear();lights.Clear();
            samples[0].edge=-Halo;
            Layout(game,ground,runs);
            // Filtre symétrique sur l'union. Les lignes droites conservent leur
            // largeur, les angles rentrants deviennent des congés continus.
            if(scratch.Length<=used)System.Array.Resize(ref scratch,samples.Length);
            for(int pass=0;pass<8;pass++)
            {
                for(int k=1;k<=used;k++)
                {
                    int c=samples[k].cell;
                    scratch[k]=.4f*samples[k].edge+.15f*(Edge(c-1)+Edge(c+1)+Edge(c-Columns)+Edge(c+Columns));
                }
                for(int k=1;k<=used;k++)samples[k].edge=scratch[k];
            }
            foreach(var p in candidates)
            {
                int k=index[Cell(p)];
                if(k==0 || samples[k].edge>-.13f || samples[k].clearance<.42f)continue;
                bool near=false;
                foreach(var other in lights)
                    if((p.x-other.x)*(p.x-other.x)+(p.z-other.z)*(p.z-other.z)<2.25f){near=true;break;}
                if(!near)lights.Add(p);
            }
            for(int k=1;k<=used;k++)
            {
                ref var s=ref samples[k];
                if(s.edge<-.42f)continue;
                // Ne jamais interpoler les UV entre deux voies. Réserver une
                // marge autour des changements de repère dans les triangles.
                if(s.tracks>0)
                {
                    float gap=0;
                    for(int j=-2;j<=2;j++)
                    for(int i=-2;i<=2;i++)
                    {
                        ref var other=ref samples[index[s.cell+j*Columns+i]];
                        gap=Max(gap,Abs(s.along-other.along));
                    }
                    s.tracks*=1-Ease(.95f,1.65f,gap);
                }
                var p=Position(s.cell);
                // Garder le liseré et les chevrons de la navette dégagés.
                if(p.x> -34 && p.x< -18 && p.z>BusLayout.TurnZ && p.z<2)
                    s.edge=Min(s.edge,BusLoopClearance(p)-.17f);
                float clear=Ease(-.22f,.81f,s.clearance);
                float lift=.101f;
                if(p.x< -9 && p.z<5)lift=.074f;
                if(p.x< -34 && p.x> -41 && p.z> -4 && p.z<2)
                {
                    // Fondre les deux départs de sentier dans la neige libre.
                    float blend=Max(Ease(-38.4f,-40.7f,p.x),Ease(-1.65f,-3.85f,p.z));
                    clear*=blend;
                    if(blend<.09f)s.edge=Min(s.edge,-.05f);
                }
                // In the village the groomed trail joins honey paving, not a raised blue curb.
                // Keep its walking footprint, but blend its edge and relief until it clears the office.
                if(p.x>11.8f && p.x<23.5f && p.z>-7.3f && p.z<-2.9f)
                {
                    float blend=Ease(14.5f,23.5f,p.x);
                    clear*=blend;
                    lift=Lerp(.052f,lift,blend);
                }
                // The school/blue service ribbon crosses the lower station forecourt.
                // Keep it below the honey paving, with a soft transition outside the real rounded footprint.
                // The rounded ski finish itself is independent and remains untouched.
                if(p.x>6.1f && p.x<12.5f && p.z>3.1f && p.z<9.3f)
                {
                    float dx=Abs(p.x-9.23f)-(4.45f*.5f-1.28f);
                    float dz=Abs(p.z-6.17f)-(4.2f*.5f-1.28f);
                    float gap=Sqrt(Max(0,dx)*Max(0,dx)+Max(0,dz)*Max(0,dz))+
                        Min(Max(dx,dz),0)-1.28f;
                    float blend=Ease(0,.72f,gap);
                    clear*=blend;
                    lift=Lerp(.045f,lift,blend);
                }
                if(p.x>78 && p.z>16 && p.z<26)lift=Lerp(lift,.025f,Ease(16,19.5f,p.z));
                // La dalle de l'atelier passe au-dessus de l'arrivée des deux branches.
                if(p.z<2 && p.z> -3 && p.x>19 && p.x<42)
                {
                    float edge=Max(21.1f-p.x,p.x-(25.08f+(game.GroomerCount-1)*GroomRoute.Spacing));
                    lift=Lerp(.049f,lift,Ease(-.15f,.78f,edge));
                }
                p.y=SurfaceTerrain.Powder(terrain,p)+lift+(ground.Garden?SurfaceSnow.Roll(p):0);
                p.y-=.036f*(1-clear);
                s.vertex=points.Count;
                points.Add(p);
                rims.Add(new Vector2(clear,0));
                fields.Add(new Vector4(s.edge,s.across,s.along,s.tracks*Ease(.1f,1.6f,s.clearance)));
            }
            for(int k=1;k<=used;k++)
            {
                int c=samples[k].cell;
                int b=index[c+1],d=index[c+Columns],e=index[c+Columns+1];
                Triangle(k,d,b);Triangle(b,d,e);
            }
            void Triangle(int a,int b,int c)
            {
                if(a==0 || b==0 || c==0 || samples[a].vertex<0 || samples[b].vertex<0 || samples[c].vertex<0)return;
                if(samples[a].edge<0 && samples[b].edge<0 && samples[c].edge<0)return;
                faces.Add(samples[a].vertex);faces.Add(samples[b].vertex);faces.Add(samples[c].vertex);
            }
            mesh.Clear();
            mesh.indexFormat=points.Count>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(points);mesh.SetUVs(0,fields);mesh.SetUVs(1,rims);mesh.SetTriangles(faces,0);
            mesh.RecalculateNormals();
        }
    }
}
