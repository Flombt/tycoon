// Ce qui flotte au-dessus de la carte : cadrans de service, chantiers, gains, humeurs, bulle d'offre. Port de js/view/overlay.js.
// Tout est mesuré en points, comme sur le web ; « s » ramène aux unités du panneau.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Usine
{
    public sealed class Overlay : VisualElement
    {
        const float TAU = Mathf.PI * 2;
        sealed class Gain { public double x, z, age; public string text; public VisualElement box; }
        readonly List<Gain> floats = new List<Gain>(); readonly Stack<VisualElement> idle = new Stack<VisualElement>();
        FactorySession g; World world; CameraRig camera; double t, time; bool reduced, hint; float s = 1; readonly List<Rect> busy = new List<Rect>(); Painter2D c; MeshGenerationContext m;

        public Overlay() { pickingMode = PickingMode.Ignore; AddToClassList("fill"); generateVisualContent += Paint; }
        // Un gain est une étiquette faite une fois ; ensuite seule sa place change, et la carte graphique s'en charge.
        const float Print = 17; const int Copies = 8;
        VisualElement Label_(string text)
        {
            if (idle.Count == 0)
            {
                var fresh = new VisualElement { pickingMode = PickingMode.Ignore, usageHints = UsageHints.DynamicTransform | UsageHints.DynamicColor }; var st = fresh.style; st.position = Position.Absolute; st.left = st.top = 0; st.width = st.height = 0; st.transformOrigin = new TransformOrigin(0, 0);
                for (int q = 0; q <= Copies; q++) { var l = new Label { pickingMode = PickingMode.Ignore }; l.style.position = Position.Absolute; l.style.unityFontDefinition = FontDefinition.FromSDFFont(Fonts.Weight(800)); l.style.fontSize = Print; l.style.color = q < Copies ? Ink : Rgba(0xff, 0xd3, 0x4d); fresh.Add(l); }
                idle.Push(fresh);
            }
            var box = idle.Pop(); var i = Fonts.Weight(800).faceInfo; float k = Print / i.pointSize, w = Fonts.Measure(text, 800, Print), top = -(i.ascentLine - (i.ascentLine + i.descentLine) / 2) * k;
            for (int q = 0; q <= Copies; q++) { var l = (Label)box[q]; float a = q * TAU / Copies, o = q < Copies ? Print * .15f : 0; l.text = text; l.style.left = -w / 2 + Mathf.Cos(a) * o; l.style.top = top + Mathf.Sin(a) * o; }
            Add(box); return box;
        }
        void Drop(Gain f) { if (f.box == null) return; f.box.RemoveFromHierarchy(); idle.Push(f.box); f.box = null; }
        public void AddGain(double x, double z, long coins) { floats.Add(new Gain { x = x, z = z, text = "+" + Fmt.Money(coins) }); if (floats.Count > 14) { Drop(floats[0]); floats.RemoveAt(0); } }
        public void Clear_() { foreach (var f in floats) Drop(f); floats.Clear(); }
        void Move()
        {
            float k = (float)camera.Scale, size = Mathf.Max(11, Mathf.Min(17, k * .62f)), big = size * s / Print;
            foreach (var f in floats)
            {
                f.box ??= Label_(f.text);
                var p = camera.Project(f.x, 2 + (reduced ? 0 : f.age * 1.7), f.z); var st = f.box.style;
                st.translate = new Translate(p.x * s, p.y * s); st.scale = new Scale(new Vector2(big, big)); st.opacity = Mathf.Clamp01((float)Math.Min((1.5 - f.age) * 2.5, f.age * 9));
            }
        }

        public void Show(FactorySession g, World world, CameraRig camera, double t, double dt, double time, float unit, List<Rect> busy, bool reduced, bool hint)
        {
            this.busy.Clear(); this.busy.AddRange(busy);
            this.g = g; this.world = world; this.camera = camera; this.t = t; this.time = time; this.reduced = reduced; this.hint = hint; s = 1 / unit;
            foreach (var f in floats) f.age += dt * (reduced ? 1.6 : 1);
            for (int i = floats.Count - 1; i >= 0; i--) if (floats[i].age > 1.5) { Drop(floats[i]); floats.RemoveAt(i); }
            Move(); MarkDirtyRepaint();
        }

        public readonly List<(Rect box, bool shop)> dials = new List<(Rect, bool)>();      // lu par l'épreuve
        static Color Rgba(int r, int gr, int b, float a = 1) => new Color(r / 255f, gr / 255f, b / 255f, a);
        static readonly Color Ink = Rgba(0x17, 0x35, 0x4a), Cream = Rgba(255, 249, 236), Shadow = Rgba(19, 45, 65, .44f), Soft = Rgba(19, 45, 65, .3f), Rim = Rgba(255, 251, 232), Deep = Rgba(16, 54, 71), Gold = Rgba(255, 194, 61), Hub = Rgba(252, 251, 237);

        void Disc(float x, float y, float r, Color f) { c.fillColor = f; c.BeginPath(); c.Arc(new Vector2(x, y) * s, r * s, 0, 360); c.Fill(); }
        void Dial(float x, float y, float r, double part)
        {
            float k = r / 9.35f; Disc(x, y + 1.1f * k, 9.35f * k, Shadow); Disc(x, y, 9.1f * k, Rim); Disc(x, y, 8.05f * k, Deep);
            float a = 360 * Mathf.Clamp01((float)part);
            if (a > .5f) { c.fillColor = Gold; c.BeginPath(); c.MoveTo(new Vector2(x, y) * s); c.Arc(new Vector2(x, y) * s, 6.35f * k * s, -90, a - 90); c.ClosePath(); c.Fill(); }
            Disc(x, y, 1.35f * k, Hub);
        }
        void Box(float x, float y, float w, float h, Color f) { c.fillColor = f; c.BeginPath(); Decor.Round(c, new Rect(x * s, y * s, w * s, h * s), h * s / 2); c.Fill(); }
        // Texte centré sur (x, y), comme textAlign center et textBaseline middle.
        void Write(string text, float x, float y, float size, Color ink, float outline = 0, Color edge = default)
        {
            var font = Fonts.Weight(800); var i = font.faceInfo; float k = size / i.pointSize, w = Fonts.Measure(text, 800, size), top = y - (i.ascentLine - (i.ascentLine + i.descentLine) / 2) * k;
            float d = size * s * scaledPixelsPerPoint;                    // DrawText divise la taille (pas la position) par les pixels par point du panneau
            for (int q = 0; outline > 0 && q < 12; q++) { float a = q * TAU / 12; m.DrawText(text, new Vector2(x - w / 2 + Mathf.Cos(a) * outline, top + Mathf.Sin(a) * outline) * s, d, edge, font); }
            m.DrawText(text, new Vector2(x - w / 2, top) * s, d, ink, font);
        }
        void Pill(float x, float y, string text, float size, Color back, Color ink, bool icon = false)
        {
            float w = Fonts.Measure(text, 800, size) + size * (icon ? 2.5f : 1.3f), h = size * 1.75f;
            Box(x - w / 2, y - h / 2 + 2.5f, w, h, Soft); Box(x - w / 2, y - h / 2, w, h, back);
            if (icon) { float cx = x - w / 2 + size * 1.05f, r = size * .58f; Disc(cx, y, r, Rgba(0xe7, 0x9a, 0x12)); Disc(cx, y, r * .9f, Rgba(0xff, 0xc2, 0x33)); Disc(cx, y, r * .58f, Rgba(0xff, 0xe0, 0x8a)); }
            Write(text, x + (icon ? size * .6f : 0), y + size * .05f, size, ink);
        }
        void Arc(float x, float y, float r, float a, float b) { c.BeginPath(); c.Arc(new Vector2(x, y) * s, r * s, a * Mathf.Rad2Deg, b * Mathf.Rad2Deg); c.Stroke(); }
        void Face(float x, float y, float r, bool sad)
        {
            Disc(x, y, r, sad ? Rgba(0xff, 0x6b, 0x57) : Rgba(0x3f, 0xcf, 0x8e)); c.strokeColor = Color.white; c.lineWidth = r * .16f * s; Arc(x, y, r, 0, TAU);
            for (int k = -1; k <= 1; k += 2) Disc(x + k * r * .34f, y - r * .16f, r * .13f, Ink);
            c.strokeColor = Ink; c.lineWidth = r * .15f * s;
            if (sad) Arc(x, y + r * .62f, r * .36f, Mathf.PI * 1.15f, Mathf.PI * 1.85f); else Arc(x, y + r * .08f, r * .42f, .25f, Mathf.PI - .25f);
        }

        // Rien de ce qui flotte ne passe sous un bouton, sous la barre du haut ni sur un autre repère.
        bool Free(float x, float y, float w, float h)
        {
            float a = x - w / 2 - 2, b = y - h / 2 - 2, e = x + w / 2 + 2, d = y + h / 2 + 2; if (a <= 0 || b <= 0 || e >= camera.width || d >= camera.height) return false;
            foreach (var r in busy) if (a < r.xMax && e > r.xMin && b < r.yMax && d > r.yMin) return false;
            return true;
        }
        void Take(float x, float y, float w, float h) => busy.Add(new Rect(x - w / 2, y - h / 2, w, h));
        static Vector2[] around;
        // La place libre la plus proche, à « reach » points au plus, ou rien.
        Vector2? Near(float x, float y, float w, float h, float reach = 60)
        {
            if (around == null)
            {
                var l = new List<Vector2>(); for (int i = -10; i <= 10; i++) for (int j = -10; j <= 10; j++) l.Add(new Vector2(i * 6, j * 6));
                l.Sort((p, q) => p.sqrMagnitude != q.sqrMagnitude ? p.sqrMagnitude.CompareTo(q.sqrMagnitude) : p.y != q.y ? p.y.CompareTo(q.y) : p.x.CompareTo(q.x)); around = l.ToArray();
            }
            foreach (var o in around) { if (o.magnitude > reach) break; if (Free(x + o.x, y + o.y, w, h)) { Take(x + o.x, y + o.y, w, h); return new Vector2(x + o.x, y + o.y); } }
            return null;
        }
        static float Wide(string text, float size, bool icon = false) => Fonts.Measure(text, 800, size) + size * (icon ? 2.5f : 1.3f);

        void Paint(MeshGenerationContext context)
        {
            if (g == null) return;
            long begun = System.Diagnostics.Stopwatch.GetTimestamp(); m = context; c = context.painter2D; float k = (float)camera.Scale, W = (float)camera.width, H = (float)camera.height; var site = g.site;
            bool Seen(Vector2 p) => p.x > -40 && p.y > -40 && p.x < W + 40 && p.y < H + 40;
            dials.Clear();
            // Premier geste : montrer où toucher, et ce qu'on y gagne. Placé d'abord, il garde sa place.
            if (hint)
            {
                var top = world.Crest(g, 0); var p = camera.Project(top.x, top.y - .5, top.z); float b = reduced ? 0 : Mathf.Abs(Mathf.Sin((float)time * 3)) * 9;
                if (Free(p.x, p.y - 28, 34, 58))
                {
                    Take(p.x, p.y - 28, 34, 58);
                    c.fillColor = Rgba(0xff, 0xbe, 0x2e); c.strokeColor = Color.white; c.lineWidth = 3 * s; c.lineJoin = LineJoin.Round; c.BeginPath();
                    var way = new[] { (0, -4), (-14, -24), (-6, -24), (-6, -42), (6, -42), (6, -24), (14, -24) };
                    for (int q = 0; q < way.Length; q++) { var v = new Vector2(p.x + way[q].Item1, p.y + way[q].Item2 - b) * s; if (q == 0) c.MoveTo(v); else c.LineTo(v); }
                    c.ClosePath(); c.Stroke(); c.Fill();
                    var st = g.state.facilities[0]; var q0 = g.Offer(Buy.Level, 0);
                    if (q0.Available)
                    {
                        string gain = $"Châssis {Fmt.Decimal(g.Now(0).perMinute)} → {Fmt.Decimal(g.Look(0, st.level + 1, st.speed, st.fare).perMinute)} /min";
                        if (Near(p.x, p.y - 87, Wide(gain, 14), 54) is Vector2 q) { Pill(q.x, q.y - 14, gain, 14, Cream, Ink); Pill(q.x, q.y + 13, Fmt.Money(q0.cost), 13, Rgba(0xff, 0xd3, 0x4d), Rgba(0x5b, 0x3a, 0), true); }
                        else if (Near(p.x, p.y - 73, Wide(Fmt.Money(q0.cost), 13) + 20, 24) is Vector2 only) Pill(only.x, only.y, Fmt.Money(q0.cost), 13, Rgba(0xff, 0xd3, 0x4d), Rgba(0x5b, 0x3a, 0), true);
                    }
                }
            }
            // Chantiers : le cadran et, dessous, le temps qui reste ou ce qu'on attend encore.
            void Works(CameraRig.V3 at, bool over, double part, double left, string word)
            {
                var p = camera.Project(at.x, at.y, at.z); if (!Seen(p)) return;
                float r = Mathf.Max(13, Mathf.Min(20, k * .8f)), size = Mathf.Max(10, r * .72f); string text = left > 0 ? Fmt.Duration(left) : word; float w = Mathf.Max(2 * r, Wide(text, size)), h = r * 2.75f + size * .9f;
                if (Near(p.x, over ? p.y - h / 2 - 3 : p.y - r + h / 2, w, h) is Vector2 q) { Dial(q.x, q.y - h / 2 + r, r, part); if (text != "") Pill(q.x, q.y - h / 2 + r * 2.75f, text, size, Cream, Ink); }
            }
            for (int i = 0; i < site.facilities.Length; i++)
                if (g.Building(i)) Works(world.Crest(g, i), g.Level(i) > 0 && site.facilities[i].role != "batch", g.BuildProgress(i), (g.state.facilities[i].finishAt - g.Tick) / (double)FactorySession.Hz, g.WaitingFor(i));
            if (g.state.parkingAt != 0) Works(new CameraRig.V3(3 + Math.Min(20, g.StallCount) * 1.95, 5.6, -12), false, g.ParkingProgress, (g.state.parkingAt - g.Tick) / (double)FactorySession.Hz, "");

            if (world.offer is World.Stop o)
            {
                bool prime = o.kind == "prime"; string text = prime ? "+" + Fmt.Money(g.state.wallet.offerCash) : "50 clients"; var p = camera.Project(o.x, 4.4, o.z);
                if (Seen(p) && Near(p.x, p.y, Wide(text, 14, prime), 31) is Vector2 q) Pill(q.x, q.y + (reduced ? 0 : Mathf.Sin((float)(time % (TAU * 100)) * 3) * 3), text, 14, prime ? Rgba(0xff, 0xd3, 0x4d) : Cream, prime ? Rgba(0x5b, 0x3a, 0) : Ink, prime);
            }
            // Ce qui se construit ensuite : le prix flotte au-dessus du panneau de la parcelle, la condition au-dessus de celui du terrain.
            if (k > 7 && !g.showcase)
            {
                float body = Mathf.Max(11, Mathf.Min(15, k * .62f));
                void Tag(double x, double y, double z, Quote q, string wait)
                {
                    var p = camera.Project(x, y, z); if (!Seen(p)) return; bool ready = q.Available, price = ready || q.reason == "Solde insuffisant"; string text = price ? Fmt.Money(q.cost) : wait; float h = body * 1.75f;
                    if (Near(p.x, p.y - h / 2 - 4, Wide(text, body, price), h, 36) is Vector2 at) Pill(at.x, at.y, text, body, ready ? Rgba(0xff, 0xd3, 0x4d) : Cream, ready ? Rgba(0x5b, 0x3a, 0) : Ink, price);
                }
                if (world.NextLot(g) is (int, P2) lot) Tag(lot.Item2.x, 2.45, lot.Item2.z, g.Offer(Buy.Level, lot.Item1), "Plus tard");
                if (world.NextBoard(g) is P2 b) Tag(b.x, 2.95, b.z, g.Offer(Buy.Zone, g.state.zones), $"{g.OpenCount}/{site.zones[g.state.zones].needOpen} bâtiments");
            }
            // Cadrans : au-dessus des guichets, à côté des postes (au-dessus, ils mordaient sur l'enseigne), seulement quand on est assez près pour qu'ils servent.
            if (k > 8.6f)
            {
                float r = Mathf.Max(6, Mathf.Min(11, k * .42f));
                for (int i = 0; i < site.facilities.Length; i++)
                {
                    var f = site.facilities[i]; var st = g.state.facilities[i]; if (st.level == 0) continue;
                    if (f.role == "batch") { if (st.runUntil != 0) { var p = camera.Project(-62, 4.4, 15); if (Free(p.x, p.y, r * 3.4f, r * 3.4f)) { Take(p.x, p.y, r * 3.4f, r * 3.4f); Dial(p.x, p.y, r * 1.7f, (g.Tick + t - st.runFrom) / (st.runUntil - st.runFrom)); } } continue; }
                    bool shop = f.role == "showroom";
                    for (int q = 0; q < g.Slots(i); q++)
                    {
                        long since, until;
                        if (shop) { var v = q < g.desks.Length ? g.desks[q] : null; if (v == null || v.phase != ClientPhase.Desk) continue; since = v.since; until = v.until; }
                        else { var v = g.taken[i][q]; if (v == null || v.phase != CarPhase.Work) continue; since = v.since; until = v.until; }
                        if (g.Tick >= until) continue;
                        var p = shop ? camera.Project(g.layout.Desk(q).x - .1, 1.5, -13.75) : camera.Project(f.x - f.dir * 3.05, .9, f.z + q * site.bay + .9); if (shop) p.y -= r + 1;
                        if (Free(p.x, p.y, 2 * r, 2 * r)) { Take(p.x, p.y, 2 * r, 2 * r); dials.Add((new Rect(p.x - r, p.y - r, 2 * r, 2 * r), shop)); Dial(p.x, p.y, r, (g.Tick + t - since) / Math.Max(1, until - since)); }
                    }
                }
                foreach (var v in g.state.clients)
                {
                    if (v.phase != ClientPhase.Home && v.phase != ClientPhase.Wait) continue; var q = g.PlaceClient(v, t); if (!q.ok) continue;
                    var p = camera.Project(q.x, 1.5, q.z); float e = Mathf.Max(5, Mathf.Min(9, k * .3f)); if (Free(p.x, p.y - e, 2 * e, 2 * e)) Face(p.x, p.y - e, e, v.sad);
                }
            }
            Main.Spent(3, begun);
        }
    }
}
