using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UIElements;

namespace Snowlift
{
    [DefaultExecutionOrder(100)]
    public sealed partial class StationEntrance : MonoBehaviour, IValleyHost
    {
        [SerializeField] GameObject hatchback;
        [SerializeField] RiderRig riderPrefab;
        [SerializeField] Camera viewCamera;
        [SerializeField] Transform[] gateArms;
        [SerializeField] Material[] colors;
        [SerializeField] Material groundShade;
        static readonly int stage = 26;
        ValleyMetrics metrics;

        public const float PadX = 19.05f, PadZ = -9.74f;
        const float Tick = StationSimulation.StepSeconds;
        const double Seconds = 1.0 / 30;
        readonly Dictionary<int, CarView> carViews = new Dictionary<int, CarView>();
        readonly Dictionary<int, GuestView> guestViews = new Dictionary<int, GuestView>();
        readonly List<int> expired = new List<int>();
        Transform movingObjects;
        StationSimulation simulation;
        SiteWorks works;
        RentalView shop;
        RestaurantView restaurant;
        BusView buses;
        CounterView[] counters;
        ParkingAccess[] parkingAccess;
        ValleyHud hud;
        Tycoon.Commerce.FlightDeck deck;
        internal Tycoon.Commerce.TradePanel Market => hud?.Market;
        internal bool SavePurchase() => !MaximumMode && !Suspended && deferredCredit == 0 &&
            (storageDetached || archive != null) && SaveNow("Boutique");
        StationSound sound;
#if UNITY_EDITOR
        internal StationSound SoundCheck => sound;
#endif
        double accumulator, lastReal;
        int clockOrigin;
        ValleyCamera field;
        bool appPaused, lostFocus;
        string captureDirectory;
        int nextCapture;
        bool openingCaptured, rightLaneCaptured, rewardCaptured;
        readonly float[] captureTimes = { 4.65f, 6.6f, 12.0f };
        const int MaximumProfile = 2;
        readonly StationSimulation[] sessions = new StationSimulation[3];
        readonly string[] names = { "Val des Pins", "Val des Pins", "Val des Pins" };
        readonly bool[] hints = new bool[3];
        int profile;
        public bool MaximumMode => profile == MaximumProfile;
        bool audit;
        void TraceRun(string action)
        {
            if(!audit || simulation==null)return;
            Debug.Log(FormattableString.Invariant($"SNOWLIFT PARTIE {Time.realtimeSinceStartupAsDouble:F3} t{simulation.Tick} {(simulation.Unlimited?"ESSAI":"NORMAL")} solde={simulation.CoinsCents/100m:F2} payé={simulation.SpentCents/100m:F2} parc={simulation.Capacity} guichets={simulation.GateCount} location={simulation.RentalCount} niveau={simulation.Level(Facility.Turquoise)} départs={simulation.Departed} descentes={simulation.Descents} {action}"));
        }
        public StationSimulation Simulation => simulation;
        public ValleyHud Hud => hud;
        public ValleyCamera Field => field;
        public int Stage => stage;
        public string StationName { get => names[profile]; set { names[profile]=value; UpdateSign(); } }
        public bool HintSeen { get=>hints[profile]; set=>hints[profile]=value; }
        public bool MusicEnabled { get; set; } = true;
        public bool SoundEnabled { get; set; } = true;
        public float MusicVolume { get; set; } = .4f;
        public float SoundVolume { get; set; } = .7f;
        public bool ParticlesEnabled
        {
            get=>!tracks || tracks.PowderEnabled;
            set{if(tracks)tracks.PowderEnabled=value;}
        }
        public bool ReducedMotion { get; set; }
        public bool CameraMoved => field!=null && !field.AtHome && FollowId<=0;
        public int FollowId { get; private set; }
        public bool Suspended => appPaused || lostFocus;
        internal bool Background => appPaused;
        static string Arg(string key)
        {
            var args=Environment.GetCommandLineArgs();
            int i=Array.IndexOf(args,key);
            return i<0 || i+1>=args.Length ? null : args[i+1];
        }

        public void Configure(GameObject car, Camera camera, Transform[] arms, Material[] palette,
            Material shadeMaterial,RiderRig skieur)
        {
            hatchback = car; viewCamera = camera; gateArms = arms; colors = palette;
            groundShade = shadeMaterial; riderPrefab=skieur;
        }

