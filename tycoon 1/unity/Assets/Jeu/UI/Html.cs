// Le web décrit ses pages en HTML. Ici, le même texte devient un arbre d'éléments UI Toolkit : les pages restent lisibles
// côte à côte avec leur version JavaScript. Une page redonnée à l'identique ne coûte rien ; modifiée, seul ce qui change est repris.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UIElements;

namespace Usine
{
    public sealed class Node
    {
        public string tag, text = "", cls = "";
        public readonly Dictionary<string, string> attributes = new Dictionary<string, string>();
        public readonly List<Node> kids = new List<Node>();
        public VisualElement view;
        public string Get(string k) => attributes.TryGetValue(k, out var v) ? v : null;
        // Texte seul, ou texte avec des mots en gras : une seule étiquette.
        public bool Leaf => kids.Count > 0 && kids.All(k => k.tag == "" || kids.Count > 1 && k.tag == "strong" && k.cls == "" && k.kids.All(q => q.tag == ""));
        public bool Rich => kids.Count > 1;
        public string Words => Rich ? string.Concat(kids.Select(k => k.tag == "" ? k.text : "<b>" + k.kids[0].text + "</b>")) : kids[0].text;

        public static List<Node> Parse(string html)
        {
            var root = new Node { tag = "root" }; var stack = new List<Node> { root }; int i = 0;
            while (i < html.Length)
            {
                var top = stack[stack.Count - 1];
                if (html[i] != '<')
                {
                    int e = html.IndexOf('<', i); if (e < 0) e = html.Length;
                    string t = html.Substring(i, e - i); i = e;
                    if (t.Trim(' ', '\n', '\r', '\t').Length > 0) top.kids.Add(new Node { tag = "", text = Unescape(t) });
                    continue;
                }
                int end = html.IndexOf('>', i);
                if (html[i + 1] == '/') { stack.RemoveAt(stack.Count - 1); i = end + 1; continue; }
                bool alone = html[end - 1] == '/'; int k = i + 1, stop = alone ? end - 1 : end;
                while (k < stop && html[k] != ' ') k++;
                var n = new Node { tag = html.Substring(i + 1, k - i - 1) };
                while (true)
                {
                    while (k < stop && html[k] == ' ') k++;
                    if (k >= stop) break;
                    int b = k; while (k < stop && html[k] != '=' && html[k] != ' ') k++;
                    string name = html.Substring(b, k - b), value = "";
                    if (k < stop && html[k] == '=') { char q = html[k + 1]; int f = html.IndexOf(q, k + 2); value = Unescape(html.Substring(k + 2, f - k - 2)); k = f + 1; }
                    if (name == "class") n.cls = value.Trim(); else n.attributes[name] = value;
                }
                top.kids.Add(n); if (!alone) stack.Add(n);
                i = end + 1;
            }
            return root.kids;
        }
        static string Unescape(string t) => t.IndexOf('&') < 0 ? t : t.Replace("&lt;", "<").Replace("&gt;", ">").Replace("&quot;", "\"").Replace("&#39;", "'").Replace("&amp;", "&");
    }

    // Une zone dont le contenu est écrit en HTML.
    public sealed class Html
    {
        readonly VisualElement box; readonly Hud hud; List<Node> now = new List<Node>(); string last;
        public Html(VisualElement box, Hud hud) { this.box = box; this.hud = hud; }

        public bool Set(string html)
        {
            if (html == last) return false;
            last = html; var next = Node.Parse(html);
            if (next.Count == now.Count && now.Count > 0) for (int i = 0; i < next.Count; i++) Update(now[i], next[i], box);
            else { box.Clear(); foreach (var n in next) box.Add(Make(n)); }
            now = next; Decor.Space(box, string.Join(" ", box.GetClasses()), hud.large);
            return true;
        }
        public void Forget() { last = null; now = new List<Node>(); box.Clear(); }

