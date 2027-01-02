// Essai du jeu compilé : une souris et un clavier simulés jouent un court scénario avec une sauvegarde jetable, puis le jeu se ferme.
//   -capture <dossier>            le scénario complet ; écrit des images, resultats.txt et erreurs.txt
//   -capture <dossier> -suite     relance : la partie laissée par le scénario doit revenir
//   -capture <dossier> -veille    fenêtre réduite puis rouverte : la partie doit s'arrêter, puis reprendre
//   -capture <dossier> -intensif  des milliers de tampons créés et rendus, des parties rouvertes : le jeu ne doit pas se figer
//   -capture <dossier> -sauver    « Sauvegarder » à tous les instants où la fiche bouge, puis chacune de ses réponses (Sauvegardes.cs)
//   -capture <dossier> -rejeu     les gestes qui ont montré la panne de « Sauvegarder » le 30 décembre, répétés avec des à-coups
//   -capture <dossier> -enchaine  « Réglages » appuyé pendant que la fiche précédente s'efface, la cause de cette panne
//   -capture <dossier> -fenetres  « Sauvegarder » fenêtre active ou non, images rapides ou lentes ; lancer par « open -n -W -g »
//   -capture <dossier> -appuis    chaque bouton appuyé dans les situations où un appui peut se perdre (Appuis.cs)
//   -capture <dossier> -poses     moments figés, à comparer aux mêmes moments du jeu web
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UIElements;

namespace Trone
{
    public sealed partial class Capture : MonoBehaviour
    {
        public static bool Active, Veille; static string dossier; static double avance;
        Main j; Mouse souris; Keyboard clavier; Vector2 ou; readonly List<string> notes = new List<string>(); int echecs, erreurs;
        static bool A(string n) => Array.IndexOf(Environment.GetCommandLineArgs(), n) >= 0;

        public static void Preparer(Main j)
        {
            var a = Environment.GetCommandLineArgs(); int k = Array.IndexOf(a, "-capture"); dossier = Path.GetFullPath(k + 1 < a.Length ? a[k + 1] : "capture"); Directory.CreateDirectory(dossier); string partie = Path.Combine(dossier, "partie");
            if (!A("-suite") && Directory.Exists(partie)) Directory.Delete(partie, true); Main.dossier = partie; Active = true; Veille = A("-veille"); Application.runInBackground = true; var vraie = Main.utc; Main.utc = () => vraie() + avance; File.WriteAllText(Path.Combine(dossier, "erreurs.txt"), "");
            var c = j.gameObject.AddComponent<Capture>(); c.j = j; Application.logMessageReceived += c.Noter;
        }
        void Noter(string m, string pile, LogType t) { if (t == LogType.Log) return; if (t != LogType.Warning) erreurs++; File.AppendAllText(Path.Combine(dossier, "erreurs.txt"), $"{t} : {m}\n{pile}\n"); }
        // Un jeu figé ne peut plus le dire lui-même : un fil à part compte les images, note le gel et ferme le jeu.
        volatile int vues; volatile bool fini;
        void Surveiller()
        {
            string ici = Path.Combine(dossier, "resultats.txt"); new System.Threading.Thread(() =>
            {
                int avant = -1, muet = 0; while (!fini) { System.Threading.Thread.Sleep(1000); if (vues != avant) { avant = vues; muet = 0; } else if (++muet >= 30) { try { File.AppendAllText(ici, $"ÉCHEC jeu figé : aucune image pendant 30 s, après {avant} images\n"); } catch (Exception) { } System.Diagnostics.Process.GetCurrentProcess().Kill(); } }
            }) { IsBackground = true }.Start();
        }
        void Verifier(string quoi, bool oui, string detail = "") { if (!oui) echecs++; notes.Add($"{(oui ? "ok   " : "ÉCHEC")} {quoi}{(detail == "" ? "" : " : " + detail)}"); File.WriteAllLines(Path.Combine(dossier, "resultats.txt"), notes); }

        IEnumerator Start()
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            vraie = Mouse.current; foreach (var d in InputSystem.devices.ToArray()) if (d is Pointer || d is Keyboard) InputSystem.DisableDevice(d);
            souris = InputSystem.AddDevice<Mouse>("SourisEssai"); clavier = InputSystem.AddDevice<Keyboard>("ClavierEssai"); souris.MakeCurrent(); clavier.MakeCurrent();
            Surveiller(); yield return Attendre(0.4f); float debut = Time.realtimeSinceStartup;
            notes.Add($"Fenêtre {Screen.width} × {Screen.height} pixels, densité {j.Dpr}, {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsDeviceType}), couleurs {QualitySettings.activeColorSpace}, police du système {Polices.Systeme}");
            IEnumerator quoi = A("-poses") ? Poses() : A("-marges") ? Marges() : A("-suite") ? Suite() : A("-veille") ? Guet() : A("-intensif") ? Intensif() : A("-sauver") ? Sauvegardes() : A("-rejeu") ? Rejeu() : A("-enchaine") ? Enchaine() : A("-fenetres") ? Fenetres() : A("-appuis") ? Appuis() : Scenario();
            while (true) { bool encore; try { encore = quoi.MoveNext(); } catch (Exception e) { Debug.LogException(e); break; } if (!encore) break; yield return quoi.Current; }
            Verifier("aucune erreur dans le journal", erreurs == 0, $"{erreurs}"); notes.Add($"     images sans le focus de macOS : {horsFocus}, {passages} changement(s)"); notes.Add($"{echecs} échec(s), {Time.realtimeSinceStartup - debut:F0} s"); File.WriteAllLines(Path.Combine(dossier, "resultats.txt"), notes); fini = true; Application.Quit(echecs == 0 ? 0 : 1);
        }

