using System;
using System.Collections.Generic;
using UnityEngine;

namespace MobileTycoon.Park
{
    public struct Plant
    {
        public int model, group, member;
        public float x, z, turn, size;
        public bool seam;        // grows only along the border of what has been bought
    }

    public sealed class PlantGroup
    {
        public string id, sector, recipe;
        public float x, z, turn, radius;
        public uint seed;
        public bool hand;
        public readonly List<Plant> members = new List<Plant>();    // around the middle of the group, before it is turned
    }

    // Groves, lone trees, outcrops and undergrowth, from Paysage.json. Each cell of the map draws its own dice, and a
    // conflict is settled between the two neighbours only: moving a grove or tuning a sector leaves the rest where it was.
    public sealed class LandscapePlan
    {
        public readonly LandscapeLand land;
        public readonly LandscapeModel[] models;
        public readonly List<PlantGroup> groups = new List<PlantGroup>();
        public readonly List<Plant> plants = new List<Plant>();
        readonly LandscapeSpec spec;
        readonly Dictionary<string, int> index = new Dictionary<string, int>();
        readonly Dictionary<long, int> standing = new Dictionary<long, int>();
        readonly Dictionary<string, EditSpec> edits = new Dictionary<string, EditSpec>();

        public LandscapePlan(LandscapeLand land, LandscapeModel[] models)
        {
            this.land = land;
            this.models = models;
            spec = land.spec;
            for (int i = 0; i < models.Length; i++) index[models[i].key] = i;
            spec.Validate(index.Keys);
            foreach (var e in spec.retouches) edits[e.id] = e;
            Compose();
            Settle();
            Seams();
        }

        // One plant of a group, unless it gave way to a neighbour, a street or a pond.
        public bool Stands(int group, int member) => standing.ContainsKey(((long)group << 32) | (uint)member);
        public Plant At(int group, int member) => plants[standing[((long)group << 32) | (uint)member]];
        public LandscapeModel Model(in Plant p) => models[p.model];

        int Pick(PickSpec[] list, ref Dice dice, out float scale)
        {
            scale = 1;
            float sum = 0;
            foreach (var p in list) sum += p.poids;
            float at = dice.Next() * sum;
            foreach (var p in list) { at -= p.poids; if (at <= 0) { scale = p.taille; return index[p.m]; } }
            if (list.Length == 0) return -1;
            scale = list[^1].taille;
            return index[list[^1].m];
        }

        // ------------------------------------------------------------ groups
        void Compose()
        {
            float cell = spec.maille;
            var a = land.area;
            for (int iz = Mathf.FloorToInt(a.yMin / cell); iz * cell < a.yMax; iz++)
                for (int ix = Mathf.FloorToInt(a.xMin / cell); ix * cell < a.xMax; ix++)
                {
                    uint seed = Dice.Cell(spec.graine, 1, ix, iz);
                    var dice = new Dice(seed);
                    float x = (ix + dice.Next(.12f, .88f)) * cell, z = (iz + dice.Next(.12f, .88f)) * cell, chance = dice.Next(), size = dice.Next();
                    var s = land.Sector(x, z);
                    // Groves gather and thin out over fifty metres: some places are dense, others breathe.
                    float gather = .55f + .9f * Dice.Noise(x / 48, z / 48, spec.graine + 3);
                    if (chance < s.couverture * gather && s.recettes.Length > 0)
                    {
                        float at = dice.Next();
                        var r = Recipe(s, at, false);
                        // Two rare groups never touch: the cell with the lower draw takes an ordinary recipe instead.
                        for (int k = 0; r.rare && k < 9; k++)
                            if (k != 4 && Drawn(ix + k % 3 - 1, iz + k / 3 - 1, out uint other).rare && other > seed) r = Recipe(s, at, true);
                        Add("B" + ix + "/" + iz, s, r, x, z, s.angle + dice.Next(-28, 28), Mathf.Lerp(r.rayonMin, r.rayonMax, size * size), seed, false);
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        // Lone trees and stones link the groves without filling the openings.
                        uint own = Dice.Cell(spec.graine, 2 + k, ix, iz);
                        var d = new Dice(own);
                        float sx = (ix + d.Next()) * cell, sz = (iz + d.Next()) * cell;
                        var q = land.Sector(sx, sz);
                        if (d.Next() >= q.isole || q.isoles.Length == 0) continue;
                        int m = Pick(q.isoles, ref d, out float scale);
                        var g = new PlantGroup { id = "S" + ix + "/" + iz + (k == 0 ? "a" : "b"), sector = q.id, recipe = "", x = sx, z = sz, seed = own, radius = models[m].spread };
                        g.members.Add(new Plant { model = m, turn = d.Next(0, 360), size = scale * d.Next(q.tailleMin, q.tailleMax) });
                        Keep(g);
                    }
                }
            foreach (var h in spec.poses)
            {
                uint seed = Dice.Mix((uint)h.graine + 0x51ed270b);
                var s = Array.Find(spec.secteurs, q => q.id == h.secteur) ?? land.Sector(h.x, h.z);
                if (string.IsNullOrEmpty(h.m)) { Add(h.id, s, spec.Recipe(h.recette), h.x, h.z, h.r, h.rayon, h.graine == 0 ? seed : (uint)h.graine, true); continue; }
                var g = new PlantGroup { id = h.id, sector = s.id, recipe = "", x = h.x, z = h.z, seed = seed, radius = models[index[h.m]].spread, hand = true, turn = h.r };
                g.members.Add(new Plant { model = index[h.m], size = h.s });
                Keep(g);
            }
        }