        // Vrai si l'élément existant a pu être gardé.
        void Update(Node a, Node b, VisualElement parent)
        {
            if (a.tag != b.tag || a.Leaf != b.Leaf || a.Leaf && a.Rich != b.Rich || !a.Leaf && a.kids.Count != b.kids.Count || a.Get("id") != b.Get("id"))
            {
                int at = a.view.parent.IndexOf(a.view); var old = a.view; var home = old.parent;
                var v = Make(b); v.style.marginLeft = old.style.marginLeft; v.style.marginTop = old.style.marginTop;
                home.Insert(at, v); old.RemoveFromHierarchy();
                return;
            }
            b.view = a.view;
            if (a.cls != b.cls) { foreach (string c in Split(a.cls)) b.view.RemoveFromClassList(c); foreach (string c in Split(b.cls)) b.view.AddToClassList(c); }
            Apply(b);
            if (b.tag == "") { if (a.text != b.text) ((Label)b.view).text = b.text; }
            else if (b.Leaf) { if (a.Words != b.Words) ((Label)Inner(b)).text = b.Words; }
            else for (int i = 0; i < b.kids.Count; i++) Update(a.kids[i], b.kids[i], b.view);
        }
        static VisualElement Inner(Node n) => n.view is Label ? n.view : n.view.Q<Label>();
        static readonly char[] Space = { ' ' };
        static string[] Split(string s) => s.Split(Space, StringSplitOptions.RemoveEmptyEntries);

        static Label Text(string t, bool rich) => new Label { enableRichText = rich, text = t, pickingMode = PickingMode.Ignore };

        VisualElement Make(Node n)
        {
            VisualElement v;
            if (n.tag == "") { v = n.view = Text(n.text, false); return v; }
            bool leaf = n.Leaf;
            switch (n.tag)
            {
                case "icon": v = new Icon(n.Get("name")); break;
                case "button": v = new Tap(hud); break;
                case "range": v = new Slide(hud); break;
                case "input": v = new TextField { maxLength = int.Parse(n.Get("maxlength")), value = n.Get("value"), selectAllOnFocus = true }; break;
                default: v = leaf ? Text(n.Words, n.Rich) : new VisualElement { pickingMode = PickingMode.Ignore }; break;
            }
            n.view = v;
            if (n.Get("id") is string id) v.name = id;
            if (n.tag.Length > 0 && n.tag != "div" && n.tag != "span" && n.tag != "icon") v.AddToClassList(n.tag);
            foreach (string c in Split(n.cls)) { v.AddToClassList(c); Decor.Dress(v, c); if (Heavy.Contains(c)) Weigh(v, 800); else if (c == "link") Weigh(v, 700); }
            if (n.tag == "b" || n.tag == "strong") Weigh(v, 800); else if (n.tag == "small" && box.ClassListContains("col")) Weigh(v, 700);
            Apply(n);
            if (v is Label) return v;
            if (leaf) { v.Add(Text(n.Words, n.Rich)); return v; }
            foreach (var k in n.kids) v.Add(Make(k));
            Decor.Space(v, n.cls, hud.large);
            return v;
        }

        static readonly HashSet<string> Heavy = new HashSet<string> { "slow", "rate", "h3", "tile", "tb", "plain", "toast", "tag", "num", "gems2", "field" };
        static void Weigh(VisualElement v, int w) => v.style.unityFontDefinition = FontDefinition.FromSDFFont(Fonts.Weight(w));

        static void Apply(Node n)
        {
            if (n.view is Tap t) { t.data = n; t.Off = n.Get("disabled") != null; }
            if (n.view is Icon i) i.Name = n.Get("name");
            if (n.view is Slide s) s.Set(n.Get("key"), int.Parse(n.Get("value")));
            if (n.Get("title") is string tip && n.view.childCount == 0 && n.tag == "i") n.view.tooltip = tip;
            if (!(n.Get("style") is string style)) return;
            foreach (string part in style.Split(';'))
            {
                int c = part.IndexOf(':'); string k = part.Substring(0, c).Trim(), w = part.Substring(c + 1).Trim();
                if (k == "width" || k == "left") { var l = Length.Percent(float.Parse(w.TrimEnd('%'), CultureInfo.InvariantCulture)); if (k == "width") n.view.style.width = l; else n.view.style.left = l; }
                else if (k == "tint") n.view.style.backgroundColor = Tone.Rgb(w);
                else if (k == "c") { var tone = Tone.Rgb(w); n.view.style.backgroundColor = tone; n.view.style.borderBottomColor = Tone.Mix(tone, Color.black, .17f); }
            }
        }
    }

