// Vue fixe en plongée : on glisse, on zoome, on ne tourne pas. Aucun des deux gestes n'achète.
// Équivalent de js/view/camera.js : projection orthographique calculée ici, en pixels de l'interface.
using System;

namespace Orbitri
{
    public struct Free { public double X, Y, W, H; public Free(double x, double y, double w, double h) { X = x; Y = y; W = w; H = h; } }

    public sealed class CameraRig
    {
        public const double Pitch = 46 * Math.PI / 180, Yaw = -11.5 * Math.PI / 180;
        public double X, Z = 6, Half = 16, W = 1, H = 1;
        public bool Moved;
        double homeX, homeZ, homeHalf, vx, vz;
        bool going;
        double goX, goZ, goHalf;
        double[] limits = { -12, -7, 8, 26 };
        public readonly V3 R = new V3(Math.Cos(Yaw), 0, Math.Sin(Yaw)), U = new V3(-Math.Sin(Yaw) * Math.Sin(Pitch), Math.Cos(Pitch), Math.Cos(Yaw) * Math.Sin(Pitch)),
            F = new V3(-Math.Sin(Yaw) * Math.Cos(Pitch), -Math.Sin(Pitch), Math.Cos(Yaw) * Math.Cos(Pitch));

        public double Scale => H / (Half * 2);                       // pixels par mètre
        public double Min => 5.2;
        public double Max => Math.Max(36, 21 * H / W);
        public bool Still => !going && vx == 0 && vz == 0;

        public void Size(double w, double h)
        {
            bool first = W == 1;
            W = w; H = h;
            double wide = Math.Max(11.1, Math.Min(13, 7.4 + w * .0055));     // 11,1 m : du four au premier pas de tir, tout ce qui est ouvert au départ
            homeHalf = Math.Max(10.5, Math.Min(24, wide * h / w)); homeX = 2.1; homeZ = 6.6;
            if (w > h) { homeHalf = 13.6; homeX = 1.5; homeZ = 7.2; }
            if (first || !Moved) { Half = homeHalf; X = homeX; Z = homeZ; }
            Clamp();
        }
        public void Bounds(double a, double b, double c, double d) { limits = new[] { a, b, c, d }; }
        public void Clamp()
        {
            Half = Math.Max(Min, Math.Min(Max, Half));
            X = Math.Max(limits[0], Math.Min(limits[2], X)); Z = Math.Max(limits[1], Math.Min(limits[3], Z));
        }
        public void Project(double x, double y, double z, out double px, out double py)
        {
            double k = Scale, dx = x - X, dz = z - Z;
            px = W / 2 + (dx * R.X + dz * R.Z) * k; py = H / 2 - (dx * U.X + y * U.Y + dz * U.Z) * k;
        }
        // rayon passant par un point de l'écran
        public void Ray(double px, double py, out V3 o)
        {
            double k = Scale, a = (px - W / 2) / k, b = (H / 2 - py) / k;
            o = new V3(X + R.X * a + U.X * b - F.X * 80, U.Y * b - F.Y * 80, Z + R.Z * a + U.Z * b - F.Z * 80);
        }
        void Ground(double px, double py, out double x, out double z) { Ray(px, py, out V3 o); double t = -o.Y / F.Y; x = o.X + F.X * t; z = o.Z + F.Z * t; }
        public void Drag(double x0, double y0, double x1, double y1)
        {
            Ground(x0, y0, out double ax, out double az); Ground(x1, y1, out double bx, out double bz);
            X += ax - bx; Z += az - bz; going = false; Moved = true; Clamp();
        }
        public void Zoom(double factor, double px, double py)
        {
            Ground(px, py, out double ax, out double az); Half *= factor; Clamp(); Ground(px, py, out double bx, out double bz);
            X += ax - bx; Z += az - bz; going = false; Moved = true; Clamp();
        }
        public void Nudge(double x, double z) { X += x; Z += z; going = false; Moved = true; Clamp(); }
        public void Throw(double x, double z) { vx = x; vz = z; }
        // cadre un volume dans la partie de l'écran laissée libre par la fiche
        // Les huit coins comptent, hauteur comprise, plus la place du cadran : rien ne passe sous les compteurs ni sous la fiche.
        public void Focus(double[] box, Free free, bool now)
        {
            double bw = box[3] - box[0], bd = box[5] - box[2], need = Math.Max(8.2, Math.Sqrt(bw * bw + bd * bd) * 1.28), a0 = 1e9, a1 = -1e9, b0 = 1e9, b1 = -1e9;
            for (int i = 0; i < 8; i++)
            {
                double x = box[(i & 1) != 0 ? 3 : 0], y = box[(i & 2) != 0 ? 4 : 1], z = box[(i & 4) != 0 ? 5 : 2], a = x * R.X + z * R.Z, b = x * U.X + y * U.Y + z * U.Z;
                a0 = Math.Min(a0, a); a1 = Math.Max(a1, a); b0 = Math.Min(b0, b); b1 = Math.Max(b1, b);
            }
            b1 += .85;
            double near = Math.Max(Min, Math.Min(homeHalf, need * H / Math.Min(free.W * 1.02, free.H * 1.5))), half = Math.Min(Max, Math.Max(near, H / 2 * Math.Max((a1 - a0) / (free.W * .94), (b1 - b0) / (free.H * .96)))), k = H / (half * 2);
            // point du sol qui place le milieu du volume au milieu de la partie libre
            double u = (a0 + a1) / 2 - (free.X + free.W / 2 - W / 2) / k, v = (b0 + b1) / 2 - (H / 2 - free.Y - free.H / 2) / k, det = R.X * U.Z - R.Z * U.X;
            Go((u * U.Z - v * R.Z) / det, (R.X * v - U.X * u) / det, half, now);
        }
        public void Go(double x, double z, double half, bool now)
        {
            vx = vz = 0;
            if (now) { X = x; Z = z; Half = half; going = false; } else { going = true; goX = x; goZ = z; goHalf = half; }
        }
        public void Recenter(bool now) { Moved = false; Go(homeX, homeZ, homeHalf, now); }
        public void Step(double dt)
        {
            if (going)
            {
                double k = 1 - Math.Exp(-dt * 7);
                X += (goX - X) * k; Z += (goZ - Z) * k; Half += (goHalf - Half) * k;
                if ((goX - X) * (goX - X) + (goZ - Z) * (goZ - Z) < .0001 && Math.Abs(goHalf - Half) < .01) going = false;
            }
            else if (Math.Abs(vx) + Math.Abs(vz) > .05)
            {
                X += vx * dt; Z += vz * dt;
                double f = Math.Exp(-dt * 5); vx *= f; vz *= f; Clamp();
            }
        }
    }
}
