#if UNITY_EDITOR || PARK_REVIEW
using System;
using System.Collections;
using System.Linq;
using MobileTycoon.Core;
using UnityEngine;

namespace MobileTycoon.Park
{
    // A new park opens ready and empty: its buildings stand, nobody is inside and the car park is free.
    // Its first car comes up the road at once, parks and lets its passengers out. The rest follows from there.
    public sealed partial class ParkReview
    {
        const float FirstCarSeconds = 5, FirstGuestsSeconds = 30, SettledSeconds = 100;

        // A car may still be off screen one second after spawning.
        // Check the rendered body on the road, before it turns into a stall.
        bool FirstCarInView(ParkSession park, Car car, ref bool entered)
        {
            float time = park.Tick / (float)ParkSession.Hz;
            var road = park.Site.parking;
            if (car.phase != CarPhase.Arriving || park.Visitors.Count > 0 ||
                Mathf.Abs(park.Where(car, time).At.z - road.roadZ) > road.roadWidth * .5f ||
                !(game.World.ReviewCar(car.id) is Bounds body)) return false;
            var box = OnScreen(body);
            float margin = 100 * Mathf.Min(box.xMin / Screen.width, 1 - box.xMax / Screen.width,
                                          box.yMin / Screen.height, 1 - box.yMax / Screen.height);
            float size = Mathf.Min(box.width, box.height);
            if (margin < 0 || size < 8) return false;
            if (!entered)
            {
                entered = true;
                Value("premiere_voiture_ecran_s", time);
                if (time > FirstCarSeconds) Fault($"Ouverture · première voiture visible seulement à {time:0.00} s");
            }
            if (margin < 10) return false;
            Value("premiere_voiture_vue_s", time);
            Value("premiere_voiture_marge_pct", margin);
            Value("premiere_voiture_taille_px", size);
            return true;
        }

        IEnumerator Opening()
        {
            var park = game.Session;
            float speed = game.Speed;
            game.Speed = 0;
            try
            {
                yield return Settle();
                if (park.Tick > 2 * ParkSession.Hz) Checked("Ouverture · la partie avait déjà " + (park.Tick / (float)ParkSession.Hz).ToString("0.0") + " s au premier contrôle");
                int cars = park.State.cars.Count, crowd = park.Visitors.Count;
                if (crowd > 0) Fault($"Ouverture · {crowd} visiteur(s) déjà dans un parc neuf");
                if (cars > 0 && park.Tick < 2) Fault($"Ouverture · {cars} voiture(s) avant le début de la partie");
                if (park.State.cars.Any(c => c.phase == CarPhase.Parked)) Fault("Ouverture · une voiture est déjà garée dans un parc neuf");
                if (game.World.Crowd.Fans > 0) Fault("Ouverture · public déjà assis dans un parc neuf");
                for (int i = 0; i < park.Site.facilities.Length; i++)
                    if (park.Site.facilities[i].openLevel > 0 && park.State.facilities[i].level == 0) Fault("Ouverture · bâtiment de départ absent · " + park.Site.facilities[i].id);
                yield return Shot("1-ouverture");
                if (game.World.Information is Bounds office)
                {
                    var restore = game.ReviewOpening();
                    game.View.Aim(office.center, 9.5f, true);
                    yield return new WaitForSecondsRealtime(.4f);
                    yield return Shot("1-office");
                    game.ReviewOpening(restore);
                }

                bool Until(Func<bool> done, float seconds)
                {
                    while (!done() && park.Tick < seconds * ParkSession.Hz) { park.Step(); game.World.Crowd.Capture(park); }
                    return done();
                }
                float Now() => park.Tick / (float)ParkSession.Hz;
                if (!Until(() => park.State.cars.Count > 0, FirstCarSeconds)) Fault($"Ouverture · aucune voiture en {FirstCarSeconds:0} s");
                Value("premiere_voiture_s", Now());
                var first = park.State.cars.FirstOrDefault();
                bool visible = false, entered = false;
                while (first != null && first.phase == CarPhase.Arriving && park.Visitors.Count == 0 &&
                       park.Tick < FirstGuestsSeconds * ParkSession.Hz)
                {
                    yield return null;
                    if (FirstCarInView(park, first, ref entered)) { visible = true; break; }
                    for (int i = 0; i < ParkSession.Hz / 6 && first.phase == CarPhase.Arriving; i++)
                    {
                        park.Step();
                        game.World.Crowd.Capture(park);
                        // Observe the last admissible frame even when the sampling stride straddles it.
                        if (park.Tick == FirstCarSeconds * ParkSession.Hz) break;
                    }
                }
                if (!visible) Fault("Ouverture · première voiture jamais cadrée sur la route avant le stationnement");
                else yield return Shot("1-premiere-voiture");
                if (!Until(() => park.Visitors.Count > 0, FirstGuestsSeconds)) Fault($"Ouverture · aucun passager descendu en {FirstGuestsSeconds:0} s");
                Value("premiers_visiteurs_s", Now());
                for (int i = 0; i < 2 * ParkSession.Hz; i++) { park.Step(); game.World.Crowd.Capture(park); }
                yield return new WaitForSecondsRealtime(.2f);
                var original = game.ReviewOpening();
                try
                {
                    if (first != null && game.World.ReviewCar(first.id) is Bounds parked)
                        game.View.Aim(parked.center, 14, true);
                    yield return Settle();
                    yield return Shot("1-premiers-visiteurs");
                }
                finally { game.ReviewOpening(original); }
                Checked("Ouverture · parc prêt et vide, première voiture puis premiers passagers");
                if (report.premiereMinute) yield break;
                // The other views judge the park at work, not its first seconds.
                while (Now() < SettledSeconds)
                {
                    park.Step();
                    game.World.Crowd.Capture(park);
                    if (park.Tick % 300 == 0) yield return null;
                }
            }
            finally { game.Speed = speed; }
        }

