#if UNITY_EDITOR
using UnityEngine;
using static UnityEngine.Mathf;
using static Snowlift.Enamel;
using static Snowlift.DomainLayout;

namespace Snowlift
{
    internal sealed partial class LiftDesign
    {
        internal readonly int Lift, Stage, Count;
        internal readonly Enamel Main, Edge, Light;
        internal readonly LiftMesh Frame = new LiftMesh();
        internal readonly LiftMesh Bar = new LiftMesh(), Pedal = new LiftMesh();
        internal readonly LiftMesh Shield = new LiftMesh();
        internal readonly LiftMesh ShieldGlass = new LiftMesh();
        internal readonly LiftMesh Windows = new LiftMesh();
        internal readonly LiftMesh DoorA = new LiftMesh(), DoorB = new LiftMesh();
        internal readonly LiftMesh GlassA = new LiftMesh(), GlassB = new LiftMesh();
        internal float DoorTravel, RackSide;
        internal float GatePitch => Lift == 2 ? .59f : SeatPitch;
        internal float Outboard => Lift == 2 ? -1 : 1;
        // Build grades are construction styles, never a source of seat counts.
        // La Crête and Les Arolles each have just three capacity purchases.
        // Identifiants des maillages des scènes existantes. Ils ne décrivent
        // plus les niveaux de jeu, ni les places payées à la caisse.
        internal int Grade => Lift == 0 ? System.Array.IndexOf(LiftBuilder.Stages, Stage) :
            Lift == 1 ? (Stage == 1 ? 3 : Stage == 2 ? 5 : 6) :
            Stage == 1 ? 4 : Stage == 2 ? 5 : 7;
        Enamel Metalwork => Grade == 0 ? Grip : Grade <= 2 ? Metal :
            Grade == 3 ? Track : Grade == 4 ? Metal : Grade == 5 ? Navy : Grade == 6 ? Silver : Cream;
        Enamel Trim => Grade == 0 ? Plank : Grade == 1 ? Larch :
            Grade == 2 ? Silver : Grade == 3 ? Light : Grade == 4 ? Silver :
            Grade == 5 ? Light : Grade == 6 ? Snow : Gold;
        static Vector3 P(float x, float y, float z) => new Vector3(x,y,z);

        internal LiftDesign(int lift, int stage)
        {
            Lift = lift; Stage = stage;
            Count = lift != 0 ? Balance.Seats(lift,stage) :
                stage >= 300 ? 6 : stage >= 200 ? 4 : stage >= 100 ? 3 : 2;
            Main = lift == 0 ? Teal : lift == 1 ? Orange : Violet;
            Edge = lift == 0 ? DarkTeal : lift == 1 ? Rust : Grape;
            Light = lift == 0 ? Aqua : lift == 1 ? Amber : Lilac;
            if (lift == 2) Gondola(); else Bench();
        }

        // Short shoe riding above the rope and a jaw on its outward side. The
        // inside of the rope remains free to bear on the bullwheel and rollers.
        internal LiftMesh Clamp()
        {
            var m = new LiftMesh();
            // The inboard flange of the level guide rolls 46 mm inside the
            // cable centre. Leave it free under the narrow sliding shoe.
            m.Round(.048f*Outboard,.088f,0,.157f,.095f,.32f,Grip,.035f);
            m.Box(.165f*Outboard,.071f,0,.31f,.092f,.155f,Metal);
            m.Rod(P(.3f*Outboard,.035f,-.09f),P(.3f*Outboard,.035f,.09f),.087f,Navy,8);
            m.Rod(P(.3f*Outboard,.035f,-.098f),P(.3f*Outboard,.035f,.098f),.042f,Gold,8);
            if (Grade > 0) m.Box(.035f*Outboard,.141f,0,.123f,.032f,.116f,Grade < 3 ? Silver : Main);
            if (Grade >= 4) m.Box(.188f*Outboard,.13f,0,.175f,.058f,.107f,Trim);
            if (Grade >= 6) m.Round(.112f*Outboard,.158f,0,.335f,.058f,.255f,Metalwork,.042f);
            return m;
        }

