using System;
using System.Collections.Generic;

namespace MobileTycoon.Park
{
    // Site.json, schema 2. Written by IDLE_GAME_FACTORY, never by hand: the map,
    // the prices and the anchors each come from the tool that checks them.
    [Serializable]
    public sealed class ParkSpec
    {
        public int schema = 2;
        public string id, title, theme, currency;
        public string eventName, eventIcon, eventReason;
        public long startingCoins = 60;
        public int offlineLimitSeconds = 7200;
        public float offlineRate = .2f, walkSpeed = 1.48f;
        public int strollEvery, strollExtraSeconds;   // optional, both zero for earlier sites
        public int maxVisitors = 110;
        public ArrivalSpec arrival = new ArrivalSpec();
        public ParkingSpec parking = new ParkingSpec();
        public ZoneSpec[] zones;
        public FacilitySpec[] facilities;
        public GoodSpec[] goods = new GoodSpec[0];   // production chain; empty = every building works on its own
        public NodeSpec[] nodes;
        public EdgeSpec[] edges;
        public GoalSpec[] goals;
        public SeasonSpec season = new SeasonSpec();

        // A new park is ready and empty: buildings stand, nobody is inside, the first car is on the road.
        // The player sees the first guest arrive, pay and ride. Nothing is ever simulated beforehand.
        public ParkSession OpenForVisitors() => new ParkSession(this);