        void Awake()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            // Présenter une image complète au rafraîchissement du moniteur,
            // y compris lors des balayages rapides de la vallée à la souris.
            QualitySettings.vSyncCount = 1;
            Application.targetFrameRate = -1;
#else
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
#endif
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowDistance = 175;
            QualitySettings.antiAliasing = 4;
            audit=Arg("-snowlift-local-log")=="oui";
            captureDirectory = Arg("-snowlift-capture");
            if (captureDirectory!=null) Directory.CreateDirectory(captureDirectory);
            ListenInput();
            PrepareViews();
            LoadProfiles();
            if (Arg("-snowlift-max") == "oui") EnterMaximum();
            ActivateProfile();
            if (audit) Debug.Log($"SNOWLIFT Séance {Application.version} · {Screen.width}x{Screen.height} · musique={MusicEnabled} effets={SoundEnabled}");
        }
        Mesh officeWalkMesh;
        // The shipping scene was baked before the office connection was extended.
        // Replace only the named surface, never a shared asset or another parking level.
        void RestoreOfficeWalkway()
        {
            foreach(var filter in FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(filter.name!="Chemin piéton latéral" || !filter.transform.parent ||
                    filter.transform.parent.name!="Voies A" || !filter.sharedMesh)continue;
                if(filter.sharedMesh.bounds.max.z>=StationLayout.OfficeWalkNorth-.01f)return;
                officeWalkMesh=StationLayout.OfficeWalkMesh();
                filter.sharedMesh=officeWalkMesh;
                return;
            }
        }

        // Retrofit the two oversized white caps in the existing player scene.
        void RefineGatewayCaps()
        {
            foreach(var tr in FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if(tr.name!="Chapeau de portique" || !tr.parent || tr.parent.name!="Portique de la station" || tr.localScale.x<.6f)continue;
                var p=tr.position;p.y-=.075f;tr.position=p;
                tr.localScale=new Vector3(.45f,.09f,.46f);
                foreach(Transform sibling in tr.parent)
                    if(sibling.name=="Poteau du portique")
                    {
                        tr.GetComponent<MeshRenderer>().sharedMaterial=sibling.GetComponent<MeshRenderer>().sharedMaterial;
                        break;
                    }
            }
        }

