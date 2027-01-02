using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MobileTycoon.Park
{
    // Visitors and staff. The simulation says where and in which pose; this class
    // interpolates between two steps, animates, and draws one batch per outfit.
    public sealed partial class ParkCrowd : IDisposable
    {
        public const int Frames = 24;
        const float Stride = .94f;      // metres walked in one full cycle: the feet do not slide

        sealed class Actor
        {
            public Vector3 from, to;
#if UNITY_EDITOR || PARK_REVIEW
            public Vector3 submitted;
            public Vector4 submittedPose;
            public long drawnAt = -1;
#endif
            public Vector3 aim;
            public float yaw, glance, walked, pace, blend = 1;
            public int clip, old, outfit, street = -1;
            public float phase, oldPhase;
            public string prop;
            public float tilt;
            public bool upset, fresh = true;
            public long seen;
        }

        sealed class Staff
        {
            public Matrix4x4 at;
            public int clip, outfit;
            public float shift;
#if UNITY_EDITOR || PARK_REVIEW
            public long drawnAt = -1;
            public int instance;
#endif
        }

        // Extra rows in the same texture, private to working staff. Alternate
        // outward gestures with compact ones, even on a long row of counters.
        const string ShowLeft = "presente-gauche", ShowRight = "presente-droite",
            Prepare = "manipule", Wave = "salue", Wait = "attend";
        static readonly (string name, float rate)[] Gestures = {
            (ShowLeft, .32f), (ShowRight, .38f), (Prepare, .65f), (Wave, .26f), (Wait, .18f)
        };

        static readonly float[] Stances = { 24, -20, 8, -30, 14 };

        // People in a queue do not all stand to attention: one leans, one checks a phone, one folds their arms.
        static readonly (string name, float rate)[] Patience = {
            ("balance", .22f), ("telephone", .16f), ("hanche", .18f), ("bras-croises", .15f), ("hanches", .20f)
        };

        readonly ParkCatalog catalog;
        readonly ParkSheet sheet;
        readonly Texture2D poses;
        readonly Material material;
        readonly Dictionary<string, int> clips = new Dictionary<string, int>();
        readonly float[] tempo;
        readonly int patience;          // first waiting clip, after the poses and the staff gestures
        readonly Dictionary<int, Actor> actors = new Dictionary<int, Actor>();
        readonly List<int> gone = new List<int>();
        readonly List<Matrix4x4>[] places;
        readonly List<Vector4>[] states;
        readonly Dictionary<string, List<Matrix4x4>> props = new Dictionary<string, List<Matrix4x4>>();
        readonly Dictionary<int, List<Staff>> staff = new Dictionary<int, List<Staff>>();
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly int town, park, employee;
        int[] worn;                     // when each street outfit last walked in
        int dressedCount;

        // People who arrive together queue together: one of the outfits not seen for the longest time.
        int Dress(int look)
        {
            int n = Math.Max(1, town);
            worn ??= new int[n];
            int pick = -1, fewest = int.MaxValue;
            for (int k = 0; k < n; k++)
            {
                int q = (look + k) % n;
                int older = 0;
                for (int j = 0; j < n; j++) if (worn[j] < worn[q]) older++;
                if (older >= Math.Max(1, n / 3)) continue;
                // Among those, the one fewest people are wearing now: twins do not meet at the same counter.
                int twins = 0;
                foreach (var other in actors.Values) if (other.street == q) twins++;
                if (twins < fewest) { fewest = twins; pick = q; }
            }
            if (pick < 0) pick = look % n;
            worn[pick] = ++dressedCount;
            return pick;
        }
        static readonly int Clip = Shader.PropertyToID("_Clip");
        // The workshop models a mount facing the camera, people face forward.
        public static readonly Matrix4x4 Mount = Matrix4x4.Rotate(Quaternion.Euler(0, 180, 0));
        long tick;

        public int Count => actors.Count;
        public int Batches { get; private set; }
        public float Turning = 9;

        public ParkCrowd(ParkCatalog catalog, ParkSheet sheet)
        {
            this.catalog = catalog;
            this.sheet = sheet;
            employee = Array.FindIndex(catalog.outfits, o => o.key == "employe");
            var work = employee < 0 ? null : Array.Find(sheet.poses, p => p.nom == "travail");
            patience = sheet.poses.Length + (work == null ? 0 : Gestures.Length);
            tempo = new float[patience + Patience.Length];
            poses = Bake(sheet, clips, tempo, work);
            material = new Material(catalog.crowd) { enableInstancing = true };
            material.SetTexture("_Poses", poses);
            places = new List<Matrix4x4>[catalog.outfits.Length];
            states = new List<Vector4>[catalog.outfits.Length];
            for (int i = 0; i < places.Length; i++)
            {
                places[i] = new List<Matrix4x4>();
                states[i] = new List<Vector4>();
                if (catalog.outfits[i].key.StartsWith("ville-")) town++;
                else if (catalog.outfits[i].key.StartsWith("parc-")) park++;
                else if (catalog.outfits[i].key.StartsWith("public-")) supporters++;
            }
        }

        public void Dispose() { UnityEngine.Object.Destroy(poses); UnityEngine.Object.Destroy(material); }

        int Find(string pose) => pose != null && clips.TryGetValue(pose, out int k) ? k : clips["debout"];

        // ------------------------------------------------------------ poses
        // The import check samples the same transforms as the texture, before half precision.
        public static void SamplePose(ParkSheet sheet, PoseSpec pose, int frame, Matrix4x4[] world) =>
            SampleJoints(sheet, pose, frame, world, null);

        static void SampleJoints(ParkSheet sheet, PoseSpec pose, int frame, Matrix4x4[] world, string gesture)
        {
            var r = pose.rotations;
            if (r == null || r.Length != 4 * sheet.articulations.Length)
                throw new InvalidOperationException($"Nombre de rotations incorrect pour la pose « {pose.nom} ».");
            // The stride is measured from a standing body. The exported « marche » is already a frozen
            // step: swinging around it opened the legs to a near split.
            if (pose.nom == "marche") r = Array.Find(sheet.poses, p => p.nom == "debout")?.rotations ?? r;
            float t = frame / (float)Frames * Mathf.PI * 2;
            for (int j = 0; j < sheet.articulations.Length; j++)
            {
                var a = sheet.articulations[j];
                int k = 4 * j;
                var rest = new Quaternion(r[k], r[k + 1], r[k + 2], r[k + 3]);
                Vector3 turn, shift = Vector3.zero;
                if (gesture == null) Motion(pose.nom, a.nom, t, out turn, out shift);
                else if (pose.nom == "debout") turn = PatienceMotion(gesture, a.nom, t);
                else turn = StaffMotion(gesture, a.nom, t);
                // Blender rounds rest rotations. Normalize the product, including old exports.
                var rotation = rest * Quaternion.Euler(turn);
                float squared = Quaternion.Dot(rotation, rotation);
                if (squared <= 0 || float.IsNaN(squared) || float.IsInfinity(squared))
                    throw new InvalidOperationException($"Rotation nulle ou non finie · pose « {pose.nom} », articulation « {a.nom} », image {frame}.");
                var local = Matrix4x4.TRS(new Vector3(a.x, a.y, a.z) + shift, rotation.normalized, Vector3.one);
                world[j] = a.parent < 0 ? local : world[a.parent] * local;
            }
        }

        static Texture2D Bake(ParkSheet sheet, Dictionary<string, int> clips, float[] tempo, PoseSpec work)
        {
            int joints = sheet.articulations.Length, rows = tempo.Length * (Frames + 1);
            var data = new Vector4[joints * 3 * rows];
            var world = new Matrix4x4[joints];
            for (int p = 0; p < tempo.Length; p++)
            {
                int extra = p - sheet.poses.Length, idle = p - (tempo.Length - Patience.Length);
                var pose = extra < 0 ? sheet.poses[p] : idle >= 0 ? Array.Find(sheet.poses, q => q.nom == "debout") : work;
                string gesture = extra < 0 ? null : idle >= 0 ? Patience[idle].name : Gestures[extra].name;
                if (extra < 0) clips[pose.nom] = p;
                tempo[p] = idle >= 0 ? Patience[idle].rate : extra >= 0 ? Gestures[extra].rate : pose.nom switch { "marche" => 0, "nage" => .62f, "barbote" => .8f, "travail" => .7f, "joie" => 1.1f, "glisse" => .9f, "applaudit" => 2.3f, "acclame" => 1.5f, "agite" => .9f, "tribune" => .27f, _ => .22f };
                for (int f = 0; f <= Frames; f++)
                {
                    SampleJoints(sheet, pose, f, world, gesture);
                    for (int j = 0; j < joints; j++)
                    {
                        int at = (p * (Frames + 1) + f) * joints * 3 + j * 3;
                        for (int r = 0; r < 3; r++) data[at + r] = world[j].GetRow(r);
                    }
                }
            }
            var texture = new Texture2D(joints * 3, rows, TextureFormat.RGBAHalf, false, true) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Poses" };
            texture.SetPixelData(Half(data), 0);
            texture.Apply(false, true);
            return texture;
        }

        static ushort[] Half(Vector4[] v)
        {
            var h = new ushort[v.Length * 4];
            for (int i = 0; i < v.Length; i++) for (int k = 0; k < 4; k++) h[4 * i + k] = Mathf.FloatToHalf(v[i][k]);
            return h;
        }

        // Offsets from "debout", arms hanging. Feet stay planted; knees and hips are left alone.
        static Vector3 PatienceMotion(string gesture, string joint, float t)
        {
            float s = Mathf.Sin(t), c = Mathf.Cos(t);
            float side = joint.EndsWith("L", StringComparison.Ordinal) ? 1 : -1;
            bool shoulder = joint == "ShoulderL" || joint == "ShoulderR";
            bool elbow = joint == "ElbowL" || joint == "ElbowR";
            bool left = joint == "ShoulderL" || joint == "ElbowL";
            switch (gesture)
            {
                case "telephone":
                    if (joint == "Chest") return new Vector3(3, 0, 0);
                    if (joint == "Neck") return new Vector3(22 + 3 * c, 4 * s, 0);
                    if (joint == "ShoulderR") return new Vector3(-28, 0, 6);
                    if (joint == "ElbowR") return new Vector3(-88 + 3 * s, 0, 14);
                    break;
                case "hanche":
                    if (joint == "Chest") return new Vector3(0, 0, 4);
                    if (joint == "Neck") return new Vector3(1, 24 * Mathf.Sin(t - .4f), 0);
                    if (left && shoulder) return new Vector3(-4, 0, 43 + 3 * s);
                    if (left && elbow) return new Vector3(-30, 0, -72);
                    break;
                case "hanches":
                    if (joint == "Neck") return new Vector3(-4, 18 * s, 0);
                    if (shoulder) return new Vector3(-4, 0, side * (42 + 2 * c));
                    if (elbow) return new Vector3(-30, 0, -side * 70);
                    break;
                case "bras-croises":
                    if (joint == "Chest") return new Vector3(-2, 3 * s, 0);
                    if (joint == "Neck") return new Vector3(2, 16 * s, 3);
                    if (shoulder) return new Vector3(-26, 0, side * 7);
                    if (elbow) return new Vector3(-76 - side * 7, 0, -side * 52);
                    break;
                case "balance":
                    if (joint == "Chest") return new Vector3(0, 8 * s, 3 * s);
                    if (joint == "Neck") return new Vector3(-6, 26 * Mathf.Sin(t + .5f), 0);
                    if (shoulder) return new Vector3(side * 12 * s, 0, side * 10);
                    if (elbow) return new Vector3(-14, 0, 0);
                    break;
            }
            return shoulder ? new Vector3(2 * s, 0, side * 2) : Vector3.zero;
        }

        // Offsets from "travail" (shoulder -38°, elbow -52°). Open the
        // arms sideways, keeping the hands behind the counter and feet planted.
        static Vector3 StaffMotion(string gesture, string joint, float t)
        {
            float s = Mathf.Sin(t), c = Mathf.Cos(t);
            float side = joint.EndsWith("L", StringComparison.Ordinal) ? 1 : -1;
            bool shoulder = joint == "ShoulderL" || joint == "ShoulderR";
            bool elbow = joint == "ElbowL" || joint == "ElbowR";
            switch (gesture)
            {
                case ShowLeft:
                case ShowRight:
                    float hand = gesture == ShowLeft ? 1 : -1;
                    if (joint == "Chest") return new Vector3(2, -hand * 4, hand * (5 + 2 * c));
                    if (joint == "Neck") return new Vector3(-6 + 4 * c, hand * (24 + 5 * s), -hand * 5);
                    if (side == hand && shoulder) return new Vector3(34, 0, hand * (86 + 12 * s));
                    if (side == hand && elbow) return new Vector3(24, 0, hand * (34 + 6 * c));
                    break;
                case Wave:
                    // Lift, wave with a small delay at the elbow, lower and rest.
                    float up = Mathf.SmoothStep(0, 1, 1.4f * s + 1.05f);
                    if (joint == "Chest") return new Vector3(0, 3, -4 * up);
                    if (joint == "Neck") return new Vector3(-6 + 4 * c, 15 * s, 5 * up);
                    if (joint == "ShoulderR") return new Vector3(50, 0, -40 - 63 * up);
                    if (joint == "ElbowR") return new Vector3(26, 0, -72 - up * (7 + 24 * Mathf.Sin(3 * t - .6f)));
                    break;
                case Prepare:
                    if (joint == "Chest") return new Vector3(0, 0, 2 * s);
                    if (joint == "Neck") return new Vector3(14 + 4 * c, 7 * s, 0);
                    if (shoulder) return new Vector3(34 + side * 5 * s, 0, side * 39 + 2 * c);
                    if (elbow) return new Vector3(-68 - side * 15 * s, 0, -side * 47 + 14 * s);
                    break;
                case Wait:
                    if (joint == "Chest") return new Vector3(-1, 4 * s, 4);
                    if (joint == "Neck") return new Vector3(-7, 20 * Mathf.Sin(t - .4f), 0);
                    if (joint == "ShoulderL") return new Vector3(30, 0, 43 + 4 * s);
                    if (joint == "ElbowL") return new Vector3(13, 0, -72 + 5 * c);
                    break;
            }
            if (shoulder) return new Vector3(33, 0, side * 6 + 3 * s);
            if (elbow) return new Vector3(38, 0, 0);
            return Vector3.zero;
        }

        // Additive motion, in degrees around the joint. Everything loops on 2 pi.
        static void Motion(string pose, string joint, float t, out Vector3 turn, out Vector3 shift)
        {
            turn = shift = Vector3.zero;
            float side = joint.EndsWith("R", StringComparison.Ordinal) ? Mathf.PI : 0, s = Mathf.Sin(t + side), c = Mathf.Cos(t + side);
            string part = joint.Length > 3 && (joint.EndsWith("L", StringComparison.Ordinal) || joint.EndsWith("R", StringComparison.Ordinal)) ? joint.Substring(0, joint.Length - 1) : joint;
            switch (pose)
            {
                case "marche":
                    if (part == "Leg") turn.x = -27 * s;
                    else if (part == "Shin") turn.x = 40 * Mathf.Max(0, c);
                    else if (part == "Shoulder") turn.x = 24 * s;
                    else if (part == "Elbow") turn.x = -16 - 8 * s;
                    else if (part == "Hip") shift.y = .018f * Mathf.Abs(Mathf.Cos(t)) - .012f;
                    else if (part == "Chest") turn.y = 5 * Mathf.Sin(t);
                    return;
                case "nage":
                    if (part == "Shoulder") turn.x = 38 * s;
                    else if (part == "Elbow") turn.x = -14 * c;
                    else if (part == "Leg") turn.x = 13 * Mathf.Sin(2 * t + side);
                    else if (part == "Hip") shift.y = .025f * Mathf.Sin(t);
                    return;
                case "barbote":
                    if (part == "Shoulder") turn = new Vector3(10 * c, 12 * s, 0);
                    else if (part == "Elbow") turn.x = -12 * c;
                    else if (part == "Hip") shift.y = .045f * Mathf.Sin(t);
                    else if (part == "Neck") turn.y = 14 * Mathf.Sin(t);
                    return;
                case "travail":
                    if (part == "Shoulder") turn.x = 13 * s;
                    else if (part == "Elbow") turn.x = -15 * c;
                    else if (part == "Neck") turn.x = 5 * Mathf.Sin(t);
                    return;
                // Clapping hands meet twice as often as the body sways.
                case "applaudit":
                    if (part == "Elbow") turn.z = (side > 0 ? 1 : -1) * 13 * (1 + Mathf.Sin(t));
                    else if (part == "Shoulder") turn.x = 4 * Mathf.Sin(t);
                    else if (part == "Chest") turn.y = 4 * Mathf.Sin(t);
                    else if (part == "Hip") shift.y = .012f * Mathf.Sin(t);
                    return;
                case "acclame":
                    if (part == "Shoulder") turn = new Vector3(14 * s, 0, 9 * Mathf.Sin(t));
                    else if (part == "Elbow") turn.x = -16 * Mathf.Max(0, c);
                    else if (part == "Shin") turn.x = 14 * Mathf.Max(0, Mathf.Cos(2 * t));
                    else if (part == "Leg") turn.x = -8 * Mathf.Max(0, Mathf.Cos(2 * t));
                    else if (part == "Chest") turn.z = 4 * Mathf.Sin(t);
                    return;
                case "agite":
                    if (joint == "ShoulderR") turn.z = 26 * Mathf.Sin(t);
                    else if (joint == "ElbowR") turn.z = 14 * Mathf.Sin(t - .7f);
                    else if (part == "Chest") turn.z = 3 * Mathf.Sin(t);
                    return;
                case "tribune":
                    if (part == "Chest") turn = new Vector3(2.2f * Mathf.Sin(t), 3 * Mathf.Sin(t), 0);
                    else if (part == "Shoulder") turn.x = 4 * s;
                    else if (part == "Shin") turn.x = 5 * Mathf.Max(0, s);
                    return;
                case "joie":
                case "glisse":
                    if (part == "Shoulder") turn = new Vector3(8 * s, 0, 7 * Mathf.Sin(t));
                    else if (part == "Neck") turn.y = 8 * Mathf.Sin(t);
                    return;
                default:
                    if (part == "Chest") turn.x = 1.6f * Mathf.Sin(t);
                    else if (part == "Neck") turn.y = 13 * Mathf.Sin(t);
                    else if (part == "Shoulder") turn.x = 3 * s;
                    return;
            }
        }

        // ------------------------------------------------------------ one simulation step
        readonly Crowd spacing = new Crowd();
        ParkSession captured;
        long capturedTick = -1;

        public void Capture(ParkSession game)
        {
            if (captured != game || capturedTick > game.Tick)
            {
                actors.Clear();
                parked.Clear();
                foreach (var stand in stands.Values) stand.settled = false;
                captured = game;
                capturedTick = -1;
            }
            if (capturedTick == game.Tick) return;
            capturedTick = game.Tick;
            spacing.Step(game);
            tick++;
            var all = game.Visitors;
            for (int i = 0; i < all.Count; i++)
            {
                var v = all[i];
                var s = game.Where(v);
                Vector3 at = s.At.V();
                if (!actors.TryGetValue(v.id, out var a)) actors[v.id] = a = new Actor { from = at, to = at };
                a.seen = tick;
                float moved = Vector3.Distance(a.to, at);
                a.from = moved > 1.4f ? at : a.to;
                a.to = at;
                a.aim = s.Facing.V();
                a.pace = moved > 1.4f ? 0 : moved;
                bool still = s.Pose == "marche" && !s.Moving;
                int clip = Find(still ? "debout" : s.Moving || s.Pose == "marche" ? "marche" : s.Pose);
                // In a queue, neighbours arrive one after the other: consecutive numbers never share a stance.
                a.glance = 0;
                if (v.phase == Phase.Queue && !s.Moving && clip == clips["debout"])
                {
                    int habit = (v.id % (Patience.Length + 1) + Patience.Length + 1) % (Patience.Length + 1);
                    if (habit > 0) clip = patience + habit - 1;
                    a.glance = (habit % 2 == 0 ? 1 : -1) * (10 + 9 * (habit % 3));
                }
                if (clip != a.clip && !a.fresh) { a.old = a.clip; a.oldPhase = a.phase; a.blend = 0; }
                a.clip = clip;
                if (a.fresh) { a.yaw = Yaw(a.aim, 0); a.phase = v.id * .37f % 1; a.fresh = false; }
                if (a.street < 0) a.street = Dress(v.look);
                a.outfit = v.dressed && park > 0 ? town + v.look % park : a.street;
                a.upset = v.refused && v.leaving;
                a.prop = null;
                if ((v.phase == Phase.Ride || v.phase == Phase.Seated) && v.goal >= 0)
                {
                    var set = game.Site.facilities[v.goal].levels[v.level - 1].places;
                    if (set != null && v.slot < set.Length && !string.IsNullOrEmpty(set[v.slot].prop)) a.prop = set[v.slot].prop;
                }
            }
            Garage(game);
            if (tick % 8 != 0) return;
            gone.Clear();
            foreach (var pair in actors) if (pair.Value.seen != tick) gone.Add(pair.Key);
            foreach (int id in gone) actors.Remove(id);
        }

        // ------------------------------------------------------------ vehicles waiting on their grid
        // A kart stands on its mark until its driver sits down, then stays under them while they wait to step out.
        // An empty one leaves the track before the others race over its place.
        sealed class Parked { public Matrix4x4 At; public string Prop; public bool Out; public float Size; public long Seen; }
        readonly Dictionary<int, Parked> parked = new Dictionary<int, Parked>();
        readonly HashSet<int> driven = new HashSet<int>();

        void Garage(ParkSession game)
        {
            driven.Clear();
            foreach (var v in game.Visitors)
                if (v.goal >= 0 && (v.phase == Phase.Ride || v.phase == Phase.Seated)) driven.Add(v.goal * 64 + v.slot);
            for (int i = 0; i < game.Site.facilities.Length; i++)
            {
                var f = game.State.facilities[i];
                if (f.level == 0 || !game.IsCyclicRide(i)) continue;
                var spec = game.Site.facilities[i];
                var set = spec.levels[f.level - 1].places;
                for (int k = 0; set != null && k < set.Length; k++)
                {
                    var p = set[k];
                    if (p.prop == null || !p.prop.StartsWith("kart") || p.ride == null || p.ride.Length < 6) continue;
                    int key = i * 64 + k;
                    if (!parked.TryGetValue(key, out var kart)) parked[key] = kart = new Parked();
                    var from = new Vector3(p.ride[0], p.ride[1], p.ride[2]);
                    var way = new Vector3(p.ride[3], p.ride[4], p.ride[5]) - from;
                    kart.At = Matrix4x4.TRS(new Vector3(spec.x, 0, spec.z) + from, Quaternion.Euler(0, Yaw(way, 0), 0), Vector3.one);
                    kart.Prop = p.prop;
                    bool taken = driven.Contains(key);
                    if (taken) kart.Size = 1;      // handed over without a jump, both ways
                    kart.Out = !taken && f.runUntil <= game.Tick;
                    kart.Seen = taken ? -1 : tick;
                }
            }
        }

        static float Yaw(Vector3 d, float otherwise) => d.x * d.x + d.z * d.z > 1e-6f ? Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg : otherwise;

        public bool Position(int visitor, out Vector3 at) { at = default; if (!actors.TryGetValue(visitor, out var a)) return false; at = a.to; return true; }

        // Fixed workstations, not moving hands. Keep the dial steady during a gesture.
        internal float CounterClearance(int facility, Vector3 customerTop, Vector3 right, Vector3 up, float beside)
        {
            if (!staff.TryGetValue(facility, out var team)) return 0;
            float rise = 0;
            foreach (var e in team)
            {
                Vector3 feet = e.at.GetColumn(3);
                // Nearby counter row only. The dial clears the cap, so the face below it stays readable from afar.
                Vector3 delta = feet + Vector3.up * 1.85f - customerTop;
                if (delta.sqrMagnitude > 2.5f * 2.5f || Mathf.Abs(Vector3.Dot(right, delta)) > beside) continue;
                rise = Mathf.Max(rise, Vector3.Dot(up, delta));
            }
            return rise;
        }

        // A trade may have its own clothes: « employe-<installation>-1 », « -2 »… Otherwise everyone wears the park's.
        int Uniform(string id, int rank)
        {
            int n = 0;
            while (Array.FindIndex(catalog.outfits, o => o.key == $"employe-{id}-{n + 1}") >= 0) n++;
            return n == 0 ? employee : Array.FindIndex(catalog.outfits, o => o.key == $"employe-{id}-{rank % n + 1}");
        }

        public void Employ(int facility, StageSpec stage, Vector3 origin)
        {
            if (stage?.employes == null || stage.employes.Length == 0) { staff.Remove(facility); return; }
            var list = staff[facility] = new List<Staff>();
            int working = 0;
            foreach (var e in stage.employes)
            {
                int clip = Find(e.pose);
                // From afar a row of clerks reads by its silhouettes: each one faces their own way.
                float turned = e.pose == "travail" && stage.employes.Length > 1 ? Stances[(facility + working) % Stances.Length] : 0;
                if (e.pose == "travail" && patience > sheet.poses.Length)
                    clip = sheet.poses.Length + (facility % Gestures.Length + Gestures.Length + working++) % Gestures.Length;
                list.Add(new Staff {
                    at = Matrix4x4.TRS(origin + new Vector3(e.at[0], e.at[1], e.at[2]), Quaternion.Euler(0, e.cap + turned, 0), Vector3.one),
                    clip = clip, outfit = Uniform(stage.id, list.Count), shift = Mathf.Repeat(facility * .31f + list.Count * .43f, 1)
                });
            }
        }

#if UNITY_EDITOR || PARK_REVIEW
        internal bool ReviewStaff(int facility, int index, out string gesture, out float frame, out Vector3 position)
        {
            gesture = null;
            frame = -1;
            position = default;
            if (!staff.TryGetValue(facility, out var team) || index < 0 || index >= team.Count) return false;
            var e = team[index];
            if (e.outfit < 0 || catalog.outfits[e.outfit].mesh == null || e.drawnAt != tick) return false;
            // Read the submitted batch, not the role assigned by Employ.
            var motion = states[e.outfit][e.instance];
            int clip = Mathf.FloorToInt(motion.y / (Frames + 1));
            if (motion.z < .999f || clip < 0 || clip >= tempo.Length) return false;
            gesture = clip < sheet.poses.Length ? sheet.poses[clip].nom : Gestures[clip - sheet.poses.Length].name;
            frame = motion.y - clip * (Frames + 1);
            position = places[e.outfit][e.instance].GetColumn(3);
            return frame >= 0 && frame <= Frames;
        }

        // Sample the two rows used by the staff shader, before half precision.
        // These four landmarks from habitants.py do not cover the whole mesh.
        internal bool ReviewStaffMarks(int facility, int index, Vector3[] points)
        {
            if (!ReviewStaff(facility, index, out _, out float frame, out _) || points.Length != 4) return false;
            int instance = staff[facility][index].instance, worker = staff[facility][index].outfit;
            var state = states[worker][instance];
            if (state.z != 1 || state.w != 0) return false;
            int clip = Mathf.FloorToInt(state.y / (Frames + 1));
            int extra = clip - sheet.poses.Length;
            var pose = extra < 0 ? sheet.poses[clip] : Array.Find(sheet.poses, p => p.nom == "travail");
            string gesture = extra < 0 ? null : Gestures[extra].name;
            int row = Mathf.FloorToInt(frame);
            var a = new Matrix4x4[sheet.articulations.Length];
            var b = new Matrix4x4[a.Length];
            SampleJoints(sheet, pose, row, a, gesture);
            SampleJoints(sheet, pose, Math.Min(row + 1, Frames), b, gesture);
            var transform = places[worker][instance];
            bool Mark(int n, string joint, float height)
            {
                int j = Array.FindIndex(sheet.articulations, jointSpec => jointSpec.nom == joint);
                if (j < 0) return false;
                var at = Vector3.up * height;
                points[n] = transform.MultiplyPoint3x4(Vector3.Lerp(
                    a[j].MultiplyPoint3x4(at), b[j].MultiplyPoint3x4(at), frame - row));
                return true;
            }
            return Mark(0, "Neck", .17f) && Mark(1, "Chest", .2f) &&
                Mark(2, "HandL", -.035f) && Mark(3, "HandR", -.035f);
        }

        internal bool ReviewPosition(int id, out Vector3 position)
        {
            position = default;
            if (!actors.TryGetValue(id, out var actor) || actor.drawnAt != tick) return false;
            position = actor.submitted;
            return true;
        }

        internal bool ReviewPose(int id, string requested, out float frame)
        {
            frame = -1;
            if (!actors.TryGetValue(id, out var actor) || actor.drawnAt != tick ||
                !clips.TryGetValue(requested, out int clip) || actor.submittedPose.z < .999f) return false;
            // Check the row sent for rendering. A missing clip can otherwise
            // be silently replaced by the standing pose.
            frame = actor.submittedPose.y - clip * (Frames + 1);
            return frame >= 0 && frame <= Frames;
        }
#endif

        public void Dismiss() { staff.Clear(); foreach (var stand in stands.Values) stand.settled = false; }

        // ------------------------------------------------------------ one image
        public void Draw(float t, float delta, bool reduced, Camera lens)
        {
            for (int i = 0; i < places.Length; i++) { places[i].Clear(); states[i].Clear(); }
            foreach (var l in props.Values) l.Clear();
            Batches = 0;
            float turn = 1 - Mathf.Exp(-Turning * delta), time = Time.unscaledTime;
            var face = Quaternion.Euler(0, lens.transform.eulerAngles.y, 0);
            foreach (var pair in actors)
            {
                var a = pair.Value;
                if (a.seen != tick) continue;
                a.yaw = Mathf.LerpAngle(a.yaw, Yaw(a.aim, a.yaw - a.glance) + a.glance, turn);
                float beat = tempo[a.clip];
                a.phase = Mathf.Repeat(a.phase + (beat == 0 ? a.pace * ParkSession.Hz * delta / Stride : beat * delta), 1);
                a.blend = Mathf.Min(1, a.blend + delta * 7);
                var at = Vector3.LerpUnclamped(a.from, a.to, t);
                // A vehicle noses up and down with its track; a walker always stays upright.
                float climb = a.prop != null && a.pace > 1e-4f ? Mathf.Asin(Mathf.Clamp((a.to.y - a.from.y) / a.pace, -1, 1)) * Mathf.Rad2Deg : 0;
                a.tilt = a.prop != null ? Mathf.Lerp(a.tilt, -climb, turn) : 0;
                var m = Matrix4x4.TRS(at, Quaternion.Euler(a.tilt, a.yaw, 0), Vector3.one);
                places[a.outfit].Add(m);
                var motion = State(a.clip, a.phase, a.old, a.oldPhase, a.blend);
#if UNITY_EDITOR || PARK_REVIEW
                a.submitted = m.GetColumn(3);
                a.submittedPose = motion;
                a.drawnAt = tick;
#endif
                states[a.outfit].Add(motion);
                if (a.prop != null) Prop(a.prop).Add(m * Mount);
                if (a.upset) Prop("mecontent").Add(Matrix4x4.TRS(at + Vector3.up * (1.72f + (reduced ? 0 : .05f * Mathf.Sin(time * 4 + pair.Key))), face, Vector3.one));
            }
            foreach (var kart in parked.Values)
            {
                if (kart.Seen != tick) continue;
                kart.Size = Mathf.MoveTowards(kart.Size, kart.Out ? 1 : 0, delta * 4);
                if (kart.Size > .01f) Prop(kart.Prop).Add(kart.At * Mount * Matrix4x4.Scale(Vector3.one * kart.Size));
            }
            foreach (var team in staff.Values)
                    foreach (var e in team)
                    {
                        if (e.outfit < 0 || catalog.outfits[e.outfit].mesh == null) continue;
#if UNITY_EDITOR || PARK_REVIEW
                        e.drawnAt = tick;
                        e.instance = states[e.outfit].Count;
#endif
                        float phase = reduced ? e.shift : Mathf.Repeat(time * tempo[e.clip] + e.shift, 1);
                        places[e.outfit].Add(e.at);
                        states[e.outfit].Add(State(e.clip, phase, 0, 0, 1));
                    }
            Applaud(time, delta, reduced);
            for (int i = 0; i < places.Length; i++) Send(catalog.outfits[i].mesh, material, places[i], states[i]);
            foreach (var pair in props)
            {
                var model = catalog.Model(pair.Key);
                if (model != null) Send(model.near, catalog.palette, pair.Value, null);
            }
        }

        List<Matrix4x4> Prop(string key) { if (!props.TryGetValue(key, out var l)) props[key] = l = new List<Matrix4x4>(); return l; }

        static Vector4 State(int clip, float phase, int old, float oldPhase, float blend) =>
            new Vector4(old * (Frames + 1) + oldPhase * Frames, clip * (Frames + 1) + phase * Frames, blend, 0);

        void Send(Mesh mesh, Material with, List<Matrix4x4> at, List<Vector4> state)
        {
            if (mesh == null || at.Count == 0) return;
            const int max = 400;
            for (int start = 0; start < at.Count; start += max)
            {
                int n = Math.Min(max, at.Count - start);
                var rp = new RenderParams(with) { shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, worldBounds = new Bounds(new Vector3(0, 5, 60), new Vector3(500, 60, 500)) };
                if (state != null)
                {
                    block.Clear();
                    block.SetVectorArray(Clip, start == 0 && n == state.Count ? Padded(state) : Padded(state.GetRange(start, n)));
                    rp.matProps = block;
                }
                Graphics.RenderMeshInstanced(rp, mesh, 0, at, n, start);
                Batches++;
            }
        }

        // The first array fixes the size a property block accepts: always send the same one.
        readonly Vector4[] padded = new Vector4[400];
        Vector4[] Padded(List<Vector4> list) { list.CopyTo(padded); return padded; }
    }
}
