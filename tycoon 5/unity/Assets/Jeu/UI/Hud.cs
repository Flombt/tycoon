// Boutons de la carte et feuille coulissante. Équivalent de js/ui/hud.js.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using static Orbitri.Node;

namespace Orbitri
{
    public sealed class Hud
    {
        readonly Main app;
        public readonly Pages Pages;
        public readonly VisualElement Root;
        public readonly El Scene;
        public readonly VisualElement Over;
        readonly VisualElement hud, dock;
        readonly El planet, gems, coins, center, offer, mark, nav, sheet, tab, shut, body, toast, grip;
        readonly VisualElement ring;
        readonly ScrollView page;
        public Page Page { get; private set; }
        public double Coins = -1;
        double spot, away, sinceToast = 1e9, clock, shaking = 1e9;
        El shaken;
        float width, height;

        public Hud(Main app, VisualElement root)
        {
            this.app = app; Pages = new Pages(app); Root = root; root.AddToClassList("root");
            root.style.unityFontDefinition = Dress.Font(700); root.style.fontSize = 16;
            root.Add(Scene = new El()); Scene.AddToClassList("fill");
            Over = Layer("fill"); hud = Layer("fill");
            hud.Add(mark = Dress.Build(E("mark").Do("fiche", "0"))); mark.style.display = DisplayStyle.None;
            hud.Add(planet = Dress.Build(E("planet").Do("carnet"))); ring = new VisualElement { pickingMode = PickingMode.Ignore }; ring.AddToClassList("ring"); ring.generateVisualContent += Ring;
            planet.Insert(planet.Skin, ring); planet.Skin++;
            var purse = new VisualElement { pickingMode = PickingMode.Ignore }; purse.AddToClassList("purse"); hud.Add(purse);
            purse.Add(gems = Dress.Build(E("pill").Do("gems"))); purse.Add(coins = Dress.Build(E("pill coins")));
            hud.Add(center = Dress.Build(E("round", I("center", 1.7f)).Do("center"))); hud.Add(offer = Dress.Build(E("offer")));
            hud.Add(nav = Dress.Build(E("nav"))); nav.pickingMode = PickingMode.Ignore;
            dock = Layer("fill"); dock.AddToClassList("dock");
            dock.Add(sheet = Dress.Build(E("sheet away"))); sheet.style.display = DisplayStyle.None; Backdrop(sheet[sheet.Skin - 1]);
            sheet.Add(grip = Dress.Build(E("grip", E("bar-grip"))));
            page = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped, mouseWheelScrollSize = 40 };
            page.AddToClassList("page"); sheet.Add(page); page.Add(body = Dress.Build(E("body")));
            sheet.Add(tab = Dress.Build(E("tab", T("title", "")))); sheet.Add(shut = Dress.Build(E("shut", I("close", 1.5f)).Do("close")));
            root.Add(toast = Dress.Build(E("toast"))); toast.pickingMode = PickingMode.Ignore;
            Hold(); Slide();
        }
        VisualElement Layer(string cls) { var v = new VisualElement { pickingMode = PickingMode.Ignore }; v.AddToClassList(cls); Root.Add(v); return v; }

