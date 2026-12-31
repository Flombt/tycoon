// Fabrique les éléments à l'écran à partir des balises écrites par Pages.cs : chaque balise devient un élément
// portant ses classes, plus « n-balise ». Les écarts (gap) et les grilles du style web sont posés ici.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace ClesEnMain
{
    // Un bouton : l'action qu'il porte (data-a), répétable ou non. Hud.cs reçoit les appuis.
    public sealed class Bouton : VisualElement
    {
        public string a, libelle; public bool repete; bool _inactif;
        public bool inactif { get => _inactif; set { _inactif = value; focusable = !value; EnableInClassList("inactif", value); } }
        public Bouton(string a, params string[] classes) { this.a = a; focusable = true; AddToClassList("bouton"); foreach (string c in classes) AddToClassList(c); }
    }
    // Réglette de 0 à 100 par pas de 5.
    public sealed class Curseur : VisualElement
    {
        public readonly string cle; public int valeur; public Action<int, bool> change; readonly VisualElement fait, bille; bool tenu;
        public Curseur(string cle, int v)
        {
            this.cle = cle; valeur = v; AddToClassList("curseur"); focusable = true; VisualElement E(string c) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; e.AddToClassList(c); Add(e); return e; }
            E("piste"); fait = E("fait"); bille = E("bille"); RegisterCallback<GeometryChangedEvent>(e => Poser());
            RegisterCallback<PointerDownEvent>(e => { tenu = true; this.CapturePointer(e.pointerId); Lire(e.localPosition.x); e.StopPropagation(); });
            RegisterCallback<PointerMoveEvent>(e => { if (tenu) { Lire(e.localPosition.x); e.StopPropagation(); } });
            RegisterCallback<PointerUpEvent>(e => { if (!tenu) return; tenu = false; this.ReleasePointer(e.pointerId); e.StopPropagation(); change?.Invoke(valeur, true); });
            RegisterCallback<NavigationMoveEvent>(e => { int d = e.direction == NavigationMoveEvent.Direction.Right ? 5 : e.direction == NavigationMoveEvent.Direction.Left ? -5 : 0; if (d != 0) { valeur = Mathf.Clamp(valeur + d, 0, 100); Poser(); change?.Invoke(valeur, false); change?.Invoke(valeur, true); } });
        }
        void Lire(float x) { int v = Mathf.Clamp(Mathf.RoundToInt((x - 8) / Mathf.Max(1, layout.width - 16) * 20), 0, 20) * 5; if (v == valeur) return; valeur = v; Poser(); change?.Invoke(v, false); }
        void Poser() { float x = (layout.width - 16) * valeur / 100f; if (float.IsNaN(x)) return; bille.style.left = x; fait.style.width = x + 8; }
    }

    // Opacité de groupe du web (UI Toolkit applique l'opacité à chaque élément, pas au groupe) : la carte reste opaque
    // et le dégradé de la fiche repasse par-dessus, à la même place et à la transparence complémentaire.
    public sealed class Voile : VisualElement
    {
        public static Texture2D degrade; public static VisualElement feuille; float haut = float.NaN, grand;
        public Voile(float opacite, float bord)
        {
            pickingMode = PickingMode.Ignore; AddToClassList("voile"); var t = style; t.position = Position.Absolute; t.left = t.top = t.right = t.bottom = -bord; t.opacity = 1 - opacite; t.backgroundImage = degrade; t.backgroundRepeat = new BackgroundRepeat(Repeat.NoRepeat, Repeat.NoRepeat);
            t.borderTopLeftRadius = t.borderTopRightRadius = t.borderBottomLeftRadius = t.borderBottomRightRadius = 18;
        }
        public void Suivre()
        {
            if (feuille == null || float.IsNaN(layout.height)) return; float h = feuille.layout.height, y = worldBound.y - feuille.worldBound.y; if (float.IsNaN(h) || Mathf.Abs(y - haut) < .25f && h == grand) return;
            haut = y; grand = h; style.backgroundSize = new BackgroundSize(Length.Percent(100), h); style.backgroundPositionY = new BackgroundPosition(BackgroundPositionKeyword.Top, -y);
        }
    }

    public sealed class Balises
    {
        static readonly Dictionary<string, float> ECARTS = new Dictionary<string, float> { ["ligne"] = 10, ["lieux"] = 6, ["lieu"] = 9, ["onglets"] = 7, ["prime"] = 4, ["chaine"] = 6, ["etoiles"] = 1, ["gros"] = 7, ["deux"] = 9, ["reglage"] = 10, ["aide"] = 12, ["n-ul"] = 6 };
        readonly Action<Curseur, int, bool> regler; readonly Action<string, string> saisir; readonly Func<int> taille;
        public Balises(Action<Curseur, int, bool> regler, Action<string, string> saisir, Func<int> taille) { this.regler = regler; this.saisir = saisir; this.taille = taille; }

        public void Monter(VisualElement parent, string html, float ecart = 0) { foreach (var n in Noeud.Lire(html).enfants) if (n.tag != null) parent.Add(Voiler(Faire(n, false))); Espacer(parent, ecart, false); }
        static VisualElement Voiler(VisualElement v) { float o = v.ClassListContains("ferme") ? .75f : v.ClassListContains("suite") ? .78f : 1; if (o < 1) v.Add(new Voile(o, 3)); return v; }
        static void Espacer(VisualElement p, float e, bool rang) { if (e <= 0) return; bool premier = true; foreach (var c in p.Children()) { if (c.ClassListContains("puce") || c.ClassListContains("fond") || c.ClassListContains("voile")) continue; if (!premier) { if (rang) c.style.marginLeft = e; else c.style.marginTop = e; } premier = false; } }
        static bool Riche(Noeud n) => n.brut == null && (n.texte != null || (n.tag == "i" || n.tag == "strong" || n.tag == "br") && n.enfants.All(Riche));
        string Mots(Noeud n)
        {
            var b = new StringBuilder();
            foreach (var e in n.enfants)
                if (e.texte != null) b.Append(e.texte); else if (e.tag == "br") b.Append('\n'); else if (e.tag == "i") b.Append("<color=#718697>").Append(Mots(e)).Append("</color>");
                else b.Append("<size=").Append((16 * taille() / 100f).ToString(CultureInfo.InvariantCulture)).Append("><color=").Append(e["class"] == "or" ? "#a86d00" : "#0b7d4b").Append('>').Append(Mots(e)).Append("</color></size>");
            return b.ToString();
        }
        static VisualElement Vide(string c) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; e.AddToClassList(c); return e; }

        VisualElement Faire(Noeud n, bool gris, bool couleur = false)
        {
            if (n.texte != null) return new TextElement { text = n.texte, pickingMode = PickingMode.Ignore, enableRichText = false };
            if (n.brut != null) return new Svg(n.brut, gris && !couleur, gris && !couleur ? .65f : 1) { fond = gris && !couleur ? Svg.C("#dfe4e8") : (Color?)null, saturation = gris && couleur ? .5f : 1 };
            var classes = (n["class"] ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).ToList(); bool C(string c) => classes.Contains(c);
            if (n.tag == "input" && n["type"] == "range") { var c = new Curseur(n["data-c"], int.Parse(n["value"], CultureInfo.InvariantCulture)); c.change = (v, fin) => regler(c, v, fin); return c; }
            if (n.tag == "input")
            {
                var t = new TextField { maxLength = int.Parse(n["maxlength"], CultureInfo.InvariantCulture), value = n["value"], name = "nom" }; t.textEdition.placeholder = n["placeholder"]; t.AddToClassList("saisie"); t.SetEnabled(n["disabled"] == null); string cle = n["data-c"];
                t.RegisterCallback<FocusOutEvent>(e => saisir(cle, t.value)); t.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) t.Blur(); }, TrickleDown.TrickleDown); return t;
            }
            VisualElement v;
            if (n.tag == "button") { var b = new Bouton(n["data-a"]) { repete = n["data-repete"] != null }; b.inactif = n["disabled"] != null; b.libelle = Brut(n); v = b; }
            else if (n.tag == "h3" && n.enfants.Count == 1 && n.enfants[0].tag == "u") { v = Vide("souligne"); v.Add(Vide("fond")); var t = new TextElement { text = Mots(n.enfants[0]), pickingMode = PickingMode.Ignore }; v.Add(t); }
            else if (n.enfants.Count > 0 && n.enfants.All(Riche) && n.tag != "i") v = new TextElement { text = Mots(n) };
            else v = new VisualElement();
            if (n.tag != "button") v.pickingMode = PickingMode.Ignore; v.AddToClassList("n-" + n.tag);
            foreach (string c in classes) v.AddToClassList(c == "grand" ? "grandeur" : c); if (n["id"] != null) v.name = n["id"];
            string style = n["style"]; if (style != null && style.StartsWith("width:")) v.style.width = Length.Percent(float.Parse(style.Substring(6).TrimEnd('%'), CultureInfo.InvariantCulture));
            if (style != null && style.StartsWith("background:")) { var c = Svg.C(style.Substring(11)); if (gris) c = Svg.Desaturer(c, .5f); v = Vide("pastille"); var d = Vide("dedans-pastille"); d.style.backgroundColor = c; v.Add(d); return v; }
            if (v is TextElement || v.ClassListContains("souligne")) return v;
            if (n.tag == "i" && n.enfants.Count == 0 && !C("puce")) { v.AddToClassList("bascule"); v.Add(Vide("bille")); return v; }
            bool eteint = gris || n["disabled"] != null; if (n.tag == "i" && n.enfants.Count == 1 && n.enfants[0].brut != null) { v.Add(new Svg(n.enfants[0].brut, !C("on"), C("on") ? 1 : .32f)); return v; }

            if (C("couleurs"))                                  // grille de trois colonnes
            {
                for (int k = 0; k < n.enfants.Count; k += 3) { var r = Vide("rang"); for (int i = k; i < k + 3; i++) if (i < n.enfants.Count) { bool non = n.enfants[i]["disabled"] != null; var b = Faire(n.enfants[i], non, true); Espacer(b, 5, false); if (non) b.Add(new Voile(.75f, 3)); r.Add(b); } else r.Add(Vide("bouton")); Espacer(r, 9, true); v.Add(r); }
                Espacer(v, 9, false); return v;
            }
            foreach (var e in n.enfants) v.Add(Faire(e, eteint, couleur));
            if (C("tete") && !C("seul")) { var r = Vide("rang-tete"); var a = v[0]; var b = v[1]; r.Add(a); b.AddToClassList("reste"); r.Add(b); v.Insert(0, r); }
            if (C("tete") && !C("seul")) return v;
            if (n.tag == "ul" && C("aide")) { Espacer(v, 12, false); foreach (var l in v.Children()) Espacer(l, 11, true); return v; }
            if (n.tag == "ul") { Espacer(v, 6, true); return v; }
            if (n.tag == "b" && v.childCount > 1) { Espacer(v, 4, true); return v; }
            if (C("chaine")) { foreach (var l in v.Children()) Espacer(l, 8, true); Espacer(v, 6, false); return v; }
            foreach (string c in classes) if (ECARTS.TryGetValue(c, out float g)) { Espacer(v, g, c != "lieux"); break; }
            if (C("carte")) { var dernier = v.Children().LastOrDefault(x => x.ClassListContains("reglage")); dernier?.AddToClassList("dernier"); }
            return v;
        }
        static string Brut(Noeud n) => n.brut != null ? "" : n.texte ?? string.Join(" ", n.enfants.Select(Brut).Where(t => t.Length > 0));
    }
}