        void Hanger(float bridge)
        {
            // Fixed plumb hanger with a knuckle at the pitched grip. The offset
            // follows the outside of both return arcs, including the mirrored line.
            float side = .30f * Outboard;
            // Put the saddle beyond the near roof lights on the cabin.
            float mount = Lift == 2 ? .61f : -.23f;
            Frame.Tube(.061f+.002f*Grade,Grade < 2 ? Grip : Metal,P(side,Drop+.036f,0),P(side,Drop-.65f,0),
                P(side*.91f,Drop-.79f,-.03f),P(.06f*Outboard,bridge+.08f,Lift == 2 ? .49f : -.15f),P(0,bridge,mount));
            Frame.Round(0,bridge,mount,.31f,.17f,.21f,Grip,.052f);
            Frame.Box(0,bridge+.023f,Lift == 2 ? .495f : -.345f,.18f,.08f,.032f,Trim);
            if (Grade >= 2)
                Frame.Rod(P(side,Drop-.575f,0),P(side,Drop-.39f,0),.09f,Main,8);
            if (Grade >= 5)
                Frame.Rod(P(side,Drop-.385f,0),P(side,Drop-.308f,0),.093f,Trim,8);
        }

        void Bench()
        {
            float half = Count * SeatPitch * .5f;
            float outer = half + .05f;
            bool express = Stage == 400;
            bool wind = Lift == 1 && Stage >= 2;
            Enamel surround = express ? Cream : Grade == 5 ? Light : Silver;
            float bridge = Count == 6 ? 2.185f : Grade < 2 ? 1.897f : Grade == 3 ? 2.08f : 1.94f;
            Hanger(bridge);
            if (Grade <= 1) SlattedBench(half);
            else Upholstery(half, outer, surround);
            if (Count >= 4)
            {
                Frame.Tube(.045f,Metal,P(0,.354f,.272f),P(0,.532f,.27f),P(0,.556f,.222f),P(0,.556f,-.19f));
            }
            for (int sign=-1; sign<=1; sign+=2)
            {
                float x = sign*outer;
                if (Grade > 0)
                {
                    Frame.Tube(.049f,Metalwork,P(x,.332f,.287f),P(x,.64f,.287f),P(x,.697f,.246f),
                        P(x,.725f,-.218f),P(x,.685f,-.282f),P(x,.295f,-.282f));
                    Frame.Round(x,.701f,.056f,.114f,.085f,.344f,Grade == 1 ? Larch : Edge,.034f);
                }
                else Frame.Rod(P(x,.332f,.27f),P(x,.62f,-.276f),.038f,Grip,6);
                // In the six-place version two diagonal stays replace the top arch.
                if (Count == 6)
                {
                    Frame.Tube(.074f,Metalwork,P(x,.51f,-.263f),P(x,1.73f,-.263f),
                        P(x*.97f,1.9f,-.263f),P(x*.88f,2.025f,-.263f),P(x*.54f,bridge,-.244f),P(0,bridge,-.23f));
                    Frame.Tube(.067f,express?Gold:Main,P(x*.96f,1.84f,-.26f),P(x*.48f,1.94f,-.22f),P(0,bridge,-.23f));
                    Frame.Rod(P(.51f*x,2.127f,-.24f),P(.512f*x,1.93f,-.22f),.061f,Metalwork,6);
                }
                else if (Grade == 0 || Grade == 3)
                {
                    float h=Grade == 0 ? 1.53f : 1.38f;
                    Frame.Tube(Grade==0?.047f:.068f,Metalwork,P(x,.30f,-.28f),P(x,h,-.28f),
                        P(x*.93f,h+.102f,-.266f),P(x*.48f,bridge-.074f,-.23f),P(0,bridge,-.23f));
                    if (Grade == 3)
                        Frame.Rod(P(x*.71f,bridge-.312f,-.26f),P(0,bridge-.19f,-.23f),.049f,Main);
                }
                else
                {
                    Frame.Tube(Grade == 1 ? .052f : .061f,Metalwork,P(x,.33f,-.283f),P(x,bridge-.292f,-.283f),
                        P(x-sign*.04f,bridge-.158f,-.27f),P(x-sign*.14f,bridge-.047f,-.24f),
                        P(x-sign*.252f,bridge,-.23f),P(0,bridge,-.23f));
                    if (Grade == 5)
                        Frame.Tube(.05f,Light,P(x,1.35f,-.283f),P(x*.946f,1.56f,-.292f),P(x*.55f,bridge,-.237f));
                }
                Frame.Rod(P(x-sign*.08f,.86f,-.26f),P(x+sign*.09f,.86f,-.26f),.09f,Grip,8);
            }

            // Each foot support swings beneath the skis only after the yoke is closed.
            Bar.Offset = -LiftSystem.BarPivot;
            Bar.Rod(P(-outer-.06f,.84f,.645f),P(outer+.06f,.84f,.645f),.058f,Grade <= 1 ? Grip : Gold,8);
            Pedal.Rod(P(0,0,0),P(-.687f,0,0),.032f,Metal,8);
            Pedal.Rod(P(-.195f,0,0),P(-.598f,0,0),.042f,Grade<2?Grip:Edge,10);
            Pedal.Rod(P(-.639f,0,0),P(-.688f,0,0),.034f,Grade>=4?Gold:Silver,8);
            for (int i=0;i<Count;i++)
            {
                float x=(i+1-Count*.5f)*SeatPitch;
                Bar.Rod(P(x,.84f,.642f),P(x,.184f,.57f),.027f,Metal,8);
                Bar.Rod(P(x,.145f,.57f),P(x,.224f,.57f),.045f,Grip,8);
            }
            if (Grade != 0)
                for(int i=0;i<Count;i++)
                {
                    float x=LiftSystem.GateX(i,Count,SeatPitch);
                    Bar.Rod(P(x-.232f,.84f,.645f),P(x+.232f,.84f,.645f),.068f,Grade==1 ? Timber : express ? Cream : Edge,7);
                }
            for (int sign=-1; sign<=1; sign+=2)
            {
                float x = sign*(outer+.048f);
                Bar.Tube(.044f,Metal,P(x,.86f,-.26f),P(x,.82f,.516f),P(x,.84f,.64f));

            }

            if (express || wind) Fairing(outer,express);
        }

