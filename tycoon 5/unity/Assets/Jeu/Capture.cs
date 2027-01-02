// Contrôle automatique du jeu compilé : `Tycoon.app/... -capture <dossier>`.
// Première partie : les mêmes instants que Tests/web.js, au pas fixe d'un soixantième de seconde, pour comparer les images.
// Seconde partie : une souris simulée joue vraiment (toucher, acheter, glisser, zoomer, quitter, reprendre).
// `-reprise` relit la partie laissée par un lancement précédent (`-partie <dossier>`) et vérifie qu'elle est intacte.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Orbitri
{
    public sealed class Capture : MonoBehaviour
    {
        const double DT = 1 / 60.0;
        Main app; string folder; readonly StringBuilder journal = new StringBuilder();
        int errors, failures, passed; Mouse mouse; Vector2 at; bool down;

        void Say(string text) { journal.AppendLine(text); File.WriteAllText(Path.Combine(folder, "journal.txt"), journal.ToString()); }
        void Check(string what, bool ok, string more = "") { if (ok) passed++; else failures++; Say((ok ? "ok     " : "ÉCHEC  ") + what + (more == "" ? "" : " (" + more + ")")); }

        public void Run(Main main, string to)
        {
            app = main; folder = to; Directory.CreateDirectory(folder);
            Application.SetStackTraceLogType(LogType.Assert, StackTraceLogType.Full); Application.SetStackTraceLogType(LogType.Error, StackTraceLogType.Full);
            Application.runInBackground = true; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; AudioListener.volume = 0;
            Application.logMessageReceived += (text, stack, type) => { if (type == LogType.Log) return; if (type != LogType.Warning) errors++; Say(type + " : " + text + "\n" + stack); };
            Say($"Écran {Screen.width}×{Screen.height}, {Screen.dpi} ppp, rapport {app.Ratio}, {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), {SystemInfo.graphicsShaderLevel}");
            Say("Réduire les animations, réglage du système : " + (Main.Calm() ? "oui" : "non") + ", dans le jeu : " + (app.Options.calm ? "oui" : "non"));
            StartCoroutine(Guard(Environment.GetCommandLineArgs().Contains("-reprise") ? Resume() : Environment.GetCommandLineArgs().Contains("-endurance") ? Endure() : All()));
            // un jeu figé se ferme seul, en le disant, au lieu de bloquer la file des essais
            var guard = new System.Threading.Thread(() =>
            {
                int seen = -1, still = 0;
                while (true) { System.Threading.Thread.Sleep(1000); int n = frames; still = n == seen ? still + 1 : 0; seen = n; if (still < 20) continue; File.AppendAllText(Path.Combine(folder, "journal.txt"), $"FIGÉ à l'image {n}\nFin : jeu figé\n"); System.Diagnostics.Process.GetCurrentProcess().Kill(); }
            }) { IsBackground = true }; guard.Start();
        }
        volatile int frames; void Update() => frames++;
        // la station complète, dessinée bien plus vite que l'écran ne l'exige : un tampon graphique mal partagé finit par figer le jeu
        IEnumerator Endure()
        {
            app.Exhibit(true); Application.targetFrameRate = -1; double start = Time.realtimeSinceStartupAsDouble, told = start; long drawn = 0; int n = 0;
            var kits = Enumerable.Range(0, 5).Select(i => Models.Make("wreck", i)).ToArray(); long made = 0;
            while (Time.realtimeSinceStartupAsDouble - start < 50)
            {
                for (int k = 0; k < 60; k++, made++) app.Stage.Forget(app.Stage.Mesh(kits[k % 5]));
                for (int k = 0, many = 1 + n % 3; k < many; k++) { app.Frame(DT); drawn++; }
                if (++n % 240 == 0) app.Act("usine", null); else if (n % 240 == 120) app.Act("close", null);
                if (Time.realtimeSinceStartupAsDouble - told > 5) { told = Time.realtimeSinceStartupAsDouble; Say($"{told - start:0} s, {drawn} dessins et {made} maillages en {n} images"); }
                yield return null;
            }
            Check("cinquante secondes à pleine charge", errors == 0, $"{drawn} dessins, {made} maillages créés"); yield return Shot("60-endurance"); app.Exhibit(false);
        }
        IEnumerator Guard(IEnumerator body)
        {
            var stack = new Stack<IEnumerator>(); stack.Push(body);
            while (stack.Count > 0)
            {
                bool more; try { more = stack.Peek().MoveNext(); } catch (Exception e) { errors++; Say("Exception : " + e); break; }
                if (!more) { stack.Pop(); continue; }
                if (stack.Peek().Current is IEnumerator inner) stack.Push(inner); else yield return stack.Peek().Current;
            }
            Say($"Fin : {passed} réussis, {failures} échec(s), {errors} erreur(s)");
            yield return null; Application.Quit(errors + failures > 0 ? 1 : 0);
        }
        readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch(); double cost, worst; int costs;
        IEnumerator Go(int frames) { for (int i = 0; i < frames; i++) { watch.Restart(); app.Frame(DT); Dials(); double ms = watch.Elapsed.TotalMilliseconds; cost += ms; worst = Math.Max(worst, ms); costs++; yield return null; } }
        // un cadran ne passe ni sous un bouton, ni sur un autre cadran
        string clash; int dials;
        void Dials()
        {
            var l = app.Over.Shown; dials += l.Count; if (clash != null) return;
            for (int i = 0; i < l.Count; i++)
            {
                for (int j = 0; j < i; j++) if (Mathf.Sqrt((l[i].x - l[j].x) * (l[i].x - l[j].x) + (l[i].y - l[j].y) * (l[i].y - l[j].y)) < l[i].r + l[j].r) clash = $"deux cadrans en {l[i].x:0};{l[i].y:0}";
                if (app.Hud.Page == null && !app.Cam.Moved) { var p = app.World.SignCorners(); var q = Around(p); if (l[i].x > q.xMin - l[i].r && l[i].x < q.xMax + l[i].r && l[i].y > q.yMin - l[i].r && l[i].y < q.yMax + l[i].r) { app.Cam.Project(p[2].X, p[2].Y, p[2].Z, out double ax, out double ay); app.Cam.Project(p[3].X, p[3].Y, p[3].Z, out double bx, out double by); double up = Math.Min(by, Math.Min(ay, ay + (by - ay) * Math.Max(0, Math.Min(1, (l[i].x - ax) / (bx - ax))))); if (l[i].y + l[i].r > up) clash = $"sur l'enseigne en {l[i].x:0};{l[i].y:0}"; } }
                foreach (var b in app.Hud.Blocks()) if (l[i].x > b.xMin - l[i].r && l[i].x < b.xMax + l[i].r && l[i].y > b.yMin - l[i].r && l[i].y < b.yMax + l[i].r) clash = $"sous l'interface en {l[i].x:0};{l[i].y:0}";
            }
        }
        // rectangle occupé à l'écran par un bâtiment, hauteur et pièces mobiles comprises
        Rect Seen(int what)
        {
            var b = app.World.Whole(what); float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
            for (int i = 0; i < 8; i++) { app.Cam.Project(b[(i & 1) != 0 ? 3 : 0], b[(i & 2) != 0 ? 4 : 1], b[(i & 4) != 0 ? 5 : 2], out double x, out double y); x0 = Mathf.Min(x0, (float)x); x1 = Mathf.Max(x1, (float)x); y0 = Mathf.Min(y0, (float)y); y1 = Mathf.Max(y1, (float)y); }
            return Rect.MinMaxRect(x0, y0, x1, y1);
        }
        void Framed(int what, string name)
        {
            var r = Seen(what); var s = app.Hud.SheetRect; bool lying = app.Cam.W >= app.Cam.H; float top = lying ? 0 : app.Hud.TopBar, low = lying ? (float)app.Cam.H : s.yMin, right = lying ? s.xMin : (float)app.Cam.W;
            Check("cadrage de la fiche : " + name, r.yMin >= top && r.yMax <= low && r.xMin >= 0 && r.xMax <= right, $"{r.xMin:0} à {r.xMax:0}, {r.yMin:0} à {r.yMax:0}, libre {top:0} à {low:0}");
        }
        Rect Around(V3[] l) { float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; foreach (var p in l) { app.Cam.Project(p.X, p.Y, p.Z, out double x, out double y); x0 = Mathf.Min(x0, (float)x); x1 = Mathf.Max(x1, (float)x); y0 = Mathf.Min(y0, (float)y); y1 = Mathf.Max(y1, (float)y); } return Rect.MinMaxRect(x0, y0, x1, y1); }
        bool Inside(Rect r) => r.xMin >= 0 && r.xMax <= app.Cam.W && r.yMin >= 0 && r.yMax <= app.Cam.H && !app.Hud.Blocks().Any(b => b.Overlaps(r));
        void Signed(string when) { var r = Around(app.World.SignCorners()); Check("l'enseigne est entière et dégagée " + when, Inside(r), $"{r.width:0} × {r.height:0} px en {r.xMin:0};{r.yMin:0}"); }
        // Textes des boutons : écart le plus petit avec une icône et avec le bord, en pixels d'interface.
        static IEnumerable<VisualElement> Under(VisualElement e) { if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.opacity < .05f) yield break; yield return e; for (int i = 0; i < e.childCount; i++) foreach (var c in Under(e[i])) yield return c; }
        float tightSide, tightIcon; string tightest; int words; readonly HashSet<string> squeezed = new HashSet<string>();
        void Texts(string where)
        {
            foreach (var b in Every().Where(e => e.Act != null))
            {
                var box = b.worldBound; var all = Under(b).ToList(); if (box.width < 1 || box.yMax < 0 || box.yMin > app.Cam.H) continue;
                if (b.Act == "carnet" && b.Has("planet"))
                {
                    foreach (var t in all.OfType<TextElement>().Where(t => !string.IsNullOrWhiteSpace(t.text))) { var size = t.MeasureTextSize(t.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined); float k = t.worldBound.width / Mathf.Max(1, t.layout.width), g = 20.5f - Mathf.Sqrt(size.x * k * size.x * k / 4 + t.resolvedStyle.fontSize * k * .36f * t.resolvedStyle.fontSize * k * .36f); words++; if (g < 2) squeezed.Add($"{where} anneau « {t.text} » {g:0.0}"); }
                    continue;
                }
                var icons = all.OfType<El>().Where(e => e != b && (e.icon != null || e.picture != null)).Select(e => e.worldBound).Where(r => r.width > 6).ToList();
                foreach (var t in all.OfType<TextElement>().Where(t => !string.IsNullOrWhiteSpace(t.text)))
                {
                    var c = t.contentRect; var size = t.MeasureTextSize(t.text, c.width, t.resolvedStyle.whiteSpace == WhiteSpace.Normal ? VisualElement.MeasureMode.AtMost : VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined); var w = t.LocalToWorld(c); var k = w.width / Mathf.Max(1, c.width);
                    var a = t.resolvedStyle.unityTextAlign; float wide = size.x * k, x = a.ToString().EndsWith("Left") ? w.xMin : a.ToString().EndsWith("Right") ? w.xMax - wide : w.center.x - wide / 2;
                    float side = Mathf.Min(x - box.xMin, box.xMax - x - wide), icon = 99; foreach (var i in icons) if (i.yMax > w.yMin + 2 && i.yMin < w.yMax - 2) icon = Mathf.Min(icon, Mathf.Max(i.xMin - x - wide, x - i.xMax)); words++;
                    if (side < tightSide) { tightSide = side; tightest = $"{where} {b.Act} « {t.text} »"; } tightIcon = Mathf.Min(tightIcon, icon);
                    if (side < 7.5f || icon < 3.5f) squeezed.Add($"{where} {b.Act} « {t.text} » bord {side:0.0} icône {icon:0.0}");
                }
            }
        }
        IEnumerator Buttons()
        {
            tightSide = tightIcon = 99; words = 0; squeezed.Clear();
            foreach (bool all in new[] { false, true }) foreach (bool big in new[] { false, true }) foreach (bool boost in new[] { false, true })
            {
                if (app.Options.big != big) app.Act("flip", "big"); app.Exhibit(all); app.Game.State.Boost = boost ? app.Game.State.Tick + 54000 : 0; app.Hud.Update(); string now = (all ? "max" : "neuf") + (big ? " agrandi" : "") + (boost ? " bonus" : "");
                foreach (var act in new[] { "close", "usine", "carnet", "gems", "boost", "reglages", "aide", "effacer", "orbite", "epave" }) { app.Act(act, null); yield return Go(24); Texts(now + "/" + act); if (act == "close" || act == "usine") yield return Shot("70-" + now.Replace(' ', '-') + "-" + act); }
                foreach (int what in new[] { 0, 1, What.Dock, What.Scanner, What.Pad, What.Burner }) { app.Inspect(what); yield return Go(24); Texts(now + "/fiche " + what); }
                app.Act("close", null); yield return Go(10);
            }
            app.Exhibit(false); app.Game.State.Boost = 0; if (app.Options.big) app.Act("flip", "big"); app.Cam.Recenter(true); yield return Go(10);
            Check("aucun texte de bouton ne touche une icône ni un bord", squeezed.Count == 0, $"{words} textes, bord {tightSide:0.0} px ({tightest}), icône {tightIcon:0.0} px" + string.Concat(squeezed.Take(12).Select(q => "\n    " + q)));
        }
        void Cost(string what) { Say($"Calcul par image, {what} : {cost / Math.Max(1, costs):0.00} ms en moyenne, {worst:0.0} ms au pire sur {costs}"); cost = worst = costs = 0; }
        IEnumerator Far(string name) { app.Cam.Moved = true; app.Cam.Half = app.Cam.Max; app.Cam.Clamp(); yield return View(name, 60, null); app.Cam.Recenter(true); yield return Go(2); }
        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(folder, name + ".png"), t.EncodeToPNG()); Destroy(t);
        }
        IEnumerator View(string name, int frames, Action act) { act?.Invoke(); yield return Go(frames); yield return Shot(name); }

        IEnumerator All() { yield return Views(); yield return Buttons(); yield return Played(); }

        // ------------------------------------------------------------- mêmes instants que Tests/web.js
        IEnumerator Views()
        {
            // partie neuve : la station est prête et vide, puis la première barge est entière à l'écran en moins de cinq secondes
            var g0 = app.Game.State; yield return Go(2);
            Check("première image : station prête et vide", g0.Tick < 10 && g0.Belt.Count == 0 && g0.Out.Count == 0 && g0.Lines.All(l => l.Hop.Count == 0 && l.Slots.All(p => p == null)) && g0.Pads.All(p => p.St == 0) && g0.Lines[0].Level == 1, $"pas {g0.Tick}, {g0.Belt.Count} objet(s)");
            Signed("au départ"); yield return Shot("00-vide");
            double whole = -1; for (int i = 2; i < 330 && whole < 0; i++) { yield return Go(1); if (app.World.Boats.Count > 0 && Inside(Around(app.World.Boat(0)))) whole = i * DT; }
            Check("la première barge est entière à l'écran en moins de 5 s", whole >= 0 && whole < 5, $"{whole:0.0} s"); yield return Shot("00-arrivee");
            foreach (var (what, name) in new[] { (0, "presse"), (What.Dock, "quai"), (What.Scanner, "portique"), (What.Pad, "envol"), (What.Burner, "incinérateur") })
            { var r = Seen(what); Check("au départ, tient à l'écran : " + name, r.xMin >= 0 && r.xMax <= app.Cam.W && r.yMin >= app.Hud.TopBar && r.yMax <= app.Cam.H - 70, r.ToString()); }
            Check("échelle de départ lisible", app.Cam.Scale >= 9, $"{app.Cam.Scale:0.0} px par mètre");
            var cross = app.World.Crossings(); Check("l'équipe ne traverse rien", cross.Count == 0, string.Join(", ", cross.Take(4)));
            yield return View("00-premiere", 28, null); yield return View("01-depart", 330, null); Cost("station neuve"); yield return Far("18-large");
            yield return View("02-usine", 60, () => app.Act("usine", null));
            yield return View("02-usine-projets", 20, () => app.Hud.Root.Q<ScrollView>().scrollOffset = new Vector2(0, 9999)); app.Hud.Root.Q<ScrollView>().scrollOffset = Vector2.zero;
            yield return View("03-presse", 60, () => app.Inspect(0)); Framed(0, "presse");
            yield return View("04-verrerie", 60, () => app.Inspect(1));
            yield return View("05-quai", 60, () => app.Inspect(What.Dock)); Framed(What.Dock, "quai");
            yield return View("06-portique", 60, () => app.Inspect(What.Scanner)); Framed(What.Scanner, "portique");
            yield return View("07-envol", 60, () => app.Inspect(What.Pad)); Framed(What.Pad, "envol");
            yield return View("08-incinerateur", 60, () => app.Inspect(What.Burner)); Framed(What.Burner, "incinérateur");
            yield return View("09-carnet", 60, () => app.Open("carnet"));
            yield return View("10-trouvailles", 60, () => app.Open("carnet", What.None, true));
            yield return View("11-joyaux", 60, () => app.Act("gems", null));
            yield return View("12-boost", 60, () => app.Act("boost", null));
            yield return View("13-reglages", 60, () => app.Act("reglages", null));
            yield return View("14-aide", 60, () => app.Act("aide", null));
            yield return View("15-effacer", 60, () => app.Act("effacer", null));
            yield return View("16-orbite", 60, () => app.Act("orbite", null));
            yield return View("17-epave", 60, () => app.Act("epave", null));
            app.Act("close", null); yield return Go(30);
            cost = worst = costs = 0; yield return View("20-maximum", 360, () => app.Exhibit(true)); Cost("station complète");
            app.Cam.Half = app.Cam.Max; app.Cam.Clamp(); yield return View("25-maximum-large", 60, null); app.Exhibit(false); app.Exhibit(true);
            yield return View("21-maximum-usine", 60, () => app.Act("usine", null));
            for (int i = 0; i < 7; i++) { int k = i; yield return View("22-maximum-ligne" + k, 60, () => app.Inspect(k)); Framed(k, Site.Main.Lines[k].Name + " au maximum"); }
            yield return View("23-maximum-envol", 60, () => app.Inspect(What.Pad)); Framed(What.Pad, "envol au maximum");
            yield return View("23-maximum-quai", 60, () => app.Inspect(What.Dock)); Framed(What.Dock, "quai au maximum");
            yield return View("24-maximum-trouvailles", 60, () => app.Open("carnet", What.None, true));
            app.Act("close", null); app.Exhibit(false); yield return Go(30);
            app.Act("flip", "big");
            yield return View("30-grand-usine", 60, () => app.Act("usine", null));
            yield return View("31-grand-presse", 60, () => app.Inspect(0));
            yield return View("32-grand-reglages", 60, () => app.Act("reglages", null));
            app.Act("flip", "big"); app.Act("close", null); yield return Go(30);
        }

        // ------------------------------------------------------------- vraie partie
        IEnumerable<El> Every(VisualElement e = null)
        {
            e ??= app.Hud.Root; if (e.resolvedStyle.display == DisplayStyle.None) yield break;
            if (e is El x) yield return x;
            for (int i = 0; i < e.childCount; i++) foreach (var c in Every(e[i])) yield return c;
        }
        El Find(string act, string data = null) => Every().LastOrDefault(e => e.Act == act && (data == null || e.Data == data));
        Vector2 Center(El e) => e.worldBound.center;
        // Souris simulée du système d'entrée quand la fenêtre a le premier plan ; sinon Unity ignore la souris
        // et l'événement est remis directement à l'interface, au même point.
        bool pushed, input; int direct, real;
        void Send(float notches = 0)
        {
            if (!pushed) input = Application.isFocused;   // un geste commencé d'une façon finit de la même
            if (input)
            {
                real++; var s = new MouseState { position = new Vector2(at.x * app.Ratio, Screen.height - at.y * app.Ratio), scroll = new Vector2(0, notches) };
                if (down) s = s.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left); InputSystem.QueueStateEvent(mouse, s); pushed = down; return;
            }
            direct++; var tree = app.Hud.Root.panel.visualTree; UnityEngine.Event Raw(EventType t) => new UnityEngine.Event { type = t, mousePosition = at, button = 0, clickCount = 1, delta = new Vector2(0, -notches * 3) };
            if (notches != 0) using (var e = WheelEvent.GetPooled(Raw(EventType.ScrollWheel))) tree.SendEvent(e);
            else if (down && !pushed) using (var e = PointerDownEvent.GetPooled(Raw(EventType.MouseDown))) tree.SendEvent(e);
            else if (!down && pushed) using (var e = PointerUpEvent.GetPooled(Raw(EventType.MouseUp))) tree.SendEvent(e);
            else using (var e = PointerMoveEvent.GetPooled(Raw(down ? EventType.MouseDrag : EventType.MouseMove))) tree.SendEvent(e);
            pushed = down;
        }
        IEnumerator Move(Vector2 p, int steps = 1) { Vector2 from = at; for (int i = 1; i <= steps; i++) { at = Vector2.Lerp(from, p, i / (float)steps); Send(); yield return Go(1); } }
        IEnumerator Press(bool on) { down = on; Send(); yield return Go(2); }
        IEnumerator Click(Vector2 p) { yield return Move(p); yield return Go(1); yield return Press(true); yield return Press(false); yield return Go(2); }
        IEnumerator Click(string act, string data = null) { var e = Find(act, data); if (e == null) { Check("bouton " + act + " " + data, false, "absent"); yield break; } yield return Click(Center(e)); }
        Vector2 Screen2(double x, double y, double z) { app.Cam.Project(x, y, z, out double px, out double py); return new Vector2((float)px, (float)py); }

        IEnumerator Played()
        {
            foreach (var d in InputSystem.devices.Where(d => d is Pointer).ToArray()) InputSystem.DisableDevice(d);
            mouse = InputSystem.AddDevice<Mouse>("Essai"); at = new Vector2(5, 300); Send(); yield return Go(3);
            app.Act("wipe", null); yield return Go(360);
            var g = app.Game;

            // le premier achat proposé : payable tout de suite, il ouvre la fiche sans rien dépenser
            app.Act("wipe", null); yield return Go(3); g = app.Game; var mark = Every().FirstOrDefault(e => e.Has("mark")); var offer = g.Quote("speed", 0);
            Check("un premier achat est montré avec le solde de départ", mark != null && offer.Reason == null && g.State.Coins >= offer.Cost && g.State.Earned == 0, $"caisse {g.State.Coins}, prix {offer.Cost}");
            long paid = g.State.Coins - g.State.Earned; if (mark != null) yield return Click(Center(mark)); yield return Go(40);
            Check("le repère ouvre la fiche sans rien dépenser", app.Hud.Page?.Name == "fiche" && app.Hud.Page.What == 0 && g.State.Coins - g.State.Earned == paid && g.State.Lines[0].Speed == 1); yield return Shot("39-premier-achat");
            yield return Click("buy", "speed:0"); yield return Go(10); Check("la première amélioration s'achète", g.State.Lines[0].Speed == 2 && g.State.Coins - g.State.Earned == paid - offer.Cost);
            app.Act("close", null); yield return Go(40); Check("le repère disparaît après l'achat", !Every().Any(e => e.Has("mark")));
            // la liste unique : chaque installation une fois, ce qui tourne avant les projets
            app.Act("usine", null); yield return Go(40); var texts = Every().Where(e => e.Has("name") || e.Has("part")).Select(e => e.Label.text).ToList(); app.Act("close", null); yield return Go(40);
            var all = Site.Main.Lines.Select(l => l.Name).Concat(Site.Main.Zones.Skip(1).Select(z => z.Name)).Concat(new[] { Site.Main.Dock.Name, Site.Main.Scanner.Name, Site.Main.Pad.Name, Site.Main.Burner.Name }).ToArray();
            Check("Usine liste chaque installation une fois", all.All(n => texts.Count(t => t == n) == 1), string.Join(" | ", texts));
            Check("ce qui tourne vient avant les projets", texts.IndexOf("En service") < texts.IndexOf("La Presse") && texts.IndexOf("L’Incinérateur") < texts.IndexOf("Projets") && texts[1] == "Le Granuleur");
            app.Act("wipe", null); yield return Go(360); g = app.Game;

            // sauver un objet à la main
            long coins = g.State.Coins, hand = g.State.Hand;
            for (int tries = 0; tries < 6 && g.State.Hand == hand; tries++)
            {
                Item it = null; foreach (var b in g.State.Belt) if (b.K != 0 && b.F < 0) { var c = app.World.ItemAt(b, 1); var s = Screen2(c.X, c.Y + .25, c.Z); if (s.x > 30 && s.x < app.Cam.W - 30 && s.y > 120 && s.y < app.Cam.H - 120) it = b; }
                if (it == null) { yield return Go(30); continue; }
                var q = app.World.ItemAt(it, 1); yield return Click(Screen2(q.X, q.Y + .25, q.Z));
            }
            Check("un objet touché sur le tapis est sauvé", g.State.Hand > hand && g.State.Coins > coins, "caisse " + coins + " → " + g.State.Coins);
            yield return Go(6); yield return Shot("40-objet-sauve");

            // toucher la presse ouvre sa fiche
            var line = g.Plan.Line[0]; yield return Click(Screen2(line.X, 1, line.Z)); yield return Go(60);
            Check("toucher la presse ouvre sa fiche", app.Hud.Page?.Name == "fiche" && app.Hud.Page.What == 0, app.Hud.Page?.Name + " " + app.Hud.Page?.What);
            yield return Shot("41-fiche");
            app.Act("close", null); app.Cam.Recenter(true); yield return Go(40); yield return Move(Screen2(line.X, 1, line.Z)); yield return Go(1); bool on = app.Hand;
            yield return Move(new Vector2((float)app.Cam.W * .5f, 118)); yield return Go(1); bool off = app.Hand; yield return Move(Center(Find("usine"))); yield return Go(1);
            Check("curseur en main sur une machine et un bouton, flèche dans le vide", on && !off && app.Hand, $"{on} {off} {app.Hand}"); yield return Click(Screen2(line.X, 1, line.Z)); yield return Go(60);

            // acheter, puis rester appuyé
            g.State.Coins += 5000; app.Hud.Update(); yield return Go(20);
            int speed = g.State.Lines[0].Speed; coins = g.State.Coins; yield return Click("buy", "speed:0"); yield return Go(10);
            Check("un appui achète un niveau", g.State.Lines[0].Speed == speed + 1 && g.State.Coins < coins, speed + " → " + g.State.Lines[0].Speed);
            speed = g.State.Lines[0].Speed; yield return Move(Center(Find("buy", "speed:0"))); yield return Press(true); yield return Go(70); yield return Press(false); yield return Go(5);
            Check("rester appuyé enchaîne les achats", g.State.Lines[0].Speed > speed + 1, speed + " → " + g.State.Lines[0].Speed);
            g.State.Coins = 0; app.Hud.Coins = -1; app.Hud.Update(); speed = g.State.Lines[0].Speed; yield return Go(5); yield return Click("buy", "speed:0");
            Check("sans argent, l'achat est refusé", g.State.Lines[0].Speed == speed && g.State.Coins < 200); yield return Shot("42-refus");
            yield return Go(30); yield return Click("close"); yield return Go(40); Check("la croix ferme la feuille", app.Hud.Page == null);

            // chaque bouton de la carte
            foreach (var (act, name) in new[] { ("usine", "usine"), ("carnet", "carnet"), ("gems", "gems"), ("boost", "boost"), ("reglages", "reglages") })
            {
                yield return Click(act); yield return Go(40); Check("le bouton " + act + " ouvre sa feuille", app.Hud.Page?.Name == name, app.Hud.Page?.Name); yield return Click("close"); yield return Go(40);
            }
            // défiler dans la feuille, puis la tirer vers le bas
            yield return Click("reglages"); yield return Go(40); var view = app.Hud.Root.Q<ScrollView>(); float top = view.scrollOffset.y;
            at = view.worldBound.center; for (int i = 0; i < 10; i++) { Send(-1); yield return Go(1); Send(); yield return Go(1); }
            yield return Go(20); Check("la molette fait défiler la feuille", view.scrollOffset.y > top, top + " → " + view.scrollOffset.y); yield return Shot("43-reglages-bas");
            view.scrollOffset = Vector2.zero; yield return Go(5);
            var range = Find("range", "music"); double music = app.Options.music; yield return Move(range.worldBound.center + new Vector2(range.worldBound.width * .3f, 0)); yield return Press(true); yield return Press(false);
            Check("la réglette de musique se règle", app.Options.music > .7, music + " → " + app.Options.music);
            var grip = app.Hud.Root.Q(className: "grip"); yield return Move(grip.worldBound.center); yield return Press(true); yield return Move(at + new Vector2(0, 140), 10); yield return Press(false); yield return Go(40);
            Check("tirer la poignée ferme la feuille", app.Hud.Page == null, grip.worldBound + " " + at); if (app.Hud.Page != null) { app.Act("close", null); yield return Go(40); }

            // glisser, lancer, zoomer
            app.Cam.Recenter(true); yield return Go(3); double x0 = app.Cam.X, z0 = app.Cam.Z; float w = (float)app.Cam.W, h = (float)app.Cam.H;
            yield return Move(new Vector2(w * .5f, h * .4f)); yield return Press(true); yield return Move(new Vector2(w * .5f - 60, h * .4f + 90), 12); yield return Press(false); yield return Go(30);
            Check("glisser déplace la vue", Math.Abs(app.Cam.X - x0) + Math.Abs(app.Cam.Z - z0) > .5 && app.Hud.Page == null, $"{x0:0.0};{z0:0.0} → {app.Cam.X:0.0};{app.Cam.Z:0.0}");
            double half = app.Cam.Half; at = new Vector2(w * .5f, h * .4f); for (int i = 0; i < 6; i++) { Send(1); yield return Go(1); Send(); yield return Go(1); }
            Check("la molette rapproche", app.Cam.Half < half, half.ToString("0.00") + " → " + app.Cam.Half.ToString("0.00")); yield return Shot("44-zoom");
            yield return Go(20); yield return Click("center"); yield return Go(60); Check("le bouton de recentrage ramène la vue", !app.Cam.Moved);

            // travaux : la fiche dit combien de temps il reste
            g.State.Coins += 5000; yield return Go(3); app.Purchase(g.Quote("level", 0)); app.Inspect(0); yield return Go(40); string badge = Every().FirstOrDefault(e => e.Has("badge"))?.Label.text; yield return Shot("49-travaux");
            Check("travaux : la fiche annonce le temps restant", g.State.Lines[0].Finish > 0 && badge != null && badge.Contains("Travaux") && badge.Contains(Numbers.Time(g.WorksLeft(0))), badge); app.Act("close", null); yield return Go(200);
            Check("travaux finis : le niveau suivant se propose", g.State.Lines[0].Level == 2 && g.Quote("level", 0).Reason != "works");
            // installer une ligne et ouvrir une zone depuis l'usine
            g.State.Coins += 200000; app.Hud.Update(); yield return Click("usine"); yield return Go(40); yield return Click("buy", "level:1"); yield return Go(90);
            Check("la verrerie s'installe", g.State.Lines[1].Level == 1 && app.Hud.Page == null); yield return Shot("45-verrerie");
            for (int i = 2; i < 4; i++) { var q = g.Quote("level", i); if (q.Reason == null) app.Purchase(q); }
            yield return Go(20); int zones = g.State.Zones; yield return Click("usine"); yield return Go(40); yield return Click("buy", "zone:"); yield return Go(150);
            Check("un module s'ouvre", g.State.Zones == zones + 1, zones + " → " + g.State.Zones + ", " + g.Quote("zone").Reason); yield return Shot("46-module");

            // saisie du nom, avec un accent
            yield return Click("reglages"); yield return Go(40); app.Hud.Root.Q<TextField>().value = "Été étoilé"; yield return Go(5);
            Check("le nom de la station se modifie", app.Options.name == "Été étoilé", app.Options.name); yield return Click("close"); yield return Go(30); yield return Click("usine"); yield return Go(40); yield return Shot("47-nom"); yield return Click("close"); yield return Go(30);

            // profil d'essai séparé
            coins = g.State.Coins; app.Act("flip", "unlimited"); yield return Go(20); Check("l'argent illimité a sa propre partie", app.Game != g && app.Game.State.Zones == 1); app.Act("flip", "unlimited"); yield return Go(5);
            Check("la vraie partie revient intacte", app.Game.State.Zones == zones + 1 && app.Game.State.Coins >= coins);

            // cinq minutes de jeu accéléré, pour les erreurs tardives
            for (int i = 0; i < 300 * 60 / 8; i++) { app.Frame(8 * DT); if (i % 20 == 0) yield return null; }
            Check("aucun cadran caché ni superposé", clash == null && dials > 0, clash ?? dials + " cadrans vus");
            Check("cinq minutes de plus sans erreur", errors == 0, "caisse " + app.Game.State.Coins); yield return Shot("48-cinq-minutes");
            Check("le son est calculé", app.Sound.Peak > .01 && app.Sound.Peak <= 1.2, $"crête {app.Sound.Peak:0.000}, {app.Sound.Heard} échantillons, moyenne {Math.Sqrt(app.Sound.Energy / Math.Max(1, app.Sound.Heard)):0.0000}");
            long heard = app.Sound.Heard; AudioSettings.Reset(AudioSettings.GetConfiguration()); double since = Time.realtimeSinceStartupAsDouble; while (app.Sound.Heard == heard && Time.realtimeSinceStartupAsDouble - since < 8) yield return Go(1);
            Check("le son repart après un changement de sortie", app.Sound.Heard > heard, $"{Time.realtimeSinceStartupAsDouble - since:0.0} s");
            Check("la partie est enregistrée", app.Save()); File.WriteAllText(Path.Combine(folder, "etat.txt"), Trace());
            Say($"Souris : {real} envois par le système d'entrée, {direct} remis à l'interface ; dernier cran de molette {app.LastWheel}");
            Say($"Images par seconde (120 au plus) : {1 / Time.smoothDeltaTime:0}");
        }
        string Trace() { var s = app.Game.State; return $"{s.Tick}|{s.Coins}|{s.Zones}|{string.Join(",", s.Lines.Select(l => l.Level + "/" + l.Speed + "/" + l.Fare))}|{app.Options.name}|{app.Options.music}"; }

        IEnumerator Resume()
        {
            string was = File.ReadAllText(Path.Combine(app.Folder, "..", "etat.txt")), now = Trace();
            string[] a = was.Split('|'), b = now.Split('|'); long more = long.Parse(b[1]) - long.Parse(a[1]); b[1] = a[1];
            double away = (DateTime.UtcNow - File.GetLastWriteTimeUtc(Path.Combine(app.Folder, "..", "etat.txt"))).TotalSeconds, most = app.Game.IncomePerMinute / 60.0 * away + 1;
            // les secondes passées fermé rapportent un peu, comme sur le web
            Check("relancé, le jeu retrouve la partie", a.SequenceEqual(b) && more >= 0 && more <= most, $"{was} / {now}, {more} de plus en {away:0} s, {most:0} au plus"); yield return Go(60); yield return Shot("50-reprise");
            // une absence d'une heure
            app.Game.State.Utc -= 3600; app.Game.Absence(Main.Now()); Check("une absence donne un gain", app.Game.State.Wallet.Base > 0, app.Game.State.Wallet.Base.ToString()); app.Open("retour"); yield return Go(60); yield return Shot("51-retour");
        }
    }
}
