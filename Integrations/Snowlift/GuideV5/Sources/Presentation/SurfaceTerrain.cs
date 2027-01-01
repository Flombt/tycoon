using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Snowlift
{
    internal sealed class SurfaceTerrain
    {
        sealed class Tree
        {
            public int first,count,index,size,pad;
            public Bounds bounds;
        }
        sealed class Sector
        {
            public MeshFilter ground,shadow;
            public Mesh source,contact,cut,shade;
            public readonly List<Tree> trees=new();
        }
        readonly List<Sector> sectors=new();
        readonly MeshFilter ribbon;
        readonly Mesh snow,posts;
        readonly Material roadPaint;
        readonly SnowNetwork network=new();
        readonly List<Vector3> path=new();
        readonly List<Color> paint=new();
        readonly List<int> triangles=new();
        readonly List<SurfaceLine> runs=new();
        bool luge,park,patrol;

        public SurfaceTerrain(Transform parent,MeshRenderer[] woodland)
        {
            ribbon=SurfaceView.Piece(parent,"Balises des chemins",posts=new Mesh{name="Piquets de mélèze"});
            var paths=SurfaceView.Piece(parent,"Descentes",snow=new Mesh{name="Neige · liaisons de la vallée"});
            var renderer=paths.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=roadPaint=new Material(Resources.Load<Shader>("SnowPaths"));
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var sources=new Dictionary<string,MeshFilter>();
            foreach(var r in woodland)if(r.name.StartsWith("Secteur "))sources[r.name]=r.GetComponent<MeshFilter>();
            using var index=new BinaryReader(new MemoryStream(Resources.Load<TextAsset>("Surface/Forest").bytes));
            while(index.BaseStream.Position<index.BaseStream.Length)
            {
                string key=index.ReadString();
                int length=index.ReadInt32();
                var sector=new Sector();
                Vector3[] points=null;
                if(sources.TryGetValue(key,out var ground) && ground.sharedMesh.vertexCount==length)
                {
                    sector.ground=ground;sector.source=ground.sharedMesh;
                    points=sector.source.vertices;
                    sector.shadow=ground.transform.Find("Pieds des arbres et blocs")?.GetComponent<MeshFilter>();
                    if(sector.shadow)sector.contact=sector.shadow.sharedMesh;
                    sectors.Add(sector);
                }
                int vi=0,ti=0,pad=0;
                while(vi<length)
                {
                    int count=index.ReadInt32(),size=index.ReadInt32();
                    bool contact=index.ReadBoolean();
                    if(points!=null)
                    {
                        var bounds=new Bounds(points[vi],Vector3.zero);
                        for(int j=vi+1;j<vi+count;j++)bounds.Encapsulate(points[j]);
                        sector.trees.Add(new Tree{first=vi,count=count,index=ti,size=size,pad=contact?pad:-1,bounds=bounds});
                    }
                    if(contact)pad++;
                    vi+=count;ti+=size;
                }
            }
        }

        static bool Near(Bounds b,float x,float z,float w,float h)
            =>b.max.x>=x-w && b.min.x<=x+w && b.max.z>=z-h && b.min.z<=z+h;

        bool Clear(Bounds b)
        {
            bool Course(Facility f)
            {
                var o=ActivityLayout.Origin(f);
                var line=ActivityLayout.Line(f);
                var lane=f==Facility.Snowpark?-36.6f:ActivityLayout.Lane;
                return Near(b,o.x+.4f,o.z+2.6f,11.86f,13.3f) ||
                    Near(b,(lane+line.x-3)*.5f,line.z-3.1f,Abs(lane-line.x+3)*.5f+1.6f,1.92f)
                    || Near(b,lane,(line.z-2)*.5f,1.66f,(-line.z+5)*.5f+1.5f);
            }
            if(patrol)
            {
                // Le sentier suit l'accès ajouté à SnowNetwork, sans supprimer
                // les arbres ailleurs ni les secteurs de la Bleue encore fermée.
                foreach(var p in SnowNetwork.PatrolApproach.Points)
                    if(Near(b,p.x,p.z,.96f,.96f))return true;
            }
            if(luge && Course(Facility.Luge) || park && Course(Facility.Snowpark))return true;
            if(luge && Near(b,39.6f,-35.82f,9.3f,1.84f))return true;
            if(park && Near(b,-27,1.13f,12.4f,1.18f))return true;
            foreach(var l in runs)
            {
                if(l.type==Facility.Tow && Near(b,-27,1.13f,12.4f,1.18f))return true;
                bool tow=l.type==Facility.Tow;
                if(tow)
                {
                    if(Near(b,-50,14+l.length*.5f,5,l.length*.5f+3.3f) ||
                        Near(b,-49.1f,6,6.4f,3.8f) || Near(b,-43,12,4,1))return true;
                }
                else if(Near(b,l.origin.x,l.origin.z+l.length*.5f,l.type==Facility.Carpet?4.1f:4.85f,l.length*.5f+3.45f) ||
                    Near(b,l.origin.x,l.origin.z-7.4f,6.45f,4.2f) || Near(b,56,1.6f,12,1.65f) ||
                    Near(b,l.origin.x,l.origin.z*.5f,1.7f,l.origin.z*.5f) ||
                    Near(b,56,-1.7f,2.7f,4.8f))return true;
                var way=l.descent;
                float width=tow?2.1f:l.type==Facility.Carpet?1.95f:2.4f;
                for(float s=0;s<way.Length+.6f;s+=.6f)
                {
                    var p=way.Position(s);
                    if(Near(b,p.x,p.z,width,width))return true;
                }
            }
            return false;
        }
        void Cut(Sector sector,SurfaceSnow terrain)
        {
            var v=sector.source.vertices;
            var ids=sector.source.triangles;
            var pads=sector.contact?sector.contact.vertices:null;
            var faces=sector.contact?sector.contact.triangles:null;
            bool changed=false;
            foreach(var item in sector.trees)
            {
                var c=item.bounds.center;
                float y=DomainLayout.Height(c.x,c.z);
                float diff=terrain.Grade(c.x,c.z,y)-y;
                if(Clear(item.bounds))
                {
                    // Conserver l'ordre des indices et retirer l'instance entière, ombre comprise.
                    System.Array.Clear(ids,item.index,item.size);
                    if(item.pad>=0 && pads!=null)System.Array.Clear(faces,item.pad*24,24);
                    changed=true;
                }
                else if(Abs(diff)>.002f)
                {
                    for(int i=item.first;i<item.first+item.count;i++)v[i].y+=diff;
                    if(item.pad>=0 && pads!=null)
                        for(int j=item.pad*9;j<item.pad*9+9;j++)
                            pads[j].y=terrain.Grade(pads[j].x,pads[j].z,pads[j].y-.025f)+.025f;
                    changed=true;
                }
            }
            if(!changed)
            {
                sector.ground.sharedMesh=sector.source;
                if(sector.shadow)sector.shadow.sharedMesh=sector.contact;
                return;
            }
            if(!sector.cut)sector.cut=Object.Instantiate(sector.source);
            sector.cut.vertices=v;sector.cut.triangles=ids;
            sector.ground.sharedMesh=sector.cut;
            if(pads==null)return;
            if(!sector.shade)sector.shade=Object.Instantiate(sector.contact);
            sector.shade.vertices=pads;sector.shade.triangles=faces;
            sector.shadow.sharedMesh=sector.shade;
        }

        // Les rubans suivent les triangles effectivement affichés, y compris au raccord des deux profils.
        internal static float Powder(Vector3[] vertices,Vector3 p)
        {
            int x=FloorToInt(p.x/2),z=FloorToInt(p.z/2);
            const int stride=DomainLayout.SnowColumns;
            int i=(z-DomainLayout.SnowSouth/2)*stride+x+DomainLayout.GroundHalfWidth/2;
            float u=p.x*.5f-x,v=p.z*.5f-z;
            return u+v<=1?vertices[i].y*(1-u-v)+vertices[i+1].y*u+vertices[i+stride].y*v:
                vertices[i+stride+1].y*(u+v-1)+vertices[i+stride].y*(1-u)+vertices[i+1].y*(1-v);
        }
        void Add(Vector3 p,Color color){path.Add(p);color.a=0;paint.Add(color);}
        void Quad(int a,int b,int c,int d)
        {
            triangles.Add(a);triangles.Add(b);triangles.Add(c);triangles.Add(c);triangles.Add(b);triangles.Add(d);
        }
        void Post(Vector3 p)
        {
            int first=path.Count;
            for(int j=0;j<4;j++)
            for(int k=0;k<6;k++)
            {
                float a=k*PI/3;
                Add(p+new Vector3(Cos(a),0,Sin(a))*(j<2?.033f:.104f)+Vector3.up*(j==0?0:j==3?.92f:.72f),
                    j<2?new Color(.14f,.22f,.3f):new Color(1,.7f,.15f));
                if(j==0 || j==2)continue;
                int i=first+6*j+k,next=first+6*j+(k+1)%6;
                Quad(i-6,i,next-6,next);
            }
        }
        void ReturnMarks(Vector3[] vertices)
        {
            var route=ActivityLayout.LugeReturn;
            for(float d=2;d<route.Length-4;d+=3.8f)
            {
                var p=route.Position(d);
                var forward=Vector3.ProjectOnPlane(route.Direction(d),Vector3.up).normalized;
                var right=Vector3.Cross(Vector3.up,forward);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    int i=path.Count;
                    void Corner(float x,float z)
                    {
                        var v=p+right*(x*sign)+forward*z;
                        v.y=Powder(vertices,v)+.115f;
                        Add(v,new Color(.28f,.59f,.63f));
                    }
                    Corner(.24f,-.21f);Corner(0,.082f);
                    Corner(.24f,-.09f);Corner(0,.202f);
                    if(sign>0)Quad(i,i+1,i+2,i+3);
                    else Quad(i+1,i,i+3,i+2);
                }
            }
        }
        void Stairs(SurfaceSnow profile,Facility facility)
        {
            float rise=profile.StairRise(facility);
            if(rise<=.27f)return;
            int count=profile.StairSteps(facility);
            var start=profile.StairPoint(facility,SurfaceSnow.StairFrom);
            var end=profile.StairPoint(facility,SurfaceSnow.StairTo);
            Color wood=new Color(.69f,.49f,.31f), beam=new Color(.36f,.25f,.19f);
            Color ice=new Color(.82f,.91f,.95f), metal=new Color(.15f,.31f,.39f);
            void Face(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color tint,Vector3 normal)
            {
                int i=path.Count;
                Add(a,tint);Add(b,tint);Add(c,tint);Add(d,tint);
                if(Vector3.Dot(Vector3.Cross(b-a,c-a),normal)>0)
                    Quad(i,i+1,i+2,i+3);
                else Quad(i+1,i,i+3,i+2);
            }
            void Box(Vector3 a,Vector3 b,Color tint)
            {
                Vector3 P(float x,float y,float z)=>new Vector3(x,y,z);
                Face(P(a.x,b.y,a.z),P(b.x,b.y,a.z),P(a.x,b.y,b.z),P(b.x,b.y,b.z),tint,Vector3.up);
                Face(a,P(b.x,a.y,a.z),P(a.x,b.y,a.z),P(b.x,b.y,a.z),tint,Vector3.back);
                Face(P(a.x,a.y,b.z),P(b.x,a.y,b.z),P(a.x,b.y,b.z),b,tint,Vector3.forward);
                Face(a,P(a.x,a.y,b.z),P(a.x,b.y,a.z),P(a.x,b.y,b.z),tint,Vector3.left);
                Face(P(b.x,a.y,a.z),P(b.x,a.y,b.z),P(b.x,b.y,a.z),b,tint,Vector3.right);
            }
            float z=start.z;
            for(int j=0;j<count;j++)
            {
                var a=Vector3.Lerp(start,end,j/(float)count);
                var b=Vector3.Lerp(start,end,(j+1f)/count);
                float lo=Min(a.x,b.x),hi=Max(a.x,b.x);
                float y=b.y+.046f;
                Box(new Vector3(lo,a.y-.31f,z-.87f),new Vector3(hi,y,z+.87f),j%3==0?wood:Color.Lerp(wood,ice,.13f));
                float nose=Clamp(a.x,lo+.048f,hi-.048f);
                Box(new Vector3(nose-.048f,y-.078f,z-.84f),new Vector3(nose+.048f,y+.014f,z+.84f),ice);
            }
            for(int side=-1;side<=1;side+=2)
            {
                float railZ=z+side*.88f;
                for(int j=0;j<=4;j++)
                {
                    var p=Vector3.Lerp(start,end,j*.25f);
                    Box(new Vector3(p.x-.061f,p.y-.10f,railZ-.065f),
                        new Vector3(p.x+.061f,p.y+.82f,railZ+.065f),beam);
                    Box(new Vector3(p.x-.075f,p.y+.805f,railZ-.078f),
                        new Vector3(p.x+.075f,p.y+.87f,railZ+.078f),ice);
                }
                foreach(float h in new[]{.38f,.71f})
                {
                    var a=new Vector3(start.x,start.y+h,railZ);
                    var b=new Vector3(end.x,end.y+h,railZ);
                    var up=Vector3.up*.034f;
                    var edge=Vector3.forward*.049f;
                    Face(a-up-edge,b-up-edge,a+up-edge,b+up-edge,metal,Vector3.back);
                    Face(a-up+edge,b-up+edge,a+up+edge,b+up+edge,metal,Vector3.forward);
                    Face(a+up-edge,b+up-edge,a+up+edge,b+up+edge,ice,Vector3.up);
                }
            }
        }
        public void Update(StationSimulation game,Vector3[] vertices)
        {
            luge=game.Level(Facility.Luge)>0;park=game.Level(Facility.Snowpark)>0;
            patrol=game.ActiveLevel(Facility.Pisteurs)>0;
            runs.Clear();path.Clear();paint.Clear();triangles.Clear();
            foreach(var f in SurfaceLine.Types)
                if(game.ActiveLevel(f)>0)runs.Add(SurfaceLine.Get(f,game.ActiveLevel(f)));
            var profile=new SurfaceSnow(game);
            foreach(var sector in sectors)Cut(sector,profile);
            network.Build(snow,vertices,game,profile,runs);
            Stairs(profile,Facility.Carpet);
            Stairs(profile,Facility.Rope);
            if(game.ActiveLevel(Facility.Luge)>0)ReturnMarks(vertices);
            foreach(var pos in network.Lights)
            {
                var foot=pos;
                foot.y=Powder(vertices,pos);
                Post(foot);
            }
            posts.Clear();
            posts.SetVertices(path);posts.SetColors(paint);posts.SetTriangles(triangles,0);posts.RecalculateNormals();
            ribbon.gameObject.SetActive(path.Count>0);
        }
        public void Dispose()
        {
            Object.Destroy(snow);Object.Destroy(posts);Object.Destroy(roadPaint);
            foreach(var s in sectors)
            {
                if(s.cut)Object.Destroy(s.cut);
                if(s.shade)Object.Destroy(s.shade);
            }
        }
    }
}
