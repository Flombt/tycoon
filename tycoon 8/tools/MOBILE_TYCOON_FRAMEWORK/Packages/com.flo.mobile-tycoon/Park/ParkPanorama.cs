using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MobileTycoon.Park
{
    // Geometry follows the actual first activity, gate, service and reserved plots.
    internal sealed class ParkPanorama
    {
        enum Style { Meadow, Rock, Garden, Race, Coast, Space, Rural, Desert, Market }
        const int Chalk=0xfff1cc, Milk=0xfffbef, Steel=0x304354, Night=0x142e43, Sky=0x6eccef,
                  Leaf=0x31854e, Lime=0x87bd47, Pine=0x136154, Gold=0xffbb34, Wood=0x994c2d,
                  Plank=0xde8746, Red=0xe94339, Sea=0x079798, Copper=0xe77b31;
        readonly Style style;
        readonly ParkSpec spec;
        readonly Func<ParkShapes,string,Transform,GameObject> make;
        readonly List<(Transform part, Vector3 axis, float speed)> spinners = new List<(Transform,Vector3,float)>();
        readonly List<(GameObject go, int parcel, int mode)> scenery = new List<(GameObject,int,int)>();
        readonly List<Vector4> clear = new List<Vector4>();
        readonly List<int> coveredWays = new List<int>();
        List<Rect> feet;
        readonly int ride, gate, service, trim;
        ParkShapes m = new ParkShapes();
        Transform group;
        float bx,bz,rx,rz;
        internal int Pieces => scenery.Count;
        internal int Motions => spinners.Count;
        internal bool LandmarkVisible => landmark && landmark.activeInHierarchy;
#if UNITY_EDITOR || PARK_REVIEW
        internal IReadOnlyList<(GameObject go, int parcel, int mode)> ReviewPieces => scenery;
        internal IReadOnlyList<(Transform part, Vector3 axis, float speed)> ReviewSpinners => spinners;
#endif
        GameObject landmark;

        internal static ParkSession Open(ParkSpec s) => s.OpenForVisitors();

        internal bool GateFitted { get; private set; }

        internal ParkPanorama(ParkSpec s, Func<ParkShapes,string,Transform,GameObject> builder, bool composedLandscape, DecorSpec[] decor, StageSpec[] stages)
        {
            spec=s; make=builder;
            gate=Array.FindIndex(s.facilities,f=>f.role=="entrance");
            ride=Array.FindIndex(s.facilities,f=>f.role=="activity" && f.openLevel>0);
            service=Array.FindIndex(s.facilities,f=>f.openLevel>0 && f.role!="entrance" && f.role!="activity" && f.fare>0);
            if (ride<0 || gate<0) return;
            var a=s.facilities[ride];
            string theme=(s.theme+" "+s.title+" "+a.label).ToLowerInvariant();
            bool Has(string word)=>theme.Contains(word);
            style=Has("spatial")||Has("espace")||Has("space")||Has("orbital")?Style.Space:
                Has("désert")||Has("desert")||Has("canyon")||Has("fossile")||Has("western")?Style.Desert:
                Has("aquat")||Has("water park")||Has("lagon")?Style.Coast:
                Has("escalade")||Has("grimpe")||Has("climbing")||Has("montagne")?Style.Rock:
                Has("kart")||Has("circuit")?Style.Race: Has("jardin")||Has("botani")?Style.Garden:
                Has("ferme")||Has("rural")||Has("agricol")?Style.Rural:
                Has("supermarch")||Has("hypermarch")||Has("épicerie")||Has("grocer")?Style.Market:Style.Meadow;
            trim=style==Style.Race||style==Style.Rural?Red:style==Style.Space?0x1476ae:
                style==Style.Rock?0xeb6d2d:style==Style.Coast?0x01a5a9:style==Style.Desert?0xe0563f:0x106453;
            float x=a.x, z=a.z, edge=z+a.depth*.5f;
            float inward=Mathf.Sign(s.facilities[gate].x-x);
            bx=x+inward*(style==Style.Rural?1.65f:style==Style.Space?1.15f:2);
            bz=edge+(style==Style.Rural?1.86f:style==Style.Garden?4.1f:4.7f);
            rx=style==Style.Rural?3.2f:style==Style.Space?8:11;
            rz=style==Style.Rural?2.1f:4.6f;
            // On a ring station place the launch pad on the unbuilt opposite dock.
            if (style==Style.Space && service>=0 && s.facilities[service].z>z+12)
            {
                var dock=Array.Find(s.facilities,f=>f.zone==0 && f.openLevel==0 && f.width>=13 && Mathf.Abs(f.z-z)<3);
                if (dock!=null)
                {
                    bx=dock.x+Mathf.Sign(x-dock.x)*Mathf.Min(2,dock.width*.16f);
                    bz=dock.z+1.15f;
                    rx=7.8f;
                }
            }

            group=new GameObject("Paysage · "+style).transform;
            feet=new List<Rect>();
            switch(style)
            {
                case Style.Race: Grandstand(x,z,edge); break;
                case Style.Coast: Falls(bx,bz); break;
                case Style.Space: Launch(bx,bz); break;
                case Style.Garden: Glasshouse(bx,bz); break;
                case Style.Rural: Mill(bx,bz); break;
                case Style.Market: Provisions(); break;
                default: Ridge(); break;
            }
            // Index once. A proposed path only takes precedence when its ground opens.
            for(int i=0;i<spec.edges.Length;i++)
                foreach(var foot in feet)
                    if(Crosses(spec,foot,spec.edges[i])) { coveredWays.Add(i); break; }
            feet=null;
            landmark=Finish("Relief · "+style,ride,1);
            group.SetParent(landmark.transform,false);
            group=null;
            bool signedEntrance = stages != null && Array.Exists(stages,
                stage => stage.level == 1 && stage.id == s.facilities[gate].id && stage.counterSign);
            GateFitted = Gate(s.facilities[gate], decor, signedEntrance);
            if (GateFitted) Finish("Portique et enseigne",gate,0);
            if (service>=0)
            {
                Pavilion(s.facilities[service]);
                Finish("Pavillon de service",service,0);
            }
            // A composed landscape already covers all unopened plots across
            // parcel boundaries. Only older scenes need the temporary gardens.
            if (composedLandscape) return;
            for (int i=0;i<s.facilities.Length;i++)
            {
                var f=s.facilities[i];
                if (f.zone!=0 || f.openLevel>0 || f.z<7 || f.width<6 || f.depth<5 || f.z>Mathf.Max(39,edge+8)) continue;
                if (Overlap(f,0)) continue;
                Grove(f);
                Finish("Jardin provisoire · "+f.id,i,2);
            }
        }

        bool Overlap(FacilitySpec f,float pad) => Mathf.Abs(f.x-bx)<rx+f.width*.5f+pad && Mathf.Abs(f.z-bz)<rz+f.depth*.5f+pad;
        // Match ParkWorld.Strip's square ends on the grid. For diagonal paths
        // also project onto the perpendicular to exclude the two empty corners.
        static bool Crosses(ParkSpec spec,Rect foot,EdgeSpec way)
        {
            var a=spec.nodes[way.a];
            var b=spec.nodes[way.b];
            float dx=b.x-a.x, dz=b.z-a.z, half=way.width*.5f;
            float padX=Mathf.Abs(dz)<.05f?1.5f:half;
            float padZ=Mathf.Abs(dx)<.05f?1.5f:half;
            if (foot.xMin>=Mathf.Max(a.x,b.x)+padX || foot.xMax<=Mathf.Min(a.x,b.x)-padX ||
                foot.yMin>=Mathf.Max(a.z,b.z)+padZ || foot.yMax<=Mathf.Min(a.z,b.z)-padZ) return false;
            if (Mathf.Abs(dx)<.05f || Mathf.Abs(dz)<.05f) return true;
            float offset=(foot.center.x-a.x)*dz-(foot.center.y-a.z)*dx;
            return Mathf.Abs(offset)<half*Mathf.Sqrt(dx*dx+dz*dz)+
                .5f*(foot.width*Mathf.Abs(dz)+foot.height*Mathf.Abs(dx));
        }

        internal bool LandmarkBlocks(ParkSession sim,out int way)
        {
            foreach(int i in coveredWays)
                if(sim.Walked(i)) { way=i; return true; }
            way=-1;
            return false;
        }
        // A far glass roof needs some headroom. The second space layout
        // puts the launch tower to the left of the first gathering place.
        internal Vector3 Reframe(Vector3 right, Vector3 forward)
        {
            if (style==Style.Garden) return forward*2.35f;
            if (style==Style.Space && bx<spec.facilities[ride].x-10) return right*.3f;
            return Vector3.zero;
        }
        internal bool Reserved(float x,float z)
        {
            if (LandmarkVisible && Mathf.Abs(x-bx)<rx+.45f && Mathf.Abs(z-bz)<rz+.4f) return true;
            foreach(var c in clear)
                if(Mathf.Abs(x-c.x)<c.z && Mathf.Abs(z-c.y)<c.w) return true;
            return false;
        }
        // Return true when the plant mask needs updating independently of
        // changes to the playable ground, e.g. on switching back from Max.
        internal bool Tick(ParkSession session,float seconds,bool reduced)
        {
            bool before = LandmarkVisible;
            foreach (var piece in scenery)
            {
                int level=session.State.facilities[piece.parcel].level;
                // The landmark is behind the ride, outside its fixed site.
                // Keep it while upgrading the ride. A neighbouring build on
                // the same ground takes priority from the start of works.
                bool on = piece.mode == 1 ? level > 0 && !LandmarkBlocks(session,out _)
                    : level == (piece.mode == 2 ? 0 : 1) && !session.Building(piece.parcel);
                if (on && piece.mode==1)
                    for (int i=0;i<spec.facilities.Length;i++)
                        if (i!=ride && (session.State.facilities[i].level>0 || session.Building(i)) &&
                            Overlap(spec.facilities[i],.1f)) { on=false; break; }
                if(piece.go.activeSelf!=on) piece.go.SetActive(on);
            }
            if (LandmarkVisible)
                foreach (var rotor in spinners)
                    rotor.part.localRotation = Quaternion.AngleAxis(reduced ? 15 : seconds * rotor.speed, rotor.axis);
            return before != LandmarkVisible;
        }

        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        static Color C(int c) => ((Color)new Color32((byte)(c>>16),(byte)(c>>8),(byte)c,255)).linear;
        GameObject Emit(string label,Transform parent)
        {
            var obj=make(m,label,parent);
            obj.GetComponent<MeshFilter>().sharedMesh.RecalculateNormals();
            obj.GetComponent<MeshRenderer>().shadowCastingMode=ShadowCastingMode.On;
            m=new ParkShapes();
            return obj;
        }
        GameObject Finish(string name,int parcel,int mode)
        {
            var obj=Emit(name,null);
            scenery.Add((obj,parcel,mode));
            return obj;
        }
        void Spin(Vector3 at,Vector3 axis,float speed,Action build)
        {
            var fixedMesh=m;
            var fixedFeet=feet;
            feet=null; // Local coordinates of the rotor are not ground coordinates.
            m=new ParkShapes();
            build();
            var obj=Emit("Mécanisme",group);
            obj.transform.localPosition=at;
            spinners.Add((obj.transform,axis,speed));
            m=fixedMesh;
            feet=fixedFeet;
        }
        void Beam(Vector3 a,Vector3 b,float w,float h,int color)
        {
            Vector3 dir=(b-a).normalized;
            Vector3 r=Vector3.Cross(Mathf.Abs(dir.y)>.99f?Vector3.forward:Vector3.up,dir).normalized*(w*.5f);
            Vector3 u=Vector3.Cross(dir,r).normalized*(h*.5f);
            if(feet!=null)
            {
                var span=new Vector3(Mathf.Abs(r.x)+Mathf.Abs(u.x),Mathf.Abs(r.y)+Mathf.Abs(u.y),Mathf.Abs(r.z)+Mathf.Abs(u.z));
                var low=Vector3.Min(a,b)-span;
                var high=Vector3.Max(a,b)+span;
                if(low.y<2 && high.y>0) feet.Add(Rect.MinMaxRect(low.x,low.z,high.x,high.z));
            }
            var col=C(color);
            m.Quad(a-r-u,a-r+u,a+r+u,a+r-u,col);
            m.Quad(b-r-u,b+r-u,b+r+u,b-r+u,col);
            m.Quad(a-r+u,b-r+u,b+r+u,a+r+u,col);
            m.Quad(a-r-u,a+r-u,b+r-u,b-r-u,col);
            m.Quad(a-r-u,b-r-u,b-r+u,a-r+u,col);
            m.Quad(a+r-u,a+r+u,b+r+u,b+r-u,col);
        }
        void Box(float x,float y,float z,float w,float h,float d,int color) =>
            Beam(V(x,y+h/2,z-d/2),V(x,y+h/2,z+d/2),w,h,color);
        void Post(float x,float y,float z,float w,float h,int color)=>Box(x,y,z,w,h,w,color);
        void Rod(Vector3 start,Vector3 end,float w,int color)=>Beam(start,end,w,w,color);
        const float Tau=2*Mathf.PI;
        static Vector3 Circle(float a) => V(Mathf.Cos(a),0,Mathf.Sin(a));

        void Drum(float x,float y,float z,float r,float top,float h,int color,int sides=12,float ratio=1,float dx=0)
        {
            if(feet!=null && y<2 && y+h>0)
            {
                float depth=Mathf.Max(r,top)*ratio;
                feet.Add(Rect.MinMaxRect(Mathf.Min(x-r,x+dx-top),z-depth,Mathf.Max(x+r,x+dx+top),z+depth));
            }
            var low=V(x,y,z);var high=V(x+dx,y+h,z);
            Vector3 At(int n) { var p=Circle(Tau*(n+.5f)/sides); p.z*=ratio; return p; }
            var tint=C(color);
            for(int i=0;i<sides;i++)
            {
                Vector3 a=At(i),b=At(i+1);
                m.Quad(low+a*r,high+a*top,high+b*top,low+b*r,tint);
                if (i>0 && i<sides-1) m.Quad(high+At(0)*top,high+b*top,high+a*top,high+At(0)*top,tint);
            }
        }
        void Ball(float x,float y,float z,float r,int color,float stretch=1)
        {
            Drum(x,y-r*.88f*stretch,z,r*.42f,r,.87f*r*stretch,color,7);
            Drum(x,y-.01f*r*stretch,z,r,r*.75f,.63f*r*stretch,color,7);
            Drum(x,y+.62f*r*stretch,z,r*.75f,.22f*r,.36f*r*stretch,color,7);
        }
        void Evergreen(float x,float y,float z,float s)
        {
            if (style==Style.Desert) { Cactus(x,y,z,s); return; }
            Post(x,y,z,.25f*s,2*s,Wood);
            for (int k=0;k<3;k++) Drum(x,y+s*(.65f+.93f*k),z,(1.27f-.17f*k)*s,.065f*s,2.4f*s,
                k==0?0x155c4b:k==1?0x247755:0x42945c,7);
        }
        void Cactus(float x,float y,float z,float s)
        {
            Drum(x,y,z,.36f*s,.3f*s,3.05f*s,0x3f8a55,8);
            Ball(x,y+3.05f*s,z,.3f*s,0x4d9c60);
            for (int j=-1;j<=1;j+=2)
            {
                float h=(j<0?1.15f:1.6f)*s, u=x+j*.78f*s;
                Rod(V(x,y+h,z),V(u,y+h,z),.34f*s,0x3f8a55);
                Drum(u,y+h-.16f*s,z,.2f*s,.17f*s,1.15f*s,0x3f8a55,7);
                Ball(u,y+h+.99f*s,z,.17f*s,0x4d9c60);
            }
        }
        void Flag(float x,float y,float z,float h,int col)
        {
            Post(x,y,z,.105f,h,Steel);
            Box(x+.48f,y+h-.75f,z,.97f,.72f,.09f,col);
            Box(x+1.24f,y+h-.88f,z-.12f,.62f,.7f,.1f,col);
            Ball(x,y+h+.07f,z,.14f,Gold);
        }
        void Flowers(float x,float y,float z,int count,int color)
        {
            for(int i=0;i<count;i++)
            {
                float u=x+(i-(count-1)*.5f)*.55f,v=z+.14f*Mathf.Sin(3.2f*i+1);
                Ball(u,y+.34f,v,.48f,i%2==0?Leaf:Pine);
                Ball(u-.1f,y+.77f,v,.20f,i%3==0?Gold:color);
                Ball(u+.22f,y+.60f,v-.27f,.16f,i%3==0?Milk:color);
            }
        }

        void Roof(float x,float y,float z,float w,float d,float rise,int color)
        {
            foreach(float sign in new[]{-1f,1f})
            {
                var a=V(x,y+rise,z); var b=V(x,y,z+sign*d/2);
                Beam(a,b,w,.21f,color);
                Box(x,y-.11f,b.z,w+.12f,.18f,.18f,Chalk);
                int n=Mathf.Max(2,Mathf.FloorToInt(w/1.35f));
                for (int j=0;j<=n;j++)
                {
                    Vector3 delta=V((w-.2f)*(j/(float)n-.5f),.1f,0);
                    Rod(a+delta,b+delta,.105f,Steel);
                }
            }
            Box(x,y+rise+.08f,z,w+.14f,.13f,.24f,Gold);
        }
        // Keep the original post when it fits. On narrower entrances the exit
        // may run through the right-hand plinth. Search outwards on that side
        // only, without using the office or the next building as a support.
        internal static bool GatePost(ParkSpec plan, FacilitySpec entrance, DecorSpec[] decor,
                                      float z, int side, out float u, out float width)
        {
            const float gap = .06f;
            float start = entrance.width * .47f - .28f;
            // The map reserves 80 cm beside the entrance for the office.
            float end = entrance.width * .5f + .8f;
            bool Free(Rect foot)
            {
                foreach (var e in plan.edges)
                    if (Crosses(plan, foot, e)) return false;
                foreach (var other in plan.facilities)
                    if (other != entrance && foot.Overlaps(new Rect(other.x - other.width * .5f,
                        other.z - other.depth * .5f, other.width, other.depth))) return false;
                if (decor != null)
                    foreach (var d in decor)
                    {
                        float dx = Mathf.Max(0, Mathf.Abs(d.x - foot.center.x) - foot.width * .5f);
                        float dz = Mathf.Max(0, Mathf.Abs(d.z - foot.center.y) - foot.height * .5f);
                        if (dx * dx + dz * dz < d.rayon * d.rayon) return false;
                    }
                return true;
            }
            // Prefer a broad base. The last, 72 cm, still supports the 68 cm shaft.
            foreach (float size in new[] { 1.14f, .98f, .82f, .72f })
            {
                float radius = size * .5f + gap;
                for (int step = 0; start + step * .02f + radius <= end; step++)
                {
                    u = entrance.x + side * (start + step * .02f);
                    width = size;
                    if (Free(new Rect(u - radius, z - radius, radius * 2, radius * 2))) return true;
                }
            }
            u = width = 0;
            return false;
        }

        // Keep both supports on one line. If a wider office pinches the exit,
        // try moving the whole arch towards the park, within the entrance plot.
        internal static bool GateLine(ParkSpec plan, FacilitySpec entrance, DecorSpec[] decor,
                                      out float z, out float left, out float lw, out float right, out float rw)
        {
            const float original = 1.32f, roofHalfDepth = 1.21f;
            z = entrance.z + original;
            left = lw = right = rw = 0;
            for (int step = 0; step <= 24; step++)
            {
                float offset = original + step * .02f;
                if (step > 0 && offset + roofHalfDepth > entrance.depth * .5f) break;
                z = entrance.z + offset;
                if (GatePost(plan, entrance, decor, z, -1, out left, out lw) &&
                    GatePost(plan, entrance, decor, z, 1, out right, out rw)) return true;
            }
            return false;
        }

        bool Gate(FacilitySpec f, DecorSpec[] decor, bool signedEntrance)
        {
            if (!GateLine(spec, f, decor, out float z, out float left, out float lw, out float right, out float rw))
                return false;
            float x=(left+right)*.5f, span=(right-left)*.5f+.28f;
            float top=style==Style.Rock?4.65f:3.98f;
            foreach(int side in new[]{-1,1})
            {
                float u=side<0 ? left : right, size=side<0 ? lw : rw;
                Post(u,0,z,.68f,top,trim);
                Post(u,0,z,size,.72f,Steel);
                Post(u,.72f,z,Mathf.Min(.97f,size),.18f,Chalk);
                Post(u,top-.58f,z,.98f,.54f,Gold);
                // A named booth already spans the entrance. Keep its two
                // checked side posts, but no second roof or flag over its text.
                if (signedEntrance)
                {
                    Post(u,top-.04f,z,.84f,.14f,Steel);
                    Ball(u,top+.51f,z,.43f,Milk);
                    Post(u,top+.88f,z,.44f,.14f,Gold);
                    Ball(u,top+1.1f,z,.11f,trim);
                    continue;
                }
                Rod(V(u,top-1.6f,z),V(u-side*1.6f,top,z),.25f,Steel);
                if (style!=Style.Space) Flag(u,top,z,2.4f,side==1?trim:Gold);
                else
                {
                    Box(u,top+.34f,z,1,.65f,.92f,Sky);
                    Post(u,top+.9f,z,.11f,1.38f,Milk);
                    Ball(u,top+2.25f,z,.2f,Red);
                }
            }
            if (signedEntrance) return true;
            if(style==Style.Race || style==Style.Space)
            {
                Box(x,top-.14f,z,2*span+.3f,.21f,1.54f,Night);
                for(int j=-7;j<=7;j++)
                    Box(x+j*span/7.6f,top+.07f,z,span/8.2f,.09f,1.42f,style==Style.Space?0x2180ad:j%2==0?Red:Chalk);
            }
            else Roof(x,top,z,2*span+.65f,2.42f,.69f,trim);
            for(int j=-5;j<=5;j++)
            {
                float t=j*.165f, u=x+t*span;
                float y=top-.16f-.52f*(1-t*t);
                if (j<5) Rod(V(u,y,z-1.16f),V(u+span*.165f,top-.16f-.52f*(1-(t+.165f)*(t+.165f)),z-1.16f),.046f,Night);
                Ball(u,y-.13f,z-1.16f,.158f,j%2==0?Gold:Milk);
            }
            return true;
        }

        void Pavilion(FacilitySpec f)
        {
            float x=f.x,z=f.z+f.depth*.29f,w=Mathf.Clamp(f.width*.42f,2.5f,4.6f);
            int roof=style==Style.Coast?0xec5675:style==Style.Garden?0xb13c5d:trim;
            for(int j=-1;j<=1;j+=2)
            {
                float u=x+j*w;
                Post(u,0,z,.36f,3.54f,Steel);
                Box(u,.16f,z,.7f,1.12f,.81f,Plank);
                Box(u,1.29f,z,.83f,.18f,.89f,Chalk);
                Rod(V(u,2.23f,z),V(u-j,3.45f,z),.16f,Wood);
                if(style==Style.Space)
                {
                    Box(u,1.48f,z,.47f,1.39f,.46f,Sky);
                    Box(u,0,z-1.84f,1,.5f,2.4f,Steel);
                    Box(u,.5f,z-1.84f,.87f,.1f,2.32f,Sky);
                }
                else Flowers(u,0,z-1.4f,2,0xec4066);
            }
            Box(x,3.4f,z,2*w+.2f,.22f,.44f,Steel);
            Roof(x,3.6f,z,2*w+.65f,2.52f,.88f,roof);
            for(int j=-4;j<=4;j++)
                Box(x+j*w*.224f,3.12f,z-1.24f,w*.227f,.43f,.16f,(j&1)==0?Milk:roof);
        }

        void Rotor(float x,float y,float z,float r,int blades,int cloth)
        {
            Spin(V(x,y,z),Vector3.forward,-21,()=>
            {
                for(int i=0;i<blades;i++)
                {
                    float a=Tau*i/blades;
                    var u=V(Mathf.Cos(a),Mathf.Sin(a),0);
                    var v=V(-u.y,u.x,0)*r*.116f;
                    Rod(Vector3.zero,u*r,.18f,Steel);
                    Beam(u*r*.32f+v*.5f,u*r+v*.5f,.14f,v.magnitude,cloth);
                    for(int j=0;j<4;j++) Rod(u*r*(1-j*.16f),u*r*(1-j*.16f)+v,.075f,Wood);
                }
                Ball(0,0,-.17f,.44f,Gold);
            });
        }
        void Mill(float x,float z)
        {
            Drum(x,0,z,2.96f,1.86f,7.9f,Chalk,10);
            for(int i=0;i<3;i++) Drum(x,i*2.7f,z,3.06f-i*.36f,3.02f-i*.36f,.25f,Wood,10);
            Drum(x,7.8f,z,2.55f,.34f,2.96f,Red,10);
            Ball(x,10.8f,z,.34f,Gold);
            Box(x,0,z-2.75f,1.64f,2.55f,.33f,Wood);
            for(int i=0;i<6;i++) Box(x+(i-2.5f)*.25f,0,z-2.94f,.207f,2.49f,.07f,Plank);
            Box(x,3.46f,z-2.39f,1.05f,1.5f,.38f,Night);
            Box(x,4.12f,z-2.61f,1.09f,.12f,.12f,Milk);
            Rod(V(x,7.25f,z),V(x,7.25f,z-3.18f),.5f,Wood);
            Rotor(x,7.25f,z-3.25f,5.45f,4,Milk);
            Flowers(x-1.96f,0,z-2.23f,3,Red);
            Flowers(x+1.96f,0,z-2.23f,3,Red);
        }

        void Cliff(float x,float z,float r,float h,int stone,bool lush)
        {
            Drum(x,-.1f,z,r,r*.81f,h*.44f+.1f,stone,8,.78f,.21f);
            Drum(x+.21f,h*.44f,z,r*.82f,r*.67f,h*.36f,stone+0x100b06,8,.8f,-.21f);
            Drum(x,h*.8f,z,r*.69f,r*.49f,h*.2f,stone+0x241d14,8,.81f,.23f);
            Drum(x+.23f,h,z,r*.51f,r*.40f,.32f,lush?Lime:0xe9aa6a,8,.8f);
        }
        void Ridge()
        {
            // Place the road between the supports from day one, so an extension
            // never needs to move the bridge. Only the low rocks constrain it.
            const float inner=2.9f, toe=2.38f, outer=2.31f;
            float x=bx, z=bz, halfSpan=6.86f, best=halfSpan+4.52f;
            foreach(var way in spec.edges)
            {
                var a=spec.nodes[way.a];
                var b=spec.nodes[way.b];
                if(Mathf.Abs(a.x-b.x)>=.05f || z<Mathf.Min(a.z,b.z) || z>Mathf.Max(a.z,b.z)) continue;
                float distance=Mathf.Abs(a.x-bx);
                if(distance>=best) continue;
                best=distance;
                x=a.x;
                halfSpan=Mathf.Max(6.86f,way.width*.5f+inner+toe+.30f);
            }
            bx=x;
            float tree=2+outer+.22f;
            rx=Mathf.Max(rx,halfSpan+tree+1.27f*1.3f);
            for(int j=-1;j<=1;j+=2)
            {
                float u=x+j*halfSpan;
                Cliff(u,z,4.52f,9.3f,0x964d36,false);
                Cliff(u-j*inner,z-1.6f,toe,5.08f,0xb66843,false);
                Cliff(u+j*2,z-2.45f,outer,4.3f,0xa65741,false);
                Evergreen(u+j*.88f,9.58f,z+.14f,.71f);
                Evergreen(u-j*2.74f,5.4f,z-1.41f,.84f);
                Evergreen(u+j*tree,0,z-2.7f,1.3f);
                if(j<0) Flag(u+.32f,9.6f,z-.72f,3.83f,Gold);
                else
                {
                    Post(u-.9f,9.6f,z,.18f,3.6f,Steel);
                    Spin(V(u-.9f,13.2f,z),Vector3.up,26,()=>{
                        Box(1.05f,0,0,2.1f,.88f,.09f,Red);
                        Box(.19f,0,0,.24f,.88f,.12f,Milk);
                    });
                }
            }
            Vector3 At(float t)=>V(x+(2*t-1)*(halfSpan-1.44f),9.66f-1.32f*Mathf.Sin(t*Mathf.PI),z);
            for (int i=0;i<24;i++)
            {
                var a=At(i/24f);var b=At((i+1)/24f);
                Beam(a,b-(b-a)*.08f,1.48f,.17f,i%2==0?Plank:Wood);
                for(int j=-1;j<=1;j+=2)
                {
                    var offset=V(0,1.1f,.695f*j);
                    Rod(a+offset,b+offset,.077f,Steel);
                    if (i%2==0) Rod(a+offset,a+V(0,0,.695f*j),.085f,Steel);
                }
            }
        }

        // A giant striped shopping bag faces a pyramid of giant cans. The road
        // runs between them from day one, under a string of pennants.
        void Provisions()
        {
            const float span=6.86f;
            float x=bx, z=bz, best=span+4;
            foreach(var way in spec.edges)
            {
                var a=spec.nodes[way.a];
                var b=spec.nodes[way.b];
                if(Mathf.Abs(a.x-b.x)>=.05f || z<Mathf.Min(a.z,b.z) || z>Mathf.Max(a.z,b.z)) continue;
                float distance=Mathf.Abs(a.x-bx);
                if(distance<best) { best=distance; x=a.x; }
            }
            bx=x;
            Cabas(x-span,z);
            Cans(x+span,z);
            Vector3 from=V(x-span+2.1f,7.9f,z-.3f), to=V(x+span,7.35f,z-.3f);
            Vector3 At(float t)=>Vector3.Lerp(from,to,t)-Vector3.up*1.15f*Mathf.Sin(t*Mathf.PI);
            for(int i=0;i<14;i++)
            {
                var a=At(i/14f); var b=At((i+1)/14f); var c=(a+b)*.5f;
                Rod(a,b,.09f,Steel);
                int cloth=i%4==0?Red:i%4==1?Milk:i%4==2?Gold:Lime;
                Box(c.x,c.y-.44f,c.z,.56f,.42f,.07f,cloth);
                Box(c.x,c.y-.72f,c.z,.26f,.3f,.06f,cloth);
            }
        }
        void Cabas(float x,float z)
        {
            const float high=5.9f, deep=.62f;
            Drum(x,0,z,4,4.5f,high,0x1f7a55,4,deep);
            float front=z-4*.7071f*deep, lean=.5f*.7071f*deep;
            for(int j=-2;j<=2;j++)
                Beam(V(x+j*1.13f,.02f,front-.02f),V(x+j*1.13f*1.125f,high,front-lean-.02f),.56f,.12f,Milk);
            Drum(x,0,z,4.1f,4.14f,.34f,0x155c4b,4,deep);
            Drum(x,high-.1f,z,4.62f,4.62f,.4f,Gold,4,deep);
            Drum(x,high+.3f,z,4.1f,4.1f,.06f,0x155c4b,4,deep);
            Drum(x,1.5f,front-.24f,1.52f,1.52f,2.9f,Chalk,4,.1f);
            Ball(x,2.9f,front-.5f,.92f,Red,1);
            Rod(V(x,3.65f,front-.55f),V(x+.14f,4.15f,front-.6f),.15f,Wood);
            Box(x+.5f,3.8f,front-.6f,.62f,.26f,.16f,Lime);
            foreach(float side in new[]{-1f,1f})
            {
                Vector3 Arch(int k)=>V(x+1.72f*Mathf.Cos(k*Mathf.PI/8),high+2.5f*Mathf.Sin(k*Mathf.PI/8),z+side*1.72f);
                for(int k=0;k<8;k++) Rod(Arch(k),Arch(k+1),.34f,Wood);
            }
            // bread, leeks, carton and fruit spill out of the top
            void Loaf(float u,float d,float tilt,float tall)
            {
                Vector3 a=V(x+u,high-.3f,z+d), b=V(x+u+tilt,high+tall,z+d+.2f);
                Rod(a,b,.86f,0xd98f3d);
                Ball(b.x,b.y,b.z,.47f,0xe7a552);
                for(int k=1;k<4;k++) { var c=Vector3.Lerp(a,b,.28f+.2f*k); Box(c.x,c.y,c.z-.42f,.66f,.15f,.12f,Chalk); }
            }
            Loaf(-1.9f,.3f,-.75f,3.35f);
            Loaf(-.95f,.55f,-.25f,3.9f);
            for(int j=0;j<2;j++)
            {
                float u=x+.1f+j*.62f;
                Rod(V(u,high,z+.75f),V(u+.12f,high+1.9f,z+.8f),.44f,Milk);
                for(int k=-1;k<=1;k++) Beam(V(u+.12f,high+1.8f,z+.8f),V(u+.12f+k*.62f,high+3.5f-.3f*Mathf.Abs(k),z+.85f),.34f,.16f,k==0?Lime:Leaf);
            }
            Box(x+1.95f,high,z+.5f,1.2f,2,1.1f,Milk);
            Box(x+1.95f,high+.55f,z-.08f,1.22f,.72f,.1f,Sky);
            Drum(x+1.95f,high+2,z+.5f,.85f,.22f,.62f,Sky,4);
            Ball(x+1.75f,high+.95f,z-.85f,.96f,Red);
            Ball(x+.1f,high+.9f,z-.95f,.9f,0xff9a2e);
            Ball(x-1.5f,high+.9f,z-.85f,1,Lime,.82f);
            Ball(x-1.5f,high+1.25f,z-.95f,.62f,0xa9d65c,.8f);
            Flowers(x-3.05f,0,z-2.05f,2,Red);
            Flowers(x+2.5f,0,z-2.5f,2,Gold);
        }
        void Cans(float x,float z)
        {
            void Can(float u,float y,int label,int band)
            {
                Drum(u,y,z,1.5f,1.5f,3.3f,0xb9c7cf,14);
                Drum(u,y+.36f,z,1.56f,1.56f,2.56f,label,14);
                Drum(u,y+1.1f,z,1.6f,1.6f,1.06f,band,14);
                Drum(u,y+3.18f,z,1.57f,1.57f,.16f,0xe3ebee,14);
                Ball(u,y+1.64f,z-1.52f,.5f,label==Red?Red:label==0x2d73b5?0xffb07a:Lime);
            }
            Can(x-1.6f,0,Red,Milk);
            Can(x+1.62f,0,0x2d73b5,Chalk);
            Can(x,3.34f,Leaf,Gold);
            Post(x,6.66f,z,.17f,1.9f,Steel);
            Spin(V(x,8.5f,z),Vector3.up,24,()=>{
                Box(0,-.1f,0,2,1.25f,.16f,Gold);
                Box(0,.12f,0,1.45f,.78f,.24f,Red);
                Box(-.3f,.36f,0,.5f,.3f,.3f,Milk);
                Box(.34f,.36f,0,.3f,.3f,.3f,Milk);
                Ball(0,1.3f,0,.2f,Milk);
            });
            float u=x+3.3f, v=z-2;
            Drum(u,0,v,.86f,.9f,2.5f,Milk,10);
            Drum(u,.85f,v,.93f,.94f,.86f,Sky,10);
            Drum(u,2.5f,v,.9f,.4f,.85f,Milk,10);
            Drum(u,3.35f,v,.47f,.47f,.36f,Red,10);
            u=x-2.75f; v=z-2.3f;
            Box(u,0,v,2,.85f,1.5f,Wood);
            for(int k=0;k<2;k++) Box(u,.1f+k*.4f,v-.79f,2.1f,.26f,.1f,Plank);
            for(int i=0;i<3;i++)
                for(int j=0;j<2;j++)
                    Ball(u+(i-1)*.62f,1.02f+.06f*((i+j)&1),v+(j-.5f)*.66f,.37f,(i+j)%2==0?0xff9a2e:Red);
            Flowers(x+.55f,0,z-2.4f,4,0xec4066);
        }
        void Falls(float x,float z)
        {
            Drum(x,0,z-1.27f,7.56f,7.54f,.25f,Chalk,16,.47f);
            Drum(x,.25f,z-1.27f,7.19f,7.14f,.07f,0x19bbc6,16,.45f);
            Cliff(x,z+1.1f,4.2f,8,0x775854,true);
            for(int j=-1;j<=1;j+=2)
            {
                Cliff(x+4.9f*j,z+.4f,3.6f,j<0?6.42f:4.7f,0x7d6159,true);
                Cliff(x+7.86f*j,z,2.84f,3.36f,0xa0725c,true);
                Flowers(x+4.82f*j,.35f,z-2.32f,4,0xf64b72);
                Flowers(x+7.66f*j,3.7f,z,3,0xfc4a39);
                for(int i=0;i<7;i++)
                {
                    var v=Circle(i*Tau/7);var p=V(x+5.1f*j,j<0?6.7f:5,z);
                    Beam(p,p+v*1.45f+Vector3.up*1.34f,.78f,.31f,i%2==0?Leaf:Pine);
                }
            }
            for(int j=-3;j<=3;j++)
            {
                float u=x+j*.58f,y=8.12f-.12f*(j%2);
                int blue=j%3==0?0x8febf8:0x24cedd;
                Beam(V(u,y,z+.48f),V(u,y+.08f,z-.6f),.65f,.38f,blue);
                Beam(V(u,y,z-.56f),V(u,.43f,z-3.45f),.64f,.35f,blue);
            }
            Spin(V(x,.41f,z-3.24f),Vector3.up,33,()=>{
                for(int j=0;j<18;j++)
                {
                    var p=Circle(j*Tau/18)*1.44f;
                    Ball(p.x,.12f+.07f*(j%3),p.z,.44f,j%3==0?Milk:0xadfafa);
                }
            });
        }

        void Launch(float x,float z)
        {
            Drum(x,-.62f,z,7.92f,8.35f,.48f,0x296a9a,12,.57f);
            Drum(x,-.14f,z,8.35f,8.19f,.17f,Sky,12,.57f);
            Drum(x,.03f,z,8.07f,7.91f,.24f,Steel,12,.56f);
            // Join the landing platform to the nearest occupied deck.
            if (Mathf.Abs(x-spec.facilities[ride].x)>10)
            {
                float dir=Mathf.Sign(spec.facilities[ride].x-x);
                Box(x+dir*6.79f,-.21f,z,6.42f,.24f,3.24f,Steel);
                for(int sign=-1;sign<=1;sign+=2) Box(x+dir*6.79f,.03f,z+sign*1.52f,6.42f,.065f,.13f,Sky);
            }
            Drum(x,.27f,z,3.8f,3.42f,.43f,0x98b9ce);
            Drum(x,.70f,z,3,2.88f,.11f,Gold);
            Drum(x,.81f,z,2.74f,2.64f,.14f,Night);
            Drum(x,.95f,z,1.9f,1.3f,1.48f,Steel);
            Drum(x,2.43f,z,1.54f,1.56f,6.21f,Milk);
            Drum(x,2.5f,z,1.63f,1.62f,1.4f,trim);
            Drum(x,6.83f,z,1.59f,1.6f,1.08f,Night);
            for (int i=0;i<8;i++)
            {
                var v=Circle(Tau*i/8f)*1.57f;
                Ball(x+v.x,7.42f,z+v.z,.34f,Sky);
            }
            Drum(x,8.64f,z,1.57f,1.22f,1.74f,Copper);
            Drum(x,10.38f,z,1.22f,.13f,2.45f,Red);
            for (int j=-1;j<=1;j+=2)
            {
                float u=x+2.06f*j;
                Drum(u,.89f,z,.83f,.54f,1.08f,Steel);
                Drum(u,1.97f,z,.68f,.68f,3.53f,Gold);
                Drum(u,5.5f,z,.68f,.1f,1.66f,Milk);
                Beam(V(u,4.14f,z),V(u+j*.84f,1.16f,z),1,.34f,Red);
                float pole=x+4.64f*j;
                Post(pole,.27f,z+.66f,.38f,6,0xc0dfeb);
                for(int h=0;h<4;h++) Box(pole,1.53f+h*1.07f,z+.64f,1.27f,.17f,.8f,trim);
                Box(pole,6.27f,z+.66f,1.5f,.3f,1.4f,Chalk);
                if(j>0)
                    Spin(V(pole,6.6f,z+.66f),Vector3.up,32,()=>{
                        Drum(0,0,0,.46f,.23f,.58f,Steel);
                        Beam(V(0,.61f,-.5f),V(0,1.75f,.49f),2.28f,.24f,Milk);
                        Rod(V(0,1,0),V(0,1.91f,-.7f),.13f,Steel);
                        Ball(0,1.91f,-.7f,.28f,Gold);
                    });
                else Flag(pole,6.5f,z+.66f,2.34f,Copper);
            }
        }

        void Glasshouse(float x,float z)
        {
            for(int j=-1;j<=1;j+=2)
            {
                float u=x+j*6.28f;
                Box(u,0,z,6.12f,1.03f,5.94f,0xe2bf84);
                Box(u,1,z,6.04f,2.43f,5.76f,0x62b8b2);
                Roof(u,3.47f,z,6.55f,6.32f,1.64f,0x98e7da);
                for(int k=-2;k<=2;k++)
                    Post(u+k*1.37f,1,z-2.95f,.16f,2.48f,Milk);
                Flowers(u,0,z-3.54f,10,0xdb437c);
                Evergreen(u+j*3.54f,0,z-2.11f,1.24f);
            }
            Drum(x,0,z,4.19f,4.19f,3.92f,0x37938b);
            Drum(x,3.92f,z,4.4f,4.36f,.42f,Chalk);
            for(int j=0;j<5;j++)
            {
                float a=j*Mathf.PI/10,b=(j+1)*Mathf.PI/10;
                Drum(x,4.34f+Mathf.Sin(a)*4.3f,z,4.3f*Mathf.Cos(a),4.3f*Mathf.Cos(b),4.3f*(Mathf.Sin(b)-Mathf.Sin(a)),0x70c5c6+j*0x0b0606);
            }
            for(int i=0;i<12;i++)
            {
                var p=V(x,4.33f,z); var r=Circle((i+.5f)*Tau/12);
                Rod(p+r*4.2f,p+r*4.2f-Vector3.up*4.32f,.21f,Milk);
                for(int k=0;k<5;k++)
                {
                    Vector3 Strut(float a)=>p+4.35f*(r*Mathf.Cos(a)+Vector3.up*Mathf.Sin(a));
                    Rod(Strut(k*Tau/20),Strut((k+1)*Tau/20),.153f,Chalk);
                }
            }
            Drum(x,8.5f,z,1,.75f,.67f,Wood);
            Spin(V(x,9.19f,z),Vector3.up,19,()=>{
                Post(0,0,0,.12f,1.23f,Steel);
                Rod(V(-1.29f,.92f,0),V(1.13f,.92f,0),.13f,Gold);
                Box(-.96f,.53f,0,.65f,.74f,.17f,Gold);
                Ball(1.22f,.92f,0,.37f,Gold);
            });
        }

        // The public sits in ParkAudience, alive. Only the building is modelled here:
        // stepped terraces, bucket seats, an aisle, a cantilever roof and the control tower.
        internal ParkCrowd.StandSpec Stand { get; private set; }

        void Grandstand(float x,float z,float edge)
        {
            float back=edge+1.55f;
            var seats=new List<Vector4>();
            for(int j=0;j<4;j++)
            {
                float h=.85f+j*.78f,w=back+j*1.14f;
                Box(x,0,w,14.4f,h,1.22f,j%2==0?0x4b6076:0x43566a);
                Box(x,h,w,14.6f,.13f,1.18f,0xcbd6d6);
                Box(x,h+.02f,w-.6f,14.62f,.13f,.08f,Gold);
                for(int i=-7;i<=7;i++)
                {
                    if(i==0) continue;
                    float u=x+i*.93f+(i<0?-.12f:.12f);
                    int d=Mathf.Abs(i)+j*2;
                    int shell=d%6==0?Milk:d%6==3?Gold:Red;
                    int shade=shell==Milk?0xdcd6c4:shell==Gold?0xd99a1f:0xbf3026;
                    Box(u,h+.13f,w+.14f,.16f,.17f,.3f,Night);
                    Beam(V(u,h+.34f,w-.2f),V(u,h+.30f,w+.32f),.68f,.1f,shell);
                    Beam(V(u,h+.32f,w+.31f),V(u,h+.86f,w+.45f),.66f,.09f,shell);
                    Box(u-.33f,h+.34f,w+.06f,.06f,.13f,.44f,shade);
                    Box(u+.33f,h+.34f,w+.06f,.06f,.13f,.44f,shade);
                    Box(u,h+.8f,w+.46f,.3f,.09f,.1f,shade);
                    seats.Add(new Vector4(u,h+.13f,w+.1f,180));
                }
                // Aisle: two lower steps between terraces, then the rail of the row.
                if(j>0) { Box(x,h-.39f,w-.78f,1.02f,.13f,.36f,Chalk); Box(x,h-.65f,w-.9f,1.02f,.13f,.3f,Chalk); }
                for(int s=-1;s<=1;s+=2) Post(x+s*.6f,h+.13f,w-.5f,.07f,.62f,Gold);
            }
            for(int s=-1;s<=1;s+=2) Rod(V(x+s*.6f,1.72f,back-.5f),V(x+s*.6f,4.06f,back+2.92f),.07f,Gold);
            for(int k=0;k<3;k++) Box(x,0,back-.77f-.27f*(2-k),1.15f,.24f*(k+1),.27f,Chalk);
            // Front wall: sponsor panels, checked hem and hand rail.
            for(int k=0;k<8;k++)
            {
                float u=x+(k<4?-7.15f:.78f)+(k%4)*1.6f+.8f;
                int ink=k%4==0?Red:k%4==1?Milk:k%4==2?Gold:Sea;
                Box(u,.2f,back-.64f,1.5f,.52f,.07f,ink);
                Box(u-.32f,.36f,back-.69f,.34f,.2f,.04f,ink==Milk?Red:Milk);
                Box(u+.22f,.40f,back-.69f,.6f,.11f,.04f,ink==Milk?Night:Milk);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Rod(V(x+s*.75f,1.62f,back-.55f),V(x+s*7.2f,1.62f,back-.55f),.07f,Milk);
                for(int k=0;k<5;k++) Post(x+s*(.75f+k*1.61f),.98f,back-.55f,.07f,.64f,Milk);
                // Side walls close the terraces.
                for(int j=0;j<4;j++) Box(x+s*7.27f,0,back+j*1.14f,.16f,1.5f+j*.78f,1.2f,j%2==0?Milk:0xe9e2d0);
            }
            // Cantilever roof: back masts, raking struts, ribs, then plates in two tones rising to the front.
            for(int k=0;k<4;k++)
            {
                float u=x-6.9f+k*4.6f;
                Post(u,0,back+4.15f,.34f,6.5f,Night);
                Rod(V(u,4.1f,back+4.1f),V(u,6.35f,back+1.5f),.18f,Steel);
                Beam(V(u,6.42f,back+4.6f),V(u,7.02f,back+.62f),.2f,.26f,Steel);
                Box(u,0,back+4.15f,.62f,.34f,.62f,Chalk);
            }
            for(int k=0;k<16;k++)
            {
                float u=x-7.5f+k+.0f;
                Beam(V(u,6.60f,back+4.86f),V(u,7.24f,back+.42f),.97f,.13f,k%4<2?Red:0xf4604f);
                Beam(V(u,6.72f,back+4.0f),V(u,6.82f,back+3.3f),.6f,.13f,k%4<2?0xc9352b:0xd8483c);
            }
            Box(x,6.92f,back+.38f,16.16f,.36f,.12f,Milk);
            for(int k=0;k<27;k++) for(int j=0;j<2;j++)
                if((j+k)%2==0) Box(x-7.8f+k*.6f,6.92f+j*.18f,back+.31f,.6f,.18f,.05f,Night);
            for(int k=0;k<9;k++) Box(x-7.2f+k*1.8f,6.78f,back+.72f,.5f,.1f,.16f,0xffe9a8);
            for (int j=-1;j<=1;j+=2)
            {
                Flag(x+j*7.7f,6.78f,back+3.84f,2.2f,j<0?Red:Gold);
                float lamp=x+7.75f*j+(j>0?-.0f:0);
                Post(lamp,0,z+.32f,.21f,6.65f,Night);
                Box(lamp,0,z+.32f,.56f,.42f,.56f,Chalk);
                Box(lamp,6.3f,z+.32f,2.1f,.12f,.3f,Steel);
                Box(lamp,7.1f,z+.32f,2.1f,.12f,.3f,Steel);
                for(int i=-1;i<=1;i++) for(int k=0;k<2;k++)
                {
                    Box(lamp+i*.62f,6.44f+k*.8f,z+.2f,.52f,.5f,.3f,Night);
                    Box(lamp+i*.62f,6.49f+k*.8f,z+.03f,.42f,.4f,.05f,0xffefb8);
                }
            }
            // Control tower: base with its door, glazed room on a balcony, clock and antenna.
            float tower=x+9.1f;
            Box(tower,0,back,2.55f,4.1f,3,Milk);
            for(int k=0;k<3;k++) Box(tower,.9f+k*1.1f,back,2.6f,.14f,3.05f,0xe2dac6);
            Box(tower,0,back-1.42f,1.16f,2.16f,.24f,Red);
            Box(tower,0,back-1.56f,.9f,1.96f,.06f,Night);
            Box(tower,2.2f,back-1.72f,1.5f,.12f,.62f,Red);
            for(int s=-1;s<=1;s+=2) Box(tower+s*.82f,2.7f,back-1.53f,.52f,.8f,.06f,Sky);
            Box(tower,4.1f,back-.1f,3.7f,.24f,4.3f,Steel);
            for(int k=0;k<=6;k++) Post(tower-1.75f+k*.583f,4.34f,back-2.16f,.06f,.62f,Milk);
            Rod(V(tower-1.78f,4.98f,back-2.16f),V(tower+1.78f,4.98f,back-2.16f),.08f,Gold);
            for(int s=-1;s<=1;s+=2) { Rod(V(tower+s*1.78f,4.98f,back-2.16f),V(tower+s*1.78f,4.98f,back+1.9f),.08f,Gold); for(int k=1;k<5;k++) Post(tower+s*1.78f,4.34f,back-2.16f+k*.95f,.06f,.62f,Milk); }
            Box(tower,4.34f,back+.1f,2.95f,.5f,3.1f,Night);
            Box(tower,4.84f,back+.1f,2.85f,1.3f,3,0x8fd7ec);
            for(int s=-1;s<=1;s+=2) for(int k=-1;k<=1;k+=2) Box(tower+s*1.42f,4.84f,back+.1f+k*1.5f,.16f,1.3f,.16f,Milk);
            for(int k=-1;k<=1;k+=2) Box(tower+k*.48f,4.84f,back-1.42f,.1f,1.3f,.08f,Milk);
            Beam(V(tower,6.2f,back+2.1f),V(tower,6.44f,back-2.0f),3.7f,.2f,Red);
            Beam(V(tower,6.36f,back+1.5f),V(tower,6.54f,back-1.4f),2.6f,.12f,0xf4604f);
            Box(tower,6.24f,back-2.04f,3.74f,.3f,.1f,Milk);
            for(int k=0;k<6;k++) if(k%2==0) Box(tower-1.55f+k*.62f,6.24f,back-2.1f,.62f,.3f,.05f,Night);
            Post(tower+.9f,6.5f,back+.8f,.12f,1.5f,Steel);
            Post(tower-.6f,6.5f,back,.18f,1.9f,Steel);
            Spin(V(tower-.6f,8.5f,back),Vector3.up,49,()=>{
                Box(0,0,0,1.27f,.19f,.17f,Steel);
                Ball(-.67f,.06f,0,.26f,Gold); Ball(.67f,.06f,0,.26f,Gold);
            });
            Stand=new ParkCrowd.StandSpec { ride=ride, seats=seats.ToArray(), path=true, aisle=x,
                door=V(tower,0,back-1.35f), foot=V(x,0,back-1.62f) };
        }

        void Grove(FacilitySpec f)
        {
            float x=f.x, z=f.z, w=Mathf.Min(12,f.width-1.6f), d=Mathf.Min(9,f.depth-1.3f);
            clear.Add(new Vector4(x,z,w*.5f+.54f,d*.5f+.54f));
            if(style==Style.Space)
            {
                Box(x,-.45f,z,w,.5f,d,0x3e688c);
                Box(x,.05f,z,w-.25f,.14f,d-.25f,0x9cadbe);
                for (int j=-1;j<=1;j++)
                {
                    float u=x+j*w*.294f;
                    Post(u,.14f,z,.3f,1.52f,Night);
                    float b=w*.254f;
                    var a=V(u,1,z-d*.32f);var c=V(u,2.4f,z+d*.32f);
                    Beam(a,c,b,.25f,Milk);
                    for(int i=0;i<6;i++) Beam(Vector3.Lerp(a,c,i/6f)+Vector3.up*.14f,Vector3.Lerp(a,c,(i+.94f)/6)+Vector3.up*.14f,b-.17f,.08f,i%2==0?0x184d87:0x2662a3);
                }
                for(int j=-1;j<=1;j+=2) Box(x,.19f,z+j*(d/2-.42f),w-.7f,.06f,.18f,Sky);
            }
            else if(style==Style.Rural)
            {
                Box(x,0,z,w,.045f,d,0xbd783c);
                for(int j=-3;j<=3;j++)
                {
                    float u=x+j*w*.13f;
                    Box(u,.05f,z,.51f,.31f,d-.41f,0xe5a830);
                    for(int n=-4;n<=4;n++) Ball(u,.43f,z+d*n*.097f,.42f,j%2==0?Gold:Lime,1.65f);
                }
                for(int j=-1;j<=1;j+=2)
                {
                    float v=z+j*d*.5f;
                    for(int n=-2;n<=2;n++) Post(x+n*w*.25f,0,v,.17f,1.36f,Wood);
                    Box(x,.89f,v,w,.19f,.15f,Plank);
                }
            }
            else if(style==Style.Coast)
            {
                for(int j=-1;j<=1;j+=2)
                {
                    float u=x+j*w*.24f;
                    Post(u,0,z,.15f,2.5f,Plank);
                    Drum(u,2.31f,z,1.81f,.15f,.93f,j<0?Red:Gold,8);
                    Box(u,.12f,z-1.29f,1.18f,.31f,2.35f,Milk);
                    Box(u,.43f,z-1.29f,.92f,.065f,1.96f,j<0?Red:Gold);
                }
                Flowers(x,0,z+d*.4f,7,0xf55c68);
            }
            else
            {
                Drum(x,0,z,w*.5f,w*.4f,.55f,style==Style.Desert?0xc98a4e:Leaf,10,d/w);
                for(int j=-1;j<=1;j++) Evergreen(x+w*j*.27f,.45f,z+.31f*Mathf.Cos(j*3),j==0?1.32f:.85f);
                Flowers(x,.35f,z-d*.28f,7,trim);
            }
        }
    }
}