        RecipeSpec Recipe(SectorSpec s, float at, bool common)
        {
            float sum = 0;
            RecipeSpec last = null;
            foreach (var p in s.recettes) if (!common || !spec.Recipe(p.m).rare) sum += p.poids;
            at *= sum;
            foreach (var p in s.recettes)
            {
                var r = spec.Recipe(p.m);
                if (common && r.rare) continue;
                last = r;
                if ((at -= p.poids) <= 0) break;
            }
            return last ?? spec.Recipe(s.recettes[0].m);
        }

        // What a neighbouring cell would like to grow, before any conflict: same dice, same order as Compose.
        RecipeSpec Drawn(int ix, int iz, out uint seed)
        {
            seed = Dice.Cell(spec.graine, 1, ix, iz);
            var dice = new Dice(seed);
            float x = (ix + dice.Next(.12f, .88f)) * spec.maille, z = (iz + dice.Next(.12f, .88f)) * spec.maille;
            dice.Next(); dice.Next();
            var s = land.Sector(x, z);
            return s.recettes.Length == 0 ? new RecipeSpec() : Recipe(s, dice.Next(), false);
        }

        void Keep(PlantGroup g)
        {
            if (edits.TryGetValue(g.id, out var e))
            {
                if (e.retirer) return;
                g.x += e.dx; g.z += e.dz; g.turn += e.r;
            }
            groups.Add(g);
        }

        void Add(string id, SectorSpec s, RecipeSpec r, float x, float z, float turn, float radius, uint seed, bool hand)
        {
            var g = new PlantGroup { id = id, sector = s.id, recipe = r.id, x = x, z = z, turn = turn, radius = radius, seed = seed, hand = hand };
            var dice = new Dice(seed ^ 0x5bd1e995);
            float lobes = dice.Next(0, 6.28f), swing = dice.Next(.12f, .34f), stretch = Mathf.Sqrt(Mathf.Max(1, r.allonge) * dice.Next(.85f, 1.2f));
            // An uneven outline: a grove is never a disc.
            Vector2 At(float angle, float t)
            {
                float k = radius * t * (1 + swing * Mathf.Sin(2 * angle + lobes) + .5f * swing * Mathf.Sin(3 * angle - 2 * lobes));
                return new Vector2(Mathf.Cos(angle) * k * stretch, Mathf.Sin(angle) * k / stretch);
            }
            bool Free(Vector2 p, LandscapeModel m, float size, float room)
            {
                foreach (var o in g.members)
                {
                    var q = models[o.model];
                    float d = Mathf.Sqrt((o.x - p.x) * (o.x - p.x) + (o.z - p.y) * (o.z - p.y));
                    bool crowns = m.layer == Layer3D.Arbre && q.layer == Layer3D.Arbre;
                    if (d < (crowns ? .8f * room * (m.spread * size + q.spread * o.size) : m.foot * size + q.foot * o.size + .1f)) return false;
                }
                return true;
            }
            void Trees()
            {
                int misses = 0;
                for (int k = 0; k < 90 && misses < 22 && r.coeur.Length > 0; k++)
                {
                    float t = Mathf.Sqrt(dice.Next()), angle = dice.Next(0, 6.2832f);
                    if (k == 0) t *= .25f;
                    int m = Pick(t < .58f || r.lisiere.Length == 0 ? r.coeur : r.lisiere, ref dice, out float scale);
                    // The tallest stand in the middle, the edge comes down towards the meadow.
                    float size = scale * Mathf.Lerp(s.tailleMax, s.tailleMin, t) * dice.Next(.9f, 1.1f), face = dice.Next(0, 360);
                    var p = At(angle, t);
                    if (!Free(p, models[m], size, r.espace)) { misses++; continue; }
                    g.members.Add(new Plant { model = m, x = p.x, z = p.y, turn = face, size = size });
                }
            }
            void Stones()
            {
                int stones = r.roches.Length == 0 ? 0 : r.rochesMin + Mathf.FloorToInt(dice.Next() * (r.rochesMax - r.rochesMin + .999f));
                float side = dice.Next(0, 6.2832f), lie = dice.Next(-25, 25);
                for (int k = 0, tries = stones * 7; k < tries && stones > 0; k++)
                {
                    int m = Pick(r.roches, ref dice, out float scale);
                    float size = scale * dice.Next(.7f, 1.2f), t = r.coeur.Length == 0 || r.rochesMin > 2 ? .8f * Mathf.Sqrt(dice.Next()) : dice.Next(.45f, 1);
                    var p = At(side + dice.Next(-1.1f, 1.1f), t);
                    float face = lie + dice.Next(-22, 22) + (dice.Next() < .5f ? 0 : 180);     // strata of one outcrop lie the same way
                    if (!Free(p, models[m], size * (r.rochesMin > 2 ? .55f : .8f), 1)) continue;      // the stones of an outcrop lean on one another
                    g.members.Add(new Plant { model = m, x = p.x, z = p.y, turn = face, size = size });
                    stones--;
                }
            }
            // An outcrop is laid first and trees find room between its stones; elsewhere it is the other way round.
            if (r.rochesMin > 2) { Stones(); Trees(); } else { Trees(); Stones(); }
            int carpet = r.tapis.Length == 0 ? 0 : Mathf.RoundToInt(r.semis * 3.1416f * radius * radius * 1.3f);
            for (int k = 0; k < carpet; k++)
            {
                int m = Pick(r.tapis, ref dice, out float scale);
                float size = scale * dice.Next(.75f, 1.25f), t = 1.18f * Mathf.Sqrt(dice.Next()), angle = dice.Next(0, 6.2832f), face = dice.Next(0, 360);
                var p = At(angle, t);
                if (Free(p, models[m], size, 1)) g.members.Add(new Plant { model = m, x = p.x, z = p.y, turn = face, size = size });
            }
            if (g.members.Count > 0) Keep(g);
        }

