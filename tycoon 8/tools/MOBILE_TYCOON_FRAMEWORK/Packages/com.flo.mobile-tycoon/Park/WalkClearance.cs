#if UNITY_EDITOR || PARK_REVIEW
using System;
using System.Collections.Generic;
using UnityEngine;

namespace MobileTycoon.Park
{
    // Test the generated panorama independently of the placement rectangles.
    // Lanes are immutable for a given world. Recheck a piece when its mesh or
    // frame changes, and each new lane the first time both are visible.
    internal class WalkClearance
    {
        const float Height = 2;
        readonly Dictionary<Transform, Surface> surfaces = new Dictionary<Transform, Surface>();
        ParkPanorama previous;
        internal int Checks { get; private set; }
        internal int PieceChecks { get; private set; }
        internal int SpinnerChecks { get; private set; }

        internal void Inspect(ParkGame game, Action<string> fault)
        {
            var sky = game.World.Skyline;
            if (previous != sky) { surfaces.Clear(); previous = sky; }
            var park = game.Session;
            if (!sky.GateFitted) fault("Aucun appui libre pour le portique entre l’entrée, les voies et le décor");
            if (sky.LandmarkVisible && sky.LandmarkBlocks(park, out int way))
                fault("Relief visible sur une allée ouverte · " + way);
            foreach (var piece in sky.ReviewPieces)
                Inspect(park, piece.go.transform, piece.mode == 1, Vector3.zero, fault);
            foreach (var rotor in sky.ReviewSpinners)
                Inspect(park, rotor.part, false, rotor.axis, fault);
        }

        void Inspect(ParkSession park, Transform part, bool landmark, Vector3 axis, Action<string> fault)
        {
            if (!part.gameObject.activeInHierarchy) return;
            var filter = part.GetComponent<MeshFilter>();
            var mesh = filter ? filter.sharedMesh : null;
            if (!mesh || !mesh.isReadable) { fault("Maillage de panorama absent ou illisible · " + part.name); return; }
            bool moving = axis != Vector3.zero;
            // ParkPanorama.Tick assigns the local rotation directly. Factor it
            // out without touching the displayed pose or advancing the clock.
            Matrix4x4 frame = moving ? part.parent.localToWorldMatrix * Matrix4x4.Translate(part.localPosition)
                                     : part.localToWorldMatrix;
            Vector3 scale = moving ? part.localScale : Vector3.one;
            if (!surfaces.TryGetValue(part, out var surface) || surface.mesh != mesh ||
                !surface.frame.Equals(frame) || !surface.scale.Equals(scale) || !surface.axis.Equals(axis))
            {
                surfaces[part] = surface = new Surface(mesh, frame, scale, axis);
                if (surface.triangles.Length == 0) fault("Panorama sans faces · " + part.name);
                if (landmark && !surface.HasSupport()) fault("Relief sans appui mesurable");
            }
            var spec = park.Site;
            for (int i = 0; i < spec.edges.Length; i++)
            {
                if (!park.Walked(i) || !surface.tested.Add(i)) continue;
                if (landmark) Checks++;
                else if (moving) SpinnerChecks++;
                else PieceChecks++;
                var path = spec.edges[i];
                var a = spec.nodes[path.a];
                var b = spec.nodes[path.b];
                var strip = ParkWorld.WalkStrip(new Vector3(a.x, 0, a.z), new Vector3(b.x, 0, b.z), path.width);
                if (!Overlap(strip.Bounds, surface.low, surface.high)) continue;
                var points = surface.points;
                var indices = surface.triangles;
                for (int j = 0; j < indices.Length; j += 3)
                {
                    var result = Test(strip, points[indices[j]], points[indices[j + 1]], points[indices[j + 2]], moving, out float angle);
                    if (result == Contact.Clear) continue;
                    string detail = result == Contact.Uncertain ? "Marge de rotation à vérifier" : "Obstacle à hauteur de marche";
                    string pose = moving ? $" · rotation {angle * Mathf.Rad2Deg:F3}°" : "";
                    fault($"{detail} · {part.name} · face {j / 3}{pose} · allée {i} ({path.a} → {path.b})");
                    break;
                }
            }
        }

        sealed class Surface
        {
            internal readonly HashSet<int> tested = new HashSet<int>();
            internal readonly Mesh mesh;
            internal readonly Matrix4x4 frame;
            internal readonly Vector3 scale, axis, low, high;
            internal readonly Point[] points;
            internal readonly int[] triangles;

