// Port de js/view/world.js : l'image lit la partie et ne décide de rien.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Trone
{
    public enum Geste { Repos, Travail, Marteau, Pelle, Pousse, Salut, Porte, Marche }
    public sealed class Touche { public string kind; public int index = -1; }

    public sealed partial class Monde
    {
        static Rgb H(int c) => Rgb.Hex(c);
        static Rgb[] L(params int[] c) => Array.ConvertAll(c, Rgb.Hex);
        static double Ease(double t) => 1 - Math.Pow(1 - t, 3);
        static double Back(double t) { const double c = 1.9; double u = t - 1; return 1 + (c + 1) * u * u * u + c * u * u; }
        static readonly Rgb[] EMAUX = L(0xFAF8F3, 0xFAF8F3, 0xFAF8F3, 0xBDEBD9, 0xF9C9D8, 0xBFDDF9, 0xFBEBA6), SIEGES = L(0xC58A4E, 0x3B7DD8, 0xF07A9A, 0xFAF8F3, 0x2FB08A, 0x8662E8, 0xF2A93B), MOTIFS = L(0x2F86F0, 0xE5484D, 0x13A39A, 0x8662E8, 0xFF8A30);
        static readonly Rgb[] PEAUX = L(0xF6CFAE, 0xE3AC82, 0xB97C56, 0x8A5A3C, 0xF2C09A), CAMIONS = L(0x2F86F0, 0xFF8A30, 0x18AD74, 0xE5484D, 0x13A39A, 0xF2B233);
        static readonly Dictionary<string, Rgb> TENUES = new Dictionary<string, Rgb>
        {
            ["moulage"] = H(0xFF8A30), ["emaillage"] = H(0x13A39A), ["four"] = H(0xCB6B4C), ["chasse"] = H(0x2F86F0), ["decor"] = H(0xF58FB4), ["jets"] = H(0x8662E8), ["dorure"] = H(0xF2B233), ["royal"] = H(0xC22A4A),
            ["essai"] = H(0x35B26B), ["papier"] = H(0xE9DFC8), ["abattants"] = H(0x8662E8), ["emballage"] = H(0xE5484D), ["expedition"] = H(0x13A39A),
        };
        static readonly Rgb[] VERTS = L(0x5FA944, 0x6FB84B, 0x4F9A45, 0x82C255, 0x5CA85A), FLEURS = L(0xF58FB4, 0xFFFFFF, 0xFFCE52, 0xB79BF2);
        static readonly Rgb CASQUE = H(0xFFCE52), ORANGE = H(0xFF8A30), BLEU = H(0x2F86F0), TEAL = H(0x13A39A), VIOLET = H(0x8662E8), BLOUSE = H(0xF6F4EE);
        static readonly Rgb[] TONS = { new Rgb(0.955, 0.912, 0.835), new Rgb(0.862, 0.925, 0.932), new Rgb(0.925, 0.885, 0.955) }, SOLS = { new Rgb(0.985, 0.945, 0.872), new Rgb(0.905, 0.955, 0.962), new Rgb(0.958, 0.925, 0.982) };
        static readonly Rgb[] CONFETTIS = { new Rgb(1, 0.82, 0.3), new Rgb(0.45, 0.9, 0.85), new Rgb(1, 0.55, 0.7), new Rgb(1, 1, 1) };
        static readonly double[] YARD = { -1, -8.3, 20.5, 6.6 };
        static double Dist(double x, double z, double[] r, double k = 1)
        {
            double a = Math.Abs(x - r[0]) - r[2] + k, b = Math.Abs(z - r[1]) - r[3] + k;
            return Js.Hypot(Math.Max(a, 0), Math.Max(b, 0)) + Math.Min(Math.Max(a, b), 0) - k;
        }
        static double Route(double x, double z) { x = Math.Abs(x); return (x < 34 ? Math.Abs(z + 18) : z > -42 ? Math.Abs(Js.Hypot(x - 34, z + 42) - 24) : Math.Abs(x - 58)) - 3.35; }

        sealed class Plante { public string kind; public double x, z, s, ry, k; public Rgb c; public bool on, arbre; }
        sealed class Poussiere { public Maille mesh; public double x, y, z, vx, vy, vz, g, age, vie = 1, s = 0.3, gonfle, tourne; public Rgb c = new Rgb(1, 1, 1); }
        sealed class Suivie { public Where a, b; public int t; public Item it; }
        sealed class Roulant { public Pose a, b; public int t; public Van v; }
        sealed class Porte { public Porteur a, b; }
        sealed class Dalle { public string key; public double[] r; public Rgb c; public double a; }
        sealed class Silhouette { public int n; public Maille mesh; }
        public struct Mecontent { public double x, y, r, alpha; }

        public readonly CameraRig cam = new CameraRig();
        public bool particules = true;
        public int selected = -1;
        public Action finSuivi;
        // Les cadrans de cycle et les visages mécontents de cette image, en pixels logiques : dessinés par UI/Dessus.cs.
        public List<Cadran> cadrans = new List<Cadran>(); public readonly List<Cadre> obstacles = new List<Cadre>(); public readonly List<Mecontent> mecontents = new List<Mecontent>();

        readonly Scene scene; readonly System.Random hasard = new System.Random();
        readonly Dictionary<string, Maille> p, h, d; readonly Maille camion, fourgon; readonly Maille[] belts;
        readonly List<Plante> nature = new List<Plante>(); readonly List<Poussiere> poussieres = new List<Poussiere>();
        Session s; double t, alpha; bool neuf; string cles;
        Dictionary<int, Suivie> pos; Dictionary<int, Roulant> vans; List<Porte> port; Dictionary<string, double> sols; readonly Dictionary<int, double> sauts = new Dictionary<int, double>();
        Silhouette[] ateliers = new Silhouette[0]; Dictionary<string, int> bit;
        readonly List<int> morts = new List<int>();

        public Monde(Camera camera, Material material)
        {
            scene = new Scene(camera, material);
            Dictionary<string, Maille> Table(Dictionary<string, Action<Forme>> o) => o.ToDictionary(e => e.Key, e => scene.Mesh(Models.Make(e.Value)));
            p = Table(Models.Pieces); h = Table(Models.Gens); d = Table(Models.Decor); decors = Table(Paysage.Modeles); camion = scene.Mesh(Models.Make(Models.Camion)); fourgon = scene.Mesh(Models.Make(Models.Fourgon));
            belts = new[] { 0, 1, 2 }.Select(e => scene.Mesh(Models.Tapis(e))).ToArray(); Semer();
            foreach (var k in new[] { "latte", "goutte", "eclat" }) d[k].shadow = false; foreach (var k in new[] { "peuplier", "bouleau", "cerisier", "souche" }) d[k] = decors[k];
            foreach (var k in new[] { "decor", "jets", "dorure", "essai", "papier", "colis" }) p[k].shadow = false;      // détails collés à la cuvette : leur ombre ne se voit pas
        }
        public void Dispose() => scene.Dispose();
        double Alea() => hasard.NextDouble();

        void Semer()
        {
            long g = 77; double r() => (g = g * 16807 % 2147483647) / 2147483647.0;
            for (double z = -64; z < 104; z += 2.7) for (double x = -80; x < 92; x += 2.7)
            {
                double px = x + (r() - 0.5) * 2.2, pz = z + (r() - 0.5) * 2.2, a = r(), b = r(), c = r(), bois = Math.Sin(px * 0.11 + 1.3) + Math.Sin(pz * 0.13 - 0.7) + Math.Sin((px + pz) * 0.07);
                string kind = a < 0.30 + bois * 0.16 ? (b < 0.55 ? "arbreA" : "arbreB") : a < 0.62 ? "buisson" : a < 0.74 ? "fleur" : a < 0.765 ? "rocher" : null;
                bool arbre = kind != null && kind[0] == 'a';
                if (kind == null || Route(px, pz) < (arbre ? 1.9 : 1) || Dist(px, pz, YARD, 1.2) < 1.8 || Paysage.Bord(px, pz) < (arbre ? 1.6 : 0.4)) continue;
                kind = Essence(kind, px, pz, c);
                nature.Add(new Plante { kind = kind, arbre = arbre, x = px, z = pz, s = (arbre ? 0.85 : 0.75) + c * 0.55, ry = b * 6.3, c = Teinte(kind, c) });
            }
            // Au-delà, une forêt plus claire : le recul le plus large ne montre jamais le bord du monde.
            for (double z = -108; z < 152; z += 3.7) for (double x = -112; x < 134; x += 3.7)
            {
                double px = x + (r() - 0.5) * 3, pz = z + (r() - 0.5) * 3, a = r(), c = r(); if (px > -81.5 && px < 93.5 && pz > -65.5 && pz < 105.5 || a > 0.62 || Route(px, pz) < 2 || Paysage.Bord(px, pz) < 1.6) continue;
                string kind = Essence(a < 0.2 ? "arbreA" : a < 0.36 ? "arbreB" : "buisson", px, pz, c); nature.Add(new Plante { kind = kind, arbre = kind != "buisson", x = px, z = pz, s = 0.9 + c * 0.6, ry = a * 9, c = Teinte(kind, c) });
            }
        }

        // Chaque coin de forêt a ses essences : peupliers d'un côté, bouleaux de l'autre, quelques cerisiers en fleur.
        static string Essence(string kind, double x, double z, double c)
        {
            double q = Math.Sin(x * 0.062 + 2.1) + Math.Sin(z * 0.071 + 0.6) + 0.5 * Math.Sin((x - z) * 0.12);
            if (kind == "rocher") return c < 0.45 ? "souche" : kind; if (kind[0] != 'a') return kind;
            if (c > 0.9) return "cerisier"; if (q > 0.7 && c < 0.55) return "peuplier"; if (q < -0.6 && c < 0.6) return "bouleau"; return kind;
        }
        static readonly Rgb[] ROSES = L(0xF7A8C4, 0xFBC4D6, 0xF58FB4), CLAIRS = L(0x9CCB4F, 0xB4D25A, 0x86BF4C);
        static Rgb Teinte(string kind, double c) => kind == "fleur" ? FLEURS[(int)(c * 4)] : kind == "rocher" || kind == "souche" ? new Rgb(1, 1, 1) : kind == "cerisier" ? ROSES[(int)(c * 60) % 3] : kind == "bouleau" ? CLAIRS[(int)(c * 50) % 3] : VERTS[(int)(c * 5)];

        // ------------------------------------------------------------------ liaison à une partie
        public void Lier(Session session)
        {
            s = session; pos = new Dictionary<int, Suivie>(); vans = new Dictionary<int, Roulant>(); port = new List<Porte>(); sols = new Dictionary<string, double>(); sauts.Clear(); poussieres.Clear(); cam.suivi = 0; neuf = true;
            foreach (var m in ateliers) if (m != null) scene.Free(m.mesh);
            ateliers = new Silhouette[s.site.facilities.Length]; bit = s.site.facilities.Select((f, i) => (f.id, 1 << i)).ToDictionary(e => e.id, e => e.Item2); Capture(); Capture();
            session.On(Evenement);
        }
        void Evenement(string kind, Signal e)
        {
            if (kind == "opened") { if (e.parking) return; var c = Centre(e.index, 5); sauts[e.index] = t; Gerbe(c.x, 1.5, c.z, 26); }
            if (kind == "sale" && particules) { var v = s.VanPose(e.van); SemerPoussiere(new Poussiere { mesh = d["piece"], x = v.x + (Alea() - 0.5), y = 2.7, z = v.z + 1.5, vy = 3.1, g = 5.2, vie = 1.05, s = 0.85, tourne = 7 }); }
        }
        void SemerPoussiere(Poussiere o) { if (poussieres.Count < 420) poussieres.Add(o); }
        void Gerbe(double x, double y, double z, int n)
        {
            if (particules) for (int k = 0; k < n; k++)
            {
                double a = Alea() * 6.28, v = 2 + Alea() * 3.6;
                SemerPoussiere(new Poussiere { mesh = d["eclat"], x = x, y = y, z = z, vx = Math.Cos(a) * v, vz = Math.Sin(a) * v, vy = 4 + Alea() * 4, g = 10, vie = 0.8 + Alea() * 0.6, s = 0.16 + Alea() * 0.14, c = CONFETTIS[k % 4] });
            }
        }

        // Après chaque pas : la position d'avant et celle d'après, l'écran glisse entre les deux.
        public void Capture()
        {
            int tick = s.Tick;
            foreach (var it in s.state.items)
            {
                var w = s.Where(it);
                if (!pos.TryGetValue(it.id, out var o)) pos[it.id] = new Suivie { a = w, b = w, t = tick, it = it }; else { o.a = Js.Hypot(w.x - o.b.x, w.z - o.b.z) > 2 ? w : o.b; o.b = w; o.t = tick; o.it = it; }
            }
            morts.Clear(); foreach (var e in pos) if (e.Value.t != tick) morts.Add(e.Key); foreach (int k in morts) pos.Remove(k);
            foreach (var v in s.state.vans) { var w = s.VanPose(v); if (!vans.TryGetValue(v.id, out var o)) vans[v.id] = new Roulant { a = w, b = w, t = tick, v = v }; else { o.a = o.b; o.b = w; o.t = tick; o.v = v; } }
            morts.Clear(); foreach (var e in vans) if (e.Value.t != tick) morts.Add(e.Key); foreach (int k in morts) vans.Remove(k);
            for (int k = 0; k < s.state.carriers.Count; k++) { var w = s.Carrier(k); if (k >= port.Count) port.Add(new Porte { a = w, b = w }); else { var o = port[k]; o.a = Js.Hypot(w.x - o.b.x, w.z - o.b.z) > 1.5 ? w : o.b; o.b = w; } }
        }

        public Emprise Emprise(int k) => k < 0 ? Cadrage.Quai(s.Dock().bays) : Cadrage.Atelier(s.site.facilities[k], s.frames[k], s.state.facilities[k].level, s.state.facilities[k].finishAt != 0);      // k : l’atelier, ou -1 pour le quai
        public Pt Centre(int i, double w = 5) => s.frames[i].World(0, i == s.gate ? 6 : w);
        public Touche Toucher(double px, double py)
        {
            foreach (double y in new[] { 3.6, 2.6, 1.7, 0.9, 0 })
            {
                var q = cam.Sol(px, py, y);
                for (int i = 0; i < s.frames.Length; i++)
                {
                    var f = s.state.facilities[i]; var fr = s.frames[i]; if (f.level == 0 && f.finishAt == 0) continue;
                    var spec = s.site.facilities[i]; double dx = q.x - fr.x, dz = q.z - fr.z, u = dx * fr.fx + dz * fr.fz, w = dx * fr.ox + dz * fr.oz, loin = spec.star && spec.lane == "B" ? 14.8 : 12.4;
                    if (Math.Abs(u) > 4.7 || w > loin || w < (i == s.gate ? 0.5 : 0.9)) continue;
                    if (y > 2 && !(spec.hidden ? Js.Hypot(u, w - 4.7) < 1.9 || w > 8.8 : w > 8.9)) continue;
                    return new Touche { kind = "atelier", index = i };
                }
                if (y == 0) for (int i = 0; i < s.frames.Length; i++)      // une parcelle à bâtir s'ouvre aussi au toucher
                {
                    var f = s.state.facilities[i]; if (f.level > 0 || f.finishAt > 0 || s.site.facilities[i].zone >= s.state.zones) continue;
                    var fr = s.frames[i]; double dx = q.x - fr.x, dz = q.z - fr.z, w = dx * fr.ox + dz * fr.oz; if (Math.Abs(dx * fr.fx + dz * fr.fz) < 4.6 && w > 1.2 && w < 11.4) return new Touche { kind = "atelier", index = i };
                }
                if (y == 0 && Math.Abs(q.x - Yard.Guest) < 1.9 && Math.Abs(q.z + 4.6) < 3.6 && s.state.wallet.offer == "prime") return new Touche { kind = "prime" };
                if (y == 0 && Dist(q.x, q.z, YARD) < 0) return new Touche { kind = "quai" };
            }
            return null;
        }

        // ------------------------------------------------------------------ sol, travaux, végétation
        List<Dalle> Surfaces()
        {
            var o = new List<Dalle>(); int Z = s.state.zones;
            void Add(string key, double x0, double z0, double x1, double z1, Rgb c, double a = 0) => o.Add(new Dalle { key = key, r = new[] { (x0 + x1) / 2, (z0 + z1) / 2, (x1 - x0) / 2, (z1 - z0) / 2 }, c = c, a = a });
            Accueil((k, x0, z0, x1, z1, c, a) => Add(k, x0, z0, x1, z1, c, a));
            Add("allee0", -4.9, 2.4, 4.9, 33.4, TONS[0]); if (Z > 1) Add("allee1", -4.9, 32, 4.9, 54.9, TONS[1]); if (Z > 2) Add("allee2", 3.5, 50.1, 38.4, 61.4, TONS[2]);
            Add("quai", -10.6, -1.7, 14, 3.4, TONS[0]);
            for (int i = 0; i < s.frames.Length; i++)
            {
                var f = s.state.facilities[i]; if (f.level == 0 && f.finishAt == 0) continue;
                var fr = s.frames[i]; var spec = s.site.facilities[i]; double loin = spec.lane == "B" ? 14.9 : i == s.gate ? 12.8 : 11.6; Pt a = fr.World(i == s.gate ? -6.2 : -4.9, 0.9), b = fr.World(4.9, loin);
                Add(spec.id, Math.Min(a.x, b.x), Math.Min(a.z, b.z), Math.Max(a.x, b.x), Math.Max(a.z, b.z), selected == i ? new Rgb(1, 0.93, 0.70) : SOLS[spec.zone], 1);
            }
            return o;
        }
        Sol PoserSol(double dt)
        {
            var l = Surfaces(); int n = 0; bool change = neuf;
            string c = string.Join(",", l.Select(o => o.key)); if (c != cles) { cles = c; change = true; }
            foreach (var o in l)
            {
                if (!sols.TryGetValue(o.key, out double g)) g = neuf ? 1 : 0;
                sols[o.key] = g = Math.Min(1, g + dt / 0.75); double k = Ease(g);
                if (n < Scene.RECTS) { scene.rects[n] = new Vector4((float)o.r[0], (float)o.r[1], (float)(o.r[2] * k), (float)(o.r[3] * k)); scene.tones[n] = new Vector4((float)o.c.r, (float)o.c.g, (float)o.c.b, (float)o.a); n++; }
            }
            if (sols.Count > l.Count) foreach (var k in sols.Keys.Where(k => !l.Exists(o => o.key == k)).ToArray()) sols.Remove(k);
            if (change) foreach (var a in nature) { a.on = !l.Exists(o => Dist(a.x, a.z, o.r) < (a.arbre ? 1.7 : 0.9)); if (neuf) a.k = a.on ? 1 : 0; }
            neuf = false;
            int bays = s.Dock().bays; var portes = new float[7];
            for (int k = 0; k < 6; k++) portes[k] = k < bays ? (float)Yard.Bays[k] : -99;
            portes[6] = s.state.wallet.offer == "prime" ? (float)Yard.Guest : -99;
            return new Sol { count = n, yard = new Vector4((float)YARD[0], (float)YARD[1], (float)YARD[2], (float)YARD[3]), bays = portes };
        }

        // ------------------------------------------------------------------ une image
        public void Image(double dt, double alpha, int largeur)
        {
            if (s == null) return;
            var c = cam; var S = scene; var st = s.state; bool calme = st.reducedMotion; c.zones = st.zones;
            t += dt; this.alpha = alpha; double tick = s.Tick + alpha;
            if (c.suivi != 0) { if (pos.TryGetValue(c.suivi, out var o)) c.Viser(Js.Lerp(o.a.x, o.b.x, alpha), Js.Lerp(o.a.z, o.b.z, alpha), c.H * 0.45, c.@base * 1.7); else { c.suivi = 0; finSuivi?.Invoke(); } }
            c.Avancer(calme ? 1 : 1 - Math.Exp(-dt * 7));
            var floor = PoserSol(dt); double hw = c.w / 2 / c.ppm, hh = c.H / 2 / c.ppm;

            foreach (var a in nature)
            {
                a.k += Js.Clamp((a.on ? 1 : 0) - a.k, -dt * 3, dt * 1.5); if (a.k <= 0.01 || !c.Vu(a.x, a.z, 4)) continue;
                S.Add(d[a.kind], Mat.At(a.x, 0, a.z, a.ry, a.s * a.k, calme ? 0 : Math.Sin(t * 1.1 + a.x) * 0.012), a.c);
            }
            int v = st.zones - 1; S.Add(belts[v], Mat.At(0, 0, 0)); if (v > 0 && s.belt.Exists(i => i.epoch < v)) S.Add(belts[v - 1], Mat.At(0, -0.004, 0));
            { var l = Geo.Belts[v]; const double pas = 0.8; var latte = d["latte"]; for (double q = tick / Session.HZ * s.site.beltSpeed % pas; q < l.length; q += pas) { var w = l.At(q); if (c.Vu(w.x, w.z, 1)) S.Add(latte, Mat.At(w.x, 0.505, w.z, Math.Atan2(w.dx, w.dz))); } }
            S.Add(decors["trone"], Mat.At(0, 0, 12.2)); DessinerPaysage(calme); var bac = d["bac"]; foreach (double z in new[] { 6.2, 18.4, 24.4 }) S.Add(bac, Mat.At(0, 0, z));
            if (v > 0) foreach (double z in new[] { 35.8, 41.6, 47.4 }) S.Add(bac, Mat.At(0, 0, z)); if (v > 1) foreach (double x in new[] { 8.5, 17, 25.5, 33 }) S.Add(bac, Mat.At(x, 0, 55.75));
            void Lampe(double x, double z) => S.Add(d["lampe"], Mat.At(x, 0, z));
            Lampe(1.3, 21.4); Lampe(1.3, 9); if (v > 0) { Lampe(-1.3, 38.7); Lampe(1.3, 44.5); } if (v > 1) { Lampe(12.7, 55.7); Lampe(29, 55.7); }
            for (int b = 0; b < s.Dock().bays; b++) S.Add(d["quai"], Mat.At(Yard.Bays[b], 0, -1.25));
            if (particules && !calme && Alea() < dt * 26) { double a = Alea() * 6.28; SemerPoussiere(new Poussiere { mesh = d["goutte"], x = 0, y = 2.2, z = 12.05, vx = Math.Cos(a) * 1.35, vz = Math.Sin(a) * 1.35, vy = 3.1, g = 9, vie = 0.8, s = 0.17 }); }

            DessinerAteliers(dt, calme); DessinerPieces(tick, calme); DessinerCamions(); Promeneurs(v);
            if (st.wallet.offer == "prime") { double x = Yard.Guest, z = -4.4; S.Add(fourgon, Mat.At(x, calme ? 0 : Math.Abs(Math.Sin(t * 3)) * 0.05, z, Math.PI)); Personne(x + 1.6, z - 1.2, Math.PI, TEAL, CASQUE, 3, Geste.Salut, t); }
            for (int i = poussieres.Count - 1; i >= 0; i--)
            {
                var o = poussieres[i]; o.age += dt; if (o.age >= o.vie) { poussieres.RemoveAt(i); continue; }
                o.vy -= o.g * dt; o.x += o.vx * dt; o.y += o.vy * dt; o.z += o.vz * dt; if (o.y < 0.05 && o.g != 0) { o.y = 0.05; o.vy *= -0.3; }
                double q = o.age / o.vie, e = o.gonfle != 0 ? (0.5 + q * o.gonfle) * (1 - q * q) : Math.Min(1, (1 - q) * 2.4); S.Add(o.mesh, Mat.At(o.x, o.y, o.z, o.tourne * o.age, o.s * e), o.c);
            }
            S.Render(c, hw, hh, floor, t, largeur);
            Superposer(tick);
        }

        void DessinerAteliers(double dt, bool calme)
        {
            for (int i = 0; i < s.frames.Length; i++)
            {
                var f = s.state.facilities[i]; var spec = s.site.facilities[i]; var fr = s.frames[i]; double ry = Math.Atan2(fr.ox, fr.oz); var c = Centre(i, 6); bool voir = cam.Vu(c.x, c.z, 9);
                if (f.level > 0)
                {
                    var m = ateliers[i];
                    if (m == null || m.n != f.level) { if (m != null) scene.Free(m.mesh); m = ateliers[i] = new Silhouette { n = f.level, mesh = scene.Mesh(Models.Atelier(spec, f.level)) }; }
                    double a = sauts.TryGetValue(i, out double depuis) ? Js.Clamp((t - depuis) / 0.55, 0, 1) : 1, k = calme ? 1 : 0.82 + 0.18 * Back(a);
                    if (voir) scene.Add(m.mesh, Mat.At(fr.x, 0, fr.z, ry, 1, 0, 0, k, 1), 1, 1, 1, selected == i ? 0.05 + 0.04 * Math.Sin(t * 5) : 0);
                }
                if (f.finishAt != 0 && voir)
                {
                    var q = fr.World(0, f.level > 0 ? 10 : 5); double g = f.level > 0 ? 1 : 1.35; scene.Add(d["echafaud"], Mat.At(q.x, 0, q.z, ry, g));
                    for (int k = 0; k < 2; k++) { var o = fr.World(k == 0 ? -1.1 : 1.1, f.level > 0 ? 8 : 2.6); Personne(o.x, o.z, Math.Atan2(q.x - o.x, q.z - o.z), ORANGE, CASQUE, k, Geste.Marteau, t + k * 0.4); }
                    if (particules && Alea() < dt * 9) SemerPoussiere(new Poussiere { mesh = d["boule"], x = q.x + (Alea() - 0.5) * 4, y = 0.4, z = q.z + (Alea() - 0.5) * 3, vy = 0.9, vie = 0.9, s = 0.7, gonfle = 1, c = new Rgb(0.93, 0.89, 0.81) });
                }
                if (f.level == 0 || !voir) continue;
                var tenue = TENUES[spec.id];
                if (i == s.gate) { Manutention(tenue); continue; }
                if (spec.hidden)
                {
                    bool chauffe = f.runUntil > 0; for (int e = -1; e <= 1; e += 2) { var o = fr.World(e * 1.5, 1.75); Personne(o.x, o.z, ry, tenue, CASQUE, i + e + 1, chauffe ? Geste.Pelle : Geste.Repos, t + e); }
                    if (chauffe && particules && Alea() < dt * 9) { var q = fr.World(0, 4.7); SemerPoussiere(new Poussiere { mesh = d["boule"], x = q.x + (Alea() - 0.5) * 0.5, y = 3.6 + f.level * 0.62, z = q.z, vy = 1.5, vx = 0.45, vie = 2.4, s = 1.05, gonfle = 1.1, c = new Rgb(0.95, 0.94, 0.93) }); }
                    continue;
                }
                bool large = spec.lane == "L" || spec.lane == "R";
                for (int k = 0; k < s.Slots(i); k++)
                {
                    var g = Geo.Grid[k]; Pt o = large ? fr.World(g[0], g[1] + 1.2) : fr.World(g[0] + Math.Sign(g[0]) * 1.22, g[1]), q = fr.World(g[0], g[1]); var it = s.slotsOf[i][k]; bool actif = it != null && it.Phase == Phase.Work;
                    double cote = q.x - o.x; cote = cote > 0 ? 1 : cote < 0 ? -1 : 1;
                    Personne(o.x, o.z, Math.Atan2(q.x - o.x, q.z - o.z) * 0.8 + Math.PI * 0.2 * cote, tenue, CASQUE, i * 7 + k, actif ? spec.batch ? Geste.Pousse : Geste.Travail : Geste.Repos, t + k * 0.7);
                    if (!actif || !particules) continue;
                    int n = spec.id == "essai" ? 14 : spec.id == "dorure" ? 5 : spec.id == "jets" ? 7 : spec.id == "emaillage" ? 5 : spec.id == "royal" ? 3 : 0;
                    if (n > 0 && Alea() < dt * n)
                    {
                        bool eau = spec.id == "essai" || spec.id == "jets"; double a = Alea() * 6.28;
                        SemerPoussiere(new Poussiere { mesh = d[eau ? "goutte" : "eclat"], x = q.x, y = 1.35, z = q.z - 0.1, vx = Math.Cos(a) * 0.9, vz = Math.Sin(a) * 0.9, vy = eau ? 3.2 : 1.8, g = 7, vie = 0.7, s = eau ? 0.15 : 0.12, c = spec.id == "emaillage" ? new Rgb(0.6, 0.93, 0.95) : new Rgb(1, 0.84, 0.36) });
                    }
                }
            }
        }

        void DessinerPieces(double tick, bool calme)
        {
            foreach (var o in pos.Values)
            {
                var it = o.it; if (o.b.hidden || !cam.Vu(o.b.x, o.b.z, 2)) continue;
                double ry = 0, y = Js.Lerp(o.a.y, o.b.y, alpha), g = Js.Lerp(o.a.grow, o.b.grow, alpha);
                if (it.Phase == Phase.Work && !calme)
                {
                    double q = Js.Clamp((tick - it.since) / (it.until - it.since), 0, 1), e = q * q * (3 - 2 * q); string id = s.site.facilities[it.at].id;
                    if (id == "moulage") ry = -e * Math.PI * 6; else if (id == "decor" || id == "dorure") ry = e * Math.PI * 2; else y += Math.Abs(Math.Sin(q * Math.PI * 6)) * 0.03;
                }
                Cuvette(it, Js.Lerp(o.a.x, o.b.x, alpha), y, Js.Lerp(o.a.z, o.b.z, alpha), ry, g, it.id == cam.suivi ? 0.12 + 0.1 * Math.Sin(t * 6) : 0);
            }
        }
        void Cuvette(Item it, double x, double y, double z, double ry, double g, double flash)
        {
            var S = scene; int m = it.mask; bool A(string id) => (m & bit[id]) != 0; bool cuit = A("four"), email = A("emaillage"); double large = 1.07 * (g < 1 ? 0.55 + 0.45 * g : 1);
            if (A("emballage")) y += 0.2;
            var M = Mat.At(x, y, z, ry, large, 0, 0, 1.07 * g, large); var corps = cuit ? email ? EMAUX[it.look % 7] : new Rgb(0.95, 0.83, 0.71) : email ? new Rgb(0.80, 0.88, 0.90) : new Rgb(0.80, 0.58, 0.43);
            S.Add(cuit ? p["bol"] : p["argile"], M, corps, flash);
            if (A("chasse")) S.Add(p["reservoir"], M, cuit ? corps : new Rgb(0.97, 0.96, 0.93), flash);
            if (A("decor")) S.Add(p["decor"], M, MOTIFS[it.look % 5]);
            if (A("jets")) S.Add(p["jets"], M); if (A("dorure")) S.Add(p["dorure"], M); if (A("papier")) S.Add(p["papier"], M);
            if (A("abattants")) S.Add(p["abattant"], M, SIEGES[(it.look >> 3) % 7]); if (A("royal")) S.Add(p["royal"], M);
            if (A("essai") && A("chasse")) S.Add(p["essai"], M); if (A("emballage")) S.Add(p["colis"], M);
        }

        void Personne(double x, double z, double ry, Rgb tenue, Rgb casque, int n, Geste geste, double t)
        {
            var S = scene; bool marche = geste == Geste.Marche; double w = marche ? Math.Sin(t * 9) : 0, bob = marche ? Math.Abs(Math.Cos(t * 9)) * 0.05 : Math.Sin(t * 2.4 + n) * 0.012, g, b; var B = Mat.At(x, 0.02 + bob, z, ry, 1);
            switch (geste)
            {
                case Geste.Travail: g = -1.15 + Math.Sin(t * 9) * 0.35; b = -1.15 - Math.Sin(t * 9) * 0.35; break;
                case Geste.Marteau: g = -1.5 + Math.Sin(t * 10) * 0.8; b = -0.5; break;
                case Geste.Pelle: g = b = -0.9 + Math.Sin(t * 4) * 0.4; break;
                case Geste.Pousse: g = -1.4; b = -1.4 + Math.Sin(t * 6) * 0.15; break;
                case Geste.Salut: g = -2.7 + Math.Sin(t * 8) * 0.25; b = -0.1; break;
                case Geste.Porte: g = b = -1.35; break;
                case Geste.Marche: g = w * 0.6; b = -w * 0.6; break;
                default: g = Math.Sin(t + n) * 0.06; b = -0.06; break;
            }
            Maille jambe = h["jambe"], bras = h["bras"];
            S.Add(jambe, B * Mat.At(-0.13, 0.45, 0, 0, 1, w * 0.6)); S.Add(jambe, B * Mat.At(0.13, 0.45, 0, 0, 1, -w * 0.6)); S.Add(h["corps"], B, tenue);
            S.Add(bras, B * Mat.At(-0.33, 0.9, 0, 0, 1, g, 0.12), tenue); S.Add(bras, B * Mat.At(0.33, 0.9, 0, 0, 1, b, -0.12), tenue);
            var T = B * Mat.At(0, 1.19, 0.01, Math.Sin(t * 0.7 + n * 2) * 0.16, 1); S.Add(h["tete"], T, PEAUX[n * 3 % 5]); S.Add(h["casque"], T, casque);
        }
        void Manutention(Rgb tenue)
        {
            for (int k = 0; k < s.Slots(s.gate) && k < port.Count; k++)
            {
                Porteur a = port[k].a, b = port[k].b; double x = Js.Lerp(a.x, b.x, alpha), z = Js.Lerp(a.z, b.z, alpha), ry = b.busy ? Math.Atan2(b.dx, b.dz) : Math.PI, q = b.loaded ? 0.55 : 0;
                Personne(x - Math.Sin(ry) * q, z - Math.Cos(ry) * q, ry, tenue, CASQUE, k + 40, b.loaded ? Geste.Porte : b.busy ? Geste.Marche : Geste.Repos, t + k);
            }
        }
        void Promeneurs(int v)      // contrôleurs de ligne, dans l'allée centrale
        {
            if (s.state.reducedMotion) return;
            void Un(double x, double z0, double z1, int k) { double l = (z1 - z0) * 2, q = (t * 1.15 + k * 3) % l; bool va = q < l / 2; double z = va ? z0 + q : z1 - (q - l / 2); Personne(x < 0 ? Contourner(x + (va ? 0 : 0.42), z) : x + (va ? 0 : 0.42), z, va ? 0 : Math.PI, BLOUSE, BLEU, k, Geste.Marche, t + k); }
            Un(-1.35, 5, 29, 0); Un(1.75, 15.5, 29, 9); if (v > 0) { Un(-1.5, 33.5, 50, 4); Un(1.6, 33.5, 50, 15); }
        }
        void DessinerCamions()
        {
            foreach (var o in vans.Values)
            {
                double x = Js.Lerp(o.a.x, o.b.x, alpha), z = Js.Lerp(o.a.z, o.b.z, alpha); if (!cam.Vu(x, z, 5)) continue;
                bool quai = o.v.Phase == VanPhase.Dock || o.v.Phase == VanPhase.Ready; var c = o.v.kind != 0 ? VIOLET : CAMIONS[o.v.look % 6];
                scene.Add(camion, Mat.At(x, quai ? Math.Sin(t * 14) * 0.008 : 0, z, Math.Atan2(Js.Lerp(o.a.dx, o.b.dx, alpha), Js.Lerp(o.a.dz, o.b.dz, alpha))), c);
            }
        }

        // Cadrans de cycle, bulles : calculés ici, dessinés par-dessus la vue.
        void Superposer(double tick)
        {
            cadrans.Clear(); mecontents.Clear();
            void Poser((double x, double y) e, double part, double r) => cadrans.Add(new Cadran { x = e.x, y = e.y, part = part, r = r });
            double k = Js.Clamp(cam.ppm / cam.@base, 0.65, 1.25);
            for (int i = 0; i < s.frames.Length; i++)
            {
                var f = s.state.facilities[i]; var spec = s.site.facilities[i]; if (f.finishAt == 0 && f.runUntil == 0) continue;
                bool agrandit = f.finishAt != 0 && f.level > 0; var q = s.frames[i].World(0, agrandit ? 9.4 : 5);
                if (f.finishAt != 0) Poser(cam.Ecran(q.x, spec.hidden && !agrandit ? 4.4 + f.level * 0.62 : 3.6, q.z), s.BuildProgress(i), 17 * k);
                if (f.runUntil != 0 && !(f.finishAt != 0 && f.level == 0)) { var o = s.frames[i].World(0, 5); int T = Session.Ticks(s.Seconds(i, f.level, f.speed)); Poser(cam.Ecran(o.x, spec.hidden ? 4.6 + f.level * 0.62 : 3, o.z), Js.Clamp(1 - (f.runUntil - tick) / T, 0, 1), 14 * k); }
            }
            if (s.state.parkingAt != 0) Poser(cam.Ecran(Yard.Bays[Math.Min(5, s.Dock().bays)], 1.4, -4.4), s.ParkingProgress(), 17 * k);
            cadrans = Cadrage.Placer(cadrans, cam.w, cam.H, obstacles);
            foreach (var o in pos.Values)
            {
                double q = tick - o.it.frown; if (q < 0 || q > 45 || o.b.hidden) continue;
                var e = cam.Ecran(o.b.x, 2.15, o.b.z); mecontents.Add(new Mecontent { x = e.x, y = e.y, r = 10 * k * Math.Min(1, q / 5), alpha = Math.Min(1, (45 - q) / 12) });
            }
        }
    }
}
