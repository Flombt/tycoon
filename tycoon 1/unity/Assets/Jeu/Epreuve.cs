// Épreuve du jeu compilé :  Tycoon.app/Contents/MacOS/... -capture <dossier> [-reprise] [-empreintes] [-mesure] [-cour]
// Joue un scénario avec une vraie souris et un vrai clavier simulés, garde des images et un compte rendu, puis ferme le jeu.
// La partie est à part, dans <dossier>/sauvegarde : jamais dans celle de la personne. Sans l'argument, rien de tout cela n'existe.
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

namespace Usine
{
    public sealed class Epreuve
    {
        public readonly string folder; public bool hide;
        readonly string dir; readonly bool resume; readonly Main game; readonly StringBuilder log = new StringBuilder(); int errors, wrong, lost; Mouse mouse; Keyboard keys;

        public static Epreuve Asked(Main game)
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-capture");
            return i >= 0 && i + 1 < a.Length ? new Epreuve(game, Path.GetFullPath(a[i + 1]), Array.IndexOf(a, "-reprise") >= 0) : null;
        }
        Epreuve(Main game, string dir, bool resume)
        {
            this.game = game; this.dir = dir; this.resume = resume; folder = Path.Combine(dir, "sauvegarde");
            Directory.CreateDirectory(dir); if (!resume && Directory.Exists(folder)) Directory.Delete(folder, true);
            Application.logMessageReceived += (m, s, k) => { if (k == LogType.Error || k == LogType.Exception || k == LogType.Assert) { errors++; log.AppendLine("ERREUR " + m); } };
            // Écran verrouillé ou Mac en veille : sans image nouvelle pendant 30 s d'activité, l'essai s'arrête au lieu de bloquer la file.
            new System.Threading.Thread(() =>
            {
                int seen = -1, still = 0; while (still < 30) { if (done) return; System.Threading.Thread.Sleep(1000); still = seen == frame ? still + 1 : 0; seen = frame; }
                try { File.WriteAllText(Path.Combine(dir, resume ? "resultats-reprise.txt" : "resultats.txt"), log + "ÉCHEC  essai figé : plus aucune image depuis 30 s (écran verrouillé, veille ?)\n"); } catch { }
                System.Diagnostics.Process.GetCurrentProcess().Kill();
            }) { IsBackground = true }.Start();
        }

