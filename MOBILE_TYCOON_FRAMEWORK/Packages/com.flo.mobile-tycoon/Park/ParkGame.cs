using System;
using System.IO;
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
        bool started;

        public ParkSession Session { get; private set; }
        public ParkWorld World { get; private set; }
        public ParkPreferences Preferences { get; private set; } = new ParkPreferences();
        public string SaveError { get; private set; } = "";
        public bool Ready => started;
        public bool Away => view.Away;
        internal ParkHud Hud => hud;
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
            World = new ParkWorld(catalog, sheet, spec, transform, lens, sun);
            view = MakeView();
            sound = new ParkSound(gameObject, catalog, spec);
            Enter(Preferences.trial, true);
            hud = new ParkHud(document.rootVisualElement, catalog.style, this);
            gestures = new WorldGestures(view, hud.BlocksWorld, Tap);
            started = true;
#if UNITY_EDITOR || PARK_REVIEW
            int r = Array.IndexOf(args, "-park-review");
            if (r >= 0 && r + 1 < args.Length) gameObject.AddComponent<ParkReview>().Begin(this, args[r + 1]);
            r = Array.IndexOf(args, "-park-landscape");
            if (r >= 0 && r + 1 < args.Length) gameObject.AddComponent<LandscapeReview>().Begin(this, args[r + 1]);
#endif
        }

        internal bool ExpectsInformation => catalog.Model("point-information") != null || Array.Exists(sheet.decor, d => d.m == "point-information");
        Bounds park;      // where the camera may go when no sheet is open

        TycoonCamera MakeView()
        {
            float x0 = float.MaxValue, x1 = float.MinValue, z1 = float.MinValue;
            foreach (var z in spec.zones) { x0 = Mathf.Min(x0, z.x0); x1 = Mathf.Max(x1, z.x1); z1 = Mathf.Max(z1, z.z1); }
            park.SetMinMax(new Vector3(x0, 0, spec.parking.z - 17 + spec.parking.levels[0].South), new Vector3(x1, 0, z1));
            var gate = spec.facilities[0];
            foreach (var f in spec.facilities) if (f.role == "entrance") gate = f;
            // The first view holds everything that is open on day one, not only the gate.
            var right = Quaternion.Euler(0, Yaw, 0) * Vector3.right;
            float from = float.MaxValue, to = float.MinValue;
            foreach (var f in spec.facilities)
            {
                if (f.openLevel <= 0) continue;
                float at = f.x * right.x + f.z * right.z, half = (f.width * Mathf.Abs(right.x) + f.depth * Mathf.Abs(right.z)) * .5f;
                from = Mathf.Min(from, at - half); to = Mathf.Max(to, at + half);
            }
            if (World.Information is Bounds info)
            {
                float at = Vector3.Dot(info.center, right);
                float infoReach = info.extents.x * Mathf.Abs(right.x) + info.extents.z * Mathf.Abs(right.z);
                from = Mathf.Min(from, at - infoReach);
                to = Mathf.Max(to, at + infoReach);
            }
            var lot = spec.parking.levels[0];
            float mid = (spec.parking.x + (lot.west + lot.east) * .5f) * right.x + spec.parking.z * right.z, reach = ((lot.east - lot.west) * Mathf.Abs(right.x) + 10 * Mathf.Abs(right.z)) * .5f;
            from = Mathf.Min(from, mid - reach); to = Mathf.Max(to, mid + reach);
            // From the car park at the bottom of the screen to the first buildings: where people come from is the first thing to see.
            float width = Mathf.Clamp(to - from + 2, 31, 42), deep = width / Mathf.Max(.1f, lens.aspect) / Mathf.Sin(46 * Mathf.Deg2Rad);
            var home = new Vector3(gate.x, 0, Mathf.Max(spec.parking.z + lot.South - 2 - deep * .13f + deep * .5f, spec.parking.z + 20));
            if (to > from) home += right * ((from + to) * .5f - Vector3.Dot(home, right));
            float overview = Mathf.Clamp((x1 - x0) * 1.38f, 66, 128);
            return new TycoonCamera(lens, park, 46, Yaw, home, width, 9, overview);
        }

        const float Yaw = -11.5f;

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
            Session = next ?? new ParkSession(spec);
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
            Enter(!Preferences.trial);
            KeepPreferences();
            hud.NewSession();
            hud.Notify(Session.Unlimited ? "Profil Essai" : "Partie normale");
        }

        public void ResetProfile()
        {
            if (Maximum) return;
            var kept = Session;
            var next = new ParkSession(spec) { Unlimited = kept.Unlimited };
            next.State.name = Label(spec.title);
            next.State.reducedMotion = kept.State.reducedMotion;
            var wallet = kept.Wallet.Copy();
            wallet.NewSeason();
            wallet.queue = kept.UnservedGroup;
            next.State.wallet = wallet;
            if (!ReplaceSession(next)) return;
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
                case ParkEventKind.Sale: hud?.Sold(); return;      // receipts are silent: the wallet moves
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
            Vector3 up = Quaternion.Euler(0, -11.5f, 0) * Vector3.forward / Mathf.Sin(46 * Mathf.Deg2Rad);
            var limits = park;
            limits.Encapsulate(new Vector3(at.x, 0, at.z) - up * height * cover * .5f);
            view.Limits = limits;
            view.Aim(new Vector3(at.x, 0, at.z) - up * (height * cover * .5f), width, Session.State.reducedMotion);
        }

        (Vector3 center, float width, float height) Subject()
        {
            if (targetKind == ParkWorld.Target.Facility)
            {
                var f = spec.facilities[target];
                return (new Vector3(f.x, f.height * .3f, f.z), Mathf.Max(15, f.width * 1.35f), f.depth * .72f + f.height * .7f);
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
            accumulator = Mathf.Min(accumulator + delta * Speed, .27f * Mathf.Max(1, Speed));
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
            float distance = Mathf.Max(104, view.Width * 1.04f), half = lens.orthographicSize / Mathf.Tan(46 * Mathf.Deg2Rad) + 14;
            lens.nearClipPlane = Mathf.Max(.1f, distance - half);
            lens.farClipPlane = distance + half;
            QualitySettings.shadowDistance = distance + half;
        }

        void OnApplicationPause(bool paused)
        {
            if (!started) return;
            AudioListener.pause = paused;
            if (paused) { hud.CancelInput(); gestures.Cancel(); Save(false); }
            else if (!Maximum)
            {
                long earned = Session.CreditAbsence(Utc);
                absence = Session.Wallet.baseCash == 0 ? earned : 0;
                if (earned > 0) Save(false);
            }
        }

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
