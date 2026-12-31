#if UNITY_EDITOR || PARK_REVIEW
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon.Park
{
    public sealed partial class ParkReview
    {
        // Use the real clock, visitor transitions and HUD on a disposable profile.
        // No dependence on which upgrade happens to be affordable at the opening.
        static ParkState WorksState(ParkSpec site) => new ParkState
        {
            site = site.id, tick = 200, zones = site.zones.Length, nextCarAt = long.MaxValue,
            hintSeen = true, goal = site.goals?.Length ?? 0, coins = site.startingCoins,
            facilities = Array.ConvertAll(site.facilities, f => new FacilityState { id = f.id, level = f.openLevel })
        };

        static ParkSession FacilityWorks(ParkSpec site, int i, out Visitor guest)
        {
            var state = WorksState(site);
            var f = site.facilities[i];
            var place = state.facilities[i];
            place.level = 1;
            place.finishAt = state.tick + 10;
            // CyclesPendantTravaux: a partial group already seated when the timer expires.
            guest = new Visitor {
                id = ++state.nextVisitor, goal = i, slot = 0, level = 1, paid = true, wants = 1,
                from = f.door, to = f.door, epoch = state.zones, since = state.tick - 10,
                phase = f.batch ? Phase.Seated : Phase.Ride
            };
            if (f.batch) place.boardAt = guest.since;
            else guest.until = guest.since + Math.Max(1, Mathf.RoundToInt(f.levels[0].seconds * ParkSession.Hz));
            // Even the shortest single service must still be in progress at the deadline.
            if (!f.batch) place.finishAt = state.tick + 1;
            state.visitors.Add(guest);
            var sim = new ParkSession(site, state);
            long stop = sim.Tick + 240 * ParkSession.Hz;
            while ((sim.Tick <= place.finishAt || guest.phase == Phase.Seated) && sim.Tick < stop) sim.Step();
            return sim;
        }

        static ParkSession ParkingWorks(ParkSpec site, out bool shuttle)
        {
            var levels = site.parking.levels;
            int k = Array.FindIndex(levels, 0, levels.Length - 1, l => l.shuttleSeats > 0);
            shuttle = k >= 0;
            if (shuttle)
            {
                // Navettes: the extension is due at the first tick of the stop.
                var state = WorksState(site);
                state.parkingLevel = k + 1;
                int period = Mathf.RoundToInt(levels[k].shuttleSeconds * ParkSession.Hz);
                state.tick = Math.Max(state.tick, period);
                state.shuttleAt = state.tick + 1 - period;
                int quay = site.parking.shuttleNode;
                for (int n = 0; n <= levels[k].shuttleSeats; n++)
                    state.visitors.Add(new Visitor {
                        id = ++state.nextVisitor, phase = Phase.Shuttle, goal = ParkSession.Depart,
                        leaving = true, paid = true, from = quay, to = quay, epoch = 1, along = n * .62f
                    });
                var sim = new ParkSession(site, state);
                state.parkingAt = state.tick + 1;
                sim.Step();
                sim.Step();
                return sim;
            }

            // Without a shuttle, an unchanged route can legitimately open immediately.
            // Look for an actual arriving car whose route has to clear first.
            for (int n = 1; n < levels.Length; n++)
            {
                var state = WorksState(site);
                state.parkingLevel = n;
                state.nextCarAt = state.tick + 1;
                var sim = new ParkSession(site, state);
                long stop = sim.Tick + 10 * ParkSession.Hz;
                while (state.cars.Count == 0 && sim.Tick < stop) sim.Step();
                if (state.cars.Count == 0) continue;
                state.nextCarAt = long.MaxValue;
                state.parkingAt = sim.Tick + 1;
                sim.Step();
                sim.Step();
                if (state.parkingAt != 0) return sim;
            }
            return null;
        }

        IEnumerator ReviewWorks()
        {
            if (game.Maximum || Hud.IsOpen) { Fault("Travaux · profil normal et carte requis"); yield break; }
            var profile = game.Session;
            var site = profile.Site;
            var center = game.View.Center;
            var limits = game.View.Limits;
            float width = game.View.Width, speed = game.Speed;
            int i = Array.FindIndex(site.facilities, f => f.batch && f.role == "activity" &&
                f.levels.Length > 1 && f.levels[0].slots > 1);
            if (i < 0) i = Array.FindIndex(site.facilities, f => f.role != "entrance" && f.levels.Length > 1);
            try
            {
                game.Speed = 0;
                foreach (bool parking in new[] { false, true })
                {
                    if (!parking && i < 0) continue;
                    bool shuttle = false, batch = !parking && site.facilities[i].batch;
                    Visitor guest = null;
                    var sim = parking ? ParkingWorks(site, out shuttle) : FacilityWorks(site, i, out guest);
                    if (sim == null) continue;
                    string kind = parking ? "parking" : "installation", key = "travaux_" + kind + "_";
                    int limit = parking ? site.parking.levels.Length : site.facilities[i].levels.Length;
                    int level = parking ? sim.State.parkingLevel : 1;
                    // A zero balance could leave the button disabled even after opening.
                    if (level + 1 < limit)
                        sim.State.coins = parking ? site.parking.levels[level + 1].cost : site.facilities[i].levels[level + 1].cost;
                    long start = sim.Tick;
                    int faults = report.defauts.Count;
                    Value(key + "niveau", level);
                    Value(key + "limite", limit);
                    Value(key + (parking ? "navette" : "cycle"), shuttle || batch ? 1 : 0);
                    if (parking ? sim.State.parkingAt == 0 || sim.Tick <= sim.State.parkingAt ||
                            (shuttle ? !sim.Shuttle(sim.Tick * ParkSession.StepSeconds, out _) : sim.State.cars.Count == 0)
                        : guest.phase != Phase.Ride || sim.Active(i) != 1 || !sim.State.facilities[i].draining)
                        Fault(kind + " · occupation après échéance non reproduite");

                    game.ReviewQueue(sim);
                    if (parking) game.SelectParking(); else game.Select(i);
                    yield return new WaitForSecondsRealtime(.42f);
                    yield return Settle();
                    CheckWorks(sim, parking ? -1 : i, level, limit, key + "attente_pct",
                        parking ? "Voie occupée" : batch ? "Fin du tour" : "Derniers clients");
                    yield return Shot("3-travaux-" + kind);

                    long stop = start + 240 * ParkSession.Hz;
                    if (!parking)
                    {
                        while (guest.phase == Phase.Ride && sim.Tick < stop) sim.Step();
                        if (guest.phase != Phase.Leave || sim.Active(i) != 0 || !sim.State.facilities[i].draining)
                            Fault("Installation · sortie du dernier client non reproduite");
                        // The first step can still show the passenger seated.
                        // Keep some of the path ahead, but show an actual exit.
                        var end = site.nodes[site.facilities[i].leave];
                        Vector3 towards = new Vector3(end.x, 0, end.z);
                        while (guest.phase == Phase.Leave && guest.along < 1.8f &&
                               Vector3.Distance(sim.Where(guest).At.V(), towards) > .5f && sim.Tick < stop)
                            sim.Step();
                        if (guest.phase != Phase.Leave || !sim.Building(i))
                            Fault("Installation · la sortie est terminée trop tôt");
                        game.World.Crowd.Capture(sim);
                        yield return new WaitForSecondsRealtime(.32f);
                        CheckWorks(sim, i, level, limit, key + "sortie_pct", "Derniers clients");
                        yield return Shot("3-travaux-sortie");
                    }
                    while ((parking ? sim.State.parkingAt != 0 : sim.Building(i)) && sim.Tick < stop) sim.Step();
                    if (parking ? sim.State.parkingAt != 0 || shuttle && sim.Shuttle(sim.Tick * ParkSession.StepSeconds, out _)
                        : sim.Building(i) || guest.phase == Phase.Leave || sim.State.facilities[i].draining)
                        Fault(kind + " · libération incomplète");
                    Value(key + "pas", sim.Tick - start);
                    game.World.Crowd.Capture(sim);
                    yield return new WaitForSecondsRealtime(.32f);
                    yield return Settle();
                    CheckWorks(sim, parking ? -1 : i, level + 1, limit, key + "fin_pct", null);
                    yield return Shot("3-travaux-" + kind + "-fin");
                    yield return Reachable("travaux · " + kind + " terminé", false);
                    game.ReviewQueue(null);
                    if (report.defauts.Count == faults)
                        Checked($"Travaux · {kind} · attente à 99 % puis niveau {level + 1} / {limit}");
                }
            }
            finally
            {
                if (game.Maximum) game.ReviewQueue(null);
                game.Speed = speed;
                game.View.Limits = limits;
                game.View.Aim(center, width, true);
            }
            if (game.Session != profile || Hud.IsOpen) Fault("Travaux · profil ou écran non restauré");
            yield return null;
        }

        // The build clock goes to 100 %, but the released row represents level / limit.
        void CheckWorks(ParkSession sim, int i, int level, int limit, string key, string reason)
        {
            bool parking = i < 0, works = reason != null;
            var offer = parking ? sim.Quote(Upgrade.Parking, 0) : sim.Quote(Upgrade.Level, i);
            float progress = parking ? sim.ParkingBuildProgress : sim.BuildProgress(i);
            if (offer.Level != level || offer.Available != (!works && level < limit) ||
                !Mathf.Approximately(progress, works ? .99f : 1f))
                Fault(key + " · niveau, offre ou minuterie incorrects");
            var row = Hud.Sheet?.Q<VisualElement>("ligne-upgrade-0");
            var gauge = row?.Q<VisualElement>("progression-0");
            var fill = gauge?.Q<VisualElement>(className: "fill");
            var title = gauge?.Q<Label>(className: "level-text");
            var count = gauge?.Q<Label>(className: "level-count");
            var buy = Find("upgrade-0");
            var verb = buy?.Q<Label>(className: "purchase-action");
            if (Hud.Current != (parking ? ParkHud.Page.Parking : ParkHud.Page.Facility) || !parking && Hud.Selection != i ||
                fill == null || !Shown(fill) || title == null || !Shown(title) || count == null || !works && !Shown(count) ||
                verb == null || !Shown(verb))
            {
                Fault(key + " · fiche, jauge ou commande introuvable");
                return;
            }
            var width = fill.style.width.value;
            Value(key, width.value);
            float expected = works ? 99f : level * 100f / limit;
            if (width.unit != LengthUnit.Percent || !(Mathf.Abs(width.value - expected) < .05f) ||
                !(Mathf.Abs(fill.worldBound.width - gauge.worldBound.width * expected / 100) < 2) ||
                gauge.ClassListContains("in-progress") != works || gauge.ClassListContains("full") != (level == limit))
                Fault($"{key} · jauge à {width}, attendu {expected} %");
            if (title.text != (reason ?? "Niv. " + level) || count.text != (works ? "" : $"{level} / {limit}"))
                Fault($"{key} · indication inattendue « {title.text} {count.text} »");
            if (buy.Available != offer.Available || buy.ClassListContains("busy") != works ||
                verb.text != (works ? "En cours" : level == limit ? "Maximum" : "Améliorer"))
                Fault($"{key} · bouton incohérent « {verb.text} »");
        }
    }
}
#endif
