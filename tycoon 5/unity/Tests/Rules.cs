// Règles du jeu, sans Unity. Équivalent de tests/rules.js, contrôle par contrôle.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Orbitri.Tests
{
    static class Rules
    {
        const int HZ = Site.HZ;
        static readonly Site S = Site.Main;
        static int ok, bad;
        static void Test(string name, bool value) { if (value) ok++; else { bad++; Console.WriteLine("  ✗ " + name); } }
        static State Copy(State s) => State.Parse(s.Text());
        static Session Run(Session g, int sec) { for (int i = 0; i < sec * HZ; i++) g.Step(); g.Events.Clear(); return g; }
        static Session Rich(long n = 1000000000) { var g = new Session(S); g.State.Coins = n; return g; }
        static Session Grow(Session g, int n, long seed = 5)
        {
            for (int k = 0; k < n; k++) { var b = g.Best; if (b.Count == 0) break; g.Buy(b[(int)((seed = seed * 16807 % 2147483647) % b.Count)]); Run(g, 14); }
            return g;
        }
        static string F2(double v) => v.ToString("F2", CultureInfo.InvariantCulture);
        sealed class Memory : IDisk
        {
            public readonly Dictionary<string, string> Map = new Dictionary<string, string>();
            public string Get(string k) => Map.TryGetValue(k, out var v) ? v : null;
            public void Set(string k, string v) => Map[k] = v;
            public void Remove(string k) => Map.Remove(k);
        }
        sealed class Full : IDisk { public string Get(string k) => null; public void Set(string k, string v) => throw new Exception("plein"); public void Remove(string k) { } }

        public static int Run()
        {
            Tracks(); First(); New(); Choice(); Arrivals(); Flow(); Effects(); Shown(); Purchases(); Launches(); Hand(); Wreck(); Saves(); Away(); Long();
            Console.WriteLine($"\n{ok} contrôles réussis, {bad} échec(s)");
            return bad > 0 ? 1 : 0;
        }

        static void Tracks()
        {
            Console.WriteLine("Tracés");
            var p = new Plan(S);
            Track a = p.In, b = p.Out;
            double near = 99;
            for (int i = 0; i < p.Line.Length; i++)
            {
                var l = p.Line[i]; Spot m = a.At(l.S), r = b.At(l.U); int z = S.Lines[i].Zone;
                Test($"{S.Lines[i].Name} à mi-chemin des deux tapis", Math.Abs(Js.Hypot(m.X - l.X, m.Z - l.Z) - 3.5) < .02 && Math.Abs(Js.Hypot(r.X - l.X, r.Z - l.Z) - 3.5) < .02);
                Test($"{S.Lines[i].Name} avant l'incinérateur", l.S < p.InEnd[z] - 2 && l.U < p.OutEnd[z] && (z == 0 || l.S > p.InEnd[z - 1]));
            }
            for (double s = 0; s < a.Length; s += .25) { var m = a.At(s); for (double u = 0; u < b.Length; u += .25) { var r = b.At(u); near = Math.Min(near, Js.Hypot(m.X - r.X, m.Z - r.Z)); } }
            Test("les deux tapis ne se croisent jamais", near > 5);
        }

        static void First()
        {
            Console.WriteLine("Premier écran");
            var g = new Session(S); var s = g.State;
            Test("départ sans gain caché", s.Coins == S.StartingCoins && s.Earned == 0 && s.Sorted == 0 && s.Goal == 0);
            Test("le solde de départ paie une première amélioration", s.Coins >= g.Quote("speed", 0).Cost);
            bool soon = false;
            for (int i = 0; i < 20 && !soon; i++) { if (g.Best.Count > 0) soon = true; else Run(g, 1); }
            Test("un premier achat en moins de 20 s", soon);
        }

        static void New()
        {
            Console.WriteLine("Partie neuve : prête et vide, puis première arrivée");
            var g = new Session(S); var s = g.State;
            int Inside() => s.Belt.Count + s.Out.Count + s.Lines.Sum(l => l.Hop.Count + l.Slots.Count(x => x != null)) + s.Pads.Sum(p => p.N);
            Test("rien en route, rien de simulé en cachette", s.Tick == 0 && Inside() == 0 && s.Seed == 20250305 && s.Bays[0].St == 0 && s.Bays[0].Until > s.Bays[0].Way && s.Wreck == null);
            Test("la Presse, le Portique, l’Envol et l’Incinérateur sont prêts", s.Lines[0].Level == 1 && s.Lines[0].Slots.Count == 1 && s.Pads.Count == 1 && s.Pads[0].St == 0);
            var at = new Dictionary<string, double>();
            for (int i = 0; i < 180 * HZ; i++) { g.Step(); foreach (var e in g.Events) { string k = e.Type + (e.Type == "made" ? e.T.ToString() : ""); if (!at.ContainsKey(k)) at[k] = s.Tick / (double)HZ; } g.Events.Clear(); }
            double At(string k) => at.TryGetValue(k, out var v) ? v : 1e9;
            Test($"première barge à quai en moins de 5 s ({F2(At("berth"))})", At("berth") < 5);
            Test($"sans rien acheter : premier objet recyclé à {F2(At("made0"))} s, première fusée à {F2(At("launch"))} s, premier objet brûlé à {F2(At("burn"))} s", Math.Max(Math.Max(At("made0"), At("launch")), At("burn")) < 180 && s.Earned > 0);
            var h = Session.Complete(S); h.Showcase = false; h.Leave();
            Test("une nouvelle orbite commence vide aussi", h.State.Tick == 0 && h.State.Belt.Count == 0 && h.State.Out.Count == 0 && h.Events.All(e => e.Type == "season"));
            Test("une sauvegarde reprend telle quelle", new Session(S, Copy(s)).State.Text() == s.Text());
        }

        static void Choice()
        {
            Console.WriteLine("Premier choix gagnant, prix des achats");
            long a = 0, b = 0;
            foreach (uint seed in new uint[] { 20250305, 7, 424242, 99991, 5, 77, 1234, 31337 })
            {
                State Play(bool buy) { var g = new Session(S); g.State.Seed = seed; if (buy) Test("le premier achat est proposé au départ", g.Buy(g.Quote("speed", 0))); Run(g, 180); return g.State; }
                State x = Play(false), y = Play(true);
                Test($"à 180 s, le premier achat recycle plus et brûle moins, tirage {seed} : {x.Earned} → {y.Earned} pièces, {x.Burnt} → {y.Burnt} brûlés", y.Burnt < x.Burnt && y.Sorted > x.Sorted && y.Earned > x.Earned * .97);
                a += x.Earned; b += y.Earned;
            }
            Test($"à 180 s, il rapporte plus en moyenne : {a} → {b} pièces sur huit tirages", b > a * 1.01);
            var r = Rich(); double least = 1e9; r.State.Zones = 4;
            for (int i = 0; i < S.Lines.Length; i++) foreach (string k in new[] { "level", "speed", "fare" }) { var q = r.Quote(k, i); if (q.Cost > 0) least = Math.Min(least, q.Cost / (double)r.Fare(i)); }
            Test($"un achat coûte au moins {F2(least)} fois le gain d’un objet", least >= 5);
        }

        static void Arrivals()
        {
            Console.WriteLine("Arrivées : irrégulières, jamais arrêtées ; la station se vide");
            foreach (var (dock, zones, seed) in new[] { (1, 1, 20250305u), (2, 1, 20250305u), (3, 2, 20250305u), (5, 3, 20250305u), (10, 4, 20250305u), (10, 4, 7u) })
            {
                int k = Math.Min(5, dock); var g = Session.Complete(S); var s = g.State; var born = new Dictionary<long, long>(); string name = $"quai {dock}, tirage {seed}";
                s.Seed = seed; s.Dock.Level = dock; s.Scanner.Level = s.Pad.Level = k; s.Zones = zones; s.Belt.Clear(); s.Out.Clear();
                for (int i = 0; i < s.Lines.Length; i++) { bool open = S.Lines[i].Zone < zones; var l = s.Lines[i]; l.Level = open ? k : 0; l.Hop.Clear(); l.Slots = Enumerable.Repeat<Job>(null, open ? S.Slots[k - 1] : 0).ToList(); }
                s.Pads = Enumerable.Range(0, S.Pad.Pads[k - 1]).Select(_ => new Pad()).ToList(); s.Bays = Enumerable.Range(0, S.Dock.Bays[dock - 1]).Select(i => new Bay { Until = s.Tick + 20 + 50 * i }).ToList();
                List<long> All() => s.Belt.Select(b => b.Id).Concat(s.Out.Select(o => o.Id)).Concat(s.Lines.SelectMany(l => l.Hop.Select(h => h.Id).Concat(l.Slots.Where(x => x != null).Select(p => p.Id)))).ToList();
                int n = s.Bays.Count, empty = 0; int[] was = new int[n], had = new int[n]; long gap = 0, last = s.Tick, longest = 0; var gone = new List<long>();
                for (int i = 0; i < 1800 * HZ; i++)
                {
                    g.Step(); g.Events.Clear();
                    for (int j = 0; j < n; j++)
                    {
                        var b = s.Bays[j];
                        if (b.St == 1 && was[j] != 1) { gone.Add(s.Tick - last); gap = Math.Max(gap, s.Tick - last); last = s.Tick; had[j] = b.Left; }
                        if (b.St == 2 && was[j] != 2 && had[j] - b.Left < 1) empty++;
                        was[j] = b.St;
                    }
                    foreach (long id in All()) { if (!born.ContainsKey(id)) born[id] = s.Tick; longest = Math.Max(longest, s.Tick - born[id]); }
                }
                Test($"{name} : {F2(gap / (double)HZ)} s au plus sans arrivée en trente minutes", gap <= 45 * HZ && gone.Count > 90);
                Test($"{name} : arrivées irrégulières", gone.Distinct().Count() > 25);
                Test($"{name} : aucune barge n’accoste pour rien", empty == 0);
                Test($"{name} : aucun objet sans fin, {longest / HZ} s au plus", longest < 180 * HZ);
                foreach (var b in s.Bays) { b.St = 0; b.Until = 1000000000000; }
                int t = 0; while ((All().Count > 0 || s.Pads.Any(p => p.N > 0)) && t < 900 * HZ) { g.Step(); g.Events.Clear(); t++; }
                Test($"{name} : entrées arrêtées, tout est parti en {t / HZ} s", t < 900 * HZ);
            }
            {
                var g = Session.Complete(S); var s = g.State; var P = g.Plan;
                double Mean() { double n = 0; for (int i = 0; i < 400; i++) n += g.Gap(); return n / 400; }
                s.Belt.Clear(); double calm = Mean(); for (double u = P.Scan; u > P.Bay[3]; u -= S.Belt.Gap) s.Belt.Add(new Item { Id = 1000000 + s.Belt.Count, S = u, O = u, F = -1 });
                Test("tapis plein : les barges s’espacent", Mean() > calm + 45);
                var h = Rich(); var q = h.State; long last = 0, gap = 0; int berths = 0;
                string At(int n) => string.Join("|", q.Bays.Take(n).Select(b => $"{b.St},{b.Until},{b.Left},{b.Next}"));
                for (int l = 1; l <= 10; l++)
                {
                    for (int i = 0; i < 60 * HZ; i++) { h.Step(); foreach (var e in h.Events) if (e.Type == "berth") { gap = Math.Max(gap, q.Tick - last); last = q.Tick; berths++; } h.Events.Clear(); }
                    if (l == 10) break;
                    h.Buy(h.Quote("level", What.Dock)); foreach (string k in new[] { "level", "speed" }) h.Buy(h.Quote(k, What.Scanner));
                    int n = q.Bays.Count; string at = At(n); q.Dock.Finish = q.Tick; h.Works(); Test($"agrandir vers {l + 1} ne déplace aucune barge", q.Dock.Level == l + 1 && at == At(n));
                }
                Test($"les barges continuent pendant les travaux ({berths} accostages, {gap / HZ} s au plus entre deux)", gap <= 45 * HZ);
                bool Row(double[] list, double step) => Enumerable.Range(1, list.Length - 1).All(i => Math.Abs(list[i] - list[i - 1] - step) < 1e-9);
                Test("quais et pas de tir ouverts en rangée, du plus près au plus loin", Row(S.Bays, -4.6) && Row(S.Pads, 5) && Enumerable.Range(1, 9).All(i => S.Dock.Bays[i] >= S.Dock.Bays[i - 1]));
            }
        }

        static void Flow()
        {
            Console.WriteLine("Débits, écarts, conservation");
            foreach (var (name, g) in new[] { ("neuve", new Session(S)), ("moyenne", Grow(Rich(), 60)), ("maximale", Session.Complete(S)) })
            {
                var C = S.Belt; var s = g.State;
                double gap = 9, gapOut = 9, jump = 0; long in0 = s.Id;
                int Inside() => s.Belt.Count + s.Lines.Sum(l => l.Hop.Count + l.Slots.Count(x => x != null));
                long before = Inside(), sorted = s.Sorted, burnt = s.Burnt, lostFind = 0;
                for (int i = 0; i < 240 * HZ; i++)
                {
                    g.Step();
                    for (int k = 1; k < s.Belt.Count; k++) gap = Math.Min(gap, s.Belt[k - 1].S - s.Belt[k].S);
                    for (int k = 1; k < s.Out.Count; k++) gapOut = Math.Min(gapOut, s.Out[k].U - s.Out[k - 1].U);
                    foreach (var b in s.Belt) jump = Math.Max(jump, b.S - b.O);
                    foreach (var e in g.Events) if (e.Type == "missed") lostFind++;
                    g.Events.Clear();
                }
                Test($"{name} : objets jamais superposés ({F2(gap)} / {F2(gapOut)})", gap > C.Gap - 1e-6 && gapOut > C.OutGap - 1e-6);
                Test($"{name} : aucun saut", jump <= C.Speed / HZ + 1e-9);
                Test($"{name} : aucun objet perdu ni créé", before + (s.Id - in0) == Inside() + s.Sorted - sorted + s.Burnt - burnt + lostFind);
                Test($"{name} : la chaîne tourne", s.Sorted - sorted > 10);
            }
        }

        static (int all, double least, double wait) Port(int level, uint seed)
        {
            var x = Session.Complete(S); var s = x.State; s.Seed = seed; s.Dock.Level = level;
            s.Bays = Enumerable.Range(0, S.Dock.Bays[level - 1]).Select(i => new Bay { St = 0, Until = s.Tick + 20 + 50 * i }).ToList(); Run(x, 60);
            int count = s.Bays.Count, wait = 0; var n = new int[count]; var still = new int[count]; var last = s.Bays.Select(b => b.Left).ToArray();
            for (int t = 0; t < 600 * HZ; t++)
            {
                x.Step(); x.Events.Clear();
                for (int i = 0; i < count; i++) { var b = s.Bays[i]; if (b.Left < last[i]) { n[i]++; still[i] = 0; } else if (b.St == 1 && b.Left > 0) wait = Math.Max(wait, ++still[i]); else still[i] = 0; last[i] = b.Left; }
            }
            return (n.Sum(), n.Min() / (double)n.Max(), wait / (double)HZ);
        }

        static void Effects()
        {
            Console.WriteLine("Chaque amélioration a un effet mesuré");
            var g = Rich();
            for (int l = 1; l < 10; l++) Test("quai " + (l + 1), g.DockRate(l) < g.DockRate(l + 1));
            for (int l = 1; l < 5; l++) Test("envol " + (l + 1), g.PadRate(l) < g.PadRate(l + 1));
            for (int i = 0; i < S.Lines.Length; i++)
            {
                for (int l = 1; l < 5; l++) Test($"{S.Lines[i].Name} niveau {l + 1}", g.Fare(i, l + 1, 1) > g.Fare(i, l, 1) && g.LineRate(i, l + 1, 1) >= g.LineRate(i, l, 1));
                for (int n = 1; n < 10; n++) Test($"{S.Lines[i].Name} pas {n + 1}", g.Fare(i, 1, n + 1) > g.Fare(i, 1, n) && g.LineRate(i, 1, n + 1) > g.LineRate(i, 1, n));
            }
            // le débit réel, barge par barge, sur quatre tirages
            uint[] seeds = { 20250305, 7, 424242, 99991 };
            var real = S.Dock.Load.Select((_, k) => seeds.Select(q => Port(k + 1, q)).ToArray()).ToArray();
            for (int l = 1; l < 10; l++) Test("quai " + (l + 1) + " décharge vraiment plus", real[l].Sum(r => r.all) > real[l - 1].Sum(r => r.all));
            for (int k = 0; k < 4; k++) { var r = real[9][k]; Test($"au maximum, aucune barge n’est oubliée, tirage {seeds[k]} ({F2(r.wait)} s)", r.wait < 12 && r.least > .5); }
            var full = Session.Complete(S);
            Test("au maximum, le portique suit le quai", full.ScanRate() > full.DockRate());
            Test("au maximum, l’envol suit le portique", full.PadRate() > full.ScanRate());
            long burnt = full.State.Burnt, sorted = full.State.Sorted;
            Run(full, 300);
            Test("au maximum, presque rien ne brûle", (full.State.Burnt - burnt) / (double)(full.State.Sorted - sorted) < .04);
        }

        static void Near(string name, double shown, double given) => Test($"{name} : {shown:0.0} affichés, {given:0.0} livrés", Math.Abs(given / shown - 1) <= .03);
        static int Count(Session x, int sec, string type, Action<State> before)
        {
            int n = 0; for (int i = 0; i < sec * HZ; i++) { before(x.State); x.Step(); foreach (var e in x.Events) if (e.Type == type) n++; x.Events.Clear(); }
            return n;
        }
        static void Shown()
        {
            Console.WriteLine("Le débit affiché est le débit livré, à 3 % près");
            // quai : objets réellement posés sur le tapis, station complète derrière, quatre tirages d’un quart d’heure
            for (int l = 1; l <= 10; l++)
            {
                long n = 0; Session x = null;
                foreach (uint q in new uint[] { 20250305, 7, 424242, 99991 })
                {
                    x = Session.Complete(S); var s = x.State; s.Seed = q; s.Dock.Level = l; s.Belt.Clear(); s.Bays = Enumerable.Range(0, S.Dock.Bays[l - 1]).Select(i => new Bay { Until = s.Tick + 20 + 50 * i }).ToList();
                    Run(x, 60); long id = s.Id; Run(x, 900); n += s.Id - id;
                }
                Near("quai " + l, x.DockRate(l), n / 60.0);
            }
            // portique : tapis toujours plein devant lui
            for (int l = 1; l <= 5; l++) for (int v = 1; v <= 10; v++)
            {
                var x = Session.Complete(S); x.State.Scanner.Level = l; x.State.Scanner.Speed = v; void Feed(State s) { foreach (var b in s.Bays) { b.St = 1; b.Left = 99; } }
                Count(x, 60, "scan", Feed); Near($"portique {l}, cadence {v}", x.ScanRate(), Count(x, 300, "scan", Feed) / 5.0);
            }
            // lignes : trémie toujours pleine, sortie libre
            for (int l = 1; l <= 5; l++) for (int v = 1; v <= 10; v++)
            {
                var x = Session.Complete(S); var s = x.State; var made = new int[S.Lines.Length];
                foreach (var L in s.Lines) { L.Level = l; L.Speed = v; L.Hop.Clear(); L.Slots.Clear(); for (int k = 0; k < S.Slots[l - 1]; k++) L.Slots.Add(null); }
                for (int i = 0; i < 1860 * HZ; i++)
                {
                    s.Belt.Clear(); s.Out.Clear(); foreach (var L in s.Lines) while (L.Hop.Count < S.Hopper[l - 1]) L.Hop.Add(new Hop { Id = s.Id++ });
                    x.Step(); if (i >= 60 * HZ) foreach (var e in x.Events) if (e.Type == "made") made[e.T]++; x.Events.Clear();
                }
                for (int i = 0; i < made.Length; i++) Near($"{S.Lines[i].Name} {l}, cadence {v}", x.LineRate(i), made[i] / 30.0);
            }
            // envol : file toujours pleine devant les fusées ; chacune emporte sa part
            for (int l = 1; l <= 5; l++)
            {
                var x = Session.Complete(S); var s = x.State; double end = x.Plan.Out.Length; s.Pad.Level = l; s.Out.Clear(); s.Pads = Enumerable.Range(0, S.Pad.Pads[l - 1]).Select(_ => new Pad()).ToList();
                var took = new int[s.Pads.Count]; var was = new int[s.Pads.Count];
                for (int i = 0; i < 960 * HZ; i++)
                {
                    s.Belt.Clear(); foreach (var L in s.Lines) { L.Hop.Clear(); for (int k = 0; k < L.Slots.Count; k++) L.Slots[k] = null; }
                    if (s.Out.Count == 0 || end - s.Out[s.Out.Count - 1].U >= S.Belt.OutGap) s.Out.Add(new Good { Id = s.Id++, C = 1, U = end, O = end, B = s.Tick });
                    x.Step(); x.Events.Clear(); for (int k = 0; k < took.Length; k++) { int n = s.Pads[k].N; if (i >= 60 * HZ && n > was[k]) took[k]++; was[k] = n; }
                }
                Near("envol " + l, x.PadRate(l), took.Sum() / 15.0); Test($"envol {l} : chaque fusée sert ({string.Join(",", took)})", took.Min() > took.Max() * .85);
            }
        }

        static void Purchases()
        {
            Console.WriteLine("Achats");
            var g = Rich(100); var q = g.Quote("level", 1);
            Test("un devis se paie une fois", g.Buy(q) && !g.Buy(q) && g.State.Coins == 100 - q.Cost);
            Test("solde insuffisant", g.Quote("level", 2).Reason != null && !g.Buy(g.Quote("zone")) && g.State.Coins == 100 - q.Cost);
            Test("ligne d’un module fermé", Rich().Quote("level", 3).Reason == "zone");
            var h = Rich(); h.Buy(h.Quote("level", 0));
            Test("travaux en cours", h.Quote("level", 0).Reason == "works");
            Run(h, 4); Test("travaux terminés", h.State.Lines[0].Level == 2 && h.State.Lines[0].Slots.Count == 2);
            var b = h.QuoteBoost(); Test("gains ×2", h.BuyBoost(b) && !h.BuyBoost(b) && h.Income(10) == 20);
            var h2 = Rich(); h2.Buy(h2.Quote("level", 0)); Test("travaux : trois secondes annoncées", h2.WorksLeft(0) == 3 && h2.Quote("level", 0).Reason == "works");
            Run(h2, 2); Test("travaux : encore une seconde, toujours fermé", h2.WorksLeft(0) == 1 && h2.State.Lines[0].Level == 1);
            Run(h2, 1); Test("travaux finis : le niveau suivant s’achète", h2.WorksLeft(0) == 0 && h2.State.Lines[0].Level == 2 && h2.Quote("level", 0).Reason == null);
            // un premier achat ne doit pas en ouvrir une dizaine d'un coup
            var f = new Session(S); int wide = 0; f.Buy(f.Quote("speed", 0)); for (int i = 0; i < 30; i++) { wide = Math.Max(wide, f.Best.Count); Run(f, 1); }
            Test($"premier achat : {wide} achats possibles au plus dans les 30 s", wide <= 4);
        }

        static void Launches()
        {
            Console.WriteLine("Départ des capsules");
            var g = new Session(S); var s = g.State; var P = s.Pads[0];
            P.St = 0; P.N = 4; P.Cash = 16; P.Last = s.Tick; P.Next = 0; P.Load = Enumerable.Repeat(new Cargo { T = 0, At = 1 }, 4).ToList(); s.Out.Clear();
            s.Lines[0].Slots = new List<Job> { null }; s.Lines[0].Hop.Clear(); s.Belt.Clear();
            long at = s.Tick, left = 0;
            for (int i = 0; i < 300 && left == 0; i++) { g.Step(); if (P.St == 1) left = s.Tick - at; }
            Test($"partielle : part après l’attente ({left})", left == S.Pad.Quiet);
            P.St = 0; P.N = 5; P.Cash = 20; P.Last = s.Tick; P.Load = Enumerable.Repeat(new Cargo { T = 0, At = 1 }, 5).ToList();
            for (int i = 0; i < 15; i++) g.Step();
            Test("pleine : part tout de suite", P.St == 1);
        }

        static void Hand()
        {
            Console.WriteLine("Tri à la main");
            var g = Run(new Session(S), 9); var s = g.State;
            Item it = s.Belt.Find(b => b.K != 0), raw = s.Belt.Find(b => b.K == 0); long coins = s.Coins;
            if (raw != null) Test("pas avant le portique", g.Salvage(raw.Id) == null);
            var got = g.Salvage(it.Id);
            Test("paie le gain de la ligne", got != null && s.Coins == coins + got.Cash && g.Salvage(it.Id) == null);
            s.FindAt = 0; Item f = null;
            for (int i = 0; i < 60 * HZ && f == null; i++) { g.Step(); f = s.Belt.Find(b => b.F >= 0 && b.K != 0); }
            long gems = s.Wallet.Gems; var r = f == null ? null : g.Salvage(f.Id);
            Test("une trouvaille entre au carnet", r != null && r.First && g.FindCount == 1 && s.Wallet.Gems == gems + 2);
        }

        static void Wreck()
        {
            Console.WriteLine("Épave");
            var g = Grow(Rich(), 12);
            Test("sur invitation seulement", !g.CallWreck());
            g.State.Wallet.Offer = true; Test("une seule à la fois", g.CallWreck() && !g.CallWreck());
            var seen = new HashSet<long>();
            for (int i = 0; i < 600 * HZ && g.State.Wreck != null; i++)
            {
                g.Step(); g.Events.Clear();
                foreach (var b in g.State.Belt) if (b.W != 0) seen.Add(b.Id);
                if (i == 900) g = new Session(S, Copy(g.State));        // coupée en plein déchargement
            }
            Test($"50 objets, même après une reprise ({seen.Count})", seen.Count == 50 && g.State.Wreck == null);
        }

        static void Saves()
        {
            Console.WriteLine("Sauvegarde");
            // partie enregistrée par le web le 30/12/2026, avant la mise à jour des barges
            var past = new Memory(); string file = System.IO.File.Exists("../tests/partie-avant.txt") ? "../tests/partie-avant.txt" : "../../tests/partie-avant.txt"; past.Map["x.a"] = System.IO.File.ReadAllText(file);
            var was = new Store(past, "x").Load(s => new Session(S, s));
            Test("une partie d’avant la mise à jour s’ouvre et continue", was != null && was.State.Coins == 2450568 && was.State.Zones == 4 && Run(was, 600).State.Sorted > 1282);
            // partie du 31/12/2026, ancien tapis et anciens prix : quai niveau 9, travaux, gains ×2 et fusées en cours
            past.Map["x.a"] = System.IO.File.ReadAllText(file.Replace("avant.txt", "avant-2.txt")); var then = new Store(past, "x").Load(s => new Session(S, s)); var t = then?.State;
            Test("une partie du 31/12 s’ouvre telle quelle", t != null && t.Coins == 6485050 && t.Zones == 3 && t.Sorted == 1101 && then.BoostLeft == 1799 && then.WorksLeft(2) == 11);
            Run(then, 12); Test("ses travaux se terminent, rien n’est perdu", t.Lines[2].Finish == 0 && then.BoostLeft == 1787 && t.Coins >= 6485050);
            Run(then, 600); long n0 = t.Id; Run(then, 900); Test($"elle suit les nouveaux débits ({(t.Id - n0) / 15.0:0.0} par min)", t.Sorted > 1500 && (t.Id - n0) / 15.0 > 100);
            // partie du 01/01/2027, avant la station vide au départ et les arrivées irrégulières : barges à quai et en route
            past.Map["x.a"] = System.IO.File.ReadAllText(file.Replace("avant.txt", "avant-3.txt")); var now = new Store(past, "x").Load(s => new Session(S, s)); var q = now?.State;
            Test("une partie du 01/01 s’ouvre telle quelle, tapis et barges compris", q != null && q.Coins == 39759177 && q.Zones == 3 && q.Sorted == 432 && q.Belt.Count == 28 && q.Id == 622 && q.Bays.Count == 2);
            Run(now, 600); Test("elle continue, les barges reviennent", q.Sorted > 432 + 100 && q.Id > 622 + 100 && q.Coins > 39759177);
            Session g = Grow(Rich(), 45), h = new Session(S, Copy(g.State));
            Run(g, 200); Run(h, 200);
            Test("la partie reprise suit exactement la même route", g.State.Text() == h.State.Text());
            var disk = new Memory(); Session Open(State s) => new Session(S, s);
            var st = new Store(disk, "t"); st.Load(Open); st.Save(g.State); long kept = g.State.Coins; g.State.Coins = kept + 7; st.Save(g.State);
            Test("dernière révision", new Store(disk, "t").Load(Open).State.Coins == kept + 7);
            disk.Map["t.b"] = disk.Map["t.b"].Substring(0, 400);
            Session back = new Store(disk, "t").Load(Open); var back2 = new Store(disk, "t"); back2.Load(Open);
            Test("fichier coupé : révision précédente", back.State.Coins == kept && back2.Recovered);
            disk.Map["t.a"] = "x"; var none = new Store(disk, "t"); Test("deux fichiers illisibles : signalé, conservé", none.Load(Open) == null && none.Lost && disk.Map["t.a"] == "x");
            Test("disque plein : échec annoncé", !new Store(new Full(), "t").Save(g.State));
            foreach (var (what, spoil) in new (string, Action<State>)[] { ("pièces négatives", s => s.Coins = -1), ("niveau 9", s => s.Lines[0].Level = 9), ("tapis en désordre", s => s.Belt.Reverse()),
                ("ligne sans module", s => { s.Zones = 1; s.Lines[6].Level = 1; }), ("graine nulle", s => s.Seed = 0) })
            {
                bool refused = false;
                try { var s = Copy(g.State); spoil(s); new Session(S, Copy(s)); } catch (FormatException) { refused = true; }
                Test("refuse : " + what, refused);
            }
        }

        static void Away()
        {
            Console.WriteLine("Absence, cadeau, échanges");
            const long T0 = 1800000000;
            (Session g, long got, bool ok) After(int min)
            {
                var g0 = Grow(Rich(), 8); g0.State.Coins = 0; Run(g0, 130); g0.State.Utc = T0;
                long c0 = g0.State.Coins, got = g0.Absence(T0 + min * 60);
                return (g0, got, g0.State.Coins == c0 + got);
            }
            var m = new[] { 0, 29, 30, 60, 120, 480 }.Select(After).ToArray();
            Test("rien sans absence", m[0].got == 0); Test("crédité une fois", m.All(x => x.ok) && m[3].g.Absence(T0 + 3600) == 0);
            Test("offre à partir de 30 min", m[1].g.State.Wallet.Base == 0 && m[2].g.State.Wallet.Base > 0);
            Test("borné à deux heures", Math.Abs(m[5].got - m[4].got) <= 1 && m[4].got > m[3].got);
            Test("horloge reculée", After(-90).got == 0);
            var g = m[4].g; var w = g.State.Wallet; long c = g.State.Coins, pay = w.Base; w.Gems = 200;
            Test("×3 : une seule fois, prix exact", w.Triple == 50 && g.Collect(w.Ticket, 3) && g.State.Coins == c + 2 * pay && w.Gems == 150 && !g.Collect(w.Ticket, 3));
            var k = new Wallet(); for (int i = 0; i < 299; i++) k.Second(T0); Test("cadeau pas avant 5 min", !k.Gift()); k.Second(T0);
            Test("un cadeau par jour", k.Gift() && !k.Gift() && k.Gems == 15); for (int i = 0; i < 400; i++) k.Second(T0 - 90000); Test("pas de cadeau en reculant l’horloge", !k.GiftReady);
            var x = Rich(0); x.State.Wallet.Gems = 24; Test("échange refusé sans perte", !x.Exchange(0, 50) && x.State.Wallet.Gems == 24);
            x.State.Wallet.Gems = 25; Test("échange exact", x.Exchange(0, 50) && x.State.Coins == 500 && x.State.Wallet.Gems == 0);
        }

        static void Long()
        {
            Console.WriteLine("Nouvelle orbite et longue durée");
            var g = Rich(1000000000000); Test("pas avant la fin", !g.Leave()); Grow(g, 400, 3); Test("tout s’achète", g.Best.Count == 0 && g.CanLeave);
            g.BuyBoost(g.QuoteBoost()); Run(g, 600); double left = g.BoostLeft;
            for (int i = 0; i < g.State.Finds.Length; i++) g.State.Finds[i] = 1;
            long gems = g.State.Wallet.Gems; int goal = g.State.Goal;
            Test("repart en gardant trouvailles, joyaux et objectifs", g.Leave() && g.State.Season == 1 && g.State.Zones == 1 && g.State.Finds.All(n => n == 1) && g.State.Wallet.Gems == gems && g.State.Goal == goal && g.State.Coins == S.StartingCoins);
            Test($"les gains ×2 en cours suivent, {left} s puis {g.BoostLeft} s", left == 1200 && g.BoostLeft == left && g.Income(100) == 348); g.State.Boost = 0;
            Test("gains relevés", g.Income(100) == 174); new Session(S, Copy(g.State));
            int stuck = 0;
            for (int k = 0; k < 24; k++)        // vingt-quatre usines différentes, une heure chacune
            {
                var h = Grow(Rich(), 6 + k * 5, 11 + k * 97); h.State.Wallet.Offer = true; h.CallWreck();
                for (int m = 0; m < 60; m++) { long n = h.State.Sorted; Run(h, 60); if (h.State.Sorted == n) stuck++; }
            }
            Test("24 heures simulées sans blocage", stuck == 0);
        }
    }
}
