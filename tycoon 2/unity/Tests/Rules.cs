using System;
using System.Collections.Generic;
using System.Linq;

namespace Vallee
{
    // Épreuves du cœur, sans affichage. Portage de tests/rules.js.
    static class Rules
    {
        const int HZ = Session.HZ;
        static int bad;
        static void Check(string name, Func<string> f)
        {
            try { string more = f(); Console.WriteLine("ok      " + name + (more != null ? " · " + more : "")); }
            catch (Exception e) { bad++; Console.WriteLine("ÉCHEC   " + name + " · " + e.Message); }
        }
        static void Need(bool ok, string what) { if (!ok) throw new Exception(what); }
        static void Run(Session s, int seconds) { for (int i = seconds * HZ; i > 0; i--) s.Step(); }
        static string F(double v) => v.ToString("F2", Js.Inv);

        // Chaque compteur est recompté depuis les visiteurs vivants.
        static void Sound(Session s)
        {
            int n = s.site.facilities.Count;
            var reserved = new int[n];
            var active = new int[n];
            var away = new Dictionary<long, int>();
            foreach (var v in s.state.visitors)
            {
                if (v.next >= 0) reserved[v.next]++;
                if (v.goal >= 0) { if (v.phase == Phase.marche || v.phase == Phase.file) reserved[v.goal]++; else if (v.phase != Phase.sortie) active[v.goal]++; }
                if (v.car >= 0) away[v.car] = (away.TryGetValue(v.car, out int a) ? a : 0) + 1;
                Need(s.OnPath(v), "visiteur " + v.id + " hors des chemins");
                Need(s.Tick - v.since < 400 * HZ, "visiteur " + v.id + " immobile en " + v.phase + " vers " + v.goal);
                Need(!(v.net && v.tree == 0), "filet sans sapin");
            }
            for (int i = 0; i < n; i++)
            {
                string id = s.site.facilities[i].id;
                Need(reserved[i] == s.reserved[i], "réservations " + id + " " + reserved[i] + " / " + s.reserved[i]);
                Need(active[i] == s.active[i], "usagers " + id);
                uint bits = 0;
                for (int k = 0; k < 32; k++) bits += s.occupied[i] >> k & 1;
                Need(bits == active[i], "places " + id);
                Need(s.state.facilities[i].level == 0 || active[i] <= s.Slots(i), "surnombre " + id);
                Need(s.reserved[i] <= Math.Max(s.QueuePlaces(i), 0) + 1, "file trop longue " + id);
            }
            foreach (var c in s.state.cars) Need(c.away == (away.TryGetValue(c.id, out int a) ? a : 0), "voiture " + c.id);
            Need(s.state.coins == Math.Floor(s.state.coins) && s.state.coins >= 0, "pièces");
        }

