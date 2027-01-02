using System;
using System.Collections.Generic;

namespace Vallee
{
    // La composition du paysage : des forêts denses, leurs lisières, des clairières, des rochers groupés et des sommets au loin.
    // Elle ne touche à aucune règle. Traduite de js/view/paysage.js : Tests/ compare les deux arbre par arbre.
    public static class Paysage
    {
        static double Rnd(double n, double k) { double v = Math.Sin(n * 127.1 + k * 311.7) * 43758.5453; return v - Math.Floor(v); }
        // De grandes taches lentes : une essence domine par massif, et la hauteur ondule d'un bout à l'autre de la vallée.
        public static double Patch(double x, double z) => (Math.Sin(x * .11 + 1.3) + Math.Sin(z * .13 + x * .05) + Math.Sin((x + z) * .071 + 4)) / 3;
        static double Swell(double x, double z) => (Math.Sin(x * .19 + z * .07 + 2) + Math.Sin(z * .23 - x * .06)) / 2;

        // Clairières : centre, demi-axes, angle. Placées là où la vue s'arrête : près de l'entrée, entre deux rues, au bord de la vallée.
        public static readonly double[][] GLADES = {
            new[] { -27.0, -3.0, 7.0, 3.6, .2 }, new[] { 22.0, -2.2, 5.5, 2.4, -.1 }, new[] { 9.4, -19.4, 2.6, 2.0, 0.0 }, new[] { -28.0, -24.0, 7.0, 5.0, .5 }, new[] { 30.0, -25.0, 8.0, 5.5, -.3 }, new[] { -45.0, 8.0, 6.5, 8.0, .2 }, new[] { -53.0, 33.0, 7.0, 9.0, -.3 }, new[] { 67.0, 6.0, 7.5, 6.0, .4 },
            new[] { 19.5, 37.5, 5.5, 2.3, .1 }, new[] { 57.0, 36.0, 8.0, 5.5, -.4 }, new[] { -52.0, 56.0, 8.0, 6.0, .5 }, new[] { -18.0, 68.0, 11.0, 5.0, .1 }, new[] { 27.0, 70.0, 10.0, 5.5, -.2 }, new[] { 66.0, 62.0, 9.0, 7.0, .3 }, new[] { -72.0, 12.0, 8.0, 7.0, 0.0 }, new[] { -76.0, 70.0, 9.0, 7.0, .4 }, new[] { 90.0, 30.0, 9.0, 12.0, .2 },
            new[] { 84.0, -14.0, 9.0, 6.0, -.3 }, new[] { 44.0, -52.0, 11.0, 7.0, .2 }, new[] { -44.0, -55.0, 10.0, 7.0, -.2 }, new[] { 0.0, -70.0, 14.0, 6.0, 0.0 }, new[] { 74.0, -60.0, 9.0, 8.0, .5 }, new[] { -82.0, -34.0, 9.0, 9.0, .2 }, new[] { 108.0, 70.0, 10.0, 9.0, 0.0 }, new[] { -98.0, 42.0, 8.0, 10.0, .1 }, new[] { 116.0, -34.0, 9.0, 8.0, 0.0 }
        };
        // Repères rocheux au bord des clairières : centre, hauteur du grand rocher, nombre de blocs autour.
        public static readonly double[][] CRAGS = {
            new[] { -31.5, -1.2, 2.5, 5.0 }, new[] { 25.6, -.6, 1.7, 4.0 }, new[] { 11.0, -19.0, 1.1, 3.0 }, new[] { -24.0, -28.0, 3.2, 6.0 }, new[] { 35.0, -22.0, 3.6, 7.0 }, new[] { -50.0, 12.0, 4.2, 7.0 }, new[] { -50.0, 41.0, 3.8, 6.0 }, new[] { 72.0, 10.0, 4.6, 7.0 }, new[] { 22.6, 38.0, 1.9, 4.0 }, new[] { 62.0, 40.0, 4.0, 6.0 },
            new[] { -46.0, 60.0, 4.4, 7.0 }, new[] { -9.0, 71.0, 4.8, 7.0 }, new[] { 34.0, 73.0, 4.4, 6.0 }, new[] { 73.0, 66.0, 5.0, 8.0 }, new[] { -78.0, 18.0, 5.0, 7.0 }, new[] { -70.0, 76.0, 5.5, 7.0 }, new[] { 96.0, 40.0, 5.0, 8.0 }, new[] { 90.0, -18.0, 4.4, 6.0 }, new[] { 36.0, -50.0, 4.4, 7.0 }, new[] { -40.0, -55.0, 4.2, 6.0 }, new[] { 10.0, -74.0, 4.0, 6.0 }, new[] { -88.0, -28.0, 5.0, 7.0 }
        };
        public struct Peak { public double x, z, w, h; }
        // Des rangs de sommets au nord, de plus en plus hauts, qui laissent passer la forêt entre eux.
        public static readonly List<Peak> PEAKS = Range();
        static List<Peak> Range()
        {
            var all = new List<Peak>();
            foreach (var (z, step, w, h) in new[] { (91.0, 17.0, 9.0, 5.5), (103.0, 12.0, 13.0, 8.5), (116.0, 12.0, 16.0, 12.0), (131.0, 13.0, 20.0, 16.0), (147.0, 15.0, 24.0, 20.0) })
                for (double x = -150; x < 170; x += step)
                {
                    int n = 900 + all.Count;
                    if (z < 95 && Rnd(n, 41) < .4) continue;        // le premier rang ne garde que ses sommets de l'ouest
                    double k = .8 + Rnd(n, 42) * .45;
                    all.Add(new Peak { x = x + (Rnd(n, 43) - .5) * 8, z = z + (Rnd(n, 44) - .5) * 7, w = w * k, h = h * k * (.85 + Rnd(n, 45) * .3) });
                }
            return all;
        }

