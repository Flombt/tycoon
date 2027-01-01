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
            const float SpruceCable=.027f;
            static readonly float[] SpruceSupports={22.5f,35,47.5f};
            Material sprucePaint;
            readonly MeshRenderer[] spruceOpaque=new MeshRenderer[2],spruceWindows=new MeshRenderer[2];

            Transform SprucePart(Transform parent,string label,LiftMesh m)
            {
                GalleryMesh(parent,label,m);
                var part=parent.GetChild(parent.childCount-1);
                // Même palette que la vallée, avec deux laques propres à la lisière.
                if(!sprucePaint)
                {
                    const string path=Root+"/Generated/Vallee/Emaux-Epiceas.asset";
                    var palette=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                    bool create=!palette;
                    var source=(Texture2D)galleryPaint.mainTexture;
                    if(create)palette=new Texture2D(source.width,1,TextureFormat.RGBA32,false,false);
                    else if(palette.width!=source.width)palette.Reinitialize(source.width,1,TextureFormat.RGBA32,false);
                    palette.name="Épicéas en hiver";
                    palette.filterMode=FilterMode.Point;
                    palette.wrapMode=TextureWrapMode.Clamp;
                    palette.SetPixels(source.GetPixels());
                    palette.SetPixel((int)Fir,0,new Color32(22,99,81,255));
                    palette.SetPixel((int)DarkTeal,0,new Color32(21,67,65,255));
                    palette.Apply(false);
                    if(create)AssetDatabase.CreateAsset(palette,path);
                    else EditorUtility.SetDirty(palette);
                    sprucePaint=MaterialAsset("Vernis des Épicéas","FFFFFF");
                    sprucePaint.mainTexture=palette;
                    sprucePaint.enableInstancing=true;
                    EditorUtility.SetDirty(sprucePaint);
                }
                part.GetComponent<MeshRenderer>().sharedMaterial=sprucePaint;
                return part;
            }

            // Version ajourée réservée au passage d'un visiteur sous le treuil.
            // Le matériau du portique accepte une teinte par sous-maillage.
            void SpruceWindow(int slot,Transform item,LiftMesh m)
            {
                var ids=new Dictionary<int,int>();
                var parts=new List<List<int>>();
                var materials=new List<Material>();
                var shader=Shader.Find("Snowlift/Portique ajouré");
                for(int i=0;i<m.Triangles.Count;i+=3)
                {
                    int color=FloorToInt(m.UV[m.Triangles[i]].x*LiftMesh.Colors.Length);
                    if(!ids.TryGetValue(color,out var index))
                    {
                        index=parts.Count;
                        ids.Add(color,index);
                        parts.Add(new List<int>());
                        var paint=MaterialAsset("Poulie en suivi "+color,LiftMesh.Colors[color]);
                        paint.shader=shader;
                        paint.renderQueue=2990;
                        EditorUtility.SetDirty(paint);
                        materials.Add(paint);
                    }
                    var triangles=parts[index];
                    for(int j=0;j<3;j++)triangles.Add(m.Triangles[i+j]);
                }
                Surface(item,"Dégagement de la prise",m.Vertices,parts.ToArray(),materials.ToArray());
                spruceOpaque[slot]=item.GetComponent<MeshRenderer>();
                spruceWindows[slot]=item.GetChild(item.childCount-1).GetComponent<MeshRenderer>();
                spruceWindows[slot].shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                spruceWindows[slot].enabled=false;
            }

            void Spruce(Transform parent)
            {
                // Seules les pièces sont enregistrées au chantier. Le contrôleur
                // reste accessible avant l'achat et lors d'une reprise de saison.
                var site=Group("Téléski des Épicéas",parent);
                var view=site.gameObject.AddComponent<SpruceView>();
                var lights=new GameObject[6];
                var places=new GameObject[S.Seats];
                var wheels=new Transform[2];
                var rollers=new Transform[4*SpruceSupports.Length];
                SpruceGround(site,lights,places);
                SpruceLodge(site);
                GameObject award=SpruceAward(site);
                SpruceTerminals(site,wheels);
                SprucePylons(site,rollers);
                SpruceLine(site);
                view.Set(wheels,rollers,SpruceFleet(site),lights,places,award,spruceOpaque,spruceWindows);
                EditorUtility.SetDirty(view);
            }

            void SpruceLine(Transform site)
            {
                var line=Group("Ligne des Épicéas",site);
                var points=new List<Vector3>();
                points.Add(S.CablePoint(S.X,S.Low));
                for(int end=0;end<2;end++)
                {
                    int sign=end==0?1:-1;
                    float x=end==0?S.X:S.X+2*S.Radius;
                    for(int i=0;i<SpruceSupports.Length;i++)
                        points.Add(S.CablePoint(x,SpruceSupports[sign==1?i:SpruceSupports.Length-i-1]));
                    if(end==1)
                    {
                        points.Add(S.CablePoint(x,S.Low));
                        var rope=new LiftMesh();
                        rope.Tube(SpruceCable,Grip,points.ToArray());
                        SprucePart(line,"Câble tracteur",rope);
                        points.Clear();
                    }
                    var center=S.HubPoint(end==0);
                    for(int i=0;i<=24;i++)
                    {
                        float a=PI*i/24;
                        points.Add(center+sign*S.Radius*new Vector3(-Cos(a),0,Sin(a)));
                    }
                }
                var turn=new LiftMesh();
                turn.Tube(SpruceCable,Grip,points.ToArray());
                SpruceWindow(1,SprucePart(line,"Gorge du treuil",turn),turn);
                Register(line,Facility.SpruceTow,1,Motion.Lift,.63f,.83f,direction:Vector3.down*.68f);
            }

            static LiftMesh SpruceWheel()
            {
                var m=new LiftMesh();
                // Deux joues séparées par une gorge caoutchouc. Le repère en
                // ivoire tourne avec le voile et signale la marche à distance.
                float r=S.Radius-SpruceCable;
                m.Rim(0,r,.122f,.092f,Tyre);
                m.Rim(.079f,r+.012f,.149f,.077f,Gold);
                m.Rim(-.079f,r+.012f,.149f,.077f,Amber);
                m.Rim(.013f,r-.108f,.061f,.151f,Orange);
                m.Rim(.078f,.989f,.033f,.05f,Amber);
                for(int i=0;i<6;i++)
                {
                    int k=m.Vertices.Count;
                    m.Round(.644f,.019f,0,.933f,.131f,.153f,Gold,.036f);
                    m.Box(.705f,.089f,0,.71f,.021f,.06f,Amber);
                    m.Round(1.043f,.088f,0,.172f,.064f,.173f,Gold);
                    if(i==0)m.Round(1.143f,.123f,0,.151f,.023f,.199f,Cream,.012f);
                    var turn=Quaternion.Euler(0,60*i,0);
                    for(int j=k;j<m.Vertices.Count;j++)m.Vertices[j]=turn*m.Vertices[j];
                }
                m.Rod(Vector3.down*.181f,Vector3.up*.163f,.292f,Gold,16);
                m.Rod(Vector3.up*.152f,Vector3.up*.185f,.249f,Navy,16);
                return m;
            }

            void SpruceTerminals(Transform site,Transform[] wheels)
            {
                var wheel=SpruceWheel();
                for(int i=0;i<2;i++)
                {
                    var terminal=Group(i==0?"Motrice des Épicéas":"Renvoi des Épicéas",site);
                    terminal.position=S.HubPoint(i==1)-Vector3.up*S.Height;
                    float h=S.Height;
                    var m=new LiftMesh();
                    m.Round(0,.026f,0,.865f,.437f,.956f,Slush,.126f);
                    m.Round(0,.234f,0,.82f,.108f,.866f,Ice,.085f);
                    m.Round(0,.303f,0,.634f,.106f,.697f,Grip,.066f);
                    m.Rod(Vector3.up*.35f,Vector3.up*(h-.32f),.276f,Fir,10,.175f);
                    m.Rod(Vector3.up*.335f,Vector3.up*1.14f,.303f,Gold,10,.285f);
                    m.Rod(Vector3.up*.887f,Vector3.up*1.03f,.295f,DarkTeal,10);
                    m.Rod(Vector3.up*1.128f,Vector3.up*1.207f,.286f,Cream,10,.264f);
                    m.Rod(Vector3.up*(h-.71f),Vector3.up*(h-.23f),.222f,Navy,10,.368f);
                    m.Rod(Vector3.up*(h-.295f),Vector3.up*(h+.263f),.167f,Metal,12);
                    for(int side=-1;side<=1;side+=2)
                    {
                        m.Rod(new Vector3(0,h-1.11f,0),new Vector3(side*.577f,h-.397f,0),.062f,Timber,6);
                        m.Round(side*.31f,h-.386f,0,.686f,.12f,.164f,Navy,.036f);
                    }
                    var foot=SprucePart(terminal,"Arbre et palier",m);
                    Register(foot,Facility.SpruceTow,1,Motion.Raise,.22f+i*.095f,.53f+i*.063f);
                    var unit=Group(i==0?"Treuil aval":"Treuil amont",terminal);
                    unit.localPosition=Vector3.up*h;
                    wheels[i]=i==0?SprucePart(unit,"Poulie à six rayons",wheel):
                        Object.Instantiate(wheels[0],unit,false);
                    wheels[i].name="Poulie à six rayons";
                    m=new LiftMesh();
                    m.Rod(Vector3.up*.21f,Vector3.up*.304f,.225f,Silver,12);
                    if(i==0)
                    {
                        m.Round(0,.384f,0,.69f,.204f,.895f,DarkTeal,.122f,3);
                        m.Round(0,.493f,0,.704f,.074f,.908f,Gold,.109f,2);
                        m.Round(0,.574f,0,.718f,.142f,.903f,Fir,.124f,3);
                        for(int j=0;j<4;j++)m.Round(0,.65f,.06f-j*.099f,.362f,.041f,.052f,DarkTeal,.02f);
                        Drift(m,.02f,.63f,.298f,.273f,.074f,.133f);
                    }
                    else
                    {
                        m.Rod(Vector3.up*.276f,Vector3.up*.42f,.276f,Fir,12,.226f);
                        m.Rod(Vector3.up*.42f,Vector3.up*.477f,.214f,Snow,12,.18f);
                    }
                    SprucePart(unit,"Capot du palier",m);
                    Register(unit,Facility.SpruceTow,1,Motion.Settle,.49f+i*.042f,.72f+i*.03f);
                }
                SpruceWindow(0,wheels[0],wheel);
            }

            static LiftMesh SpruceRoller()
            {
                var m=new LiftMesh();
                m.Rod(Vector3.left*.054f,Vector3.right*.054f,SpruceView.RollerRadius,Tyre,12);
                m.Rod(Vector3.left*.06f,Vector3.right*.06f,.096f,Gold,10);
                m.Rod(Vector3.left*.068f,Vector3.right*.068f,.048f,Navy,8);
                m.Box(0,.072f,0,.126f,.042f,.041f,Cream);
                return m;
            }

            void SprucePylons(Transform site,Transform[] rollers)
            {
                for(int j=0;j<SpruceSupports.Length;j++)
                {
                    var tower=Group("Pylône des Épicéas "+(j+1),site);
                    float z=SpruceSupports[j],h=S.Height;
                    tower.position=Ground(S.Hub,z);
                    var m=new LiftMesh();
                    m.Round(0,-.041f,0,.679f,.722f,.806f,Slush,.083f);
                    m.Round(0,.29f,0,.68f,.098f,.815f,Ice,.059f);
                    m.Rod(Vector3.up*.323f,Vector3.up*(h+.064f),.178f,Larch,8,.117f);
                    m.Rod(Vector3.up*.34f,Vector3.up*1.038f,.239f,Fir,10,.218f);
                    m.Rod(Vector3.up*.821f,Vector3.up*.937f,.229f,Gold,10);
                    m.Rod(Vector3.up*(h-.85f),Vector3.up*(h-.66f),.186f,DarkTeal,8);
                    m.Round(0,h+.075f,0,1.971f,.181f,.203f,Fir,.065f);
                    m.Round(0,h+.182f,0,1.856f,.082f,.203f,Snow,.062f);
                    for(int side=0;side<2;side++)
                    {
                        int sign=side==0?-1:1;
                        float x=S.Hub+sign*S.Radius;
                        var shoulder=new Vector3(sign*.953f,h+.038f,0);
                        m.Rod(Vector3.up*(h-.72f),shoulder,.072f,Timber,6);
                        m.Round(shoulder.x,h+.057f,0,.157f,.193f,.222f,Gold);
                        Vector3 last=default;
                        for(int k=0;k<2;k++)
                        {
                            var v=S.CablePoint(x,z+(k==0?-.21f:.21f));
                            var slope=(S.CablePoint(x,v.z+.05f)-S.CablePoint(x,v.z-.05f)).normalized;
                            var p=v-tower.position-new Vector3(0,slope.z,-slope.y)*
                                (SpruceView.RollerRadius+SpruceCable);
                            var axle=p-Vector3.right*(sign*.299f);
                            m.Rod(p,axle,.039f,Metal,6);
                            m.Rod(shoulder,axle,.046f,Navy,6);
                            if(k>0)m.Rod(last,axle,.062f,Navy);
                            last=axle;
                            int id=4*j+k*2+side;
                            rollers[id]=id==0?SprucePart(tower,"Galet",SpruceRoller()):
                                Object.Instantiate(rollers[0],tower,false);
                            rollers[id].localPosition=p;
                            rollers[id].name="Galet "+(id+1);
                        }
                    }
                    SprucePart(tower,"Fût et balanciers",m);
                    Register(tower,Facility.SpruceTow,1,Motion.Raise,.29f+j*.059f,.52f+j*.059f);
                }
            }

            SpruceView.Bar[] SpruceFleet(Transform site)
            {
                var rack=Group("Perches à enrouleur",site);
                var fleet=new SpruceView.Bar[S.Bars];
                var m=new LiftMesh();
                m.Round(-.038f,.013f,0,.159f,.104f,.218f,Navy,.036f);
                m.Box(-.084f,.075f,0,.101f,.045f,.149f,Gold);
                m.Tube(.038f,Grip,Vector3.zero,new Vector3(-.163f,0,0),
                    new Vector3(-.182f,-.071f,0),new Vector3(-.185f,-.303f,0),SpruceView.Reel);
                m.Offset=SpruceView.Reel;
                m.Rod(Vector3.left*.071f,Vector3.right*.071f,.114f,Fir,10);
                m.Rod(Vector3.left*.076f,Vector3.right*.076f,.079f,Gold,10);
                m.Rod(Vector3.left*.084f,Vector3.right*.084f,.033f,Navy);
                var jaw=SprucePart(rack,"Pince et enrouleur",m);

                m=new LiftMesh();
                m.Rod(Vector3.zero,Vector3.up,.023f,Metal,7);
                m.Rod(Vector3.up*.031f,Vector3.up*.107f,.035f,Navy,8);
                m.Rod(Vector3.up*.101f,Vector3.up*.287f,.034f,Gold,8);
                m.Rod(Vector3.up*.282f,Vector3.up*.324f,.038f,Orange,8);
                m.Rod(Vector3.up*.732f,Vector3.up*.96f,.027f,Grip,7);
                var shaft=SprucePart(rack,"Perche télescopique",m);

                m=new LiftMesh();
                m.Rod(Vector3.up*.083f,Vector3.down*.073f,.041f,Grip,8);
                m.Rod(Vector3.up*.066f,Vector3.up*.091f,.046f,Gold,8);
                m.Tube(.026f,Navy,Vector3.down*.054f,new Vector3(-.027f,-.105f,.034f),
                    new Vector3(-.135f,-.141f,.051f),new Vector3(-.224f,-.153f,.01f),
                    new Vector3(-.238f,-.196f,-.083f),new Vector3(-.238f,-.297f,-.242f),SpruceView.Hook);
                var hook=SprucePart(rack,"Crosse",m);
                m=new LiftMesh();
                m.Rod(Vector3.down*.063f,Vector3.down*.022f,.086f,Orange,12,.154f);
                m.Rod(Vector3.down*.022f,Vector3.up*.014f,.157f,Gold,14);
                m.Rod(Vector3.up*.014f,Vector3.up*.026f,.153f,DarkTeal,14,.126f);
                m.Rod(Vector3.down*.076f,Vector3.up*.055f,.044f,Navy,8);
                var disc=SprucePart(rack,"Rondelle",m);
                for(int i=0;i<fleet.Length;i++)
                {
                    Transform Copy(Transform item)
                    {
                        if(i==0)return item;
                        var copy=Object.Instantiate(item,rack,false);
                        copy.name=item.name+" "+(i+1);
                        return copy;
                    }
                    fleet[i]=new SpruceView.Bar{jaw=Copy(jaw),shaft=Copy(shaft),hook=Copy(hook),disc=Copy(disc)};
                }
                Register(rack,Facility.SpruceTow,1,Motion.Lift,.79f,.965f,direction:Vector3.up*.69f);
                return fleet;
            }
        }
    }
}
#endif
