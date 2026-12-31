// Démarrage, boucle, gestes sur la ville, sauvegarde. Port de js/main.js.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ClesEnMain
{
    public sealed class Main : MonoBehaviour, IJeu
    {
        [Serializable] sealed class Garde { public double musique = 40, effets = 70; public bool reduit, grand, particules = true, essai; }
        sealed class Doigt { public Vector2 p, p0; }
        public Shader fragments, enseigne; public StyleSheet style; public PanelSettings panneau;

        public Session s { get; private set; } public Reglages reglages { get; } = new Reglages(); public bool essai { get; private set; } public int client { get; private set; }
        public World ville; public CameraRig cam; public Overlay calque; public Sound son; public Hud hud; public Gl rendu; public readonly Cadence cadence = new Cadence(); public readonly List<Repere> reperes = new List<Repere>(); public Repere? guide;
        public static Func<double> utc = () => (DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds; public static string dossier; public static bool essais;     // essais : -capture

        IMagasin magasin; Archive archive; bool ecrit = true, bloque, arret, cachee; int sauve; double qualite = 1, lent, cumul, quart, touche; float finesse; int lw, lh; VisualElement racine, voile; char lettre; bool pret;

        void Awake()
        {
            Application.runInBackground = true; QualitySettings.vSyncCount = 1; dossier ??= Application.persistentDataPath; if (GetComponent<Capture>() is Capture c) c.Preparer();
        }
        void Start()
        {
            // La commande donne la taille en points, comme une fenêtre de navigateur ; Unity compte en points physiques.
            finesse = Fenetre.Finesse; var args = Environment.GetCommandLineArgs(); int L(string n) { int i = Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int v) ? v : 0; } int w = L("-screen-width"), h = L("-screen-height");
            if (finesse > 1 && !Screen.fullScreen) { if (w > 0 && h > 0) Screen.SetResolution((int)(w * finesse), (int)(h * finesse), false); else if (Screen.width < 700) Screen.SetResolution((int)(Screen.width * finesse), (int)(Screen.height * finesse), false); }
            Polices.Charger(); var doc = GetComponent<UIDocument>(); doc.panelSettings = panneau; racine = new VisualElement { name = "racine" }; racine.styleSheets.Add(style); racine.AddToClassList("racine"); if (Polices.ronde != null) racine.style.unityFontDefinition = FontDefinition.FromSDFFont(Polices.ronde); doc.rootVisualElement.Add(racine);
            magasin = new MagasinDossier(dossier); try { magasin.Ecrire("cles-en-main/essai-ecriture", "1"); magasin.Oter("cles-en-main/essai-ecriture"); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { bloque = true; magasin = new MagasinMemoire(); }
            LireReglages(); rendu = new Gl(fragments, enseigne); ville = new World(rendu); cam = new CameraRig(); calque = new Overlay(); racine.Add(calque); son = GetComponent<Sound>(); son.Demarrer(reglages);
            essai = reglages.essai; archive = new Archive(magasin, essai ? "essai" : "normal"); Charger(); hud = new Hud(this, racine); Appliquer(); Taille(); Gestes(); cam.Rentrer(); cam.Poser(); pret = true;
            Accueillir(); if (archive.illisible) hud.Dire("Sauvegarde illisible : une copie est gardée"); if (bloque) hud.Dire("La sauvegarde est impossible dans ce dossier");
            if (Keyboard.current != null) Keyboard.current.onTextInput += c => lettre = c;
        }
        void LireReglages()
        {
            var g = new Garde { reduit = Fenetre.Calme }; try { string t = magasin.Lire("cles-en-main/reglages"); if (!string.IsNullOrEmpty(t)) JsonUtility.FromJsonOverwrite(t, g); } catch (Exception e) when (e is IOException || e is ArgumentException || e is UnauthorizedAccessException) { Debug.Log("Réglages illisibles : " + e.Message); }
            var r = reglages; r.musique = Math.Max(0, Math.Min(100, g.musique)); r.effets = Math.Max(0, Math.Min(100, g.effets)); r.reduit = g.reduit; r.grand = g.grand; r.particules = g.particules; r.essai = g.essai;
        }
        public void Garder() { var r = reglages; try { magasin.Ecrire("cles-en-main/reglages", JsonUtility.ToJson(new Garde { musique = r.musique, effets = r.effets, reduit = r.reduit, grand = r.grand, particules = r.particules, essai = r.essai })); } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { Debug.Log("Réglages non enregistrés : " + e.Message); } }
        public void Appliquer() { racine.EnableInClassList("grand", reglages.grand); ville.reduit = reglages.reduit; ville.effets = reglages.particules; }

        // ---------------------------------------------------------------- partie
        static uint Graine() => (uint)(new System.Random(Guid.NewGuid().GetHashCode()).NextDouble() * 4e9) + 1;
        void Brancher(Session n) { s = n; s.illimite = essai || s.vitrine; s.Ecouter(Entendre); cam.quartiers = s.e.quartiers; Peindre(); client = 0; cam.suit = null; if (hud != null) { hud.Oublier(); hud.Poser(); } }
        void Charger() { Brancher(archive.Lire(e => new Session(e)) ?? new Session(null, Graine())); if (s.e.portefeuille.offre == "tele" && !s.e.vehicules.Any(v => v.t == "tele")) s.Television(true); }
        public void Accueillir() { if (s.vitrine) return; double g = s.Absence(utc()); if (s.e.portefeuille.@base != 0) hud.Ouvrir(new Page { t = "retour" }); else if (g != 0) hud.Dire("Pendant ton absence · +" + Pages.Argent(g)); Sauver(); }
        public void Sauver() { if (s == null || s.vitrine || arret) return; s.Marquer(utc()); ecrit = archive.Ecrire(s.e); sauve = 0; }
        public string etatSauvegarde => s.vitrine ? "Vitrine non enregistrée" : bloque ? "Sauvegarde impossible dans ce dossier" : !ecrit ? "Échec de la dernière sauvegarde" : "Partie enregistrée sur cet appareil";
        public void Profil(bool e) { Sauver(); essai = reglages.essai = e; Garder(); archive = new Archive(magasin, e ? "essai" : "normal"); Charger(); s.Absence(utc()); Sauver(); }
        public void Vitrine() { if (s.vitrine) { archive = new Archive(magasin, essai ? "essai" : "normal"); Charger(); s.Marquer(utc()); } else { Sauver(); Brancher(Session.Complete(s.e)); } cam.Rentrer(); }
        public void Effacer() { if (s.vitrine) Vitrine(); archive.Effacer(); Brancher(new Session(null, Graine())); Sauver(); hud.Fermer(); cam.Rentrer(); }
        public void VilleNeuve() { cam.quartiers = s.e.quartiers; client = 0; cam.suit = null; hud.Oublier(); Peindre(); son.Effet("fete"); hud.Dire(Site.villes[s.e.ville % Site.villes.Length] + " · Commissions +" + Js.Nombre(s.e.ville * Site.villeGains) + " %"); cam.Rentrer(); Sauver(); }
        // La même partie ouverte dans une autre fenêtre du jeu : on arrête celle-ci au lieu d'écraser l'autre.
        bool Ailleurs() { for (int i = 0; i < 2; i++) { try { string t = magasin.Lire(archive.cle + i); if (t == null || !t.StartsWith("CLES1 ")) continue; var q = t.Substring(6, Math.Min(24, t.Length - 6)).Split(' '); if (long.TryParse(q[0], out long r) && r > archive.revision) return true; } catch (Exception e) when (e is IOException || e is UnauthorizedAccessException) { } } return false; }
        void Doublon()
        {
            arret = true; son.Pause(true); voile = new VisualElement { name = "voile" }; voile.AddToClassList("plein-ecran"); var t = new TextElement { text = "Partie ouverte ailleurs" }; t.AddToClassList("titre"); voile.Add(t); var b = new Bouton(null) { focusable = true }; b.Add(new TextElement { text = "Reprendre ici" }); voile.Add(b); racine.Add(voile);
            void Reprendre() { voile.RemoveFromHierarchy(); arret = false; hud.Fermer(); archive = new Archive(magasin, essai ? "essai" : "normal"); Charger(); son.Pause(false); cam.Rentrer(); Accueillir(); }
            b.RegisterCallback<PointerUpEvent>(e => Reprendre()); b.RegisterCallback<NavigationSubmitEvent>(e => Reprendre());
        }
        public string couleur => Array.Find(Wallet.COULEURS, c => c.id == s.e.portefeuille.couleur).teinte;
        public void Peindre() => ville.Enseigne(string.IsNullOrEmpty(s.e.nom) ? "Clés en Main" : s.e.nom, couleur);
        static readonly double[][] VUES = { new double[] { 0, 0 }, new double[] { 40, -16 }, new double[] { -52, -18 }, new double[] { 14, -66 } };
        public void Achete(Devis d) { sauve = Math.Max(sauve, 9); if (d.quoi == "quartier") { int q = s.e.quartiers; cam.quartiers = q; hud.Fermer(); cam.Aller(VUES[q - 1][0], VUES[q - 1][1], .62); son.Effet("fete"); } else if (d.quoi == "niveau") Revoir(d.i); else if (d.quoi != "parking") ville.Bondir(d.i); }
        // Un lieu qui grandit sous sa fiche ouverte reste montré en entier, sauf si l'on a bougé la vue.
        void Revoir(int i) { var p = hud?.page; if (p != null && p.t == "lieu" && p.i == i && cam.sujet != null) cam.Viser(ville.Cadre(s, i)); }

        void Entendre(string t, Nouvelle d)
        {
            var v = ville;
            if (t == "vente") { v.Jet("piece", 11, 5.5, 1.5, 7, haut: 5, force: 1.6, vie: 1, g: 12, e: .9, etale: .05); if (Proche(11, 0)) son.Effet("vente"); }
            else if (t == "coeur") { var u = Site.lieux[d.lieu].unites[d.unite]; v.Jet("coeur", u.porte[0], Math.Max(0, u.etage) * 2.8 + 2.6, u.porte[1] + 1.4, 5, haut: 2.3, force: .8, vie: 1.5, g: 1, etale: .12); }
            else if (t == "doute") { if (Proche(d.client.x, d.client.z)) son.Effet("doute"); }
            else if (t == "ouvert") { Revoir(d.lieu); v.Bondir(d.lieu); v.Fete(d.lieu); son.Effet("fete"); }
            else if (t == "objectif") { hud.Dire(d.nom + " · +" + Pages.Argent(d.prime)); son.Effet("fete"); sauve = 9; }
        }
        bool Proche(double x, double z) => cam.c != null && cam.Visible(x, z, 2) && cam.zoom > cam.@base * .5;

        // ---------------------------------------------------------------- gestes sur la ville
        void Taille()
        {
            lw = Screen.width; lh = Screen.height; finesse = Fenetre.Finesse; panneau.scaleMode = PanelScaleMode.ConstantPixelSize; panneau.scale = finesse; double w = lw / finesse, h = lh / finesse, d = Math.Min(2, Math.Min(finesse, Math.Max(1, Math.Sqrt(2.4e6 / (w * h))))) * qualite;
            rendu.Taille((int)Math.Round(w * d), (int)Math.Round(h * d)); cam.Taille(w, h); hud.Taille((float)w, (float)h); racine.EnableInClassList("etroit", w < 380);
        }
        void Gestes()
        {
            Fenetre.Ecouter();
            var c = calque; var D = new Dictionary<int, Doigt>(); var trace = new List<(double t, float x, float y)>(); bool bouge = false; double ecart = 0; double T() => Time.realtimeSinceStartupAsDouble;
            double Ecart() { var l = D.Values.ToList(); return Vector2.Distance(l[0].p, l[1].p); }
            c.RegisterCallback<PointerDownEvent>(e => { if (arret) return; c.CapturePointer(e.pointerId); D[e.pointerId] = new Doigt { p = e.position, p0 = e.position }; cam.elanX = cam.elanY = 0; if (D.Count == 1) bouge = false; else { bouge = true; ecart = Ecart(); } trace.Clear(); });
            c.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!D.TryGetValue(e.pointerId, out var p)) return; Vector2 q = e.position, d = q - p.p;
                if (D.Count == 1) { if (!bouge && Vector2.Distance(q, p.p0) < 7) return; if (!bouge) { bouge = true; Suivre(0); } cam.Glisser(d.x, d.y); trace.Add((T(), d.x, d.y)); }
                p.p = q; if (D.Count == 2) { var l = D.Values.ToList(); double n = Ecart(); cam.Glisser(d.x / 2, d.y / 2); if (ecart > 0) cam.Zoomer(n / ecart, (l[0].p.x + l[1].p.x) / 2, (l[0].p.y + l[1].p.y) / 2); ecart = n; Suivre(0); }
            });
            void Lever(int id, Vector2 q, bool leve)
            {
                bool la = D.Remove(id); if (c.HasPointerCapture(id)) c.ReleasePointer(id); if (!la || D.Count > 0 || !leve) return; if (!bouge) { Toucher(q.x, q.y); return; }
                double t = T(); var r = trace.Where(k => t - k.t < .09).ToList(); if (r.Count > 1) { double k = 1 / Math.Max(.03, t - r[0].t); cam.elanX = r.Sum(a => a.x) * k; cam.elanY = r.Sum(a => a.y) * k; }
            }
            c.RegisterCallback<PointerUpEvent>(e => Lever(e.pointerId, e.position, true)); c.RegisterCallback<PointerCancelEvent>(e => Lever(e.pointerId, e.position, false));
            // un cran de molette vaut 3 ici et une centaine de points dans un navigateur, bornée à 60
            c.RegisterCallback<WheelEvent>(e => { if (arret) return; cam.Zoomer(Math.Exp(-Math.Max(-60, Math.Min(60, e.delta.y * 20)) * .004), e.mousePosition.x, e.mousePosition.y); e.StopPropagation(); });
        }
        // Pincement du trackpad : même zoom que deux doigts sur un écran, à l'endroit du pointeur. Rien si une fiche ou un bouton est dessous.
        void Pincer()
        {
            double g = Fenetre.Pincement(); if (g == 0) return; var m = Mouse.current?.position.ReadValue() ?? default; var q = new Vector2(m.x, lh - m.y) / panneau.scale;
            if (q.x < 0 || q.y < 0 || q.x > cam.w || q.y > cam.h) q = new Vector2((float)cam.w / 2, (float)cam.h / 2); var sur = racine.panel.Pick(q); if (sur == calque || calque.Contains(sur)) cam.Zoomer(Math.Exp(Math.Max(-.5, Math.Min(.5, g))), q.x, q.y);
        }
        void Clavier(double dt)
        {
            var k = Keyboard.current; char l = lettre; lettre = '\0'; if (k == null) return; var f = racine.focusController?.focusedElement; if (f is Curseur || f is TextField || (f as VisualElement)?.GetFirstAncestorOfType<TextField>() != null) return;
            int x = (k.leftArrowKey.isPressed ? 1 : 0) - (k.rightArrowKey.isPressed ? 1 : 0), y = (k.upArrowKey.isPressed ? 1 : 0) - (k.downArrowKey.isPressed ? 1 : 0);
            if (x == 0 && y == 0) touche = 0; else { bool neuf = touche == 0; touche += dt > 0 ? dt : 1e-3; if (neuf || touche > .5) { if (!neuf) touche -= 1 / 30.0; Suivre(0); cam.Glisser(x * 60, y * 60); } }
            if (k.escapeKey.wasPressedThisFrame) hud.Fermer(); if (l == '+' || l == '=') cam.Zoomer(1.15, cam.w / 2, cam.h / 2); else if (l == '-') cam.Zoomer(.87, cam.w / 2, cam.h / 2);
        }
        public void Toucher(double x, double y)
        {
            if (hud.page == null && calque.SurConseil(x, y)) { hud.Voir(0); return; }
            int z = calque.Sous(x, y);
            if (z != 0) { var c = s.e.clients.Find(k => k.id == z); bool? r = s.Negocier(z, cadence.Part); if (r != null) { son.Effet(r.Value ? "reussi" : "rate"); if (r.Value && c != null) ville.Jet("confetti", c.x, 3, c.z, 18, haut: 5, force: 2.5); } return; }
            if (hud.page == null && cam.zoom > cam.@base * .6)
            {
                int m = 0; double d = 18; foreach (var c in s.e.clients) { if (double.IsNaN(c.x) || c.ph == "trajet" || c.ph == "visite" || c.ph == "signe") continue; cam.Ecran(c.x, 1, c.z, out double px, out double py); double l = Js.Hypot(px - x, py - y); if (l < d) { d = l; m = c.id; } }
                if (m != 0) { Suivre(m); son.Effet("touche"); return; }
            }
            var v = cam.Toucher(x, y, ville.volumes); var o = hud.page; if (v != null && !(o != null && o.t == "lieu" && o.i == v.lieu)) hud.Voir(v.lieu); else if (o != null) hud.Fermer();
        }
        public void Suivre(int id)
        {
            client = id; if (id == 0) { cam.suit = null; return; }
            cam.vzoom = Math.Max(cam.vzoom, cam.@base * 1.25);
            cam.suit = () =>
            {
                var c = s.e.clients.Find(k => k.id == client); if (c == null) { client = 0; return null; }
                if (c.ph == "trajet") { var v = s.e.vehicules.Find(k => k.id == c.voiture); if (v != null) return new[] { v.x, v.z }; }
                if (c.ph == "visite") return Site.lieux[c.lieu].unites[c.unite].porte; return new[] { double.IsNaN(c.x) ? 0 : c.x, double.IsNaN(c.z) ? 0 : c.z };
            };
        }

        // ---------------------------------------------------------------- boucle
        void Seconde()
        {
            if (s.vitrine) return; if (Ailleurs()) { Doublon(); return; } var p = s.e.portefeuille; Wallet.Seconde(p, utc());
            if (hud.page == null) { string r = Wallet.Carte(p, s.ParMinute, s.e.car == null && !s.e.vehicules.Any(v => v.t == "car")); if (r == "debut" && p.offre == "tele") s.Television(true); if (r == "fin") s.Television(false); }
            if (++sauve >= 10) Sauver();
        }
        void Marquer()                                          // pastilles vertes : ce qu'on peut améliorer maintenant
        {
            reperes.Clear(); var e = s.e; if (s.illimite) { guide = null; return; }
            if (e.equipe == 1 && e.gagne < 4000 && !e.lieux.Any(l => l.a > 1 || l.b > 1)) { guide = string.IsNullOrEmpty(s.Deviser("equipe", 0).refus) ? new Repere { x = -1, y = 5, z = 0 } : (Repere?)null; return; }
            guide = null;
            for (int i = 0; i < Site.lieux.Length; i++)
            {
                var l = Site.lieux[i]; if (l.quartier >= e.quartiers || e.lieux[i].fin != 0 || !Pages.Pret(s, i)) continue; var c = ville.volumes.Find(k => k.lieu == i)?.cadre ?? l.cadre;
                reperes.Add(e.lieux[i].niveau > 0 ? new Repere { x = l.role == "bien" ? Enumerable.Range(0, e.unites[i].Count).Min(k => l.unites[k].porte[0]) : c[0] + 1.5, y = Math.Min(c[4], 8) + .6, z = (c[2] + c[5]) / 2 } : new Repere { x = (c[0] + c[3]) / 2, y = .6, z = c[5] });
            }
            if (Pages.Pret(s, -1)) { Layout.Lot(e.parking, out _, out _, out _, out double sortie); reperes.Add(new Repere { x = sortie - 1, y = .8, z = 33 }); }
        }
        void Update()
        {
            if (!pret) return; if (Screen.width != lw || Screen.height != lh || Fenetre.Finesse != finesse) Taille(); if (arret) return;
            bool c = !essais && Fenetre.Cachee; if (c != cachee) { cachee = c; if (c) { Sauver(); son.Pause(true); QualitySettings.vSyncCount = 0; Application.targetFrameRate = 5; } else { Application.targetFrameRate = -1; QualitySettings.vSyncCount = 1; son.Pause(false); Accueillir(); return; } } if (cachee) return;
            double dt = Math.Min(.25, Time.unscaledDeltaTime); Clavier(dt); Pincer(); cadence.Avancer(dt, false, s.Pas); cumul += dt; if (cumul >= 1) { cumul -= 1; Seconde(); if (arret) return; }
            quart += dt; if (quart > .25) { quart = 0; Marquer(); hud.Poser(); }
            double avant = Time.realtimeSinceStartupAsDouble; cam.Avancer(dt, !reglages.reduit || cam.suit != null); ville.Dessiner(s, cam, dt, cadence.Part); calcul += ((Time.realtimeSinceStartupAsDouble - avant) * 1000 - calcul) * .05; calque.Dessiner(s, cam, cadence.Part, reperes, hud.page != null, hud.page != null ? null : guide, reglages.reduit, ville.t); hud.Image(dt);
            // Trop lent pendant trois secondes : on réduit la finesse plutôt que la fluidité.
            if (dt > 0 && dt < .12) { lent = dt > .026 ? lent + dt : Math.Max(0, lent - dt * 2); if (lent > 3 && qualite > .55) { qualite *= .8; lent = 0; Taille(); } }
        }
        public double Qualite => qualite; public double calcul;            // millisecondes de calcul par image pour composer la ville
        void OnRenderImage(RenderTexture avant, RenderTexture apres) { if (rendu?.Image != null) Graphics.Blit(rendu.Image, apres); }
        void OnApplicationQuit() { if (pret) Sauver(); pret = false; }
        void OnDestroy() => rendu?.Dispose();
    }
}
