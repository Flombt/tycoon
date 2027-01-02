using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MobileTycoon.Park
{
    // The miniature: one ground that grows with every purchase, the forest that steps back, buildings
    // and their works, cars and shuttle. Nothing shows where the next building will stand. Reads the session, never changes it.
    public sealed class ParkWorld : IDisposable
    {
        const int Lot = 1000;         // the car park among the buildings, for its keeper

        sealed class Building
        {
            public Transform root;
            public GameObject model, site;
            public int level = -1;
            public bool working;
            public MeshRenderer near, far;
            public readonly List<(Transform t, MobileSpec spec, Vector3 rest)> mobiles = new List<(Transform, MobileSpec, Vector3)>();
            public readonly List<DialPart> outline = new List<DialPart>();
            public Curtain[] curtains;
            public float born = -10;
        }

        // One mesh per opening. The exported top edge stays on the lintel.
        sealed class Curtain
        {
            public Transform part;
            public float closed, fraction;
        }

        static void Curtains(ParkSession game, int facility, Building building, float fraction, bool reduced)
        {
            var curtains = building.curtains;
            if (curtains == null) return;
            foreach (var curtain in curtains) if (curtain != null) curtain.fraction = 0;
            // A reservation is made before arrival. During departure the next guest may
            // already hold that slot, but neither should make the curtain cross the path.
            var guests = game.Visitors;
            for (int j = 0; j < guests.Count; j++)
            {
                var guest = guests[j];
                if (guest.phase != Phase.Ride || guest.goal != facility || guest.level != building.level ||
                    guest.slot < 0 || guest.slot >= curtains.Length || curtains[guest.slot] == null) continue;
                float duration = guest.until - guest.since;
                if (duration <= 0) continue;
                float age = game.Tick - guest.since - 1 + Mathf.Clamp01(fraction);
                float ramp = Mathf.Min(.28f * ParkSession.Hz, duration * .2f);
                float t = Mathf.Min(age, duration - age) / ramp;
                curtains[guest.slot].fraction = reduced ? 1 : Mathf.SmoothStep(0, 1, t);
            }
            foreach (var curtain in curtains)
                if (curtain != null)
                    curtain.part.localScale = new Vector3(1, Mathf.Lerp(1, curtain.closed, curtain.fraction), 1);
        }

        // A world-aligned box contains large empty corners above a round canopy.
        // Cache its real projected crest. Camera translations, zoom and lift travel
        // do not change the direction of projection in the mesh's local space.
        sealed class DialPart
        {
            readonly MeshRenderer renderer;
            readonly Mesh mesh;
            readonly bool spin, swing;
            public bool Turns => spin;
            Vector3 direction;
            float support;

            public DialPart(MeshRenderer renderer, Mesh mesh, string motion = null)
            {
                this.renderer = renderer;
                this.mesh = mesh;
                spin = motion == "rotation" || motion == "toupie";
                swing = motion == "balance";
            }

            public float Top(Vector3 up, List<Vector3> scratch)
            {
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) return float.NegativeInfinity;
                var matrix = renderer.localToWorldMatrix;
                var axis = matrix.transpose.MultiplyVector(up);
                // While a building grows or swings its local axis changes each frame.
                if (swing || !mesh.isReadable || Mathf.Abs(axis.sqrMagnitude - 1) > .0001f)
                {
                    var box = renderer.bounds;
                    return Vector3.Dot(up, box.center) +
                        Vector3.Dot(new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z)), box.extents);
                }
                // A spinning part sweeps a circle. Its envelope keeps the dial steady.
                if (spin) axis = new Vector3(Mathf.Sqrt(axis.x * axis.x + axis.z * axis.z), axis.y, 0);
                if (axis != direction)
                {
                    direction = axis;
                    mesh.GetVertices(scratch);
                    support = float.NegativeInfinity;
                    foreach (var vertex in scratch)
                    {
                        float y = spin ? axis.x * Mathf.Sqrt(vertex.x * vertex.x + vertex.z * vertex.z) + axis.y * vertex.y
                                       : Vector3.Dot(axis, vertex);
                        support = Mathf.Max(support, y);
                    }
                }
                return Vector3.Dot(up, matrix.MultiplyPoint3x4(Vector3.zero)) + support;
            }
        }

        sealed class Flock     // one kind of prop
        {
            public ModelEntry model;
            public readonly List<Vector4> places = new List<Vector4>();   // x, z, turn, size
            public Matrix4x4[] at, view;
            public float[] size;       // 0 to 1, how far it has grown
            public bool[] stands;
            public bool wild, moving;  // wild: the forest, wherever the ground is not open
        }

        sealed class Vehicle { public GameObject go; public Transform door; public float open; public bool seen; }

        readonly ParkCatalog catalog;
        readonly ParkSheet sheet;
        readonly ParkSpec spec;
        readonly Transform root;
        readonly Building[] buildings;
        readonly List<Flock> flocks = new List<Flock>();
        readonly ParkGround ground;
        readonly ParkScenery scenery;       // absent: the former forest, one model beside the other
        readonly bool[] courts, ways;
        readonly Dictionary<int, Vehicle> cars = new Dictionary<int, Vehicle>();
        readonly Dictionary<string, StageSpec> stages = new Dictionary<string, StageSpec>();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<int> gone = new List<int>();
        readonly ParkCrowd crowd;
        readonly ColorSpec c;
        readonly Building park = new Building();
        readonly float half;         // of the road
        GameObject shuttle, charter, eventVehicle;
        float eventDrive;
        bool turning;
        long laneTick = -1;
        float laneStill;
        MeshRenderer visitMesh, coachMesh;
        public bool Stopped => eventDrive >= 1 && !turning && eventVehicle && eventVehicle.activeSelf;
        internal Bounds? EventBounds => visitMesh && eventVehicle.activeSelf ? visitMesh.bounds : (Bounds?)null;
        internal Bounds? CoachBounds => coachMesh && charter.activeSelf ? coachMesh.bounds : (Bounds?)null;
        public bool OnEvent(Ray ray)
        {
            if (!Stopped || !(EventBounds is Bounds bounds)) return false;
            bounds.Expand(.18f);
            return bounds.IntersectRay(ray);
        }
        int lotGround, openings, propsVersion = -1;
        ParkSession shown;
        bool far;
        long season = -1;
        public ParkCrowd Crowd => crowd;
        public ParkGround Land => ground;
        public ParkScenery Scenery => scenery;
        internal Bounds? Information { get; private set; }
        bool Orbital => !string.IsNullOrEmpty(c.dalle);
        ParkRoad road;
        float Straight => road.Turns ? road.From : 400;      // how far the road and its lay-bys go straight

        readonly List<Vector3> crestVertices = new List<Vector3>();

        internal Vector3 CycleAnchor(int i, Vector3 up, float highestRider)
        {
            var building = buildings[i];
            var axis = building.root.position;
            float top = highestRider;
            // A carousel carries its own dial: gardens and towers behind it would lift the dial over an empty path.
            bool turns = false;
            foreach (var part in building.outline) turns |= part.Turns;
            foreach (var part in building.outline) if (!turns || part.Turns) top = Mathf.Max(top, part.Top(up, crestVertices));
            if (float.IsNegativeInfinity(top)) return Head(i);
            // Orthographic projection: keep the screen X of the attraction's axis.
            return axis + up * (top - Vector3.Dot(up, axis));
        }

