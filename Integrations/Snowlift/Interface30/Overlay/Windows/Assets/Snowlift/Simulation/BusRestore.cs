using System;
using UnityEngine;

namespace Snowlift
{
    public sealed partial class StationSimulation
    {
        // La version 7 raccourcit seulement l'épingle après la dépose.
        // On garde exactement l'abscisse avant le quai et le retour en ligne
        // droite. Pour le virage déplacé, conserver la fraction parcourue.
        void RealignCoach()
        {
            var c=Bus;
            if(c==null || c.state!=BusState.Leaving)return;
            var old=BusLayout.BuildPath(-1f);
            float d=c.distance;
            Require(d>=BusLayout.StopDistance && d<=old.Length && Valid(c.previousPosition) &&
                (old.Position(d)-c.position).sqrMagnitude<.00001f &&
                (old.Direction(d)-c.forward).sqrMagnitude<.0001f,"Ancienne épingle incohérente");
            float oldEntry=-1f-BusLayout.EndZ;
            float oldExit=old.Length-oldEntry;
            float newEntry=BusLayout.TurnZ-BusLayout.EndZ;
            float before=BusLayout.StopDistance;
            const float sameZ=-14f;
            c.distance=d<oldEntry ? before+(d-before)*(newEntry-before)/(oldEntry-before) :
                d<=oldExit ? newEntry+(d-oldEntry)*(BusLayout.TurnEnd-newEntry)/(oldExit-oldEntry) :
                d>=oldExit+(-1f-sameZ) ? BusLayout.Path.Length-(old.Length-d) :
                BusLayout.TurnEnd+(d-oldExit)*(BusLayout.TurnZ-sameZ)/(-1f-sameZ);
            c.position=c.previousPosition=BusLayout.Path.Position(c.distance);
            c.forward=BusLayout.Path.Direction(c.distance);
        }