            internal Surface(Mesh mesh, Matrix4x4 frame, Vector3 scale, Vector3 axis)
            {
                this.mesh = mesh;
                this.frame = frame;
                this.scale = scale;
                this.axis = axis;
                triangles = mesh.triangles;
                var vertices = mesh.vertices;
                points = new Point[vertices.Length];
                low = Vector3.positiveInfinity;
                high = Vector3.negativeInfinity;
                for (int i = 0; i < points.Length; i++)
                {
                    var p = new Point(frame, Vector3.Scale(vertices[i], scale), axis);
                    points[i] = p;
                    low = Vector3.Min(low, p.low);
                    high = Vector3.Max(high, p.high);
                }
            }

            internal bool HasSupport()
            {
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var a = points[triangles[i]];
                    var b = points[triangles[i + 1]];
                    var c = points[triangles[i + 2]];
                    if (Low(a, b, c).y < Height && High(a, b, c).y >= 0) return true;
                }
                return false;
            }
        }

        // A rotating point is centre + u cos(angle) + v sin(angle) in world
        // space, even with non-uniform scale. Each coordinate has a known range.
        readonly struct Point
        {
            internal readonly Vector3 centre, low, high;
            readonly Vector3 u, v;
            internal readonly float radius;

            internal Point(Matrix4x4 frame, Vector3 p, Vector3 axis)
            {
                if (axis == Vector3.zero)
                {
                    centre = low = high = frame.MultiplyPoint3x4(p);
                    u = v = Vector3.zero;
                    radius = 0;
                    return;
                }
                axis.Normalize();
                var pivot = axis * Vector3.Dot(axis, p);
                centre = frame.MultiplyPoint3x4(pivot);
                u = frame.MultiplyVector(p - pivot);
                v = frame.MultiplyVector(Vector3.Cross(axis, p));
                var r = Vector3.Scale(u, u) + Vector3.Scale(v, v);
                r = new Vector3(Mathf.Sqrt(r.x), Mathf.Sqrt(r.y), Mathf.Sqrt(r.z));
                low = centre - r;
                high = centre + r;
                radius = r.magnitude;
            }

            internal Vector3 At(float cos, float sin) => centre + u * cos + v * sin;
        }

        static Vector3 Low(Point a, Point b, Point c) => Vector3.Min(a.low, Vector3.Min(b.low, c.low));
        static Vector3 High(Point a, Point b, Point c) => Vector3.Max(a.high, Vector3.Max(b.high, c.high));
        static bool Overlap(Rect bounds, Vector3 low, Vector3 high, float pad = 0) =>
            low.y < Height + pad && high.y >= -pad &&
            low.x < bounds.xMax + pad && high.x > bounds.xMin - pad &&
            low.z < bounds.yMax + pad && high.z > bounds.yMin - pad;

        enum Contact { Clear, Blocked, Uncertain }
        Contact Test(ParkGround.Shape strip, Point a, Point b, Point c, bool moving, out float angle)
        {
            angle = 0;
            if (!Overlap(strip.Bounds, Low(a, b, c), High(a, b, c))) return Contact.Clear;
            if (!moving) return Face(strip, a.centre, b.centre, c.centre, 0) ? Contact.Blocked : Contact.Clear;
            return Sweep(strip, a, b, c, 0, Mathf.PI, out angle);
        }

        // Every point in an angular interval stays within pad of its midpoint
        // pose. Reject that whole interval only if the expanded lane is clear.
        // A near-tangency below 0.25 mm blocks the review as inconclusive.
        Contact Sweep(ParkGround.Shape strip, Point a, Point b, Point c, float mid, float half, out float angle)
        {
            angle = mid;
            float cos = Mathf.Cos(mid), sin = Mathf.Sin(mid);
            var p = a.At(cos, sin);
            var q = b.At(cos, sin);
            var r = c.At(cos, sin);
            if (Face(strip, p, q, r, 0)) return Contact.Blocked;
            float pad = 2 * Mathf.Sin(half * .5f) * Mathf.Max(a.radius, Mathf.Max(b.radius, c.radius));
            if (!Face(strip, p, q, r, pad)) return Contact.Clear;
            if (pad < .00025f || half < .000001f) return Contact.Uncertain;
            half *= .5f;
            var left = Sweep(strip, a, b, c, mid - half, half, out angle);
            if (left == Contact.Blocked) return left;
            var right = Sweep(strip, a, b, c, mid + half, half, out float other);
            if (right == Contact.Clear) return left;
            angle = other;
            return right;
        }

