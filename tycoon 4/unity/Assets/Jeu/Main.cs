// Assemblage : boucle, gestes, sons et effets branchés sur les événements de la partie (portage de js/main.js).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using K = UnityEngine.InputSystem.Key;

namespace Thock
{
    public sealed partial class Main : MonoBehaviour
    {
        public PanelSettings panel; public StyleSheet style;
        public Prefs prefs; public string mode; public Session session; public Sound audio; public World world; public Deck deck; public Fx fx; public Hud hud; public bool started;
        IBox box; RevisionStore store; Renderer gl; CommandBuffer blit; readonly FixedStepper stepper = new FixedStepper(); Return back; bool foreign, opening, hidden, suspended = true; float quality = 1, scale = 1; double glow, saveIn = 12, uiIn; int slow; V3[] kitColors; readonly System.Random dice = new System.Random();
        float W, H, free; int pxW, pxH; public bool wide; bool isShort; View viewWorld, viewDeck; string folder;
        sealed class Touch { public Deck.Key key; public float x, y, x0, y0; public bool moved; }
        readonly Dictionary<string, Deck.Key> held = new Dictionary<string, Deck.Key>(); readonly Dictionary<int, Touch> touches = new Dictionary<int, Touch>(); readonly List<(float at, Action run)> later = new List<(float, Action)>(); float clock;
        static string Arg(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }
        static string capture; static bool resized;
        static V3 Rgb(string h) => Tint.Rgb(h);

        void Awake()
        {
            QualitySettings.antiAliasing = 0; QualitySettings.maxQueuedFrames = 1; Application.runInBackground = true;
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; capture = Arg("-capture"); Pace(); if (capture != null) StartScenario();
            folder = capture != null ? Path.Combine(capture, "sauvegarde") : Path.Combine(Application.persistentDataPath, "Sauvegarde"); box = new FileBox(folder);
            prefs = Prefs.Open(box.Get("thock.reglages"), Native.Calm); Css.Load(); Css.Base = prefs.large ? 18.24f : 16;
            mode = box.Get("thock.mode") == "essai" ? "essai" : "partie"; LoadSession();
            audio = new Sound(prefs, audioRate = AudioSettings.outputSampleRate); world = new World(session, prefs); deck = new Deck();
            gl = new Renderer(); gl.SetGlyphs(Glyphs.Sheet(Deck.LABELS)); blit = new CommandBuffer { name = "THOCK" }; GetComponent<Camera>().AddCommandBuffer(CameraEvent.AfterEverything, blit);
            var doc = gameObject.AddComponent<UIDocument>(); doc.panelSettings = panel; var host = doc.rootVisualElement; host.styleSheets.Add(style); host.style.unityFontDefinition = new StyleFontDefinition(Css.Faces[1]); hud = new Hud(this, host); fx = hud.fx;
            FitWindow(); Layout(); hud.Build(); hud.Started(false); SetKit(); LearnLayout(); BindPointer(); InputSystem.onEvent += OnEvent; InputSystem.onDeviceChange += OnDevice; AudioSettings.OnAudioConfigurationChanged += OnAudio; Native.WatchPinch();
        }
        void OnDestroy() { InputSystem.onEvent -= OnEvent; InputSystem.onDeviceChange -= OnDevice; AudioSettings.OnAudioConfigurationChanged -= OnAudio; Sound.Stop(); suspended = true; world?.scene.Dispose(); deck?.scene.Dispose(); gl?.Dispose(); blit?.Dispose(); }

        // Casque branché ou débranché : Unity relance sa sortie, parfois à une autre fréquence. Le mixeur est refait pour elle, les sons déjà calculés servent encore.
        int sorties; void OnAudio(bool device)
        {
            sorties++; int rate = AudioSettings.outputSampleRate; if (rate == audioRate) return; audioRate = rate; var fresh = new Sound(prefs, rate); fresh.SetKit(session.state.kit); fresh.Volumes(); if (started) fresh.Start(); audio = fresh;
        }
        int audioRate;

        // Pas de vSyncCount : avec lui, le fil du jeu attend sans limite que l'écran ait montré l'image précédente (WaitForLastPresentation).
        // Unity a une fiche de gel sur Mac quand la fenêtre redevient visible (UUM-67400, « Won't Fix » pour 6.2) ; selon un commentaire, il faut
        // vSyncCount et runInBackground. Cause probable, non prouvée, du gel du 31 décembre. La cadence de l'écran est donnée à la place.
        void Pace()
        {
            if (capture != null && Arg("-synchro") == "1") { QualitySettings.vSyncCount = 1; Application.targetFrameRate = -1; return; }   // l'ancien réglage, pour comparer
            int hz = Mathf.Clamp(Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value), 60, 240); if (QualitySettings.vSyncCount != 0) QualitySettings.vSyncCount = 0; if (Application.targetFrameRate != hz) Application.targetFrameRate = hz;
        }