#if UNITY_EDITOR || PARK_REVIEW
        internal EmployeeSpec[] ReviewTeam(string id, int level) =>
            stages.TryGetValue(id + "/" + level, out var stage) && stage.employes != null
                ? stage.employes : System.Array.Empty<EmployeeSpec>();

        internal Transform ReviewPlatform(int i, string kind)
        {
            foreach (var (part, motion, _) in buildings[i].mobiles)
                if (motion.sorte == kind) return part;
            return null;
        }

        internal Transform ReviewCurtain(int i, int slot)
        {
            var row = buildings[i].curtains;
            return row != null && slot >= 0 && slot < row.Length ? row[slot]?.part : null;
        }
#endif

        public ParkWorld(ParkCatalog catalog, ParkSheet sheet, ParkSpec spec, Transform parent, Camera lens, Light sun)
        {
            this.catalog = catalog;
            this.sheet = sheet;
            this.spec = spec;
            half = spec.parking.roadWidth * .5f;
            road = new ParkRoad(spec.parking);
            c = sheet.colors;
            root = new GameObject("Parc").transform;
            root.SetParent(parent, false);
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = ParkTools.Hex(c.lisiere);
            sun.color = ParkTools.Hex(c.soleil);
            sun.intensity = 1.04f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .58f;
            sun.shadowBias = .04f;
            sun.shadowNormalBias = .25f;
            sun.transform.rotation = Quaternion.Euler(49, 35, 0);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            Color sky = ParkTools.Hex(c.ciel), shade = ParkTools.Hex(c.ombre);
            RenderSettings.ambientSkyColor = Color.Lerp(sky, Color.white, .1f) * .58f;
            RenderSettings.ambientEquatorColor = Color.Lerp(shade, sky, .45f) * .60f;
            RenderSettings.ambientGroundColor = Color.Lerp(shade, ParkTools.Hex(c.sol), .55f) * .48f;
            RenderSettings.fog = false;
            QualitySettings.shadowCascades = 1;
            QualitySettings.shadows = ShadowQuality.All;
            QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
            catalog.water.color = ParkTools.Hex(c.eau);
            foreach (var s in sheet.stages) stages[s.id + "/" + s.level] = s;
            crowd = new ParkCrowd(catalog, sheet);
            buildings = new Building[spec.facilities.Length];
            for (int i = 0; i < buildings.Length; i++)
            {
                var f = spec.facilities[i];
                var t = new GameObject(f.id).transform;
                t.SetParent(root, false);
                t.localPosition = new Vector3(f.x, 0, f.z);
                buildings[i] = new Building { root = t };
            }
            park.root = new GameObject("parking").transform;
            park.root.SetParent(root, false);
            park.root.localPosition = new Vector3(spec.parking.x, 0, spec.parking.z);
            courts = new bool[spec.facilities.Length];
            ways = new bool[spec.edges.Length];
            if (catalog.landscape) scenery = new ParkScenery(catalog, spec, road);
            ground = Ground();
            if (scenery != null) ground.Wander = scenery.land.Wander;
            gateIndex = Array.FindIndex(spec.facilities, f => f.role == "entrance");
            Skyline = new ParkPanorama(spec, Flat, scenery != null, sheet.decor, sheet.stages);
            crowd.Audience(Landmark, Skyline.Stand);
            Decorate();
            var entrance = spec.facilities[gateIndex];
            bool missing = !Information.HasValue;
            if (missing) Information = new Bounds(new Vector3(entrance.x + entrance.width * .5f + 3.1f, 1.5f, entrance.z), new Vector3(4.2f, 3, 3.8f));
            var arrival = new ParkArrival(spec);
            Furnish(arrival.Build(spec, Information.Value, missing, DeliveryCourt), "Accueil · parvis");
            arrivalPads = arrival.Pads;
            kerbside = arrival.Kerbside;
            arrivalPaint = Furnish(new ParkArrival(spec).Parking(spec), "Accueil · places");
        }

        GameObject Furnish(ParkShapes shapes, string name)
        {
            var obj = Flat(shapes, name);
            obj.GetComponent<MeshFilter>().sharedMesh.RecalculateNormals();
            obj.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            return obj;
        }

        public void Dispose()
        {
            crowd.Dispose();
            ground.Dispose();
            scenery?.Dispose();
            foreach (var m in meshes) UnityEngine.Object.Destroy(m);
            if (root) UnityEngine.Object.Destroy(root.gameObject);
        }

        GameObject Flat(ParkShapes s, string name, Transform parent = null)
        {
            var mesh = s.Build(name);
            meshes.Add(mesh);
            var go = new GameObject(name);
            go.transform.SetParent(parent ? parent : root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = catalog.marks;
            r.shadowCastingMode = ShadowCastingMode.Off;
            return go;
        }

        // ------------------------------------------------------------ ground and paths
        ParkGround Ground()
        {
            var m = catalog.ground;
            foreach (var (name, hex) in new[] { ("_Forest", c.lisiere), ("_Rim", c.bord), ("_Soil", c.sol), ("_Way", c.chemin), ("_Curb", c.bordure), ("_Tarmac", c.route) }) m.SetColor(name, ParkTools.Hex(hex));
            bool deck = Orbital;
            m.SetFloat("_Deck", deck ? 1 : 0);
            if (deck)
            {
                m.SetColor("_Seam", ParkTools.Hex(c.dalle));
                for (int i = 0; i < Mathf.Min(3, spec.zones.Length); i++)
                {
                    var q = spec.zones[i];
                    float x = i == 0 ? -19 : (q.x0 + q.x1 < 0 ? q.x1 + 6 : q.x0 - 6);
                    float zPlanet = i == 0 ? 2 : (q.z0 + q.z1) * .5f;
                    m.SetVector("_Orbit" + i, new Vector4(x, zPlanet, 6 + 2 * i, 0));
                }
            }
            float z = spec.parking.roadZ, bay = spec.parking.shuttleX, x0 = bay - 14, x1 = -x0, z1 = 0;
            foreach (var q in spec.zones) { x0 = Mathf.Min(x0, q.x0 - 10); x1 = Mathf.Max(x1, q.x1 + 10); z1 = Mathf.Max(z1, q.z1 + 10); }
            foreach (var q in spec.parking.levels) { x0 = Mathf.Min(x0, spec.parking.x + q.west - 8); x1 = Mathf.Max(x1, spec.parking.x + q.east + 8); }
            if (road.Turns) { x0 = Mathf.Min(x0, -road.From - 6); x1 = Mathf.Max(x1, road.From + 6); }
            float z0 = spec.parking.z - 14;
            foreach (var q in spec.parking.levels) z0 = Mathf.Min(z0, spec.parking.z + q.South - 7);
            m.SetFloat("_HasLand", 0);
            var plane = new ParkShapes();
            plane.Rect(-320, 320, -340, z1 + 320, -.012f, Color.white);
            var floor = Flat(plane, "Sol");
            floor.GetComponent<MeshRenderer>().sharedMaterial = m;
            if (scenery != null) floor.GetComponent<MeshFilter>().sharedMesh = scenery.Ground(m);
            var marks = new ParkShapes();
            var paint = new Color(1, .97f, .88f, 0);
            float walk = Node(spec.parking.node).x;
            if (!deck)
                for (float x = -238; x < 238; x += 5) if (Mathf.Abs(x + 1.1f - walk) > 4)
                {
                    if (!road.Turns || Mathf.Abs(x) < road.From - 3) { marks.Rect(x, x + 2.2f, z - .07f, z + .07f, -.004f, paint); continue; }
                    Vector3 P(float along, float across) { var at = road.Fold(new Vector3(along, -.004f, z + across), out _); return at; }
                    marks.Quad(P(x, -.07f), P(x, .07f), P(x + 2.2f, .07f), P(x + 2.2f, -.07f), paint);
                }
            // The zebra crossing: everyone who comes by car uses it, and nobody crosses elsewhere.
            const int bars = 7;
            for (int i = 0; i < bars; i++)
            {
                float mid = z - half + (i + .5f) * 2 * half / bars;
                if (deck)
                    marks.Rect(walk - 1.55f, walk + 1.55f, mid - .13f, mid + .13f, -.004f, new Color(.22f, .95f, 1, 0));
                else
                    marks.Rect(walk - 1.55f, walk + 1.55f, mid - .24f, mid + .24f, -.004f, paint);
            }
            Flat(marks, "Marquages");
            return new ParkGround(m, x0, x1, z0, z1, z, half, road);
        }

        // What is open today, and what a purchase has just opened: the ground grows there and nowhere else.
        void Open(ParkSession game, bool reduced)
        {
            bool fresh = shown != game || season != game.State.season;
            for (int i = 0; i < courts.Length && !fresh; i++) fresh = courts[i] && !game.Raised(i);
            int lot = Mathf.Min(game.State.parkingLevel + (game.State.parkingAt != 0 ? 1 : 0), spec.parking.levels.Length);
            if (lotGround > lot) fresh = true;
            if (fresh)
            {
                shown = game;
                season = game.State.season;
                ground.Clear();
                Array.Clear(courts, 0, courts.Length);
                Array.Clear(ways, 0, ways.Length);
                lotGround = 0;
                openings = -1;
                // The road, the bus bay beside the pavement where its passengers appear, and the end of the crossing.
                float z = spec.parking.roadZ, bay = spec.parking.shuttleX;
                Vector3 kerb = Node(spec.parking.node);
                ground.Open(new List<ParkGround.Shape>
                {
                    ParkGround.Shape.Area(ParkGround.Layer.Tarmac, Orbital ? -20 : -Straight, Orbital ? 20 : Straight, z - half, z + half, 0),
                    ParkGround.Shape.Area(ParkGround.Layer.Way, kerb.x - 1.85f, kerb.x + 1.85f, z + half - .4f, kerb.z + .5f, .3f),
                    ParkGround.Shape.Area(ParkGround.Layer.Soil, kerb.x - 4.5f, kerb.x + 4.5f, z, kerb.z + 3, 2.5f),
                    ParkGround.Shape.Area(ParkGround.Layer.Tarmac, bay - 8.7f, bay + 10.5f, z, z + half + 2.5f, .9f),
                    ParkGround.Shape.Area(ParkGround.Layer.Soil, bay - 10.5f, bay + 11.5f, z, Node(spec.parking.shuttleNode).z + 3, 2.5f)
                }, true);
                if (Information is Bounds info)
                {
                    const float clearance = 2.4f;
                    ground.Open(new List<ParkGround.Shape>
                    {
                        ParkGround.Shape.Area(ParkGround.Layer.Soil, info.min.x - clearance, info.max.x + clearance,
                            info.min.z - clearance, info.max.z + clearance, 1f)
                    }, true);
                }
                if (game.HasEvent)
                {
                    float start = Node(spec.parking.coachNode).x - 1.7f;
                    var stop = DeliveryStop;
                    float turn = CoachStop.x;
                    var service = new List<ParkGround.Shape>
                    {
                        ParkGround.Shape.Area(ParkGround.Layer.Soil, start - 1, Orbital ? 21 : Straight, z, z + half + 3.2f, 1),
                        ParkGround.Shape.Area(ParkGround.Layer.Tarmac, start, Orbital ? 20 : road.Turns ? road.From - 2 : 400, z, z + half + 2.08f, .8f),
                        // The coach swings its tail over the kerb as it turns round.
                        ParkGround.Shape.Area(ParkGround.Layer.Soil, turn - 5, turn + 5, z, z + half + 4.4f, 1),
                        ParkGround.Shape.Area(ParkGround.Layer.Tarmac, turn - 4, turn + 4, z, z + half + 3.3f, .8f),
                        ParkGround.Shape.Area(ParkGround.Layer.Tarmac, turn - 5.1f, turn + 4, z, z + half + 1.1f, .8f),
                        ParkGround.Shape.Area(ParkGround.Layer.Soil, stop.x - 4.7f, stop.x + 7, stop.z - 2, stop.z + 5.9f, 2),
                        ParkGround.Shape.Area(ParkGround.Layer.Tarmac, stop.x - 4, stop.x + 5, stop.z - 1.7f, stop.z + 4.8f, 1.55f)
                    };
                    foreach (bool leaving in new[] {false, true})
                    {
                        Vector3 last = DeliveryRoute(0, leaving);
                        for (int j = 1; j <= 12; j++)
                        {
                            var at = DeliveryRoute(j * 1.25f, leaving);
                            service.Add(ParkGround.Shape.Path(ParkGround.Layer.Soil, last, at, 5));
                            service.Add(ParkGround.Shape.Path(ParkGround.Layer.Tarmac, last, at, 2.8f));
                            last = at;
                        }
                    }
                    ground.Open(service, true);
                }
            }
            bool now = fresh || reduced;
            if (lotGround != lot) Field(lot, now);
            if (Orbital && (fresh || openings != game.Openings))
                catalog.ground.SetFloat("_Explored", game.State.zones);
            if (openings == game.Openings) return;
            openings = game.Openings;
            var shapes = new List<ParkGround.Shape>();
            for (int i = 0; i < courts.Length; i++) if (!courts[i] && game.Raised(i)) { courts[i] = true; Court(i, shapes); }
            for (int e = 0; e < ways.Length; e++)
            {
                if (ways[e] || !game.Walked(e)) continue;
                ways[e] = true;
                Way(shapes, Node(spec.edges[e].a), Node(spec.edges[e].b), spec.edges[e].width, 2.2f);
            }
            ground.Open(shapes, now);
        }

        // The clearing of a building and its forecourt: one plain paved rectangle from the street to the front, where the
        // line waits and where people come out. No winding ribbon, no stump of a path.
        void Court(int i, List<ParkGround.Shape> shapes)
        {
            var f = spec.facilities[i];
            float front = f.z - f.depth * .5f, back = f.z + f.depth * .5f, side = f.width * .5f;
            bool gate = f.role == "entrance";
            float south = Node(f.door).z;
            for (int q = 0; q < f.queue.Length; q += 2) south = Mathf.Min(south, f.queue[q + 1] - .7f);
            // The way out of the gate is behind it: the forecourt goes through, up to the first street.
            float north = gate ? Node(f.leave).z : front + .3f;
            float west = f.east > f.west ? f.west : f.x - side, east = f.east > f.west ? f.east : f.x + side;
            shapes.Add(ParkGround.Shape.Area(ParkGround.Layer.Way, west, east, south, north, .35f));
            if (stages.TryGetValue(f.id + "/1", out var step) && step.mobiles != null &&
                Array.Exists(step.mobiles, part => part.sorte == "elevation"))
            {
                // Continue the queue under the basket and leave a rounded grass verge.
                shapes.Add(ParkGround.Shape.Area(ParkGround.Layer.Way, f.x - side, f.x + side, front - .5f, back, 1.25f));
            }
            shapes.Add(ParkGround.Shape.Area(ParkGround.Layer.Soil, Mathf.Min(west, f.x - side) - 1.8f, Mathf.Max(east, f.x + side) + 1.8f, south - 1.8f, Mathf.Max(back, north) + 1.8f, 2.6f));
        }

        Vector3 Node(int i) => new Vector3(spec.nodes[i].x, 0, spec.nodes[i].z);

        // Share the finished pavement with the clearance review, excluding its soil verge.
        internal static ParkGround.Shape WalkStrip(Vector3 a, Vector3 b, float width) =>
            Strip(ParkGround.Layer.Way, a, b, width, 1.5f, .35f);

        static void Way(List<ParkGround.Shape> shapes, Vector3 a, Vector3 b, float width, float verge)
        {
            shapes.Add(WalkStrip(a, b, width));
            shapes.Add(Strip(ParkGround.Layer.Soil, a, b, width + 2 * verge, 1.5f + verge, verge));
        }

        // Streets are straight and meet at right angles: square ends make clean corners where round ones leave bumps.
        static ParkGround.Shape Strip(ParkGround.Layer layer, Vector3 a, Vector3 b, float width, float end, float corner)
        {
            float half = width * .5f, x0 = Mathf.Min(a.x, b.x), x1 = Mathf.Max(a.x, b.x), z0 = Mathf.Min(a.z, b.z), z1 = Mathf.Max(a.z, b.z);
            if (z1 - z0 < .05f) return ParkGround.Shape.Area(layer, x0 - end, x1 + end, z0 - half, z1 + half, corner);
            if (x1 - x0 < .05f) return ParkGround.Shape.Area(layer, x0 - half, x1 + half, z0 - end, z1 + end, corner);
            return ParkGround.Shape.Path(layer, a, b, width);
        }

        // The clearing of the car park opens with the works; its model brings its own ground.
        void Field(int level, bool now)
        {
            lotGround = level;
            var p = spec.parking;
            var l = p.levels[level - 1];
            var shapes = new List<ParkGround.Shape>();
            // A dock in space floats on its own: only its landing is cleared.
            for (int i = 0; l.clearings != null && i + 3 < l.clearings.Length; i += 4)
                shapes.Add(ParkGround.Shape.Area(ParkGround.Layer.Soil, p.x + l.clearings[i], p.x + l.clearings[i + 1], p.z + l.clearings[i + 2], Mathf.Max(p.z + l.clearings[i + 3], p.roadZ), .6f));
            if (shapes.Count == 0) shapes.Add(ParkGround.Shape.Area(ParkGround.Layer.Soil, p.x + l.west - 2.4f, p.x + l.east + 2.4f, p.z + l.South - .6f, p.roadZ, 2.5f));
            if (level == 1 && (l.clearings == null || l.clearings.Length == 0))
            {
                float mid = p.x + (l.west + l.east)*.5f;
                shapes.Add(ParkGround.Shape.Area(ParkGround.Layer.Soil, mid-7.3f, mid+7.3f, p.z+l.South-2.8f, p.z+l.South+1, 1));
            }
            ground.Open(shapes, now);
        }

        // No tree on the car park, nor in front of it: seen from the south, it would hide the cars.
        bool Parked(float x, float z)
        {
            var p = spec.parking;
            if (lotGround < 1 || z > p.roadZ) return false;
            var l = p.levels[lotGround - 1];
            return x > p.x + l.west - 3 && x < p.x + l.east + 3 && z > p.z + l.South - 5;
        }

        // ------------------------------------------------------------ props
        readonly GameObject arrivalPaint;

        readonly int gateIndex;
        internal readonly ParkPanorama Skyline;
        const int Landmark = -1;

        // Seats declared by the model itself (anchor « public » of the workshop).
        static ParkCrowd.StandSpec Public(StageSpec stage, FacilitySpec f, int i)
        {
            if (stage?.publics == null || stage.publics.Length == 0) return null;
            return new ParkCrowd.StandSpec { ride = f.role == "activity" ? i : -1, seats = System.Array.ConvertAll(stage.publics, p => new Vector4(f.x + p.at[0], p.at[1], f.z + p.at[2], p.cap)) };
        }
        bool NearArrival(float x, float z)
        {
            if (Skyline.Reserved(x, z)) return true;
            var f = spec.facilities[gateIndex];
            float edge = f.width*.5f + 1.62f;
            float walk = spec.nodes[spec.parking.node].x;
            return (Mathf.Abs(Mathf.Abs(x-f.x)-edge)<3 && Mathf.Abs(z-(f.z-f.depth*.5f-2.5f))<3.6f)
                || (Mathf.Abs(x-f.x-f.width*.5f-3.1f)<3.7f && Mathf.Abs(z-f.z)<3.3f)
                || (x>walk-10.5f && x<walk+3.4f && Mathf.Abs(z-spec.nodes[spec.parking.node].z+1.98f)<1.9f);
        }

        void Decorate()
        {
            var table = new Dictionary<string, Flock>();
            Flock Get(string m, bool wild)
            {
                string key = m + "/" + wild;
                if (table.TryGetValue(key, out var f)) return f;
                var model = catalog.Model(m);
                if (model == null) return null;
                table[key] = f = new Flock { model = model, wild = wild };
                flocks.Add(f);
                return f;
            }
            foreach (var d in sheet.decor)
            {
                if (d.m == "point-information" && d.zone == 0 && !Information.HasValue && catalog.Model(d.m)?.near != null)
                {
                    var booth = Model(d.m, root, out var near, out _);
                    booth.transform.SetPositionAndRotation(new Vector3(d.x, 0, d.z), Quaternion.Euler(0, d.r, 0));
                    booth.transform.localScale = Vector3.one * d.s;
                    Information = near.bounds;
                }
                else if (d.zone >= 0 || scenery == null) Get(d.m, d.zone < 0)?.places.Add(new Vector4(d.x, d.z, d.r, d.s));
            }
            // One forest everywhere: what has not been built yet looks like the rest of it.
            uint seed = 7919;
            float Next() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed & 0xffffff) / 16777216f; }
            float street = spec.parking.roadZ;
            float left = float.MaxValue, right = float.MinValue, top = float.MinValue;
            foreach (var q in spec.zones) { left = Mathf.Min(left, q.x0); right = Mathf.Max(right, q.x1); top = Mathf.Max(top, q.z1); }
            for (float z = street - 78; scenery == null && z < top + 62; z += 3.2f)
                for (float x = left - 46; x < right + 46; x += 3.2f)
                {
                    float px = x + (Next() - .5f) * 1.6f, pz = z + (Next() - .5f) * 1.6f, pick = Next(), turn = Next() * 360, size = .82f + .42f * Next(), chance = Next();
                    if (road.Distance(px, pz - Approach(px)) < half + 1.8f) continue;
                    if (Orbital && chance < .92f) continue;
                    float beyond = Mathf.Max(Mathf.Max(left - px, px - right), Mathf.Max(street - pz, pz - top));
                    float clearing = Mathf.SmoothStep(.13f, .62f, Mathf.PerlinNoise(px * .084f + 23, pz * .084f + 17));
                    if (chance < Mathf.Lerp(clearing, .58f, beyond / 40)) continue;
                    bool near = false;       // no trunk inside another
                    foreach (var d in sheet.decor)
                    {
                        float clear = d.rayon > 2.5f ? d.rayon + 1.4f : 2;     // a landmark hill keeps the forest off its whole base
                        near |= d.zone < 0 && (d.x - px) * (d.x - px) + (d.z - pz) * (d.z - pz) < clear * clear;
                    }
                    if (near) continue;
                    Get(sheet.trees[(int)(pick * sheet.trees.Length) % sheet.trees.Length], true)?.places.Add(new Vector4(px, pz, turn, size));
                }
            foreach (var f in flocks)
            {
                f.at = new Matrix4x4[f.places.Count];
                f.view = new Matrix4x4[f.places.Count];
                f.size = new float[f.places.Count];
                f.stands = new bool[f.places.Count];
            }
        }

        // The lay-by of the visiting coach.
        bool Bay(float x, float z)
        {
            if (string.IsNullOrWhiteSpace(spec.eventName)) return false;
            if (x >= 5.85f && z >= spec.parking.roadZ && z < spec.parking.roadZ + half + 3.7f) return true;
            var stop = DeliveryStop;
            return x > stop.x - 4.7f && x < stop.x + 16 && z > stop.z - 5 && z < stop.z + 5.9f;
        }
        bool Closed(float x, float z) => Bay(x, z) || Parked(x, z) || NearArrival(x, z);

        // Trees leave before the ground reaches them and never hide a path behind them. Furniture waits for its ground.
        bool Stands(Flock f, Vector4 p)
        {
            if (Bay(p.x, p.y) || NearArrival(p.x, p.y)) return false;
            if (!f.wild) return ground.At(ParkGround.Layer.Soil, p.x, p.y) < -.35f;
            if (ground.At(ParkGround.Layer.Soil, p.x, p.y) < 1 || Parked(p.x, p.y)) return false;
            for (float k = 1.5f; k < 5; k += 1.5f) if (ground.Paved(p.x + .2f * k, p.y + k) < .3f) return false;
            return true;
        }

        void Forest(float delta, bool now)
        {
            bool changed = propsVersion != ground.Version;
            propsVersion = ground.Version;
            scenery?.Settle(ground, changed, Closed, delta, now);
            foreach (var f in flocks)
            {
                if (changed) { f.moving = true; for (int i = 0; i < f.stands.Length; i++) f.stands[i] = Stands(f, f.places[i]); }
                if (!f.moving) continue;
                f.moving = false;
                for (int i = 0; i < f.size.Length; i++)
                {
                    float goal = f.stands[i] ? 1 : 0;
                    if (f.size[i] == goal && f.at[i].m33 == 1) continue;
                    f.size[i] = now ? goal : Mathf.MoveTowards(f.size[i], goal, delta * 2.4f);
                    if (f.size[i] != goal) f.moving = true;
                    var p = f.places[i];
                    float k = f.size[i] * f.size[i] * (3 - 2 * f.size[i]);
                    f.at[i] = Matrix4x4.TRS(new Vector3(p.x, 0, p.y), Quaternion.Euler(0, p.z, 0), Vector3.one * (p.w * k));
                }
            }
        }

        void Props(Camera lens)
        {
            // An orthographic view cuts the ground along a rectangle: keep what stands in it.
            var turn = lens.transform;
            Vector3 eye = turn.position + turn.forward * (turn.position.y / Mathf.Max(.1f, -turn.forward.y)), side = turn.right, ahead = new Vector3(turn.forward.x, 0, turn.forward.z).normalized;
            float halfWide = lens.orthographicSize * lens.aspect + 5, halfDeep = lens.orthographicSize / Mathf.Max(.2f, -turn.forward.y) + 11;
            scenery?.Draw(eye, side, ahead, halfWide, halfDeep, 2 * lens.orthographicSize * lens.aspect);
            foreach (var f in flocks)
            {
                var mesh = far && f.model.far ? f.model.far : f.model.near;
                if (!mesh) continue;
                var rp = new RenderParams(catalog.palette) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, worldBounds = new Bounds(new Vector3(0, 4, 60), new Vector3(400, 40, 420)) };
int n = 0;
                for (int i = 0; i < f.at.Length; i++)
                {
                    var p = f.places[i];
                    float dx = p.x - eye.x, dz = p.y - eye.z;
                    if (f.size[i] > 0 && Mathf.Abs(dx * side.x + dz * side.z) < halfWide && Mathf.Abs(dx * ahead.x + dz * ahead.z) < halfDeep) f.view[n++] = f.at[i];
                }
                for (int start = 0; start < n; start += 1000) Graphics.RenderMeshInstanced(rp, mesh, 0, f.view, Math.Min(1000, n - start), start);
            }
        }

        // ------------------------------------------------------------ buildings
        MeshRenderer Part(Transform parent, Mesh mesh, Material material, string name)
        {
            if (!mesh) return null;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            return r;
        }

        GameObject Model(string key, Transform parent, out MeshRenderer near, out MeshRenderer away, List<DialPart> outline = null)
        {
            near = away = null;
            var m = catalog.Model(key);
            if (m == null) { Debug.LogError("Modèle absent · " + key); return null; }
            var go = new GameObject(key);
            go.transform.SetParent(parent, false);
            near = Part(go.transform, m.near, catalog.palette, "Proche");
            away = Part(go.transform, m.far, catalog.palette, "Loin");
            var water = Part(go.transform, m.water, catalog.water, "Eau");
            var glass = Part(go.transform, m.glass, catalog.glass, "Verre");
            if (glass) glass.shadowCastingMode = ShadowCastingMode.Off;
            if (near) outline?.Add(new DialPart(near, m.near));
            if (away) outline?.Add(new DialPart(away, m.far));
            if (water) outline?.Add(new DialPart(water, m.water));
            if (glass) outline?.Add(new DialPart(glass, m.glass));
            Detail(near, away);
            return go;
        }

        void Detail(MeshRenderer near, MeshRenderer away)
        {
            if (away) away.enabled = far;
            if (near) near.enabled = !far || !away;
        }

        void Show(int i, int level, float now, bool grow)
        {
            var b = buildings[i];
            var f = spec.facilities[i];
            if (b.model) UnityEngine.Object.Destroy(b.model);
            b.model = null;
            b.near = b.far = null;
            b.mobiles.Clear();
            b.curtains = null;
            b.outline.Clear();
            b.level = level;
            stages.TryGetValue(f.id + "/" + level, out var stage);
            crowd.Employ(i, level > 0 ? stage : null, new Vector3(f.x, 0, f.z));
            crowd.Audience(i, level > 0 ? Public(stage, f, i) : null);
            crowd.Open(i, true);
            if (level == 0) return;
            string key = f.id + "_" + level;
            var outline = f.batch ? b.outline : null;
            b.model = Model(key, b.root, out b.near, out b.far, outline);
            b.born = grow ? now : -10;
            var entry = catalog.Model(key);
            if (entry?.mobiles == null || stage?.mobiles == null || !b.model) return;
            foreach (var q in entry.mobiles)
            {
                var s = Array.Find(stage.mobiles, x => x.nom == q.name);
                if (s == null) continue;
                var r = Part(b.model.transform, q.mesh, catalog.palette, "Mobile " + q.name);
                r.transform.localPosition = q.pivot;
                if (s.sorte == "store")
                {
                    var places = f.levels[level - 1].places;
                    if (!q.name.StartsWith("store_", StringComparison.Ordinal) ||
                        !int.TryParse(q.name.Substring(6), out int slot) || slot < 0 || slot >= places.Length ||
                        places[slot].mode != "cabine" || q.mesh.bounds.min.y >= -.01f)
                        throw new InvalidOperationException($"Store sans place ou sans hauteur · {key} · {q.name}");
                    if (b.curtains == null) b.curtains = new Curtain[places.Length];
                    float floor = places[slot].ride[1];
                    b.curtains[slot] = new Curtain { part = r.transform, closed = (q.pivot.y - floor - .06f) / -q.mesh.bounds.min.y };
                    continue;
                }
                b.mobiles.Add((r.transform, s, q.pivot));
                outline?.Add(new DialPart(r, q.mesh, s.sorte));
            }
        }

        // ------------------------------------------------------------ one image
        public void Draw(ParkSession game, float t, float delta, bool reduced, Camera lens, float width)
        {
            float now = Time.unscaledTime, time = (game.Tick + t) * ParkSession.StepSeconds;
            bool firstLot = game.State.parkingLevel == 1 && game.State.parkingAt == 0;
            if (arrivalPaint.activeSelf != firstLot) arrivalPaint.SetActive(firstLot);
            if (Skyline.Tick(game, time, reduced)) propsVersion = -1;
            crowd.Open(Landmark, Skyline.LandmarkVisible);
            bool entered = shown != game || season != game.State.season;
            Open(game, reduced);
            ground.Tick(delta);
            Forest(delta, entered || reduced);
            bool away = width > 58;
            if (away != far)
            {
                far = away;
                foreach (var b in buildings) Detail(b.near, b.far);
                Detail(park.near, park.far);
            }
            CarPark(game, now, reduced);
            for (int i = 0; i < buildings.Length; i++) Building_(game, i, time, now, reduced, t);
            Props(lens);
            Cars(game, time, delta);
            Bus(game, time);
            Visit(game, time, delta, entered, reduced);
            crowd.Draw(t, delta, reduced, lens);
        }

        void Works(ref GameObject site, bool on, Transform parent, Vector3 at)
        {
            if (on && !site) { site = Model("chantier", parent, out _, out _); if (site) site.transform.localPosition = at; }
            else if (!on && site) { UnityEngine.Object.Destroy(site); site = null; }
        }

        void Building_(ParkSession game, int i, float time, float now, bool reduced, float fraction)
        {
            var b = buildings[i];
            var f = spec.facilities[i];
            var state = game.State.facilities[i];
            if (b.level != state.level) Show(i, state.level, now, b.level >= 0);
            bool working = game.Building(i);
            Works(ref b.site, working, b.root, new Vector3(state.level == 0 ? 0 : f.width * .5f - 1.2f, 0, state.level == 0 ? 0 : f.depth * .5f - 1.2f));
            if (!b.model) return;
            Pop(b, now, reduced);
            Curtains(game, i, b, fraction, reduced);
            foreach (var (part, m, rest) in b.mobiles)
            {
                // A ride and its passengers share one clock: the angle comes from the simulation.
                bool batch = f.batch;
                float run = !batch ? Mathf.Repeat(time / 12, 1) : state.runUntil > 0 ? Progress(game, i, fraction) : 0;
                switch (m.sorte)
                {
                    case "elevation":
                        // Passenger positions interpolate between the preceding and the current tick.
                        float lift = 0;
                        if (batch && state.runUntil > 0)
                        {
                            foreach (var rider in game.Visitors)
                            {
                                if (rider.goal != i || rider.phase != Phase.Ride) continue;
                                float duration = Math.Max(1, rider.until - rider.since);
                                long elapsed = game.Tick - rider.since;
                                lift = Mathf.Lerp(ParkSession.Lift((elapsed - 1) / duration), ParkSession.Lift(elapsed / duration), fraction);
                                break;
                            }
                        }
                        part.localPosition = rest + Vector3.up * (m.vitesse * lift);
                        break;
                    case "rotation": part.localRotation = Quaternion.Euler(0, -360 * m.vitesse * run, 0); break;
                    case "toupie": part.localRotation = Quaternion.Euler(0, time * 60 * m.vitesse, 0); break;
                    case "houle":
                        float on = batch ? state.runUntil > 0 ? 1 : .35f : 1;
                        part.localPosition = rest + new Vector3(0, (.10f * on) * Mathf.Sin(time * 1.9f * m.vitesse) - .05f, .55f * on * Mathf.Sin(time * .95f * m.vitesse));
                        break;
                    case "balance": part.localRotation = Quaternion.Euler(0, 0, 14 * Mathf.Sin(time * m.vitesse)); break;
                }
            }
        }

        static void Pop(Building b, float now, bool reduced)
        {
            float grown = reduced ? 1 : Mathf.Clamp01((now - b.born) / .5f);
            b.model.transform.localScale = new Vector3(1, grown < 1 ? 1 + .13f * Mathf.Sin(grown * Mathf.PI) * (1 - grown) - .5f * Mathf.Pow(1 - grown, 3) : 1, 1);
        }

        void CarPark(ParkSession game, float now, bool reduced)
        {
            int level = game.State.parkingLevel;
            var l = spec.parking.levels[level - 1];
            if (park.level != level)
            {
                bool grow = park.level > 0;
                if (park.model) UnityEngine.Object.Destroy(park.model);
                park.level = level;
                park.model = Model("parking_" + level, park.root, out park.near, out park.far);
                park.born = grow ? now : -10;
                ParkGround.Dig(catalog.ground, park.root.localPosition, l.pits);
                stages.TryGetValue("parking/" + level, out var stage);
                crowd.Employ(Lot, stage, park.root.localPosition);
            }
            if (park.model) Pop(park, now, reduced);
            // The works stand beside the entrance, where nobody drives nor walks.
            Works(ref park.site, game.State.parkingAt != 0, park.root, new Vector3(l.west - 1.2f, 0, 4.4f));
        }

        static float Progress(ParkSession game, int i, float fraction)
        {
            foreach (var v in game.Visitors)
                if (v.goal == i && (v.phase == Phase.Ride || (v.phase == Phase.Leave && v.until == game.Tick)))
                    return Mathf.Clamp01((game.Tick - v.since - 1 + fraction) / Mathf.Max(1, v.until - v.since));
            return 0;
        }

        // ------------------------------------------------------------ cars
        static Quaternion Facing(P3 nose) => Quaternion.LookRotation(nose.V(), Vector3.up);

        // Where everything is comes from the simulation: what is seen is what was tested.
        // The outer approach bends away from the quays. Keep all junctions on the flat segment.
        // ParkGround.shader uses this same offset in the opposite direction for the lane markings.
        float Approach(float x)
        {
            if (!Orbital) return 0;
            float t = Mathf.Clamp01((Mathf.Abs(x) - 21f) / 42f);
            return -18f * t * t * (3 - 2 * t);
        }

        void PlaceVehicle(Transform vehicle, Vector3 at, Quaternion heading)
        {
            OnRoad(ref at, ref heading);
            vehicle.SetPositionAndRotation(at, heading);
        }

        // Where the vehicle of the straight road is really drawn.
        void OnRoad(ref Vector3 at, ref Quaternion heading)
        {
            if (Orbital && Mathf.Abs(at.x) > 21 && at.z > spec.parking.roadZ - half - .5f)
            {
                at.z += Approach(at.x);
                float slope = Approach(at.x + .5f) - Approach(at.x - .5f);
                heading = Quaternion.Euler(0, -Mathf.Atan(slope) * Mathf.Rad2Deg, 0) * heading;
            }
            else if (road.Turns && at.z > spec.parking.roadZ - half - .5f)
            {
                at = road.Fold(at, out float yaw);
                heading = Quaternion.Euler(0, yaw, 0) * heading;
            }
        }

        void Cars(ParkSession game, float time, float delta)
        {
            foreach (var v in cars.Values) v.seen = false;
            foreach (var car in game.State.cars)
            {
                if (!cars.TryGetValue(car.id, out var v))
                {
                    var go = Model("voiture-" + (car.look % 6 + 1), root, out _, out _);
                    if (!go) continue;
                    cars[car.id] = v = new Vehicle { go = go };
                    var door = catalog.Model("voiture-" + (car.look % 6 + 1)).mobiles;
                    if (door != null && door.Length > 0) { var r = Part(go.transform, door[0].mesh, catalog.palette, "Portière"); r.transform.localPosition = door[0].pivot; v.door = r.transform; }
                }
                v.seen = true;
                var pose = game.Where(car, time);
                PlaceVehicle(v.go.transform, pose.At.V(), Facing(pose.Nose));
                // The door is open while people get out, and again when somebody is back.
                bool open = car.phase == CarPhase.Parked && (car.toDrop > 0 || game.PassengerAtDoor(car) || time - car.until * ParkSession.StepSeconds < .9f);
                v.open = Mathf.MoveTowards(v.open, open ? 1 : 0, delta * 3.2f);
                if (v.door) v.door.localRotation = Quaternion.Euler(0, -62 * v.open, 0);
            }
            gone.Clear();
            foreach (var pair in cars) if (!pair.Value.seen) gone.Add(pair.Key);
            foreach (int id in gone) { UnityEngine.Object.Destroy(cars[id].go); cars.Remove(id); }
        }

        // Keep the visiting vehicle on the park side of the tourist coach.
        // A separate loop keeps its stop visible and clears the coach's doors.
        const float TurnRadius = 1.55f;
        Vector3 DeliveryStop => new Vector3(Node(spec.parking.coachNode).x + 1.25f, 0,
            spec.parking.roadZ + half + 5.85f);

        // Everything the vehicle sweeps between its stop and the end of its turn.
        Rect? DeliveryCourt => string.IsNullOrWhiteSpace(spec.eventName) ? (Rect?)null
            : Rect.MinMaxRect(DeliveryStop.x - TurnRadius - 2.1f, DeliveryStop.z - 1.24f, DeliveryStop.x + 5, DeliveryStop.z + 2 * TurnRadius + 1.24f);
        System.Collections.Generic.List<Bounds> arrivalPads, kerbside;
        internal bool EventOnPad => EventBounds is Bounds b && arrivalPads.Exists(p => p.Intersects(b));

        Vector3 DeliveryRoute(float distance, bool leaving)
        {
            var stop = DeliveryStop;
            float start = stop.z + (leaving ? 2 * TurnRadius : 0), x = stop.x + distance;
            if (road.Turns && !Orbital)
            {
                // A single merge, started once past a docked coach and over before the bend: ParkRoad.Fold would add its own to it.
                var lane = new Vector3(x, 0, Mathf.Lerp(start, spec.parking.roadZ + 1.55f, Mathf.SmoothStep(0, 1, (distance - 3.5f) / 12.5f)));
                return x > road.From ? road.Fold(lane, out _) : lane;
            }
            float t = Mathf.SmoothStep(0, 1, (distance - 4f) / 10f);
            var at = new Vector3(x, 0, Mathf.Lerp(start, spec.parking.roadZ + half + .99f, t));
            if (Orbital) at.z += Approach(at.x);
            return at;
        }

        const float VisitArrival = 6, VisitDeparture = 9;
        float VisitReach => spec.parking.roadHalf + 16;

        // "drive": 0 out of sight, 1 at the stop.
        void EventPose(float drive, bool leaving, out Vector3 at, out Quaternion heading)
        {
            float t = 1 - drive;
            if (leaving && t < .34f)
            {
                float angle = Mathf.SmoothStep(0, 1, t / .34f) * Mathf.PI;
                at = DeliveryStop + new Vector3(-Mathf.Sin(angle), 0, 1 - Mathf.Cos(angle)) * TurnRadius;
                heading = Quaternion.Euler(0, angle * Mathf.Rad2Deg - 90, 0);
                return;
            }
            if (leaving) t = (t - .34f) / .66f;
            float distance = t * t * VisitReach;
            at = DeliveryRoute(distance, leaving);
            Vector3 axis = DeliveryRoute(distance + .03f, leaving) - at;
            heading = Quaternion.LookRotation(leaving ? axis : -axis);
        }

        Vector3 CoachStop => new Vector3(Node(spec.parking.coachNode).x + 2.06f, 0, spec.parking.roadZ + half + .99f);

        // "progress": 0 out of sight, 1 at the dock. The coach arrives on the park side, turns round
        // across the empty carriageway and drives away on the far lane, nose first.
        void CoachPose(float progress, bool leaving, out Vector3 at, out Quaternion heading)
        {
            const float radius = 2.7f, share = .35f, arc = Mathf.PI * radius;
            at = CoachStop;
            heading = Quaternion.Euler(0, -90, 0);
            float u = 1 - progress;
            if (!leaving)
            {
                float distance = u * u * VisitReach, dock = at.z;
                at.x += distance;
                if (road.Turns && !Orbital)
                {
                    // Like the visiting vehicle: one merge, over before the bend, and the nose follows it.
                    float Z(float d) => Mathf.Lerp(dock, spec.parking.roadZ + 1.55f, Mathf.SmoothStep(0, 1, (d - 2) / 13));
                    at.z = Z(distance);
                    heading = Quaternion.LookRotation(new Vector3(-.1f, 0, at.z - Z(distance + .1f)));
                }
            }
            else if (u < share)
            {
                u /= share;
                float angle = u * u * Mathf.PI;
                at += new Vector3(-Mathf.Sin(angle), 0, Mathf.Cos(angle) - 1) * radius;
                heading = Quaternion.Euler(0, -90 - angle * Mathf.Rad2Deg, 0);
            }
            else
            {
                // Same speed at the end of the turn, then a steady acceleration.
                u = (u - share) / (1 - share);
                float pace = 2 * arc * (1 - share) / share, distance = pace * u + (VisitReach - pace) * u * u;
                float from = at.z - 2 * radius, lane = spec.parking.roadZ - 1.55f;
                float Z(float d) => Mathf.Lerp(from, lane, Mathf.SmoothStep(0, 1, d / 12));
                at = new Vector3(at.x + distance, 0, Z(distance));
                heading = Quaternion.LookRotation(new Vector3(.1f, 0, Z(distance + .1f) - at.z));
            }
            OnRoad(ref at, ref heading);
        }

        void Visit(ParkSession game, float time, float delta, bool entered, bool reduced)
        {
            if (!game.HasEvent) return;
            bool visit = game.Wallet.offer == Tycoon.Commerce.VisitOffer.Flight;
            if (entered) { eventDrive = 0; turning = false; }
            if (visit) turning = false;
            else if (eventDrive >= 1) turning = true;
            // Never set off in front of the regular shuttle. Behind a stopped clock it does not move: nobody waits for it.
            laneStill = game.Tick == laneTick ? laneStill + delta : 0;
            laneTick = game.Tick;
            bool setsOff = visit ? eventDrive <= 0 : eventDrive >= 1;
            if (reduced) eventDrive = visit ? 1 : 0;
            else if (!setsOff || laneStill > .5f || !game.LaneBusy(time))
                eventDrive = Mathf.MoveTowards(eventDrive, visit ? 1 : 0, delta / (turning ? VisitDeparture : VisitArrival));
            bool Show(ref GameObject vehicle, string key, float amount, ref MeshRenderer mesh)
            {
                if (amount > 0 && !vehicle) vehicle = Model(key, root, out mesh, out _);
                if (!vehicle) return false;
                if (vehicle.activeSelf != (amount > 0)) vehicle.SetActive(amount > 0);
                return amount > 0;
            }
            if (Show(ref eventVehicle, "escale", eventDrive, ref visitMesh))
            {
                EventPose(eventDrive, turning, out var at, out var heading);
                eventVehicle.transform.SetPositionAndRotation(at, heading);
            }
            float coach = game.CoachProgress;
            if (Show(ref charter, "navette", coach, ref coachMesh))
            {
                CoachPose(coach, game.State.coachEnd > 0, out var at, out var heading);
                charter.transform.SetPositionAndRotation(at, heading);
            }
        }

