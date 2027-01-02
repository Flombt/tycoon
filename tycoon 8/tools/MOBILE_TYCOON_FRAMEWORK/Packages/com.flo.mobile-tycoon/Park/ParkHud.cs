using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon.Park
{
    public sealed class ServiceDial : VisualElement
    {
        public const float Diameter = 20;
        static readonly Vector2 Center = new Vector2(10,9.5f);
        const float OpaqueRadius = 9.1f;
#if UNITY_EDITOR || PARK_REVIEW
        internal int Counter;
        internal bool CoversMark(Vector2 panelPoint) =>
            (this.WorldToLocal(panelPoint) - Center).sqrMagnitude <= OpaqueRadius * OpaqueRadius;
#endif
        public int Fraction { get; private set; }=-1;
        internal int Facility = -1;
        internal float SilhouetteTop;
        internal Rect Footprint;
        public ServiceDial()
        {
            name = "temps-restant";
            pickingMode=PickingMode.Ignore;
            style.position=Position.Absolute;
            style.display=DisplayStyle.None;
            style.left=style.top=0;
            style.width=style.height=Diameter;
            generateVisualContent+=Render;
        }
        public void Set(float fraction)
        {
            int next=Mathf.Clamp(Mathf.RoundToInt(fraction*100),0,100);
            if(next==Fraction)return;
            Fraction=next;
            MarkDirtyRepaint();
        }
        void Render(MeshGenerationContext ctx)
        {
            var p=ctx.painter2D;
            var center=Center;
            void Disc(Vector2 point,float size,Color32 color)
            {
                p.BeginPath(); p.Arc(point,size,0,360); p.ClosePath();
                p.fillColor=color; p.Fill();
            }
            Disc(new Vector2(10,10.45f),9.35f,new Color32(19,45,65,112));
            Disc(center,OpaqueRadius,new Color32(255,251,232,255));
            Disc(center,8.05f,new Color32(16,54,71,255));
            if(Fraction>0)
            {
                p.BeginPath();
                p.MoveTo(center);
                p.LineTo(new Vector2(10,3.15f));
                p.Arc(center,6.35f,-90,-90+3.6f*Fraction);
                p.ClosePath();
                p.fillColor=(Color)new Color32(255,194,61,255); p.Fill();
            }
            Disc(center,1.35f,new Color32(252,251,237,255));
        }
    }

    // Wallet at the top right, commands at the bottom, one blue sheet that slides up.
    // Placement, art and thresholds come from the validated ski and via ferrata games.
    public sealed partial class ParkHud
    {
        internal enum Page { None, Facility, Parking, Zone, Places, Journal, Season, Bonus, Settings, Reset, Name }

        readonly ParkGame host;
        readonly VisualElement root, screen, baseLayer, backdrop, top, dock, notices;
        readonly VisualElement gems, mapOffer;
        readonly Label amount, message;
        readonly HudIcon infinity;
        readonly HudControl wallet, home, bonusButton, hint;
        readonly Label hintGain;
        int hintIndex = -1;
        double guideAt, nextGuideCheck;
        readonly List<HudControl> controls = new List<HudControl>();
        readonly int fixedControls;
        readonly VisualElement follow;
        readonly Label followState;
        Label bonusTime;
        Page page, origin;
        VisualElement sheet, handle, body, hero;
        ScrollView scroll;
        Action draw;
        Label title, caption;
        double opened, nextDraw, hideAt, receiptAt = -10;
        bool closing, pointerCancelled, largeText;
        int dragPointer = -1, releasedFrame = -1, selection, lastBonus = -2;
        Vector2 dragOrigin;
        Rect lastSafe;
        float lastWidth, lastHeight, safeBottom, logicalScale = 1, keyboardHeight, sheetInset;

        static double now => Time.unscaledTimeAsDouble;
        ParkSession Sim => host.Session;
        ParkSpec Site => host.Session.Site;
        public bool IsOpen => page != Page.None;
        internal Tycoon.Commerce.TradePanel Market { get; }
        public bool FreeMap => !IsOpen && !closing && !host.Following;
        internal Page Current => page;
        internal int Selection => selection;
        internal VisualElement Screen_ => screen;
        internal IReadOnlyList<HudControl> Controls => controls;
        internal VisualElement Sheet => closing ? null : sheet;
#if UNITY_EDITOR || PARK_REVIEW
        internal bool Sliding => closing;
#endif

        public ParkHud(VisualElement root, StyleSheet style, ParkGame host)
        {
            this.host = host;
            this.root = root;
            root.Clear();
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1;
            root.styleSheets.Add(style);
            screen = Box(root, "valley");
            screen.AddToClassList("forfait");
            screen.name = "safe-area";
            baseLayer = Box(screen, "base-layer");
            backdrop = Box(screen, "backdrop");
            top = Box(screen, "top");
            backdrop.pickingMode = PickingMode.Position;

            dock = Box(baseLayer, "dock");
            Box(dock, "grow");
            var navigation = Box(dock, "nav-group");
            Box(navigation, "sign-post");
            Dock(navigation, "journal", "Carnet", HudSymbol.Book, HudDockArt.Kind.Journal, false, () => ShowList(true));
            Dock(navigation, "facilities", "Parc", HudSymbol.Tracks, HudDockArt.Kind.Trails, true, OpenPlaces);
            var settings = Button(dock, "reglages", "square", "Réglages", ShowSettings);
            Icon(settings.Face, HudSymbol.Settings, 24);
            home = Button(baseLayer, "recentrer", "square", "Recentrer le parc", host.Recenter);
            home.AddToClassList("home");
            Icon(home.Face, HudSymbol.Locate, 26);
            bonusButton = Button(baseLayer, "bonus", "bonus-toggle", "Doubler les recettes", ShowBonus);
            bonusButton.Face.generateVisualContent += ctx => HudDockArt.Draw(ctx, bonusButton.Face, HudLayout.Forfait, HudDockArt.Kind.Bonus, lastBonus > 0);
            bonusButton.Ornaments.Add(() => new Rect(HudDockArt.Stub - 1, 0, 2, bonusButton.Face.layout.height));
            var stub = Box(bonusButton.Face, "bonus-stub");
            stub.style.width = HudDockArt.Stub;
            Icon(stub, HudSymbol.Bonus, 28);
            var labels = Box(bonusButton.Face, "bonus-labels");
            Text(labels, "Gains ×2", "bonus-heading");
            bonusTime = Text(labels, "", "bonus-clock");

            guideAt = now + 9;
            hint = Button(baseLayer, "guide", "guichet-guide", "Voir l’agrandissement", () =>
            {
                if (hintIndex >= 0 && !Sim.State.hintSeen && Sim.Quote(Upgrade.Level, hintIndex).Available)
                    host.Select(hintIndex);
            });
            hintGain = Text(hint.Face, "", "hint-label");
            Icon(hint.Face, HudSymbol.Hand, 21, true).style.rotate = new Rotate(new Angle(90, AngleUnit.Degree));
            Visible(hint, false);

            follow = Box(baseLayer, "follow");
            follow.Add(new HudPortrait(HudSymbol.Ticket, 1, true));
            followState = Text(follow, "", "follow-state");
            var leave = Button(follow, "retour", "back", "Quitter le suivi", host.StopFollow);
            Icon(leave.Face, HudSymbol.Back, 19);
            Text(leave.Face, "Retour", "small-strong");
            Visible(follow, false);

            backdrop.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.target != backdrop || !e.isPrimary || e.button != 0) return;
                BeginDrag(backdrop, e);
            });
            backdrop.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId != dragPointer || !backdrop.HasPointerCapture(dragPointer)) return;
                if (((Vector2)e.position - dragOrigin).sqrMagnitude > 64) pointerCancelled = true;
            });
            backdrop.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.pointerId != dragPointer || !backdrop.HasPointerCapture(dragPointer)) return;
                bool tap = !pointerCancelled && ((Vector2)e.position - dragOrigin).sqrMagnitude <= 64;
                EndDrag();
                if (tap && IsOpen) Back();
            });
            backdrop.RegisterCallback<PointerCancelEvent>(_ => EndDrag());
            Visible(backdrop, false);

            Box(top, "grow");
            wallet = Button(top, "piece", "wallet", "Changer de profil", () => host.SwitchProfile());
            Icon(wallet.Face, HudSymbol.Coin, 27);
            infinity = Icon(wallet.Face, HudSymbol.Infinity, 26);
            amount = Text(wallet.Face, "", "balance");
            notices = Box(screen, "notices");
            message = Text(notices, "", "notice");
            Visible(notices, false);
            root.RegisterCallback<PointerDownEvent>(e =>
            {
                screen.RemoveFromClassList("keyboard");
                if (!e.isPrimary) CancelInput();
            }, TrickleDown.TrickleDown);
            root.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Tab) screen.AddToClassList("keyboard"); }, TrickleDown.TrickleDown);
            var park = Sim.Site;
            Market = new Tycoon.Commerce.TradePanel(screen,top,wallet,()=>host.Session,()=>host.Save(false),Money,Notify,CancelInput,
                new Tycoon.Commerce.ThemeEvent(park.eventName,park.eventReason,park.eventIcon));
            gems = top.Q("boutique");
            mapOffer = screen.Q("escale");
            fixedControls = controls.Count;
            LargeText = host.Preferences.largeText;
            UpdateMargins();
        }

        // ------------------------------------------------------------ small parts
        static VisualElement Box(VisualElement parent, string css)
        {
            var v = new VisualElement { pickingMode = PickingMode.Ignore };
            v.AddToClassList(css);
            parent.Add(v);
            return v;
        }

        static HudIcon Icon(VisualElement parent, HudSymbol symbol, float size, bool light = false)
        {
            var icon = new HudIcon(symbol, size, light);
            parent.Add(icon);
            return icon;
        }

        static Label Text(VisualElement parent, string value, string css)
        {
            var label = new Label(value) { pickingMode = PickingMode.Ignore, enableRichText = false };
            label.AddToClassList("copy");
            label.AddToClassList(css);
            parent.Add(label);
            return label;
        }

        HudControl Button(VisualElement parent, string id, string appearance, string tip, Action action, Func<bool> begin = null, Action<bool> end = null)
        {
            var b = new HudControl(id, appearance, action, begin, end) { tooltip = tip };
            b.RegisterCallback<PointerUpEvent>(ReleaseButton, TrickleDown.TrickleDown);
            b.RegisterCallback<PointerMoveEvent>(TrackScroll, TrickleDown.TrickleDown);
            controls.Add(b);
            parent.Add(b);
            return b;
        }

        void Dock(VisualElement parent, string id, string label, HudSymbol symbol, HudDockArt.Kind kind, bool light, Action action)
        {
            var b = Button(parent, id, "menu", label, action);
            if (light) b.AddToClassList("trails-menu");
            b.Face.generateVisualContent += ctx => HudDockArt.Draw(ctx, b.Face, HudLayout.Forfait, kind);
            Icon(b.Face, symbol, 21, light).AddToClassList("nav-symbol");
            Text(b.Face, label, "menu-text");
        }

        HudControl Action(string id, string label, Action action, bool secondary = false, VisualElement parent = null)
        {
            var b = Button(parent ?? body, id, secondary ? "secondary" : "buy", label, action);
            Text(b.Face, label, "action-copy");
            return b;
        }

        static void Visible(VisualElement v, bool visible)
        {
            var mode = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (v.style.display.keyword != StyleKeyword.Undefined || v.style.display.value != mode) v.style.display = mode;
        }

        internal static string Money(long n) => HudText.Wallet(n);

        // ------------------------------------------------------------ life
        public bool LargeText
        {
            get => largeText;
            set
            {
                largeText = value;
                CancelInput();
                screen.EnableInClassList("large-type", value);
                ResizeSheet();
                nextDraw = 0;
            }
        }

        public void Notify(string text)
        {
            message.text = text;
            hideAt = now + 2.4;
            Visible(notices, true);
        }

        public void Sold() => receiptAt = now;
        public void Changed() => nextDraw = 0;

        public void NewSession()
        {
            CancelInput();
            Close(true);
            guideAt = now + 9;
            hintIndex = -1;
            Visible(hint, false);
            nextDraw = 0;
            lastBonus = -2;
        }

        // Les jauges visuelles suivent les positions du lecteur et le temps de simulation.
        readonly List<ServiceDial> timers = new List<ServiceDial>();
        struct OccupiedRide
        {
            public Visitor first;
            public float top;
        }
        OccupiedRide[] rides = Array.Empty<OccupiedRide>();

        bool Reserved(Rect area)
        {
            // The empty spacers of the balance and navigation rows remain usable.
            area = Rect.MinMaxRect(area.xMin - 2, area.yMin - 2, area.xMax + 2, area.yMax + 2);
            bool Hit(VisualElement v) => v != null && v.style.display.value != DisplayStyle.None && area.Overlaps(v.worldBound);
            return Hit(wallet) || Hit(gems) || Hit(mapOffer) || Hit(home) || Hit(bonusButton) || Hit(hint)
                || (notices.style.display.value != DisplayStyle.None && Hit(message)) || Hit(dock);
        }

