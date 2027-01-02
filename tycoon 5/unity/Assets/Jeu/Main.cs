// Assemble la partie : horloge, gestes, sauvegardes, profils. Équivalent de js/main.js.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UIElements;
using FontAsset = UnityEngine.TextCore.Text.FontAsset;
using AtlasPopulationMode = UnityEngine.TextCore.Text.AtlasPopulationMode;

namespace Orbitri
{
    [Serializable] public sealed class Options { public string name = "Orbitri"; public double music = .4, effects = .7; public bool calm, big, particles = true, unlimited, offers = true; }

    public sealed class Main : MonoBehaviour
    {
        // remplis par Editor/Build.cs quand il crée la scène
        public Material Station;
        public PanelSettings Panel;
        public StyleSheet Style;

        static readonly Site S = Site.Main;
        const int HZ = Site.HZ;
        public Options Options = new Options();
        public Session Game { get; private set; }
        public World World { get; private set; }
        public CameraRig Cam { get; private set; }
        public Sound Sound { get; private set; }
        public Hud Hud { get; private set; }
        public Overlay Over { get; private set; }
        public Stage Stage { get; private set; }
        public bool Showcase { get; private set; }
        public bool SavedNow, SaveFailed;
        public string Chosen;
        public string Folder { get; private set; }
        public float Ratio { get; private set; } = 1;
        public double Elapsed { get; private set; }
        public float LastWheel { get; private set; }
        FolderDisk disk; Store store; Session real;
        Camera eye; CommandBuffer show;
        double acc, sec, quarter, slow, thin = 1, paced = 4;
        int beat, width, height, toFrame = What.None, frameIn; Rect safe;
        bool ready, manual;