        public static int Run()
        {
            var site = SiteMap.Make();

            Check("la carte est cohérente", () =>
            {
                var net = new Network(site);
                int hall = site.parking.node;
                Need(site.facilities.Count(f => f.role == "entrance") == 1, "une seule entrée");
                foreach (var f in site.facilities)
                {
                    foreach (int n in new[] { f.door, f.leave }) Need(net.Path(hall, n, f.zone + 1) != null, "pas de chemin vers " + f.id);
                    for (int k = 0; k < f.levels.Length; k++)
                    {
                        var l = f.levels[k];
                        Need(l.places.Length == l.slots && l.slots <= 32, f.id + " niveau " + (k + 1) + " : " + l.places.Length + " places pour " + l.slots);
                        foreach (var p in l.places) foreach (var q in p.ride) Need(Math.Abs(q.x) <= f.w / 2 + .3 && q.z > -1 && q.z < f.d + .8, f.id + " place hors du bâtiment " + q.x + " " + q.z);
                    }
                }
                for (int i = 0; i < site.facilities.Count; i++)
                    for (int j = i + 1; j < site.facilities.Count; j++)
                    {
                        Facility a = site.facilities[i], b = site.facilities[j];
                        Need(Math.Abs(a.x - b.x) > (a.w + b.w) / 2 || a.z + a.d < b.z - 3 || b.z + b.d < a.z - 3, a.id + " touche " + b.id);
                    }
                foreach (var e in site.edges)
                {
                    PathNode a = site.nodes[e.a], b = site.nodes[e.b];
                    foreach (var f in site.facilities)
                        for (double t = 0; t <= 1; t += .05)
                        {
                            double x = a.x + (b.x - a.x) * t, z = a.z + (b.z - a.z) * t;
                            Need(!(Math.Abs(x - f.x) < f.w / 2 && z > f.z && z < f.z + f.d), "un chemin traverse " + f.id);
                        }
                }
                return site.facilities.Count + " bâtiments, " + site.parking.levels.Length + " niveaux de parking";
            });

            Check("une partie jouée 100 minutes reste saine, sans collision ni visiteur bloqué", () =>
            {
                double least = 9;
                string who = "";
                int worst = 0;
                long when = 0;
                foreach (uint seed in new uint[] { 2463534242, 77, 991 })
                {
                    var s = new Session(site);
                    s.state.seed = seed;
                    for (int m = 0; m < 100 * 20; m++)
                    {
                        for (int k = 0; k < 3 * HZ; k++)
                        {
                            s.Step();
                            if (k % 5 == 0) { var c = s.Clearance(s.Tick * Session.STEP); if (c.gap < least) { least = c.gap; who = c.who; when = s.Tick; } }
                        }
                        Sound(s);
                        worst = Math.Max(worst, s.state.visitors.Count);
                        string[] o = { "parking", "zone", "level", "fare", "speed" };
                        for (int g = 0; g < 4; g++)
                        {
                            string kind = o[(int)Math.Floor(s.Random() * 5)];
                            int i = kind == "zone" ? s.state.zones : kind == "parking" ? 0 : (int)Math.Floor(s.Random() * site.facilities.Count);
                            var q = s.Quote(kind, i);
                            s.state.coins += 400;
                            if (q.Open) s.Buy(q);
                        }
                    }
                }
                Need(least > -.02, "contact de " + F(least) + " m : " + who + " au tick " + when);
                return "au plus près " + F(least) + " m (" + who + "), " + worst + " visiteurs au plus";
            });

            Check("le parc complet tourne à plein, sans collision", () =>
            {
                var s = Session.Complete(site, 60);
                double least = 9;
                string who = "";
                for (int k = 0; k < 900 * HZ; k++)
                {
                    s.Step();
                    if (k % 4 == 0) { var c = s.Clearance(s.Tick * Session.STEP); if (c.gap < least) { least = c.gap; who = c.who; } }
                    if (k % 90 == 0) Sound(s);
                }
                Need(least > -.02, "contact de " + F(least) + " m : " + who);
                for (int i = 0; i < site.facilities.Count; i++) Need(s.state.facilities[i].served > 0, site.facilities[i].id + " ne sert personne");
                return s.state.visitors.Count + " visiteurs, " + s.state.cars.Count + " voitures, au plus près " + F(least) + " m (" + who + ")";
            });

            Check("une partie reprise se déroule comme si elle n’avait pas été fermée", () =>
            {
                foreach (int at in new[] { 130, 611, 1507 })
                {
                    var a = Session.Complete(site, 0);
                    a.unlimited = a.showcase = false;
                    Run(a, at);
                    var b = Session.Read(site, a.Write());
                    for (int k = 0; k < 120 * HZ; k++) { a.Step(); b.Step(); }
                    Need(a.Write() == b.Write(), "les deux parties divergent après " + at + " s");
                }
                return null;
            });

            Check("deux emplacements : le précédent sert si le dernier est abîmé", () =>
            {
                var d = new MemoryDisk();
                Session Open(string t) => Session.Read(site, t);
                var store = new RevisionStore(d, "x");
                Need(store.Load(Open) == null, "disque vide");
                var s = new Session(site);
                Need(store.Save(s.Write()), "écriture 1");
                Run(s, 40);
                Need(store.Save(s.Write()), "écriture 2");
                Need(new RevisionStore(d, "x").Load(Open).Tick == s.Tick, "dernière révision");
                d.d["x/parc-b"] = d.d["x/parc-b"].Substring(0, d.d["x/parc-b"].Length - 40);
                var again = new RevisionStore(d, "x");
                var old = again.Load(Open);
                Need(old != null && old.Tick < s.Tick && again.recovered, "révision précédente");
                d.d["x/parc-a"] = "n’importe quoi";
                var lost = new RevisionStore(d, "x");
                Need(lost.Load(Open) == null && lost.damaged, "aucune lisible");
                lost.SetAside(1);
                Need(d.d.Count == 2, "fichiers conservés de côté");
                return null;
            });

            Check("une fenêtre plus ancienne n’écrase pas la plus récente", () =>
            {
                var d = new MemoryDisk();
                RevisionStore a = new RevisionStore(d, "x"), b = new RevisionStore(d, "x");
                a.Load(t => t); b.Load(t => t);
                Need(a.Save("un") && a.Save("deux"), "première fenêtre");
                Need(!b.Save("ancienne"), "la seconde devait refuser");
                return null;
            });

            Check("un achat ne se paie qu’une fois, et jamais à crédit", () =>
            {
                var s = new Session(site);
                s.state.coins = 100;
                var q = s.Quote("level", site.Find("filet"));
                Need(s.Buy(q) && !s.Buy(q), "deux appuis");
                Need(s.state.coins == 100 - q.cost, "montant");
                s.state.coins = 0;
                Need(s.Quote("fare", s.gate).reason == "Solde insuffisant" && !s.Buy(s.Quote("fare", s.gate)), "crédit");
                Need(s.Quote("level", site.facilities.Count - 1).reason == "Terrain à acheter", "terrain");
                var b = s.QuoteBoost();
                s.state.coins = 1000;
                Need(s.BuyBoost(b) && !s.BuyBoost(b) && s.state.coins == 850, "gains doublés");
                return null;
            });

            Check("un tour part plein aussitôt, ou deux secondes après la dernière montée", () =>
            {
                int i = site.Find("manege");
                var start = Session.Fresh(site);
                start.zones = 2; start.parkingLevel = start.shuttleLevel = 7;
                foreach (string k in new[] { "accueil", "epicea", "nordmann" }) start.facilities[site.Find(k)].level = 4;
                start.facilities[i].level = 1;
                var s = new Session(site, start);
                int full = 0, partial = 0;
                s.On(e =>
                {
                    if (e.kind != "depart" || e.index != i) return;
                    long last = s.state.facilities[i].boardAt;
                    if (s.active[i] == s.Slots(i)) { full++; Need(s.Tick == last, "tour plein retardé"); }
                    else { partial++; Need(s.Tick - last <= 2 * HZ + 1, "tour incomplet retardé de " + (s.Tick - last)); }
                    Need(!s.state.visitors.Any(v => v.goal == i && v.phase == Phase.acces), "départ pendant une montée");
                });
                Run(s, 1500);
                Need(full > 3 && partial > 3, "trop peu de tours : " + full + " et " + partial);
                return full + " pleins, " + partial + " incomplets";
            });

            Check("le premier tour emmène toute la file, dans la limite des places", () =>
            {
                int rides = 0;
                for (int i = 0; i < site.facilities.Count; i++)
                {
                    var f = site.facilities[i];
                    if (!f.batch) continue;
                    foreach (int level in new[] { 1, 5 })
                        foreach (int n in new[] { 2, 3, 5, 8, 12, 20 })
                        {
                            // Les personnes entrent en file par la sauvegarde, comme après une reprise.
                            var st = Session.Fresh(site);
                            st.zones = 4;
                            st.nextCarAt = 1000000000;
                            st.shuttleAt = 1000000000;
                            st.facilities[i].level = level;
                            if (n > new Session(site, st).QueuePlaces(i)) continue;
                            for (int k = 0; k < n; k++)
                                st.visitors.Add(new Visitor { id = k + 1, car = -1, goal = i, slot = -1, from = f.door, to = f.door, epoch = 4, next = -1, wants = 1, mood = .42, paid = true, phase = Phase.file, along = k * Session.PITCH, ticket = k + 1 });
                            st.nextVisitor = n;
                            var s = new Session(site, st);
                            int left = 0, at = i;
                            s.On(e => { if (e.kind == "depart" && e.index == at && left == 0) left = s.active[at]; });
                            for (int k = 0; k < 60 * HZ && left == 0; k++) s.Step();
                            Need(left == Math.Min(n, s.Slots(i)), f.id + " niveau " + level + " part à " + left + " devant une file de " + n);
                            rides++;
                        }
                }
                return rides + " départs";
            });

            Check("niveaux, équipe et prix améliorent toujours quelque chose", () =>
            {
                var s = Session.Complete(site, 0);
                for (int i = 0; i < site.facilities.Count; i++)
                {
                    var f = site.facilities[i];
                    for (int l = 1; l < 5; l++)
                    {
                        Preview a = s.See(i, l, 1, 1), b = s.See(i, l + 1, 1, 1);
                        Need(b.perMinute > a.perMinute, f.id + " niveau " + (l + 1) + " : débit " + a.perMinute + " → " + b.perMinute);
                        Need(b.fare > a.fare || f.fare < 3, f.id + " niveau " + (l + 1) + " : prix");
                        Need(s.See(i, l, l + 1, 1).perMinute > s.See(i, l, l, 1).perMinute, f.id + " équipe " + (l + 1) + " au niveau " + l);
                        Need(s.See(i, 3, 1, l + 1).fare > s.See(i, 3, 1, l).fare, f.id + " tarif");
                        Need(f.levels[l].cost > (l > 1 ? f.levels[l - 1].cost : 0), f.id + " coût");
                    }
                }
                return null;
            });

            Check("la chorale descend, visite et repart ; l’absence ne se paie qu’une fois", () =>
            {
                var s = new Session(site);
                Run(s, 60);
                s.state.wallet.queue = 50;
                bool seen = false;
                for (int k = 0; k < 2400 * HZ && !(seen && s.state.coachArrival == 0); k++) { s.Step(); seen = seen || s.state.delivered == 50 && s.state.wallet.queue == 0; if (k % 300 == 0) Sound(s); }
                Need(seen && s.state.coachArrival == 0 && s.state.returned == s.state.delivered, "le traîneau n’est pas reparti : " + s.state.returned + "/" + s.state.delivered);
                s.MarkTime(1e6);
                double gain = s.CreditAbsence(1e6 + 4000), again = s.CreditAbsence(1e6 + 4000);
                Need(gain > 0 && again == 0, "absence " + gain + " puis " + again);
                double coins = s.state.coins;
                s.state.wallet.gems = 50;
                Func<Wallet, double, double> triple = (n, c) => n.Collect(n.ticket, true, c);
                Need(!Wallet.Transaction(s, triple, () => false) && s.state.coins == coins && s.state.wallet.gems == 50, "retour en arrière");
                Need(Wallet.Transaction(s, triple, () => true) && s.state.coins == coins + 2 * gain, "triplement");
                Need(!Wallet.Transaction(s, triple, () => true), "une seule fois");
                return null;
            });

            Check("une nouvelle saison repart d’une carte neuve et garde les flocons", () =>
            {
                var s = Session.Complete(site, 100);
                s.showcase = s.unlimited = false;
                s.state.wallet.gems = 33;
                Need(s.StartSeason(), "refusée");
                Need(s.state.season == 1 && s.state.zones == 1 && s.state.coins == site.startingCoins && s.state.wallet.gems == 33, "état");
                Run(s, 200);
                Sound(s);
                Need(s.Income(100) == 150, "recettes de saison");
                return null;
            });

            // ---------------------------------------------------------------- mise à jour du 31 décembre 2026
            // Un bâtiment seul, avec n visiteurs déjà en file devant lui, ou installés pour un tour qui finit dans une seconde.
            Session Alone(int i, int level, int n, bool riding = false)
            {
                var f = site.facilities[i];
                var st = Session.Fresh(site);
                st.zones = 4; st.nextCarAt = st.shuttleAt = 1000000000; st.facilities[i].level = level; st.goal = site.goals.Length;
                if (!riding) n = Math.Min(n, new Session(site, st).QueuePlaces(i));
                for (int k = 0; k < n; k++)
                {
                    var v = new Visitor { id = k + 1, car = -1, goal = i, slot = -1, from = f.door, to = f.door, epoch = 4, next = -1, mood = .42, paid = true, phase = Phase.file, along = k * Session.PITCH, ticket = k + 1 };
                    if (riding) { v.phase = Phase.usage; v.slot = k; v.level = level; v.until = 30; v.along = 0; }
                    st.visitors.Add(v);
                }
                st.nextVisitor = n;
                if (riding) { st.facilities[i].boardAt = 1; st.facilities[i].runUntil = 30; }
                return new Session(site, st);
            }

            Check("un chantier reste sous 100 % tant qu’il n’est pas ouvert, et dit ce qu’il attend", () =>
            {
                var seen = new HashSet<string>();
                double longest = 0;
                foreach (var (id, level) in new[] { ("couronnes", 2), ("manege", 3), ("epicea", 2), ("train", 2), ("grand-sapin", 1), ("auberge", 3) })
                {
                    int i = site.Find(id);
                    var s = Alone(i, level, 20);
                    s.state.coins = 1e9;
                    for (int k = 0; k < 40 * HZ && !(s.active[i] >= Math.Min(4, s.Slots(i))); k++) s.Step();
                    Need(s.active[i] > 0, id + " : personne");
                    Need(s.Buy(s.Quote("level", i)), id + " : achat");
                    s.state.facilities[i].finishAt = s.Tick + 1;
                    long since = s.Tick;
                    while (s.state.facilities[i].level == level)
                    {
                        s.Step();
                        if (s.state.facilities[i].level != level) break;
                        double g = s.BuildProgress(i);
                        string wait = s.Awaited(i);
                        Need(g <= .99, id + " affiche " + Math.Round(g * 100) + " % avant l’ouverture");
                        Need(wait == "Fin du tour" || wait == "Derniers clients", id + " n’explique pas son attente : " + wait);
                        Need(s.Quote("level", i).reason == "Travaux en cours", id + " vendu deux fois");
                        seen.Add(wait);
                        Need(s.Tick - since < 240 * HZ, id + " ne s’ouvre pas");
                    }
                    longest = Math.Max(longest, (s.Tick - since) / (double)HZ);
                    Need(!s.state.visitors.Any(v => v.goal == i && v.phase == Phase.sortie), id + " s’ouvre sur quelqu’un qui sort");
                    Need(s.Awaited(i) == "" && s.BuildProgress(i) == 1 && s.Quote("level", i).Open, id + " : le niveau suivant devait s’acheter");
                }
                Need(seen.Count == 2, "les deux attentes devaient se voir");
                var p = new Session(site);
                p.state.coins = 1e9;
                Need(p.Buy(p.Quote("parking", 0)), "parking");
                for (int k = 0; k < 400 * HZ && p.state.parkingLevel == 1; k++) { Need(p.ParkingProgress <= .99, "parking à 100 % avant l’ouverture"); p.Step(); }
                Need(p.state.parkingLevel == 2 && p.Quote("parking", 0).Open, "parking : niveau suivant");
                return "attente la plus longue " + longest.ToString("F0", Js.Inv) + " s";
            });

            Check("à la fin d’un tour, chacun sort à son moment : personne ne marche dans un autre", () =>
            {
                double least = 9, slow = 0;
                string who = "";
                for (int i = 0; i < site.facilities.Count; i++)
                {
                    var f = site.facilities[i];
                    if (!f.batch) continue;
                    for (int level = 1; level <= f.levels.Length; level++)
                    {
                        var s = Alone(i, level, f.levels[level - 1].slots, true);
                        long end = 30, last = 0;
                        for (int k = 0; k < 90 * HZ; k++)
                        {
                            s.Step();
                            var exits = s.state.visitors.Where(v => v.goal == i && v.phase == Phase.sortie).Select(v => s.Where(v).at).ToArray();
                            if (exits.Length == 0 && s.Tick > end) break;
                            last = s.Tick;
                            for (int a = 0; a < exits.Length; a++) for (int b = a + 1; b < exits.Length; b++)
                            {
                                P x = exits[a], y = exits[b];
                                double d = Js.Hypot(x.x - y.x, x.z - y.z);
                                if (Math.Abs(x.y - y.y) < 1.2 && d < least) { least = d; who = f.id + " niveau " + level; }
                            }
                        }
                        slow = Math.Max(slow, (last - end) / (double)HZ - s.Set(i, level).leave.Max(l => l.length) / site.walkSpeed);
                    }
                }
                Need(least > .3, "deux visiteurs à " + F(least) + " m : " + who);
                return "au plus près " + F(least) + " m (" + who + "), sortie allongée de " + slow.ToString("F1", Js.Inv) + " s au plus";
            });

            Check("la navette sert toutes ses places à la descente et à la montée, sans surnombre", () =>
            {
                var told = new List<int>();
                for (int k = 0; k < site.parking.levels.Length; k++)
                {
                    var l = site.parking.levels[k];
                    if (l.shuttleSeats == 0) continue;
                    var st = Session.Fresh(site);
                    st.parkingLevel = st.shuttleLevel = k + 1; st.nextCarAt = 1000000000; st.shuttleAt = 20 * HZ; st.goal = site.goals.Length;
                    int node = site.parking.shuttleNode;
                    for (int n = 0; n < 30; n++) st.visitors.Add(new Visitor { id = n + 1, car = -1, goal = -1, slot = -1, from = node, to = node, epoch = 1, next = -1, mood = .42, paid = true, leaving = true, phase = Phase.navette });
                    st.nextVisitor = 30;
                    var s = new Session(site, st);
                    int down = 0, up = 0;
                    for (int t = 0; t < l.shuttleSeconds * HZ; t++)
                    {
                        long next = s.state.nextVisitor;
                        var before = s.state.visitors.Where(v => v.phase == Phase.navette).Select(v => v.id).ToArray();
                        s.Step();
                        int came = (int)(s.state.nextVisitor - next);
                        var here = new HashSet<long>(s.state.visitors.Select(v => v.id));
                        int left = before.Count(id => !here.Contains(id));
                        var bus = s.Shuttle(s.Tick * Session.STEP);
                        Need(came == 0 && left == 0 || bus != null && Math.Abs(bus.Value.at.x - site.parking.shuttleX) < .05, "niveau " + (k + 1) + " : portes ouvertes en roulant");
                        down += came; up += left;
                    }
                    Need(down == l.shuttleSeats && up == l.shuttleSeats, "niveau " + (k + 1) + " : " + l.shuttleSeats + " places, " + down + " descentes et " + up + " montées");
                    told.Add(l.shuttleSeats);
                }
                return "places " + string.Join(", ", told);
            });

            Check("la chorale garde son programme et ne se fait pas attendre", () =>
            {
                var times = new List<double>();
                foreach (uint seed in new uint[] { 2463534242, 77, 991, 31415 })
                {
                    var s = Session.Complete(site, 200);
                    s.state.seed = seed;
                    s.state.wallet.queue = 50;
                    long arrived = 0;
                    var plan = new Dictionary<long, int>();
                    for (int k = 0; k < 90 * 60 * HZ; k++)
                    {
                        s.Step();
                        foreach (var v in s.state.visitors) if (v.car == -2)
                        {
                            Need(!plan.TryGetValue(v.id, out int w) || v.wants <= w, "un repas rallonge la visite d’un choriste");
                            plan[v.id] = v.wants;
                        }
                        if (arrived == 0 && s.state.delivered == 50) arrived = s.Tick;
                        if (arrived != 0 && s.state.coachArrival == 0) break;
                    }
                    Need(s.state.coachArrival == 0, "le traîneau attend encore après 90 minutes");
                    times.Add((s.Tick - arrived) / (double)HZ / 60);
                }
                Need(times.Max() <= 20, "le traîneau attend " + string.Join(", ", times.Select(t => t.ToString("F0", Js.Inv))) + " min");
                return "repart " + string.Join(", ", times.Select(t => t.ToString("F1", Js.Inv))) + " min après la dernière descente";
            });

            Check("les gains doublés passent à la saison suivante, et la mise en place n’en consomme pas", () =>
            {
                var s = Session.Complete(site, 100);
                s.showcase = s.unlimited = false;
                s.state.coins = 1e6;
                Need(s.BuyBoost(s.QuoteBoost()), "achat");
                Run(s, 60);
                long left = s.BoostLeft;
                var old = s.QuoteBoost();
                var seen = new HashSet<string>();
                s.On(e => seen.Add(e.kind));
                Need(s.StartSeason(), "saison");
                Need(s.BoostLeft == left && left > 0, "il restait " + left / HZ + " s, il reste " + s.BoostLeft / HZ + " s");
                Need(!s.CanBoost(old), "un devis de l’hiver passé tient encore");
                Need(string.Join(",", seen) == "saison", "la mise en place s’entend : " + string.Join(",", seen));
                Need(Session.Read(site, s.Write()).BoostLeft == left, "reprise");
                Run(s, 10);
                Need(s.BoostLeft == left - 10 * HZ, "il s’écoule ensuite");
                return null;
            });

            Check("le premier achat ouvre un choix, pas une avalanche", () =>
            {
                var s = new Session(site);
                List<string> Choices()
                {
                    var list = new List<string>();
                    foreach (string k in new[] { "level", "speed", "fare" }) for (int i = 0; i < site.facilities.Count; i++) if (s.Quote(k, i).Open) list.Add(site.facilities[i].id + " " + k);
                    if (s.Quote("parking", 0).Open) list.Add("parking");
                    if (s.Quote("zone", 1).Open) list.Add("terrain");
                    return list;
                }
                var before = Choices();
                Need(before.Count >= 1, "rien à acheter au départ");
                Need(s.Buy(s.Quote("level", site.Find("filet"))), "premier achat");
                var after = Choices();
                var added = new HashSet<string>();
                for (int k = 0; k < 60; k++) { Run(s, 1); foreach (string o in Choices()) if (!before.Contains(o)) added.Add(o); }
                Need(after.Count < before.Count && added.Count <= 4, before.Count + " choix avant, " + after.Count + " après, puis " + string.Join(", ", added));
                return before.Count + " choix avant, " + after.Count + " juste après, " + added.Count + " nouveaux dans la minute";
            });

            Check("la première image est vivante : une coupe de sapin et une voiture qui roule", () =>
            {
                bool Live(Session s) => s.state.visitors.Any(v => v.goal >= 0 && v.goal != s.gate && (v.phase == Phase.usage || v.phase == Phase.assis)) && s.state.cars.Any(c => c.phase != CarPhase.garee && Math.Abs(s.CarPose(c, s.Tick * Session.STEP).at.x) < 12);
                void Look(Session s, string name) { for (int k = 0; k < 2 * HZ; k++) { Need(Live(s), name + " : image vide après " + (k / (double)HZ).ToString("F1", Js.Inv) + " s"); s.Step(); } }
                Look(new Session(site), "partie neuve");
                int ok = 0;
                foreach (uint seed in new uint[] { 77, 991, 31415, 5, 6, 7 })
                {
                    var s = Session.Complete(site, 20);
                    s.showcase = s.unlimited = false;
                    s.state.seed = seed;
                    Need(s.StartSeason(), "saison");
                    Look(s, "nouvel hiver, tirage " + seed);
                    ok++;
                }
                return "partie neuve et " + ok + " nouveaux hivers";
            });

            Console.WriteLine(bad > 0 ? bad + " épreuve(s) en échec" : "Toutes les épreuves passent.");
            return bad > 0 ? 1 : 0;
        }
    }
}