        // Sur un écran Retina, Unity compte en pixels physiques : une fenêtre demandée en 486 × 864 serait deux fois trop petite.
        void FitWindow()
        {
            scale = Native.Scale; if (resized || Screen.fullScreen || scale <= 1 || Screen.width >= 320 * scale) return; resized = true;   // dès 320 points, la taille choisie est respectée
            var area = Screen.mainWindowDisplayInfo.workArea; float w = Screen.width * scale, h = Screen.height * scale, k = Mathf.Min(1, Mathf.Min(area.width / w, (area.height - 32 * scale) / h)); Screen.SetResolution(Mathf.RoundToInt(w * k), Mathf.RoundToInt(h * k), FullScreenMode.Windowed);
        }

        // ---- partie et sauvegarde ----
        static double Now => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        static uint Seed => unchecked((uint)(long)Now);
        void LoadSession()
        {
            store = new RevisionStore(box, mode); session = store.Load(Session.Open) ?? new Session(Session.Fresh(Seed)); session.unlimited = mode == "essai"; back = mode == "partie" ? session.ReturnFrom(Now) : null; Warm();
        }
        // Dès la première image, un clavier est en route sur le tapis. Un bonus en cours n'est pas entamé.
        void Warm() { if (session.frenzy > 0) return; for (double t = 0; t < 0.6; t += Site.STEP) session.Step(); session.Drain(); }
        public bool Save()
        {
            if (mode == "max" || foreign) return false; saveIn = 12; if (mode == "partie") session.state.seen = Math.Max(session.state.seen, Now);
            try { if (store.Save(session.Serialize())) return true; } catch (Exception e) { Debug.LogWarning("Sauvegarde impossible : " + e.Message); return false; }
            foreign = true; hud.Foreign(Reload); return false;
        }
        void Reload() => SceneManager.LoadScene(0);
        void Adopt() { world.Bind(session); world.focus = 0; SetKit(); hud.shown = session.state.coins; hud.Forget(); hud.Build(); }
        public void Rebuild() { hud.Build(); hud.Forget(); ReStyle(hud.root); }
        static void ReStyle(VisualElement e) { if (e is Txt t) t.Refit(); if (e is Ico i) i.Refit(); foreach (var c in e.Children()) ReStyle(c); }
        public void SwitchMode(string m)
        {
            if (mode != "max") Save(); mode = m; if (m != "max") box.Set("thock.mode", m);
            if (m == "max") { var st = Session.Fresh(5); for (int i = 0; i < st.stations.Length; i++) st.stations[i] = 100; st.cadence = Site.CADENCE.max; st.model = Site.MODELS.Length - 1; st.halls = 3; st.gems = 999; foreach (var k in Site.KITS) st.kits[k.id] = 1; session = new Session(st) { unlimited = true }; }   // vitrine : jamais enregistrée
            else LoadSession(); Adopt(); if (back != null && started) Welcome(back);
        }
        public void Reset() { if (mode == "max") { SwitchMode("partie"); return; } store.Clear(); session = new Session(Session.Fresh(Seed)) { unlimited = mode == "essai" }; Warm(); Adopt(); hud.Close(); Save(); }
        public void SavePrefs() { try { box.Set("thock.reglages", prefs.Serialize()); } catch (Exception) { } hud.Large(prefs.large); audio.Volumes(); }
        public string Day() => DateTime.UtcNow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        // ---- écran ----
        void Layout()
        {
            Pace(); pxW = Screen.width; pxH = Screen.height; scale = Mathf.Max(1, Native.Scale); panel.scale = scale; float w = W = pxW / scale, h = H = pxH / scale; wide = w >= 900 && h >= 480; float side = wide ? Mathf.Min(384, w * 0.34f) : 0; isShort = !wide && h < 480;
            float dock = wide ? 0 : isShort ? 48 : 72; free = w - side; bool small = free < 620; deck.Set(small); float dh = (float)Math.Floor((small ? Num.Clamp(free * 0.50, 150, h * 0.34) : Num.Clamp(free * 0.30, Math.Min(170, h * 0.32), h * 0.36)) + 0.5);
            float k = Mathf.Min(scale, 2) * quality; gl.Resize(Mathf.RoundToInt(w * k), Mathf.RoundToInt(h * k)); blit.Clear(); blit.Blit(gl.Output, BuiltinRenderTextureType.CameraTarget);
            viewWorld = new View(0, 0, Math.Floor(free + 0.5), h - dock - dh); viewDeck = new View(0, h - dock - dh, Math.Floor(free + 0.5), dh); hud.Layout(w, h, side, dock, dh, wide, isShort); hud.root.EnableInClassList("serre", isShort || viewWorld.h < 430);   // peu de hauteur : étiquettes sur une seule ligne
        }
        RectInt Px(View v) { double k = Mathf.Min(scale, 2) * quality; int R(double a) => (int)Math.Floor(a * k + 0.5); int x = R(v.x), y = R(v.y); return new RectInt(x, y, R(v.x + v.w) - x, R(v.y + v.h) - y); }