        // Quand macOS donne le clavier à une autre application, l'interface d'Unity n'écoute plus la souris : on la fait écouter quand même.
        object ecoute; System.Reflection.MethodInfo ecouter; int horsFocus, passages; bool devant = true;
        int lenteur;
        void Update()
        {
            vues++; if (lenteur > 0) System.Threading.Thread.Sleep(lenteur);
            if (devant != Application.isFocused) { devant = !devant; passages++; notes.Add($"     le focus de macOS {(devant ? "revient" : "part")} à {Time.realtimeSinceStartup:F1} s, fiche {Page ?? "aucune"}"); }
            if (Application.isFocused) return; horsFocus++; const System.Reflection.BindingFlags B = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            if (ecoute == null) { ecoute = typeof(VisualElement).Assembly.GetType("UnityEngine.UIElements.UIElementsRuntimeUtility").GetProperty("defaultEventSystem", B).GetValue(null); ecouter = ecoute.GetType().GetMethod("Update", B); }
            ecouter.Invoke(ecoute, new[] { Enum.ToObject(ecouter.GetParameters()[0].ParameterType, 0) });
        }

        // ------------------------------------------------------------------ mains
        static WaitForSecondsRealtime Attendre(float t) => new WaitForSecondsRealtime(t);
        void Bouger(Vector2 p, bool bas, Vector2 molette = default) { var px = new Vector2(p.x * j.Dpr, Screen.height - p.y * j.Dpr); var e = new MouseState { position = px, delta = px - ou, scroll = molette }.WithButton(UnityEngine.InputSystem.LowLevel.MouseButton.Left, bas); ou = px; InputSystem.QueueStateEvent(souris, e); }
        IEnumerator Images(int n) { for (int i = 0; i < n; i++) yield return null; }
        IEnumerator Clic(Vector2 p, float duree = 0.06f)
        {
            // Un appui dure au moins trois images : plus court, l'interface peut le manquer quand la fenêtre n'est pas active et que les images sont lentes.
            int k = figer ? 0 : 1; Bouger(p, false); yield return Images(1 + k * 2); Bouger(p, true); yield return Attendre(duree); yield return Images(k * 3); Bouger(p, false); yield return Attendre(0.08f); yield return Images(k * 2);
        }
        IEnumerator Glisser(Vector2 a, Vector2 b) { Bouger(a, false); yield return null; Bouger(a, true); yield return null; for (int i = 1; i <= 12; i++) { Bouger(Vector2.Lerp(a, b, i / 12f), true); yield return null; } yield return null; Bouger(b, false); yield return Attendre(0.08f); }
        IEnumerator Molette(Vector2 p, float y, int fois = 1) { for (int i = 0; i < fois; i++) { Bouger(p, false, new Vector2(0, y)); yield return null; Bouger(p, false); yield return null; } }
        IEnumerator Touche(Key k) { InputSystem.QueueStateEvent(clavier, new KeyboardState(k)); yield return null; yield return null; InputSystem.QueueStateEvent(clavier, new KeyboardState()); yield return Attendre(0.08f); }
        IEnumerator Bouton(string cle, float duree = 0.06f)
        {
            // Une fiche qui monte déplace ses boutons : on attend que la place soit la même pendant trois images.
            j.hud.Montrer(cle); yield return null; yield return null; bool la = j.hud.Lieu(cle, out var p); float limite = Time.realtimeSinceStartup + 3; for (int calme = 0; !figer && calme < 3 && Time.realtimeSinceStartup < limite;) { yield return null; la = j.hud.Lieu(cle, out var q); calme = la && (q - p).sqrMagnitude < 0.05f ? calme + 1 : 0; p = q; }
            if (!la) Verifier("bouton " + cle, false, "absent"); else { int avant = passages; yield return Clic(p, duree); if (passages != avant) notes.Add($"     le focus a changé pendant le clic sur {cle}"); }
        }
        bool figer;      // l'ancienne façon de viser, sans attendre, gardée pour l'essai -fenetres
        IEnumerator Photo(string nom) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dossier, nom + ".png"), t.EncodeToPNG()); Destroy(t); }
        // Chaque texte affiché : sa place et sa largeur, à comparer à celles du web.
        static IEnumerable<string> Textes(VisualElement e)
        {
            if (e.resolvedStyle.display == DisplayStyle.None) yield break;
            if (e is TextElement t && !string.IsNullOrEmpty(t.text) && t.resolvedStyle.visibility == Visibility.Visible) { var b = t.worldBound; float l = t.MeasureTextSize(t.text, t.contentRect.width + 0.5f, VisualElement.MeasureMode.AtMost, 0, VisualElement.MeasureMode.Undefined).x; yield return string.Format(CultureInfo.InvariantCulture, "{0}\t{1:F2}\t{2:F2}\t{3:F2}\t{4:F2}\t{5:F2}", t.text.Replace('\n', ' '), b.xMin, b.yMin - t.resolvedStyle.translate.y, b.width, b.height, l); }
            foreach (var x in e.hierarchy.Children()) foreach (var q in Textes(x)) yield return q;
        }
        void Passer(double secondes) { int n = (int)(secondes * Session.HZ); for (int i = 0; i < n; i++) j.s.Step(); j.monde.Capture(); j.monde.Capture(); }
        Vector2 Atelier(int i) { var c = j.monde.Centre(i, 5); var e = j.monde.cam.Ecran(c.x, 0.9, c.z); return new Vector2((float)e.x, (float)e.y); }
        string Page => j.hud.page?.nom;

        // ------------------------------------------------------------------ le scénario
        IEnumerator Scenario()
        {
            var cam = j.monde.cam; yield return Attendre(1.2f); yield return Photo("01-depart"); Verifier("la partie avance", j.s.Tick > 10, $"pas {j.s.Tick}");
            // Le repère du premier achat : possible avec le solde de départ, il ouvre la fiche sans rien dépenser.
            int neuf = j.hud.Conseil; var devis = neuf >= 0 ? j.s.QuoteOf(Kind.Level, neuf) : null; Verifier("un premier achat possible est montré", devis != null && devis.Available && devis.cost <= j.s.site.startingCoins && j.hud.Lieu($"page=atelier:{neuf}", out _), j.hud.TexteBulle); double solde = j.s.Coins, gagne = j.s.state.earned; int niveaux = j.s.state.facilities.Sum(f => f.level * 100 + f.speed + f.fare);
            yield return Bouton($"page=atelier:{neuf}"); yield return Attendre(0.7f); Verifier("le repère ouvre la fiche sans dépenser", Page == "atelier" && j.hud.page.arg == neuf && Math.Abs(j.s.Coins - solde - (j.s.state.earned - gagne)) < 0.01 && j.s.state.facilities.Sum(f => f.level * 100 + f.speed + f.fare) == niveaux && !j.s.state.hintSeen, $"{solde} pièces, puis {j.s.Coins}"); yield return Photo("01b-premier-achat");
            yield return Bouton("act=fermer"); yield return Attendre(0.4f); yield return Clic(Atelier(neuf)); yield return Attendre(0.6f); Verifier("toucher la parcelle ouvre la même fiche", Page == "atelier" && j.hud.page.arg == neuf); yield return Bouton("act=fermer"); yield return Attendre(0.5f);
            yield return Clic(Atelier(j.s.source)); yield return Attendre(0.7f); Verifier("toucher un atelier ouvre sa fiche", Page == "atelier" && j.hud.page.arg == j.s.source); yield return Photo("02-atelier");
            double avant = j.s.Coins; var q = j.s.QuoteOf(Kind.Speed, j.s.source); int v = j.s.state.facilities[j.s.source].speed; yield return Bouton($"achat=speed:{j.s.source}"); Verifier("acheter une amélioration", j.s.state.facilities[j.s.source].speed == v + 1, $"{avant} pièces, prix {q.cost}, reste {j.s.Coins}");
            Verifier("le repère disparaît après un achat", j.s.state.hintSeen && j.hud.Conseil < 0); j.s.state.coins = 0; yield return Attendre(0.2f); yield return Bouton($"achat=speed:{j.s.source}"); Verifier("un achat trop cher est refusé", j.s.state.facilities[j.s.source].speed == v + 1);
            j.s.state.coins = 5e7; yield return Attendre(0.2f); yield return Bouton($"achat=fare:{j.s.source}", 1.1f); Verifier("maintenir le bouton achète en boucle", j.s.state.facilities[j.s.source].fare >= 4, $"tarif {j.s.state.facilities[j.s.source].fare}");
            yield return Bouton($"achat=level:{j.s.source}"); Verifier("agrandir lance des travaux", j.s.Building(j.s.source)); yield return Attendre(0.4f); yield return Photo("03-travaux");
            yield return Bouton("act=fermer"); yield return Attendre(0.4f); Verifier("la croix ferme la fiche", Page == null); yield return Photo("04-chantier");

            yield return Bouton("page=usine"); yield return Attendre(0.4f); Verifier("fiche Usine", Page == "usine", j.hud.TexteFiche); yield return Photo("05-usine");
            float d0 = j.hud.Corps.Ou; yield return Molette(j.hud.Corps.worldBound.center, -1, 12); Verifier("la molette fait défiler la fiche", j.hud.Corps.Ou > d0 + 20, $"{j.hud.Corps.Ou:F0} px sur {j.hud.Corps.Fin:F0}"); yield return Photo("06-usine-bas");
            for (int i = 0; i < j.s.site.facilities.Length; i++) if (j.s.site.facilities[i].zone == 0 && j.s.state.facilities[i].level == 0) yield return Bouton($"achat=level:{i}");
            Verifier("construire depuis la fiche Usine", j.s.state.facilities.Count(f => f.level > 0 || f.finishAt > 0) >= 4, $"{j.s.state.facilities.Count(f => f.level > 0 || f.finishAt > 0)} ateliers ouverts ou en travaux");
            yield return Bouton("page=quai"); yield return Attendre(0.5f); Verifier("fiche Quai", Page == "quai", j.hud.TexteFiche); yield return Photo("07-quai"); int quai = j.s.state.parking; yield return Bouton("achat=parking:0"); Verifier("agrandir le quai", j.s.state.parkingAt > 0 || j.s.state.parking > quai);
            var tete = new Vector2(j.hud.Tete.center.x, j.hud.Tete.yMin + 20); yield return Glisser(tete, tete + new Vector2(0, 160)); yield return Attendre(0.4f); Verifier("tirer la tête ferme la fiche", Page == null);
            yield return Bouton("page=carnet"); yield return Attendre(0.4f); Verifier("fiche Carnet", Page == "carnet", j.hud.TexteFiche); yield return Photo("08-carnet"); yield return Touche(Key.Escape); yield return Attendre(0.4f); Verifier("Échap ferme la fiche", Page == null);
            yield return Bouton("page=gains"); yield return Attendre(0.4f); Verifier("fiche Gains", Page == "gains", j.hud.TexteFiche); yield return Photo("09-gains"); yield return Bouton("act=boost"); Verifier("gains doublés", j.s.BoostLeft > 0); j.s.state.wallet.gems = 100; yield return Attendre(0.2f); double p0 = j.s.Coins; yield return Bouton("act=echange:0"); Verifier("échanger des joyaux", j.s.state.wallet.gems == 75 && j.s.Coins > p0); yield return Attendre(0.2f); yield return Photo("10-gains-actifs"); yield return Bouton("act=fermer"); yield return Attendre(0.4f);

            Passer(90); yield return Attendre(0.5f); yield return Photo("11-apres-90-secondes");
            var milieu = new Vector2(cam.w > 0 ? (float)cam.w / 2 : 200, (float)cam.H * 0.45f); double x0 = cam.x, z0 = cam.z; yield return Glisser(milieu, milieu + new Vector2(90, 130)); Verifier("glisser déplace la vue", Math.Abs(cam.x - x0) > 1 && Math.Abs(cam.z - z0) > 1, $"{cam.x - x0:F1} m, {cam.z - z0:F1} m"); yield return Attendre(0.2f);
            Verifier("glisser n'ouvre rien", Page == null); yield return Photo("12-glisse"); yield return Bouton("act=centrer"); yield return Attendre(1); Verifier("recentrer", Math.Abs(cam.x - CameraRig.X0) < 0.1 && Math.Abs(cam.z - CameraRig.Z0) < 0.1 && !cam.moved);
            double z1 = cam.ppm; yield return Molette(milieu, 1, 6); Verifier("la molette rapproche", cam.ppm > z1 * 1.1, $"{cam.ppm / z1:F2} fois"); z1 = cam.ppm; for (int i = 0; i < 8; i++) { Systeme.FauxPincement(0.02, i == 0 ? 1 : i == 7 ? 4 : 2); yield return null; } yield return Images(3); Verifier("pincer sur le trackpad rapproche", cam.ppm > z1 * 1.05, $"{cam.ppm / z1:F2} fois"); yield return Attendre(0.3f); yield return Photo("13-zoom"); z1 = cam.ppm; yield return Molette(milieu, -1, 45); Verifier("la molette éloigne", cam.ppm < z1 * 0.8, $"{cam.ppm / z1:F2} fois"); yield return Attendre(0.3f); yield return Photo("14-loin"); yield return Bouton("act=centrer"); yield return Attendre(1);
            double x1 = cam.x; yield return Touche(Key.RightArrow); Verifier("les flèches déplacent la vue", Math.Abs(cam.x - x1) > 1); yield return Bouton("act=centrer"); yield return Attendre(0.8f);

            j.hud.Ouvrir("atelier", j.s.source); yield return Attendre(0.5f); yield return Bouton($"act=suivre:{j.s.source}"); yield return Attendre(1); Verifier("suivre une cuvette", cam.suivi != 0 && Page == null, $"n° {cam.suivi}"); yield return Photo("15-suivi"); yield return Bouton("act=lacher"); yield return Attendre(0.8f); Verifier("arrêter de suivre", cam.suivi == 0);
            var w = j.s.state.wallet; w.clock = Math.Max(w.clock, w.primeAt); yield return Attendre(1.6f); Verifier("l'offre du réparateur arrive", w.offer == "prime"); yield return Photo("16-offre"); p0 = j.s.Coins; yield return Bouton("act=offre"); Verifier("prendre l'offre verse la somme", j.s.Coins > p0 && w.offer == "");

            yield return Bouton("page=reglages"); yield return Attendre(0.5f); Verifier("fiche Réglages", Page == "reglages", j.hud.TexteFiche); yield return Photo("17-reglages"); yield return Bouton("act=pref:grand"); yield return Attendre(0.5f); Verifier("texte agrandi", j.prefs.grand); yield return Photo("18-texte-agrandi"); yield return Bouton("act=fermer"); yield return Attendre(0.4f); yield return Photo("19-agrandi-carte"); yield return Bouton("page=usine"); yield return Attendre(0.4f); yield return Photo("20-agrandi-usine"); yield return Bouton("act=fermer"); yield return Attendre(0.4f);
            yield return Bouton("page=reglages"); yield return Attendre(0.4f); yield return Bouton("act=pref:grand"); yield return Bouton("act=pref:calme"); Verifier("mouvements réduits", j.prefs.calme && j.s.state.reducedMotion); yield return Bouton("act=pref:calme"); int son0 = j.prefs.musique; yield return Bouton("act=vol:musique:-10"); Verifier("baisser la musique", j.prefs.musique == son0 - 10);
            // Renommer l'usine, avec un accent.
            j.hud.Corps.Aller(0); yield return null; var champ = j.hud.Corps.Q("nom"); yield return Clic(champ.worldBound.center); yield return Attendre(0.2f); Verifier("le champ du nom prend le clavier", j.hud.Ecrit); ((TextField)champ).value = "L’Émail   éternel"; yield return Clic(new Vector2(j.hud.Tete.center.x, j.hud.Fiche.yMin - 60)); yield return Attendre(0.3f); Verifier("renommer l'usine", j.s.state.name == "L’Émail éternel", j.s.state.name);
            if (Page != "reglages") { if (Page != null) { yield return Bouton("act=fermer"); yield return Attendre(0.4f); } yield return Bouton("page=reglages"); yield return Attendre(0.4f); }      // le clic hors de la fiche a pu ouvrir un atelier
            yield return Bouton("act=pref:illimite"); yield return Attendre(0.4f); Verifier("argent illimité : une partie à part", j.s.unlimited && j.s.OpenCount < 4); yield return Photo("21-illimite"); yield return Bouton("act=pref:illimite"); yield return Attendre(0.4f); Verifier("retour à la partie normale", !j.s.unlimited && j.s.state.name == "L’Émail éternel", j.s.state.name);

            // Deux heures d'absence, puis la vidéo de démonstration.
            if (Page != null) { yield return Bouton("act=fermer"); yield return Attendre(0.4f); }
            avance += 7200; j.s.CreditAbsence(Main.utc()); j.hud.Ouvrir("retour"); yield return Attendre(0.5f); Verifier("retour après deux heures", Page == "retour" && w == j.s.state.wallet || j.s.state.wallet.baseCash > 0, j.hud.TexteFiche); yield return Photo("22-retour"); p0 = j.s.Coins; double prime = j.s.state.wallet.baseCash; yield return Bouton("act=video"); yield return Attendre(0.5f); yield return Photo("23-video"); yield return Attendre(5.2f); Verifier("la vidéo de démonstration double les gains", Page == null && j.s.Coins >= p0 + prime, $"+{j.s.Coins - p0} pour {prime}");

            Verifier("le son joue", j.son.Niveau > 0.001f, $"niveau {j.son.Niveau:F3}"); AudioSettings.Reset(AudioSettings.GetConfiguration()); yield return Attendre(2); Verifier("le son repart quand la sortie change", j.son.Rebranchements > 0 && j.son.Niveau > 0.001f, $"{j.son.Rebranchements} fois, niveau {j.son.Niveau:F3}");
            string avantMax = Json.Write(j.s.state); double pieces = j.s.Coins; yield return Bouton("page=reglages"); yield return Attendre(0.5f); yield return Bouton("act=max"); yield return Attendre(2); Verifier("tout au maximum", j.s.showcase && j.s.OpenCount == j.s.site.facilities.Length); yield return Photo("24-maximum");
            yield return Bouton("act=centrer"); yield return Attendre(1); yield return Photo("25-maximum-centre"); j.calcul.Reset(); float t0 = Time.realtimeSinceStartup; int f0 = Time.frameCount; yield return Attendre(3); notes.Add($"     au maximum : {(Time.frameCount - f0) / (Time.realtimeSinceStartup - t0):F0} images par seconde, {j.calcul.Elapsed.TotalMilliseconds / (Time.frameCount - f0):F1} ms de calcul par image");
            yield return Bouton("page=reglages"); yield return Attendre(0.5f); yield return Bouton("act=max"); yield return Attendre(0.6f); Verifier("la vraie partie revient intacte", !j.s.showcase && j.s.Coins >= pieces && j.s.state.name == "L’Émail éternel");
            yield return Bouton("page=reglages"); yield return Attendre(0.4f); string ou1 = Page ?? "aucune"; yield return Bouton("act=sauver"); yield return Attendre(0.3f); Verifier("sauvegarder", j.hud.AnnonceVue == "Partie sauvegardée", $"{j.hud.AnnonceVue}, fiche {ou1} puis {Page ?? "aucune"}, à {Time.realtimeSinceStartup:F1} s"); yield return Photo("26-sauvegarde"); yield return Bouton("act=fermer"); yield return Attendre(0.4f);
            j.Sauver(); File.WriteAllText(Path.Combine(dossier, "laisse.txt"), string.Join("\n", j.s.Tick.ToString(), j.s.Coins.ToString("R", CultureInfo.InvariantCulture), j.s.state.name, j.s.state.served.ToString(), j.s.OpenCount.ToString()));
        }

        // Trente secondes de tampons créés, remplis, dessinés et rendus, avec des parties rouvertes : c'est ainsi que tycoon 5 s'était figé.
        IEnumerator Intensif()
        {
            var forme = Models.Atelier(j.s.site.facilities[0], 5); var petite = Models.Make(Models.Pieces["bol"]); var essai = new Scene(new GameObject("Essai").AddComponent<Camera>(), j.monde3d); int tampons = 0, parties = 0; long images0 = Time.frameCount; float t0 = Time.realtimeSinceStartup; double pire = 0; var gardees = new Queue<Maille>();
            for (int i = 0; Time.realtimeSinceStartup - t0 < 30; i++)
            {
                double a = Time.realtimeSinceStartupAsDouble; for (int k = 0; k < 40; k++) { gardees.Enqueue(essai.Mesh(k % 8 == 0 ? forme : petite)); tampons += 2; } while (gardees.Count > 120) essai.Free(gardees.Dequeue()); pire = Math.Max(pire, Time.realtimeSinceStartupAsDouble - a);
                if (i % 12 == 0) { j.Essayer(parties % 3 == 0 ? null : Json.Copy(Session.Complete(j.s.site).state)); parties++; }
                yield return null;
            }
            essai.Dispose(); float d = Time.realtimeSinceStartup - t0; Verifier("aucun gel", true, $"{tampons} tampons, {parties} parties ouvertes, {Time.frameCount - images0} images en {d:F0} s, création la plus longue {pire * 1000:F0} ms"); yield return Photo("intensif"); int p = j.s.Tick; yield return Attendre(1); Verifier("la partie avance encore", j.s.Tick > p);
        }

        // La panne vue une fois : « Sauvegarder » fermait la fiche sans rien dire. Fenêtre active ou non, images rapides ou lentes, deux façons de cliquer.
        IEnumerator Fenetres()
        {
            yield return Attendre(1); j.s.state.hintSeen = true;
            foreach (bool ancienne in new[] { true, false }) foreach (bool devantVoulu in new[] { false, true }) foreach (int lent in new[] { 0, 250 })
            {
                int bons = 0, n = 0, ecartes = 0; var rates = new List<string>(); string cas = $"fenêtre {(devantVoulu ? "active" : "inactive")}, images {(lent > 0 ? "lentes" : "rapides")}";
                while (n < 8 && ecartes < 12)
                {
                    lenteur = 0; figer = false; if (Page != null) { j.Agir("fermer"); yield return Attendre(0.35f); } if (Application.isFocused != devantVoulu) { Main.Devant(devantVoulu); yield return Attendre(0.4f); }
                    int avant = passages; bool bonne = Application.isFocused == devantVoulu; j.hud.Taire(); j.s.state.hintSeen = true; lenteur = lent; figer = ancienne; j.hud.dernier = "rien";
                    yield return Bouton("page=reglages"); yield return Attendre(0.4f); string un = j.hud.dernier, fiche = Page ?? "aucune"; j.hud.dernier = "rien"; if (Page != null) { yield return Bouton("act=sauver"); yield return Attendre(0.3f); }
                    if (!bonne || passages != avant) { ecartes++; continue; }      // un autre programme a pris ou rendu le clavier : l'essai ne compte pas
                    n++; if (j.hud.AnnonceVue == "Partie sauvegardée") bons++; else { if (rates.Count == 0) yield return Photo($"rate-{(ancienne ? "avant" : "stable")}-{(devantVoulu ? "active" : "inactive")}-{lent}"); rates.Add($"{n} : Réglages touche {un}, fiche {fiche} ; Sauvegarder touche {j.hud.dernier}, fiche {Page ?? "aucune"}"); }
                }
                lenteur = 0; figer = false; string bilan = $"{bons}/{n}{(ecartes > 0 ? $", {ecartes} écarté(s)" : "")}{(rates.Count > 0 ? " · " + string.Join(" ; ", rates) : "")}";
                if (ancienne) { notes.Add($"     clic d'avant, {cas} : {bilan}"); File.WriteAllLines(Path.Combine(dossier, "resultats.txt"), notes); } else Verifier("sauvegarder, " + cas, n > 0 && bons == n, bilan);
            }
        }

        IEnumerator Guet()
        {
            IEnumerator Noter(string quoi, int n) { for (int i = 0; i < n; i++) { yield return Attendre(1); notes.Add($"     {quoi} : {j.Etat}"); } }
            yield return Noter("ouverte", 4); int a = j.s.Tick; Main.Reduire(true); yield return Attendre(2.5f); int b = j.s.Tick; yield return Noter("réduite", 5); Verifier("réduite, la partie s'arrête", j.s.Tick == b, $"pas {a}, puis {b}, puis {j.s.Tick}");
            Main.Reduire(false); yield return Attendre(2); int c = j.s.Tick; yield return Noter("rouverte", 4); Verifier("rouverte, la partie reprend", j.s.Tick > c + 60, $"pas {c}, puis {j.s.Tick}"); File.WriteAllText(Path.Combine(dossier, "pas.txt"), j.s.Tick.ToString());
        }

        // Relance : ce que le scénario a laissé doit être là, puis on essaie la saison et la remise à zéro.
        IEnumerator Suite()
        {
            var l = File.ReadAllLines(Path.Combine(dossier, "laisse.txt")); yield return Attendre(0.3f); Verifier("la partie laissée revient", j.s.Tick >= int.Parse(l[0]) && j.s.Coins >= double.Parse(l[1], CultureInfo.InvariantCulture) && j.s.state.name == l[2] && j.s.state.served >= int.Parse(l[3]) && j.s.OpenCount >= int.Parse(l[4]), $"pas {l[0]} puis {j.s.Tick}, {l[1]} pièces puis {j.s.Coins}, « {j.s.state.name} »");
            yield return Attendre(1); if (Page == "retour") { yield return Bouton("act=garder"); yield return Attendre(0.4f); } yield return Photo("30-reprise");
            j.Essayer(Json.Copy(Session.Complete(j.s.site).state)); yield return Attendre(0.5f);
            yield return Bouton("page=usine"); yield return Attendre(0.4f); yield return Bouton("page=saison"); yield return Attendre(0.4f); Verifier("fiche Saison", Page == "saison", j.hud.TexteFiche); yield return Photo("31-saison"); yield return Bouton("act=saison"); yield return Attendre(0.8f); Verifier("nouvelle saison", j.s.state.season == 1 && j.s.state.zones == 1 && Page == null); yield return Photo("32-saison-2");
            yield return Bouton("page=reglages"); yield return Attendre(0.4f); yield return Bouton("act=demander"); yield return Attendre(0.3f); yield return Photo("33-reinitialiser"); yield return Bouton("act=reset"); yield return Attendre(0.6f); Verifier("réinitialiser", j.s.state.season == 0 && j.s.state.coins < 1000 && j.s.OpenCount == 3 && Page == null, $"pas {j.s.Tick}, {j.s.Coins} pièces, {j.s.OpenCount} ateliers, fiche {Page ?? "aucune"}");
        }

        Rect Boite(Emprise b, double x, double z) { var c = j.monde.cam; var (ex, ey) = c.Ecran(x, 0, z); return Rect.MinMaxRect((float)(ex + b.x0 * c.ppm), (float)(ey - b.y1 * c.ppm), (float)(ex + b.x1 * c.ppm), (float)(ey - b.y0 * c.ppm)); }
        // Le premier achat : la bulle désigne sa parcelle sans cacher un panneau ni la rampe des camions.
        void Repere()
        {
            int c = j.hud.Conseil; if (c < 0 || !j.hud.Lieu($"page=atelier:{c}", out _)) { Verifier("le repère laisse voir les panneaux et la rampe", false, "pas de repère"); return; }
            var r = j.hud.Racine.Q(className: "bulle").worldBound; var caches = new List<string>(); var cam = j.monde.cam;
            void Voir(string nom, double x, double z, double haut) { var a = cam.Ecran(x, haut / 2, z); float l = (float)(0.9 * cam.ppm), h = (float)(haut * 0.35 * cam.ppm); if (r.Overlaps(new Rect((float)a.x - l, (float)a.y - h, l * 2, h * 2))) caches.Add(nom); }
            for (int i = 0; i < j.s.frames.Length; i++) if (j.s.state.facilities[i].level == 0 && j.s.state.facilities[i].finishAt == 0 && j.s.site.facilities[i].zone < j.s.state.zones) { var p = j.s.frames[i].World(0, 4.6); Voir(j.s.site.facilities[i].id, p.x, p.z, 1.6); }
            Voir("rampe", Yard.Bays[0], -4, 1.2); Verifier("le repère laisse voir les panneaux et la rampe", caches.Count == 0, caches.Count == 0 ? $"{r.width:F0} × {r.height:F0} px" : "cachés : " + string.Join(", ", caches));
        }
        // Chaque fiche d'atelier et de quai : le sujet entier entre les compteurs et la fiche ; aucun cadran sous un élément de l'écran.
        IEnumerator Cadres()
        {
            var rates = new List<string>(); int n = 0; double marge = 99; j.hud.Fermer();
            for (int k = -1; k < j.s.frames.Length; k++)
            {
                j.hud.Ouvrir(k < 0 ? "quai" : "atelier", k); for (int i = 0; i < 30; i++) j.hud.ChaqueImage(0.05f); yield return null; yield return null; j.monde.cam.Avancer(1);
                var f = k < 0 ? null : j.s.frames[k]; var b = Boite(j.monde.Emprise(k), f?.x ?? 0, f?.z ?? 0); float haut = j.hud.Fiche.yMin, bas = 0; foreach (var c in new[] { "bourse", "but" }) { var e = j.hud.Racine.Q(className: c); if (e != null && e.resolvedStyle.display != DisplayStyle.None && e.resolvedStyle.visibility == Visibility.Visible) bas = Mathf.Max(bas, e.worldBound.yMax); }
                double m = Math.Min(Math.Min(b.yMin - bas, haut - b.yMax), Math.Min(b.xMin, j.monde.cam.w - b.xMax)); marge = Math.Min(marge, m); n++; if (m < 0) rates.Add($"{(k < 0 ? "quai" : j.s.site.facilities[k].id)} {m:F0} px");
            }
            Verifier("chaque fiche montre tout son sujet", rates.Count == 0, $"{n - rates.Count}/{n}, marge {marge:F1} px{(rates.Count > 0 ? " · " + string.Join(", ", rates) : "")}");
            j.hud.Fermer(); for (int i = 0; i < 30; i++) j.hud.ChaqueImage(0.05f); int vus = 0; rates.Clear();
            foreach (var (x, z, z0) in new[] { (0.0, 9.5, 1.0), (0, 41, 1), (20, 54, 1), (0, 26, 0.6), (0, 30, 1.8), (-6, 14, 2.4) })
            {
                j.monde.cam.Viser(x, z, j.monde.cam.H / 2, j.monde.cam.@base * z0); j.monde.cam.Avancer(1); j.monde.cam.moved = true; j.hud.Dessiner(); yield return null; for (int i = 0; i < 3; i++) { j.hud.ChaqueImage(0.01f); j.monde.Image(0.001, 1, Screen.width); }
                var l = j.monde.cadrans; vus += l.Count;
                foreach (var c in new[] { "bourse", "but", "b-carnet", "b-usine", "ticket", "rond", "offre", "bulle" }) { var e = j.hud.Racine.Q(className: c); if (e == null || e.panel == null || e.resolvedStyle.display == DisplayStyle.None) continue; foreach (var q in l) if (e.worldBound.Overlaps(new Rect((float)(q.x - q.r), (float)(q.y - q.r), (float)q.r * 2, (float)q.r * 2))) rates.Add($"cadran sous {c}"); }
                for (int a = 0; a < l.Count; a++) for (int b = 0; b < a; b++) if (Js.Hypot(l[a].x - l[b].x, l[a].y - l[b].y) < l[a].r + l[b].r) rates.Add("deux cadrans superposés");
            }
            Verifier("aucun cadran sous un bouton ni sur un autre", rates.Count == 0 && vus > 0, $"{vus} cadrans{(rates.Count > 0 ? " · " + string.Join(", ", rates.Distinct()) : "")}");
        }

        // ------------------------------------------------------------------ moments figés, comparés au web par Tests/comparer/poses.py
        IEnumerator Poses()
        {
            yield return Attendre(0.5f); j.arret = true; j.prefs.offres = true; j.Essayer(null);
            IEnumerator Pose(string nom) { for (int i = 0; i < 40; i++) { j.monde.Image(0.05, 1, Screen.width); j.hud.ChaqueImage(0.05f); } yield return Attendre(0.45f); yield return Photo(nom); File.WriteAllLines(Path.Combine(dossier, nom + ".txt"), Textes(j.hud.Racine)); }
            Passer(60); yield return Pose("p01-depart"); Repere();
            foreach (var (nom, page, k) in new[] { ("p02-atelier", "atelier", j.s.source), ("p03-usine", "usine", -1), ("p04-quai", "quai", -1), ("p05-carnet", "carnet", -1), ("p06-gains", "gains", -1), ("p07-reglages", "reglages", -1) }) { j.hud.Ouvrir(page, k); yield return Pose(nom); }
            j.hud.Fermer(); j.monde.cam.Recentrer(); j.s.state.coins = 1e9;
            for (int tour = 0; tour < 40; tour++) { for (int z = 1; z < 3; z++) j.s.Buy(j.s.QuoteOf(Kind.Zone, z)); for (int i = 0; i < j.s.site.facilities.Length; i++) foreach (var kind in new[] { Kind.Level, Kind.Speed, Kind.Fare }) if (tour < 25 || kind != Kind.Level) j.s.Buy(j.s.QuoteOf(kind, i)); if (tour % 4 == 0) j.s.Buy(j.s.QuoteOf(Kind.Parking)); Passer(10); }
            j.s.state.hintSeen = true; yield return Pose("p08-milieu"); j.monde.cam.Viser(0, 41, j.monde.cam.H * 0.42, j.monde.cam.@base); yield return Pose("p09-milieu-zone-2");
            j.Agir("max"); j.hud.Dessiner(); Passer(60); yield return Pose("p10-maximum"); j.monde.cam.Recentrer(); yield return Pose("p11-maximum-centre"); j.monde.cam.Viser(20, 54, j.monde.cam.H * 0.45, j.monde.cam.@base * 1.6); yield return Pose("p12-maximum-pres"); j.monde.cam.Viser(CameraRig.X0, CameraRig.Z0, j.monde.cam.H / 2, j.monde.cam.@base * 2.4); yield return Pose("p13-tres-pres");
            Verifier("moments figés", true, $"pas {j.s.Tick}"); yield return Cadres();
        }
    }
}