        void Check(string what, bool ok, string more = "") { if (!ok) wrong++; string l = (ok ? "OK     " : "ÉCHEC  ") + what + (more != "" ? "  (" + more + ")" : ""); log.AppendLine(l); Debug.Log(l); }
        IEnumerator Shot(string name) { yield return new WaitForEndOfFrame(); Targets(name); Gaps(name);                       // après la mise en page de l'image : un nombre qui vient de changer a sa nouvelle case
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png")); yield return null; yield return null; }
        static IEnumerator Wait(double s) { double t = Time.realtimeSinceStartupAsDouble + s; while (Time.realtimeSinceStartupAsDouble < t) yield return null; }

        // ---------------------------------------------------------------- mains
        Vector2 at;
        void Send(Vector2 px, bool down, float scroll = 0)
        {
            var s = new MouseState { position = px, delta = px - at, scroll = new Vector2(0, scroll) }; if (down) s = s.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left); at = px;
            InputSystem.QueueStateEvent(mouse, s);
        }
        Vector2 Px(Vector2 points) => new Vector2((float)(points.x * Screen.width / game.rig.width), (float)(Screen.height - points.y * Screen.height / game.rig.height));
        // Sans le premier plan, Unity ignore la souris : le reprendre, vingt secondes au plus.
        IEnumerator Front() { for (int k = 0; !Application.isFocused && k < 40; k++) { Mac.Front(); yield return Wait(.5); } }
        IEnumerator Click(Vector2 points) { yield return Front(); var p = Px(points); Send(p, false); yield return null; yield return null; Send(p, true); yield return null; yield return null; Send(p, false); yield return Wait(.12); }
        Tap Find(string what, string key = null, string value = null) => game.hud.root.Query<Tap>().Where(t => t.data?.Get("do") == what && (key == null || t.data.Get(key) == value) && t.worldBound.height > 0 && t.resolvedStyle.display != DisplayStyle.None && t.resolvedStyle.visibility == Visibility.Visible).First();
        IEnumerator Press(string what, string key = null, string value = null)
        {
            var t = Find(what, key, value); if (t == null) { Check($"bouton {what} {value}", false, "introuvable"); yield break; }
            t.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(t); yield return null; yield return null;
            yield return Click(t.worldBound.center * game.hud.unit);
        }
        IEnumerator Key(Key k) { yield return Front(); InputSystem.QueueStateEvent(keys, new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(keys, new KeyboardState()); yield return Wait(.12); }
        IEnumerator Building(int i) { var f = game.session.site.facilities[i]; yield return Click(game.rig.Project(f.x, 1.2, f.z + game.world.depth[i] + 1.4)); }
        // Aucun nombre ne sort de sa case, et les mots du dessous sont sur la même ligne.
        void Cases(string when)
        {
            float worst = float.MaxValue; string which = "";
            float high = float.MaxValue, low = float.MinValue;
            foreach (var box in game.hud.root.Query(className: "stat").ToList())
            {
                var word = box.Q<Label>(className: "small"); if (word != null) { high = Mathf.Min(high, word.worldBound.yMin); low = Mathf.Max(low, word.worldBound.yMin); }
                var l = box.Q<Label>(className: "b"); if (l == null) continue;
                float left = box.worldBound.xMax - l.worldBound.xMin - l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
                if (left < worst) { worst = left; which = l.text; }
            }
            Check("nombres dans leurs cases " + when, worst < 999 && worst >= 1, $"« {which} », marge {worst:0.0}");
            Check("mots des cases alignés " + when, low >= high && (low - high) * game.hud.unit < .5f, $"écart {(low - high) * game.hud.unit:0.00} point");
        }
        // Chaque bouton visible sur une image : 40 points au moins de côté, et entier en largeur.
        readonly SortedSet<string> faults = new SortedSet<string>(); float least = float.MaxValue; string leastName = "aucun"; int targets;
        void Targets(string shot)
        {
            float u = game.hud.unit;
            foreach (var t in game.hud.root.Query<Tap>().ToList())
            {
                bool shown = true; for (VisualElement v = t; v != null && shown; v = v.parent) shown = v.resolvedStyle.display != DisplayStyle.None && v.resolvedStyle.visibility == Visibility.Visible;
                var r = t.worldBound; float side = Mathf.Min(t.layout.width, t.layout.height) * u; if (!shown || !(side > 0) || r.center.y * u < 0 || r.center.y * u > game.rig.height) continue;
                targets++; string name = $"{t.data?.Get("do")} {t.data?.Get("class")}"; if (side < least) { least = side; leastName = name + " sur " + shot; }
                if (side < 39.9f) faults.Add($"{name} : {t.layout.width * u:0.0} × {t.layout.height * u:0.0}"); if (r.x * u < -1 || r.xMax * u > game.rig.width + 1) faults.Add($"{name} hors de l'écran : {r.x * u:0} à {r.xMax * u:0} sur {shot}");
            }
        }
        // L'écart entre le texte d'un bouton et ce qui l'entoure : pictogramme, autre texte, bord ou pointillé.
        readonly SortedSet<string> tight = new SortedSet<string>(); float closest = 1e9f, edge = 1e9f; string closestName = "aucun", edgeName = "aucun"; int texts;
        static bool Shown(VisualElement t) { for (var v = t; v != null; v = v.parent) if (v.resolvedStyle.display == DisplayStyle.None || v.resolvedStyle.visibility != Visibility.Visible || v.resolvedStyle.opacity < .05f) return false; return true; }
        Rect Ink(Label l)
        {
            var b = l.worldBound; var c = l.contentRect; var m = l.MeasureTextSize(l.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined); float w = Mathf.Min(m.x, l.resolvedStyle.whiteSpace == WhiteSpace.Normal ? c.width : 1e9f), h = Mathf.Min(c.height, Mathf.Max(m.y, m.x > c.width + .5f ? c.height : 0)); string al = l.resolvedStyle.unityTextAlign.ToString();
            float x = b.x + c.x + (al.EndsWith("Right") ? c.width - w : al.EndsWith("Center") ? (c.width - w) / 2 : 0), y = b.y + c.y + (c.height - h) / 2;
            return new Rect(x, y + h * .16f, w, h * .68f);                                    // l'encre, sans les blancs de la ligne
        }
        static float Apart(Rect a, Rect b) => Mathf.Max(Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax), Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
        void Gaps(string shot)
        {
            float u = game.hud.unit;
            foreach (var t in game.hud.root.Query<Tap>().ToList())
            {
                if (!Shown(t) || !(t.layout.width > 0)) continue; var box = t.worldBound; if (box.center.y * u < 0 || box.center.y * u > game.rig.height) continue;
                string name = $"{t.data?.Get("do")} {t.data?.Get("class")}"; var st = t.resolvedStyle;
                bool framed = st.backgroundColor.a > .05f || st.borderLeftWidth > 0; var inner = new Rect(box.x + st.borderLeftWidth, box.y + st.borderTopWidth, box.width - st.borderLeftWidth - st.borderRightWidth, box.height - st.borderTopWidth - st.borderBottomWidth);
                var words = t.Query<Label>().ToList().Where(l => Shown(l) && !string.IsNullOrWhiteSpace(l.text) && l.worldBound.width > 0).Select(l => (l, r: Ink(l))).ToList(); var icons = t.Query<Icon>().ToList().Where(i => Shown(i) && i.worldBound.width > 0).Select(i => i.worldBound).ToList();
                for (int a = 0; a < words.Count; a++)
                {
                    texts++; var r = words[a].r; string what = $"« {words[a].l.text} » de {name} sur {shot}";
                    foreach (var q in icons) { float d = Apart(r, q) * u; if (d < closest) { closest = d; closestName = what; } if (d < 2) tight.Add($"{what} : pictogramme à {d:0.0}"); }
                    for (int b = a + 1; b < words.Count; b++) { if (words[b].l.text.TrimStart().StartsWith("/")) continue;                   // « 14,8 /min » : une seule phrase en deux morceaux
                        float d = Apart(r, words[b].r) * u; if (d < .5f) tight.Add($"{what} : « {words[b].l.text} » à {d:0.0}"); }
                    float e = Mathf.Min(Mathf.Min(r.xMin - inner.xMin, inner.xMax - r.xMax), Mathf.Min(r.yMin - inner.yMin, inner.yMax - r.yMax)) * u; if (!framed) { if (e < -.5f) tight.Add($"{what} déborde de {-e:0.0}"); continue; }
                    if (e < edge) { edge = e; edgeName = what; } if (e < 3) tight.Add($"{what} : bord à {e:0.0}");
                }
            }
        }
        // Une pose par personne : qui bouge, et qui ressemble à son voisin.
        IEnumerator Poses(string when, bool calm)
        {
            var w = game.world; w.poses = new List<(string, double, double, double, double, double, double)>(); yield return null; yield return null;
            var first = w.poses.ToList(); var moved = new HashSet<int>(); double until = Time.realtimeSinceStartupAsDouble + 2.5; int twins = 0, seen = 0;
            while (Time.realtimeSinceStartupAsDouble < until)
            {
                yield return Wait(.25); var now = w.poses.ToList(); seen = Math.Max(seen, now.Count);
                for (int a = 0; a < first.Count; a++) { int b = now.FindIndex(q => Math.Abs(q.Item2 - first[a].Item2) < .01 && Math.Abs(q.Item3 - first[a].Item3) < .01); if (b >= 0 && Math.Abs(now[b].Item4 - first[a].Item4) + Math.Abs(now[b].Item5 - first[a].Item5) + Math.Abs(now[b].Item6 - first[a].Item6) + Math.Abs(now[b].Item7 - first[a].Item7) > .03) moved.Add(a); }
                int same = 0; for (int a = 0; a < now.Count; a++) for (int b = a + 1; b < now.Count; b++) if (Math.Abs(now[a].Item2 - now[b].Item2) < 2.1 && Math.Abs(now[a].Item3 - now[b].Item3) < 1.2 && Math.Abs(now[a].Item4 - now[b].Item4) + Math.Abs(now[a].Item5 - now[b].Item5) + Math.Abs(now[a].Item6 - now[b].Item6) + Math.Abs(now[a].Item7 - now[b].Item7) < .06) same++;
                twins = Math.Max(twins, same);
            }
            w.poses = null; int kinds = first.Select(q => q.Item1).Distinct().Count();
            if (calm) Check("mouvements réduits : chacun garde sa pose", moved.Count <= first.Count / 10, $"{moved.Count} sur {first.Count} changent, clients qui vont et viennent compris");
            else { Check("personne n'est figé " + when, moved.Count >= first.Count * .9, $"{moved.Count} sur {first.Count} bougent, {kinds} gestes"); Check("deux voisins n'ont pas la même posture " + when, twins <= Math.Max(1, seen / 25), $"{twins} paire(s) au pire instant, {seen} personnes"); }
        }
        // Une enseigne entière à l'écran, hors des boutons et des cadrans.
        Rect Plate(string id) { var b = game.world.Plates.First(q => q.id == id); var p = game.rig.Project(b.x - b.w / 2, b.y + b.h / 2, b.z); float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; foreach (int i in new[] { -1, 1 }) foreach (int j in new[] { -1, 1 }) { p = game.rig.Project(b.x + i * b.w / 2, b.y + j * b.h / 2, b.z); x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); } return Rect.MinMaxRect(x0, y0, x1, y1); }
        // L'enseigne est penchée à l'écran : on mesure jusqu'à sa ligne, pas jusqu'au cadre droit qui l'entoure.
        bool Bites(string id, Rect dial)
        {
            var b = game.world.Plates.First(q => q.id == id); var a = game.rig.Project(b.x - b.w / 2, b.y, b.z); var e = game.rig.Project(b.x + b.w / 2, b.y, b.z); float high = (game.rig.Project(b.x, b.y - b.h / 2, b.z) - game.rig.Project(b.x, b.y + b.h / 2, b.z)).magnitude;
            float t = Mathf.Clamp01(Vector2.Dot(dial.center - a, e - a) / (e - a).sqrMagnitude); return (a + (e - a) * t - dial.center).magnitude < dial.width / 2 + high / 2;
        }
        float Tall(string id) { var b = game.world.Plates.First(q => q.id == id); double h = game.world.ink.TryGetValue(id, out var k) ? k : b.h; return (game.rig.Project(b.x, b.y - h / 2, b.z) - game.rig.Project(b.x, b.y + h / 2, b.z)).magnitude; }
        void Named(string id, string when)
        {
            var r = Plate(id); float u = game.hud.unit; string under = ""; foreach (var t in game.hud.root.Query<Tap>().ToList()) if (Shown(t) && t.layout.width > 0) { var q = t.worldBound; if (new Rect(q.x * u, q.y * u, q.width * u, q.height * u).Overlaps(r)) under = t.data?.Get("do"); }
            int dials = game.over.dials.Count(d => Bites(id, d.box)); float tall = Tall(id);
            Check($"enseigne lisible {when} : {id}", r.xMin > 0 && r.xMax < game.rig.width && r.yMin > 62 * u && under == "" && dials == 0 && (tall >= 5 || game.rig.width < 360 && id != "lieu"), $"{r.xMin:0} à {r.xMax:0} sur {game.rig.width:0}, {r.yMin:0} à {r.yMax:0}, bouton dessus : {(under == "" ? "non" : under)}, cadrans : {dials}, haute de {tall:0.0} points");
        }
        void Dials(string when)
        {
            var d = game.over.dials; if (d.Count == 0) { log.AppendLine("pas de cadran " + when); return; }
            int staff = 0, signs = 0, each = 0, off = 0; var rig = game.rig; var plates = game.world.Plates.Where(p => rig.Project(p.x, p.y, p.z) is var q && q.x > 0 && q.x < rig.width).Select(p => p.id).ToList(); var g = game.session;
            for (int a = 0; a < d.Count; a++)
            {
                if (plates.Any(p => Bites(p, d[a].box))) signs++; for (int b = a + 1; b < d.Count; b++) if ((d[a].box.center - d[b].box.center).magnitude < d[a].box.width - .5f) each++; if (!d[a].shop) continue;
                double near = 1e9; for (int j = 0; j < g.Slots(g.shop); j++) { double x = g.layout.Desk(j).x; var head = rig.Project(x - .1, 1.24, -13.75); near = Math.Min(near, Math.Abs(rig.Project(x, 1, g.layout.Desk(j).z).x - d[a].box.center.x)); if (Math.Abs(head.x - d[a].box.center.x) < d[a].box.width / 2 && d[a].box.yMax > head.y + 1.5f) staff++; }
                if (near > d[a].box.width * .75) off++;
            }
            Check("cadrans " + when, staff == 0 && signs == 0 && each == 0 && off == 0, $"{d.Count} cadrans ; sur un vendeur {staff}, sur une enseigne {signs}, l'un sur l'autre {each}, loin du client {off}");
        }
        // Le sujet d'une fiche, toit, enseigne et grue compris, entre les compteurs et la feuille.
        void Framed(int i, string when, float floor)
        {
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f; foreach (var v in game.world.Subject(game.session, i)) { var p = game.rig.Project(v.x, v.y, v.z); x0 = Mathf.Min(x0, p.x); x1 = Mathf.Max(x1, p.x); y0 = Mathf.Min(y0, p.y); y1 = Mathf.Max(y1, p.y); }
            float top = 56 * game.hud.unit, right = (float)(game.rig.width - game.hud.Covered.right); string name = i == Layout.PARC ? "Parc" : game.session.site.facilities[i].label;
            Check($"cadrage {when} : {name}", x0 >= 0 && x1 <= right && y0 >= top && y1 <= floor, $"{x0:0} à {x1:0} sur {right:0}, {y0:0} à {y1:0} entre {top:0} et {floor:0}");
        }
        void Framed(string when) { var c = game.hud.Covered; Framed(game.hud.page.name == "parc" ? Layout.PARC : game.hud.page.index, when, (float)(game.rig.height - c.bottom)); }
        long Levels => game.session.state.facilities.Sum(f => (long)f.level * 100 + f.speed * 10 + f.fare) + game.session.state.parkingLevel;

