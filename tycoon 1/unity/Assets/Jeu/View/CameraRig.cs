// La caméra : port de js/view/camera.js. Orthographique, inclinaison et cap fixes ; on glisse, on pince, rien d'autre.
// Les longueurs d'écran sont en points, comme les pixels CSS du web.
using System;
using UnityEngine;

namespace Usine
{
    public sealed class CameraRig
    {
        const double Tilt = 46 * Math.PI / 180, Yaw = -11.5 * Math.PI / 180;
        static readonly double st = Math.Sin(Tilt), ct = Math.Cos(Tilt), sy = Math.Sin(Yaw), cy = Math.Cos(Yaw);

        public struct Place { public double x, z, size; public Place(double x, double z, double size) { this.x = x; this.z = z; this.size = size; } }
        public readonly struct V3 { public readonly double x, y, z; public V3(double x, double y, double z) { this.x = x; this.y = y; this.z = z; } }
        public struct Limits { public double x0, x1, z0, z1; }

        readonly V3[] home; readonly double near;              // ce qui doit tenir à l'écran au départ ; near = demi-petit côté le plus serré, en mètres
        // Ce que les boutons et la feuille cachent, en points ; sheet = la part que Shift décale déjà.
        public (double top, double bottom, double right, double sheet) free;
        Func<V3[]> view; double tight; int snap;                // le sujet suivi, tant qu'on ne touche pas à la carte
        public double x, z, size, vx, vz, width = 1, height = 1, bottom, right;
        public Place? goal;
        public bool moved;
        public Limits bounds = new Limits { x0 = -20, x1 = 20, z0 = -28, z1 = 20 };
        public Matrix4x4 matrix;
        public readonly Vector3 forward = new Vector3((float)(sy * ct), (float)-st, (float)(cy * ct));

        public CameraRig(V3[] home, double near) { this.home = home; this.near = near; size = near; Jump(); }
        public void Jump() { Recentre(); snap = 12; }
        public void Resize(double w, double h) { width = w; height = h; snap = 12; }
        public double Scale => Math.Min(width, height * .8) / (2 * size);                 // points par mètre
        public double Reach => Js.Hypot(width, height / st) / (2 * Scale);
        double Shift => bottom / 2;                             // recentre la carte au-dessus de la feuille

        public void Update()
        {
            double sx = 2 * Scale / width, sh = 2 * Scale / height, far = 160;
            Vector4 Row(double a, double b, double c, double d) => new Vector4((float)a, (float)b, (float)c, (float)d);
            double fx = sy * ct, fy = -st, fz = cy * ct;
            matrix = Matrix4x4.identity;
            matrix.SetRow(0, Row(cy * sx, 0, -sy * sx, -(cy * x - sy * z) * sx - right / width));
            matrix.SetRow(1, Row(sy * st * sh, ct * sh, cy * st * sh, -(sy * st * x + cy * st * z) * sh + Shift / height * 2));
            matrix.SetRow(2, Row(fx / far, fy / far, fz / far, -(fx * x + fz * z) / far));
        }

        public Vector2 Project(double px, double py, double pz)
        {
            double k = Scale, dx = px - x, dz = pz - z;
            return new Vector2((float)((width - right) / 2 + (dx * cy - dz * sy) * k), (float)(height / 2 - (dx * sy * st + py * ct + dz * cy * st) * k - Shift));
        }
        // Point du plan y = h sous le doigt.
        public P2 Ground(double px, double py, double h = 0)
        {
            double k = Scale, a = (px - (width - right) / 2) / k, b = ((height / 2 - py - Shift) / k - h * ct) / st;
            return new P2(x + a * cy + b * sy, z - a * sy + b * cy);
        }
        // Le plus près possible, avec tous ces points dans la partie libre de l'écran : la hauteur compte autant que le sol.
        Place Fit(V3[] points, double near)
        {
            double u0 = 1e9, u1 = -1e9, v0 = 1e9, v1 = -1e9; const double edge = 10;
            foreach (var p in points) { double a = p.x * cy - p.z * sy, b = (p.x * sy + p.z * cy) * st + p.y * ct; u0 = Math.Min(u0, a); u1 = Math.Max(u1, a); v0 = Math.Min(v0, b); v1 = Math.Max(v1, b); }
            double w = Math.Max(60, width - free.right - 2 * edge), h = Math.Max(60, height - free.top - free.bottom - 2 * edge), side = Math.Min(width, height * .8) / 2;
            double s = Js.Clamp(side / Math.Min(w / (u1 - u0), h / (v1 - v0)), near, 46), k = side / s;
            double u = (u0 + u1) / 2, v = ((v0 + v1) / 2 - (free.bottom - free.top - free.sheet) / 2 / k) / st;   // milieu de la partie libre, moins ce que Shift décale déjà
            return new Place(u * cy + v * sy, v * cy - u * sy, s);
        }
        // Suit un sujet tant qu'on ne touche pas à la carte : il peut grandir, la feuille aussi.
        public void Frame(Func<V3[]> points, double near) { view = points; tight = near; vx = vz = 0; moved = true; }
        void ClampToSite() { x = Js.Clamp(x, bounds.x0, bounds.x1); z = Js.Clamp(z, bounds.z0, bounds.z1); }
        public void Pan(double dx, double dy)
        {
            double k = Scale, a = -dx / k, b = dy / k / st;
            x += a * cy + b * sy; z += -a * sy + b * cy;
            goal = null; view = null; moved = true; ClampToSite();
        }
        // Le point sous le doigt reste sous le doigt.
        public void Zoom(double factor, double px, double py)
        {
            var before = Ground(px, py);
            size = Js.Clamp(size / factor, 6.5, 46);
            var after = Ground(px, py);
            x += before.x - after.x; z += before.z - after.z;
            goal = null; view = null; moved = true; ClampToSite();
        }
        public void Fling(double x, double y) { vx = x; vz = y; }
        public void Focus(double px, double pz, double s) { view = null; goal = new Place(px, pz, s); vx = vz = 0; moved = true; }
        public void Recentre() { Frame(() => home, near); moved = false; }
        public void Step(double dt, bool reduced)
        {
            if (view != null) goal = Fit(view(), tight);
            if (goal is Place g)
            {
                if (reduced || snap > 0) { x = g.x; z = g.z; size = g.size; goal = null; if (snap > 0) snap--; return; }
                double k = 1 - Math.Exp(-dt * 7);
                x += (g.x - x) * k; z += (g.z - z) * k; size += (g.size - size) * k;
                if (Js.Hypot(g.x - x, g.z - z) < .02 && Math.Abs(g.size - size) < .02) goal = null;
            }
            else if (Math.Abs(vx) + Math.Abs(vz) > 4)
            {
                Pan(vx * dt, vz * dt);
                double k = Math.Exp(-dt * 6); vx *= k; vz *= k;
            }
        }
    }
}
