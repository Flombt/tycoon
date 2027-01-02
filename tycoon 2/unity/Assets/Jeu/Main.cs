using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Vallee
{
    // Assemble tout : horloge, gestes, sauvegarde, réglages. Une seule boucle ; la partie avance à 30 pas par seconde.
    // Traduit de js/main.js. `Main` est posé dans la scène et prête à `Game` ce qui appartient à Unity.
    public sealed class Main : MonoBehaviour
    {
        public Material paint;
        public PanelSettings panel;
        public StyleSheet style;
        public Game game;
        public Kit kit;
        VisualElement host;
        bool failed;

        void Start()
        {
            Application.runInBackground = true;   // la fenêtre recouverte est mise en pause par Native.Hidden, comme un onglet caché
            QualitySettings.vSyncCount = 1;
            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = panel;
            host = document.rootVisualElement;
            host.styleSheets.Add(style);
            host.AddToClassList("jeu");
            string film = Capture.Folder;
            // Unity compte la fenêtre en pixels : sur un écran Retina, « 486 × 864 » ne ferait que 243 points de large.
            float dense = Native.Density;
            if (!Screen.fullScreen && dense > 1 && Screen.width / dense < 320) Screen.SetResolution(Mathf.RoundToInt(Screen.width * dense), Mathf.RoundToInt(Screen.height * dense), false);
            try
            {
                if (!SystemInfo.supportsComputeShaders || SystemInfo.maxComputeBufferInputsVertex < 2) throw new NotSupportedException("cette carte graphique ne sait pas lire de tampons dans le shader");
                kit = new Kit(paint);
                game = new Game(new FolderDisk(film != null ? Path.Combine(film, "sauvegarde") : Path.Combine(Application.persistentDataPath, "sauvegarde")), kit, host, panel, film != null);
                if (film != null) gameObject.AddComponent<Capture>().Begin(this, film);
            }
            catch (Exception e) { Fail("Le jeu n’a pas pu démarrer : " + e.Message, e); }
            AudioSettings.OnAudioConfigurationChanged += Heard;
        }
        void Heard(bool device) => game?.sound.Retune(AudioSettings.outputSampleRate);
        void Fail(string text, Exception e)
        {
            failed = true;
            Debug.LogException(e);
            host.Clear();
            var l = new Label(text);
            l.AddToClassList("panne");
            host.Add(l);
        }
        void Update()
        {
            if (failed || game == null || Capture.Holding) return;
            try { game.Tick(Time.realtimeSinceStartupAsDouble * 1000); }
            catch (Exception e) { game.Save(); Fail("Le jeu s’est interrompu. La partie est sauvegardée : relancez-le.", e); }
        }
        void OnApplicationQuit() { if (!failed) game?.Save(); }
        void OnAudioFilterRead(float[] data, int channels) => game?.sound.Render(data, channels);
        void OnDestroy() { AudioSettings.OnAudioConfigurationChanged -= Heard; kit?.Dispose(); }
    }

    public sealed class Game
    {
        const int HZ = Session.HZ;
        static double Utc => (DateTime.UtcNow - DateTime.UnixEpoch).TotalMilliseconds / 1000;
        static string N(double v) => Fmt.Nombre(v);

        public readonly Site site = SiteMap.Make();
        public readonly Desk desk = new Desk();
        public readonly CameraRig camera = new CameraRig();
        public readonly World world;
        public readonly Hud ui;
        public readonly Sound sound;
        readonly IDisk disk;
        readonly Kit kit;
        readonly PanelSettings panel;
        readonly VisualElement map, over;
        readonly bool film;
        RevisionStore store;
        Session own;
        string message = "";
        double credit, left, last = -1, second, tock, quality = 1, pixel = 1, hiddenAt;
        int slow, saves;
        bool warned, hidden;
        Vector2Int seen;
        float density = 1;
        public long follow;
        public bool keyboard;

        public Session session => desk.session;
        public Settings settings => desk.settings;
        public string profile => desk.profile;
        public double Pixel => pixel;
        public double Left => left;

        public Game(IDisk disk, Kit kit, VisualElement host, PanelSettings panel, bool film)
        {
            this.disk = disk; this.kit = kit; this.panel = panel; this.film = film;
            desk.whole = true;
            desk.settings = Settings.Read(disk.Get("vallee/reglages"));
            if (!settings.calme && !settings.choisi && !film && Native.Calm) settings.calme = true;
            desk.profile = settings.essai ? "essai" : "normale";
            sound = new Sound(settings, AudioSettings.outputSampleRate);
            Load();
            world = new World(kit, session, true);
            camera.south = Nature.SOUTH;
            camera.first = world.Start();
            map = new VisualElement { name = "monde" };
            over = new VisualElement { name = "cadrans", pickingMode = PickingMode.Ignore };
            var layer = new VisualElement { name = "interface", pickingMode = PickingMode.Ignore };
            foreach (var e in new[] { map, over, layer }) { e.AddToClassList("plein-ecran"); host.Add(e); }
            over.generateVisualContent += c => Hud.Dials(c, DialPlan.Place(camera, world.dials, ui.solid, world.Signs()));
            ui = new Hud(this, layer);
            Apply();
            Resize();
            camera.Home();
            Gestures();
            Native.WatchPinch();
            if (message.Length > 0) ui.Say("disque", message);
            WelcomeBack();
            ui.Update();
        }

        // ---------------------------------------------------------------- partie et sauvegarde
        void Load()
        {
            store = new RevisionStore(disk, "vallee/" + profile);
            var saved = store.Load(text => Session.Read(site, text));
            message = "";
            if (store.damaged) { store.SetAside((long)Math.Floor(Utc * 1000)); message = "Sauvegarde illisible, mise de côté"; }
            else if (store.recovered) message = "Sauvegarde précédente reprise";
            desk.session = saved ?? new Session(site);
            session.unlimited = profile == "essai";
            Listen();
            if (saved != null) credit = session.CreditAbsence(Utc); else { session.MarkTime(Utc); credit = 0; }
        }
        // Un seul abonné par partie : revenir à une partie déjà écoutée ne double pas ses sons.
        void Listen()
        {
            session.Silence();
            session.sight = (at, nose) => camera.Shows(at, nose, Session.CAR_LENGTH / 2);
            session.On(Heard);
        }
        void Heard(News e)
        {
            if (e.kind == "vente") sound.Fx("vente");
            else if (e.kind == "ouvert") sound.Fx("ouvert");
            else if (e.kind == "objectif") { sound.Fx("objectif"); ui.Say("cible", site.goals[e.index].label, "+ " + N(e.coins) + (e.gems > 0 ? " et " + Js.Text(e.gems) + " flocons" : "")); }
        }
        public void Swap(Session next)
        {
            desk.session = next;
            Listen();
            world.Bind(next);
            follow = 0;
            ui.Close();
            camera.Home();
            camera.bounds = world.bounds;
        }
        public bool Save(bool loud = false)
        {
            if (session.showcase) return false;
            session.MarkTime(Utc);
            bool ok;
            // Un état incohérent n'écrase jamais une bonne sauvegarde : le texte est relu avec les règles de reprise avant d'être écrit.
            try { string text = session.Write(); Session.Read(site, text); ok = store.Save(text); }
            catch (Exception e) when (e is FormatException || e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException || e is ArgumentException) { ok = false; Debug.LogWarning("Sauvegarde refusée : " + e.Message); }
            if (loud) ui.Say("disque", ok ? "Partie sauvegardée" : "Sauvegarde impossible");
            if (!ok && !loud && !warned) { warned = true; ui.Say("disque", store.Stale ? "La vallée est ouverte dans une autre fenêtre" : "Sauvegarde impossible"); }
            if (ok) warned = false;
            return ok;
        }
        void WelcomeBack()
        {
            if (session.state.wallet.baseCash > 0 && !session.showcase) ui.Open("retour");
            else if (credit > 0) ui.Say("piece", "Pendant votre absence", "+ " + N(credit));
            credit = 0;
        }
        public void Visible(bool on, double ms)
        {
            if (!on) { Save(); sound.Pause(true); hiddenAt = Utc; return; }
            sound.Pause(false);
            if (hiddenAt > 0 && !session.showcase) credit = Utc - hiddenAt > 20 ? session.CreditAbsence(Utc) : 0;
            last = ms;
            WelcomeBack();
        }

        // ---------------------------------------------------------------- réglages et profils
        void Apply() { ui.Look(settings); sound.Volumes(); }
        void Keep()
        {
            try { disk.Set("vallee/reglages", settings.Write()); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.LogWarning("Réglage gardé pour cette partie seulement : " + e.Message); }
            Apply();
        }
        public void SetName(string value) => session.state.name = value.Length > 24 ? value.Substring(0, 24) : value;
        public void Set(string key, double value) { if (key == "musique") settings.musique = value; else settings.effets = value; Keep(); }
        public void Set(string key, bool value)
        {
            switch (key)
            {
                case "calme": settings.calme = value; settings.choisi = true; break;
                case "grand": settings.grand = value; break;
                case "neige": settings.neige = value; break;
                case "essai": settings.essai = value; break;
                default: throw new ArgumentException("réglage inconnu : " + key);
            }
            Keep();
        }
        public void ToggleOffers() { var w = session.state.wallet; w.quiet = !w.quiet; if (w.quiet) w.Dismiss(); }
        public void ToggleTrial()
        {
            Save();
            Set("essai", profile != "essai");
            desk.profile = settings.essai ? "essai" : "normale";
            Load();
            credit = 0;
            Swap(session);
            ui.Say(profile == "essai" ? "infini" : "sapin", profile == "essai" ? "Vallée d’essai, enregistrée à part" : "De retour dans votre vallée");
        }
        public void ToggleShowcase()
        {
            if (session.showcase) { var mine = own; own = null; mine.MarkTime(Utc); Swap(mine); return; }
            Save();
            own = session;
            Swap(Session.Complete(site));
            camera.h = camera.Portrait ? 26 : 22;
            ui.Say("etoile", "Tout est construit. Votre vallée vous attend");
        }
        public void Erase()
        {
            store.Clear();
            var fresh = new Session(site) { unlimited = profile == "essai" };
            fresh.MarkTime(Utc);
            Swap(fresh);
            Save();
            ui.Say("sapin", "Une nouvelle vallée commence");
        }

        // ---------------------------------------------------------------- achats
        public bool Buy(string kind, int index, bool quiet)
        {
            var s = session;
            var o = s.Quote(kind, index);
            bool first = kind == "level" && o.level == 0;
            if (!s.Buy(o)) { if (!quiet) sound.Fx("refus"); return false; }
            sound.Fx("achat");
            if (s.state.hint < 1) s.state.hint = 1;
            if (first) { var f = site.facilities[index]; ui.Close(); camera.Frame(f.x, f.z + f.d * .3, Math.Max(camera.Portrait ? 16 : 13, f.w * (camera.Portrait ? 1 : .8)), .48); camera.moved = true; follow = 0; }
            if (kind == "zone") { var n = site.nodes[s.firsts[index]]; ui.Close(); camera.Frame(n.x, n.z, 19, .5); camera.moved = true; follow = 0; }
            Save();
            return true;
        }
        bool Tx(Func<Wallet, double, double> change, string effect = "achat") { bool ok = Wallet.Transaction(session, change, () => session.showcase || Save()); sound.Fx(ok ? effect : "refus"); return ok; }
        public bool Boost(BoostQuote q) { bool ok = session.BuyBoost(q); sound.Fx(ok ? "ouvert" : "refus"); if (ok) { Save(); ui.Close(); } return ok; }
        public bool Exchange(int k, double minute) => Tx((w, c) => w.Exchange(k, minute, c));
        public bool ClaimGift() => Tx((w, c) => w.ClaimGift() ? c : -1, "objectif");
        public bool Redeem(string offer, long stamp) { bool ok = Tx((w, c) => w.Redeem(offer, stamp, c), offer == "traineau" ? "traineau" : "objectif"); if (ok) ui.Close(); return ok; }
        public bool Collect(int times, long ticket) => Tx((w, c) => w.Collect(ticket, times == 3, c));
        public bool Season() { if (!session.StartSeason()) return false; sound.Fx("objectif"); camera.Home(); ui.Close(); Save(); ui.Say("calendrier", "Hiver " + (session.state.season + 1)); return true; }

        // ---------------------------------------------------------------- aide du départ, liée au second geste
        public (string text, bool free) Hint()
        {
            int hint = session.state.hint;
            if (session.showcase || hint >= 2 || follow != 0) return (null, false);
            // Le premier geste est montré par le repère et l'étape suivante (Hud) : il reste à dire que les bâtiments se touchent.
            return hint == 0 ? (null, false) : ("Touchez un bâtiment pour l’améliorer", true);
        }
        // La place laissée à la carte par les compteurs et par la plus grande fiche (max-height de .feuille, onglet compris), en pixels.
        public Area Free => camera.Portrait || camera.width < 720 ? new Area(8, camera.width - 8, 66, camera.height * (settings.grand ? .24 : .305) - 20) : new Area(12, camera.width - 460, 16, camera.height - 84);
        public void Show(int index)
        {
            var c = camera; var s = session;
            if (s.state.hint == 1) s.state.hint = 2;
            follow = 0;
            ui.Open("batiment", index);
            if (!s.Raised(index)) return;
            // La carte ne bouge que si la fiche ou les compteurs cacheraient une partie du bâtiment, faîte et pièces mobiles compris.
            var shape = world.Outline(index); var area = Free;
            if (!c.Sees(shape, area)) c.Show(shape, area, c.Portrait ? Math.Min(c.h, 19) : c.h);
        }
        public void FollowOne(int index)
        {
            var all = session.state.visitors;
            var v = all.LastOrDefault(o => o.goal == index && o.phase != Phase.sortie && o.phase != Phase.retrait) ?? all.FirstOrDefault(o => o.phase == Phase.marche) ?? all.FirstOrDefault();
            if (v == null) return;
            follow = v.id;
            ui.Close();
            camera.h = Math.Min(camera.h, camera.Portrait ? 11 : 9);
        }
        public string FollowText()
        {
            var v = session.state.visitors.Find(o => o.id == follow);
            if (v == null) return "";
            string Place(int i) => site.facilities[i].label;
            if (v.phase == Phase.usage || v.phase == Phase.assis) return Place(v.goal);
            if (v.phase == Phase.retrait) return "Quitte la file";
            if (v.phase == Phase.file) return "File · " + Place(v.goal);
            if (v.goal >= 0) return "Vers · " + Place(v.goal);
            return v.leaving ? v.tree != 0 ? "Rentre avec son sapin" : "Rentre" : "Se promène";
        }

        // ---------------------------------------------------------------- gestes : glisser, pincer, molette, toucher
        void Gestures()
        {
            var on = new Dictionary<int, Vector2>();
            double travel = 0, spread = 0, start = 0;
            Vector2 middle = default;
            (double d, Vector2 at) Pair() { var p = on.Values.Take(2).ToArray(); return ((p[0] - p[1]).magnitude, (p[0] + p[1]) / 2); }
            map.RegisterCallback<PointerDownEvent>(e =>
            {
                keyboard = false;
                sound.Wake();
                map.panel.focusController.focusedElement?.Blur();
                map.CapturePointer(e.pointerId);
                on[e.pointerId] = e.position;
                if (on.Count == 1) { travel = 0; start = Time.realtimeSinceStartupAsDouble; } else { travel = 99; (spread, middle) = Pair(); }
            });
            map.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!on.TryGetValue(e.pointerId, out var from)) return;
                Vector2 to = e.position, d = to - from;
                on[e.pointerId] = to;
                if (on.Count == 1)
                {
                    travel += d.magnitude;
                    if (travel > 7) { camera.Pan(d.x, d.y); follow = 0; }
                }
                else if (on.Count == 2)
                {
                    var q = Pair();
                    camera.Pan(q.at.x - middle.x, q.at.y - middle.y);
                    if (q.d > 20 && spread > 20) camera.Zoom(spread / q.d, q.at.x, q.at.y);
                    spread = q.d; middle = q.at; follow = 0;
                }
            });
            void Up(int id, bool lifted, Vector2 at)
            {
                bool had = on.Remove(id);
                if (map.HasPointerCapture(id)) map.ReleasePointer(id);
                if (had && lifted && on.Count == 0 && travel <= 7 && Time.realtimeSinceStartupAsDouble - start < .6) Tap(at.x, at.y);
                if (on.Count == 1) travel = 99;
            }
            map.RegisterCallback<PointerUpEvent>(e => Up(e.pointerId, true, e.position));
            map.RegisterCallback<PointerCancelEvent>(e => Up(e.pointerId, false, e.position));
            map.RegisterCallback<PointerCaptureOutEvent>(e => Up(e.pointerId, false, default));
            map.RegisterCallback<WheelEvent>(e => { camera.Zoom(Math.Exp(Js.Clamp(e.delta.y * Native.WheelPixels, -60, 60) * .0032), e.mousePosition.x, e.mousePosition.y); follow = 0; });
        }
        // Le pincement du pavé tactile, sous le pointeur, quand il est sur la carte.
        void Pinch()
        {
            double m = Native.TakePinch();
            var mouse = Pointer.current;
            if (m == 0 || mouse == null) return;
            var p = mouse.position.ReadValue();
            float x = p.x / density, y = (seen.y - p.y) / density;
            if (map.panel?.Pick(new Vector2(x, y)) != map) return;
            camera.Zoom(1 / (1 + Js.Clamp(m, -.5, 1)), x, y); follow = 0;
        }
        static readonly (Key key, double x, double y)[] ARROWS = { (Key.LeftArrow, 60, 0), (Key.RightArrow, -60, 0), (Key.UpArrow, 0, 60), (Key.DownArrow, 0, -60) };
        double held;
        void Keys(double dt)
        {
            var k = Keyboard.current;
            if (k == null) return;
            if (k.anyKey.wasPressedThisFrame) { keyboard = true; ui.Keyboard(true); }
            if (k.escapeKey.wasPressedThisFrame) ui.Close();
            if (ui.Typing) return;
            // Une touche maintenue se répète comme au clavier : après 0,4 s, puis trente fois par seconde.
            bool any = ARROWS.Any(a => k[a.key].isPressed), fresh = ARROWS.Any(a => k[a.key].wasPressedThisFrame);
            if (!any) held = 0;
            else if (fresh) { held = 0; foreach (var a in ARROWS) if (k[a.key].wasPressedThisFrame) { camera.Pan(a.x, a.y); follow = 0; } }
            else { held += dt; while (held > .4) { held -= .033; foreach (var a in ARROWS) if (k[a.key].isPressed) { camera.Pan(a.x, a.y); follow = 0; } } }
        }
        public void Typed(char c)
        {
            if (ui.Typing) return;
            if (c == '+' || c == '=') camera.Zoom(.88, camera.width / 2, camera.height / 2);
            else if (c == '-') camera.Zoom(1.14, camera.width / 2, camera.height / 2);
        }
        public void Tap(double x, double y)
        {
            var hit = world.Pick(camera, x, y);
            if (hit == null) { ui.Close(); return; }
            sound.Fx("touche");
            if (hit.kind == "batiment") Show(hit.index); else ui.Open(hit.kind);
        }

        // ---------------------------------------------------------------- image
        void Resize()
        {
            density = Native.Density;
            seen = new Vector2Int(Screen.width, Screen.height);
            panel.scaleMode = PanelScaleMode.ConstantPixelSize;
            panel.scale = density;
            double w = Math.Max(1, seen.x / density), h = Math.Max(1, seen.y / density), d = Math.Min(2, density) * quality;
            kit.Resize((int)Js.Round(w * d), (int)Js.Round(h * d));
            map.style.backgroundImage = Background.FromRenderTexture(kit.Image);
            pixel = d;
            camera.bounds = world.bounds;
            camera.Resize(w, h);
            ui.Shape(w, h);
        }
        bool typing;
        public void Tick(double ms)
        {
            if (!typing && Keyboard.current != null) { typing = true; Keyboard.current.onTextInput += Typed; }
            if (seen.x != Screen.width || seen.y != Screen.height || Time.frameCount % 30 == 0 && Native.Density != density) Resize();
            bool away = !film && Native.Hidden;
            if (away != hidden) { hidden = away; Visible(!away, ms); }
            if (hidden) return;
            if (last < 0) last = ms;
            Keys(Math.Min(.25, Math.Max(0, (ms - last) / 1000)));
            Pinch();
            Loop(ms);
            ui.Tick();
        }
        public void Loop(double t)
        {
            double dt = Math.Min(.25, Math.Max(0, (t - last) / 1000));
            last = t;
            var s = session;
            left += dt * HZ;
            int n = (int)Math.Min(8, Math.Floor(left));
            left -= Math.Floor(left);
            while (n-- > 0) s.Step();
            second += dt;
            if (second >= 1)
            {
                second -= 1;
                if (!s.showcase)
                {
                    var w = s.state.wallet;
                    w.PlayedSecond(Math.Floor(Utc));
                    if (ui.page.Length == 0) w.MapSecond(s.StandardMinute, s.CoachAvailable, s.state.hint >= 2 && s.OpenCount >= 3);
                    s.MarkTime(Utc);
                    if (++saves % 10 == 0) Save();
                }
            }
            if (follow != 0)
            {
                var v = s.state.visitors.Find(o => o.id == follow);
                if (v == null) follow = 0;
                else if (World.Position(v, out double x, out double z)) { camera.Hold(); camera.moved = true; double k = 1 - Math.Exp(-dt * 5); camera.x += (x - camera.x) * k; camera.z += (z - camera.z) * k; }
            }
            camera.bounds = world.bounds;
            camera.Update(dt, settings.calme);
            world.Frame(dt, camera, Math.Min(1, left), settings.calme, settings.neige && !settings.calme ? 260 : 0, pixel, s.state.wallet.offer == "traineau" && !s.showcase);
            over.MarkDirtyRepaint();
            ui.Mark();
            tock += dt;
            if (tock > .12) { tock = 0; ui.Update(); }
            // Un appareil lent dessine un peu moins de points, jamais moins de pas de simulation.
            if (dt > .034 && dt < .2) slow++; else slow = Math.Max(0, slow - 1);
            if (film) slow = 0;
            if (slow > 90 && quality > .55) { quality *= .8; slow = 0; Resize(); }
        }
        // Pour -capture : repart d'un instant connu et avance l'horloge à la main, comme tests/driver.js.
        public void Rewind(double ms, bool fresh = false) { last = ms; left = 0; second = 0; tock = 0; if (fresh) world.time = 0; }
    }
}
