// Une page est un petit arbre de N, refait à chaque dessin. « Accorder » met l'écran à jour sans recréer :
// un bouton tenu reste le même bouton pendant que les prix bougent (port de accorder, js/ui/hud.js).
using System.Collections.Generic;
using TextElement = UnityEngine.UIElements.TextElement;
using UnityEngine.UIElements;

namespace Trone
{
    public enum Genre { Boite, Texte, Icone, Saisie, Jauge }
    public sealed class N
    {
        public Genre genre; public string classes = "", texte, cle, nom; public int graisse, interligne; public bool chiffres; public float part;
        public List<N> enfants;

        public static N D(string classes, params N[] e) { var n = new N { classes = classes, enfants = new List<N>() }; foreach (var x in e) if (x != null) n.enfants.Add(x); return n; }
        public static N D(string classes, List<N> e) => D(classes, e.ToArray());
        public static N T(string classes, string texte, int graisse = 600, int interligne = 125, bool nb = false) => new N { genre = Genre.Texte, classes = nb ? classes + " nb" : classes, texte = texte, graisse = graisse, interligne = interligne, chiffres = nb };
        public static N Nb(string classes, string texte, int graisse = 600, int interligne = 125) => T(classes, texte, graisse, interligne, true);
        public static N Ic(string source, string classes = "") => new N { genre = Genre.Icone, classes = "i " + classes, texte = source };
        public static N Vig(string id) => new N { genre = Genre.Icone, classes = "vig", texte = id == "carnet" ? id : "@" + id };
        public static N Jauge(double p) => new N { genre = Genre.Jauge, classes = "jauge", part = (float)Js.Round(System.Math.Max(0, System.Math.Min(1, p)) * 100) };
        // cle : « achat=… », « page=… » ou « act=… » ; nom : ce que lit un lecteur d'écran sur le web, gardé pour les essais.
        public static N B(string classes, string cle, string nom, params N[] e) { var n = D(classes + " bouton", e); n.cle = cle; n.nom = nom; return n; }
        public static N Saisie(string valeur) => new N { genre = Genre.Saisie, classes = "saisie", texte = valeur };
    }

    public static class Arbre
    {
        static VisualElement Faire(N n)
        {
            VisualElement e;
            switch (n.genre)
            {
                case Genre.Texte: e = new Texte(); break;
                case Genre.Icone: e = new Icone(); break;
                case Genre.Jauge: e = new VisualElement(); { var b = new VisualElement { pickingMode = PickingMode.Ignore }; b.AddToClassList("b"); e.Add(b); } break;
                case Genre.Saisie: { var t = new TextField { maxLength = 22, isDelayed = false, name = "nom" }; t.style.unityFontDefinition = new FontDefinition { fontAsset = Polices.De(800) }; e = t; break; }
                default: e = new Boite(); break;
            }
            e.pickingMode = PickingMode.Ignore; return e;
        }
        public static void Accorder(VisualElement parent, IReadOnlyList<N> l)
        {
            for (int i = 0; i < l.Count; i++)
            {
                var n = l[i]; var e = i < parent.childCount ? parent[i] : null;
                if (e == null || !(e.userData is N o) || o.genre != n.genre || (o.cle == null) != (n.cle == null)) { if (e != null) parent.RemoveAt(i); e = Faire(n); parent.Insert(i, e); Mettre(e, null, n); }
                else Mettre(e, o, n);
            }
            while (parent.childCount > l.Count) parent.RemoveAt(parent.childCount - 1);
        }
        static void Mettre(VisualElement e, N o, N n)
        {
            e.userData = n;
            if (o == null || o.classes != n.classes) { if (o != null) foreach (var c in o.classes.Split(' ')) if (c != "") e.RemoveFromClassList(c); foreach (var c in n.classes.Split(' ')) if (c != "") e.AddToClassList(c); }
            if (o == null && n.cle != null) { e.pickingMode = PickingMode.Position; e.focusable = true; }
            switch (n.genre)
            {
                case Genre.Texte:
                    var t = (TextElement)e; if (t.text != n.texte) t.text = n.texte;
                    var tx = (Texte)e; if (tx.graisse != n.graisse || tx.interligne != n.interligne) { tx.graisse = n.graisse; tx.interligne = n.interligne; }
                    if (o == null || o.graisse != n.graisse || o.interligne != n.interligne || o.chiffres != n.chiffres) e.style.unityFontDefinition = new FontDefinition { fontAsset = Polices.De(n.graisse, n.interligne, n.chiffres) }; break;
                case Genre.Icone: ((Icone)e).Source = n.texte; break;
                case Genre.Jauge: if (o == null || o.part != n.part) e[0].style.width = Length.Percent(n.part); break;
                case Genre.Saisie: var s = (TextField)e; if (o == null || s.focusController?.focusedElement != s && s.value != n.texte) s.SetValueWithoutNotify(n.texte); break;
                default: Accorder(e, n.enfants); break;
            }
        }
    }
}
