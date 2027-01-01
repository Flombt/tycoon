#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static Snowlift.DomainLayout;
using static Snowlift.Enamel;
using Object = UnityEngine.Object;

namespace Snowlift
{
    // Called by the scene assembler after the plaza. Assets are updated in place
    // with an independent key per lift, stage and moving part. Never edits the FBX.
    public static partial class LiftBuilder
    {
        internal static readonly int[] Stages = {1,25,50,75,100,200,300,400};
        const string Base = "Assets/Snowlift/Generated";
        const string Folder = Base + "/Lifts";

        public static LiftSystem Build(Transform root)
        {
            if (!AssetDatabase.IsValidFolder(Base)) AssetDatabase.CreateFolder("Assets/Snowlift","Generated");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder(Base,"Lifts");
            var mount = Group(root,"Domaine · remontées");
            var system = mount.gameObject.AddComponent<LiftSystem>();
            var kit = new Workshop();
            var lines = new LiftSystem.Line[3];
            var balance = new Balance();
            for (int i=0;i<lines.Length;++i) lines[i] = kit.BuildLine(mount,i,balance.liftCount[i]);
            system.Configure(lines);
            // Persist an occupied-domain silhouette in Edit mode. The controller
            // calls Sync again using its own simulation before rendering the game.
            system.Sync(new StationSimulation(seedStation:false),false);
            EditorUtility.SetDirty(system);
            return system;
        }

        static Transform Group(Transform parent, string name, Vector3 position = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition = position;
            return t;
        }

