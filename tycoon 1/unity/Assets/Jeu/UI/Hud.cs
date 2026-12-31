// L'interface : port de js/ui/hud.js. Quatre boutons sur la carte, une feuille qui monte du bas, une fenêtre à la fois.
// Le contenu n'est repris que s'il a changé, et jamais pendant un appui.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using static Usine.Fmt;

namespace Usine
{
    public sealed class Hud
    {
        public readonly Main game;
        public readonly VisualElement root;
        public View page, modal;
        public bool large; public float unit = 1;
        readonly Dictionary<string, Html> zones = new Dictionary<string, Html>();
        readonly Dictionary<string, VisualElement> el = new Dictionary<string, VisualElement>();
        readonly List<Html> frame = new List<Html>();
        ScrollView body; IVisualElementScheduledItem hide;

        public Hud(VisualElement root, Main game) { this.root = root; this.game = game; Build(); Listen(); }

        void Build()
        {
            root.Clear(); zones.Clear(); el.Clear();
            string shell = $"<div class='top'><button class='pill gems' do='shop' tab='joyaux'>{Icon("gem-clair")}<div id='gems'/><i class='dot' id='giftdot'/></button><button class='pill coins' do='shop' tab='pieces'>{Icon("coin")}<div id='coins'/></button></div>"
                + "<button class='ahead' id='next' do='next'/><button class='deal' id='offer' do='offer'/>"
                + $"<button class='round' id='recentre' do='recentre'>{Icon("target")}</button>"
                + "<div class='bottom' id='bar'><button class='tile ticket' do='boost-open'><div class='col' id='boost'/></button><div class='push free'/>"
                + $"<button class='tile cream' do='page' page='carnet'>{Icon("book")}<div class='col' id='goal'/></button>"
                + $"<button class='tile teal2' do='page' page='usine'>{Icon("factory")}<b>Usine</b><i class='dot' id='workdot'/></button>"
                + $"<button class='tile square' do='page' page='reglages'>{Icon("gear")}</button></div>"
                + "<div class='toasts' id='toasts'/>"
                + $"<div class='sheet' id='sheet'><div class='shead' id='shead'><div class='tab' id='tab'/><button class='close' do='close'>{Icon("close")}</button></div><div class='body' id='bodybox'/><div class='foot' id='foot'/></div>"
                + $"<div class='veil' id='veil'><div class='modal' id='modal'><div class='mhead'><div class='mtitle' id='mtitle'/><div id='mside'/><button class='close' id='mclose' do='close-modal'>{Icon("close")}</button></div><div class='body mbody' id='mbody'/><div class='foot' id='mfoot'/></div></div>";
            new Html(root, this).Set(shell);
            foreach (string id in new[] { "gems", "giftdot", "coins", "next", "offer", "recentre", "bar", "boost", "goal", "workdot", "toasts", "sheet", "shead", "tab", "bodybox", "foot", "veil", "modal", "mtitle", "mside", "mclose", "mbody", "mfoot" }) el[id] = root.Q(id);
            body = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, focusable = false };
            body.verticalScroller.focusable = false; body.verticalScroller.slider.focusable = false;
            el["bodybox"].Add(body); el["body"] = body.contentContainer;
            foreach (string id in new[] { "gems", "coins", "next", "offer", "boost", "goal", "tab", "body", "foot", "mtitle", "mside", "mbody", "mfoot" }) zones[id] = new Html(el[id], this);
            el["sheet"].visible = false; Show("veil", false); el["veil"].pickingMode = PickingMode.Position; el["modal"].pickingMode = PickingMode.Position; el["sheet"].pickingMode = PickingMode.Position; el["shead"].pickingMode = PickingMode.Position;
            ListenShell();
        }
        // Texte agrandi : tout est reconstruit avec les autres tailles.
        public void Enlarge(bool on)
        {
            if (on == large && root.ClassListContains("large") == on) return;
            large = on; root.EnableInClassList("large", on);
            var p = page; var m = modal; Build(); page = null; modal = null;
            if (p != null) { Open(p); } if (m != null) Ask(m);
        }