        // Moins de 1 : dans une clairière ; juste au-delà : sa lisière.
        public static double Glade(double x, double z)
        {
            double best = 9;
            foreach (var g in GLADES)
            {
                double c = Math.Cos(g[4]), s = Math.Sin(g[4]), dx = x - g[0], dz = z - g[1], a = (dx * c + dz * s) / g[2], b = (dz * c - dx * s) / g[3];
                best = Math.Min(best, Math.Sqrt(a * a + b * b));
            }
            return best + Patch(x * 3, z * 3) * .14;
        }
        static bool Rocky(double x, double z)
        {
            foreach (var c in CRAGS) if (Js.Hypot(x - c[0], z - c[1]) < c[2] * .62 + .9) return true;
            foreach (var p in PEAKS) if (Js.Hypot(x - p.x, z - p.z) < p.w * .43) return true;
            return false;
        }

        // zone : 0 clairière, 1 lisière, 2 forêt.
        public struct Plant { public string k; public double size; public int zone; }
        // Ce qui pousse en ce point de la grille : une essence et sa taille, ou rien.
        public static Plant? Grow(double x, double z, double n)
        {
            if (Rocky(x, z)) return null;
            double r = Rnd(n, 6), q = Rnd(n, 7), g = Glade(x, z), p = Patch(x, z);
            if (g < .84) return r < .07 ? new Plant { k = "foret-c", size = .2 + q * .16, zone = 0 } : (Plant?)null;
            string first = p > .22 ? "foret-b" : p < -.22 ? "foret-c" : "foret-a", other = p > .22 || p < -.22 ? "foret-a" : "foret-b", k = r < .8 ? first : other;
            if (g < 1.3) return q < .16 ? (Plant?)null : new Plant { k = k, size = .34 + (g - .84) * .95 + q * .12, zone = 1 };
            return new Plant { k = k, size = .92 + Swell(x, z) * .2 + q * .12, zone = 2 };
        }
        public struct Thing { public double x, z, h, a; public string k; }
        // Les repères rocheux : le grand rocher, ses blocs d'un même côté, et quelques jeunes sapins à son pied.
        public static List<Thing> Crags()
        {
            var all = new List<Thing>();
            for (int i = 0; i < CRAGS.Length; i++)
            {
                double x = CRAGS[i][0], z = CRAGS[i][1], h = CRAGS[i][2], n = CRAGS[i][3], side = Rnd(i, 61) * 2 * Math.PI;
                all.Add(new Thing { x = x, z = z, h = h, k = "massif", a = Rnd(i, 62) * 6 });
                for (int j = 0; j < n; j++)
                {
                    double a = side + (j / n - .5) * 3.4 + (Rnd(i * 9 + j, 63) - .5) * .5, d = h * (.52 + Rnd(i * 9 + j, 64) * .4) + .35;
                    all.Add(new Thing { x = x + Math.Cos(a) * d * 1.2, z = z + Math.Sin(a) * d, h = h * (.16 + Rnd(i * 9 + j, 65) * .26), k = "bloc", a = j * 1.9 });
                }
                for (int j = 0; j < 3; j++) { double a = side + Math.PI + (j - 1) * .75, d = h * .62 + .7; all.Add(new Thing { x = x + Math.Cos(a) * d, z = z + Math.Sin(a) * d, h = .8 + Rnd(i * 9 + j, 66) * 1.1, k = j == 1 ? "foret-b" : "foret-a", a = j }); }
            }
            return all;
        }
    }
}