        static T Keep<T>(T source, string key) where T : Object
        {
            string path = Folder+"/"+key;
            T existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing == null)
            {
                AssetDatabase.CreateAsset(source,path);
                return source;
            }
            EditorUtility.CopySerialized(source,existing);
            Object.DestroyImmediate(source);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        static Mesh SaveMesh(string key, LiftMesh data)
        {
            if (data.Vertices.Count==0) return null;
            var mesh = new Mesh { name = key };
            if (data.Vertices.Count > 65535) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(data.Vertices);
            mesh.SetUVs(0,data.UV);
            mesh.SetTriangles(data.Triangles,0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return Keep(mesh,key+".asset");
        }

        static Material Solid()
        {
            var colors = new Color32[LiftMesh.Colors.Length];
            for (int i=0; i<colors.Length; ++i)
            {
                if (!ColorUtility.TryParseHtmlString("#"+LiftMesh.Colors[i],out Color c))
                    throw new InvalidOperationException("Couleur de remontée invalide");
                colors[i] = c;
            }
            var tex = new Texture2D(colors.Length,1,TextureFormat.RGBA32,false,false)
            {
                name = "Émaux et sellerie", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels32(colors);
            tex.Apply(false);
            var paint = new Material(Shader.Find("Standard"))
            {
                name = "Émaux du domaine", mainTexture = Keep(tex,"Enamels.asset"), enableInstancing = true
            };
            paint.SetFloat("_Glossiness",.165f);
            paint.SetFloat("_Metallic",.022f);
            return Keep(paint,"Lift.mat");
        }

        static Material Glass()
        {
            var glass = new Material(Shader.Find("Standard"))
            {
                name = "Vitrage de sécurité", enableInstancing = true, color = new Color(.26f,.70f,.87f,.252f)
            };
            glass.SetFloat("_Mode",3);
            glass.SetOverrideTag("RenderType","Transparent");
            glass.SetInt("_SrcBlend",(int)BlendMode.One);
            glass.SetInt("_DstBlend",(int)BlendMode.OneMinusSrcAlpha);
            glass.SetInt("_ZWrite",0);
            glass.SetFloat("_Glossiness",.365f);
            glass.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            glass.renderQueue=(int)RenderQueue.Transparent;
            return Keep(glass,"Glazing.mat");
        }

        sealed partial class Workshop
        {
            readonly Material face = Solid();
            readonly Material panes = Glass();
            static readonly int[] Turquoise = Stages;
            static readonly int[] Other = {1,2,3};
            readonly Mesh[] meters = new Mesh[Turquoise.Length];
            readonly Mesh[] readers = new Mesh[Turquoise.Length];
            readonly Mesh speedNeedle = SaveMesh("RegulatorNeedle",LiftDesign.Needle(false));
            readonly Mesh fareNeedle = SaveMesh("ValidatorNeedle",LiftDesign.Needle(true));
            readonly Mesh fan = SaveMesh("Impeller",LiftDesign.Impeller());
            readonly Mesh board = SaveMesh("Snowboard",LiftDesign.StowedBoard());
            readonly Mesh[] stored =
            {
                SaveMesh("SkiA",LiftDesign.StowedPair(0)), SaveMesh("SkiB",LiftDesign.StowedPair(1)),
                SaveMesh("SkiC",LiftDesign.StowedPair(2))
            };

            internal Workshop()
            {
                for(int i=0;i<Turquoise.Length;i++)
                {
                    meters[i]=SaveMesh("Regulator_"+Turquoise[i],LiftDesign.Regulator(i));
                    readers[i]=SaveMesh("Validator_"+Turquoise[i],LiftDesign.Validator(i));
                }
            }

            MeshFilter Part(Transform parent, string name, Mesh mesh = null, Vector3 local = default, bool glass = false)
            {
                var t = Group(parent,name,local);
                var filter = t.gameObject.AddComponent<MeshFilter>();
                var renderer = t.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = glass ? panes : face;
                renderer.shadowCastingMode = glass ? ShadowCastingMode.Off : ShadowCastingMode.On;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
                renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
                filter.sharedMesh = mesh;
                return filter;
            }

            static LiftSystem.Variant Skin(string key, LiftDesign d, List<Vector3> mounts)
            {
                key += "_V"+d.Stage+"_";
                var wheels = new List<Vector3>();
                var towers = d.Towers(wheels);
                if (mounts.Count == 0) mounts.AddRange(wheels);
                if (mounts.Count != wheels.Count || d.Count < 2 || d.Count > 8)
                    throw new InvalidOperationException("Capacité ou appuis de câble incompatibles "+key);
                for(int n=0;n<mounts.Count;++n)
                    if ((mounts[n]-wheels[n]).sqrMagnitude > .00000001f)
                        throw new InvalidOperationException("Axe de galet déplacé "+key+n);
                return new LiftSystem.Variant
                {
                    Stage = d.Stage, Seats = d.Count, LowerHinge=d.Hinge(false), UpperHinge=d.Hinge(true),
                    Supports = SaveMesh(key+"Supports",towers),
                    Sheave = SaveMesh(key+"Sheave",d.Roller()),
                    Wheel = SaveMesh(key+"Wheel",d.Bullwheel()),
                    Grip = SaveMesh(key+"Grip",d.Clamp()),
                    Gate = SaveMesh(key+"Gate",d.Gate()),
                    Frame = SaveMesh(key+"Frame",d.Frame),
                    Restraint = SaveMesh(key+"Bar",d.Bar),
                    Pedal = SaveMesh(key+"Pedal",d.Pedal),
                    Shield = SaveMesh(key+"Shield",d.Shield),
                    ShieldGlass = SaveMesh(key+"Visor",d.ShieldGlass),
                    Windows = SaveMesh(key+"Windows",d.Windows),
                    Leaf = SaveMesh(key+"Door",d.DoorA),
                    LeafGlass = SaveMesh(key+"DoorPanel",d.GlassA),
                    SecondLeaf = SaveMesh(key+"DoorB",d.DoorB),
                    SecondGlass = SaveMesh(key+"DoorPanelB",d.GlassB),
                    Lower = SaveMesh(key+"Departure",d.Terminal(false)),
                    Upper = SaveMesh(key+"Arrival",d.Terminal(true)),
                    LowerRoof = SaveMesh(key+"Hood",d.Hood(false)),
                    UpperRoof = SaveMesh(key+"ReturnHood",d.Hood(true)),
                    RoofHeight = d.RoofHeight,
                    LowerGlass = SaveMesh(key+"DepartureGlass",d.PlatformWindows(false)),
                    UpperGlass = SaveMesh(key+"ArrivalGlass",d.PlatformWindows(true)),
                    DoorTravel = d.DoorTravel, GatePitch = d.GatePitch, RackSide = d.RackSide
                };
            }

            LiftSystem.Carrier Vehicle(Transform parent, int lift, int index, Mesh clamp, int max)
            {
                bool cabin = lift == 2;
                var c = new LiftSystem.Carrier
                {
                    Root = Group(parent,(cabin ? "Cabine " : "Banquette ")+(100*lift+index+1)),
                    Seats = new Transform[max],
                    Rests = new MeshFilter[cabin ? 0 : max],
                    Racks = new Transform[cabin ? max : 0],
                    Stows = new MeshFilter[cabin ? max : 0],
                    Skis = new GameObject[cabin ? max : 0]
                };
                c.Jaw = Part(c.Root,"Pince orientée",clamp,Vector3.up*Drop);
                c.Clamp = c.Jaw.transform;
                c.Frame = Part(c.Root,"Châssis, sellerie et suspente");
                if (!cabin)
                {
                    c.Bar = Part(c.Root,"Garde-corps",null,LiftSystem.BarPivot);
                    for(int i=0;i<max;i++)c.Rests[i]=Part(c.Bar.transform,"Repose-pieds "+(i+1));
                    c.Shield = Part(c.Root,"Visière articulée",null,LiftSystem.ShieldPivot);
                    c.ShieldGlass = Part(c.Shield.transform,"Bulle",glass:true);
                }
                else
                {
                    c.Windows = Part(c.Root,"Baies panoramiques",glass:true);
                    c.DoorA = Part(c.Root,"Vantail A");
                    c.GlassA = Part(c.DoorA.transform,"Vitre A",glass:true);
                    c.DoorB = Part(c.Root,"Vantail B");
                    c.GlassB = Part(c.DoorB.transform,"Vitre B",glass:true);
                }
                for (int i=0; i<max; ++i)
                {
                    c.Seats[i] = Group(c.Root,"Assise "+(i+1));
                    if (!cabin) continue;
                    c.Racks[i] = Group(c.Root,"Râtelier "+(i+1));
                    c.Stows[i] = Part(c.Racks[i],"Équipement "+(i+1),stored[i%stored.Length]);
                    c.Skis[i] = c.Stows[i].gameObject;
                }
                return c;
            }

            public LiftSystem.Line BuildLine(Transform root, int lift, int size)
            {
                var d = new LiftDesign(lift,1);
                string key = "L"+lift;
                var l = new LiftSystem.Line { Root = Group(root,LiftNames[lift]) };
                if (lift == 2) { l.Pairs = stored; l.Board = board; }
                var rollers = new List<Vector3>();
                int[] stages = lift==0 ? Turquoise : Other;
                l.Versions = new LiftSystem.Variant[stages.Length];
                for (int k=0;k<stages.Length;k++)
                {
                    l.Versions[k] = Skin(key,k==0 ? d : new LiftDesign(lift,stages[k]),rollers);
                }
                int max = l.Versions[stages.Length-1].Seats;
                var cable = Cable(lift);
                if (cable==null || (cable.Position(0)-cable.Position(cable.Length)).sqrMagnitude>.0001f)
                    throw new InvalidOperationException("Circuit de remontée ouvert "+lift);
                Part(l.Root,"Câble continu",SaveMesh(key+"_Cable",d.Rope()));
                var mounts = Group(l.Root,"Pylônes et balanciers");
                l.Supports = Part(mounts,"Supports");
                l.Rollers = new Transform[rollers.Count];
                l.RollersMesh = new MeshFilter[rollers.Count];
                for (int k=0; k<rollers.Count; ++k)
                {
                    l.RollersMesh[k] = Part(mounts,"Galet "+(k+1),null,rollers[k]);
                    l.Rollers[k] = l.RollersMesh[k].transform;
                }

                var lower = Group(l.Root,"Départ",Ground(CenterX(lift),StartZ(lift)));
                var upper = Group(l.Root,"Arrivée",Ground(CenterX(lift),EndZ(lift)));
                l.Lower = Part(lower,"Quai et marquise");
                l.Upper = Part(upper,"Sortie et retour");
                l.LowerRoof = Part(lower,"Capot articulé",null,d.Hinge(false));
                l.UpperRoof = Part(upper,"Capot du renvoi",null,d.Hinge(true));
                if (lift==2)
                {
                    l.LowerGlass=Part(lower,"Vitrage du quai",glass:true);
                    l.UpperGlass=Part(upper,"Vitrage de la sortie",glass:true);
                    var skate=SaveMesh("L2_TransferSkate",LiftDesign.TransferSkate());
                    var ram=SaveMesh("L2_TransferRam",LiftDesign.TransferRam());
                    var skis=SaveMesh("L2_TransferPair",LiftDesign.TransferCuff(false));
                    var panel=SaveMesh("L2_TransferBoard",LiftDesign.TransferCuff(true));
                    LiftSystem.GearTrolley[] Bank(Transform dock)
                    {
                        var bank=new LiftSystem.GearTrolley[max];
                        var basePoint=new Vector3(LineX(lift)-CenterX(lift),0,0);
                        for(int i=0;i<bank.Length;i++)
                        {
                            var hub=Group(dock,"Navette de casier "+(i+1),basePoint);
                            hub.gameObject.SetActive(false);
                            bank[i]=new LiftSystem.GearTrolley
                            {
                                Root=hub,Base=Part(hub,"Patin",skate).transform,
                                Jack=Part(hub,"Vérin",ram).transform,
                                Arm=Part(hub,"Bras",ram).transform,
                                Cuff=Part(hub,"Étrier",skis),PairClamp=skis,BoardClamp=panel
                            };
                        }
                        return bank;
                    }
                    l.LowerTrolleys=Bank(lower);
                    l.UpperTrolleys=Bank(upper);
                }
                l.Drive = Part(lower,"Poulie motrice",null,Vector3.up*Drop);
                l.Return = Part(upper,"Poulie de renvoi",null,Vector3.up*Drop);
                l.DriveWheel = l.Drive.transform;
                l.ReturnWheel = l.Return.transform;
                var side = LineX(lift)-CenterX(lift);
                l.Readers=MakeReaders(lower,lift);
                var gates = Group(lower,"Portillons",new Vector3(side,0,LiftDesign.GateZ));
                l.Gates = new Transform[max];
                l.GateMesh = new MeshFilter[max];
                for (int i=0;i<max;++i)
                {
                    l.GateMesh[i] = Part(gates,"Accès "+(i+1));
                    l.Gates[i] = l.GateMesh[i].transform;
                }
                var signal = new LiftMesh();
                signal.Box(0,0,0,.303f,.158f,.124f,Green);
                var stop = new LiftMesh();
                stop.Box(0,0,0,.303f,.158f,.124f,Red);
                stop.Box(0,0,-.077f,.229f,.033f,.036f,Cream);
                var beacon = new Vector3(side+(lift==0?2.23f:lift==2?-2.22f:1.54f),.743f,-7.55f);
                if(lift!=0)
                {
                    // L'appareil existe avant l'ouverture du retour. Barrer la
                    // voie piétonne, au sol et hors du gabarit du premier siège.
                    float x=side-(lift==2?CabinAisle:0)-beacon.x;
                    float z=-4.80f-beacon.z;
                    float span=lift==2?.635f:1.04f;
                    foreach(int edge in new[]{-1,1})
                    {
                        float a=x+span*edge;
                        stop.Round(a,.092f-beacon.y,z,.293f,.18f,.59f,Navy,.056f);
                        stop.Round(a,.582f-beacon.y,z,.14f,.927f,.142f,Timber);
                        stop.Round(a,1.05f-beacon.y,z,.165f,.092f,.17f,Gold);
                    }
                    float y=.87f-beacon.y;
                    stop.Round(x,y,z-.13f,2*span+.3f,.21f,.134f,Cream);
                    for(int i=-2;i<=2;i++)
                        stop.Box(x+.413f*span*i,y,z-.13f,.209f*span,.213f,.14f,Red);
                    stop.Rod(new Vector3(x,y+.225f,z-.23f),new Vector3(x,y+.34f,z-.345f),.34f,Cream,16);
                    stop.Rod(new Vector3(x,y+.337f,z-.342f),new Vector3(x,y+.366f,z-.371f),.296f,Red,16);
                    stop.Round(x,y+.388f,z-.393f,.414f,.111f,.115f,Powder,.022f);
                }
                if(lift==1)
                    l.Running = Part(lower,"Accès libre",SaveMesh(key+"_Open",signal),beacon).gameObject;
                l.Locked = Part(lower,"Itinéraire fermé",SaveMesh(key+"_Closed",stop),beacon).gameObject;
                Dressing(l,lower,side,d);
                var chairs = Group(l.Root,"Véhicules");
                l.Fleet = new LiftSystem.Carrier[size];
                for (int i=0; i<size; ++i) l.Fleet[i] = Vehicle(chairs,lift,i,l.Versions[0].Grip,max);
                return l;
            }

            Mesh marker, dial;

            void Dressing(LiftSystem.Line line, Transform platform, float side, LiftDesign design)
            {
                if (design.Lift == 0)
                {
                    var belt = Group(platform,"Entraînement express",Vector3.right*side);
                    line.Belt = Part(belt,"Tapis à rouleaux",SaveMesh("Belt",LiftDesign.Belt())).transform;
                }
                if (!marker)
                {
                    var strip = new LiftMesh();
                    strip.Box(1.295f,0,0,2.59f,.088f,.024f,Gold);
                    marker = SaveMesh("Gauge",strip);
                    var gear = new LiftMesh();
                    gear.Rod(Vector3.back*.057f,Vector3.forward*.057f,.174f,Grip,12);
                    gear.Rod(Vector3.back*.069f,Vector3.back*.052f,.119f,Silver,12);
                    gear.Box(.072f,0,-.084f,.144f,.045f,.035f,Gold);
                    dial = SaveMesh("GaugeRoller",gear);
                }
                var hood = line.LowerRoof.transform;
                line.Progress = Part(hood,"Réglette de capacité",marker,
                    new Vector3(-1.295f,LiftDesign.LevelGauge-LiftDesign.Sill,LiftDesign.Fascia-1.283f)).transform;
                line.Gear = Part(hood,"Témoin d’entraînement",dial,
                    new Vector3(-1.517f,LiftDesign.LevelGauge-LiftDesign.Sill,LiftDesign.Fascia-1.281f)).transform;
                line.Speed = new LiftSystem.Instrument { Case = Part(hood,"Régulateur de vitesse"), Models = meters };
                line.Speed.Needle = Part(line.Speed.Case.transform,"Compte-tours",speedNeedle,LiftDesign.RevPivot).transform;
                line.Fan = Part(line.Speed.Case.transform,"Turbine",fan,LiftDesign.FanPivot).transform;
                if(design.Lift==1)
                {
                    line.Fare = new LiftSystem.Instrument { Case = Part(platform,"Lecteur de forfait",null,design.FareMount), Models = readers };
                    line.Fare.Needle = Part(line.Fare.Case.transform,"Curseur du tarif",fareNeedle,LiftDesign.PricePivot).transform;
                }
            }
        }
    }
}
#endif
