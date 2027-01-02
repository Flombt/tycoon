using System;
using UnityEngine;
using UnityEngine.UIElements;
using static Snowlift.HudText;

namespace Snowlift
{
    public sealed partial class ValleyHud
    {
        sealed class ServiceRow
        {
            public VisualElement Card, Details, Price;
            public HudControl Select, Buy;
            public Label Name, Value, Level, Count, Action, Cost, Caption, Shortfall;
            public HudPortrait Avatar;
            public HudIcon Timer, Coin;
            public HudGauge Gauge;
            public HudRowInfo Offer;
            public string PurchaseId;
            public bool Shown;
            public double UnlockedUntil;
            public HudIcon Lock;
            public VisualElement ActionLine;
        }

        sealed class StatCell
        {
            public Label Name, Value;
            public VisualElement Tile, Mark;
            public HudSymbol Symbol;
        }

        ServiceRow[] rows;
        StatCell[] cells;
        HudStars stars;
        Label forecastLine, advice, seatGesture;
        HudControl speedTab, priceTab;
        bool prices;
        int focusedRow;
        float serviceRoom;

        // Sur une longue fiche, arrêter le défilement initial au bord d’une carte.
        // Le contenu conserve sa hauteur naturelle et les lignes suivantes restent accessibles.
        void FitServiceRows()
        {
            if (page != Page.Service || gesture.Pressed || swipeId >= 0) return;
            float limit = serviceRoom;
            float frame = scroll.layout.y + sheet.resolvedStyle.paddingBottom + body.layout.y;
            for (int i = 1; frame + body.layout.height > serviceRoom && i < body.childCount; i++)
            {
                var item = body[i];
                if (item.resolvedStyle.display == DisplayStyle.None || !(item.layout.height > 0)) continue;
                float bottom = Mathf.Ceil(frame + item.layout.yMax);
                if (bottom > serviceRoom) break;
                limit = bottom;
            }
            sheet.style.maxHeight = limit;
        }

        public UpgradeAxis SelectedAxis { get; private set; }
        public int SelectedGate { get; private set; }
        public int SelectedUnit => Selected == Facility.Tickets && SelectedAxis != UpgradeAxis.Primary ? SelectedGate : 0;

        public void ShowService(Facility f) => ShowService(f, -1);

        public void ShowService(Facility f, int physicalGate) => PresentService(f, physicalGate, false);

        public bool BusStopOpen => page == Page.Service && Selected == Facility.Parking &&
            Balance.IsBusAxis(SelectedAxis);

        /// L’entrée du monde peut appeler cette méthode comme ShowService, puis cadrer le parking.
        public void ShowBusStop()
        {
            if (host.Stage >= 15) PresentService(Facility.Parking, -1, true);
        }

        void ParkingTab(bool bus)
        {
            if (Selected != Facility.Parking || host.Stage < 15 || bus == BusStopOpen ||
                sim != host.Simulation || season != sim.Season) return;
            PresentService(Facility.Parking, -1, bus);
            host.FocusFacility(Facility.Parking);
        }

        void BuildParkingTabs()
        {
            sheet.AddToClassList("parking-service");
            var switcher = Box(header, "tabs");
            switcher.PlaceBehind(header.Q("fermer"));
            var autos = Button(switcher, "onglet-autos", "mode", "Stationnement des voitures", () => ParkingTab(false));
            Text(autos.Face, "Autos", "mode-label");
            var stop = Button(switcher, "onglet-bus", "mode",
                "Arrêt de bus, navette et cars scolaires", () => ParkingTab(true));
            Text(stop.Face, "Arrêt de bus", "mode-label");
            autos.EnableInClassList("chosen", !BusStopOpen);
            stop.EnableInClassList("chosen", BusStopOpen);
        }