        public void Validate()
        {
            Need(schema == 2, "schéma 2 attendu");
            Need(Id(id) && Text(title), "identité du jeu");
            Need(startingCoins >= 0 && offlineLimitSeconds >= 0 && offlineLimitSeconds <= 86400, "départ ou absence");
            Need(offlineRate >= 0 && offlineRate <= 1 && walkSpeed > .5f && walkSpeed < 3, "cadence");
            Need(zones != null && zones.Length > 0 && zones.Length <= 8, "zones");
            Need(nodes != null && nodes.Length > 1 && edges != null && edges.Length > 0, "réseau de chemins");
            Need(maxVisitors >= 20 && arrival != null && arrival.gapMin >= 2 && arrival.gapMax >= arrival.gapMin && arrival.gapMax <= 38 &&
                arrival.groupMin >= 1 && arrival.groupMax >= arrival.groupMin && arrival.busShare >= .1f && arrival.busShare <= .6f, "arrivées");
            Need(facilities != null && facilities.Length > 0 && facilities.Length <= 60, "installations");
            Need(parking != null && parking.levels != null && parking.levels.Length > 0 && parking.roadHalf > 20 && parking.lotSpeed > .5f, "parking");
            Need((uint)parking.node < nodes.Length && (uint)parking.shuttleNode < nodes.Length, "accès du parking");
            if (Text(eventName))
                Need(Text(eventIcon) && Text(eventReason) && (uint)parking.coachNode < nodes.Length &&
                    parking.coachNode != parking.node && parking.coachNode != parking.shuttleNode, "quai des excursions");
            for (int k = 0; k < parking.levels.Length; k++)
            {
                var l = parking.levels[k];
                Need((l.pits == null || l.pits.Length % 4 == 0 && l.pits.Length <= 16) && (l.clearings == null || l.clearings.Length % 4 == 0), "sol du parking");
                Need(l.stalls > 0 && l.places != null && l.places.Length == l.stalls && (k == 0 || l.stalls > parking.levels[k - 1].stalls), "places du parking");
                foreach (var s in l.places) Need(Way(s.arrive) && Way(s.back) && Way(s.leave) && Way(s.walk), "trajets du parking");
            }
            foreach (var e in edges)
                Need((uint)e.a < nodes.Length && (uint)e.b < nodes.Length && e.a != e.b && (uint)e.zone < zones.Length, "chemin");
            Need(strollEvery == 0 && strollExtraSeconds == 0 || strollEvery >= 2 && strollEvery <= 100 &&
                strollExtraSeconds >= 10 && strollExtraSeconds <= 120, "cadence des promenades");
            int stops = 0;
            for (int i = 0; i < nodes.Length; i++)
            {
                Need(nodes[i] != null, "nœud de promenade");
                if (nodes[i].rejoinPlusOne == 0) continue;
                int target = nodes[i].rejoinPlusOne - 1;
                Need((uint)target < nodes.Length && nodes[i].pause && nodes[target] != null && nodes[target].pause &&
                    nodes[target].rejoinPlusOne == 0 && Array.Exists(edges, e =>
                        e.a == i && e.b == target || e.a == target && e.b == i), "carrefour de retour de promenade");
                stops++;
            }
            Need((stops == 0) == (strollEvery == 0), "haltes de promenade");
            var ids = new HashSet<string>();
            int gates = 0;
            foreach (var f in facilities)
            {
                Need(Id(f.id) && ids.Add(f.id) && Text(f.label), "identifiant " + f.id);
                Need((uint)f.zone < zones.Length && (uint)f.door < nodes.Length && (uint)f.leave < nodes.Length, "accès de " + f.id);
                Need(f.levels != null && f.levels.Length > 0 && f.levels.Length <= 10, "paliers de " + f.id);
                Need(f.queue != null && f.queue.Length >= 4 && f.queue.Length % 2 == 0, "file de " + f.id);
                Need(f.openLevel >= 0 && f.openLevel <= f.levels.Length && f.fare >= 0, "départ de " + f.id);
                Need(f.speedCosts != null && f.fareCosts != null, "améliorations de " + f.id);
                foreach (var l in f.levels)
                    Need(l.slots > 0 && l.slots <= 32 && l.queue > 0 && l.seconds >= .5f && l.headway >= .2f && l.workSeconds > 0 &&
                        l.cost >= 0 && (l.places == null || l.places.Length == 0 || l.places.Length == l.slots), "palier de " + f.id);
                if (f.role == "entrance") { gates++; Need(f.openLevel > 0, "l'entrée doit être ouverte"); }
            }
            Need(gates == 1, "une seule entrée");
            Need(goods != null && goods.Length <= 6, "biens");
            var made = new HashSet<string>();
            foreach (var g in goods)
            {
                Need(Id(g.id) && made.Add(g.id) && Text(g.label) && g.start >= 0 && g.room > 0 && g.start <= g.room, "bien " + g.id);
                Need(Array.Exists(facilities, f => f.gives == g.id), "personne ne fabrique " + g.id);
            }
            foreach (var f in facilities)
            {
                Need(string.IsNullOrEmpty(f.takes) || made.Contains(f.takes) && f.takesCount > 0, "matière de " + f.id);
                Need(string.IsNullOrEmpty(f.gives) || made.Contains(f.gives) && f.givesCount > 0, "production de " + f.id);
                Need(string.IsNullOrEmpty(f.takes) || f.takes != f.gives, "boucle de " + f.id);
                Need(f.role != "entrance" || string.IsNullOrEmpty(f.takes) && string.IsNullOrEmpty(f.gives), "l'entrée ne produit rien");
            }
            // At least one activity needs nothing: the first guests always have something to do.
            Need(goods.Length == 0 || Array.Exists(facilities, f => f.role == "activity" && f.openLevel > 0 && string.IsNullOrEmpty(f.takes)), "source de la chaîne");
            foreach (var f in facilities) Need(string.IsNullOrEmpty(f.requires) || ids.Contains(f.requires), "prérequis de " + f.id);
        }

        static bool Way(float[] l) => l != null && l.Length >= 6 && l.Length % 3 == 0;
        static bool Text(string s) => !string.IsNullOrWhiteSpace(s) && s.Length <= 80;
        static bool Id(string s)
        {
            if (string.IsNullOrEmpty(s) || s.Length > 48 || s[0] < 'a' || s[0] > 'z') return false;
            foreach (char c in s) if (!(c >= 'a' && c <= 'z') && !(c >= '0' && c <= '9') && c != '-') return false;
            return true;
        }
        static void Need(bool ok, string what) { if (!ok) throw new FormatException("Site invalide · " + what); }
    }

    [Serializable]
    public sealed class ArrivalSpec
    {
        public float appealGain = .11f;
        // Cars come at irregular intervals inside this range: short while the car park is empty, long when it is nearly full.
        public float gapMin = 8, gapMax = 32;
        public float busShare = .15f;          // of the visitors the park may hold, kept for the shuttle so that it never comes for nobody
        public int groupMin = 1, groupMax = 4;
    }

