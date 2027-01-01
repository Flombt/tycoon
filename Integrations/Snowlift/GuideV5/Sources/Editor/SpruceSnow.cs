#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;
using static Snowlift.DomainLayout;
using static Snowlift.Enamel;
using S = Snowlift.SpruceWay;
using Motion = Snowlift.SiteWorks.Motion;

namespace Snowlift
{
    public static partial class EntranceSceneBuilder
    {
        sealed partial class Site
        {
            void SpruceGround(Transform site,GameObject[] lights,GameObject[] places)
            {
                WorkPosts(site,Facility.SpruceTow,1,31.54f,11.38f,3.83f);
                var works=Group("Déviation vers la vallée",site);
                works.position=Ground(13.45f,6.91f);
                var m=new LiftMesh();
                for(int s=-1;s<=1;s+=2)
                {
                    m.Round(0,.01f,s*.806f,.314f,.34f,.286f,Grip);
                    m.Box(0,.44f,s*.806f,.123f,.82f,.127f,Orange);
                    m.Box(0,.774f,s*.806f,.132f,.144f,.137f,Cream);
                }
                m.Box(0,.57f,0,.097f,.18f,1.71f,Orange);
                for(int i=-2;i<=2;i++)m.Box(0,.57f,i*.323f,.106f,.182f,.134f,Cream);
                SprucePart(works,"Barre de chantier",m);
                Register(works,Facility.SpruceTow,1,Motion.Markers,0,.113f);

                // Une seule bande continue. Le pas variable de la pente vient
                // du même relief que les semelles et les supports de la ligne.
                var points=new List<Vector3>(S.Spur.Points);
                for(int i=1;i<=150;i++)points.Add(S.Tow(S.RideTicks*i/150f));
                var summit=S.Summit.Points;
                for(int i=1;i<summit.Count;i++)points.Add(summit[i]);
                var road=new RoadPath(points,0);
                float low=S.Spur.Length,high=road.Length-S.Summit.Length;
                SpruceRibbon(site,road,low,high);
                var banks=Group("Bords de la boucle",site);
                var snow=new LiftMesh();
                // Les congères suivent le gradient local du versant sur z.
                void Bank(float x,float z,float rx,float rz,float h,float phase)
                {
                    int start=snow.Vertices.Count;
                    Drift(snow,x,-.036f,z,rx,h,rz,0,phase,phase>2?Powder:Snow,10);
                    for(int i=start;i<snow.Vertices.Count;i++)
                    {
                        var v=snow.Vertices[i];
                        snow.Vertices[i]=v+Vector3.up*Height(v.x,v.z);
                    }
                }
                Bank(17.32f,8.35f,1.17f,.453f,.26f,.34f);
                Bank(18.47f,8.42f,.559f,.398f,.215f,2.4f);
                Bank(25.86f,6.92f,1.05f,.39f,.342f,1.12f);
                Bank(31.3f,12.76f,.628f,.47f,.452f,3.44f);
                Bank(32.75f,19.65f,.515f,1.27f,.41f,.25f);
                Bank(36.76f,22.58f,.763f,1.21f,.326f,3.42f);
                Bank(32.789f,27.23f,.421f,1.561f,.431f,1.66f);
                Bank(37.12f,31.84f,.71f,1.698f,.5f,2.3f);
                Bank(36.65f,32.85f,.53f,.93f,.25f,.2f);
                Bank(32.73f,39.65f,.471f,1.25f,.318f,.92f);
                Bank(32.61f,40.44f,.517f,.66f,.471f,2.41f);
                Bank(36.7f,44.34f,.872f,1.43f,.371f,2.74f);
                Bank(32.72f,50.6f,.63f,1.04f,.331f,.51f);
                Bank(36.47f,55.97f,.764f,.759f,.461f,2.75f);
                Bank(27.46f,59.56f,.76f,.37f,.29f,.6f);

                SprucePart(banks,"Neige rabattue",snow);
                Register(banks,Facility.SpruceTow,1,Motion.Slide,.17f,.452f,direction:Vector3.down*.575f);

                var rails=Group("Parapets et jalons des Épicéas",site);
                m=new LiftMesh();
                Vector3 Edge(float d,float x)=>road.Position(d)+x*SpruceSide(road,d);
                void Rail(float from,float to,int side,int spans,float width,bool net)
                {
                    var up=Vector3.up;
                    Vector3 last=default;
                    for(int i=0;i<=spans;i++)
                    {
                        var p=Edge(Lerp(from,to,i/(float)spans),side*width);
                        m.Rod(p-.186f*up,p+.644f*up,.069f,Timber,7);
                        m.Rod(p+.564f*up,p+.663f*up,.082f,Fir,7);
                        m.Rod(p+.657f*up,p+.723f*up,.083f,Powder,7,.064f);
                        if(i>0)
                        {
                            if(!net)
                            {
                                m.Rod(last+.442f*up,p+.442f*up,.068f,Larch,5);
                                m.Rod(last+.499f*up,p+.499f*up,.033f,Snow,5);
                            }
                            else
                            {
                                for(int k=0;k<4;k++)
                                {
                                    var a=Vector3.Lerp(last,p,k*.25f)-up*(.037f*Sin(PI*k/4));
                                    var b=Vector3.Lerp(last,p,(k+1)*.25f)-up*(.037f*Sin(PI*(k+1)/4));
                                    LinkRibbon(m,a+up*.501f,b+up*.501f,.066f,Fir);
                                    LinkRibbon(m,a+up*.172f,b+up*.172f,.037f,Gold);
                                    LinkRibbon(m,a+up*.174f,b+up*.506f,.018f,Fir);
                                    LinkRibbon(m,a+up*.506f,b+up*.174f,.018f,Fir);
                                }
                            }
                        }
                        last=p;
                    }
                }
                Rail(10.3f,12.1f,1,2,1.16f,false);
                Rail(14.03f,18.3f,-1,3,1.19f,false);
                Rail(low-5.67f,low-.66f,-1,4,.908f,true);
                Rail(low-5.67f,low-1.34f,1,3,.892f,true);
                Rail(high-.78f,high+3.46f,1,3,.928f,true);
                Rail(high+5.88f,high+10.17f,-1,3,1.12f,false);

                // Stries de freinage et trois repères, au pas réel de la file.
                for(int i=0;i<S.Seats;i++)
                {
                    float d=low-i*1.68f;
                    var basePoint=Edge(d,0);
                    var right=SpruceSide(road,d);
                    var forward=Vector3.Cross(right,Vector3.up);
                    for(int side=-1;side<=1;side+=2)
                    {
                        var p=basePoint+side*.411f*right;
                        var u=right*side*.284f;
                        m.Quad(p,p+u,p+u+forward*.094f,p+forward*.094f,Vector3.up,i==0?Gold:Fir);
                    }
                    var light=new LiftMesh();
                    // Chaque réservation remplit une des trois lentilles au sol.
                    var a=basePoint-right*.624f-forward*.257f;
                    m.Rod(a-Vector3.up*.016f,a+Vector3.up*.004f,.123f,DarkTeal,10);
                    light.Rod(a+Vector3.up*.005f,a+Vector3.up*.015f,.088f,Gold,10);
                    places[i]=SprucePart(rails,"Place "+(i+1),light).gameObject;
                }
                foreach(float d in new[]{5.17f,13.62f,low-7.03f,low+1.23f,high-1.3f,
                    high-.71f,high+4.37f,high+10.11f})
                {
                    var p=Edge(d,0);
                    var side=SpruceSide(road,d);
                    var forward=Vector3.Cross(side,Vector3.up);
                    for(int s=-1;s<=1;s+=2)
                    {
                        var q=p+side*(s*.309f);
                        var w=side*(s*.276f)-forward*.153f;
                        m.Quad(q,q+w,q+w+forward*.099f,q+forward*.099f,Vector3.up,
                            d>high?PolarBlue:d>=high-1.4f?Gold:Glint);
                    }
                }
                SprucePart(rails,"Filets et traverses",m);
                Register(rails,Facility.SpruceTow,1,Motion.Slide,.44f,.66f,direction:Vector3.down*.8f);
                SpruceSigns(site,lights);
            }