        // A triangle clipped by two parallel planes has at most five vertices.
        readonly Vector3[] polygon = new Vector3[6], buffer = new Vector3[6];
        bool Face(ParkGround.Shape strip, Vector3 a, Vector3 b, Vector3 c, float pad)
        {
            if (!Overlap(strip.Bounds, Vector3.Min(a, Vector3.Min(b, c)), Vector3.Max(a, Vector3.Max(b, c)), pad)) return false;
            polygon[0] = a; polygon[1] = b; polygon[2] = c;
            int n = Clip(polygon, 3, buffer, -pad, true);
            n = Clip(buffer, n, polygon, Height + pad, false);
            if (n == 0) return false;
            // Either an edge meets the lane (including a vertical face seen
            // edge-on), or the convex polygon contains the entire lane.
            var centre = strip.Bounds.center;
            bool left = false, right = false;
            var p = polygon[n - 1];
            for (int i = 0; i < n; i++)
            {
                var q = polygon[i];
                if (Segment(strip, p, q, pad)) return true;
                double side = (double)(q.x - p.x) * (centre.y - p.z) - (double)(q.z - p.z) * (centre.x - p.x);
                if (side > 0) left = true;
                if (side < 0) right = true;
                p = q;
            }
            return left != right;
        }

        static int Clip(Vector3[] source, int count, Vector3[] target, float y, bool above)
        {
            if (count == 0) return 0;
            int n = 0;
            var p = source[count - 1];
            for (int i = 0; i < count; i++)
            {
                var q = source[i];
                if ((p.y < y && q.y > y) || (p.y > y && q.y < y))
                    target[n++] = Vector3.LerpUnclamped(p, q, (y - p.y) / (q.y - p.y));
                if (above ? q.y >= y : q.y <= y) target[n++] = q;
                p = q;
            }
            return n;
        }

        // The signed distances used by both rounded strips and capsules are
        // convex along a segment. Bound their minimum, including crossings
        // whose two endpoints are outside. No polygonal corner approximation.
        static bool Segment(ParkGround.Shape strip, Vector3 p, Vector3 q, float pad)
        {
            float a = strip.Distance(p.x, p.z) - pad, b = strip.Distance(q.x, q.z) - pad;
            if (a < 0 || b < 0) return true;
            float dx = q.x - p.x, dz = q.z - p.z;
            if ((a + b) * (a + b) >= dx * dx + dz * dz) return false;
            for (int i = 0; i < 48; i++)
            {
                var u = Vector3.LerpUnclamped(p, q, 1f / 3);
                var v = Vector3.LerpUnclamped(p, q, 2f / 3);
                float du = strip.Distance(u.x, u.z), dv = strip.Distance(v.x, v.z);
                if (du < pad || dv < pad) return true;
                if (du > dv) p = u;
                else q = v;
            }
            return false;
        }

