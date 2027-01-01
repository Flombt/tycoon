#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Snowlift.Tests
{
    public sealed class HudPrice25Play
    {
        sealed class Host : IValleyHost
        {
            public StationSimulation Simulation { get; set; } =
                new StationSimulation(seedStation: false, unlimited: true) { ArrivalsEnabled = false };
            public string StationName { get; set; } = "Les Pins";
            public bool MusicEnabled { get; set; }
            public bool SoundEnabled { get; set; }
            public float MusicVolume { get; set; }
            public float SoundVolume { get; set; }
            public bool ParticlesEnabled { get; set; }
            public bool ReducedMotion { get; set; } = true;
            public bool HintSeen { get; set; } = true;
            public bool CameraMoved => false;
            public int FollowId => 0;
            public int Stage => 25;
            public void SwitchProfile() { }
            public void Recenter() { }
            public void StopFollowing() { }
            public void FocusFacility(Facility f) { }
            public void Save() { }
        }

        // Les simulations restent en mémoire, sans charger ni écrire de profil de joueur.
        static StationSimulation Station(bool poor = false)
        {
            var sim = MassifTrial.Create(-1, 1);
            foreach (var f in new[] { Facility.Red, Facility.Black, Facility.Luge, Facility.Snowpark, Facility.Restaurant })
                Buy(sim, f, UpgradeAxis.Primary);
            var data = sim.Export();
            data.unlimited = false;
            data.coinsCents = poor ? 0 : 50000000;
            data.arrivals = false;
            return StationSimulation.Restore(data);
        }

        static void Buy(StationSimulation sim, Facility f, UpgradeAxis axis, int unit = 0, bool finish = true)
        {
            var offer = sim.Offer(f, axis, unit);
            Assert.IsTrue(offer.CanBuy, f + " " + axis + " " + offer.Reason);
            sim.Request(offer);
            sim.Step(StationSimulation.StepSeconds);
            Assert.IsTrue(sim.LastAccepted, sim.LastReason);
            if (!finish) return;
            for (int i = 0; i < 300 && sim.ActiveLevel(f, axis, unit) < offer.Target; ++i)
                sim.Step(StationSimulation.StepSeconds);
            Assert.AreEqual(offer.Target, sim.ActiveLevel(f, axis, unit), f + " " + axis);
        }

        static readonly Facility[] Services =
        {
            Facility.Parking, Facility.Tickets, Facility.Rental, Facility.Restaurant,
            Facility.Turquoise, Facility.Orange, Facility.Violet,
            Facility.School, Facility.Blue, Facility.Red, Facility.Black,
            Facility.Luge, Facility.Snowpark
        };

        static StationSimulation Maximum()
        {
            var data = Station().Export();
            data.unlimited = true;
            var sim = StationSimulation.Restore(data);
            void Max(Facility f, UpgradeAxis axis, int unit = 0)
            {
                while (sim.Level(f, axis, unit) < Balance.MaxLevel(f, axis)) Buy(sim, f, axis, unit);
            }
            foreach (var f in Services)
            {
                if (f == Facility.Tickets)
                {
                    Max(f, UpgradeAxis.Primary);
                    for (int gate = 0; gate < StationLayout.GateCount; gate++)
                    {
                        Max(f, UpgradeAxis.Speed, gate);
                        Max(f, UpgradeAxis.Fare, gate);
                    }
                }
                else for (int i = 0; i < HudServiceInfo.AxisCount(f); i++)
                    Max(f, HudServiceInfo.AxisAt(f, i));
            }
            for (int i = 0; i < HudTransit.RowCount; i++) Max(Facility.Parking, HudTransit.AxisAt(i));
            return sim;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator CartesCompactesEtAlertesPendantUnAppui()
        {
            var rich = Station();
            var poor = Station(true);
            var works = Station();
            foreach (var f in new[] { Facility.Parking, Facility.Tickets, Facility.Rental, Facility.Restaurant,
                Facility.Luge, Facility.Snowpark, Facility.Orange, Facility.Violet })
                Buy(works, f, UpgradeAxis.Primary, finish: false);
            Buy(works, Facility.Parking, UpgradeAxis.BusStop, finish: false);
            var buses = Station();
            Buy(buses, Facility.Parking, UpgradeAxis.BusStop);
            var save = buses.Export();
            save.coinsCents = 0;
            var noFare = StationSimulation.Restore(save);
            var max = Maximum();
            foreach (var size in new[] { new Vector2Int(360, 640), new Vector2Int(390, 844) })
            {
                var panel = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Snowlift/UI/Station.asset"));
                var target = new RenderTexture(size.x, size.y, 24);
                target.Create();
                panel.targetTexture = target;
                var go = new GameObject("Cartes compactes");
                go.SetActive(false);
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = panel;
                go.SetActive(true);
                try
                {
                    yield return null;
                    foreach (bool large in new[] { false, true })
                    {
                        var host = new Host();
                        using var hud = new ValleyHud(doc, host) { LargeText = large };
                        var root = doc.rootVisualElement;
                        double now = Time.unscaledTimeAsDouble;
                        IEnumerator Layout()
                        {
                            for (int i = 0; i < 3; i++)
                            {
                                hud.Update(now += .15);
                                hud.Refresh();
                                yield return null;
                            }
                        }
                        foreach (var sim in new[] { rich, poor, works, max })
                        {
                            host.Simulation = sim;
                            hud.Refresh();
                            for (int i = 0; i <= Services.Length; i++)
                            {
                                bool bus = i == Services.Length;
                                var f = bus ? Facility.Parking : Services[i];
                                if (bus) hud.ShowBusStop();
                                else hud.ShowService(f);
                                yield return Layout();
                                string at = size + " grand=" + large + " " + f + " " + hud.SelectedAxis;
                                Assert.AreEqual(f, hud.Selected, at);
                                var row = bus ? new HudRowInfo(sim, hud.SelectedAxis) :
                                    new HudRowInfo(sim, f, HudRowInfo.Index(sim, f, hud.SelectedAxis, hud.SelectedGate));
                                var preview = root.Q<Label>(className: "offer-copy");
                                Assert.AreEqual(row.Building ? DisplayStyle.Flex : DisplayStyle.None, preview.resolvedStyle.display, at);
                                if (row.Building) StringAssert.Contains("Ouverture dans", preview.text, at);
                                var button = root.Q("ameliorer");
                                Assert.IsTrue(root.worldBound.Contains(button.worldBound.center), at);
                                if (sim == poor)
                                {
                                    Assert.IsTrue(row.Insufficient, at);
                                    var shortage = root.Q<Label>(className: "advice");
                                    StringAssert.DoesNotContain("Il manque", shortage.text, at);
                                    Assert.IsTrue(button.ClassListContains("muted"), at);
                                    Assert.IsFalse(button.focusable, at);
                                    var shownPrice = button.Q<Label>(className: "purchase-value");
                                    Assert.IsNotEmpty(shownPrice.text, at);
                                    Assert.AreNotEqual(DisplayStyle.None, shownPrice.resolvedStyle.display, at);
                                    var reason = button.Q<Label>(className: "purchase-shortfall");
                                    Assert.IsEmpty(reason.text, at);
                                    Assert.AreEqual(DisplayStyle.None, reason.resolvedStyle.display, at);
                                    if (row.Construction) Assert.AreEqual("Une file de plus", button.parent.Q<Label>(className: "next-counter").text, at);
                                }
                                if (sim == rich) Assert.IsTrue(row.Available, at);
                                if (sim == max) Assert.IsTrue(row.Complete, at);
                                if (!bus && (f == Facility.Parking || f == Facility.Restaurant) && !row.Building)
                                {
                                    int count = f == Facility.Parking ? sim.Capacity : sim.RestaurantSeats;
                                    string expected = row.Complete ? count + " places" : count + " → " +
                                        (f == Facility.Parking ? sim.ParkingCapacity(row.Level + 1) : 4);
                                    Assert.AreEqual(expected, button.parent.Q<Label>(className: "row-value").text, at);
                                }
                                if (Balance.IsTrail(f))
                                    Assert.AreEqual(DisplayStyle.None, root.Q("etat-neige").resolvedStyle.display, at);
                                foreach (var label in root.Query<Label>().ToList())
                                    if (label.worldBound.width > 0 && label.worldBound.height > 0 && label.isElided)
                                        Assert.Fail(at + " texte tronqué " + label.text);
                            }
                        }

                        foreach (var sim in new[] { buses, noFare, max })
                        {
                            host.Simulation = sim;
                            hud.Refresh();
                            hud.ShowBusStop();
                            foreach (var axis in new[] { UpgradeAxis.Shuttle, UpgradeAxis.SchoolBus, UpgradeAxis.BusRate })
                            {
                                hud.SelectAxis(axis);
                                yield return Layout();
                                Assert.AreEqual(axis, hud.SelectedAxis);
                                Assert.AreEqual(DisplayStyle.None, root.Q(className: "offer-copy").resolvedStyle.display);
                                Assert.AreEqual(DisplayStyle.None, root.Q(className: "advice").resolvedStyle.display);
                                var buy = root.Q("ameliorer");
                                var offer = new HudRowInfo(sim, axis);
                                Assert.AreEqual(sim == buses, offer.Available);
                                Assert.AreEqual(sim == max, offer.Complete);
                                Assert.AreEqual(sim == noFare, offer.Insufficient);
                                Assert.IsEmpty(buy.Q<Label>(className: "purchase-shortfall").text);
                                Assert.AreEqual(DisplayStyle.None, buy.Q<Label>(className: "purchase-shortfall").resolvedStyle.display);
                                if (offer.Insufficient)
                                {
                                    Assert.IsTrue(buy.ClassListContains("muted"));
                                    Assert.IsFalse(buy.focusable);
                                    var fare = buy.Q<Label>(className: "purchase-value");
                                    Assert.AreEqual(offer.Price, fare.text);
                                    Assert.AreNotEqual(DisplayStyle.None, fare.resolvedStyle.display);
                                }
                            }
                        }
                        var trial = Station();
                        host.Simulation = trial;
                        hud.Refresh();
                        hud.ShowService(Facility.Luge);
                        yield return Layout();
                        var targetButton = root.Q("ameliorer");
                        var before = targetButton.worldBound;
                        var status = root.Q<Label>(className: "advice");
                        Assert.AreEqual(DisplayStyle.None, status.resolvedStyle.display);
                        Assert.IsTrue(hud.BeginUpgrade(now));
                        trial.Activity(Facility.Luge).lost++;
                        yield return Layout();
                        Assert.AreEqual(before, targetButton.worldBound);
                        Assert.AreEqual(DisplayStyle.None, status.resolvedStyle.display);
                        hud.EndUpgrade(false);
                        yield return Layout();
                        Assert.AreEqual("Visiteurs perdus : file pleine · 1", status.text);
                        Assert.AreEqual(DisplayStyle.Flex, status.resolvedStyle.display);

                        hud.ShowService(Facility.Turquoise);
                        yield return Layout();
                        Assert.IsTrue(hud.BeginUpgrade(now));
                        yield return Layout();
                        var guide = root.Q<Label>(className: "seat-gesture");
                        Assert.AreEqual("Relâche pour\narrêter", guide.text);
                        Assert.IsFalse(guide.isElided);
                        hud.EndUpgrade(false);
                        trial.CancelPending();
                        var test = MassifTrial.Create(-1, 1);
                        while (test.Level(Facility.Turquoise) < 99)
                            Buy(test, Facility.Turquoise, UpgradeAxis.Primary);
                        host.Simulation = test;
                        hud.Refresh();
                        hud.ShowService(Facility.Turquoise);
                        yield return Layout();
                        guide = root.Q<Label>(className: "seat-gesture");
                        Assert.AreEqual("Nouvel appui\npour le palier", guide.text);
                        Assert.IsFalse(guide.isElided);
                        Assert.Greater(guide.worldBound.width, 0);
                        Assert.LessOrEqual(guide.worldBound.xMax, root.Q("fermer").worldBound.xMin);
                        var seat = root.Q("ameliorer");
                        var atMilestone = seat.worldBound;
                        Assert.IsTrue(hud.BeginUpgrade(now));
                        yield return Layout();
                        test.Step(StationSimulation.StepSeconds);
                        Assert.AreEqual(100, test.Level(Facility.Turquoise));
                        yield return Layout();
                        Assert.AreEqual(atMilestone, seat.worldBound);
                        hud.EndUpgrade(false);
                        yield return Layout();
                        Assert.AreEqual(DisplayStyle.Flex, root.Q(className: "advice").resolvedStyle.display);
                    }
                }
                finally
                {
                    go.SetActive(false);
                    Object.Destroy(go);
                    panel.targetTexture = null;
                    Object.Destroy(panel);
                    target.Release();
                    Object.Destroy(target);
                }
                yield return null;
            }
        }

        static void ConfigureFourthCounter(StationSimulation sim, int gate)
        {
            const Facility f = Facility.Tickets;
            for (int n = 2; n <= 4; n++)
            {
                sim.Request(sim.Offer(f));
                for (int t = 0; t < 4 * Balance.Hz && sim.GateCount < n; t++)
                    sim.Step(StationSimulation.StepSeconds);
                Assert.AreEqual(n, sim.GateCount);
            }
            for (int n = 2; n <= 398; n++)
            {
                sim.Request(sim.Offer(f, UpgradeAxis.Fare, gate));
                sim.Step(StationSimulation.StepSeconds);
                Assert.IsTrue(sim.LastAccepted, sim.LastReason);
            }
        }

        static void Hover(VisualElement button, bool over)
        {
            // Le panneau calcule les vraies cibles de l'entrée et de la sortie.
            // PointerEnterEvent et PointerLeaveEvent dépendent de ce mouvement.
            var point = over ? button.worldBound.center : button.parent.worldBound.center;
            var panel = button.panel;
            Assert.AreEqual(over, panel.Pick(point) == button, "Point de survol " + point);
            using var move = PointerMoveEvent.GetPooled(new Event { type = EventType.MouseMove, mousePosition = point });
            panel.visualTree.SendEvent(move);
        }

        static void Click(VisualElement button)
        {
            var e = new Event { type = EventType.MouseDown, button = 0, mousePosition = button.worldBound.center };
            using (var down = PointerDownEvent.GetPooled(e)) button.SendEvent(down);
            e.type = EventType.MouseUp;
            using (var up = PointerUpEvent.GetPooled(e)) button.SendEvent(up);
        }

        static void Price(VisualElement button, string expected, string title, string current)
        {
            var row = button.parent;
            var name = row.Q<Label>(className: "row-name");
            var value = row.Q<Label>(className: "row-value");
            Assert.AreEqual(title, name.text);
            Assert.AreEqual(current, value.text);
            Assert.IsNull(row.Q(className: "unit-price"));
            Assert.IsNull(row.Q(className: "repeat-price"));
            Assert.AreEqual(expected, button.Q<Label>(className: "cost").text);
            foreach (var label in new[] { name, value })
            {
                Assert.IsFalse(label.isElided, label.text);
                Assert.Greater(label.worldBound.width, 0, label.text);
            }
            Assert.IsFalse(name.worldBound.Overlaps(value.worldBound), "Nom et valeur superposés");
            Assert.LessOrEqual(value.worldBound.xMax, button.worldBound.xMin - 2);
            Assert.GreaterOrEqual(button.worldBound.center.x - value.worldBound.xMax, 34f);
        }

        [UnityTest]
        public IEnumerator M25_SurvolClicEtLeveeDesSiegesEtDuQuatriemeGuichet()
        {
            foreach (var size in new[] { new Vector2Int(320, 568), new Vector2Int(360, 640), new Vector2Int(390, 844) })
            {
                var panel = Object.Instantiate(AssetDatabase.LoadAssetAtPath<PanelSettings>("Assets/Snowlift/UI/Station.asset"));
                var target = new RenderTexture(size.x, size.y, 24);
                target.Create();
                panel.targetTexture = target;
                // À 320, exercer 320 unités utiles sans rééchelonnement.
                if (size.x == 320) { panel.scaleMode = PanelScaleMode.ConstantPixelSize; panel.scale = 1; }
                var go = new GameObject("Lecture des prix");
                go.SetActive(false);
                var doc = go.AddComponent<UIDocument>();
                doc.panelSettings = panel;
                go.SetActive(true);
                try
                {
                    yield return null;
                    foreach (bool large in new[] { false, true })
                    {
                        var host = new Host();
                        var sim = host.Simulation;
                        int gate = StationLayout.GateIndex(3);
                        ConfigureFourthCounter(sim, gate);
                        using var hud = new ValleyHud(doc, host) { LargeText = large };
                        var root = doc.rootVisualElement;
                        IEnumerator Settle()
                        {
                            for (int i = 0; i < 4; i++)
                            {
                                hud.Update(Time.unscaledTimeAsDouble);
                                hud.Refresh();
                                yield return null;
                            }
                        }
                        foreach (bool tickets in new[] { false, true })
                        {
                            var service = tickets ? Facility.Tickets : Facility.Turquoise;
                            var axis = tickets ? UpgradeAxis.Fare : UpgradeAxis.Primary;
                            int unit = tickets ? gate : 0;
                            hud.ShowService(service, tickets ? gate : -1);
                            if (tickets) hud.SelectAxis(axis, gate);
                            yield return Settle();
                            if (!tickets)
                            {
                                var hint = root.Q<Label>(className: "seat-gesture");
                                Assert.IsNotNull(hint);
                                Assert.AreEqual(DisplayStyle.None, hint.resolvedStyle.display);
                                Assert.IsEmpty(hint.text);
                                Assert.IsNull(root.Q(className: "capacity"));
                                foreach (var style in new[] { "offer-copy", "advice" })
                                {
                                    var line = root.Q<Label>(className: style);
                                    Assert.AreEqual(DisplayStyle.None, line.resolvedStyle.display);
                                    Assert.IsEmpty(line.text);
                                }
                                string detail = root.Q("ameliorer").parent.Q(className: "row-select").tooltip;
                                StringAssert.Contains("3 places au niv. 100\nGros palier : 30\u202f000 pièces", detail);
                                StringAssert.Contains("Confort · +0,10 à l’arrivée", detail);
                            }
                            var button = root.Q("ameliorer");
                            var origin = button.worldBound;
                            Assert.AreSame(button, root.panel.Pick(origin.center));
                            string name = tickets ? "Guichet 4" : "Sièges";
                            string current = button.parent.Q<Label>(className: "row-value").text;
                            Hover(button, true);
                            yield return Settle();
                            Price(button, tickets ? "37\u202f500" : "20", name, current);
                            Click(button);
                            Assert.IsTrue(sim.Pending);
                            sim.Step(StationSimulation.StepSeconds);
                            yield return Settle();
                            Assert.AreEqual(tickets ? 399 : 2, sim.Level(service, axis, unit));
                            Price(button, tickets ? "38\u202f000" : "21", name, tickets ? "629,75" : "2 places");
                            Assert.AreEqual(origin, button.worldBound, "La cible a bougé sous la souris");
                            Hover(button, false);
                            yield return Settle();
                            Assert.IsNull(button.parent.Q(className: "repeat-price"));
                            Assert.AreEqual(tickets ? "629,75" : "2 places", button.parent.Q<Label>(className: "row-value").text);
                            if (tickets)
                            {
                                Hover(button, true);
                                Click(button);
                                sim.Step(StationSimulation.StepSeconds);
                                yield return Settle();
                                Assert.AreEqual(400, sim.Level(service, axis, unit));
                                Assert.IsNull(button.parent.Q(className: "repeat-price"), "Prix résiduel au maximum");
                            }
                        }
                    }
                }
                finally
                {
                    go.SetActive(false);
                    Object.Destroy(go);
                    panel.targetTexture = null;
                    Object.Destroy(panel);
                    target.Release();
                    Object.Destroy(target);
                }
                yield return null;
            }
        }
    }
}
#endif