        void PresentService(Facility f, int physicalGate, bool buses)
        {
            if (HudOfficeOffer.IsSingleProject(f)) { ShowOfficeProject(f); return; }
            if (f==Facility.Pool && sim.Season<StationSimulation.PoolSeason && sim.Level(f)==0) return;
            if (f==Facility.Lessons && !sim.LessonsUnlocked) return;
            if (f!=Facility.Sorbiers && Balance.IsActivity(f) && !sim.ActivityUnlocked(f)) return;
            if ((f == Facility.Rental && host.Stage < 4) ||
                ((f == Facility.Turquoise || f == Facility.School) && host.Stage < 7)) return;
            if (f == Facility.Season) { ShowJournal(); return; }
            if (Balance.IsTrail(f) && f != Facility.School &&
                (!HudOfficeOffer.CanBuild(f, host.Stage) || sim.ActiveLevel(f) == 0))
            {
                ShowOfficeProject(f);
                return;
            }
            if ((f == Facility.Orange || f == Facility.Violet) &&
                (host.Stage < 18 || sim.Season < 2 || sim.ActiveLevel(f == Facility.Orange ? Facility.Red : Facility.Black) == 0))
                return;
            if (host.FollowId > 0) host.StopFollowing();
            host.HintSeen = true;
            bool tickets = f == Facility.Tickets;
            var symbol = buses ? HudSymbol.BusStop : f switch
            {
                Facility.Tickets => HudSymbol.Ticket, Facility.Parking => HudSymbol.Car,
                Facility.Pool => HudSymbol.Pool, Facility.Lessons => HudSymbol.Coach, Facility.Luge or Facility.Snowpark => HudSymbol.Tracks, Facility.Restaurant => HudSymbol.Meal, Facility.Rental => HudSymbol.Chalet, Facility.Orange => HudSymbol.Orange,
                Facility.Violet or Facility.Sorbiers => HudSymbol.Cabin, Facility.School => HudSymbol.School,
                Facility.Blue => HudSymbol.Blue, Facility.Red => HudSymbol.Red, Facility.Black => HudSymbol.Black,
                _ => HudSymbol.Lift
            };
            Open(Page.Service, symbol, "", Service(f));
            Selected = f;
            bool tappedPost = tickets && physicalGate >= 0 && sim.GateBuilt(physicalGate);
            SelectedGate = tickets ? (tappedPost ? physicalGate : StationLayout.GateIndex(0)) : 0;
            prices = tickets;
            SelectedAxis = buses ? HudTransit.First(sim) :
                sim.ActiveLevel(f) == 0 ? UpgradeAxis.Primary : UpgradeAxis.Fare;
            sheet.AddToClassList("service");
            if (Balance.IsLift(f))
            {
                sheet.AddToClassList("seat-service");
                var space = header.Q(className: "grow");
                space.AddToClassList("seat-guide");
                seatGesture = Text(space, "", "seat-gesture");
            }
            if (f==Facility.Sorbiers)BuildRedTabs();
            if (tickets) BuildTicketTabs();
            if (f == Facility.Parking && host.Stage >= 15) BuildParkingTabs();

            focusedRow = buses ? HudTransit.Index(SelectedAxis) : HudRowInfo.Index(sim, f, SelectedAxis, SelectedGate);
            HudRowInfo chosen = buses ? new HudRowInfo(sim, SelectedAxis) : new HudRowInfo(sim, f, focusedRow, prices);
            var info = buses ? new HudPageInfo(sim, chosen) : new HudPageInfo(sim, f, chosen, SelectedGate, minute);
            category.text = info.Category;
            stars = new HudStars();
            rankLine.Add(stars);
            stars.PlaceBehind(eyebrow);
            forecastLine = Text(hero, "", "preview");
            forecastLine.AddToClassList("offer-copy");
            forecastLine.RegisterCallback<GeometryChangedEvent>(_ => FitServiceLine(forecastLine, forecastLine));
            var metrics = Box(hero, "metrics");
            cells = new StatCell[4];
            for (int i = 0; i < cells.Length; i++)
            {
                var cell = cells[i] = new StatCell();
                var metric = info.Metric(i);
                cell.Tile = Box(metrics, "metric");
                cell.Tile.name = "stat-" + i;
                if (i > 0) cell.Tile.AddToClassList("metric-divider");
                cell.Name = Text(cell.Tile, metric.Name, "metric-key");
                if (i == 0 && !buses)
                {
                    cell.Name.style.fontSize = 11;
                    cell.Name.tooltip = "Recettes des 60 dernières secondes de jeu";
                }
                var tile = cell.Mark = Box(cell.Tile, "metric-mark");
                cell.Symbol=metric.Icon;
                int tint = buses ? i : i == 1 ? 2 : i == 2 ? 1 : i;
                tile.AddToClassList("tint-" + tint);
                if (metric.Icon==HudSymbol.Coach) tile.Add(new HudPortrait(HudSymbol.Coach,0,true)
                    { style = { width=24, height=24 } });
                else Icon(tile, metric.Icon, 23).SetAccent(Accent(tint));
                cell.Value = Text(cell.Tile, metric.Value, "metric-value");
            }

            advice = Text(hero, "", "advice");
            advice.AddToClassList("status");
            rows = new ServiceRow[buses ? HudTransit.RowCount : tickets ? StationLayout.GateCount : HudServiceInfo.AxisCount(f)];
            for (int i = 0; i < rows.Length; i++) BuildRow(f, i);
            if(f==Facility.Sorbiers)BuildPaintGrid();
            draw = DrawService;
            body.RegisterCallback<GeometryChangedEvent>(evt =>
            {
                if (evt.target == body) FitServiceRows();
            });
            if (Balance.IsTrail(f))
            {
                int trail = HudPageInfo.TrailIndex(f);
                var state = Text(hero, "", "description");
                state.name = "etat-neige";
                var hangar = Button(body,"hangar","secondary","Hangar des dameuses",()=>
                {
                    if(host is StationEntrance owner)owner.OpenDepot();
                });
                Icon(hangar.Face,HudSymbol.Chalet,22);
                Text(hangar.Face,"Hangar des dameuses","option-label");
                var watch = Button(body, "voir-dameuse", "secondary", "", () =>
                {
                    if (sim != host.Simulation || host is not StationEntrance station) return;
                    if (!sim.Snow(trail).Closed && !sim.CallGroomer(trail)) return;
                    Close(true);
                    station.WatchGroomer(trail);
                });
                Icon(watch.Face, HudSymbol.Tracks, 22);
                var action = Text(watch.Face, "", "option-label");
                bool AllBusy()
                {
                    for(int i=0;i<sim.GroomerCount;i++)if(sim.AssignedTrail(i)<0)return false;
                    return true;
                }
                void UpdateStatus()
                {
                    if (gesture.Pressed || swipeId >= 0) return;
                    var pack = sim.Snow(trail);
                    bool report = pack.Closed || pack.Working;
                    Visible(watch, host is StationEntrance && (sim.Unlimited || report));
                    action.text = report ? "Voir le damage" : "Lancer le damage en Essai";
                    watch.tooltip = action.text;
                    Visible(state, report);
                    state.text = !report ? "" : !pack.Working && AllBusy() ? "En attente d’une dameuse" :
                        GroomingStatus(pack, trail);
                }
                draw += UpdateStatus;
                UpdateStatus();
                ResizeSheet();
            }
            DrawService();
            // Défiler juste assez pour voir la jauge et le prix, même avec une encoche
            // et la grande police ou après une ouverture directe du dernier guichet.
            RevealRow(focusedRow);
            if (upgrade!=null && upgrade.Available) upgrade.Focus();
        }

