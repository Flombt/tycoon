#if UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
using static Snowlift.DomainLayout;
using static Snowlift.Enamel;
using Motion = Snowlift.SiteWorks.Motion;

namespace Snowlift
{
    public static partial class EntranceSceneBuilder
    {
        sealed partial class Site
        {
            void SpruceLodge(Transform site)
            {
                var hut=Group("Cabane des Épicéas",site);
                var deck=Group("Perron des Épicéas",hut);
                var room=Group("Loge des Épicéas",hut);
                var roof=Group("Toiture des Épicéas",hut);
                var m=new LiftMesh();
                m.Round(0,.01f,-.161f,2.13f,.365f,2.01f,Chestnut,.094f,2);
                for(int j=0;j<3;j++)
                    m.Round(0,.195f,-.769f-.177f*j,2.08f,.062f,.165f,j%2==0?Larch:Plank,.023f);
                m.Round(-.567f,-.047f,-1.301f,.942f,.298f,.351f,Timber,.056f);
                m.Round(-.57f,.113f,-1.314f,.944f,.055f,.321f,Plank);
                Drift(m,.965f,-.099f,-.785f,.364f,.363f,.512f,0,1.52f);
                Drift(m,-.967f,-.058f,.251f,.362f,.317f,.64f,0,.98f);
                SprucePart(deck,"Madriers et marche",m);

                m=new LiftMesh();
                m.Round(0,1.06f,0,1.946f,1.758f,1.573f,DarkTeal,.103f);
                for(int j=0;j<8;j++)
                    m.Round(0,.319f+j*.212f,0,1.979f,.196f,1.61f,Fir,.043f);
                for(int s=-1;s<=1;s+=2)
                {
                    m.Box(.924f*s,1.065f,-.785f,.118f,1.738f,.158f,Chestnut);
                    m.Box(.924f*s,1.109f,-.849f,.098f,1.542f,.053f,Timber);
                    m.Box(.99f*s,1.219f,0,.088f,.921f,1.115f,Navy);
                    for(int j=0;j<2;j++)
                        m.Box(1.043f*s,1.229f,j*.51f-.255f,.027f,.788f,.446f,j==0?Lamp:Pane);
                    m.Round(1.029f*s,.766f,0,.144f,.087f,1.21f,Plank);
                    m.Round(1.04f*s,1.728f,0,.132f,.096f,1.22f,Gold);
                    m.Rod(new Vector3(.912f*s,1.488f,-.849f),new Vector3(1.024f*s,1.927f,-1.138f),.055f,Larch);
                }
                m.Box(-.515f,1.007f,-.832f,.663f,1.624f,.094f,Chestnut);
                m.Box(-.513f,1.023f,-.899f,.565f,1.558f,.067f,Larch);
                m.Box(-.513f,1.324f,-.941f,.443f,.816f,.055f,Navy);
                m.Box(-.513f,1.331f,-.974f,.362f,.718f,.017f,Glint);
                m.Round(-.332f,.832f,-.95f,.068f,.191f,.082f,Gold);
                m.Box(.368f,1.24f,-.848f,.959f,.994f,.121f,Chestnut);
                m.Box(.368f,1.239f,-.917f,.873f,.923f,.039f,Navy);
                for(int j=0;j<2;j++)
                {
                    float x=.163f+j*.418f;
                    m.Box(x,1.218f,-.941f,.373f,.778f,.042f,j==0?Lamp:Cream);
                    m.Box(x,1.622f,-.963f,.37f,.066f,.024f,Gold);
                    m.Box(x,.739f,-.906f,.084f,.226f,.239f,Chestnut);
                }
                m.Round(.368f,.812f,-.959f,1.017f,.094f,.34f,Timber,.038f);
                m.Round(.368f,.868f,-1.047f,.967f,.058f,.167f,Plank);
                m.Round(0,1.883f,0,2.14f,.192f,1.786f,Chestnut,.073f);
                SprucePart(room,"Guichet du perchman",m);

                // Deux pans peu profonds. Les rives laquées restent visibles là
                // où la neige est retenue par les nervures et le petit conduit.
                m=new LiftMesh();
                for(int s=-1;s<=1;s+=2)
                {
                    m.Face(new Vector3(-1,1.93f,.799f*s),new Vector3(1,1.93f,.799f*s),
                        new Vector3(0,2.369f,.799f*s),Vector3.forward*s,Timber);
                    var tilt=Quaternion.Euler(0,0,-s*19f);
                    void Layer(float x,float y,float z,float w,float h,float d,Enamel c)
                    {
                        int start=m.Vertices.Count;
                        m.Round(s*x,y,z,w,h,d,c,.057f,2);
                        for(int i=start;i<m.Vertices.Count;i++)
                            m.Vertices[i]=Vector3.up*2.35f+tilt*m.Vertices[i];
                    }
                    Layer(.629f,0,-.116f,1.376f,.177f,2.267f,Chestnut);
                    Layer(.627f,.104f,-.12f,1.392f,.082f,2.279f,Gold);
                    Layer(.622f,.183f,-.122f,1.376f,.134f,2.296f,Fir);
                    for(int k=0;k<4;k++)Layer(.628f,.262f,-1.134f+.672f*k,1.33f,.049f,.052f,DarkTeal);
                    Layer(.637f,.296f,-.064f,1.187f,.105f,1.89f,Ice);
                    Layer(.623f,.369f,-.055f,1.172f,.121f,1.873f,Snow);
                    Drift(m,.673f*s,2.561f,.169f,.502f,.137f,.695f,-s*.345f,1.072f*s,Powder);
                }
                m.Round(0,2.718f,-.112f,.208f,.112f,2.228f,Fir,.046f,2);
                m.Round(.706f,2.683f,.47f,.261f,.633f,.277f,Navy);
                m.Round(.706f,3.012f,.47f,.354f,.085f,.351f,Metal);
                m.Round(.706f,3.079f,.47f,.312f,.075f,.32f,Powder);
                m.Round(0,2.136f,-1.247f,1.89f,.42f,.126f,DarkTeal,.051f,2);
                m.Box(0,1.934f,-1.274f,1.682f,.061f,.09f,Gold);
                SprucePart(roof,"Couverture nervurée",m);
                Sign(roof,"ÉPICÉAS",new Vector3(0,2.155f,-1.388f),.371f,Color.white);
                roof.Find("ÉPICÉAS").localRotation=Quaternion.Euler(22,0,0);
                hut.position=Ground(37.32f,12.62f);
                hut.localRotation=Quaternion.Euler(0,-8,0);
                Register(deck,Facility.SpruceTow,1,Motion.Raise,.18f,.39f);
                Register(room,Facility.SpruceTow,1,Motion.Raise,.34f,.65f);
                Register(roof,Facility.SpruceTow,1,Motion.Lift,.577f,.814f,direction:Vector3.up*.714f);
            }

