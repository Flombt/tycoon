using System.Collections.Generic;

namespace Vallee
{
    // Ce que contient une carte. Config/Site.cs la remplit, la simulation et la vue la lisent.
    public struct PathNode { public double x, z; public bool pause; }
    public sealed class Edge { public int a, b, zone; public double width; }
    public sealed class Zone { public string id, label; public double cost; public int needOpen; }
    public sealed class Goal { public string label, kind, target; public int count, gems; public double reward; }

    // Une place : comment on y va, où l'on se tient, par où l'on repart. Dans le repère du bâtiment.
    public sealed class Place
    {
        public int lane, laps = 1;
        public string pose, prop;
        public double cap, angle;
        public P[] access, ride, leave;
        public double[] table, tree;
    }
    public sealed class Level { public int slots, queue; public double seconds, headway, workSeconds, cost; public Place[] places; }
    public sealed class Facility
    {
        public string id, label, unit, role, mode, pose, icon, job, speedLabel, fareLabel;
        public int zone, openLevel, tree, door, leave;
        public double x, z, w, d, h, street, appeal = 1, fare, cost, up;
        public bool batch;
        public double boardSeconds;
        public int[] n, q;
        public double[] s, headway = { 1 };
        public double[] doorAt, leaveAt;
        public P[] queue;
        public Level[] levels;
        public double[] speedCosts, fareCosts;
    }
    public sealed class Stall { public int id, nose; public double x, z; public P[] arrive, back, leave, walk; }
    public sealed class ParkingLevel { public int stalls, shuttleSeats; public int[] places; public double shuttleSeconds, cost, workSeconds; }
    public sealed class Parking
    {
        public string label;
        public double road, shuttleX, coachX;
        public Line centre;
        public P[] north;
        public int node, shuttleNode, coachNode;
        public List<Stall> spots;
        public ParkingLevel[] levels;
    }
    // gap : secondes entre deux voitures ; fill, crowded, packed : part du parking visée, où l'on commence à rentrer, où l'on ralentit ;
    // visit : durée d'une visite, par place de parking et bornée ; visitKept : part toujours accordée ; lateSeconds : gardées pour le sapin.
    public sealed class Arrival
    {
        public double gapMin, gapMax, gapFull, fill, crowded, packed, busShare, visitStall, visitMin, visitMax, visitKept, lateSeconds, appealGain;
        public int groupMin, groupMax;
    }
    public sealed class Site
    {
        public int schema;
        public string id, title, eventName;
        public double startingCoins, offlineLimitSeconds, offlineRate, walkSpeed;
        public int maxVisitors, incomePercent, pricePercent;
        public Arrival arrival;
        public Zone[] zones;
        public List<Facility> facilities;
        public List<PathNode> nodes;
        public List<Edge> edges;
        public Goal[] goals;
        public Parking parking;
        public int Find(string facility) => facilities.FindIndex(f => f.id == facility);
    }
}