        // Mesurer le libellé complet dans la largeur réellement disponible.
        void FitServiceLine(Label line, VisualElement space)
        {
            if (line?.panel == null || !(space.contentRect.width > 0) || line.text.Length == 0) return;
            float width = line.MeasureTextSize(line.text, 0, VisualElement.MeasureMode.Undefined,
                0, VisualElement.MeasureMode.Undefined).x;
            if (!(width > 0)) return;
            float size = Mathf.Floor(line.resolvedStyle.fontSize * (space.contentRect.width - 5) / width);
            bool heading = line.ClassListContains("row-name");
            int normal = heading ? (largeText ? 18 : 15) : (largeText ? 16 : 14);
            line.style.fontSize = size < normal ? new StyleLength(Mathf.Max(11, size)) :
                new StyleLength(StyleKeyword.Null);
        }

        static Color Accent(int index) => HudIcon.RGB(index switch
        {
            0 => 0x2092f4, 1 => 0x18ad74, 2 => 0xff8a30, _ => 0x7967e6
        });

        void BuildTicketTabs()
        {
            sheet.AddToClassList("ticket-service");
            var switcher = Box(header, "tabs");
            switcher.PlaceBehind(header.Q("fermer"));
            priceTab = Button(switcher, "axe-tarif", "mode", "Niveau de chaque guichet",
                () => SelectAxis(UpgradeAxis.Fare, SelectedGate));
            Text(priceTab.Face, "Niveau", "mode-label");
            speedTab = Button(switcher, "axe-vitesse", "mode", "Rapidité de chaque guichet",
                () => SelectAxis(UpgradeAxis.Speed, SelectedGate));
            Text(speedTab.Face, "Vitesse", "mode-label");
        }

        static string AxisId(UpgradeAxis axis) => axis switch
        {
            UpgradeAxis.Speed => "axe-vitesse", UpgradeAxis.Fare => "axe-tarif",
            UpgradeAxis.Bumps => "axe-bosses", UpgradeAxis.Slalom => "axe-slalom",
            UpgradeAxis.Stock => "axe-stock", UpgradeAxis.BusStop => "axe-arret",
            UpgradeAxis.SchoolBus => "axe-scolaire", UpgradeAxis.Shuttle => "axe-navette",
            UpgradeAxis.GroomSpeed => "axe-dameuse-vitesse", UpgradeAxis.GroomWidth => "axe-dameuse-largeur",
            UpgradeAxis.Pupils => "axe-eleves", UpgradeAxis.Coaches => "axe-moniteurs",
            UpgradeAxis.Stands => "axe-gradins", UpgradeAxis.Line => "axe-file", UpgradeAxis.Ride => "axe-engin", UpgradeAxis.SecondDesk => "axe-double",
            UpgradeAxis.BusRate => "axe-cadence", >=UpgradeAxis.CabinSize => "axe-"+axis, _ => "axe-principal"
        };