            // Panneau plein, découpé en pointe et incliné vers la caméra.
            static void SpruceArrow(LiftMesh m,Vector3 c,int sign,float length,float h,Enamel paint)
            {
                var normal=Vector3.back;
                var a=c-Vector3.right*(sign*length*.5f);
                var b=c+Vector3.right*(sign*(length*.5f-.262f));
                var tip=c+Vector3.right*(sign*length*.5f);
                var v=Vector3.up*(h*.5f);
                var face=Vector3.back*.083f;
                var vertices=new[]{a-v,b-v,tip,b+v,a+v};
                for(int i=0;i<5;i++)
                {
                    var p=vertices[i];var q=vertices[(i+1)%5];
                    m.Face(c+face,p+face,q+face,normal,paint);
                    m.Face(c-face,p-face,q-face,-normal,Chestnut);
                    m.Quad(p-face,q-face,q+face,p+face,p+q-c*2,Timber);
                }
                var head=tip+normal*.092f-Vector3.right*(sign*.159f);
                for(int s=-1;s<=1;s+=2)
                    m.Rod(head,head+new Vector3(-sign*.134f,s*.109f,0),.035f,Cream,6);
            }

            void SpruceSigns(Transform site,GameObject[] lights)
            {
                var fork=Group("Bifurcation après la Bleue",site);
                var m=new LiftMesh();
                m.Round(0,.734f,0,.149f,1.87f,.161f,Chestnut);
                m.Round(0,1.682f,0,.212f,.077f,.216f,Snow);
                m.Round(0,.273f,0,.18f,.26f,.198f,Fir);
                SprucePart(fork,"Poteau de la bifurcation",m);
                var arrows=Group("Deux destinations",fork);
                m=new LiftMesh();
                SpruceArrow(m,new Vector3(.279f,.26f,0),1,1.531f,.435f,Fir);
                SpruceArrow(m,new Vector3(-.263f,-.201f,0),-1,1.284f,.381f,Gold);
                // Un épicéa en deux étages et le P du retour parking.
                for(int i=0;i<2;i++)
                {
                    float w=.146f-i*.039f,y=.128f+i*.108f;
                    m.Face(new Vector3(.139f-w,y,-.091f),new Vector3(.139f+w,y,-.091f),
                        new Vector3(.139f,y+.191f,-.091f),Vector3.back,Cream);
                }
                m.Box(.368f,.25f,-.094f,.039f,.257f,.018f,Cream);
                m.Box(.449f,.25f,-.094f,.039f,.257f,.018f,Cream);
                m.Round(.18f,.489f,0,1.171f,.065f,.144f,Snow,.027f);
                SprucePart(arrows,"Flèches sapin et miel",m);
                Sign(arrows,"P",new Vector3(-.205f,-.202f,-.101f),.306f,new Color(.047f,.156f,.235f));
                arrows.localPosition=new Vector3(0,1.076f,-.165f);
                arrows.localRotation=Quaternion.Euler(22,0,0);
                SpruceLamp(fork,new Vector3(-.496f,1.389f,-.251f),lights,0);
                fork.position=Ground(SpruceWay.ForkX,SpruceWay.ForkZ);
                fork.localRotation=Quaternion.Euler(0,-9,0);
                Register(fork,Facility.SpruceTow,1,Motion.Raise,.24f,.493f);

                var start=Group("Prise des Épicéas",site);
                m=new LiftMesh();
                m.Rod(Vector3.down*.184f,Vector3.up*1.178f,.087f,Timber,8);
                m.Rod(Vector3.up*.035f,Vector3.up*.369f,.119f,Fir,8);
                m.Rod(Vector3.up*.282f,Vector3.up*.354f,.123f,Gold,8);
                m.Round(0,1.405f,0,.615f,.098f,.325f,DarkTeal,.046f);
                m.Round(0,1.468f,0,.609f,.089f,.321f,Snow,.045f);
                SprucePart(start,"Feu de départ",m);
                SpruceLamp(start,new Vector3(0,1.103f,-.113f),lights,3);
                start.position=Ground(32.839f,16.72f);
                start.localRotation=Quaternion.Euler(0,-12,0);
                Register(start,Facility.SpruceTow,1,Motion.Raise,.623f,.879f);

                var end=Group("Départ vers la Bleue",site);
                m=new LiftMesh();
                m.Rod(Vector3.down*.219f,Vector3.up*1.347f,.088f,Timber,8);
                m.Rod(Vector3.up*.07f,Vector3.up*.385f,.109f,LakeBlue,8);
                SprucePart(end,"Poteau du renvoi",m);
                var blue=Group("Retour par la Bleue",end);
                m=new LiftMesh();
                SpruceArrow(m,Vector3.zero,-1,1.728f,.506f,LakeBlue);
                m.Round(.107f,.278f,0,1.419f,.084f,.168f,Powder);
                SprucePart(blue,"Flèche de la Bleue",m);
                Sign(blue,"BLEUE",new Vector3(.167f,.014f,-.097f),.306f,Color.white);
                blue.localPosition=new Vector3(0,1.219f,-.138f);
                blue.localRotation=Quaternion.Euler(24,0,0);
                end.position=Ground(32.136f,59.159f);
                end.localRotation=Quaternion.Euler(0,-5,0);
                Register(end,Facility.SpruceTow,1,Motion.Settle,.681f,.942f);
            }