        void Listen()
        {
            // Les flèches déplacent la carte ; seul Tab passe d'un bouton à l'autre.
            root.panel?.visualTree.RegisterCallback<NavigationMoveEvent>(e => { if (e.direction != NavigationMoveEvent.Direction.Next && e.direction != NavigationMoveEvent.Direction.Previous) { e.StopPropagation(); root.panel.focusController.IgnoreEvent(e); } }, TrickleDown.TrickleDown);
        }
        void ListenShell()
        {
            var veil = el["veil"]; veil.RegisterCallback<PointerDownEvent>(e => { if (e.target == veil && modal != null && !Look(modal, true).locked) game.Act("close-modal", null); });
            // Glisser l'en-tête vers le bas ferme la feuille.
            var head = el["shead"]; var sheet = el["sheet"]; float y0 = float.NaN;
            head.RegisterCallback<PointerDownEvent>(e => { if (e.target is Tap) return; y0 = e.position.y; head.CapturePointer(e.pointerId); sheet.style.transitionDuration = new List<TimeValue> { new TimeValue(0) }; });
            head.RegisterCallback<PointerMoveEvent>(e => { if (!float.IsNaN(y0)) sheet.style.translate = new Translate(Mid, Mathf.Max(0, e.position.y - y0)); });
            void End(float y, int id) { if (float.IsNaN(y0)) return; float d = y - y0; y0 = float.NaN; head.ReleasePointer(id); sheet.style.translate = StyleKeyword.Null; sheet.style.transitionDuration = StyleKeyword.Null; if (d > 60 / unit) game.Act("close", null); }
            head.RegisterCallback<PointerUpEvent>(e => End(e.position.y, e.pointerId)); head.RegisterCallback<PointerCancelEvent>(e => End(e.position.y, e.pointerId));
        }
        Length Mid => root.ClassListContains("wide") && !root.ClassListContains("low") ? Length.Percent(-50) : new Length(0);

        public void Press(Node d)
        {
            string what = d.Get("do"); if (what != null) game.Act(what, d);
        }
        public string NameField => (root.Q<TextField>("name"))?.value ?? "";

        void Show(string id, bool on) { var s = el[id].style; var v = on ? DisplayStyle.Flex : DisplayStyle.None; if (s.display.keyword != StyleKeyword.Undefined || s.display.value != v) s.display = v; }
        static string Key(VisualElement v) => v is Tap t && t.data != null ? string.Join("|", t.data.Get("do"), t.data.Get("key"), t.data.Get("index")) : null;
        // Remplace un contenu en gardant le focus du clavier ; le défilement reste où il est.
        void Fill(string id, string html)
        {
            var box = el[id]; var focused = root.panel?.focusController?.focusedElement as VisualElement; string key = focused != null && box.Contains(focused) ? Key(focused) : null;
            if (zones[id].Set(html) && key != null && focused.panel == null) box.Query<Tap>().Where(t => Key(t) == key).First()?.Focus();
        }

        Leaf Look(View v, bool window) => window ? Modals.Of(v, game.session) : Pages.Of(v, game.session, game);

        public void Open(View v)
        {
            bool fresh = page == null || page.name != v.name || page.index != v.index;
            page = v; if (fresh) { zones["body"].Forget(); zones["foot"].Forget(); }
            hide?.Pause(); el["sheet"].visible = true; el["sheet"].AddToClassList("on"); root.AddToClassList("sheeted");
            foreach (var t in el["bar"].Children()) t.pickingMode = PickingMode.Ignore;
            Refresh(true); body.scrollOffset = Vector2.zero;
            if (game.keyboard) el["sheet"].Q<Tap>(null, "close").Focus();
        }
        public void Close()
        {
            if (page == null) return;
            page = null; var s = el["sheet"]; bool inside = root.panel?.focusController?.focusedElement is VisualElement f && s.Contains(f);
            s.RemoveFromClassList("on"); root.RemoveFromClassList("sheeted");
            foreach (var t in el["bar"].Children()) if (t is Tap) t.pickingMode = PickingMode.Position;
            hide = s.schedule.Execute(() => { if (page == null) s.visible = false; }); hide.ExecuteLater(game.settings.reduced ? 0 : 280);
            if (inside) game.map.Focus();
        }
        public void Ask(View v)
        {
            modal = v; zones["mbody"].Forget(); zones["mfoot"].Forget(); Show("veil", true); Refresh(true);
            var m = el["modal"]; m.RemoveFromClassList("in"); m.schedule.Execute(() => m.AddToClassList("in")).ExecuteLater(16);
            if (v.name == "nom") root.schedule.Execute(() => { var f = root.Q<TextField>("name"); f?.Focus(); f?.SelectAll(); }).ExecuteLater(30);
            else if (game.keyboard) (el["mfoot"].Q<Tap>() ?? el["mbody"].Q<Tap>() ?? el["mclose"] as Tap)?.Focus();
        }
        public void Dismiss() { modal = null; Show("veil", false); el["modal"].RemoveFromClassList("in"); }

        // Carte cachée par la feuille, en points : en bas, à droite (fenêtre basse).
        public (double bottom, double right) Covered
        {
            get
            {
                if (page == null) return (0, 0);
                var s = el["sheet"]; if (!(s.layout.height > 0)) return (0, 0);
                return root.ClassListContains("low") ? (0, (root.layout.width - s.layout.x) * unit) : (s.layout.height * unit, 0);
            }
        }

        // Pendant un appui, une fiche ne change pas sous le doigt. On lit le pointeur lui-même : quand un bouton a capté l'appui,
        // le relâchement n'arrive pas jusqu'à la racine, et la fiche restait figée après chaque achat.
        int pressed = -9;
        bool Holding => Time.frameCount - pressed < 4;
        public void Watch() { var p = UnityEngine.InputSystem.Pointer.current; if (p != null && (p.press.isPressed || p.press.wasReleasedThisFrame)) pressed = Time.frameCount; }