#if UNITY_EDITOR || PARK_REVIEW
        internal IEnumerable<ServiceDial> ReviewCounterDials(int facility)
        {
            foreach (var dial in timers)
                if (dial.Counter == facility && dial.panel != null && dial.visible &&
                    dial.resolvedStyle.display != DisplayStyle.None && dial.resolvedStyle.opacity > 0 &&
                    dial.worldBound.width > 0 && dial.worldBound.height > 0) yield return dial;
        }

        // Read the real, laid-out element after a panel update, including UI scaling.
        internal bool TryCycleDial(int facility, out Rect bounds, out float fraction, out float silhouetteTop, out bool obstructed)
        {
            bounds = default;
            fraction = silhouetteTop = 0;
            obstructed = false;
            foreach (var dial in timers)
            {
                if (dial.Facility != facility || dial.resolvedStyle.display == DisplayStyle.None || !dial.visible) continue;
                bounds = dial.worldBound;
                fraction = dial.Fraction * .01f;
                silhouetteTop = dial.SilhouetteTop;
                obstructed = Reserved(bounds);
                foreach (var other in timers)
                    if (other != dial && other.resolvedStyle.display != DisplayStyle.None &&
                        (other.Facility == facility || bounds.Overlaps(other.worldBound))) obstructed = true;
                return true;
            }
            return false;
        }
