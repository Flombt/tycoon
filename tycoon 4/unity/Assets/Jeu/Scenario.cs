// Option « -capture dossier » : joue un scénario court avec une sauvegarde jetable, par de vraies entrées simulées (clavier, souris),
// enregistre les images, les contrôles et les erreurs, puis se ferme tout seul. « -suite reprise » et « -suite retour » : relances après fermeture.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;
using K = UnityEngine.InputSystem.Key;

namespace Thock
{
    public sealed partial class Main
    {
        int beat; static readonly List<string> journal = new List<string>(); int failures; Vector2 mouse;
        void Note(string s) { journal.Add(s); File.WriteAllLines(Path.Combine(capture, "journal.txt"), journal); }
        void Check(string name, bool ok, string more = "") { if (!ok) failures++; Note((ok ? "ok     " : "ÉCHEC  ") + name + (more == "" ? "" : " : " + more)); }
        void StartScenario()
        {
            Directory.CreateDirectory(capture); journal.Clear(); Application.logMessageReceived += (m, s, t) => { if (t != LogType.Log) { journal.Add(t + " : " + m + "\n" + s); if (t != LogType.Warning) failures++; } };
            if (Arg("-suite") == "lent") Sound.Slow = n => { if (n == "kit 0" || n == "achat") System.Threading.Thread.Sleep(2000); }; InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; string suite = Arg("-suite"); StartCoroutine(Guard(suite == "reprise" ? Resume() : suite == "retour" ? Away() : suite == "images" ? Images() : suite == "ajouts" ? Added() : suite == "generations" ? Again() : suite == "gel" ? Freeze() : suite == "retours" ? Returns() : suite == "lent" ? SlowSounds() : suite == "ancienne" ? Old() : suite == "corrections" ? Fixed() : suite == "neuf" ? New() : suite == "textes" ? Texts() : Play()));
        }
        // Une erreur ou un blocage ferme toujours le jeu : jamais de fenêtre laissée ouverte.
        IEnumerator Guard(IEnumerator play)
        {
            // un jeu figé ne passe plus ici : un fil à part le ferme
            new System.Threading.Thread(() =>
            {
                string suite = Arg("-suite"); int soon = suite == "gel" || suite == "retours" ? 300 : 3000, left = 4, seen = -1; bool told = false; var still = System.Diagnostics.Stopwatch.StartNew(); string file = Path.Combine(capture, "journal.txt");
                while (true)
                {
                    System.Threading.Thread.Sleep(soon / 12); int f = System.Threading.Volatile.Read(ref beat); if (f != seen) { seen = f; told = false; still.Restart(); continue; }
                    if (still.ElapsedMilliseconds > soon && !told && left-- > 0)
                    {
                        told = true; string lap = "aucune image depuis " + soon + " ms, à " + DateTime.Now.ToString("HH:mm:ss.fff") + ", étape " + stage + " de l’image " + f; File.AppendAllText(Path.Combine(capture, "arrets.txt"), lap + "\n");
                        try { var p = System.Diagnostics.Process.GetCurrentProcess(); System.Diagnostics.Process.Start("/usr/bin/sample", p.Id + " " + (soon < 3000 ? "1" : "2") + " -mayDie -file \"" + Path.Combine(capture, left == 3 ? "fige.txt" : "fige-" + (4 - left) + ".txt") + "\""); } catch (Exception) { }   // où en est chaque fil
                    }
                    if (still.ElapsedMilliseconds > 20000) { File.AppendAllText(file, "ÉCHEC  jeu figé depuis 20 s, étape " + stage + "\n"); System.Diagnostics.Process.GetCurrentProcess().Kill(); }
                }
            }) { IsBackground = true }.Start();
            yield return null; var stack = new Stack<IEnumerator>(); stack.Push(play); float end = Time.realtimeSinceStartup + Limit + 30;
            while (stack.Count > 0)
            {
                bool more; try { more = stack.Peek().MoveNext(); } catch (Exception e) { failures++; Note("ÉCHEC  le scénario s’est arrêté : " + e); Finish(); yield break; }
                if (Time.realtimeSinceStartup > end) { failures++; Note("ÉCHEC  scénario trop long"); Finish(); yield break; }
                if (!more) { stack.Pop(); continue; } if (stack.Peek().Current is IEnumerator inner && !(inner is CustomYieldInstruction)) stack.Push(inner); else yield return stack.Peek().Current;
            }
        }
        static float Limit => float.TryParse(Arg("-duree"), out float s) ? s : 85;
        // Battement donné à chaque image : le fil de surveillance sait si le jeu avance, et l'essai connaît la plus longue image.
        double gap; volatile int stage; readonly System.Diagnostics.Stopwatch pulse = System.Diagnostics.Stopwatch.StartNew();
        void Beat() { beat++; gap = Math.Max(gap, pulse.Elapsed.TotalMilliseconds); pulse.Restart(); }
        static WaitForSecondsRealtime Wait(float s) => new WaitForSecondsRealtime(s);
        IEnumerator Shot(string name) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(capture, name + ".png"), t.EncodeToPNG()); Destroy(t); yield return null; }
        void Finish() { if (straight > 0) Note("       " + straight + " appuis envoyés droit à l’interface, fenêtre sans focus"); Note("écran " + Screen.width + "x" + Screen.height + ", échelle " + scale + ", définition " + quality + ", " + SystemInfo.graphicsDeviceName); Note(failures == 0 ? "RÉSULTAT : tout est bon" : "RÉSULTAT : " + failures + " échec(s)"); Application.Quit(failures == 0 ? 0 : 1); }

        // --- entrées simulées, par le même chemin que les vraies ---
        readonly HashSet<K> down = new HashSet<K>();
        void Keys(K k, bool on) { if (on) down.Add(k); else down.Remove(k); InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(down.ToArray())); }
        K KeyFor(char letter) { foreach (var k in Keyboard.current.allKeys) if (k != null && CODES.ContainsKey(k.keyCode) && LetterOf(k) == letter) return k.keyCode; return K.None; }
        IEnumerator Hit(K k) { Keys(k, true); yield return Wait(0.04f); Keys(k, false); yield return Wait(0.03f); }
        // Unity ignore la souris d'une fenêtre sans focus. L'essai ne prend pas le focus à la personne : sans lui, les mêmes gestes vont droit à l'interface.
        bool direct, pressed; int straight; Vector2 lastCss;
        void Pointer(Vector2 css, bool press, Vector2 scroll = default)
        {
            var at = new Vector2(css.x * scale, Screen.height - css.y * scale); if (!pressed && !press) direct = !Application.isFocused;
            if (direct)
            {
                var tree = hud.root.panel.visualTree; Event E(EventType t) => new Event { type = t, mousePosition = css, delta = css - lastCss, button = 0, clickCount = 1 };
                if (scroll != default) { var w = E(EventType.ScrollWheel); w.delta = -3 * scroll; using (var e = WheelEvent.GetPooled(w)) tree.SendEvent(e); }
                else if (press && !pressed) { straight++; using (var e = PointerDownEvent.GetPooled(E(EventType.MouseDown))) tree.SendEvent(e); }
                else if (!press && pressed) using (var e = PointerUpEvent.GetPooled(E(EventType.MouseUp))) tree.SendEvent(e);
                else using (var e = PointerMoveEvent.GetPooled(E(press ? EventType.MouseDrag : EventType.MouseMove))) tree.SendEvent(e);
            }
            else { var s = new MouseState { position = at, delta = at - mouse, scroll = scroll }; if (press) s = s.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left); InputSystem.QueueStateEvent(Hand, s); }
            mouse = at; lastCss = css; pressed = press;
        }
        Mouse hand; Mouse Hand { get { if (hand == null) { if (Mouse.current != null) InputSystem.DisableDevice(Mouse.current); hand = InputSystem.AddDevice<Mouse>("Essai"); } return hand; } }   // la vraie souris ne doit pas troubler l’essai
        IEnumerator Click(Vector2 at, float hold = 0.06f) { Pointer(at, false); yield return null; yield return null; Pointer(at, true); yield return Wait(hold); Pointer(at, false); yield return null; yield return null; }
        IEnumerator Click(VisualElement e, float hold = 0.06f) { yield return Click(e.worldBound.center, hold); }
        VisualElement Tab(string id) => hud.Button(id);
        IEnumerator Go(string id) { for (int i = 0; i < 3 && !(hud.open && hud.tab == id); i++) { yield return Click(Tab(id)); yield return Wait(0.1f); } }   // recommence si une autre fenêtre a pris le focus pendant l'appui

        IEnumerator Play()
        {
            var kb = Keyboard.current ?? InputSystem.AddDevice<Keyboard>(); LearnLayout();
            yield return Wait(1.3f); yield return Shot("1-accueil");
            // une partie neuve commence vide, le premier boîtier est posé à 2,8 s : on regarde jusqu'à sa vente
            double moved = 0, last = 0; int id = -1; for (float t = 0; t < 4.2f; t += Time.unscaledDeltaTime) { if (session.items.Count > 0) { var i0 = session.items[0]; if (i0.id == id) moved += i0.s - last; id = i0.id; last = i0.s; } yield return null; }
            Check("l’usine tourne dès l’écran titre, sans son ni frappe", moved > 1 && !started && audio.played == 0 && strikes == 0, "le premier clavier avance de " + moved.ToString("0.0")); Check("disposition du clavier lue", KeyFor('A') != K.None, "A=" + KeyFor('A') + " Q=" + KeyFor('Q') + " M=" + KeyFor('M') + " " + kb.keyboardLayout);
            // un mot entier au clavier physique
            string w = session.Word; int before = strikes; foreach (char c in w) { yield return Hit(KeyFor(c)); }
            Check("la première touche lance la partie", started); Check("un mot tapé au clavier est compté", session.state.stats.words == 1, w); Check("chaque frappe compte une fois", strikes - before == w.Length, (strikes - before).ToString()); Check("les sons partent", audio.played >= w.Length, audio.played + " sons");
            yield return Wait(0.25f); yield return Shot("2-mot");
            before = strikes; Keys(K.F, true); Keys(K.G, true); Keys(K.F, false); Keys(K.G, false); yield return Wait(0.1f); Check("deux touches dans la même image : deux frappes", strikes - before == 2, (strikes - before).ToString()); Check("toutes les touches sont relâchées", held.Count == 0 && deck.keys.All(k => !k.held));
            before = strikes; Keys(K.LeftMeta, true); Keys(K.S, true); Keys(K.S, false); Keys(K.LeftMeta, false); yield return Wait(0.1f); Check("Cmd+S n’est pas une frappe", strikes == before);
            // de vrais événements macOS : 14 = touche physique E, 15 = R
            var trace = new List<string>(); int f0 = Time.frameCount; void Follow(InputEventPtr e, InputDevice d) { if (d is Keyboard k && (e.IsA<StateEvent>() || e.IsA<DeltaStateEvent>())) trace.Add((Time.frameCount - f0) + ":" + e.type + "/E" + (k.eKey.ReadValueFromEvent(e, out float a) ? a : -1) + "R" + (k.rKey.ReadValueFromEvent(e, out float b) ? b : -1) + "/était E" + (k.eKey.isPressed ? 1 : 0) + "R" + (k.rKey.isPressed ? 1 : 0) + "/n°" + k.deviceId); } void Reset(InputDevice d, InputDeviceChange c) => trace.Add((Time.frameCount - f0) + ":" + d.name + " " + c);
            InputSystem.onEvent += Follow; InputSystem.onDeviceChange += Reset; before = strikes; trace.Add("active " + Native.Active + " ciblée " + Application.isFocused); Native.SendKey(14, true); Native.SendKey(15, true); yield return Wait(0.2f); int stuck = held.Count; trace.Add("relâche, heure à " + Native.Lag.ToString("0.0000") + " s près"); Native.SendKey(14, false); Native.SendKey(15, false); yield return Wait(0.25f); InputSystem.onEvent -= Follow; InputSystem.onDeviceChange -= Reset;
            Check("vraies frappes macOS", strikes - before == 2 && stuck == 2 && held.Count == 0, (strikes - before) + " frappes, " + stuck + " tenues, " + held.Count + " restantes"); foreach (var l in trace.Take(14)) Note("       " + l);
            float wheel = 0; int wheels = 0; void Listen(InputEventPtr e, InputDevice d) { if (d is Mouse m && m.scroll.y.ReadValueFromEvent(e, out float v) && v != 0) { wheel += v; wheels++; } } InputSystem.onEvent += Listen;
            foreach (uint unit in new uint[] { 0, 1 }) { double h0 = world.cam.height; wheel = 0; wheels = 0; for (int i = 0; i < 5; i++) { Native.SendWheel(unit == 0 ? 10 : 1, unit); yield return null; } yield return Wait(0.15f); Note("mesure  molette macOS 5 × " + (unit == 0 ? "10 pixels" : "1 cran") + " : " + wheels + " événements, somme " + wheel.ToString("0.00") + ", zoom × " + (world.cam.height / h0).ToString("0.000")); } InputSystem.onEvent -= Listen;
            { var mid = new Vector2(W * 0.5f, 300); world.auto = true; yield return Wait(0.8f); Pointer(mid, false); yield return null; yield return null; double h0 = world.cam.height; for (int i = 0; i < 5; i++) { Pointer(mid, false, new Vector2(0, 0.5f)); yield return null; } yield return Wait(1.5f); Check("50 pixels de trackpad zooment comme dans Chrome", Math.Abs(world.cam.height / h0 - Math.Exp(-0.2)) < 0.02, "× " + (world.cam.height / h0).ToString("0.000") + ", attendu × " + Math.Exp(-0.2).ToString("0.000")); world.auto = true; yield return Wait(0.8f); }
            // délai réel : événement macOS → frappe comptée → son écrit dans le tampon audio
            {
                double sum = 0, worst = 0; int n = 0; double ms = 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                for (int i = 0; i < 24; i++) { heard = 0; long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); Native.SendKey(2, true); float limit = Time.realtimeSinceStartup + 0.2f; while (heard == 0 && Time.realtimeSinceStartup < limit) yield return null; if (heard != 0) { double d = (heard - t0) * ms; sum += d; worst = Math.Max(worst, d); n++; } Native.SendKey(2, false); yield return Wait(0.03f + 0.0013f * i); }
                AudioSettings.GetDSPBufferSize(out int size, out int count); Check("délai entre la touche et le son", n == 24 && sum / n < 40, (sum / Math.Max(1, n)).ToString("0.0") + " ms en moyenne, " + worst.ToString("0.0") + " au pire sur " + n + " frappes ; tampon " + size + " × " + count + " à " + AudioSettings.outputSampleRate + " Hz");
            }
            // clavier à la souris
            before = strikes; var key = deck.Find(session.Word[session.state.typed]); var at = deck.cam.Project(new V3(key.x, 0.5, key.z)); int typed = session.state.typed; yield return Click(at); Check("clic sur une lettre du clavier", strikes - before == 1 && session.state.typed == typed + 1 % session.Word.Length);
            // achats
            session.state.coins = 5000; hud.Refresh(); yield return Wait(0.1f); int opened = session.Opened; double purse = session.state.coins; yield return Click(hud.next); yield return Wait(0.8f); Check("l’étiquette ouvre la fiche sans rien dépenser", hud.open && hud.tab == "usine" && session.Opened == opened && session.state.coins >= purse); yield return Shot("3-etiquette"); yield return Click(hud.spots["p:circuit+"]); Check("achat de la machine suivante", session.Opened == opened + 1); yield return Wait(0.4f); Check("la liste montre les huit machines", hud.stationRows.Count == 2 && hud.spots.ContainsKey("p:mousse+") && Site.STATIONS.Skip(3).All(x => hud.spots.ContainsKey("p:" + x.id + "?"))); hud.Close(); yield return Wait(0.2f); yield return Shot("3-achat");
            foreach (var t in new[] { "usine", "kits", "buts", "gen", "regl" }) { yield return Go(t); Check("fiche " + t, hud.open && hud.tab == t); yield return Wait(0.45f); yield return Shot("4-" + t); }
            yield return Go("usine"); yield return Wait(0.35f); int level = session.state.stations[0]; yield return Click(hud.spots["p:moule"]); Check("amélioration par appui bref", session.state.stations[0] == level + 1, "niveau " + session.state.stations[0]);
            level = session.state.stations[0]; yield return Click(hud.spots["p:moule"], 1.2f); Check("appui maintenu : achats répétés", session.state.stations[0] > level + 3, "niveau " + session.state.stations[0]); yield return Shot("5-achats");
            level = session.state.stations[0]; var b0 = hud.spots["p:moule"].worldBound.center; Pointer(b0, false); yield return null; Pointer(b0, true); yield return null; Pointer(b0 + new Vector2(0, 14), true); yield return null; Pointer(b0 + new Vector2(0, 14), false); yield return null; yield return null; Check("un glissement n’achète pas", session.state.stations[0] == level);
            yield return Click(hud.Close_); yield return Wait(0.35f); Check("la croix ferme la fiche", !hud.open);
            // glisser, zoomer, recentrer
            double cx = world.cam.x, cz = world.cam.z; var p0 = new Vector2(W * 0.5f, 130); Pointer(p0, false); yield return null; Pointer(p0, true); yield return null; for (int i = 1; i <= 8; i++) { Pointer(p0 + new Vector2(-12 * i, 5 * i), true); yield return null; } Pointer(p0 + new Vector2(-96, 40), false); yield return Wait(0.1f); Check("glisser déplace l’usine", Math.Abs(world.cam.x - cx) + Math.Abs(world.cam.z - cz) > 1, (world.cam.x - cx).ToString("0.0") + " ; " + (world.cam.z - cz).ToString("0.0"));
            double height = world.cam.height; for (int i = 0; i < 6; i++) { Pointer(p0, false, new Vector2(0, 1)); yield return null; } Pointer(p0, false); yield return Wait(0.6f); Check("molette vers le haut : zoom avant", world.cam.height < height * 0.95, height.ToString("0.0") + " → " + world.cam.height.ToString("0.0") + ", delta " + wheelSeen); yield return Shot("6-zoom"); yield return Click(hud.Center); yield return Wait(0.2f); Check("recentrer", world.auto);
            // confirmation, Échap et Entrée
            yield return Go("regl"); yield return Wait(0.4f); Confirm("Effacer cette partie ?", "Machines, kits, joyaux et objectifs seront perdus. Les réglages restent.", "Effacer", () => session.state.gems = 12345); yield return Wait(0.4f); yield return Shot("7-question"); before = strikes; yield return Hit(K.F); Check("une fenêtre bloque les frappes", strikes == before); yield return Hit(K.Enter); Check("Entrée annule la question", !hud.Blocked && session.state.gems != 12345);
            hud.Close(); yield return Wait(0.3f);
            // frénésie
            session.state.charge = 100; yield return Wait(0.15f); yield return Shot("8-jauge"); yield return Hit(K.Enter); Check("Entrée lance la frénésie", session.frenzy > 0); yield return Wait(0.5f); yield return Shot("8-frenesie");
            // drone et clavier doré
            session.droneLeft = 20; yield return Wait(1.8f); yield return Shot("9-drone"); double coins = session.state.coins; yield return Click(hud.drone); yield return Wait(0.1f); Check("le drone s’ouvre", session.state.stats.drones == 1, "+" + Num.Coins(session.state.coins - coins));
            session.frenzy = 0; world.auto = true; yield return Wait(0.8f); Item it = null; for (int i = 0; i < 60 && it == null; i++) { yield return Wait(0.1f); it = session.items.FirstOrDefault(x => x.s > 1 && x.s < session.exit - 4); } Check("un clavier est sur le tapis", it != null); if (it != null) { it.gold = true; yield return Wait(0.05f); yield return Click(world.cam.Project(world.On(it.hall, it.view, 1.3)), 0.02f); Check("un clavier doré s’attrape", session.state.stats.gold == 1); yield return Shot("9-dore"); }
            // coffret
            session.state.gems = 40; yield return Go("kits"); yield return Wait(0.4f); yield return Click(hud.spots["p:ouvrir"]); yield return Wait(0.5f); yield return Shot("10-coffret-tourne"); yield return Wait(1.4f); yield return Shot("10-coffret"); Check("coffret ouvert", session.state.stats.crates == 1 && session.state.gems == 30); yield return Click(hud.spots["equiper"]); yield return Wait(0.6f); Check("kit équipé", !hud.Blocked); yield return Shot("10-kit");
            // réglages
            yield return Go("regl"); yield return Wait(0.4f); var r = hud.spots["p:Musique"].worldBound; yield return Click(new Vector2(r.xMin + 8 + (r.width - 16) * 0.8f, r.center.y)); Check("curseur de musique", prefs.music == 80, prefs.music + " %");
            yield return Click(hud.spots["p:Texte agrandi"]); yield return Wait(0.3f); Check("texte agrandi", prefs.large); yield return Shot("11-grand"); yield return Go("usine"); yield return Wait(0.3f); yield return Shot("11-grand-usine"); yield return Go("regl"); yield return Wait(0.3f); yield return Click(hud.spots["p:Texte agrandi"]); yield return Wait(0.2f); Check("texte normal", !prefs.large);
            // défiler à la molette
            Pointer(new Vector2(W * 0.4f, H * 0.6f), false); yield return null; for (int i = 0; i < 3; i++) { Pointer(new Vector2(W * 0.4f, H * 0.6f), false, new Vector2(0, -1)); yield return null; } yield return Wait(0.2f); Check("60 pixels de trackpad défilent de 60", Math.Abs(hud.body.scrollOffset.y - 60) < 3, hud.body.scrollOffset.y.ToString("0.0")); for (int i = 0; i < 10; i++) { Pointer(new Vector2(W * 0.4f, H * 0.6f), false, new Vector2(0, -1)); yield return null; } yield return Wait(0.2f); Check("la molette fait défiler la fiche", hud.body.scrollOffset.y > 50, hud.body.scrollOffset.y.ToString("0")); yield return Shot("11-bas");
            yield return Click(hud.spots["p:Sauvegarde"]); Check("bouton Enregistrer", File.Exists(Path.Combine(folder, "")) || Directory.GetFiles(folder).Length > 0);
            // profils séparés
            coins = session.state.coins; SwitchMode("essai"); yield return Wait(0.2f); Check("profil d’essai séparé", session.unlimited && session.state.coins < coins); SwitchMode("max"); hud.Close(); yield return Wait(1.5f); yield return Shot("12-max"); yield return Perf(); int files = Directory.GetFiles(folder).Length; Save(); Check("la vitrine n’est jamais enregistrée", Directory.GetFiles(folder).Length == files); SwitchMode("partie"); Check("retour à la partie", !session.unlimited && session.Opened == 2);
            hud.Close(); session.state.gems = 77; File.WriteAllText(Path.Combine(capture, "etat.txt"), session.state.gems + " " + session.state.stations[0] + " " + session.Opened + " " + session.state.kit + " " + session.state.stats.keys); yield return Wait(0.2f); Finish();
        }
        IEnumerator Resume()
        {
            yield return Wait(0.6f); StartTap(); yield return Wait(0.6f); var want = File.ReadAllText(Path.Combine(capture, "etat.txt")).Split(' '); var s = session.state; string got = s.gems + " " + s.stations[0] + " " + session.Opened + " " + s.kit + " " + (s.stats.keys - 1); Check("quitter puis reprendre retrouve la partie", got == string.Join(" ", want), got); Check("les réglages sont gardés", prefs.music == 80); yield return Shot("13-reprise");
            var other = new RevisionStore(box, "partie"); other.Load(Session.Open); other.Save(session.Serialize()); Save(); yield return Wait(0.4f); Check("partie ouverte ailleurs", foreign && hud.Blocked); yield return Shot("13-ailleurs"); s.seen = Now - 95 * 60000; other.Save(session.Serialize()); Finish();
        }
        IEnumerator Away()
        {
            yield return Wait(0.6f); double c = session.state.coins; StartTap(); yield return Wait(0.8f); Check("retour d’absence", hud.Blocked && hud.spots.ContainsKey("ok"), "+" + Num.Coins(session.state.coins - c)); yield return Shot("14-retour"); yield return Click(hud.spots["ok"]); yield return Wait(0.1f); Check("Reprendre ferme la fenêtre", !hud.Blocked); Finish();
        }
        // Nouveautés de la version Unity : premier geste, touche Tab, pincement, pause, sortie audio, génération
        // Blocage vu une seule fois, juste après « Lancer la génération » : la même suite de gestes, répétée jusqu'à 85 s
        IEnumerator Again()
        {
            yield return Wait(1.3f); StartTap(); yield return Wait(0.8f);
            foreach (int rate in new[] { 44100, 48000 }) { var set = AudioSettings.GetConfiguration(); set.sampleRate = rate; AudioSettings.Reset(set); yield return Wait(0.6f); }
            Native.HideApp(true); yield return Wait(1); Native.HideApp(false); yield return Wait(1); int n = 0, done = 0; float stop = Time.realtimeSinceStartup + 80;
            while (Time.realtimeSinceStartup < stop)
            {
                var st = session.state; for (int i = 0; i < 8; i++) st.stations[i] = 30; st.cadence = 9; st.model = 3; st.halls = 2; st.coins = 9e9; st.run = 4.4e13; int g = st.generation; world.auto = true; hud.Build(); yield return Wait(0.12f);
                hud.Show("gen"); yield return Wait(0.45f); /* la fiche a fini de glisser : le bouton visé ne bouge plus */ if (n % 8 == 0) yield return Shot("generation"); var go = hud.spots["p:generation"]; go.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(go); yield return null; yield return Click(go); yield return Wait(0.1f); bool asked = hud.Blocked && hud.spots.ContainsKey("oui"); string at = go.worldBound.ToString("0"); if (asked) yield return Click(hud.spots["oui"]); yield return Wait(0.25f); n++; if (session.state.generation == g + 1) done++; else Note("       n° " + n + " manquée : question " + (asked ? "posée" : "absente") + ", fenêtre " + (hud.Blocked ? "ouverte" : "fermée") + ", fiche " + (hud.open ? hud.tab : "fermée") + ", bouton " + at + ", image " + Time.unscaledDeltaTime.ToString("0.000") + " s, focus " + Application.isFocused + ", cachée " + hidden);
            }
            Check("nouvelles générations d’affilée", n > 40 && done == n, done + " sur " + n); Finish();
        }
        // Le gel du 31 décembre à 14 h 24, rejoué dans l'ordre : sortie audio changée trois fois, fenêtre réduite, application masquée puis
        // réaffichée, question photographiée, nouvelle génération 1 à 6 s après le retour. Répété jusqu'à « -duree » secondes.
        IEnumerator Freeze()
        {
            float stop = Time.realtimeSinceStartup + Limit; int n = 0, done = 0, seen = 0; double worst = 0; yield return Wait(1.3f); Native.Front(); StartTap(); yield return Wait(0.5f);
            while (Time.realtimeSinceStartup < stop)
            {
                var st = session.state; for (int i = 0; i < 8; i++) st.stations[i] = 30; st.cadence = 9; st.model = 3; st.halls = 2; st.coins = 9e9; st.run = 4.4e13; int g = st.generation; world.auto = true; hud.Build();
                foreach (int rate in new[] { 44100, 48000 }) { var set = AudioSettings.GetConfiguration(); set.sampleRate = rate; AudioSettings.Reset(set); yield return Wait(0.3f); Strike("KeyF"); yield return Wait(0.1f); Lift(deck.map["KeyF"]); }
                audioRate = 44100; OnAudio(true); yield return Wait(0.2f); Strike("KeyG"); yield return Wait(0.1f); Lift(deck.map["KeyG"]); watch = true; float limit;
                for (int way = n % 2; way < 2; way++)
                {
                    if (way == 0) Native.Minimize(true); else Native.HideApp(true); limit = Time.realtimeSinceStartup + 3; while (!hidden && Time.realtimeSinceStartup < limit) yield return null; yield return Wait(0.3f + (float)dice.NextDouble() * 1.5f);
                    if (way == 0) Native.Minimize(false); else Native.HideApp(false); Native.Front(); limit = Time.realtimeSinceStartup + 3; while (hidden && Time.realtimeSinceStartup < limit) yield return null;
                }
                watch = false; hidden = false; suspended = false; if (hud.Blocked) hud.CloseModal(); float after = 1 + (float)dice.NextDouble() * 5, back = Time.realtimeSinceStartup; yield return Wait(Math.Max(0, after - 0.95f)); bool shown = !Native.Hidden; if (shown) seen++;
                hud.Show("gen"); yield return Wait(0.45f); var go = hud.spots["p:generation"]; go.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(go); yield return null; yield return Click(go); yield return Wait(0.2f); bool asked = hud.Blocked && hud.spots.ContainsKey("oui"); yield return Shot("question"); yield return null;
                gap = 0; after = Time.realtimeSinceStartup - back; if (asked) yield return Click(hud.spots["oui"]); yield return Wait(1.2f); n++; if (session.state.generation == g + 1) done++; worst = Math.Max(worst, gap); var c = System.Diagnostics.Stopwatch.StartNew(); Save(); double save = c.Elapsed.TotalMilliseconds;
                Note("mesure  n° " + n + " : " + after.ToString("0.0") + " s après le retour, fenêtre " + (shown ? "visible" : "couverte") + ", plus longue image " + gap.ToString("0") + " ms, enregistrement " + save.ToString("0") + " ms");
            }
            Note("mesure  " + n + " passages dont " + seen + " fenêtre visible ; plus longue image " + worst.ToString("0") + " ms"); yield return Rhythm(); Check("nouvelles générations après un retour", n > 2 && done == n, done + " sur " + n); Finish();
        }
        // Fenêtre cachée puis revue le plus souvent possible : c'est là qu'Unity peut rester bloqué à attendre l'écran.
        IEnumerator Returns()
        {
            float stop = Time.realtimeSinceStartup + Limit; int n = 0, back = 0; yield return Wait(1.3f); Native.Front(); StartTap(); yield return Wait(0.5f); watch = true; gap = 0;
            while (Time.realtimeSinceStartup < stop)
            {
                int way = n % 25 == 24 ? 2 : n % 2; float off = (float)dice.NextDouble() * 0.5f, on = 0.05f + (float)dice.NextDouble() * 0.5f;
                if (way == 0) Native.HideApp(true); else if (way == 1) Native.Peek(false); else Native.Minimize(true); yield return Wait(way == 2 ? 1 : off);
                if (way == 0) Native.HideApp(false); else if (way == 1) Native.Peek(true); else Native.Minimize(false); yield return Wait(way == 2 ? 1 : on); n++; if (!Native.Hidden) back++; if (hud.Blocked) hud.CloseModal();
            }
            Note("mesure  " + n + " passages dont " + back + " fenêtre visible ; plus longue image " + gap.ToString("0") + " ms"); watch = false; hidden = false; suspended = false; Native.Front(); yield return Wait(1); yield return Rhythm(); Check("la fenêtre revient sans blocage", n > 20); Finish();
        }
        // Deux sons calculés exprès en 2 s chacun, comme sur un Mac très chargé : le jeu ne doit pas les attendre.
        IEnumerator SlowSounds()
        {
            yield return Wait(0.4f); gap = 0; StartTap(); yield return null; yield return null; Check("une touche n’attend pas un son en cours de calcul", gap < 250, "image de " + gap.ToString("0") + " ms");
            while (Time.realtimeSinceStartup < 2.9f) yield return null; gap = 0; audio.Play("achat"); yield return null; yield return null; Check("un achat n’attend pas un son en cours de calcul", gap < 250, "image de " + gap.ToString("0") + " ms");
            yield return Wait(3); heard = 0; int p = audio.played; Strike("KeyF"); yield return Wait(0.2f); Lift(deck.map["KeyF"]); Check("les sons calculés en retard sont joués ensuite", heard != 0 && audio.played >= p + 2); Finish();
        }
        IEnumerator Added()
        {
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>(); LearnLayout(); yield return Wait(1.3f); StartTap(); yield return Wait(0.05f); yield return Click(hud.guide); yield return null; Check("un appui pendant que le titre s’efface n’est pas perdu", hud.open && hud.tab == "usine", "voile à " + hud.start.resolvedStyle.opacity.ToString("0.00")); hud.Close(); yield return Wait(0.7f); bool Shown(VisualElement e) => e.resolvedStyle.display != DisplayStyle.None && e.resolvedStyle.visibility == UnityEngine.UIElements.Visibility.Visible && e.worldBound.width > 0;
            Check("un repère montre le premier achat", Shown(hud.guide) && session.state.coins >= 25); yield return Shot("1-repere"); double c = session.state.coins; yield return Click(hud.guide); yield return Wait(0.6f); Check("le repère ouvre la fiche sans rien dépenser", hud.open && hud.tab == "usine" && session.state.stations[0] == 1 && session.state.coins >= c); yield return Shot("1-repere-fiche");
            yield return Click(hud.spots["p:moule"]); Check("le premier achat passe", session.state.stations[0] == 2); hud.Close(); yield return Wait(0.5f); Check("le repère disparaît ensuite", !Shown(hud.guide));
            // Tab
            int before = strikes; yield return Hit(K.Tab); Check("Tab désigne un bouton", hud.Pointed != null && strikes == before); for (int i = 0; i < 20 && hud.Pointed != Tab("regl"); i++) yield return Hit(K.Tab); Check("Tab parcourt jusqu’aux onglets", hud.Pointed == Tab("regl")); yield return Shot("2-tab"); yield return Hit(K.Enter); yield return Wait(0.5f); Check("Entrée appuie sur le bouton désigné", hud.open && hud.tab == "regl" && strikes == before);
            Keys(K.LeftShift, true); for (int i = 0; i < 30 && hud.Pointed != hud.spots["p:Musique"]; i++) { Keys(K.Tab, true); yield return Wait(0.03f); Keys(K.Tab, false); yield return Wait(0.03f); } Keys(K.LeftShift, false); yield return Wait(0.05f); Check("Maj + Tab revient en arrière", hud.Pointed == hud.spots["p:Musique"]); double music = prefs.music; yield return Hit(K.RightArrow); Check("les flèches règlent un curseur", prefs.music == music + 5, prefs.music + " %"); yield return Shot("2-tab-curseur");
            hud.Close(); yield return Wait(0.4f); before = strikes; yield return Hit(K.F); Check("une lettre rend la main au jeu", hud.Pointed == null && strikes == before + 1); session.state.charge = 100; yield return Hit(K.Enter); Check("Entrée lance de nouveau la frénésie", session.frenzy > 0); session.frenzy = 0;
            Confirm("Effacer cette partie ?", "Essai", "Effacer", () => session.state.gems = 555); yield return Wait(0.3f); yield return Hit(K.Tab); Check("Tab reste dans la fenêtre ouverte", hud.Pointed == hud.spots["non"]); yield return Hit(K.Tab); yield return Hit(K.Enter); yield return Wait(0.1f); Check("Tab puis Entrée confirment", !hud.Blocked && session.state.gems == 555 && hud.Pointed == null);
            // pincement, par de vrais événements de geste
            yield return Wait(1); double h0 = world.cam.height; int p0 = Native.pinches; long kind = Native.SendPinch(0, 1); for (int i = 0; i < 5; i++) { Native.SendPinch(0.06, 2); yield return null; } Native.SendPinch(0, 4); yield return Wait(1.6f); Check("pincer zoome", Math.Abs(world.cam.height / h0 - Math.Exp(-0.3)) < 0.03, "× " + (world.cam.height / h0).ToString("0.000") + ", attendu × " + Math.Exp(-0.3).ToString("0.000") + ", " + (Native.pinches - p0) + " événements de type " + kind); world.auto = true;
            // casque branché : la sortie change de fréquence, puis revient
            foreach (int rate in new[] { 44100, 48000 }) { var set = AudioSettings.GetConfiguration(); set.sampleRate = rate; bool done = AudioSettings.Reset(set); yield return Wait(1.5f); heard = 0; Strike("KeyF"); yield return Wait(0.2f); Lift(deck.map["KeyF"]); Check("le son repart après un changement de sortie", done && heard != 0 && audioRate == AudioSettings.outputSampleRate, "demandé " + rate + ", obtenu " + audioRate + " Hz"); }
            { var old = audio; audioRate = 44100; OnAudio(true); yield return Wait(0.6f); heard = 0; Strike("KeyG"); yield return Wait(0.2f); Lift(deck.map["KeyG"]); AudioSettings.GetDSPBufferSize(out int size, out int count); Check("les sons sont recalculés pour une autre fréquence", audio != old && heard != 0 && audio.played > 0 && size == 256, "tampon " + size + " × " + count); }
            // fenêtre réduite, puis application masquée
            watch = true; for (int way = 0; way < 2; way++)
            {
                string name = way == 0 ? "fenêtre réduite" : "application masquée"; bool shown = !Native.Hidden; if (way == 0) Native.Minimize(true); else Native.HideApp(true); float limit = Time.realtimeSinceStartup + 5; while (!hidden && Time.realtimeSinceStartup < limit) yield return null;
                yield return Wait(0.3f); double run = session.state.run; double active = session.state.active; int files = Directory.GetFiles(folder).Length; yield return Wait(1.5f); if (shown) Check(name + " : le jeu et le son s’arrêtent", hidden && suspended && session.state.active == active && session.state.run == run); else { Note("non jugé  " + name + " : une autre fenêtre couvrait déjà le jeu"); if (!(hidden && suspended && session.state.active == active)) Check(name + " : jeu arrêté", false); } Check(name + " : partie enregistrée", files > 0);
                if (way == 0) Native.Minimize(false); else Native.HideApp(false); limit = Time.realtimeSinceStartup + 6; while (hidden && Time.realtimeSinceStartup < limit) yield return null; bool back = !hidden; if (!back) { Note("mesure  la fenêtre est restée couverte par une autre : reprise constatée sans surveillance"); watch = false; hidden = false; suspended = false; }
                active = session.state.active; yield return Wait(0.6f); Check(name + " : la partie reprend", session.state.active > active && !suspended, back ? "" : "fenêtre encore couverte"); watch = true;
            }
            watch = false;
            // tout ouvert, puis nouvelle génération par les boutons
            var st = session.state; for (int i = 0; i < 8; i++) st.stations[i] = 30; st.cadence = 9; st.model = 3; st.halls = 2; st.coins = 9e9; st.run = 1.2e13; world.auto = true; hud.Build(); yield return Wait(1.2f); Check("après la dernière machine, la génération est annoncée", Shown(hud.next)); yield return Shot("3-vers-generation"); st.run = 4.4e13; double plates = st.plates; int gems = (int)st.gems, words = (int)st.stats.words; yield return Wait(0.4f);
            yield return Click(hud.next); yield return Wait(0.6f); Check("l’étiquette mène à la fiche Génération", hud.open && hud.tab == "gen"); yield return Shot("3-generation-prete"); yield return Click(hud.spots["p:generation"]); yield return Wait(0.4f); Check("une question est posée avant", hud.Blocked && session.state.generation == 0); yield return Shot("3-generation-question"); yield return Click(hud.spots["oui"]); yield return Wait(1.5f); st = session.state;
            Check("nouvelle génération lancée", st.generation == 1 && st.plates > plates && st.stations.Sum() == 1 && st.halls == 1 && st.model == 0, st.plates + " plaques"); Check("joyaux, kits et statistiques gardés", st.gems == gems && st.stats.words == words && st.kits.Count > 0); yield return Shot("3-generation-2"); c = st.run; yield return Wait(4); Check("la nouvelle usine produit", st.run > c); Save(); var again = new RevisionStore(box, "partie").Load(Session.Open); Check("la génération est enregistrée", again.state.generation == 1 && again.state.plates == st.plates);
            // la fiche Génération n'a plus de vide quand on vient d'une fiche qui défile
            hud.Show("kits"); yield return Wait(0.5f); hud.Show("gen"); yield return Wait(0.5f); var para = hud.body.Q(null, "para"); float a = para.layout.height; hud.Close(); yield return Wait(0.4f); hud.Show("buts"); hud.Show("gen"); yield return Wait(0.5f); float b = hud.body.Q(null, "para").layout.height; Check("pas de vide dans la fiche Génération", Math.Abs(a - b) < 0.5f && a < (W < 400 ? 70 : 50), a.ToString("0.0") + " et " + b.ToString("0.0")); yield return Shot("3-fiche-gen"); Finish();
        }
        // Corrections du 31 décembre : chaque contrôle échouait dans la version du 30.
        static string Words(VisualElement e) { var b = new System.Text.StringBuilder(); void Read(VisualElement v) { if (v.resolvedStyle.display == DisplayStyle.None) return; if (v is UnityEngine.UIElements.TextElement t && t.text != "") b.Append(System.Text.RegularExpressions.Regex.Replace(t.text, "<[^>]*>|\u2060", "")).Append(' '); foreach (var c in v.Children()) Read(c); } Read(e); return b.ToString().Trim(); }
        static bool On(VisualElement e) { for (var p = e; p != null; p = p.parent) if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == UnityEngine.UIElements.Visibility.Hidden || p.resolvedStyle.opacity < 0.05f) return false; return e.worldBound.width > 1; }
        List<string> Clashes()
        {
            var list = new List<string>(); var others = new List<(string, Rect)>(); foreach (var (n, e) in new (string, VisualElement)[] { ("les joyaux", hud.gems), ("les pièces", hud.coins), ("la frénésie", hud.FrenzyButton), ("le bouton Recentrer", hud.Center) }) if (On(e)) others.Add((n, e.worldBound));
            if (world.focus == 0) others.Add(("la balance", ExitBox())); var word = hud.WordBox; if (On(word) && word.childCount > 0) { Rect p = word.ElementAt(0).worldBound, q = word.ElementAt(word.childCount - 1).worldBound; others.Add(("le mot", Rect.MinMaxRect(p.xMin, p.yMin, q.xMax, q.yMax))); }
            foreach (var (n, e) in new (string, VisualElement)[] { ("prochaine machine", hud.next), ("premier geste", hud.guide), ("drone", hud.drone) })
            {
                if (!On(e)) continue; var r = e.worldBound; if (r.xMin < -0.5f || r.yMin < -0.5f || r.xMax > viewWorld.w + 0.5 || r.yMax > viewWorld.h + 0.5) list.Add(n + " déborde");
                foreach (var (m, o) in others) if (Mathf.Min(r.xMax, o.xMax) - Mathf.Max(r.xMin, o.xMin) > 1 && Mathf.Min(r.yMax, o.yMax) - Mathf.Max(r.yMin, o.yMin) > 1) list.Add(n + " sur " + m); others.Add((n, r));
            }
            return list;
        }
        IEnumerator Fixed()
        {
            if (Keyboard.current == null) InputSystem.AddDevice<Keyboard>(); LearnLayout(); yield return null; int n0 = session.items.Count; double g0 = session.halls[0]; yield return Shot("0-premiere-image"); Check("première image : usine prête et vide", n0 == 0 && g0 < 0.3 && session.state.total == 0 && !started && audio.played == 0, n0 + " clavier, jauge à " + (g0 * 100).ToString("0") + " %");
            string ask = Arg("-screen-width"); if (ask != null && int.Parse(ask) >= 640) Check("la fenêtre garde la taille demandée", Screen.width == int.Parse(ask), ask + " pixels demandés, " + Screen.width + " obtenus, " + W + " × " + H + " points");
            yield return Wait(0.8f); StartTap(); yield return Wait(0.8f); yield return Shot("1-debut");
            // maintenir « Installer »
            session.state.coins = 1e6; hud.Show("usine"); hud.Reveal(hud.nextRow); yield return Wait(0.9f); var at = hud.spots["p:circuit+"].worldBound.center; Pointer(at, false); yield return null; yield return null; Pointer(at, true); yield return Wait(0.8f); int held1 = session.state.stations[1]; Pointer(at, false); yield return null; yield return null; int a1 = session.state.stations[1]; yield return Wait(1.2f);
            Check("maintenir « Installer » installe une seule machine", held1 == 1, "niveau " + held1); Check("rien ne s’achète après le relâchement", session.state.stations[1] == a1, "niveau " + a1 + " puis " + session.state.stations[1]);
            hud.Reveal(0); yield return Wait(0.6f); int l0 = session.state.stations[0]; at = hud.spots["p:moule"].worldBound.center; Pointer(at, false); yield return null; yield return null; Pointer(at, true); yield return Wait(0.7f); Confirm("Essai", "Une fenêtre s’ouvre pendant l’appui.", "Oui", () => { }); yield return null; a1 = session.state.stations[0]; yield return Wait(0.6f); Check("une fenêtre qui s’ouvre arrête l’achat maintenu", a1 > l0 && session.state.stations[0] == a1, "niveau " + a1 + " puis " + session.state.stations[0]); Pointer(at, false); hud.CloseModal(); yield return Shot("2-fiche");
            // l'usine reste visible au-dessus de la fiche
            if (!wide && !isShort) { world.auto = true; yield return Wait(1.2f); var f = world.Frame(); float top = hud.root.Q("sheet").worldBound.yMin; Check("l’usine reste visible au-dessus de la fiche", f.yMin >= hud.coins.worldBound.yMax - 1 && f.yMax <= top + 1, "de " + f.yMin.ToString("0") + " à " + f.yMax.ToString("0") + ", compteurs " + hud.coins.worldBound.yMax.ToString("0") + ", fiche " + top.ToString("0")); yield return Shot("2-fiche-usine"); }
            hud.Close(); yield return Wait(0.4f);
            // étiquettes, machine après machine, avec le drone
            var bad = new List<string>(); string missing = ""; for (int n = 1; n <= 8; n++)
            {
                for (int i = 0; i < 8; i++) session.state.stations[i] = i < n ? (n == 1 ? 1 : 5) : 0; session.state.coins = 30; session.exit = session.ExitTarget(); session.droneLeft = 30; world.drone = 1; world.auto = true; yield return Wait(0.9f); hud.Refresh(); yield return null; bad.AddRange(Clashes().Select(t => n + " : " + t)); if (!On(hud.next)) missing += n + " "; if (n == 1 && !On(hud.guide)) missing += "premier geste "; if (n == 8) { var w = Works(); var r = hud.next.worldBound; Check("l’annonce de la génération ne couvre aucune machine", On(hud.next) && !(r.xMin < w.xMax - 1 && r.xMax > w.xMin + 1 && r.yMin < w.yMax - 1 && r.yMax > w.yMin + 1), "étiquette " + r.ToString("0") + ", machines " + w.ToString("0")); }
                if (n == 1 || n == 8) yield return Shot("3-etiquettes-" + n);
            }
            Check("aucune étiquette sous un compteur, un bouton ou une autre", bad.Count == 0, string.Join(" ; ", bad.Take(6))); Check("la prochaine machine et le premier geste sont toujours annoncés", missing == "", missing == "" ? "" : "manque avec " + missing); { var f = world.Frame(); Check("tout le plateau tient à l’écran", f.xMin >= 0 && f.xMax <= viewWorld.w && f.yMin >= 0 && f.yMax <= viewWorld.h, f.ToString("0")); }
            session.droneLeft = 0;
            // jauge et génération
            var st = session.state; st.run = 39.9999e12; hud.Show("gen"); yield return Wait(0.6f); var bar = hud.body.Q(null, "gen").Q(null, "bar-fill"); float part = bar.layout.width / bar.parent.layout.width; Check("la jauge ne montre pas 100 % avant l’ouverture", session.PlatesReady == 0 && part < 0.993f, (part * 100).ToString("0.0") + " %, « " + Words(hud.body.Q(null, "need")) + " »");
            st.run = 4e14; st.plates = 10; st.charge = 40; session.frenzy = 11; hud.Refresh(); var go = hud.spots["p:generation"]; if (!isShort && !wide) Check("le bouton de génération est visible sans défiler", go.worldBound.yMax <= Tab("gen").worldBound.yMin, "bas du bouton " + go.worldBound.yMax.ToString("0") + ", barre " + Tab("gen").worldBound.yMin.ToString("0")); go.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(go); yield return Wait(0.3f); yield return Click(go); yield return Wait(0.4f); string text = Words(hud.card); int total = (int)Math.Round((10 + session.PlatesReady) * Site.PRESTIGE.bonus * 100); Check("la question dit le bonus total obtenu", text.Contains(total + " %"), total + " %"); Check("et tout ce qui repart de zéro", new[] { "machines", "modèle", "cadence", "halls", "pièces" }.All(text.Contains), text); yield return Shot("4-question");
            double fz = session.frenzy; yield return Click(hud.spots["oui"]); yield return Wait(0.2f); Check("la frénésie et la jauge passent dans la nouvelle usine", session.state.generation == 1 && session.frenzy > fz - 1 && session.frenzy > 0 && session.state.charge == 40, fz.ToString("0.0") + " s puis " + session.frenzy.ToString("0.0") + " s"); Save(); var kept = new RevisionStore(box, "partie").Load(Session.Open).frenzy; Check("la frénésie est enregistrée", kept > 0, kept.ToString("0.0") + " s");
            // essai, vitrine : ni argent muet, ni partie effacée, ni son doublé
            hud.Close(); yield return Wait(0.5f); session.frenzy = 0; session.state.gems = 55; session.combo = 0; int k0 = strikes, p0 = audio.played; yield return Hit(K.G); yield return Wait(0.05f); int one = audio.played - p0; SwitchMode("essai"); { var other = new RevisionStore(box, "partie"); var q = other.Load(Session.Open); q.state.seen -= 600000; other.Save(q.Serialize()); } SwitchMode("partie"); yield return Wait(0.4f); Check("l’argent gagné pendant l’essai est annoncé", hud.Blocked && Words(hud.card).StartsWith("Pendant ton absence"), hud.Blocked ? Words(hud.card) : "rien"); hud.CloseModal(); Save();
            SwitchMode("max"); hud.Show("regl"); yield return Wait(0.5f); bool offer = hud.spots.ContainsKey("p:Réinitialiser la partie"); yield return Shot("5-vitrine"); Reset(); yield return Wait(0.2f); Check("la vitrine ne peut pas effacer la vraie partie", !offer && session.state.gems == 55, session.state.gems + " joyaux");
            for (int i = 0; i < 3; i++) { SwitchMode("essai"); SwitchMode("partie"); } hud.CloseModal(); hud.Close(); yield return Wait(0.6f); frozen = true; k0 = strikes; p0 = audio.played; yield return Hit(K.G); yield return Wait(0.05f); Check("une touche : une frappe et deux sons après neuf changements de partie", strikes - k0 == 1 && audio.played - p0 == 2, (strikes - k0) + " frappe, " + (audio.played - p0) + " sons"); frozen = false;
            hud.Foreign(() => { }); yield return Wait(0.3f); text = Words(hud.card); Check("partie reprise ailleurs : le texte parle de fenêtre", text.Contains("fenêtre") && !text.Contains("onglet"), text); yield return Shot("6-ailleurs"); Finish();
        }
        // Une partie d'avant la mise à jour, posée dans le dossier avant le lancement
        IEnumerator Old()
        {
            // le texte de la plus récente des deux copies, tel que l'ancienne version l'a écrit
            string raw = System.IO.Directory.GetFiles(System.IO.Path.Combine(capture, "sauvegarde"), "thock.partie.*.sav").Select(p => System.IO.File.ReadAllText(p)).OrderBy(t => int.Parse(t.Split(' ')[2])).Last(); string Was(string key) => System.Text.RegularExpressions.Regex.Match(raw, "\"" + key + "\":(\\[[^\\]]*\\]|[^,}]*)").Groups[1].Value; double N(string key) => double.Parse(Was(key), System.Globalization.CultureInfo.InvariantCulture);
            bool settings = box.Get("thock.reglages") != null; yield return Wait(0.8f); var s = session.state; Check("ancienne partie relue", "[" + string.Join(",", s.stations) + "]" == Was("stations") && s.gems == N("gems") && s.stats.keys == N("keys") && s.cadence == N("cadence") && s.coins >= N("coins"), "machines " + Was("stations") + ", " + N("gems") + " joyaux, " + N("coins") + " puis " + s.coins + " pièces"); if (settings) Check("anciens réglages relus", prefs.music == 80 && prefs.effects == 70); StartTap(); yield return Wait(0.8f); if (hud.Blocked) yield return Click(hud.spots["ok"]); yield return Wait(0.6f); yield return Shot("15-ancienne"); Check("elle s’enregistre au nouveau passage", Save()); Finish();
        }
        // Partie neuve : prête et vide à la première image, puis première matière, première vente ; milieu et maximum, vue normale et vue la plus large.
        IEnumerator New()
        {
            int n0 = session.items.Count; double g0 = session.halls[0], a0 = session.state.active, t0 = session.state.total; yield return Shot("0-premiere-image");
            Check("partie neuve prête et vide : rien sur le tapis, jauge vide, aucune activité passée", n0 == 0 && g0 < 0.15 && a0 < 0.3 && t0 == 0, n0 + " clavier(s), jauge à " + (g0 * 100).ToString("0") + " %, " + a0.ToString("0.00") + " s simulées, " + t0 + " pièce");
            double Now() => session.state.active; double born = -1, seen = -1, sold = -1; int shot = 0;
            while (Now() < 8 && sold < 0) { if (born < 0 && session.items.Count > 0) born = Now(); if (seen < 0 && session.items.Count > 0) { var it = session.items[0]; var q = world.cam.Project(world.On(0, it.s, 1.3)); if (it.landed && it.s > Session.stationAt[0] + 1.6 && q.x > 20 && q.x < viewWorld.w - 20 && q.y > 20 && q.y < viewWorld.h - 20) { seen = Now(); yield return Shot("1-premiere-matiere"); } } if (session.state.stats.sold > 0) sold = Now(); if (shot == 0 && Now() > 1.5) { shot = 1; yield return Shot("1-attente"); } yield return null; }
            Check("premier boîtier entier à l’écran en moins de 5 s, puis vendu", seen > 0.5 && seen < 5 && sold > seen, "moulé à " + born.ToString("0.00") + " s, visible à " + seen.ToString("0.00") + " s, vendu à " + sold.ToString("0.00") + " s");
            StartTap(); yield return Wait(1.2f); yield return Shot("2-depart"); void Far() { for (int i = 0; i < 12; i++) world.Zoom(1.4, W / 2, viewWorld.h * 0.5); } Far(); yield return Wait(1.6f); yield return Shot("2-depart-large");
            // les montants qui s'envolent ne passent jamais sur le texte d'une étiquette ou d'un compteur
            { int over = 0, shown = 0, hid = fx.covered; string where = ""; for (float t = 0; t < 8; t += Time.unscaledDeltaTime) { yield return null; foreach (var c in fx.Children()) if (c is Txt x && x.style.display.value != DisplayStyle.None && x.resolvedStyle.display != DisplayStyle.None && x.layout.width > 1 && x.text != "") { shown++; var size = x.MeasureTextSize(x.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined) * x.resolvedStyle.scale.value.x; var ink = new Rect(x.worldBound.center - size / 2, size); foreach (var e in new VisualElement[] { hud.guide, hud.next, hud.coins, hud.gems }) if (e.resolvedStyle.display != DisplayStyle.None && e.resolvedStyle.visibility == UnityEngine.UIElements.Visibility.Visible && e.worldBound.Overlaps(ink)) { over++; where = " (" + e.name + " " + e.worldBound + ", montant " + ink + ")"; break; } } }
              Check("un montant qui s’envole ne recouvre aucune étiquette", over == 0 && shown + fx.covered - hid > 0, over + " images sur " + shown + where + ", effacé " + (fx.covered - hid) + " fois"); }
            // milieu de partie, puis maximum
            void Put(int[] st, int cadence, int model, int count) { for (int i = 0; i < 8; i++) session.state.stations[i] = st[i]; session.state.cadence = cadence; session.state.model = model; session.state.halls = count; session.exit = session.ExitTarget(); session.items.Clear(); session.droneLeft = 0; session.state.coins = 1234; world.Bind(session); hud.Build(); }
            Put(new[] { 12, 4, 0, 0, 0, 0, 0, 0 }, 1, 0, 1); yield return Wait(6); yield return Shot("3-deux-machines");
            Put(new[] { 60, 45, 26, 12, 3, 0, 0, 0 }, 6, 2, 1); yield return Wait(14); yield return Shot("4-milieu"); { double zx = world.cam.x, zz = world.cam.z; world.auto = false; for (int i = 0; i < 3; i++) world.Zoom(0.75, viewWorld.w * 0.5, viewWorld.h * 0.5); yield return Wait(1.2f); yield return Shot("4-milieu-pres"); world.auto = true; yield return Wait(1); } Far(); yield return Wait(1.6f); yield return Shot("4-milieu-large");
            SwitchMode("max"); yield return Wait(8); yield return Shot("5-max"); world.auto = false; for (int i = 0; i < 4; i++) world.Zoom(0.75, viewWorld.w * 0.45, viewWorld.h * 0.42); yield return Wait(1.2f); yield return Shot("5-max-pres"); Far(); yield return Wait(1.6f); yield return Shot("5-max-large"); world.auto = true;
            for (int m = 0; m < 6; m++) { session.state.model = m; foreach (var it in session.items) it.model = m; world.auto = true; yield return Wait(0.8f); yield return Shot("6-modele-" + m); } session.state.model = 5; yield return Perf(); Finish();
        }
        // Écart entre le texte dessiné d'un bouton et ce qui l'entoure : icône, autre texte, bord. Texte normal puis agrandi, bonus éteint, prêt puis en cours.
        IEnumerator Texts()
        {
            yield return Wait(0.6f); StartTap(); yield return Wait(0.8f); var bad = new List<string>(); var least = new Dictionary<string, (float, string)>(); int count = 0;
            Rect Ink(Txt t) { var b = t.worldBound; float w = Mathf.Min(t.MeasureTextSize(t.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x, t.resolvedStyle.whiteSpace == WhiteSpace.Normal ? b.width : 9999); string al = t.resolvedStyle.unityTextAlign.ToString(); float x = al.EndsWith("Left") ? b.xMin : al.EndsWith("Right") ? b.xMax - w : b.center.x - w / 2, h = t.resolvedStyle.fontSize * 0.74f; return al.StartsWith("Upper") ? new Rect(x, b.yMin + 2, w, b.height - 4) : new Rect(x, b.center.y - h / 2, w, h); }
            void Least(string kind, float gap, string where, float want) { count++; if (!least.TryGetValue(kind, out var v) || gap < v.Item1) least[kind] = (gap, where); if (gap < want) bad.Add(kind + " " + gap.ToString("0.0") + " (" + where + ")"); }
            // les boutons des halls et du recentrage ne passent pas sous les compteurs
            void Bars(string state) { var t = hud.root.Q("tools").worldBound; var p = hud.root.Q("purse").worldBound; if (t.width > 1) Least("compteurs", Mathf.Max(p.xMin - t.xMax, t.yMin - p.yMax), state, 4); }
            void Measure(string state)
            {
                // la description d'une ligne reste entre son icône et son bouton
                foreach (var row in hud.root.Query(className: "row").ToList()) if (row.worldBound.width > 1) { var cap = row.Q(className: "cap"); var buy = row.Q(className: "buy"); foreach (var fact in row.Query(className: "fact").ToList()) foreach (var t in fact.Query<Txt>().ToList()) if (t.text != "" && t.worldBound.width > 1) { var ink = Ink(t); if (cap != null) Least("description", ink.xMin - cap.worldBound.xMax, state + ", « " + t.text + " »", 3); if (buy != null && buy.worldBound.width > 1) Least("description", buy.worldBound.xMin - ink.xMax, state + ", « " + t.text + " »", 3); } }
                var all = new List<VisualElement>(); void Walk(VisualElement e) { if (e.resolvedStyle.display == DisplayStyle.None) return; if (e is Slab s && (s.act != null || e.ClassListContains("buy") || e.name == "coins")) { all.Add(e); return; } foreach (var c in e.Children()) Walk(c); } Walk(hud.root);
                foreach (var b in all)
                {
                    if (!(b.worldBound.width > 1)) continue; var texts = b.Query<Txt>().ToList().Where(t => t.text != "" && t.resolvedStyle.display != DisplayStyle.None && t.parent.resolvedStyle.display != DisplayStyle.None).ToList(); if (texts.Count == 0) continue; var icons = b.Query<Ico>().ToList().Where(i => i.resolvedStyle.display != DisplayStyle.None && i.parent.resolvedStyle.display != DisplayStyle.None).Select(i => new Rect(i.worldBound.center - i.layout.size / 2, i.layout.size)).ToList(); var box = b.worldBound; var inks = texts.Select(Ink).ToList();
                    for (int i = 0; i < inks.Count; i++)
                    {
                        string where = state + ", « " + string.Join(" ", texts.Select(t => t.text)) + " »"; var r = inks[i]; Least("bord", Mathf.Min(r.xMin - box.xMin, box.xMax - r.xMax), where, 4); Least("haut ou bas", Mathf.Min(r.yMin - box.yMin, box.yMax - r.yMax), where, 3);
                        float Gap(Rect o) => Mathf.Max(Mathf.Max(o.xMin - r.xMax, r.xMin - o.xMax), Mathf.Max(o.yMin - r.yMax, r.yMin - o.yMax)); foreach (var o in icons) Least("icône", Gap(o), where, 3); for (int j = i + 1; j < inks.Count; j++) Least("autre texte", Gap(inks[j]), where, 2);
                    }
                }
            }
            foreach (bool large in new[] { false, true })
            {
                if (prefs.large != large) { prefs.large = large; SavePrefs(); Rebuild(); yield return Wait(0.3f); }
                foreach (int state in new[] { 0, 1, 2 })
                {
                    string name = (large ? "agrandi" : "normal") + new[] { ", départ", ", bonus prêt", ", bonus en cours et grands prix" }[state]; var st = session.state; st.charge = state == 1 ? 100 : 20; session.frenzy = state == 2 ? 11 : 0; if (state == 2) { SwitchMode("max"); session.unlimited = false; session.state.coins = 987.6e15; session.state.gems = 98765; for (int i = 0; i < 8; i++) session.state.stations[i] = 390 - i * 7; session.state.cadence = 12; session.state.model = 4; session.state.halls = 2; session.state.run = 9e17; session.frenzy = 11; session.droneLeft = 28; } else { session.droneLeft = 28; }
                    hud.Close(); world.auto = true; world.drone = 1; yield return Wait(0.7f); hud.Refresh(); yield return null; Measure(name); Bars(name); if (state == 2) { session.state.halls = 3; world.auto = false; yield return Wait(0.5f); Bars(name + ", trois halls"); yield return Shot("textes-" + (large ? "grand-" : "") + "halls"); session.state.halls = 2; world.auto = true; yield return Wait(0.3f); } yield return Shot("textes-" + (large ? "grand-" : "") + state + "-usine");
                    foreach (var t in new[] { "usine", "kits", "buts", "gen", "regl" }) { hud.Show(t); yield return Wait(0.45f); if (state == 2) { session.frenzy = 11; } Measure(name + ", fiche " + t); yield return Shot("textes-" + (large ? "grand-" : "") + state + "-fiche-" + t); }
                    if (state == 0) { hud.Close(); Confirm("Effacer cette partie ?", "Machines, kits, joyaux et objectifs seront perdus. Les réglages restent.", "Effacer", () => { }); yield return Wait(0.5f); Measure(name + ", question"); hud.CloseModal(); }
                    if (state == 2) { SwitchMode("partie"); hud.CloseModal(); yield return null; }
                }
            }
            foreach (var p in least) Note("mesure  plus petit écart, " + p.Key + " : " + p.Value.Item1.ToString("0.0") + " points, " + p.Value.Item2); Check("aucun texte de bouton ne touche une icône, un bord ou un autre texte", bad.Count == 0, count + " écarts mesurés, " + bad.Count + " trop petits"); foreach (var b in bad.Distinct().OrderBy(b => b.Length).Take(24)) Note("       " + b); Finish();
        }
        // Mêmes écrans que Tests/captures.py
        IEnumerator Images()
        {
            yield return Wait(1.5f); yield return Shot("1-accueil"); StartTap(); yield return Wait(1.2f); yield return Shot("2-partie");
            foreach (var t in new[] { "usine", "kits", "buts", "gen", "regl" }) { hud.Show(t); yield return Wait(0.6f); yield return Shot("3-" + t); }
            hud.Close(); Confirm("Effacer cette partie ?", "Machines, kits, joyaux et objectifs seront perdus. Les réglages restent.", "Effacer", () => { }); yield return Wait(0.6f); yield return Shot("4-question"); hud.CloseModal();
            Pointer(new Vector2(W / 2, 250), false); for (int i = 0; i < 12; i++) world.Zoom(1.4, W / 2, 250); yield return Wait(1.6f); yield return Shot("7-large"); world.auto = true;
            SwitchMode("max"); yield return Wait(2); yield return Shot("5-max"); for (int i = 0; i < 12; i++) world.Zoom(1.4, W / 2, 250); yield return Wait(1.6f); yield return Shot("7-max-large"); world.auto = true; foreach (var t in new[] { "usine", "kits", "gen" }) { hud.Show(t); yield return Wait(0.6f); yield return Shot("6-max-" + t); } hud.Close(); yield return Perf(); Finish();
        }
        // Régularité des images : écart entre deux images pendant 3 s
        IEnumerator Rhythm() { var all = new List<float>(); float stop = Time.realtimeSinceStartup + 3; while (Time.realtimeSinceStartup < stop) { yield return null; all.Add(Time.unscaledDeltaTime * 1000); } all.Sort(); Note("mesure  rythme : " + (1000 / all.Average()).ToString("0") + " images/s, moitié des images à " + all[all.Count / 2].ToString("0.0") + " ms, 95 % sous " + all[all.Count * 95 / 100].ToString("0.0") + " ms, 99 % sous " + all[all.Count * 99 / 100].ToString("0.0") + " ms ; écran " + Screen.currentResolution.refreshRateRatio.value.ToString("0") + " Hz, synchro " + QualitySettings.vSyncCount); }
        IEnumerator Perf() { yield return Wait(0.3f); perf = new double[6]; int n = Time.frameCount; float t = Time.realtimeSinceStartup; long gc = GC.GetTotalMemory(false); yield return Wait(2); n = Time.frameCount - n; t = Time.realtimeSinceStartup - t; Note("vitesse : " + (n / t).ToString("0") + " images/s ; par image " + string.Join(", ", new[] { "règles", "modèles", "rendu", "interface" }.Select((s, i) => s + " " + (perf[i] / n).ToString("0.00") + " ms")) + " ; mémoire " + ((GC.GetTotalMemory(false) - gc) / 1024f / n).ToString("0.0") + " Ko/image"); perf = null; }
        double[] perf; readonly System.Diagnostics.Stopwatch chrono = new System.Diagnostics.Stopwatch();
        void Lap(int i) { stage = i; if (perf == null) return; if (i >= 0) perf[i] += chrono.Elapsed.TotalMilliseconds; chrono.Restart(); }
    }
}
