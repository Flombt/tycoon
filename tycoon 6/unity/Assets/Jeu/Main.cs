// Port de js/main.js : assemble session, monde, HUD, son et sauvegarde. C'est le seul fichier qui connaît tout le monde.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Trone
{
    public sealed class Main : MonoBehaviour
    {
        const string REGLAGES = "trone/reglages", PROPRIETAIRE = "trone/proprietaire";
        public const float MOLETTE = 20f / 3;      // Input System donne 0,05 par pixel de pavé tactile, UI Toolkit triple : on retrouve les pixels du navigateur
        public Camera vue; public Material monde3d; public PanelSettings panneau; public StyleSheet style;

        public Session s; public Monde monde; public Hud hud; public Sound son; public Prefs prefs = new Prefs();
        public BoostOffer devis; public bool confirme; public double video;
        IStorage disque; RevisionStore archive; Session enPause; string jeton; bool sansDisque, recupere, perdu, averti, cache; int ticketVideo, secondes;
        double reste, horloge; float vuA; (double, double, double)? retourVue; VisualElement ecran, toile; float dpr = 1; Vector2Int taille;
        public IStorage Disque => disque; public VisualElement Ecran => ecran; public float Dpr => dpr;
        // Pour les essais : une horloge et un dossier de sauvegarde à part.
        public static string dossier; public static Func<double> utc = () => Math.Floor((DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds); public bool arret;

        void Awake()
        {
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 1; QualitySettings.antiAliasing = 4;
            Fenetre(); if (Array.IndexOf(Environment.GetCommandLineArgs(), "-capture") >= 0) Capture.Preparer(this);
            try { Demarrer(); }
            catch (Exception e) { Debug.LogException(e); enabled = false; if (ecran == null) Interface(); ecran.Clear(); var d = new VisualElement(); d.AddToClassList("panne"); d.Add(new Label("Le jeu n’a pas pu démarrer : " + e.Message)); ecran.Add(d); }
        }
        static bool CalmeVoulu() { var a = Environment.GetCommandLineArgs(); int k = Array.IndexOf(a, "-calme"); return k >= 0 && k + 1 < a.Length ? a[k + 1] == "1" : !Capture.Active && Systeme.Calme; }
        void Interface()
        {
            var doc = gameObject.AddComponent<UIDocument>(); doc.panelSettings = panneau; ecran = new VisualElement { name = "jeu" }; ecran.AddToClassList("racine"); ecran.styleSheets.Add(style); ecran.style.unityFontDefinition = new FontDefinition { fontAsset = Polices.De(600) };
            doc.rootVisualElement.Add(ecran); doc.rootVisualElement.pickingMode = PickingMode.Ignore; ecran.pickingMode = PickingMode.Ignore; toile = new VisualElement { name = "vue" }; toile.AddToClassList("plein-ecran"); ecran.Add(toile);
        }
        void Demarrer()
        {
            disque = new Disque(dossier ?? Application.persistentDataPath);
            try { disque.Set("trone/essai-ecriture", "1"); disque.Remove("trone/essai-ecriture"); } catch (Exception) { disque = new Memoire(); sansDisque = true; }
            string garde = disque.Get(REGLAGES); prefs = Prefs.Relire(garde); if (string.IsNullOrEmpty(garde)) prefs.calme = CalmeVoulu();      // au premier lancement seulement : un réglage déjà gardé l’emporte
            Systeme.Ecouter();
            jeton = Guid.NewGuid().ToString("N"); disque.Set(PROPRIETAIRE, jeton);
            Interface(); son = gameObject.AddComponent<Sound>(); son.prefs = prefs; monde = new Monde(vue, monde3d); monde.finSuivi = () => { son.Jouer("vente"); monde.cam.Recentrer(); };
            Taille(); Charger(); hud = new Hud(ecran, this); Appliquer(); Brancher();
            if (recupere) hud.Annoncer("Sauvegarde précédente rétablie"); else if (sansDisque) hud.Annoncer("Sauvegarde indisponible sur ce disque");
            Accueillir(); hud.Dessiner();
        }

        // ------------------------------------------------------------------ parties et sauvegardes
        void Charger()
        {
            bool illimite = prefs.illimite; archive = new RevisionStore(disque, illimite ? "trone/essai" : "trone/normal");
            var lue = archive.Load(d => new Session(Site.Courant, d, illimite)); recupere = archive.Recovered; Lier(lue ?? new Session(Site.Courant, null, illimite)); s.CreditAbsence(utc());
        }
        void Lier(Session session) { s = session; s.Taire(); s.state.reducedMotion = prefs.calme; s.state.wallet.quiet = !prefs.offres; monde.Lier(s); s.On(Entendre); }
        // L'appui sur « Sauvegarder » (demande) reçoit toujours une réponse ; les sauvegardes automatiques ne préviennent qu'une fois.
        public bool Sauver(bool demande = false)
        {
            const string AILLEURS = "Pas sauvegardé : partie ouverte dans une autre fenêtre";
            bool Dire(string t, bool deja) { if (demande || !deja) hud.Annoncer(t); return false; }
            if (s.showcase) return Dire("Démonstration jamais sauvegardée. Ta partie t’attend, intacte", true);
            if (perdu) return Dire(AILLEURS, true);
            try
            {
                string qui = disque.Get(PROPRIETAIRE); if (string.IsNullOrEmpty(qui)) disque.Set(PROPRIETAIRE, jeton); else if (qui != jeton) { perdu = true; return Dire(AILLEURS, false); }
                s.state.lastUtc = Math.Max(s.state.lastUtc, utc()); archive.Save(s.state);
            }
            catch (Exception e) { Debug.LogWarning("Sauvegarde impossible : " + e.Message); bool deja = averti; averti = true; return Dire("Sauvegarde impossible", deja); }
            averti = false; if (sansDisque) return Dire("Sauvegarde indisponible sur ce disque", true);      // gardée en mémoire seulement : elle ne survivra pas au jeu
            if (demande) hud.Annoncer("Partie sauvegardée"); return true;
        }
        void Accueillir() { if (s.state.wallet.baseCash > 0) hud.Ouvrir("retour"); }
        void Entendre(string k, Signal d)
        {
            if (k == "opened") son.Jouer(d.parking ? "achat" : "ouverture");
            if (k == "goal") { son.Jouer("objectif"); hud?.Annoncer(N.Ic("piece"), N.T("", d.goal.label, 800), N.Nb("", "+" + Pages.Nb(d.goal.reward), 800)); }
            if (k == "sale") son.Jouer("vente"); if (k == "cycle" && s.site.facilities[d.index].id == "essai") son.Jouer("chasse");
        }

        // ------------------------------------------------------------------ actions du HUD
        public bool Acheter(string cle)
        {
            var c = cle.Split(':'); var kind = (Kind)Enum.Parse(typeof(Kind), c[0], true); int k = int.Parse(c[1]); var q = s.QuoteOf(kind, k); if (!s.Buy(q)) return false; s.state.hintSeen = true;
            son.Jouer("achat"); if (kind == Kind.Level && q.level == 0 && hud.page?.nom == "usine") Focaliser("atelier", k);
            if (kind == Kind.Zone) { hud.Fermer(); var m = monde.cam; m.Viser(k == 1 ? 0 : 20, k == 1 ? 41 : 52, m.H * 0.42, m.@base); m.moved = true; }
            return true;
        }
        public bool Agir(string act)
        {
            var c = act.Split(':'); string b = c.Length > 1 ? c[1] : null; var st = s.state; var w = st.wallet; void Clic() => son.Jouer("clic");
            switch (c[0])
            {
                case "fermer": if (hud.page?.nom == "video") return false; Clic(); if (hud.page?.nom == "retour") Wallet.Collect(st, w.ticket, 1); hud.Fermer(); break;
                case "centrer": case "lacher": Clic(); monde.cam.Recentrer(); break;
                case "suivre": { int i = int.Parse(b); var l = st.items.FindAll(o => o.at == i && !s.Where(o).hidden); var n = l.Count > 0 ? l : s.belt; if (n.Count == 0) return false; Clic(); var it = n[n.Count / 2]; hud.Fermer(); monde.cam.suivi = it.id; monde.cam.moved = true; break; }
                case "boost": if (!s.BuyBoost(devis)) return false; son.Jouer("achat"); break;
                case "echange": if (!Wallet.Echanger(st, int.Parse(b), s.StandardMinute)) return false; son.Jouer("achat"); break;
                case "pack": if (!s.unlimited || s.showcase) return false; w.gems += int.Parse(b); son.Jouer("achat"); break;
                case "cadeau": if (!Wallet.ClaimGift(w)) return false; son.Jouer("objectif"); break;
                case "offre": if (!Wallet.Redeem(st, w.offer, w.shownAt)) return false; son.Jouer("objectif"); break;
                case "refuser": Clic(); Wallet.Dismiss(w); break;
                case "garder": Wallet.Collect(st, w.ticket, 1); Clic(); hud.Fermer(); break;
                case "tripler": if (!Wallet.Collect(st, w.ticket, 3)) return false; son.Jouer("objectif"); hud.Fermer(); break;
                case "video": Clic(); video = 5; ticketVideo = w.ticket; hud.Ouvrir("video"); break;
                case "couper": Clic(); video = 0; hud.Ouvrir("retour"); break;
                case "saison": if (!s.StartSeason()) return false; son.Jouer("ouverture"); hud.Fermer(); Lier(s); monde.cam.Recentrer(); Sauver(); break;
                case "pref": { var p = prefs; switch (b) { case "calme": p.calme = !p.calme; break; case "grand": p.grand = !p.grand; break; case "particules": p.particules = !p.particules; break; case "illimite": p.illimite = !p.illimite; break; case "offres": p.offres = !p.offres; break; } Clic(); if (b == "illimite") ChangerProfil(); Appliquer(); break; }
                case "vol": { int d = int.Parse(c[2]); if (b == "musique") prefs.musique = Mathf.Clamp(prefs.musique + d, 0, 100); else prefs.effets = Mathf.Clamp(prefs.effets + d, 0, 100); Appliquer(); Clic(); break; }
                case "max": Vitrine(); break;
                case "sauver": if (!Sauver(true)) return false; Clic(); break;
                case "aide": Clic(); st.hintSeen = false; hud.Fermer(); monde.cam.Recentrer(); break;
                case "demander": Clic(); confirme = true; break; case "annuler": Clic(); confirme = false; break;
                case "reset":
                    {
                        if (s.showcase) return false; var n = Session.Recommencer(s); n.state.lastUtc = utc();
                        confirme = false; Lier(n); hud.Fermer(); monde.cam.Recentrer(); Sauver(); son.Jouer("ouverture"); break;
                    }
            }
            return true;
        }
        public void Essayer(State etat) => Lier(new Session(Site.Courant, etat));      // pour les essais : jouer un état donné
        void ChangerProfil() { if (s.showcase) enPause = null; else { prefs.illimite = !prefs.illimite; Sauver(); prefs.illimite = !prefs.illimite; } Charger(); monde.cam.Recentrer(); }
        void Vitrine()      // « Tout au maximum » : la partie réelle attend, intacte, et revient au second appui
        {
            son.Jouer("ouverture");
            if (s.showcase) { var a = enPause; enPause = null; if (a != null) { Lier(a); a.CreditAbsence(utc()); } else Charger(); } else { Sauver(); enPause = s; Lier(Session.Complete(Site.Courant)); }
            hud.Fermer(); monde.cam.Recentrer(); if (s.showcase) { monde.cam.Zoomer(0.72); monde.cam.Viser(5, 24, monde.cam.H / 2, monde.cam.ppm); }
        }
        public void Renommer(string t) { t = System.Text.RegularExpressions.Regex.Replace(t, @"\s+", " ").Trim(); if (t.Length > 22) t = t.Substring(0, 22); if (t != "") s.state.name = t; hud.Dessiner(); }
        void Appliquer()
        {
            try { disque.Set(REGLAGES, Json.Write(prefs)); } catch (Exception e) { Debug.LogWarning("Réglages non écrits : " + e.Message); }
            ecran.EnableInClassList("grand", prefs.grand); ecran.EnableInClassList("calme", prefs.calme); monde.particules = prefs.particules; s.state.reducedMotion = prefs.calme; var w = s.state.wallet; w.quiet = !prefs.offres; if (!prefs.offres) Wallet.Dismiss(w); son.Volumes();
        }
        public bool OffreVisible => !s.showcase && s.state.wallet.offer != "";
        public void Focaliser(string page, int k = -1)
        {
            var m = monde.cam; monde.selected = page == "atelier" ? k : -1;
            if (page != "atelier" && page != "quai") { if (retourVue != null && page == null) { (m.tx, m.tz, m.tp) = retourVue.Value; retourVue = null; } return; }
            retourVue = retourVue ?? (m.tx, m.tz, m.tp); m.suivi = 0;
            int n = page == "quai" ? -1 : k; var f = n < 0 ? null : s.frames[n]; m.Cadrer(monde.Emprise(n), f?.x ?? 0, f?.z ?? 0, Math.Max(150, hud.Sommet()));
        }

        // ------------------------------------------------------------------ gestes sur la carte
        readonly Dictionary<int, Vector2> doigts = new Dictionary<int, Vector2>(); double ecart, bouge; float tape; int tapeImage; Touche vise; (double x, double z, double ppm) vueAvant;
        (double d, double x, double y) Deux() { var l = new List<Vector2>(doigts.Values); return ((l[0] - l[1]).magnitude, (l[0].x + l[1].x) / 2, (l[0].y + l[1].y) / 2); }
        void Brancher()
        {
            var c = toile;
            c.RegisterCallback<PointerDownEvent>(e => { (ecran.focusController?.focusedElement as VisualElement)?.Blur(); son.Eveiller(); c.CapturePointer(e.pointerId); doigts[e.pointerId] = e.position; if (doigts.Count == 1) { bouge = 0; tape = Time.realtimeSinceStartup; tapeImage = Time.frameCount; vise = Viser(e.position.x, e.position.y); } if (doigts.Count == 2) { ecart = Deux().d; bouge = 99; } });
            c.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (!doigts.TryGetValue(e.pointerId, out var o)) return; Vector2 n = e.position, d = n - o;
                if (doigts.Count == 1) { bouge += d.magnitude; if (bouge > 8) { retourVue = null; monde.cam.Glisser(d.x, d.y); } doigts[e.pointerId] = n; return; }
                var a = Deux(); doigts[e.pointerId] = n; var b = Deux(); monde.cam.Glisser(b.x - a.x, b.y - a.y); if (ecart > 0) monde.cam.Zoomer(b.d / ecart, b.x, b.y); ecart = b.d;
            });
            c.RegisterCallback<PointerUpEvent>(e => { bool tenait = doigts.Remove(e.pointerId); c.ReleasePointer(e.pointerId); if (tenait && bouge <= 8 && doigts.Count == 0 && (Time.realtimeSinceStartup - tape < 0.6f || Time.frameCount - tapeImage <= 2)) Toucher(vise); });      // images très lentes : un appui bref peut durer deux images
            c.RegisterCallback<PointerCancelEvent>(e => doigts.Remove(e.pointerId));
            c.RegisterCallback<WheelEvent>(e => { retourVue = null; monde.cam.Zoomer(Math.Exp(-Js.Clamp(e.delta.y * MOLETTE, -120, 120) * 0.0022), e.mousePosition.x, e.mousePosition.y); });
        }
        // Deux doigts écartés sur le trackpad : la vue grossit sous le pointeur, sauf au-dessus d’une fiche ou d’un bouton.
        void Pincer()
        {
            double g = Systeme.Pincement(); var m = Mouse.current; if (g == 0 || m == null) return; var q = m.position.ReadValue(); var p = new Vector2(q.x / Dpr, (Screen.height - q.y) / Dpr);
            if (hud.SurCarte(p)) { retourVue = null; monde.cam.Zoomer(Math.Exp(Js.Clamp(g, -0.5, 0.5)), p.x, p.y); }
        }
        float tenueFleche; Key fleche;
        void Clavier()
        {
            var k = Keyboard.current; if (k == null || hud.Ecrit) return; if (k.escapeKey.wasPressedThisFrame) Agir("fermer"); if (hud.page != null) return;
            foreach (var (t, x, y) in new[] { (Key.LeftArrow, 60, 0), (Key.RightArrow, -60, 0), (Key.UpArrow, 0, 60), (Key.DownArrow, 0, -60) })
            {
                if (k[t].wasPressedThisFrame) { fleche = t; tenueFleche = 0.45f; monde.cam.Glisser(x, y); } else if (k[t].isPressed && fleche == t && (tenueFleche -= Time.unscaledDeltaTime) <= 0) { tenueFleche = 0.033f; monde.cam.Glisser(x, y); }
            }
        }
        void Frappe(char c) { if (hud == null || hud.Ecrit || hud.page != null) return; if (c == '+' || c == '=') monde.cam.Zoomer(1.15); if (c == '-') monde.cam.Zoomer(1 / 1.15); }
        void OnEnable() { if (Keyboard.current != null) Keyboard.current.onTextInput += Frappe; }
        void OnDisable() { if (Keyboard.current != null) Keyboard.current.onTextInput -= Frappe; }
        // Ce que l'image montrée au moment de l'appui affichait à cet endroit : la caméra a pu avancer depuis.
        public Touche Viser(double x, double y) { var c = monde.cam; var a = (c.x, c.z, c.ppm); (c.x, c.z, c.ppm) = vueAvant; try { return monde.Toucher(x, y); } finally { (c.x, c.z, c.ppm) = a; } }
        public void Toucher(Touche q)
        {
            string p = hud.page?.nom; hud.dernier = "carte" + (q != null ? ":" + q.kind : ""); if (p == "video" || p == "retour") return;
            if (q == null) { if (p != null) Agir("fermer"); return; }
            if (q.kind == "prime") { Agir("offre"); hud.Dessiner(); return; }
            son.Jouer("clic"); hud.Ouvrir(q.kind, q.index);
        }

        // ------------------------------------------------------------------ fenêtre
#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
        [DllImport("/usr/lib/libobjc.dylib")] static extern IntPtr objc_getClass(string n);
        [DllImport("/usr/lib/libobjc.dylib")] static extern IntPtr sel_registerName(string n);
        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern IntPtr Envoyer(IntPtr o, IntPtr s);
        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern double EnvoyerDouble(IntPtr o, IntPtr s);
        // La page cachée du web : plus un seul bout de fenêtre visible. Cliquer dans une autre application n'arrête donc pas l'usine.
        public static void Reduire(bool oui) { var app = Envoyer(objc_getClass("NSApplication"), sel_registerName("sharedApplication")); var f = Envoyer(Envoyer(app, sel_registerName("windows")), sel_registerName("firstObject")); if (f != IntPtr.Zero) Envoyer(f, sel_registerName(oui ? "miniaturize:" : "deminiaturize:"), IntPtr.Zero); }
        [DllImport("/usr/lib/libobjc.dylib", EntryPoint = "objc_msgSend")] static extern IntPtr Envoyer(IntPtr o, IntPtr s, IntPtr a);
        // Pour les essais : rendre le clavier à une autre application, puis le reprendre.
        public static void Devant(bool oui) { var app = Envoyer(objc_getClass("NSApplication"), sel_registerName("sharedApplication")); if (oui) Envoyer(app, sel_registerName("activateIgnoringOtherApps:"), (IntPtr)1); else Envoyer(app, sel_registerName("deactivate")); }
        static bool Invisible() { try { return ((long)Envoyer(Envoyer(objc_getClass("NSApplication"), sel_registerName("sharedApplication")), sel_registerName("occlusionState")) & 2) == 0; } catch (Exception) { return false; } }
        // Écran Retina : combien de pixels par point ? C'est le devicePixelRatio du web.
        static float Densite()
        {
            try { var app = Envoyer(objc_getClass("NSApplication"), sel_registerName("sharedApplication")); var f = Envoyer(app, sel_registerName("mainWindow")); if (f == IntPtr.Zero) f = Envoyer(objc_getClass("NSScreen"), sel_registerName("mainScreen")); double d = f == IntPtr.Zero ? 1 : EnvoyerDouble(f, sel_registerName("backingScaleFactor")); return d >= 1 && d <= 4 ? (float)d : 1; }
            catch (Exception) { return 1; }
        }
#else
        static bool Invisible() => false;
        public static void Reduire(bool oui) { }
        public static void Devant(bool oui) { }
        static float Densite() => Screen.dpi >= 180 ? 2 : 1;
#endif
        // Unity compte la fenêtre en pixels, le web en points : sur un écran Retina, la taille demandée est doublée.
        void Fenetre()
        {
            var a = Environment.GetCommandLineArgs(); int V(string n, int d) { int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length && int.TryParse(a[i + 1], out int v) ? v : d; }
            int w = V("-screen-width", 486), h = V("-screen-height", 864); float k = Densite(); if (Application.isEditor || Screen.fullScreen || k <= 1 || Math.Abs(Screen.width - w) > 2 || Math.Abs(Screen.height - h) > 2) return;      // macOS arrondit une largeur impaire
            Screen.SetResolution(Mathf.RoundToInt(w * k), Mathf.RoundToInt(h * k), FullScreenMode.Windowed);
        }
        void Taille()
        {
            taille = new Vector2Int(Screen.width, Screen.height); dpr = Densite(); panneau.scaleMode = PanelScaleMode.ConstantPixelSize; panneau.scale = dpr; Toile.pixel = 1 / dpr; double w = Math.Max(1, taille.x / dpr), h = Math.Max(1, taille.y / dpr);
            monde.cam.Taille(w, h, dpr); ecran.EnableInClassList("etroit", w <= 440); ecran.EnableInClassList("court", h <= 480);
        }

        void Cacher(bool oui)      // l'onglet caché du web : la fenêtre est toute recouverte ou réduite
        {
            if (cache == oui || hud == null) return; cache = oui;
            if (oui) { Sauver(); son.Pause(true); } else { son.Pause(false); if (!s.showcase) { s.CreditAbsence(utc()); if (hud.page == null) Accueillir(); } }
        }
        float invisible;      // au démarrage et pendant les animations de macOS, la fenêtre passe un instant pour cachée : on attend une demi-seconde
        void Guetter()
        {
            if (Capture.Active && !Capture.Veille) return; invisible = !Application.isFocused && Invisible() ? invisible + Time.unscaledDeltaTime : 0; Cacher(invisible > 0.5f);
        }
        public string Etat => $"pas {s.Tick}, {(Invisible() ? "invisible" : "visible")}, {(cache ? "en pause" : "en marche")}, {(Application.isFocused ? "devant" : "derrière")}";
        void OnApplicationFocus(bool la) { if (la || hud == null) return; hud.Oublier(); doigts.Clear(); }      // le relâchement irait à l'autre application : un achat tenu ne doit pas continuer seul
        void OnApplicationPause(bool p) { if (!Capture.Active) Cacher(p); }
        void OnApplicationQuit() { if (hud != null) Sauver(); }
        void OnDestroy() => monde?.Dispose();

        void Update()
        {
            float dt = Mathf.Clamp(Time.unscaledDeltaTime, 0, 0.25f); Guetter(); if (cache) return; if (taille.x != Screen.width || taille.y != Screen.height || Time.frameCount % 30 == 0) Taille(); hud.Photographier(); Pincer(); vueAvant = (monde.cam.x, monde.cam.z, monde.cam.ppm); Clavier();
            if (arret) dt = 0;
            Image(dt);
        }
        public readonly System.Diagnostics.Stopwatch calcul = new System.Diagnostics.Stopwatch();      // temps passé ici, pour les essais
        public void Image(float dt)
        {
            calcul.Start();
            reste += dt; int n = 0; while (reste >= Session.STEP && n++ < 8) { s.Step(); monde.Capture(); reste -= Session.STEP; } if (reste > Session.STEP) reste = 0;
            horloge += dt;
            while (horloge >= 1) { horloge--; var w = s.state.wallet; if (!s.showcase) { Wallet.PlayedSecond(w, utc()); if (hud.page == null) Wallet.MapSecond(w, s.StandardMinute, s.GroupFree); } if (++secondes % 10 == 0) Sauver(); }
            if (hud.page?.nom == "video") { video -= dt; if (video <= 0) { Wallet.Collect(s.state, ticketVideo, 2); son.Jouer("objectif"); hud.Fermer(); } }
            if (Time.realtimeSinceStartup - vuA > 0.12f) { vuA = Time.realtimeSinceStartup; hud.Dessiner(); }
            monde.Image(Math.Min(dt, 0.1), Math.Min(1, reste / Session.STEP), Screen.width); hud.ChaqueImage(Mathf.Min(Time.unscaledDeltaTime, 1)); calcul.Stop();
        }
    }
}