        // Nobody may stand like a statue, on a stand or anywhere else in the scenery.
        IEnumerator Audience(string when, string shot)
        {
            // The public of the buildings counts as much as the one of the scenery.
            var stand = game.World.Skyline.Stand;
            bool any = stand != null && stand.seats.Length > 0;
            int still = game.World.Crowd.FrozenStands;
            for (int i = 0; i < 12 && still > 0; i++) { yield return new WaitForSecondsRealtime(.25f); still = Mathf.Min(still, game.World.Crowd.FrozenStands); }
            if (still > 0 && !game.Session.State.reducedMotion) Fault($"Public figé · {when} · {still} tribune(s) immobile(s)");
            if (!any) yield break;
            var centre = Vector3.zero;
            foreach (var s in stand.seats) centre += new Vector3(s.x, s.y, s.z) / stand.seats.Length;
            var restore = game.ReviewOpening();
            try
            {
                game.View.Aim(centre, 13, true);
                yield return new WaitForSecondsRealtime(1.2f);
                yield return Settle();
                int fans = game.World.Crowd.Fans, moving = 0;
                for (int i = 0; i < 12; i++) { moving = Mathf.Max(moving, game.World.Crowd.FansMoving); yield return new WaitForSecondsRealtime(.25f); }
                Value("public_" + shot, fans);
                Value("public_anime_" + shot, moving);
                if (fans == 0) Fault("Tribune vide · " + when);
                else if (moving < Mathf.Max(1, fans / 5) && !game.Session.State.reducedMotion) Fault($"Public figé · {when} · {moving} personne(s) animée(s) sur {fans}");
                else Checked($"Public · {when} · {fans} personnes, {moving} en mouvement");
                yield return Shot(shot);
            }
            finally { game.ReviewOpening(restore); }
        }

        // The country around the park, judged near, at the usual distance and as far as the player can go.
        IEnumerator Country(string phase)
        {
            var zones = game.Session.Site.zones;
            int open = Mathf.Max(1, game.Session.State.zones);
            var first = zones[0];
            var last = zones[Mathf.Min(open, zones.Length) - 1];
            var centre = new Vector3(0, 0, (first.z1 + last.z1) * .5f);
            var restore = game.ReviewOpening();
            try
            {
                foreach (var (name, width, at) in new[] {
                    ("large", 999f, centre), ("normal", 40f, centre + new Vector3(first.x1 + 6, 0, 0)), ("proche", 20f, new Vector3(first.x1 + 11, 0, last.z1 + 4)) })
                {
                    game.View.Aim(at, width, true);
                    yield return new WaitForSecondsRealtime(.5f);
                    yield return Settle();
                    yield return Shot($"5-paysage-{phase}-{name}");
                }
            }
            finally { game.ReviewOpening(restore); }
        }
    }
}
#endif