#if UNITY_EDITOR || PARK_REVIEW
        // Inspect the actual, possibly bent, road and the visible level of detail.
        internal Bounds? ReviewCar(int id)
        {
            if (!cars.TryGetValue(id, out var car) || !car.seen || !car.go || !car.go.activeInHierarchy)
                return null;
            Bounds? box = null;
            foreach (var mesh in car.go.GetComponentsInChildren<MeshRenderer>())
            {
                if (!mesh.enabled) continue;
                var b = box ?? mesh.bounds;
                b.Encapsulate(mesh.bounds);
                box = b;
            }
            return box;
        }

        // Exercise the scheduled bus on the actual road, independently from
        // the charter. The live parking level and timetable never change.
        ParkSession previewBus;
        float previewTime;
        MeshRenderer previewBody;
        internal Bounds? ReviewBus(ParkSession probe, float time)
        {
            previewBus = probe;
            previewTime = time;
            if (probe == null) return null;
            Bus(probe, time);
            if (!shuttle || !shuttle.activeSelf) return null;
            return previewBody ? previewBody.bounds : (Bounds?)null;
        }

        // Two upright boxes, seen from above, as they are turned.
        static bool Touch(Bounds a, Matrix4x4 ma, Bounds b, Matrix4x4 mb)
        {
            bool Apart(Vector3 axis)
            {
                axis.y = 0;
                float Half(Bounds box, Matrix4x4 m) => Mathf.Abs(Vector3.Dot(axis, m.MultiplyVector(Vector3.right * box.extents.x)))
                    + Mathf.Abs(Vector3.Dot(axis, m.MultiplyVector(Vector3.forward * box.extents.z)));
                float gap = Mathf.Abs(Vector3.Dot(axis, ma.MultiplyPoint3x4(a.center) - mb.MultiplyPoint3x4(b.center)));
                return gap > Half(a, ma) + Half(b, mb);
            }
            return !(Apart(ma.GetColumn(0)) || Apart(ma.GetColumn(2)) || Apart(mb.GetColumn(0)) || Apart(mb.GetColumn(2)));
        }

        // The regular shuttle over its whole rotation: what it touches on the pavement, then which visiting
        // vehicle it meets for every moment at which they are allowed to set off. Poses only, in one image.
        internal string ReviewLane(ParkSession probe, float start, float period, out int meetings)
        {
            meetings = 0;
            Matrix4x4 Pose(Vector3 at, Quaternion heading) => Matrix4x4.TRS(at, heading, Vector3.one);
            Bounds bus = catalog.Model("navette").near.bounds, van = catalog.Model("escale").near.bounds, coach = bus;
            bool Bus(float time, out Matrix4x4 m)
            {
                m = default;
                if (!probe.Shuttle(time, out var pose)) return false;
                Vector3 at = pose.At.V();
                Quaternion heading = Facing(pose.Nose);
                OnRoad(ref at, ref heading);
                m = Pose(at, heading);
                return true;
            }
            for (float t = 0; t < period; t += ParkSession.StepSeconds)
                if (Bus(start + t, out var m))
                    foreach (var box in kerbside)
                        if (Touch(bus, m, box, Matrix4x4.identity)) return "mobilier du parvis";
            float leave = ParkSession.Departure * ParkSession.StepSeconds, come = ParkSession.Travel * ParkSession.StepSeconds;
            for (float t = 0; t < period; t += .5f)
            {
                if (probe.LaneBusy(start + t)) continue;
                for (float d = 0; d < leave; d += .1f)
                {
                    if (!Bus(start + t + d, out var m)) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        bool leaving = k % 2 == 1;
                        float span = k < 2 ? (leaving ? VisitDeparture : VisitArrival) : leaving ? leave : come;
                        if (d >= span) continue;
                        float near = leaving ? 1 - d / span : d / span;
                        Vector3 at;
                        Quaternion heading;
                        if (k < 2) EventPose(near, leaving, out at, out heading);
                        else CoachPose(near, leaving, out at, out heading);
                        meetings++;
                        if (Touch(bus, m, k < 2 ? van : coach, Pose(at, heading)))
                            return (k < 2 ? "véhicule de visite" : "car") + (leaving ? " au départ" : " à l’arrivée");
                    }
                }
            }
            return null;
        }
