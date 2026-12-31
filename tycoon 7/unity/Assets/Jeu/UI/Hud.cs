// L'interface : pastille de pièces, barre du bas, fiche bleue. Port de js/ui/hud.js ; le contenu des pages est dans Pages.cs.
// Un bouton gris n'explique pas combien il manque ; maintenir répète l'achat ; faire défiler n'achète jamais.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using I = ClesEnMain.Icons;

namespace ClesEnMain
{
    public sealed class Hud
    {
        sealed class Appui { public string a; public Vector2 p; public int id, n; public Bouton b; public double quand = double.PositiveInfinity; }
        readonly Main j; public readonly VisualElement racine, hud, bas, feuille, dedans; public readonly ScrollView corps; readonly TextElement titre; readonly Pages pages; readonly Balises balises;
        public readonly Bouton pieces, joyaux, suivi, centre, offre, boost, bcarnet, bquartiers; readonly VisualElement mot, fil; VisualElement[] puces; string htmlFeuille = "", htmlOffre, htmlSuivi; Appui appui; double affiche = -1, horloge; bool pose; readonly List<string> mots = new List<string>(); double motDepuis;
        float ouverture, bvisible = 1, monte = 1; (float y, int id, float d)? tire; bool clavier; Page derniere;
        public Page page { get => pages.page; set => pages.page = value; }
        Session s => j.s;

        static VisualElement E(VisualElement parent, string nom, string classe = null) { var e = new VisualElement { name = nom }; if (classe != null) e.AddToClassList(classe); parent.Add(e); return e; }
        static TextElement Val(VisualElement p, string t = "") { var e = new TextElement { text = t, pickingMode = PickingMode.Ignore }; e.AddToClassList("val"); p.Add(e); return e; }
        Bouton B(VisualElement p, string nom, string a, string icone, string texte, params string[] classes) { var b = new Bouton(a, classes) { name = nom, libelle = texte }; if (icone != null) b.Add(new Svg(icone)); if (texte != null) Val(b, texte); p.Add(b); return b; }

        public Hud(Main jeu, VisualElement ecran)
        {
            j = jeu; racine = ecran; pages = new Pages(jeu); balises = new Balises(Reglette, (c, v) => { if (c == "nom") { s.e.nom = v.Trim(); if (s.e.nom.Length > 22) s.e.nom = s.e.nom.Substring(0, 22); j.Peindre(); j.Sauver(); } }, () => j.reglages.grand ? 117 : 100);
            hud = E(ecran, "hud", "plein-ecran"); hud.pickingMode = PickingMode.Ignore;
            var haut = E(hud, "haut"); haut.pickingMode = PickingMode.Ignore; pieces = B(haut, "pieces", null, I.piece, ""); pieces.focusable = false; pieces.pickingMode = PickingMode.Ignore; joyaux = B(haut, "joyaux", "page:boutique", I.joyau, "");
            suivi = new Bouton("lacher") { name = "suivi" }; hud.Add(suivi); centre = B(hud, "centre", "centrer", I.centre, null, "rond"); offre = new Bouton("offre") { name = "offre" }; hud.Add(offre); fil = new VisualElement { pickingMode = PickingMode.Ignore }; fil.AddToClassList("fil");
            var couloir = E(hud, "couloir"); couloir.pickingMode = PickingMode.Ignore; mot = Val(couloir); mot.name = "mot"; mot.AddToClassList("cache");
            bas = E(hud, "bas"); bas.pickingMode = PickingMode.Ignore; boost = B(bas, "boost", "page:boost", I.ticket, "Gains ×2", "ticket", "premier"); bcarnet = B(bas, "bcarnet", "page:carnet", I.carnet, "Carnet", "creme"); bquartiers = B(bas, "bquartiers", "page:quartiers", I.quartiers, "Quartiers", "sarcelle"); B(bas, "breglages", "page:reglages", I.reglages, null, "creme", "carre");
            puces = new[] { joyaux, bcarnet, bquartiers }.Select(b => { var p = new VisualElement { pickingMode = PickingMode.Ignore }; p.AddToClassList("puce"); b.Add(p); return p; }).ToArray();
            feuille = E(hud, "feuille"); Voile.degrade = Fond(); Voile.feuille = feuille; feuille.style.backgroundImage = Voile.degrade; var poignee = E(feuille, "poignee"); var trait = E(poignee, "", "trait"); trait.pickingMode = PickingMode.Ignore; corps = new ScrollView(ScrollViewMode.Vertical) { name = "corps", verticalScrollerVisibility = ScrollerVisibility.Hidden, horizontalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped, focusable = false, mouseWheelScrollSize = 60 };
            feuille.Add(corps); dedans = E(corps, "", "dedans"); dedans.pickingMode = PickingMode.Ignore; titre = new TextElement { name = "titre" }; feuille.Add(titre); B(feuille, "fermer", "fermer", I.croix, null); feuille.style.display = DisplayStyle.None;
            feuille.RegisterCallback<GeometryChangedEvent>(e => Recadrer()); corps.verticalScroller.valueChanged += v => { if (!pose) Arreter(); };
            Gestes(); Poser();
        }
        static Texture2D Fond() { var t = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; Color a = Svg.C("#1a3fc4"), b = Svg.C("#2f86ea"); for (int y = 0; y < 64; y++) t.SetPixel(0, y, Color.Lerp(a, b, y / 63f)); t.Apply(); return t; }
        public void Taille(float w, float h) { racine.EnableInClassList("etroit", w < 520); racine.EnableInClassList("large", w >= 620); float l = Mathf.Min(w, 452); feuille.style.width = l; feuille.style.left = (w - l) / 2; Recadrer(); }