        // dégradé du haut vers le bas et anneaux clairs, dessinés une fois
        static void Backdrop(VisualElement face)
        {
            face.style.backgroundImage = Gradient(new Color32(0x22, 0x40, 0x7f, 255), new Color32(0x1a, 0x30, 0x69, 255)); face.style.unityBackgroundScaleMode = ScaleMode.StretchToFill;
            var h = new VisualElement { pickingMode = PickingMode.Ignore }; h.AddToClassList("halo"); face.Add(h);
            const int W = 960, H = 420; var p = new Color32[W * H];
            float Band(float d, float a, float b, float c, float e) => Mathf.Clamp01((d - a) / (b - a)) * (1 - Mathf.Clamp01((d - c) / (e - c)));
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                float dx = x + .5f - W / 2f, dy = y + .5f - H / 2f, a = Mathf.Sqrt(dx * dx / (340f * 340) + dy * dy / (130f * 130)), b = Mathf.Sqrt(dx * dx / (470f * 470) + dy * dy / (200f * 200)), c = Mathf.Sqrt(dx * dx + dy * dy);
                float u = .13f * Band(a, .96f, .97f, .99f, 1), v = .09f * Band(b, .97f, .98f, .99f, 1), w = .1f * Mathf.Clamp01(35 - c);
                p[y * W + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * (1 - (1 - u) * (1 - v) * (1 - w))));
            }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false, false) { wrapMode = TextureWrapMode.Clamp, name = "Anneaux" }; t.SetPixels32(p); t.Apply(false, true); h.style.backgroundImage = t;
        }
        static Texture2D Gradient(Color32 a, Color32 b)
        {
            var t = new Texture2D(1, 128, TextureFormat.RGBA32, false, false) { wrapMode = TextureWrapMode.Clamp, name = "Dégradé" };
            for (int y = 0; y < 128; y++) t.SetPixel(0, y, Color32.Lerp(b, a, y / 127f));
            t.Apply(false, true); return t;
        }
        static Texture2D disc;
        // fond des portraits : clair au centre, bleu au bord
        static Texture2D Disc()
        {
            if (disc) return disc;
            const int N = 128; disc = new Texture2D(N, N, TextureFormat.RGBA32, false, false) { wrapMode = TextureWrapMode.Clamp, name = "Fond de portrait" }; var p = new Color32[N * N]; float far = Mathf.Sqrt(.5f * .5f + .6f * .6f);
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float dx = (x + .5f) / N - .5f, dy = 1 - (y + .5f) / N - .4f; p[y * N + x] = Color32.Lerp(new Color32(0x7f, 0xa8, 0xee, 255), new Color32(0x3a, 0x63, 0xb4, 255), Mathf.Sqrt(dx * dx + dy * dy) / far); }
            disc.SetPixels32(p); disc.Apply(false, true); return disc;
        }
        static void Pics(VisualElement e) { if (e is El x && x.Has("pic")) { if (x.picture == null) { x.picture = Disc(); x.style.backgroundImage = x.picture; x.style.unityBackgroundScaleMode = ScaleMode.StretchToFill; } } else for (int i = 0; i < e.childCount; i++) Pics(e[i]); }

        void Ring(MeshGenerationContext c)
        {
            var p = c.painter2D; var o = new Vector2(25, 25); float part = (float)app.Game.Clean;
            p.fillColor = new Color32(0xDC, 0xEB, 0xFA, 255); p.strokeColor = new Color32(0xd8, 0xcf, 0xba, 255); p.lineWidth = 4; p.BeginPath(); p.Arc(o, 22.5f, 0, 360); p.ClosePath(); p.Fill(); p.Stroke();
            if (part < .004f) return;
            p.strokeColor = new Color32(0x2F, 0x9F, 0xD8, 255); p.lineCap = LineCap.Round; p.BeginPath(); p.Arc(o, 22.5f, -90, -90 + 360 * part); p.Stroke();
        }

        // ------------------------------------------------------------- taille de l'écran
        public void Size(float w, float h, Rect safe)
        {
            width = w; height = h; bool lying = w >= h;
            Root.EnableInClassList("lying", lying); Root.EnableInClassList("narrow", w <= 430); Root.EnableInClassList("tiny", w <= 380); Root.EnableInClassList("low", lying && h <= 520);
            hud.style.left = safe.xMin; hud.style.right = w - safe.xMax; hud.style.top = safe.yMin; hud.style.bottom = h - safe.yMax;
            sheet.style.maxHeight = lying ? h - (h <= 520 ? 40 : 96) : h * (app.Options.big ? .72f : .695f); body.style.paddingBottom = 18 + h - safe.yMax; toast.style.top = 76 + safe.yMin;
            if (lying) nav.style.width = Mathf.Min(520, w - 442); else nav.style.width = StyleKeyword.Null;
        }

        // ------------------------------------------------------------- gestes
        static El Find(VisualElement e) { while (e != null) { if (e is El x && x.Act != null) return x; e = e.parent; } return null; }
        El pressed; Vector2 from; bool swallow; double wait = -1; int chain; string holding;
        void Hold()
        {
            Root.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.button > 0) return;
                swallow = false; pressed = Find(e.target as VisualElement); from = e.position; wait = -1;
                if (pressed == null) return;
                if (pressed.Kind == Kind.Range) { Drag(pressed, e.position.x); return; }   // pas de capture : les événements capturés ne passent plus par la racine
                if (!pressed.Has("off") && (pressed.Has("key") || pressed.Has("buy") || pressed.Has("act") || pressed.Has("round"))) pressed.AddToClassList("down");
                if (pressed.Act == "buy" && !pressed.Has("off")) { holding = pressed.Data; wait = .38; chain = 0; }
            }, TrickleDown.TrickleDown);
            Root.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (pressed == null && e.target != Scene && e.pointerType == UnityEngine.UIElements.PointerType.mouse) app.Point(Find(e.target as VisualElement) != null);
                if (pressed == null) return;
                if (pressed.Kind == Kind.Range) Drag(pressed, e.position.x);
                else if (pressed.Act != "buy" && ((Vector2)e.position - from).magnitude > 10) Release();
            }, TrickleDown.TrickleDown);
            Root.RegisterCallback<PointerUpEvent>(e =>
            {
                var b = pressed; bool eaten = swallow; Release(); swallow = false;
                if (b == null) return;
                if (b.Kind == Kind.Range) return;
                if (!eaten && b.panel != null && b.worldBound.Contains(e.position)) Press(b);
            }, TrickleDown.TrickleDown);
            Root.RegisterCallback<PointerCancelEvent>(_ => Release(), TrickleDown.TrickleDown);
            Root.RegisterCallback<ChangeEvent<string>>(e => { if (e.target is TextField) app.Rename(e.newValue); });
        }
        void Release() { pressed?.RemoveFromClassList("down"); pressed = null; wait = -1; }
        void Drag(El r, float x) { float w = r.resolvedStyle.width; app.Level(r.Data, Mathf.Clamp01((x - r.worldBound.x - 8) / Mathf.Max(1, w - 16))); Render(); }

        void Press(El b)
        {
            string a = b.Act;
            if (a == "buy") { Buy(b); return; }
            if (b.Has("off")) { Refuse(b); return; }
            if (a == "fiche") app.Inspect(int.Parse(b.Data));
            else if (a == "tab") { Page.Tab = b.Data != ""; Wipe(); Render(); page.scrollOffset = Vector2.zero; }
            else app.Act(a, b.Data);
            app.Sound.Play("tap");
        }
        void Refuse(El b) { app.Sound.Play("no"); if (shaken != null) shaken.style.translate = StyleKeyword.Null; shaken = b; shaking = 0; }
        bool Buy(El b)
        {
            string key = b.Data; Pages.Quotes.TryGetValue(key, out var q); app.Chosen = key;
            bool ok = app.Purchase(q); if (!ok) Refuse(b); Render(); return ok;
        }
        static El Seek(VisualElement e, string key)
        {
            if (e is El x && x.Act == "buy" && x.Data == key) return x;
            for (int i = 0; i < e.childCount; i++) { var f = Seek(e[i], key); if (f != null) return f; }
            return null;
        }
        void Slide()
        {
            float y = -1, d = 0;
            grip.RegisterCallback<PointerDownEvent>(e => { y = e.position.y; d = 0; grip.CapturePointer(e.pointerId); sheet.AddToClassList("held"); });
            grip.RegisterCallback<PointerMoveEvent>(e => { if (y < 0) return; d = Mathf.Max(0, e.position.y - y); sheet.style.translate = new Translate(0, d); });
            void End() { if (y < 0) return; y = -1; sheet.RemoveFromClassList("held"); sheet.style.translate = StyleKeyword.Null; if (d > 70) Close(); }
            grip.RegisterCallback<PointerUpEvent>(e => { grip.ReleasePointer(e.pointerId); End(); }); grip.RegisterCallback<PointerCancelEvent>(_ => End());
        }

        // ------------------------------------------------------------- feuille
        public void Open(Page p)
        {
            var was = Page; bool same = was != null && was.Name == p.Name && was.What == p.What;
            if (was != null && was.Name == "usine") spot = page.scrollOffset.y;
            Page = p; Pages.BoostQuote = null; Pages.Rate = 0; Pages.Sure = p.Sure; away = -1;
            if (!same) { app.Chosen = null; Wipe(); }
            if (sheet.style.display == DisplayStyle.None) { sheet.style.display = DisplayStyle.Flex; sheet.schedule.Execute(() => { if (Page != null) sheet.RemoveFromClassList("away"); }).StartingIn(16); } else sheet.RemoveFromClassList("away");
            Render();
            if (!same) { float to = p.Name == "usine" ? (float)spot : 0; page.scrollOffset = new Vector2(0, to); if (to > 0) page.schedule.Execute(() => page.scrollOffset = new Vector2(0, to)).StartingIn(20); }
        }
        public void Close()
        {
            if (Page == null) return;
            if (Page.Name == "usine") spot = page.scrollOffset.y;
            Page = null; sheet.AddToClassList("away"); away = .25; app.Chosen = null;
        }
        // partie de l'écran que la feuille laisse libre
        public Free Free()
        {
            if (Page == null) return new Free(0, 0, width, height);
            if (width >= height) return new Free(0, 60, Math.Max(200, width - 410 - 12), height - 150);
            return new Free(0, 66, width, Math.Max(90, height - Tall() - 66 - 24));
        }
        // ce que l'interface recouvre : les cadrans de la carte n'y passent pas
        public float TopBar => Mathf.Max(planet.worldBound.yMax, coins.worldBound.yMax);
        public Rect SheetRect => sheet.worldBound;
        readonly List<Rect> blocks = new List<Rect>();
        public List<Rect> Blocks()
        {
            blocks.Clear();
            void Add(VisualElement e) { if (e.resolvedStyle.display == DisplayStyle.Flex && e.worldBound.width > 1) blocks.Add(e.worldBound); }
            Add(planet); Add(gems); Add(coins); Add(center); Add(offer); Add(mark); if (Page != null) Add(sheet);
            for (int i = 0; i < nav.Count; i++) Add(nav[i]);
            return blocks;
        }
        // hauteur de la feuille telle qu'elle vient d'être remplie
        double Tall()
        {
            float h = sheet.resolvedStyle.height;
            return float.IsNaN(h) || h <= 0 ? height * .6 : h;
        }
        public bool Laid => Page == null || !float.IsNaN(sheet.resolvedStyle.height) && sheet.resolvedStyle.height > 60;
        // Une autre page repart d'éléments neufs : ses jauges ne glissent pas depuis celles d'avant.
        void Wipe() => body.Clear();
        public void Render()
        {
            if (Page == null) return;
            Dress.Sync(tab, new[] { T("title", Pages.Title(Page)) }); Dress.Sync(body, Pages.Content(Page)); Pics(body);
        }
        // Quatre fois par seconde : les éléments ne changent que si leur contenu change.
        public void Update()
        {
            var G = app.Game; var s = G.State; var w = s.Wallet;
            Dress.Sync(gems, new[] { I("gem", 1.6f), T("money", Numbers.Num(w.Gems)), T("plus", "+") });
            Dress.Sync(planet, new[] { T(Math.Floor(G.Clean * 100) > 99 ? "percent full" : "percent", Numbers.Percent(G.Clean * 100)) }); ring.MarkDirtyRepaint();
            double left = G.BoostLeft; bool narrow = width <= 430; bool news = false;
            if (!app.Showcase) { news = G.Quote("zone").Reason == null; for (int i = 0; !news && i < s.Lines.Length; i++) news = s.Lines[i].Level == 0 && G.Quote("level", i).Reason == null; }
            float icon = narrow ? 1.7f : app.Options.big ? 1.6f : 2;
            var plant = E("key dest plant", I("plant", icon), T("go-word", "Usine")).Do("usine"); if (news) plant.Add(E("dot"));
            Dress.Sync(nav, new[]
            {
                E("key ticket", T("double", "Gains ×2"), T("left", left > 0 ? Numbers.Time(left) : "30 min")).Do("boost"), E("key cream book", I("book", icon), T("word", "Carnet")).Do("carnet"),
                plant, E("key cream square", I("gear", app.Options.big ? 1.6f : 2)).Do("reglages"),
            });
            center.style.display = app.Cam.Moved && Page == null ? DisplayStyle.Flex : DisplayStyle.None;
            bool show = w.Offer && app.Options.offers && Page == null && !app.Showcase; offer.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            if (show) Dress.Sync(offer, new[] { E("go", P("shot", app.World.Photo("wreck"))).Do("epave"), E("hush", E("cross", I("close", .95f))).Do("hush") });
            Render();
        }
        // le nom de la station est en cours de saisie
        public bool Typing { get { var f = Root.focusController?.focusedElement as VisualElement; return f is TextField || f?.GetFirstAncestorOfType<TextField>() != null; } }
        public Rect Plant => nav.Count > 2 ? nav.Child(2).worldBound : default;

        // Repère d'un premier achat possible : il dit ce qu'il apporte et ouvre la fiche, sans rien dépenser.
        public void Mark(Vector2? at, string title, string gain)
        {
            bool show = at.HasValue && at.Value.y > 130 && at.Value.y < height - 100 && at.Value.x > 0 && at.Value.x < width; mark.style.display = show ? DisplayStyle.Flex : DisplayStyle.None; if (!show) return;
            Dress.Sync(mark, new[] { I("speed", 1.9f), E("words", T("note-word", title), T("note-small", gain)), E("tip") });
            float half = float.IsNaN(mark.resolvedStyle.width) ? 90 : mark.resolvedStyle.width / 2, x = Mathf.Clamp(at.Value.x, half + 8, width - half - 8);
            mark.style.left = x; mark.style.top = at.Value.y; mark.Q(className: "tip").style.left = half + at.Value.x - x;
        }

        public void Money(double dt)
        {
            var G = app.Game; string text;
            if (app.Showcase) { text = "Max"; Coins = -1; }
            else if (G.Unlimited) { text = "∞"; Coins = -1; }
            else
            {
                double to = G.State.Coins;
                if (Coins < 0 || to < Coins) Coins = to; else Coins += Math.Max((to - Coins) * Math.Min(1, dt * 9), Math.Min(1, to - Coins));
                text = Numbers.Num(Math.Floor(Coins));
            }
            Dress.Sync(coins, new[] { I("coin", 1.6f), T("money", text) });
        }
        public void Toast(params Node[] content) { Dress.Sync(toast, new[] { E("note", content) }); Pics(toast); toast.AddToClassList("on"); sinceToast = 0; }
        public void Halt(string text) { var h = Dress.Build(E("fill halt", T("halt-word", text))); Root.Add(h); }

        // animations et délais : le temps vient de la partie, pas de l'interface
        public void Step(double dt)
        {
            clock += dt; sinceToast += dt; if (sinceToast > 2.8) toast.RemoveFromClassList("on");
            if (away > 0 && (away -= dt) <= 0) { sheet.style.display = DisplayStyle.None; away = -1; }
            bool calm = app.Options.calm;
            float beat = calm || !app.Game.State.Wallet.GiftReady ? 1 : 1 + .07f * (.5f - .5f * Mathf.Cos((float)(clock / 1.6 * Math.PI * 2))); gems.style.scale = new Scale(new Vector3(beat, beat, 1));
            if (shaken != null)
            {
                shaking += dt; float t = (float)(shaking / .26), x = t >= 1 || calm ? 0 : t < .25f ? -t * 20 : t < .75f ? (t - .5f) * 20 : (1 - t) * 20;
                shaken.style.translate = new Translate(x, 0); if (t >= 1) { shaken.style.translate = StyleKeyword.Null; shaken = null; }
            }
            if (Page != null) Lead(body, calm);
            if (wait >= 0 && (wait -= dt) <= 0)
            {
                var now = Page == null ? null : Seek(body, holding);
                if (now == null || now.Has("off")) wait = -1; else { swallow = true; wait = Buy(now) && Page != null ? chain++ > 5 ? .09 : .15 : -1; }
            }
        }
        // halo doré du premier achat conseillé
        void Lead(VisualElement e, bool calm)
        {
            if (e is El x && x.Has("buy"))
            {
                var halo = x.Q(className: "lead-ring");
                if (x.Has("lead") && !calm) { if (halo == null) { halo = new VisualElement { pickingMode = PickingMode.Ignore }; halo.AddToClassList("lead-ring"); x.Insert(0, halo); x.Skin++; } halo.style.opacity = .5f - .5f * Mathf.Cos((float)(clock / 1.1 * Math.PI * 2)); }
                else if (halo != null) { halo.RemoveFromHierarchy(); x.Skin--; }
                return;
            }
            for (int i = 0; i < e.childCount; i++) Lead(e[i], calm);
        }
    }
}