    [Serializable]
    public sealed class ParkingSpec
    {
        public string label = "Parking";
        public float x, z;              // centre of the car park, south of the road
        public float roadZ, roadWidth = 6.6f, roadHalf = 60, carSpeed = 7, lotSpeed = 3.6f;
        public int coachNode = -1;
        public int node, shuttleNode;   // the crossing on the park side, the shuttle stop
        public float shuttleX;
        // The road runs straight in front of the car park, then turns away to the south on both sides. 0 = straight for ever.
        public float bendFrom, bendRadius = 24, bendAngle = 82;
        public ParkingLevel[] levels;
    }

    [Serializable]
    public sealed class ParkingLevel
    {
        public string stage;
        public int stalls, cost, shuttleSeats;
        public float shuttleSeconds, workSeconds = 3;
        public float west, east;        // what the model covers, from its centre
        public float south;             // the same towards the south, negative; 0 = the seven metres of the first car park
        public float[] pits = new float[0];       // west, east, south, north: the ground opens there and the model brings its own
        public float[] clearings = new float[0];  // same order: what is cleared around the model, when it is not all of it
        public bool modelForecourt;   // the opening model supplies its own surface and bay paint
        public float South => south < 0 ? south : -7;
        public StallSpec[] places;
    }

    // x,height,z from the centre of the car park. The model was driven and walked along these lines
    // when it was built: they never touch it, nor the cars next to them.
    [Serializable]
    public sealed class StallSpec
    {
        public int id;                  // the same place keeps its number from one level to the next
        public float[] arrive, back, leave, walk;
    }

    [Serializable]
    public sealed class ZoneSpec
    {
        public string id, label, tagline;
        public int cost, needOpen;      // paid land, after this many open buildings
        public float x0, x1, z0, z1;
    }

    // Something made by one building and used by another. Stock is taken when a place is
    // booked, never later: nobody can stand in a line waiting for a delivery.
    [Serializable]
    public sealed class GoodSpec
    {
        public string id, label, icon, color;
        public int start, room = 10;
    }

    [Serializable] public sealed class NodeSpec { public float x, z; public bool pause; public int rejoinPlusOne; }
    [Serializable] public sealed class EdgeSpec { public int a, b, zone; public float width = 3; }

    [Serializable]
    public sealed class FacilitySpec
    {
        public string id, label, activity, unit, role, requires, sound;
        public int zone, door, leave, openLevel, fare;
        public float x, z, width, depth, height, appeal = 1;
        public float west, east;        // its forecourt along the street, joined to the next one
        public bool batch, wear;        // wear: the visitor leaves in the park outfit
        public float boardSeconds = 8;
        public float[] queue;           // x,z from the counter to the end of the line
        public string takes, gives;     // goods used and made by one visit
        public int takesCount, givesCount;
        public LevelSpec[] levels;
        public int[] speedCosts, fareCosts;
        public string speedLabel, fareLabel;
        public P3 Origin => new P3(x, 0, z);
    }

    [Serializable]
    public sealed class LevelSpec
    {
        public string stage, benefit;
        public int cost, slots = 1, queue = 4;
        public int store;                // room this level adds for what the building makes
        public float seconds = 5, headway = 1, workSeconds = 3;
        public PlaceSpec[] places;
    }

    // One place: walk in, do the activity, walk out. Flat x,y,z triples, local to
    // the building, read from the exported model so that nobody floats or clips.
    [Serializable]
    public sealed class PlaceSpec
    {
        public int lane, laps = 1;       // laps: a closed ride is run several times during a long stay
        public float axisX, axisZ, turns; // rigid carousel pivot in building space, turns per cycle
        public string mode, pose, prop;   // prop: what the visitor rides or holds, a model name
        public float cap;
        public float[] access, ride, leave;
    }

    [Serializable] public sealed class GoalSpec { public string label, kind, target; public int count, reward; }
    [Serializable] public sealed class SeasonSpec { public int incomePercent = 50, pricePercent = 7; }
}
