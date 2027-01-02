// Le chef d'orchestre : port de js/main.js. Relie la simulation, la carte, l'interface, le son et la sauvegarde.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using static Usine.Fmt;

namespace Usine
{
    [Serializable] public sealed class Settings { public double music = .4, effects = .7; public bool reduced, large, particles = true, unlimited; }

    public sealed class Main : MonoBehaviour
    {
        const string ROOT = "car-factory"; const int PARC = Layout.PARC, Hz = FactorySession.Hz;
        // Tout ce qui est ouvert au départ : showroom, Châssis et son toit, les six premières places du parc.
        static readonly CameraRig.V3[] Home = new[] { (-26.4, 0, -18.6), (-26.4, 3.2, -10.6), (-24.9, 5.1, -12.1), (-12.7, 0, -1.5), (-12.4, 2.8, 4.7), (-3.4, 5, 3.2), (11.8, 0, -17), (11.8, 0, -7) }.Select(p => new CameraRig.V3(p.Item1, p.Item2, p.Item3)).ToArray();
        static long Utc() => DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        public StyleSheet style;
        public Settings settings; public FactorySession session; public Hud hud; public CameraRig rig; public World world; public Overlay over; public Sound sound; public VisualElement map;
        public bool keyboard, frozen;
        public string folder;                                                                  // où écrire ; l'épreuve en choisit un autre
        SiteSpec site; Gl gl; IDisk disk; RevisionStore store; FactorySession plain; PanelSettings panel; VisualElement root;
        readonly FixedStepper clock = new FixedStepper(Hz); readonly string id = Guid.NewGuid().ToString("N").Substring(0, 11);
        bool memory, warned, hidden, broken; long returned, away; int seconds, width, height; double ratio, tickUi, settingsAt = -1, held; DateTime? savedAt; string settingsKey;
        public Epreuve test;

        void Start()
        {
            try { Begin(); }
            catch (Exception e)
            {
                broken = true; Debug.LogException(e);
                var r = GetComponent<UIDocument>().rootVisualElement; r.Clear(); r.Add(new Label("Affichage impossible\n" + e.Message) { style = { fontSize = 28, whiteSpace = WhiteSpace.Normal, marginLeft = 24, marginTop = 24, color = Color.white } });
            }
        }

        void Begin()
        {
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 1;
            test = Epreuve.Asked(this);
            // Premier lancement : 486 × 864 points quel que soit l'écran. Ensuite, Unity rouvre la fenêtre comme on l'a laissée.
            if (test == null && PlayerPrefs.GetInt("fenetre") == 0) { int r = (int)Math.Round(Mac.Ratio); PlayerPrefs.SetInt("fenetre", 1); PlayerPrefs.Save(); Screen.SetResolution(486 * r, 864 * r, FullScreenMode.Windowed); }
            folder = test?.folder ?? Application.persistentDataPath;
            // Le disque peut refuser : le jeu tourne quand même, et le dit.
            try { disk = new FolderDisk(folder); disk.Set(ROOT + "/essai", "1"); disk.Remove(ROOT + "/essai"); } catch (Exception e) { Debug.LogWarning("Disque : " + e.Message); disk = new MemoryDisk(); memory = true; }
            settings = new Settings { reduced = test == null && Mac.ReducedMotion };
            try { string t = disk.Get(ROOT + "/reglages"); if (t != null) JsonUtility.FromJsonOverwrite(t, settings); } catch (Exception) { /* réglages illisibles : ceux d'origine */ }
            site = Site.Create();

            var document = GetComponent<UIDocument>(); panel = document.panelSettings; root = document.rootVisualElement;
            root.styleSheets.Add(style); root.style.unityFontDefinition = FontDefinition.FromSDFFont(Fonts.Weight(600));
            map = new VisualElement { name = "map", focusable = true }; map.AddToClassList("fill"); root.Add(map);
            over = new Overlay(); root.Add(over);
            var layer = new VisualElement { pickingMode = PickingMode.Ignore }; layer.AddToClassList("hud"); root.Add(layer);

            sound = new Sound(gameObject); rig = new CameraRig(Home, 12.5);
            Exception failure = null;
            try { session = Load(); } catch (Exception e) { failure = e; session = new FactorySession(site, null, settings.unlimited); frozen = true; }
            gl = new Gl(); world = new World(gl, site, new Letters());
            hud = new Hud(layer, this);
            Listen(session); ApplySettings(); Fit(); Gestures(); Bounds(); rig.Jump();
            if (failure != null) hud.Ask(new View { name = "panne", message = failure.Message });
            else { Claim(); Welcome(); }
            hud.Refresh(true);
            if (Keyboard.current != null) Keyboard.current.onTextInput += Typed;
            Application.quitting += () => { Save(true); if (settingsAt >= 0) WriteSettings(); };
            Debug.Log($"Car Factory : fenêtre {Screen.width} × {Screen.height} pixels, {ratio} par point, police {Fonts.Family}, partie dans {folder}");
            if (test != null) StartCoroutine(test.Run());
        }