        static HudSymbol RowIcon(Facility f, UpgradeAxis axis) => axis switch
        {
            UpgradeAxis.Speed => HudSymbol.Timer, UpgradeAxis.Fare => HudSymbol.Fare,
            UpgradeAxis.Bumps => HudSymbol.Bumps, UpgradeAxis.Slalom => HudSymbol.Slalom,
            UpgradeAxis.Stock => HudSymbol.Skis, UpgradeAxis.BusStop => HudSymbol.BusStop,
            UpgradeAxis.Shuttle => HudSymbol.Shuttle, UpgradeAxis.SchoolBus => HudSymbol.SchoolBus,
            UpgradeAxis.BusRate or UpgradeAxis.GroomSpeed => HudSymbol.Timer,
            UpgradeAxis.Stands => HudSymbol.Stands, UpgradeAxis.Line => HudSymbol.People, UpgradeAxis.Ride => HudSymbol.Tracks,
            UpgradeAxis.Primary when f==Facility.Pool => HudSymbol.Chalet, UpgradeAxis.PoolPlaces => HudSymbol.Pool,
            UpgradeAxis.PoolTime => HudSymbol.Timer, UpgradeAxis.PoolHeat => HudSymbol.Heat,
            UpgradeAxis.PoolDesks => HudSymbol.Counter, UpgradeAxis.PoolQueue => HudSymbol.People,
            UpgradeAxis.Primary when f==Facility.Lessons => HudSymbol.Chalet, UpgradeAxis.Pupils => HudSymbol.People,
            UpgradeAxis.Primary when SurfaceLine.Is(f)=>HudSymbol.Lift,
            UpgradeAxis.Primary when f==Facility.Sorbiers=>HudSymbol.Chalet,
            UpgradeAxis.CabinCount=>HudSymbol.Lift, UpgradeAxis.CabinSize=>HudSymbol.RedCabin,
            UpgradeAxis.CableSpeed=>HudSymbol.Timer, UpgradeAxis.Terminals=>HudSymbol.Chalet,
            UpgradeAxis.CabinQueue=>HudSymbol.People, UpgradeAxis.Gates=>HudSymbol.Barrier, UpgradeAxis.CabinFare=>HudSymbol.Fare,
            UpgradeAxis.Primary when Balance.IsActivity(f) => HudSymbol.Ticket,
            UpgradeAxis.GroomWidth => HudSymbol.Tracks,
            UpgradeAxis.Primary when f==Facility.Restaurant => HudSymbol.Meal,
            UpgradeAxis.Primary when f==Facility.Violet => HudSymbol.Cabin,
            _ => Balance.IsLift(f) ? HudSymbol.Seats : f == Facility.Parking ? HudSymbol.Stall : HudSymbol.Counter
        };

        void BuildRow(Facility f, int index)
        {
            bool tickets = f == Facility.Tickets;
            var axis = BusStopOpen ? HudTransit.AxisAt(index) : HudServiceInfo.AxisAt(f, index);
            string id = tickets ? "guichet-" + (index + 1) : AxisId(axis);
            var row = rows[index] = new ServiceRow { PurchaseId = "acheter-" + id };
            row.Card = Box(body, "row-card");
            row.Card.name = "ligne-" + id;
            row.Select = Button(row.Card, id, "row-select", "", () => SelectRow(index));
            VisualElement badge;
            if (tickets || axis==UpgradeAxis.Coaches)
            {
                row.Avatar = new HudPortrait(tickets?HudSymbol.Ticket:HudSymbol.Coach, index, true);
                row.Select.Face.Add(row.Avatar);
                badge = row.Avatar;
            }
            else
            {
                var icon = Box(row.Select.Face, "axis-art");
                badge = icon;
                int tint = index>=4 || axis == UpgradeAxis.Shuttle || axis == UpgradeAxis.GroomWidth ? 0 : index;
                if (axis == UpgradeAxis.Fare) tint = 2;
                else if (axis == UpgradeAxis.Primary) tint = 0;
                else if (axis == UpgradeAxis.Speed) tint = 1;
                icon.AddToClassList("tint-" + tint);
                if (axis == UpgradeAxis.Stands) icon.style.backgroundColor = (Color)HudIcon.RGB(0xffdfeb);
                Icon(icon, RowIcon(f, axis), 31).SetAccent(Accent(tint));
            }

            var text = Box(row.Select.Face, "row-copy");
            row.Details = Box(text, "row-details");
            row.Name = Text(row.Details, "", "row-name");
            row.Name.style.flexShrink = 0;
            row.Name.style.maxWidth = Length.Percent(100);
            row.Details.style.flexDirection = FlexDirection.Row;
            row.Details.style.alignItems = Align.Center;
            row.Details.style.justifyContent = Justify.FlexStart;
            row.Details.style.height = 23;
            var current = Box(row.Details, "current");
            row.Timer = Icon(current, HudSymbol.Timer, 16);
            row.Coin = Icon(current, HudSymbol.Coin, 16);
            row.Value = Text(current, "", "row-value");
            row.Name.RegisterCallback<GeometryChangedEvent>(_ => FitServiceLine(row.Name, row.Details));
            row.Details.RegisterCallback<GeometryChangedEvent>(_ => FitServiceLine(row.Name, row.Details));
            current.style.display = DisplayStyle.None;
            row.Gauge = new HudGauge(badge) { name = "progression-" + index };
            // The moving white edge otherwise crosses the gain on narrow screens.
            row.Gauge.Q<VisualElement>(className: "tip").style.display = DisplayStyle.None;
            text.Add(row.Gauge);
            var caption = Box(row.Gauge, "gauge-label");
            row.Level = Text(caption, "", "level-text");
            row.Count = Text(caption, "", "level-count");
            row.Caption = Text(text, "", "next-counter");
            row.Caption.RegisterCallback<GeometryChangedEvent>(_ => FitServiceLine(row.Caption, text));
            row.Buy = Button(row.Card, row.PurchaseId, "purchase", "", null,
                () => PressRow(index), inside => EndUpgrade(inside));
            // Le contraste suit le libellé dès l'ouverture, même à la sortie d'un chantier.
            row.Buy.Face.style.transitionProperty = new System.Collections.Generic.List<StylePropertyName>
                { new StylePropertyName("scale") };
            // La classe reste stable si la ligne active change pendant une revue.
            row.Buy.AddToClassList(row.PurchaseId);
            row.ActionLine = Box(row.Buy.Face, "action-line");
            row.ActionLine.style.flexDirection = FlexDirection.Row;
            row.ActionLine.style.alignItems = Align.Center;
            row.Lock = Icon(row.ActionLine, HudSymbol.Lock, 14);
            row.Lock.style.marginRight = 3;
            row.Action = Text(row.ActionLine, "", "purchase-action");
            row.Price = Box(row.Buy.Face, "purchase-price");
            Icon(row.Price, HudSymbol.Coin, 20);
            row.Cost = Text(row.Price, "", "purchase-value");
            row.Shortfall = Text(row.Buy.Face, "", "purchase-shortfall");
            row.Shortfall.style.unityFontStyleAndWeight = FontStyle.Bold;
            row.Shortfall.style.height = 18;
            row.Shortfall.style.color = (Color)HudIcon.RGB(0x183f7f);
        }

