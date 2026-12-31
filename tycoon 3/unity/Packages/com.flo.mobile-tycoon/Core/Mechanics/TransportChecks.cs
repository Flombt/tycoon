using System;
using System.Collections.Generic;
using System.Linq;

namespace MobileTycoon.Mechanics
{
    [Serializable]
    public sealed class TransportResult
    {
        public readonly string Id;
        public readonly bool Passed;
        public readonly string Evidence;

        internal TransportResult(string id, bool passed, string evidence)
        {
            Id = id;
            Passed = passed;
            Evidence = evidence;
        }
    }

    /// <summary>Two short, deterministic acceptance replays per mechanism. They use the player simulation.</summary>
    public static class TransportChecks
    {
        const int Hz = TransportPrototype.TicksPerSecond;

        public static IReadOnlyList<TransportResult> Run(string mode) => mode switch
        {
            "marina" => new[] { Check("chenal-pontons", YachtChannel), Check("retour-location", () => YachtPayment() + CafePayment(mode)) },
            "ferroviaire" => new[] { Check("voie-unique", SingleTrack), Check("double-voie", () => DoubleTrack() + CafePayment(mode)) },
            "aeroport" => new[] { Check("piste-et-portes", RunwayAndGates), Check("rotation-escale", () => GroundCrew() + CafePayment(mode)) },
            _ => throw new ArgumentException("Mécanique inconnue", nameof(mode))
        };

        static TransportResult Check(string id, Func<string> run)
        {
            try { return new TransportResult(id, true, run()); }
            catch (InvalidOperationException failure) { return new TransportResult(id, false, failure.Message); }
        }

        static TransportPrototype Fixture(string mode, int demand)
        {
            var run = TransportPrototype.Create(mode);
            run.DemandLimit = demand;
            return run;
        }

        static void Need(bool condition, string problem)
        {
            if (!condition) throw new InvalidOperationException(problem);
        }

        static void Buy(TransportPrototype run, TransportUpgrade upgrade)
        {
            int before = run.Coins;
            Need(run.Buy(upgrade), $"Achat indisponible au pas {run.Tick}");
            Need(!run.Buy(upgrade), $"Achat répété accepté au pas {run.Tick}");
            Need(run.Coins == before - run.Cost(upgrade), $"Prix débité plusieurs fois au pas {run.Tick}");
        }

        static void Advance(TransportPrototype run, int seconds, Action<TransportPrototype> measure = null)
        {
            int end = run.Tick + seconds * Hz;
            while (run.Tick < end)
            {
                run.Step();
                Need(run.Accepted == run.Waiting + run.Delivered + run.Poses.Sum(p => p.Passengers),
                    $"Demande perdue ou doublée au pas {run.Tick}");
                Need(run.Coins == 24 + run.Revenue + run.CafeRevenue - run.Spent, $"Solde incohérent au pas {run.Tick}");
                Need(run.CafeOrders == run.CafeQueue + run.CafeSales && run.CafeOrders <= run.Accepted,
                    $"Commande perdue ou doublée au pas {run.Tick}");
                Need(run.CafeRevenue >= run.CafeSales && run.CafeRevenue <= run.CafeSales * run.CafePrice,
                    $"Montant du café incohérent au pas {run.Tick}");
                Need(run.Poses.Select(p => p.Id).Distinct().Count() == run.Poses.Count, $"Véhicule dupliqué au pas {run.Tick}");
                measure?.Invoke(run);
            }
        }

        static void AllServed(TransportPrototype run, int expected, int revenue)
        {
            Need(run.Accepted == expected && run.Waiting == 0 && run.Delivered == expected,
                $"{run.Delivered} servis et {run.Waiting} en attente sur {expected} attendus");
            Need(run.CorridorUses == 0 && run.Poses.All(p => p.Passengers == 0), "Trajet ou contrat encore réservé");
            Need(run.Revenue == revenue, $"Recette {run.Revenue}, attendu {revenue}");
            Need(run.CafeQueue == 0 && run.CafeRevenue == run.CafeOrders, "Commande du café non soldée au tarif initial");
        }

