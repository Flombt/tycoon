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
        public long startingCoins = 60;
        public int offlineLimitSeconds = 7200;
        public float offlineRate = .5f, walkSpeed = 1.48f;
        public int maxVisitors = 110, warmSeconds = 80;   // a new park opens with guests already inside
        public ArrivalSpec arrival = new ArrivalSpec();
        public ParkingSpec parking = new ParkingSpec();
        public ZoneSpec[] zones;
        public FacilitySpec[] facilities;
        public NodeSpec[] nodes;
        public EdgeSpec[] edges;
        public GoalSpec[] goals;
        public SeasonSpec season = new SeasonSpec();

        public void Validate()
        {
            Need(schema == 2, "schéma 2 attendu");
            Need(Id(id) && Text(title), "identité du jeu");
            Need(startingCoins >= 0 && offlineLimitSeconds >= 0 && offlineLimitSeconds <= 86400, "départ ou absence");
            Need(offlineRate >= 0 && offlineRate <= 1 && walkSpeed > .5f && walkSpeed < 3, "cadence");
            Need(zones != null && zones.Length > 0 && zones.Length <= 8, "zones");
            Need(nodes != null && nodes.Length > 1 && edges != null && edges.Length > 0, "réseau de chemins");
            Need(facilities != null && facilities.Length > 0 && facilities.Length <= 60, "installations");
            Need(parking.stalls != null && parking.stalls.Length >= 2 && parking.levels != null && parking.levels.Length > 0, "parking");
            Need((uint)parking.node < nodes.Length && (uint)parking.shuttleNode < nodes.Length, "accès du parking");
            foreach (var l in parking.levels) Need(l.stalls > 0 && l.stalls <= parking.stalls.Length / 2, "places du parking");
            foreach (var e in edges)
                Need((uint)e.a < nodes.Length && (uint)e.b < nodes.Length && e.a != e.b && (uint)e.zone < zones.Length, "chemin");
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
            foreach (var f in facilities) Need(string.IsNullOrEmpty(f.requires) || ids.Contains(f.requires), "prérequis de " + f.id);
        }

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
        public float carSeconds = 9, appealGain = .11f;
        public int groupMin = 1, groupMax = 4;
    }

    [Serializable]
    public sealed class ParkingSpec
    {
        public string label = "Parking";
        public float roadZ, roadHalf = 60, carSpeed = 7;
        public int node, shuttleNode;
        public float shuttleX;
        public float[] stalls;          // x,z of every stall of the largest level
        public ParkingLevel[] levels;
    }

    [Serializable]
    public sealed class ParkingLevel
    {
        public string stage;
        public int stalls, cost, shuttleSeats;
        public float shuttleSeconds, workSeconds = 3;
    }

    [Serializable]
    public sealed class ZoneSpec
    {
        public string id, label, tagline;
        public int cost, needOpen;      // paid land, after this many open buildings
        public float x0, x1, z0, z1;
    }

    [Serializable] public sealed class NodeSpec { public float x, z; public bool pause; }
    [Serializable] public sealed class EdgeSpec { public int a, b, zone; public float width = 3; }

    [Serializable]
    public sealed class FacilitySpec
    {
        public string id, label, activity, unit, role, requires, sound;
        public int zone, door, leave, openLevel, fare;
        public float x, z, width, depth, height, appeal = 1;
        public bool batch, wear;        // wear: the visitor leaves in the park outfit
        public float boardSeconds = 8;
        public float[] queue;           // x,z from the counter to the end of the line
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
        public float seconds = 5, headway = 1, workSeconds = 3;
        public PlaceSpec[] places;
    }

    // One place: walk in, do the activity, walk out. Flat x,y,z triples, local to
    // the building, read from the exported model so that nobody floats or clips.
    [Serializable]
    public sealed class PlaceSpec
    {
        public int lane, laps = 1;       // laps: a closed ride is run several times during a long stay
        public string mode, pose, prop;   // prop: what the visitor rides or holds, a model name
        public float cap;
        public float[] access, ride, leave;
    }

    [Serializable] public sealed class GoalSpec { public string label, kind, target; public int count, reward; }
    [Serializable] public sealed class SeasonSpec { public int incomePercent = 50, pricePercent = 7; }
}