        int junctionCapture=-1;
        void CaptureJunctions()
        {
            if(captureDirectory==null || !audit || Arg("-snowlift-piste-proof")!="oui" || !openingCaptured || junctionCapture>=3)return;
            if(junctionCapture<0){junctionCapture=0;return;}
            if(junctionCapture==0) ValleyCamera.Frame(viewCamera,ValleyCamera.Angle,new Vector3(6.6f,10.12f,57.5f),9.2f);
            if(junctionCapture==1) ValleyCamera.Frame(viewCamera,ValleyCamera.Angle,new Vector3(7.7f,10.12f,56.9f),6.2f);
            if(junctionCapture==2) ValleyCamera.Frame(viewCamera,ValleyCamera.Angle,new Vector3(9.9f,.8f,7.2f),8.5f);
            ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory,$"raccord-niveau-{simulation.Level(Facility.Turquoise)}-{++junctionCapture}.png"));
        }

        void PrepareViews()
        {
            RestoreOfficeWalkway();
            RefineGatewayCaps();
            works=FindFirstObjectByType<SiteWorks>();
            shop=FindFirstObjectByType<RentalView>();
            restaurant=FindFirstObjectByType<RestaurantView>();
            buses=FindFirstObjectByType<BusView>();
            parkingAccess=FindObjectsByType<ParkingAccess>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            counters=FindObjectsByType<CounterView>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            field=new ValleyCamera(viewCamera);
            spruce=FindFirstObjectByType<SpruceView>();
            movingObjects=new GameObject("Voitures et visiteurs").transform;
            movingObjects.SetParent(transform,false);
            portal=FindFirstObjectByType<EntranceSight>();
            if(portal)sign=portal.Title;
            PrepareChairs();
            tracks=FindFirstObjectByType<SnowTracks>();
            depots=FindObjectsByType<GroomDepot>(FindObjectsInactive.Include,FindObjectsSortMode.None);
            course=FindObjectsByType<TrailEquipment>(FindObjectsInactive.Include,FindObjectsSortMode.None);
        }

        void Start()
        {
            if(audit) HudProbe.Install(GetComponent<UIDocument>().rootVisualElement);
            hud=new ValleyHud(GetComponent<UIDocument>(),this);
            deck = new Tycoon.Commerce.FlightDeck(transform,new Vector3(PadX,.02f,PadZ));
            hud.SetupCommerce(this);
            MakeReceipts(GetComponent<UIDocument>());
            hud.BonusActivated += ResetReceipts;
            hud.BonusActivated += RequestSave;
            if(currentPrefs!=null)hud.LargeText=currentPrefs.largeText;
            hud.TrailPaid += BeginReveal;
            hud.TrailsRequested += PreviewTrails;
            hud.VisitorRequested += WatchTrailGuest;
            hud.OfficeRequested += OpenOffice;
            hud.PlaqueRequested += SeePlaque;
            sound=new StationSound(this,viewCamera);
            metrics=ValleyMetrics.TryStart(this,Arg("-snowlift-banc"),Arg("-snowlift-mesure"));
            // La première mise à jour prépare le rendu. Le delta qui suit contient
            // encore le chargement du joueur, sans image sur laquelle agir.
            clockOrigin=Time.frameCount+1;
            lastReal=Time.unscaledTimeAsDouble;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            TryObserveWindow();
#if !SNOWLIFT_REVIEW
            TryLocalReceiptTest();
#endif
#endif
#if SNOWLIFT_REVIEW
            BeginReview();
#endif
#if SNOWLIFT_BLUE_REVIEW
            StartBlueVisualReview();
#endif
#if SNOWLIFT_GUIDE_REVIEW
            StartGuideMotionReview();
#endif
#if SNOWLIFT_GUIDE_WALK_REVIEW
            StartGuideWalkReview();
#endif
        }

        TrailEquipment[] course;
        GroomDepot[] depots;
        SnowTracks tracks;
        SpruceView spruce;
        LiftSystem lifts;
        void PrepareChairs() => lifts=FindFirstObjectByType<LiftSystem>();
        void UpdateChairs() => lifts.Sync(simulation, ReducedMotion);

        void ActivateProfile()
        {
            ResetGuideWalk();
            if(simulation!=null){simulation.Happened-=OnSale;simulation.Happened-=ObserveDecision;simulation.PublishSeason=null;}
            ResetReceipts();
#if SNOWLIFT_REVIEW
            if(journal!=null && simulation!=null)simulation.Happened-=RevueEvent;
#endif
            simulation=sessions[profile];
            if (MaximumMode)
                Debug.Log($"SNOWLIFT MAX saison={simulation.Season} parking={simulation.Capacity} guichets={simulation.GateCount} sièges={simulation.Level(Facility.Turquoise)} visiteurs={simulation.Visitors.Count}");
#if SNOWLIFT_REVIEW
            if(journal!=null)simulation.Happened+=RevueEvent;
#endif
            simulation.Happened+=OnSale;
            simulation.Happened+=ObserveDecision;
            simulation.PublishSeason=CommitSeason;
            sound?.Attach(simulation);
            TraceRun("Activation");
            accumulator=0;
            UpdateSign();
            UpdateViews(0);
            ResumeVisitor();
            lastReal=Time.unscaledTimeAsDouble;
        }
        void CancelAll()
        {
            StopGuideFollow();
            StopReveal();
            ClearInput();
            hud?.CancelInput();
            simulation?.CancelPending();
            gesture=false;
            pinching=false;
        }

        void OnApplicationFocus(bool focused)
        {
            bool before=Suspended;
            lostFocus=!focused && !Application.isBatchMode && captureDirectory==null;
#if SNOWLIFT_REVIEW
            if (Arg("-snowlift-review")!=null) lostFocus=false;
#endif
            TraceRun(focused?"Retour au jeu":"Perte de focus");
            ChangeSuspension(before);
        }
        void OnApplicationPause(bool suspended)
        {
            bool before=Suspended;
            appPaused=suspended;
            ChangeSuspension(before);
        }
        void OnApplicationQuit() { CancelAll(); SaveNow("Fermeture"); TraceRun("Fermeture"); }
        void OnDestroy()
        {
            guideActor?.Dispose();
            if(officeWalkMesh)Destroy(officeWalkMesh);
            surfaceTerrain?.Dispose();
            if(coachCoat)Release(coachCoat);
            if(coachColors)Release(coachColors);
            metrics?.Dispose();
            sound?.Dispose();
            deck?.Dispose();
            ReleaseArchive();
            if(simulation!=null){simulation.Happened-=OnSale;simulation.Happened-=ObserveDecision;simulation.PublishSeason=null;}
            DisposeInput();
            hud?.Dispose();
            hud=null;
        }

        void Update()
        {
            double now=Time.unscaledTimeAsDouble;
            double dt=Time.frameCount<=clockOrigin?0:Math.Max(0,now-lastReal);
            lastReal=now;
#if SNOWLIFT_REVIEW
            if(ReviewStep(ref dt,ref now)) return;
#endif
            if(Suspended)
            {
                if(!appPaused && hud.EditingName)hud.RefreshKeyboard(now);
                return;
            }
            metrics?.Begin();
            hud.Update(now);
            ReadInput();
            samples.Clear();
            metrics?.Input();
            Advance(dt);
            DrawCamera((float)dt);
            metrics?.People();
            ShowReceipts((float)dt);
            metrics?.Camera();
            StoreAfterStep();
            StorageFeedback();
            hud.Refresh();
            if (Market != null)
            {
                Market.Landed=deck.Landed;
                Market.Tick((float)dt, clock.Seconds, hud.MapClear, MaximumMode, ReducedMotion, hud.GuideSuppressOffers);
                deck.Draw((float)dt, !MaximumMode && Market.ShowingFlight, ReducedMotion);
            }
            sound?.Update((float)dt);
            metrics?.End(simulation,field,guestViews.Count,carViews.Count,closet.Count);
            if (captureDirectory != null && audit)
            {
                // Opt-in receipts only, never on a normal player save.
                if (!openingCaptured && simulation.Tick == 0)
                {
                    openingCaptured = true;
                    TraceRun($"Opening cars={simulation.Cars.Count} visitors={simulation.Visitors.Count} parked={simulation.Parked}");
                    ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory,"ouverture-tick-zero.png"));
                }
                var reward = GetComponent<UIDocument>().rootVisualElement.Q("escale");
                if (!rewardCaptured && reward != null && reward.resolvedStyle.display == DisplayStyle.Flex && reward.worldBound.width > 0)
                {
                    rewardCaptured = true;
                    TraceRun("Reward window visible");
                    ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory,"offre-recompense.png"));
                }
                var car = simulation.PassingCar;
                if (!rightLaneCaptured && car != null && car.State == StationSimulation.DriveState.Leaving &&
                    car.Slot < 16 && car.Position.x >= 8f && car.Position.x <= 11f &&
                    Math.Abs(car.Position.z - StationLayout.Aisle(0) + StationLayout.ExitLaneOffset) < .1f)
                {
                    rightLaneCaptured = true;
                    TraceRun(FormattableString.Invariant($"Right lane x={car.Position.x:F3} z={car.Position.z:F3}"));
                    ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory,"sortie-voie-droite.png"));
                }
            }
            CaptureJunctions();
            if (captureDirectory != null && nextCapture < captureTimes.Length &&
                simulation.Elapsed >= captureTimes[nextCapture])
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(captureDirectory,$"entree-{++nextCapture}.png"));
            }
        }

        // Les pics retardent les pas suivants sans effacer du temps de jeu.
        public double Debt => accumulator;
        public int Advance(double delta)
        {
            if (Suspended) return 0;
            accumulator+=Math.Max(0,delta);
            int steps=0;
            while (accumulator+1e-10>=Seconds && steps<18)
            {
                simulation.Step(Tick);
                accumulator-=Seconds;
                steps++;
            }
            metrics?.Sim();
            UpdateViews(steps*Tick);
            return steps;
        }