        public IEnumerator Run()
        {
            var inner = Steps(); var stack = new Stack<IEnumerator>(); stack.Push(inner);
            // Une erreur dans le scénario ne doit pas laisser le jeu ouvert.
            while (stack.Count > 0)
            {
                frame++;
                object step; try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } step = stack.Peek().Current; } catch (Exception e) { Debug.LogException(e); break; }
                if (step is IEnumerator deep) { stack.Push(deep); continue; }
                yield return step;
            }
            if (targets > 0) Check("boutons de 40 points au moins, dans l'écran", faults.Count == 0, $"{targets} vus, le plus petit {least:0.0} : {leastName}{(faults.Count > 0 ? " ; " + string.Join(" ; ", faults) : "")}");
            if (texts > 0) Check("textes des boutons à l'écart de leur pictogramme et du bord", tight.Count == 0, $"{texts} textes ; au plus près {closest:0.0} du pictogramme : {closestName} ; {edge:0.0} du bord : {edgeName}{(tight.Count > 0 ? " ; " + string.Join(" ; ", tight.Take(14)) : "")}");
            Check("aucune erreur au journal", errors == 0, errors + " erreur(s)");
            log.AppendLine(wrong == 0 ? "TOUT EST BON" : wrong + " ÉCHEC(S)");
            done = true; File.WriteAllText(Path.Combine(dir, resume ? "resultats-reprise.txt" : "resultats.txt"), log.ToString());
            Application.Quit(wrong == 0 ? 0 : 1);
        }

        // Temps par image, à l'usine maximale : calcul (fil principal, fil de rendu), carte graphique, et parties du jeu.
        readonly FrameTiming[] timing = new FrameTiming[1];
        IEnumerator Measure(string name, double seconds)
        {
            yield return Wait(.3); Array.Clear(Main.spent, 0, 4); int n = 0; double main = 0, render = 0, gpu = 0, worst = 0, begun = Time.realtimeSinceStartupAsDouble; int got = 0;
            while (Time.realtimeSinceStartupAsDouble < begun + seconds)
            {
                yield return null; n++; worst = Math.Max(worst, Time.unscaledDeltaTime); FrameTimingManager.CaptureFrameTimings();
                if (FrameTimingManager.GetLatestTimings(1, timing) > 0) { got++; main += timing[0].cpuMainThreadFrameTime; render += timing[0].cpuRenderThreadFrameTime; gpu += timing[0].gpuFrameTime; }
            }
            double all = Time.realtimeSinceStartupAsDouble - begun; got = Math.Max(1, got); fps = n / all; hitch = worst;
            log.AppendLine($"{name,-34} {fps,4:0} images/s, pire {worst * 1000,4:0} ms ; fil principal {main / got,5:0.00} ms, rendu {render / got,5:0.00} ms, carte graphique {gpu / got,5:0.00} ms ; carte {Main.spent[0] / n:0.00}, envoi {Main.spent[1] / n:0.00}, simulation {Main.spent[2] / n:0.00}, dessus {Main.spent[3] / n:0.00} ms ; {game.Load3D.calls} appels, {game.Load3D.triangles / 1000} 000 triangles");
        }
        double fps, hitch;
        volatile int frame; volatile bool done;
        IEnumerator Measures()
        {
            game.Act("toggle", Node.Parse("<button key='showcase'/>")[0]); yield return Wait(.5); game.Act("close", null); yield return Wait(2);
            foreach (var (view, x, z, size) in new[] { ("large", -4.0, 4.0, 26.0), ("près", 9.0, 8.0, 12.0) })
            {
                game.rig.Focus(x, z, size); yield return Wait(2);
                for (int turn = 0; turn < 3; turn++) yield return Measure("vue " + view, 2.5);
            }
        }

        // Une partie entière avec ses achats, à part et en accéléré : chaque voiture et chaque client, contre la cour telle que le jeu la pose.
        int hits, seen; string crossing;
        IEnumerator Crossing(int pause, int order, bool old)
        {
            const double Cell = .2; var g = new FactorySession(game.session.site, null, true); var s = g.state; var world = game.world; string key = null; var yard = new HashSet<(int, int)>(); int bought = 0, made = 0; string first = ""; hits = seen = 0;
            void See(Placement p, double r, string who)
            {
                if (!p.ok) return; seen++;
                for (double a = -r; a <= r + .01; a += Cell) for (double b = -r; b <= r + .01; b += Cell)
                    if (Js.Hypot(a, b) <= r && yard.Contains(((int)Math.Floor((p.x + a) / Cell), (int)Math.Floor((p.z + b) / Cell)))) { if (hits++ == 0) first = $" ; d'abord {who} en {p.x:0.0}, {p.z:0.0}"; return; }
            }
            for (int t = 0; t < 30 * 60 * 8; t++)
            {
                g.Step();
                if (t > 30 && t % pause == 0)
                {
                    var all = new List<Quote> { g.Offer(Buy.Zone, s.zones), g.Offer(Buy.Parking, 0) }; for (int i = 0; i < g.n; i++) foreach (var k in new[] { Buy.Level, Buy.Speed, Buy.Fare }) all.Add(g.Offer(k, i));
                    var open = all.Where(q => q.Available).OrderBy(q => order == 0 ? 0 : q.kind == Buy.Zone ? 0 : q.kind == Buy.Level && (order == 1 || q.level == 0) ? 1 : 2).ThenBy(q => order == 0 ? q.cost : order == 1 ? q.level : -q.index).FirstOrDefault();
                    if (open != null && g.Purchase(open)) bought++;
                }
                string now = world.YardKey(g); if (old) now = now.Substring(0, now.LastIndexOf('/'));
                if (now != key) { key = now; made++; var cars = s.cars; if (old) s.cars = new List<Car>(); yard = world.Yard(g).Footprint(Cell); s.cars = cars; }
                if (t % 4 == 0) { foreach (var c in s.cars) See(g.PlaceCar(c, 1), .6, "une voiture"); foreach (var c in s.clients) See(g.PlaceClient(c, 1), .2, "un client"); }
                if (t % 150 == 0) yield return null;
            }
            crossing = $"{seen} positions, {bought} achats, {s.zones} terrains, {g.StallCount} places, cour posée {made} fois, {hits} contact(s){first}";
        }

        IEnumerator Steps()
        {
            var hud = game.hud; var rig = game.rig; FactorySession G() => game.session;
            mouse = InputSystem.AddDevice<Mouse>("Souris d'épreuve"); keys = InputSystem.AddDevice<Keyboard>("Clavier d'épreuve");
            foreach (var d in InputSystem.devices.Where(d => d is Pointer && d != mouse).ToList()) InputSystem.DisableDevice(d);      // la vraie souris, bougée pendant un appui, l'annulerait
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            yield return Wait(1.5); yield return Front();
            log.AppendLine("au premier plan : " + (Application.isFocused ? "oui" : "non"));
            Application.focusChanged += on => { if (!on) { lost++; log.AppendLine("PREMIER PLAN PERDU : quelqu'un se sert du Mac, les appuis de ce moment ne comptent pas"); } };
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-empreintes") >= 0)
            {
                var work = System.Threading.Tasks.Task.Run(() => { var b = new StringBuilder(); Empreintes.Run(l => b.Append(l).Append('\n')); return b.ToString(); });
                while (!work.IsCompleted) yield return null;
                File.WriteAllText(Path.Combine(dir, "empreintes.txt"), work.Result); yield break;
            }
            string memo = Path.Combine(dir, "memo.txt");
            if (resume)
            {
                var m = File.ReadAllText(memo).Split(' ');
                Check("reprise : mêmes niveaux", Levels.ToString() == m[0], $"{Levels} / {m[0]}"); Check("reprise : pièces gardées", G().Coins >= long.Parse(m[1]), $"{G().Coins} / {m[1]}"); Check("reprise : temps repris", G().Tick >= long.Parse(m[2]), $"{G().Tick} / {m[2]}");
                yield return Shot("40-reprise"); yield break;
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-mesure") >= 0) { yield return Measures(); yield break; }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-cour") >= 0)
            {
                foreach (var (pause, order) in new[] { (60, 0), (110, 0), (75, 1), (90, 2), (200, 2) })
                {
                    yield return Crossing(pause, order, false); Check($"cour traversée par personne : achat toutes les {pause / 30.0:0.#} s, ordre {order}", hits == 0 && seen > 50000, crossing);
                }
                // Témoin : sans les trajets en cours, le contrôle doit voir des contacts.
                yield return Crossing(60, 0, true); Check("témoin : l'ancienne cour se fait traverser", hits > 0, crossing);
                yield break;
            }
            log.AppendLine($"fenêtre {Screen.width} × {Screen.height}, carte {rig.width} × {rig.height} points, interface × {hud.unit:0.###}");
            Check("partie neuve : vide, sans rien de simulé en cachette", resume || G().Tick < 30 * 12, $"{G().state.cars.Count} voitures et {G().state.clients.Count} clients après {G().Tick / 30.0:0.0} s");
            yield return Shot("01-depart"); var home = (rig.x, rig.size);
            Named("lieu", "au départ"); Named("showroom", "au départ"); Named("chassis", "au départ");
            // Tout ce qui est ouvert au départ tient entre les compteurs et les boutons, et aucun bouton ne sort de l'écran.
            foreach (int i in new[] { 0, G().shop, Layout.PARC }) Framed(i, "au départ", (float)rig.height - 84 * hud.unit);
            // Sous 360 points, tout montrer passe avant la taille des personnages : la valeur est notée, pas jugée.
            if (rig.width >= 360) Check("personnages lisibles", rig.Scale >= 8.5, $"{rig.Scale:0.0} points par mètre"); else log.AppendLine($"personnages : {rig.Scale:0.0} points par mètre, non jugé sous 360 points");
            foreach (var t in hud.root.Query<Tap>().ToList()) { var r = t.worldBound; if (r.width > 0 && t.resolvedStyle.display != DisplayStyle.None && t.GetFirstAncestorOfType<ScrollView>() == null && r.y * hud.unit < rig.height && (r.x < -1 || r.xMax * hud.unit > rig.width + 1)) Check("bouton dans l'écran : " + t.data?.Get("do"), false, $"{r.x * hud.unit:0} à {r.xMax * hud.unit:0}"); }
            // Première image : les deux revenus dans le cadre, un premier achat montré, la suite annoncée.
            foreach (int i in new[] { 0, G().shop }) { var f = G().site.facilities[i]; var p = rig.Project(f.x, 1, f.z); Check("visible au départ : " + f.label, p.x > 20 && p.x < rig.width - 20 && p.y > 120 && p.y < rig.height - 90, $"{p.x:0}, {p.y:0}"); }
            Check("premier achat possible avec le solde de départ", G().Offer(Buy.Level, 0).Available && !G().state.hintSeen, $"{G().Offer(Buy.Level, 0).cost} sur {G().Coins}");
            var ahead = Pages.Next(G()); Check("la prochaine étape est annoncée", Find("next") != null && ahead.label == "Moteurs" && ahead.quote.cost == G().Offer(Buy.Level, 1).cost, $"{ahead.label}, {ahead.quote.cost}");
            { long had = G().Coins; int sold = (int)G().state.served; yield return Press("next"); yield return Wait(.8); Check("la toucher ouvre sa fiche sans rien dépenser", hud.page?.name == "facility" && hud.page.index == 1 && G().Coins >= had && G().Level(1) == 0); yield return Shot("01b-prochaine-etape"); yield return Press("close"); yield return Wait(.4); rig.Recentre(); yield return Wait(1.2); }
            // Le panneau du terrain suivant, sur la carte puis dans la liste.
            { var b = game.world.NextBoard(G()).Value; rig.Focus(b.x, b.z, 11); yield return Wait(1.2); yield return Shot("01c-terrain-suivant"); yield return Click(rig.Project(b.x, 1.9, b.z)); yield return Wait(1); Check("toucher le panneau du terrain ouvre sa fiche", hud.page?.name == "terrain" && hud.page.index == 1); yield return Shot("01d-fiche-terrain"); yield return Press("close"); yield return Wait(.4); rig.Recentre(); yield return Wait(1.2); }
            { var p = Px(rig.Project(-8, 1.2, 4)); Send(p, false); yield return Wait(.2); bool on = Mac.Hand; Send(Px(rig.Project(-8, 0, 24)), false); yield return Wait(.2); Check("la main sur un bâtiment, la flèche sur le pré", on && !Mac.Hand, $"{on}, {Mac.Hand}"); }

            // Toucher un bâtiment, acheter, fermer.
            yield return Building(0); yield return Wait(1); Check("toucher la station ouvre sa fiche", hud.page?.name == "facility" && hud.page.index == 0);
            Framed("d'une fiche"); yield return Shot("02-chassis");
            long coins = G().Coins; int level = G().state.facilities[0].level, speed = G().state.facilities[0].speed;
            yield return Press("buy"); Check("acheter les machines", G().Building(0) || G().Level(0) == level + 1, $"pièces {coins} → {G().Coins}"); Check("le prix est débité", G().Coins < coins);
            yield return Press("pick", "key", "fare"); Check("choisir une autre ligne", hud.page?.pick == "fare"); yield return Shot("03-achat");
            // Chantier fini, dernière voiture encore sur le poste : la fiche dit ce qu'on attend, la jauge ne ment pas.
            { double end = Time.realtimeSinceStartupAsDouble + 25; while (G().WaitingFor(0) == "" && G().Building(0) && Time.realtimeSinceStartupAsDouble < end) yield return null; yield return Wait(.4); string wait = G().WaitingFor(0); if (wait != "") { Check("la fiche dit ce qu'on attend", hud.root.Query<Label>().ToList().Any(l => l.text.Contains(wait)) && G().BuildProgress(0) < 1, $"{wait}, {G().BuildProgress(0) * 100:0} %"); Framed("en travaux"); yield return Shot("03b-attente"); } else log.AppendLine("chantier fini sans attente"); }
            yield return Press("close"); yield return Wait(.5); Check("fermer la fiche", hud.page == null);

            // Déplacer, lancer, zoomer.
            double x = rig.x, z = rig.z, size = rig.size; var c = new Vector2((float)rig.width / 2, (float)rig.height * .7f);
            Send(Px(c), false); yield return null; Send(Px(c), true); yield return null; for (int i = 1; i <= 12; i++) { Send(Px(c + new Vector2(-9 * i, -5 * i)), true); yield return null; } double held = rig.x; Send(Px(c + new Vector2(-108, -60)), false); yield return Wait(.6);
            Check("glisser déplace la carte", Math.Abs(rig.x - x) > 1, $"{rig.x - x:0.0} m"); Check("lâcher prolonge le mouvement", Math.Abs(rig.x - held) > .05, $"{rig.x - held:0.00} m"); Check("glisser n'ouvre rien", hud.page == null);
            Send(Px(c), false, 1); yield return null; yield return null; Send(Px(c), false); yield return null; Check("molette vers le haut : rapproche", rig.size < size, $"{size:0.00} → {rig.size:0.00} m, cran {game.wheel:0.###}");
            size = rig.size; for (int i = 0; i < 6; i++) { Send(Px(c), false, -1); yield return null; Send(Px(c), false); yield return null; } Check("molette vers le bas : éloigne", rig.size > size, $"{size:0.00} → {rig.size:0.00} m"); yield return Shot("04-dezoom");
            yield return Press("recentre"); yield return Wait(1.2); Check("recentrer", Math.Abs(rig.x - home.x) < .3 && Math.Abs(rig.size - home.size) < .3);

            // Toutes les pages et fenêtres.
            foreach (var (page, n) in new[] { ("usine", "05"), ("carnet", "06"), ("reglages", "07") }) { yield return Press("page", "page", page); yield return Wait(.6); Check("page " + page, hud.page?.name == page); if (page == "usine") { var rows = hud.root.Query<Tap>().Where(q => q.data?.Get("do") == "open" || q.data?.Get("do") == "land").ToList(); int Open_(Tap q) => q.data.Get("do") == "land" ? 2 : int.Parse(q.data.Get("index")) is int i && i != Layout.PARC && G().Level(i) == 0 && !G().Building(i) ? 1 : 0; Check("la liste dit tout, ouverts d'abord", rows.Zip(rows.Skip(1), (a, b) => Open_(a) <= Open_(b)).All(q => q) && rows.Count(q => Open_(q) == 2) == 4, $"{rows.Count(q => Open_(q) == 0)} ouverts, {rows.Count(q => Open_(q) == 1)} à construire, {rows.Count(q => Open_(q) == 2)} terrains"); } yield return Shot(n + "-" + page); if (page != "reglages") { yield return Press("close"); yield return Wait(.4); } }
            yield return Press("page", "page", "aide"); yield return Wait(.5); Check("page aide", hud.page?.name == "aide"); yield return Shot("08-aide"); yield return Press("close"); yield return Wait(.4);
            yield return Press("shop", "tab", "pieces"); yield return Wait(.4); Check("boutique", hud.modal?.name == "boutique"); yield return Shot("09-boutique-pieces"); yield return Press("tab", "key", "joyaux"); yield return Wait(.2); yield return Shot("10-boutique-joyaux"); yield return Key(UnityEngine.InputSystem.Key.Escape); Check("Échap ferme la fenêtre", hud.modal == null);
            yield return Press("boost-open"); yield return Wait(.4); Check("gains ×2", hud.modal?.name == "boost"); yield return Shot("11-boost"); yield return Press("close-modal");
            yield return Press("page", "page", "reglages"); yield return Wait(.4); yield return Press("rename"); yield return Wait(.5); Check("renommer", hud.modal?.name == "nom"); yield return Shot("12-nom");
            { var f = hud.root.Q<TextField>("name"); if (f != null) f.value = "Usine d'essai"; } yield return Shot("12-nom-saisi"); yield return Key(UnityEngine.InputSystem.Key.Enter); Check("Entrée valide le nom", G().state.name == "Usine d'essai" && hud.modal == null, G().state.name);
            yield return Press("reset"); yield return Wait(.4); yield return Shot("13-recommencer"); yield return Press("close-modal"); yield return Press("close"); yield return Wait(.4);
            hud.Ask(new View { name = "millesime" }); yield return Wait(.4); yield return Shot("14-millesime"); hud.Dismiss();

            // Clavier.
            x = rig.x; game.map.Focus(); yield return Key(UnityEngine.InputSystem.Key.LeftArrow); Check("flèche déplace la carte", rig.x < x);
            yield return Key(UnityEngine.InputSystem.Key.Tab); yield return Key(UnityEngine.InputSystem.Key.Tab); Check("Tab passe aux boutons", hud.root.panel.focusController.focusedElement is Tap); yield return Shot("15-clavier");

            // Offre, vidéo de démonstration, retour d'absence.
            { var w = G().state.wallet; w.offer = "prime"; w.offerCash = 250; w.shownAt = w.clock; } yield return Wait(.5); yield return Shot("16-offre-carte"); yield return Press("offer"); yield return Wait(.4); Check("offre", hud.modal?.name == "offre"); yield return Shot("17-offre");
            coins = G().Coins; yield return Press("video"); yield return Wait(1.2); yield return Shot("18-video"); for (int n = 0; hud.modal?.name == "video" && n < 3000; n++) yield return null; Check("la vidéo de démonstration paie", G().Coins >= coins + 250, $"{coins} → {G().Coins}"); yield return Shot("19-encaisse");
            { var w = G().state.wallet; w.baseCash = 1234; w.absenceSeconds = 5400; w.ticket++; w.gems = 60; } hud.Ask(new View { name = "retour" }); yield return Wait(.4); yield return Shot("20-retour"); coins = G().Coins; yield return Press("collect", "mult", "3"); Check("retour ×3 contre des joyaux", G().Coins >= coins + 2468 && hud.modal == null, $"{coins} → {G().Coins}");
            { long t = G().Tick; hide = true; yield return Wait(1); Check("fenêtre cachée : le jeu s'arrête", G().Tick - t <= 1, $"{G().Tick - t} pas"); hide = false; yield return Wait(.3); Check("fenêtre revue : le jeu reprend", G().Tick > t + 2); }

            // Vente et ouverture d'une deuxième station.
            G().state.wallet.gems = 10; int open = G().OpenCount; yield return Press("page", "page", "usine"); yield return Wait(.4); yield return Press("open", "index", "1"); yield return Wait(.8); yield return Shot("21-moteurs"); if (G().Level(1) == 0 && !G().Building(1)) yield return Press("buy"); yield return Wait(1); { string now = hud.root.Query<Label>().ToList().Select(l => l.text).FirstOrDefault(t => t.StartsWith("0:0")); double left = (G().state.facilities[1].finishAt - G().Tick) / 30.0; Check("la fiche suit le chantier", !G().Building(1) || now == Fmt.Duration(left) || now == Fmt.Duration(left + .25), $"{now}, reste {left:0.0} s"); } Framed("d'une parcelle en chantier"); yield return Shot("22-chantier"); Check("ouvrir une station", G().Building(1) || G().Level(1) > 0); yield return Press("close");
            long served = G().state.served; double until = Time.realtimeSinceStartupAsDouble + 60; while (G().state.served == served && Time.realtimeSinceStartupAsDouble < until) yield return null; yield return Wait(.35); yield return Shot("23-vente"); Check("une voiture se vend", G().state.served > served);
            Check("les sons jouent", game.sound.Played > 5 && game.sound.Playing, game.sound.Played + " effets, musique " + game.sound.Playing);

            // Enregistrer pour la reprise.
            for (int n = 0; G().Building(1) && n < 3000; n++) yield return null;                 // un chantier fini après la reprise changerait le niveau
            Check("enregistrer", game.Save()); File.WriteAllText(memo, $"{Levels} {G().Coins} {G().Tick}");

            // Changement de sortie audio : les sons sont refaits et repartent.
            game.sound.Unplugged(); yield return Wait(.5); int heard = game.sound.Played; game.sound.Play("achat"); Check("le son revient après un changement de sortie", game.sound.Playing && game.sound.Played == heard + 1 && game.sound.Whole);

            // Vitrine : tout au maximum.
            yield return Press("page", "page", "reglages"); yield return Wait(.4); yield return Press("toggle", "key", "showcase"); yield return Wait(.5); Check("vitrine", G().showcase); yield return Shot("24-reglages-vitrine"); yield return Press("close"); yield return Wait(1.5); yield return Shot("25-max");
            rig.Focus(-4, 4, 26); yield return Wait(1.5); yield return Shot("26-max-large"); log.AppendLine($"tout au maximum : {game.Load3D.calls} appels, {game.Load3D.triangles} triangles");
            yield return Measure("fluidité, tout au maximum", 3); Check("fluidité, tout au maximum", fps > 50, $"{fps:0} images/s, pire image {hitch * 1000:0} ms");
            { var q = G().state; long old = q.boostThrough; q.boostThrough = G().Tick + 30 * 1799; yield return Wait(.5); yield return Shot("26a-gains-actifs"); q.boostThrough = old; yield return Wait(.4); } Dials("au maximum, vue large"); yield return Poses("au maximum", false);
            { var t = Node.Parse("<button key='reduced'/>")[0]; game.Act("toggle", t); yield return Wait(.6); Check("mouvements réduits activés", game.settings.reduced); yield return Poses("au maximum", true); game.Act("toggle", t); yield return Wait(.4); Check("mouvements réduits rétablis", !game.settings.reduced); }
            rig.Focus(-16, -12, 12); yield return Wait(1.5); yield return Shot("26b-max-accueil"); Dials("au maximum, devant l'accueil"); Named("lieu", "au maximum");
            // La remise des clés, de près : portière ouverte pour le bon client, refermée avant le départ.
            {
                rig.Focus(-7.4, -15.2, 6); yield return Wait(1.2); double end = Time.realtimeSinceStartupAsDouble + 60, wide = 0, last = 1, far = 0; long whose = 0; int seen = 0, bad = 0, shots = 0; var hand = new Dictionary<long, double>();
                while (Time.realtimeSinceStartupAsDouble < end && seen < 8)
                {
                    yield return null; var c1 = G().state.cars.FirstOrDefault(q => q.phase == CarPhase.Hand);
                    if (c1 == null || c1.id != whose) { if (whose != 0 && hand.ContainsKey(whose)) { seen++; if (wide < .9 || last > .1 || hand[whose] > 1.3) bad++; far = Math.Max(far, hand[whose]); } whose = c1?.id ?? 0; wide = 0; last = 1; if (c1 == null) continue; }
                    wide = Math.Max(wide, game.world.Ajar); last = game.world.Ajar; var v = G().state.clients.FirstOrDefault(q => q.id == c1.buyer && q.phase == ClientPhase.Board); if (v != null) { var p = G().PlaceCar(c1, 1); var q = G().PlaceClient(v, 1); hand[whose] = Math.Sqrt((q.x - p.x) * (q.x - p.x) + (q.z - p.z) * (q.z - p.z)); }
                    if (shots < 3 && last > .9 && shots <= seen) { shots++; game.frozen = true; yield return Shot("26c-remise-ouverte-" + shots); game.frozen = false; }               // figée : l'image montre bien la portière mesurée
                }
                Check("remise : portière ouverte pour son client, refermée avant le départ", seen >= 3 && bad == 0, $"{seen} remises suivies, {bad} fautive(s), client au plus à {far:0.00} m de sa voiture en montant");
            }
            rig.Focus(-4, 4, 60); yield return Wait(1.6); yield return Shot("26f-max-plus-large");
            rig.Focus(-62, 16, 19); yield return Wait(1.3); yield return Shot("27-max-circuit");
            for (int i = 0; i < G().n; i++) { yield return Press("page", "page", "usine"); yield return Wait(.4); if (i == 0) yield return Shot("28-max-usine"); yield return Press("open", "index", i.ToString()); yield return Wait(.9); Check("fiche " + G().site.facilities[i].label, hud.page?.index == i); Framed("au maximum"); Cases(G().site.facilities[i].label); yield return Shot("29-max-fiche-" + i); yield return Press("close"); yield return Wait(.4); }
            yield return Press("page", "page", "usine"); yield return Wait(.4); yield return Press("open", "index", Layout.PARC.ToString()); yield return Wait(.9); Framed("au maximum"); yield return Shot("29-max-parc"); yield return Press("close"); yield return Wait(.4);
            yield return Press("page", "page", "carnet"); yield return Wait(.5); yield return Shot("30-max-carnet"); yield return Press("close"); yield return Wait(.4);

            // Texte agrandi.
            yield return Press("page", "page", "reglages"); yield return Wait(.4); yield return Press("toggle", "key", "large"); yield return Wait(.5); Check("texte agrandi", game.settings.large); yield return Shot("31-texte-agrandi"); yield return Press("close"); yield return Wait(.4); yield return Shot("31b-texte-agrandi-carte"); { var q = G().state; long old = q.boostThrough; q.boostThrough = G().Tick + 30 * 1799; yield return Wait(.5); yield return Shot("31e-texte-agrandi-gains-actifs"); q.boostThrough = old; yield return Wait(.4); } foreach (var (page, n) in new[] { ("carnet", "c"), ("usine", "d") }) { yield return Press("page", "page", page); yield return Wait(.5); yield return Shot("31" + n + "-texte-agrandi-" + page); yield return Press("close"); yield return Wait(.4); } yield return Press("page", "page", "usine"); yield return Wait(.4); yield return Press("open", "index", "9"); yield return Wait(.9); Cases("en texte agrandi"); yield return Shot("32-texte-agrandi-fiche"); yield return Press("close"); yield return Wait(.4);
            yield return Press("page", "page", "reglages"); yield return Wait(.4); yield return Press("toggle", "key", "large"); yield return Press("toggle", "key", "showcase"); yield return Wait(.4); Check("fin de vitrine : ma partie revient", !G().showcase && G().state.name == "Usine d'essai"); yield return Press("close"); yield return Wait(.4);

            // Fenêtres large et basse.
            int k = (int)Math.Round(Screen.width / rig.width);
            Screen.SetResolution(1280 * k, 800 * k, FullScreenMode.Windowed); yield return Wait(1.5); yield return Press("page", "page", "usine"); yield return Wait(.8); yield return Shot("33-large"); log.AppendLine($"fenêtre large {Screen.width} × {Screen.height}"); yield return Press("close");
            Screen.SetResolution(900 * k, 500 * k, FullScreenMode.Windowed); yield return Wait(1.5); yield return Press("page", "page", "usine"); yield return Wait(.8); yield return Shot("34-basse"); yield return Press("close");
            Screen.SetResolution(486 * k, 864 * k, FullScreenMode.Windowed); yield return Wait(.6);                // Unity retient la dernière taille
        }
    }
}