        void LateUpdate()
        {
            if (capture != null) Beat(); if (hud == null) return; float raw = Mathf.Min(0.25f, Time.unscaledDeltaTime), dt = Mathf.Min(0.05f, raw); clock += raw; if (capture != null) dt = raw = Mathf.Min(raw, 0.05f);
            if (Time.frameCount % 60 == 0) Pace(); Visibility(); if (hidden) return; Reconcile(); Pinch(); if (Screen.width != pxW || Screen.height != pxH || Time.frameCount % 60 == 0 && Native.Scale != scale) Layout();
            for (int i = 0; i < later.Count; i++) if (later[i].at <= clock) { var r = later[i].run; later.RemoveAt(i--); r(); }
            Lap(-1); if (!frozen) stepper.Advance(raw, foreign, session.Step); foreach (var e in session.Drain()) if (started) React(e); else Quiet(e);   // l'usine tourne dès l'écran titre, sans bruit
            Lap(0); var s = session; glow += ((s.frenzy > 0 ? 1 : 0) - glow) * (1 - Math.Exp(-dt * 6)); var inset = new Inset { left = 14, right = 14, top = isShort ? 8 : wide ? 26 : 62, bottom = isShort ? 50 : free < 620 ? 112 : 66 };
            if (hud.open && !wide && !isShort) inset.bottom = viewWorld.h - (H - hud.SheetTop) + 12;   // l'usine reste entière au-dessus de la fiche
            world.Update(frozen ? 0 : dt, viewWorld, inset); deck.Update(dt, viewDeck); world.Build(stepper.Alpha); deck.Build(s, kitColors, world.w);
            Lap(1); gl.Begin(world.w, glow); gl.Draw(world.scene, world.cam, Px(viewWorld)); gl.Draw(deck.scene, deck.cam, Px(viewDeck)); gl.Finish();
            Lap(2); fx.Frame(dt, hud.Blocked); hud.Frame(dt); hud.Flash(dt); Tags(); if ((uiIn -= dt) <= 0) { uiIn = 0.15; hud.Refresh(); } Lap(3);
            if (started && (saveIn -= dt) <= 0) Save(); audio.Warm(); if (started) audio.Pump(s.frenzy > 0);
            // machine trop lente : on baisse la définition plutôt que la cadence
            if (raw < 0.12f) slow = raw > 0.026f ? slow + 1 : Math.Max(0, slow - 2); if (slow > 90 && quality > 0.5f && capture == null) { quality *= 0.75f; slow = 0; Layout(); }
            Lap(4);
        }
        public void After(float seconds, Action run) => later.Add((clock + seconds, run));
        bool frozen;

        // Fenêtre réduite ou entièrement cachée : comme un onglet en arrière-plan, la partie s'arrête et compte l'absence.
        void Visibility()
        {
            if (capture != null && !watch || Time.frameCount % 15 != 0 || Time.frameCount < 120) return; bool now = Native.Hidden; if (now == hidden) return; hidden = now;
            if (now) { Drop(); if (started) Save(); suspended = true; } else { suspended = !started; if (started && mode == "partie" && !foreign) { var b = session.ReturnFrom(Now); if (b != null && !hud.Blocked) Welcome(b); } }
        }
        bool watch;   // le scénario active lui-même cette surveillance
        void Quiet(Ev e) { if (e.type == "sell") world.Kick("sale" + e.item.hall); else if (e.type == "part") { e.item.hit = world.time; world.Kick("hit" + e.item.hall + e.station); } }
        // Pincement du trackpad : macOS le donne à l'application, Unity ne le transmet pas.
        void Pinch()
        {
            double m = Native.TakePinch(); if (m == 0 || hud.Blocked) return; var p = Mouse.current?.position.ReadValue() ?? default; float x = p.x / scale, y = (Screen.height - p.y) / scale;
            if (x < 0 || x > viewWorld.w || y < 0 || y > viewWorld.h) { x = (float)viewWorld.w / 2; y = (float)viewWorld.h / 2; } if (hud.open && !wide && y > H - hud.SheetTop) return; world.Zoom(Math.Exp(-Num.Clamp(m, -0.5, 0.5)), x, y);
        }
        void OnApplicationFocus(bool on) { if (!on && capture == null) Drop(); }
        void OnApplicationQuit() { if (started && hud != null) Save(); suspended = true; }
        void OnAudioFilterRead(float[] data, int channels) { if (suspended || audio == null) { Array.Clear(data, 0, data.Length); return; } audio.mixer.Render(data, channels); if (struck != 0) { heard = System.Diagnostics.Stopwatch.GetTimestamp(); struck = 0; } }

