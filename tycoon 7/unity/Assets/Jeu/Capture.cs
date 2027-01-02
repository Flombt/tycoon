// Scénario de contrôle : joue dans le jeu compilé avec une souris et un clavier fictifs, écrit des images et un compte rendu, puis ferme le jeu.
//   -capture <dossier> [-partie jeu|essai|vitrine]   sans -partie, les trois à la suite ; chacune dure moins d'une minute et part d'une partie neuve
//        jeu : clics, achats, glisser, molette, clavier, hésitation, sauvegarde · essai : chaque fiche au début, retour, offres, couleurs · vitrine : tout au maximum, vues, nuit
//   -capture <dossier> -suite                        relance après « jeu » : la partie doit revenir telle quelle, avec son retour d'absence
//   -capture <dossier> -partie vues                  première image, recentrage, zoom le plus large, parcelles vides de chaque quartier, orientation mesurée
//   -capture <dossier> -partie intensif              60 maillages recréés à chaque image pendant 40 s : un tampon mal créé fige le jeu en quelques secondes
//   -capture <dossier> -partie ancienne -ancienne <fichier>   ouvre une partie écrite avant la mise à jour et la continue
//   La partie jouée est dans <dossier>/partie.
// Sans -capture, ce composant ne fait rien. La partie de la personne n'est jamais touchée. Reprend aussi tests/ui.js.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace ClesEnMain
{
    public sealed class Capture : MonoBehaviour
    {
        string dossier, part = ""; bool suite, fini; double avance; Mouse souris; Keyboard clavier; Main j; bool tenu; int bons, erreurs, reels, directs; readonly List<string> rates = new List<string>(), notes = new List<string>(); Vector2 ou;

        public void Preparer()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-capture"); if (i < 0 || i + 1 >= a.Length) { enabled = false; return; }
            dossier = a[i + 1]; suite = Array.IndexOf(a, "-suite") >= 0; int g = Array.IndexOf(a, "-graisse"); if (g >= 0) Polices.GRAS = float.Parse(a[g + 1], CultureInfo.InvariantCulture); int k = Array.IndexOf(a, "-partie"); if (k >= 0 && k + 1 < a.Length) part = a[k + 1]; string partie = Path.Combine(dossier, "partie"); Directory.CreateDirectory(dossier); if (!suite && Directory.Exists(partie)) Directory.Delete(partie, true);
            int n = Array.IndexOf(a, "-ancienne"); if (n >= 0 && n + 1 < a.Length) { string ou = Path.Combine(partie, "cles-en-main", "normal"); Directory.CreateDirectory(ou); File.Copy(a[n + 1], Path.Combine(ou, "0.sav"), true); }
            Main.essais = true; Main.dossier = partie; var vraie = Main.utc; if (suite) avance = 7200; Main.utc = () => vraie() + avance;
            Application.logMessageReceived += (m, pile, t) => { if (t == LogType.Log || t == LogType.Warning) return; erreurs++; File.AppendAllText(Path.Combine(dossier, "erreurs.txt"), t + " : " + m + "\n" + pile + "\n"); };
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; foreach (var d in InputSystem.devices.ToArray()) if (d is Pointer || d is Keyboard) InputSystem.DisableDevice(d); souris = InputSystem.AddDevice<Mouse>("SourisEssai"); clavier = InputSystem.AddDevice<Keyboard>("ClavierEssai");
        }
        void Start() { if (dossier == null) return; j = GetComponent<Main>(); Garder(); StartCoroutine(Sur()); }
        IEnumerator Sur() { var e = suite ? Suite() : Tout(); while (true) { object o; try { if (!e.MoveNext()) break; o = e.Current; } catch (Exception x) { rates.Add("exception : " + x); Debug.LogException(x); break; } yield return o; } Finir(); }
        void Finir()
        {
            if (fini) return; fini = true;
            var t = new List<string> { bons + " vérifications, " + rates.Count + " ratée(s), " + erreurs + " erreur(s) dans le journal" }; t.AddRange(rates.Select(r => "RATÉ " + r)); t.AddRange(notes); File.WriteAllLines(Path.Combine(dossier, suite ? "resultats-suite.txt" : part != "" ? "resultats-" + part + ".txt" : "resultats.txt"), t); Application.Quit(rates.Count + erreurs > 0 ? 1 : 0);
        }
        // une exception au milieu d'une étape laisserait le jeu ouvert et la file d'attente bloquée
        // un jeu figé ne passe plus ici : un fil à part le ferme après 25 s sans image nouvelle, sinon il bloquerait l'écran de tout le monde
        // essai déjà terminé : ses résultats restent, seule la fermeture est forcée
        long derniere = DateTime.UtcNow.Ticks;
        void Garder()
        {
            string f = Path.Combine(dossier, "resultats-" + (suite ? "suite" : part) + ".txt");
            new Thread(() => { while (true) { Thread.Sleep(1000); if (TimeSpan.FromTicks(DateTime.UtcNow.Ticks - Interlocked.Read(ref derniere)).TotalSeconds < 25) continue; if (Volatile.Read(ref fini)) File.AppendAllText(f, "fermeture lente : jeu arrêté de force après ses résultats\n"); else File.WriteAllText(f, "0 vérifications, 1 ratée(s), 0 erreur(s) dans le journal\nRATÉ jeu figé : 25 s sans image\n"); System.Diagnostics.Process.GetCurrentProcess().Kill(); } }) { IsBackground = true }.Start();
        }
        void Update() { Interlocked.Exchange(ref derniere, DateTime.UtcNow.Ticks); if (!fini && Time.realtimeSinceStartup > 170) { Dire(false, "scénario interrompu : trop long"); Finir(); } }
        void Dire(bool v, string n) { if (v) bons++; else if (!rates.Contains(n)) rates.Add(n); }

        // ---------------------------------------------------------------- mains fictives, en points d'écran
        MouseState Etat(bool bas, float molette = 0) { float d = j.panneau.scale; return new MouseState { position = new Vector2(ou.x * d, Screen.height - ou.y * d), scroll = new Vector2(0, molette) }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, bas); }
        IEnumerator Images(int n) { for (int i = 0; i < n; i++) yield return null; for (int i = 0; i < 20 && j.hud.dedans.Query<Bouton>().ToList().Any(b => float.IsNaN(b.layout.height)); i++) yield return null; }      // une fiche refaite n'a de taille qu'à l'image suivante
        // Sans le focus de macOS, l'interface ignore la souris : on lui envoie alors le même geste directement, et le compte rendu le dit.
        IEnumerator Souris(Vector2 p, bool bas, float molette = 0)
        {
            ou = p; if (Application.isFocused) { reels++; InputSystem.QueueStateEvent(souris, Etat(bas, molette)); }
            else
            {
                directs++; var arbre = j.hud.racine.panel.visualTree; var v = new Event { mousePosition = p, button = 0, clickCount = 1, pressure = 1, type = molette != 0 ? EventType.ScrollWheel : bas == tenu ? EventType.MouseMove : bas ? EventType.MouseDown : EventType.MouseUp, delta = new Vector2(0, -3 * molette) };
                void Envoyer(EventBase e) { using (e) arbre.SendEvent(e); }
                if (molette != 0) Envoyer(WheelEvent.GetPooled(v)); else if (bas == tenu) Envoyer(PointerMoveEvent.GetPooled(v)); else if (bas) Envoyer(PointerDownEvent.GetPooled(v)); else Envoyer(PointerUpEvent.GetPooled(v));
            }
            tenu = bas; return Images(2);
        }
        IEnumerator Clic(Vector2 p) { yield return Souris(p, false); yield return Souris(p, true); yield return Souris(p, false); yield return Images(2); }
        IEnumerator Clic(VisualElement e, string nom) { if (e == null) { Dire(false, nom + " : introuvable"); yield break; } yield return Montrer(e); yield return Clic(e.worldBound.center); }
        // comme une personne : faire défiler la fiche quand le bouton est sous le bord de la fenêtre
        IEnumerator Montrer(VisualElement e) { if (!j.hud.corps.contentContainer.Contains(e)) yield break; j.hud.corps.ScrollTo(e); yield return Images(2); }
        IEnumerator Touche(Key k) { InputSystem.QueueStateEvent(clavier, new KeyboardState(k)); yield return Images(2); InputSystem.QueueStateEvent(clavier, new KeyboardState()); yield return Images(2); }
        Vector2 Ecran(double x, double y, double z) { j.cam.Ecran(x, y, z, out double px, out double py); return new Vector2((float)px, (float)py); }
        Bouton B(string debut) => j.hud.racine.Query<Bouton>().Where(b => b.a != null && b.a.StartsWith(debut, StringComparison.Ordinal)).First();
        IEnumerator Photo(string nom) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dossier, nom + ".png"), t.EncodeToPNG()); Destroy(t); }
        void Avancer(int secondes) { for (int i = 0; i < secondes * Session.HZ; i++) j.s.Pas(); }

        // ---------------------------------------------------------------- mesures de tests/ui.js
        static float Large(TextElement t) => t.MeasureTextSize(t.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined).x;
        void Mesurer(string nom)
        {
            var h = j.hud; Dire(h.page != null && h.feuille.resolvedStyle.display == DisplayStyle.Flex, nom + " : fiche fermée"); Dire(h.Hauteur > 60 && h.Hauteur <= j.cam.h * .7 + 1, nom + " : hauteur " + h.Hauteur); Rect f = h.feuille.worldBound;
            foreach (var b in h.dedans.Query<Bouton>().ToList()) { Dire(b.layout.height >= 43.5f, nom + " : bouton trop petit « " + b.libelle + " » " + b.layout.height); Dire(b.worldBound.xMin >= f.xMin && b.worldBound.xMax <= f.xMax + .5f, nom + " : bouton hors de la fiche « " + b.libelle + " »"); }
            foreach (var t in h.dedans.Query<TextElement>().ToList())
            {
                if (string.IsNullOrEmpty(t.text) || t.GetFirstAncestorOfType<TextField>() != null) continue; Dire(!t.text.Contains("undefined") && !t.text.Contains("NaN"), nom + " : valeur absente « " + t.text + " »"); var c = t.parent.worldBound; var r = t.worldBound;
                Dire(r.xMin >= c.xMin - 1 && r.xMax <= c.xMax + 1, nom + " : texte qui déborde « " + t.text + " »"); if (t.resolvedStyle.whiteSpace == WhiteSpace.NoWrap) Dire(Large(t) <= t.contentRect.width + 1.5f, nom + " : texte coupé « " + t.text + " »"); else Dire(t.worldBound.yMax <= c.yMax + 1.5f, nom + " : texte trop haut « " + t.text + " »");
            }
        }
        // L'encre de chaque texte d'un bouton, jusqu'au bord visible et à l'icône la plus proche, en points.
        float ecart = 1e9f; string ecartOu = ""; int ecarts; readonly Dictionary<string, float> serres = new Dictionary<string, float>();
        static Rect Encre(TextElement t)
        {
            var a = Polices.ronde; var c = t.contentRect; var o = t.MeasureTextSize(t.text, c.width + .5f, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined); float s = t.resolvedStyle.fontSize / a.faceInfo.pointSize, haut = 0, bas = 0;
            foreach (char k in t.text) if (a.characterLookupTable.TryGetValue(k, out var q) && q.glyph != null) { var m = q.glyph.metrics; haut = Math.Max(haut, m.horizontalBearingY); bas = Math.Min(bas, m.horizontalBearingY - m.height); }
            int al = (int)t.resolvedStyle.unityTextAlign; float x = c.x + (al % 3 == 0 ? 0 : al % 3 == 1 ? (c.width - o.x) / 2 : c.width - o.x), y = c.y + (al / 3 == 0 ? 0 : al / 3 == 1 ? (c.height - o.y) / 2 : c.height - o.y), d = (a.faceInfo.ascentLine - haut) * s, e = (bas - a.faceInfo.descentLine) * s; var w = t.worldBound.position;
            return new Rect(w.x + x, w.y + y + d, o.x, o.y - d - e);
        }
        void Ecarter(VisualElement racine, string nom)
        {
            foreach (var b in racine.Query<Bouton>().ToList())
            {
                if (float.IsNaN(b.layout.width) || b.layout.width < 1 || b.resolvedStyle.display == DisplayStyle.None) continue; VisualElement fond = b; while (fond.parent != null && fond.resolvedStyle.backgroundColor.a == 0 && fond.resolvedStyle.borderLeftWidth == 0 && fond.resolvedStyle.backgroundImage.texture == null) fond = fond.parent; var B0 = fond.worldBound; var icones = b.Query<Svg>().ToList().Where(i => i.layout.width > 0).Select(i => i.worldBound).ToList();
                // un texte dans une icône (« ×2 » du ticket) est un dessin
                foreach (var t in b.Query<TextElement>().ToList())
                {
                    if (string.IsNullOrWhiteSpace(t.text) || t.text.Contains("<") || t.GetFirstAncestorOfType<Svg>() != null) continue; var q = Encre(t); void Noter(float d, string quoi) { ecarts++; string ou = "« " + t.text + " » " + quoi; if (d < 6 && (!serres.TryGetValue(ou, out float vu) || d < vu)) serres[ou] = d; if (d < ecart) { ecart = d; ecartOu = nom + " « " + t.text + " » " + quoi; } }
                    Noter(Math.Min(q.xMin - B0.xMin, B0.xMax - q.xMax), "au bord"); foreach (var i in icones) Noter(Math.Max(Math.Max(i.xMin - q.xMax, q.xMin - i.xMax), Math.Max(i.yMin - q.yMax, q.yMin - i.yMax)), "à l’icône");
                }
            }
        }
        void Ecarts() { if (ecarts == 0) return; Dire(ecarts > 100 && ecart >= 4, $"texte à {ecart:0.0} px : {ecartOu}"); notes.Add($"texte des boutons : {ecarts} écarts mesurés, {ecart:0.0} px au moins ({ecartOu})" + string.Concat(serres.OrderBy(x => x.Value).Take(8).Select(x => $"\n  {x.Value:0.0} {x.Key}"))); }
        IEnumerator Fiche(Page p, string nom) { j.hud.page = null; j.hud.Ouvrir(p); yield return Images(3); Mesurer(nom); Ecarter(j.hud.dedans, nom); }
        static readonly (string t, string o)[] PAGES = { ("quartiers", null), ("carnet", "objectifs"), ("carnet", "activite"), ("carnet", "ville"), ("boutique", "pieces"), ("boutique", "couleurs"), ("boost", null), ("reglages", null), ("aide", null), ("effacer", null), ("partir", null) };
        // Le lieu tient entre les compteurs et le titre de la fiche, du toit aux portes.
        void Cadre(int i, string nom)
        {
            var c = j.cam; c.Avancer(10, true); c.Calculer(); var k = j.ville.Cadre(j.s, i); double haut = 1e9, bas = -1e9, g = 1e9, d = -1e9; for (int q = 0; q < 8; q++) { var p = Ecran(k[(q & 1) != 0 ? 3 : 0], k[(q & 2) != 0 ? 4 : 1], k[(q & 4) != 0 ? 5 : 2]); haut = Math.Min(haut, p.y); bas = Math.Max(bas, p.y); g = Math.Min(g, p.x); d = Math.Max(d, p.x); }
            Dire(haut >= 58 && bas <= c.h - c.vhaut - 24 && g >= 0 && d <= c.w, $"{nom} : lieu caché, de {haut:0} à {bas:0} pour {c.h - c.vhaut:0}");
        }
        // Un événement ne joue qu'un effet, quel que soit le nombre de parties ouvertes avant.
        void Sons(string quand) { int n = j.son.effets; j.s.Annoncer("objectif", new Nouvelle { nom = "Essai", prime = 0 }); Dire(j.son.effets == n + 1 && j.s.Ecouteurs == 1, "sons après " + quand + " : " + (j.son.effets - n) + " au lieu de 1"); }
        // Un casque branché ou retiré : macOS prévient Unity, qui coupe toutes les sources. Même suite d'événements ici, sans le casque.
        IEnumerator Casque()
        {
            int n = j.son.rebranche; AudioSettings.Reset(AudioSettings.GetConfiguration()); yield return new WaitForSecondsRealtime(.8f); Dire(j.son.rebranche == n + 1, "sortie audio refaite " + (j.son.rebranche - n) + " fois"); j.son.niveau = 0; int notesAvant = j.son.jouees; yield return new WaitForSecondsRealtime(2.5f);
            Dire(GetComponent<AudioSource>().isPlaying && j.son.jouees > notesAvant && j.son.niveau > 0, "la musique reprend après un changement de sortie (crête " + j.son.niveau.ToString("0.000") + ")"); notes.Add("changement de sortie audio : musique reprise, crête " + j.son.niveau.ToString("0.000"));
        }
        IEnumerator Ancienne()
        {
            var e = j.s.e; Dire(e.nom == "Hier", "la partie d’hier s’ouvre"); notes.Add($"partie d’hier : {e.pieces:0} pièces, {e.ventes} ventes, {e.clients.Count} clients, autocar {(e.car != null ? "à l’arrêt" : "absent")}, travaux {e.lieux.Count(l => l.fin != 0)}"); if (j.hud.page != null) { Dire(j.hud.page.t == "retour", "fiche de retour"); yield return Photo("ancienne-retour"); yield return Clic(B("retour:1"), "encaisser"); } yield return new WaitForSecondsRealtime(.8f); yield return Photo("ancienne");
            double v = e.ventes; Avancer(600); yield return new WaitForSecondsRealtime(.6f); Dire(e.ventes > v && e.car == null && e.parkingFin == 0 && e.lieux.All(l => l.fin == 0), "la partie d’hier continue"); notes.Add("dix minutes plus tard : " + (e.ventes - v) + " ventes, " + e.perdus + " perdus"); yield return Photo("ancienne-apres"); j.Sauver();
        }
        IEnumerator Toutes(string quand, bool photos)
        {
            foreach (var (t, o) in PAGES) { yield return Fiche(new Page { t = t, o = o }, quand + " " + t + " " + o); if (photos) { yield return new WaitForSecondsRealtime(.35f); yield return Photo(quand + "-" + t + (o != null ? "-" + o : "")); } }
            for (int i = -1; i < Site.lieux.Length; i++) if (i < 0 || Site.lieux[i].quartier < j.s.e.quartiers) { j.hud.page = null; j.hud.Voir(i); yield return Images(3); Mesurer(quand + " lieu " + i); Ecarter(j.hud.dedans, quand + " lieu " + i); Cadre(i, quand + " lieu " + i); if (photos) { yield return new WaitForSecondsRealtime(1.1f); yield return Photo(quand + "-lieu-" + (i < 0 ? "parking" : Site.lieux[i].id)); } }
            j.hud.Fermer(); j.cam.Rentrer(); yield return new WaitForSecondsRealtime(.4f);
            foreach (bool actif in new[] { false, true }) { j.s.e.boost = actif ? j.s.e.tic + 5400 * Session.HZ : 0; j.hud.Poser(); yield return new WaitForSecondsRealtime(.3f); Ecarter(j.hud.bas, quand + " barre" + (actif ? ", gains doublés" : "")); } j.s.e.boost = 0; j.hud.Poser(); yield return Images(2);
        }
        void Grand(bool v) { j.reglages.grand = v; j.Appliquer(); }

        IEnumerator Tout()
        {
            yield return new WaitForSecondsRealtime(1.2f); notes.Add($"écran {Screen.width}x{Screen.height} px, {j.cam.w}x{j.cam.h} points, finesse {j.panneau.scale}, image {j.rendu.Image.width}x{j.rendu.Image.height}, {SystemInfo.graphicsDeviceName}"); float t0 = Time.realtimeSinceStartup;
            // la fenêtre mesure bien, en points, ce que la commande demandait : sinon l'essai « petit écran » n'en serait pas un
            { var a = Environment.GetCommandLineArgs(); int w = Array.IndexOf(a, "-screen-width"), h = Array.IndexOf(a, "-screen-height"); if (w >= 0 && h >= 0) Dire(Math.Abs(j.cam.w - int.Parse(a[w + 1])) < 1 && Math.Abs(j.cam.h - int.Parse(a[h + 1])) < 1, $"taille réelle {j.cam.w}x{j.cam.h} points au lieu de {a[w + 1]}x{a[h + 1]}"); }
            if (part == "graisse") { j.hud.Ouvrir(new Page { t = "carnet", o = "objectifs" }); yield return new WaitForSecondsRealtime(.8f); yield return Photo("graisse"); yield break; } if (part == "vues") { yield return Vues(); yield break; } if (part == "ancienne") { yield return Ancienne(); yield break; } if (part == "intensif") { yield return Intensif(); yield break; } if (part == "" || part == "jeu") yield return Jeu(); if (part == "" || part == "essai") yield return Essai(); if (part == "" || part == "vitrine") yield return Vitrine();
            Ecarts(); Dire(j.son.jouees > 20 && j.son.niveau > 0, "son : " + j.son.jouees + " notes, crête " + j.son.niveau.ToString("0.000")); notes.Add("son : " + j.son.jouees + " notes, crête " + j.son.niveau.ToString("0.000")); notes.Add($"gestes : {reels} par la souris du système, {directs} envoyés à l’interface faute de focus"); notes.Add("durée : " + (Time.realtimeSinceStartup - t0).ToString("0") + " s");
        }
        // Sens de la profondeur : pixels vers la droite pour 100 de montée.
        void Droite(string quand) { double v = Sens(); Dire(v > 26 && v < 31, "la vue monte vers la droite, " + quand + " : " + v.ToString("0.0")); }
        double Sens() { var a = Ecran(0, 0, 0); var b = Ecran(0, 0, -20); return (b.x - a.x) / (a.y - b.y) * 100; }
        IEnumerator Vues()
        {
            var hud = j.hud; Droite("au départ"); yield return Photo("depart"); notes.Add("orientation au départ : " + Sens().ToString("0.0") + " px à droite pour 100 de montée");
            IEnumerator Large(string nom) { j.cam.Rentrer(); j.cam.Aller(j.cam.vx, j.cam.vz, .01); j.cam.Poser(); hud.Poser(); yield return new WaitForSecondsRealtime(.7f); Droite(nom); yield return Photo(nom); notes.Add(nom + " : zoom " + (j.cam.zoom / j.cam.@base).ToString("0.00") + ", " + Sens().ToString("0.0") + " px pour 100"); }
            yield return Large("large-depart"); foreach (var (nom, x, z) in new[] { ("nord-ouest", -99.0, -99.0), ("sud-est", 99.0, 99.0) }) { j.cam.Aller(x, z, .01); j.cam.Poser(); yield return new WaitForSecondsRealtime(.5f); yield return Photo("large-" + nom); }
            for (int q = 2; q <= 4; q++)
            {
                j.s.e.quartiers = q; j.cam.quartiers = q; yield return Large("large-quartier-" + q);
                var (x, z) = q == 2 ? (40.0, -16.0) : q == 3 ? (-52.0, -18.0) : (14.0, -66.0); j.cam.Aller(x, z, .62); j.cam.Poser(); yield return new WaitForSecondsRealtime(.6f); yield return Photo("vide-quartier-" + q);
            }
            j.Vitrine(); yield return Large("large-complet"); foreach (var (nom, x, z) in new[] { ("nord-ouest", -99.0, -99.0), ("nord-est", 99.0, -99.0), ("sud-ouest", -99.0, 99.0), ("sud-est", 99.0, 99.0) }) { j.cam.Aller(x, z, .01); j.cam.Poser(); yield return new WaitForSecondsRealtime(.5f); yield return Photo("complet-" + nom); }
            Dire(j.guide == null, "la flèche du début ne s’affiche pas dans la vitrine"); j.Vitrine();
        }
        IEnumerator Intensif()
        {
            var noms = Modeles.petits.Keys.ToArray(); int crees = 0, images = 0; float pire = 0, t0 = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup - t0 < 40)
            {
                for (int k = 0; k < 60; k++) { var m = j.rendu.Envoyer("intensif" + k, Modeles.petits[noms[(crees + k) % noms.Length]](), true); j.rendu.Poser(m, World.I(k % 10 * 2 - 10, 6, k / 10 * 2 - 6)); }
                crees += 60; images++; if (images % 20 == 0) { j.s.e.parking = 1 + images / 20 % 10; j.Peindre(); } if (images > 5) pire = Math.Max(pire, Time.unscaledDeltaTime); yield return null;
            }
            Dire(images > 100, "trop peu d’images : " + images); notes.Add($"intensif : {crees} maillages recréés en 40 s, {images} images, la plus longue {pire * 1000:0} ms"); yield return Photo("intensif");
        }
        IEnumerator Jeu()
        {
            var hud = j.hud; hud.Poser(); yield return Images(2); Dire(j.calque.Recouvrements() == 0, "cadrans qui se touchent au départ"); yield return Photo("depart");
            // une partie neuve s'ouvre vide, et la première voiture est à l'écran en moins de cinq secondes de jeu
            Dire(j.s.e.ventes == 0 && j.s.e.clients.All(c => c.ph == "trajet" || c.ph == "venir"), "l’agence neuve est vide"); bool Voit(Vehicule v) { if (v.t != "client" || double.IsNaN(v.x)) return false; var p = Ecran(v.x, .8, v.z); return p.x > 30 && p.x < j.cam.w - 30 && p.y > 70 && p.y < j.cam.h - 90; } while (j.s.e.tic < 300 && !j.s.e.vehicules.Any(Voit)) yield return null; Dire(j.s.e.tic < 5.5 * Session.HZ, "première voiture à " + (j.s.e.tic / (double)Session.HZ).ToString("0.0") + " s"); notes.Add("première voiture à l’écran : " + (j.s.e.tic / (double)Session.HZ).ToString("0.0") + " s de jeu"); yield return Photo("premiere-voiture");
            // le premier geste proposé : la bulle ouvre la fiche de l'agence sans rien dépenser
            var bulle = hud.racine.Q(null, "bulle-guide"); Dire(j.guide != null && bulle.resolvedStyle.display == DisplayStyle.Flex, "la bulle du premier achat est visible"); double bourse = j.s.e.pieces; yield return Clic(bulle, "bulle"); Dire(hud.page?.t == "lieu" && hud.page.i == 0 && j.s.e.pieces == bourse, "la bulle ouvre la fiche sans dépenser"); Dire(j.s.Deviser("equipe", 0).refus == "" || j.s.Deviser("equipe", 0).refus == null, "l’achat proposé est possible avec le solde de départ"); yield return new WaitForSecondsRealtime(.5f); hud.Fermer(); j.cam.Rentrer(); yield return new WaitForSecondsRealtime(.7f);
            // une vraie partie : toucher l'agence, vendre, recruter, maintenir, glisser, zoomer
            yield return Clic(Ecran(0, 3, 0)); Dire(hud.page?.t == "lieu" && hud.page.i == 0, "toucher l’agence ouvre sa fiche"); yield return new WaitForSecondsRealtime(1); yield return Photo("depart-agence"); yield return Clic(B("fermer"), "croix"); Dire(hud.page == null, "la croix ferme la fiche"); yield return new WaitForSecondsRealtime(.4f);
            Avancer(150); Dire(j.s.e.ventes > 0, "aucune vente en 150 s"); notes.Add("après 150 s : " + j.s.e.ventes + " ventes, " + j.s.e.pieces + " pièces"); yield return new WaitForSecondsRealtime(.4f); yield return Photo("guide");
            hud.Voir(0); yield return new WaitForSecondsRealtime(.5f); int eq = j.s.e.equipe, ob = j.s.e.objectif; double or = j.s.e.pieces, prix = j.s.Deviser("equipe", 0).prix, vendu = j.s.e.ventes; yield return Clic(B("achat:equipe"), "recruter");
            // la prime de l’objectif (500) dépasse le prix (450) et peut tomber dans les mêmes images
            Dire(j.s.e.equipe == eq + 1, "recruter par un clic"); Dire(j.s.e.ventes != vendu || j.s.e.pieces <= or - prix + (j.s.e.objectif > ob ? Site.objectifs[ob].prime : 0) + 1, "recruter se paie " + prix + " : " + or + " puis " + j.s.e.pieces);
            j.s.e.pieces = 60000; hud.Dessiner(true); yield return Images(3); int ho = j.s.e.honoraires; var bh = B("achat:honoraires"); yield return Montrer(bh); yield return Souris(bh.worldBound.center, false); yield return Souris(bh.worldBound.center, true); yield return new WaitForSecondsRealtime(1.2f); yield return Souris(ou, false); Dire(j.s.e.honoraires >= ho + 3, "maintenir répète l’achat (" + (j.s.e.honoraires - ho) + ")");
            foreach (string a in new[] { "achat:niveau:0" }) { yield return Clic(B(a), a); Dire(j.s.e.lieux[0].fin != 0, "agrandir l’agence lance un chantier"); } yield return new WaitForSecondsRealtime(.3f); yield return Photo("chantier");
            // tirer la fiche vers le bas
            var ti = hud.racine.Q("poignee").worldBound.center; yield return Souris(ti, false); yield return Souris(ti, true); for (int k = 1; k <= 6; k++) yield return Souris(ti + new Vector2(0, k * 20), true); yield return Souris(ou, false); Dire(hud.page == null, "tirer la fiche vers le bas la ferme"); yield return new WaitForSecondsRealtime(.4f);
            j.cam.Rentrer(); yield return new WaitForSecondsRealtime(.6f); double x0 = j.cam.x, z0 = j.cam.zoom; var m = new Vector2((float)j.cam.w * .5f, (float)j.cam.h * .3f); yield return Souris(m, false); yield return Souris(m, true); for (int k = 1; k <= 8; k++) yield return Souris(m - new Vector2(k * 12, 0), true); yield return Souris(ou, false); yield return new WaitForSecondsRealtime(.4f); Dire(j.cam.x > x0 + 2, "glisser déplace la ville (" + (j.cam.x - x0).ToString("0.0") + ")"); Dire(hud.page == null, "glisser n’ouvre rien");
            // pincement : cinq vrais événements macOS envoyés au jeu, donc tout le chemin sauf les doigts
            yield return Souris(m, false); double zp = j.cam.vzoom; Fenetre.FauxPincement(0, 1); for (int k = 0; k < 5; k++) { Fenetre.FauxPincement(.06, 2); yield return null; } Fenetre.FauxPincement(0, 4); yield return new WaitForSecondsRealtime(.5f); Dire(Math.Abs(j.cam.vzoom / zp - Math.Exp(.3)) < .03, "écarter deux doigts sur le trackpad zoome (" + (j.cam.vzoom / zp).ToString("0.00") + " pour 1.35)");
            double zq = j.cam.vzoom; for (int k = 0; k < 5; k++) { Fenetre.FauxPincement(-.06, 2); yield return null; } yield return new WaitForSecondsRealtime(.5f); Dire(zq > zp * 1.1 && Math.Abs(j.cam.vzoom / zp - 1) < .03, "les rapprocher dézoome d’autant (" + (j.cam.vzoom / zp).ToString("0.00") + ")");
            for (int k = 0; k < 4; k++) yield return Souris(m, false, -1); yield return new WaitForSecondsRealtime(.5f); Dire(j.cam.zoom < z0 * .95, "la molette dézoome (" + (j.cam.zoom / z0).ToString("0.00") + ")"); yield return Photo("glisse"); Dire(Hud.Visible(hud.centre), "bouton recentrer visible"); yield return Clic(hud.centre, "recentrer"); yield return new WaitForSecondsRealtime(.8f); Dire(!j.cam.Partie, "recentrer ramène à l’agence");
            x0 = j.cam.vx; yield return Touche(Key.RightArrow); Dire(j.cam.vx > x0, "flèche droite"); yield return Clic(hud.bcarnet, "Carnet"); Dire(hud.page?.t == "carnet", "bouton Carnet"); yield return new WaitForSecondsRealtime(.4f); yield return Clic(B("onglet:ville"), "onglet Villes"); Dire(hud.page?.o == "ville", "onglet Villes"); yield return Touche(Key.Escape); Dire(hud.page == null, "Échap ferme la fiche"); yield return new WaitForSecondsRealtime(.4f);
            // suivre un passant
            j.cam.Rentrer(); yield return new WaitForSecondsRealtime(.6f); Client passant = null; foreach (var c in j.s.e.clients) { if (double.IsNaN(c.x) || c.ph == "trajet" || c.ph == "visite" || c.ph == "signe") continue; var p = Ecran(c.x, 1, c.z); if (p.x > 40 && p.x < j.cam.w - 40 && p.y > 140 && p.y < j.cam.h - 180) passant = c; }
            if (passant != null) { yield return Clic(Ecran(passant.x, 1, passant.z)); Dire(j.client != 0, "toucher un passant le suit"); yield return new WaitForSecondsRealtime(.6f); yield return Photo("suivi"); j.Suivre(0); } else notes.Add("aucun passant à suivre à cet instant");
            // un client hésite : toucher le cadran quand l'aiguille est dans le vert
            // (sur un Mac chargé, l'hésitation de 7 s peut finir avant le geste : on attend alors la suivante, cinq fois au plus)
            Client doute = null; double au = 0;
            for (int essai = 0; essai < 5 && au == 0; essai++)
            {
                doute = null; for (int k = 0; k < 30 * 400 && doute == null; k++) { j.s.Pas(); doute = j.s.e.clients.Find(c => c.ph == "doute"); }
                if (doute == null) { Dire(false, "aucune hésitation en 400 s"); break; }
                var po = Site.lieux[doute.lieu].unites[doute.unite].porte; j.cam.Aller(po[0], po[1] + 3, 1); yield return new WaitForSecondsRealtime(.7f); if (essai == 0) yield return Photo("doute");
                while (doute.ph == "doute") { double a = j.s.Aiguille(doute); if (a > doute.zone + .06 && a < doute.zone + .17) { au = a; break; } yield return null; }
                if (au == 0) { notes.Add("hésitation finie avant le geste, essai " + (essai + 1)); continue; }
                Dire(j.calque.Hesite(doute.id, out var q), "l’hésitation est dessinée"); yield return Clic(q);
                Dire(doute.ph != "doute" && doute.vente, "toucher le cadran vert emporte la vente (" + au.ToString("0.00") + " pour " + doute.zone.ToString("0.00") + ")");
            }
            if (doute != null && au == 0) Dire(false, "aucune hésitation touchée à temps");
            j.s.e.nom = "Agence de l’Été"; j.Peindre(); hud.Fermer(); j.cam.Rentrer(); yield return new WaitForSecondsRealtime(1); yield return Photo("nom"); j.s.e.nom = ""; j.Peindre();
            hud.Fermer(); j.Sauver(); File.WriteAllText(Path.Combine(dossier, "partie", "attendu.txt"), Marque());
        }
        // parcours de tests/ui.js, dans la partie d'essai
        IEnumerator Essai()
        {
            var hud = j.hud; double normale = j.s.e.pieces; j.Sauver(); j.Profil(true); j.Effacer(); yield return Images(3); foreach (bool g in new[] { false, true }) { Grand(g); yield return Images(2); yield return Toutes(g ? "début agrandi" : "debut", !g); foreach (var b in hud.bas.Children().OfType<Bouton>()) { var t = b.Q<TextElement>(null, "val"); Dire(b.layout.height >= 44 && (t == null || Large(t) <= b.layout.width), "barre du bas : " + b.libelle); } } Grand(false);
            hud.Voir(0); yield return new WaitForSecondsRealtime(.5f); int n = j.s.e.equipe; yield return Clic(B("achat:equipe"), "recruter à l’essai"); Dire(j.s.e.equipe == n + 1, "recruter dans la partie d’essai");
            j.s.e.vu -= 7200; j.s.e.ventes = Math.Max(1, j.s.e.ventes); j.s.e.tic = Math.Max(j.s.e.tic, 3000); hud.page = null; j.Accueillir(); yield return Images(3); var pr = j.s.e.portefeuille; if (pr.@base != 0) { Mesurer("retour"); yield return new WaitForSecondsRealtime(.4f); yield return Photo("retour"); double av = j.s.e.pieces; yield return Clic(B("retour:1"), "encaisser"); Dire(hud.page == null && pr.@base == 0, "encaisser le retour"); } else Dire(false, "retour sans gain"); yield return new WaitForSecondsRealtime(.4f);
            foreach (string o in new[] { "tele", "car" }) { pr.offre = o; pr.prime = 500; pr.montree = pr.horloge; hud.Fermer(); hud.Poser(); yield return new WaitForSecondsRealtime(.5f); Dire(Hud.Visible(hud.offre), "offre " + o + " visible"); yield return Photo("offre-" + o); yield return Clic(hud.offre, "offre"); hud.Poser(); Dire(!Hud.Visible(hud.offre), "offre " + o + " prise"); }
            pr.joyaux = 500; foreach (var c in Wallet.COULEURS) { yield return Fiche(new Page { t = "boutique", o = "couleurs" }, "couleurs"); yield return new WaitForSecondsRealtime(.35f); yield return Clic(B("couleur:" + c.id), c.id); Dire(pr.couleur == c.id, "couleur " + c.id); } hud.Fermer(); Sons("un essai"); j.Effacer(); Sons("un effacement"); Dire(Partir(), "partir dans une autre ville"); j.VilleNeuve(); Sons("une nouvelle ville"); yield return new WaitForSecondsRealtime(3); hud.Ouvrir(new Page { t = "partir" }); yield return new WaitForSecondsRealtime(.5f); Mesurer("seconde ville"); yield return Photo("partir-seconde-ville"); hud.Fermer(); yield return Casque(); j.Profil(false); Dire(Math.Abs(j.s.e.pieces - normale) < 1, "la partie normale est intacte");
        }
        bool Partir()
        {
            var e = j.s.e; e.quartiers = Site.quartiers.Length; for (int i = 0; i < e.lieux.Count; i++) { var l = Site.lieux[i]; e.lieux[i].niveau = 3; if (l.niveaux[0].places > 0) while (e.unites[i].Count < l.niveaux[2].places) e.unites[i].Add(new EtatUnite()); }
            double reste = 300; e.boost = e.tic + (long)(reste * Session.HZ); bool ok = j.s.NouvelleVille(); Dire(Math.Abs(j.s.BoostReste - reste) < 1, "gains ×2 gardés dans la nouvelle ville : " + j.s.BoostReste); return ok;
        }
        IEnumerator Vitrine()
        {
            var hud = j.hud; double avant = j.s.e.pieces; int equipe = j.s.e.equipe; j.Vitrine(); yield return new WaitForSecondsRealtime(1.5f); yield return Photo("complet"); foreach (bool g in new[] { false, true }) { Grand(g); yield return Images(2); yield return Toutes(g ? "vitrine agrandie" : "vitrine", !g); } Grand(false);
            foreach (var (nom, vx, vz, z) in new[] { ("vue-tours", 40.0, -16.0, .62), ("vue-lilas", -52.0, -18.0, .62), ("vue-chateau", 14.0, -66.0, .62), ("vue-ensemble", 0.0, -20.0, .2) }) { j.cam.Aller(vx, vz, z); j.cam.Poser(); yield return new WaitForSecondsRealtime(.6f); int rc = j.calque.Recouvrements(); Dire(rc == 0, nom + " : " + rc + " cadrans se touchent ou passent sous un bouton"); yield return Photo(nom); }
            float duree = 0; int im = 0; while (duree < 4) { duree += Time.unscaledDeltaTime; im++; yield return null; } notes.Add($"ville complète, vue d’ensemble : {im / duree:0} images/s, {j.rendu.dessins} lots, {j.rendu.tris / 1000}k triangles, {j.rendu.n} exemplaires, {j.calque.cadrans} cadrans, qualité {j.Qualite:0.00}, {j.calcul:0.0} ms de calcul par image");
            j.cam.Rentrer(); double heure = j.ville.heure; j.ville.heure = .8; j.cam.Aller(-20, -20, .4); yield return new WaitForSecondsRealtime(1.5f); yield return Photo("nuit"); j.ville.heure = heure; Avancer(30);
            Sons("la vitrine"); j.Vitrine(); Sons("le retour de vitrine"); Dire(j.s.e.equipe == equipe && Math.Abs(j.s.e.pieces - avant) < 1, "la vitrine rend la partie");
        }
        string Marque() { var e = j.s.e; return string.Join(" ", new[] { e.equipe, e.honoraires, e.quartiers, e.parking, e.objectif }.Concat(e.lieux.Select(l => l.niveau * 100 + l.a * 10 + l.b))); }
        IEnumerator Suite()
        {
            yield return new WaitForSecondsRealtime(1.2f); string f = Path.Combine(dossier, "partie", "attendu.txt"); Dire(File.Exists(f) && File.ReadAllText(f) == Marque(), "la partie revient : " + Marque()); Dire(!j.essai, "profil normal"); Dire(j.hud.page?.t == "retour", "fiche de retour après deux heures"); j.Accueillir(); Dire(j.hud.page?.t == "retour", "la fiche de retour reste ouverte quand la fenêtre est cachée puis revue"); yield return Images(2); Mesurer("retour");
            notes.Add("retour : " + j.s.e.portefeuille.@base.ToString(CultureInfo.InvariantCulture) + " pièces pour " + j.s.e.portefeuille.absence + " s"); yield return Photo("reprise"); double av = j.s.e.pieces, gain = j.s.e.portefeuille.@base; yield return Clic(B("retour:1"), "encaisser"); Dire(j.hud.page == null, "encaisser à la reprise"); Dire(gain > 0 && j.s.e.pieces >= av, "le retour est payé"); yield return new WaitForSecondsRealtime(.5f); yield return Photo("reprise-ville");
        }
    }
}
