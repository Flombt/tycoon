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
    [DisallowMultipleComponent]
    public sealed class TransportPreview : MonoBehaviour
    {
        public TextAsset layout;
        public ThemeStyleSheet panelTheme;
        public Shader surfaceShader;

        [Serializable] sealed class LayoutFile { public Layout[] layouts; }
        [Serializable] sealed class Layout { public string id; public Anchor[] anchors; }
        [Serializable] sealed class Anchor { public string id; public float x, y, z; }

        static readonly string[] Titles = { "Marina", "Ferroviaire", "Aéroport" };
        static readonly Color Ink = Hue(0x19364b), Cream = Hue(0xfffaf0), Sea = Hue(0x227e94),
            Mint = Hue(0x8dd3c6), Pavement = Hue(0xa6bbb9), Gold = Hue(0xffc74d);
        const int Minute = 60 * TransportPrototype.TicksPerSecond;
        readonly Dictionary<string, Dictionary<string, Vector3>> layouts = new();
        readonly Dictionary<Color, Material> materials = new();
        readonly Dictionary<int, Transform> models = new();
        readonly HashSet<int> visible = new();
        readonly List<int> retired = new();
        readonly List<Transform> waitingVisitors = new();
        Dictionary<string, Vector3> anchors;
        TransportPrototype session;
        Transform world, extension;
        Camera lens;
        Renderer[] scenery;
        PanelSettings panel;
        Label title, balance, waiting, completed, capacityPrice, cadencePrice, capacityLabel, cadenceLabel;
        Button buyCapacity, buyCadence;
        readonly List<Button> modes = new();
        float simulationRemainder;
        int viewWidth, viewHeight;
        bool proving;

        static Color Hue(int hex) => HudIcon.RGB(hex);

        void Start()
        {
            string proofFolder = null;
            try
            {
                proofFolder = Argument("-mechanic-proof");
                proving = proofFolder != null;
                Application.runInBackground = true;
                Application.targetFrameRate = 60;
                AudioListener.volume = 0;
                if (!layout) throw new InvalidOperationException("Repères de la scène absents.");
                var file = JsonUtility.FromJson<LayoutFile>(layout.text);
                foreach (var scene in file.layouts)
                    layouts.Add(scene.id, scene.anchors.ToDictionary(a => a.id, a => new Vector3(a.x, a.y, a.z)));
                MakeCamera();
                MakeInterface();
                Select(Argument("-mechanic") ?? "marina");
                if (proving) StartCoroutine(RecordProof(proofFolder));
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                if (proofFolder != null) Application.Quit(1);
            }
        }

        static string Argument(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, name);
            if (index < 0) return null;
            if (index + 1 == args.Length || args[index + 1].StartsWith("-", StringComparison.Ordinal))
                throw new ArgumentException("Argument manquant après " + name);
            return args[index + 1];
        }

        void MakeCamera()
        {
            lens = Camera.main;
            if (!lens) lens = new GameObject("Caméra").AddComponent<Camera>();
            lens.orthographic = true;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.nearClipPlane = .05f;
            lens.farClipPlane = 150;
            lens.transform.rotation = Quaternion.Euler(53, -18, 0);
            RenderSettings.ambientLight = Hue(0xb7cdd5);
            if (!FindFirstObjectByType<Light>())
            {
                var sun = new GameObject("Soleil").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.color = Hue(0xffeed9);
                sun.intensity = 1.15f;
                sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(51, -29, 0);
            }
        }

        void FrameScene()
        {
            viewWidth = Screen.width;
            viewHeight = Screen.height;
            Vector3 right = lens.transform.right, up = lens.transform.up;
            float left = float.PositiveInfinity, bottom = float.PositiveInfinity;
            float rightEdge = float.NegativeInfinity, top = float.NegativeInfinity;
            void Include(Bounds box)
            {
                Vector3 half = box.extents;
                float x = Vector3.Dot(right, box.center), y = Vector3.Dot(up, box.center);
                float wide = Mathf.Abs(right.x) * half.x + Mathf.Abs(right.y) * half.y + Mathf.Abs(right.z) * half.z;
                float tall = Mathf.Abs(up.x) * half.x + Mathf.Abs(up.y) * half.y + Mathf.Abs(up.z) * half.z;
                left = Mathf.Min(left, x - wide);
                rightEdge = Mathf.Max(rightEdge, x + wide);
                bottom = Mathf.Min(bottom, y - tall);
                top = Mathf.Max(top, y + tall);
            }
            foreach (Vector3 point in anchors.Values) Include(new Bounds(point, new Vector3(2.4f, 1, 2.4f)));
            foreach (Renderer part in scenery) Include(part.bounds);
            float aspect = Mathf.Max(1, viewWidth) / (float)Mathf.Max(1, viewHeight);
            // Reserve room for the bottom controls and include the actual quay and extension.
            lens.orthographicSize = Mathf.Max((rightEdge - left) / (2 * aspect * .89f), (top - bottom) / 1.22f);
            lens.transform.position = right * ((left + rightEdge) * .5f) +
                up * ((bottom + top) * .5f - lens.orthographicSize * .17f) - lens.transform.forward * 45;
        }

        void Select(string mode)
        {
            if (world)
            {
                world.gameObject.SetActive(false);
                Destroy(world.gameObject);
            }
            session = TransportPrototype.Create(mode);
            anchors = layouts[mode];
            models.Clear();
            waitingVisitors.Clear();
            world = new GameObject(session.Title).transform;
            extension = new GameObject("Extension").transform;
            extension.SetParent(world);
            simulationRemainder = 0;
            var bounds = new Bounds(anchors.Values.First(), Vector3.zero);
            foreach (Vector3 point in anchors.Values) bounds.Encapsulate(point);
            Color ground = mode == "marina" ? Sea : mode == "ferroviaire" ? Hue(0x648e72) : Hue(0x708c77);
            lens.backgroundColor = ground;
            var floor = Box(world, "Terrain", new Vector3(bounds.center.x, -.58f, bounds.center.z),
                new Vector3(bounds.size.x + 55, 1, bounds.size.z + 55), ground);
            if (mode == "marina") MakeMarina();
            else if (mode == "ferroviaire") MakeRailway();
            else MakeAirfield();
            scenery = world.GetComponentsInChildren<Renderer>(true).Where(part => part.transform != floor).ToArray();
            FrameScene();
            UpdateView();
        }

        Vector3 At(string id) => anchors[id];
        Vector3 Ground(string id) => Flat(At(id));
        static Vector3 Flat(Vector3 point) => new Vector3(point.x, 0, point.z);
        static Vector3 Across(Vector3 direction) => Vector3.Cross(Vector3.up, direction).normalized;

        void MakeMarina()
        {
            Vector3 channel = Ground("chenal");
            Vector3 midpoint = (Ground("ponton-1") + Ground("ponton-2")) * .5f;
            Vector3 outward = (channel - midpoint).normalized, across = Across(outward);
            Vector3 promenade = midpoint - outward * 4.0f;
            float frontage = Vector3.Distance(Ground("ponton-1"), Ground("ponton-2")) * .60f + 2.8f;
            Strip(world, "Quai", promenade - across * frontage, promenade + across * frontage, 4.5f, .10f, Hue(0xe4cba3));
            Strip(world, "Promenade", promenade - across * frontage, promenade + across * frontage, .85f, .145f, Hue(0xffe6c6));
            for (int i = 1; i <= 2; i++)
            {
                Vector3 pier = Ground("ponton-" + i);
                Vector3 lateral = across * (Vector3.Dot(pier - midpoint, across) > 0 ? 1.03f : -1.03f);
                Transform deck = i == 1 ? world : extension;
                Vector3 near = pier + lateral - outward * 2.4f, far = pier + lateral + outward * 1.6f;
                Strip(deck, "Ponton en bois", near, far, .69f, .115f, Hue(0xc19464));
                for (int board = 0; board < 8; board++)
                {
                    Vector3 middle = Vector3.Lerp(near, far, (board + .5f) / 8);
                    Strip(deck, "Lames", middle - across * .28f, middle + across * .28f, .035f, .142f, Cream);
                }
                foreach (float t in new[] { .18f, .82f })
                    Box(deck, "Borne", Vector3.Lerp(near, far, t) + Vector3.up * .32f,
                        new Vector3(.18f, .39f, .18f), Ink);
            }
            Building(promenade - outward * 1.25f, new Vector3(2.4f, 1.15f, 1.45f), Hue(0xefeee0), Hue(0xc2624b));
            for (int i = 0; i < 8; i++)
            {
                var visitor = new GameObject("File d’embarquement").transform;
                visitor.SetParent(world, false);
                visitor.localPosition = promenade - across * (2.65f + .42f * (i % 4)) + outward * (.62f + .42f * (i / 4));
                var clothing = i % 2 == 0 ? Hue(0x28857a) : Hue(0xb75c44);
                Box(visitor, "Silhouette", Vector3.up * .32f, new Vector3(.195f, .29f, .16f), clothing);
                Box(visitor, "Tête", Vector3.up * .50f, new Vector3(.145f, .13f, .135f), Hue(0xf7cd9b));
                waitingVisitors.Add(visitor);
            }
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 buoy = channel + across * side * 1.4f;
                Box(world, "Balise flottante", buoy + Vector3.up * .035f, new Vector3(.28f, .22f, .28f), Mint);
            }
            for (int i = 0; i < 10; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                Vector3 swell = channel + across * side * (3.4f + .41f * (i % 3)) + outward * (i - 2) * 1.3f;
                Strip(world, "Ride à la surface", swell - across * .53f, swell + across * .53f,
                    .04f, -.076f, Hue(0x66b7bd));
            }
        }

        void MakeRailway()
        {
            for (int line = 1; line <= 2; line++)
            {
                Transform track = line == 1 ? world : extension;
                Vector3 endWest = Ground("voie-ouest-" + line), endEast = Ground("voie-est-" + line);
                Rails(track, endWest, endEast);
                for (int platform = 1; platform <= 2; platform++)
                {
                    Vector3 west = Ground("gare-ouest-" + platform), east = Ground("gare-est-" + platform);
                    Rails(track, west, endWest, false);
                    Rails(track, endEast, east, false);
                    if (line != 1) continue;
                    Vector3 westHeading = StationHeading("gare-ouest-" + platform);
                    Vector3 eastHeading = StationHeading("gare-est-" + platform);
                    Rails(world, west - westHeading * 1.25f, west, false);
                    Rails(world, east - eastHeading * 1.25f, east, false);
                    Platform(world, west, west + westHeading, platform == 1 ? -1 : 1);
                    Platform(world, east, east + eastHeading, platform == 1 ? 1 : -1);
                }
            }
            Vector3 lateral = Across(Ground("gare-est-1") - Ground("gare-ouest-1"));
            Building(Ground("gare-ouest-1") - lateral * 2.2f, new Vector3(1.7f, 1.16f, 1.55f),
                Hue(0xeedbbf), Hue(0xaf503e));
            Building(Ground("gare-est-1") - lateral * 2.2f, new Vector3(1.6f, .9f, 1.45f),
                Hue(0xeedbbf), Hue(0xaf503e));
        }

        Vector3 StationHeading(string platform) =>
            (Ground(platform.Replace("gare-", "voie-")) - Ground(platform)).normalized;

        void Rails(Transform parent, Vector3 from, Vector3 to, bool openTrack = true)
        {
            if (openTrack) Strip(parent, "Ballast", from, to, 1.08f, -.04f, Hue(0x9c9b8c));
            Vector3 offset = Across(to - from) * .28f;
            foreach (int side in new[] { -1, 1 })
                Strip(parent, "Rail", from + offset * side, to + offset * side, .065f, .045f, Hue(0x374852));
            if (!openTrack) return;
            int ties = Mathf.Max(1, Mathf.FloorToInt(Vector3.Distance(from, to) / .52f));
            for (int i = 0; i < ties; i++)
            {
                Vector3 at = Vector3.Lerp(from, to, (i + .5f) / ties);
                Strip(parent, "Traverse", at - offset * 1.55f, at + offset * 1.55f, .13f, .014f, Hue(0x705543));
            }
        }

        void Platform(Transform parent, Vector3 at, Vector3 towards, int side)
        {
            Vector3 heading = (towards - at).normalized;
            Vector3 offset = Across(heading) * side * .99f;
            Strip(parent, "Quai voyageurs", at + offset - heading * 1.36f, at + offset + heading * 1.36f, .75f, .11f, Cream);
            Strip(parent, "Bord de quai", at + offset * .68f - heading * 1.34f, at + offset * .68f + heading * 1.34f, .065f, .136f, Gold);
        }

        void MakeAirfield()
        {
            Vector3 threshold = Ground("seuil-piste"), bend = Ground("bretelle");
            Vector3 heading = (bend - threshold).normalized;
            Vector3 across = Across(heading);
            Vector3 entry = threshold - heading * 1.4f, exit = Ground("envol") + heading * 1.3f;
            Strip(world, "Piste", entry, exit, 3.35f, -.04f, Hue(0x415767));
            foreach (int side in new[] { -1, 1 })
                Strip(world, "Limite de piste", entry + across * side * 1.48f, exit + across * side * 1.48f,
                    .055f, -.012f, Cream);
            int marks = Mathf.Max(2, Mathf.FloorToInt(Vector3.Distance(entry, exit) / 1.38f));
            for (int i = 0; i < marks; i++)
            {
                Vector3 at = Vector3.Lerp(entry, exit, (i + .5f) / marks);
                Strip(world, "Axe de piste", at - heading * .36f, at + heading * .36f, .072f, -.012f, Cream);
            }
            for (int i = 1; i <= 2; i++)
            {
                Vector3 apron = Ground("poste-" + i);
                Transform stand = i == 1 ? world : extension;
                // Keep separate runway and taxi meshes at distinct heights where they meet.
                // Start taxi marking outside the runway edge so it joins the two surfaces cleanly.
                float offset = .008f * (i - 1);
                float runwayEdge = 1.70f / Mathf.Max(1.70f, Mathf.Abs(Vector3.Dot(apron - bend, across)));
                Strip(stand, "Voie de circulation", bend, apron, 1.72f, -.055f - offset, Hue(0x6a8086));
                Strip(stand, "Marquage", Vector3.Lerp(bend, apron, runwayEdge), apron, .050f, -.012f - offset, Gold);
                Box(stand, "Aire de stationnement", apron + Vector3.up * -.026f, new Vector3(2.72f, .048f, 2.72f), Pavement);
            }
            Vector3 front = (Ground("poste-2") + Ground("poste-1")) * .5f;
            Vector3 back = (front - bend).normalized;
            Building(front + back * 3.0f, new Vector3(1.7f, 1.44f, 4.8f), Hue(0xc8d7dc), Hue(0x3c6179));
        }

        void Building(Vector3 at, Vector3 size, Color siding, Color roof)
        {
            Box(world, "Volume", at + Vector3.up * (.5f * size.y), size, siding);
            Box(world, "Toiture", at + Vector3.up * (size.y + .05f),
                new Vector3(size.x + .21f, .18f, size.z + .16f), roof);
            for (int i = -1; i <= 1; i++)
                Box(world, "Vitrage", at + new Vector3(i * size.x * .26f, size.y * .57f, -.5f * size.z - .02f),
                    new Vector3(size.x * .19f, size.y * .44f, .075f), Ink);
        }

        Material MaterialFor(Color color)
        {
            if (materials.TryGetValue(color, out Material match)) return match;
            Shader shader = surfaceShader ? surfaceShader : Shader.Find("Standard");
            if (!shader) throw new InvalidOperationException("Matériau de prévisualisation absent.");
            var material = new Material(shader) { color = color };
            material.SetFloat("_Glossiness", .15f);
            materials.Add(color, material);
            return material;
        }

        Transform Box(Transform parent, string label, Vector3 center, Vector3 size, Color color)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = label;
            item.transform.SetParent(parent, false);
            item.transform.localPosition = center;
            item.transform.localScale = size;
            item.GetComponent<MeshRenderer>().sharedMaterial = MaterialFor(color);
            Destroy(item.GetComponent<Collider>());
            return item.transform;
        }

        void Strip(Transform parent, string label, Vector3 from, Vector3 to, float width, float level, Color color)
        {
            Vector3 change = Flat(to - from);
            if (change.sqrMagnitude < .00004f) return;
            Vector3 middle = Flat((from + to) * .5f) + Vector3.up * level;
            var piece = Box(parent, label, middle, new Vector3(width, .05f, change.magnitude), color);
            piece.localRotation = Quaternion.LookRotation(change, Vector3.up);
        }

        Transform Vehicle(int id)
        {
            if (models.TryGetValue(id, out Transform existing)) return existing;
            Transform item = new GameObject("Véhicule " + id).transform;
            item.SetParent(world, false);
            Color accent = id % 2 == 0 ? Hue(0xe7794e) : Hue(0x38b5ad);
            if (session.Mode == "marina")
            {
                Box(item, "Coque", new Vector3(0, .17f, -.17f), new Vector3(.84f, .32f, 1.52f), Cream);
                Box(item, "Étrave", new Vector3(0, .15f, .58f), new Vector3(.57f, .28f, .57f), Cream)
                    .localRotation = Quaternion.Euler(0, 45, 0);
                Box(item, "Ligne de pont", new Vector3(0, .33f, -.13f), new Vector3(.79f, .08f, 1.46f), accent);
                Box(item, "Timonière", new Vector3(0, .50f, -.07f), new Vector3(.65f, .34f, .69f), Cream);
                Box(item, "Pare-brise", new Vector3(0, .55f, .283f), new Vector3(.58f, .17f, .03f), Ink);
                Box(item, "Antenne", new Vector3(0, .74f, -.28f), new Vector3(.045f, .29f, .045f), Ink);
            }
            else if (session.Mode == "ferroviaire")
            {
                for (int car = -1; car <= 1; car += 2)
                {
                    float z = car * .56f;
                    Box(item, "Rame", new Vector3(0, .31f, z), new Vector3(.68f, .49f, 1.08f), accent);
                    Box(item, "Pavillon", new Vector3(0, .585f, z), new Vector3(.67f, .11f, 1.03f), Cream);
                    for (int side = -1; side <= 1; side += 2)
                        for (int window = -1; window <= 1; window++)
                            Box(item, "Baie", new Vector3(side * .35f, .40f, z + .30f * window),
                                new Vector3(.035f, .18f, .20f), Ink);
                }
            }
            else
            {
                Box(item, "Fuselage", new Vector3(0, .29f, 0), new Vector3(.42f, .31f, 1.72f), Cream);
                Box(item, "Nez", new Vector3(0, .29f, .82f), new Vector3(.29f, .29f, .29f), Cream)
                    .localRotation = Quaternion.Euler(0, 45, 0);
                foreach (int side in new[] { -1, 1 })
                    Box(item, "Aile", new Vector3(side * .44f, .23f, -.13f), new Vector3(.84f, .07f, .33f), accent)
                        .localRotation = Quaternion.Euler(0, 24 * side, 0);
                Box(item, "Empennage", new Vector3(0, .29f, -.73f), new Vector3(.76f, .10f, .24f), accent);
                Box(item, "Dérive", new Vector3(0, .50f, -.75f), new Vector3(.09f, .31f, .27f), accent);
                Box(item, "Cockpit", new Vector3(0, .445f, .69f), new Vector3(.25f, .035f, .16f), Ink);
            }
            models.Add(id, item);
            return item;
        }

        void Update()
        {
            if (session == null) return;
            if (Screen.width != viewWidth || Screen.height != viewHeight) FrameScene();
            if (proving) return;
            const float step = 1f / TransportPrototype.TicksPerSecond;
            simulationRemainder = Mathf.Min(simulationRemainder + Time.unscaledDeltaTime, 8 * step);
            if (simulationRemainder < step) return;
            while (simulationRemainder >= step)
            {
                session.Step();
                simulationRemainder -= step;
            }
            UpdateView();
        }

        void UpdateView()
        {
            visible.Clear();
            foreach (var pose in session.Poses)
            {
                Vector3 from = At(pose.From), to = At(pose.To);
                Vector3 direction = Flat(to - from);
                if (session.Mode == "ferroviaire")
                {
                    // Both ends of the train look the same. Reversing service must not spin the model.
                    Vector3 east = Ground("gare-est-1") - Ground("gare-ouest-1");
                    if (direction.sqrMagnitude < .0004f)
                        direction = pose.From.StartsWith("gare-", StringComparison.Ordinal) ? StationHeading(pose.From) : east;
                    if (Vector3.Dot(direction, east) < 0) direction = -direction;
                }
                else if (direction.sqrMagnitude < .0004f)
                    direction = Ground(session.Mode == "marina" ? "chenal" : "bretelle") - Flat(from);
                Transform item = Vehicle(pose.Id);
                item.position = Vector3.Lerp(from, to, pose.Progress);
                if (direction.sqrMagnitude >= .0004f) item.rotation = Quaternion.LookRotation(direction, Vector3.up);
                if (!item.gameObject.activeSelf) item.gameObject.SetActive(true);
                visible.Add(pose.Id);
            }
            retired.Clear();
            foreach (var pair in models)
            {
                if (visible.Contains(pair.Key)) continue;
                pair.Value.gameObject.SetActive(false);
                Destroy(pair.Value.gameObject);
                retired.Add(pair.Key);
            }
            foreach (int id in retired) models.Remove(id);
            for (int i = 0; i < waitingVisitors.Count; i++)
                waitingVisitors[i].gameObject.SetActive(i < session.Waiting);
            extension.gameObject.SetActive(session.Has(TransportUpgrade.Capacity));
            RefreshInterface();
        }

        bool Buy(TransportUpgrade upgrade)
        {
            if (!session.Buy(upgrade)) return false;
            UpdateView();
            return true;
        }

        void MakeInterface()
        {
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = panelTheme;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(486, 732);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            var document = gameObject.AddComponent<UIDocument>();
            document.panelSettings = panel;
            var root = document.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            var top = Overlay(root, true);
            top.style.flexDirection = FlexDirection.Row;
            top.style.justifyContent = Justify.SpaceBetween;
            top.style.alignItems = Align.Center;
            title = Text("", 21, Ink, true);
            Inset(title, 14, 8);
            Curve(title, 17);
            title.style.backgroundColor = Cream;
            top.Add(title);
            var purse = new VisualElement { pickingMode = PickingMode.Ignore };
            purse.style.flexDirection = FlexDirection.Row;
            purse.style.alignItems = Align.Center;
            purse.style.backgroundColor = Cream;
            Inset(purse, 12, 8);
            Curve(purse, 17);
            var coin = new HudIcon(HudSymbol.Coin, 27);
            coin.style.marginRight = 5;
            purse.Add(coin);
            balance = Text("", 20, Ink, true);
            purse.Add(balance);
            top.Add(purse);

            var bottom = Overlay(root, false);
            bottom.style.backgroundColor = Cream;
            Curve(bottom, 20);
            Inset(bottom, 13, 11);
            var stats = Row(bottom);
            stats.style.justifyContent = Justify.SpaceBetween;
            waiting = Text("", 15, Ink, true);
            completed = Text("", 15, Ink, true);
            stats.Add(waiting);
            stats.Add(completed);
            var actions = Row(bottom);
            actions.style.marginTop = 8;
            buyCapacity = Action(actions, TransportUpgrade.Capacity, out capacityLabel, out capacityPrice);
            buyCapacity.style.marginRight = 8;
            buyCadence = Action(actions, TransportUpgrade.Cadence, out cadenceLabel, out cadencePrice);
            var switcher = Row(bottom);
            switcher.style.marginTop = 7;
            for (int i = 0; i < TransportPrototype.Modes.Count; i++)
            {
                string mode = TransportPrototype.Modes[i];
                var button = new Button(() => { if (!proving && mode != session.Mode) Select(mode); })
                {
                    text = Titles[i]
                };
                SetupButton(button, 45);
                button.style.fontSize = 14;
                if (i != 0) button.style.marginLeft = 6;
                switcher.Add(button);
                modes.Add(button);
            }
        }

        static VisualElement Overlay(VisualElement parent, bool top)
        {
            var box = new VisualElement { pickingMode = PickingMode.Ignore };
            box.style.position = Position.Absolute;
            box.style.left = box.style.right = 16;
            if (top) box.style.top = 15; else box.style.bottom = 15;
            parent.Add(box);
            return box;
        }

        static VisualElement Row(VisualElement parent)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            parent.Add(row);
            return row;
        }

        static Label Text(string value, int size, Color color, bool bold) => new Label(value)
        {
            pickingMode = PickingMode.Ignore,
            style = { fontSize = size, color = color, unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal }
        };

        static void Inset(VisualElement element, int x, int y)
        {
            var style = element.style;
            style.paddingLeft = style.paddingRight = x;
            style.paddingTop = style.paddingBottom = y;
        }

        static void Curve(VisualElement element, int radius)
        {
            var style = element.style;
            style.borderBottomLeftRadius = style.borderBottomRightRadius = style.borderTopLeftRadius = style.borderTopRightRadius = radius;
        }

        static void SetupButton(Button button, int height)
        {
            button.style.flexGrow = 1;
            button.style.flexBasis = 0;
            button.style.minHeight = height;
            button.style.marginTop = button.style.marginBottom = button.style.marginLeft = button.style.marginRight = 0;
            button.style.borderTopWidth = button.style.borderRightWidth = button.style.borderBottomWidth = button.style.borderLeftWidth = 0;
            button.style.unityFontStyleAndWeight = FontStyle.Bold;
            Curve(button, 11);
        }

        Button Action(VisualElement row, TransportUpgrade upgrade, out Label name, out Label price)
        {
            var button = new Button(() => { if (!proving) Buy(upgrade); });
            SetupButton(button, 62);
            Inset(button, 6, 6);
            name = Text("", 15, Cream, true);
            price = Text("", 14, Cream, false);
            name.style.whiteSpace = WhiteSpace.Normal;
            name.style.unityTextAlign = price.style.unityTextAlign = TextAnchor.MiddleCenter;
            button.Add(name);
            button.Add(price);
            row.Add(button);
            return button;
        }

        void RefreshInterface()
        {
            title.text = session.Title;
            balance.text = session.Coins.ToString();
            waiting.text = $"En attente  {session.Waiting}";
            string units = session.Mode == "marina" ? "Locations" : session.Mode == "ferroviaire" ? "Trajets" : "Vols";
            completed.text = $"{units}  {session.Completed}";
            UpgradeButton(buyCapacity, capacityLabel, capacityPrice, TransportUpgrade.Capacity);
            UpgradeButton(buyCadence, cadenceLabel, cadencePrice, TransportUpgrade.Cadence);
            for (int i = 0; i < modes.Count; i++)
            {
                bool selected = TransportPrototype.Modes[i] == session.Mode;
                modes[i].style.backgroundColor = selected ? Ink : Hue(0xe8edeb);
                modes[i].style.color = selected ? Cream : Ink;
            }
        }

        void UpgradeButton(Button button, Label name, Label price, TransportUpgrade upgrade)
        {
            bool installed = session.Has(upgrade), available = session.CanBuy(upgrade);
            button.SetEnabled(available);
            button.style.backgroundColor = available ? Hue(0x147a71) : Hue(0xdce9e5);
            name.style.color = price.style.color = available ? Cream : Ink;
            name.text = session.Label(upgrade);
            price.text = installed ? "Installé" : $"{session.Cost(upgrade)} pièces";
        }

        [Serializable]
        sealed class Result
        {
            public string id, evidence;
            public bool passed;
        }

        [Serializable]
        sealed class Branch
        {
            public int tick, completed, waiting, coins, firstCompletionTick, purchaseTick, waitingTicks;
            public bool purchased;
        }

        [Serializable]
        sealed class Proof
        {
            public int schema = 1;
            public string mechanic;
            public bool passed;
            public int movementTick;
            public string[] errors, captures;
            public Result[] checks;
            public Branch baseline, capacity, cadence;
        }

        Branch PlayMinute(string mode, int decision, TransportUpgrade? purchase)
        {
            session = TransportPrototype.Create(mode);
            var result = new Branch();
            while (session.Tick < Minute)
            {
                if (purchase.HasValue && session.Tick == decision)
                {
                    result.purchased = Buy(purchase.Value);
                    result.purchaseTick = session.Tick;
                }
                session.Step();
                foreach (var pose in session.Poses)
                    if (!anchors.ContainsKey(pose.From) || !anchors.ContainsKey(pose.To))
                        throw new InvalidOperationException($"Repère manquant · {pose.From} → {pose.To}");
                result.waitingTicks += session.Waiting;
                if (result.firstCompletionTick == 0 && session.Completed > 0) result.firstCompletionTick = session.Tick;
            }
            result.tick = session.Tick;
            result.completed = session.Completed;
            result.waiting = session.Waiting;
            result.coins = session.Coins;
            UpdateView();
            return result;
        }

        int Decision()
        {
            while (session.Tick < Minute)
            {
                if (session.Completed > 0 && session.CanBuy(TransportUpgrade.Capacity) && session.CanBuy(TransportUpgrade.Cadence))
                    return session.Tick;
                session.Step();
            }
            return -1;
        }

        IEnumerator RecordProof(string folder)
        {
            var proof = new Proof { mechanic = session.Mode };
            var failures = new List<string>();
            var captures = new List<string>();
            var rehearsal = RecordFrames(folder, proof, failures, captures);
            while (true)
            {
                object step;
                try
                {
                    if (!rehearsal.MoveNext()) break;
                    step = rehearsal.Current;
                }
                catch (Exception error)
                {
                    failures.Add(error.Message);
                    Debug.LogException(error);
                    break;
                }
                yield return step;
            }
            proof.errors = failures.ToArray();
            proof.captures = captures.ToArray();
            proof.passed = failures.Count == 0;
            try { File.WriteAllText(Path.Combine(folder, "proof.json"), JsonUtility.ToJson(proof, true)); }
            catch (Exception error)
            {
                Debug.LogException(error);
                Application.Quit(1);
                yield break;
            }
            Application.Quit(proof.passed ? 0 : 1);
        }

        IEnumerator RecordFrames(string folder, Proof proof, List<string> errors, List<string> captures)
        {
            Directory.CreateDirectory(folder);
            yield return null;
            yield return new WaitForEndOfFrame();
            Shot(folder, "accueil.png", captures);
            while (session.Tick < Minute && !session.Poses.Any(InService))
                session.Step();
            if (session.Tick == Minute) errors.Add("Aucun déplacement visible dans la première minute.");
            proof.movementTick = session.Tick;
            UpdateView();
            yield return null;
            yield return new WaitForEndOfFrame();
            Shot(folder, "en-service.png", captures);

            Select(proof.mechanic);
            int decision = Decision();
            proof.baseline = PlayMinute(proof.mechanic, decision, null);
            proof.cadence = PlayMinute(proof.mechanic, decision, TransportUpgrade.Cadence);
            proof.capacity = PlayMinute(proof.mechanic, decision, TransportUpgrade.Capacity);
            proof.checks = TransportChecks.Run(proof.mechanic)
                .Select(check => new Result { id = check.Id, passed = check.Passed, evidence = check.Evidence }).ToArray();
            if (proof.baseline.firstCompletionTick == 0) errors.Add("Aucune recette pendant la minute témoin.");
            if (!proof.capacity.purchased || !proof.cadence.purchased) errors.Add("Les deux améliorations doivent être accessibles au même moment.");
            if (proof.checks.Length != 2 || proof.checks.Any(check => !check.passed)) errors.Add("Échec des scénarios critiques.");
            if (!Changed(proof.baseline, proof.capacity) || !Changed(proof.baseline, proof.cadence))
                errors.Add("Une amélioration ne change ni les sorties, ni le temps passé en file pendant l’essai.");
            yield return null;
            yield return new WaitForEndOfFrame();
            Shot(folder, "apres-achat.png", captures);
        }

        bool InService(TransportPose pose)
        {
            if (pose.From == pose.To || pose.Progress < .44f || pose.Progress > .61f) return false;
            return session.Mode switch
            {
                "marina" => pose.Phase == TransportPhase.Outbound && pose.From == "chenal",
                "ferroviaire" => pose.Phase == TransportPhase.Travelling,
                "aeroport" => pose.Phase == TransportPhase.Inbound && pose.From == "bretelle",
                _ => false
            };
        }

        static bool Changed(Branch baseline, Branch purchase) =>
            purchase.waitingTicks < baseline.waitingTicks || purchase.completed > baseline.completed;

        static void Shot(string folder, string name, List<string> captures)
        {
            Texture2D texture = ScreenCapture.CaptureScreenshotAsTexture();
            if (!texture) throw new InvalidOperationException("Impossible de capturer le lecteur.");
            try
            {
                var sampled = new HashSet<int>();
                Color32[] pixels = texture.GetPixels32();
                for (int i = 0; i < pixels.Length; i += 83)
                {
                    Color32 c = pixels[i];
                    sampled.Add((c.r >> 4) << 8 | (c.g >> 4) << 4 | (c.b >> 4));
                }
                if (sampled.Count < 8) throw new InvalidOperationException("La capture de la scène semble vide.");
                File.WriteAllBytes(Path.Combine(folder, name), texture.EncodeToPNG());
                captures.Add(name);
            }
            finally { Destroy(texture); }
        }

        void OnDestroy()
        {
            foreach (Material material in materials.Values) Destroy(material);
            if (panel) Destroy(panel);
        }
    }
}
