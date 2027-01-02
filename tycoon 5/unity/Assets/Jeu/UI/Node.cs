// Le contenu des feuilles se décrit en nœuds légers, puis se reporte sur les éléments déjà affichés :
// un même élément reste en place d'une mise à jour à l'autre (équivalent de sync et patch dans js/ui/hud.js).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Orbitri
{
    public enum Kind { Box, Text, Icon, Image, Range, Field }

    public sealed class Node
    {
        public Kind Kind;
        public string Class = "", Text = "", Act, Data, Icon, Color;
        public float Size;                 // pictogramme : taille en « rem »
        public float Fill = -1;            // largeur en %, pour les jauges
        public float Value;                // réglette, 0..1
        public Texture2D Picture;
        public List<Node> Kids;

        // ------------------------------------------------------------- écriture courte
        public static Node E(string cls, params object[] kids) => new Node { Class = cls }.Add(kids);
        public static Node T(string cls, string text) => new Node { Kind = Kind.Text, Class = cls, Text = text };
        public static Node I(string icon, float rem, string color = null) => new Node { Kind = Kind.Icon, Class = "icon", Icon = icon, Size = rem, Color = color };
        public static Node P(string cls, Texture2D picture) => new Node { Kind = Kind.Image, Class = cls, Picture = picture };
        public Node Add(params object[] kids)
        {
            foreach (var k in kids)
                if (k is Node n) (Kids ??= new List<Node>()).Add(n);
                else if (k is IEnumerable<Node> list) (Kids ??= new List<Node>()).AddRange(list);
            return this;
        }
        public Node Do(string act, string data = null) { Act = act; Data = data; return this; }
        public Node Width(double percent) { Fill = (float)Math.Max(0, Math.Min(100, percent)); return this; }
    }

    // Un élément affiché : ce qu'il déclenche, et son habillage (ombre dure, ombre douce, face).
    public sealed class El : VisualElement
    {
        public Kind Kind;
        public string Act, Data;
        public int Skin;                   // nombre d'éléments d'habillage placés avant le contenu
        public Label Label;
        public TextField Field;
        public string Class = "";
        internal string icon;
        internal Texture2D picture;
        internal float size = -1, fill = -2;
        public El Child(int i) => (El)this[Skin + i];
        public int Count => childCount - Skin;
        public bool Has(string cls) => ClassListContains(cls);
    }

    public static class Dress
    {
        // ombre dure décalée de Drop, ombre douce décalée de Soft et floue sur Blur
        sealed class Skin { public float Radius, Drop, Soft, Blur, Alpha; }
        static readonly Dictionary<string, Skin> skins = new Dictionary<string, Skin>
        {
            ["pill"] = new Skin { Radius = 22, Drop = 3, Soft = 6, Blur = 14, Alpha = .35f }, ["planet"] = new Skin { Radius = 28, Drop = 3, Soft = 6, Blur = 14, Alpha = .35f }, ["round"] = new Skin { Radius = 24, Drop = 3, Soft = 6, Blur = 14, Alpha = .35f },
            ["go"] = new Skin { Radius = 20, Soft = 6, Blur = 14, Alpha = .4f }, ["key"] = new Skin { Radius = 18, Drop = 4, Soft = 8, Blur = 16, Alpha = .4f }, ["sheet"] = new Skin { Radius = 26, Soft = -10, Blur = 34, Alpha = .5f },
            ["tab"] = new Skin { Radius = 14, Drop = 3 }, ["mark"] = new Skin { Radius = 16, Drop = 3, Soft = 6, Blur = 14, Alpha = .4f }, ["shut"] = new Skin { Radius = 25, Soft = 4, Blur = 10, Alpha = .4f }, ["row"] = new Skin { Radius = 18, Drop = 3 }, ["buy"] = new Skin { Radius = 15, Drop = 4 }, ["act"] = new Skin { Radius = 15, Drop = 4 },
            ["note"] = new Skin { Radius = 20, Drop = 3, Soft = 8, Blur = 20, Alpha = .45f },
        };
        // corps et graisse des textes (801 et 901 : chiffres de même largeur) : 1 rem = 16 pixels, 19,5 en texte agrandi
        static readonly Dictionary<string, (float rem, int weight)> type = new Dictionary<string, (float, int)>
        {
            ["money"] = (1.08f, 800), ["plus"] = (.95f, 800), ["percent"] = (.84f, 900), ["double"] = (1, 900), ["left"] = (.88f, 801), ["word"] = (1, 800), ["go-word"] = (1.12f, 800), ["title"] = (1.1f, 900), ["h2"] = (1.36f, 900), ["rank"] = (.95f, 700),
            ["part"] = (.92f, 800), ["figure"] = (1, 901), ["unit"] = (.74f, 700), ["name"] = (1.02f, 900), ["val"] = (.93f, 801), ["scale"] = (.78f, 900), ["verb"] = (.86f, 900), ["price"] = (1.05f, 901), ["badge"] = (1, 900), ["need-word"] = (1, 900), ["act-word"] = (1, 900), ["gain-word"] = (1, 900),
            ["tab-word"] = (1, 900), ["find-word"] = (.78f, 700), ["times"] = (.74f, 700), ["total"] = (2, 900), ["p"] = (1, 700), ["set-word"] = (1, 800), ["help-word"] = (1, 700), ["note-word"] = (1, 800), ["note-small"] = (.95f, 900), ["field"] = (1, 700), ["halt-word"] = (1.1f, 700), ["float"] = (1, 800),
        };
        static readonly Dictionary<int, FontDefinition> fonts = new Dictionary<int, FontDefinition>();
        static readonly Dictionary<string, Texture2D> shadows = new Dictionary<string, Texture2D>();
        public static float Rem = 16;

        public static void Font(int weight, FontDefinition f) => fonts[weight] = f;
        public static FontDefinition Font(int weight) => fonts.TryGetValue(weight, out var f) ? f : default;

        // ombre floue d'un rectangle arrondi, étirée en neuf morceaux
        static Texture2D Shadow(float radius, float blur)
        {
            string key = radius + "/" + blur;
            if (shadows.TryGetValue(key, out var t)) return t;
            int edge = Mathf.CeilToInt(radius + blur), n = edge * 2 + 2; float sigma = blur / 2, half = n / 2f - blur;
            t = new Texture2D(n, n, TextureFormat.RGBA32, false, false) { wrapMode = TextureWrapMode.Clamp, name = "Ombre douce" };
            var p = new Color32[n * n];
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float ax = Mathf.Abs(x + .5f - n / 2f) - half + radius, ay = Mathf.Abs(y + .5f - n / 2f) - half + radius, d = new Vector2(Mathf.Max(ax, 0), Mathf.Max(ay, 0)).magnitude + Mathf.Min(Mathf.Max(ax, ay), 0) - radius;
                float u = d / sigma, a = 1 / (1 + Mathf.Exp(1.702f * u)); if (d > blur) a = 0;
                p[y * n + x] = new Color32(6, 10, 30, (byte)Mathf.RoundToInt(a * 255));
            }
            t.SetPixels32(p); t.Apply(false, true);
            return shadows[key] = t;
        }
        static void Clothe(El e, string cls)
        {
            Skin s = null; foreach (string c in cls.Split(' ')) if (skins.TryGetValue(c, out s)) break;
            int want = s == null ? 0 : (s.Blur > 0 ? 1 : 0) + (s.Drop > 0 ? 1 : 0) + 1;
            if (want == e.Skin) return;
            while (e.Skin > 0) { e.RemoveAt(0); e.Skin--; }
            if (s == null) return;
            VisualElement Layer(string name) { var l = new VisualElement { pickingMode = PickingMode.Ignore }; l.AddToClassList(name); e.Insert(e.Skin++, l); return l; }
            if (s.Blur > 0)
            {
                var l = Layer("soft"); int edge = Mathf.CeilToInt(s.Radius + s.Blur);
                l.style.left = l.style.right = -s.Blur; l.style.top = s.Soft - s.Blur; l.style.bottom = -s.Soft - s.Blur; l.style.backgroundImage = Shadow(s.Radius, s.Blur); l.style.opacity = s.Alpha;
                l.style.unitySliceLeft = l.style.unitySliceRight = l.style.unitySliceTop = l.style.unitySliceBottom = edge;
            }
            if (s.Drop > 0) { var l = Layer("shade"); l.style.top = s.Drop; l.style.bottom = -s.Drop; }
            Layer("face");
        }

        static El Make(Kind kind)
        {
            var e = new El { Kind = kind, pickingMode = PickingMode.Position };
            e.AddToClassList("el");
            if (kind == Kind.Text) { e.Label = new Label { pickingMode = PickingMode.Ignore }; e.Label.AddToClassList("text"); e.Label.enableRichText = true; e.Add(e.Label); }
            else if (kind == Kind.Icon || kind == Kind.Image) e.pickingMode = PickingMode.Ignore;
            else if (kind == Kind.Range) { foreach (string c in new[] { "rail", "done-rail", "thumb" }) { var v = new VisualElement { pickingMode = PickingMode.Ignore }; v.AddToClassList(c); e.Add(v); } }
            else if (kind == Kind.Field) { e.Field = new TextField { maxLength = 18 }; e.Field.AddToClassList("input"); e.Add(e.Field); }
            return e;
        }
        static void Apply(El e, Node n)
        {
            if (e.Class != n.Class)
            {
                foreach (string c in e.Class.Split(' ')) if (c != "") e.RemoveFromClassList(c);
                foreach (string c in n.Class.Split(' ')) if (c != "") e.AddToClassList(c);
                e.Class = n.Class; e.size = -1;
                if (n.Kind == Kind.Box) Clothe(e, n.Class);
            }
            e.Act = n.Act; e.Data = n.Data;
            if (n.Kind == Kind.Text)
            {
                if (e.Label.text != n.Text) e.Label.text = n.Text;
                if (e.size != Rem) { e.size = Rem; Write(e.Label, n.Class); }
            }
            else if (n.Kind == Kind.Icon)
            {
                string key = n.Icon + n.Color;
                if (e.icon != key) { e.icon = key; e.style.backgroundImage = Icons.Get(n.Icon, n.Color); Ticket(e, n); e.size = -1; }
                if (e.size != n.Size * Rem) { e.size = n.Size * Rem; e.style.width = e.style.height = e.size; if (e.childCount > 0) { var l = (Label)e[0]; l.style.fontSize = e.size * 13 / 32; } }
            }
            else if (n.Kind == Kind.Image) { if (e.picture != n.Picture) { e.picture = n.Picture; e.style.backgroundImage = n.Picture; } }
            else if (n.Kind == Kind.Range) { float w = n.Value * 100; if (e.fill != w) { e.fill = w; e[1].style.width = Length.Percent(w); e[2].style.left = Length.Percent(w); e[2].style.marginLeft = -16 * n.Value; } }
            else if (n.Kind == Kind.Field) { if (e.size != Rem) { e.size = Rem; Write(e.Field, "field"); } if (e.Field.focusController?.focusedElement == null && e.Field.value != n.Text) e.Field.SetValueWithoutNotify(n.Text); }
            if (n.Fill >= 0 && e.fill != n.Fill) { e.fill = n.Fill; e.style.width = Length.Percent(n.Fill); }
        }
        // le « ×2 » du ticket est un texte
        static void Ticket(El e, Node n)
        {
            e.Clear(); if (n.Icon != "ticket") return;
            var l = new Label("×2") { pickingMode = PickingMode.Ignore }; l.AddToClassList("text"); l.AddToClassList("ticket-word"); l.style.unityFontDefinition = Font(900); e.Add(l);
        }
        public static void Write(VisualElement e, string cls)
        {
            foreach (string c in cls.Split(' ')) if (type.TryGetValue(c, out var t)) { e.style.fontSize = c != "percent" ? t.rem * Rem : cls.Contains("full") ? 11 : Math.Min(14, t.rem * Rem);   // le pourcentage reste dans son anneau
                e.style.unityFontDefinition = Font(t.weight); return; }
        }

        // un élément ne sert qu'à un usage : Unity affiche mal (« Assertion failed ») une ligne recyclée en case de trouvaille
        static string First(string cls) { int i = cls.IndexOf(' '); return i < 0 ? cls : cls.Substring(0, i); }
        public static void Sync(El parent, IReadOnlyList<Node> want)
        {
            int n = want?.Count ?? 0;
            for (int i = 0; i < n; i++)
            {
                var node = want[i]; El e = i < parent.Count ? parent.Child(i) : null;
                if (e == null) parent.Add(e = Make(node.Kind));
                else if (e.Kind != node.Kind || First(e.Class) != First(node.Class)) { parent.RemoveAt(parent.Skin + i); parent.Insert(parent.Skin + i, e = Make(node.Kind)); }
                Apply(e, node);
                e.EnableInClassList("first", i == 0);
                if (node.Kind == Kind.Box) Sync(e, node.Kids);
            }
            while (parent.Count > n) parent.RemoveAt(parent.childCount - 1);
        }
        public static El Build(Node node) { var e = Make(node.Kind); Apply(e, node); if (node.Kind == Kind.Box) Sync(e, node.Kids); return e; }
        public static void Set(El e, Node node) { Apply(e, node); Sync(e, node.Kids); }
    }
}