        // étiquettes posées sur la scène : prochaine machine, drone
        // La balance de sortie à l'écran : aucune étiquette ne la couvre
        Rect ExitBox() { var p = world.On(0, session.exit, 0); double k = 1.7 * world.cam.scale; var foot = world.cam.Project(new V3(p.x, 0, p.z + 1.7)); var top = world.cam.Project(new V3(p.x, 3.6, p.z)); return Rect.MinMaxRect((float)(foot.x - k), top.y, (float)(foot.x + k), foot.y); }
        // Les machines, de la première à la balance : tout est ouvert, l'annonce de la génération se met dessous ou à droite
        Rect Works() { var f = world.Frame(); var e = ExitBox(); return Rect.MinMaxRect(f.xMin, f.yMin, e.xMax, e.yMax); }
        void Tags()
        {
            var s = session; int n = s.Opened; var cam = world.cam; bool room = wide || !hud.open; hud.Free(); { var b = ExitBox(); hud.Busy(b.xMin, b.yMin, b.xMax, b.yMax); }
            // premier geste : ce que l'argent de départ peut acheter, et ce que cela rapporte
            var q0 = started && s.state.generation == 0 && n == 1 && s.state.stations[0] == 1 && s.state.model == 0 && s.state.cadence == 0 && !hud.open ? s.Quote("station", 0) : null;
            if (q0 != null && q0.available)
            {
                var p = world.StationPoint(0); p.y = 6.6; p.z -= 1.2; var at = cam.Project(p); var foot = cam.Project(world.StationPoint(0)); double half = 2.1 * cam.scale; hud.Busy(at.x - half, at.y - 6, at.x + half, foot.y); at.y -= 14;   // au-dessus de la trémie, la pointe la touche presque
                hud.Guide("+" + Num.Coins((s.StationValue(0, 2) - s.StationValue(0)) * s.Multiplier) + " par clavier", prefs.calm ? 0 : (float)Math.Sin(clock * 5) * 2); hud.Place(hud.guide, at, true, viewWorld);
            }
            else Hud.Hide(hud.guide);
            if (started && s.droneLeft > 0 && world.drone > 0.6) { var q = world.DronePoint(); q.y += 1.7; hud.Drone(Num.Coins(Math.Max(Site.DRONE.floor, s.Rate * Site.DRONE.seconds))); hud.Place(hud.drone, cam.Project(q), true, viewWorld); } else Hud.Hide(hud.drone);
            if (n < 8 && world.focus == 0 && started && room) { var p = world.StationPoint(n); var o = Site.STATIONS[n]; p.y = 0; p.x += Math.Sin(cam.yaw) * 1.5; p.z += Math.Cos(cam.yaw) * 1.5; hud.Next(o.name, s.unlimited ? "Offert" : Num.Coins(o.open), s.unlimited, s.unlimited || s.state.coins >= o.open); hud.Place(hud.next, cam.Project(p), false, viewWorld); }
            else if (n == 8 && world.focus == 0 && started && room && mode != "max") { int ready = s.PlatesReady; var p = world.On(0, s.exit, 0); p.z += 2.2; { var b = Works(); hud.Busy(b.xMin, b.yMin, b.xMax, b.yMax); } hud.Next("Génération " + (s.state.generation + 2), ready > 0 ? "+" + ready + " plaques" : Num.Decimal(Math.Floor(Math.Min(0.99, s.state.run / Site.PRESTIGE.need) * 100)) + " %", true, ready > 0); hud.Place(hud.next, cam.Project(p), false, viewWorld); }
            else Hud.Hide(hud.next);
        }