    // Un bouton : toucher, Entrée ou Espace.
    public sealed class Tap : VisualElement
    {
        readonly Hud hud; bool off;
        public Node data;
        public bool Off { get => off; set { off = value; EnableInClassList("off", value); focusable = !value; } }
        public Tap(Hud hud)
        {
            this.hud = hud; focusable = true;
            this.AddManipulator(new Clickable(Press));
            RegisterCallback<NavigationSubmitEvent>(e => { Press(); e.StopPropagation(); });
            RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Space) { Press(); e.StopPropagation(); } });
            RegisterCallback<FocusInEvent>(_ => MarkDirtyRepaint()); RegisterCallback<FocusOutEvent>(_ => MarkDirtyRepaint());
            generateVisualContent += Ring;
        }
        public void Press() { if (!off) hud.Press(data); }
        void Ring(MeshGenerationContext c)
        {
            if (!hud.game.keyboard || focusController?.focusedElement != this) return;
            var r = new Rect(-3.5f, -3.5f, layout.width + 7, layout.height + 7); var g = c.painter2D;
            g.strokeColor = Tone.Rgb("#ffbe2e"); g.lineWidth = 3; g.BeginPath(); Decor.Round(g, r, resolvedStyle.borderTopLeftRadius + 3.5f); g.Stroke();
        }
    }

    // Réglette de volume : même dessin que celle du navigateur.
    public sealed class Slide : VisualElement
    {
        readonly Hud hud; string key; int value; bool held;
        public Slide(Hud hud)
        {
            this.hud = hud; focusable = true; AddToClassList("slide");
            generateVisualContent += Paint;
            RegisterCallback<PointerDownEvent>(e => { held = true; this.CapturePointer(e.pointerId); Move(e.localPosition.x); e.StopPropagation(); });
            RegisterCallback<PointerMoveEvent>(e => { if (held) Move(e.localPosition.x); });
            RegisterCallback<PointerUpEvent>(e => { held = false; this.ReleasePointer(e.pointerId); });
            RegisterCallback<PointerCaptureOutEvent>(_ => held = false);
            RegisterCallback<KeyDownEvent>(e => { int d = e.keyCode == KeyCode.RightArrow || e.keyCode == KeyCode.UpArrow ? 5 : e.keyCode == KeyCode.LeftArrow || e.keyCode == KeyCode.DownArrow ? -5 : 0; if (d != 0) { Change(value + d); e.StopPropagation(); } });
        }
        float Thumb => 16 / hud.unit;
        public void Set(string k, int v) { key = k; if (held || value == v) return; value = v; MarkDirtyRepaint(); }
        void Move(float x) => Change((int)Js.Round((x - Thumb / 2) / Math.Max(1, layout.width - Thumb) * 20) * 5);
        void Change(int v) { v = Math.Max(0, Math.Min(100, v)); if (v == value) return; value = v; MarkDirtyRepaint(); hud.game.Set(key, v / 100.0); hud.Refresh(true); }
        void Paint(MeshGenerationContext c)
        {
            float w = layout.width, y = layout.height / 2, t = Thumb, h = t / 2, x = t / 2 + (w - t) * value / 100f, p = t / 16; var g = c.painter2D;
            void Bar(Rect r, Color f) { g.fillColor = f; g.BeginPath(); Decor.Round(g, r, r.height / 2); g.Fill(); }
            Bar(new Rect(0, y - h / 2, w, h), Tone.Rgb("#b2b2b2")); Bar(new Rect(p, y - h / 2 + p, w - 2 * p, h - 2 * p), Tone.Rgb("#efefef"));
            Bar(new Rect(0, y - h / 2, x, h), Tone.Rgb("#0f7f78")); Bar(new Rect(x - t / 2, y - t / 2, t, t), Tone.Rgb("#0f7f78"));
        }
    }

    // Ce que la feuille de style d'Unity ne sait pas dire : ombres portées, dégradés, motif de fond, écarts entre voisins.
    public static class Decor
    {
        struct Cast { public float y, blur, radius, alpha; public Color tone; public Cast(float y, float blur, float radius, string tone, float alpha) { this.y = y; this.blur = blur; this.radius = radius; this.alpha = alpha; this.tone = Tone.Rgb(tone); } }
        static readonly Dictionary<string, Cast> Shadows = new Dictionary<string, Cast>
        {
            ["pill"] = new Cast(3, 8, 22, "#132d41", .2f), ["deal"] = new Cast(3, 8, 14, "#132d41", .2f), ["ahead"] = new Cast(3, 8, 15, "#132d41", .2f), ["round"] = new Cast(3, 8, 23, "#132d41", .2f), ["tile"] = new Cast(3, 8, 15, "#132d41", .22f),
            ["sheet"] = new Cast(-6, 24, 22, "#10265a", .35f), ["modal"] = new Cast(12, 40, 22, "#0a183c", .45f), ["toast"] = new Cast(4, 10, 16, "#132d41", .25f)
        };
        // écart en pixels ; négatif : empilés de haut en bas
        static readonly Dictionary<string, float> Gaps = new Dictionary<string, float>
        {
            ["top"] = 7, ["pill"] = 6, ["deal"] = 6, ["ahead"] = 8, ["steps"] = -4, ["price"] = 4, ["bottom"] = 6, ["tile"] = 6, ["tab"] = 7, ["hero"] = 12, ["stats"] = 6, ["line"] = 4, ["rows"] = -7, ["row"] = 10, ["what1"] = 10, ["values"] = 4, ["mid"] = -4, ["cost"] = 4,
            ["buy"] = 8, ["lot"] = 7, ["works"] = 10, ["works1"] = 6, ["list"] = -6, ["item"] = 10, ["land"] = 10, ["goal"] = 10, ["season"] = 10, ["offer"] = 10, ["what"] = -2, ["end"] = -3, ["tag"] = 5, ["done"] = -3, ["li"] = 8, ["settings"] = -5, ["setting"] = 12,
            ["help"] = -7, ["help1"] = 12, ["mhead"] = 10, ["gems2"] = 5, ["tabs"] = 6, ["tb"] = 6, ["offers"] = -6, ["plain"] = 6, ["pair"] = 8, ["amount"] = 10, ["foot"] = -4, ["toast"] = 8, ["stars"] = 1
        };
        public static void Space(VisualElement v, string cls, bool large)
        {
            foreach (string c in cls.Split(' '))
            {
                if (!Gaps.TryGetValue(c, out float gap)) continue;
                if (large && c == "tile") gap = 4; if (large && c == "line") gap = 2.5f; if (c == "stars" && v.ClassListContains("many")) gap = 0;
                bool first = true;
                foreach (var k in v.Children())
                {
                    if (k.ClassListContains("dot") || k.ClassListContains("free")) continue;
                    if (!first) { if (gap > 0) k.style.marginLeft = gap; else k.style.marginTop = -gap; }
                    first = false;
                }
                return;
            }
        }

        public static void Dress(VisualElement v, string cls)
        {
            if (Shadows.TryGetValue(cls, out var s)) v.generateVisualContent += c => Shade(c, v, s);
            if (Lips.Contains(cls)) v.generateVisualContent += Lip;
            if (cls == "sheet" || cls == "modal")
            {
                v.style.backgroundImage = Blues;
                var clip = new VisualElement { pickingMode = PickingMode.Ignore }; clip.AddToClassList("clip"); clip.AddToClassList("free");
                var cars = new VisualElement { pickingMode = PickingMode.Ignore }; cars.AddToClassList("fill"); cars.generateVisualContent += Motif;
                clip.Add(cars); v.Insert(0, clip);
            }
            if (cls == "switch") { var knob = new VisualElement { pickingMode = PickingMode.Ignore }; knob.AddToClassList("knob"); v.Add(knob); }
        }

        // Un liseré d'un seul côté : le navigateur l'amincit le long de l'arrondi, Unity le coupe en biais. On repasse dessus.
        static readonly HashSet<string> Lips = new HashSet<string> { "pill", "deal", "ahead", "round", "tile", "close", "buy", "plain", "toast", "portrait", "hero", "goal", "tb" };
        static void Lip(MeshGenerationContext c)
        {
            var v = c.visualElement; var s = v.resolvedStyle; float w = v.layout.width, h = v.layout.height, low = s.borderBottomWidth, high = s.borderTopWidth, b = Mathf.Max(low, high);
            if (!(b > 0) || low > 0 && high > 0) return;
            bool down = low > 0; float r = Mathf.Min(down ? s.borderBottomLeftRadius : s.borderTopLeftRadius, Mathf.Min(w, h) / 2); if (r <= b) return;
            const float k = .4477f; float q = r - b; var g = c.painter2D; Vector2 P(float x, float y) => new Vector2(x, down ? h - y : y);          // y compté depuis le bord du liseré
            g.fillColor = down ? s.borderBottomColor : s.borderTopColor; g.BeginPath(); g.MoveTo(P(0, r));
            g.BezierCurveTo(P(0, r * k), P(r * k, 0), P(r, 0)); g.LineTo(P(w - r, 0)); g.BezierCurveTo(P(w - r * k, 0), P(w, r * k), P(w, r));
            g.BezierCurveTo(P(w, b + q * k), P(w - r * k, b), P(w - r, b)); g.LineTo(P(r, b)); g.BezierCurveTo(P(r * k, b), P(0, b + q * k), P(0, r));
            g.ClosePath(); g.Fill();
        }

        static Background blues;
        static Background Blues
        {
            get
            {
                if (blues.texture == null)
                {
                    var t = new Texture2D(1, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave };
                    for (int k = 0; k < 128; k++) t.SetPixel(0, k, Tone.Mix("#1a49c4", "#2a8cf0", (k + .5f) / 128));
                    t.Apply(false, true); blues = Background.FromTexture2D(t);
                }
                return blues;
            }
        }
        static void Motif(MeshGenerationContext c)
        {
            var g = Icons.Get("motif"); var r = c.visualElement.layout; var tone = new Color(1, 1, 1, .09f);
            for (float y = 0; y < r.height; y += 56) for (float x = 0; x < r.width; x += 72) g.Draw(c.painter2D, new Vector2(x, y), 1, tone, true);
        }

        public static void Round(Painter2D g, Rect r, float q)
        {
            q = Mathf.Min(q, Mathf.Min(r.width, r.height) / 2);
            g.MoveTo(new Vector2(r.x + q, r.y));
            g.ArcTo(new Vector2(r.xMax, r.y), new Vector2(r.xMax, r.yMax), q); g.ArcTo(new Vector2(r.xMax, r.yMax), new Vector2(r.x, r.yMax), q);
            g.ArcTo(new Vector2(r.x, r.yMax), new Vector2(r.x, r.y), q); g.ArcTo(new Vector2(r.x, r.y), new Vector2(r.xMax, r.y), q);
            g.ClosePath();
        }

        // L'ombre floue du CSS, dessinée seulement hors de l'élément : un anneau dont chaque sommet porte la bonne transparence.
        static void Shade(MeshGenerationContext c, VisualElement v, Cast s)
        {
            float w = v.layout.width, h = v.layout.height, q = Mathf.Min(s.radius, Mathf.Min(w, h) / 2), sigma = s.blur / 2, far = s.blur * 1.1f + Mathf.Abs(s.y);
            if (!(w > 1 && h > 1)) return;
            const int turn = 7, rings = 9; int n = 4 * (turn + 1);
            var m = c.Allocate(n * rings, n * (rings - 1) * 6);
            Vector2 half = new Vector2(w / 2, h / 2);
            for (int k = 0; k < n; k++)
            {
                int corner = k / (turn + 1); float a = (corner + k % (turn + 1) / (float)turn) * Mathf.PI / 2;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), mid = new Vector2(corner == 0 || corner == 3 ? w - q : q, corner < 2 ? h - q : q);
                for (int j = 0; j < rings; j++)
                {
                    Vector2 p = mid + dir * (q - .4f + far * j / (rings - 1));
                    Vector2 d = new Vector2(Mathf.Abs(p.x - half.x), Mathf.Abs(p.y - s.y - half.y)) - half + new Vector2(q, q);
                    float dist = new Vector2(Mathf.Max(d.x, 0), Mathf.Max(d.y, 0)).magnitude + Mathf.Min(Mathf.Max(d.x, d.y), 0) - q, x = dist / sigma;
                    var tone = s.tone; tone.a = j == rings - 1 ? 0 : s.alpha / (1 + Mathf.Exp(1.7f * x));           // proche de l'intégrale d'une gaussienne
                    m.SetNextVertex(new Vertex { position = new Vector3(p.x, p.y, Vertex.nearZ), tint = tone });
                }
            }
            for (int k = 0; k < n; k++) for (int j = 0; j < rings - 1; j++)
            {
                int a = k * rings + j, b = (k + 1) % n * rings + j;
                m.SetNextIndex((ushort)a); m.SetNextIndex((ushort)(a + 1)); m.SetNextIndex((ushort)(b + 1));
                m.SetNextIndex((ushort)a); m.SetNextIndex((ushort)(b + 1)); m.SetNextIndex((ushort)b);
            }
        }
    }
}
