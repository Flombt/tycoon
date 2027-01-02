using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Vallee
{
    // Les graisses de la charte. SF Rounded est celle du Mac et de l'iPhone, premier choix de la feuille de style web ;
    // ailleurs, la police d'Unity prend le relais. Elle n'est jamais copiée dans le jeu.
    static class Fonts
    {
        const string ROUND = "/System/Library/Fonts/SFNSRounded.ttf";
        static readonly Dictionary<int, FontAsset> made = new Dictionary<int, FontAsset>();
        public static bool System_ => Get(600) != null;
        public static FontAsset Get(int weight)
        {
            if (made.TryGetValue(weight, out var f)) return f;
            // Le numéro de variante va dans les bits hauts : 7 = 600, 8 = 700, 9 = 858.
            int face = (weight <= 600 ? 7 : weight <= 700 ? 8 : 9) << 16;
            if (System.IO.File.Exists(ROUND)) f = Read(ROUND, face);
            return made[weight] = f;
        }
        // La fabrique publique d'Unity relit la police avant d'avoir noté son chemin : elle se croit illisible, l'écrit au journal, et saute
        // les caractères invisibles (retour à la ligne, espace nulle). On la fabrique donc figée, puis on l'ouvre une fois le chemin connu.
        static FontAsset Read(string file, int face)
        {
            var make = typeof(FontAsset).GetMethod("CreateFontAsset", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static, null,
                new[] { typeof(string), typeof(int), typeof(int), typeof(int), typeof(GlyphRenderMode), typeof(int), typeof(int), typeof(AtlasPopulationMode), typeof(bool) }, null);
            if (make == null) return FontAsset.CreateFontAsset(file, face, 64, 7, GlyphRenderMode.SDFAA, 1024, 1024);
            var f = (FontAsset)make.Invoke(null, new object[] { file, face, 64, 7, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Static, true });
            if (f == null) return null;
            f.name = "SF Rounded " + (face >> 16);
            f.atlasPopulationMode = AtlasPopulationMode.Dynamic;
            f.ReadFontAssetDefinition();
            return f;
        }
        public static void Apply(VisualElement e, int weight)
        {
            var f = Get(weight);
            if (f != null) { e.style.unityFontDefinition = FontDefinition.FromSDFFont(f); e.style.unityFontStyleAndWeight = FontStyle.Normal; }
            else e.style.unityFontStyleAndWeight = weight > 600 ? FontStyle.Bold : FontStyle.Normal;
        }
    }

    // Un élément de fiche. Il se dessine lui-même quand la feuille de style lui donne un « fond » :
    // tranche épaisse et ombre floue du web, que USS ne connaît pas.
    sealed class Node : VisualElement
    {
        static readonly CustomStyleProperty<Color> Fond = new CustomStyleProperty<Color>("--fond"), FondBas = new CustomStyleProperty<Color>("--fond-bas"), Tranche = new CustomStyleProperty<Color>("--tranche");
        static readonly CustomStyleProperty<float> Epais = new CustomStyleProperty<float>("--epais"), Flou = new CustomStyleProperty<float>("--flou"), Chute = new CustomStyleProperty<float>("--chute"), Noir = new CustomStyleProperty<float>("--noir");
        static readonly Color INK = new Color(23 / 255f, 53 / 255f, 74 / 255f);
        public El from;
        public Label label;
        Color fond, bas, tranche;
        float epais, flou, chute, noir;
        bool drawn, two, edge;
        public bool Drawn => drawn;
        public static bool outlined;

        public Node()
        {
            generateVisualContent += Paint;
            RegisterCallback<FocusEvent>(e => MarkDirtyRepaint());
            RegisterCallback<BlurEvent>(e => MarkDirtyRepaint());
            RegisterCallback<CustomStyleResolvedEvent>(e =>
            {
                var c = e.customStyle;
                drawn = c.TryGetValue(Fond, out fond);
                two = c.TryGetValue(FondBas, out bas);
                edge = c.TryGetValue(Tranche, out tranche);
                epais = c.TryGetValue(Epais, out float a) ? a : 3;
                flou = c.TryGetValue(Flou, out a) ? a : 0;
                chute = c.TryGetValue(Chute, out a) ? a : 0;
                noir = c.TryGetValue(Noir, out a) ? a : .22f;
                MarkDirtyRepaint();
            });
        }
        void Paint(MeshGenerationContext g)
        {
            if (outlined && focusController?.focusedElement == this) Outline(g.painter2D);
            if (from != null && from.kind == "icon") { Icons.Draw(g.painter2D, from.text, contentRect); return; }
            if (!drawn) return;
            var r = new Rect(0, 0, resolvedStyle.width, resolvedStyle.height);
            float w = Mathf.Min(r.width, r.height) / 2;
            var q = new[] { Mathf.Min(w, resolvedStyle.borderTopLeftRadius), Mathf.Min(w, resolvedStyle.borderTopRightRadius), Mathf.Min(w, resolvedStyle.borderBottomRightRadius), Mathf.Min(w, resolvedStyle.borderBottomLeftRadius) };
            if (flou > 0) Shadow(g, new Rect(r.x, r.y + chute, r.width, r.height), q);
            var p = g.painter2D;
            if (edge) Shape(p, new Rect(r.x, r.y + epais, r.width, r.height), q, tranche);
            Shape(p, r, q, fond);
            if (!two) return;
            // Le dégradé de l'en-tête, sur 130 points, dans la partie où les bords sont déjà pris par la couleur du haut.
            float down = Mathf.Min(130, r.height), corner = Mathf.Max(q[0], q[1]), low = Mathf.Max(q[2], q[3]);
            var rows = new List<(float y, float inset)>();
            float Inset(float y) => y < corner ? corner - Mathf.Sqrt(Mathf.Max(0, corner * corner - (corner - y) * (corner - y))) : y > r.height - low ? low - Mathf.Sqrt(Mathf.Max(0, low * low - (y - r.height + low) * (y - r.height + low))) : 0;
            for (int i = 0; i <= 16; i++) rows.Add((corner * i / 16f, 0));
            rows.Add((down, 0));
            if (r.height > down) { rows.Add((Mathf.Max(down, r.height - low), 0)); if (low > 0) for (int i = 1; i <= 16; i++) rows.Add((r.height - low + low * i / 16f, 0)); }
            var m = g.Allocate(rows.Count * 2, (rows.Count - 1) * 6);
            for (int i = 0; i < rows.Count; i++)
            {
                float y = rows[i].y, x = Inset(y) + (y < corner || y > r.height - low && low > 0 ? .75f : 0);
                Color32 c = Color.Lerp(fond, bas, y / 130);
                m.SetNextVertex(new Vertex { position = new Vector3(x, y, Vertex.nearZ), tint = c });
                m.SetNextVertex(new Vertex { position = new Vector3(r.width - x, y, Vertex.nearZ), tint = c });
            }
            for (int i = 0; i < rows.Count - 1; i++) { int k = i * 2; foreach (int o in new[] { 0, 1, 3, 0, 3, 2 }) m.SetNextIndex((ushort)(k + o)); }
        }
        void Outline(Painter2D p)
        {
            float w = resolvedStyle.width + 7, h = resolvedStyle.height + 7, r = Mathf.Min(Mathf.Min(w, h) / 2, resolvedStyle.borderTopLeftRadius + 3.5f);
            var a = new Vector2(-3.5f, -3.5f);
            p.strokeColor = new Color(1, 207 / 255f, 88 / 255f);
            p.lineWidth = 3;
            p.BeginPath();
            p.MoveTo(a + new Vector2(r, 0));
            p.ArcTo(a + new Vector2(w, 0), a + new Vector2(w, h), r); p.ArcTo(a + new Vector2(w, h), a + new Vector2(0, h), r); p.ArcTo(a + new Vector2(0, h), a, r); p.ArcTo(a, a + new Vector2(w, 0), r);
            p.ClosePath();
            p.Stroke();
        }
        public static void Shape(Painter2D p, Rect r, float[] q, Color c)
        {
            const float K = .4477152f;
            p.fillColor = c;
            p.BeginPath();
            p.MoveTo(new Vector2(r.xMin + q[0], r.yMin));
            p.LineTo(new Vector2(r.xMax - q[1], r.yMin));
            p.BezierCurveTo(new Vector2(r.xMax - q[1] * K, r.yMin), new Vector2(r.xMax, r.yMin + q[1] * K), new Vector2(r.xMax, r.yMin + q[1]));
            p.LineTo(new Vector2(r.xMax, r.yMax - q[2]));
            p.BezierCurveTo(new Vector2(r.xMax, r.yMax - q[2] * K), new Vector2(r.xMax - q[2] * K, r.yMax), new Vector2(r.xMax - q[2], r.yMax));
            p.LineTo(new Vector2(r.xMin + q[3], r.yMax));
            p.BezierCurveTo(new Vector2(r.xMin + q[3] * K, r.yMax), new Vector2(r.xMin, r.yMax - q[3] * K), new Vector2(r.xMin, r.yMax - q[3]));
            p.LineTo(new Vector2(r.xMin, r.yMin + q[0]));
            p.BezierCurveTo(new Vector2(r.xMin, r.yMin + q[0] * K), new Vector2(r.xMin + q[0] * K, r.yMin), new Vector2(r.xMin + q[0], r.yMin));
            p.ClosePath();
            p.Fill();
        }
        // Une ombre portée floue : des anneaux dont l'opacité suit la cloche de Gauss du navigateur.
        void Shadow(MeshGenerationContext g, Rect r, float[] q)
        {
            const int rings = 12, corner = 8, round = corner * 4;
            float sigma = flou / 2, reach = Mathf.Min(sigma * 2.4f, Mathf.Min(r.width, r.height) / 2 - .5f);
            var m = g.Allocate((rings + 1) * round + 1, rings * round * 6 + round * 3);
            var centers = new[] { new Vector2(r.xMax, r.yMin), new Vector2(r.xMax, r.yMax), new Vector2(r.xMin, r.yMax), new Vector2(r.xMin, r.yMin) };
            var radius = new[] { q[1], q[2], q[3], q[0] };
            for (int k = 0; k <= rings; k++)
            {
                float d = Mathf.Lerp(-reach, sigma * 2.4f, k / (float)rings);
                float alpha = k == rings ? 0 : noir * (.5f - .5f * Erf(d / (sigma * 1.41421f)));
                Color32 c = new Color(INK.r, INK.g, INK.b, alpha);
                for (int s = 0; s < 4; s++)
                    for (int i = 0; i < corner; i++)
                    {
                        // Le flou arrondit aussi les coins droits.
                        float q0 = Mathf.Max(radius[s], sigma * .8f), a = (-90 + s * 90 + 90f * i / (corner - 1)) * Mathf.Deg2Rad, far = Mathf.Max(0, q0 + d), pull = Mathf.Max(q0, -d);
                        var o = centers[s] + new Vector2(s < 2 ? -pull : pull, s == 0 || s == 3 ? pull : -pull);
                        m.SetNextVertex(new Vertex { position = new Vector3(o.x + Mathf.Cos(a) * far, o.y + Mathf.Sin(a) * far, Vertex.nearZ), tint = c });
                    }
            }
            m.SetNextVertex(new Vertex { position = new Vector3(r.center.x, r.center.y, Vertex.nearZ), tint = (Color32)new Color(INK.r, INK.g, INK.b, noir) });
            for (int k = 0; k < rings; k++)
                for (int i = 0; i < round; i++)
                {
                    int a = k * round + i, b = k * round + (i + 1) % round, c = a + round, d = b + round;
                    foreach (int o in new[] { a, c, d, a, d, b }) m.SetNextIndex((ushort)o);
                }
            for (int i = 0; i < round; i++) foreach (int o in new[] { (rings + 1) * round, i, (i + 1) % round }) m.SetNextIndex((ushort)o);
        }
        static float Erf(float x)
        {
            float t = 1 / (1 + .3275911f * Mathf.Abs(x)), y = 1 - ((((1.061405429f * t - 1.453152027f) * t + 1.421413741f) * t - .284496736f) * t + .254829592f) * t * Mathf.Exp(-x * x);
            return x < 0 ? -y : y;
        }
    }

    // La glissière du navigateur, avec la couleur d'accent du jeu.
    sealed class Slide : VisualElement
    {
        public Action<double> changed;
        double value;
        bool held;
        public double Value { get => value; set { if (held || this.value == value) return; this.value = value; MarkDirtyRepaint(); } }
        public Slide()
        {
            generateVisualContent += g =>
            {
                var p = g.painter2D;
                float w = contentRect.width, y = contentRect.height / 2, x = 8 + (w - 16) * (float)value / 100;
                void Bar(float a, float b, Color c) { p.strokeColor = c; p.lineWidth = 6; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(new Vector2(a, y)); p.LineTo(new Vector2(b, y)); p.Stroke(); }
                Bar(3, w - 3, new Color(59 / 255f, 59 / 255f, 59 / 255f));
                var green = new Color(24 / 255f, 173 / 255f, 116 / 255f);
                Bar(3, Mathf.Max(3.1f, x), green);
                p.fillColor = green; p.BeginPath(); p.Arc(new Vector2(x, y), 8, 0, 360); p.Fill();
            };
            RegisterCallback<PointerDownEvent>(e => { held = true; this.CapturePointer(e.pointerId); Move(e.localPosition.x); e.StopPropagation(); });
            RegisterCallback<PointerMoveEvent>(e => { if (held) Move(e.localPosition.x); });
            RegisterCallback<PointerUpEvent>(e => { held = false; this.ReleasePointer(e.pointerId); });
            RegisterCallback<PointerCaptureOutEvent>(e => held = false);
        }
        void Move(float x)
        {
            double v = Js.Clamp(Js.Round((x - 8) / Mathf.Max(1, contentRect.width - 16) * 20) * 5, 0, 100);
            if (v == value) return;
            value = v;
            MarkDirtyRepaint();
            changed?.Invoke(v);
        }
    }

    // Les commandes posées sur la carte, la fiche ouverte et leurs gestes : js/ui/hud.js.
    public sealed class Hud
    {
        sealed class Note { public string icon, text, value; public double until; }
        readonly Game g;
        readonly VisualElement root, trial, top, marks, middle, bottom, sheet;
        VisualElement panel, body;
        ScrollView scroll;
        Label tab;
        readonly List<Note> notes = new List<Note>();
        public string page = "";
        public int arg = -1;
        string repeating;
        double repeatAt;
        bool repeated;
        Node pressed;

        public Hud(Game game, VisualElement host)
        {
            g = game;
            root = host;
            Fonts.Apply(root, 600);
            VisualElement Zone(string cls) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; e.AddToClassList(cls); root.Add(e); return e; }
            marks = Zone("reperes"); trial = Zone("essai"); top = Zone("haut"); middle = Zone("milieu"); bottom = Zone("bas"); sheet = Zone("fiche");
            root.RegisterCallback<ClickEvent>(Click);
            root.RegisterCallback<PointerDownEvent>(Press, TrickleDown.TrickleDown);
            root.RegisterCallback<PointerUpEvent>(e => Release(), TrickleDown.TrickleDown);
            root.RegisterCallback<PointerCancelEvent>(e => Release(), TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationMoveEvent>(e => { if (e.direction != NavigationMoveEvent.Direction.Next && e.direction != NavigationMoveEvent.Direction.Previous) { e.StopPropagation(); root.focusController?.IgnoreEvent(e); } }, TrickleDown.TrickleDown);
            root.RegisterCallback<NavigationSubmitEvent>(e => { if (Holder(e.target) is Node n) Act(n.from.act); });
        }
        public void Shape(double width, double height)
        {
            bool wide = width >= height && width >= 720;
            root.EnableInClassList("paysage", wide);
            root.EnableInClassList("portrait-ecran", !wide);
            root.EnableInClassList("petit", width <= 400);
            root.EnableInClassList("mini", width <= 380); // les boutons du bas ne gardent que leur nom
            root.EnableInClassList("fin", width <= 345); // et se serrent avec le grand texte
        }
        public void Look(Settings s) { root.EnableInClassList("grand", s.grand); root.EnableInClassList("calme", s.calme); }
        // Le contour doré n'apparaît qu'au clavier, comme :focus-visible.
        public void Keyboard(bool on) { if (Node.outlined == on) return; Node.outlined = on; (root.focusController?.focusedElement as VisualElement)?.MarkDirtyRepaint(); }
        public bool Typing => root.focusController?.focusedElement is VisualElement e && (e is TextField || e.GetFirstAncestorOfType<TextField>() != null);

        public void Open(string name, int index = -1)
        {
            if (name == "double") g.desk.quote = g.session.QuoteBoost();
            bool same = page == name && arg == index;
            if (!same) { g.desk.choice = "level"; sheet.Clear(); body = null; }
            page = name;
            arg = index;
            Update();
            if (!same && g.keyboard) panel?.Q(className: "fermer")?.Focus();
        }
        public void Close()
        {
            if (page.Length == 0) return;
            // Refermer la fiche du retour garde simplement les gains déjà versés.
            if (page == "retour") g.Collect(1, g.session.state.wallet.ticket);
            page = "";
            arg = -1;
            sheet.Clear();
            body = null;
            Update();
        }
        public void Silence() { notes.Clear(); Update(); }   // pour les images de comparaison
        public void Say(string icon, string text, string value = null) { notes.Add(new Note { icon = icon, text = text, value = value }); Update(); }

        // ---------------------------------------------------------------- appuis
        static Node Holder(IEventHandler target)
        {
            for (var e = target as VisualElement; e != null; e = e.parent) if (e is Node n && n.from?.act != null) return n;
            return null;
        }
        // Maintenir un bouton d'achat le répète : 0,32 s, puis toutes les 0,17 s.
        void Press(PointerDownEvent e)
        {
            g.keyboard = false;
            Keyboard(false);
            repeated = false;
            var n = Holder(e.target);
            if (n == null || e.button != 0) return;
            pressed = n;
            n.AddToClassList("appui");
            if (!n.from.repeat) return;
            repeating = n.from.act;
            repeatAt = Time.realtimeSinceStartupAsDouble + .32;
        }
        public void Release() { repeating = null; pressed?.RemoveFromClassList("appui"); pressed = null; }
        public void Tick()
        {
            if (repeating == null || Time.realtimeSinceStartupAsDouble < repeatAt) return;
            repeated = true;
            string act = repeating;
            if (Act(act, true) && repeating != null) repeatAt = Time.realtimeSinceStartupAsDouble + .17; else repeating = null;
        }
        void Click(ClickEvent e)
        {
            var n = Holder(e.target);
            if (n == null) return;
            if (n.from.repeat && repeated) { repeated = false; return; }
            Act(n.from.act);
        }
        static readonly HashSet<string> LOUD = new HashSet<string> { "acheter", "cadeau", "offre", "saison", "double", "echange", "effacer" };
        public bool Act(string text, bool quiet = false)
        {
            var part = text.Split(':');
            string name = part[0], a = part.Length > 1 ? part[1] : "", b = part.Length > 2 ? part[2] : "";
            long L(string s) => long.Parse(s, Js.Inv);
            bool done = true;
            g.sound.Wake();
            switch (name)
            {
                case "page": Open(a); break;
                case "fermer": Close(); break;
                case "batiment": g.Show((int)L(a)); break;
                case "choisir": g.desk.choice = a; break;
                case "acheter": if (page == "batiment") g.desk.choice = a; done = g.Buy(a, (int)L(b), quiet); break;
                case "refus": case "rien": done = false; if (!quiet) g.sound.Fx("refus"); break;
                case "recentrer": g.camera.GoHome(); g.follow = 0; break;
                case "suivre": g.FollowOne((int)L(a)); break;
                case "lacher": g.follow = 0; break;
                case "double": done = g.Boost(g.desk.quote); break;
                case "echange": done = g.Exchange((int)L(a), double.Parse(b, Js.Inv)); break;
                case "cadeau": done = g.ClaimGift(); break;
                case "offre": done = g.Redeem(a, L(b)); break;
                case "retour": done = g.Collect((int)L(a), L(b)); if (done) Close(); break;
                case "saison": done = g.Season(); break;
                case "regler": g.Set(a, !g.settings[a]); break;
                case "offres": g.ToggleOffers(); break;
                case "essai": g.ToggleTrial(); break;
                case "maximum": g.ToggleShowcase(); break;
                case "sauver": g.Save(true); break;
                case "effacer": g.Erase(); break;
            }
            if (done && !LOUD.Contains(name)) g.sound.Fx("touche");
            Update();
            return done;
        }

        // ---------------------------------------------------------------- ce qui est affiché
        static El Box(string c, params El[] k) => Pages.Box(c, k);
        static El T(string c, string t, int w = 800) => Pages.T(c, t, w);
        static El I(string c, string i) => Pages.I(c, i);
        // Ce que les commandes couvrent, pour ne dessiner aucun cadran dessous.
        public readonly List<Area> solid = new List<Area>();
        static readonly string[] SOLID = { "pilule", "touche", "annonce", "suivi", "bulle", "feuille", "repere" };
        public void Update() { Refresh(); solid.Clear(); foreach (var z in new[] { marks, trial, top, middle, bottom, sheet }) Cover(z); }
        void Cover(VisualElement e)
        {
            if (e.resolvedStyle.display == DisplayStyle.None) return;
            if (SOLID.Any(e.ClassListContains)) { var q = e.worldBound; if (!float.IsNaN(q.width)) solid.Add(new Area(q.xMin, q.xMax, q.yMin, q.yMax)); return; }
            foreach (var k in e.Children()) Cover(k);
        }
        void Refresh()
        {
            var s = g.session;
            var st = s.state;
            var w = st.wallet;
            long boost = s.BoostLeft;
            bool open = page.Length > 0;
            root.EnableInClassList("ouvert", open);
            Sync(trial, s.showcase ? Box("touche mince", T("", g.camera.width <= 380 ? "Revenir" : "Revenir à ma vallée")).Do("maximum") : g.profile == "essai" ? Box("touche mince", T("", "Vallée d’essai")).Do("page:reglages") : null);
            Sync(top, Box("pilule", I("jeton", "piece"), T("", s.unlimited ? "∞" : Fmt.Nombre(st.coins))), Box("pilule flocons", I("jeton", "flocon"), T("", Js.Text(w.gems)), Box("plus", T("", "+"))).Do("page:flocons"));
            bool news = false;
            if (!s.showcase)
            {
                for (int i = 0; i < s.site.facilities.Count && !news; i++) news = s.site.facilities[i].zone < st.zones && !s.Raised(i) && s.Quote("level", i).Open;
                news = news || s.Quote("zone", st.zones).Open;
            }
            Sync(bottom, Box("groupe", Box("touche double", I("picto", "double"), Box("pile", T("", "Gains ×2"), T("petit-texte", boost > 0 ? Fmt.Duree(boost / (double)Session.HZ) : "30 min", 700))).Do("page:double")),
                Box("groupe", Box("touche", I("picto", "livre"), T("", "Carnet"), w.GiftReady ? Box("point") : null).Do("page:carnet"), Box("touche parc", I("picto", "liste"), T("", "Parc"), news ? Box("point") : null).Do("page:parc"), Box("touche carre", I("picto", "reglages")).Do("page:reglages")));
            double now = Time.realtimeSinceStartupAsDouble;
            if (notes.Count > 0) { var n = notes[0]; if (n.until == 0) n.until = now + 3.2; else if (now > n.until) notes.RemoveAt(0); }
            var note = notes.Count > 0 ? notes[0] : null;
            var mid = new List<El>();
            if (note != null) mid.Add(Box("zone-annonce", Box("annonce", I("picto", note.icon), Box("mots", T("mot", note.text, 600), note.value != null ? T("valeur", note.value) : null))));
            if (g.follow != 0) mid.Add(Box("suivi", T("", g.FollowText(), 600), Box("lacher", I("croix", "fermer")).Do("lacher")));
            else if (g.camera.moved && !g.camera.Gliding) mid.Add(Box("touche carre recentrer", I("picto", "centrer")).Do("recentrer"));
            if (w.offer.Length > 0 && !s.showcase && note == null)
            {
                bool sleigh = w.offer == "traineau";
                mid.Add(Box("touche appel", I("picto", sleigh ? "traineau" : "bonnet"), Box("pile", T("", sleigh ? "Cadeau du ciel" : "La chorale"), T("petit-texte", sleigh ? "+ " + Fmt.Nombre(w.offerCash) : Wallet.CoachSize + " visiteurs", 700))).Do("page:" + w.offer));
            }
            // Tant que personne n'est descendu de voiture, le repère suffit : la carte cacherait l'allée par où entre la première.
            var step = !s.showcase && !open && g.follow == 0 && s.state.nextVisitor > 0 ? Pages.Etape(s) : null;
            if (step != null) mid.Add(step);
            var hint = g.Hint();
            if (hint.text != null && !open && note == null) mid.Add(hint.free ? Box("zone-bulle", Box("bulle libre", T("", hint.text, 600))) : Box("bulle", T("", hint.text, 600), I("pointe", "pointe")));
            Sync(middle, mid.ToArray());
            if (!open) return;
            if ((page == "traineau" || page == "chorale") && w.offer != page || page == "retour" && w.baseCash == 0) { Close(); return; }
            var p = Pages.Make(page, arg, g.desk);
            if (body == null)
            {
                sheet.Clear();
                panel = Make(Box("feuille"));
                panel.Add(Make(Box("poignee")));
                scroll = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped, mouseWheelScrollSize = 40 };
                scroll.AddToClassList("contenu");
                panel.Add(scroll);
                body = scroll.contentContainer;
                var ear = Make(Box("onglet", T("", p.title)));
                tab = ((Node)ear.Children().First()).label;
                panel.Add(ear);
                panel.Add(Make(Box("fermer", I("croix", "fermer")).Do("fermer")));
                sheet.Add(panel);
                if (!g.settings.calme) { var fresh = panel; fresh.AddToClassList("arrive"); fresh.schedule.Execute(() => fresh.RemoveFromClassList("arrive")).StartingIn(20); }
            }
            if (tab.text != p.title) tab.text = p.title;
            Sync(body, p.body.ToArray());
        }

        // Le premier geste : un repère posé sur la parcelle la moins chère, que le solde de départ suffit à ouvrir.
        // Il dit ce qu'elle apporte et son prix ; le toucher ouvre la fiche sans rien dépenser.
        public int Target()
        {
            var s = g.session;
            if (s.showcase || s.state.hint > 0 || page.Length > 0 || g.follow != 0) return -1;
            var (kind, i) = Pages.Next(s);
            return kind == "level" && s.Quote("level", i).Open ? i : -1;
        }
        public void Mark()
        {
            int i = Target();
            if (i < 0) { Sync(marks); return; }
            var f = g.site.facilities[i];
            if (marks.childCount == 0 || ((Node)marks[0]).from.act != "batiment:" + i)
                Sync(marks, Box("repere", I("picto", f.icon), Box("pile", T("", f.label), T("petit-texte", Pages.Gain(g.session, i), 700)), Box("cout", I("jeton", "piece"), T("", Fmt.Nombre(g.session.Quote("level", i).cost))), I("pointe", "pointe-verte")).Do("batiment:" + i));
            var p = g.camera.Project(f.x, 1.6, f.z + f.d * .35);
            var n = marks[0];
            double w = float.IsNaN(n.layout.width) ? 0 : n.layout.width, h = float.IsNaN(n.layout.height) ? 0 : n.layout.height;
            // Il reste à l'écran quand la parcelle en sort, et flotte doucement tant que les animations sont permises.
            double x = Js.Clamp(p.x - w / 2, 10, Math.Max(10, g.camera.width - w - 10)), y = Js.Clamp(p.y - h - 14, 132, Math.Max(132, g.camera.height - h - 170));
            // Ni sur une enseigne, ni sur une entrée : il monte jusqu'à la première place libre.
            var keep = g.world.Doors().Select(g.camera.Box).ToList();
            for (double up = y; w > 0 && up >= 132; up -= 6) if (!keep.Any(q => x < q.x1 && x + w > q.x0 && up - 3 < q.y1 && up + h + 3 > q.y0)) { y = up; break; }
            n.style.left = (float)x;
            n.style.top = (float)(y + (g.settings.calme ? 0 : Math.Sin(Time.realtimeSinceStartupAsDouble * 3) * 3));
            var tip = n[n.childCount - 1];
            tip.style.left = (float)Js.Clamp(p.x - x - 9, 14, Math.Max(14, w - 32));
        }

        // Compare l'arbre voulu à l'écran : le doigt, le défilement et le champ actif restent en place.
        // Un bouton reste le même élément quand un voisin apparaît ou disparaît : sinon un appui en cours serait perdu.
        static bool Same(El a, El b) => a.kind == b.kind && a.act == b.act && a.cls == b.cls;
        void Sync(VisualElement host, params El[] want)
        {
            int k = 0;
            for (int w = 0; w < want.Length; w++)
            {
                var e = want[w];
                if (e == null) continue;
                if (k < host.childCount && host[k] is Node here && !Same(here.from, e))
                {
                    int j = k + 1;
                    while (j < host.childCount && !(host[j] is Node next && Same(next.from, e))) j++;
                    if (j < host.childCount) while (j-- > k) host.RemoveAt(k);
                    else if (here.from.act != null && want.Skip(w + 1).Any(x => x != null && Same(here.from, x))) host.Insert(k, Make(e));
                }
                if (k < host.childCount && host[k] is Node o && o.from.kind == e.kind) Dress(o, e);
                else { var n = Make(e); if (k < host.childCount) { host.RemoveAt(k); host.Insert(k, n); } else host.Add(n); }
                host[k].EnableInClassList("suite", k > 0);
                k++;
            }
            while (host.childCount > k) host.RemoveAt(host.childCount - 1);
        }
        Node Make(El e)
        {
            var n = new Node();
            if (e.kind == "text") { n.label = new Label { pickingMode = PickingMode.Ignore, enableRichText = false }; Fonts.Apply(n.label, e.weight); n.Add(n.label); n.AddToClassList("mot-seul"); }
            if (e.kind == "icon") { n.AddToClassList("icone"); }
            if (e.kind == "range") { var s = new Slide(); s.AddToClassList("glisse"); s.changed = v => g.Set(n.from.set, v); n.Add(s); }
            if (e.kind == "input")
            {
                var f = new TextField { maxLength = 24, isDelayed = false };
                f.textEdition.placeholder = e.hint;
                f.SetValueWithoutNotify(e.text);
                f.RegisterValueChangedCallback(v => g.SetName(v.newValue));
                f.RegisterCallback<KeyDownEvent>(v => { if (v.keyCode == KeyCode.Return || v.keyCode == KeyCode.KeypadEnter) f.Blur(); }, TrickleDown.TrickleDown);
                n.Add(f);
            }
            if (e.cls == "texte") n.label.enableRichText = true;
            Dress(n, e);
            return n;
        }
        void Dress(Node n, El e)
        {
            var old = n.from;
            n.from = e;
            if (old == null || old.cls != e.cls)
            {
                if (old != null) foreach (string c in old.cls.Split(' ')) if (c.Length > 0) n.RemoveFromClassList(c);
                foreach (string c in e.cls.Split(' ')) if (c.Length > 0) n.AddToClassList(c);
            }
            if (old == null || old.act != null != (e.act != null)) { n.EnableInClassList("agit", e.act != null); n.focusable = e.act != null; }
            // Comme pointer-events sur le web : seuls la fiche, les boutons et le bandeau de suivi arrêtent le doigt, le reste laisse passer.
            n.pickingMode = e.act != null || e.cls == "suivi" || e.cls == "feuille" ? PickingMode.Position : PickingMode.Ignore;
            switch (e.kind)
            {
                case "text":
                    string words = e.cls == "texte" ? "<line-height=119%>" + e.text : e.text;
                    if (n.label.text != words) n.label.text = words;
                    if (old != null && old.weight != e.weight) Fonts.Apply(n.label, e.weight);
                    break;
                case "icon":
                    if (old != null && old.text == e.text) break;
                    n.MarkDirtyRepaint();
                    n.Clear();
                    var word = Icons.Word(e.text);
                    if (word == null) break;
                    var l = new Label(word.text) { pickingMode = PickingMode.Ignore };
                    l.AddToClassList("mot-icone");
                    l.style.color = word.fill.Value;
                    Fonts.Apply(l, 800);
                    l.style.unityFontStyleAndWeight = FontStyle.Italic;   // penchés, comme tout ce qui est dans une balise <i> du web
                    n.Add(l);
                    n.RegisterCallback<GeometryChangedEvent>(_ => { float z = Mathf.Min(n.contentRect.width, n.contentRect.height) / 32; if (!float.IsNaN(z)) { l.style.fontSize = (float)word.size * z; l.style.translate = new Translate(0, ((float)word.y - (float)word.size * .378f - 16) * z); } });
                    break;
                case "range": ((Slide)n[0]).Value = e.value; break;
                case "input": { var f = (TextField)n[0]; if (!Typing && f.value != e.text) f.SetValueWithoutNotify(e.text); break; }
                default:
                    if (e.fill >= 0) n.style.width = Length.Percent((float)e.fill);
                    Sync(n, e.kids.ToArray());
                    break;
            }
        }
        // Le dessin des cadrans : anneau ivoire, disque marine, secteur doré depuis midi, moyeu clair.
        public static void Dials(MeshGenerationContext ctx, List<DialPlan.Spot> dials)
        {
            var p = ctx.painter2D;
            Color cream = new Color(1, 251 / 255f, 232 / 255f), navy = new Color(16 / 255f, 54 / 255f, 71 / 255f), gold = new Color(1, 194 / 255f, 61 / 255f);
            foreach (var o in dials)
            {
                float x = (float)o.x, y = (float)o.y, r = (float)o.r;
                void Disc(float dy, float rr, Color f) { p.fillColor = f; p.BeginPath(); p.Arc(new Vector2(x, y + dy), rr, 0, 360); p.Fill(); }
                Disc(1.6f, r + .6f, new Color(navy.r, navy.g, navy.b, .25f));
                Disc(0, r, cream); Disc(0, r * .8f, navy);
                float turn = Mathf.Clamp01((float)o.t) * 360;
                if (turn > .5f) { p.fillColor = gold; p.BeginPath(); p.MoveTo(new Vector2(x, y)); p.Arc(new Vector2(x, y), r * .8f, -90, turn - 90); p.ClosePath(); p.Fill(); }
                Disc(0, r * .26f, cream);
            }
        }
    }
}