        void SelectRow(int index)
        {
            if (page != Page.Service || rows == null || !rows[index].Shown) return;
            var offer = rows[index].Offer;
            SelectAxis(offer.Axis, offer.Unit);
        }

        bool PressRow(int index)
        {
            if (page != Page.Service || rows == null || !Selected.HasValue ||
                sim != host.Simulation || season != sim.Season || gesture.Pressed || sim.Pending) return false;
            var row = rows[index];
            if (!row.Shown || !(BusStopOpen ? row.Offer.MatchesBus(sim, index) :
                row.Offer.Matches(sim, Selected.Value, index, prices)))
            {
                dirty = true;
                return false;
            }
            // Ne pas appeler SelectAxis ici. Il annulerait le contact qui vient
            // de commencer et déplacerait la ligne sous le doigt.
            FocusRow(index, row.Offer);
            return BeginUpgrade(Time.unscaledTimeAsDouble);
        }

        void FocusRow(int index, HudRowInfo offer)
        {
            if (gauge != rows[index].Gauge || SelectedAxis != offer.Axis)
            {
                gauge?.Rest();
                rows[index].Gauge.Pulse(now);
            }
            focusedRow = index;
            SelectedAxis = offer.Axis;
            if (Selected == Facility.Tickets && !offer.Construction) SelectedGate = offer.Gate;
            upgrade = rows[index].Buy;
            gauge = rows[index].Gauge;
        }

        int revealIndex = -1;
        int revealFrames;

        void RevealRow(int index)
        {
            // Le premier passage de géométrie peut encore avoir un viewport de
            // hauteur nulle. Conserver la demande jusqu'au calcul des bornes.
            revealIndex = index;
            revealFrames = 4;
            var owner = sheet;
            sheet.schedule.Execute(() => { if (owner == sheet) EnsureRowVisible(); });
        }

        void EnsureRowVisible()
        {
            if (page != Page.Service || revealIndex < 0 || rows == null || scroll == null) return;
            if (gesture.Pressed || swipeId >= 0 || focusedRow != revealIndex)
            {
                revealIndex = -1;
                return;
            }
            var card = rows[revealIndex].Card;
            float top = card.layout.yMin + body.layout.yMin;
            float bottom = top + card.layout.height;
            float viewport = scroll.contentViewport.layout.height;
            float content = scroll.contentContainer.layout.height;
            if (!(viewport > 0 && content > 0 && bottom > top && card.layout.height > 0)) return;
            float offset = scroll.scrollOffset.y;
            float reveal = HudPointer.RevealOffset(offset, top, bottom, viewport, content);
            if (Mathf.Abs(reveal - offset) > .25f) SetScroll(scroll, reveal);
        }

        void FinishReveal()
        {
            if (revealIndex < 0) return;
            EnsureRowVisible();
            if (--revealFrames <= 0) revealIndex = -1;
        }