        // ---- réactions aux événements ----
        Vector2 Sight(V3 p) => world.cam.Project(p);
        Vector2 Wallet(string id = "coins") { var r = (id == "gems" ? hud.gems : hud.coins).ElementAt(0).worldBound; return r.center; }
        double Pan(V3 p) => Num.Clamp(Sight(p).x / viewWorld.w * 2 - 1, -1, 1) * 0.6;
        double Near() => Num.Clamp(1.5 - world.cam.height / 75, 0.35, 1);
        static readonly V3[] SPARK = { Rgb("#7dffb0"), Rgb("#ffe27a") }, PARTY = { Rgb("#ffd23c"), Rgb("#ff5f7e"), Rgb("#3fd0c0") }, GOLDS = { Rgb("#ffd23c"), Rgb("#fff0a8") }, GIFTS = { Rgb("#22b8c9"), Rgb("#ffd23c"), Rgb("#fff4dd"), Rgb("#ff5f7e") };
        void React(Ev e)
        {
            var w = world; var A = audio; var s = session; void Coin(int i) { A.Play("piece", i); hud.Bump("coins"); }
            switch (e.type)
            {
                case "part":
                    {
                        e.item.hit = w.time; w.Kick("hit" + e.item.hall + e.station); if (e.item.hall != w.focus) break; var p = w.On(e.item.hall, Session.stationAt[e.station], 1.6); string id = Site.STATIONS[e.station].id;
                        A.Play(id == "moule" ? "lache" : id, null, Near() * (s.combo > 25 ? 0.55 : 0.85), Pan(p));
                        if (e.station == 1) w.Burst(p, 5, SPARK, 3.4, 0.09, 1); else if (e.station == 4) w.Burst(p, 4, w.kit, 4, 0.2); else if (e.station == 7) w.Burst(p, 9, PARTY, 5, 0.14); break;
                    }
                case "sell":
                    {
                        int h = e.item.hall; bool gold = e.item.gold; var p = w.On(h, s.exit, 2.2); var q = Sight(p); bool seen = q.x > 0 && q.x < viewWorld.w && q.y > 0 && q.y < viewWorld.h; w.Kick("sale" + h); w.Burst(p, gold ? 26 : 6, GOLDS, gold ? 8 : 4.5, 0.15, 0.3);
                        if (seen) { fx.Text(new Vector2(q.x, q.y - 26), "+" + Num.Coins(e.amount), gold ? 30 : 17, gold ? "#ffe45c" : "#fff6d8"); fx.Fly(q, Wallet(), gold ? 14 : 3, i => hud.Bump("coins")); }
                        if (h == w.focus) A.Sale(0.9 * Near(), Pan(p)); if (gold) A.Play("dore"); break;
                    }
                case "gold": { var q = e.placed ? new Vector2(e.x, e.y) : new Vector2((float)viewWorld.w / 2, 200); fx.Text(q, "+" + Num.Coins(e.amount), 32, "#ffe45c"); fx.Fly(q, Wallet(), 18, Coin); fx.Fly(q, Wallet("gems"), 1, i => hud.Bump("gems"), true); fx.Circle(q, "#ffe45c"); A.Play("dore"); w.shake = 0.5; break; }
                case "letter": A.Letter(e.index, (int)Math.Floor(s.combo)); break;
                case "word":
                    {
                        var r = hud.WordBox.worldBound; if (wordAt.width > 0 && r.width <= 0) r = wordAt; var q = new Vector2(r.center.x, r.yMin); fx.Text(new Vector2(q.x, q.y - 12), "+" + Num.Coins(e.amount), 28, "#ffe45c"); fx.Fly(q, Wallet(), 9, Coin); if (e.gem) fx.Fly(q, Wallet("gems"), 1, i => hud.Bump("gems"), true);
                        A.Play("mot", new[] { 0, 2, 4, 7 }[(int)s.state.stats.words % 4] - 2); hud.Bump("word"); foreach (var k in deck.keys) k.glow = Math.Max(k.glow, 0.8 - Math.Abs(k.x) * 0.05); break;
                    }
                case "ready": A.Play("pret"); break;
                case "frenzy": A.Play("frenesie"); w.shake = 1; fx.Circle(new Vector2((float)viewDeck.w / 2, (float)viewDeck.y), "#ff5f7e"); fx.Confetti(70); break;
                case "drone": A.Play("drone"); A.Play("apparait"); break;
                case "droneGift": { var p = w.DronePoint(); var q = Sight(p); w.Burst(new V3(p.x, p.y - 1.5, p.z), 34, GIFTS, 9, 0.26); fx.Text(q, "+" + Num.Coins(e.amount), 34, "#ffe45c"); fx.Fly(q, Wallet(), 22, i => { A.Play("piece", i * 0.7); hud.Bump("coins"); }); A.Play("palier"); w.shake = 0.5; break; }
                case "buy":
                    if (e.kind == "station")
                    {
                        w.Kick("buy" + e.index, e.opened ? 2 : 1); var p = w.On(w.focus, Session.stationAt[e.index], 2.4);
                        if (e.opened) { A.Play("machine"); w.shake = 0.9; w.Burst(p, 40, new[] { Rgb("#fff4dd"), Rgb("#ffd23c"), w.trim }, 9, 0.24); fx.Circle(Sight(p), "#fff4dd"); fx.Confetti(60); w.auto = true; }
                        else if (e.milestone) { A.Play("palier"); w.Burst(p, 26, GOLDS, 8, 0.2, 0.5); w.shake = 0.4; fx.Text(Sight(p), "×2", 36, "#ffe45c"); fx.Circle(Sight(p), "#ffd23c"); }
                        else { A.Buy(hud.streak); w.Burst(p, 5, new[] { Rgb("#fff4dd"), w.trim }, 5, 0.14); }
                    }
                    else { A.Play(e.kind == "cadence" ? "palier" : "machine"); w.shake = e.kind == "cadence" ? 0.25 : 0.9; if (e.kind != "cadence") fx.Confetti(90); for (int i = 0; i < s.Opened; i++) w.Kick("buy" + i); if (e.kind == "halls") { w.focus = s.state.halls - 1; w.auto = true; hud.Close(); } }
                    saveIn = Math.Min(saveIn, 1.5); break;
                case "prestige": A.Play("neuve"); fx.Confetti(220); w.shake = 1; break;
            }
        }
        Rect wordAt = default;

        // ---- commandes ----
        void Wake() { audio.Start(); suspended = false; }
        public void Click() { Wake(); audio.Play("clic"); }
        public void Refuse(VisualElement b) { audio.Play("refus"); if (b != null) hud.No(b); }
        public bool Buy(Quote q) { bool ok = session.Buy(q); if (ok) { foreach (var e in session.Drain()) React(e); hud.Refresh(); } return ok; }
        public void Frenzy() { Wake(); if (!session.StartFrenzy()) Refuse(hud.FrenzyButton); }
        void SetKit() { var k = Site.KITS.First(x => x.id == session.state.kit); kitColors = k.c.Select(Rgb).ToArray(); audio.SetKit(k.id); }
        public void Equip(string id)
        {
            if (!session.Equip(id)) return; Wake(); SetKit(); saveIn = 1; float[] at = { 0, 0.095f, 0.19f, 0.3f };
            for (int j = 0; j < 4; j++) { int i = j; After(at[i], () => { audio.Key(false, i == 3, 0); var k = deck.keys[(i * 7 + 16) % deck.keys.Length]; deck.Down(k.code); After(0.07f, () => { deck.Up(k); audio.Key(true, i == 3, 0); }); }); }
        }
        public void AfterGems(VisualElement from, int n) { var r = from.worldBound; audio.Play("palier"); fx.Fly(new Vector2(r.center.x, r.yMin), Wallet("gems"), Math.Min(8, n), i => { audio.Play("piece", i + 3); hud.Bump("gems"); }, true); saveIn = 1; hud.Refresh(); }

