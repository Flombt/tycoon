#if UNITY_EDITOR
using UnityEngine;
using static Snowlift.Enamel;
using static Snowlift.DomainLayout;
using Motion = Snowlift.SiteWorks.Motion;

namespace Snowlift
{
    public static partial class EntranceSceneBuilder
    {
        sealed partial class Site
        {
            // Les modules du poste sont en mètres au-dessus du replat commun.
            // La barrière de la piste reste sous le contrôle du tracé lui-même.
            void PatrolHouse(Transform parent)
            {
                var hut=Group("Poste des pisteurs",parent);
                var deck=Group("Terrasse",hut);
                var walls=Group("Refuge",hut);
                var roof=Group("Toiture",hut);
                var tools=Group("Matériel et radio",hut);
                var m=new LiftMesh();
                m.Round(0,.075f,-.21f,4.52f,.245f,3.8f,Chestnut,.22f,4);
                for(int i=0;i<5;i++)
                    m.Round(0,.196f,-2.02f+.215f*i,4.48f,.086f,.202f,i%2==0?Larch:Timber,.045f);
                m.Round(-.86f,.095f,-2.245f,1.76f,.154f,.38f,Timber,.065f);
                for(int i=0;i<2;i++)
                    m.Round(-.86f,.176f,-2.16f-i*.17f,1.71f,.046f,.16f,Plank);
                Drift(m,-2.24f,.025f,-.83f,.47f,.31f,1.17f,0,.2f);
                Drift(m,2.1f,.036f,.38f,.63f,.38f,1.43f,0,1.42f,Powder);
                GalleryMesh(deck,"Bois et congères",m);
                m=new LiftMesh();
                m.Round(0,1.32f,0,3.93f,2.34f,2.66f,Chestnut,.18f);
                for(int i=0;i<11;i++)
                    m.Round(0,.323f+i*.203f,0,4,.189f,2.721f,i%3==0?Timber:Larch,.08f);
                foreach(int s in new[]{-1,1})
                {
                    m.Box(1.812f*s,1.38f,-1.34f,.204f,2.423f,.164f,Chestnut);
                    m.Round(1.812f*s,.48f,-1.355f,.292f,.51f,.22f,Navy);
                    m.Box(2*s,1.57f,0,.083f,1.206f,1.64f,Navy);
                    for(int i=0;i<3;i++)
                        m.Box(2.05f*s,1.62f,(i-1)*.52f,.041f,1.02f,.473f,i==0?Lamp:Pane);
                    m.Box(2.06f*s,.93f,0,.187f,.12f,1.78f,Plank);
                }
                m.Box(-.812f,1.288f,-1.383f,1.283f,2.14f,.133f,Navy);
                m.Box(-.812f,1.268f,-1.459f,1.11f,2.035f,.09f,Berry);
                m.Round(-.81f,1.63f,-1.517f,.82f,.965f,.06f,Pane,.043f);
                m.Box(-.812f,1.679f,-1.56f,.71f,.742f,.048f,Glint);
                m.Box(-.455f,1,-1.554f,.069f,.25f,.082f,Gold);
                m.Box(.792f,1.562f,-1.375f,1.515f,1.363f,.119f,Navy);
                for(int i=0;i<3;i++)
                    m.Box(.328f+i*.464f,1.568f,-1.44f,.421f,1.142f,.061f,i==2?Cream:Lamp);
                m.Round(.78f,.87f,-1.468f,1.722f,.117f,.334f,Timber);
                m.Round(.78f,.973f,-1.575f,1.64f,.114f,.127f,Powder,.043f);
                m.Round(0,2.398f,0,4.27f,.204f,3.08f,Chestnut);
                GalleryMesh(walls,"Façade et lucarnes",m);

                // Toit de tôle laquée, neige retenue par les nervures.
                m=new LiftMesh();
                for(int side=-1;side<=1;side+=2)
                {
                    m.Face(new Vector3(-2,2.42f,side*1.35f),new Vector3(2,2.42f,side*1.35f),
                        new Vector3(0,3.18f,side*1.35f),Vector3.forward*side,Larch);
                    void Layer(float w,float y,float h,float z,float d,Enamel tint)
                    {
                        int start=m.Vertices.Count;
                        m.Round(0,0,0,w,h,d,tint,.065f,3);
                        var tilt=Quaternion.Euler(0,0,-side*19);
                        var top=new Vector3(0,3.24f,z);
                        for(int i=start;i<m.Vertices.Count;i++)
                            m.Vertices[i]=top+tilt*(new Vector3(1.196f*side,y,0)+m.Vertices[i]);
                    }
                    Layer(2.54f,0,.24f,-.21f,3.95f,Chestnut);
                    Layer(2.55f,.15f,.16f,-.22f,3.96f,Berry);
                    for(int i=0;i<5;i++)Layer(2.41f,.252f,.063f,-1.856f+i*.81f,.068f,Red);
                    Layer(2.35f,.32f,.187f,-.13f,3.57f,Ice);
                    Layer(2.24f,.43f,.19f,-.16f,3.53f,Powder);
                    Drift(m,side*1.36f,3.268f,-.65f,.83f,.15f,1.29f,-side*.344f,side*.8f,Powder);
                }
                m.Round(0,3.664f,-.21f,.54f,.18f,4.025f,Berry,.11f,3);
                m.Round(0,2.553f,-2.14f,3.18f,.61f,.171f,Navy,.094f,3);
                m.Box(0,2.242f,-2.175f,2.83f,.066f,.14f,PolarBlue);
                GalleryMesh(roof,"Pignons et faîtage",m);
                Sign(roof,"PISTEURS",new Vector3(0,2.586f,-2.283f),.475f,Color.white);
                roof.Find("PISTEURS").localRotation=Quaternion.Euler(20,0,0);
                // Insigne de secours, paire de patrouille et mât radio.
                m=new LiftMesh();
                var front=new Vector3(0,.728f,-.686f);
                var center=new Vector3(-.14f,4.04f,-2.14f);
                m.Rod(center-Vector3.up*.71f,center,.067f,Navy);
                m.Rod(center-front*.129f,center,.761f,Navy,16);
                m.Rod(center,center+front*.076f,.703f,Cream,16);
                m.Rod(center+front*.076f,center+front*.117f,.634f,LakeBlue,16);
                var logo=Quaternion.Euler(46.7f,0,0);
                int mark=m.Vertices.Count;
                m.Box(0,0,0,.931f,.276f,.07f,Powder);
                m.Box(0,0,-.013f,.276f,.93f,.07f,Powder);
                for(int i=mark;i<m.Vertices.Count;i++)
                    m.Vertices[i]=center+front*.14f+logo*m.Vertices[i];
                var baseAerial=new Vector3(1.34f,3.23f,.69f);
                m.Rod(baseAerial-Vector3.up*.65f,baseAerial+Vector3.up*1.83f,.04f,Metal,8);
                for(int i=0;i<2;i++)
                {
                    var p=baseAerial+Vector3.up*(1.15f+.31f*i);
                    m.Rod(p-Vector3.right*.39f,p+Vector3.right*.39f,.031f,Navy,8);
                }
                m.Rod(baseAerial+Vector3.up*1.72f,baseAerial+Vector3.up*1.87f,.067f,Red,8);
                for(int i=0;i<2;i++)
                {
                    float x=1.603f+.242f*i;
                    Vector3 a=new Vector3(x,.23f,-1.995f),b=a+new Vector3(-.21f,1.93f,.342f);
                    m.Rod(a,b,.092f,i==0?PolarBlue:LakeBlue,7);
                    m.Rod(b,b+new Vector3(-.025f,.145f,-.112f),.092f,Gold,7);
                    m.Round(x-.09f,1.02f,-1.91f,.156f,.24f,.122f,Navy);
                }
                GalleryMesh(tools,"Secours et skis",m);
                hut.position=Ground(PatrolX,PatrolZ);
                hut.localRotation=Quaternion.Euler(0,7,0);
                Register(deck,Facility.Pisteurs,1,Motion.Raise,.16f,.48f);
                Register(walls,Facility.Pisteurs,1,Motion.Raise,.31f,.70f);
                Register(roof,Facility.Pisteurs,1,Motion.Lift,.54f,.85f,direction:Vector3.up*.71f);
                Register(tools,Facility.Pisteurs,1,Motion.Settle,.73f,1);
            }
        }
    }
}
#endif