        void AnimateService()
        {
            if (page != Page.Service || rows == null || !Selected.HasValue) return;
            portrait?.Animate(now, host.ReducedMotion, host.ParticlesEnabled);
            // Le prix et les statistiques peuvent attendre le rafraîchissement du texte.
            // Le chantier suit chaque vrai pas, y compris si une autre ligne a le focus.
            foreach (var row in rows)
                if (row.Shown && row.Offer.Building)
                    row.Gauge.Works(row.Offer.Axis == UpgradeAxis.BusStop ? sim.BusStopProgress :
                        sim.Progress(Selected.Value), now, row.Count);
            gauge?.Animate(now, gesture, host.ReducedMotion, host.ParticlesEnabled);
        }

        public void SelectAxis(UpgradeAxis axis) => SelectAxis(axis, SelectedGate);

        public void SelectAxis(UpgradeAxis axis, int unit = 0)
        {
            if (!Selected.HasValue || sim != host.Simulation || season != sim.Season) return;
            Facility f = Selected.Value;
            if (Balance.MaxLevel(f, axis) == 0 || (Balance.IsTrail(f) && axis == UpgradeAxis.Primary)) return;
            if (f == Facility.Restaurant && sim.RestaurantSeats == 0 && axis != UpgradeAxis.Primary) return;
            if ((f==Facility.Lessons || f==Facility.Pool) && axis!=UpgradeAxis.Primary && sim.ActiveLevel(f)==0)return;
            if (Balance.IsActivity(f) && axis!=UpgradeAxis.Primary &&
                (sim.ActiveLevel(f)==0 || axis==UpgradeAxis.SecondDesk && sim.ActiveLevel(f)<2))return;
            if(f==Facility.Sorbiers && axis!=UpgradeAxis.Primary)redTab=axis is UpgradeAxis.CabinQueue or UpgradeAxis.Gates?1:0;
            bool buses = Balance.IsBusAxis(axis);
            if (buses && (host.Stage < 15 || unit != 0 || !HudTransit.Shown(sim, HudTransit.Index(axis)))) return;
            if (f == Facility.Parking && buses != BusStopOpen) ParkingTab(buses);
            int gate = SelectedGate;
            if (f == Facility.Tickets)
            {
                if (axis == UpgradeAxis.Primary && sim.GateCount == StationLayout.GateCount) return;
                if (axis != UpgradeAxis.Primary)
                {
                    if (sim.GateBuilt(unit)) gate = unit;
                    else if (unit != 0) return;
                }
            }
            int index = buses ? HudTransit.Index(axis) : HudRowInfo.Index(sim, f, axis, gate);
            if (index < 0 || index >= (buses ? HudTransit.RowCount : HudRowInfo.Rows(sim, f))) return;
            if (axis == SelectedAxis && gate == SelectedGate) { RevealRow(index); return; }
            CancelInput();
            if (f == Facility.Tickets && axis != UpgradeAxis.Primary) prices = axis == UpgradeAxis.Fare;
            FocusRow(index, buses ? new HudRowInfo(sim, axis) : new HudRowInfo(sim, f, index, prices));
            DrawService();
            RevealRow(index);
            dirty = true;
        }

        public bool BeginUpgrade(double realSeconds)
        {
            if (InputSuspended || !Selected.HasValue || sim != host.Simulation || season != sim.Season)
                return false;
            dirty = true;
            return gesture.Begin(Selected.Value, SelectedAxis, SelectedUnit, realSeconds);
        }

        public bool EndUpgrade(bool inside)
        {
            if (InputSuspended || sim != host.Simulation || season != sim.Season)
            {
                gesture.Cancel();
                return false;
            }
            bool repeating = gesture.Repeating;
            bool sent = gesture.End(inside);
            if (repeating && Selected.HasValue) AnnounceLevel();
            dirty = true;
            return sent;
        }

        void AnnounceLevel()
        {
            if (!Selected.HasValue) return;
            var f = Selected.Value;
            int level = sim.Level(f, SelectedAxis, SelectedUnit);
            string label = f == Facility.Tickets ? "Guichet " + HudServiceInfo.GateNumber(SelectedGate) :
                Service(f);
            Announce(label + ", " + HudServiceInfo.AxisName(f, SelectedAxis) + ", niveau " + level +
                (sim.Unlimited ? ", argent illimité" : ", " + Cents(sim.CoinsCents) + " pièces restantes"));
        }

        void SetRowDensity(int total)
        {
            if (sheet == null || page != Page.Service) return;
            bool compact = total >= 4 && !LargeText && !screen.ClassListContains("tall") &&
                !screen.ClassListContains("narrow");
            sheet.EnableInClassList("compact-board", compact);
        }

