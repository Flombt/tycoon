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
    public sealed partial class TransportPreview : MonoBehaviour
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
        readonly List<Mesh> landscapeMeshes = new();
        readonly List<Action<float>> animations = new();
        Dictionary<string, Vector3> anchors;
        TransportPrototype session;
        Transform world, extension, surround;
        Vector3 office, entrance, parking, cafe;
        readonly List<Vector3> serviceBuildings = new();
        Camera lens;
        Renderer[] scenery;
        PanelSettings panel;
        Label title, balance, waiting, completed, capacityPrice, cadencePrice, capacityLabel, cadenceLabel;
        Label capacityEffect, cadenceEffect, directoryTitle, serviceSummary, serviceRate;
        Label cafeLabel, cafePrice, cafeEffect, cafeReceipts;
        ServiceDial cafeDial;
        Button buyCafe;
        VisualElement map, directory;
        int pointer = -1;
        Vector2 press;
        bool moved;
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
                if (Argument("-mechanic") == "parc")
                {
                    StartPark(Argument("-park-preview"), proofFolder);
                    return;
                }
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
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = Hue(0xb7cdd5);
            if (!FindFirstObjectByType<Light>())
            {
                var sun = new GameObject("Soleil").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.color = Hue(0xffeed9);
                sun.intensity = 1.15f;
                sun.shadows = LightShadows.Soft;
                sun.transform.rotation = Quaternion.Euler(51, 135, 0);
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
            float aspect = Mathf.Max(1, viewWidth) / (float)Mathf.Max(1, viewHeight);
            float usableHeight = 1.19f, offset = .17f;
            if (park != null)
            {
                if (!platform || !ticketBooths) return;
                IncludePark(Include);
                Rect area = ParkMapArea();
                if (area.height > 0 && map.layout.height > 0)
                {
                    usableHeight = 2 * area.height / map.layout.height;
                    offset = 1 - 2 * area.center.y / map.layout.height;
                }
            }
            else
            {
                foreach (Vector3 point in anchors.Values) Include(new Bounds(point, new Vector3(2.4f, 1, 2.4f)));
                foreach (Renderer part in scenery) Include(part.bounds);
            }
            lens.orthographicSize = Mathf.Max((rightEdge - left) / (2 * aspect * .91f), (top - bottom) / usableHeight);
            lens.transform.position = right * ((left + rightEdge) * .5f) +
                up * ((bottom + top) * .5f - lens.orthographicSize * offset) - lens.transform.forward * 45;
        }

        void Select(string mode)
        {
            if (world)
            {
                world.gameObject.SetActive(false);
                Destroy(world.gameObject);
            }
            session = TransportPrototype.OpenForVisitors(mode);
            anchors = layouts[mode];
            models.Clear();
            ReleaseScenery();
            waitingVisitors.Clear();
            serviceBuildings.Clear();
            directory.style.display = DisplayStyle.None;
            pointer = -1;
            lens.transform.rotation = Quaternion.Euler(OpeningView.Pitch, OpeningView.Yaw, 0);
            world = new GameObject(session.Title).transform;
            surround = new GameObject("Paysage").transform;
            surround.SetParent(world);
            extension = new GameObject("Extension").transform;
            extension.SetParent(world);
            simulationRemainder = 0;
            var bounds = new Bounds(anchors.Values.First(), Vector3.zero);
            foreach (Vector3 point in anchors.Values) bounds.Encapsulate(point);
            Color ground = mode == "marina" ? Hue(0x279cb1) : mode == "ferroviaire" ? Hue(0x8dbd66) : Hue(0x8dbb87);
            lens.backgroundColor = ground;
            var floor = Box(world, "Terrain", new Vector3(bounds.center.x, mode=="ferroviaire" ? -2.72f : -.58f, bounds.center.z),
                new Vector3(bounds.size.x + 55, 1, bounds.size.z + 55), ground);
            if (mode == "marina") MakeMarina();
            else if (mode == "ferroviaire") MakeRailway();
            else MakeAirfield();
            scenery = world.GetComponentsInChildren<Renderer>(true)
                .Where(part => part.transform != floor && !part.transform.IsChildOf(surround)).ToArray();
            FrameScene();
            AnimateLandscape(session.Tick / (float)TransportPrototype.TicksPerSecond);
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
            Building(promenade + across * 2.24f - outward * .98f, new Vector3(2.4f, 1.15f, 1.45f), Hue(0xefeee0), Hue(0xc2624b));
            Vector3 beacon = promenade - across * 4.97f - outward * .87f;
            for (int i = 0; i < 4; i++)
                Box(world, "Phare", beacon + Vector3.up*(.36f+i*.41f),
                    new Vector3(.84f-i*.082f,.41f,.84f-i*.082f), i%2 == 0 ? Cream : Hue(0xe54934));
            Box(world, "Coursive", beacon + Vector3.up*1.83f, new Vector3(1,.11f,1), Ink);
            Round(world, "Lanterne", beacon + Vector3.up*2.08f, Vector3.one*.52f, Gold);
            Box(world, "Chapeau", beacon + Vector3.up*2.36f,new Vector3(.68f,.12f,.68f), Hue(0xe54934));
            Forecourt(promenade - outward * 2.25f, outward, Hue(0x00a29c));
            Archipelago(channel, outward);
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
            var terminus = (Ground("gare-ouest-1") + Ground("gare-ouest-2")) * .5f;
            Forecourt(terminus - Vector3.forward * 1.84f, Vector3.forward, Hue(0xc84a32));
            Strip(world, "Accès au quai", terminus + Vector3.left * 3.6f - Vector3.forward * 1.6f,
                terminus - Vector3.forward * 1.6f, .52f, .012f, Cream);
            Strip(world, "Desserte de la gare", terminus + Vector3.left * 3.6f - Vector3.forward * 1.6f,
                terminus + Vector3.left * 3.6f + Vector3.forward * .97f, .52f, .01f, Cream);
            AlpineValley();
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
            Vector3 forecourt = Ground("poste-1") - heading * 4.5f + across * .65f;
            Forecourt(forecourt, heading, Hue(0xf29331));
            Vector3 elbow = forecourt + heading * .61f + across * 2.32f;
            Strip(world, "Parvis de l’aérogare", forecourt + heading * .61f - across * .58f, elbow + across * .54f, 1.22f, .03f, Cream);
            Strip(world, "Arrivées", elbow + heading * .61f, front + back * 3, 1.08f, .03f, Cream);
            var tower = front + back * 3;
            Box(world, "Tour de contrôle", tower + Vector3.up * 2.05f, new Vector3(.73f, 1.18f, .73f), Cream);
            Box(world, "Vigie", tower + Vector3.up * 2.8f, new Vector3(1.13f, .48f, 1.13f), Ink);
            Box(world, "Terrasse", tower + Vector3.up * 3.1f, new Vector3(1.25f, .14f, 1.25f), Gold);
            AirportCampus(threshold, heading, tower);
            for (int i = 0; i < 14; i++)
                foreach (int sign in new[] { -1, 1 })
                    Round(world, "Feu de piste", Vector3.Lerp(entry,exit,i/13f) + across * (1.59f * sign) + Vector3.up * .034f,
                        Vector3.one * .145f, i == 0 ? Gold : Cream);
            for (int i = 0; i < 12; i++)
                Tree(surround, entry - across * (3.24f + i%3 * .32f) + heading * (i * 1.91f) - Vector3.up * .08f, 1.12f);
        }

        void Building(Vector3 at, Vector3 size, Color siding, Color roof)
        {
            Box(world, "Volume", at + Vector3.up * (.5f * size.y), size, siding);
            Box(world, "Toiture", at + Vector3.up * (size.y + .05f),
                new Vector3(size.x + .21f, .18f, size.z + .16f), roof);
            for (int i = -1; i <= 1; i++)
                Box(world, "Vitrage", at + new Vector3(i * size.x * .26f, size.y * .57f, -.5f * size.z - .02f),
                    new Vector3(size.x * .19f, size.y * .44f, .075f), Ink);
            if (park != null) return;
            serviceBuildings.Add(at + Vector3.up * size.y);
            Box(world, "Corniche", at + Vector3.up * (size.y - .087f), new Vector3(size.x + .16f, .07f, size.z + .11f), Cream);
            Box(world, "Auvent", at + new Vector3(0, .84f * size.y, -.5f * size.z - .16f), new Vector3(size.x, .1f, .36f), roof);
            Box(world, "Faîtage", at + Vector3.up * (size.y + .2f), new Vector3(size.x * .91f, .15f, size.z * .72f), roof);
            if (session.Mode == "ferroviaire")
            {
                var clock = at + V(0,size.y + .82f,-.37f);
                Box(world, "Beffroi", at + V(0,size.y+.47f,-.25f), V(.46f,.68f,.41f), Cream);
                Round(world, "Horloge", clock, new Vector3(.72f,.72f,.16f), Ink).rotation = lens.transform.rotation;
                Round(world, "Cadran", clock - lens.transform.forward*.043f, new Vector3(.61f,.61f,.14f), Cream).rotation = lens.transform.rotation;
                foreach (float angle in new[] { -49f, 64f })
                {
                    var hand = lens.transform.rotation * Quaternion.Euler(0,0,angle);
                    Box(world, "Aiguille", clock - lens.transform.forward*.119f + hand*Vector3.up*.103f,
                        new Vector3(.046f,.224f,.032f), Ink).rotation = hand;
                }
            }
        }

        // All three studies use the same metre-scale forecourt, aligned to the
        // station or berth. The road and outer trees must not drive the zoom.
        void Forecourt(Vector3 start, Vector3 forward, Color accent)
        {
            Transform Local(Transform parent, string name)
            {
                var part = new GameObject(name).transform;
                part.SetParent(parent, false);
                part.SetPositionAndRotation(start, Quaternion.LookRotation(forward));
                return part;
            }
            var site = Local(world, "Parvis");
            var outside = Local(surround, "Corniche");
            var stone = Hue(0xe9ce9d);
            var track = Hue(0x465b70);
            var teak = Hue(0xac6537);
            var officeBlue = Hue(0x2053ae);
            Welcome(outside, accent);
            if (session.Mode == "marina")
                Box(outside, "Sol", new Vector3(0, -.54f, -23), new Vector3(85, .97f, 46), Hue(0x89b568));
            Box(site, "Parvis", new Vector3(0, -.006f, -1.35f), new Vector3(11, .16f, 2.7f), stone);
            Box(site, "Trottoir", new Vector3(0, .057f, -2.91f), new Vector3(11, .088f, .42f), Cream);
            Box(site, "Parking", new Vector3(0, 0, -4.06f), new Vector3(11, .09f, 1.88f), track);
            Box(site, "Accès piéton", new Vector3(0, .058f, -4.06f), new Vector3(1.31f, .03f, 1.88f), stone);
            Box(outside, "Route", new Vector3(0, 0, -6.12f), new Vector3(84, .09f, 2.24f), track);
            Box(outside, "Contre-allée", new Vector3(0, .013f, -7.61f), new Vector3(84, .17f, .74f), Cream);
            for (int i = -13; i <= 13; i++)
                if (i != 0) Box(outside, "Axe", new Vector3(i*1.52f, .052f, -6.12f), new Vector3(.84f, .013f, .062f), Cream);
            for (int i = 0; i < 7; i++)
                Box(site, "Passage piéton", new Vector3(0, .054f, -5.15f - i*.32f), new Vector3(1.31f, .015f, .16f), Cream);
            var paints = new[] { Hue(0xef6143), Gold, Cream, Hue(0x2599ca), Hue(0x00a28a), Hue(0xd94e74) };
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i <= 4; i++)
                {
                    float edge = (.7f + i*.98f) * side;
                    Box(site, "Place", new Vector3(edge, .053f,-4.05f), new Vector3(.04f, .012f, 1.8f), Cream);
                    if (i == 4 || i == 2 && side > 0) continue;
                    float x = edge + .49f * side;
                    var paint = paints[(i + (side < 0 ? 2 : 0)) % paints.Length];
                    Box(site, "Voiture", new Vector3(x, .247f, -4.05f), new Vector3(.69f, .25f, 1.44f), paint);
                    Box(site, "Vitres", new Vector3(x, .424f, -4.1f), new Vector3(.607f, .20f, .83f), Ink);
                    Box(site, "Toit", new Vector3(x, .544f, -4.1f), new Vector3(.62f, .063f, .59f), paint);
                    foreach (int d in new[] { -1,1 })
                    {
                        Box(site, "Phares", new Vector3(x + d*.224f, .25f, -4.776f), new Vector3(.15f,.085f,.03f), Cream);
                        for (int j=-1; j<=1; j+=2)
                            Round(site, "Pneus", new Vector3(x + d*.311f, .174f, -4.05f+j*.421f), new Vector3(.128f,.258f,.258f), Ink);
                    }
                }
                Tree(site, new Vector3(side * 5.06f, .045f, -4), 1.05f);
                if (side > 0) Tree(site, new Vector3(side * 4.77f, .074f, -.62f), 1.33f);
                else MakeCafe(site);
                for (int i = 0; i < 8; i++)
                {
                    if (side > 0 || session.Mode != "aeroport" || i >= 3)
                        Tree(outside, new Vector3(side * (6.42f+i*1.81f), -.08f, -3.1f + i%3), 1.23f+i%3*.29f);
                    Tree(outside, new Vector3(side * (1.72f+i*2.35f), -.055f, -8.95f-i%2*.77f), 1.53f+i%3*.27f);
                }
                float bx = side * 2.86f;
                for (int n = -1; n <= 1; n++)
                    Box(site, "Lattes", new Vector3(bx,.31f,-2.36f+n*.094f), new Vector3(1.13f,.051f,.075f), teak);
                Box(site, "Dossier", new Vector3(bx,.473f,-2.2f), new Vector3(1.13f,.19f,.065f), teak);
                foreach (int end in new[] { -1,1 })
                {
                    Box(site, "Pied", new Vector3(bx + end*.42f,.19f,-2.36f), new Vector3(.089f,.24f,.27f), Ink);
                    Box(site, "Support", new Vector3(bx + end*.42f,.36f,-2.2f), new Vector3(.06f,.34f,.06f), Ink);
                    float sx = bx + end*.92f;
                    Box(site, "Jardinière", new Vector3(sx,.219f,-2.36f), new Vector3(.48f,.29f,.42f), Cream);
                    Round(site, "Feuillage", new Vector3(sx,.424f,-2.36f), new Vector3(.56f,.31f,.44f), Hue(0x318e61));
                    for (int j = -1; j <= 1; j++)
                        Round(site, "Fleurs", new Vector3(sx+j*.145f, .577f-j*j*.064f, -2.36f+j*.094f),
                            Vector3.one*.167f, j == 0 ? Gold : Hue(0xee4575));
                }
                Box(site, "Pilier", new Vector3(side*.86f,.77f,-1.34f), new Vector3(.14f,1.39f,.17f), Cream);
                Box(site, "Socle", new Vector3(side*.86f,.248f,-1.34f), new Vector3(.23f,.35f,.26f), Ink);
                Round(site, "Globe", new Vector3(side*.86f,1.79f,-1.34f), Vector3.one*.21f, Gold);
                float cx = side * 2.9f;
                var roof = side < 0 ? accent : officeBlue;
                Box(site, side < 0 ? "Guichet" : "Office", new Vector3(cx,.65f,-.89f), new Vector3(1.76f,1.15f,1.24f), Cream);
                Box(site, "Vitrine", new Vector3(cx,.86f,-1.52f), new Vector3(1.53f,.52f,.055f), Ink);
                Box(site, "Comptoir", new Vector3(cx,.586f,-1.605f), new Vector3(1.62f,.076f,.22f), roof);
                Box(site, "Toit", new Vector3(cx,1.285f,-.89f), new Vector3(1.97f,.15f,1.4f), roof);
                Box(site, "Chapeau", new Vector3(cx,1.416f,-.89f), new Vector3(1.69f,.12f,1.06f), roof);
                for (int j = -4; j <= 4; j++)
                    Box(site, "Marquise", new Vector3(cx+j*.196f,1.185f,-1.675f), new Vector3(.196f,.075f,.44f),
                        j%2==0 ? roof : Cream).localRotation = Quaternion.Euler(-19,0,0);
                if (side > 0)
                {
                    Box(site, "Support", new Vector3(cx,1.636f,-.89f), new Vector3(.093f,.32f,.11f), Gold);
                    OfficeSign(site, new Vector3(cx,1.88f,-.89f), 1, officeBlue);
                }
                else entrance = site.TransformPoint(new Vector3(cx,.98f,-.94f));
            }
            parking = site.TransformPoint(new Vector3(0,.12f,-4.12f));
            Box(site, "Portique", new Vector3(0,1.54f,-1.34f), new Vector3(2.16f,.31f,.36f), accent);
            for (int j = -2; j <= 2; j++)
                Box(site, "Fanion", new Vector3(j*.263f,1.324f,-1.53f), new Vector3(.15f,.15f,.032f),
                    j%2 == 0 ? Gold : Cream).localRotation = Quaternion.Euler(0,0,45);
        }

        void OfficeSign(Transform parent, Vector3 center, float size, Color color)
        {
            var sign = Pivot(parent, "Information", center);
            office = sign.position;
            sign.rotation = lens.transform.rotation;
            sign.localScale = Vector3.one * size;
            Round(sign, "Disque", Vector3.zero, new Vector3(.98f, .98f, .16f), color);
            Box(sign, "Point", new Vector3(0, .222f, -.088f), new Vector3(.115f, .132f, .036f), Cream);
            Box(sign, "i", new Vector3(0, -.076f, -.088f), new Vector3(.115f, .315f, .036f), Cream);
        }

        void MakeCafe(Transform site)
        {
            const float x = -4.7f, z = -1.13f;
            var terracotta = Hue(0xb0374a);
            cafe = site.TransformPoint(new Vector3(x, 1.13f, z));
            Box(site, "Café", new Vector3(x,.52f,z), new Vector3(1.24f,.89f,1.21f), terracotta);
            Box(site, "Baie", new Vector3(x,.728f,z-.61f), new Vector3(1.09f,.43f,.049f), Ink);
            Box(site, "Comptoir", new Vector3(x,.486f,z-.69f), new Vector3(1.24f,.081f,.25f), Cream);
            Box(site, "Auvent", new Vector3(x,1.02f,z), new Vector3(1.43f,.14f,1.59f), Gold);
            for (int j=-3;j<=3;j++)
                Box(site, "Lambrequin", new Vector3(x+j*.198f,.939f,z-.83f), new Vector3(.198f,.15f,.12f),
                    j%2 == 0 ? terracotta : Cream);
            Cup(site, new Vector3(x, 1.14f, z), 1, terracotta);
        }

        void Cup(Transform parent, Vector3 basePoint, float size, Color accent)
        {
            var cup = Pivot(parent, "Enseigne", basePoint);
            cup.localScale = Vector3.one * size;
            Box(cup, "Soucoupe", Vector3.zero, V(.91f, .044f, .91f), accent, PrimitiveType.Cylinder);
            Box(cup, "Tasse", V(0, .33f, 0), V(.72f, .28f, .72f), Cream, PrimitiveType.Cylinder);
            Box(cup, "Café chaud", V(0, .611f, 0), V(.56f, .007f, .56f), Hue(0x683523), PrimitiveType.Cylinder);
            Box(cup, "Anse", V(.51f, .35f, 0), V(.09f, .31f, .1f), Cream);
            foreach (float y in new[] { .22f, .48f })
                Box(cup, "Anse", V(.42f, y, 0), V(.23f, .096f, .10f), Cream);
        }

        // Low-poly scenery stays outside the camera bounds. Batch the flat-shaded
        // faces by pigment so a whole hillside costs a handful of renderers.
        sealed class Land
        {
            readonly Dictionary<Color,List<Vector3>> sections = new();
            readonly TransportPreview owner;
            readonly Transform root;
            internal Land(TransportPreview scene, Transform parent) { owner=scene; root=parent; }
            public void Finish()
            {
                foreach (var group in sections)
                {
                    var mesh = new Mesh { name = "Paysage" };
                    if (group.Value.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                    mesh.SetVertices(group.Value);
                    mesh.triangles = Enumerable.Range(0,group.Value.Count).ToArray();
                    mesh.RecalculateNormals();
                    owner.landscapeMeshes.Add(mesh);
                    var go = new GameObject("Décor");
                    go.transform.SetParent(root,false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterial = owner.MaterialFor(group.Key);
                }
            }
            public void Tri(Vector3 a,Vector3 b,Vector3 c,Color color)
            {
                if (!sections.TryGetValue(color,out var points)) sections[color] = points = new List<Vector3>();
                points.Add(a); points.Add(b); points.Add(c);
            }
            public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color)
            {
                Tri(a,b,c,color); Tri(a,c,d,color);
            }
            public void Cuboid(Vector3 p,Vector3 size,Color color,Quaternion rotation=default)
            {
                if (rotation.x==0 && rotation.y==0 && rotation.z==0) rotation=Quaternion.identity;
                var r=rotation*Vector3.right*(size.x*.5f);
                var u=rotation*Vector3.up*(size.y*.5f);
                var v=rotation*Vector3.forward*(size.z*.5f);
                Quad(p-r+u-v,p-r+u+v,p+r+u+v,p+r+u-v,color);
                Quad(p-r-u-v,p+r-u-v,p+r-u+v,p-r-u+v,color);
                Quad(p-r-u-v,p-r+u-v,p+r+u-v,p+r-u-v,color);
                Quad(p+r-u+v,p+r+u+v,p-r+u+v,p-r-u+v,color);
                Quad(p-r-u+v,p-r+u+v,p-r+u-v,p-r-u-v,color);
                Quad(p+r-u-v,p+r+u-v,p+r+u+v,p+r-u+v,color);
            }
            public void Beam(Vector3 a,Vector3 b,float w,float h,Color color)
            {
                var v=b-a;
                if(v.sqrMagnitude < .000001f) return;
                Cuboid((a+b)*.5f,new Vector3(w,h,v.magnitude),color,Quaternion.LookRotation(v, Mathf.Abs(v.normalized.y)>.99f ? Vector3.forward : Vector3.up));
            }
            // Base, two horizontal radii, height, ratio of the upper rim and optional summit offset.
            public void Rock(Vector3 p,float x,float z,float h,float top,Color color,int sides=8,float phase=0,float offset=0)
            {
                Vector3 Point(int i)
                {
                    float angle=phase+i*2*Mathf.PI/sides;
                    return new Vector3(x*Mathf.Sin(angle),0,z*Mathf.Cos(angle));
                }
                var cap=p+new Vector3(offset,h,0);
                for(int i=0;i<sides;i++)
                {
                    var a=Point(i); var b=Point(i+1);
                    Tri(p+a,p+b,cap+b*top,color);
                    if(top>0)
                    {
                        Tri(p+a,cap+b*top,cap+a*top,color);
                        Tri(cap,cap+a*top,cap+b*top,color);
                    }
                }
            }
            public void Pine(Vector3 p,float h,bool frost=false)
            {
                Rock(p,.063f*h,.063f*h,.43f*h,.75f,Hue(0x764331),5);
                Rock(p+Vector3.up*(.20f*h),.27f*h,.27f*h,.48f*h,.11f,Hue(0x135447),7);
                Rock(p+Vector3.up*(.39f*h),.235f*h,.235f*h,.46f*h,.09f,Hue(0x267d58),7,.3f);
                Rock(p+Vector3.up*(.58f*h),.17f*h,.17f*h,.42f*h,0,frost?Hue(0xd5e8f4):Hue(0x459351),7);
            }
            public void Roof(Vector3 p,float width,float depth,float rise,Color tile)
            {
                var v=Vector3.forward*depth*.5f;
                var x=Vector3.right*width*.5f;
                var e=p+Vector3.up*rise;
                Quad(p-x-v,p-x+v,e+v,e-v,tile);
                Quad(e-v,e+v,p+x+v,p+x-v,tile);
                Tri(p-x-v,e-v,p+x-v,Cream);
                Tri(p+x+v,e+v,p-x+v,Cream);
                Beam(e-v,e+v,.065f,.07f,tile);
                foreach(var edge in new[]{p-x,p+x})
                {
                    Beam(edge-v,e-v,.07f,.06f,Cream);
                    Beam(edge+v,e+v,.07f,.06f,Cream);
                    for(int i=1;i<=3;i++)
                    {
                        var stripe=Vector3.Lerp(edge,e,i*.25f);
                        Beam(stripe-v,stripe+v,.033f,.027f,tile);
                    }
                }
            }
            public void Cottage(Vector3 p,float size,Color tile,Color wall)
            {
                Cuboid(p+Vector3.up*(.37f*size),new Vector3(1.34f,.74f,1.08f)*size,wall);
                Cuboid(p+Vector3.up*(.11f*size),new Vector3(1.38f,.19f,1.10f)*size,Hue(0x9b6244));
                Roof(p+Vector3.up*(.74f*size),1.52f*size,1.25f*size,.44f*size,tile);
                Cuboid(p+new Vector3(.35f,1,.29f)*size,new Vector3(.18f,.61f,.22f)*size,wall);
                Cuboid(p+new Vector3(.35f,1.33f,.29f)*size,new Vector3(.23f,.08f,.27f)*size,tile);
                for(int i=-1;i<=1;i++)
                {
                    Cuboid(p+new Vector3(i*.43f,i==0?.28f:.43f,-.55f)*size,new Vector3(.24f,i==0?.56f:.29f,.04f)*size,Ink);
                    Cuboid(p+new Vector3(i*.43f,.43f,-.578f)*size,new Vector3(.025f,.28f,.02f)*size,Cream);
                }
            }
        }

        static Vector3 V(float x,float y,float z) => new Vector3(x,y,z);
        Transform Pivot(Transform parent,string name,Vector3 point)
        {
            var pivot=new GameObject(name).transform;
            pivot.SetParent(parent,false);
            pivot.localPosition=point;
            return pivot;
        }

        void ReleaseScenery()
        {
            animations.Clear();
            foreach (var mesh in landscapeMeshes) Destroy(mesh);
            landscapeMeshes.Clear();
        }
        void AnimateLandscape(float seconds)
        {
            foreach(var move in animations) move(seconds);
        }

        // People on the public promenade are moving towards the park. The
        // boarding queue itself remains entirely driven by the simulation.
        void Stroller(Transform parent,Vector3 start,Vector3 end,float phase,Color shirt,float size)
        {
            var body=Pivot(parent,"Promeneur",start);
            body.localScale=Vector3.one*size;
            var skin=phase>.42f?Hue(0x9e5436):Hue(0xe4ac74);
            var torso=Box(body,"Veste",V(0,.302f,0),V(.20f,.22f,.13f),shirt);
            Box(body,"Visage",V(0,.486f,0),V(.173f,.17f,.17f),skin);
            Box(body,"Cheveux",V(0,.565f,-.014f),V(.189f,.068f,.185f),Ink);
            if(phase>.35f) Box(body,"Casquette",V(0,.575f,.036f),V(.21f,.072f,.238f),shirt);
            Box(body,"Sac",V(0,.325f,-.094f),V(.16f,.16f,.072f),Gold);
            Transform Limb(float x,float hip)
            {
                var t=Pivot(body,"Articulation",V(x,hip,0));
                Box(t,"Membre",V(0,-.093f,0),V(.066f,.188f,.079f),hip>.3f?skin:Ink);
                return t;
            }
            var l=Limb(-.054f,.2f); var r=Limb(.054f,.2f);
            var a=Limb(-.127f,.402f); var b=Limb(.127f,.402f);
            animations.Add(seconds=>
            {
                float t=seconds*.68f+phase*(end-start).magnitude;
                float walk=Mathf.PingPong(t,(end-start).magnitude);
                body.localPosition=start+(end-start).normalized*walk;
                body.localRotation=Quaternion.LookRotation((end-start)*(Mathf.PingPong(t+.02f,(end-start).magnitude)>walk?1:-1));
                float swing=Mathf.Sin(t*10);
                torso.localPosition=V(0,.302f+.012f*Mathf.Abs(swing),0);
                l.localRotation=b.localRotation=Quaternion.Euler(27*swing,0,0);
                r.localRotation=a.localRotation=Quaternion.Euler(-27*swing,0,0);
            });
        }

        void Welcome(Transform parent,Color accent)
        {
            var d=new Land(this,parent);
            var teal=Hue(0x19566a); var stone=Hue(0xcab693); var vermilion=Hue(0xd03d29);
            var leaf=Hue(0x39874b);
            foreach (int side in new[]{-1,1})
            {
                float sign=side*5.09f;
                d.Cuboid(V(sign,.085f,-4.05f),V(.745f,.116f,1.76f),Cream);
                d.Cuboid(V(sign,.15f,-4.05f),V(.603f,.036f,1.58f),leaf);
                for(int i=-1;i<=1;i+=2)
                    d.Rock(V(sign,.16f,-4.05f+i*.54f),.25f,.235f,.37f,.55f,i==1?leaf:Hue(0x65ac43));
                for(int i=0;i<8;i++)
                    d.Cuboid(V(side*(.99f+i*.61f),.116f,-3.04f),V(.565f,.068f,.115f),i%2==0?Cream:stone);
                d.Cuboid(V(side*1.1f,.694f,-2.61f),V(.058f,1.22f,.06f),teal);
                d.Cuboid(V(side*1.1f,1.409f,-2.61f),V(.36f,.42f,.06f),Hue(0x2357ab));
                foreach(var part in new[]{V(-.065f,0,0),V(.058f,.066f,0)})
                    d.Cuboid(V(side*1.1f,1.409f,-2.655f)+part,V(.046f,part.x<0?.29f:.159f,.02f),Cream);
                for(int i=0;i<2;i++) d.Cuboid(V(side*1.1f,1.41f+i*.13f,-2.659f),V(.16f,.039f,.023f),Cream);
                var lamp=V(side*5.32f,.11f,-2.9f);
                d.Rock(lamp,.072f,.072f,1.78f,.68f,Ink);
                d.Cuboid(lamp+V(0,1.785f,0),V(.28f,.085f,.28f),Ink);
                d.Cuboid(lamp+V(0,1.97f,0),V(.232f,.31f,.232f),Gold);
                d.Rock(lamp+V(0,2.13f,0),.259f,.259f,.21f,.19f,teal,4,.7854f);
                var o=V(side*2.9f,0,-.89f);
                var r=side<0?accent:Hue(0x2053ae);
                d.Roof(o+Vector3.up*1.48f,1.95f,1.37f,.33f,r);
                d.Cuboid(o+V(0,1.4f,0),V(1.83f,.16f,1.25f),Cream);
                foreach(float u in new[]{-.79f,0,.79f})
                {
                    d.Cuboid(o+V(u,.83f,-.661f),V(.075f,.57f,.053f),Cream);
                    d.Cuboid(o+V(u,.36f,-.66f),V(.065f,.485f,.095f),r);
                }
                d.Cuboid(o+V(.344f,.76f,-.71f),V(.176f,.22f,.11f),r);
                d.Cuboid(o+V(.344f,.927f,-.71f),V(.15f,.14f,.12f),Hue(0xd99968));
                d.Cuboid(o+V(.344f,.99f,-.71f),V(.161f,.063f,.15f),Ink);
                // Recessed edge lights and directional arrows on the through road.
                var arrow=V(side*3.4f,.065f,-6.12f-side*.56f);
                d.Cuboid(arrow,V(.74f,.015f,.075f),Cream);
                foreach (float k in new[]{-1f,1f})
                    d.Beam(arrow+V(side*.36f,0,0),arrow+V(side*.085f,0,k*.135f),.085f,.017f,Cream);
                for(int j=0;j<4 && (session.Mode!="aeroport" || side>0);j++)
                {
                    var hedge=V(side*(5.99f+j*.52f),-.08f,-4.53f);
                    d.Rock(hedge,.35f,.34f,.44f,.67f,leaf);
                    d.Rock(hedge+V(-.06f,.4f,.015f),.11f,.12f,.165f,.82f,j%2==0?Gold:vermilion);
                }
                var shuttle=Pivot(parent,"Navette du quartier",Vector3.zero);
                Box(shuttle,"Caisse",V(0,.32f,0),V(1.86f,.36f,.74f),side<0?vermilion:accent);
                Box(shuttle,"Baies",V(0,.575f,0),V(1.5f,.241f,.7f),Ink);
                Box(shuttle,"Toit",V(0,.73f,0),V(1.38f,.094f,.722f),Cream);
                for(int k=-1;k<=1;k+=2)
                {
                    Box(shuttle,"Montant",V(k*.33f,.6f,0),V(.065f,.24f,.72f),Cream);
                    Box(shuttle,"Essieu",V(k*.58f,.21f,0),V(.28f,.285f,.777f),Ink);
                    Box(shuttle,"Feu",V(side*.935f,.36f,k*.24f),V(.05f,.09f,.156f),Gold);
                }
                animations.Add(t=>shuttle.localPosition=V(side*(Mathf.Repeat(t*2.1f+18.8f,29)-14.5f),0,-6.12f-side*.56f));
            }
            d.Finish();
            Stroller(parent,V(-.256f,.081f,-4.75f),V(-.256f,.081f,-.29f),.59f,vermilion,1.1f);
            Stroller(parent,V(.24f,.081f,-4.75f),V(.24f,.081f,-.29f),.26f,teal,.95f);
            Stroller(parent,V(-1.415f,.081f,-2.5f),V(-1.415f,.081f,-.15f),.46f,Gold,.86f);
        }

        void Archipelago(Vector3 origin,Vector3 heading)
        {
            var root=Pivot(surround,"Calanques",origin);
            root.rotation=Quaternion.LookRotation(heading);
            var d=new Land(this,root);
            Color shoal=Hue(0x36b8bf), sand=Hue(0xe4c492), rock=Hue(0xc7976d), grass=Hue(0x78a848);
            Color surf=Hue(0x91e1ce), clay=Hue(0xba4932);
            void Palm(Vector3 p,float h)
            {
                var top=p+V(h*.17f,h,0);
                d.Beam(p,top,.09f,.115f,Hue(0x974927));
                for(int i=0;i<8;i++)
                {
                    float a=2*Mathf.PI*i/8;
                    var edge=V(Mathf.Cos(a),0,Mathf.Sin(a));
                    var width=Across(edge)*(.108f*h);
                    var bend=top+(edge*.24f+Vector3.up*(i%2==0?.165f:.079f))*h;
                    var end=top+(edge*(i%2==0?.61f:.5f)-Vector3.up*.16f)*h;
                    Color c=i%2==0?Hue(0x247455):Hue(0x4f9a43);
                    d.Tri(top,bend-width,bend+width,c);
                    d.Tri(bend+width,bend-width,end,c);
                }
            }
            // Two deep headlands behind the split in the shipping lane.
            void Headland(float x,float z,float w,float dep,float h)
            {
                var p=V(x,0,z);
                d.Rock(p+V(0,-.18f,0),w+1.5f,dep+1.24f,.111f,1,shoal,11,.42f);
                d.Rock(p+V(0,-.15f,0),w+.78f,dep+.64f,.098f,1,surf,11,.42f);
                d.Rock(p+V(0,-.12f,0),w+.61f,dep+.45f,.34f,.93f,sand,11,.42f);
                d.Rock(p+V(0,.16f,0),w,dep,h,.75f,rock,11,.38f);
                d.Rock(p+V(0,h+.155f,0),w*.767f,dep*.766f,.2f,.94f,grass,11,.38f);
                for(int i=0;i<12;i++)
                {
                    var r=p+V(Mathf.Sin(i*.524f)*w*.941f,.12f,Mathf.Cos(i*.524f)*dep*.941f);
                    float crag=.37f+i%3*.29f+(i%5==1?.94f:0);
                    d.Rock(r,.62f,.67f,crag,.53f,i%2==0?rock:sand,6,i);
                    if(i%2==1) d.Rock(r+V(0,crag,0),.306f,.334f,.177f,.56f,grass,6,i);
                }
            }
            Headland(-8.14f,3.8f,3.96f,4.42f,2.1f);
            Headland(8.42f,1.01f,3.36f,3.33f,1.42f);
            Headland(8.97f,11.86f,4.13f,5.63f,3.4f);
            Headland(-7.74f,14.4f,3.95f,4.19f,3.8f);
            for (int i=0;i<4;i++)
            {
                var cottage=V(-9.45f+i%3*1.6f,2.45f,2.75f+i/3*2.22f);
                d.Cottage(cottage,.9f+(i%3)*.1f,i==0?Hue(0x267d9a):clay,Cream);
            }
            Palm(V(-5.84f,2.45f,3.91f),1.74f);
            Palm(V(-7.35f,2.45f,1.36f),2.02f);
            Palm(V(7.21f,1.77f,1.62f),1.68f);
            Palm(V(8.32f,1.77f,-.21f),2.26f);
            Palm(V(9.27f,1.77f,.42f),1.27f);
            for(int j=0;j<4;j++) d.Cottage(V(7.4f+j%2*1.85f,3.75f,10.45f+j/2*2.37f),1.16f,clay,Cream);
            var mill=V(-7.26f,2.45f,5.51f);
            d.Rock(mill,.87f,.87f,2.09f,.71f,Cream,10);
            d.Rock(mill+Vector3.up*2.09f,.85f,.85f,.86f,0,clay,10);
            var sails=Pivot(root,"Moulin côtier",mill+V(0,1.99f,-.89f));
            var blades=new Land(this,sails);
            for(int i=0;i<4;i++)
            {
                var rot=Quaternion.Euler(0,0,i*90);
                blades.Cuboid(rot*V(0,.88f,0),V(.059f,1.74f,.067f),Ink,rot);
                blades.Cuboid(rot*V(.14f,1.12f,0),V(.28f,1.01f,.041f),Cream,rot);
            }
            blades.Finish();
            animations.Add(t=>sails.localRotation=Quaternion.Euler(0,0,37+t*17));
            for(int i=0;i<22;i++)
            {
                var a=V(Mathf.Sin(3.43f*i)*(2.2f+i%3),-.049f,-4.3f+i*.88f);
                d.Cuboid(a,V(.21f+i%4*.11f,.011f,.069f),surf);
                d.Cuboid(a+V(.37f,0,.115f),V(.18f,.012f,.044f),surf);
            }
            // Navigation marks at the turning point, distinct from the rented vessel.
            for(int i=0;i<2;i++)
            {
                var mark=V((i==0?-1:1)*1.4f,.127f,0);
                d.Rock(mark,.155f,.155f,.44f,.56f,i==0?clay:Hue(0x138973));
                d.Rock(mark+V(0,.44f,0),.09f,.09f,.095f,.65f,Cream);
                var skiff=Pivot(root,"Voilier au mouillage",Vector3.zero);
                var boat=new Land(this,skiff);
                boat.Rock(V(0,-.12f,0),.31f,.68f,.24f,1.32f,Ink);
                boat.Rock(V(0,.119f,0),.419f,.91f,.059f,.85f,Cream);
                boat.Cuboid(V(0,1,0),V(.041f,1.93f,.042f),Ink);
                var foot=V(0,.48f,0);
                foreach(int dir in new[]{-1,1})
                {
                    var peak=V(0,1.9f,0);
                    var corner=V(.565f*dir,.54f,-.24f*dir);
                    var pigment=dir==1?Cream:clay;
                    boat.Tri(foot,peak,corner,pigment);
                    boat.Tri(foot,corner,peak,pigment);
                }
                boat.Finish();
                int index=i;
                animations.Add(t=>{
                    skiff.localPosition=V(index==0?-4.46f:5.97f,Mathf.Sin(2*t+index)*.032f,index==0?-2.41f:5.82f);
                    skiff.localRotation=Quaternion.Euler(3*Mathf.Cos(2*t),index==0?-18:28,6*Mathf.Sin(1.7f*t+index));
                });
            }
            Vector3 quay=((Ground("ponton-1")+Ground("ponton-2"))*.5f-origin);
            float pierZ=Vector3.Dot(quay,heading);
            for(int i=0;i<2;i++)
            {
                var p=V((i==0?1:-1)*5.21f,.113f,pierZ-2.53f);
                Palm(p,2.03f);
                d.Rock(p,.57f,.44f,.22f,.86f,clay);
            }
            for(int i=0;i<7;i++)
                d.Cuboid(V(-5.67f+i*1.85f,.27f,pierZ-1.865f),V(.12f,.33f,.13f),Ink);
            d.Finish();
            Stroller(root,V(-1.59f,.175f,pierZ-3.94f),V(3.52f,.175f,pierZ-3.94f),.39f,clay,1.19f);
        }

        void AlpineValley()
        {
            var land = new Land(this,surround);
            var grass=Hue(0x84b260); var cliff=Hue(0x82716a); var snow=Hue(0xdce7f0);
            var oxblood=Hue(0xb33526); var beam=Hue(0x69372b); var ice=Hue(0x36a5b3);
            var west=Ground("voie-ouest-1"); var east=Ground("voie-est-1");
            var center=(west+east)*.5f;
            float radius=Mathf.Max(.93f,Mathf.Abs(east.z-west.z)*.204f);
            var river=V(center.x,-1.685f,center.z);
            land.Cuboid(river,V(82,.19f,radius*2+.88f),ice);
            for (int i=0;i<34;i++)
            {
                float offset=Mathf.Sin(i*.93f)*radius*.84f;
                land.Cuboid(river+V((i-17)*.72f,.113f,offset),V(.21f+i%4*.11f,.017f,.061f),Hue(0x8ed7cd));
            }
            foreach(int side in new[]{-1,1})
            {
                var bank=center+V(0,0,side*radius);
                land.Cuboid(bank+V(0,-1.11f,side*20),V(85,1.96f,40),cliff);
                land.Cuboid(bank+V(0,-.196f,side*20),V(85,.232f,40),grass);
                for(int i=0;i<28;i++)
                {
                    float x=(i-14)*1.16f;
                    var p=bank+V(x,-1.66f,side*(.21f+Mathf.Sin(x)*.24f));
                    land.Rock(p,.83f,.94f,1.57f,.65f,i%3==0?Hue(0x9b8a73):cliff,7,i*.83f);
                    if (i%2==0) land.Rock(p+V(.17f,0,-side*1.01f),.42f,.34f,.52f,.61f,cliff,6,i);
                }
            }
            var rnd=new System.Random(763);
            float N() => (float)rnd.NextDouble();
            // The alpine shoulders stay clear of both future tracks and both station throats.
            for(int i=0;i<19;i++)
            {
                float t=i/18f;
                var mid=Vector3.Lerp(Ground("gare-ouest-1"),Ground("gare-est-1"),t);
                if(Mathf.Abs(mid.z-center.z)<radius+1.01f) continue;
                foreach(int side in new[]{-1,1})
                {
                    for(int j=0;j<3;j++)
                    {
                        var p=mid+V(side*(4.2f+j*1.53f+N()*.42f)+1.2f,-.08f,N()*.7f);
                        if((p-Ground("gare-ouest-1")).sqrMagnitude<12||(p-Ground("gare-est-1")).sqrMagnitude<12) continue;
                        var town=p-Ground("gare-est-1");
                        if(town.x > -7.15f && town.x < -3.76f && town.z > -2.96f)continue;
                        land.Pine(p,1.17f+N()*1.34f);
                    }
                }
            }
            for(int side=-1;side<=1;side+=2)
            for(int i=0;i<5;i++)
            {
                var p=center+V(side*(7.95f+i*.88f)+.6f,-.13f,side<0?4.7f+i*2.7f:-3.3f-i*2.55f);
                float r=2.52f+i%2*.82f; float h=3.24f+N()*2.13f;
                land.Rock(p,r,r*1.1f,h*.72f,.435f,cliff,8,.35f);
                land.Rock(p+V(0,h*.72f,0),r*.434f,r*.476f,h*.35f,.076f,snow,8,.35f,-.24f);
                for(int j=-1;j<=1;j++)
                    land.Pine(p+V(-side*(r-.05f),-.08f,j*1.41f),1.75f+N(),true);
            }
            for(int i=0;i<10;i++)
            {
                var p=Ground("gare-est-1")+V(-8.1f+i*1.58f,-.08f,4.2f+N());
                land.Pine(p,2+N()*1.94f,true);
                land.Rock(p+V(0,-.11f,2.4f),2,2,2.2f+N(),.12f,cliff,7,i);
            }
            for(int i=0;i<3;i++)
                land.Cottage(Ground("gare-est-1")+V(-5.84f+i*.28f,-.08f,1.73f-i*1.82f),1.08f,oxblood,Cream);

            // An articulated timber and steel viaduct for the active line and the upgrade.
            foreach (int i in new[]{1,2})
            {
                var low=Ground("voie-ouest-"+i); var high=Ground("voie-est-"+i);
                var along=(high-low).normalized;
                float length=radius/Mathf.Max(.45f,Mathf.Abs(along.z))+.57f;
                var mid=(low+high)*.5f;
                var support=Pivot(i==1?surround:extension,"Viaduc",mid);
                support.rotation=Quaternion.LookRotation(along);
                var truss=new Land(this,support);
                truss.Cuboid(V(0,-.18f,0),V(1.47f,.23f,length*2),beam);
                truss.Cuboid(V(0,-.84f,0),V(1.12f,1.38f,.46f),cliff);
                truss.Cuboid(V(0,-1.55f,0),V(1.38f,.26f,.71f),Ink);
                foreach(int side in new[]{-1,1})
                {
                    var q=V(side*.69f,0,0);
                    truss.Cuboid(q+V(0,.37f,0),V(.08f,.095f,length*2),oxblood);
                    truss.Cuboid(q+V(0,-.092f,0),V(.09f,.17f,length*2),oxblood);
                    for(int j=-4;j<=4;j++)
                    {
                        var at=q+V(0,0,j*.25f*length);
                        truss.Cuboid(at+V(0,.154f,0),V(.076f,.499f,.08f),oxblood);
                        if(j<4) truss.Beam(at,at+V(0,.36f,.25f*length),.055f,.054f,oxblood);
                    }
                    truss.Beam(q+V(0,-.93f,0),q+V(0,-.14f,length),.135f,.14f,beam);
                    truss.Beam(q+V(0,-.93f,0),q+V(0,-.14f,-length),.135f,.14f,beam);
                }
                truss.Finish();
            }
            foreach (float t in new[]{.146f,.84f})
            {
                var p=Vector3.Lerp(west,east,t)+V(-1.16f,-.08f,0);
                land.Cuboid(p+V(0,.85f,0),V(.104f,1.75f,.125f),Ink);
                land.Cuboid(p+V(0,1.88f,0),V(.352f,.723f,.275f),Ink);
                land.Rock(p+V(0,2.22f,0),.28f,.23f,.16f,.2f,oxblood);
                foreach(int k in new[]{-1,1})
                    land.Cuboid(p+V(0,1.87f+k*.14f,-.162f),V(.17f,.17f,.05f),k==-1?Mint:oxblood);
            }
            foreach(var end in new[]{"ouest","est"})
            {
                var stop=Ground("gare-"+end+"-1");
                var heading=StationHeading("gare-"+end+"-1");
                var lateral=Across(heading)*(end=="ouest"?-1:1);
                var q=stop+lateral;
                Stroller(surround,q+V(0,.14f,0)-heading,q+V(0,.14f,0)+heading*.85f,.71f,oxblood,1.06f);
                var b=stop-2.2f*Across(Ground("gare-est-1")-Ground("gare-ouest-1"));
                var h=end=="ouest"?1.16f:.9f;
                land.Roof(b+V(0,h+.25f,0),1.92f,1.82f,.42f,oxblood);
                land.Cuboid(b+V(-.53f,h+.46f,.43f),V(.229f,.56f,.211f),Cream);
                land.Cuboid(b+V(-.53f,h+.74f,.43f),V(.278f,.074f,.252f),beam);
                for(int j=-1;j<=1;j+=2)
                  land.Cuboid(b+V(j*.744f,h/2,-.796f),V(.081f,h,.085f),beam);
            }
            land.Finish();
        }

        void AirportCampus(Vector3 threshold,Vector3 heading,Vector3 tower)
        {
            var root=Pivot(surround,"Plateau des vents",threshold);
            root.rotation=Quaternion.LookRotation(heading);
            var d=new Land(this,root);
            Color earth=Hue(0xb69659), straw=Hue(0xe4b459), moss=Hue(0x71a44a), blue=Hue(0x237794);
            Color red=Hue(0xdd4a30);
            var apron=root.InverseTransformPoint(Ground("poste-2"));
            for(int i=0;i<18;i++)
            {
                var p=V(-5.45f-i%3*.96f,-.08f,i*1.72f-.21f);
                d.Pine(p,1.67f+i%4*.41f);
                d.Pine(p+V(-1.6f,0,.62f),2.31f+i%3*.43f);
                if(i%3==1)d.Rock(p+V(-3.2f,-.07f,.88f),3.49f,3.62f,2.4f+i%4*.34f,.31f,moss);
            }
            for(int i=0;i<9;i++)
            {
                var basePoint=V(-4.83f+i*.86f,-.08f,23.1f+i%3*.6f);
                d.Pine(basePoint,1.58f+i%3*.48f);
                if(i%2==0)d.Rock(basePoint+V(0,-.08f,2.52f),2.66f,2.9f,2.52f+i%3*.45f,.34f,moss);
            }
            // Alternating crop colours, furrows and boundary hedges beyond the taxi area.
            for(int i=0;i<4;i++)
            for(int j=0;j<3;j++)
            {
                var field=V(4.44f+i*4.3f,-.076f,apron.z+4.32f+j*3.47f);
                var color=(i+j)%3==0?moss:(i+j)%3==1?earth:straw;
                d.Cuboid(field,V(4.2f,.023f,3.35f),color);
                for(int f=-3;f<=3;f++)
                    d.Cuboid(field+V(0,.019f,f*.425f),V(4.01f,.018f,.14f),color==straw?earth:color==moss?Hue(0x679852):straw);
                for(int f=-1;f<=1;f++)
                    d.Pine(field+V(-2.01f,.018f,f*1.14f),.94f+(i+j)%3*.23f);
            }
            for(int i=0;i<14;i++)
            {
                var hill=V(3.69f+i*1.22f,-.08f,apron.z+10.4f+Mathf.Sin(i));
                d.Rock(hill,2.77f,2.9f,2.19f+Mathf.Cos(i*2),.34f,moss);
                d.Pine(hill+V(0,0,-2.62f),1.78f+i%3*.34f);
            }
            // Spinning, three-blade wind farms stay outside the runway envelope.
            for(int i=0;i<2;i++)
            {
                var basePoint=V(6.43f+4.18f*i,-.058f,apron.z+4.36f+i*1.27f);
                var top=basePoint+Vector3.up*(3.74f-i*.57f);
                d.Rock(basePoint,.16f,.16f,top.y+.066f,.48f,Cream,8);
                d.Cuboid(top,V(.38f,.34f,.65f),Cream);
                var fan=Pivot(root,"Rotor",top+V(0,0,-.389f));
                var blades=new Land(this,fan);
                for(int k=0;k<3;k++)
                {
                    var q=Quaternion.Euler(0,0,120*k);
                    blades.Cuboid(q*V(0,.84f,0),V(.116f,1.67f,.08f),Cream,q);
                    blades.Cuboid(q*V(0,1.76f,0),V(.113f,.19f,.085f),red,q);
                }
                blades.Cuboid(Vector3.zero,V(.26f,.26f,.21f),red);
                blades.Finish();
                float phase=17+44*i;
                animations.Add(t=>fan.localRotation=Quaternion.Euler(0,0,phase+42*t));
            }
            var control=root.InverseTransformPoint(tower);
            var gate=root.InverseTransformPoint(Ground("poste-1"));
            d.Cuboid(gate+V(1.38f,-.043f,1.31f),V(1.7f,.053f,3.87f),Pavement);
            d.Cuboid(gate+V(1.52f,.008f,1.31f),V(.059f,.031f,3.75f),Cream);
            var tug=Pivot(root,"Bagages",Vector3.zero);
            Box(tug,"Tracteur",V(0,.218f,0),V(.468f,.356f,.746f),Gold);
            Box(tug,"Conducteur",V(0,.497f,.13f),V(.293f,.267f,.365f),Ink);
            Box(tug,"Bagages",V(0,.228f,.75f),V(.45f,.34f,.50f),red);
            animations.Add(t=>tug.localPosition=gate+V(1.82f,0,Mathf.PingPong(.91f*t+.3f,2.1f)));
            // Weather station on the median. No mast reaches either taxiway.
            var antenna=gate+V(-1.89f,-.08f,3.53f);
            d.Rock(antenna,1.03f,1.03f,.173f,.94f,Pavement,12);
            d.Rock(antenna+V(0,.15f,0),.74f,.74f,.51f,.86f,blue,12);
            d.Rock(antenna+V(0,.66f,0),.682f,.682f,.502f,.89f,Cream,12);
            d.Rock(antenna+V(0,1.162f,0),.609f,.609f,.367f,.71f,Cream,12);
            d.Rock(antenna+V(0,1.529f,0),.432f,.432f,.188f,.14f,Cream,12);
            d.Rock(antenna+V(0,1.7f,0),.057f,.057f,.229f,.89f,red,6);
            for(int side=-1;side<=1;side+=2)
            {
                d.Cuboid(control+V(.843f*side,.78f,0),V(.097f,.72f,4.41f),blue);
                for(int i=-4;i<=4;i++) d.Cuboid(control+V(side*.938f,.78f,i*.51f),V(.15f,.795f,.091f),Cream);
                d.Cuboid(control+V(.39f*side,2.01f,0),V(.065f,.95f,.081f),Gold);
                d.Cuboid(control+V(.566f*side,2.81f,0),V(.047f,.322f,.919f),blue);
            }
            d.Cuboid(control+V(0,2.81f,-.591f),V(.947f,.317f,.041f),blue);
            d.Rock(control+V(0,3.125f,0),.062f,.062f,.77f,.78f,Ink);
            var radar=Pivot(root,"Radar",control+V(0,3.963f,0));
            Box(radar,"Antenne",Vector3.zero,V(1.18f,.31f,.157f),Cream);
            Box(radar,"Balise",V(.51f,.186f,0),V(.158f,.1f,.143f),red);
            animations.Add(t=>radar.localRotation=Quaternion.Euler(0,t*65+33,0));
            var hangar=control+V(3.42f,-.08f,1.23f);
            d.Cuboid(hangar+V(0,.805f,0),V(3.95f,1.61f,3.24f),Pavement);
            d.Roof(hangar+V(0,1.61f,0),4.09f,3.39f,.49f,blue);
            d.Cuboid(hangar+V(0,.641f,-1.635f),V(3.31f,1.22f,.093f),Ink);
            d.Cuboid(hangar+V(0,1.39f,-1.69f),V(4.03f,.177f,.11f),Gold);
            for(int i=0;i<4;i++)
                d.Cuboid(hangar+V(-1.5f+.211f*i,.613f,-1.717f),V(.17f,1.22f,.068f),blue);
            d.Cuboid(hangar+V(0,.015f,-3.16f),V(4.02f,.03f,3.06f),Pavement);
            d.Cuboid(hangar+V(-.62f,.34f,-2.43f),V(.787f,.65f,1.21f),red);
            d.Cuboid(hangar+V(-.62f,.513f,-3.056f),V(.684f,.214f,.069f),Ink);
            d.Cuboid(hangar+V(-.62f,.71f,-2.764f),V(.53f,.109f,.23f),Gold);
            var beacon=V(2.93f,-.08f,5.62f);
            d.Rock(beacon,.059f,.059f,2.42f,.8f,Ink);
            for(int i=0;i<5;i++)
                d.Cuboid(beacon+V(.119f+i*.21f,2.41f-i*.044f,0),V(.219f,.36f-i*.041f,.32f-i*.036f),i%2==0?red:Cream,Quaternion.Euler(0,0,-12));
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<4;i++)
                {
                    float x=side*(.29f+i*.314f);
                    d.Cuboid(V(x,-.004f,-.633f),V(.162f,.01f,1.143f),Cream);
                    d.Cuboid(V(x,-.004f,20.034f),V(.162f,.01f,1.143f),Cream);
                }
                d.Cuboid(V(side*.85f,-.004f,2.674f),V(.4f,.01f,1.69f),Cream);
                for(int i=0;i<25;i++)
                {
                    var p=V(side*1.99f,-.08f,i*.866f-1.144f);
                    if (side==1 && i>10 && i<17) continue;
                    d.Cuboid(p+V(0,.102f,0),V(.147f,.22f,.17f),i%3==0?red:Gold);
                }
            }
            // Narrow reinforced grass service strip on the airside, fenced at both ends.
            var lane=V(5.58f,-.062f,4.78f);
            d.Cuboid(lane,V(5.32f,.022f,2.39f),Hue(0x7ca759));
            for(int i=0;i<10;i++)
                d.Cuboid(lane+V(-2.46f+.535f*i,.019f,0),V(.24f,.025f,2.38f),moss);
            d.Finish();
            Stroller(root,control+V(.34f,.062f,-2.59f),control+V(.34f,.062f,-6.49f),.47f,red,1.25f);
        }

        void Tree(Transform parent, Vector3 at, float height)
        {
            Box(parent, "Tronc", at + Vector3.up*(.3f*height), new Vector3(.14f,.6f*height,.14f), Hue(0x86623b));
            Round(parent, "Arbre", at+Vector3.up*(.7f*height), new Vector3(.68f,.78f,.69f)*height, Hue(0x29835a));
            Round(parent, "Cime", at+new Vector3(.11f,.99f,0)*height, new Vector3(.53f,.57f,.51f)*height, Hue(0x77ba45));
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

        Transform Round(Transform parent, string label, Vector3 center, Vector3 size, Color color) =>
            Box(parent, label, center, size, color, PrimitiveType.Sphere);

        Transform Box(Transform parent, string label, Vector3 center, Vector3 size, Color color, PrimitiveType shape = PrimitiveType.Cube)
        {
            var item = GameObject.CreatePrimitive(shape);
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
            if (park != null) { UpdatePark(); return; }
            if (session == null) return;
            if (Screen.width != viewWidth || Screen.height != viewHeight) FrameScene();
            if (proving) return;
            AnimateLandscape((session.Tick / (float)TransportPrototype.TicksPerSecond) + simulationRemainder);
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
            if (proving || session.Tick <= 1) AnimateLandscape(session.Tick / (float)TransportPrototype.TicksPerSecond);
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
            RemoveRetired();
            for (int i = 0; i < waitingVisitors.Count; i++)
                waitingVisitors[i].gameObject.SetActive(i < session.Waiting);
            extension.gameObject.SetActive(session.Has(TransportUpgrade.Capacity));
            cafeDial.style.display = session.CafeQueue > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (session.CafeQueue > 0)
            {
                var location = Project(cafe);
                cafeDial.style.left = location.x - ServiceDial.Diameter * .59f;
                cafeDial.style.top = location.y - ServiceDial.Diameter * 1.75f;
                cafeDial.Set(session.CafeProgress);
            }
            RefreshInterface();
        }

        void RemoveRetired()
        {
            retired.Clear();
            foreach (var pair in models)
            {
                if (visible.Contains(pair.Key)) continue;
                pair.Value.gameObject.SetActive(false);
                Destroy(pair.Value.gameObject);
                retired.Add(pair.Key);
            }
            foreach (int id in retired) models.Remove(id);
        }

        bool Buy(TransportUpgrade upgrade)
        {
            if (park != null) return (upgrade == TransportUpgrade.Capacity || upgrade == TransportUpgrade.Cadence) && BuyPark(upgrade);
            if (!session.Buy(upgrade)) return false;
            UpdateView();
            return true;
        }

        Vector2 Project(Vector3 point)
        {
            Vector3 pixel = lens.WorldToScreenPoint(point);
            return RuntimePanelUtils.ScreenToPanel(map.panel, new Vector2(pixel.x, Screen.height - pixel.y));
        }

        string Activity => session.Mode switch { "marina" => "Capitainerie", "ferroviaire" => "Gares", _ => "Aérogare" };
        string OfficeName => park != null ? "Office du parc" : session.Mode switch { "marina" => "Office du port", "ferroviaire" => "Bureau des gares", _ => "Information voyageurs" };

        // A map tap opens a directory. Only a separate, stationary press on an
        // affordable action can spend coins, on the very same simulation.
        string Pick(Vector2 position)
        {
            string selected = null;
            float best = float.MaxValue;
            float scale = Vector2.Distance(Project(Vector3.zero), Project(lens.transform.right));
            void Consider(Vector3 at, string label, float width, float height)
            {
                Vector2 delta = Project(at) - position;
                float x = Mathf.Max(23, scale * width), y = Mathf.Max(23, scale * height);
                if (Mathf.Abs(delta.x) > x || Mathf.Abs(delta.y) > y || delta.sqrMagnitude >= best) return;
                selected = label;
                best = delta.sqrMagnitude;
            }
            if (park != null)
            {
                if (!hasOffice) return null;
                Consider(office, OfficeName, 1.7f, 1.25f);
                Consider(office - Vector3.up * 2.1f, OfficeName, 1.8f, 1.85f);
                return selected;
            }
            Consider(office, OfficeName, 1.15f, .66f);
            Consider(office - Vector3.up * 1.24f, OfficeName, 1.12f, .93f);
            Consider(cafe, session.CafeName, .83f, 1.28f);
            Consider(entrance, "Guichet", 1.16f, 1.16f);
            Consider((entrance + office) * .5f, "Entrée", .96f, 1.04f);
            Consider(parking, "Parking", 5.3f, 1.12f);
            foreach (var building in serviceBuildings)
                Consider(building, Activity, 1.47f, session.Mode == "aeroport" ? 2.26f : 1.1f);
            if (session.Mode == "marina") Consider(Ground("ponton-1"), Activity, 1.5f, 1.67f);
            if (session.Mode == "aeroport") Consider(Ground("poste-1"), Activity, 1.46f, 1.46f);
            foreach (var vehicle in models.Values) Consider(vehicle.position, Activity, 1, 1.25f);
            return selected;
        }

        bool OpenDirectory(Vector2 position)
        {
            string label = Pick(position);
            if (label == null) { CloseDirectory(); return false; }
            ShowDirectory(label);
            return true;
        }

        void CloseDirectory() => directory.style.display = DisplayStyle.None;

        void ShowDirectory(string heading)
        {
            directoryTitle.text = heading;
            directory.style.display = DisplayStyle.Flex;
        }

        void MakeMap(VisualElement root)
        {
            map = new VisualElement();
            map.style.position = Position.Absolute;
            map.style.top = map.style.right = map.style.bottom = map.style.left = 0;
            root.Add(map);
            if (park == null)
            {
                cafeDial = new ServiceDial();
                map.Add(cafeDial);
            }
            map.RegisterCallback<PointerDownEvent>(e =>
            {
                if (proving) return;
                if (pointer >= 0 || !e.isPrimary || e.button != 0) { moved = true; return; }
                pointer = e.pointerId;
                press = e.position;
                moved = false;
                map.CapturePointer(pointer);
            });
            map.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId == pointer && Vector2.Distance(press, e.position) > 7) moved = true;
            });
            map.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.pointerId != pointer) return;
                map.ReleasePointer(pointer);
                pointer = -1;
                if (!moved && Vector2.Distance(press, e.position) <= 7) OpenDirectory(e.position);
            });
            map.RegisterCallback<PointerCaptureOutEvent>(e => { if (pointer == e.pointerId) pointer = -1; });
            map.RegisterCallback<PointerCancelEvent>(e => { if (pointer == e.pointerId) pointer = -1; });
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
            MakeMap(root);
            var top = Overlay(root, true);
            top.style.flexDirection = FlexDirection.Row;
            top.style.justifyContent = Justify.SpaceBetween;
            top.style.alignItems = Align.Center;
            title = Text("", 21, Ink, true);
            MakeOfficeButton(top);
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
            bottom.pickingMode = PickingMode.Position;
            bottom.style.backgroundColor = Cream;
            Curve(bottom, 20);
            Inset(bottom, 13, 11);
            MakeDirectory(bottom);
            var stats = Row(bottom);
            stats.style.justifyContent = Justify.SpaceBetween;
            waiting = Text("", 15, Ink, true);
            completed = Text("", 15, Ink, true);
            stats.Add(waiting);
            stats.Add(completed);
            var actions = Row(bottom);
            actions.style.marginTop = 8;
            buyCapacity = Action(actions, TransportUpgrade.Capacity, out capacityLabel, out capacityEffect, out capacityPrice);
            buyCapacity.style.marginRight = 8;
            buyCadence = Action(actions, TransportUpgrade.Cadence, out cadenceLabel, out cadenceEffect, out cadencePrice);
            var switcher = Row(bottom);
            switcher.style.marginTop = 7;
            if (park != null)
            {
                ParkControls(switcher);
                parkHeader = top;
                parkStats = stats;
                map.RegisterCallback<GeometryChangedEvent>(_ => FrameScene());
                top.RegisterCallback<GeometryChangedEvent>(_ => FrameScene());
                bottom.RegisterCallback<GeometryChangedEvent>(_ => FrameScene());
                return;
            }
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

        void MakeOfficeButton(VisualElement top)
        {
            var book = new Button(() => { if (!proving) ShowDirectory(OfficeName); });
            SetupButton(book, 46);
            book.style.flexGrow = 0;
            book.style.flexBasis = StyleKeyword.Auto;
            book.style.flexDirection = FlexDirection.Row;
            book.style.alignItems = Align.Center;
            book.style.backgroundColor = Cream;
            Inset(book, 14, 4);
            Curve(book, 17);
            book.Add(new HudIcon(HudSymbol.Office, 27));
            title.style.marginLeft = 6;
            book.Add(title);
            top.Add(book);
        }

        void MakeDirectory(VisualElement bottom)
        {
            directory = new VisualElement();
            directory.style.backgroundColor = Hue(0x235edb);
            directory.style.marginBottom = 9;
            Inset(directory, 14, 11);
            Curve(directory, 16);
            bottom.Add(directory);
            var head = Row(directory);
            head.style.alignItems = Align.Center;
            directoryTitle = Text("", 21, Cream, true);
            directoryTitle.style.flexGrow = 1;
            head.Add(directoryTitle);
            var close = new Button(CloseDirectory);
            SetupButton(close,44);
            close.style.flexGrow = 0;
            close.style.flexBasis = 44;
            close.style.backgroundColor = Cream;
            close.Add(new HudIcon(HudSymbol.Close, 26));
            Curve(close,22);
            head.Add(close);
            CloseDirectory();
            if (park != null) { ParkDirectory(); return; }
            serviceSummary = Text("", 17, Cream, true);
            serviceRate = Text("", 16, Cream, false);
            directory.Add(serviceSummary);
            directory.Add(serviceRate);
            var cafeRow = Row(directory);
            cafeRow.style.marginTop = 8;
            cafeRow.style.alignItems = Align.Center;
            cafeReceipts = Text("", 16, Cream, true);
            cafeReceipts.style.width = 143;
            cafeRow.Add(cafeReceipts);
            buyCafe = Action(cafeRow, TransportUpgrade.Cafe, out cafeLabel, out cafeEffect, out cafePrice);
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

        Button Action(VisualElement row, TransportUpgrade upgrade, out Label name, out Label effect, out Label price)
        {
            Vector2 start = default;
            bool cancelled = false;
            // UI Toolkit fades both disabled buttons and their labels. Guard the
            // press and the release in code so the quoted price stays legible.
            bool Available() => park != null ? CanPay(Offer(upgrade)) : session.CanBuy(upgrade);
            var button = new Button(() => { if (!proving && !cancelled && pointer < 0 && Available()) Buy(upgrade); });
            button.RegisterCallback<PointerDownEvent>(e =>
            {
                start = e.position;
                cancelled = e.button != 0 || !e.isPrimary || pointer >= 0 || !Available();
            }, TrickleDown.TrickleDown);
            button.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pressedButtons != 0 && Vector2.Distance(start,e.position) > 7) cancelled = true;
            }, TrickleDown.TrickleDown);
            button.RegisterCallback<PointerCancelEvent>(_ => cancelled = true, TrickleDown.TrickleDown);
            button.RegisterCallback<WheelEvent>(_ => cancelled = true, TrickleDown.TrickleDown);
            SetupButton(button, park == null ? 72 : 62);
            Inset(button, 6, 6);
            name = Text("", 15, Cream, true);
            effect = Text("", 14, Cream, false);
            price = Text("", 14, Cream, true);
            name.style.whiteSpace = WhiteSpace.Normal;
            name.style.unityTextAlign = effect.style.unityTextAlign = price.style.unityTextAlign = TextAnchor.MiddleCenter;
            button.Add(name);
            if (park == null) button.Add(effect);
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
            int count = session.Has(TransportUpgrade.Capacity) ? 2 : 1;
            bool fast = session.Has(TransportUpgrade.Cadence);
            (serviceSummary.text, serviceRate.text, capacityEffect.text, cadenceEffect.text) = session.Mode switch
            {
                "marina" => ("Location · 10 pièces au retour", $"Capitainerie · Entretien { (fast ? 2 : 7) } s",
                    count == 1 ? "1 → 2 bateaux" : "2 bateaux", fast ? "2 s" : "7 → 2 s"),
                "ferroviaire" => ("Gares ouest et est · 3 pièces par passager", $"Quais · { (fast ? 6 : 4) } places par rame",
                    count == 1 ? "1 → 2 voies" : "2 voies", fast ? "2 s · 6 places" : "6 → 2 s · 4 → 6 places"),
                _ => ("Aérogare · 12 pièces par vol", $"Préparation au sol · { (fast ? 4 : 10) } s",
                    count == 1 ? "1 → 2 portes" : "2 portes", fast ? "4 s" : "10 → 4 s")
            };
            UpgradeButton(buyCapacity, capacityLabel, capacityPrice, TransportUpgrade.Capacity);
            UpgradeButton(buyCadence, cadenceLabel, cadencePrice, TransportUpgrade.Cadence);
            UpgradeButton(buyCafe, cafeLabel, cafePrice, TransportUpgrade.Cafe);
            if (directoryTitle.text == session.CafeName) cafeLabel.text = "Tarif";
            cafeEffect.text = session.Has(TransportUpgrade.Cafe) ? "2 pièces par groupe" : "1 → 2 pièces par groupe";
            cafeEffect.style.color = cafeLabel.style.color;
            cafeReceipts.text = $"Café · {session.CafeRevenue} pièce{(session.CafeRevenue > 1 ? "s" : "")}\n{session.CafeSales} vente{(session.CafeSales > 1 ? "s" : "")}";
            capacityEffect.style.color = capacityLabel.style.color;
            cadenceEffect.style.color = cadenceLabel.style.color;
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
            button.focusable = available;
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
        class Branch
        {
            public int tick, completed, waiting, firstCompletionTick, purchaseTick, waitingTicks;
            public long coins;
            public bool purchased;
        }

        [Serializable]
        sealed class TransportBranch : Branch
        {
            public int transportRevenue, cafeRevenue, cafeSales;
        }

        [Serializable]
        class Summary
        {
            public int schema = 1;
            public string mechanic;
            public bool passed;
            public int movementTick;
            public string[] errors, captures;
            public Result[] checks;
        }

        [Serializable]
        sealed class Proof : Summary
        {
            public int openingTick, openingWaiting, openingMoving, openingCoins;
            public float rightPerRise;
            public TransportBranch baseline, capacity, cadence, cafe;
        }

        TransportBranch PlayMinute(string mode, int decision, TransportUpgrade? purchase)
        {
            session = TransportPrototype.OpenForVisitors(mode);
            int start = session.Tick;
            var result = new TransportBranch();
            while (session.Tick - start < Minute)
            {
                if (purchase.HasValue && session.Tick - start == decision)
                {
                    result.purchased = Buy(purchase.Value);
                    result.purchaseTick = session.Tick - start;
                }
                session.Step();
                foreach (var pose in session.Poses)
                    if (!anchors.ContainsKey(pose.From) || !anchors.ContainsKey(pose.To))
                        throw new InvalidOperationException($"Repère manquant · {pose.From} → {pose.To}");
                result.waitingTicks += session.Waiting;
                if (result.firstCompletionTick == 0 && session.Completed > 0) result.firstCompletionTick = session.Tick - start;
            }
            result.tick = session.Tick - start;
            result.completed = session.Completed;
            result.waiting = session.Waiting;
            result.coins = session.Coins;
            result.transportRevenue = session.Revenue;
            result.cafeSales = session.CafeSales;
            result.cafeRevenue = session.CafeRevenue;
            UpdateView();
            return result;
        }

        int Decision()
        {
            int start = session.Tick;
            while (session.Tick - start < Minute)
            {
                if (session.Completed > 0 && session.CanBuy(TransportUpgrade.Capacity) && session.CanBuy(TransportUpgrade.Cadence))
                    return session.Tick - start;
                session.Step();
            }
            return -1;
        }

        IEnumerator RecordProof(string folder)
        {
            var failures = new List<string>();
            var captures = new List<string>();
            Summary proof;
            IEnumerator rehearsal;
            if (park != null)
            {
                var report = new ParkProof { mechanic = "parc", source = preview.source, activity = preview.activity };
                proof = report;
                rehearsal = RecordPark(folder, report, failures, captures);
            }
            else
            {
                var report = new Proof { mechanic = session.Mode };
                proof = report;
                rehearsal = RecordFrames(folder, report, failures, captures);
            }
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
            if (!OpeningView.Matches(lens, out proof.rightPerRise))
                errors.Add("Vue de départ inversée ou trop droite. Le domaine doit monter vers la droite.");
            proof.openingTick = session.Tick;
            proof.openingWaiting = session.Waiting;
            proof.openingCoins = session.Coins;
            proof.openingMoving = session.Poses.Count(p => p.From != p.To && p.Progress > 0 && p.Progress < 1);
            if (proof.openingWaiting < 1 || proof.openingMoving < 1 || proof.openingCoins != 24 ||
                session.CafeSales != 0 || session.Revenue != 0 || session.Completed != 0)
                errors.Add("Ouverture sans file ou sans trajet actif, ou vente anticipée.");
            int before = session.Coins;
            if (!OpenDirectory(Project(office)) || directoryTitle.text != OfficeName || before != session.Coins)
                errors.Add("Office inaccessible ou débit à l’ouverture.");
            yield return null;
            yield return new WaitForEndOfFrame();
            Shot(folder, "office.png", captures);
            foreach (var point in serviceBuildings.Concat(new[] { entrance, parking }))
                if (!OpenDirectory(Project(point)) || before != session.Coins)
                    errors.Add("Accès à une installation indisponible.");
            directory.style.display = DisplayStyle.None;
            while (session.Tick - proof.openingTick < Minute && !session.Poses.Any(InService))
                session.Step();
            if (session.Tick - proof.openingTick == Minute) errors.Add("Aucun déplacement visible dans la première minute.");
            proof.movementTick = session.Tick - proof.openingTick;
            UpdateView();
            yield return null;
            yield return new WaitForEndOfFrame();
            Shot(folder, "en-service.png", captures);

            Select(proof.mechanic);
            int decision = Decision();
            proof.baseline = PlayMinute(proof.mechanic, decision, null);
            int coins = session.Coins;
            if (!OpenDirectory(Project(cafe)) || directoryTitle.text != session.CafeName || coins != session.Coins)
                errors.Add("Café inaccessible ou débité à l’ouverture.");
            proof.cafe = PlayMinute(proof.mechanic, decision, TransportUpgrade.Cafe);
            if (!proof.cafe.purchased || proof.baseline.cafeSales < 1 || proof.cafe.cafeSales != proof.baseline.cafeSales ||
                proof.cafe.cafeRevenue <= proof.baseline.cafeRevenue || proof.cafe.transportRevenue != proof.baseline.transportRevenue ||
                proof.cafe.coins != 24 + proof.cafe.transportRevenue + proof.cafe.cafeRevenue - session.Cost(TransportUpgrade.Cafe))
                errors.Add("Tarif du café sans effet, débit incorrect ou recette de transport modifiée.");
            yield return null;
            yield return new WaitForEndOfFrame();
            Shot(folder, "cafe.png", captures);
            directory.style.display = DisplayStyle.None;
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
            ReleaseScenery();
            foreach (Material material in materials.Values) Destroy(material);
            if (panel) Destroy(panel);
        }
    }
}
