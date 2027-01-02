using System;
using System.IO;
using MobileTycoon.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace MobileTycoon.Park
{
    [Serializable]
    public sealed class ParkPreferences
    {
        public bool music = true, effects = true, largeText, particles = true, trial;
        public float musicVolume = .4f, effectsVolume = .7f;
    }

    // Ties the rules, the picture, the sheets and the save together. One per scene.
    public sealed class ParkGame : MonoBehaviour
    {
        public ParkCatalog catalog;
        public Camera lens;
        public Light sun;
        public UIDocument document;

        ParkSpec spec;
        ParkSheet sheet;
        ParkHud hud;
        ParkSound sound;
        TycoonCamera view;
        WorldGestures gestures;
        RevisionStore store;
        string folder;
        float accumulator, sinceSave, aimed = -1;
        int target = -1;
        ParkWorld.Target targetKind;
        bool started, emptyFirstFrame;

        public ParkSession Session { get; private set; }
        public ParkWorld World { get; private set; }
        public ParkPreferences Preferences { get; private set; } = new ParkPreferences();
        public string SaveError { get; private set; } = "";
        public bool Ready => started;
        public bool Away => view.Away;
        internal ParkHud Hud => hud;
        internal string FeaturedActivity => sheet.star;
        internal ParkSound Sound => sound;
        internal TycoonCamera View => view;
        internal string Folder => folder;

        void Start()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = Application.isMobilePlatform ? 0 : 1;
            Application.runInBackground = !Application.isMobilePlatform;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            spec = JsonUtility.FromJson<ParkSpec>(catalog.site.text);
            spec.Validate();
            sheet = JsonUtility.FromJson<ParkSheet>(catalog.sheet.text);
            HudTheme.Emblem = string.IsNullOrEmpty(sheet.emblem) ? "etoile" : sheet.emblem;
#if UNITY_ANDROID && DEVELOPMENT_BUILD && PARK_PHONE_DIAGNOSTIC && !UNITY_EDITOR
            string fingerprint = ParkPhoneProbe.Prepare();
            folder = Path.Combine(Application.temporaryCachePath, "diagnostic", Guid.NewGuid().ToString("N"));
#else
            folder = Path.Combine(Application.persistentDataPath, "parc");
            string[] args = Environment.GetCommandLineArgs();
            int k = Array.IndexOf(args, "-park-save");
            if (k >= 0 && k + 1 < args.Length) folder = args[k + 1];
            ReadPreferences();
#if UNITY_EDITOR || PARK_REVIEW
            if (Array.IndexOf(args, "-park-former-forest") >= 0) { catalog = Instantiate(catalog); catalog.landscape = null; }
            k = Array.IndexOf(args, "-park-landscape-data");
            if (k >= 0 && k + 1 < args.Length) { catalog = Instantiate(catalog); catalog.landscape = new TextAsset(File.ReadAllText(args[k + 1])); }
#endif
#endif
            World = new ParkWorld(catalog, sheet, spec, transform, lens, sun);
            view = MakeView();
            sound = new ParkSound(gameObject, catalog, spec);
            Enter(Preferences.trial, true);
            hud = new ParkHud(document.rootVisualElement, catalog.style, this);
            gestures = new WorldGestures(view, hud.BlocksWorld, Tap);
            started = true;
#if UNITY_ANDROID && DEVELOPMENT_BUILD && PARK_PHONE_DIAGNOSTIC && !UNITY_EDITOR
            gameObject.AddComponent<ParkPhoneProbe>().Begin(this, fingerprint);
#else
            ResumeReminder();
            k = Array.IndexOf(args, "-park-photos");       // the factory follows a game it may not photograph from outside
            if (k >= 0 && k + 3 < args.Length) StartCoroutine(Photos(args[k + 1], int.Parse(args[k + 2]), float.Parse(args[k + 3], System.Globalization.CultureInfo.InvariantCulture)));
#if UNITY_EDITOR || PARK_REVIEW
            int r = Array.IndexOf(args, "-park-review");
            if (r >= 0 && r + 1 < args.Length) gameObject.AddComponent<ParkReview>().Begin(this, args[r + 1]);
            r = Array.IndexOf(args, "-park-landscape");
            if (r >= 0 && r + 1 < args.Length) gameObject.AddComponent<LandscapeReview>().Begin(this, args[r + 1]);
#endif
#endif
        }

        static System.Collections.IEnumerator Photos(string where, int count, float every)
        {
            Directory.CreateDirectory(where);
            float start = Time.realtimeSinceStartup;
            for (int i = 1; i <= count; i++)
            {
                while (Time.realtimeSinceStartup < start + i * every - .5f) yield return null;
                yield return new WaitForEndOfFrame();
                var t = ScreenCapture.CaptureScreenshotAsTexture();
                string path = Path.Combine(where, $"{i:00}.png");
                File.WriteAllBytes(path + ".tmp", t.EncodeToPNG());      // read by another program: never half written
                File.Move(path + ".tmp", path);
                Destroy(t);
            }
        }

        internal bool ExpectsInformation => World.Information.HasValue;
        Bounds park;      // where the camera may go when no sheet is open

        TycoonCamera MakeView()
        {
            float x0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            foreach (var z in spec.zones) { x0 = Mathf.Min(x0, z.x0); x1 = Mathf.Max(x1, z.x1); z1 = Mathf.Max(z1, z.z1); }
            park.SetMinMax(new Vector3(x0, 0, spec.parking.z - 17 + spec.parking.levels[0].South), new Vector3(x1, 0, z1));
            // The same ground axes drive the first frame, reset, zoom and sheet focus.
            const float tilt = OpeningView.Pitch, yaw = OpeningView.Yaw;
            var turn = Quaternion.Euler(0, yaw, 0);
            Vector3 right = turn * Vector3.right, forward = turn * Vector3.forward;
            float sin = Mathf.Sin(tilt*Mathf.Deg2Rad), cos = Mathf.Cos(tilt*Mathf.Deg2Rad);
            float left = float.MaxValue, bottom = float.MaxValue, top = float.MinValue, far = float.MinValue;
            void Include(float x, float z, float w, float d, float h)
            {
                float u = x*right.x + z*right.z, v = x*forward.x + z*forward.z;
                float du = (w*Mathf.Abs(right.x)+d*Mathf.Abs(right.z))*.5f;
                float dv = (w*Mathf.Abs(forward.x)+d*Mathf.Abs(forward.z))*.5f;
                left = Mathf.Min(left,u-du); far = Mathf.Max(far,u+du);
                bottom = Mathf.Min(bottom,(v-dv)*sin); top = Mathf.Max(top,(v+dv)*sin + h*cos);
            }
            foreach (var f in spec.facilities)
            {
                if (f.openLevel <= 0) continue;
                Include(f.x, f.z, f.width, f.depth, f.height);
                // Keep the entire stroke of a rising ride below the counters.
                var peak = OpeningPeak(f);
                top = Mathf.Max(top, Vector3.Dot(peak, forward)*sin + peak.y*cos);
            }
            if (World.Information is Bounds info) Include(info.center.x,info.center.z,info.size.x,info.size.z,info.size.y);
            var p = spec.parking;
            var l = p.levels[0];
            Include(p.x + (l.west + l.east)*.5f, p.z + (l.South+5.7f)*.5f, l.east-l.west, 5.7f-l.South, 2);
            // Reserve room for the bottom bar, and the currencies above the first ride.
            float aspect = Mathf.Max(.1f,lens.aspect);
            float width = Mathf.Max(29, far-left+1.6f, (top-bottom)*aspect/.795f);
            var home = right*((left+far)*.5f) + forward*((top+bottom)*.5f - .012f*width/aspect)/sin;
            home += World.Skyline.Reframe(right,forward);
            float overview = Mathf.Max(width, Mathf.Clamp((x1-x0)*1.38f,66,128));
            return new TycoonCamera(lens,park,tilt,yaw,home,width,9,overview);
        }

        internal Vector3 OpeningPeak(FacilitySpec f)
        {
            var s = Array.Find(sheet.stages, a => a.id == f.id && a.level == f.openLevel);
            // Local bounds already use Unity axes. With negative yaw the upper left
            // corner on the far side projects highest on screen.
            var peak = s?.boite != null && s.boite.Length >= 6
                ? new Vector3(f.x + s.boite[0], s.boite[4], f.z + s.boite[5])
                : new Vector3(f.x, f.height, f.z);
            if (s?.mobiles == null) return peak;
            var up = Quaternion.Euler(OpeningView.Pitch, OpeningView.Yaw, 0) * Vector3.up;
            foreach (var m in s.mobiles)
            {
                if (m.sorte != "elevation" || m.volume == null || m.volume.Length < 6) continue;
                var at = new Vector3(f.x + m.volume[0], m.volume[4] + m.vitesse, f.z + m.volume[5]);
                if (Vector3.Dot(at - peak, up) > 0) peak = at;
            }
            return peak;
        }

        // ------------------------------------------------------------ profiles and saves
        string Slot(bool trial) => Path.Combine(folder, trial ? "essai" : "partie");

        void Enter(bool trial, bool initial = false)
        {
            store?.Dispose();
            store = new RevisionStore(Slot(trial));
            ParkSession next = null;
            try { next = store.Load(text => new ParkSession(spec, JsonUtility.FromJson<ParkState>(text))); }
            catch (InvalidDataException e)
            {
                // Unreadable copies are set aside, never erased, and a new park can be saved.
                Debug.LogWarning(e.Message);
                store.Dispose();
                foreach (string file in Directory.GetFiles(Slot(trial), "*.sav")) File.Move(file, file + "." + Utc + ".illisible");
                store = new RevisionStore(Slot(trial));
                store.Load<ParkSession>(_ => null);
            }
            Session = next ?? ParkPanorama.Open(spec);
            emptyFirstFrame = Session.State.opening && Session.State.cars.Count == 0 && Session.Visitors.Count == 0;
            // Two players never meet the same first cars. A scripted run (-park-save) keeps the seed the bench knows.
            if (next == null && Array.IndexOf(Environment.GetCommandLineArgs(), "-park-save") < 0) Session.State.seed ^= (uint)DateTime.UtcNow.Ticks | 1u;
            if (Session.State.seed == 0) Session.State.seed = 1;
            Session.Unlimited = trial;
            Preferences.trial = trial;
            if (string.IsNullOrEmpty(Session.State.name)) Session.State.name = Label(spec.title);
            Session.Changed += Heard;
            long credit = initial ? Session.CreditAbsence(Utc) : 0;
            if (!initial) Session.MarkTime(Utc);
            SaveError = store.Recovered ? "Copie précédente récupérée." : "";
            accumulator = sinceSave = 0;
            target = followPlace = followed = -1;
            absence = Session.Wallet.baseCash == 0 ? credit : 0;
            if (credit > 0) Save(false);
        }

        long absence;
        static string Label(string s) => s.Length <= HudText.NameLength ? s : s.Substring(0, HudText.NameLength).Trim();
        static long Utc => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public bool Save(bool show)
        {
            if (Maximum) return true;
            try
            {
                Session.MarkTime(Utc);
                store.Save(JsonUtility.ToJson(Session.State));
                SaveError = "";
                sinceSave = 0;
                if (show) hud.Notify("Partie enregistrée");
                return true;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                SaveError = "Sauvegarde impossible. Libère de l’espace.";
                if (show) hud?.Notify(SaveError);
                return false;
            }
        }

        // The player's own park waits in memory, already saved; the full one leaves no trace on disk.
        ParkSession waiting;
        public bool Maximum => waiting != null;

        public void ToggleMaximum()
        {
            if (!Maximum && !Save(false)) { hud.Notify(SaveError); return; }
            TycoonNotifications.Cancel();
            Session.Changed -= Heard;
            if (Maximum) { Session = waiting; waiting = null; }
            else
            {
                var full = ParkSession.Complete(spec);
                full.State.name = Session.State.name;
                full.State.reducedMotion = Session.State.reducedMotion;
                waiting = Session;
                Session = full;
            }
            Session.Changed += Heard;
            accumulator = sinceSave = 0;
            target = followPlace = followed = -1;
            hud.NewSession();
            view.Reset(Session.State.reducedMotion);
            hud.Notify(Maximum ? "Tout au maximum" : Session.Unlimited ? "Profil Essai" : "Partie normale");
        }

        public void SwitchProfile()
        {
            if (Maximum) { ToggleMaximum(); return; }
            if (!Save(false)) { hud.Notify(SaveError); return; }
            TycoonNotifications.Cancel();
            Enter(!Preferences.trial);
            KeepPreferences();
            hud.NewSession();
            hud.Notify(Session.Unlimited ? "Profil Essai" : "Partie normale");
        }

        public void ResetProfile()
        {
            if (Maximum) return;
            var kept = Session;
            var next = ParkPanorama.Open(spec);
            next.Unlimited = kept.Unlimited;
            next.State.name = Label(spec.title);
            next.State.reducedMotion = kept.State.reducedMotion;
            var wallet = kept.Wallet.Copy();
            wallet.NewSeason();
            wallet.queue = kept.UnservedGroup;
            next.State.wallet = wallet;
            if (!ReplaceSession(next)) return;
            TycoonNotifications.Cancel();
            hud.NewSession();
            view.Reset(Session.State.reducedMotion);
        }

        void ReadPreferences()
        {
            string path = Path.Combine(folder, "reglages.json");
            try { if (File.Exists(path)) Preferences = JsonUtility.FromJson<ParkPreferences>(File.ReadAllText(path)) ?? new ParkPreferences(); }
            catch (Exception e) { Debug.LogWarning("Réglages illisibles, valeurs d'origine · " + e.Message); }
        }

        public void KeepPreferences()
        {
            try
            {
                Directory.CreateDirectory(folder);
                string path = Path.Combine(folder, "reglages.json"), draft = path + ".tmp";
                File.WriteAllText(draft, JsonUtility.ToJson(Preferences));
                if (File.Exists(path)) File.Replace(draft, path, null); else File.Move(draft, path);
            }
            catch (IOException e) { Debug.LogException(e); }
        }

        // ------------------------------------------------------------ player actions
        public bool Purchase(ParkOffer offer)
        {
            if (!Session.Buy(offer)) { sound.Play("refus"); return false; }
            sound.Play("achat");
            Session.State.hintSeen = true;
            hud.Changed();
            sinceSave = Mathf.Max(sinceSave, 8);
            return true;
        }

        public bool Boost(ParkSession.BoostQuote quote)
        {
            if (!Session.BuyBoost(quote)) return false;
            sound.Play("objectif");
            Save(false);
            return true;
        }

        // Keep the map, the active profile and every paid grant until the replacement is durable.
        bool ReplaceSession(ParkSession candidate)
        {
            var kept = Session;
            Session = candidate;
            if (!Save(false))
            {
                Session = kept;
                hud.Notify(SaveError);
                return false;
            }
            kept.Changed -= Heard;
            Session.Changed += Heard;
            accumulator = 0;
            emptyFirstFrame = Session.State.opening && Session.State.cars.Count == 0 && Session.Visitors.Count == 0;
            target = followPlace = followed = -1;
            return true;
        }

        public bool StartSeason()
        {
            if (Maximum || !Session.CanStartSeason) return false;
            var state = JsonUtility.FromJson<ParkState>(JsonUtility.ToJson(Session.State));
            var candidate = new ParkSession(spec, state) { Unlimited = Session.Unlimited };
            if (!candidate.StartSeason() || !ReplaceSession(candidate)) return false;
            Heard(new ParkEvent(ParkEventKind.Season, Session.State.season));
            view.Reset(Session.State.reducedMotion);
            return true;
        }

        void Heard(ParkEvent e)
        {
            switch (e.Kind)
            {
                case ParkEventKind.Sale: if (e.Coins > 0) hud?.Sold(); return;      // receipts are silent: the wallet moves
                case ParkEventKind.Opened: sound.Play("ouverture"); break;
                case ParkEventKind.Goal: sound.Play("objectif"); hud?.Notify("Objectif atteint · +" + ParkHud.Money(e.Coins)); break;
                case ParkEventKind.Season: sound.Play("objectif"); hud?.Notify("Saison " + (Session.State.season + 1)); break;
            }
            hud?.Changed();
        }

        internal string Look(string id)
        {
            if (sheet.looks != null) foreach (var l in sheet.looks) if (l.id == id) return l.icon;
            return "Ticket";
        }

        // Following a guest: the next one in the same place takes over when the first goes home.
        int followed = -1, followPlace = -1;
        public bool Following => followPlace >= 0;

        public void Follow(int facility)
        {
            hud.CloseSheet();
            target = -1;
            followPlace = facility;
            followed = -1;
            view.Aim(view.Center, 15, Session.State.reducedMotion);
        }

        public void StopFollow() { if (!Following) return; followPlace = followed = -1; hud.Changed(); }

        void Accompany(float delta)
        {
            if (!Following) return;
            Visitor v = null;
            foreach (var x in Session.Visitors) if (x.id == followed) v = x;
            if (v == null)
            {
                foreach (var x in Session.Visitors) if (x.goal == followPlace && !x.leaving) { v = x; if (x.phase != Phase.Walk) break; }
                followed = v?.id ?? -1;
            }
            if (v != null && World.Crowd.Position(v.id, out var at)) view.Follow(at, delta);
            hud.Followed(v, spec);
        }

        void Tap(Vector2 point)
        {
            if (Following || hud.Market.Blocking) return;
            if (hud.FreeMap && World.OnEvent(lens.ScreenPointToRay(point))) { hud.Market.OpenOffer(); return; }
            switch (World.Pick(Session, lens.ScreenPointToRay(point), out int i))
            {
                case ParkWorld.Target.Facility: Select(i); break;
                case ParkWorld.Target.Parking: SelectParking(); break;
                case ParkWorld.Target.Information:
                    Look(ParkWorld.Target.Information, i);
                    hud.OpenPlaces();
                    break;
            }
        }

        public void Select(int i) { Look(ParkWorld.Target.Facility, i); hud.ShowFacility(i); }
        public void SelectParking() { Look(ParkWorld.Target.Parking, 0); hud.ShowParking(); }
        public void SelectZone(int k) { Look(ParkWorld.Target.Zone, k); hud.ShowZone(k); }
        void Look(ParkWorld.Target kind, int i) { targetKind = kind; target = i; aimed = -1; sound.Play("clic"); gestures?.Cancel(); }
        public void Deselect()
        {
            target = -1;
            // The extra room given to a sheet goes away with it.
            view.Limits = park;
            Vector3 back = park.ClosestPoint(view.Center);
            if ((back - view.Center).sqrMagnitude > .01f) view.Aim(back, view.Width, Session.State.reducedMotion);
        }
        public void Recenter() => view.Reset(Session.State.reducedMotion);

        // A land just bought: the camera goes to the crossroads that opens there.
        public void ShowLand(int k)
        {
            reached = -1;
            Reach();
            var n = spec.nodes[Session.FirstNode(k)];
            view.Aim(new Vector3(n.x, 0, n.z), 36, Session.State.reducedMotion);
        }

        // The camera follows the park as it grows: there is only forest to see beyond.
        int reached = -1;
        void Reach()
        {
            if (reached == World.Land.Version) return;
            reached = World.Land.Version;
            var o = World.Land.Opened;
            float z1 = o.yMax;
            for (int k = 0; k < Session.State.zones; k++) z1 = Mathf.Max(z1, spec.nodes[Session.FirstNode(k)].z);
            float half = Mathf.Max(12, spec.parking.shuttleX < 0 ? -spec.parking.shuttleX : spec.parking.shuttleX);
            var limits = new Bounds();
            float west = Mathf.Min(spec.parking.x + LotLevel.west, -half, SoilWest());
            float east = Mathf.Max(spec.parking.x + LotLevel.east, half, SoilEast());
            limits.SetMinMax(new Vector3(west, 0, spec.parking.z - 17 + LotLevel.South), new Vector3(east, 0, z1));
            park = limits;
            if (target < 0) view.Limits = park;
        }

        float SoilWest() { float x = 0; for (int i = 0; i < spec.facilities.Length; i++) if (Session.Raised(i)) x = Mathf.Min(x, spec.facilities[i].x - spec.facilities[i].width * .5f); return x; }
        float SoilEast() { float x = 0; for (int i = 0; i < spec.facilities.Length; i++) if (Session.Raised(i)) x = Mathf.Max(x, spec.facilities[i].x + spec.facilities[i].width * .5f); return x; }

        // A place that is still forest is never shown on the map, not even by moving the camera there.
        bool Unseen => targetKind == ParkWorld.Target.Zone || targetKind == ParkWorld.Target.Facility && !Session.Raised(target);

        // The car park as it is today.
        ParkingLevel LotLevel => spec.parking.levels[Session.State.parkingLevel - 1];
        Vector3 Lot => new Vector3(spec.parking.x + (LotLevel.west + LotLevel.east) * .5f, 0, spec.parking.z + (LotLevel.South + 7) * .5f);
        float LotWidth => Mathf.Max(LotLevel.east - LotLevel.west, (5 - LotLevel.South) * .72f);     // a deep car park needs a wider view too

        // The building stays visible above its sheet, whatever the height of the sheet.
        void Frame()
        {
            if (target < 0 || !hud.IsOpen || Unseen) return;
            float cover = hud.Cover;
            if (cover <= .05f || Mathf.Abs(cover - aimed) < .015f) return;
            aimed = cover;
            var (at, width, tall) = Subject();
            float height = width / Mathf.Max(.1f, lens.aspect);
            // What fits in the strip left above the sheet also limits the zoom.
            float strip = height * (1 - cover) * .8f;
            if (strip < tall) { width *= tall / strip; height = width / Mathf.Max(.1f, lens.aspect); }
            Vector3 up = Quaternion.Euler(0, OpeningView.Yaw, 0) * Vector3.forward / Mathf.Sin(OpeningView.Pitch * Mathf.Deg2Rad);
            var limits = park;
            // The camera is constrained to ground level. Project the height of the subject
            // as well, otherwise the crown of a tall ride disappears behind the counters.
            var aim = new Vector3(at.x, 0, at.z) + up * (at.y * Mathf.Cos(OpeningView.Pitch * Mathf.Deg2Rad) - height * cover * .5f);
            limits.Encapsulate(aim);
            view.Limits = limits;
            view.Aim(aim, width, Session.State.reducedMotion);
        }

        (Vector3 center, float width, float height) Subject()
        {
            if (targetKind == ParkWorld.Target.Facility)
            {
                var f = spec.facilities[target];
                return (new Vector3(f.x, f.height * .5f, f.z), Mathf.Max(15, f.width * 1.35f), f.depth * .72f + f.height * .7f);
            }
            if (targetKind == ParkWorld.Target.Information && World.Information is Bounds box)
                return (box.center, 15, box.size.z * .72f + box.size.y * .7f);
            return (Lot, Mathf.Max(LotWidth + 3, 24), 13);
        }

        // Review: the place the sheet talks about is really visible above it.
        internal bool Framed()
        {
            if (target < 0 || Unseen) return true;
            var p = lens.WorldToViewportPoint(Subject().center);
            return p.x > .15f && p.x < .85f && p.y > hud.Cover && p.y < .97f;
        }

        // ------------------------------------------------------------ one image
        internal float Speed = 1;     // review only: the player always sees ×1

        void Update()
        {
            if (!started) return;
            float delta = Mathf.Min(Time.unscaledDeltaTime, .1f);
            bool reduced = Session.State.reducedMotion;
            Vector3 before = view.Center;
            gestures.Poll(hud.IsOpen || hud.Market.Blocking);
            if (Following && (view.Center - before).sqrMagnitude > 1e-6f) StopFollow();   // a drag always wins
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { if (hud.Market.IsOpen) hud.Market.Back(); else if (hud.IsOpen) hud.Back(); else StopFollow(); }
            Accompany(delta);
            view.Update(delta, reduced);
            Depth();
            // Render the ready, empty park before advancing any simulation ticks.
            if (emptyFirstFrame) { accumulator = 0; emptyFirstFrame = false; }
            else accumulator = Mathf.Min(accumulator + delta * Speed, .27f * Mathf.Max(1, Speed));
            while (accumulator >= ParkSession.StepSeconds)
            {
                Session.Step();
                World.Crowd.Capture(Session);
                accumulator -= ParkSession.StepSeconds;
            }
            World.Draw(Session, accumulator / ParkSession.StepSeconds, delta, reduced, lens, view.Width);
            Reach();
            sound.Update(Preferences, Session, view.Center, view.Width, delta);
            hud.Market.Landed = World.Stopped;
            hud.Market.BayFree = Session.HasEvent && Session.State.coachEnd==0 &&
                (Session.State.coachArrival==0 || Session.Tick >= Session.State.coachArrival);
            hud.Market.Tick(delta,Utc,hud.FreeMap,Maximum,reduced);
            hud.Refresh(lens);
            Frame();
            if (absence > 0) { hud.Notify("Pendant ton absence · +" + ParkHud.Money(absence)); absence = 0; }
            sinceSave += delta;
            if (sinceSave > 10) { sinceSave = 0; Save(false); }
        }

        // Tight clip planes: the shadow map only covers what is on the screen.
        void Depth()
        {
            float distance = Mathf.Max(104, view.Width * 1.04f), half = lens.orthographicSize / Mathf.Tan(OpeningView.Pitch * Mathf.Deg2Rad) + 14;
            lens.nearClipPlane = Mathf.Max(.1f, distance - half);
            lens.farClipPlane = distance + half;
            QualitySettings.shadowDistance = distance + half;
        }

        void OnApplicationPause(bool paused)
        {
            if (!started) return;
            AudioListener.pause = paused;
            if (paused)
            {
                hud.CancelInput();
                gestures.Cancel();
                if (Save(false)) ScheduleReminder();
                return;
            }
            if (!Maximum)
            {
                long earned = Session.CreditAbsence(Utc);
                absence = Session.Wallet.baseCash == 0 ? earned : 0;
                if (earned > 0) Save(false);
            }
            ResumeReminder();
        }

        string ReminderProfile => FormattableString.Invariant($"{spec.id}:partie:{Session.State.season}");
        string ReminderDestination(ParkOffer offer) =>
            FormattableString.Invariant($"{spec.facilities[offer.Index].id}:{offer.Level}");

        void ScheduleReminder()
        {
            if (!TycoonNotifications.Supported || Maximum || !TycoonNotifications.Enabled) return;
            var slot = TycoonNotifications.NextSlot(DateTimeOffset.Now);
            if (Session.NextAbsenceUpgrade(slot.ToUnixTimeSeconds()) is not ParkOffer offer) return;

            var facility = spec.facilities[offer.Index];
            TycoonNotifications.Schedule(ReminderProfile, ReminderDestination(offer),
                $"{facility.label} au niveau {offer.Level + 1} ?", "Tes gains couvrent l’amélioration.", slot);
        }

        void ResumeReminder()
        {
            if (!TycoonNotifications.Supported) return;
            bool tapped = TycoonNotifications.TryTakeRoute(out string profile, out string destination);
            TycoonNotifications.Cancel();
            if (!tapped || Maximum || Session.Unlimited || profile != ReminderProfile) return;

            for (int i = 0; i < spec.facilities.Length; i++)
            {
                var offer = Session.Quote(Upgrade.Level, i);
                if (!offer.Available || offer.Level == 0 || destination != ReminderDestination(offer)) continue;
                Select(i);
                return;
            }
        }

#if UNITY_EDITOR || PARK_REVIEW
        // The player computes its opening framing at startup. A window resize
        // alone keeps the original home. Re-evaluate the startup calculation
        // on this lens and retain it until the asynchronous capture completes.
        internal TycoonCamera ReviewOpening(TycoonCamera restore = null)
        {
            var previous = view;
            view = restore ?? MakeView();
            view.Draw();
            return previous;
        }

        // Render an isolated queue through the normal player. Maximum keeps the trial
        // transient, even if an autosave is due while the motion is under inspection.
        internal void ReviewQueue(ParkSession trial)
        {
            if (!UnderReview || (trial == null) != Maximum)
                throw new InvalidOperationException("Profil de contrôle inattendu");
            if (trial != null) { waiting = Session; Session = trial; }
            else { Session = waiting; waiting = null; }
            accumulator = 0;
            target = followPlace = followed = -1;
            hud.NewSession();
            World.Crowd.Capture(Session);
        }
#endif
        internal bool UnderReview;
        void OnApplicationFocus(bool focused) { if (started && !focused && !UnderReview) { hud.CancelInput(); gestures.Cancel(); } }
        void OnApplicationQuit() { if (started) Save(false); }

        void OnDestroy()
        {
            hud?.Market?.Dispose();
            gestures?.Dispose();
            World?.Dispose();
            store?.Dispose();
        }
    }
}