#endif

        void Bus(ParkSession game, float time)
        {
#if UNITY_EDITOR || PARK_REVIEW
            if (previewBus != null) { game = previewBus; time = previewTime; }
#endif
            bool runs = game.Shuttle(time, out var pose);
            if (runs && !shuttle)
            {
                shuttle = Model("navette", root, out var body, out _);
#if UNITY_EDITOR || PARK_REVIEW
                previewBody = body;
#endif
            }
            if (!shuttle) return;
            shuttle.SetActive(runs);
            if (runs) PlaceVehicle(shuttle.transform, pose.At.V(), Facing(pose.Nose));
        }

        // ------------------------------------------------------------ picking
        public enum Target { None, Facility, Parking, Zone, Information }

        public Target Pick(ParkSession game, Ray ray, out int index)
        {
            index = -1;
            float best = float.MaxValue;
            for (int i = 0; i < buildings.Length; i++)
            {
                var f = spec.facilities[i];
                // Nothing to touch in the forest: what can be built is in the park list only.
                if (!game.Raised(i)) continue;
                float h = game.State.facilities[i].level == 0 ? 1.6f : Mathf.Max(1.5f, f.height * .8f);
                var box = new Bounds(new Vector3(f.x, h * .5f, f.z), new Vector3(f.width, h, f.depth));
                if (box.IntersectRay(ray, out float d) && d < best) { best = d; index = i; }
            }
            if (Information is Bounds info && info.IntersectRay(ray, out float distance) && distance < best)
            {
                index = 0;
                return Target.Information;
            }
            if (index >= 0) return Target.Facility;
            if (!new Plane(Vector3.up, 0).Raycast(ray, out float t)) return Target.None;
            var p = ray.GetPoint(t);
            var q = spec.parking;
            var l = q.levels[game.State.parkingLevel - 1];
            if (p.z < q.roadZ - half && p.z > q.z + l.South && p.x > q.x + l.west && p.x < q.x + l.east) { index = 0; return Target.Parking; }
            return Target.None;
        }

        public Vector3 Head(int i) => new Vector3(spec.facilities[i].x, Mathf.Min(spec.facilities[i].height + .6f, 7), spec.facilities[i].z);
    }
}
