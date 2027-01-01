using System;
using System.Collections.Generic;
using NUnit.Framework;
using static Snowlift.StationSimulation;

namespace Snowlift.Tests
{
    public sealed class HudLiftCapacityTests
    {
        static void Buy(StationSimulation game, Facility line)
        {
            var offer = game.Offer(line);
            Assert.IsTrue(offer.CanBuy, offer.Reason);
            game.Request(offer);
            game.Step(StepSeconds);
            Assert.IsTrue(game.LastAccepted, game.LastReason);
        }

        static void Until(StationSimulation game, Func<bool> test)
        {
            long end = game.Tick + 180 * Balance.Hz;
            while (!test() && game.Tick < end) game.Step(StepSeconds);
            Assert.IsTrue(test(), "Délai dépassé");
        }

        static StationSimulation UpperValley()
        {
            var start = new StationSimulation(seedStation: false, unlimited: true) { ArrivalsEnabled = false };
            var save = start.Export();
            save.seasonRuns[0] = save.runs[0] = 42;
            save.seasonRuns[1] = save.runs[1] = 8;
            for (int i = 0; i < 3; i++) save.active[i] = save.levels[i] = 2;
            var game = StationSimulation.Restore(save);
            Buy(game, Facility.Season);
            foreach (var trail in new[] { Facility.Red, Facility.Black })
            {
                Buy(game, trail);
                Until(game, () => game.ActiveLevel(trail) != 0);
            }
            return game;
        }

        [Test] public void M13_Cent_LaCommandeNeRemplacePasLaCapaciteEnLigne()
        {
            const Facility line = Facility.Turquoise;
            var game = new StationSimulation(unlimited: true);
            // Rejouer les achats de Geste30 jusqu’à la photo Cent, image 173 à 30 i/s.
            int[] first = { 40, 45, 49, 53, 56, 59, 61, 63, 65, 67, 68, 70, 71, 73, 74, 75, 76,
                            78, 79, 80, 81, 82, 83, 84 };
            for (int level = 2; level <= 100; level++)
            {
                int tick = level <= 25 ? first[level - 2] : 90 + level - 26 + 5 * ((level - 26) / 25);
                while (game.Tick < tick - 1) game.Step(StepSeconds);
                Buy(game, line);
            }
            Assert.AreEqual(174, game.Tick);
            var fleet = new HudLiftCapacity(game, line);
            Assert.AreEqual(3, fleet.Target);
            // Sur la version récente, un siège vide déjà sous le capot peut
            // être remplacé pendant le pas de l’achat. Lire le parc physique.
            int installed = 0;
            foreach (var chair in game.Chairs)
                if (chair.Lift == 0 && chair.Capacity == 3) installed++;
            Assert.LessOrEqual(installed, 1);
            Assert.AreEqual(installed, fleet.Equipped);
            var row = new HudRowInfo(game, line, 0);
            var page = new HudPageInfo(game, line, row);
            Assert.AreEqual("4 places au niveau 200", page.Quality);
            Assert.AreEqual("4 places au niv. 200\nGros palier : 300\u202f000 pièces", page.Preview);
            Assert.AreEqual("Pose des places en gare", page.Hint);
            Assert.AreEqual("Places", page.First.Name);
            Assert.AreEqual(installed == 0 ? "2" : "2–3", page.First.Value);
            Assert.AreEqual("Cible 3 places", row.Value);
            Assert.AreEqual("980", row.Price);
            Assert.AreEqual("25 / 25", row.Count);
            Assert.AreEqual("Améliorer", row.Action);
            Until(game, () => new HudLiftCapacity(game, line).Equipped == 1);
            game = StationSimulation.Restore(game.Export());
            var mixed = new HudLiftCapacity(game, line);
            Assert.AreEqual("2–3", mixed.OnLine);
            Assert.AreEqual("Pose des places en gare", mixed.Progress(true));
            for (int i = 1; i < 3; i++)
            {
                var other = new HudRowInfo(game, line, i);
                var card = new HudPageInfo(game, line, other);
                Assert.AreEqual(other.Forecast, card.Preview);
                Assert.AreEqual("2–3", card.First.Value);
                Assert.AreEqual("Cible 3 places", card.Hint);
                Assert.AreEqual("Tarif", card.Third.Name);
                Assert.AreEqual("En file", card.Fourth.Name);
            }
            Until(game, () => new HudLiftCapacity(game, line).Equipped == 6);
            row = new HudRowInfo(game, line, 0);
            page = new HudPageInfo(game, line, row);
            Assert.IsFalse(page.LiftChanging);
            Assert.AreEqual("3", page.First.Value);
            Assert.AreEqual("3 places", row.Value);
            StringAssert.Contains("4 places", page.Preview);
            StringAssert.Contains("200", page.Preview);
        }

