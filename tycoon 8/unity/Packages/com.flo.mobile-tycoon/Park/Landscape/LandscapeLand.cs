using System;
using UnityEngine;

namespace MobileTycoon.Park
{
    // The lie of the land: which sector a place belongs to, how high it is, what must stay clear.
    // Relief only rises outside what can be built: buildings, streets and the road stay on flat ground.
    public sealed class LandscapeLand
    {
        public readonly LandscapeSpec spec;
        public readonly Rect area, park;       // everything the camera can ever show; everything that can be built
        readonly ParkSpec site;
        readonly ParkRoad road;
        readonly Rect lot;
        readonly float half;
        readonly float steps;

        public LandscapeLand(LandscapeSpec spec, ParkSpec site, ParkRoad road)
        {
            this.spec = spec;
            this.site = site;
            this.road = road;
            half = site.parking.roadWidth * .5f;
            float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
            foreach (var q in site.zones) { x0 = Mathf.Min(x0, q.x0); x1 = Mathf.Max(x1, q.x1); z0 = Mathf.Min(z0, q.z0); z1 = Mathf.Max(z1, q.z1); }
            var p = site.parking;
            float west = 0, east = 0, south = 0;
            foreach (var l in p.levels) { west = Mathf.Min(west, l.west); east = Mathf.Max(east, l.east); south = Mathf.Min(south, l.South); }
            lot = Rect.MinMaxRect(p.x + west - 3, p.z + south - 3, p.x + east + 3, p.roadZ);
            park = Rect.MinMaxRect(Mathf.Min(x0, lot.xMin), Mathf.Min(z0, lot.yMin), Mathf.Max(x1, lot.xMax), z1);
            // The widest view of ParkGame, in portrait, from any corner of the park.
            float wide = Mathf.Clamp((x1 - x0) * 1.38f, 66, 128), deep = wide / .5625f / Mathf.Sin(46 * Mathf.Deg2Rad);
            float cos = Mathf.Cos(11.5f * Mathf.Deg2Rad), sin = Mathf.Sin(11.5f * Mathf.Deg2Rad);
            float reachX = (wide * cos + deep * sin) * .5f + 4, reachZ = (wide * sin + deep * cos) * .5f + 4;
            area = Rect.MinMaxRect(park.xMin - reachX, p.z - 17 + south - reachZ, park.xMax + reachX, z1 + reachZ);
            steps = .6f;
        }

        public Rect[] Zones => Array.ConvertAll(site.zones, q => Rect.MinMaxRect(q.x0, q.z0, q.x1, q.z1));

        static float Box(float x, float z, Rect r)
        {
            float dx = Mathf.Max(r.xMin - x, x - r.xMax), dz = Mathf.Max(r.yMin - z, z - r.yMax);
            float ox = Mathf.Max(dx, 0), oz = Mathf.Max(dz, 0);
            return Mathf.Sqrt(ox * ox + oz * oz) + Mathf.Min(Mathf.Max(dx, dz), 0);
        }

        public float Road(float x, float z) => road.Distance(x, z) - half;
        public float FromPark(float x, float z) => Box(x, z, park);

        // Metres to the lots themselves: the rectangle around the whole park would leave straight edges in the wild.
        public float FromLots(float x, float z)
        {
            float d = Box(x, z, lot);
            foreach (var q in site.zones) d = Mathf.Min(d, Box(x, z, Rect.MinMaxRect(q.x0, q.z0, q.x1, q.z1)));
            return d;
        }

        // Metres to the nearest place that is, or will be, built, driven or walked on.
        public float FromBuilt(float x, float z)
        {
            float d = Mathf.Min(Road(x, z), Box(x, z, lot));
            foreach (var q in site.zones) d = Mathf.Min(d, Box(x, z, Rect.MinMaxRect(q.x0, q.z0, q.x1, q.z1)));
            return d;
        }

        // Sectors meet along wandering borders, never along a line.
        public SectorSpec Sector(float x, float z)
        {
            float wx = x + 22 * (Dice.Noise(x / 26, z / 26, spec.graine + 1) - .5f), wz = z + 22 * (Dice.Noise(x / 26, z / 26, spec.graine + 2) - .5f);
            SectorSpec best = null;
            float least = float.MaxValue;
            foreach (var s in spec.secteurs)
            {
                float d = ((wx - s.x) * (wx - s.x) + (wz - s.z) * (wz - s.z)) / (s.portee * s.portee);
                if (d < least) { least = d; best = s; }
            }
            return best;
        }