        public static long Now() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        static string Argument(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

        void Start()
        {
            string capture = Argument("-capture"); manual = capture != null;
            Folder = Argument("-partie") ?? (manual ? Path.Combine(capture, "partie") : Application.persistentDataPath);
            Application.targetFrameRate = manual ? 120 : 60; QualitySettings.vSyncCount = manual ? 0 : 1;   // contrôle automatique : sans attendre l’écran, mais assez lent pour que les feuilles finissent de glisser
            Input.multiTouchEnabled = true;
            Window();
            try { Boot(); } catch (Exception e) { Debug.LogException(e); Hud?.Halt("Orbitri n’a pas pu démarrer. Relancez le jeu."); }
            if (manual) gameObject.AddComponent<Capture>().Run(this, capture);
        }
        // Réglages Système > Accessibilité > Affichage > Réduire les animations. `-calme 0|1` l'impose pour un essai.
        public static bool Calm()
        {
            string set = Argument("-calme"); if (set != null) return set == "1";
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
            try { return Ask(Send(objc_getClass("NSWorkspace"), sel_registerName("sharedWorkspace")), sel_registerName("accessibilityDisplayShouldReduceMotion")); } catch (Exception) { return false; }
#else
            return false;
#endif
        }
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        const string OBJC = "/usr/lib/libobjc.A.dylib";
        [DllImport(OBJC)] static extern IntPtr objc_getClass(string name);
        [DllImport(OBJC)] static extern IntPtr sel_registerName(string name);
        [DllImport(OBJC, EntryPoint = "objc_msgSend")] static extern IntPtr Send(IntPtr to, IntPtr what);
        [DllImport(OBJC, EntryPoint = "objc_msgSend")] [return: MarshalAs(UnmanagedType.I1)] static extern bool Ask(IntPtr to, IntPtr what);
#endif
        void Boot()
        {
            disk = new FolderDisk(Folder);
            Options.calm = Calm();   // au premier lancement, comme prefers-reduced-motion sur le web ; un réglage déjà enregistré l’emporte
            try { string o = disk.Get("orbitri.reglages"); if (!string.IsNullOrEmpty(o)) { var read = new Options(); JsonUtility.FromJsonOverwrite(o, read); Options = read; } } catch (Exception) { /* réglages illisibles : valeurs d'origine */ }
            Options.name = Name(Options.name); Options.music = Math.Max(0, Math.Min(1, Options.music)); Options.effects = Math.Max(0, Math.Min(1, Options.effects));
            Fonts();
            Stage = new Stage(Station); World = new World(Stage); Cam = new CameraRig(); Sound = new GameObject("Son", typeof(AudioSource)).AddComponent<Sound>();
            gameObject.AddComponent<AudioListener>(); eye = GetComponent<Camera>(); show = new CommandBuffer { name = "Affichage" }; eye.AddCommandBuffer(CameraEvent.AfterEverything, show);
            StartGame();
            var document = gameObject.AddComponent<UIDocument>(); document.panelSettings = Panel;
            var root = document.rootVisualElement; root.styleSheets.Add(Style); root.style.flexGrow = 1;
            var top = new VisualElement(); root.Add(top);
            Hud = new Hud(this, top); Over = new Overlay(Hud.Over); Apply(); Gestures(); Size(); Hud.Update();
            if (store.Lost) Hud.Toast(Node.E("words", Node.T("note-word", "Sauvegarde illisible : nouvelle partie")));
            ready = true; if (Game.State.Wallet.Base > 0) Open("retour");
        }
        // La police arrondie du système, dans les graisses de la feuille de style web ; Arial Rounded sinon.
        static void Fonts()
        {
            const string round = "/System/Library/Fonts/SFNSRounded.ttf", arial = "/System/Library/Fonts/Supplemental/Arial Rounded Bold.ttf";
            FontAsset Load(string file, int face) { if (!File.Exists(file)) return null; try { return Read(file, face); } catch (Exception) { return null; } }
            var spare = Load(arial, 0);
            foreach (var (weight, instance) in new[] { (700, 8), (800, 9), (900, 10), (801, 9), (901, 10) })
            {
                var f = Load(round, instance << 16) ?? Load(round, 0) ?? spare; if (f == null) continue;
                if (weight % 10 == 1) Align(f); if (spare != null && f != spare) f.fallbackFontAssetTable = new List<FontAsset> { spare };
                Dress.Font(weight, FontDefinition.FromSDFFont(f));
            }
        }

        // La fabrique publique d'Unity relit la police avant d'avoir noté son chemin : elle se croit illisible et l'écrit au journal.
        // On la fabrique donc figée, puis on l'ouvre une fois le chemin connu. Sans la méthode interne, la fabrique publique sert encore.
        static FontAsset Read(string file, int face)
        {
            var make = typeof(FontAsset).GetMethod("CreateFontAsset", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static, null,
                new[] { typeof(string), typeof(int), typeof(int), typeof(int), typeof(GlyphRenderMode), typeof(int), typeof(int), typeof(AtlasPopulationMode), typeof(bool) }, null);
            if (make == null) return FontAsset.CreateFontAsset(file, face, 72, 9, GlyphRenderMode.SDFAA, 1024, 1024);
            var f = (FontAsset)make.Invoke(null, new object[] { file, face, 72, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Static, true }); if (f == null) return null;
            f.name = Path.GetFileNameWithoutExtension(file) + " " + (face >> 16); f.atlasPopulationMode = AtlasPopulationMode.Dynamic; f.ReadFontAssetDefinition(); return f;
        }

        // chiffres de même largeur (tabular-nums) : une somme qui change ne fait pas trembler l'affichage
        static void Align(FontAsset f)
        {
            f.TryAddCharacters("0123456789"); float wide = 0; var digits = "0123456789".Select(c => f.characterLookupTable.TryGetValue(c, out var q) ? q.glyph : null).Where(g => g != null).ToArray();
            foreach (var g in digits) wide = Mathf.Max(wide, g.metrics.horizontalAdvance);
            foreach (var g in digits) { var m = g.metrics; m.horizontalBearingX += (wide - m.horizontalAdvance) / 2; m.horizontalAdvance = wide; g.metrics = m; }
        }

        // ------------------------------------------------------------- partie
        // Deux profils : la partie normale et la partie « argent illimité ».
        void StartGame()
        {
            store = new Store(disk, Options.unlimited ? "orbitri.essai" : "orbitri.jeu"); Game = store.Load(s => new Session(S, s)) ?? new Session(S);
            Game.Unlimited = Options.unlimited; Game.Absence(Now()); Enter();
        }
        void Enter() { World.Bind(Game); Over?.Clear(); Limits(); }
        void Limits()
        {
            var f = S.Floors.Take(Game.State.Zones).ToArray();
            Cam.Bounds(f.Min(r => r[0]) - 8, -8, Math.Max(f.Max(r => r[2]), S.Pads[Game.State.Pads.Count - 1]) + 1, f.Max(r => r[3]) + 2);
        }
        void Back() { if (Showcase) return; Game.Absence(Now()); if (Game.State.Wallet.Base > 0 && Hud.Page == null) Open("retour"); }
        public bool Save()
        {
            if (Showcase) return true;
            Game.State.Utc = Math.Max(Game.State.Utc, Now()); bool ok = store.Save(Game.State); SaveFailed = !ok; return ok;
        }
        void Keep() { try { disk.Set("orbitri.reglages", JsonUtility.ToJson(Options)); } catch (Exception) { /* rien à faire de plus */ } }
        void Apply()
        {
            var o = Options; Hud?.Root.EnableInClassList("big", o.big); Hud?.Root.EnableInClassList("calm", o.calm); Dress.Rem = o.big ? 19.5f : 16;
            World.Calm = o.calm; World.Name = o.name; World.Particles = o.particles; Sound.Music = o.music; Sound.Effects = o.effects; Sound.Levels(); Game.State.Wallet.Quiet = !o.offers; if (Hud != null) Hud.Size((float)Cam.W, (float)Cam.H, Safe());
        }
        static string Name(string v) { v = Regex.Replace(v ?? "", @"\s+", " ").TrimStart(); if (v.Length > 18) v = v.Substring(0, 18); return v == "" ? "Orbitri" : v; }
        public void Rename(string v) { Options.name = Name(v); World.Name = Options.name; Keep(); }
        public void Level(string k, float v) { double n = Math.Round(v * 100) / 100; if (k == "music") Options.music = n; else Options.effects = n; Keep(); Apply(); }

        // ------------------------------------------------------------- taille de l'écran
        // pixels réels par pixel d'interface : la densité de l'écran, tant qu'il reste la largeur d'un téléphone
        float Density(int w, int h)
        {
            if (float.TryParse(Argument("-rapport"), out float set)) return set;   // pour comparer aux images du web, prises au rapport 1
            float dpi = Screen.dpi, least = manual || Application.isMobilePlatform ? 360 : 240, k = Application.isMobilePlatform ? dpi / 160 + .25f : dpi >= 180 ? 2 : 1;
            foreach (float r in new[] { 3f, 2.5f, 2f, 1.5f }) if (r <= k && Mathf.Min(w, h) / r >= least) return r;
            return 1;
        }
        // Unity compte la fenêtre en pixels réels : sur un écran Retina, 486 × 864 donnerait une fenêtre deux fois trop petite.
        void Window()
        {
            if (manual || Application.isMobilePlatform || Screen.fullScreen || Screen.dpi < 180 || Mathf.Min(Screen.width, Screen.height) >= 640) return;
            Screen.SetResolution(Screen.width * 2, Screen.height * 2, FullScreenMode.Windowed);
        }
        Rect Safe() { var s = Screen.safeArea; float h = Screen.height; return Rect.MinMaxRect(s.xMin / Ratio, (h - s.yMax) / Ratio, s.xMax / Ratio, (h - s.yMin) / Ratio); }
        public void Size()
        {
            width = Screen.width; height = Screen.height; safe = Screen.safeArea; Ratio = Density(width, height); if (Panel.scale != Ratio) Panel.scale = Ratio;
            double w = width / (double)Ratio, h = height / (double)Ratio;
            Stage.Size(w, h, Math.Min(2, Ratio) * thin, width, height); Stage.Show(show); Panel.targetTexture = Stage.Final; Cam.Size(w, h); Hud.Size((float)w, (float)h, Safe());
            if (Hud.Page != null && Hud.Page.Name == "fiche") FrameIt(Hud.Page.What);
        }

        // ------------------------------------------------------------- horloge
        void Update()
        {
            if (!ready) return;
            if (Screen.width != width || Screen.height != height || Screen.safeArea != safe) Size();
            if (!manual) { Keys(); Frame(Time.unscaledDeltaTime); }
        }
        public void Frame(double gap)
        {
            double dt = Math.Max(0, Math.Min(.27, gap));
            Elapsed += dt; acc += dt * HZ; int n = 0; while (acc >= 1 && n < 8) { Game.Step(); acc--; n++; } if (acc >= 1) acc = 0;
            Events();
            // la feuille ne prend sa taille qu'après la mise en page : la vue se recale tant que cette taille bouge
            if (toFrame != What.None && Hud.Laid) { var b = World.Whole(toFrame); if (b != null) Cam.Focus(b, Hud.Free(), Options.calm); Cam.Moved = true; if (--frameIn <= 0) toFrame = What.None; }
            Cam.Step(dt); sec += dt; if (sec >= 1) { sec -= 1; Second(); }
            World.Draw(acc, Elapsed, dt, Hud.Page != null && Hud.Page.Name == "fiche" ? Hud.Page.What : What.None);
            Over.Draw(Stage, World, Cam, Hint(), dt, Elapsed, Options.big, Options.calm, Hud.Blocks());
            Stage.Render(Cam, World.Look, Elapsed, Options.calm ? 0 : 1);
            var first = First(); Hud.Mark(first, "Presse plus rapide", first == null ? "" : Numbers.Dec(Game.LineRate(0)) + " → " + Numbers.Dec(Game.LineRate(0, Game.State.Lines[0].Level, 2)) + " objets par min");
            Hud.Money(dt); quarter += dt; if (quarter > .25) { quarter = 0; Hud.Update(); }
            Hud.Step(dt); Sound.Open = Game.OpenCount; Sound.Tick(); if (!manual) Pace(gap);
        }
        // Une machine lente garde la fluidité en réduisant la finesse, jamais la simulation.
        void Pace(double gap) { if (gap > .2) return; slow = slow * .97 + gap * .03; if (Elapsed > paced && slow > .027 && thin > .55) { thin *= .8; paced = Elapsed + 4; Size(); } }
        void Second()
        {
            var s = Game.State; if (Showcase) return;
            s.Utc = Math.Max(s.Utc, Now()); s.Wallet.Second(s.Utc); if (Hud.Page == null) s.Wallet.MapSecond(s.Sorted > 25 && s.Wreck == null && Options.offers);
            if (++beat % 15 == 0) Save();
        }
        void Events()
        {
            if (Game.Events.Count == 0) return; var list = Game.Events.ToArray(); Game.Events.Clear();
            foreach (var e in list)
            {
                World.Event(e);
                switch (e.Type)
                {
                    case "made": Sound.Play("made", e.T); break;
                    case "scan": Sound.Play("scan"); break;
                    case "launch": Over.Add(new V3(S.Pads[e.I], 3.8, Orbitri.Station.PadZ), "+" + Numbers.Num(e.Cash)); Sound.Play("launch"); break;
                    case "built": Sound.Play("built"); break;
                    case "zone": Sound.Play("zone"); Limits(); break;
                    case "goal": { Sound.Play("goal"); var o = S.Goals[e.I]; Hud.Toast(Node.E("tick", Node.I("check", 1.4f)), Node.E("words", Node.T("note-word", o.Text), Node.E("note-line", Node.I("coin", 1.1f), Node.T("note-small", "+" + Numbers.Num(o.Reward))))); break; }
                    case "find": Sound.Play("find"); if (e.First) Hud.Toast(Node.P("shot", World.Photo("find", e.F)), Node.E("words", Node.T("note-word", S.Finds[e.F].Name), Node.E("note-line", Node.I("gem", 1.1f), Node.T("note-small", "+2")))); break;
                    case "season": Limits(); Cam.Recenter(true); Sound.Play("zone"); break;
                }
            }
        }

        // ------------------------------------------------------------- actions
        public void Open(string name, int what = What.None, bool tab = false, bool sure = false) => Hud.Open(new Page { Name = name, What = what, Tab = tab, Sure = sure });
        public void Inspect(int what) { if (Game.State.Hint == 1) Game.State.Hint = 2; Open("fiche", what); FrameIt(what); }
        void FrameIt(int what) { toFrame = what; frameIn = 8; Cam.Moved = true; }
        void Look(double[] box) { toFrame = What.None; if (box != null) Cam.Focus(box, Hud.Free(), Options.calm); Cam.Moved = true; }
        public bool Lead => (Game.State.Hint == 2 || Game.State.Hint < 2 && Hud.Page?.What == 0 && Game.State.Lines[0].Speed == 1) && !Showcase;
        public bool Purchase(Quote q)
        {
            if (q == null || q.Reason != null || !Game.Buy(q)) return false;
            var s = Game.State; if (s.Hint == 2) s.Hint = 3; else if (s.Hint == 3 && q.Kind == "level") s.Hint = 4;
            Sound.Play("buy"); Save();
            if (q.Kind == "zone") { Hud.Close(); var f = S.Floors[q.Level]; Look(new double[] { f[0], 0, f[1], f[2], 2, f[3] }); }
            else if (q.Kind == "level" && What.Line(q.What) && q.Level == 0) { Hud.Close(); Look(World.Whole(q.What)); }
            return true;
        }
        public void Act(string a, string d)
        {
            var w = Game.State.Wallet;
            switch (a)
            {
                case "close": Hud.Close(); break;
                case "center": Cam.Recenter(Options.calm); break;
                case "usine": if (Game.State.Hint == 3) Game.State.Hint = 4; Open(a); break;
                case "boost": case "gems": case "reglages": case "epave": case "orbite": case "aide": case "effacer": SavedNow = false; Open(a); break;
                case "carnet": Open(a); break;
                case "sure": Open("orbite", What.None, false, true); break;
                case "double": if (Game.BuyBoost(Hud.Pages.BoostQuote)) { Sound.Play("built"); Save(); } Hud.Render(); break;
                case "gift": if (w.Gift()) { Sound.Play("find"); Save(); } Hud.Update(); break;
                case "swap": if (Game.Exchange(int.Parse(d), Hud.Pages.Rate)) { Sound.Play("buy"); Save(); } Hud.Update(); break;
                case "take": if (Game.Collect(w.Ticket, int.Parse(d))) { Sound.Play("goal"); Save(); Hud.Close(); } break;
                case "tow": if (Game.CallWreck()) { Hud.Close(); Save(); Look(new double[] { -12, 0, -2, -4, 3, 7 }); } else Hud.Close(); break;
                case "hush": w.Dismiss(); Hud.Update(); break;
                case "leave": if (Game.Leave()) { Hud.Close(); Save(); } break;
                case "flip": Flip(d); break;
                case "showcase": Exhibit(!Showcase); break;
                case "save": SavedNow = Save(); Hud.Render(); break;
                case "wipe": if (Showcase) Exhibit(false); store.Wipe(); StartGame(); Apply(); Hud.Coins = -1; Hud.Close(); Cam.Recenter(true); Save(); break;
            }
        }
        void Flip(string k)
        {
            var o = Options;
            if (k == "unlimited") { if (Showcase) Exhibit(false); Save(); o.unlimited = !o.unlimited; Keep(); StartGame(); Apply(); Cam.Recenter(true); }
            else
            {
                if (k == "calm") o.calm = !o.calm; else if (k == "big") o.big = !o.big; else if (k == "particles") o.particles = !o.particles; else o.offers = !o.offers;
                Keep(); Apply(); if (k == "offers" && !o.offers) Game.State.Wallet.Dismiss();
            }
            Hud.Coins = -1; Hud.Update();
        }
        // L'usine terminée se visite ; la vraie partie attend, intacte.
        public void Exhibit(bool on)
        {
            if (on) { Save(); real = Game; Game = Session.Complete(S, real.State.Season); } else { Game = real; Game.State.Utc = Math.Max(Game.State.Utc, Now()); }
            Showcase = on; toFrame = What.None; Enter(); Apply(); Hud.Coins = -1; Hud.Close(); Cam.Recenter(true);
            if (on) { Cam.Moved = true; Cam.X = 11; Cam.Z = 24; Cam.Half = Cam.W < Cam.H ? 37 : 25; Cam.Clamp(); }
            Hud.Update();
        }

        // ------------------------------------------------------------- premiers gestes
        // Au-dessus de la presse tant que sa première amélioration n'est pas achetée et que la caisse la paie ; de très loin, il cacherait la station.
        Vector2? First()
        {
            var s = Game.State; if (Showcase || Hud.Page != null || s.Hint > 2 || s.Lines[0].Speed > 1 || Game.Quote("speed", 0).Reason != null || Cam.Scale < 13) return null;
            var l = Game.Plan.Line[0]; Cam.Project(l.X, 4.4, l.Z, out double x, out double y); return new Vector2((float)x, (float)y);
        }
        Vector2? Hint()
        {
            var s = Game.State; if (Showcase || Hud.Page != null || s.Hint > 3) return null;
            Vector2 At(double x, double y, double z) { Cam.Project(x, y, z, out double px, out double py); return new Vector2((float)px, (float)py); }
            if (s.Hint == 0) { Item best = null; foreach (var it in s.Belt) if (it.K != 0 && it.F < 0 && it.S < Game.Plan.Line[1].S + 5) best = it; if (best == null) return null; var q = World.ItemAt(best, acc); return At(q.X, q.Y + .2, q.Z); }
            if (s.Hint == 1) { var l = Game.Plan.Line[0]; return Game.Best.Count > 0 ? At(l.X, 1.4, l.Z) : (Vector2?)null; }
            if (s.Hint == 3 && Game.Quote("level", 1).Reason == null) { var r = Hud.Plant; return new Vector2(r.center.x, r.yMin + 8); }
            return null;
        }

        // ------------------------------------------------------------- toucher, souris, clavier
        public (Item item, int what) Pick(double x, double y)
        {
            Item best = null; double near = 1e9;
            if (!Showcase) foreach (var it in Game.State.Belt)
            {
                if (it.K == 0) continue;
                var q = World.ItemAt(it, acc); Cam.Project(q.X, q.Y + .25, q.Z, out double px, out double py); bool find = it.F >= 0;
                double d = Js.Hypot(px - x, py - y), r = find ? 30 : Math.Max(20, Math.Min(26, Cam.Scale * .62)), k = d - (find ? 12 : 0); if (d < r && k < near) { near = k; best = it; }
            }
            if (best != null) return (best, What.None);
            Cam.Ray(x, y, out V3 o); V3 f = Cam.F; int hit = What.None; double far = 1e9; double[] from = { o.X, o.Y, o.Z }, dir = { f.X, f.Y, f.Z };
            foreach (var t in World.Targets())
            {
                double a = -1e9, b = 1e9;
                for (int i = 0; i < 3; i++) { double u = (t.Box[i] - from[i]) / (dir[i] == 0 ? 1e-9 : dir[i]), v = (t.Box[i + 3] - from[i]) / (dir[i] == 0 ? 1e-9 : dir[i]); a = Math.Max(a, Math.Min(u, v)); b = Math.Min(b, Math.Max(u, v)); }
                if (a <= b && a < far) { far = a; hit = t.What; }
            }
            return (null, hit);
        }
        void Tap(double x, double y)
        {
            var (it, what) = Pick(x, y);
            if (it != null)
            {
                var at = World.ItemAt(it, acc); var got = Game.Salvage(it.Id); if (got == null) return;
                World.Lift(it); Over.Add(new V3(at.X, 1, at.Z), "+" + Numbers.Num(got.Cash)); Sound.Play("hand", it.T); if (Game.State.Hint == 0) Game.State.Hint = 1;
            }
            else if (what != What.None) { Sound.Play("tap"); Inspect(what); } else Hud.Close();
        }

        sealed class Finger { public Vector2 At, From; }
        readonly Dictionary<int, Finger> fingers = new Dictionary<int, Finger>();
        readonly List<(double t, double x, double z)> trail = new List<(double, double, double)>();
        double moved; (float r, Vector2 at)? pinch;
        (float r, Vector2 at) Spread() { var p = fingers.Values.Take(2).ToArray(); return ((p[0].At - p[1].At).magnitude, (p[0].At + p[1].At) / 2); }
        void Gestures()
        {
            var c = Hud.Scene;
            Hud.Root.RegisterCallback<PointerDownEvent>(_ => Sound.Wake(), TrickleDown.TrickleDown);
            c.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button > 0) return;
                c.CapturePointer(e.pointerId); fingers[e.pointerId] = new Finger { At = e.position, From = e.position };
                if (fingers.Count == 1) { moved = 0; trail.Clear(); Cam.Throw(0, 0); } else { moved = 99; pinch = Spread(); }
            });
            c.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!fingers.TryGetValue(e.pointerId, out var p)) { if (e.pointerType == UnityEngine.UIElements.PointerType.mouse) { var q = Pick(e.position.x, e.position.y); Point(q.item != null || q.what != What.None); } return; }
                Vector2 was = p.At; p.At = e.position;
                if (fingers.Count == 1)
                {
                    moved = Math.Max(moved, (p.At - p.From).magnitude);
                    if (moved > 8) { double x = Cam.X, z = Cam.Z; toFrame = What.None; Cam.Drag(was.x, was.y, p.At.x, p.At.y); trail.Add((Clock, Cam.X - x, Cam.Z - z)); if (trail.Count > 6) trail.RemoveAt(0); }
                }
                else if (fingers.Count == 2)
                {
                    var d = Spread(); if (pinch.HasValue && pinch.Value.r > 4 && d.r > 4) { Cam.Zoom(pinch.Value.r / d.r, d.at.x, d.at.y); Cam.Drag(pinch.Value.at.x, pinch.Value.at.y, d.at.x, d.at.y); }
                    pinch = d;
                }
            });
            void Up(int id, bool tap)
            {
                if (!fingers.TryGetValue(id, out var p)) return;
                fingers.Remove(id); if (c.HasPointerCapture(id)) c.ReleasePointer(id);
                if (tap && moved <= 8) Tap(p.At.x, p.At.y);
                else if (fingers.Count == 0 && trail.Count > 1 && !Options.calm) { double t = Clock - trail[0].t; if (t < .16) Cam.Throw(trail.Sum(q => q.x) / Math.Max(.03, t), trail.Sum(q => q.z) / Math.Max(.03, t)); }
                if (fingers.Count == 1) { var q = fingers.Values.First(); q.From = q.At; trail.Clear(); }
            }
            c.RegisterCallback<PointerUpEvent>(e => Up(e.pointerId, true)); c.RegisterCallback<PointerCancelEvent>(e => Up(e.pointerId, false));
            c.RegisterCallback<WheelEvent>(e => { LastWheel = e.delta.y; toFrame = What.None; Cam.Zoom(Math.Exp(Math.Max(-60, Math.Min(60, e.delta.y * 18)) * .0042), e.mousePosition.x, e.mousePosition.y); e.StopPropagation(); });
            if (Keyboard.current != null) Keyboard.current.onTextInput += Typed;
        }
        // Curseur en main sur ce qui se touche, comme sur le web ; ailleurs, la flèche du système.
        public bool Hand { get; private set; }
        Texture2D hand; Vector2 tip;
        public void Point(bool on)
        {
            if (on == Hand || Application.isMobilePlatform) return; Hand = on;
            if (on && !hand) hand = Icons.Pointer(out tip);
            UnityEngine.Cursor.SetCursor(on ? hand : null, on ? tip : Vector2.zero, CursorMode.Auto);
        }
        double Clock => manual ? Elapsed : Time.unscaledTimeAsDouble;
        void Typed(char k)
        {
            if (this == null || Hud.Typing) return;
            if (k == '+' || k == '=') Cam.Zoom(.88, Cam.W / 2, Cam.H / 2); else if (k == '-') Cam.Zoom(1.14, Cam.W / 2, Cam.H / 2);
        }
        double held;
        public void Keys()
        {
            var k = Keyboard.current; if (k == null) return;
            if (k.anyKey.wasPressedThisFrame) Sound.Wake();
            if (k.escapeKey.wasPressedThisFrame) { Hud.Close(); return; }
            if (Hud.Typing || k.leftMetaKey.isPressed || k.rightMetaKey.isPressed || k.ctrlKey.isPressed) return;
            double x = (k.rightArrowKey.isPressed ? 1.6 : 0) - (k.leftArrowKey.isPressed ? 1.6 : 0), z = (k.upArrowKey.isPressed ? 1.6 : 0) - (k.downArrowKey.isPressed ? 1.6 : 0);
            if (x == 0 && z == 0) { held = 0; return; }
            // même répétition qu'une touche maintenue dans le navigateur
            bool first = held == 0; held += Time.unscaledDeltaTime + 1e-6; if (!first && held < .4) return; if (!first) held -= .033;
            toFrame = What.None; Cam.Nudge(x, z);
        }

        // ------------------------------------------------------------- sommeil et sortie
        void OnApplicationPause(bool away) { if (!ready || manual) return; if (away) Save(); else Back(); }
        void OnApplicationFocus(bool here) { if (!ready || manual) return; if (!here) Save(); else Back(); }
        void OnApplicationQuit() { if (ready) Save(); }
        void OnDestroy() { if (Panel) Panel.targetTexture = null; if (Keyboard.current != null) Keyboard.current.onTextInput -= Typed; Stage?.Dispose(); show?.Dispose(); }
    }
}