            static Vector3 SpruceSide(RoadPath path,float d)
            {
                var tangent=path.Position(d+.514f)-path.Position(d-.514f);
                return Vector3.Cross(Vector3.up,tangent).normalized;
            }

            void SpruceRibbon(Transform site,RoadPath road,float low,float high)
            {
                var snow=new List<Vector3>();
                var uv=new List<Vector2>();
                var floor=new List<int>();
                var shoulder=new List<int>();
                var trails=new List<int>();
                // Deux sillons sur l'axe du téléski. Hors ligne, la trace se
                // décale dans les virages et se fond dans la damée de la Bleue.
                float first=.19f,last=road.Length-.55f;
                int count=CeilToInt((last-first)/.24f);
                const int cols=10;
                for(int i=0;i<=count;i++)
                {
                    float d=Lerp(first,last,i/(float)count);
                    var p=road.Position(d);
                    var side=SpruceSide(road,d);
                    float tow=SmoothStep(0,1,(d-low+1)*.5f)*SmoothStep(0,1,(high+1-d)*.5f);
                    float join=SmoothStep(0,1,Min(d-first,last-d)/2.54f);
                    float half=Lerp(d>high?1.54f:1.015f,.761f,tow)*Lerp(d<low?.746f:.78f,1,join);
                    float bend=(1-tow)*(.056f*Sin(d*1.14f)+.078f*Cos(d*.751f));
                    float line=Lerp(.032f,.042f,tow);
                    for(int j=0;j<cols;j++)
                    {
                        bool lip=j==0||j==9;
                        float x=j switch
                        {
                            0=>-half-.203f,1=>-half,2=>-half+.084f,
                            3=>bend-.111f-line,4=>bend-.111f+line,
                            5=>bend+.111f-line,6=>bend+.111f+line,
                            7=>half-.084f,8=>half,_=>half+.203f
                        };
                        var q=p+x*side;
                        float depth=lip?-.178f:-.008f;
                        if(d>last-4)depth-=.165f*SmoothStep(0,1,(d-last+2.6f)/1.94f);
                        int k=snow.Count;
                        snow.Add(Ground(q.x,q.z)+Vector3.up*depth);
                        uv.Add(new Vector2(x,join*Lerp(.25f,.858f,tow)));
                        if(i==0||j==0)continue;
                        var face=join<.2f?floor:j<=2||j>=8?shoulder:j==4||j==6?trails:floor;
                        face.Add(k-cols-1);face.Add(k-1);face.Add(k-cols);
                        face.Add(k-cols);face.Add(k-1);face.Add(k);
                    }
                }
                const string label="Trace des Épicéas";
                var main=GroundMaterial(MaterialAsset("Neige de lisière","DDE6E5"),.52f,1);
                var trim=GroundMaterial(MaterialAsset("Ombre de la bretelle","B6D1DA"),.59f);
                var rails=GroundMaterial(MaterialAsset("Rails du téléski","C2D6DC"),.46f);
                Surface(site,label,snow,new[]{floor,shoulder,trails},main,trim,rails);
                var strip=site.GetChild(site.childCount-1);
                var mesh=strip.GetComponent<MeshFilter>().sharedMesh;
                mesh.SetUVs(0,uv);EditorUtility.SetDirty(mesh);
                strip.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                Register(strip,Facility.SpruceTow,1,Motion.Slide,.15f,.39f,direction:Vector3.down*.245f);
            }
        }
    }
}
#endif