            void SpruceLamp(Transform parent,Vector3 anchor,GameObject[] lamps,int first)
            {
                var root=Group(first==0?"Signal au choix":"Signal à la prise",parent);
                root.localPosition=anchor;
                root.localRotation=Quaternion.Euler(31,0,0);
                var m=new LiftMesh();
                m.Rod(Vector3.forward*.085f,Vector3.back*.017f,.261f,DarkTeal,16);
                m.Rod(Vector3.back*.013f,Vector3.back*.042f,.223f,Cream,16);
                SprucePart(root,"Monture du feu",m);
                for(int i=0;i<3;i++)
                {
                    m=new LiftMesh();
                    m.Rod(Vector3.back*.039f,Vector3.back*.067f,.192f,i==0?Berry:i==1?Gold:Green,16);
                    if(i==0)m.Round(0,0,-.077f,.259f,.064f,.021f,Powder,.009f);
                    if(i==1)
                    {
                        for(int s=-1;s<=1;s+=2)
                        {
                            var p=new Vector3(.048f*s,0,-.079f);
                            m.Tube(.023f,Navy,p+new Vector3(-.044f,-.11f,0),p+new Vector3(.028f,.086f,0),
                                p+new Vector3(.059f,.106f,0));
                        }
                    }
                    if(i==2)
                        m.Tube(.034f,Navy,new Vector3(-.117f,.005f,-.079f),
                            new Vector3(-.03f,-.094f,-.079f),new Vector3(.117f,.103f,-.079f));
                    lamps[first+i]=SprucePart(root,new[]{"Fermé","Attente","Ouvert"}[i],m).gameObject;
                    lamps[first+i].SetActive(i==0);
                }
            }

