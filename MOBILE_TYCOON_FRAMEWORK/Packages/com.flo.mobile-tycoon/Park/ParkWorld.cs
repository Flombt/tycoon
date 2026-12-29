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
        const float Lane = 1.55f, RoadHalf = 3.3f;

        sealed class Building
        {
            public Transform root;
            public GameObject model, site;
            public int level = -1;
            public bool working;
            public MeshRenderer near, far;
            public readonly List<(Transform t, MobileSpec spec, Vector3 rest)> mobiles = new List<(Transform, MobileSpec, Vector3)>();
            public float born = -10;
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

        sealed class Vehicle { public GameObject go; public Transform door; public Line arrive, back, go2; public float open; public bool seen; public int stall; }

        readonly ParkCatalog catalog;
        readonly ParkSheet sheet;
        readonly ParkSpec spec;
        readonly Transform root;
        readonly Building[] buildings;
        readonly List<Flock> flocks = new List<Flock>();
        readonly ParkGround ground;
        readonly bool[] courts, ways;
        readonly Dictionary<int, Vehicle> cars = new Dictionary<int, Vehicle>();
        readonly Dictionary<string, StageSpec> stages = new Dictionary<string, StageSpec>();
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<int> gone = new List<int>();
        readonly ParkCrowd crowd;
        readonly ColorSpec c;
        GameObject lot, shuttle, parkingSite;
        int lotLevel, openings, propsVersion = -1;
        bool stalls;
        ParkSession shown;
        bool far;
        long season = -1;
        public ParkCrowd Crowd => crowd;
        public ParkGround Land => ground;

        public ParkWorld(ParkCatalog catalog, ParkSheet sheet, ParkSpec spec, Transform parent, Camera lens, Light sun)
        {
            this.catalog = catalog;
            this.sheet = sheet;
            this.spec = spec;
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
            courts = new bool[spec.facilities.Length];
            ways = new bool[spec.edges.Length];
            ground = Ground();
            Decorate();
        }

        public void Dispose()
        {
            crowd.Dispose();
            ground.Dispose();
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
            float z = spec.parking.roadZ, bay = spec.parking.shuttleX, x0 = bay - 14, x1 = -x0, z1 = 0;
            foreach (var q in spec.zones) { x0 = Mathf.Min(x0, q.x0 - 10); x1 = Mathf.Max(x1, q.x1 + 10); z1 = Mathf.Max(z1, q.z1 + 10); }
            for (int i = 0; i < spec.parking.stalls.Length; i += 2) { x0 = Mathf.Min(x0, spec.parking.stalls[i] - 12); x1 = Mathf.Max(x1, spec.parking.stalls[i] + 12); }
            var plane = new ParkShapes();
            plane.Rect(-260, 260, -160, z1 + 260, -.012f, Color.white);
            Flat(plane, "Sol").GetComponent<MeshRenderer>().sharedMaterial = m;
            var marks = new ParkShapes();
            for (float x = -238; x < 238; x += 5) marks.Rect(x, x + 2.2f, z - .07f, z + .07f, -.004f, new Color(1, .95f, .8f, 0));
            Flat(marks, "Marquages");
            return new ParkGround(m, x0, x1, z - RoadHalf - 6, z1, z, RoadHalf);
        }

        // What is open today, and what a purchase has just opened: the ground grows there and nowhere else.
        void Open(ParkSession game, bool reduced)
        {
            bool fresh = shown != game || season != game.State.season;
            for (int i = 0; i < courts.Length && !fresh; i++) fresh = courts[i] && !game.Raised(i);
            if (lotLevel > game.State.parkingLevel) fresh = true;
            if (fresh)
            {
                shown = game;
                season = game.State.season;
                ground.Clear();
                Array.Clear(courts, 0, courts.Length);
                Array.Clear(ways, 0, ways.Length);
                lotLevel = 0;
                openings = -1;
                // The bus bay, beside the pavement where its passengers appear, and the arrival.
                float z = spec.parking.roadZ, bay = spec.parking.shuttleX;
                ground.Open(new List<ParkGround.Shape>
                {
                    ParkGround.Shape.Area(ParkGround.Layer.Tarmac, -400, 400, z - RoadHalf, z + RoadHalf, 0),
                    ParkGround.Shape.Area(ParkGround.Layer.Tarmac, bay - 7.5f, bay + 6.5f, z, z + 7.9f, 1.6f),
                    ParkGround.Shape.Area(ParkGround.Layer.Soil, bay - 9.5f, bay + 8.5f, z, z + 10.5f, 2.5f)
                }, true);
            }
            bool now = fresh || reduced;
            if (lotLevel != game.State.parkingLevel) Lot(game.State.parkingLevel, now);
            if (stalls && !ground.Growing) Stalls();
            if (openings == game.Openings) return;
            openings = game.Openings;
            var shapes = new List<ParkGround.Shape>();
            for (int i = 0; i < courts.Length; i++) if (!courts[i] && game.Raised(i)) { courts[i] = true; Court(i, shapes); }
            for (int e = 0; e < ways.Length; e++)
            {
                if (ways[e] || !game.Walked(e)) continue;
                ways[e] = true;
                Way(shapes, ParkGround.Layer.Way, Node(spec.edges[e].a), Node(spec.edges[e].b), spec.edges[e].width, 2.2f);
            }
            ground.Open(shapes, now);
        }

        // The clearing of a building, its paved waiting line and its way out: they come with it.
        void Court(int i, List<ParkGround.Shape> shapes)
        {
            var f = spec.facilities[i];
            float front = f.z - f.depth * .5f, south = front;
            Vector3 last = Node(f.door);
            for (int q = f.queue.Length - 2; q >= 0; q -= 2)
            {
                var p = new Vector3(f.queue[q], 0, f.queue[q + 1]);
                south = Mathf.Min(south, p.z);
                Way(shapes, ParkGround.Layer.Line, last, p, 1.15f, 1.4f);
                last = p;
            }
            Way(shapes, ParkGround.Layer.Way, new Vector3(f.x + f.width * .25f, 0, front), Node(f.leave), 1.5f, 1.4f);
            Way(shapes, ParkGround.Layer.Line, new Vector3(f.x - f.width * .25f, 0, front), new Vector3(f.queue[0], 0, f.queue[1]), 1.15f, 1.4f);
            shapes.Add(ParkGround.Shape.Area(ParkGround.Layer.Soil, f.x - f.width * .5f - 1.8f, f.x + f.width * .5f + 1.8f, south - 1.8f, f.z + f.depth * .5f + 1.8f, 2.6f));
        }

        Vector3 Node(int i) => new Vector3(spec.nodes[i].x, 0, spec.nodes[i].z);

        static void Way(List<ParkGround.Shape> shapes, ParkGround.Layer layer, Vector3 a, Vector3 b, float width, float verge)
        {
            shapes.Add(ParkGround.Shape.Path(layer, a, b, width));
            shapes.Add(ParkGround.Shape.Path(ParkGround.Layer.Soil, a, b, width + 2 * verge));
        }

        // Tarmac grows with the car park: stalls appear in the order they are used.
        void Lot(int level, bool now)
        {
            if (lot) UnityEngine.Object.Destroy(lot);
            lotLevel = level;
            stalls = true;
            var (x0, x1, z) = Span(level);
            float hub = Node(spec.parking.node).z;
            ground.Open(new List<ParkGround.Shape>
            {
                ParkGround.Shape.Area(ParkGround.Layer.Tarmac, x0 - 1.6f, x1 + 1.6f, spec.parking.roadZ, z + 1.8f, .4f),
                ParkGround.Shape.Area(ParkGround.Layer.Way, x0 - 1.6f, x1 + 1.6f, hub - 1.35f, hub + 1.2f, .6f),
                ParkGround.Shape.Area(ParkGround.Layer.Soil, x0 - 4.5f, x1 + 4.5f, spec.parking.roadZ, hub + 3.4f, 3)
            }, now);
        }

        (float x0, float x1, float z) Span(int level)
        {
            var p = spec.parking;
            float x0 = float.MaxValue, x1 = float.MinValue;
            for (int i = 0; i < p.levels[level - 1].stalls; i++) { x0 = Mathf.Min(x0, p.stalls[2 * i]); x1 = Mathf.Max(x1, p.stalls[2 * i]); }
            return (x0, x1, p.stalls[1]);
        }

        void Stalls()
        {
            stalls = false;
            var s = new ParkShapes();
            var p = spec.parking;
            float z = p.stalls[1];
            for (int i = 0; i < p.levels[lotLevel - 1].stalls; i++)
                foreach (float side in new[] { -1.35f, 1.35f }) s.Rect(p.stalls[2 * i] + side - .05f, p.stalls[2 * i] + side + .05f, z - 1.6f, z + 1.5f, -.004f, new Color(1, .97f, .88f, 0));
            lot = Flat(s, "Places");
        }

        // ------------------------------------------------------------ props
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
            foreach (var d in sheet.decor) Get(d.m, d.zone < 0)?.places.Add(new Vector4(d.x, d.z, d.r, d.s));
            // One forest everywhere: what has not been built yet looks like the rest of it.
            uint seed = 7919;
            float Next() { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return (seed & 0xffffff) / 16777216f; }
            float road = spec.parking.roadZ;
            float left = float.MaxValue, right = float.MinValue, top = float.MinValue;
            foreach (var q in spec.zones) { left = Mathf.Min(left, q.x0); right = Mathf.Max(right, q.x1); top = Mathf.Max(top, q.z1); }
            for (float z = road - 78; z < top + 62; z += 3.2f)
                for (float x = left - 46; x < right + 46; x += 3.2f)
                {
                    float px = x + (Next() - .5f) * 2.8f, pz = z + (Next() - .5f) * 2.8f, pick = Next(), turn = Next() * 360, size = .82f + .42f * Next(), chance = Next();
                    if (Mathf.Abs(pz - road) < RoadHalf + 1.8f) continue;
                    float beyond = Mathf.Max(Mathf.Max(left - px, px - right), Mathf.Max(road - pz, pz - top));
                    if (chance < Mathf.Lerp(.08f, .5f, beyond / 40)) continue;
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

        // Trees leave before the ground reaches them and never hide a path behind them. Furniture waits for its ground.
        bool Stands(Flock f, Vector4 p)
        {
            if (!f.wild) return ground.At(ParkGround.Layer.Soil, p.x, p.y) < -.35f;
            if (ground.At(ParkGround.Layer.Soil, p.x, p.y) < 1) return false;
            for (float k = 1.5f; k < 5; k += 1.5f) if (ground.Paved(p.x + .2f * k, p.y + k) < .3f) return false;
            return true;
        }

        void Forest(float delta, bool now)
        {
            bool changed = propsVersion != ground.Version;
            propsVersion = ground.Version;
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

        GameObject Model(string key, Transform parent, out MeshRenderer near, out MeshRenderer away)
        {
            near = away = null;
            var m = catalog.Model(key);
            if (m == null) { Debug.LogError("Modèle absent · " + key); return null; }
            var go = new GameObject(key);
            go.transform.SetParent(parent, false);
            near = Part(go.transform, m.near, catalog.palette, "Proche");
            away = Part(go.transform, m.far, catalog.palette, "Loin");
            Part(go.transform, m.water, catalog.water, "Eau");
            var glass = Part(go.transform, m.glass, catalog.glass, "Verre");
            if (glass) glass.shadowCastingMode = ShadowCastingMode.Off;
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
            b.level = level;
            stages.TryGetValue(f.id + "/" + level, out var stage);
            crowd.Employ(i, level > 0 ? stage : null, new Vector3(f.x, 0, f.z));
            if (level == 0) return;
            string key = f.id + "_" + level;
            b.model = Model(key, b.root, out b.near, out b.far);
            b.born = grow ? now : -10;
            var entry = catalog.Model(key);
            if (entry?.mobiles == null || stage?.mobiles == null || !b.model) return;
            foreach (var q in entry.mobiles)
            {
                var s = Array.Find(stage.mobiles, x => x.nom == q.name);
                if (s == null) continue;
                var r = Part(b.model.transform, q.mesh, catalog.palette, "Mobile " + q.name);
                r.transform.localPosition = q.pivot;
                b.mobiles.Add((r.transform, s, q.pivot));
            }
        }

        // ------------------------------------------------------------ one image
        public void Draw(ParkSession game, float t, float delta, bool reduced, Camera lens, float width)
        {
            float now = Time.unscaledTime, time = (game.Tick + t) * ParkSession.StepSeconds;
            bool entered = shown != game || season != game.State.season;
            Open(game, reduced);
            ground.Tick(delta);
            Forest(delta, entered || reduced);
            bool away = width > 58;
            if (away != far)
            {
                far = away;
                foreach (var b in buildings) Detail(b.near, b.far);
            }
            Works(ref parkingSite, game.State.parkingAt != 0, root, new Vector3(spec.parking.stalls[0] + 4.5f, 0, spec.parking.stalls[1] + .3f));
            for (int i = 0; i < buildings.Length; i++) Building_(game, i, time, now, reduced);
            Props(lens);
            Cars(game, time, delta);
            Bus(game, time);
            crowd.Draw(t, delta, reduced, lens);
        }

        void Works(ref GameObject site, bool on, Transform parent, Vector3 at)
        {
            if (on && !site) { site = Model("chantier", parent, out _, out _); if (site) site.transform.localPosition = at; }
            else if (!on && site) { UnityEngine.Object.Destroy(site); site = null; }
        }

        void Building_(ParkSession game, int i, float time, float now, bool reduced)
        {
            var b = buildings[i];
            var f = spec.facilities[i];
            var state = game.State.facilities[i];
            if (b.level != state.level) Show(i, state.level, now, b.level >= 0);
            bool working = game.Building(i);
            Works(ref b.site, working, b.root, new Vector3(state.level == 0 ? 0 : f.width * .5f - 1.2f, 0, state.level == 0 ? 0 : f.depth * .5f - 1.2f));
            if (!b.model) return;
            float grown = reduced ? 1 : Mathf.Clamp01((now - b.born) / .5f);
            float pop = grown < 1 ? 1 + .13f * Mathf.Sin(grown * Mathf.PI) * (1 - grown) - .5f * Mathf.Pow(1 - grown, 3) : 1;
            b.model.transform.localScale = new Vector3(1, pop, 1);
            foreach (var (part, m, rest) in b.mobiles)
            {
                // A ride and its passengers share one clock: the angle comes from the simulation.
                bool batch = f.batch;
                float run = !batch ? Mathf.Repeat(time / 12, 1) : state.runUntil > 0 ? Progress(game, i, time) : 0;
                switch (m.sorte)
                {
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

        static float Progress(ParkSession game, int i, float time)
        {
            foreach (var v in game.Visitors)
                if (v.goal == i && v.phase == Phase.Ride) return Mathf.Clamp01((time * ParkSession.Hz - v.since) / Mathf.Max(1, v.until - v.since));
            return 0;
        }

        // ------------------------------------------------------------ cars
        static float Yaw(P3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

        void Cars(ParkSession game, float time, float delta)
        {
            foreach (var v in cars.Values) v.seen = false;
            var p = spec.parking;
            float lane = p.roadZ + Lane, half = p.roadHalf;
            foreach (var car in game.State.cars)
            {
                if (!cars.TryGetValue(car.id, out var v))
                {
                    var go = Model("voiture-" + (car.look % 6 + 1), root, out _, out _);
                    if (!go) continue;
                    cars[car.id] = v = new Vehicle { go = go, stall = car.stall };
                    float x = p.stalls[2 * car.stall], z = p.stalls[2 * car.stall + 1];
                    v.arrive = new Line(new[] { new P3(half, 0, lane), new P3(x, 0, lane), new P3(x, 0, z) }, 2.3f);
                    v.back = new Line(new[] { new P3(x, 0, z), new P3(x, 0, lane), new P3(x + 3.4f, 0, lane) }, 2.3f);
                    v.go2 = new Line(new[] { new P3(x + 3.4f, 0, lane), new P3(-half, 0, lane) });
                    var door = catalog.Model("voiture-" + (car.look % 6 + 1)).mobiles;
                    if (door != null && door.Length > 0) { var r = Part(go.transform, door[0].mesh, catalog.palette, "Portière"); r.transform.localPosition = door[0].pivot; v.door = r.transform; }
                }
                v.seen = true;
                float from = car.since * ParkSession.StepSeconds, until = car.until * ParkSession.StepSeconds;
                P3 at; float yaw;
                if (car.phase == CarPhase.Arriving)
                {
                    float T = Mathf.Max(.1f, until - from), r = Mathf.Max(0, T - (time - from)), brake = Mathf.Min(1.9f, T);
                    float left = r > brake ? (r - brake) + brake * .5f : r * r / (2 * brake), all = T - brake * .5f;
                    float d = v.arrive.Length * (1 - left / all);
                    at = v.arrive.At(d); yaw = Yaw(v.arrive.Heading(d));
                }
                else if (car.phase == CarPhase.Parked) { at = v.arrive.At(1e6f); yaw = 0; }
                else
                {
                    float e = time - from, turn = 1.8f;
                    if (e < turn) { float d = v.back.Length * Mathf.SmoothStep(0, 1, e / turn); at = v.back.At(d); yaw = Yaw(v.back.Heading(d) * -1); }
                    else
                    {
                        float T = Mathf.Max(.1f, until - from - turn), u = Mathf.Clamp01((e - turn) / T), ramp = Mathf.Min(.5f, 1.6f / T);
                        float d = v.go2.Length * (u < ramp ? u * u / (2 * ramp) : u - ramp * .5f) / (1 - ramp * .5f);
                        at = v.go2.At(d); yaw = -90;
                    }
                }
                v.go.transform.SetPositionAndRotation(at.V(), Quaternion.Euler(0, yaw, 0));
                // The door is open while people get out, and again when somebody is back.
                bool open = car.phase == CarPhase.Parked && (car.toDrop > 0 || time - until < .9f);
                v.open = Mathf.MoveTowards(v.open, open ? 1 : 0, delta * 3.2f);
                if (v.door) v.door.localRotation = Quaternion.Euler(0, -62 * v.open, 0);
            }
            gone.Clear();
            foreach (var pair in cars) if (!pair.Value.seen) gone.Add(pair.Key);
            foreach (int id in gone) { UnityEngine.Object.Destroy(cars[id].go); cars.Remove(id); }
        }

        void Bus(ParkSession game, float time)
        {
            var level = spec.parking.levels[game.State.parkingLevel - 1];
            bool runs = level.shuttleSeats > 0;
            if (!runs) { if (shuttle) shuttle.SetActive(false); return; }
            if (!shuttle) shuttle = Model("navette", root, out _, out _);
            if (!shuttle) return;
            float period = level.shuttleSeconds, phase = Mathf.Repeat(time, period), stay = Mathf.Max(3.5f, level.shuttleSeats * .6f + 1.2f), ride = 5.5f;
            float half = spec.parking.roadHalf, x = spec.parking.shuttleX, lane = spec.parking.roadZ + Lane, bay = Node(spec.parking.shuttleNode).z - 2.3f;
            Vector3 stop = new Vector3(x, 0, bay);
            float u = phase > period - ride ? 1 - (period - phase) / ride : phase < stay ? 1 : phase < stay + ride ? 1 + (phase - stay) / ride : 2;
            shuttle.SetActive(u < 2);
            if (u >= 2) return;
            Vector3 At(float k)
            {
                // Slows into the bay, leaves gently: distance is quadratic near the stop.
                float d = Mathf.Abs(k - 1), run = d * d * (half + Mathf.Abs(x)) * (k < 1 ? 1 : .62f) * 1.05f;
                float side = Mathf.SmoothStep(0, 1, Mathf.Clamp01((run - 2) / 9));
                return new Vector3(x + (k < 1 ? run : -run), 0, Mathf.Lerp(stop.z, lane, side));
            }
            Vector3 a = At(u), b = At(Mathf.Clamp(u + .004f, 0, 2));
            Vector3 dir = b - a;
            float yaw = u == 1 || dir.sqrMagnitude < 1e-6f ? -90 : Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            shuttle.transform.SetPositionAndRotation(a, Quaternion.Euler(0, yaw, 0));
        }

        // ------------------------------------------------------------ picking
        public enum Target { None, Facility, Parking, Zone }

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
            if (index >= 0) return Target.Facility;
            if (!new Plane(Vector3.up, 0).Raycast(ray, out float t)) return Target.None;
            var p = ray.GetPoint(t);
            float z = spec.parking.stalls[1];
            if (Mathf.Abs(p.z - z) < 2.6f && Mathf.Abs(p.x) < 21) { index = 0; return Target.Parking; }
            return Target.None;
        }

        public Vector3 Head(int i) => new Vector3(spec.facilities[i].x, Mathf.Min(spec.facilities[i].height + .6f, 7), spec.facilities[i].z);
    }
}