        void DrawService()
        {
            if (!Selected.HasValue || rows == null) return;
            var f = Selected.Value;
            bool tickets = f == Facility.Tickets;
            if (tickets)
            {
                speedTab.EnableInClassList("chosen", !prices);
                priceTab.EnableInClassList("chosen", prices);
            }
            bool buses = BusStopOpen;
            // Une ouverture de chantier remplace la ligne de construction par les trois services.
            // La prochaine course est sélectionnée sans lui transférer le geste précédent.
            if (buses && !HudTransit.Shown(sim, focusedRow))
            {
                CancelInput();
                focusedRow = HudTransit.Index(HudTransit.First(sim));
                revealIndex = -1;
                Announce("Arrêt ouvert, navette en service");
            }
            int total = buses ? sim.BusStopReady ? 3 : 1 : HudRowInfo.Rows(sim, f);
            bool closed = !buses && sim.ActiveLevel(f) == 0;
            bool moving = gesture.Pressed || swipeId >= 0;
            if (closed) total = 1;
            if (f == Facility.Sorbiers)
            {
                if (!closed)
                {
                    total = redTab == 0 ? 5 : 2;
                    if (focusedRow == 1) focusedRow = 0;
                }
                SyncRedTabs();
            }
            if (!moving) SetRowDensity(total);
            for (int i = 0; i < rows.Length; i++)
            {
                ServiceRow row = rows[i];
                bool shown = buses ? HudTransit.Shown(sim, i) :
                    tickets ? i < total : closed ? i == 1 :
                    f == Facility.Sorbiers ? redTab == 0 ? i == 0 || (i >= 2 && i <= 5) : redTab == 1 && i >= 6 :
                    HudServiceInfo.AxisAt(f, i) != UpgradeAxis.SecondDesk || sim.ActiveLevel(f) >= 2;
                if (moving && !tickets && !buses) shown = row.Shown;
                Visible(row.Card, shown);
                if (!shown)
                {
                    if (row.Shown)
                    {
                        row.Buy.name = row.PurchaseId;
                        row.Gauge.name = "progression-" + i;
                    }
                    row.Shown = false;
                    continue;
                }

                var offer = buses ? new HudRowInfo(sim, HudTransit.AxisAt(i)) : new HudRowInfo(sim, f, i, prices);
                bool openedNow = row.Shown && row.Offer.Building && !offer.Building;
                if (!row.Shown || row.Offer.Axis != offer.Axis || row.Offer.Building != offer.Building)
                    row.Gauge.Reset();
                if (row.Shown && row.Offer.BlockReason.Length != 0 && offer.BlockReason.Length == 0 &&
                    !offer.Complete && !offer.Building && (offer.Available || offer.Insufficient))
                {
                    row.UnlockedUntil = now + 2.2;
                    Announce(offer.Name + " disponible");
                }
                row.Shown = true;
                row.Offer = offer;
                bool selected = i == focusedRow;
                if (selected) FocusRow(i, offer);
                if (selected && openedNow) row.Gauge.Pulse(now, true);
                row.Card.EnableInClassList("active-row", selected);
                row.Card.EnableInClassList("construction", offer.Construction);
                row.Avatar?.Construction(offer.Construction);
                if (row.Name.text != offer.Name)
                {
                    row.Name.text = offer.Name;
                    FitServiceLine(row.Name, row.Details);
                }
                row.Value.text = offer.Value;
                row.Level.text = offer.Caption;
                bool compact = largeText || screen.ClassListContains("narrow");
                if (!offer.Building)
                {
                    bool condensed = offer.Continuous && (compact || offer.Count.Length + offer.Caption.Length > 23);
                    bool shortUnit = condensed && !offer.Complete && Balance.IsLift(f) && offer.Value.Length <= 6 &&
                        !screen.ClassListContains("tight");
                    row.Count.text = shortUnit ? offer.Value + "/pers." : condensed ? offer.Value : offer.Count;
                }
                row.Count.EnableInClassList("step", selected);
                row.Cost.EnableInClassList("cost", selected);
                row.Buy.name = selected ? "ameliorer" : row.PurchaseId;
                row.Gauge.name = selected ? "progression" : "progression-" + i;
                bool meter = offer.Building || offer.Continuous;
                Visible(row.Gauge, meter);
                Visible(row.Caption, !meter);
                if (!meter)
                {
                    if (row.Caption.text != offer.Value)
                    {
                        row.Caption.text = offer.Value;
                        FitServiceLine(row.Caption, row.Details);
                    }
                    row.Caption.style.color = (Color)HudIcon.RGB(offer.BlockReason.Length > 0 ? 0x455b85 :
                        offer.Complete ? 0x875713 : 0x08745a);
                }
                else
                {
                    if (offer.Building) row.Gauge.Works(offer.Fill, now, row.Count);
                    else row.Gauge.Set(offer.Fill, now, offer.Continuous ? offer.Level : 0);
                    row.Gauge.EnableInClassList("in-progress", offer.Building);
                }
                bool unlocked = now < row.UnlockedUntil && !offer.Complete && !offer.Building && offer.BlockReason.Length == 0;
                row.Action.text = unlocked ? "Débloqué" : offer.Action;
                row.Action.EnableInClassList("wide-action", offer.Action.Length > 10);
                row.Cost.text = offer.Price;
                row.Cost.EnableInClassList("long-price", row.Cost.text.Length > 6);
                row.Cost.style.fontSize = row.Cost.text.Length >= 8 ?
                    new StyleLength(Mathf.Clamp(113f / row.Cost.text.Length, 10, largeText ? 16 : 14)) :
                    new StyleLength(StyleKeyword.Null);
                Visible(row.Price, offer.Price.Length > 0);
                bool blocked = offer.BlockReason.Length > 0;
                Visible(row.Lock, blocked);
                row.Buy.EnableInClassList("short-buy", blocked);
                row.Shortfall.text = offer.BlockReason;
                row.Shortfall.style.fontSize = blocked && offer.BlockReason.Length > 13 ? 10 : largeText ? 14 : 12;
                row.Action.style.fontSize = blocked ? new StyleLength(largeText ? 14 : 12) : new StyleLength(StyleKeyword.Null);
                Visible(row.Shortfall, blocked);
                row.Buy.Face.style.backgroundColor = blocked ? new StyleColor((Color)HudIcon.RGB(0xdce9ff)) :
                    new StyleColor(StyleKeyword.Null);
                row.Buy.Face.style.borderBottomColor = blocked ? new StyleColor((Color)HudIcon.RGB(0x9ab8ea)) :
                    new StyleColor(StyleKeyword.Null);
                row.Card.style.backgroundColor = unlocked ? new StyleColor((Color)HudIcon.RGB(0xd1f9eb)) :
                    new StyleColor(StyleKeyword.Null);
                bool allowed = offer.Available && (!sim.Pending || selected && gesture.Repeating);
                row.Buy.Available = allowed;
                row.Buy.EnableInClassList("done", offer.Complete);
                row.Buy.EnableInClassList("busy", offer.Building);
                string name = offer.Name + (tickets && !offer.Construction ? prices ? ", niveau" : ", vitesse" : "");
                row.Select.tooltip = name + ", " + offer.Value + ", " + offer.Caption + (selected ? "" : ", " + offer.Forecast);
                row.Buy.tooltip = offer.Action + ", " + name +
                    (blocked ? " " + offer.BlockReason : offer.Price.Length == 0 ? "" : ", " + offer.Price + " pièces");
                if (buses)
                    row.Buy.tooltip += ", " + offer.Forecast +
                        (sim.Unlimited && offer.Available ? ", gratuit en Essai" : "");
            }
            if(f==Facility.Sorbiers && redTab==2)return;
            var choice = rows[focusedRow].Offer;
            var info = buses ? new HudPageInfo(sim, choice) : new HudPageInfo(sim, f, choice, SelectedGate, minute);
            title.text = info.Name;
            int tier = buses ? Math.Max(0, info.Rank - 1) : AlpineEconomy.Tier(sim.Level(f, UpgradeAxis.Fare, SelectedGate));
            int capacity = Balance.IsLift(f) ? sim.SeatTarget((int)f - (int)Facility.Turquoise) : 0;
            portrait.Display(f, tier, buses, tickets ? SelectedGate : 0, capacity, now, host.ReducedMotion);
            if (seatGesture != null)
                seatGesture.text = sim.LiftWaiting((int)f - (int)Facility.Turquoise) + " en file";
            stars.Set(info.Rank, info.RankCount);
            stars.style.width = screen.ClassListContains("narrow") || largeText ? 98 : 116;
            eyebrow.text = info.Current;
            eyebrow.tooltip = info.Quality;
            // Le lecteur d’écran garde le détail de l’amélioration sélectionnée.
            rows[focusedRow].Select.tooltip += ", " + info.Preview +
                (info.Description.Length == 0 ? "" : ", " + info.Description);
            // Ne pas déplacer la cible pendant un achat ou un défilement.
            if (!gesture.Pressed && swipeId < 0)
            {
                Visible(forecastLine, choice.Building);
                forecastLine.text = choice.Building ? choice.Forecast : "";
                Visible(advice, info.Hint.Length != 0);
                advice.text = info.Hint;
                advice.EnableInClassList("fitting", info.LiftChanging);
            }
            cells[3].Tile.EnableInClassList("in-service", info.LiftChanging);
            for (int i = 0; i < cells.Length; i++)
            {
                var metric = info.Metric(i);
                if(cells[i].Symbol!=metric.Icon)
                {
                    cells[i].Symbol=metric.Icon;
                    cells[i].Mark.Clear();
                    Icon(cells[i].Mark,metric.Icon,23).SetAccent(Accent(i));
                }
                cells[i].Name.text = metric.Name;
                cells[i].Value.text = metric.Value;
                cells[i].Value.EnableInClassList("dense", metric.Value.Length > 6);
                cells[i].Value.style.fontSize = metric.Value.Length > 9 ?
                    new StyleLength(Mathf.Clamp(120f / metric.Value.Length, 9.5f, 12)) :
                    new StyleLength(StyleKeyword.Null);
            }
        }
    }
}
