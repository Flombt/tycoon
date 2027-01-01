using System;
using UnityEngine;

namespace Snowlift
{
    // One instance for the domain. The simulation owns the phase and the manifest.
    // The carrier geometry is shared. Only the simulation assigns and moves passengers.
    public sealed partial class LiftSystem : MonoBehaviour
    {
        public const float CushionHeight = .46f;
        public const float RollerRadius = .155f;
        public static readonly Vector3 BarPivot = new Vector3(0, .86f, -.26f);
        public static readonly Vector3 ShieldPivot = new Vector3(0, 1.075f, -.26f);

        [Serializable]
        public sealed class Variant
        {
            public int Stage, Seats;
            public Vector3 LowerHinge,UpperHinge;
            public Mesh Frame, Restraint, Pedal, Shield, ShieldGlass, Windows;
            public Mesh Leaf, LeafGlass, SecondLeaf, SecondGlass;
            public Mesh Lower, Upper, LowerGlass, UpperGlass;
            public Mesh LowerRoof, UpperRoof, Grip, Supports, Sheave, Wheel, Gate;
            public float RoofHeight;
            public float DoorTravel, GatePitch, RackSide;
        }

        [Serializable]
        public sealed class Carrier
        {
            public Transform Root, Clamp;
            public MeshFilter Jaw;
            public MeshFilter Frame, Bar, Shield, ShieldGlass, Windows;
            public MeshFilter DoorA, GlassA, DoorB, GlassB;
            public Transform[] Seats;
            public MeshFilter[] Rests;
            public Transform[] Racks;
            public GameObject[] Skis;
            public MeshFilter[] Stows;
            [NonSerialized] public int Current;
            [NonSerialized] public int Capacity;
        }

        [Serializable]
        public sealed class Instrument
        {
            public MeshFilter Case;
            public Transform Needle;
            public Mesh[] Models;
            [NonSerialized] public int Level;
            [NonSerialized] public long Changed;
        }

        [Serializable]
        public sealed class Line
        {
            public Transform Root, DriveWheel, ReturnWheel;
            public Transform[] Rollers, Gates;
            public PassReader[] Readers;
            public MeshFilter Upper, Lower, LowerGlass, UpperGlass;
            public MeshFilter LowerRoof, UpperRoof, Supports, Drive, Return;
            public MeshFilter[] RollersMesh, GateMesh;
            public Transform Progress, Gear, Belt, Fan;
            public Instrument Speed, Fare;
            public GearTrolley[] LowerTrolleys, UpperTrolleys;
            public Mesh[] Pairs;
            public Mesh Board;
            public GameObject Locked, Running;
            public Variant[] Versions;
            public Carrier[] Fleet;
            [NonSerialized] public int Installed, LastLevel;
            [NonSerialized] public float Angle, SheaveAngle, LastDistance, BeltPhase;
            [NonSerialized] public long BoostTick, ShopTick;
        }

        [SerializeField] Line[] lines;
        StationSimulation previous;
        int previousSeason;
        long previousTick;

        public void Configure(Line[] source) => lines = source;

        // A slot is a virtual foot origin. Seat contact is .46 m above this
        // origin. Null for unreleased lines or a seat absent on this very chair.
        public Transform Anchor(int chairId, int seat)
        {
            Carrier c = Lookup(chairId);
            return c != null && (uint)seat < (uint)c.Capacity ? c.Seats[seat] : null;
        }

        internal PassReader ReaderFor(StationSimulation.Visitor v) =>
            lines[v.Lift].Readers[PassReader.Lane(v)];

        public Transform Rack(int chairId, int seat)
        {
            Carrier c = Lookup(chairId);
            return c != null && (uint)seat < (uint)c.Capacity && seat < c.Racks.Length ? c.Racks[seat] : null;
        }

        internal GearTrolley Trolley(int seat, bool upper)
        {
            if (lines == null || lines.Length <= 2) return null;
            var line = lines[2];
            var bank = upper ? line.UpperTrolleys : line.LowerTrolleys;
            return bank != null && (uint)seat < (uint)bank.Length ? bank[seat] : null;
        }