        public void Crate(VisualElement button)
        {
            if (opening) return; var r = session.OpenCrate(); if (r == null) { Refuse(button); return; }
            opening = true; Save(); var rar = Site.RARITY[r.kit.r]; var m = hud.CrateCard(); audio.Play("roule"); int k = dice.Next(16); void Spin() { m.slot.Clear(); m.slot.Add(Hud.Mini(Site.KITS[k++ % Site.KITS.Length])); }
            m.slot.Add(Hud.Mini(Site.KITS[0])); double t = 0; while (t < 1.05) { After((float)t, Spin); t += 0.095 * (1 - 0.72 * t); }
            After(1.15f, () =>
            {
                m.slot.Clear(); m.slot.Add(Hud.Mini(r.kit)); m.rays.color = Css.Hex(rar.color); m.rays.AddToClassList("done"); m.rays.MarkDirtyRepaint(); hud.anims.Play(m.rays, Anims.TURN, 14, true, 0, null, true); hud.anims.Play(m.slot, Anims.LAND, 0.5f, false, 0, x => Css.Bezier(0.2f, 1.7f, 0.4f, 1, x));
                m.title.Say(r.kit.name); m.rarity.Say(rar.name); m.rarity.style.color = Css.Hex(rar.color); m.news.Say(r.isNew ? "Nouveau son" : "Doublon : bonus augmenté"); audio.Play(new[] { "commun", "rare", "epique", "legende", "mythe" }[r.kit.r]); fx.Confetti(40 + r.kit.r * 60, new[] { Css.Hex(rar.color), Css.Hex("#fff4dd"), Css.Hex("#ffd23c") }); if (r.kit.r >= 3) world.shake = 1;
                m.two.RemoveFromClassList("hide"); m.link.RemoveFromClassList("hide"); opening = false; void End() { hud.CloseModal(); if (hud.tab == "kits") hud.Build(); }
                m.again.EnableInClassList("off", session.state.gems < Site.CRATE.cost); m.use.On(() => { End(); Equip(r.kit.id); hud.Build(); }); m.link.run = () => { Click(); End(); }; hud.OnEscape(m.link.run);
            });
        }
        public void Confirm(string title, string text, string verb, Action run) => hud.Ask(title, text, verb, () => { Click(); hud.CloseModal(); }, () => { Click(); hud.CloseModal(); run(); });
        public void Prestige() { if (!session.Prestige()) return; foreach (var e in session.Drain()) React(e); Adopt(); hud.Close(); hud.Show("usine"); if (!wide) hud.Close(); Save(); }

        void Begin() { if (started) return; started = true; Wake(); hud.Started(true); hud.shown = session.state.coins; hud.Build(); if (back != null) Welcome(back); }
        void Welcome(Return b)
        {
            back = null; hud.Welcome(b, b.triple != null && session.state.gems < b.triple.cost, () => { Click(); hud.CloseModal(); }, x => { if (session.TakeTriple()) { audio.Play("legende"); fx.Confetti(); hud.CloseModal(); Save(); } else Refuse(x); });
        }

        // ---- frappe et gestes ----
        Deck.Key Strike(string code, char key = '\0')
        {
            Begin(); var k = deck.Down(code); char letter = key != '\0' ? key : deck.Letter(code); audio.Key(false, k.w > 1.9, k.x / deck.cols * 2);
            if (code == "Enter" && session.state.charge >= 100) session.StartFrenzy(); session.Press(letter); strikes++; if (capture != null) System.Threading.Interlocked.Exchange(ref struck, System.Diagnostics.Stopwatch.GetTimestamp());
            if (prefs.particles && dice.NextDouble() < 0.5) fx.Text(deck.cam.Project(new V3(k.x, 0.6, k.z)), "+" + Num.Coins(session.PressValue), 13 + Mathf.Min(9, (float)session.combo / 12)); return k;
        }
        int strikes; long struck, heard;   // mesure du délai entre la frappe et le son
        void Lift(Deck.Key k) { deck.Up(k); audio.Key(true, k.w > 1.9, k.x / deck.cols * 2); }
        // macOS ne transmet pas toujours le relâchement (Cmd enfoncée, fenêtre quittée) : une touche que le clavier dit levée est relâchée.
        void Reconcile()
        {
            if (held.Count == 0) return; var kb = Keyboard.current; List<string> gone = null;
            foreach (var h in held) if (kb == null || KEYS.TryGetValue(h.Key, out var k) && !kb[k].isPressed) (gone ??= new List<string>()).Add(h.Key);
            if (gone != null) foreach (var code in gone) { var k = held[code]; held.Remove(code); Lift(k); }
        }
        void Drop() { hud.Release(); held.Clear(); touches.Clear(); deck.ReleaseAll(); }
        public void StartTap() { Strike("Space"); After(0.09f, () => Lift(deck.map["Space"])); }
        public void OpenDrone() { Wake(); session.OpenDrone(); }
        // Les étiquettes de la scène montrent la fiche et la bonne ligne ; seul le bouton de la fiche dépense.
        void Usine() { Click(); if (hud.tab != "usine" || !hud.Visible) hud.Show("usine"); }
        public void OpenNext() { if (session.Opened < 8) { Usine(); hud.Reveal(hud.nextRow); } else { Click(); hud.Show("gen"); } }
        public void OpenFirst() { Usine(); hud.Reveal(0); }