        void SlattedBench(float half)
        {
            bool reinforced = Grade == 1;
            Frame.Round(0,.31f,0,2*half+.16f,.101f,.588f,Grip,.045f);
            // Paired larch seat boards. The tops of the boards and subsequent
            // upholstery share the same 460 mm contact plane.
            for(int i=0;i<2;++i)
            {
                float x=(i-.5f)*SeatPitch;
                for(int j=0;j<3;j++)
                    Frame.Round(x,.407f,.028f+(j-1)*.201f,SeatPitch-.026f,.106f,.183f,
                        j==1 ? Larch : Plank,.023f);
                Frame.Box(x,.332f,.298f,.649f,.106f,.056f,Main);
                if (reinforced)
                {
                    Frame.Round(x,.702f,-.268f,.731f,.517f,.122f,Chestnut,.054f);
                    Frame.Round(x,.722f,-.212f,.663f,.393f,.062f,Larch,.026f);
                    Frame.Round(x,.811f,-.342f,.681f,.222f,.08f,Main,.032f);
                    Frame.Box(x,.782f,-.387f,.438f,.062f,.025f,Light);
                    Frame.Round(x,.993f,-.262f,.71f,.108f,.172f,Sand,.052f);
                }
                for(int s=-1;s<=1;s+=2)
                    Frame.Tube(.034f,Grip,P(x+s*.246f,.284f,.018f),P(x+s*.246f,.295f,-.351f),
                        P(x+s*.246f,reinforced?.96f:.847f,-.351f));
            }
            if (!reinforced)
            {
                Frame.Round(0,.604f,-.284f,2*half+.14f,.181f,.114f,Timber,.036f);
                Frame.Round(0,.829f,-.285f,2*half+.14f,.197f,.126f,Plank,.036f);
                for(int s=-1;s<=1;s+=2)
                {
                    Frame.Box(s*.4f,.832f,-.355f,.358f,.16f,.054f,Main);
                    Frame.Box(s*.4f,.837f,-.385f,.21f,.056f,.019f,Cream);
                    Frame.Box(s*.4f,.832f,-.212f,.157f,.118f,.026f,Main);
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                float x=s*(half-.066f);
                Frame.Rod(P(x,.83f,-.404f),P(x,.83f,-.231f),.048f,reinforced ? Gold : Metal,7);
            }
        }

        void Upholstery(float half, float outer, Enamel surround)
        {
            float back = Grade == 2 ? .874f : Grade == 3 ? 1.02f : Grade == 4 ? .988f :
                         Grade == 5 ? 1.059f : Grade == 6 ? 1.128f : 1.177f;
            Frame.Round(0,.294f,0,2*outer,.118f,.625f,Navy,.052f);
            Frame.Round(0,.33f,.012f,2*outer+.045f,.105f,.685f,surround,.042f);
            Frame.Round(0,(back+.328f)*.5f,-.324f,2*outer,back-.328f,.135f,Grade==7?Cream:Edge,.056f);
            Frame.Box(0,.51f,-.407f,2*half,.138f,.054f,Grade>=5?Metalwork:Main);
            if (Grade >= 5) Frame.Box(0,back-.06f,-.408f,2*half,.083f,.056f,surround);
            for (int i=0; i<Count; ++i)
            {
                float x = LiftSystem.GateX(i,Count,SeatPitch);
                var middle = Grade == 3 || Grade == 6 ? Edge : Grade==2?Light:Main;
                Frame.Round(x,LiftSystem.CushionHeight-.06f,.034f,SeatPitch-.054f,.12f,.605f,Grade==2?Light:Grade==3?Edge:Main,.058f);
                Frame.Round(x,(back+.459f)*.5f,-.244f,SeatPitch-.049f,back-.459f,.127f,middle,.059f);
                Frame.Box(x,back-.047f,-.178f,.56f,.039f,.021f,Light);
                Frame.Round(x,back-.231f,-.408f,SeatPitch-.083f,.214f,.058f,Grade==3?Edge:Grade==2?Light:Main,.025f);
                Frame.Box(x,back-.231f,-.44f,.318f,.055f,.017f,Trim);
                if (Grade >= 3)
                {
                    float cap = Grade == 3 ? .10f : .16f;
                    Frame.Round(x,back,-.258f,.622f,cap,.208f,Grade==7 ? Cream : Light,.073f,2);
                    Frame.Box(x,.401f,.338f,.487f,.039f,.026f,Trim);
                }
                if (Grade >= 5)
                    for(int s=-1;s<=1;s+=2)
                        Frame.Round(x+s*.318f,.742f,-.19f,.081f,.408f,.103f,Light,.039f);
            }
            if (Grade == 7)
            {
                Frame.Round(0,.267f,-.091f,2*outer+.046f,.20f,.752f,Cream,.148f,2);
                Frame.Round(0,.257f,-.429f,2*half-.214f,.093f,.138f,Edge,.060f);
                Frame.Box(0,.252f,-.507f,1.294f,.065f,.018f,Gold);
            }
        }

        void Fairing(float half, bool express)
        {
            Shield.Offset = ShieldGlass.Offset = -LiftSystem.ShieldPivot;
            int steps = express ? 7 : 3;
            float top = express ? .97f : .385f;
            Vector3 Arc(float x, int i)
            {
                float a = Lerp(-.167f,top,(float)i/steps);
                return LiftSystem.ShieldPivot + P(x,Sin(a)*.94f,Cos(a)*.968f);
            }
            for (int i=0; i<steps; ++i)
            {
                var a = Arc(-half,i); var b = Arc(half,i);
                var c = Arc(half,i+1); var d = Arc(-half,i+1);
                var normal = (a+b)*.5f-LiftSystem.ShieldPivot;
                if (i == steps-1 && express) Shield.Quad(a,b,c,d,normal,Cream);
                else ShieldGlass.Quad(a,b,c,d,normal,Pane);
                Shield.Rod(a,d,.036f,Silver,6,-1,false);
                Shield.Rod(b,c,.036f,Silver,6,-1,false);
                if (express) Shield.Rod(Arc(0,i),Arc(0,i+1),.027f,Cream,6,-1,false);
            }
            for (int sign=-1; sign<=1; sign+=2)
                Shield.Rod(LiftSystem.ShieldPivot+Vector3.right*(half*sign),Arc(half*sign,0),.044f,Metal);
            Shield.Rod(Arc(-half,0),Arc(half,0),.054f,express?Cream:Orange,8);
            Shield.Rod(Arc(-half,steps),Arc(half,steps),.052f,express?Cream:Rust,8);
        }

        internal static LiftMesh StowedPair(int color)
        {
            var m = new LiftMesh();
            for (int j=-1; j<=1; j+=2)
            {
                float x=j*.052f;
                var c = color % 3 == 0 ? Red : color % 3 == 1 ? Gold : Aqua;
                m.Round(x,.64f,0,.084f,1.24f,.065f,c,.022f);
                m.Box(x,.57f,-.042f,.086f,.182f,.052f,Navy);
                m.Box(x,1.10f,0,.086f,.08f,.07f,Cream);
            }
            return m;
        }

        internal static LiftMesh StowedBoard()
        {
            var m = new LiftMesh();
            // Same physical slot as a pair, turned edge first toward the cabin.
            m.Round(0,.658f,0,.065f,1.302f,.246f,Berry,.031f);
            m.Round(0,1.307f,0,.064f,.103f,.18f,Gold,.029f);
            m.Box(0,1.112f,0,.078f,.105f,.248f,Cream);
            for(int i=0;i<2;++i)
                m.Round(0,.431f+.395f*i,0,.147f,.112f,.226f,Grip,.045f);
            return m;
        }
    }
}
#endif