        // How deep in the woods: negative in the open, 0 at the edge. Masses with bays and clearings, never a regular pattern.
        public float Wood(float x, float z)
        {
            float share = Sector(x, z).foret, wide = spec.masse;
            if (share <= 0) return -1;
            float n = .66f * Dice.Noise(x / wide, z / wide, spec.graine + 51) + .26f * Dice.Noise(x / wide * 2.4f, z / wide * 2.4f, spec.graine + 52) + .08f * Dice.Noise(x / 4.5f, z / 4.5f, spec.graine + 53);
            share = Mathf.Clamp(share, .02f, .98f);
            return n - .5f - .088f * Mathf.Log((1 - share) / share);
        }

        public float Height(float x, float z)
        {
            float sum = 0;
            foreach (var q in spec.reliefs)
            {
                var (u, v) = Turned(x - q.x, z - q.z, q.angle);
                float e = Mathf.Sqrt(4 * u * u / (q.largeur * q.largeur) + 4 * v * v / (q.profondeur * q.profondeur));
                if (e >= 1.35f) continue;
                e += .34f * (Dice.Noise(x / 11, z / 11, spec.graine + 5) - .5f);
                float k = Mathf.Clamp01(1 - e);
                sum += q.hauteur * k * k * (3 - 2 * k);
            }
            if (sum == 0) return 0;
            float t = Mathf.Clamp01((FromBuilt(x, z) - 3) / 16);
            return sum * t * t * (3 - 2 * t);
        }

        public Vector3 Normal(float x, float z)
        {
            if (spec.reliefs.Length == 0) return Vector3.up;
            return new Vector3(Height(x - steps, z) - Height(x + steps, z), 2 * steps, Height(x, z - steps) - Height(x, z + steps)).normalized;
        }

        static (float, float) Turned(float x, float z, float angle)
        {
            float a = angle * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return (x * c - z * s, x * s + z * c);
        }

        // Metres to the bank of the nearest pond, salt pan or reserved meadow, negative inside.
        public float Patch(float x, float z, out float tone, bool open = false)
        {
            float best = 99;
            tone = 0;
            foreach (var q in spec.nappes)
            {
                if (q.forme == "prairie" != open) continue;
                var (u, v) = Turned(x - q.x, z - q.z, q.angle);
                float d;
                if (q.forme == "bassin")
                {
                    float dx = Mathf.Abs(u) - q.largeur * .5f + 1, dz = Mathf.Abs(v) - q.profondeur * .5f + 1;
                    d = new Vector2(Mathf.Max(dx, 0), Mathf.Max(dz, 0)).magnitude + Mathf.Min(Mathf.Max(dx, dz), 0) - 1 + .5f * (Dice.Noise(x / 3, z / 3, spec.graine + 9) - .5f);
                }
                else
                {
                    float e = Mathf.Sqrt(4 * u * u / (q.largeur * q.largeur) + 4 * v * v / (q.profondeur * q.profondeur));
                    d = (e - 1) * Mathf.Min(q.largeur, q.profondeur) * .5f + 3.4f * (Dice.Noise(x / 6, z / 6, spec.graine + 9) - .5f);
                }
                if (d < best) { best = d; tone = q.ton; }
            }
            return best;
        }

        public bool Open(float x, float z, float height, float reach)
        {
            foreach (var r in spec.reserves) if ((x - r.x) * (x - r.x) + (z - r.z) * (z - r.z) < (r.rayon + reach) * (r.rayon + reach)) return true;
            if (height > 1.3f)
            {
                foreach (var w in spec.vues)
                {
                    float ux = w.versX - w.x, uz = w.versZ - w.z, n = Mathf.Max(.01f, ux * ux + uz * uz), t = Mathf.Clamp01(((x - w.x) * ux + (z - w.z) * uz) / n);
                    float dx = x - w.x - ux * t, dz = z - w.z - uz * t, room = w.largeur * .5f * (1 + .35f * (Dice.Noise(x / 7, z / 7, spec.graine + 13) - .5f)) + reach;
                    if (dx * dx + dz * dz < room * room) return true;
                }
                if (Patch(x, z, out _, true) < reach) return true;
            }
            return false;
        }

        // How far the open ground wanders into the landscape: the border of a purchase is never a straight line.
        public float Wander(float x, float z)
        {
            float n = Dice.Noise(x / 6.5f, z / 6.5f, spec.graine + 21) * .7f + Dice.Noise(x / 2.7f, z / 2.7f, spec.graine + 22) * .3f;
            return spec.sol.lisiere * Mathf.Clamp01((n - .28f) * 1.7f);
        }
    }
}