#endif

        // The workshop checks a 20-unit dial across a 360-unit panel out to
        // 58 m. Stay in that envelope at every zoom, including the scale inset.
        internal static float CounterLift(float rise, float unitsPerMetre, float scale)
        {
            const float size = ServiceDial.Diameter;
            float inset = (1 - scale) * size * .5f;
            float room = size * (58f / 360f) * unitsPerMetre - (size - inset);
            return Mathf.Clamp(rise * unitsPerMetre - inset, 0, Mathf.Max(0, room));
        }

        bool DialFits(Rect footprint, int shown)
        {
            if (Reserved(footprint)) return false;
            for (int j = 0; j < shown; j++)
                if (footprint.Overlaps(timers[j].Footprint)) return false;
            return true;
        }

        void RefreshTimers(Camera lens)
        {
            int shown = 0;
            if (FreeMap && !Market.Blocking && root.panel != null && host.View.Width < 58)
            {
                if (rides.Length != Site.facilities.Length) rides = new OccupiedRide[Site.facilities.Length];
                Array.Clear(rides, 0, rides.Length);
                var visitors = Sim.Visitors;
                var up = lens.transform.up;
                var right = lens.transform.right;
                float unitsPerMetre = root.layout.width / host.View.Width;
                var origin = baseLayer.worldBound.position;
                // Open rides may have passengers standing higher than the platform.
                for (int i = 0; i < visitors.Count; i++)
                {
                    var v = visitors[i];
                    if (v.phase != Phase.Ride || v.goal < 0 || v.until <= Sim.Tick || !Sim.IsCyclicRide(v.goal)) continue;
                    ref var ride = ref rides[v.goal];
                    if (ride.first == null) { ride.first = v; ride.top = float.NegativeInfinity; }
                    if (host.World.Crowd.Position(v.id, out var feet))
                        ride.top = Mathf.Max(ride.top, Vector3.Dot(up, feet + Vector3.up * 1.72f));
                }
                for (int i = 0; i < visitors.Count; i++)
                {
                    var v = visitors[i];
                    if (v.phase != Phase.Ride || v.goal < 0 || v.until <= Sim.Tick) continue;
                    Vector3 at;
                    bool cycle = Sim.IsCyclicRide(v.goal);
                    if (cycle)
                    {
                        var ride = rides[v.goal];
                        if (ride.first != v) continue;
                        at = host.World.CycleAnchor(v.goal, up, ride.top);
                    }
                    else
                    {
                        var places = Site.facilities[v.goal].levels[v.level - 1].places;
                        if (places == null || v.slot < 0 || v.slot >= places.Length || places[v.slot].mode != "guichet" ||
                            !host.World.Crowd.Position(v.id, out at)) continue;
                        at += Vector3.up * 1.66f;
                    }
                    if (lens.WorldToViewportPoint(at).z <= 0) continue;
                    var point = Point(lens, at);
                    const float size = ServiceDial.Diameter;
                    float x = point.x - size * .5f, y = point.y - size - (cycle ? 3f : 0f);
                    if (!(x >= 0 && x + size <= baseLayer.layout.width && y + size <= baseLayer.layout.height)) continue;
                    // Preserve the link to the customer even when projected counters overlap.
                    float scale = Mathf.Clamp(28f / host.View.Width, .62f, 1f);
                    var footprint = new Rect(origin.x + x, origin.y + y, size * scale, size * scale);
                    footprint.position += Vector2.one * (size * (1 - scale) * .5f);
                    // Keep the customer's X and the actual payment time. If the
                    // raised position meets the HUD, try the original one.
                    float lift = cycle ? 0 : CounterLift(host.World.Crowd.CounterClearance(v.goal, at, right, up,
                        Mathf.Min(1, size * scale * .5f / unitsPerMetre + .18f)), unitsPerMetre, scale);
                    var raised = footprint;
                    raised.y -= lift;
                    if (lift > 0 && y >= lift && DialFits(raised, shown))
                    {
                        y -= lift;
                        footprint = raised;
                    }
                    else if (!DialFits(footprint, shown)) continue;
                    var dial = shown == timers.Count ? CreateTimer() : timers[shown];
                    shown++;
                    dial.Facility = cycle ? v.goal : -1;
#if UNITY_EDITOR || PARK_REVIEW
                    dial.Counter = cycle ? -1 : v.goal;
#endif
                    dial.SilhouetteTop = origin.y + point.y;
                    dial.Footprint = footprint;
                    dial.style.scale = new Scale(new Vector3(scale, scale, 1));
                    dial.style.opacity = Mathf.InverseLerp(58, 46, host.View.Width);
                    dial.style.left = x;
                    dial.style.top = y;
                    dial.Set((float)(Sim.Tick - v.since) / Math.Max(1L, v.until - v.since));
                    Visible(dial, true);
                }
            }
            for (int i = shown; i < timers.Count; i++) Visible(timers[i], false);
        }

        ServiceDial CreateTimer()
        {
            var dial = new ServiceDial();
            baseLayer.Insert(0, dial);
            timers.Add(dial);
            return dial;
        }

        // Recommend a visible increase in capacity. The player still chooses
        // whether to buy after seeing the normal quote on the facility sheet.
        internal static ParkOffer? FirstExpansion(ParkSession park)
        {
            if (park.State.hintSeen) return null;
            ParkOffer? best = null;
            int priority = -1;
            for (int i = 0; i < park.Site.facilities.Length; i++)
            {
                var f = park.Site.facilities[i];
                int level = park.State.facilities[i].level;
                if (level < 1 || level >= f.levels.Length || f.levels[level].slots <= f.levels[level - 1].slots) continue;
                int rank = f.role == "activity" ? 2 : f.role != "entrance" && f.fare > 0 ? 1 : 0;
                if (rank < priority) continue;
                var offer = park.Quote(Upgrade.Level, i);
                if (!offer.Available || (rank == priority && best.HasValue && offer.Cost >= best.Value.Cost)) continue;
                best = offer;
                priority = rank;
            }
            return best;
        }

        bool PlaceGuide(Camera lens)
        {
            if (now < guideAt || IsOpen || closing || host.Following || host.Away || host.Maximum || Market.Blocking || Sim.State.hintSeen)
                return false;
            if (now >= nextGuideCheck && !hint.HasInput)
            {
                nextGuideCheck = now + .25;
                var choice = FirstExpansion(Sim);
                hintIndex = choice?.Index ?? -1;
                if (choice.HasValue)
                {
                    var f = Site.facilities[hintIndex];
                    int level = choice.Value.Level;
                    int extra = f.levels[level].slots - f.levels[level - 1].slots;
                    string unit = KartTrack(hintIndex) ? " pilote" : " place";
                    hintGain.text = "+" + extra + unit + (extra == 1 ? "" : "s");
                    hintGain.style.fontSize = LargeText ? 16 : 13;
                    hint.tooltip = "Agrandir · " + f.label;
                }
            }
            if (hintIndex < 0) return false;
            var p = Point(lens, host.World.Head(hintIndex));
            float w = baseLayer.layout.width, h = baseLayer.layout.height;
            const float topMargin = 62, bottomMargin = 68, halfHeight = 22, gap = 29;
            if (p.x < 0 || p.x > w || p.y < 0 || p.y > h - bottomMargin) return false;
            float width = LargeText ? 130 : 110;
            hint.style.width = width;
            // Leave room for the service dial above the building and the wallet.
            float y = p.y - 62;
            float x = p.x - width * .5f;
            bool roomLeft = p.x >= width + gap + 6;
            bool roomRight = w - p.x >= width + gap + 6;
            bool besideGate = hintIndex == Sim.Gate && p.y + halfHeight <= h - bottomMargin && (roomLeft || roomRight);
            if (y < topMargin || besideGate)
            {
                y = Mathf.Max(topMargin, p.y - halfHeight);
                x = roomLeft ? p.x - width - gap : p.x + gap;
            }
            hint.style.translate = new Translate(Mathf.Clamp(x, 6, Mathf.Max(6, w - width - 6)), y, 0);
            return true;
        }

        public void Refresh(Camera lens)
        {
            UpdateMargins();
            if (now >= hideAt) Visible(notices, false);
            Animate();
            HoldRow();
            Visible(home, host.Away && !host.Following);
            Visible(dock, !host.Following);
            Visible(bonusButton, !host.Following);
            Visible(follow, host.Following);
            Visible(hint, PlaceGuide(lens));
            RefreshTimers(lens);
            if (now < nextDraw) return;
            nextDraw = now + .15;
            Visible(infinity, Sim.Unlimited);
            amount.EnableInClassList("trial", Sim.Unlimited);
            amount.text = host.Maximum ? "Max" : Sim.Unlimited ? "Essai" : Money(Sim.Coins);
            screen.EnableInClassList("wide-amount", amount.text.Length > 10);
            int seconds = (Sim.BoostTicksLeft + ParkSession.Hz - 1) / ParkSession.Hz;
            if (seconds != lastBonus)
            {
                bool flip = seconds > 0 != lastBonus > 0 || lastBonus < 0;
                lastBonus = seconds;
                bonusTime.text = seconds > 0 ? Clock(seconds) : "30 min";
                if (flip) { bonusButton.EnableInClassList("running", seconds > 0); bonusButton.Face.MarkDirtyRepaint(); }
            }
            draw?.Invoke();
        }

        internal void Followed(Visitor v, ParkSpec spec)
        {
            string text = v == null ? "Prochain visiteur" : v.leaving ? v.refused ? "Repart, parc complet" : "Rentre chez lui" :
                v.phase == Phase.Lot ? "Arrive" : v.goal < 0 ? "Se promène" : v.phase == Phase.Queue ? "File · " + spec.facilities[v.goal].label :
                v.phase == Phase.Walk ? "Vers " + spec.facilities[v.goal].label : spec.facilities[v.goal].label;
            if (followState.text != text) followState.text = text;
        }

        static string Clock(int s) => $"{s / 60:00}:{s % 60:00}";

        Vector2 Point(Camera lens, Vector3 at)
        {
            Vector3 p = lens.WorldToScreenPoint(at);
            return RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(p.x, Screen.height - p.y)) - screen.worldBound.position;
        }

        public bool BlocksWorld(Vector2 point)
        {
            if (Market.Blocking || IsOpen || closing || releasedFrame == Time.frameCount) return true;
            var hit = root.panel?.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(point.x, Screen.height - point.y)));
            return Market.Hit(hit) || hit is HudControl || hit?.GetFirstAncestorOfType<HudControl>() != null;
        }

        internal float Cover => sheet == null || closing || !(root.layout.height > 0) || !(sheet.layout.height > 0) ? 0 : Mathf.Clamp((sheet.layout.height + safeBottom) / root.layout.height, 0, .8f);

        // ------------------------------------------------------------ sheet
        void Open(Page next, HudSymbol symbol, string tab, string heading, string label, HudPortrait face = null)
        {
            Close(true);
            page = next;
            opened = now;
            nextDraw = 0;
            Visible(baseLayer, false);
            Visible(backdrop, true);
            sheet = Box(backdrop, "pass");
            sheet.name = "sheet";
            sheet.pickingMode = PickingMode.Position;
            var surface = sheet;
            sheet.generateVisualContent += ctx => HudPass.Paint(ctx, surface);
            handle = Box(sheet, "handle");
            handle.pickingMode = PickingMode.Position;
            Box(handle, "grip");
            var header = Box(handle, "header");
            Text(header, tab, "section-tab");
            Box(header, "grow");
            var close = Button(header, "close", "close", "Fermer la fiche", Back);
            Icon(close.Face, HudSymbol.Close, 21);
            handle.RegisterCallback<PointerDownEvent>(e => { if (e.target == handle && e.button == 0 && e.isPrimary) BeginDrag(handle, e); });
            handle.RegisterCallback<PointerUpEvent>(e =>
            {
                if (dragPointer != e.pointerId || !handle.HasPointerCapture(dragPointer)) return;
                bool finish = !pointerCancelled && e.position.y - dragOrigin.y >= 28;
                EndDrag();
                if (finish) Back();
            });
            handle.RegisterCallback<PointerCaptureOutEvent>(e => { if (dragPointer == e.pointerId) EndDrag(); });
            scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
                touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped,
                mouseWheelScrollSize = 24,
                name = "sheet-scroll"
            };
            scroll.AddToClassList("pass-scroll");
            sheet.Add(scroll);
            body = Box(scroll, "body");
            SetupScroll();
            hero = Box(body, "hero");
            var summary = Box(hero, "summary");
            if (face != null) summary.Add(face);
            else Icon(Box(summary, "badge"), symbol, 38);
            var copy = Box(summary, "headcopy");
            title = Text(copy, heading, "title");
            title.name = "facility-name";
            Box(copy, "dash");
            rankLine = Box(copy, "rank-line");
            caption = Text(rankLine, label, "eyebrow");
            ResizeSheet();
            Animate();
        }

        VisualElement rankLine;

        public void CloseSheet() => Close(false);

        void Close(bool immediate)
        {
            if (IsOpen) releasedFrame = Time.frameCount;
            CancelInput();
            page = Page.None;
            draw = null;
            rows = null;
            screen.RemoveFromClassList("typing-name");
            if (sheet == null) return;
            if (immediate || Sim.State.reducedMotion) RemoveSheet();
            else if (closing) return;      // a second request never restarts the slide
            else { closing = true; opened = now; sheet.SetEnabled(false); }
        }

        void RemoveSheet()
        {
            closing = false;
            controls.RemoveRange(fixedControls, controls.Count - fixedControls);
            sheet.RemoveFromHierarchy();
            sheet = null;
            scroll = null;
            Visible(backdrop, false);
            Visible(baseLayer, true);
        }

        void Animate()
        {
            bool reduced = Sim.State.reducedMotion;
            screen.EnableInClassList("reduced", reduced);
            wallet.EnableInClassList("receipt", !reduced && now - receiptAt < .24);
            if (closing && now - opened >= .12) RemoveSheet();
            if (sheet == null || held != null) return;
            float t = reduced ? 1 : Mathf.Clamp01((float)((now - opened) / (closing ? .12 : .22)));
            sheet.style.translate = new Translate(0, closing ? 23 * t * t : 30 * Mathf.Pow(1 - t, 3));
            sheet.style.opacity = closing ? 1 - t : .42f + .58f * t;
        }

        void BeginDrag(VisualElement owner, PointerDownEvent e)
        {
            if (dragPointer >= 0) return;
            pointerCancelled = false;
            dragPointer = e.pointerId;
            dragOrigin = e.position;
            owner.CapturePointer(dragPointer);
            e.StopPropagation();
        }

        void EndDrag()
        {
            int id = dragPointer;
            pointerCancelled = true;
            dragPointer = -1;
            if (id < 0) return;
            if (backdrop.HasPointerCapture(id)) backdrop.ReleasePointer(id);
            if (handle != null && handle.HasPointerCapture(id)) handle.ReleasePointer(id);
        }

        internal void CancelInput()
        {
            Market?.CancelPointer();
            EndDrag();
            EndScroll();
            for (int i = 0; i < controls.Count; i++) controls[i].Cancel();
            held = null;
        }

        internal void Back()
        {
            if (page == Page.Reset || page == Page.Name) { ShowSettings(); return; }
            var target = origin;
            var offset = returnOffset;
            bool list = page == Page.Facility || page == Page.Parking || page == Page.Zone || page == Page.Season;
            origin = Page.None;
            host.Deselect();
            CloseSheet();
            if (list && (target == Page.Journal || target == Page.Places)) {
                ShowList(target == Page.Journal);
                var view = scroll;
                view.schedule.Execute(() => { if (view == scroll) view.scrollOffset = offset; }).ExecuteLater(20);
            }
        }

        Vector2 returnOffset;

        // ------------------------------------------------------------ safe area and keyboard