        // ------------------------------------------------------------ where they really stand
        struct Placed { public Plant p; public uint rank; public bool shut; }

        void Settle()
        {
            var all = new List<Placed>();
            for (int i = 0; i < groups.Count; i++)
            {
                var g = groups[i];
                float a = g.turn * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
                uint rank = g.hand ? uint.MaxValue - (uint)i : Dice.Mix(g.seed) >> 1;
                for (int k = 0; k < g.members.Count; k++)
                {
                    if (edits.TryGetValue(g.id + "#" + k, out var e) && e.retirer) continue;
                    var p = g.members[k];
                    (p.x, p.z) = (g.x + p.x * c + p.z * s, g.z - p.x * s + p.z * c);
                    if (e != null) { p.x += e.dx; p.z += e.dz; p.turn += e.r; }
                    p.turn += g.turn;
                    p.group = i;
                    p.member = k;
                    all.Add(new Placed { p = p, rank = rank, shut = Shut(p) });
                }
            }
            // Two of the widest plants must always fall in neighbouring cells.
            float cell = 6;
            foreach (var a in all) cell = Mathf.Max(cell, 2 * Reach(a.p) + .1f);
            var grid = new Dictionary<long, List<int>>();
            static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].shut) continue;
                long key = Key(Mathf.FloorToInt(all[i].p.x / cell), Mathf.FloorToInt(all[i].p.z / cell));
                if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<int>();
                list.Add(i);
            }
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].shut) continue;
                var p = all[i].p;
                var m = models[p.model];
                bool yields = false;
                int cx = Mathf.FloorToInt(p.x / cell), cz = Mathf.FloorToInt(p.z / cell);
                for (int dz = -1; dz <= 1 && !yields; dz++)
                    for (int dx = -1; dx <= 1 && !yields; dx++)
                    {
                        if (!grid.TryGetValue(Key(cx + dx, cz + dz), out var list)) continue;
                        foreach (int j in list)
                        {
                            var o = all[j];
                            if (o.p.group == p.group) continue;
                            var q = models[o.p.model];
                            // What the hand has placed stays. A bush never sends a tree away; between equals the higher draw stays.
                            bool mine = groups[p.group].hand, theirs = groups[o.p.group].hand;
                            if (mine != theirs ? mine : q.layer > m.layer || q.layer == m.layer && o.rank < all[i].rank) continue;
                            float room = Room(p, o.p);
                            if ((o.p.x - p.x) * (o.p.x - p.x) + (o.p.z - p.z) * (o.p.z - p.z) < room * room) { yields = true; break; }
                        }
                    }
                if (!yields) { standing[((long)p.group << 32) | (uint)p.member] = plants.Count; plants.Add(p); }
            }
        }

        float Reach(in Plant p) { var m = models[p.model]; return p.size * (m.layer == Layer3D.Arbre ? Mathf.Max(m.foot, .74f * m.spread) : m.foot); }

        // How far two plants of different groups stand from one another, at the least.
        public float Room(in Plant a, in Plant b)
        {
            var m = models[a.model];
            var q = models[b.model];
            return m.layer == Layer3D.Arbre && q.layer == Layer3D.Arbre ? .74f * (m.spread * a.size + q.spread * b.size) : m.foot * a.size + q.foot * b.size + .1f;
        }

        // What no plant may ever cover: the road, the ponds, the views kept open, the places reserved by hand.
        bool Shut(in Plant p)
        {
            var m = models[p.model];
            float reach = m.foot * p.size, crown = m.layer == Layer3D.Arbre ? Mathf.Max(reach, m.spread * p.size * .85f) : reach;
            if (!land.area.Contains(new Vector2(p.x, p.z))) return true;
            if (m.layer >= Layer3D.Buisson && land.FromPark(p.x, p.z) > spec.etendueSousBois) return true;
            if (land.Road(p.x, p.z) < spec.degagements.route + crown) return true;
            // Seen at 46 degrees, a crown south of the road would cover the cars.
            for (float k = m.height * p.size * .45f; m.layer == Layer3D.Arbre && k < m.height * p.size; k += .8f) if (land.Road(p.x + .2f * k, p.z + k) < m.spread * p.size * .6f) return true;
            if (land.Patch(p.x, p.z, out _) < reach + .25f) return true;
            return land.Open(p.x, p.z, m.height * p.size, reach);
        }

        // Low plants waiting along every possible border. They show once the ground beside them has been bought.
        void Seams()
        {
            const float cell = 1.7f;
            float tile = 4;
            foreach (var p in plants) tile = Mathf.Max(tile, 2 * Reach(p));
            var grid = new Dictionary<long, List<int>>();
            long Key(float x, float z) => ((long)Mathf.FloorToInt(x / tile) << 32) ^ (uint)Mathf.FloorToInt(z / tile);
            for (int i = 0; i < plants.Count; i++)
            {
                long key = Key(plants[i].x, plants[i].z);
                if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<int>();
                list.Add(i);
            }
            var r = land.park;
            for (int iz = Mathf.FloorToInt((r.yMin - 7) / cell); iz * cell < r.yMax + 7; iz++)
                for (int ix = Mathf.FloorToInt((r.xMin - 7) / cell); ix * cell < r.xMax + 7; ix++)
                {
                    var dice = new Dice(Dice.Cell(spec.graine, 9, ix, iz));
                    float x = (ix + dice.Next()) * cell, z = (iz + dice.Next()) * cell;
                    var s = land.Sector(x, z);
                    if (dice.Next() > s.densiteRaccord * (.35f + 1.3f * Dice.Noise(x / 7, z / 7, spec.graine + 31)) || s.raccord.Length == 0) continue;
                    var p = new Plant { x = x, z = z, group = -1, member = -1, seam = true };
                    p.model = Pick(s.raccord, ref dice, out float scale);
                    p.size = scale * dice.Next(.75f, 1.2f);
                    p.turn = dice.Next(0, 360);
                    if (Shut(p)) continue;
                    float foot = models[p.model].foot * p.size;
                    bool taken = false;
                    for (int dz = -1; dz <= 1 && !taken; dz++)
                        for (int dx = -1; dx <= 1 && !taken; dx++)
                            if (grid.TryGetValue(Key(x + dx * tile, z + dz * tile), out var list))
                                foreach (int j in list)
                                {
                                    var o = plants[j];
                                    float room = foot * .8f + models[o.model].foot * o.size;
                                    if (o.seam ? (o.x - x) * (o.x - x) + (o.z - z) * (o.z - z) < room * room * .7f : (o.x - x) * (o.x - x) + (o.z - z) * (o.z - z) < room * room) { taken = true; break; }
                                }
                    if (taken) continue;
                    long key = Key(x, z);
                    if (!grid.TryGetValue(key, out var own)) grid[key] = own = new List<int>();
                    own.Add(plants.Count);
                    plants.Add(p);
                }
        }

        // The foot follows the slope: the lowest side still touches the ground.
        public Matrix4x4 Place(in Plant p, float grown)
        {
            var m = models[p.model];
            float y = land.Height(p.x, p.z);
            var turn = Quaternion.Euler(0, p.turn, 0);
            if (y > .01f)
            {
                var n = land.Normal(p.x, p.z);
                if (m.layer != Layer3D.Arbre) turn = Quaternion.FromToRotation(Vector3.up, n) * turn;
                else if (n.y < .999f) y -= Mathf.Min(.36f * p.size, m.root * p.size * Mathf.Sqrt(1 - n.y * n.y) / n.y);
            }
            return Matrix4x4.TRS(new Vector3(p.x, y, p.z), turn, Vector3.one * (p.size * grown));
        }
    }
}