        // ---------------------------------------------------------------- sauvegarde
        FactorySession Load()
        {
            store = new RevisionStore(settings.unlimited ? ROOT + "-essai" : ROOT, disk);
            var g = store.Load(t => new FactorySession(site, FactoryState.Read(t), settings.unlimited));
            returned = 0;
            if (g != null) returned = g.CreditAbsence(Utc());
            var s = g ?? new FactorySession(site, null, settings.unlimited);
            s.MarkTime(Utc());
            return s;
        }
        public bool Save(bool quiet = false)
        {
            if (broken || frozen || session.showcase || !Owner()) return false;
            try { session.MarkTime(Utc()); store.Save(session.Serialize()); savedAt = DateTime.Now; return true; }
            catch (Exception e) { Debug.LogWarning("Sauvegarde : " + e.Message); if (!quiet || !warned) hud.Toast("<b>L'enregistrement a échoué</b>"); warned = true; return false; }
        }
        public string SaveNote() => memory ? "Dossier de sauvegarde inaccessible" : session.showcase ? "Vitrine : rien n’est enregistré" : savedAt is DateTime d ? "Dernière sauvegarde à " + d.ToString("HH:mm") : "Automatique";
        // Une seule fenêtre écrit : la dernière qui a pris la main.
        void Claim() { try { disk.Set(ROOT + "/onglet", id); } catch (Exception e) { Debug.LogWarning("Sauvegarde : " + e.Message); } }
        bool Owner() { try { string o = disk.Get(ROOT + "/onglet"); return string.IsNullOrEmpty(o) || o == id; } catch (Exception) { return true; } }
        void Guard() { if (frozen && hud.modal != null && hud.modal.name == "ailleurs") return; if (!Owner()) { frozen = true; hud.Close(); hud.Ask(new View { name = "ailleurs" }); sound.Sleep(true); } }

        void Swap(FactorySession next)
        {
            if (next != session) { session = next; Listen(next); }
            clock.acc = 0; hud.Close(); hud.Dismiss(); world.ClearParticles(); over.Clear_(); Bounds(); rig.Recentre(); hud.Refresh(true);
        }
        void Welcome()
        {
            var w = session.state.wallet;
            if (store.Recovered) hud.Toast("<b>Sauvegarde précédente restaurée</b>");
            if (w.baseCash > 0) hud.Ask(new View { name = "retour" });
            else if (returned > 0) hud.Toast($"{Icon("coin")}<b>+{Money(returned)} en votre absence</b>", "gold");
            returned = 0;
        }