        void ValidateBus()
        {
            var n = s.bus;
            var coach = Bus;
            // Une partie antérieure aux départs directs reprend son autocar
            // en cours, sans réaffecter les voyageurs déjà en chemin.
            if (n.charterStarts == null || n.charterStarts.Length == 0) n.charterStarts = new int[Departures.Length];
            Require(n.charterStarts.Length == Departures.Length, "Départs de l'autocar incomplets");
            Require((uint)n.rewardSeats <= LegacyRewardGroupSize && (n.rewardSeats == 0 || n.charterId > 0),
                "Taille du groupe offert invalide");
            Require(s.wallet.queue == 0 || (!n.charterRequested && !CharterStopInUse), "Deux groupes pour le même quai");
            int charterSize = n.rewardSeats > 0 ? n.rewardSeats : CharterGroupSize;
            int starts = 0;
            foreach (int count in n.charterStarts)
            {
                Require((uint)count <= CharterGroupSize, "Décompte de départ invalide");
                starts += count;
            }
            Require(starts <= charterSize && (starts == 0 || n.charterId > 0), "Trop de départs pour un autocar");
            Require(n.coaches.Count <= 1 && n.openAt >= 0 && n.lastStart >= 0 && n.lastStart <= Tick &&
                (uint)n.charterTurn <= MaxCoachTurn && n.charterId >= 0 && n.charterId < s.nextId &&
                n.departed >= 0 && n.arrived >= n.departed && n.returned >= 0 && n.delivered >= n.returned &&
                n.arrived - n.departed == (coach != null && coach.state != BusState.Arriving ? 1 : 0),
                "Comptage des courses invalide");
            if (BusStopReady)
            {
                Require((uint)n.school <= 5 && n.shuttle >= 1 && n.shuttle <= 5 &&
                    n.rate >= 1 && n.rate <= 5, "Ligne de bus invalide");
            }
            else
            {
                Require((n.paid ? n.openAt > Tick && n.openAt - Tick <= Balance.BusStopTicks : n.openAt == 0) &&
                    n.school == 0 && n.shuttle == 0 && n.rate == 0 &&
                    (n.charterId != 0 ? coach == null || coach.IsCharter :
                        coach == null && n.lastStart == 0 && n.arrived == 0 && n.delivered == 0),
                    "Arrêt de bus non ouvert");
            }

            if (coach != null)
            {
                bool incoming = coach.state == BusState.Arriving;
                bool outgoing = coach.state == BusState.Leaving;
                Require((uint)coach.state <= (uint)BusState.Leaving && coach.id > 0 &&
                    coach.id < s.nextId && !vehicles.ContainsKey(coach.id) && !clients.ContainsKey(coach.id) &&
                    coach.since <= Tick && coach.since >= n.lastStart &&
                    (coach.IsCharter ? coach.id == n.charterId && !coach.school && coach.Visitors == charterSize &&
                        coach.reward == (n.rewardSeats > 0) :
                        coach.Visitors >= GroupSize(coach.school, 1) && coach.Visitors <= BusGroupSize(coach.school)) &&
                    (uint)coach.delivered <= coach.Visitors && coach.delivered <= n.delivered &&
                    coach.door >= 0 && coach.door <= 1 && coach.speed >= 0 && coach.speed < 9.1f &&
                    Valid(coach.previousPosition) &&
                    coach.distance >= 0 && coach.distance <= BusLayout.Path.Length &&
                    (coach.position - BusLayout.Path.Position(coach.distance)).sqrMagnitude < .00001f &&
                    (coach.forward - BusLayout.Path.Direction(coach.distance)).sqrMagnitude < .0001f,
                    "Car ou navette incohérents");
                long elapsed = Tick - coach.since;
                long unloadStart = n.lastStart + ApproachTicks + DoorTicks;
                long unloadTicks = coach.IsCharter ? coach.lastDrop - unloadStart + ClearTicks :
                    (coach.Visitors - 1) * SpacingTicks + 1 + ClearTicks;
                bool dropTiming = coach.IsCharter ?
                    (coach.delivered == 0 ? coach.lastDrop == 0 :
                        coach.lastDrop >= unloadStart + 1 + (coach.delivered - 1) * SpacingTicks && coach.lastDrop <= Tick) :
                    coach.lastDrop == 0;
                long offset = coach.state switch
                {
                    BusState.Arriving => 0,
                    BusState.Opening => ApproachTicks,
                    BusState.Unloading => ApproachTicks + DoorTicks,
                    BusState.Closing => ApproachTicks + DoorTicks + unloadTicks,
                    _ => ApproachTicks + 2 * DoorTicks + unloadTicks
                };
                Require(dropTiming && coach.since - n.lastStart == offset &&
                    (coach.state != BusState.Opening && coach.state != BusState.Closing || elapsed < DoorTicks) &&
                    (coach.state != BusState.Unloading || (coach.IsCharter ?
                        coach.delivered < coach.Visitors || elapsed < unloadTicks :
                        elapsed < unloadTicks &&
                        coach.delivered == Math.Min(coach.Visitors, (elapsed + SpacingTicks - 1) / SpacingTicks))),
                    "Horaires de dépose incohérents");
                Require(incoming ? coach.distance <= BusLayout.StopDistance && coach.delivered == 0 &&
                    Tick - coach.since < ApproachTicks && coach.door == 0 :
                    outgoing ? coach.distance >= BusLayout.StopDistance && coach.door == 0 &&
                    coach.delivered == coach.Visitors :
                    Math.Abs(coach.distance - BusLayout.StopDistance) < .001f && coach.speed == 0 &&
                    (coach.state != BusState.Unloading || coach.door == 1) &&
                    (coach.state != BusState.Closing || coach.delivered == coach.Visitors) &&
                    (coach.state != BusState.Opening || coach.delivered == 0),
                    "Arrêt du véhicule incohérent");
                for (int i = 0; i < coach.Visitors; i++)
                {
                    var g = clients[coach.passengers[i]];
                    Require(g.busId == coach.id && g.id == coach.id + 1 + i &&
                        g.schoolBus == coach.school && (g.state == VisitState.InBus) == (i >= coach.delivered),
                        "Liste de passagers invalide");
                }
            }

            int active = 0, aboard = 0, platform = 0;
            foreach (var g in s.visitors)
            {
                if (!g.ByBus) continue;
                bool charter = g.busId == n.charterId;
                Require((BusStopReady || charter) && g.busId > 0 && g.busId < g.id &&
                    !vehicles.ContainsKey(g.busId) && !clients.ContainsKey(g.busId) &&
                    g.id - g.busId <= (charter ? charterSize : BusGroupSize(g.schoolBus)), "Groupe de bus absent");
                if (g.state == VisitState.InShelter)
                {
                    Require(g.queue == -1 && g.loanNumber == 0 &&
                        (g.position - BusLayout.Shelter).sqrMagnitude < .0001f, "Retour de navette invalide");
                    continue;
                }
                if (g.state == VisitState.BusReception)
                {
                    Require(charter && g.route.Length == 3 && g.route[2] == BusLayout.Reception &&
                        (!g.WaitingInShelter || g.position == BusLayout.Reception), "Accueil du groupe invalide");
                }
                if (g.state == VisitState.BusPlatform || g.state == VisitState.InBus || g.state == VisitState.BusReception)
                    Require(!g.paid && g.gate == -1 && g.queue == -1 && !g.rented && !g.cancelled,
                        "Admission avant dépose");
                if (g.state == VisitState.InBus) aboard++;
                if (g.state == VisitState.BusPlatform) platform++;
                active++;
            }
            Require(aboard == (coach == null ? 0 : coach.Visitors - coach.delivered) &&
                active == BusPassengers && active <= BusPassengerLimit + (CharterStopInUse ? CharterGroupSize : 0) &&
                platform <= BusPlatformLimit && ReceptionCount <= CharterGroupSize,
                "Effectif des passagers invalide");
        }
    }
}