        static string CafePayment(string mode)
        {
            // First wave at tick 1. Rail admits a group at each end, followed
            // by a single group at the next wave. Refused requests earn nothing.
            int initial = mode == "ferroviaire" ? 2 : 1, total = initial + 1;
            int demand = mode == "ferroviaire" ? 9 : 2;
            var before = Fixture(mode, demand);
            var after = Fixture(mode, demand);
            Advance(before, 8);
            Advance(after, 1);
            Need(after.CafeQueue == initial && after.CafeRevenue == 0 && after.Coins == 24, "Encaissement anticipé du café");
            Buy(after, TransportUpgrade.Cafe);
            Advance(after, 7, run =>
            {
                if (run.Tick <= 45) Need(run.CafeSales == 0, "Café encaissé avant la fin de la préparation");
                if (run.Tick == 46) Need(run.CafeSales == 1 && run.CafeRevenue == 1, "Premier plateau au mauvais prix");
                if (initial == 2 && run.Tick == 91) Need(run.CafeSales == 2 && run.CafeRevenue == 2, "Prix modifié dans la file");
            });
            Need(before.CafeSales == total && after.CafeSales == total && after.CafeQueue == 0, "Commande du café en double ou oubliée");
            Need(before.CafeRevenue == total && after.CafeRevenue == total + 1, "Le tarif doit changer à la prochaine commande");
            Need(before.Revenue == 0 && after.Revenue == 0, "Vente de boissons confondue avec un trajet");
            var empty = Fixture(mode, 0);
            Buy(empty, TransportUpgrade.Capacity);
            Need(!empty.Buy(TransportUpgrade.Cafe), "Café amélioré sans solde");
            Advance(empty, 8);
            Need(empty.Coins == 0 && empty.CafeOrders == 0, "Vente fictive sans arrivée");
            return $" Café en 8 s, {total} ventes et {after.CafeRevenue} pièces après hausse du tarif contre {before.CafeRevenue} sans achat.";
        }

        static string YachtChannel()
        {
            var run = Fixture("marina", 5);
            Buy(run, TransportUpgrade.Capacity);
            bool returnWaited = false;
            var atSeaSince = new Dictionary<int, int>();
            Advance(run, 72, sim =>
            {
                int moving = sim.Poses.Count(p => p.Phase == TransportPhase.Outbound || p.Phase == TransportPhase.Inbound);
                Need(moving == sim.CorridorUses && moving <= 1, $"Chenal partagé au pas {sim.Tick}");
                foreach (var yacht in sim.Poses)
                {
                    if (yacht.Phase != TransportPhase.Travelling) { atSeaSince.Remove(yacht.Id); continue; }
                    if (!atSeaSince.TryGetValue(yacht.Id, out int arrived))
                    {
                        atSeaSince[yacht.Id] = sim.Tick;
                        continue;
                    }
                    returnWaited |= sim.Tick - arrived >= 4 * Hz && moving == 1;
                }
            });
            Need(returnWaited, "Aucun retour n’a attendu la libération du chenal");
            AllServed(run, 5, 50);
            return "Deux bateaux mobilisés, un seul dans le chenal, cinq retours et cinq locations encaissées.";
        }

        static string YachtPayment()
        {
            var normal = Fixture("marina", 3);
            var upgraded = Fixture("marina", 3);
            Buy(upgraded, TransportUpgrade.Cadence);
            int first = 0;
            Advance(upgraded, 60, sim =>
            {
                if (sim.Completed == 0) Need(sim.Revenue == 0, "Location encaissée avant le retour");
                if (first == 0 && sim.Completed > 0) first = sim.Tick;
                Need(sim.Revenue == sim.Completed * 10, $"Double crédit au pas {sim.Tick}");
            });
            AllServed(upgraded, 3, 30);
            Advance(normal, 60);
            Need(upgraded.Completed > normal.Completed, "L’entretien n’améliore pas la disponibilité");
            return $"Premier crédit de location au retour au pas {first}. Trois rotations avec entretien rapide, contre {normal.Completed} en 60 secondes sans achat.";
        }

