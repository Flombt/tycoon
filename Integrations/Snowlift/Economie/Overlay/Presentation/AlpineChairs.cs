using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Snowlift
{
    public sealed partial class LiftSystem
    {
        // Les numéros des anciens maillages restent les mêmes dans les scènes
        // déjà distribuées. La gare évolue au niveau de prestige. La sellerie et
        // les portillons suivent exclusivement le manifeste payé de la ligne.
        static Variant StationSkin(Line line, int lift, int tier, int capacity)
        {
            int index = lift == 2 ? capacity / 2 - 2 :
                lift == 1 ? Max(Min(2, capacity - 2), tier / 3) : Min(7, tier);
            return line.Versions[Clamp(index, 0, line.Versions.Length - 1)];
        }

        static void ExtendAnchors(Carrier c, int seats)
        {
            int size = c.Seats.Length;
            if (size >= seats) return;
            System.Array.Resize(ref c.Seats, seats);
            System.Array.Resize(ref c.Rests, seats);
            for (int i = size; i < seats; ++i)
            {
                var socket = new GameObject("Assise " + (i + 1)).transform;
                socket.SetParent(c.Root, false);
                c.Seats[i] = socket;
                c.Rests[i] = Instantiate(c.Rests[0], c.Bar.transform, false);
                c.Rests[i].name = "Repose-pieds " + (i + 1);
            }
        }

        static void FitGates(Line line, Variant dock, int seats)
        {
            int size = line.Gates.Length;
            if (seats > size)
            {
                System.Array.Resize(ref line.Gates, seats);
                System.Array.Resize(ref line.GateMesh, seats);
                for (int i = size; i < seats; ++i)
                {
                    var gate = Instantiate(line.GateMesh[0], line.Gates[0].parent, false);
                    gate.name = "Accès " + (i + 1);
                    line.Gates[i] = gate.transform;
                    line.GateMesh[i] = gate;
                }
            }
            float scale = DomainLayout.Pitch(0, seats) / dock.GatePitch;
            for (int i = 0; i < line.Gates.Length; ++i)
            {
                Bind(line.GateMesh[i], i < seats ? dock.Gate : null);
                line.Gates[i].localScale = new Vector3(scale, 1, 1);
            }
        }

        // Les prises et les pédales proviennent des modèles d'origine. On ne
        // génère qu'un jeu de maillages par modèle, partagé par toute la ligne.
        // Plusieurs tailles peuvent cohabiter jusqu'au retour du dernier siège.
        readonly Variant[,] upholstery = new Variant[2,9];
        readonly bool[,] displayed = new bool[2,9];

        Variant SeatSkin(Line line, int lift, int tier, int seats)
        {
            if (lift == 2) return StationSkin(line,lift,tier,seats);
            if (tier <= 1 && seats == 2)
                return line.Versions[lift == 0 ? tier : 0];
            displayed[lift,seats] = true;
            int key = -(10 * tier + seats);
            var cached = upholstery[lift,seats];
            if (cached != null && cached.Stage == key) return cached;
            Release(cached);
            var original = StationSkin(line,lift,tier,seats);
            var next = new Variant { Stage = key, Seats = seats, Grip = original.Grip, Pedal = original.Pedal };
            Assemble(next, lift, tier);
            return upholstery[lift,seats] = next;
        }

        static void Release(Variant skin)
        {
            if (skin == null) return;
            Destroy(skin.Frame);
            Destroy(skin.Restraint);
            if (skin.Shield) Destroy(skin.Shield);
            if (skin.ShieldGlass) Destroy(skin.ShieldGlass);
        }

        void Retire(bool all)
        {
            for (int i=0; i<2; ++i)
            for (int n=2; n<=8; ++n)
            {
                if ((all || !displayed[i,n]) && upholstery[i,n] != null)
                {
                    Release(upholstery[i,n]);
                    upholstery[i,n] = null;
                }
                displayed[i,n] = false;
            }
        }

        void OnDestroy()
        {
            Retire(true);
            if (lines==null || lines.Length==0 || !lines[0].Upper) return;
            var mesh=lines[0].Upper.sharedMesh;
            if (mesh && mesh.name.EndsWith(" - continuous school apron")) Destroy(mesh);
        }

        // Indices de la palette ponctuelle Enamels.asset de LiftBuilder.
        enum Paint { Navy=0, Iron=1, Steel=2, Silver=3, Snow=4, Gold=5, Teal=8, Pine=9,
            Aqua=10, Orange=11, Rust=12, Amber=13, Glass=17, Ivory=23, Copper=25, Ice=28, Light=31 }

        sealed class Parts
        {
            readonly List<Vector3> points = new List<Vector3>();
            readonly List<Vector2> uv = new List<Vector2>();
            readonly List<int> indices = new List<int>();
            readonly Vector3 pivot;
            public Parts(Vector3 pivot=default) => this.pivot = pivot;

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Paint paint)
            {
                int i = points.Count;
                points.Add(a-pivot); points.Add(b-pivot); points.Add(c-pivot); points.Add(d-pivot);
                var color = new Vector2(((int)paint+.5f)/35f,.5f);
                for (int k=0;k<4;++k) uv.Add(color);
                indices.Add(i); indices.Add(i+1); indices.Add(i+2);
                indices.Add(i); indices.Add(i+2); indices.Add(i+3);
            }

            // Poutres orientées et coussins à bords chanfreinés. Les normales
            // sont séparées aux arêtes pour reprendre le style des quais.
            public void Beam(Vector3 a, Vector3 b, float width, float depth, Paint paint, float cut=0)
            {
                Vector3 n = (b-a).normalized;
                Vector3 x = Vector3.Cross(n,Abs(n.y)>.9f ? Vector3.forward : Vector3.up).normalized;
                Vector3 y = Vector3.Cross(n,x);
                x *= .5f*width;
                y *= .5f*depth;
                Vector3 lo=a+cut*n, hi=b-cut*n;
                Vector3 p=x+y;
                for (int i=0;i<4;i++)
                {
                    Vector3 q=i==0?-x+y:i==1?-x-y:i==2?x-y:x+y;
                    Quad(lo+p,lo+q,hi+q,hi+p,paint);
                    if (cut>0)
                    {
                        Quad(a+p*.84f,a+q*.84f,lo+q,lo+p,paint);
                        Quad(hi+p,hi+q,b+q*.84f,b+p*.84f,paint);
                    }
                    p=q;
                }
                if (cut>0) { x*=.84f; y*=.84f; }
                Quad(a+x+y,a+x-y,a-x-y,a-x+y,paint);
                Quad(b+x+y,b-x+y,b-x-y,b+x-y,paint);
            }

            public Mesh Finish(string name)
            {
                if (points.Count == 0) return null;
                var mesh = new Mesh { name=name, hideFlags=HideFlags.DontSave };
                mesh.SetVertices(points);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(indices,0);
                mesh.RecalculateNormals();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }

        static void Assemble(Variant v, int lift, int tier)
        {
            var frame = new Parts();
            var bar = new Parts(BarPivot);
            var shield = new Parts(ShieldPivot);
            var glass = new Parts(ShieldPivot);
            Paint main = lift == 0 ? Paint.Teal : Paint.Orange;
            Paint dark = lift == 0 ? Paint.Pine : Paint.Rust;
            Paint piping = tier switch {
                3=>Paint.Copper, 4=>Paint.Silver, 5=>Paint.Gold, 6=>Paint.Ivory,
                7=>Paint.Aqua, 8=>Paint.Gold, _=>Paint.Steel };
            Paint metal = tier>=7 ? Paint.Ice : tier>=5 ? Paint.Silver : Paint.Steel;
            float pitch = DomainLayout.Pitch(lift,v.Seats);
            float edge = v.Seats*pitch*.5f+.035f;
            float bridge = tier >= 5 ? 2.19f : 1.96f;
            float head = tier >= 6 ? 1.19f : tier >= 4 ? 1.09f : .98f;
            void Rod(Parts p, Vector3 a, Vector3 b, float d, Paint c) => p.Beam(a,b,d,d,c);
            Vector3 P(float x,float y,float z) => new Vector3(x,y,z);

            Rod(frame,P(.30f,DomainLayout.Drop+.02f,0),P(.30f,2.61f,0),.112f,metal);
            Rod(frame,P(.30f,2.64f,0),P(0,bridge,-.26f),.116f,metal);
            Rod(frame,P(.30f,2.72f,0),P(.30f,2.88f,0),.16f,main);
            frame.Beam(P(-edge,.302f,0),P(edge,.302f,0),.65f,.157f,dark,.052f);
            frame.Beam(P(-edge,.55f,-.34f),P(edge,.55f,-.34f),.122f,.414f,metal);
            Rod(bar,P(-edge,.84f,.645f),P(edge,.84f,.645f),.089f,piping);

            for (int i=0; i<v.Seats; i++)
            {
                float x = GateX(i,v.Seats,pitch);
                float w = pitch-.034f;
                frame.Beam(P(x,.39f,-.266f),P(x,.39f,.342f),w,.14f,main,.045f);
                frame.Beam(P(x,.448f,-.222f),P(x,head,-.278f),w,.145f,dark,.048f);
                frame.Beam(P(x,head-.12f,-.27f),P(x,head+.023f,-.27f),w-.042f,.19f,
                    tier>=6 ? Paint.Snow : main,.033f);
                frame.Beam(P(x,.66f,-.429f),P(x,head-.061f,-.429f),w-.079f,.062f,main,.038f);
                Rod(frame,P(x-w*.27f,head-.145f,-.462f),P(x+w*.27f,head-.145f,-.462f),.036f,piping);
                if (tier>=4)
                    Rod(frame,P(x-w*.31f,.381f,.344f),P(x+w*.31f,.381f,.344f),.038f,piping);
                if (tier>=6)
                    frame.Beam(P(x,.56f,-.151f),P(x,head-.21f,-.208f),w*.68f,.053f,main,.042f);
                float pedal = x+.5f*pitch;
                Rod(bar,P(pedal,.84f,.645f),P(pedal,.184f,.57f),.044f,metal);
                bar.Beam(P(x-w*.32f,.84f,.645f),P(x+w*.32f,.84f,.645f),.125f,.123f,dark,.033f);
            }

            for(int sign=-1;sign<=1;sign+=2)
            {
                float x=sign*edge;
                Rod(frame,P(x,.316f,-.26f),P(x,bridge-.245f,-.26f),.092f,metal);
                Rod(frame,P(x,bridge-.27f,-.26f),P(x*.83f,bridge-.05f,-.26f),.11f,metal);
                Rod(frame,P(x*.85f,bridge-.05f,-.26f),P(0,bridge,-.26f),.102f,piping);
                Rod(frame,P(x,.329f,.25f),P(x,.686f,.25f),.074f,metal);
                frame.Beam(P(x,.688f,-.26f),P(x,.688f,.306f),.128f,.106f,dark,.036f);
                Rod(bar,P(x,.86f,-.26f),P(x,.84f,.645f),.075f,metal);
                if(tier>=3)
                    Rod(frame,P(x*.98f,bridge-.31f,-.27f),P(x*.44f,bridge-.031f,-.27f),.068f,main);
                if(tier>=5)
                    Rod(frame,P(x*.857f,bridge-.26f,-.269f),P(x*.857f,bridge-.036f,-.269f),.068f,piping);
                if(tier>=7)
                {
                    Rod(frame,P(x*.78f,bridge+.007f,-.27f),P(x*.47f,bridge+.191f,-.27f),.068f,Paint.Aqua);
                    Rod(frame,P(x*.47f,bridge+.191f,-.27f),P(x*.34f,bridge,-.27f),.082f,Paint.Ice);
                }
                if(tier>=8)
                {
                    Rod(frame,P(x*.41f,bridge+.084f,-.266f),P(0,bridge+.31f,-.266f),.075f,piping);
                    Rod(frame,P(x*.98f,.257f,-.327f),P(0,.257f,-.327f),.075f,Paint.Gold);
                }
            }

            if (tier>=5 || lift==1)
            {
                const int steps=6;
                float high = tier>=7 ? .97f : tier>=5 ? .68f : .38f;
                Vector3 Arc(float x,int k)
                {
                    float angle=Lerp(-.167f,high,k/(float)steps);
                    return ShieldPivot+P(x,.94f*Sin(angle),.968f*Cos(angle));
                }
                for(int i=0;i<steps;i++)
                {
                    var sheet = tier>=6 && i==steps-1 ? shield : glass;
                    sheet.Quad(Arc(-edge,i),Arc(edge,i),Arc(edge,i+1),Arc(-edge,i+1),
                        sheet==glass ? Paint.Glass : piping);
                    for(int s=-1;s<=1;s+=2)
                        Rod(shield,Arc(s*edge,i),Arc(s*edge,i+1),.072f,metal);
                }
                for(int s=-1;s<=1;s+=2)
                    Rod(shield,ShieldPivot+P(s*edge,0,0),Arc(s*edge,0),.075f,metal);
                Rod(shield,Arc(-edge,0),Arc(edge,0),.087f,dark);
                Rod(shield,Arc(-edge,steps),Arc(edge,steps),.081f,piping);
            }
            v.Frame = frame.Finish("Banquette · "+v.Seats+" places");
            v.Restraint = bar.Finish("Garde-corps");
            v.Shield = shield.Finish("Visière");
            v.ShieldGlass = glass.Finish("Vitrage");
        }
    }
}