            GameObject SpruceAward(Transform site)
            {
                var basePoint=Group("Jalon des dix tours",site);
                var m=new LiftMesh();
                m.Round(0,.024f,0,.972f,.432f,.833f,Slush,.152f,2);
                m.Round(0,.288f,0,.907f,.148f,.787f,Ice,.118f,2);
                m.Round(0,.533f,0,.774f,.427f,.602f,Chestnut,.067f,2);
                m.Round(0,.759f,0,.88f,.116f,.714f,Fir,.057f,2);
                m.Round(0,.831f,0,.869f,.061f,.685f,Powder,.057f,2);
                Drift(m,.333f,-.071f,-.322f,.373f,.34f,.417f,0,.831f);
                SprucePart(basePoint,"Piédestal taillé",m);
                var cup=Group("Épicéa d'or",basePoint);
                m=new LiftMesh();
                m.Rod(Vector3.up*.853f,Vector3.up*.932f,.319f,Gold,10,.259f);
                m.Rod(Vector3.up*.908f,Vector3.up*1.39f,.104f,Orange,8);
                for(int j=0;j<3;j++)
                {
                    float y=1.078f+j*.291f,r=.523f-j*.108f;
                    m.Rod(Vector3.up*(y-.084f),Vector3.up*y,r*.718f,Orange,8,r);
                    m.Rod(Vector3.up*y,Vector3.up*(y+.483f),r,Gold,8,.014f);
                }
                m.Round(0,.557f,-.307f,.607f,.354f,.079f,Gold,.036f);
                m.Round(0,.557f,-.353f,.529f,.299f,.055f,DarkTeal,.023f);
                SprucePart(cup,"Trophée et cartouche",m);
                Sign(cup,"10",new Vector3(0,.572f,-.432f),.286f,Color.white);
                cup.Find("10").localRotation=Quaternion.Euler(19,0,0);
                basePoint.position=Ground(37.91f,15.7f);
                basePoint.localRotation=Quaternion.Euler(0,-11,0);
                Register(basePoint,Facility.SpruceTow,1,Motion.Raise,.699f,.966f);
                cup.gameObject.SetActive(false);
                return cup.gameObject;
            }
        }
    }
}
#endif
