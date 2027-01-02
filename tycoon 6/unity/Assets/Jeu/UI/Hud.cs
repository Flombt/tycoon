// Port de js/ui/hud.js : portefeuille, barre basse, fiche qui monte, offre latérale. Un seul écouteur, un seul dessin.
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UIElements;
using static Trone.N;

namespace Trone
{
    public sealed class Hud
    {
        public sealed class Ouverte { public string nom; public int arg = -1; }
        public Ouverte page;
        readonly Main j; readonly VisualElement r, but, joyaux, pieces, ticket, carnet, rond, offre, bulle, suivi, fiche, tete, foyer, ecran; readonly TextElement onglet; readonly Defile corps;
        readonly Dessus dessus; VisualElement annonce, main; float mainT, pointe; int conseil = -1;
        // Un bouton tenu achète en boucle : 320 ms, puis toutes les 170 ms.
        VisualElement appuye; string cle; float tenu = -1; int repete; Vector2 depart, avant; bool glisse; int doigt = -1;
        float monte, monteDe, monteA, monteT = 1, tire, reste, resteDe; bool tirant; Vector2 tireDe; bool clavier;
        sealed class Anim { public VisualElement e; public float t, duree; public Action<float> f; public Action fin; }
        readonly List<Anim> anims = new List<Anim>();

        public Hud(VisualElement ecran, Main jeu)
        {
            j = jeu; this.ecran = ecran; dessus = new Dessus(j); ecran.Add(dessus); r = new VisualElement { name = "hud", pickingMode = PickingMode.Ignore }; r.AddToClassList("hud"); ecran.Add(r);
            Arbre.Accorder(r, new List<N> {
                D("haut", D("bourse", B("pilule", "page=gains", "Joyaux"), D("pilule deux")), B("but", "page=carnet", "Objectif")),
                D("bas", B("ticket", "page=gains", "Gains ×2"), B("b-carnet", "page=carnet", "Carnet", Ic("carnet"), T("t1", "Carnet", 800), D("pastille")), B("b-usine", "page=usine", "Usine", Ic("usine"), T("t1", "Usine", 800)), B("b-reglages", "page=reglages", "Réglages", Ic("reglages"))),
                B("rond", "act=centrer", "Recentrer", Ic("viseur")), D("offre-zone"), B("bulle", "page=usine", "Premier achat", T("doigt", "👆", 800)), D("suivi") });
            VisualElement Q(string c) => r.Q(className: c);
            // Bourse pleine sur un petit écran : l'objectif passe sur une deuxième rangée au lieu d'être coupé (UI Toolkit ne passe pas à la ligne tout seul ici).
            void Serrer(GeometryChangedEvent _) { VisualElement h = Q("haut"), b = Q("bourse"); if (h.layout.width > 0) h.EnableInClassList("serre", ecran.ClassListContains("etroit") && h.layout.width - b.layout.width < 153); }
            Q("haut").RegisterCallback<GeometryChangedEvent>(Serrer); Q("bourse").RegisterCallback<GeometryChangedEvent>(Serrer);
            but = Q("but"); joyaux = Q("bourse")[0]; pieces = Q("bourse")[1]; ticket = Q("ticket"); carnet = Q("b-carnet"); rond = Q("rond"); offre = Q("offre-zone"); bulle = Q("bulle"); suivi = Q("suivi"); main = Q("doigt"); offre.pickingMode = PickingMode.Ignore; offre.style.position = Position.Absolute; offre.style.left = offre.style.right = offre.style.top = offre.style.bottom = 0;
            bulle.generateVisualContent += g => { var c = Toile.Hex("#17354a"); float m = pointe, y = bulle.layout.height - 1; Toile.Forme(g, new List<Vector2> { new Vector2(m - 8, y), new Vector2(m + 8, y), new Vector2(m, y + 8) }, _ => c); };
            fiche = new Boite { pickingMode = PickingMode.Position }; fiche.AddToClassList("fiche"); fiche.style.visibility = Visibility.Hidden; r.Add(fiche);
            tete = new VisualElement(); tete.AddToClassList("tete"); fiche.Add(tete); var poignee = new VisualElement { pickingMode = PickingMode.Ignore }; poignee.AddToClassList("poignee"); tete.Add(poignee);
            var languette = new Boite { pickingMode = PickingMode.Ignore }; languette.AddToClassList("onglet"); tete.Add(languette); onglet = new Texte(); onglet.style.unityFontDefinition = new FontDefinition { fontAsset = Polices.De(800) }; languette.Add(onglet);
            var fermer = new VisualElement(); tete.Add(fermer); fermer.AddToClassList("porte-fermer"); fermer.pickingMode = PickingMode.Ignore; fermer.style.position = Position.Absolute; fermer.style.right = 12; fermer.style.top = 11; Arbre.Accorder(fermer, new List<N> { B("fermer", "act=fermer", "Fermer", Ic("ferme")) });
            corps = new Defile { bouge = Arreter }; fiche.Add(corps);
            foyer = new VisualElement { pickingMode = PickingMode.Ignore }; foyer.style.position = Position.Absolute; foyer.style.display = DisplayStyle.None; foyer.generateVisualContent += PeindreFoyer; ecran.Add(foyer);
            Brancher();
        }