        static void CheckJunctions(TransportPrototype run)
        {
            foreach (int side in new[] { -1, 1 })
            {
                int moving = run.Poses.Count(p => p.Phase == TransportPhase.Outbound && p.Direction == side ||
                                                  p.Phase == TransportPhase.Inbound && p.Direction == -side);
                Need(moving <= 1, $"Aiguillage partagé au pas {run.Tick}");
            }
        }

        static string SingleTrack()
        {
            var run = Fixture("ferroviaire", 24);
            var directions = new HashSet<int>();
            Advance(run, 81, sim =>
            {
                Need(sim.CorridorUses <= 1, $"Deux trains sur une voie au pas {sim.Tick}");
                CheckJunctions(sim);
                foreach (var train in sim.Poses.Where(p => p.Phase == TransportPhase.Travelling))
                    directions.Add(train.Direction);
            });
            Need(directions.SetEquals(new[] { -1, 1 }), "Un côté n’a jamais été desservi");
            AllServed(run, 24, 72);
            return "Les trains des deux sens ont attendu leur tour. 24 voyageurs livrés et 72 pièces encaissées.";
        }

        static string DoubleTrack()
        {
            var run = Fixture("ferroviaire", 24);
            Advance(run, 1);
            Need(run.CorridorUses == 1, "Le chantier doit commencer pendant un trajet");
            Buy(run, TransportUpgrade.Capacity);
            bool crossed = false;
            Advance(run, 64, sim =>
            {
                CheckJunctions(sim);
                var onTracks = sim.Poses.Where(p => p.Phase == TransportPhase.Travelling).ToArray();
                if (onTracks.Length != 2) return;
                Need(onTracks[0].Direction != onTracks[1].Direction, $"Deux trains dans le même sens au pas {sim.Tick}");
                Need(onTracks[0].From.EndsWith("-1", StringComparison.Ordinal) != onTracks[1].From.EndsWith("-1", StringComparison.Ordinal),
                    $"Les trains ont partagé la même voie au pas {sim.Tick}");
                crossed = true;
            });
            Need(crossed, "Aucun croisement sur la deuxième voie");
            AllServed(run, 24, 72);
            return "La voie ouverte en cours de trajet permet un croisement sur deux lignes distinctes. Les aiguillages restent exclusifs.";
        }

        static string RunwayAndGates()
        {
            var run = Fixture("aeroport", 4);
            Buy(run, TransportUpgrade.Capacity);
            bool bothGates = false;
            Advance(run, 82, sim =>
            {
                int moving = sim.Poses.Count(p => p.Phase == TransportPhase.Inbound || p.Phase == TransportPhase.Takeoff);
                Need(moving == sim.CorridorUses && moving <= 1, $"Piste partagée au pas {sim.Tick}");
                var stopped = sim.Poses.Where(p => p.Phase == TransportPhase.Servicing).Select(p => p.From).ToArray();
                Need(stopped.Distinct().Count() == stopped.Length, $"Porte partagée au pas {sim.Tick}");
                bothGates |= stopped.Length == 2;
            });
            Need(bothGates, "La seconde porte n’a pas absorbé de vol supplémentaire");
            AllServed(run, 4, 48);
            return "Deux avions aux portes, un seul mouvement sur la piste, quatre rotations et quatre crédits.";
        }

        static string GroundCrew()
        {
            var normal = Fixture("aeroport", 1);
            var upgraded = Fixture("aeroport", 1);
            Buy(upgraded, TransportUpgrade.Cadence);
            int FirstDeparture(TransportPrototype test)
            {
                int first = 0;
                Advance(test, 38, sim =>
                {
                    if (first == 0 && sim.Completed > 0) first = sim.Tick;
                    if (sim.Poses.Count > 0) Need(sim.Revenue == 0, "Vol encaissé avant le départ");
                });
                AllServed(test, 1, 12);
                Need(first > 0, "Vol immobilisé à l’escale");
                return first;
            }
            int slower = FirstDeparture(normal), faster = FirstDeparture(upgraded);
            Need(faster < slower, "L’équipe au sol n’accélère pas la rotation");
            return $"Premier vol terminé à {faster / (double)Hz:F1} s avec équipe au sol, contre {slower / (double)Hz:F1} s.";
        }
    }
}