#if UNITY_EDITOR || PARK_REVIEW
        Rect? previewSafe;
        public void PreviewSafe(Rect? rect) { previewSafe = rect; UpdateMargins(); }
#endif

        void UpdateMargins()
        {
            Rect area = Screen.safeArea;
#if UNITY_EDITOR || PARK_REVIEW
            if (previewSafe.HasValue) area = previewSafe.Value;
#endif
            float width = root.layout.width, height = root.layout.height;
            if (!(width > 0) || !(height > 0) || Screen.width == 0 || Screen.height == 0) return;
            float keyboard = page == Page.Name && TouchScreenKeyboard.visible ? Mathf.Max(TouchScreenKeyboard.area.height, Screen.height * .32f) : 0;
            if (lastSafe == area && lastWidth == width && lastHeight == height && keyboardHeight == keyboard) return;
            lastSafe = area;
            lastWidth = width;
            lastHeight = height;
            keyboardHeight = keyboard;
            logicalScale = height / Screen.height;
            safeBottom = area.yMin * logicalScale;
            screen.style.left = area.xMin * width / Screen.width;
            screen.style.right = (Screen.width - area.xMax) * width / Screen.width;
            screen.style.top = (Screen.height - area.yMax) * logicalScale;
            screen.style.bottom = safeBottom;
            float usable = area.width * width / Screen.width;
            sheetInset = Mathf.Max(0, (usable - 510f) * .5f);
            screen.EnableInClassList("tall", area.height * logicalScale >= 720);
            screen.EnableInClassList("narrow", usable < 357);
            screen.EnableInClassList("tight", usable < 320);
            ResizeSheet();
        }

        void ResizeSheet()
        {
            if (sheet == null) return;
            float keyboard = page == Page.Name ? Mathf.Max(0, keyboardHeight * logicalScale - safeBottom) : 0;
            float tall = lastSafe.height > 0 ? lastSafe.height * logicalScale : lastHeight;
            float free = Mathf.Max(0, tall - keyboard);
            bool typing = page == Page.Name && keyboard > 0;
            float room = Mathf.Max(195, free - 66);
            screen.EnableInClassList("typing-name", typing);
            sheet.style.left = sheet.style.right = sheetInset;
            sheet.style.bottom = keyboard;
            sheet.EnableInClassList("short-screen", tall < 500);
            sheet.EnableInClassList("typing", typing && room < 350);
            sheet.style.maxHeight = Mathf.Min(room, Mathf.Clamp(tall * (largeText ? .72f : .695f), 265, 620));
        }

        // ------------------------------------------------------------ scrolling never buys
        int swipeId = -1;
        float swipeOffset;
        Vector2 swipeStart;
        bool swiping;
        VisualElement thumb;

        void SetupScroll()
        {
            thumb = Box(sheet, "scroll-thumb");
            Visible(thumb, false);
            var view = scroll;
            var owner = sheet;
            sheet.RegisterCallback<PointerDownEvent>(e =>
            {
                if (!e.isPrimary || e.button != 0 || page == Page.Name || !view.contentViewport.worldBound.Contains(e.position)) return;
                swipeId = e.pointerId;
                swipeStart = e.position;
                swipeOffset = view.scrollOffset.y;
                swiping = false;
            }, TrickleDown.TrickleDown);
            sheet.RegisterCallback<PointerMoveEvent>(TrackScroll, TrickleDown.TrickleDown);
            sheet.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.pointerId != swipeId || e.button != 0) return;
                bool consumed = swiping;
                EndScroll();
                if (consumed) e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            sheet.RegisterCallback<PointerCancelEvent>(e => { if (e.pointerId == swipeId) EndScroll(); }, TrickleDown.TrickleDown);
            sheet.RegisterCallback<PointerCaptureOutEvent>(e => { if (e.target == owner && e.pointerId == swipeId) EndScroll(); });
            sheet.RegisterCallback<WheelEvent>(e =>
            {
                if (page == Page.Name) return;
                if (held != null || swipeId >= 0 || controls.Exists(c => c.HasKey)) CancelInput();
                SetScroll(view, view.scrollOffset.y + e.delta.y * 24);
                e.StopImmediatePropagation();
            }, TrickleDown.TrickleDown);
            view.RegisterCallback<FocusInEvent>(e =>
            {
                if (e.target is HudControl control && screen.ClassListContains("keyboard"))
                    owner.schedule.Execute(() => { if (sheet == owner && held == null && control.panel != null) view.ScrollTo(control); });
            });
            view.contentContainer.RegisterCallback<GeometryChangedEvent>(_ => UpdateThumb(view));
            view.contentViewport.RegisterCallback<GeometryChangedEvent>(_ => UpdateThumb(view));
            view.verticalScroller.valueChanged += _ => UpdateThumb(view);
        }

        void ReleaseButton(PointerUpEvent e)
        {
            if (e.button != 0) return;
            releasedFrame = Time.frameCount;
            if (e.pointerId == swipeId && !swiping) EndScroll();
        }

        void TrackScroll(PointerMoveEvent e)
        {
            if (e.pointerId != swipeId || sheet == null || scroll == null) return;
            if (e.pointerId == PointerId.mousePointerId && (e.pressedButtons & 1) == 0) { EndScroll(); return; }
            Vector2 delta = (Vector2)e.position - swipeStart;
            if (!swiping)
            {
                if (!HudPointer.Moved(delta.x, delta.y)) return;
                swiping = true;
                for (int i = fixedControls; i < controls.Count; i++) controls[i].Cancel();
                held = null;
                sheet.CapturePointer(swipeId);
            }
            SetScroll(scroll, swipeOffset - delta.y);
            e.StopImmediatePropagation();
        }

        static void SetScroll(ScrollView view, float offset)
        {
            float overflow = view.contentContainer.layout.height - view.contentViewport.layout.height;
            if (overflow > 0) view.scrollOffset = new Vector2(0, Mathf.Clamp(offset, 0, overflow));
        }

        void UpdateThumb(ScrollView view)
        {
            if (view != scroll || thumb == null) return;
            float total = view.contentContainer.layout.height, space = view.contentViewport.layout.height;
            bool useful = total > space + 1 && space > 16;
            Visible(thumb, useful);
            if (!useful) return;
            float track = space - 6, size = Mathf.Min(track, Mathf.Max(18, track * space / total));
            thumb.style.height = size;
            thumb.style.top = view.layout.y + 3 + Mathf.Clamp01(view.scrollOffset.y / (total - space)) * (track - size);
        }

        void EndScroll()
        {
            int id = swipeId;
            swipeId = -1;
            swiping = false;
            if (id >= 0 && sheet != null && sheet.HasPointerCapture(id)) sheet.ReleasePointer(id);
        }
    }
}
