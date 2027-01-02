// Interface : portefeuille, barre de mot, panneau à onglets, fenêtres (portage de js/ui/hud.js).
// Règles d'écran du dépôt : peu de texte, prix sous le verbe, jamais la différence avec le solde, aucun achat en faisant défiler.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Thock
{
    // Bouton : une action au relâchement, s'il est encore sous le pointeur.
    public class Tap : Slab
    {
        public Action run; public bool dead;
        public Tap(string cls, Action run = null) : base(cls) { this.run = run; pickingMode = PickingMode.Position; act = () => { if (!dead) this.run?.Invoke(); }; this.AddManipulator(new Clickable(act)); }
    }
    public sealed class Price : VisualElement
    {
        string shown; readonly Ico ico = new Ico(""); readonly Txt txt = new Txt();
        public Price() { AddToClassList("price"); pickingMode = PickingMode.Ignore; Add(ico); Add(txt); Say(null, ""); }
        public void Say(string icon, string text) { string k = icon + "|" + text; if (k == shown) return; shown = k; ico.style.display = icon == null ? DisplayStyle.None : DisplayStyle.Flex; if (icon != null) ico.Draw(Icons.I[icon]); txt.Say(text); style.display = text == "" && icon == null ? DisplayStyle.None : DisplayStyle.Flex; }
    }
    public sealed class Buy : Slab
    {
        public readonly Txt verb = new Txt("", "verb"); public readonly Price price = new Price();
        public Buy(string cls, string verb = "", string icon = null, string amount = "", Action run = null) : base("buy" + (cls == "" ? "" : " " + cls)) { pickingMode = PickingMode.Position; Add(this.verb); Add(price); this.verb.Say(verb); price.Say(icon, amount); if (run != null) On(run); }
        public void On(Action run) { act = run; this.AddManipulator(new Clickable(run)); }
    }
    // Curseur de réglage : piste, partie remplie, poignée
    public sealed class Range : VisualElement
    {
        public double value; readonly Action<double> move; readonly Action end; bool held; public readonly Action<double> nudge;
        public Range(double value, Action<double> move, Action end)
        {
            this.value = value; this.move = move; this.end = end; AddToClassList("range"); generateVisualContent += Paint;
            void At(float x) { double v = Math.Round(Num.Clamp((x - 8) / (layout.width - 16), 0, 1) * 20) * 5; if (v != this.value) { this.value = v; move(v); MarkDirtyRepaint(); } }
            RegisterCallback<PointerDownEvent>(e => { held = true; this.CapturePointer(e.pointerId); At(e.localPosition.x); e.StopPropagation(); });
            RegisterCallback<PointerMoveEvent>(e => { if (held) At(e.localPosition.x); }); nudge = d => { value = Num.Clamp(value + d, 0, 100); move(value); MarkDirtyRepaint(); end(); };
            RegisterCallback<PointerUpEvent>(e => { if (!held) return; held = false; this.ReleasePointer(e.pointerId); end(); });
        }
        void Paint(MeshGenerationContext c)
        {
            float w = layout.width, h = layout.height, x = 8 + (w - 16) * (float)(value / 100), y = h / 2; var p = c.painter2D;
            p.fillColor = Css.Hex("#b2b2b2"); Css.Rounded(p, 0, y - 4, w, 8, 4, 4, 4, 4); p.Fill(); p.fillColor = Css.Hex("#efefef"); Css.Rounded(p, 1, y - 3, w - 2, 6, 3, 3, 3, 3); p.Fill();
            p.fillColor = Css.Hex("#0f7d77"); Css.Rounded(p, 0, y - 4, Mathf.Max(8, x), 8, 4, 4, 4, 4); p.Fill(); p.BeginPath(); p.Arc(new Vector2(x, y), 8, 0, 360); p.Fill();
        }
    }
    // Dégradés : jauge de frénésie, voile de l'accueil, rayons du coffret
    public sealed class Paintwork : VisualElement
    {
        public Color[] stops = { }; public string kind; public Color color;
        public Paintwork(string kind, string cls) { this.kind = kind; pickingMode = PickingMode.Ignore; if (cls != "") AddToClassList(cls); generateVisualContent += Paint; }
        void Paint(MeshGenerationContext c)
        {
            float w = layout.width, h = layout.height, z = Vertex.nearZ; if (!(w > 0 && h > 0)) return; Vertex V(float x, float y, Color t) => new Vertex { position = new Vector3(x, y, z), tint = t };
            if (kind == "line")
            {
                int n = stops.Length; var m = c.Allocate(n * 2, (n - 1) * 6); for (int i = 0; i < n; i++) { float x = w * i / (n - 1); m.SetNextVertex(V(x, 0, stops[i])); m.SetNextVertex(V(x, h, stops[i])); }
                for (int i = 0; i < n - 1; i++) foreach (int k in new[] { 0, 2, 3, 0, 3, 1 }) m.SetNextIndex((ushort)(i * 2 + k));
            }
            else if (kind == "veil")
            {
                const int S = 72, R = 14; var m = c.Allocate(1 + S * R, S * 3 + S * (R - 1) * 6); var ink = Css.Hex("#103032"); Color A(float q) { ink.a = q < 0.7f ? Mathf.Lerp(0.62f, 0.28f, q / 0.7f) : Mathf.Lerp(0.28f, 0, (q - 0.7f) / 0.3f); return ink; }
                m.SetNextVertex(V(w / 2, h / 2, A(0))); for (int r = 1; r <= R; r++) for (int s = 0; s < S; s++) { float a = s * Mathf.PI * 2 / S, q = r / (float)R; m.SetNextVertex(V(w / 2 + Mathf.Cos(a) * w / 2 * q, h / 2 + Mathf.Sin(a) * h / 2 * q, A(q))); }
                for (int s = 0; s < S; s++) { int t = (s + 1) % S; m.SetNextIndex(0); m.SetNextIndex((ushort)(1 + s)); m.SetNextIndex((ushort)(1 + t)); for (int r = 0; r < R - 1; r++) { int a = 1 + r * S + s, b = 1 + r * S + t; foreach (int k in new[] { a, a + S, b + S, a, b + S, b }) m.SetNextIndex((ushort)k); } }
            }
            else
            {
                var m = c.Allocate(12 * 9, 12 * 18); float o = w / 2;
                for (int i = 0; i < 12; i++) for (int s = 0; s < 3; s++) { float a = (i * 30 + s * 6 - 90) * Mathf.Deg2Rad; Vertex P(float q, float al) { var t = color; t.a = al; return V(o + Mathf.Cos(a) * o * q, o + Mathf.Sin(a) * o * q, t); } m.SetNextVertex(P(0.004f, 1)); m.SetNextVertex(P(0.22f, 1)); m.SetNextVertex(P(0.74f, 0)); }
                for (int i = 0; i < 12; i++) for (int s = 0; s < 2; s++) { int b = i * 9 + s * 3; foreach (int k in new[] { b, b + 1, b + 4 }) m.SetNextIndex((ushort)k); foreach (int k in new[] { b + 1, b + 2, b + 5, b + 1, b + 5, b + 4 }) m.SetNextIndex((ushort)k); }
            }
        }
    }

    public sealed class Hud
    {
        readonly Main game; public readonly VisualElement root, gl; public readonly Anims anims = new Anims(); public readonly Fx fx;
        public string tab = "usine"; public int count = 1, streak; public bool open; public double shown;
        public readonly VisualElement start; readonly VisualElement labels, strip, tools, purse, tabs, modal, combo, word, halls; readonly Slab sheet, frenzy; public readonly Slab next, drone, guide; public readonly Slab coins, gems; readonly Txt coinTxt, rateTxt, gemTxt, comboN, frenzyTxt; readonly Price nextPrice = new Price(), dronePrice = new Price(); readonly Txt nextName = new Txt(), guideGain = new Txt("", "gain"); readonly VisualElement ring; readonly Tap center; readonly Paintwork frenzyFill;
        public readonly ScrollView body; readonly Dictionary<string, Tap> tabButtons = new Dictionary<string, Tap>(); readonly List<Action> rows = new List<Action>(); public readonly List<Slab> stationRows = new List<Slab>(); public Slab nextRow; int builtFor; float streakEnd = -1, sheetT = 1, sheetH, startFade = -1, gaugeShown, callT; string wordShown, frenzyLabel; int typedShown = -1, comboShown = -1; bool wide, live;
        public readonly Dictionary<string, VisualElement> spots = new Dictionary<string, VisualElement>();   // boutons retrouvés par le scénario de contrôle
        Action escape, enter; public Slab card; readonly Txt appel; readonly List<Slab> lettres = new List<Slab>(); readonly VisualElement logo, thumb;

        static T Named<T>(T e, string name, VisualElement parent) where T : VisualElement { e.name = name; parent.Add(e); return e; }
        static VisualElement Div(string cls, VisualElement parent = null) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; foreach (var c in cls.Split(' ')) if (c != "") e.AddToClassList(c); parent?.Add(e); return e; }
        static T In<T>(VisualElement parent, T e) where T : VisualElement { parent.Add(e); return e; }
        static Color C(string hex) => Css.Hex(hex);

        public Hud(Main game, VisualElement host)
        {
            this.game = game; anims.calm = () => game.prefs.calm; root = Named(new VisualElement { pickingMode = PickingMode.Ignore }, "root", host);
            gl = Named(new VisualElement(), "gl", root); labels = Named(Div(""), "labels", root); strip = Named(Div(""), "strip", root); tools = Named(Div(""), "tools", root); purse = Named(Div(""), "purse", root); sheet = Named(new Slab(), "sheet", root); tabs = Named(Div(""), "tabs", root); start = Named(new VisualElement(), "start", root); modal = Named(new VisualElement(), "modal", root); fx = Named(new Fx(game.prefs), "fx", root);
            sheet.pickingMode = tabs.pickingMode = PickingMode.Position; sheet.topOnly = true;
            // étiquettes
            next = Named(new Tap(null, game.OpenNext), "next", labels); next.Add(nextName); next.Add(nextPrice); drone = Named(new Tap(null, game.OpenDrone), "drone", labels); drone.Add(dronePrice);
            guide = Named(new Tap(null, game.OpenFirst), "guide", labels); guide.Add(new Txt("Améliorer")); guide.Add(guideGain); Div("pointe", guide);
            // portefeuille
            gems = Named(new Tap(null, () => { game.Click(); Show("kits"); }), "gems", purse); gems.Add(new Ico(Icons.I["gem"], "ico")); gemTxt = In(gems, new Txt("0", "count")); In(gems, new Slab("plus")).Add(new Txt("+"));
            coins = Named(new Slab(), "coins", purse); coins.Add(new Ico(Icons.I["coin"], "ico")); var col = Div("", coins); coinTxt = In(col, new Txt("0", "sum-text")); rateTxt = In(col, new Txt("", "rate"));
            halls = Div("row-x", tools); center = In(tools, new Tap("tool", () => { game.Click(); game.world.auto = true; })); center.Add(new Ico(Icons.I["cible"], "cible")); center.ElementAt(0).style.width = center.ElementAt(0).style.height = 19.2f;
            // mot, combo, frénésie
            var left = Named(Div(""), "combo-side", strip); combo = Named(Div(""), "combo", left); comboN = In(combo, new Txt("0", "n")); combo.Add(new Txt("combo", "t")); word = Named(Div(""), "word", strip);
            var right = Named(Div(""), "frenzy-side", strip); frenzy = Named(new Slab(), "frenzy", right); frenzy.pickingMode = PickingMode.Position; frenzy.act = game.Frenzy; var clip = Div("clip", frenzy); frenzyFill = In(clip, new Paintwork("line", "fill")); frenzyTxt = In(clip, new Txt("Frénésie")); frenzy.RegisterCallback<PointerDownEvent>(e => { e.StopPropagation(); game.Frenzy(); });
            // onglets et panneau
            foreach (var (id, n) in new[] { ("usine", "Usine"), ("kits", "Kits"), ("buts", "Objectifs"), ("gen", "Génération"), ("regl", "Réglages") })
            {
                var b = In(tabs, new Tap(id == "usine" ? "tab premier" : "tab", () => { bool same = open && tab == id; game.Click(); if (same && !game.wide) Close(); else Show(id); })); b.Add(new Ico(Icons.I[id])); b.Add(new Txt(n)); Div("dot", b); tabButtons[id] = b;
            }
            body = Named(new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Hidden }, "sheet-body", sheet); body.contentContainer.pickingMode = PickingMode.Position; body.RegisterCallback<WheelEvent>(e => body.mouseWheelScrollSize = Native.WheelPixels / 3, TrickleDown.TrickleDown); thumb = Div("scroll-thumb", sheet);
            var x = Named(new Tap(null, () => { game.Click(); Close(); }), "sheet-close", sheet); x.Add(new Ico(Icons.I["croix"])); x.ElementAt(0).style.width = x.ElementAt(0).style.height = 19.2f;
            // accueil
            start.Add(new Paintwork("veil", "") { style = { position = Position.Absolute, left = Length.Percent(-12), top = Length.Percent(-24), right = Length.Percent(-12), height = Length.Percent(66) } }); logo = Div("logo", start);
            foreach (char c in "THOCK!") { var s = In(logo, new Slab("lettre" + (c == '!' ? " bang" : ""))); s.Add(new Txt(c.ToString())); lettres.Add(s); }
            appel = In(start, new Txt("Appuie sur une touche", "appel")); start.RegisterCallback<PointerDownEvent>(e => { e.StopPropagation(); game.StartTap(); });
            ring = Named(Div(""), "focus-ring", root); ring.style.display = DisplayStyle.None; root.RegisterCallback<PointerDownEvent>(e => Point(null), TrickleDown.TrickleDown);
        }
        public VisualElement Button(string id) => tabButtons[id]; public VisualElement Close_ => sheet.Q("sheet-close"); public VisualElement Center => center;
        public void Intro() { float[] wait = { 0, 0.1f, 0.2f, 0.3f, 0.4f, 0.62f }; for (int i = 0; i < 6; i++) anims.Play(lettres[i], Anims.TYPE, 2.6f, true, wait[i]); }
        public void Large(bool on) { Css.Base = on ? 18.24f : 16; }
        public void Failure(string text) { logo.style.display = DisplayStyle.None; appel.style.whiteSpace = WhiteSpace.Normal; appel.style.maxWidth = 420; appel.Say(text); }

        // Mesures de layout() dans main.js, en pixels CSS
        public void Layout(float w, float h, float panel, float dock, float dh, bool wide, bool isShort)
        {
            this.wide = wide; root.EnableInClassList("large-ecran", wide); root.EnableInClassList("court", isShort); root.EnableInClassList("petit", w <= 620); if (w <= 620) word.SendToBack(); else word.PlaceBehind(strip.Q("frenzy-side")); fx.w = w; fx.h = h; float free = w - panel;
            purse.style.right = panel + 12; strip.style.width = free; strip.style.bottom = dh + dock + 8; start.style.width = free; start.style.bottom = dh + dock;
            if (wide) { tabs.style.left = StyleKeyword.Auto; tabs.style.right = 0; tabs.style.top = 0; tabs.style.bottom = StyleKeyword.Auto; tabs.style.width = panel; tabs.style.height = 74; sheet.style.left = StyleKeyword.Auto; sheet.style.right = 0; sheet.style.top = 74; sheet.style.bottom = 0; sheet.style.width = panel; sheet.style.height = StyleKeyword.Auto; sheet.roundSize = 0; sheet.softSize = 0; }
            else { tabs.style.left = 0; tabs.style.right = 0; tabs.style.top = StyleKeyword.Auto; tabs.style.bottom = 0; tabs.style.width = StyleKeyword.Auto; tabs.style.height = dock; sheetH = isShort ? h - 78 : Mathf.Min(h * 0.62f, 640, h - 272); sheet.style.left = 0; sheet.style.right = 0; sheet.style.top = StyleKeyword.Auto; sheet.style.bottom = dock; sheet.style.width = StyleKeyword.Auto; sheet.style.height = sheetH; sheet.roundSize = 22; }
            foreach (var b in tabButtons.Values) ((Txt)b.ElementAt(1)).Pixels(Mathf.Min(11, w * 0.027f));
            float s = Mathf.Clamp(w * 0.095f, 50, 104), gap = Mathf.Clamp(w * 0.01f, 4, 9);
            for (int i = 0; i < 6; i++) { var e = lettres[i]; e.style.width = s; e.style.height = s * 1.08f; e.style.marginLeft = i > 0 ? gap : 0; e.roundSize = s * 0.2f; e.insetSize = s * 0.14f; var t = (Txt)e.ElementAt(0); t.Pixels(s * 0.58f); t.style.height = s * 0.9f; }
            appel.Pixels(Mathf.Clamp(w * 0.024f, 18, 25)); PlaceSheet();
        }
        void PlaceSheet()
        {
            if (wide) { sheet.style.translate = StyleKeyword.Null; sheet.style.display = DisplayStyle.Flex; return; }
            float k = Css.Bezier(0.2f, 0.9f, 0.25f, 1.06f, sheetT), v = open ? 1 - k : k; sheet.style.display = !open && sheetT >= 1 ? DisplayStyle.None : DisplayStyle.Flex; sheet.style.translate = new Translate(0, sheetH * 1.12f * v);
        }
        public void Show(string t) { tab = t; if (!open) { open = true; sheetT = 0; } root.AddToClassList("ouvert"); Build(); PlaceSheet(); }
        public void Close() { if (open) sheetT = 0; open = false; root.RemoveFromClassList("ouvert"); PlaceSheet(); }
        public bool Visible => open || game.wide; public float SheetTop => sheetH + (tabs.resolvedStyle.height > 0 ? tabs.resolvedStyle.height : 0);

        public void Build()
        {
            Release();   // la fiche refaite sous le doigt (machine installée) coupe l'achat maintenu
            body.Clear(); body.scrollOffset = Vector2.zero; body.style.marginRight = 0; rows.Clear(); stationRows.Clear(); nextRow = null; foreach (var k in spots.Keys.Where(k => k.StartsWith("p:")).ToList()) spots.Remove(k);
            foreach (var b in tabButtons) b.Value.EnableInClassList("on", b.Key == tab);
            switch (tab) { case "usine": BuildUsine(); break; case "kits": BuildKits(); break; case "buts": BuildButs(); break; case "gen": BuildGen(); break; default: BuildRegl(); break; }
            for (int i = 1; i < body.childCount; i++) body.ElementAt(i).style.marginTop = 9;
            Refresh();
        }

        // ---- achat : appui bref, ou maintien qui s'accélère. Un glissement annule. ----
        sealed class Press { public Slab button; public Func<bool> go; public Vector2 at; public float wait = 0.17f, timer = 0.38f; public bool bought; }
        Press press;
        void Buyer(Slab button, Func<Quote> quote)
        {
            bool Go() { bool ok = game.Buy(quote()); if (ok) { streak++; anims.Play(button, Anims.PAY, 0.16f); } return ok; }
            button.act = () => { if (!Go()) game.Refuse(button); }; button.RegisterCallback<PointerDownEvent>(e => { if (e.button != 0) return; press = new Press { button = button, go = Go, at = e.position }; button.AddToClassList("down"); });
            button.RegisterCallback<PointerMoveEvent>(e => { if (press?.button == button && ((Vector2)e.position - press.at).magnitude > 9) Release(); });
            button.RegisterCallback<PointerUpEvent>(e => { if (press?.button == button && !press.bought && !Go()) game.Refuse(button); Release(); });
            button.RegisterCallback<PointerLeaveEvent>(e => { if (press?.button == button) Release(); }); button.RegisterCallback<PointerCancelEvent>(e => { if (press?.button == button) Release(); });
        }
        public void Release() { if (press == null) return; press.button.RemoveFromClassList("down"); press = null; streakEnd = 0.9f; }

        // jamais une jauge pleine avant l'ouverture réelle
        static double Part(double v, double n) => v >= n ? 1 : Math.Min(0.99, v / n);
        sealed class Ui { public Txt level, name; public VisualElement bar, line; public Txt fact, gold; public Action<string> verb; }
        static Slab Cap(string id, Color c) { var e = new Slab("cap") { fill = c }; e.Add(new Ico(Icons.P[id], null, "currentColor")); return e; }
        Slab Row(string id, Color color, string name, Func<Quote> quote, Action<Quote, Ui> paint, string cls = "")
        {
            var r = In(body, new Slab("row" + (cls == "" ? "" : " " + cls))); r.Add(Cap(id, color)); var mid = Div("mid", r); var line = Div("name", mid); var u = new Ui { name = In(line, new Txt(name, "b")), level = In(line, new Txt("", "em")) };
            u.bar = Div("bar-fill", Div("bar", mid)); var fact = Div("fact", mid); u.line = Div("ligne", fact); u.fact = In(u.line, new Txt("", null, true)); u.gold = In(fact, new Txt("", "gold"));
            var b = In(r, new Buy("")); Buyer(b, quote); spots["p:" + id + (cls == "fresh" ? "+" : cls == "later" ? "?" : "")] = b;
            rows.Add(() => { var q = quote(); b.EnableInClassList("off", !q.available); b.EnableInClassList("max", q.cost < 0); u.verb = t => { b.verb.Say(t); if (q.cost < 0) b.price.Say(null, ""); else if (game.session.unlimited) b.price.Say(null, "Offert"); else b.price.Say("coin", Num.Coins(q.cost)); }; paint(q, u); });
            return r;
        }
        static void Width(VisualElement e, double part) => e.style.width = Length.Percent((float)(Num.Clamp(part, 0, 1) * 100));
        VisualElement Head(string title) { var h = Div("head", body.contentContainer); h.Add(new Txt(title, "title")); return h; }

        void BuildUsine()
        {
            var head = Head("Usine"); var seg = In(head, new Slab("seg")); Session S() => game.session;
            foreach (var (n, t) in new[] { (1, "×1"), (10, "×10"), (0, "Max") }) { Tap b = null; b = In(seg, new Tap("seg-b" + (count == n ? " on" : ""), () => { count = n; game.Click(); foreach (var o in seg.Children()) o.EnableInClassList("on", o == b); Refresh(); })); b.Add(new Txt(t)); spots["p:x" + n] = b; }
            int open = builtFor = S().Opened; var ST = Site.STATIONS;
            // ouvertes d'abord, puis la prochaine, les réglages de la ligne, et enfin tout ce qui reste à découvrir
            for (int j = 0; j < open; j++)
            {
                int i = j; stationRows.Add(Row(ST[i].id, Icons.TINTS[i], ST[i].name, () => S().Quote("station", i, count), (q, u) =>
                {
                    int l = S().state.stations[i], to = 0, from = 0; foreach (int m in Site.MILESTONES) { if (m <= l) from = m; else { to = m; break; } }
                    u.level.Say("Niv. " + l); Width(u.bar, to > 0 ? (l - from) / (double)(to - from) : 1); u.fact.Say("+" + Num.Coins(S().StationValue(i) * S().Multiplier) + " par clavier"); u.gold.Say(to > 0 ? "×2 au niv. " + to : ""); u.verb("Améliorer" + (q.count > 1 ? " +" + q.count : ""));
                }));
            }
            if (open < ST.Length) nextRow = Row(ST[open].id, Icons.TINTS[open], ST[open].name, () => S().Quote("station", open), (q, u) => { u.verb("Installer"); u.level.Say("Nouveau"); u.fact.Say("+" + Num.Coins(ST[open].value * S().Multiplier) + " par clavier"); }, "fresh");
            Row("model", C("#1c8f88"), "Modèle", () => S().Quote("model"), (q, u) => { int k = S().state.model; var m = Site.MODELS[k]; var x = k + 1 < Site.MODELS.Length ? Site.MODELS[k + 1] : null; u.level.Say(m.name); Width(u.bar, k / (Site.MODELS.Length - 1.0)); u.fact.Say(x != null ? x.name + " : valeur ×" + Num.Decimal(x.mult / m.mult, 1) : "Valeur ×" + Json.Number(m.mult)); u.verb(q.cost < 0 ? "Maximum" : "Concevoir"); });
            Row("cadence", C("#e2a51c"), "Cadence", () => S().Quote("cadence"), (q, u) => { int k = S().state.cadence; u.level.Say("Niv. " + (k + 1)); Width(u.bar, k / (double)Site.CADENCE.max); double now = 60 / S().Period; u.fact.Say(Num.Decimal(now) + (q.cost < 0 ? " claviers/min" : "")); if (u.line.childCount == 1) { u.line.Add(new Ico(Icons.P["vers"], "vers", "currentColor")); u.line.Add(new Txt("", null, true)); u.line.ElementAt(1).style.flexShrink = 0; } u.fact.style.flexShrink = q.cost < 0 ? 1 : 0; u.line.ElementAt(1).style.display = q.cost < 0 ? DisplayStyle.None : DisplayStyle.Flex; ((Txt)u.line.ElementAt(2)).Say(q.cost < 0 ? "" : Num.Decimal(now / Site.CADENCE.ratio) + " claviers/min"); u.verb(q.cost < 0 ? "Maximum" : "Accélérer"); });
            Row("halls", C("#7a6bd8"), "Halls", () => S().Quote("halls"), (q, u) => { int h = S().state.halls; u.level.Say(h + " / 3"); Width(u.bar, h / 3.0); u.fact.Say(q.cost < 0 ? "Trois lignes complètes" : "Une ligne complète de plus"); u.verb(q.cost < 0 ? "Maximum" : "Construire"); });
            if (open + 1 < ST.Length) body.Add(new Txt("À venir", "note suite"));
            for (int j = open + 1; j < ST.Length; j++) { int i = j; Row(ST[i].id, Icons.TINTS[i], ST[i].name, () => S().Quote("station", i), (q, u) => { u.verb("Installer"); u.fact.Say("+" + Num.Coins(ST[i].value * S().Multiplier) + " par clavier"); u.gold.Say("Après " + ST[i - 1].name); }, "later"); }
        }

        static readonly Color TEAL = C("#17494a"); static Color Fade(Color c) { var o = Color.Lerp(TEAL, c, 0.62f); o.a = 1; return o; }
        public static Slab Mini(Kit k, bool dull = false)
        {
            Color G(string h) { var c = C(h); if (dull) { float g = (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b) * 0.75f; c = Fade(new Color(g, g, g)); } return c; }
            var m = new Slab("mini") { fill = G(k.c[3]) }; for (int i = 0; i < 5; i++) m.Add(new Slab("k" + (i > 2 ? " k" + (i + 1) : "")) { fill = G(k.c[i == 0 ? 2 : i == 3 ? 1 : 0]), insetc = dull ? new Color(0, 0.0f, 0, 0.16f) : (Color?)null }); return m;
        }
        void BuildKits()
        {
            var st = game.session.state; var hero = In(body, new Slab("crate")); var top = Div("crate-top", hero); var box = In(top, new Slab("box")); Div("v", box); Div("h", box);
            var text = Div("mid", top); text.Add(new Txt("Coffret de keycaps", "title")); var odds = Div("odds", text); foreach (var r in Site.RARITY) { var o = Div("odd", odds); Div("pip", o).style.backgroundColor = C(r.color); o.Add(new Txt(r.name + " " + Num.Decimal(r.odds * 100) + " %")); }
            Buy b = null; b = In(hero, new Buy("gem", "Ouvrir", "gem", Site.CRATE.cost.ToString(), () => game.Crate(b))); spots["p:ouvrir"] = b;
            var pity = In(body, new Txt("", "note", true)); var g = In(body, new Slab("row gift")); g.Add(new Ico(Icons.I["gem"], "big-gem")); Div("name", Div("mid", g)).Add(new Txt("Cadeau du jour", "b"));
            Buy gift = null; gift = In(g, new Buy("gem", "Prendre", null, "", () => { if (game.session.TakeGift(game.Day())) game.AfterGems(gift, Site.GIFT.gems); else game.Refuse(gift); })); spots["p:cadeau"] = gift;
            rows.Add(() => { var q = game.session; b.EnableInClassList("off", q.state.gems < Site.CRATE.cost); pity.Say("Légendaire garanti dans " + (Site.CRATE.pity - q.state.pity) + " coffrets au plus"); bool ready = q.GiftReady(game.Day()); gift.EnableInClassList("off", !ready); if (ready) gift.price.Say("gem", Site.GIFT.gems.ToString()); else gift.price.Say(null, GiftText()); });
            var grid = Div("grid", body.contentContainer); var all = new List<Slab>();
            foreach (var k in Site.KITS)
            {
                st.kits.TryGetValue(k.id, out int n); var r = Site.RARITY[k.r]; Tap c = null; c = In(grid, new Tap("kit" + (n > 0 ? "" : " none") + (st.kit == k.id ? " on" : ""), () => { game.Equip(k.id); foreach (var o in all) o.EnableInClassList("on", o == c); })); c.dead = n == 0; if (n == 0) { c.fill = Fade(C("#fff6e3")); c.dropc = Fade(C("#0f3637")); c.style.color = Fade(C("#26343b")); } c.Add(Mini(k, n == 0)); c.Add(new Txt(n > 0 ? k.name : "???", "b", true)); spots["p:kit:" + k.id] = c;
                var em = In(c, new Txt((n > 0 ? "+" + Num.Decimal(r.bonus * (1 + 0.25 * (Math.Min(n, 9) - 1)) * 100, 1) + " %" : r.name) + (n > 1 ? " · ×" + n : ""), "em")); var tone = C(r.color) * new Color(0.8f, 0.8f, 0.8f, 1); em.style.color = n == 0 ? Fade(tone) : tone; all.Add(c);
            }
            grid.RegisterCallback<GeometryChangedEvent>(e => { float W = grid.layout.width; if (!(W > 0)) return; int cols = Math.Max(1, (int)((W + 9.01f) / 107)); float cw = Mathf.Floor((W - 9 * (cols - 1)) / cols * 100) / 100 - 0.01f; for (int i = 0; i < all.Count; i++) { all[i].style.width = cw; all[i].style.marginRight = i % cols == cols - 1 ? 0 : 9; } });
        }
        string GiftText() { var st = game.session.state; int left = (int)Math.Ceiling(Site.GIFT.seconds - st.giftClock); return string.CompareOrdinal(st.giftDay, game.Day()) >= 0 ? "Demain" : left / 60 + ":" + (left % 60).ToString("00"); }

        void BuildButs()
        {
            var s = game.session; Head("Objectifs"); var list = Enumerable.Range(0, Site.GOALS.Length).Where(k => !s.state.goals.Contains(k)).ToList(); bool Done(int k) => s.Metric(Site.GOALS[k].metric) >= Site.GOALS[k].n;
            var sorted = list.Where(Done).Concat(list.Where(k => !Done(k))).Take(7).ToList(); if (sorted.Count == 0) body.Add(new Txt("Tous les objectifs sont atteints.", "note", true));
            foreach (int k in sorted)
            {
                var g = Site.GOALS[k]; var r = In(body, new Slab("row goal")); var mid = Div("mid", r); var line = Div("name", mid); var name = In(line, new Txt(g.text, "b", true)); name.style.flexShrink = 1; var em = In(line, new Txt("", "em")); var bar = Div("bar-fill", Div("bar", mid));
                Buy b = null; b = In(r, new Buy("gem", "Prendre", "gem", g.gems.ToString(), () => { if (game.session.Claim(k)) { game.AfterGems(b, g.gems); Build(); } else game.Refuse(b); })); spots["p:but" + k] = b;
                rows.Add(() => { double v = Math.Min(g.n, game.session.Metric(g.metric)); b.EnableInClassList("off", v < g.n); em.Say(g.n > 1 ? Num.Coins(v) + " / " + Num.Coins(g.n) : ""); Width(bar, Part(v, g.n)); });
            }
            var st = s.state.stats; var box = In(body, new Slab("stats")); foreach (var (n, v) in new[] { ("Touches", st.keys), ("Mots", st.words), ("Claviers vendus", st.sold), ("Meilleur combo", st.combo), ("Dorés attrapés", st.gold), ("Frénésies", st.frenzies) }) { var c = Div("stat", box); c.Add(new Txt(Num.Coins(v), "b")); c.Add(new Txt(n, "em")); }
        }

        static string Percent(double v) => Num.Coins(Math.Round(v * 100)) + " %";
        void BuildGen()
        {
            var s = game.session; Head("Nouvelle génération"); var next = Site.WORLDS[(s.state.generation + 1) % Site.WORLDS.Length]; var card = In(body, new Slab("gen")); var sw = Div("swatch", card); sw.style.backgroundColor = C(next.desk);
            sw.Add(new Slab("s1") { fill = C(next.floor), dropc = C(next.metal) }); Div("s2", sw).style.backgroundColor = C(next.metal); sw.Add(new Slab("s3") { fill = C(next.trim) });
            var big = Div("big", card); big.Add(new Ico(Icons.I["plate"])); var n0 = In(big, new Txt()); card.Add(new Txt("L’usine repart de zéro dans l’atelier « " + next.name + " ». Tu gardes tes kits, tes joyaux et tes plaques d’or. Chaque plaque ajoute " + Num.Decimal(Site.PRESTIGE.bonus * 100) + " % de recettes.", "para", true));
            var bar = Div("bar-fill", Div("bar", card)); var need = In(card, new Txt("", "need")); Buy b = null;
            b = In(card, new Buy("wide", "Lancer la génération", null, "", () => { if (game.session.PlatesReady == 0) { game.Refuse(b); return; } game.Confirm("Lancer la génération " + (game.session.state.generation + 2) + " ?", "+" + game.session.PlatesReady + " plaques d’or : bonus total de +" + Percent(game.session.PlateBonusNext) + " de recettes. Tes machines, modèle, cadence, halls et pièces repartent de zéro. Kits, joyaux, objectifs, jauge et frénésie sont gardés.", "Lancer", game.Prestige); })); spots["p:generation"] = b;
            rows.Add(() => { var q = game.session; int n = q.PlatesReady; n0.Say(Json.Number(q.state.plates) + (n > 0 ? "  +" + n : "")); b.EnableInClassList("off", n == 0); if (n > 0) b.price.Say("plate", "+" + n); else b.price.Say(null, ""); Width(bar, Part(q.state.run, Site.PRESTIGE.need)); need.Say(n > 0 ? "Bonus +" + Percent(q.PlateBonus) + ", puis +" + Percent(q.PlateBonusNext) : Num.Coins(q.state.run) + " / " + Num.Coins(Site.PRESTIGE.need) + " pièces gagnées"); });
        }

        void BuildRegl()
        {
            var p = game.prefs; Head("Réglages"); Slab Set(string name) { var r = In(body, new Slab("set")); r.Add(new Txt(name)); return r; }
            void Slide(string name, double value, Action<double> set, bool test) { var r = Set(name); Txt o = null; spots["p:" + name] = In(r, new Range(value, v => { set(v); o.Say(Json.Number(v) + " %"); game.SavePrefs(); }, () => { if (test) game.audio.Key(false, false, 0); })); o = In(r, new Txt(Json.Number(value) + " %", "value")); }
            void Flip(string name, bool on, Action<bool> set) { var r = Set(name); Tap t = null; t = In(r, new Tap("switch" + (on ? " on" : ""), () => { game.Click(); on = !on; t.EnableInClassList("on", on); set(on); })); t.Add(new Slab("thumb")); spots["p:" + name] = t; }
            void Act(string name, string verb, Action<Txt> f, string cls = "") { var r = Set(name); var label = new Txt(verb); var t = In(r, new Tap("mini-btn" + (cls == "" ? "" : " " + cls), () => { game.Click(); f(label); })); t.Add(label); spots["p:" + name] = t; }
            Slide("Musique", p.music, v => p.music = v, false); Slide("Effets", p.effects, v => p.effects = v, true);
            Flip("Mouvements réduits", p.calm, v => { p.calm = v; game.SavePrefs(); if (!v && !game.started) Intro(); }); Flip("Texte agrandi", p.large, v => { p.large = v; game.SavePrefs(); game.Rebuild(); }); Flip("Particules", p.particles, v => { p.particles = v; game.SavePrefs(); });
            Flip("Argent illimité", game.mode == "essai", v => game.SwitchMode(v ? "essai" : "partie")); Flip("Tout au maximum", game.mode == "max", v => game.SwitchMode(v ? "max" : "partie"));
            if (game.mode != "max") Act("Sauvegarde", "Enregistrer", b => b.Say(game.Save() ? "Enregistré" : "Impossible"));
            if (game.mode != "max") Act("Réinitialiser la partie", "Effacer", b => game.Confirm("Effacer cette partie ?", "Machines, kits, joyaux et objectifs seront perdus. Les réglages restent.", "Effacer", game.Reset), "red");
            var h = In(body, new Slab("help")); h.Add(new Txt("Aide", "b") { style = { unityTextAlign = TextAnchor.MiddleLeft } }); h.Add(new Txt("Tape sur ton clavier ou touche les lettres. Suis la lettre jaune pour finir le mot. Quand la jauge est pleine, Entrée lance la frénésie. Touche les claviers dorés et le drone. Glisse pour déplacer l’usine, molette ou pincement pour zoomer.", "para", true));
        }

        public void Refresh()
        {
            var s = game.session; if (Visible) { if (tab == "usine" && builtFor != s.Opened) { float y = body.scrollOffset.y; Build(); body.schedule.Execute(() => body.scrollOffset = new Vector2(0, y)).ExecuteLater(30); return; } foreach (var f in rows) f(); }
            void Mark(string id, bool on) => tabButtons[id].EnableInClassList("marked", on);
            Mark("usine", s.Opened < 8 && s.Quote("station", s.Opened).available || s.Quote("model").available || s.Quote("halls").available || s.Quote("cadence").available); Mark("kits", s.state.gems >= Site.CRATE.cost || s.GiftReady(game.Day())); Mark("buts", s.Claimable > 0); Mark("gen", s.PlatesReady > 0);
            gemTxt.Say(Num.Coins(s.state.gems)); rateTxt.Say(Num.Coins(s.LiveRate) + " /s"); center.style.display = game.world.auto ? DisplayStyle.None : DisplayStyle.Flex; int n = s.state.halls > 1 ? s.state.halls : 0;
            if (halls.childCount != n) { halls.Clear(); for (int j = 0; j < n; j++) { int i = j; var b = In(halls, new Tap("tool", () => { game.Click(); game.world.focus = i; game.world.auto = true; })); b.Add(new Txt((i + 1).ToString(), "b")); spots["hall" + i] = b; } }
            if (purse.layout.width > 0) { low = tools.layout.width > 0 && tools.layout.xMax + 8 > purse.layout.x; tools.EnableInClassList("bas", low); tools.EnableInClassList("parti", low && open && !wide); }   // trop étroit : halls et recentrage passent sous les compteurs
            for (int i = 0; i < halls.childCount; i++) halls.ElementAt(i).EnableInClassList("on", game.world.focus == i);
        }

        static readonly Color[] HOT = { C("#ff8a3c"), C("#ff4f7b") }, LIVE = { C("#ff4f7b"), C("#ffc93c"), C("#3fd0c0"), C("#5b8cff") };
        public void Forget() { wordShown = null; }
        public void Frame(float dt)
        {
            var s = game.session; var st = s.state; double target = st.coins; shown += (target - shown) * (1 - Math.Exp(-dt * 14)); if (Math.Abs(target - shown) < Math.Max(1, target * 0.0005)) shown = target; coinTxt.Say(s.unlimited ? "∞" : Num.Coins(shown));
            if (wordShown != s.Word) { wordShown = s.Word; word.Clear(); foreach (char c in wordShown) { var e = In(word, new Slab(word.childCount == 0 ? "touche premier" : "touche")); e.Add(new Txt(c.ToString())); } word.EnableInClassList("long", wordShown.Length > 8); typedShown = -1; }
            if (typedShown != st.typed) { for (int i = 0; i < word.childCount; i++) { var c = word.ElementAt(i); c.EnableInClassList("ok", i < st.typed); c.EnableInClassList("next", i == st.typed); } typedShown = st.typed; }
            int n = (int)Math.Floor(s.combo); if (n != comboShown) { combo.EnableInClassList("on", n >= 5); comboN.Say(n.ToString()); if (n > Math.Max(0, comboShown)) anims.Play(comboN, Anims.TICK, 0.12f); float heat = Mathf.Min(1, n / 100f); comboN.Pixels(24 + 16 * heat); comboN.style.color = Color.Lerp(C("#ffe27a"), C("#ff6a4d"), heat); comboShown = n; }
            bool on = s.frenzy > 0, ready = st.charge >= 100; float v = on ? (float)(s.frenzy / Site.FRENZY.seconds) : (float)(st.charge / 100); gaugeShown += (v - gaugeShown) * Mathf.Min(1, dt / 0.06f); frenzyFill.style.scale = new Scale(new Vector2(Mathf.Max(0.0001f, gaugeShown), 1)); if (live != on || frenzyFill.stops.Length == 0) { live = on; frenzyFill.stops = on ? LIVE : HOT; frenzyFill.MarkDirtyRepaint(); }
            string label = on ? "Frénésie ×" + Site.FRENZY.value : ready ? "Entrée !" : "Frénésie"; if (label != frenzyLabel) frenzyTxt.Say(frenzyLabel = label);
            if (ready && !game.prefs.calm || callT > 0) { callT = ready && !game.prefs.calm ? callT + dt : 0; float q = Mathf.PingPong(callT / 0.5f, 1), e = Css.Ease(q); frenzy.style.scale = new Scale(Vector2.one * (1 + 0.08f * (callT > 0 ? e : 0))); frenzy.dropc = callT > 0 ? Color.Lerp(C("#131c20"), C("#a32a4c"), e) : (Color?)null; frenzy.glow = callT > 0 ? Css.Hex("#ff8a3c", e) : (Color?)null; frenzy.glowSize = 22; frenzy.MarkDirtyRepaint(); }
            if (sheetT < 1) { sheetT = Mathf.Min(1, sheetT + dt / 0.26f); PlaceSheet(); }
            if (startFade >= 0) { startFade += dt; start.style.opacity = Mathf.Max(0, 1 - Css.Ease(startFade / 0.35f)); if (startFade >= 0.35f) { start.style.display = DisplayStyle.None; startFade = -1; } }
            if (streakEnd > 0 && press == null && (streakEnd -= dt) <= 0) streak = 0;
            if (press != null && (press.timer -= dt) <= 0) { if (press.go()) { if (press != null) { press.bought = true; press.wait = Mathf.Max(0.045f, press.wait * 0.9f); press.timer = press.wait; } } else if (press != null) press.timer = 1e9f; }
            if (scrollT < 1) { scrollT = Mathf.Min(1, scrollT + dt / (game.prefs.calm ? 0.01f : 0.35f)); body.scrollOffset = new Vector2(0, Mathf.Lerp(scrollA, scrollB, Css.Ease(scrollT))); }
            float view = body.contentViewport.layout.height, all = body.contentContainer.layout.height; bool need = Visible && all > view + 1; thumb.style.display = need ? DisplayStyle.Flex : DisplayStyle.None; body.style.marginRight = need ? 10 : 0; if (need) { thumb.style.height = view * view / all - 8; thumb.style.top = 4 + body.scrollOffset.y / all * view; }
            anims.Tick(dt); KeepPointed();
        }
        float scrollT = 1, scrollA, scrollB;
        // Montre la ligne d'une machine touchée dans l'usine
        public void Reveal(int station)
        {
            if (station < stationRows.Count) Reveal(stationRows[station]);
        }
        public void Reveal(Slab r)
        {
            if (r == null) return;
            r.schedule.Execute(() => { float view = body.contentViewport.layout.height, all = body.contentContainer.layout.height; scrollA = body.scrollOffset.y; scrollB = Mathf.Clamp(r.layout.y + r.layout.height / 2 - view / 2, 0, Mathf.Max(0, all - view)); scrollT = 0; flash = r; flashT = 0; }).ExecuteLater(30);
        }
        Slab flash; float flashT = 1;
        public void Flash(float dt) { if (flash == null) return; flashT += dt / 0.7f; if (flashT >= 1) { flash.fill = null; flash.MarkDirtyRepaint(); flash = null; return; } Color a = C("#fff6e3"), b = C("#ffe39a"); flash.fill = flashT < 0.3f ? Color.Lerp(a, b, Css.Ease(flashT / 0.3f)) : Color.Lerp(b, a, Css.Ease((flashT - 0.3f) / 0.7f)); flash.MarkDirtyRepaint(); }
        public void Bump(string id) { if (id == "word") anims.Play(word, Anims.HOP, 0.3f); else anims.Play((id == "gems" ? gems : coins).ElementAt(0), Anims.BUMP, 0.2f); }
        public void No(VisualElement b) => anims.Play(b, Anims.NO, 0.26f);
        // ---- touche Tab : passer d'un bouton à l'autre, Entrée ou Espace pour appuyer, flèches pour un curseur ----
        VisualElement pointed; int pointedAt; float follow; bool inModal;
        public VisualElement Pointed => pointed;
        static bool Acts(VisualElement e) => e is Range || e is Slab s && s.act != null && !(e is Tap t && t.dead);
        static bool Seen(VisualElement e) { for (var p = e; p != null; p = p.parent) if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden) return false; return e.worldBound.width > 1; }
        void Collect(VisualElement e, List<VisualElement> list) { if (e.resolvedStyle.display == DisplayStyle.None) return; if (Acts(e) && Seen(e)) list.Add(e); for (int i = 0; i < e.childCount; i++) Collect(e.ElementAt(i), list); }
        List<VisualElement> Stops() { var list = new List<VisualElement>(); if (Blocked) Collect(modal, list); else foreach (var part in new[] { labels, strip, tools.ClassListContains("parti") ? null : tools, purse, Visible ? sheet : null, tabs }) if (part != null) Collect(part, list); return list; }
        public void Point(VisualElement e) { pointed = e; inModal = Blocked; if (e == null) ring.style.display = DisplayStyle.None; else { follow = 0.4f; if (body.contentContainer.Contains(e)) { scrollT = 1; body.ScrollTo(e); } Frame(e); } }
        void Frame(VisualElement e) { var r = e.worldBound; ring.style.display = DisplayStyle.Flex; ring.style.left = r.xMin - 5; ring.style.top = r.yMin - 5; ring.style.width = r.width + 10; ring.style.height = r.height + 10; }
        public void Walk(int step) { var list = Stops(); if (list.Count == 0) return; int i = pointed == null ? -1 : list.IndexOf(pointed); if (pointed != null && i < 0) i = Mathf.Min(pointedAt, list.Count) - (step > 0 ? 1 : 0); i = pointed == null ? (step > 0 ? 0 : list.Count - 1) : ((i + step) % list.Count + list.Count) % list.Count; pointedAt = i; Point(list[i]); }
        // vrai si la touche a servi à l'interface
        public bool PointedKey(string code)
        {
            if (pointed == null) return false; if (pointed.panel == null || !Seen(pointed)) { Point(null); return false; }
            if (pointed is Range g) { double d = code == "ArrowLeft" || code == "ArrowDown" ? -5 : code == "ArrowRight" || code == "ArrowUp" ? 5 : 0; if (d != 0) { g.nudge(d); return true; } return code == "Enter" || code == "Space"; }
            if (code != "Enter" && code != "Space") return false; ((Slab)pointed).act(); return true;
        }
        void KeepPointed()
        {
            if (pointed == null) return; if (inModal != Blocked) { Point(null); return; }   // une fenêtre s'est ouverte ou fermée
            if (pointed.panel == null || !Seen(pointed)) { var list = Stops(); if (list.Count == 0 || (follow -= 0.02f) < 0) { Point(null); return; } pointed = list[pointedAt = Mathf.Min(pointedAt, list.Count - 1)]; if (body.contentContainer.Contains(pointed)) body.ScrollTo(pointed); }
            Frame(pointed);
        }
        public Slab FrenzyButton => frenzy; public VisualElement WordBox => word;

        // étiquettes posées sur la scène
        // Place une étiquette au plus près d'un point sans rien recouvrir : ni compteur, ni bouton, ni autre étiquette.
        public readonly List<(double x0, double y0, double x1, double y1)> busy = new List<(double, double, double, double)>();
        void Busy(VisualElement a, VisualElement b = null) { if (a == null || a.resolvedStyle.display == DisplayStyle.None || !(a.worldBound.width > 0)) return; Rect p = a.worldBound, q = (b ?? a).worldBound; busy.Add((p.xMin, p.yMin, q.xMax, p.yMax + 4)); }
        public void Busy(double x0, double y0, double x1, double y1) => busy.Add((x0, y0, x1, y1));
        public bool low;
        public void Free() { busy.Clear(); Busy(gems); Busy(coins); Busy(frenzy); Busy(center); if (halls.childCount > 0) Busy(halls); if (word.childCount > 0) Busy(word.ElementAt(0), word.ElementAt(word.childCount - 1)); }
        public void Place(Slab e, Vector2 q, bool above, View v)
        {
            double low = open && !wide ? tabs.worldBound.yMin - sheetH : v.h; if (q.x < 8 || q.x > v.w - 8 || q.y < 8 || q.y > low) { Hide(e); return; }
            e.style.display = StyleKeyword.Null; float w = e.layout.width, h = e.layout.height; e.style.visibility = w > 0 ? Visibility.Visible : Visibility.Hidden; if (!(w > 0)) return;
            double x = q.x - w / 2, y = q.y - (above ? h : 0); if (!Num.Settle(ref x, ref y, w, h, v.w, low, busy)) { e.style.visibility = Visibility.Hidden; return; }
            e.style.translate = new Translate((float)x, (float)y); busy.Add((x, y, x + w, y + h)); if (e != guide) return;
            var tip = guide.ElementAt(2); tip.style.display = y + h > q.y + 8 ? DisplayStyle.None : DisplayStyle.Flex; tip.style.left = Mathf.Clamp((float)(q.x - x), 18, w - 18);
        }
        public void Next(string name, string price, bool free, bool ok) { nextName.Say(name); nextPrice.Say(free ? null : "coin", price); next.EnableInClassList("ok", ok); }
        public void Guide(string gain, float bob) { guideGain.Say(gain); guide.ElementAt(2).style.translate = new Translate(0, bob); }
        public void Drone(string text) => dronePrice.Say("coin", text);
        public static void Hide(VisualElement e) => e.style.display = DisplayStyle.None;

        public void Started(bool on) { start.pickingMode = on ? PickingMode.Ignore : PickingMode.Position;   // le voile qui s'efface ne doit plus prendre les appuis
            purse.style.opacity = tools.style.opacity = strip.style.opacity = on ? 1 : 0; foreach (var e in new[] { purse, tools, strip }) e.style.visibility = on ? Visibility.Visible : Visibility.Hidden; if (on) startFade = 0; else Intro(); }

        // ---- fenêtres ----
        public VisualElement Modal(Action<VisualElement> fill, Action escape = null, Action enter = null)
        {
            Release(); modal.Clear(); modal.AddToClassList("show"); this.escape = escape; this.enter = enter; card = In(modal, new Slab("card")); card.pickingMode = PickingMode.Position; var inside = Div("card-in", card); fill(inside);
            anims.Play(card, Anims.POP, 0.24f, false, 0, x => Css.Bezier(0.2f, 1.4f, 0.4f, 1, x)); return inside;
        }
        public void CloseModal() { modal.Clear(); modal.RemoveFromClassList("show"); escape = enter = null; card = null; }
        public bool Blocked => modal.ClassListContains("show");
        public void Escape() => escape?.Invoke(); public void Enter() => enter?.Invoke(); public void OnEscape(Action a) => escape = a;
        public void Ask(string title, string text, string verb, Action no, Action yes) => Modal(c => { c.Add(new Txt(title, "title")); c.Add(new Txt(text, "para", true)); var two = Div("two", c); spots["non"] = In(two, new Buy("grey first", "Annuler", null, "", no)); spots["oui"] = In(two, new Buy("", verb, null, "", yes)); }, no, no);
        public void Foreign(Action again) => Modal(c => { c.Add(new Txt("Partie ouverte ailleurs", "title")); c.Add(new Txt("Une autre fenêtre a repris cette usine.", "para", true)); c.Add(new Buy("wide", "Reprendre ici", null, "", again)); });
        public Buy Welcome(Return b, bool poor, Action ok, Action<Buy> triple)
        {
            Buy x = null; Modal(c =>
            {
                c.Add(new Txt("Pendant ton absence", "title")); var sum = Div("sum", c); sum.Add(new Ico(Icons.I["coin"])); sum.Add(new Txt("+" + Num.Coins(b.@base)));
                if (b.triple == null) spots["ok"] = In(c, new Buy("wide ok", "Reprendre", null, "", ok));
                else { var two = Div("two", c); x = In(two, new Buy("gem first" + (poor ? " off" : ""), "Total " + Num.Coins(b.@base * 3), "gem", b.triple.cost.ToString(), () => triple(x))); spots["ok"] = In(two, new Buy("ok", "Reprendre", null, "", ok)); }
            }, ok); return x;
        }
        public sealed class Roll { public VisualElement inside, slot, two; public Paintwork rays; public Txt title, rarity, news; public Tap link; public Buy again, use; public VisualElement line; }
        public Roll CrateCard()
        {
            var r = new Roll(); Modal(c =>
            {
                r.inside = c; var roll = Div("roll", c); r.rays = In(roll, new Paintwork("rays", "rays")); r.slot = Div("slot", roll); r.title = In(c, new Txt(" ", "title")); r.line = Div("rarity", c); r.rarity = In(r.line, new Txt(" ", "b")); r.news = In(r.line, new Txt(" "));
                r.two = Div("two hide", c); r.again = In(r.two, new Buy("gem first", "Encore", "gem", Site.CRATE.cost.ToString())); r.again.On(() => game.Crate(r.again)); r.use = In(r.two, new Buy("", "Équiper")); r.link = In(c, new Tap("link hide")); r.link.Add(new Txt("Fermer")); spots["fermer"] = r.link; spots["equiper"] = r.use; spots["encore"] = r.again;
            }); anims.Play(r.slot, Anims.SHAKE, 0.09f, true); return r;
        }
    }
}