#if UNITY_EDITOR
        public void TestCamera(float seconds)=>DrawCamera(seconds);
        public void SetTestStation(StationSimulation supplied)
        {
            if(!Application.isPlaying || supplied==null) throw new InvalidOperationException();
            CancelAll();
            ClearViews();
            Recenter();
            profile=supplied.Unlimited?0:1;
            sessions[profile]=supplied;
            ActivateProfile();
        }
        public void PreparePreview(int ticks,StationSimulation supplied=null)
        {
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowDistance = 175;
            PrepareViews();
            simulation = supplied ?? new StationSimulation(unlimited:true);
            for (int i=0;i<ticks;i++) simulation.Step(Tick);
            UpdateViews(0);
        }
#endif

        public static void SetCamera(Camera camera, float zoom = 1f)
        {
            Vector3 look = new Vector3(-.44f, -.64f, .63f).normalized;
            Quaternion rotation = Quaternion.LookRotation(look);
            Vector3 center = StationLayout.Point(-1.25f, -5.05f, .45f);
            camera.transform.SetPositionAndRotation(center - look * 63f, rotation);
            float aspect = camera.aspect;
            float scale = Mathf.Max(23.9f, 14.6f / Mathf.Max(aspect, .1f));
            camera.orthographic = true;
            camera.orthographicSize = scale * zoom;
        }

        void UpdateViews(float dt)
        {
            field.HighValley=simulation.Season>=2;
            field.EastSide=simulation.Level(Facility.Blue)>0;
            field.WestSide=stage>=4 || simulation.Level(Facility.Parking,UpgradeAxis.BusStop)>0;
            field.LowerPark=simulation.ActiveLevel(Facility.Parking)>=GarageLayout.Level?1.82f:
                simulation.Level(Facility.Parking)>=GarageLayout.Level?1+.82f*Mathf.SmoothStep(0,1,simulation.Progress(Facility.Parking)):
                simulation.ActiveLevel(Facility.Parking)>=4?1:
                simulation.Level(Facility.Parking)>=4?Mathf.SmoothStep(0,1,simulation.Progress(Facility.Parking)):0;
            works.Sync(simulation,ReducedMotion);
            SyncActivities();
            if(shop) shop.Sync(simulation,ReducedMotion);
            if(restaurant) restaurant.Sync(simulation,ReducedMotion);
            if(buses)buses.Sync(simulation,ReducedMotion);
            foreach(var counter in counters) counter.Sync(simulation,ReducedMotion);
            UpdateChairs();
            foreach(var trail in course)trail.Sync(simulation,ReducedMotion);
            if(spruce)spruce.Sync(simulation,ReducedMotion);
            foreach(var depot in depots)depot.Sync(simulation,ReducedMotion);
            metrics?.Sites();
            foreach (CarView view in carViews.Values) view.Seen = false;
            foreach(var access in parkingAccess)access.Sync(simulation);
            for(int i=0;i<simulation.Cars.Count;i++)ShowCar(simulation.Cars[i]);
            for(int area=0;area<3;area++)
            {
                var waiting=simulation.BarrierCar(area);
                if(waiting!=null)ShowCar(waiting);
            }
            void ShowCar(StationSimulation.Car car)
            {
                if(GarageLayout.Below(car.Slot) && car.Position.z>GarageLayout.Top+2.6f)return;
                if (!carViews.TryGetValue(car.Id, out CarView view))
                {
                    view = AddCar(car);
                    carViews.Add(car.Id, view);
                }
                view.Seen = true;
                view.Apply(simulation,car,dt,ReducedMotion);
            }
            expired.Clear();
            foreach (var item in carViews)
                if (!item.Value.Seen) expired.Add(item.Key);
            foreach (int id in expired)
            {
                Retire(carViews[id]);
                carViews.Remove(id);
            }

            bool takeoff=false;
            foreach (GuestView view in guestViews.Values) view.Seen = false;
            for(int i=0;i<simulation.Visitors.Count;i++)
            {
                var guest=simulation.Visitors[i];
                if(!guest.Visible)continue;
                if (!guestViews.TryGetValue(guest.Id, out GuestView view))
                {
                    view = AddGuest(guest);
                    guestViews.Add(guest.Id, view);
                }
                view.Seen = true;
                Transform contact=guest.IsRiding ? lifts.Anchor(guest.ChairId,guest.Seat) : null;
                float toPlatform=100;
                if(contact && guest.Lift!=2)
                {
                    float rate=simulation.LiftMetersPerSecond(guest.Lift);
                    toPlatform=simulation.RideSeconds(guest.Lift)-simulation.FindChair(guest.ChairId).Distance/Mathf.Max(rate,.01f);
                }
                var rack=guest.Lift==2 && (guest.IsRiding || guest.State==StationSimulation.VisitState.Unloading ||
                    guest.State==StationSimulation.VisitState.Boarding) ? lifts.Rack(guest.CabinChair,guest.CabinSeat) : null;
                view.Apply(guest, dt, simulation.Tick, contact,ReducedMotion,toPlatform,simulation,rack);
                takeoff|=view.TookOff;
                if(tracks && guest.IsSkiing)tracks.Contact(guest,view.Rig);
            }
            expired.Clear();
            foreach (var item in guestViews)
                if (!item.Value.Seen) expired.Add(item.Key);
            foreach (int id in expired)
            {
                Retire(guestViews[id]);
                guestViews.Remove(id);
            }

            parkView?.UpdateCrowd(simulation,ReducedMotion,takeoff);
            if(tracks)tracks.Sync(simulation,ReducedMotion);
            for (int gate=0;gate<gateArms.Length;gate++)
            {
                bool open=simulation.GateOpen(gate);
                var target=Quaternion.Euler(0,0,open?77:0);
                gateArms[gate].localRotation=dt<=0 && simulation.Tick==0 ? target :
                    Quaternion.RotateTowards(gateArms[gate].localRotation,target,dt*315f);
            }
        }

        static void Release(UnityEngine.Object actor)
        {
            if(Application.isPlaying) Destroy(actor); else DestroyImmediate(actor);
        }

        void ClearViews()
        {
            foreach(var car in carViews.Values)Retire(car);
            foreach(var v in guestViews.Values)
            {
                Retire(v);
            }
            carViews.Clear(); guestViews.Clear();
        }
    }
}