        // Les places prises par les boutons et la feuille, en points : rien de ce qui flotte sur la carte ne passe dessous.
        readonly List<Rect> busy = new List<Rect>();
        public List<Rect> Busy
        {
            get
            {
                busy.Clear();
                void Take(VisualElement v) { var r = v.worldBound; if (r.width > 0 && v.resolvedStyle.display != DisplayStyle.None) busy.Add(new Rect(r.position * unit, r.size * unit)); }
                Take(el["gems"].parent); Take(el["coins"].parent); Take(el["next"]); Take(el["offer"]); Take(el["recentre"]);
                if (page != null) Take(el["sheet"]); else foreach (var t in el["bar"].Children()) if (t is Tap) Take(t);
                return busy;
            }
        }

        public void Refresh(bool force = false)
        {
            var g = game.session; var s = g.state; var w = s.wallet;
            Fill("coins", $"<b>{(g.unlimited ? "∞" : Money(s.coins))}</b>"); Fill("gems", $"<b>{Money(w.gems)}</b>");
            Show("giftdot", w.GiftReady);
            double left = g.BoostLeft / 30.0;
            Fill("boost", $"<b>Gains ×2</b><small>{(left > 0 ? Duration(left) : "30 min")}</small>");
            var goal = s.goal < g.site.goals.Length ? g.site.goals[s.goal] : null;
            string Count(double v) => goal.kind == "stars" ? Fmt.Decimal(v / 10) : Money(v);
            Fill("goal", "<b>Carnet</b>" + (goal != null ? $"<small>{Count(Math.Min(goal.count, g.GoalProgress(goal)))}/{Count(goal.count)}</small>" : ""));
            Show("workdot", Anything(g));
            Show("recentre", game.rig.moved && page == null);
            bool offer = w.offer != null && page == null && !g.showcase;
            if (offer) Fill("offer", Icon("film") + $"<b>{(w.offer == "prime" ? "+" + Money(w.offerCash) : "50 clients")}</b>");
            Show("offer", offer);
            var step = page == null ? Pages.Next(g) : null;
            if (step != null) { Fill("next", $"<div class='portrait' style='c:{step.color}'>{Icon(step.icon)}</div><div class='steps'><small>Prochaine étape</small><strong>{step.label}</strong>{Pages.Terms(step)}</div>"); el["next"].EnableInClassList("ready", step.quote != null && step.quote.Available); }
            Show("next", step != null);
            if (Holding && !force) return;
            if (page != null)
            {
                var p = Look(page, false); Fill("tab", Icon(p.icon) + $"<b>{p.title}</b>"); Fill("body", p.html); Fill("foot", p.foot); Show("foot", p.foot != "");
            }
            if (modal != null)
            {
                var m = Look(modal, true); Fill("mtitle", $"<b>{m.title}</b>"); Fill("mside", m.side); Show("mclose", !m.locked);
                if (modal.name != "nom" || force) Fill("mbody", m.html);
                Fill("mfoot", m.foot); Show("mfoot", m.foot != "");
            }
        }
        static bool Anything(FactorySession g)
        {
            if (g.unlimited || g.showcase) return false;
            if (g.state.zones < g.site.zones.Length && g.Offer(Buy.Zone, g.state.zones).Available) return true;
            for (int i = 0; i < g.n; i++) if (g.Offer(Buy.Level, i).Available) return true;
            return false;
        }

        public void Toast(string html, string tone = "")
        {
            var list = el["toasts"]; var box = new VisualElement { pickingMode = PickingMode.Ignore }; new Html(box, this).Set($"<div class='toast {tone}'>{html}</div>");
            var t = box[0]; list.Add(box); while (list.childCount > 2) list.RemoveAt(0);
            t.schedule.Execute(() => t.AddToClassList("in")).ExecuteLater(16);
            t.schedule.Execute(() => t.AddToClassList("out")).ExecuteLater(2600); t.schedule.Execute(() => box.RemoveFromHierarchy()).ExecuteLater(3000);
        }
        // La voiture de la vidéo de démonstration va et vient.
        public void Animate(double time)
        {
            var car = modal != null && modal.name == "video" ? el["mbody"].Q<Icon>(null, "drive") : null; if (car == null) return;
            double q = game.settings.reduced ? .5 : time / 1.6 % 2; if (q > 1) q = 2 - q; q = q * q * (3 - 2 * q);
            car.style.translate = new Translate((float)(q * 120 - 60), 0);
        }
        public void Resize(double w, double h)
        {
            unit = (float)Math.Min(w / 342 * .92, Math.Max(.92, Math.Min(1.3, Math.Min(w / 372, h / 660)))); // sous 342 points de large, tout rétrécit : aucun bouton ne sort de l'écran
            root.EnableInClassList("tiny", unit < .91f); root.EnableInClassList("wide", w >= 720); root.EnableInClassList("low", w >= 720 && h <= 560);
        }
    }
}