        // ---------------------------------------------------------------- événements de la simulation
        readonly HashSet<FactorySession> heard = new HashSet<FactorySession>();
        void Listen(FactorySession s)
        {
            if (!heard.Add(s)) return;
            s.Raised += e =>
            {
                if (s != session) return;
                if (e.kind == Happening.Sale) { over.AddGain(e.at.x, e.at.z + 1, e.coins); return; }
                if (e.kind == Happening.Opened)
                {
                    bool park = e.index == PARC; var f = park ? null : site.facilities[e.index]; int level = park ? s.state.parkingLevel : s.Level(e.index); var at = world.Anchor(s, e.index);
                    if (settings.particles) world.Burst(at.x, at.z, new[] { "#ffc233", "#ff6b57", "#2f80ed", "#3fb96f", f != null ? f.color : "#ffffff" }.Select(Tone.Rgb).ToArray());
                    sound.Play("ouverture");
                    hud.Toast($"{Icon(park ? "parc" : f.id)}<b>{(park ? $"Parc de livraison : {s.StallCount} places" : level == 1 ? $"{f.label} : ouvert" : $"{f.label} : {f.stages[level - 1]}")}</b>");
                }
                else if (e.kind == Happening.Goal) { sound.Play("objectif"); hud.Toast($"{Icon("trophy")}<b>{site.goals[e.index].label}</b><b>+{Money(e.coins)}</b>", "gold"); }
                else if (e.kind == Happening.Purchased) { sound.Play("achat"); if (e.upgrade == Buy.Zone) Bounds(); }
                else if (e.kind == Happening.Boost) sound.Play("achat");
            };
        }

        // ---------------------------------------------------------------- actions de l'interface
        bool Spend(Func<Wallet, long, long?> change, string good = "achat")
        {
            var g = session; bool ok = Wallet.Transact(g, change, () => g.showcase || Save());
            sound.Play(ok ? good : "refus"); if (!ok) hud.Toast("<b>Opération refusée</b>"); hud.Refresh(true); return ok;
        }
        public void Act(string what, Node d)
        {
            var g = session; var w = g.state.wallet; string Get(string k) => d?.Get(k); int Int(string k) => int.Parse(Get(k)); void Click() => sound.Play("clic");
            sound.Wake();
            switch (what)
            {
                case "buy":
                {
                    var kind = (Buy)Enum.Parse(typeof(Buy), Get("kind")); int i = Int("index"); var q = g.Offer(kind, i);
                    // Le prix a bougé depuis l'affichage : on montre le nouveau, on ne débite rien.
                    if (q.level != Int("level") || q.cost != long.Parse(Get("cost"))) { hud.Refresh(true); return; }
                    if (!g.Purchase(q)) { sound.Play("refus"); hud.Refresh(true); return; }
                    if (kind == Buy.Zone) { var z = site.zones[i]; var l = z.land[0]; hud.Close(); rig.Focus((l[0] + l[1]) / 2, (l[2] + l[3]) / 2, 17); hud.Toast($"{Icon("land")}<b>{z.label} : terrain acheté</b>"); }
                    Save(true); hud.Refresh(true); break;
                }
                case "pick": Click(); hud.page.pick = Get("key"); hud.Refresh(true); break;
                case "open": Click(); Inspect(Int("index")); break;
                case "land": { Click(); int k = Int("index"); hud.Open(new View { name = "terrain", index = k }); rig.Frame(() => world.Plot(k), 11); break; }
                case "next": { var n = Pages.Next(g); if (n != null) Act(n.act, Node.Parse($"<button index='{n.index}' page='carnet'/>")[0]); break; }
                case "page": Click(); if (hud.page != null && hud.page.name == Get("page")) hud.Close(); else hud.Open(new View { name = Get("page") }); break;
                case "close": Click(); hud.Close(); break;
                case "close-modal": Click(); hud.Dismiss(); break;
                case "recentre": Click(); rig.Recentre(); break;
                case "shop": Click(); hud.Ask(new View { name = "boutique", tab = Get("tab") }); break;
                case "tab": Click(); hud.modal.tab = Get("key"); hud.Refresh(true); break;
                case "exchange": { int k = Int("index"); long rate = long.Parse(Get("rate")); Spend((x, c) => x.Exchange(k, rate, c)); break; }
                case "gift": Spend((x, c) => x.ClaimGift() ? c : (long?)null, "objectif"); break;
                case "pack": if (g.unlimited) { int k = Int("index"); Spend((x, c) => { x.gems += Wallet.Packs[k].gems; return c; }); } break;
                case "boost-open": Click(); hud.Ask(new View { name = "boost", quote = g.BoostLeft > 0 ? null : g.QuoteBoost() }); break;
                case "boost": if (g.BuyBoost(hud.modal.quote)) { hud.Dismiss(); Save(true); } else sound.Play("refus"); hud.Refresh(true); break;
                case "collect": { int k = Int("mult"); long t = w.ticket; if (Spend((x, c) => x.Collect(t, k, c), k > 1 ? "objectif" : "achat")) hud.Dismiss(); break; }
                case "offer": if (w.offer == null) break; Click(); hud.Ask(new View { name = "offre", offer = w.offer, stamp = w.shownAt }); break;
                case "dismiss": Click(); w.Dismiss(); hud.Dismiss(); hud.Refresh(true); break;
                case "video": Click(); hud.Ask(new View { name = "video", age = 0, length = 4, then = Get("then"), offer = w.offer, stamp = w.shownAt, ticket = w.ticket }); break;
                case "cancel-video": { Click(); string back = hud.modal.then; hud.Dismiss(); if (back == "double") hud.Ask(new View { name = "retour" }); break; }
                case "rename": Click(); hud.Ask(new View { name = "nom" }); break;
                case "set-name": { string v = hud.NameField.Trim(); if (v.Length > 22) v = v.Substring(0, 22); g.state.name = v == "" ? null : v; Click(); hud.Dismiss(); Mac.Title(g.state.name ?? site.title); Save(true); hud.Refresh(true); break; }
                case "save": if (Save()) { sound.Play("achat"); hud.Toast($"{Icon("check")}<b>Partie enregistrée</b>"); } else sound.Play("refus"); hud.Refresh(true); break;
                case "toggle": Toggle(Get("key")); break;
                case "season": Click(); hud.Ask(new View { name = "millesime" }); break;
                case "season-yes": if (g.StartSeason()) { Swap(g); Save(true); sound.Play("objectif"); hud.Toast($"{Icon("trophy")}<b>Millésime {g.state.season + 1}</b>", "gold"); } break;
                case "reset": Click(); hud.Ask(new View { name = "recommencer" }); break;
                case "reset-yes":
                case "fresh-start":
                {
                    var s = what == "reset-yes" ? FactorySession.Restart(site, g, settings.unlimited) : new FactorySession(site, null, settings.unlimited);
                    // Une sauvegarde illisible est mise de côté avant d'être remplacée.
                    if (what == "fresh-start") for (int i = 0; i < 2; i++) { string raw = disk.Get(store.Slot(i)); if (raw != null) disk.Set(store.Slot(i) + ".illisible", raw); }
                    store.Clear(); frozen = false; plain = null; Swap(s); Claim(); Save(true); break;
                }
                case "take-over": Claim(); frozen = false; sound.Sleep(false); Swap(Load()); Welcome(); break;
            }
        }