        static readonly Dictionary<K, string> CODES = MakeCodes(); static readonly Dictionary<string, K> KEYS = CODES.ToDictionary(e => e.Value, e => e.Key);
        static Dictionary<K, string> MakeCodes()
        {
            var m = new Dictionary<K, string> { [K.Space] = "Space", [K.Enter] = "Enter", [K.Backquote] = "Backquote", [K.Quote] = "Quote", [K.Semicolon] = "Semicolon", [K.Comma] = "Comma", [K.Period] = "Period", [K.Slash] = "Slash", [K.Backslash] = "Backslash", [K.LeftBracket] = "BracketLeft", [K.RightBracket] = "BracketRight", [K.Minus] = "Minus", [K.Equals] = "Equal", [K.LeftShift] = "ShiftLeft", [K.RightShift] = "ShiftRight", [K.Escape] = "Escape", [K.Backspace] = "Backspace", [K.CapsLock] = "CapsLock", [K.ContextMenu] = "ContextMenu", [K.OEM1] = "IntlBackslash", [K.OEM2] = "IntlRo", [K.OEM3] = "IntlYen", [K.LeftArrow] = "ArrowLeft", [K.RightArrow] = "ArrowRight", [K.UpArrow] = "ArrowUp", [K.DownArrow] = "ArrowDown", [K.PageUp] = "PageUp", [K.PageDown] = "PageDown", [K.Home] = "Home", [K.End] = "End", [K.Insert] = "Insert", [K.Delete] = "Delete", [K.NumpadEnter] = "NumpadEnter", [K.NumpadDivide] = "NumpadDivide", [K.NumpadMultiply] = "NumpadMultiply", [K.NumpadPlus] = "NumpadAdd", [K.NumpadMinus] = "NumpadSubtract", [K.NumpadPeriod] = "NumpadDecimal", [K.NumpadEquals] = "NumpadEqual" };
            for (K k = K.A; k <= K.Z; k++) m[k] = "Key" + (char)('A' + (k - K.A)); for (K k = K.Digit1; k <= K.Digit9; k++) m[k] = "Digit" + (1 + (k - K.Digit1)); m[K.Digit0] = "Digit0"; for (K k = K.Numpad0; k <= K.Numpad9; k++) m[k] = "Numpad" + (k - K.Numpad0); return m;
        }
        static char LetterOf(KeyControl k) { string n = k.displayName; if (n == null || n.Length != 1) return '\0'; char c = char.ToUpperInvariant(n[0]); return c >= 'A' && c <= 'Z' ? c : '\0'; }
        void LearnLayout() { var kb = Keyboard.current; if (kb == null) return; foreach (var k in kb.allKeys) if (k != null && CODES.TryGetValue(k.keyCode, out var code)) { char c = LetterOf(k); if (c != '\0') deck.Learn(code, c); } }
        void OnDevice(InputDevice d, InputDeviceChange c) { if (d is Keyboard && (c == InputDeviceChange.ConfigurationChanged || c == InputDeviceChange.Added)) LearnLayout(); }

        // Lecture des événements bruts : deux touches frappées dans la même image donnent bien deux frappes, dans l'ordre.
        void OnEvent(InputEventPtr e, InputDevice device)
        {
            if (!(device is Keyboard kb) || !e.IsA<StateEvent>() && !e.IsA<DeltaStateEvent>() || hud == null || hidden) return;
            bool Held(KeyControl k) => k.ReadValueFromEvent(e, out float v) ? v > 0.5f : k.isPressed; bool command = Held(kb.leftMetaKey) || Held(kb.rightMetaKey) || Held(kb.leftCtrlKey) || Held(kb.rightCtrlKey), alt = Held(kb.leftAltKey) || Held(kb.rightAltKey);
            foreach (var c in e.EnumerateChangedControls(device))
            {
                if (c is KeyControl tab && tab.keyCode == K.Tab && !command && !alt && tab.ReadValueFromEvent(e, out float w) && w > 0.5f) { hud.Walk(Held(kb.leftShiftKey) || Held(kb.rightShiftKey) ? -1 : 1); continue; }
                if (!(c is KeyControl k) || k.synthetic || !CODES.TryGetValue(k.keyCode, out var code)) continue; if (!k.ReadValueFromEvent(e, out float v)) continue;
                if (v > 0.5f) KeyDown(code, LetterOf(k), command, alt); else if (held.TryGetValue(code, out var was)) { held.Remove(code); Lift(was); }
            }
        }
        void KeyDown(string code, char letter, bool command, bool alt)
        {
            if (command) return; if (!code.StartsWith("Shift") && hud.PointedKey(code)) return; if (!code.StartsWith("Shift")) hud.Point(null); if (code == "Escape") { if (hud.Blocked) { hud.Escape(); return; } hud.Close(); }
            if (hud.Blocked) { if (code == "Enter" || code == "Space") hud.Enter(); return; } if (held.ContainsKey(code)) return; if (alt) letter = '\0'; if (letter != '\0') deck.Learn(code, letter); held[code] = Strike(code, letter);
        }