        [Test] public void M13_CapaciteDesTroisLignes_EtModelesSansPlaceSupplementaire()
        {
#if BENCH
            var displays = new HashSet<string>();
#endif
            void Read(StationSimulation game, Facility line)
            {
                var state = new HudLiftCapacity(game, line);
                int lift = (int)line - (int)Facility.Turquoise;
                int equipped = 0;
                foreach (var c in game.Chairs)
                    if (c.Lift == lift && c.Capacity == state.Target) equipped++;
                Assert.AreEqual(equipped, state.Equipped);
                Assert.AreEqual(game.FleetSize(lift), state.Fleet);
                Assert.AreEqual(game.UpdatedChairs(lift), state.Updated);
                for (int index = 0; index < 3; index++)
                {
                    var row = new HudRowInfo(game, line, index);
                    var page = new HudPageInfo(game, line, row);
                    Assert.AreEqual("Places", page.First.Name);
                    Assert.AreEqual(state.OnLine, page.First.Value);
                    Assert.AreEqual(state.Installing, page.LiftChanging);
                    if (index == 0 && state.ChangingSize)
                        Assert.AreEqual(line == Facility.Turquoise ? row.Forecast : state.Order, page.Preview);
                    if (state.Installing) Assert.AreEqual(state.Progress(index == 0), page.Hint);
                    if (index > 0) Assert.AreEqual(row.Forecast, page.Preview);
#if BENCH
                    displays.Add(string.Join("\t", line, row.Axis, row.Unit, row.Level, page.Name, page.Quality,
                        page.Preview, page.Hint, page.First.Value, page.Second.Value, page.Third.Value, page.Fourth.Value,
                        row.Name, row.Value, row.Caption, row.Count, row.Action, row.Price, row.Building, page.Current,
                        page.RankCount, page.First.Name, page.Second.Name, page.Third.Name, page.Fourth.Name));
#endif
                }
            }

            var lower = new StationSimulation(seedStation: false, unlimited: true) { ArrivalsEnabled = false };
            var upper = UpperValley();
            foreach (var line in new[] { Facility.Turquoise, Facility.Orange, Facility.Violet })
            {
                bool turquoise = line == Facility.Turquoise;
                var game = turquoise ? lower : upper;
                int lift = (int)line - (int)Facility.Turquoise;
                int[] orders = turquoise ? new[] { 25, 50, 75, 100, 200, 300, 400 } : new[] { 2, 3 };
                Read(game, line);
                foreach (var level in orders)
                {
                    while (game.Level(line) < level) Buy(game, line);
                    var current = new HudLiftCapacity(game, line);
                    bool newSize = !turquoise || level == 100 || level == 200 || level == 300;
                    Assert.AreEqual(newSize, current.ChangingSize);
                    Assert.IsTrue(current.ChangingModel);
                    if (!newSize)
                    {
                        Assert.AreEqual(current.Fleet, current.Equipped);
                        Assert.IsEmpty(current.Progress(true));
                        Assert.IsEmpty(current.Progress(false));
                    }
                    Read(game, line);
                    while (current.Updated < current.Fleet)
                    {
                        int old = current.Updated;
                        Until(game, () => game.UpdatedChairs(lift) > old);
                        current = new HudLiftCapacity(game, line);
                        Read(game, line);
                    }
                    Assert.IsFalse(current.Installing);
                    Assert.AreEqual(current.Target, current.Smallest);
                    Assert.AreEqual(current.Target, current.Largest);
                }
            }
#if BENCH
            System.IO.File.WriteAllLines(System.IO.Path.Combine(AppContext.BaseDirectory, "HudCapacity.tsv"), displays);
#endif
        }

        [Test] public void M13_CommandesSuccessives_LesSiegesExpressEtSixPlacesRestentDistincts()
        {
            const Facility line = Facility.Turquoise;
            var game = new StationSimulation(seedStation: false, unlimited: true) { ArrivalsEnabled = false };
            while (game.Level(line) < 300) Buy(game, line);
            Until(game, () => new HudLiftCapacity(game, line).Equipped >= 2);
            while (game.Level(line) < 400) Buy(game, line);
            var state = new HudLiftCapacity(game, line);
            Assert.Greater(state.Equipped, state.Updated);
            var page = new HudPageInfo(game, line, new HudRowInfo(game, line, 0));
            Assert.AreEqual("Pose des places en gare", page.Hint);
            Assert.AreEqual("Niveau 400 · Express", page.Quality);
            Assert.AreEqual("2–6", page.First.Value);
            Until(game, () => game.UpdatedChairs(0) == 6);
            Assert.AreEqual("6", new HudLiftCapacity(game, line).OnLine);
        }
    }
}
