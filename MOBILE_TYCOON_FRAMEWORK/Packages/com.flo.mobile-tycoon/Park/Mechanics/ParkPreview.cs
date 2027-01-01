using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MobileTycoon.Park;
using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon.Mechanics
{
    // Same isolated scene, controls, captures and report writer as the transport previews.
    // Never reads a save. Only the two quoted upgrades can be bought, once each.
    public sealed partial class TransportPreview
    {
        [Serializable] sealed class Marker { public string m; public float x, z, rayon; }
        [Serializable] sealed class ParkInput
        {
            public int schema;
            public string source, activity, gateUpgrade, movement, ground, path, road, edge;
            public float pitch, yaw;
            public bool provisional;
            public ParkSpec site;
            public Marker[] decor;
        }

        ParkInput preview;
        ParkSession park;
        Crowd crowd;
        int ride, shownLevel, shownGateLevel;
        long opened;
        Transform platform, ticketBooths;
        float initialRate, upgradedRate;
        Label progress;
        VisualElement parkHeader, parkStats;
        Bounds parkLot;
        bool hasOffice;
        const int ParkMinute = 60 * ParkSession.Hz;
        const float Lift = 4.5f;
        int Elapsed => (int)(park.Tick - opened);
        Park.FacilitySpec Attraction => park.Site.facilities[ride];
        Park.FacilitySpec Gate => park.Site.facilities[park.Gate];
        bool AddBooths => preview.gateUpgrade == "places";
        bool Ascends => preview.movement == "elevation" && Attraction.batch;

        void StartPark(string path, string folder)
        {
            if (string.IsNullOrEmpty(path)) throw new ArgumentException("Indiquer -park-preview et le fichier du parc.");
            preview = JsonUtility.FromJson<ParkInput>(File.ReadAllText(path));
            if (preview == null || preview.schema != 1 || !preview.provisional || preview.site == null ||
                preview.site.startingCoins < 0 || string.IsNullOrEmpty(preview.source))
                throw new FormatException("Instantané de parc provisoire invalide.");
            ResetPark();
            ride = Array.FindIndex(park.Site.facilities, f => f.id == preview.activity && f.role == "activity" && f.openLevel > 0);
            if (ride < 0 || Attraction.openLevel >= Attraction.levels.Length)
                throw new FormatException("Activité ouverte à agrandir introuvable.");
            var gate = park.State.facilities[park.Gate];
            if (AddBooths && (gate.level >= Gate.levels.Length || Gate.levels[gate.level].slots <= park.Slots(park.Gate)))
                throw new FormatException("Le prochain niveau de billetterie doit ajouter un guichet.");
            initialRate = park.Now(park.Gate).PerMinute;
            upgradedRate = park.Preview(park.Gate, gate.level + (AddBooths ? 1 : 0),
                gate.speed + (AddBooths ? 0 : 1), gate.fare).PerMinute;
            MakeCamera();
            MakeInterface();
            MakePark();
            ShowPark();
            if (proving) StartCoroutine(RecordProof(folder));
        }

        void ResetPark()
        {
            park = new ParkSession(preview.site);
            opened = park.Tick;
            crowd = new Crowd();
            simulationRemainder = 0;
        }

        void ParkStep()
        {
            park.Step();
            crowd.Step(park);
        }

        void UpdatePark()
        {
            if (Screen.width != viewWidth || Screen.height != viewHeight) FrameScene();
            if (proving) return;
            const float step = ParkSession.StepSeconds;
            simulationRemainder = Mathf.Min(simulationRemainder + Time.unscaledDeltaTime, 8 * step);
            if (simulationRemainder < step) return;
            while (simulationRemainder >= step)
            {
                ParkStep();
                simulationRemainder -= step;
            }
            ShowPark();
        }

        ParkOffer Offer(TransportUpgrade kind) => kind == TransportUpgrade.Capacity ?
            park.Quote(Upgrade.Level, ride) : park.Quote(AddBooths ? Upgrade.Level : Upgrade.Speed, park.Gate);

        int StartingLevel(ParkOffer offer) => offer.Kind == Upgrade.Level ? park.Site.facilities[offer.Index].openLevel : 1;

        bool CanPay(ParkOffer offer) => park.State.earned > 0 && offer.Available && offer.Cost > 0 &&
            offer.Level == StartingLevel(offer);

        bool BuyPark(TransportUpgrade kind)
        {
            ParkOffer offer = Offer(kind);
            if (!CanPay(offer) || !park.Buy(offer)) return false;
            ShowPark();
            return true;
        }

        void ParkControls(VisualElement row)
        {
            title.style.maxWidth = 278;
            title.style.overflow = Overflow.Hidden;
            title.style.textOverflow = TextOverflow.Ellipsis;
            title.text = park.Site.title;
            row.style.alignItems = Align.Center;
            progress = Text("Volumes et prix provisoires", 14, Ink, false);
            progress.style.marginRight = 18;
            row.Add(progress);
            var restart = new Button(() => { if (!proving) { CloseDirectory(); ResetPark(); ShowPark(); } }) { text = "Rejouer" };
            SetupButton(restart, 45);
            restart.style.backgroundColor = Ink;
            restart.style.color = Cream;
            row.Add(restart);
        }

        void ParkButton(Button button, Label label, Label price, TransportUpgrade kind, string text)
        {
            var offer = Offer(kind);
            bool available = CanPay(offer);
            bool works = park.Building(offer.Index);
            bool installed = offer.Level > StartingLevel(offer);
            button.focusable = available;
            button.style.backgroundColor = available ? Hue(0x10736b) : Hue(0xe4ebe7);
            label.style.color = price.style.color = available ? Cream : Ink;
            label.text = text;
            price.text = works ? "Travaux" : installed ? "Installé" : $"{offer.Cost} pièces";
        }

        void ParkDirectory()
        {
            var places = new List<string>();
            Park.FacilitySpec next = null;
            for (int i = 0; i < park.Site.facilities.Length; i++)
            {
                var place = park.Site.facilities[i];
                if (park.Raised(i)) places.Add(place.label);
                else if (next == null || place.zone < next.zone) next = place;
            }
            places.Add(park.Site.parking.label);
            var list = new ScrollView(ScrollViewMode.Vertical);
            list.style.minHeight = 76;
            list.style.maxHeight = 160;
            directory.Add(list);
            serviceSummary = Text("Ouverts · " + string.Join("  ·  ", places), 17, Cream, true);
            serviceSummary.style.whiteSpace = WhiteSpace.Normal;
            list.Add(serviceSummary);
            if (next == null) return;
            serviceRate = Text("À venir · " + next.label, 16, Cream, false);
            serviceRate.style.whiteSpace = WhiteSpace.Normal;
            serviceRate.style.marginTop = 6;
            list.Add(serviceRate);
        }

        // Measure the permanent controls. Opening the directory must not move the camera.
        Rect ParkMapArea() => Rect.MinMaxRect(0, parkHeader.worldBound.yMax + 12,
            map.layout.width, parkStats.worldBound.yMin - 24);

        void IncludePark(Action<Bounds> include)
        {
            include(parkLot);
            if (hasOffice) include(new Bounds(office - Vector3.up, V(3.5f, 4.4f, 2.8f)));
            for (int i = 0; i < park.Site.facilities.Length; i++)
            {
                if (!park.Raised(i)) continue;
                var f = park.Site.facilities[i];
                include(new Bounds(f.Origin.V() + Vector3.up * 2.1f, V(f.width, 4.2f, f.depth)));
                for (int j = 0; j < f.queue.Length; j += 2)
                    include(new Bounds(V(f.queue[j], .8f, f.queue[j + 1]), V(.8f, 1.6f, .8f)));
            }
            foreach (var part in ticketBooths.GetComponentsInChildren<Renderer>()) include(part.bounds);
            foreach (var part in platform.GetComponentsInChildren<Renderer>())
            {
                var bounds = part.bounds;
                bounds.center -= platform.position;
                include(bounds);
                if (!Ascends) continue;
                bounds.center += Vector3.up * Lift;
                include(bounds);
            }
        }

        void ParkOffice(Vector3 at)
        {
            var blue = Hue(0x2053ae);
            Building(at, V(3.12f, 2.1f, 2.24f), Cream, blue);
            Box(world, "Comptoir", at + V(0, .8f, -1.23f), V(2.85f, .18f, .34f), blue);
            Box(world, "Bandeau", at + V(0, 1.91f, -1.23f), V(3.32f, .24f, .38f), Gold);
            Box(world, "Support", at + Vector3.up * 2.65f, V(.18f, .95f, .2f), Gold);
            OfficeSign(world, at + Vector3.up * 3.13f, 2.18f, blue);
            hasOffice = true;
        }

        void MakePark()
        {
            Color ground = Hue(Convert.ToInt32(preview.ground, 16)), path = Hue(Convert.ToInt32(preview.path, 16));
            Color road = Hue(Convert.ToInt32(preview.road, 16)), edge = Hue(Convert.ToInt32(preview.edge, 16));
            world = new GameObject(park.Site.title).transform;
            lens.backgroundColor = ground;
            lens.transform.rotation = Quaternion.Euler(preview.pitch, preview.yaw, 0);
            var gate = park.Site.facilities[park.Gate];
            var lot = park.Site.parking;
            var focus = (gate.Origin.V() + Attraction.Origin.V()) * .5f;
            Box(world, "Prairie", focus - Vector3.up * .68f, new Vector3(180, 1, 180), ground);
            Strip(world, "Route", new Vector3(-lot.roadHalf, 0, lot.roadZ), new Vector3(lot.roadHalf, 0, lot.roadZ),
                lot.roadWidth, -.09f, road);
            for (int k = -10; k <= 10; k++)
                Box(world, "Marquage", new Vector3(lot.x + k * 4, -.05f, lot.roadZ), new Vector3(1.7f, .02f, .13f), Cream);
            var level = lot.levels[0];
            float south = lot.z + level.South, north = lot.roadZ - lot.roadWidth * .5f;
            parkLot = new Bounds(V(lot.x + .5f * (level.east + level.west), -.12f, (north + south) * .5f),
                V(level.east - level.west, .08f, north - south));
            Box(world, "Parking", parkLot.center, parkLot.size, Pavement);
            foreach (var stall in level.places ?? Array.Empty<Park.StallSpec>())
            {
                var pathIn = stall?.arrive;
                if (pathIn == null || pathIn.Length < 6) continue;
                int end = pathIn.Length - 3;
                var at = V(lot.x + pathIn[end], 0, lot.z + pathIn[end + 2]);
                var nose = V(pathIn[end] - pathIn[end - 3], 0, pathIn[end + 2] - pathIn[end - 1]).normalized;
                var side = Across(nose) * (ParkSession.CarWidth * .66f);
                var tip = nose * (ParkSession.CarLength * .57f);
                Strip(world, "Place", at - side - tip, at - side + tip, .1f, -.047f, Cream);
                Strip(world, "Place", at + side - tip, at + side + tip, .1f, -.047f, Cream);
                Strip(world, "Butée", at - side + tip, at + side + tip, .17f, -.046f, Gold);
            }
            var crossing = park.Paths[lot.node].V();
            for (int k = -3; k <= 3; k++)
                Box(world, "Passage", new Vector3(crossing.x, -.04f, lot.roadZ + .85f * k),
                    new Vector3(2.6f, .025f, .44f), Cream);
            for (int i = 0; i < park.Site.edges.Length; i++)
            {
                if (!park.Walked(i)) continue;
                var e = park.Site.edges[i];
                Strip(world, "Allée", park.Paths[e.a].V(), park.Paths[e.b].V(), e.width, -.07f, path);
            }
            Strip(world, "Parvis", crossing, new Vector3(crossing.x, 0, lot.roadZ + lot.roadWidth * .5f), 3, -.075f, path);
            for (int i = 0; i < park.Site.facilities.Length; i++)
            {
                if (!park.Raised(i)) continue;
                var f = park.Site.facilities[i];
                Vector3 origin = f.Origin.V();
                Box(world, f.label, origin - Vector3.up * .08f, new Vector3(f.width, .1f, f.depth), i == ride ? Mint : path);
                var previous = park.Paths[f.door].V();
                for (int j = f.queue.Length - 2; j >= 0; j -= 2)
                {
                    var point = new Vector3(f.queue[j], 0, f.queue[j + 1]);
                    Strip(world, "File", previous, point, .8f, -.035f, Cream);
                    previous = point;
                }
                Strip(world, "Accès", previous, origin, 1, -.06f, path);
                Strip(world, "Sortie", origin, park.Paths[f.leave].V(), 1.2f, -.055f, path);
                if (i != ride && i != park.Gate)
                {
                    var kiosk = origin + Vector3.forward * f.depth * .08f;
                    var accent = Hue(0xc34136);
                    Building(kiosk, new Vector3(f.width * .66f, 2.5f, f.depth * .45f), Cream, accent);
                    if (f.role == "food" || f.role == "drink") Cup(world, kiosk + Vector3.up * 2.7f, 2.2f, Gold);
                    for (int n = -4; n <= 4; n++)
                        Box(world, "Auvent", kiosk + new Vector3(n * f.width * .075f, 2.28f, -f.depth * .27f),
                            new Vector3(f.width * .075f, .28f, 1.04f), n % 2 == 0 ? accent : Cream);
                }
            }
            if (preview.decor != null)
                foreach (var item in preview.decor)
                {
                    var at = new Vector3(item.x, 0, item.z);
                    if (item.m == "point-information") { ParkOffice(at); continue; }
                    if ((at - focus).sqrMagnitude > 36 * 36) continue;
                    float r = Mathf.Min(item.rayon, 1.8f);
                    if (r >= 1.25f)
                        Box(world, "Tronc", at + Vector3.up * .65f, new Vector3(.38f, 1.7f, .38f), Hue(0x985e3c));
                    float h = r >= 1.25f ? 2 : .58f;
                    Box(world, "Bosquet", at + Vector3.up * r * h, new Vector3(1.86f, h + .85f, 1.86f) * r,
                        Color.Lerp(edge, Sea, r >= 1.25f ? .38f : .15f), PrimitiveType.Sphere);
                }
        }

        void MakeTicketBooths()
        {
            if (ticketBooths) { ticketBooths.gameObject.SetActive(false); Destroy(ticketBooths.gameObject); }
            ticketBooths = new GameObject(Gate.label).transform;
            ticketBooths.SetParent(world, false);
            shownGateLevel = park.State.facilities[park.Gate].level;
            int count = park.Slots(park.Gate);
            float width = Gate.width * .61f / Mathf.Min(6, count);
            for (int i = 0; i < count; i++)
            {
                var v = new Visitor { phase = Phase.Seated, goal = park.Gate, level = shownGateLevel, slot = i };
                var at = park.Where(v).At.V() + Vector3.forward * 1.98f;
                Box(ticketBooths, "Guichet", at + Vector3.up * 1.22f, new Vector3(width, 2.44f, 2.58f), Cream);
                Box(ticketBooths, "Vitre", at + new Vector3(0, 1.33f, -1.32f),
                    new Vector3(width * .68f, .97f, .1f), Ink);
                Box(ticketBooths, "Comptoir", at + new Vector3(0, .87f, -1.47f),
                    new Vector3(width * .83f, .18f, .42f), Gold);
                Box(ticketBooths, "Toiture", at + Vector3.up * 2.54f, new Vector3(width * 1.07f, .28f, 2.85f), Sea);
                for (int n = -2; n <= 2; n++)
                    Box(ticketBooths, "Auvent", at + new Vector3(n * width * .21f, 2.25f, -1.55f),
                        new Vector3(width * .21f, .31f, .93f), n % 2 == 0 ? Gold : Cream);
            }
        }

        void MakePlatform()
        {
            if (platform) { platform.gameObject.SetActive(false); Destroy(platform.gameObject); }
            platform = new GameObject(Attraction.label).transform;
            platform.SetParent(world, false);
            shownLevel = park.State.facilities[ride].level;
            // Sample the simulator's fallback places instead of duplicating its layout formula.
            var seats = new Bounds();
            for (int i = 0; i < park.Slots(ride); i++)
            {
                var visitor = new Visitor { phase = Phase.Seated, goal = ride, level = shownLevel, slot = i };
                var at = park.Where(visitor).At.V();
                if (i == 0) seats = new Bounds(at, Vector3.zero); else seats.Encapsulate(at);
                Box(platform, "Place", at + Vector3.up * .065f, new Vector3(.86f, .13f, .85f), Cream);
            }
            Vector3 center = seats.center;
            float width = seats.size.x + 1.35f;
            Box(platform, "Plateau", center, new Vector3(width, .14f, seats.size.z + 1.3f), Hue(0xd88637));
            if (!Ascends) return;
            var red = Hue(0xe75d40);
            foreach (int side in new[] { -1, 1 })
            {
                var post = center + new Vector3((width - .3f) * side * .5f, 1.32f, 0);
                Box(platform, "Suspente", post, new Vector3(.1f, 2.6f, .1f), Ink);
                Box(platform, "Bord de nacelle", center + new Vector3(0, .28f, (seats.size.z + 1.17f) * side * .5f),
                    new Vector3(width, .46f, .13f), Gold);
            }
            Box(platform, "Traverse", center + Vector3.up * 2.6f, new Vector3(width, .19f, .28f), Ink);
            Box(platform, "Brûleur", center + Vector3.up * 2.85f, new Vector3(1.3f, .68f, 1.3f), red);
            var envelope = center + new Vector3(0, 5.45f, .7f);
            Box(platform, "Ballon", envelope, new Vector3(5.5f, 5.75f, 5.5f), Gold, PrimitiveType.Sphere);
            for (int i = 0; i < 10; i++)
            {
                var turn = Quaternion.Euler(0, 36 * i, 0);
                var gore = Box(platform, "Fuseau", envelope + turn * Vector3.forward * 1.6f,
                    new Vector3(1.87f, 5.14f, 2.64f), i % 2 == 0 ? red : Cream, PrimitiveType.Sphere);
                gore.localRotation = turn;
            }
            Box(platform, "Calotte", envelope + Vector3.up * 2.77f, new Vector3(1.75f, .45f, 1.75f), red, PrimitiveType.Sphere);
        }

        void PlaceActor(int id, Vector3 at, Vector3 heading)
        {
            visible.Add(id);
            if (!models.TryGetValue(id, out var item))
            {
                item = new GameObject(id >= 0 ? "Visiteur" : "Voiture").transform;
                item.SetParent(world, false);
                var color = id % 3 == 0 ? Hue(0xeb5e49) : id % 2 == 0 ? Sea : Hue(0x6a4891);
                if (id >= 0)
                {
                    Box(item, "Pantalon", Vector3.up * .23f, new Vector3(.38f, .46f, .31f), Ink);
                    Box(item, "Veste", Vector3.up * .65f, new Vector3(.61f, .59f, .45f), color);
                    Box(item, "Tête", Vector3.up * 1.19f, Vector3.one * .71f, Hue(0xf8bb86), PrimitiveType.Sphere);
                    Box(item, "Bonnet", Vector3.up * 1.45f, new Vector3(.77f, .37f, .75f), id % 2 == 0 ? Gold : Ink, PrimitiveType.Sphere);
                }
                else
                {
                    Box(item, "Caisse", Vector3.up * .49f, new Vector3(ParkSession.CarWidth, .63f, ParkSession.CarLength), color);
                    Box(item, "Toit", Vector3.up * .96f, new Vector3(1.28f, .54f, 1.68f), Cream);
                }
                models.Add(id, item);
            }
            item.position = at;
            if (heading.sqrMagnitude > .0001f) item.rotation = Quaternion.LookRotation(heading, Vector3.up);
        }

        void ShowPark()
        {
            bool rebuild = shownLevel != park.State.facilities[ride].level;
            bool rebuildGate = shownGateLevel != park.State.facilities[park.Gate].level;
            if (rebuild) MakePlatform();
            if (rebuildGate) MakeTicketBooths();
            if (rebuild || rebuildGate) FrameScene();
            visible.Clear();
            float height = 0;
            int aboard = 0;
            foreach (var v in park.Visitors)
            {
                var pose = park.Where(v);
                var position = pose.At.V();
                if (v.goal == ride && (v.phase == Phase.Ride || v.phase == Phase.Seated))
                {
                    aboard++;
                    if (Ascends)
                    {
                        height = Lift * ParkSession.Lift(park.RideProgress(v));
                        position.y += height;
                    }
                    position.y += .13f;
                }
                PlaceActor(v.id, position, pose.Facing.V());
            }
            platform.position = Vector3.up * height;
            foreach (var car in park.State.cars)
            {
                var pose = park.Where(car, park.Tick * ParkSession.StepSeconds);
                PlaceActor(-1 - car.id, pose.At.V(), pose.Nose.V());
            }
            RemoveRetired();
            balance.text = park.Coins.ToString();
            waiting.text = $"File  {park.Waiting(ride)}    Places  {aboard}/{park.Slots(ride)}";
            completed.text = $"Billets  {park.State.facilities[park.Gate].served}    Passages  {park.State.facilities[ride].served}";
            int level = Attraction.openLevel;
            ParkButton(buyCapacity, capacityLabel, capacityPrice, TransportUpgrade.Capacity,
                $"{(Ascends ? "Ballon" : "Places")}  {Attraction.levels[level - 1].slots} → {Attraction.levels[level].slots}");
            ParkButton(buyCadence, cadenceLabel, cadencePrice, TransportUpgrade.Cadence,
                AddBooths ? $"Guichets  {Gate.levels[Gate.openLevel - 1].slots} → {Gate.levels[Gate.openLevel].slots}" :
                $"Guichet  {initialRate:0.#} → {upgradedRate:0.#}/min");
        }

        [Serializable]
        sealed class ParkBranch : Branch
        {
            public long gross, debit, beforePurchase, afterPurchase, gateRevenue, activityRevenue, otherRevenue;
            public int firstGainTick, cycleStartTick, cycleEndTick, gateServiceTicks, gateSales, gateSlots, slots, peakRiders;
            public int upgradeTick, firstUpgradeSaleTick;
            public float gateRate;
        }

        [Serializable]
        sealed class ParkProof : Summary
        {
            public string source, activity, gateUpgrade;
            public bool provisional = true;
            public int ticksPerSecond = ParkSession.Hz, decisionTick, warmTicks;
            public ParkBranch baseline, capacity, cadence;
        }

        ParkBranch MeasurePark(int decision, string before, TransportUpgrade? choice)
        {
            ResetPark();
            var result = new ParkBranch();
            int changed = -1;
            park.Changed += sale =>
            {
                if (sale.Kind != ParkEventKind.Sale) return;
                if (sale.Index == park.Gate) result.gateRevenue += sale.Coins;
                else if (sale.Index == ride) result.activityRevenue += sale.Coins;
                else result.otherRevenue += sale.Coins;
            };
            while (Elapsed < ParkMinute)
            {
                if (Elapsed == decision)
                {
                    if (JsonUtility.ToJson(park.State) != before)
                        throw new InvalidOperationException("Les trois parcours doivent partager le même départ.");
                    result.beforePurchase = result.afterPurchase = park.Coins;
                    if (choice.HasValue)
                    {
                        var offer = Offer(choice.Value);
                        result.purchased = BuyPark(choice.Value);
                        result.purchaseTick = Elapsed;
                        result.afterPurchase = park.Coins;
                        result.debit = result.beforePurchase - result.afterPurchase;
                        if (!result.purchased || result.debit != offer.Cost || result.debit <= 0 || BuyPark(choice.Value))
                            throw new InvalidOperationException("Débit incorrect ou achat répété.");
                        changed = offer.Index;
                        if (!park.Building(changed)) result.upgradeTick = Elapsed;
                    }
                }
                ParkStep();
                if (changed >= 0 && result.upgradeTick == 0 && !park.Building(changed)) result.upgradeTick = Elapsed;
                if (park.State.earned > 0 && result.firstGainTick == 0) result.firstGainTick = Elapsed;
                result.waitingTicks += park.Waiting(ride) + park.Waiting(park.Gate);
                int riders = 0;
                foreach (var v in park.Visitors)
                {
                    if (v.goal == ride && v.phase == Phase.Ride) riders++;
                    if (v.phase != Phase.Leave || v.until != park.Tick) continue;
                    if (v.goal == changed && result.upgradeTick > 0 && v.since >= opened + result.upgradeTick &&
                        result.firstUpgradeSaleTick == 0) result.firstUpgradeSaleTick = Elapsed;
                    int from = changed == park.Gate ? result.upgradeTick : decision;
                    if (v.goal == park.Gate && from > 0 && v.since > opened + from && result.gateServiceTicks == 0)
                        result.gateServiceTicks = (int)(park.Tick - v.since);
                    if (v.goal != ride) continue;
                    if (result.firstCompletionTick == 0) result.firstCompletionTick = Elapsed;
                    if (v.since <= opened || result.cycleEndTick > 0) continue;
                    result.cycleStartTick = (int)(v.since - opened);
                    result.cycleEndTick = Elapsed;
                }
                if (riders > park.Slots(ride))
                    throw new InvalidOperationException("Nombre de passagers supérieur aux places de l’activité.");
                result.peakRiders = Math.Max(riders, result.peakRiders);
            }
            result.tick = Elapsed;
            result.completed = park.State.facilities[ride].served;
            result.gateSales = park.State.facilities[park.Gate].served;
            result.waiting = park.Waiting(ride) + park.Waiting(park.Gate);
            result.coins = park.Coins;
            result.gross = park.State.earned;
            result.slots = park.Slots(ride);
            result.gateSlots = park.Slots(park.Gate);
            result.gateRate = park.Now(park.Gate).PerMinute;
            if (result.coins + result.debit != preview.site.startingCoins + result.gross ||
                result.gateRevenue + result.activityRevenue + result.otherRevenue != result.gross)
                throw new InvalidOperationException("Le solde diffère des ventes moins le seul achat.");
            ShowPark();
            return result;
        }

        void ParkShot(string folder, string name, List<string> captures, List<string> errors)
        {
            // Check the projected corners against the actual controls, including peak lift.
            Rect area = ParkMapArea();
            area.yMin -= 1;
            area.yMax += 1;
            bool clipped = false;
            IncludePark(bounds =>
            {
                for (int corner = 0; corner < 8; corner++)
                {
                    var point = V((corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                        (corner & 2) == 0 ? bounds.min.y : bounds.max.y, (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                    if (!area.Contains(Project(point))) clipped = true;
                }
            });
            if (clipped) errors.Add("Équipement du parc coupé ou masqué par les commandes · " + name);
            Shot(folder, name, captures);
        }

        IEnumerator RecordPark(string folder, ParkProof proof, List<string> errors, List<string> captures)
        {
            Directory.CreateDirectory(folder);
            proof.warmTicks = (int)opened;
            proof.gateUpgrade = AddBooths ? "places" : "vitesse";
            yield return null;
            FrameScene();
            yield return new WaitForEndOfFrame();
            ParkShot(folder, "accueil.png", captures, errors);
            long balanceBefore = park.Coins;
            if (!hasOffice || !ParkMapArea().Contains(Project(office)) || !OpenDirectory(Project(office)))
                errors.Add("Office du parc absent, hors cadre ou inaccessible.");
            yield return null;
            yield return new WaitForEndOfFrame();
            if (directoryTitle.text != OfficeName || directory.resolvedStyle.display != DisplayStyle.Flex ||
                !serviceSummary.text.Contains(Attraction.label) || !(serviceSummary.layout.height > 0) || park.Coins != balanceBefore)
                errors.Add("Liste de l’office invisible, incomplète ou débit à l’ouverture.");
            CloseDirectory();
            string before = null;
            while (Elapsed < ParkMinute && (before == null || proof.movementTick == 0))
            {
                ParkStep();
                if (before == null && CanPay(Offer(TransportUpgrade.Capacity)) && CanPay(Offer(TransportUpgrade.Cadence)))
                {
                    proof.decisionTick = Elapsed;
                    before = JsonUtility.ToJson(park.State);
                }
                if (proof.movementTick != 0 || !park.Visitors.Any(v => v.goal == ride && v.phase == Phase.Ride &&
                    park.RideProgress(v) >= .46f && park.RideProgress(v) <= .54f)) continue;
                proof.movementTick = Elapsed;
                ShowPark();
                yield return null;
                yield return new WaitForEndOfFrame();
                ParkShot(folder, "en-service.png", captures, errors);
            }
            if (before == null) throw new InvalidOperationException("Aucune décision accessible après une vente dans la minute.");
            proof.baseline = MeasurePark(proof.decisionTick, before, null);
            // The final screenshot shows the expanded ticket office when that is the alternative under test.
            if (AddBooths) proof.capacity = MeasurePark(proof.decisionTick, before, TransportUpgrade.Capacity);
            proof.cadence = MeasurePark(proof.decisionTick, before, TransportUpgrade.Cadence);
            if (!AddBooths) proof.capacity = MeasurePark(proof.decisionTick, before, TransportUpgrade.Capacity);
            var b = proof.baseline;
            var a = proof.capacity;
            var g = proof.cadence;
            bool gateEffect = AddBooths ?
                g.gateSlots > b.gateSlots && g.upgradeTick > g.purchaseTick && g.firstUpgradeSaleTick > g.upgradeTick &&
                a.firstUpgradeSaleTick > a.upgradeTick && (g.gateSales != a.gateSales || g.completed != a.completed) :
                g.gateSlots == b.gateSlots && g.gateServiceTicks > 0 && g.gateServiceTicks < b.gateServiceTicks;
            string effect = AddBooths ? $"guichets {b.gateSlots} → {g.gateSlots}" :
                $"service du guichet {b.gateServiceTicks} → {g.gateServiceTicks} pas à {ParkSession.Hz} Hz";
            proof.checks = new[] {
                new Result {
                    id = "cycle-et-vente",
                    passed = proof.movementTick > 0 && b.cycleStartTick > 0 && b.cycleEndTick > b.cycleStartTick &&
                        b.gateSales > 0 && b.completed > 0 && b.firstGainTick > 0 && b.firstGainTick <= proof.decisionTick,
                    evidence = $"Tour du pas {b.cycleStartTick} au pas {b.cycleEndTick} · première vente au pas {b.firstGainTick} · " +
                        $"{b.gross} pièces et {b.completed} passages en 60 s"
                },
                new Result {
                    id = "deux-achats",
                    passed = a.purchased && g.purchased && a.debit == g.debit && a.purchaseTick == g.purchaseTick &&
                        a.upgradeTick > a.purchaseTick && a.slots > b.slots && a.gateSlots == b.gateSlots &&
                        g.slots == b.slots && gateEffect,
                    evidence = $"Achat de {a.debit} pièces au pas {proof.decisionTick} · places {b.slots} → {a.slots} · " +
                        $"{effect} · sans achat / places / guichet · billets {b.gateSales} / {a.gateSales} / {g.gateSales} · " +
                        $"passages {b.completed} / {a.completed} / {g.completed}"
                }
            };
            foreach (var check in proof.checks) if (!check.passed) errors.Add(check.id + " · " + check.evidence);
            yield return null;
            yield return new WaitForEndOfFrame();
            ParkShot(folder, "apres-achat.png", captures, errors);
        }
    }
}
