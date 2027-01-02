// Le kit de formes : port de js/view/kit.js. Tout le décor est bâti ici, à l'exécution, sans fichier de modèle.
// Arêtes toujours cassées, peu de couleurs par objet, volumes francs.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Usine
{
    public static class Tone
    {
        public static Color Rgb(string h) => new Color(Hex(h, 1), Hex(h, 3), Hex(h, 5));
        static float Hex(string h, int i) => Convert.ToInt32(h.Substring(i, 2), 16) / 255f;
        public static Color Mix(Color a, Color b, float t) => new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t);
        public static Color Mix(string a, string b, float t) => Mix(Rgb(a), Rgb(b), t);
    }

    // Matière : tint = prend la couleur de l'instance, glow = lumineux, gloss = brillant, sway = feuillage.
    public sealed class Shape
    {
        struct Point { public double x, y, z, nx, ny, nz; public Color color; public Vector4 mat; }
        [StructLayout(LayoutKind.Sequential)] struct Packed { public float x, y, z; public uint normal, color, mat; }
        static readonly VertexAttributeDescriptor[] Format =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4)
        };

        readonly List<Point> v = new List<Point>();
        readonly List<int> i = new List<int>();
        Color color = Color.white; Vector4 mat;
        double ox, oy, oz, c = 1, s;

        public Shape Paint(string hex, double tint = 0, double glow = 0, double gloss = 0, double sway = 0) => Paint(hex == null ? Color.white : Tone.Rgb(hex), tint, glow, gloss, sway);
        public Shape Paint(Color value, double tint = 0, double glow = 0, double gloss = 0, double sway = 0)
        {
            color = value; mat = new Vector4((float)tint, (float)glow, (float)gloss, (float)sway);
            return this;
        }
        // Repère local : tout ce qui suit est posé en (x, y, z), tourné de « turn » radians.
        public Shape At(double x = 0, double y = 0, double z = 0, double turn = 0) { ox = x; oy = y; oz = z; c = Math.Cos(turn); s = Math.Sin(turn); return this; }

        static double Len(double a, double b, double d = 0) => Math.Sqrt(a * a + b * b + d * d);

        int Vertex(double x, double y, double z, double nx, double ny, double nz)
        {
            double l = Len(nx, ny, nz); if (l == 0) l = 1;
            nx /= l; ny /= l; nz /= l;
            v.Add(new Point { x = ox + x * c - z * s, y = oy + y, z = oz + x * s + z * c, nx = nx * c - nz * s, ny = ny, nz = nx * s + nz * c, color = color, mat = mat });
            return v.Count - 1;
        }
        int Vertex(in (double x, double y, double z) p, double nx, double ny, double nz) => Vertex(p.x, p.y, p.z, nx, ny, nz);
        // Cases au sol (de « cell » mètres) couvertes par ce qui se trouve à hauteur de voiture : lu par l'épreuve.
        internal HashSet<(int, int)> Footprint(double cell)
        {
            var set = new HashSet<(int, int)>();
            for (int k = 0; k < i.Count; k += 3)
            {
                Point a = v[i[k]], b = v[i[k + 1]], d = v[i[k + 2]]; if (Math.Min(a.y, Math.Min(b.y, d.y)) > 1.6 || Math.Max(a.y, Math.Max(b.y, d.y)) < .1) continue;
                double side = Math.Max(Js.Hypot(a.x - b.x, a.z - b.z), Math.Max(Js.Hypot(a.x - d.x, a.z - d.z), Js.Hypot(b.x - d.x, b.z - d.z))); int n = Math.Max(1, (int)Math.Ceiling(side / (cell * .75)));
                for (int p = 0; p <= n; p++) for (int q = 0; p + q <= n; q++) { double u = (double)p / n, w = (double)q / n, r = 1 - u - w; set.Add(((int)Math.Floor((a.x * r + b.x * u + d.x * w) / cell), (int)Math.Floor((a.z * r + b.z * u + d.z * w) / cell))); }
            }
            return set;
        }
        void Quad(int a, int b, int d, int e) { i.Add(a); i.Add(b); i.Add(d); i.Add(a); i.Add(d); i.Add(e); }
        void Tri(int a, int b, int d) { i.Add(a); i.Add(b); i.Add(d); }

        public Shape Face((double x, double y, double z) n, params (double x, double y, double z)[] points)
        {
            int first = v.Count;
            foreach (var p in points) Vertex(p, n.x, n.y, n.z);
            for (int k = 2; k < points.Length; k++) Tri(first, first + k - 1, first + k);
            return this;
        }
        public Shape Flat(params (double x, double y, double z)[] points) => Face((0, 1, 0), points);

        // Boîte centrée au sol (x, z), base en y, arêtes cassées de b.
        public Shape Box(double x, double y, double z, double w, double h, double d, double b = .05)
        {
            b = Math.Min(Math.Min(b, w * .45), Math.Min(h * .45, d * .45));
            double X = w / 2, Y = h / 2, Z = d / 2, cy = y + h / 2;
            var id = new int[8, 3]; int n = 0;
            for (int sx = -1; sx <= 1; sx += 2) for (int sy = -1; sy <= 1; sy += 2) for (int sz = -1; sz <= 1; sz += 2, n++)
                for (int k = 0; k < 3; k++)
                    id[n, k] = Vertex(x + sx * (X - (k == 0 ? 0 : b)), cy + sy * (Y - (k == 1 ? 0 : b)), z + sz * (Z - (k == 2 ? 0 : b)), k == 0 ? sx : 0, k == 1 ? sy : 0, k == 2 ? sz : 0);
            int A(int sx, int sy, int sz, int k) => id[(sx > 0 ? 4 : 0) + (sy > 0 ? 2 : 0) + (sz > 0 ? 1 : 0), k];
            for (int q = -1; q <= 1; q += 2)
            {
                Quad(A(q, -1, -1, 0), A(q, 1, -1, 0), A(q, 1, 1, 0), A(q, -1, 1, 0));
                Quad(A(-1, q, -1, 1), A(1, q, -1, 1), A(1, q, 1, 1), A(-1, q, 1, 1));
                Quad(A(-1, -1, q, 2), A(1, -1, q, 2), A(1, 1, q, 2), A(-1, 1, q, 2));
                for (int t = -1; t <= 1; t += 2)
                {
                    Quad(A(q, t, -1, 0), A(q, t, 1, 0), A(q, t, 1, 1), A(q, t, -1, 1));
                    Quad(A(q, -1, t, 0), A(q, 1, t, 0), A(q, 1, t, 2), A(q, -1, t, 2));
                    Quad(A(-1, q, t, 1), A(1, q, t, 1), A(1, q, t, 2), A(-1, q, t, 2));
                    for (int r = -1; r <= 1; r += 2) Tri(A(q, t, r, 0), A(q, t, r, 1), A(q, t, r, 2));
                }
            }
            return this;
        }
        // Tronc de pyramide : cabines, trémies, socles.
        public Shape Frustum(double x, double y, double z, double w, double d, double h, double tw, double td, double sx = 0)
        {
            (double, double, double)[] Ring(double cx, double cy, double a, double b) => new[] { (cx - a / 2, cy, z - b / 2), (cx + a / 2, cy, z - b / 2), (cx + a / 2, cy, z + b / 2), (cx - a / 2, cy, z + b / 2) };
            var lo = Ring(x, y, w, d); var hi = Ring(x + sx, y + h, tw, td);
            var n = new (double, double, double)[] { (0, (d - td) / 2, -h), (h, (w - tw) / 2 - sx, 0), (0, (d - td) / 2, h), (-h, (w - tw) / 2 + sx, 0) };
            for (int k = 0; k < 4; k++) { int j = (k + 1) % 4; Face(n[k], lo[k], lo[j], hi[j], hi[k]); }
            return Face((0, 1, 0), hi);
        }
        // Cylindre vertical ; r2 donne un cône.
        public Shape Cylinder(double x, double y, double z, double r, double h, int n = 14, double r2 = -1, bool cap = true)
        {
            if (r2 < 0) r2 = r;
            int a = v.Count; double slope = (r - r2) / h;
            for (int k = 0; k <= n; k++) { double t = (double)k / n * Math.PI * 2, co = Math.Cos(t), si = Math.Sin(t); Vertex(x + co * r, y, z + si * r, co, slope, si); Vertex(x + co * r2, y + h, z + si * r2, co, slope, si); }
            for (int k = 0; k < n; k++) Quad(a + k * 2, a + k * 2 + 1, a + k * 2 + 3, a + k * 2 + 2);
            if (cap && r2 > .001) Disc(x, y + h, z, r2, n);
            return this;
        }
        public Shape Disc(double x, double y, double z, double r, int n = 14)
        {
            int m = Vertex(x, y, z, 0, 1, 0);
            for (int k = 0; k <= n; k++) { double t = (double)k / n * Math.PI * 2; Vertex(x + Math.Cos(t) * r, y, z + Math.Sin(t) * r, 0, 1, 0); }
            for (int k = 0; k < n; k++) Tri(m, m + 1 + k, m + 2 + k);
            return this;
        }
        // Cylindre couché : axis 'z' (roues) ou 'x' (rouleaux).
        public Shape Roll(double x, double y, double z, double r, double w, char axis = 'z', int n = 16, bool cap = true)
        {
            bool az = axis == 'z';
            (double, double, double) Put(double a, double b, double d) => az ? (x + a, y + b, z + d) : (x + d, y + b, z + a);
            int ring = v.Count;
            for (int k = 0; k <= n; k++)
            {
                double t = (double)k / n * Math.PI * 2, co = Math.Cos(t), si = Math.Sin(t);
                for (int e = -1; e <= 1; e += 2) Vertex(Put(co * r, si * r, e * w / 2), az ? co : 0, si, az ? 0 : co);
            }
            for (int k = 0; k < n; k++) Quad(ring + k * 2, ring + k * 2 + 1, ring + k * 2 + 3, ring + k * 2 + 2);
            if (cap) for (int e = -1; e <= 1; e += 2)
            {
                var f = new (double, double, double)[n];
                for (int k = 0; k < n; k++) { double t = (double)k / n * Math.PI * 2; f[k] = Put(Math.Cos(t) * r, Math.Sin(t) * r, e * w / 2); }
                Face(az ? (0, 0, e) : (e, 0, 0), f);
            }
            return this;
        }
        public Shape Sphere(double x, double y, double z, double r, double ry, int n = 10, double from = 0, double to = Math.PI)
        {
            int rows = Math.Max(4, n >> 1), g = v.Count;
            for (int j = 0; j <= rows; j++)
            {
                double p = from + (to - from) * (1 - (double)j / rows), sp = Math.Sin(p), cp = Math.Cos(p);
                for (int k = 0; k <= n; k++) { double t = (double)k / n * Math.PI * 2, a = Math.Cos(t) * sp, b = Math.Sin(t) * sp; Vertex(x + a * r, y + cp * ry, z + b * r, a / r, cp / ry, b / r); }
            }
            for (int j = 0; j < rows; j++) for (int k = 0; k < n; k++) { int a = g + j * (n + 1) + k, b = a + n + 1; Quad(a, a + 1, b + 1, b); }
            return this;
        }
        // Colline : profil en cloche, teintée du pied au sommet, posée sur le sol plat.
        public Shape Hill(double x, double z, double r, double h, Color foot, Color top)
        {
            const int n = 30, rows = 7; int g = v.Count;
            for (int j = 0; j <= rows; j++)
            {
                double q = (double)j / rows, y = h * (1 + Math.Cos(Math.PI * q)) / 2, slope = h * Math.PI / (2 * r) * Math.Sin(Math.PI * q);
                Paint(Tone.Mix(top, foot, (float)Math.Min(1, q * q * 1.25)));
                for (int k = 0; k <= n; k++) { double t = (double)k / n * Math.PI * 2, co = Math.Cos(t), si = Math.Sin(t); Vertex(x + co * q * r, y, z + si * q * r, co * slope, 1, si * slope); }
            }
            for (int j = 0; j < rows; j++) for (int k = 0; k < n; k++) { int a = g + j * (n + 1) + k, b = a + n + 1; Quad(a, a + 1, b + 1, b); }
            return this;
        }
        // Profil (x, y) extrudé en largeur, chanfreiné : coques de voiture. smooth adoucit les arêtes du profil.
        public Shape Extrude((double x, double y)[] o, double half, double bevel = .06, double z = 0, bool smooth = false)
        {
            int n = o.Length; double cx = 0, cy = 0, area = 0;
            foreach (var p in o) { cx += p.x / n; cy += p.y / n; }
            for (int k = 0; k < n; k++) { var a = o[k]; var b = o[(k + 1) % n]; area += a.x * b.y - b.x * a.y; }
            int dir = area > 0 ? 1 : -1;
            (double x, double y) Normal(int k) { var a = o[k]; var b = o[(k + 1) % n]; return ((b.y - a.y) * dir, -(b.x - a.x) * dir); }
            (double x, double y) Corner(int k)
            {
                var a = Normal((k + n - 1) % n); var b = Normal(k); double la = Len(a.x, a.y), lb = Len(b.x, b.y); if (la == 0) la = 1; if (lb == 0) lb = 1;
                return (a.x / la + b.x / lb, a.y / la + b.y / lb);
            }
            var inner = new (double x, double y)[n];
            for (int k = 0; k < n; k++) { var q = Corner(k); double l = Len(q.x, q.y); if (l == 0) l = 1; inner[k] = (o[k].x - q.x / l * bevel, o[k].y - q.y / l * bevel); }
            for (int k = 0; k < n; k++)
            {
                int j = (k + 1) % n; var a = o[k]; var b = o[j]; var e = Normal(k); if (Len(e.x, e.y) < 1e-6) continue;
                var na = smooth ? Corner(k) : e; var nb = smooth ? Corner(j) : e; double w = half - bevel;
                Quad(Vertex(a.x, a.y, z - w, na.x, na.y, 0), Vertex(b.x, b.y, z - w, nb.x, nb.y, 0), Vertex(b.x, b.y, z + w, nb.x, nb.y, 0), Vertex(a.x, a.y, z + w, na.x, na.y, 0));
                for (int q = -1; q <= 1; q += 2)
                {
                    double ln = Len(na.x, na.y), lm = Len(nb.x, nb.y);
                    Quad(Vertex(a.x, a.y, z + q * w, na.x, na.y, q * ln * .35), Vertex(b.x, b.y, z + q * w, nb.x, nb.y, q * lm * .35),
                        Vertex(inner[j].x, inner[j].y, z + q * half, nb.x * .35, nb.y * .35, q * lm), Vertex(inner[k].x, inner[k].y, z + q * half, na.x * .35, na.y * .35, q * ln));
                }
            }
            for (int q = -1; q <= 1; q += 2)
            {
                int m = Vertex(cx, cy, z + q * half, 0, 0, q);
                foreach (var p in inner) Vertex(p.x, p.y, z + q * half, 0, 0, q);
                for (int k = 0; k < n; k++) Tri(m, m + 1 + k, m + 1 + (k + 1) % n);
            }
            return this;
        }
        // Ruban au sol le long d'un tracé : voies, allées, marquages.
        public Shape Ribbon(Line line, double width, double y) => Ribbon(line, width, y, 0, line.length);
        public Shape Ribbon(Line line, double width, double y, double from, double to)
        {
            int first = v.Count;
            void Add(double d) { var p = line.Point(d); var q = line.Dir(d, .12); Vertex(p.x + q.z * width / 2, y, p.z - q.x * width / 2, 0, 1, 0); Vertex(p.x - q.z * width / 2, y, p.z + q.x * width / 2, 0, 1, 0); }
            Add(from); foreach (double d in line.at) if (d > from + .02 && d < to - .02) Add(d); Add(to);
            for (int k = first + 2; k < v.Count; k += 2) Quad(k - 2, k - 1, k + 1, k);
            return this;
        }
        public Shape Dashes(Line line, double width, double y, double on, double off) { for (double d = off / 2; d + on < line.length; d += on + off) Ribbon(line, width, y, d, d + on); return this; }
        // Dalle à coins ronds, vue de dessus.
        public Shape Slab(double x0, double z0, double x1, double z1, double y, double h, double r = .6)
        {
            r = Math.Min(r, Math.Min((x1 - x0) / 2, (z1 - z0) / 2));
            var e = new List<(double x, double z, double a, double b)>();
            foreach (var (cx, cz, a) in new[] { (x1 - r, z1 - r, 0), (x0 + r, z1 - r, 1), (x0 + r, z0 + r, 2), (x1 - r, z0 + r, 3) })
                for (int k = 0; k <= 5; k++) { double t = (a + k / 5.0) * Math.PI / 2; e.Add((cx + Math.Cos(t) * r, cz + Math.Sin(t) * r, Math.Cos(t), Math.Sin(t))); }
            Face((0, 1, 0), e.ConvertAll(q => (q.x, y + h, q.z)).ToArray());
            if (h > 0) for (int k = 0; k < e.Count; k++)
            {
                var a = e[k]; var b = e[(k + 1) % e.Count];
                Quad(Vertex(a.x, y, a.z, a.a, 0, a.b), Vertex(b.x, y, b.z, b.a, 0, b.b), Vertex(b.x, y + h, b.z, b.a, 0, b.b), Vertex(a.x, y + h, a.z, a.a, 0, a.b));
            }
            return this;
        }
        // Poutre entre deux points quelconques.
        public Shape Beam((double x, double y, double z) a, (double x, double y, double z) b, double w)
        {
            double fx = b.x - a.x, fy = b.y - a.y, fz = b.z - a.z, l = Len(fx, fy, fz); fx /= l; fy /= l; fz /= l;
            double ux = Math.Abs(fy) > .9 ? 1 : 0, uy = 1 - ux;
            double rx = -fz * uy, ry = fz * ux, rz = fx * uy - fy * ux, q = Len(rx, ry, rz); rx /= q; ry /= q; rz /= q;
            double tx = ry * fz - rz * fy, ty = rz * fx - rx * fz, tz = rx * fy - ry * fx, k = w / 2;
            (double, double, double) C((double x, double y, double z) p, int s1, int v1) => (p.x + rx * k * s1 + tx * k * v1, p.y + ry * k * s1 + ty * k * v1, p.z + rz * k * s1 + tz * k * v1);
            var ring = new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) };
            for (int j = 0; j < 4; j++)
            {
                var (s0, v0) = ring[j]; var (m, n) = ring[(j + 1) % 4];
                Face((rx * (s0 + m) + tx * (v0 + n), ry * (s0 + m) + ty * (v0 + n), rz * (s0 + m) + tz * (v0 + n)), C(a, s0, v0), C(a, m, n), C(b, m, n), C(b, s0, v0));
            }
            Face((fx, fy, fz), C(b, -1, -1), C(b, 1, -1), C(b, 1, 1), C(b, -1, 1));
            return Face((-fx, -fy, -fz), C(a, -1, -1), C(a, 1, -1), C(a, 1, 1), C(a, -1, 1));
        }

        static uint S8(double x) => (uint)(byte)(sbyte)Js.Round(x * 127);
        static uint U8(float x) => (uint)Js.Round(Math.Min(1.0, x) * 255);
        static uint Four(uint a, uint b, uint d, uint e) => a | b << 8 | d << 16 | e << 24;

        public Mesh Pack()
        {
            var p = new Packed[v.Count];
            for (int k = 0; k < p.Length; k++)
            {
                var q = v[k];
                p[k] = new Packed { x = (float)q.x, y = (float)q.y, z = (float)q.z, normal = Four(S8(q.nx), S8(q.ny), S8(q.nz), 0), color = Four(U8(q.color.r), U8(q.color.g), U8(q.color.b), 255), mat = Four(U8(q.mat.x), U8(q.mat.y), U8(q.mat.z), U8(q.mat.w)) };
            }
            var mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            const MeshUpdateFlags quick = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices;
            mesh.SetVertexBufferParams(p.Length, Format); mesh.SetVertexBufferData(p, 0, 0, p.Length, 0, quick);
            mesh.SetIndexBufferParams(i.Count, IndexFormat.UInt32); mesh.SetIndexBufferData(i, 0, 0, i.Count, quick);
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, i.Count), quick);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1000);
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