        internal static int CheckExamples(Action<string> fault)
        {
            var check = new WalkClearance();
            var lane = ParkWorld.WalkStrip(Vector3.zero, new Vector3(8, 0, 0), 3);
            int count = 0;
            void Expect(string label, bool blocked, ParkGround.Shape shape, Vector3 a, Vector3 b, Vector3 c,
                        Vector3 offset = default, Vector3 axis = default)
            {
                var frame = Matrix4x4.Translate(offset);
                var actual = check.Test(shape, new Point(frame, a, axis), new Point(frame, b, axis),
                    new Point(frame, c, axis), axis != Vector3.zero, out _);
                if (actual != (blocked ? Contact.Blocked : Contact.Clear))
                    fault($"Témoin de passage · {label} · résultat {actual}");
                count++;
            }

            var p = new Vector3(4, -1, -2);
            var q = new Vector3(4, -1, 2);
            var r = new Vector3(4, 3, 0);
            Expect("paroi sans sommet à hauteur de marche", true, lane, p, q, r);
            Expect("paroi décalée en monde", false, lane, p, q, r, new Vector3(0, 0, 4));
            Expect("arête traversante", true, lane, new Vector3(-3, 1, 1), new Vector3(12, 1, 1), new Vector3(-3, 1, 3));
            Expect("allée contenue dans une face", true, lane, new Vector3(-30, 1, -20), new Vector3(40, 1, -20), new Vector3(4, 1, 30));
            Expect("coin pavé", true, lane, new Vector3(-1.35f, 1, 1.35f), new Vector3(-2, 1, 1.4f), new Vector3(-1.4f, 1, 2));
            Expect("hors de l’arrondi", false, lane, new Vector3(-1.45f, 1, 1.45f), new Vector3(-2, 1, 1.45f), new Vector3(-1.45f, 1, 2));
            Expect("bord franchi au-dessus des passants", false, lane, new Vector3(4, 0, 4), new Vector3(4, 4, 0), new Vector3(6, 4, 0));
            p = new Vector3(3, 0, 0);
            q = new Vector3(4, 0, 1);
            r = new Vector3(5, 0, 0);
            Expect("au sol", true, lane, p, q, r);
            Expect("sous le sol", false, lane, p, q, r, Vector3.down * .01f);
            Expect("hauteur libre", false, lane, p, q, r, Vector3.up * Height);
            Expect("pont haut", false, lane, p, q, r, Vector3.up * 2.1f);
            var diagonal = ParkWorld.WalkStrip(Vector3.zero, new Vector3(8, 0, 8), 3);
            Expect("diagonale", true, diagonal, p, q, r, new Vector3(0, 1, 4));
            Expect("coin vide de la diagonale", false, diagonal, p, q, r);
            p = new Vector3(1, 0, 0);
            q = new Vector3(1, .2f, 0);
            r = new Vector3(.9f, 0, .1f);
            Expect("rotation basse entre deux poses", true, lane, p, q, r, new Vector3(4, .41f, 2.4f), Vector3.up);
            Expect("rotation basse en retrait", false, lane, p, q, r, new Vector3(4, .41f, 2.6f), Vector3.up);
            var north = ParkWorld.WalkStrip(new Vector3(3.5f, 0, 6.5f), new Vector3(3.5f, 0, 29.31f), 3.7f);
            p = new Vector3(5.45f, 0, 0);
            q = new Vector3(5.45f, .08f, 0);
            r = new Vector3(5.4f, 0, .08f);
            Expect("pale au-dessus de la voie", false, north, p, q, r, new Vector3(-3.7f, 7.25f, 20.1f), Vector3.forward);
            Expect("pale basse au-dessus des passants", true, north, p, q, r, new Vector3(3.5f, 7.25f, 20.1f), Vector3.forward);
            var entrance = new FacilitySpec { width = 11, depth = 6 };
            var example = new ParkSpec {
                facilities = new[] { entrance },
                nodes = new[] { new NodeSpec { x = 3.5f, z = -9.23f }, new NodeSpec { x = 3.5f, z = 6.5f } },
                edges = new[] { new EdgeSpec { a = 0, b = 1, width = 3.7f } }
            };
            var office = new[] { new DecorSpec { x = 8.55f, z = 0, rayon = 2.25f } };
            if (!ParkPanorama.GatePost(example, entrance, office, 1.32f, 1, out var u, out var size) ||
                u - size / 2 < 5.4f || u + size / 2 > 6.3f)
                fault("Témoin de passage · socle dans la sortie ou l’office");
            if (!ParkPanorama.GatePost(example, entrance, office, 1.32f, -1, out u, out size) ||
                Mathf.Abs(u + 4.89f) > .001f || size != 1.14f)
                fault("Témoin de passage · déplacement inutile de l’appui opposé");
            if (!ParkPanorama.GateLine(example, entrance, office, out var z, out _, out _, out _, out _) ||
                Mathf.Abs(z - 1.32f) > .001f)
                fault("Témoin de passage · portique déplacé sans nécessité");
            office[0].x = 8.7f;
            office[0].rayon = 2.75f;
            if (ParkPanorama.GatePost(example, entrance, office, 1.32f, 1, out _, out _) ||
                !ParkPanorama.GateLine(example, entrance, office, out z, out _, out _, out u, out size) ||
                z <= 1.32f || z + 1.21f > entrance.depth / 2 || u - size / 2 < 5.4f ||
                new Vector2(8.7f - u - size / 2, z - size / 2).magnitude < 2.75f)
                fault("Témoin de passage · appui en conflit avec le grand office");
            entrance.depth = 5.2f;
            if (ParkPanorama.GateLine(example, entrance, office, out _, out _, out _, out _, out _))
                fault("Témoin de passage · décalage hors emprise d’une entrée courte");
            entrance.depth = 6;
            office[0].x = 7f;
            if (ParkPanorama.GatePost(example, entrance, office, 1.32f, 1, out u, out size))
                fault("Témoin de passage · appui accepté sans espace entre sortie et office");
            if (ParkPanorama.GateLine(example, entrance, office, out _, out _, out _, out _, out _))
                fault("Témoin de passage · portique conservé malgré l’absence de place");
            count += 7;
            return count;
        }
    }
}
#endif
