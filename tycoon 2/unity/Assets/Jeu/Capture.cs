using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Vallee
{
    // Tycoon.app … -capture <dossier> : joue un scénario court avec de vrais clics, sur une sauvegarde jetable rangée
    // dans ce dossier, enregistre les images et journal.txt, puis ferme le jeu. Sans cette option, rien ici ne sert.
    public sealed class Capture : MonoBehaviour
    {
        public static bool Holding;      // le scénario tient l'horloge
        public static string Folder { get { var a = Environment.GetCommandLineArgs(); int k = Array.IndexOf(a, "-capture"); return k >= 0 && k + 1 < a.Length ? Path.GetFullPath(a[k + 1]) : null; } }

        Main main;
        Game g;
        string folder;
        readonly List<string> log = new List<string>();
        int errors, failures;
        double clock;
        Vector2 at;
        Mouse mouse;

        // Les messages d'avant le scénario : ceux du chargement des polices, par exemple.
        static readonly List<string> early = new List<string>();
        static void Hear(string text, string trace, LogType type) { if (type != LogType.Log) early.Add(type + " · " + text); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void FromTheStart() { if (Folder != null) Application.logMessageReceived += Hear; }

        public void Begin(Main m, string into)
        {
            main = m; g = m.game; folder = into;
            Directory.CreateDirectory(folder);
            Application.logMessageReceived -= Hear;
            foreach (string t in early) Note("au chargement : " + t);
            Application.logMessageReceived += (text, trace, type) => { if (type != LogType.Log) { if (type != LogType.Warning) errors++; Note(type + " · " + text + "\n" + trace); } };
            StartCoroutine(Guard());
            // Un essai figé ne doit retenir ni la machine ni la file d'attente : sans image nouvelle pendant 60 s, le jeu se ferme.
            new System.Threading.Thread(() =>
            {
                for (int seen = -1, idle = 0; idle < 60; idle++) { if (frames != seen) { seen = frames; idle = 0; } System.Threading.Thread.Sleep(1000); }
                File.AppendAllText(Path.Combine(folder, "journal.txt"), "FIN · jeu figé, fermé par le fil de garde\n");
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }) { IsBackground = true }.Start();
        }
        volatile int frames;
        (int w, int h) first; // la taille demandée au lancement : le scénario y revient après les essais d’écrans
        void Note(string text) { log.Add(text); File.WriteAllLines(Path.Combine(folder, "journal.txt"), log); }
        void Check(string what, bool ok) { if (!ok) failures++; Note((ok ? "ok      " : "ÉCHEC   ") + what); }

        IEnumerator Guard()
        {
            var play = Play();
            while (true)
            {
                bool more;
                try { more = play.MoveNext(); }
                catch (Exception e) { Debug.LogException(e); break; }
                if (!more) break;
                yield return play.Current;
            }
            Note(errors == 0 && failures == 0 ? "FIN · aucune erreur" : "FIN · " + errors + " erreur(s), " + failures + " échec(s)");
            Application.Quit(errors + failures == 0 ? 0 : 1);
        }

        // ---------------------------------------------------------------- gestes : un état de souris envoyé au système d'entrées
        void Mouse_(Vector2 p, bool down, float wheel = 0)
        {
            float d = main.panel.scale;
            var px = new Vector2(p.x * d, Screen.height - p.y * d);
            var s = new MouseState { position = px, delta = px - at, scroll = new Vector2(0, wheel) }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, down);
            at = px;
            InputSystem.QueueStateEvent(mouse, s);
        }
        IEnumerator Type_(Keyboard k, Key key) { InputSystem.QueueStateEvent(k, new KeyboardState(key)); yield return null; yield return null; InputSystem.QueueStateEvent(k, new KeyboardState()); yield return null; yield return null; }
        IEnumerator Click(Vector2 p) { Mouse_(p, false); yield return null; Mouse_(p, true); yield return null; yield return null; Mouse_(p, false); yield return null; yield return null; }
        IEnumerator Drag(Vector2 a, Vector2 b)
        {
            Mouse_(a, false); yield return null; Mouse_(a, true); yield return null;
            for (int i = 1; i <= 12; i++) { Mouse_(Vector2.Lerp(a, b, i / 12f), true); yield return null; }
            Mouse_(b, false); yield return null; yield return null;
        }
        // Une fenêtre qui n'est pas au premier plan ignore la souris. Plutôt que de prendre le clavier à la personne,
        // le scénario demande lui-même à UI Toolkit de lire ces mêmes évènements.
        object reader; System.Reflection.MethodInfo read; object always;
        void Listen()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            const System.Reflection.BindingFlags ANY = (System.Reflection.BindingFlags)(4 | 8 | 16 | 32);
            var home = typeof(VisualElement).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility");
            reader = home?.GetProperty("defaultEventSystem", ANY)?.GetValue(null);
            read = reader?.GetType().GetMethods(ANY).FirstOrDefault(m => m.Name == "Update" && m.GetParameters().Length == 1 && m.GetParameters()[0].ParameterType.IsEnum);
            if (read != null) always = Enum.Parse(read.GetParameters()[0].ParameterType, "Always");
        }
        int alone;
        void Update() { frames++; if (always != null && !Application.isFocused) { alone++; read.Invoke(reader, new[] { always }); } }
        VisualElement Root => GetComponent<UIDocument>().rootVisualElement;
        Node Find(string act) { Node r = null; Root.Query<Node>().ForEach(n => { if (r == null && n.from?.act != null && n.from.act.StartsWith(act) && n.worldBound.width > 0) r = n; }); return r; }
        IEnumerator Press(string act)
        {
            var n = Find(act);
            if (n == null) { Check("bouton « " + act + " » présent", false); yield break; }
            var scroll = n.GetFirstAncestorOfType<ScrollView>();
            if (scroll != null) { scroll.ScrollTo(n); yield return null; yield return null; }
            // Une fiche qui arrive glisse un quart de seconde : on vise un bouton immobile, comme une personne.
            Vector2 seen = n.worldBound.center;
            for (int calm = 0, i = 0; calm < 6 && i < 240; i++) { yield return null; var now = n.worldBound.center; calm = (now - seen).sqrMagnitude < .01f ? calm + 1 : 0; seen = now; }
            var under = n.panel?.Pick(seen);
            if (n.panel == null || under == null || under != n && !n.Contains(under)) Note($"        « {act} » : bouton remplacé ou recouvert ({(n.panel == null ? "retiré" : under?.name + " " + under?.GetType().Name)}) en {seen}");
            yield return Click(seen);
        }
        IEnumerator Wait(float s) { yield return new WaitForSecondsRealtime(s); }
        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), t.EncodeToPNG());
            Destroy(t);
            // Sur chaque image : aucun texte ne sort de son bouton ni de sa carte.
            Root.Query<Label>().ForEach(l =>
            {
                if (l.worldBound.width < 1 || string.IsNullOrEmpty(l.text) || l.resolvedStyle.opacity < .1f) return;
                var box = l.parent; while (box != null && !cadres.Any(box.ClassListContains)) box = box.parent;
                if (box == null) return;
                float over = Mathf.Max(box.worldBound.xMin - l.worldBound.xMin, l.worldBound.xMax - box.worldBound.xMax);
                texts++; if (over > .6f && spilled.Add(l.text + " · " + Mathf.RoundToInt(Root.worldBound.width))) { failures++; Note($"ÉCHEC   « {l.text} » sort de son cadre de {over:0} points (image {name})"); }
            });
        }
        // Une voiture tout entière à l'écran, sans bouton dessus : ses quatre coins et son toit.
        bool Whole(Car c)
        {
            var p = g.session.CarPose(c, g.session.Tick * Session.STEP); var room = Root.worldBound; double x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9;
            foreach (double a in new[] { -1, 1 }) foreach (double b in new[] { -.75, .75 }) foreach (double y in new[] { 0, 1.35 })
            {
                var q = g.camera.Project(p.at.x + p.nose.x * a * Session.CAR_LENGTH / 2 + p.nose.z * b, y, p.at.z + p.nose.z * a * Session.CAR_LENGTH / 2 - p.nose.x * b);
                if (q.x < 0 || q.y < 0 || q.x > room.width || q.y > room.height) return false;
                x0 = Math.Min(x0, q.x); x1 = Math.Max(x1, q.x); y0 = Math.Min(y0, q.y); y1 = Math.Max(y1, q.y);
            }
            foreach (var b in g.ui.solid) if (x1 > b.x0 && x0 < b.x1 && y1 > b.y0 && y0 < b.y1) return false;
            return true;
        }
        int seenButtons; float nearIcon, nearEdge; readonly List<string> touched = new List<string>();
        // L'encre d'un texte : sa largeur mesurée, placée selon son alignement ; en hauteur, sans le vide au-dessus et au-dessous des lettres.
        static Rect Ink(Label l)
        {
            var box = l.contentRect; var size = l.MeasureTextSize(l.text, box.width + 1, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined);
            float w = Mathf.Min(size.x, box.width), h = Mathf.Min(size.y, Mathf.Max(box.height, size.y)); int a = (int)l.resolvedStyle.unityTextAlign;
            float x = box.x + (box.width - w) * (a % 3) / 2f, y = box.y + (box.height - h) * (a / 3) / 2f;
            var at = l.LocalToWorld(new Vector2(x, y + h * .18f));
            return new Rect(at.x, at.y, w, h * .64f);
        }
        // Le « ×2 » et le « Aa » font partie de leur icône.
        static bool Drawn(VisualElement e) { for (; e != null; e = e.parent) if (e is Node n && n.from?.kind == "icon") return true; return false; }
        void Buttons(string where)
        {
            Root.Query<Node>().ForEach(n =>
            {
                if (n.from?.act == null && !n.ClassListContains("pilule") || n.worldBound.width < 2 || n.resolvedStyle.opacity < .1f) return;
                var inks = n.Query<Label>().ToList().Where(l => !string.IsNullOrEmpty(l.text) && l.worldBound.width > 1 && !Drawn(l)).Select(Ink).ToList();
                if (inks.Count == 0) return;
                seenButtons++;
                float edge = 99, icon = 99;
                // Une zone touchable sans fond ni trait n'a pas de bord visible : c'est celui du cadre qui la porte.
                VisualElement frame = n; while (frame.parent != null && !(frame is Node painted && painted.Drawn) && frame.resolvedStyle.backgroundColor.a < .05f && frame.resolvedStyle.borderLeftWidth < .5f) frame = frame.parent;
                var r = frame.worldBound;
                foreach (var k in inks)
                {
                    edge = Mathf.Min(edge, k.xMin - r.xMin, r.xMax - k.xMax, Mathf.Min(k.yMin - r.yMin, r.yMax - k.yMax));
                    n.Query<Node>().ForEach(o => { if (o == n || o.from == null || o.from.kind != "icon" && !o.ClassListContains("point") || o.worldBound.width < 1) return; var b = o.worldBound; icon = Mathf.Min(icon, Mathf.Max(Mathf.Max(b.xMin - k.xMax, k.xMin - b.xMax), Mathf.Max(b.yMin - k.yMax, k.yMin - b.yMax))); });
                }
                nearEdge = Mathf.Min(nearEdge, edge); nearIcon = Mathf.Min(nearIcon, icon);
                if (edge < 3.5f || icon < 3) { string t = $"{where} « {string.Join(" ", n.Query<Label>().ToList().Select(l => l.text)).Trim()} » bord {edge.ToString("0.0", Js.Inv)} icône {icon.ToString("0.0", Js.Inv)}"; if (!touched.Contains(t)) touched.Add(t); }
            });
        }
        static readonly string[] cadres = { "achat", "neutre", "touche", "pilule", "carte", "ligne", "mesure", "reglage" };
        readonly HashSet<string> spilled = new HashSet<string>();
        int texts;
        // Avance la partie d'un nombre exact de secondes, à 30 images par seconde, comme T.avancer du web.
        void Advance(double seconds) { int n = (int)Js.Round(seconds * 30); for (int i = 0; i < n; i++) g.Loop(clock += 1000 / 30.0); }
        IEnumerator Still(string name, double seconds) { Advance(seconds); g.ui.Update(); yield return Wait(.45f); yield return Shot(name); }
        void Hold(bool on) { Holding = on; if (!on) g.Rewind(Time.realtimeSinceStartupAsDouble * 1000); }
        string Money => Js.Text(g.session.state.coins);

        IEnumerator Play()
        {
            Note($"Écran {Screen.width}×{Screen.height}, densité {main.panel.scale}, {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), couleurs {QualitySettings.activeColorSpace}, police ronde {Fonts.System_}, son {AudioSettings.outputSampleRate} Hz");
            // Une souris à lui : la vraie, que la personne peut bouger pendant ce temps, ne doit pas gêner les clics.
            foreach (var d in InputSystem.devices.ToArray()) if (d is Pointer) InputSystem.DisableDevice(d);
            mouse = InputSystem.AddDevice<Mouse>("Souris du scénario");
            Listen();
            yield return Wait(1f);
            Note($"fenêtre {Screen.width}×{Screen.height}, soit {Screen.width / main.panel.scale}×{Screen.height / main.panel.scale} points");
            first = (Screen.width, Screen.height); // après le doublement d'un écran Retina
            // Images à comparer au web : même départ, mêmes durées.
            Hold(true);
            g.Swap(new Session(g.site));
            clock = 0; g.Rewind(0, true);
            Check("une partie neuve s’ouvre vide", g.session.state.visitors.Count == 0 && g.session.state.cars.Count == 0);
            yield return Still("00-ouverture", 1 / 30.0);
            double whole = 0;
            for (int i = 1; i <= 150 && whole == 0; i++) { Advance(1 / 30.0); if (g.session.state.cars.Any(Whole)) whole = i / 30.0; }
            Check($"la première voiture est tout entière à l’écran, sans rien dessus, après {whole:0.0} s", whole > 0 && whole < 5);
            yield return Still("00-voiture", 0);
            yield return Still("01-depart", 20 - whole);
            yield return Still("02-une-minute", 40);
            g.camera.h = 99; g.camera.Pan(0, 0); yield return Still("02-recul", 1); g.camera.Home();
            g.ui.Open("parc"); yield return Still("03-parc", 1); g.ui.Close();
            g.Show(0); yield return Still("04-accueil", 3); g.ui.Close();
            foreach (string p in new[] { "carnet", "parking", "double", "flocons", "reglages", "effacer", "aide", "saison" }) { g.ui.Open(p); yield return Still("05-" + p, .2); g.ui.Close(); }
            // L'accueil à chaque niveau, les sanitaires à leurs deux bouts, et une portière ouverte.
            for (int l = 1; l <= 5; l++)
            {
                var part = Session.Complete(g.site, 0); foreach (var b in part.state.facilities) b.level = l; part = Session.Read(g.site, part.Write()); g.Swap(part); g.ui.Silence(); g.Rewind(clock, true);
                var desk = g.site.facilities[0]; g.camera.Go(desk.x, desk.z + 2, 8); yield return Still("25-accueil-" + l, 45);
                if (l != 1 && l != 5) continue;
                var wc = g.site.facilities.Find(o => o.mode == "cabine"); g.camera.Go(wc.x, wc.z + 1, 6); yield return Still("25-toilettes-" + l, 4);
            }
            for (int i = 0; i < 4000 && !g.session.state.cars.Any(c => c.door > .95); i++) Advance(1 / 30.0);
            var car = g.session.state.cars.Find(c => c.door > .95);
            Check("une portière s’ouvre", car != null);
            if (car != null) { var p = g.session.CarPose(car, g.session.Tick * Session.STEP).at; g.camera.Go(p.x, p.z, 5); yield return Still("25-portiere", .8); }
            // À mi-partie : deux terrains, des bâtiments au niveau 2 ou 3.
            {
                var start = Session.Fresh(g.site); start.zones = 2; start.parkingLevel = start.shuttleLevel = 4; start.coins = 900; start.goal = 6;
                for (int i = 0; i < g.site.facilities.Count; i++) if (g.site.facilities[i].zone < 2) start.facilities[i].level = 3 - g.site.facilities[i].zone;
                var half = new Session(g.site, start); for (int i = 0; i < 300 * Session.HZ; i++) half.Step();
                g.Swap(half); g.ui.Silence(); g.Rewind(clock, true); g.camera.Home(); yield return Still("26-mi-partie", 4);
                g.camera.x = 0; g.camera.z = 22; g.camera.h = 99; g.camera.Pan(0, 0); yield return Still("26-mi-partie-large", 1); g.camera.Home();
            }
            g.Swap(new Session(g.site)); g.ui.Silence(); g.Rewind(clock, true);
            g.ToggleShowcase(); g.ui.Silence(); g.Rewind(clock);
            yield return Still("06-complet", 4);
            g.camera.Go(0, 30, 40); yield return Still("07-large", 12);
            g.Show(g.site.Find("grand-sapin")); yield return Still("08-grand-sapin", 3); g.ui.Close();
            foreach (var (n, x, z, h) in new[] { ("a", 0.0, 6.0, 14.0), ("b", 0.0, 24.0, 16.0), ("c", 0.0, 44.0, 18.0), ("d", 0.0, 62.0, 20.0) }) { g.camera.Go(x, z, h); yield return Still("09-" + n, 3); }
            // Les bords de la carte, au zoom le plus large et en plein jour : rien ne doit finir dans le vide.
            var day = Session.Complete(g.site, 30); g.Swap(day); g.ui.Silence(); g.Rewind(clock, true);
            foreach (var (n, x, z) in new[] { ("centre", 0.0, 20.0), ("nord", 0.0, 999.0), ("sud", 0.0, -999.0), ("est", 999.0, 20.0), ("ouest", -999.0, 20.0), ("nord-est", 999.0, 999.0), ("nord-ouest", -999.0, 999.0), ("sud-est", 999.0, -999.0) })
            { g.camera.x = x; g.camera.z = z; g.camera.h = 99; g.camera.Pan(0, 0); yield return Still("24-" + n, .1); }
            g.ToggleShowcase();
            Hold(false);

            // La même partie, jouée avec la souris.
            g.Erase();
            yield return Wait(.6f);
            Check("aucun message au chargement ni au premier dessin : " + early.Count, early.Count == 0 && errors == 0 && !log.Any(t => t.Contains("font")));
            Check("une partie neuve commence avec 70 pièces", g.session.state.coins == 70);
            for (int k = 0; k < 100 && Root.Q(className: "etape") == null; k++) yield return Wait(.1f);
            Check("la carte de la prochaine étape arrive avec la première famille", Root.Q(className: "etape") != null && g.session.state.nextVisitor > 0);
            Check("une prochaine étape est affichée, avec son prix", Find("batiment:") != null && Pages.Etape(g.session).Words().Any(t => t == Fmt.Nombre(g.session.Quote("level", Pages.Next(g.session).index).cost)));
            int aim = g.ui.Target();
            Check("le repère montre un achat possible avec 70 pièces : " + (aim < 0 ? "rien" : g.site.facilities[aim].label), aim >= 0 && g.session.Quote("level", aim).cost <= 70);
            yield return Shot("10-repere");
            double purse = g.session.state.coins; long sales = 0;
            g.session.On(e => { if (e.kind == "vente") sales++; });
            var sign = Root.Q<Node>(className: "repere");
            Check("le repère est à l’écran", sign != null && sign.worldBound.xMin >= 0 && sign.worldBound.xMax <= Root.worldBound.width);
            if (sign != null) { var b = sign.worldBound; Check("il ne couvre ni enseigne ni entrée", !g.world.Doors().Select(g.camera.Box).Any(q => b.xMin < q.x1 && b.xMax > q.x0 && b.yMin < q.y1 && b.yMax > q.y0)); }
            if (sign != null) yield return Click(sign.worldBound.center);
            Check("le toucher ouvre la fiche sans rien dépenser : " + purse + " → " + Money, g.ui.page == "batiment" && g.ui.arg == aim && !g.session.Raised(aim) && g.session.state.coins >= purse);
            yield return Wait(.4f); yield return Shot("10-repere-fiche"); yield return Press("fermer");
            // Une parcelle libre se touche aussi, directement sur la carte.
            var plot = g.site.facilities[aim]; var q0 = g.camera.Project(plot.x, 0, plot.z + plot.d * .75);
            var hit = g.world.Pick(g.camera, q0.x, q0.y);
            Check("une parcelle libre se touche sur la carte", hit != null && hit.kind == "batiment" && hit.index == aim);
            yield return Press("page:parc");
            var seenAll = Pages.Make("parc", 0, g.desk).body.SelectMany(e => e.Words()).ToList();
            Check("la fiche Parc montre les " + g.site.facilities.Count + " bâtiments, une fois chacun", g.site.facilities.All(o => seenAll.Count(t => t == o.label) == 1));
            Check("le bouton Parc ouvre la fiche", g.ui.page == "parc");
            yield return Wait(.4f); yield return Shot("10-parc-clic");
            g.session.state.coins = 5000;
            yield return Wait(.3f);
            string before = Money;
            int shut = Enumerable.Range(0, g.site.facilities.Count).First(i => g.site.facilities[i].zone < 1 && !g.session.Raised(i));
            yield return Press("acheter:level:" + shut);
            Check("acheter paie et lance le chantier : " + before + " → " + Money, g.session.state.coins < 5000 && g.ui.page == "");
            yield return Wait(1.2f); yield return Shot("11-chantier");

            double x0 = g.camera.x, z0 = g.camera.z;
            yield return Drag(new Vector2(240, 420), new Vector2(300, 560));
            Check("glisser déplace la carte", Math.Abs(g.camera.x - x0) + Math.Abs(g.camera.z - z0) > 1);
            double h0 = g.camera.h;
            Mouse_(new Vector2(240, 420), false, 1); yield return null; yield return null; Mouse_(new Vector2(240, 420), false); yield return null; yield return null;
            Check("la molette zoome : " + h0.ToString("0.00", Js.Inv) + " → " + g.camera.h.ToString("0.00", Js.Inv), g.camera.h < h0);
            // Le pincement du pavé tactile : cinq pas de 6 %, envoyés comme de vrais évènements du Mac.
            double h3 = g.camera.h; int seen0 = Native.pinches;
            Native.SendPinch(0, 1); for (int i = 0; i < 5; i++) { Native.SendPinch(.06, 2); yield return null; } Native.SendPinch(0, 4);
            yield return Wait(1.2f);
            Check($"le pincement zoome : {Native.pinches - seen0} évènements, {h3.ToString("0.00", Js.Inv)} → {g.camera.h.ToString("0.00", Js.Inv)}", g.camera.h < h3 * .85);
            // Un message s'efface pendant l'appui : le bouton voisin doit rester le même et répondre quand même.
            g.ui.Silence(); g.ui.Say("disque", "Un message de passage"); yield return Wait(.3f);
            var r0 = Find("recentrer");
            if (r0 != null) { var c = r0.worldBound.center; Mouse_(c, false); yield return null; Mouse_(c, true); yield return null; yield return null; g.ui.Silence(); yield return null; Mouse_(r0.worldBound.center, false); yield return null; yield return null; }
            yield return Wait(1.2f);
            Check("le bouton de recentrage ramène à l’entrée", !g.camera.moved);
            // Le clavier : flèches, + et - déplacent et zooment, Échap ferme la fiche.
            var keys = Keyboard.current;
            if (keys == null) keys = InputSystem.AddDevice<Keyboard>("Clavier du scénario");
            yield return null; yield return null;
            foreach (var (key, name) in new[] { (Key.LeftArrow, "gauche"), (Key.RightArrow, "droite"), (Key.UpArrow, "haut"), (Key.DownArrow, "bas") })
            {
                double kx = g.camera.x, kz = g.camera.z;
                yield return Type_(keys, key);
                Check("flèche " + name + " déplace la carte", Math.Abs(g.camera.x - kx) + Math.Abs(g.camera.z - kz) > .1);
            }
            double h1 = g.camera.h; InputSystem.QueueTextEvent(keys, '+'); yield return null; yield return null;
            double h2 = g.camera.h; InputSystem.QueueTextEvent(keys, '-'); yield return null; yield return null;
            Check($"« + » rapproche, « - » éloigne : {h1.ToString("0.00", Js.Inv)} → {h2.ToString("0.00", Js.Inv)} → {g.camera.h.ToString("0.00", Js.Inv)}", h2 < h1 && g.camera.h > h2);
            g.ui.Open("parc"); yield return Wait(.4f); yield return Type_(keys, Key.Escape);
            Check("Échap ferme la fiche", g.ui.page == "");
            yield return Press("recentrer"); yield return Wait(1.2f);
            var f = g.site.facilities[0];
            var p0 = g.camera.Project(f.x, 1.2, f.z + f.d * .4);
            yield return Click(new Vector2((float)p0.x, (float)p0.y));
            Check("toucher un bâtiment ouvre sa fiche : " + g.ui.page + " " + g.ui.arg, g.ui.page == "batiment");
            yield return Wait(.4f); yield return Shot("12-fiche-clic");
            foreach (string k in new[] { "speed", "fare" }) { g.session.state.coins = 50000; yield return Wait(.2f); before = Money; yield return Press("acheter:" + k); Check("amélioration « " + k + " » : " + before + " → " + Money, g.session.state.coins < 50000); }
            // Maintenir le bouton répète l'achat.
            g.session.state.coins = 1e7; yield return Wait(.2f);
            var hold = Find("acheter:fare");
            int level0 = g.ui.arg < 0 ? 0 : g.session.state.facilities[g.ui.arg].fare;
            if (hold != null) { hold.GetFirstAncestorOfType<ScrollView>().ScrollTo(hold); yield return null; yield return null; var c = hold.worldBound.center; Mouse_(c, false); yield return null; Mouse_(c, true); yield return Wait(.9f); Mouse_(c, false); yield return null; yield return null; }
            if (g.ui.arg < 0) Check("bouton maintenu : aucune fiche ouverte", false); else Check("bouton maintenu : tarif " + level0 + " → " + g.session.state.facilities[g.ui.arg].fare, g.session.state.facilities[g.ui.arg].fare >= level0 + 2);
            yield return Press("suivre");
            Check("suivre un visiteur", g.follow != 0);
            yield return Wait(1f); yield return Shot("13-suivi");
            yield return Press("lacher");

            foreach (string p in new[] { "page:carnet", "page:double", "page:flocons", "page:reglages" }) { yield return Press(p); Check("« " + p + " » s’ouvre au clic", g.ui.page == p.Substring(5)); yield return Press("fermer"); Check("et se referme", g.ui.page == ""); }
            yield return Press("page:reglages");
            yield return Press("regler:grand"); Check("texte agrandi", g.settings.grand);
            yield return Wait(.4f); yield return Shot("14-texte-agrandi");
            yield return Press("regler:grand");
            yield return Press("regler:neige"); Check("neige coupée", !g.settings.neige); yield return Press("regler:neige");
            g.SetName("Forêt d’Élodie à Noël");
            yield return Press("essai"); Check("vallée d’essai à part", g.profile == "essai" && g.session.unlimited);
            yield return Wait(.4f); yield return Shot("15-essai");
            yield return Press("page:reglages"); yield return Press("essai"); Check("retour à sa vallée, nom gardé : " + g.session.state.name, g.profile == "normale" && g.session.state.name == "Forêt d’Élodie à Noël");
            yield return Press("page:carnet"); yield return Wait(.4f); yield return Shot("16-carnet-accents"); yield return Press("fermer");

            // Une sauvegarde d'avant la mise à jour, déposée à côté du scénario, doit s'ouvrir telle quelle.
            foreach (string old in Directory.GetDirectories(folder, "ancienne*"))
            foreach (string part in new[] { "vallee/normale", "vallee/essai" })
                if (Directory.Exists(Path.Combine(old, part)))
                {
                    var past = new RevisionStore(new FolderDisk(old), part).Load(t => Session.Read(g.site, t));
                    Check(Path.GetFileName(old) + " sauvegarde « " + part + " » lue : " + (past == null ? "non" : Js.Text(Math.Floor(past.state.coins)) + " pièces, " + past.OpenCount + " bâtiments"), past != null);
                    if (past != null) for (int i = 0; i < 1800; i++) past.Step();
                }
            // Quitter et reprendre : une seconde partie relit le même dossier.
            Check("sauvegarde écrite", g.Save());
            string mine = g.session.Write();
            var again = new RevisionStore(new FolderDisk(Path.Combine(folder, "sauvegarde")), "vallee/normale").Load(t => Session.Read(g.site, t));
            Check("la partie relue est identique, au caractère près", again != null && again.Write() == mine);

            // Le texte de chaque bouton, à trois tailles, normal et agrandi, avec et sans gains doublés : ni icône, ni bord, ni pastille touchés.
            foreach (var (w, h) in new[] { (486, 864), (390, 844), (360, 640) })
            {
                Screen.SetResolution((int)(w * main.panel.scale), (int)(h * main.panel.scale), false);
                yield return Wait(1.2f);
                g.Erase(); g.ui.Silence(); g.session.state.coins = 5000;
                seenButtons = 0; nearIcon = nearEdge = 99; touched.Clear();
                foreach (bool grand in new[] { false, true }) foreach (bool boost in new[] { false, true })
                {
                    g.settings.grand = grand; g.ui.Look(g.settings);
                    g.session.state.boostThrough = boost ? g.session.Tick + 1700 * Session.HZ : 0;
                    string tag = $"{w} {(grand ? "agrandi" : "normal")}{(boost ? " bonus" : "")}";
                    g.ui.Close(); g.ui.Update(); yield return Wait(.15f); Buttons(tag + " carte");
                    foreach (string p in new[] { "parc", "parking", "carnet", "saison", "double", "flocons", "reglages", "aide", "batiment:0", "batiment:1", "batiment:2" })
                    {
                        var bit = p.Split(':'); g.ui.Open(bit[0], bit.Length > 1 ? int.Parse(bit[1]) : -1); yield return Wait(.35f); Buttons(tag + " " + p);
                    }
                    g.ui.Close(); yield return Wait(.1f); yield return Shot("27-boutons-" + tag.Replace(' ', '-'));
                }
                g.settings.grand = false; g.ui.Look(g.settings); g.session.state.boostThrough = 0;
                Check($"à {w} × {h}, {seenButtons} boutons : icône ou pastille à {nearIcon.ToString("0.0", Js.Inv)} points au moins, bord à {nearEdge.ToString("0.0", Js.Inv)}" + (touched.Count > 0 ? " ; " + string.Join(" ; ", touched.Take(6)) : ""), seenButtons > 100 && touched.Count == 0);
            }

            // Petits écrans : l'ouverture, puis la fiche du plus grand objet, sans rien de caché ni de recouvert.
            foreach (var (w, h) in new[] { (390, 844), (360, 640) })
            {
                Screen.SetResolution((int)(w * main.panel.scale), (int)(h * main.panel.scale), false);
                yield return Wait(1.2f);
                g.Erase(); g.ui.Silence(); yield return Wait(.8f);
                var room = Root.worldBound; bool all = Math.Abs(room.width - w) < 2;
                for (int i = 0; i < g.site.facilities.Count; i++) if (g.site.facilities[i].openLevel > 0) all &= g.camera.Sees(g.world.Outline(i), new Area(0, room.width, 0, room.height));
                double scale = room.height / 2 / g.camera.h;
                Check($"à {w} × {h}, tout ce qui est ouvert tient à l'écran : {scale:0.0} pixels par mètre", all && scale >= 9);
                var mark = Root.Q<Node>(className: "repere"); if (mark != null) { var b = mark.worldBound; Check("et le repère ne couvre ni enseigne ni entrée", !g.world.Doors().Select(g.camera.Box).Any(q => b.xMin < q.x1 && b.xMax > q.x0 && b.yMin < q.y1 && b.yMax > q.y0)); }
                yield return Shot("17-ouverture-" + w);
                g.ToggleShowcase(); g.ui.Silence();
                foreach (string id in new[] { "grand-sapin", "manege", "accueil" })
                {
                    int i = g.site.Find(id); g.Show(i); yield return Wait(1.6f);
                    var q = g.camera.Box(g.world.Outline(i)); var panelTop = Root.Q<Node>(className: "onglet")?.worldBound.yMin ?? 0; float bar = 0; Root.Query<Node>(className: "pilule").ForEach(n => bar = Mathf.Max(bar, n.worldBound.yMax));
                    Check($"fiche « {id} » : de {q.y0:0} à {q.y1:0}, entre les compteurs ({bar:0}) et la fiche ({panelTop:0})", q.y0 >= bar - 1 && q.y1 <= panelTop + 1 && q.x0 >= 0 && q.x1 <= room.width);
                    yield return Shot("18-" + id + "-" + w); g.ui.Close();
                }
                yield return Wait(.5f); g.ToggleShowcase();
            }
            Screen.SetResolution((int)(1200 * main.panel.scale), (int)(760 * main.panel.scale), false);
            yield return Wait(1.5f);
            g.camera.Home(); yield return Wait(.3f);
            yield return Shot("20-large");
            g.Show(0); yield return Wait(1.2f); yield return Shot("21-large-fiche"); g.ui.Close();
            Screen.SetResolution((int)(380 * main.panel.scale), (int)(700 * main.panel.scale), false);
            yield return Wait(1.5f);
            g.camera.Home(); yield return Wait(.3f);
            yield return Shot("22-etroit");
            foreach (int large in new[] { 360, 320 })
            {
                Screen.SetResolution((int)(large * main.panel.scale), (int)(640 * main.panel.scale), false);
                yield return Wait(1f);
                foreach (bool grand in new[] { false, true })
                {
                    g.settings.grand = grand; g.ui.Look(g.settings); yield return Wait(.6f);
                    float bout = 0; Root.Query(className: "carre").ForEach(b => bout = Mathf.Max(bout, b.worldBound.xMax));
                    Check($"à {large} points de large{(grand ? ", grand texte" : "")}, les réglages restent à l'écran : bord à {bout:0}", bout > 0 && bout <= Root.worldBound.width - 8 && Root.worldBound.width < 380);
                }
                g.settings.grand = false; g.ui.Look(g.settings); yield return Wait(.3f);
                yield return Shot("22-etroit-" + large);
            }
            // Un casque branché peut changer la cadence de la carte son : la musique doit continuer, au bon tempo.
            int rate = AudioSettings.outputSampleRate, other = rate == 48000 ? 44100 : 48000;
            var config = AudioSettings.GetConfiguration(); config.sampleRate = other; AudioSettings.Reset(config);
            yield return Wait(.6f);
            long heard = g.sound.Played; yield return Wait(1f);
            Check($"le son reprend après un redémarrage de la sortie audio : {AudioSettings.outputSampleRate} Hz, réglé sur {g.sound.Rate}", g.sound.Rate == AudioSettings.outputSampleRate && g.sound.Played > heard);
            config.sampleRate = rate; AudioSettings.Reset(config); yield return Wait(.6f);
            Check("et revient", g.sound.Rate == AudioSettings.outputSampleRate);
            Check("le son tourne : " + g.sound.Voices + " voix", g.sound.Awake && g.sound.Voices > 0);

            // Un chantier fini attend ses derniers clients, et sa fiche le dit.
            Screen.SetResolution(first.w, first.h, false);
            yield return Wait(1f);
            {
                var busy = Session.Complete(g.site, 200); int rink = g.site.Find("patinoire"); busy.state.facilities[rink].level = 3;
                g.Swap(busy); g.ui.Silence();
                busy.state.facilities[rink].finishAt = busy.Tick + 1;
                g.Show(rink); yield return Wait(.5f);
                string told = string.Join(" ", Pages.Make("batiment", rink, g.desk).body.SelectMany(e => e.Words()));
                Check("un chantier fini dit ce qu’il attend : " + busy.Awaited(rink), busy.state.facilities[rink].finishAt == 0 || busy.Awaited(rink).Length > 0 && told.Contains(busy.Awaited(rink)) && !told.Contains("100 %"));
                yield return Shot("19-chantier-attend"); g.ui.Close();
                g.Erase(); // cette partie montée pour l'épreuve n'est pas une vallée d'essai : on repart d'une partie neuve
            }

            // Rythme sur le parc complet.
            Screen.SetResolution(first.w, first.h, false);
            yield return Wait(1f);
            g.ToggleShowcase(); g.camera.Go(0, 30, 40);
            yield return Wait(2f);
            int n0 = Time.frameCount; double t0 = Time.realtimeSinceStartupAsDouble;
            yield return Wait(5f);
            Note($"parc complet : {(Time.frameCount - n0) / (Time.realtimeSinceStartupAsDouble - t0):0.0} images par seconde, qualité {g.Pixel}");
            Check("aucun texte ne sort de son bouton ni de sa carte : " + texts + " textes regardés", spilled.Count == 0);
            Note($"images sans le premier plan : {alone} sur {Time.frameCount}, fenêtre jugée cachée : {Native.Hidden}, lecture directe {(always != null ? "prête" : "indisponible")}");
            double w0 = Time.realtimeSinceStartupAsDouble;
            Hold(true); clock = 0; g.Rewind(0); Advance(10); Hold(false);
            Note($"parc complet : {(Time.realtimeSinceStartupAsDouble - w0) * 1000 / 300:0.00} ms de calcul par image, une partie de règles comprise");
            yield return Shot("23-complet-vivant");
            g.ToggleShowcase();
        }
    }
}