        void BindPointer()
        {
            var c = hud.gl;
            c.RegisterCallback<PointerDownEvent>(e =>
            {
                if (hud.open && !wide) { hud.Close(); return; } c.CapturePointer(e.pointerId); float x = e.position.x, y = e.position.y;
                if (y >= viewDeck.y) { var k = deck.Pick(x, y); if (k != null) touches[e.pointerId] = new Touch { key = Strike(k.code) }; return; }
                Begin(); touches[e.pointerId] = new Touch { x = x, y = y, x0 = x, y0 = y };
            });
            c.RegisterCallback<PointerMoveEvent>(e =>
            {
                float x = e.position.x, y = e.position.y; if (!touches.TryGetValue(e.pointerId, out var t)) { if (e.pointerType == UnityEngine.UIElements.PointerType.mouse) Native.Cursor(y >= viewDeck.y || Hit(x, y) != null ? "pointingHandCursor" : "openHandCursor"); return; }
                if (t.key != null) return; var maps = touches.Values.Where(o => o.key == null).ToList();
                if (maps.Count == 2) { var o = maps.First(q => q != t); float a = new Vector2(t.x - o.x, t.y - o.y).magnitude, b = new Vector2(x - o.x, y - o.y).magnitude; if (a > 20 && b > 20) world.Zoom(a / b, (x + o.x) / 2, (y + o.y) / 2); foreach (var q in maps) q.moved = true; }
                else { if (!t.moved && new Vector2(x - t.x0, y - t.y0).magnitude > 8) { t.moved = true; t.x = x; t.y = y; } if (t.moved) { world.Pan(x - t.x, y - t.y); Native.Cursor("closedHandCursor"); } }
                t.x = x; t.y = y;
            });
            void End(int id, bool tap, Vector2 at) { if (!touches.TryGetValue(id, out var t)) return; touches.Remove(id); if (t.key != null) Lift(t.key); else if (tap && !t.moved) TapAt(at.x, at.y); }
            c.RegisterCallback<PointerUpEvent>(e => { c.ReleasePointer(e.pointerId); End(e.pointerId, true, e.position); }); c.RegisterCallback<PointerCancelEvent>(e => End(e.pointerId, false, e.position)); c.RegisterCallback<PointerLeaveEvent>(e => Native.Cursor("arrowCursor"));
            c.RegisterCallback<WheelEvent>(e => { if (e.mousePosition.y < viewDeck.y) world.Zoom(Math.Exp(Num.Clamp(Wheel(e.delta.y), -60, 60) * 0.004), e.mousePosition.x, e.mousePosition.y); });
        }
        double wheelSeen; double Wheel(double d) { wheelSeen = d; return d / 3 * Native.WheelPixels; }   // UI Toolkit triple le défilement

        // ce qui se trouve sous le doigt : doré, drone, socle, machine
        sealed class Target { public int gold = -1, station = -1; public bool drone, next; }
        Target Hit(float x, float y)
        {
            var w = world; var s = session; double k = w.cam.scale; double D(V3 p) { var q = w.cam.Project(p); return Num.Hypot(q.x - x, q.y - y); }
            foreach (var it in s.items) if (it.gold && D(w.On(it.hall, double.IsNaN(it.view) ? it.s : it.view, 1.3)) < Math.Max(30, 1.9 * k)) return new Target { gold = it.id };
            if (s.droneLeft > 0 && D(w.DronePoint()) < Math.Max(40, 2.2 * k)) return new Target { drone = true }; if (s.Opened < 8 && D(w.StationPoint(s.Opened)) < Math.Max(26, 2 * k)) return new Target { next = true };
            Target best = null; double gap = Math.Max(26, 2.2 * k); for (int h = 0; h < s.state.halls; h++) for (int i = 0; i < s.Opened; i++) { var p = w.StationPoint(i, h); p.y = 2.2; double g = D(p); if (g < gap) { gap = g; best = new Target { station = i }; } }
            return best;
        }
        void TapAt(float x, float y)
        {
            var h = Hit(x, y); if (h == null) return;
            if (h.gold >= 0) { session.CatchGold(h.gold); foreach (var e in session.Drain()) { e.placed = true; e.x = x; e.y = y; React(e); } } else if (h.drone) session.OpenDrone(); else if (h.next) OpenNext();
            else { world.Kick("buy" + h.station, 0.8); Usine(); hud.Reveal(h.station); }
        }
    }
}