        void Toggle(string key)
        {
            var o = settings; var g = session;
            sound.Play("clic");
            if (key == "offers") { var w = g.state.wallet; w.quiet = !w.quiet; if (w.quiet) w.Dismiss(); Save(true); }
            else if (key == "showcase")
            {
                if (g.showcase) { var back = plain; plain = null; back.MarkTime(Utc()); Swap(back); }
                else { Save(true); plain = g; Swap(FactorySession.Complete(site)); }
                hud.Open(new View { name = "reglages" }); return;
            }
            else if (key == "unlimited")
            {
                if (g.showcase) { var back = plain; plain = null; session = back; }
                Save(true); o.unlimited = !o.unlimited; WriteSettings();
                try { Swap(Load()); }
                catch (Exception e) { frozen = true; Swap(new FactorySession(site, null, o.unlimited)); hud.Ask(new View { name = "panne", message = e.Message }); return; }
                session.state.wallet.baseCash = session.state.wallet.absenceSeconds = 0; hud.Open(new View { name = "reglages" }); return;
            }
            else
            {
                if (key == "reduced") o.reduced = !o.reduced; else if (key == "large") o.large = !o.large; else if (key == "particles") o.particles = !o.particles;
                ApplySettings(); WriteSettings();
            }
            hud.Refresh(true);
        }
        public void Set(string key, double value) { if (key == "music") settings.music = value; else settings.effects = value; sound.Wake(); ApplySettings(); settingsKey = key; settingsAt = Time.unscaledTimeAsDouble + .2; }
        void WriteSettings() { settingsAt = -1; try { disk.Set(ROOT + "/reglages", JsonUtility.ToJson(settings)); } catch (Exception e) { Debug.LogWarning("Réglages : " + e.Message); } }
        void ApplySettings()
        {
            var o = settings; sound.Volumes(o.music, o.effects); root.EnableInClassList("reduced", o.reduced); hud.Enlarge(o.large);
            if (!o.particles) world.ClearParticles(); Mac.Title(session.state.name ?? site.title);
        }