        // ---------------------------------------------------------------- gestes : un seul chemin pour la souris, le doigt et le clavier
        static T Parent<T>(object cible, VisualElement limite, Func<T, bool> bon) where T : VisualElement { for (var e = cible as VisualElement; e != null && e != limite; e = e.parent) if (e is T t && bon(t)) return t; return null; }
        void Gestes()
        {
            racine.RegisterCallback<PointerDownEvent>(e =>
            {
                clavier = false; var champ = Parent<TextField>(e.target, racine, x => true); if (champ == null) { (racine.focusController?.focusedElement as VisualElement)?.Blur(); racine.focusController?.IgnoreEvent(e); }
                if (e.button > 0 || champ != null) return; var p = Parent<VisualElement>(e.target, racine, x => x.name == "poignee" || x == titre); if (p != null) { tire = (e.position.y, e.pointerId, 0); racine.CapturePointer(e.pointerId); return; }
                var b = Parent<Bouton>(e.target, racine, x => x.a != null); if (b == null || b.inactif) return; Arreter(); appui = new Appui { a = b.a, p = e.position, id = e.pointerId, b = b }; Presser(b, true); if (b.repete) appui.quand = horloge + .43;
            }, TrickleDown.TrickleDown);
            racine.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (tire is (float y, int id, float d) && e.pointerId == id) { tire = (y, id, Mathf.Max(0, e.position.y - y)); return; }
                if (appui != null && e.pointerId == appui.id && Vector2.Distance(e.position, appui.p) > 9) Arreter();
            }, TrickleDown.TrickleDown);
            racine.RegisterCallback<PointerUpEvent>(e =>
            {
                if (tire is (float y, int id, float d) && e.pointerId == id) { tire = null; racine.ReleasePointer(id); if (d > 70) { ouverture = Mathf.Clamp01(1 - d / Mathf.Max(1, Hauteur + 34)); Fermer(); } return; }
                var a = appui; if (a == null || e.pointerId != a.id) return; bool non = a.n > 0 || Vector2.Distance(e.position, a.p) > 9; Arreter(); if (!non) Faire(a.a);
            }, TrickleDown.TrickleDown);
            racine.RegisterCallback<PointerCancelEvent>(e => { tire = null; Arreter(); }, TrickleDown.TrickleDown);
            racine.RegisterCallback<NavigationSubmitEvent>(e => { if (e.target is Bouton b && b.a != null && !b.inactif) Faire(b.a); });
            // les flèches déplacent la ville, elles ne changent pas de bouton
            racine.RegisterCallback<NavigationMoveEvent>(e => { if (e.direction == NavigationMoveEvent.Direction.Next || e.direction == NavigationMoveEvent.Direction.Previous) clavier = true; else if (!(e.target is Curseur)) { e.StopPropagation(); racine.focusController?.IgnoreEvent(e); } }, TrickleDown.TrickleDown);
            racine.RegisterCallback<FocusInEvent>(e => { if (clavier && e.target is VisualElement v && (v is Bouton || v is Curseur)) { var c = new VisualElement { name = "cadre-focus", pickingMode = PickingMode.Ignore }; v.Add(c); } });
            racine.RegisterCallback<FocusOutEvent>(e => (e.target as VisualElement)?.Q("cadre-focus")?.RemoveFromHierarchy());
        }
        static void Presser(Bouton b, bool oui) { b.EnableInClassList("presse", oui); if (oui) { var c = b.resolvedStyle.backgroundColor; b.style.backgroundColor = new Color(c.r * .95f, c.g * .95f, c.b * .95f, c.a); } else b.style.backgroundColor = StyleKeyword.Null; }
        void Arreter() { if (appui == null) return; Presser(appui.b, false); appui = null; }

        public bool Faire(string a, bool repete = false)
        {
            var q = a.Split(':'); string x = q.Length > 1 ? q[1] : null, y = q.Length > 2 ? q[2] : null, z = q.Length > 3 ? q[3] : null; var w = s.e.portefeuille; void Son(string n) => j.son.Effet(n);
            switch (q[0])
            {
                case "page": Ouvrir(new Page { t = x, o = y }); return true;
                case "onglet": page.o = x; Dessiner(true); Son("touche"); return true;
                case "fermer": Fermer(); return true;
                case "centrer": j.cam.Rentrer(); Son("touche"); return true;
                case "lieu": Voir(int.Parse(x)); return true;
                case "achat":                                   // le prix affiché est rejoué contre le devis du moment
                {
                    var d = s.Deviser(x, int.Parse(y)); if (!string.IsNullOrEmpty(d.refus) || d.rang.ToString() != z) { if (!repete) Son("refus"); return false; }
                    if (!s.Acheter(d)) return false; Son("achat"); j.Achete(d); Dessiner(true); return x != "quartier";
                }
                case "boost": if (s.AcheterBoost(page.d)) { Son("fete"); j.Sauver(); Fermer(); } else Son("refus"); return true;
                case "cadeau": if (Wallet.PrendreCadeau(w)) { Son("joyau"); j.Sauver(); Dessiner(true); } return true;
                case "echange": if (s.Echanger(int.Parse(x), page.minute)) { Son("achat"); j.Sauver(); } else Son("refus"); Dessiner(true); return true;
                case "couleur": if (s.Peindre(x)) { Son("achat"); j.Peindre(); j.Sauver(); } else Son("refus"); Dessiner(true); return true;
                case "retour": if (s.EncaisserRetour(w.ticket, int.Parse(x))) { Son("fete"); j.Sauver(); Fermer(); } else Son("refus"); return true;
                case "offre": { var r = s.Accepter(); if (r != null) { Son("fete"); j.Sauver(); Dire(r.tele != 0 ? "Reportage diffusé · +" + Pages.Argent(r.tele) : "L’autocar arrive"); } return true; }
                case "lacher": j.Suivre(0); return true;
                case "bascule": Regler(x); return true;
                case "partir": if (s.NouvelleVille()) { j.VilleNeuve(); Fermer(); } return true;
                case "effacer": j.Effacer(); return true;
            }
            return false;
        }
        void Reglette(Curseur c, int v, bool fin) { if (c.cle == "musique") j.reglages.musique = v; else j.reglages.effets = v; j.son.Regler(); if (c.parent?[c.parent.childCount - 1] is TextElement o) o.text = v + " %"; if (fin) { j.Garder(); j.son.Effet("touche"); } }
        void Regler(string c)
        {
            var r = j.reglages;
            if (c == "illimite") { j.Profil(!j.essai); Dessiner(true); return; }
            if (c == "vitrine") { j.Vitrine(); Dessiner(true); return; }
            if (c == "offres") { var p = s.e.portefeuille; p.discret = !p.discret; Wallet.Refermer(p); s.Television(false); j.Sauver(); } else if (c == "reduit") r.reduit = !r.reduit; else if (c == "grand") r.grand = !r.grand; else if (c == "particules") r.particules = !r.particules;
            j.Garder(); j.Appliquer(); j.son.Effet("touche"); Dessiner(true);
        }

        // ---------------------------------------------------------------- pages
        public void Ouvrir(Page p)
        {
            if (page != null && page.t == p.t && p.t != "lieu" && p.t != "retour") { Fermer(); return; }
            if (p.t == "carnet" && p.o == null) p.o = "objectifs"; if (p.t == "boutique") { p.o ??= "pieces"; p.minute = s.Minute; } if (p.t == "boost" && s.BoostReste == 0) p.d = s.DeviserBoost();
            bool deja = page != null; page = p; feuille.style.display = DisplayStyle.Flex; Dessiner(true); pose = true; corps.scrollOffset = Vector2.zero; pose = false; if (!deja) j.son.Effet("ouvre");
        }
        public void Recadrer() { if (page != null && Hauteur > 0) { j.cam.vhaut = Math.Min(Hauteur, j.cam.h * .7); j.cam.Cadrer(); } else j.cam.vhaut = 0; }
        public float Hauteur => float.IsNaN(feuille.layout.height) ? 0 : feuille.layout.height;
        public void Fermer() { if (page == null) return; page = null; j.cam.vhaut = 0; j.son.Effet("ferme"); }
        public void Voir(int i)
        {
            j.Suivre(0); j.cam.Viser(j.ville.Cadre(s, i)); Ouvrir(new Page { t = "lieu", i = i });
        }
        public void Dessiner(bool force = false)
        {
            var p = page; if (p == null || (appui != null && !force)) return; if (!force && (p.t == "reglages" || p.t == "aide" || p.t == "effacer" || p.t == "partir")) return;
            var (nom, html) = pages.Composer(); if (html == htmlFeuille && titre.text == nom && derniere == p) return; derniere = p;
            string actif = (racine.focusController?.focusedElement as Bouton)?.a; bool dans = actif != null && dedans.Contains((VisualElement)racine.focusController.focusedElement);
            titre.text = nom; htmlFeuille = html; dedans.Clear(); balises.Monter(dedans, html, 9);
            if (dans) dedans.Query<Bouton>().Where(b => b.a == actif && !b.inactif).First()?.Focus();
            if (appui != null) { string debut = string.Join(":", appui.a.Split(':').Take(3)) + ":"; var b = dedans.Query<Bouton>().Where(k => k.a.StartsWith(debut, StringComparison.Ordinal)).First(); if (b != null && !b.inactif) { appui.a = b.a; appui.b = b; b.AddToClassList("presse"); } else if (appui.n > 0) Arreter(); }
        }

        // ---------------------------------------------------------------- rafraîchissement, quatre fois par seconde
        static void T(VisualElement p, string v) { var t = p.Q<TextElement>(null, "val"); if (t.text != v) t.text = v; }
        static void Voir(VisualElement e, bool oui) => e.EnableInClassList("cache", !oui);
        public static bool Visible(VisualElement e) => !e.ClassListContains("cache");
        public void Poser()
        {
            Dessiner(); var e = s.e; var p = e.portefeuille; double r = s.BoostReste;
            T(joyaux, Js.Nombre(p.joyaux)); puces[0].EnableInClassList("on", Wallet.CadeauPret(p)); T(boost, r != 0 ? Pages.Duree(r) : "Gains ×2"); boost.EnableInClassList("actif", r > 0);
            puces[2].EnableInClassList("on", string.IsNullOrEmpty(s.Deviser("quartier", e.quartiers).refus)); puces[1].EnableInClassList("on", s.PeutPartir); Voir(centre, j.cam.Partie && page == null);
            string k = p.offre; bool o = !string.IsNullOrEmpty(k) && page == null; if (o && !Visible(offre)) monte = 0; Voir(offre, o);
            if (!string.IsNullOrEmpty(k))
            {
                string h = k == "tele" ? $"{I.tele}<div><small>Reportage</small><b>+{Pages.Argent(p.prime)}</b></div>" : $"{I.car}<div><small>Portes ouvertes</small><b>{Wallet.GROUPE} familles</b></div>"; if (htmlOffre != h) { htmlOffre = h; offre.Clear(); balises.Monter(offre, h); offre.Add(fil); }
                fil.style.width = Length.Percent((float)Math.Max(0, 100 * (1 - (p.horloge - p.montree) / Wallet.SEJOUR)));
            }
            var c = j.client != 0 ? e.clients.Find(x => x.id == j.client) : null; Voir(suivi, c != null && page == null);
            if (c != null) { string h = $"{I.personne}<span>{(Pages.PHASES.TryGetValue(c.ph, out var t) ? t : "")}{(c.lieu >= 0 && (c.ph == "visite" || c.ph == "approche" || c.ph == "marche" || c.ph == "trajet") ? " · " + Site.lieux[c.lieu].nom : "")}</span><em>{I.croix}</em>"; if (htmlSuivi != h) { htmlSuivi = h; suivi.Clear(); balises.Monter(suivi, h); } }
            Couvrir();
        }
        // Ce que l'interface couvre : les cadrans de la ville s'en écartent (CameraRig.Placer).
        void Couvrir()
        {
            var cam = j.cam; if (cam == null) return; cam.boites.Clear();
            foreach (var e in new VisualElement[] { pieces, joyaux, suivi, centre, offre, mot }) { if (!Visible(e)) continue; var b = e.worldBound; if (b.width > 0) cam.boites.Add(new double[] { b.xMin, b.yMin, b.xMax, b.yMax }); }
            if (page != null) { var b = feuille.layout; if (b.width > 0) cam.boites.Add(new double[] { b.xMin, cam.h - cam.vhaut, b.xMax, cam.h }); } else { var b = bas.layout; if (b.width > 0) cam.boites.Add(new double[] { b.xMin, cam.h - b.height - 14, b.xMax, cam.h }); }
        }
        public void Oublier() => affiche = -1;
        // Courbe d'animation du web, cubic-bezier(a, b, c, d).
        static float Courbe(float x, float a, float b, float c, float d) { float bas = 0, haut = 1, t = x; for (int i = 0; i < 18; i++) { float v = 3 * (1 - t) * (1 - t) * t * a + 3 * (1 - t) * t * t * c + t * t * t; if (v < x) bas = t; else haut = t; t = (bas + haut) / 2; } return 3 * (1 - t) * (1 - t) * t * b + 3 * (1 - t) * t * t * d + t * t * t; }
        static float Vers(float v, float but, float pas) => v < but ? Mathf.Min(but, v + pas) : Mathf.Max(but, v - pas);

        // À chaque image : compteur qui glisse vers sa valeur, fiche, barre, messages, appui maintenu.
        public void Image(double dt)
        {
            horloge += dt; bool r = j.reglages.reduit; float d = (float)dt, vite = r ? 100 : 1;
            double v = s.illimite ? double.PositiveInfinity : s.e.pieces; bool fini = !double.IsInfinity(v); if (affiche < 0 || !fini) affiche = fini ? v : 0; affiche += (Math.Min(v, 1e18) - affiche) * (1 - Math.Exp(-9 * dt)); if (Math.Abs(v - affiche) < 1) affiche = v; T(pieces, fini ? Pages.Argent(affiche) : "∞");
            var a = appui; if (a != null && horloge >= a.quand) { a.n++; if (!Faire(a.a, true)) Arreter(); else if (appui == a) a.quand = horloge + Math.Max(90, 200 - a.n * 8) / 1000.0; }
            if (page != null) dedans.Query<Voile>().ForEach(v => v.Suivre());
            ouverture = Vers(ouverture, page != null ? 1 : 0, d * vite / .3f); if (ouverture == 0 && page == null) { if (feuille.resolvedStyle.display != DisplayStyle.None) feuille.style.display = DisplayStyle.None; }
            float k = page != null ? Courbe(ouverture, .25f, 1, .4f, 1) : 1 - Courbe(1 - ouverture, .25f, 1, .4f, 1); feuille.style.translate = new Translate(0, tire is (float, int, float) t ? t.d : (1 - k) * (Hauteur + 34)); feuille.style.visibility = Hauteur > 0 ? Visibility.Visible : Visibility.Hidden;
            bvisible = Vers(bvisible, page == null ? 1 : 0, d * vite / .28f); float q = page == null ? Courbe(bvisible, .3f, 1.2f, .4f, 1) : 1 - Courbe(1 - bvisible, .3f, 1.2f, .4f, 1); bas.style.translate = new Translate(0, Length.Percent((1 - q) * 120)); bas.style.opacity = Mathf.Clamp01(1 - (1 - bvisible) * 1.4f); bas.SetEnabled(page == null); bas.style.visibility = bvisible > 0 ? Visibility.Visible : Visibility.Hidden;
            if (monte < 1) { monte = Vers(monte, 1, d * vite / .4f); float m = Courbe(monte, .3f, 1.5f, .5f, 1); offre.style.translate = new Translate(0, 24 * (1 - m)); offre.style.opacity = Mathf.Clamp01(m); }
            if (mots.Count > 0)
            {
                double x = (horloge - motDepuis) / 2.6; if (x >= 1) { mots.RemoveAt(0); motDepuis = horloge; if (mots.Count > 0) ((TextElement)mot).text = mots[0]; Voir(mot, mots.Count > 0); }
                else { float f = x < .09 ? Courbe((float)(x / .09), .25f, .1f, .25f, 1) : x < .88 ? 1 : 1 - Courbe((float)((x - .88) / .12), .25f, .1f, .25f, 1); if (r) f = 1; bool fin = x > .5; mot.style.opacity = f; mot.style.translate = new Translate(0, (fin ? -8 : -14) * (1 - f)); float z = fin ? 1 : .9f + .1f * f; mot.style.scale = new Scale(new Vector2(z, z)); }
            }
        }
        public string Mot => mots.Count > 0 ? mots[0] : null;
        public void Dire(string m) { mots.Add(m); if (mots.Count == 1) { motDepuis = horloge; ((TextElement)mot).text = m; Voir(mot, true); } }
    }
}