        Carrier Lookup(int id)
        {
            int line = id / 100, i = id % 100 - 1;
            if (lines == null || (uint)line >= (uint)lines.Length) return null;
            var l = lines[line];
            return !l.Root.gameObject.activeSelf || (uint)i >= (uint)l.Fleet.Length ||
                !l.Fleet[i].Root.gameObject.activeSelf ? null : l.Fleet[i];
        }

        static void Visible(GameObject go, bool show)
        {
            if (go != null && go.activeSelf != show) go.SetActive(show);
        }

        static void Bind(MeshFilter part, Mesh source)
        {
            if (part == null) return;
            part.sharedMesh = source;
            Visible(part.gameObject, source != null);
        }

        internal static Variant Version(Line line, int index, int stage)
        {
            if ((uint)index < (uint)line.Versions.Length && line.Versions[index].Stage == stage)
                return line.Versions[index];
            throw new InvalidOperationException("Gabarit de remontée manquant " + stage);
        }

        public static Vector3 RackPoint(int seat, int count, float side)
        {
            int row = count / 2;
            return new Vector3((seat%row-(row-1)*.5f)*DomainLayout.SeatPitch,.205f,seat<row?-side:side);
        }

        public static float GateX(int i, int count, float pitch) => (i - (count - 1) * .5f) * pitch;

        // The simulation preallocates both upland fleets in season two.
        // A closed gate marks a line with no open way back. The lower and
        // upper stations are visible as soon as the new season begins.
        public static bool Installed(StationSimulation sim, int lift) =>
            sim != null && (uint)lift < 3 && sim.FleetSize(lift)>0 && DomainLayout.Cable(lift)!=null &&
            (lift==0 || sim.Season>=2);

        // Evaluate from the position on the cable. This survives pause, fast-
        // forward, a restored game and an out-of-order editor preview.
        static float Ramp(float a, float b, float t)
        {
            float x = Mathf.Clamp01((t - a) / (b - a));
            return x * x * (3 - 2 * x);
        }

        public static float Closed(float distance, float unload, float speed)
        {
            if (distance > unload) return 0;
            return Ramp(.92f, 1.65f, distance / speed) *
                Ramp(.46f, 1.65f, (unload - distance) / speed);
        }

        public void Sync(StationSimulation sim, bool reduced)
        {
            if (sim == null || lines == null) return;
            bool reset = previous != sim || previousSeason != sim.Season || previousTick > sim.Tick;
            for (int i = 0; i < lines.Length; ++i)
            {
                Line line = lines[i];
                bool exists = Installed(sim,i);
                Visible(line.Root.gameObject, exists);
                if (!exists) continue;
                var facility = (Facility)((int)Facility.Turquoise + i);
                int level = sim.ActiveLevel(facility);
                int tier = AlpineEconomy.Tier(sim.ActiveLevel(facility, UpgradeAxis.Fare));
                Variant target = StationSkin(line, i, tier, sim.SeatTarget(i));
                float speed = Mathf.Max(.001f, sim.LiftMetersPerSecond(i));
                float length = DomainLayout.Cable(i).Length;
                float nearest = length, since = length, reference = 0;
                for (int k = 0; k < line.Fleet.Length; ++k)
                {
                    var chair = sim.FindChair(100 * i + k + 1);
                    Visible(line.Fleet[k].Root.gameObject, chair != null);
                    if (chair == null) continue;
                    MoveCarrier(line, chair, sim, speed, reduced, tier);
                    nearest = Mathf.Min(nearest, length - chair.Distance);
                    since = Mathf.Min(since, chair.Distance);
                    if (k == 0) reference = i==2 ? sim.HaulDistance(i) : chair.Distance;
                }
                bool open=sim.RouteOpen(i == 0 ? 0 : i + 1);
                for(int lane=0;lane<line.Readers.Length;lane++)
                    line.Readers[lane].Present(sim,i,lane,open,reduced);
                Hardware(line, i, target, level, open, sim,
                    nearest / speed, since / speed, reference, reset, reduced);
            }
            Retire(false);
            previous = sim;
            previousSeason = sim.Season;
            previousTick = sim.Tick;
        }
    }
}