        // ---------------------------------------------------------------- carte
        void Inspect(int i)
        {
            hud.Open(new View { name = i == PARC ? "parc" : "facility", index = i });
            rig.Frame(() => world.Subject(session, i), 7.5);
        }
        void Bounds()
        {
            var b = new CameraRig.Limits { x0 = -40, x1 = 42, z0 = -31, z1 = 12 };
            for (int k = 0; k < session.state.zones; k++) foreach (var l in site.zones[k].land) { b.x0 = Math.Min(b.x0, l[0]); b.x1 = Math.Max(b.x1, l[1]); b.z1 = Math.Max(b.z1, l[3] - 4); }
            rig.bounds = b;
        }
        void Fit()
        {
            double r = Mac.Ratio; if (Screen.width == width && Screen.height == height && r == ratio) return;
            width = Screen.width; height = Screen.height; ratio = r; double w = width / r, h = height / r;
            if (gl.Resize(width, height)) map.style.backgroundImage = Background.FromRenderTexture(gl.image);
            rig.Resize(w, h); hud.Resize(w, h); panel.scale = (float)(r * hud.unit);
        }
        double ViewW => width / ratio; double ViewH => height / ratio;
        void Gestures()
        {
            var touch = new Dictionary<int, Vector2>(); Vector2 start = default; bool one = false, drag = false; double spread = 0; var trail = new List<(double t, float x, float y)>();
            Vector2 At(IPointerEvent e) => (Vector2)e.position * hud.unit;
            (float x, float y, double d) Mid() { var p = touch.Values.Take(2).ToArray(); return ((p[0].x + p[1].x) / 2, (p[0].y + p[1].y) / 2, (p[0] - p[1]).magnitude); }
            map.RegisterCallback<PointerDownEvent>(e =>
            {
                keyboard = false; sound.Wake(); map.CapturePointer(e.pointerId); var p = At(e); touch[e.pointerId] = p;
                if (touch.Count == 1) { start = p; one = true; drag = false; trail.Clear(); rig.vx = rig.vz = 0; } else { one = false; spread = Mid().d; }
            });
            map.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!touch.TryGetValue(e.pointerId, out var p)) return;
                var q = At(e);
                if (touch.Count >= 2) { var a = Mid(); touch[e.pointerId] = q; var b = Mid(); rig.Pan(b.x - a.x, b.y - a.y); if (spread > 0) rig.Zoom(b.d / spread, b.x, b.y); spread = b.d; return; }
                touch[e.pointerId] = q;
                if (one && !drag && (q - start).magnitude > 9) { drag = true; if (hud.page != null) hud.Close(); }
                if (!one || drag) { rig.Pan(q.x - p.x, q.y - p.y); trail.Add((Time.realtimeSinceStartupAsDouble, q.x, q.y)); if (trail.Count > 6) trail.RemoveAt(0); }
            });
            void Up(int pointer, Vector2 at, bool real)
            {
                if (!touch.Remove(pointer)) return;
                if (map.HasPointerCapture(pointer)) map.ReleasePointer(pointer);
                if (one && !drag && real) Touched(at.x, at.y);
                else if (one && drag && trail.Count > 2 && !settings.reduced) { var a = trail[0]; var b = trail[trail.Count - 1]; double t = b.t - a.t; if (Time.realtimeSinceStartupAsDouble - b.t < .06 && t > .01) rig.Fling((b.x - a.x) / t, (b.y - a.y) / t); }
                one = false;
            }
            map.RegisterCallback<PointerUpEvent>(e => Up(e.pointerId, At(e), true)); map.RegisterCallback<PointerCancelEvent>(e => Up(e.pointerId, default, false)); map.RegisterCallback<PointerCaptureOutEvent>(e => Up(e.pointerId, default, false));
            map.RegisterCallback<WheelEvent>(e => { var p = e.mousePosition * hud.unit; wheel = e.delta.y; rig.Zoom(Math.Exp(-e.delta.y * Notch), p.x, p.y); e.StopPropagation(); });
        }
        const double Notch = .14 / 3;                                // Unity compte 3 par cran de molette ; le web, 100 points × .0014
        public float wheel;

        bool Typing => root.panel?.focusController?.focusedElement is VisualElement v && (v is TextField || v.GetFirstAncestorOfType<TextField>() != null);
        void Typed(char c)
        {
            var k = Keyboard.current; if (broken || Typing || hud.modal != null || k.ctrlKey.isPressed || k.leftMetaKey.isPressed || k.rightMetaKey.isPressed) return;
            if (c == '+' || c == '=') rig.Zoom(1.15, ViewW / 2, ViewH / 2); else if (c == '-') rig.Zoom(1 / 1.15, ViewW / 2, ViewH / 2);
            else if (c == 'u' || c == 'U') { keyboard = true; hud.Press(Node.Parse("<button do='page' page='usine'/>")[0]); }
        }
        void Keys(double dt)
        {
            var k = Keyboard.current; if (k == null) return;
            if (k.tabKey.wasPressedThisFrame) keyboard = true;
            if (k.escapeKey.wasPressedThisFrame) { if (hud.modal != null) { if (!Modals.Of(hud.modal, session).locked) Act("close-modal", null); } else if (hud.page != null) Act("close", null); return; }
            if ((k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) && Typing) { Act("set-name", null); return; }
            int x = (k.leftArrowKey.isPressed ? 60 : 0) - (k.rightArrowKey.isPressed ? 60 : 0), y = (k.upArrowKey.isPressed ? 60 : 0) - (k.downArrowKey.isPressed ? 60 : 0);
            if (x == 0 && y == 0) { held = 0; return; }
            if (hud.modal != null || root.panel.focusController.focusedElement != map) return;
            // Même cadence que la répétition des touches : une fois, une pause, puis en continu.
            bool once = held == 0; held += dt; if (once) rig.Pan(x, y); else while (held > .45) { rig.Pan(x, y); held -= .033; }
        }

        // Fenêtre cachée : le jeu s'arrête, et le temps caché compte comme une absence.
        void Sight()
        {
            bool now = test == null ? Mac.Hidden : test.hide; if (now == hidden) return;
            hidden = now;
            if (hidden) { Save(true); sound.Sleep(true); away = Utc(); return; }
            sound.Sleep(frozen); if (frozen || away == 0 || session.showcase) return;
            long gone = Utc() - away; away = 0;
            if (gone < 20) { session.MarkTime(Utc()); return; }
            returned = session.CreditAbsence(Utc()); Save(true);
            if (hud.modal == null) Welcome();
        }
        void Touched(double x, double y)
        {
            int hit = world.Pick(session, rig, x, y);
            if (hit == World.Offer) Act("offer", null);
            else if (hit == World.NextLand) Act("land", Node.Parse($"<button index='{session.state.zones}'/>")[0]);
            else if (hit != World.Nothing) { sound.Play("clic"); session.state.hintSeen = true; Inspect(hit); }
            else if (hud.page != null) Act("close", null);
        }

        // ---------------------------------------------------------------- boucle
        void Second()
        {
            var g = session; var w = g.state.wallet; var m = hud.modal;
            seconds++;
            if (frozen) return;
            w.PlayedSecond(Utc());
            w.MapSecond((long)Math.Floor(g.OrdinaryIncome), g.CoachAvailable, hud.page == null && m == null && !g.showcase);
            if (m != null && m.name == "offre" && (w.offer != m.offer || w.shownAt != m.stamp)) hud.Dismiss();
            if (!g.showcase) g.MarkTime(Utc());
            if (seconds % 12 == 0) Save(true);
            if (seconds % 2 == 0) Guard();
        }
        void Video(double dt)
        {
            var m = hud.modal; if (m == null || m.name != "video") return;
            m.age += dt; hud.Animate(m.age); if (m.age < m.length) return;
            var g = session; hud.Dismiss();
            bool ok = Wallet.Transact(g, (w, c) => m.then == "double" ? w.Collect(m.ticket, 2, c) : w.Redeem(m.offer, m.stamp, c), () => g.showcase || Save());
            sound.Play(ok ? "objectif" : "refus");
            hud.Toast($"<b>{(ok ? m.then == "double" ? "Gains doublés" : m.offer == "prime" ? "Commande encaissée" : "Le car arrive" : "Offre terminée")}</b>", ok ? "gold" : "");
            if (!ok && m.then == "double") hud.Ask(new View { name = "retour" });
        }
        void Update()
        {
            if (broken) return;
            Sight(); if (hidden) return;
            double dt = Math.Min(.25, Math.Max(0, Time.unscaledDeltaTime)), time = Time.unscaledTimeAsDouble; var o = settings;
            Fit(); sound.Tick(); Keys(dt);
            long from = System.Diagnostics.Stopwatch.GetTimestamp();
            clock.Advance(dt, frozen, () => { session.Step(); if (session.Tick % Hz == 0) Second(); });
            Spent(2, from);
            Video(dt); hud.Watch();
            tickUi += dt; if (tickUi > .2) { tickUi = 0; hud.Refresh(); }
            if (settingsAt >= 0 && time > settingsAt) { WriteSettings(); if (settingsKey == "effects") sound.Play("clic"); }
            var cover = hud.Covered; double ease = o.reduced ? 1 : 1 - Math.Exp(-dt * 10); rig.bottom += (cover.bottom - rig.bottom) * ease; rig.right += (cover.right - rig.right) * ease;
            rig.free = (62 * hud.unit, hud.page != null ? cover.bottom : 84 * hud.unit, cover.right, cover.bottom);
            rig.Step(dt, o.reduced); rig.Update();
            Hover();
            double t = o.reduced ? 1 : clock.Interpolation; long begun = System.Diagnostics.Stopwatch.GetTimestamp();
            world.Draw(session, t, dt, time, rig, o.particles && !o.reduced, o.reduced);
            begun = Spent(0, begun);
            gl.Render(rig, (float)(o.reduced ? 0 : time), new Color(.42f, .68f, .32f));
            begun = Spent(1, begun);
            over.Show(session, world, rig, t, dt, time, hud.unit, hud.Busy, o.reduced, !session.state.hintSeen && hud.page == null && hud.modal == null);
        }
        // Temps passé par partie : 0 la carte, 1 l'envoi à la carte graphique, 2 la simulation, 3 ce qui flotte au-dessus. Lu par l'épreuve.
        public static readonly double[] spent = new double[4];
        public static long Spent(int k, long begun) { long now = System.Diagnostics.Stopwatch.GetTimestamp(); spent[k] += (now - begun) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; return now; }
        // La main au-dessus de ce qui se touche ; le pincement du pavé tactile.
        Vector2 seen; bool hand;
        void Hover()
        {
            double pinch = Mac.Pinch(); var mouse = Mouse.current; if (mouse == null || !Application.isFocused) return;
            var px = mouse.position.ReadValue(); if (px.x < 0 || px.y < 0 || px.x > width || px.y > height) { hand = false; return; }
            double x = px.x / ratio, y = (height - px.y) / ratio;
            if (pinch != 0 && hud.modal == null) rig.Zoom(Math.Exp(pinch), x, y);
            if (px == seen) return; seen = px;
            var under = root.panel.Pick(new Vector2((float)(x / hud.unit), (float)(y / hud.unit))); var tap = under as Tap ?? under?.GetFirstAncestorOfType<Tap>();
            bool on = tap != null ? !tap.Off : under == map && world.Pick(session, rig, x, y) != World.Nothing;
            if (on || hand) Mac.Hand = on; hand = on;
        }
        void OnDestroy() { gl?.Dispose(); }
        public (int calls, int triangles) Load3D => (gl.calls, gl.triangles);
    }
}