        static N Du(VisualElement e, out VisualElement qui) { for (; e != null; e = e.parent) if (e.userData is N n && n.cle != null) { qui = e; return n; } qui = null; return null; }
        void Arreter() => tenu = -1;
        void Brancher()
        {
            // Unity distribue les appuis après avoir déplacé la fiche et redessiné : la main, elle, visait l'image d'avant. C'est cette image qui décide.
            ecran.RegisterCallback<PointerDownEvent>(e =>
            {
                clavier = false; j.son.Eveiller(); Vector2 p = e.position; bool dessous = r.Contains(e.target as VisualElement);
                if (Time.unscaledTime - changeA < DOUBLE && (p - changeOu).sqrMagnitude < 256) { e.StopImmediatePropagation(); return; }      // second coup d'un double appui : il visait l'écran d'avant
                var quoi = Regarder(p, out var v); if (quoi == Sous.Carte && !dessous) return;
                if (quoi != Sous.Fiche) (ecran.focusController?.focusedElement as VisualElement)?.Blur();      // toucher ailleurs valide le nom
                if (quoi != Sous.Fiche || !dessous) e.StopImmediatePropagation(); if (doigt >= 0 && doigt != e.pointerId) return;
                repete = 0; Arreter(); Relacher(); glisse = false; doigt = e.pointerId; depart = avant = p; cible = null; bool bon = e.button == 0 || e.pointerId != PointerId.mousePointerId;
                if (bon && quoi == Sous.Carte) { cible = j.Viser(p.x, p.y); surCarte = true; return; }
                if (!bon || quoi != Sous.Bouton) return; cle = v.cle; appuye = v.b; pageAppui = v.fiche ? pageVue : null; appuye.AddToClassList("appuye"); if (cle.StartsWith("achat=")) tenu = 0.32f;
            }, TrickleDown.TrickleDown);
            ecran.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId != doigt) return; var p = (Vector2)e.position; if ((p - depart).magnitude > 8) { Arreter(); if (e.pointerId != PointerId.mousePointerId && ficheLa && corps.worldBound.Contains(depart)) { glisse = true; Relacher(); } }
                if (glisse) corps.Glisser(p.y - avant.y, Mathf.Max(0.004f, Time.unscaledDeltaTime)); avant = p;
            }, TrickleDown.TrickleDown);
            // Le bouton appuyé reste le bon tant que le doigt n'a pas bougé, même s'il a glissé, s'il a été recréé ou si un autre a pris sa place.
            ecran.RegisterCallback<PointerUpEvent>(e =>
            {
                relacheOu = e.position; relacheImage = Time.frameCount; if (e.pointerId != doigt) return; doigt = -1; Arreter(); corps.Lacher(glisse); bool carte = surCarte; surCarte = false; string c = appuye != null ? cle : null; Relacher(); if (glisse) return; bool surPlace = (relacheOu - depart).magnitude <= 10;
                if (carte) { if (surPlace) j.Toucher(cible); return; }
                if (c == null || pageAppui != null && page != pageAppui && c != SAUVER) return; if (!surPlace && (Regarder(relacheOu, out var v) != Sous.Bouton || v.cle != c)) return;
                var b = Bouton(c); if (b != null || c.StartsWith("page=") || c == SAUVER) Cliquer(b, c);
            }, TrickleDown.TrickleDown);
            ecran.RegisterCallback<PointerCancelEvent>(e => { if (e.pointerId == doigt) Oublier(); }, TrickleDown.TrickleDown);
            // La fiche se referme en la tirant par sa tête.
            tete.RegisterCallback<PointerDownEvent>(e => { if (Du(e.target as VisualElement, out _) != null) return; tirant = true; tireDe = e.position; tete.CapturePointer(e.pointerId); });
            tete.RegisterCallback<PointerMoveEvent>(e => { if (tirant) { tire = Mathf.Max(0, e.position.y - tireDe.y); Placer(); } });
            void Fin(float y) { if (!tirant) return; tirant = false; reste = resteDe = tire; tire = 0; if (y - tireDe.y > 70) j.Agir("fermer"); if (page != null) { monteDe = monte; monteA = 1; monteT = 0; } Placer(); }
            tete.RegisterCallback<PointerUpEvent>(e => { Fin(e.position.y); tete.ReleasePointer(e.pointerId); }); tete.RegisterCallback<PointerCancelEvent>(e => Fin(tireDe.y));
            // Clavier : Tab montre où l'on est, Entrée ou Espace appuie.
            ecran.RegisterCallback<NavigationSubmitEvent>(e => { var n = Du(e.target as VisualElement, out var b); if (n != null) { clavier = true; repete = 0; Cliquer(b, n.cle); } });
            ecran.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Tab) clavier = true; if (Ecrit && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter)) (ecran.focusController?.focusedElement as VisualElement)?.Blur(); }, TrickleDown.TrickleDown);
            ecran.RegisterCallback<FocusOutEvent>(e => { for (var v = e.target as VisualElement; v != null; v = v.parent) if (v is TextField t && t.name == "nom") { j.Renommer(t.value); return; } });
        }
        public bool Ecrit { get { for (var v = ecran.focusController?.focusedElement as VisualElement; v != null; v = v.parent) if (v is TextField) return true; return false; } }
        void Relacher() { appuye?.RemoveFromClassList("appuye"); appuye = null; }
        public void Oublier() { doigt = -1; surCarte = false; glisse = false; Arreter(); Relacher(); }      // geste interrompu, ou autre application passée devant

        // ------------------------------------------------------------------ ce que la dernière image montrée affichait, et où
        const float DOUBLE = 0.35f; const string SAUVER = "act=sauver"; enum Sous { Carte, Fiche, Bouton }
        struct Vue { public VisualElement b; public string cle; public Rect ou; public bool fiche; }
        readonly List<Vue> vues = new List<Vue>(); readonly List<VisualElement> boutons = new List<VisualElement>(); Rect ficheVue; bool ficheLa, surCarte; Ouverte pageVue, pageAppui; Touche cible; Vector2 changeOu, relacheOu; float changeA = -9; int relacheImage = -9;
        static void Recenser(VisualElement e, List<VisualElement> l) { if (e.userData is N n && n.cle != null) l.Add(e); for (int i = 0; i < e.hierarchy.childCount; i++) Recenser(e.hierarchy[i], l); }
        bool Affiche(VisualElement e) { for (; e != null && e != r; e = e.hierarchy.parent) if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.visibility == Visibility.Hidden) return false; return e == r; }
        public void Photographier()      // au tout début d'une image, avant que rien ne bouge
        {
            vues.Clear(); boutons.Clear(); Recenser(r, boutons); pageVue = page; ficheLa = page != null; ficheVue = fiche.worldBound; if (!tirant) ficheVue.yMin -= MONTEE * (1 - monte); var w = corps.worldBound;
            foreach (var b in boutons)
            {
                bool f = fiche.Contains(b); if (f && !ficheLa && ((N)b.userData).cle != SAUVER || !Affiche(b)) continue;      // la fiche qui s’efface ne vend plus rien, mais « Sauvegarder » répond tant qu’on le voit
                var q = b.worldBound;
                if (f && corps.Contains(b)) q = Rect.MinMaxRect(Mathf.Max(q.xMin, w.xMin), Mathf.Max(q.yMin, w.yMin), Mathf.Min(q.xMax, w.xMax), Mathf.Min(q.yMax, w.yMax));
                if (q.width > 0 && q.height > 0) vues.Add(new Vue { b = b, cle = ((N)b.userData).cle, ou = q, fiche = f });
            }
        }
        public bool SurCarte(Vector2 p) => Regarder(p, out _) == Sous.Carte;
        Sous Regarder(Vector2 p, out Vue v)
        {
            bool dans = ficheLa && ficheVue.Contains(p); for (int i = vues.Count - 1; i >= 0; i--) if ((vues[i].fiche == dans || !ficheLa) && vues[i].ou.Contains(p)) { v = vues[i]; return Sous.Bouton; }
            v = default; return dans ? Sous.Fiche : Sous.Carte;
        }
        void Change() { changeA = Time.unscaledTime; changeOu = Time.frameCount - relacheImage <= 1 ? relacheOu : new Vector2(-999, -999); }      // seulement si c’est un appui qui a changé l’écran

        // Pour les essais : ce que le dernier appui a touché, et de quoi le noter sans agir.
        public string dernier = ""; public Func<string, bool> essai; public string tenuAchete;
        public bool DansFiche(string c) { var b = Bouton(c); return b != null && fiche.Contains(b); }
        public void Refaire() { corps.dedans.Clear(); Dessiner(); }
        void Cliquer(VisualElement b, string c)
        {
            dernier = c; if (essai != null && essai(c)) return; j.son.Eveiller(); int k = c.IndexOf('='); string quoi = c.Substring(0, k), v = c.Substring(k + 1);
            if (quoi == "achat") { if (repete == 0 && !j.Acheter(v)) Refuser(b); repete = 0; }
            else if (quoi == "page") { var p = v.Split(':'); j.son.Jouer("clic"); Ouvrir(p[0], p.Length > 1 ? int.Parse(p[1]) : -1); }
            else { bool q = j.confirme; if (!j.Agir(v)) Refuser(b); if (j.confirme != q) Change(); }
            Dessiner();
        }
        VisualElement Bouton(string c, VisualElement e = null) { e = e ?? r; if (e.userData is N n && n.cle == c) return e; foreach (var x in e.hierarchy.Children()) { var q = Bouton(c, x); if (q != null) return q; } return null; }
        // Pour les essais : le milieu d'un bouton à l'écran, s'il est là et visible.
        public bool Lieu(string c, out Vector2 p) { var b = Bouton(c); p = b != null ? b.worldBound.center : default; return b != null && b.resolvedStyle.visibility == Visibility.Visible && b.worldBound.width > 0; }
        public void Montrer(string c) { var b = Bouton(c); if (b == null || !corps.Contains(b)) return; var w = corps.worldBound; float y = b.worldBound.center.y; if (y < w.yMin + 30 || y > w.yMax - 30) corps.Aller(corps.Ou + y - w.center.y); }
        public Defile Corps => corps; public VisualElement Racine => r; public Rect Tete => tete.worldBound; public Rect Fiche => fiche.worldBound;

        void Refuser(VisualElement b)
        {
            j.son.Jouer("refus"); if (b == null || j.prefs.calme) return; anims.RemoveAll(a => a.e == b);
            float E(float x) => x * x * (3 - 2 * x);
            Animer(b, 0.25f, t => b.style.translate = new Translate(t < 0.25f ? -4 * E(t * 4) : t < 0.75f ? -4 + 8 * E(t * 2 - 0.5f) : 4 - 4 * E(t * 4 - 3), 0), () => b.style.translate = StyleKeyword.Null);
        }
        void Animer(VisualElement e, float duree, Action<float> f, Action fin) { if (j.prefs.calme) { fin?.Invoke(); return; } f(0); anims.Add(new Anim { e = e, duree = duree, f = f, fin = fin }); }

        public void Ouvrir(string nom, int arg = -1)
        {
            if (nom == "gains" && page?.nom != "gains") j.devis = j.s.QuoteBoost();
            j.confirme = false; Change(); bool neuf = page == null; page = new Ouverte { nom = nom, arg = arg }; corps.Aller(0); if (neuf) Monter(1); Dessiner(); j.Focaliser(nom, arg);
        }
        public void Fermer()
        {
            if (page == null) return; for (var f = ecran.focusController?.focusedElement as VisualElement; f != null; f = f.parent) if (f == fiche) { (ecran.focusController.focusedElement as VisualElement)?.Blur(); break; }
            page = null; Change(); Monter(0); j.Focaliser(null); Dessiner();
        }
        // La fiche apparaît presque à sa place : ses boutons sont tout de suite là où la main les attend, jamais ailleurs, et la carte n’est plus dessous.
        const float MONTEE = 14;
        void Monter(float vers) { monteDe = monte; monteA = vers; resteDe = reste = vers > 0 ? 0 : reste; monteT = j.prefs.calme ? 1 : 0; if (monteT >= 1) monte = vers; Placer(); }
        void Placer() { fiche.style.visibility = monte > 0 || monteA > 0 ? Visibility.Visible : Visibility.Hidden; fiche.style.translate = new Translate(0, tirant ? tire : reste + MONTEE * (1 - monte)); fiche.style.opacity = tirant ? 1 : Mathf.Clamp01(monte); }
        // Hauteur du bord supérieur de la fiche, pour cadrer l'atelier dans la partie visible. Le web mesure aussitôt : on force la mise en page.
        public float Sommet()
        {
            Valider(); if (Texte.Nouveaux) { Texte.Regler(); Valider(); }
            float h = fiche.layout.height; return h > 0 ? r.layout.height - h : r.layout.height * 0.32f;
        }
        void Valider()
        {
            var p = r.panel; if (p != null) for (var t = p.GetType(); t != null; t = t.BaseType) { var m = t.GetMethod("ValidateLayout", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null); if (m != null) { m.Invoke(p, null); break; } }
        }

        static void Voir(VisualElement e, bool oui) => e.style.display = oui ? StyleKeyword.Null : new StyleEnum<DisplayStyle>(DisplayStyle.None);
        static readonly List<N> RIEN = new List<N>();
        public void Dessiner()
        {
            var s = j.s; var st = s.state; var w = st.wallet; var g = s.GoalNow;
            Arbre.Accorder(joyaux, new List<N> { Ic("joyau"), N.Nb("", Pages.Nb(w.gems), 800), Ic("plus", "plus") });
            Arbre.Accorder(pieces, new List<N> { Ic("piece"), N.Nb("", s.showcase ? "∞ Max" : s.unlimited ? "∞" : Pages.Nb(s.Coins), 800) });
            Voir(but, g != null && !s.showcase); if (g != null) Arbre.Accorder(but, new List<N> { Ic("carnet"), D("cote", T("deux-lignes", g.label, 700, 115), Jauge(s.GoalProgress(g) / g.count)) });
            int m = (int)Math.Ceiling(s.BoostLeft / (double)Session.HZ); ticket.EnableInClassList("actif", m > 0); Arbre.Accorder(ticket, new List<N> { Ic("x2"), D("cote", T("t1", "Gains ×2", 800), N.Nb("petit-t", m > 0 ? $"{m / 60}:{m % 60:00}" : "30 min", 700)) });
            carnet.EnableInClassList("point", Wallet.GiftReady(w)); Voir(rond, j.monde.cam.moved && j.monde.cam.suivi == 0 && page == null);
            string o = j.OffreVisible ? w.offer : ""; bool vide = offre.childCount == 0;
            Arbre.Accorder(offre, o == "" || page != null ? RIEN : new List<N> { D("offre", B("prendre", "act=offre", o == "prime" ? s.site.eventName : s.site.groupName, Ic(o == "prime" ? "fourgon" : "festival"), D("cote-offre", D("somme", N.Nb("", o == "prime" ? "+" + Pages.Nb(w.offerCash) : "50 ×2", 800), o == "prime" ? Ic("piece") : null), Jauge(1 - (w.clock - w.shownAt) / (double)Wallet.Stay))), B("offre-x", "act=refuser", "Écarter l’offre", Ic("ferme"))) });
            if (vide && offre.childCount > 0) { var e = offre[0]; Animer(e, 0.35f, t => e.style.translate = new Translate(Length.Percent(100 * Mathf.Pow(1 - t, 2.2f)), 0), () => e.style.translate = StyleKeyword.Null); }
            var it = j.monde.cam.suivi != 0 ? st.items.Find(x => x.id == j.monde.cam.suivi) : null; Voir(suivi, it != null && page == null);
            if (it != null) Arbre.Accorder(suivi, new List<N> { D("qui-suivi", T("fort-suivi", $"Cuvette n° {it.id}", 800), T("petit-suivi", Etat(s, it))), D("prix4 fort-suivi", N.Nb("", Pages.Nb(s.Income(it.value)), 800), Ic("piece")), B("fermer", "act=lacher", "Arrêter de suivre", Ic("ferme")) });
            Conseiller(); r.EnableInClassList("recouvre", page != null);
            if (page != null) { var p = Pages.De(j, page.nom, page.arg); if (onglet.text != p.titre) onglet.text = p.titre; Arbre.Accorder(corps.dedans, p.corps); }
            if (Texte.Nouveaux) Sommet();
            if (appuye != null && appuye.panel == null) { appuye = Bouton(cle); appuye?.AddToClassList("appuye"); }      // recréé sous le doigt
        }
        // Le premier achat conseillé : ce que le solde permet déjà, et ce qu'il apporte vraiment. Le toucher ouvre la fiche, sans rien dépenser.
        public int Conseil => conseil;
        void Conseiller()
        {
            var s = j.s; conseil = -1; if (s.state.hintSeen || s.showcase) return;
            for (int i = 0; i < s.frames.Length && conseil < 0; i++) if (s.state.facilities[i].level == 0 && s.QuoteOf(Trone.Kind.Level, i).Available) conseil = i;
            for (int i = 0; i < s.frames.Length && conseil < 0; i++) if (s.QuoteOf(Trone.Kind.Level, i).Available) conseil = i;
            if (conseil < 0) return; var spec = s.site.facilities[conseil]; int n = s.state.facilities[conseil].level; var q = s.QuoteOf(Trone.Kind.Level, conseil);
            string gain = n == 0 ? $"+{Pages.Pieces(s.Income(s.Fare(conseil, 1, 1)))} par cuvette" : $"{spec.levels[n - 1].slots} → {spec.levels[n].slots} places";
            Arbre.Accorder(bulle, new List<N> { T("doigt", "👆", 800), D("cote-bulle", T("", (n == 0 ? "Construire : " : "Agrandir : ") + spec.label, 800), T("gain", gain, 700)), D("prix-bulle", N.Nb("", s.unlimited ? "Gratuit" : Pages.Nb(q.cost), 800), s.unlimited ? null : Ic("piece")) });
            var clef = (N)bulle.userData; clef.cle = $"page=atelier:{conseil}"; clef.nom = $"{spec.label}, {gain}, {Pages.Nb(q.cost)} pièces";
        }
        static string Etat(Session s, Item it) => it.Phase == Phase.Belt ? "Sur le tapis" : it.Phase == Phase.Carry ? "Vers le camion" : it.Phase == Phase.Line ? $"En file · {s.site.facilities[it.at].label}" : it.at >= 0 ? s.site.facilities[it.at].doing : "Sur le tapis";

        static float Bezier(float x)      // cubic-bezier(.2, .9, .3, 1)
        {
            float a = 0, b = 1, t = x; for (int i = 0; i < 18; i++) { t = (a + b) / 2; float u = 1 - t, X = 3 * u * u * t * 0.2f + 3 * u * t * t * 0.3f + t * t * t; if (X < x) a = t; else b = t; }
            float v = 1 - t; return 3 * v * v * t * 0.9f + 3 * v * t * t + t * t * t;
        }
        // Ce que les cadrans de la carte ne doivent pas toucher.
        void Masquer()
        {
            var l = j.monde.obstacles; l.Clear(); void Mettre(VisualElement e, bool plein = false) { if (e == null || e.panel == null || e.resolvedStyle.display == DisplayStyle.None) return; var b = e.worldBound; if (b.width > 0 && b.height > 0) l.Add(new Cadre { x = b.xMin, y = b.yMin, w = b.width, h = b.height, plein = plein }); }
            if (page != null) { Mettre(fiche, true); Mettre(annonce); return; }
            Mettre(offre.childCount > 0 ? offre[0] : null); Mettre(but); Mettre(bulle); Mettre(rond); Mettre(suivi); Mettre(annonce);
        }
        public void ChaqueImage(float dt)
        {
            if (tenu >= 0 && (tenu -= dt) <= 0) { string c = cle; var n = Bouton(c); if (n == null || n.ClassListContains("pauvre")) tenu = -1; else { repete++; tenu = 0.17f; if (j.Acheter(c.Substring(6))) tenuAchete = c; Dessiner(); } }
            if (monteT < 1 && !tirant) { monteT = Mathf.Min(1, monteT + dt / 0.26f); float e = Bezier(monteT); monte = Mathf.Lerp(monteDe, monteA, e); if (monteA > 0) reste = resteDe * (1 - e); if (monteA == 0 && monte < 0.12f) monteT = 1; if (monteT >= 1) { monte = monteA; if (monteA > 0) reste = 0; } Placer(); }
            for (int i = anims.Count - 1; i >= 0; i--) { var a = anims[i]; a.t += dt; if (a.t >= a.duree) { anims.RemoveAt(i); a.fin?.Invoke(); } else a.f(a.t / a.duree); }
            Texte.Regler(); corps.Avancer(dt, glisse && doigt >= 0);
            bool vue = conseil >= 0 && page == null; Voir(bulle, vue);
            if (vue)
            {
                bool bati = j.s.state.facilities[conseil].level > 0; var c = j.monde.Centre(conseil, bati ? 6 : 4.6); var p = j.monde.cam.Ecran(c.x, bati ? 4.6 : 1.6, c.z); float x = (float)p.x - r.worldBound.xMin, l = bulle.layout.width; if (float.IsNaN(l)) l = 0;
                float g = Mathf.Max(8, Mathf.Min(r.layout.width - l - 8, x - l / 2)), ici = Mathf.Clamp(x - g, 20, Mathf.Max(20, l - 20)); if (Mathf.Abs(ici - pointe) > 0.5f) { pointe = ici; bulle.MarkDirtyRepaint(); }      // la pointe reste sur la parcelle, même quand la bulle bute contre le bord
                bulle.style.translate = new Translate(g, (float)p.y - (float.IsNaN(bulle.layout.height) ? 52 : bulle.layout.height + 12)); mainT += dt; float q = Mathf.PingPong(mainT / 0.9f, 1); main.style.translate = new Translate(0, j.prefs.calme ? 0 : -4 * q * q * (3 - 2 * q));
            }
            Masquer(); dessus.MarkDirtyRepaint();
            var f = ecran.focusController?.focusedElement as VisualElement; bool cadre = (clavier || Ecrit) && f != null && f.panel != null && (f.userData is N || Ecrit); foyer.style.display = cadre ? DisplayStyle.Flex : DisplayStyle.None;
            if (cadre) { var b = f.worldBound; foyer.style.left = b.xMin - 6; foyer.style.top = b.yMin - 6; foyer.style.width = b.width + 12; foyer.style.height = b.height + 12; foyer.MarkDirtyRepaint(); }
        }
        void PeindreFoyer(MeshGenerationContext g)      // trait blanc de 3 px à 2 px du bouton, cerné de bleu nuit
        {
            var p = g.painter2D; float w = foyer.layout.width, h = foyer.layout.height; void Trait(float m, float e, string c, float q) { p.strokeColor = Toile.Hex(c); p.lineWidth = e; p.BeginPath(); p.MoveTo(new Vector2(m + q, m)); p.ArcTo(new Vector2(w - m, m), new Vector2(w - m, h - m), q); p.ArcTo(new Vector2(w - m, h - m), new Vector2(m, h - m), q); p.ArcTo(new Vector2(m, h - m), new Vector2(m, m), q); p.ArcTo(new Vector2(m, m), new Vector2(w - m, m), q); p.ClosePath(); p.Stroke(); }
            Trait(3, 6, "#172854", 16); Trait(2.5f, 3, "#ffffff", 17);
        }

        public void Annoncer(params N[] e)
        {
            annonce?.RemoveFromHierarchy(); var a = annonce = new Boite { pickingMode = PickingMode.Ignore }; a.AddToClassList("annonce"); Arbre.Accorder(a, e); for (int i = 1; i < a.childCount; i++) a[i].AddToClassList("suite"); r.Add(a); fiche.BringToFront(); a.BringToFront();
            Animer(a, 0.3f, t => { float q = 1 - Mathf.Pow(1 - t, 2.2f); a.style.opacity = q; a.style.translate = new Translate(Length.Percent(-50), -30 * (1 - q)); }, () => { a.style.opacity = 1; a.style.translate = StyleKeyword.Null; });
            a.schedule.Execute(() => { a.RemoveFromHierarchy(); if (annonce == a) annonce = null; }).StartingIn(2600);
        }
        public void Annoncer(string t) => Annoncer(T("", t, 800));
        public void Taire() { annonce?.RemoveFromHierarchy(); annonce = null; }
        public string TexteBulle => string.Join(" ", TousTextes(bulle));
        public string AnnonceVue => annonce == null ? null : string.Join(" ", TousTextes(annonce));
        public static IEnumerable<string> TousTextes(VisualElement e) { if (e is TextElement t && !string.IsNullOrEmpty(t.text)) yield return t.text; foreach (var x in e.hierarchy.Children()) foreach (var q in TousTextes(x)) yield return q; }
        public string TexteFiche => page == null ? null : onglet.text + " | " + string.Join(" · ", TousTextes(corps));
    }

    // Cadrans de cycle et visages mécontents, par-dessus la vue : la fin de js/view/world.js.
    public sealed class Dessus : VisualElement
    {
        public Dessus(Main j) { pickingMode = PickingMode.Ignore; AddToClassList("plein-ecran"); generateVisualContent += g => { if (j.monde == null) return; foreach (var c in j.monde.cadrans) Peindre(g, c); foreach (var m in j.monde.mecontents) Visage(g, m); }; }
        static void Peindre(MeshGenerationContext g, Cadran c)
        {
            var p = new Vector2((float)c.x, (float)c.y); float r = (float)c.r, q = r - 3;
            Toile.Ombre(g, new Rect(p.x - r, p.y - r + 2, r * 2, r * 2), 6, new Color(20 / 255f, 30 / 255f, 60 / 255f, 0.35f), r); Toile.Disque(g, p, r, Toile.Hex("#fff9ec")); Toile.Disque(g, p, q, Toile.Hex("#17354a"));
            if (c.part >= 0.999) Toile.Disque(g, p, q, Toile.Hex("#ffce52")); else if (c.part > 0.001) { var d = g.painter2D; d.fillColor = Toile.Hex("#ffce52"); d.BeginPath(); d.MoveTo(p); d.Arc(p, q, Angle.Degrees(-90), Angle.Degrees(-90 + 360 * (float)c.part)); d.ClosePath(); d.Fill(); }
            Toile.Disque(g, p, r * 0.24f, Toile.Hex("#fff9ec"));
        }
        static void Visage(MeshGenerationContext g, Monde.Mecontent m)
        {
            float x = (float)m.x, y = (float)m.y, r = (float)m.r; if (r <= 0) return; Color fond = Toile.Hex("#fff9ec"), trait = Toile.Hex("#c4552f"); fond.a = trait.a = (float)m.alpha;
            var d = g.painter2D; Toile.Disque(g, new Vector2(x, y), r, fond); Toile.Forme(g, new List<Vector2> { new Vector2(x - r * 0.35f, y + r * 0.8f), new Vector2(x + r * 0.35f, y + r * 0.8f), new Vector2(x, y + r * 1.5f) }, _ => fond);
            foreach (int q in new[] { -1, 1 }) Toile.Disque(g, new Vector2(x + q * r * 0.35f, y - r * 0.18f), r * 0.12f, trait);
            d.strokeColor = trait; d.lineWidth = r * 0.17f; d.lineCap = LineCap.Round; d.BeginPath(); d.Arc(new Vector2(x, y + r * 0.62f), r * 0.36f, Angle.Degrees(216), Angle.Degrees(324)); d.Stroke();
        }
    }
}
