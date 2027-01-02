using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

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
        static string N(double v) => v.ToString("F0", Js.Inv);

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
                if (v.goal >= 0) { if (v.phase == Phase.marche || v.phase == Phase.file) reserved[v.goal]++; else if (v.phase != Phase.sortie && v.phase != Phase.retrait) active[v.goal]++; }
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

            Check("la navette dépose rarement, ramène tous ceux qui attendent et ne s’arrête jamais pour rien", () =>
            {
                var told = new List<int>();
                long least = 1000000000;
                for (int k = 0; k < site.parking.levels.Length; k++)
                {
                    var l = site.parking.levels[k];
                    if (l.shuttleSeats == 0) continue;
                    var st = Session.Fresh(site);
                    st.parkingLevel = st.shuttleLevel = k + 1; st.nextCarAt = 1000000000; st.shuttleAt = 20 * HZ; st.goal = site.goals.Length; st.opening = false;
                    int node = site.parking.shuttleNode, down = 0, up = 0, before = 0, drops = 0, empty = 0, full = 0;
                    long last = -1000000000;
                    bool open = false;
                    var s = new Session(site, st);
                    for (int t = 0; t < 1200 * HZ; t++)
                    {
                        // Trois vagues de retours, plus nombreuses que les places ; le reste du temps, personne n'attend.
                        if (t == 100 * HZ || t == 400 * HZ || t == 800 * HZ) for (int n = 0; n < 35; n++) { var v = s.Newcomer(node, -1); v.paid = true; v.goal = -1; v.phase = Phase.navette; v.leaving = true; }
                        long next = s.state.nextVisitor;
                        var ids = s.state.visitors.Where(v => v.phase == Phase.navette).Select(v => v.id).ToArray();
                        s.Step();
                        int came = (int)(s.state.nextVisitor - next);
                        var here = new HashSet<long>(s.state.visitors.Select(v => v.id));
                        int left = ids.Count(id => !here.Contains(id));
                        var bus = s.Shuttle(s.Tick * Session.STEP);
                        bool stopped = bus != null && Math.Abs(bus.Value.at.x - site.parking.shuttleX) < .05;
                        Need(came == 0 && left == 0 || stopped, "niveau " + (k + 1) + " : portes ouvertes en roulant");
                        if (stopped && !open) { down = up = 0; before = ids.Length; }
                        down += came; up += left;
                        if (came > 0 && down == came) { least = Math.Min(least, s.Tick - last); last = s.Tick; drops++; }
                        if (!stopped && open)
                        {
                            if (down == 0 && up == 0) empty++;
                            Need(down <= l.shuttleSeats && (down == 0 || down >= Math.Min(l.shuttleSeats, 15) / 2.0 - 1), "niveau " + (k + 1) + " : " + down + " descentes pour " + l.shuttleSeats + " places");
                            Need(up <= l.shuttleSeats && up >= Math.Min(l.shuttleSeats, before), "niveau " + (k + 1) + " : " + up + " montées, " + before + " attendaient");
                            if (up == l.shuttleSeats) full++;
                        }
                        open = stopped;
                    }
                    Need(empty == 0, "niveau " + (k + 1) + " : " + empty + " arrêts pour rien");
                    Need(drops >= 2 && full >= 2, "niveau " + (k + 1) + " : " + drops + " déposes, " + full + " retours pleins");
                    told.Add(drops);
                }
                Need(least >= 180 * HZ, "deux déposes à " + least / HZ + " s");
                return "déposes en vingt minutes " + string.Join(", ", told) + ", jamais à moins de " + N(least / (double)HZ) + " s";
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

            Check("les gains doublés passent à la saison suivante, et l’ouverture n’en consomme pas", () =>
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
                Need(string.Join(",", seen) == "saison", "l’ouverture s’entend : " + string.Join(",", seen));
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

            // ---------------------------------------------------------------- mise à jour du 1er janvier 2027
            Check("une partie neuve et un nouvel hiver ouvrent prêts et vides, la première voiture arrive aussitôt", () =>
            {
                double Look(Session s, string name)
                {
                    var cars = new List<double>();
                    Need(s.state.visitors.Count == 0 && s.state.cars.Count == 0 && s.state.facilities.All(f => f.served == 0 && f.runUntil == 0 && f.sales.All(v => v == 0)), name + " : pas vide");
                    double whole = 0, longest = 0;
                    long known = s.state.nextCar;
                    int dry = 0;
                    for (int k = 1; k <= 240 * HZ; k++)
                    {
                        s.Step();
                        if (s.state.nextCar > known) { known = s.state.nextCar; cars.Add(k / (double)HZ); dry = 0; }
                        if (s.Held < site.parking.levels[0].stalls) longest = Math.Max(longest, ++dry / (double)HZ); else dry = 0;
                        if (whole == 0 && s.state.cars.Any(c => Math.Abs(s.CarPose(c, s.Tick * Session.STEP).at.x) < 9)) whole = k / (double)HZ;
                    }
                    Need(whole > .3 && whole < 5, name + " : première voiture après " + F(whole) + " s");
                    var gaps = cars.Skip(1).Select((v, k) => v - cars[k]).ToArray(); var later = gaps.Skip(1).ToArray();
                    Need(cars.Count >= 4 && later.Max() - later.Min() > 2 && longest <= 45, name + " : " + N(longest) + " s sans arrivée, intervalles " + string.Join(", ", gaps.Select(N)));
                    return whole;
                }
                var s = new Session(site);
                Need(s.Tick == 0 && s.state.coins == site.startingCoins, "du temps a passé avant la première image");
                double first = Look(s, "partie neuve"), worst = first;
                foreach (uint seed in new uint[] { 77, 991, 31415, 5, 6, 7 })
                {
                    var w = Session.Complete(site, 20);
                    w.showcase = w.unlimited = false;
                    w.state.seed = seed;
                    long t = w.Tick;
                    Need(w.StartSeason(), "saison");
                    Need(w.Tick == t, "l’hiver a déjà commencé");
                    worst = Math.Max(worst, Look(w, "nouvel hiver, tirage " + seed));
                }
                return "au milieu de la route après " + first.ToString("F1", Js.Inv) + " s, " + worst.ToString("F1", Js.Inv) + " s au pire sur six hivers";
            });

            Check("sans rien acheter, chaque service ouvert vend avant trois minutes", () =>
            {
                double worst = 0;
                foreach (uint seed in new uint[] { 2463534242, 77, 991, 31415 })
                {
                    var st = Session.Fresh(site);
                    st.seed = seed;
                    var s = new Session(site, st);
                    var open = Enumerable.Range(0, site.facilities.Count).Where(i => site.facilities[i].openLevel > 0).ToArray();
                    int t = 0;
                    while (open.Any(i => s.state.facilities[i].served == 0)) { s.Step(); Need(++t < 180 * HZ, "tirage " + seed + " : " + string.Join(",", open.Where(i => s.state.facilities[i].served == 0).Select(i => site.facilities[i].id)) + " n’a rien vendu"); }
                    worst = Math.Max(worst, t / (double)HZ);
                }
                return "dernière première vente à " + N(worst) + " s";
            });

            Check("le premier achat proposé rapporte plus que de ne rien acheter, et coûte plus que ne laisse un client", () =>
            {
                var told = new List<string>();
                foreach (uint seed in new uint[] { 2463534242, 77, 991, 31415 })
                {
                    double Earned(bool buys)
                    {
                        var st = Session.Fresh(site);
                        st.seed = seed;
                        var s = new Session(site, st);
                        Run(s, 180);
                        double from = s.state.earned;
                        if (buys) Need(s.Buy(s.Quote("level", site.Find("filet"))), "achat");
                        Run(s, 600);
                        return s.state.earned - from;
                    }
                    double none = Earned(false), filet = Earned(true);
                    Need(filet > none * 1.05, "tirage " + seed + " : " + Js.Text(filet) + " pièces avec, " + Js.Text(none) + " sans");
                    told.Add("+" + Js.Text(Js.Round((filet / none - 1) * 100)) + " %");
                }
                var q = new Session(site);
                double one = site.facilities[q.gate].fare + site.facilities[site.Find("epicea")].fare;
                foreach (string k in new[] { "level", "speed", "fare" }) for (int i = 0; i < site.facilities.Count; i++)
                {
                    var f = site.facilities[i]; var o = q.Quote(k, i);
                    if (f.openLevel > 0 || k == "level" && f.zone == 0) Need(o.cost >= one * 1.5, f.id + " " + k + " à " + Js.Text(o.cost) + " pour " + Js.Text(one) + " pièces par client");
                }
                return string.Join(", ", told) + " dans les dix minutes";
            });

            // Un parc ordinaire : un niveau de parking, les terrains et les bâtiments déjà ouverts.
            Session Usual(int level, int zones, int least)
            {
                var st = Session.Fresh(site);
                st.parkingLevel = st.shuttleLevel = level; st.zones = zones;
                if (least > 0) for (int i = 0; i < site.facilities.Count; i++) if (site.facilities[i].zone < zones) st.facilities[i].level = Math.Max(st.facilities[i].level, least);
                return new Session(site, st);
            }

            Check("une visite a une fin : rien de nouveau après l’heure, la file se quitte à pied, chaque place se rend une fois", () =>
            {
                int quits = 0, left = 0;
                double longest = 0;
                foreach (var (level, seed) in new (int, uint)[] { (1, 5), (3, 77), (10, 991) })
                {
                    var s = level == 10 ? Session.Complete(site, 300) : Usual(level, level > 1 ? 2 : 1, level > 1 ? 2 : 1);
                    s.state.seed = seed;
                    var was = new Dictionary<long, (int goal, Phase phase, bool over, double x, double z)>();
                    for (int k = 0; k < 1500 * HZ; k++)
                    {
                        s.Step();
                        foreach (var v in s.state.visitors)
                        {
                            var p = s.Where(v).at;
                            if (was.TryGetValue(v.id, out var o))
                            {
                                // Après l'échéance, aucune activité nouvelle : ni réservation, ni file. Le sapin déjà coupé passe encore au filet.
                                Need(!(o.over && v.goal >= 0 && v.goal != o.goal && site.facilities[v.goal].role != "pack" && v.car != -2), "visiteur " + v.id + " réserve après sa visite");
                                if (v.phase == Phase.retrait || o.phase == Phase.retrait) { double d = Js.Hypot(p.x - o.x, p.z - o.z); Need(d < .12, "un saut de " + F(d) + " m en quittant la file"); }
                                if (v.phase == Phase.retrait && o.phase != Phase.retrait) { quits++; Need(o.phase == Phase.file, "quitte " + o.phase); }
                            }
                            was[v.id] = (v.goal, v.phase, s.Over(v), p.x, p.z);
                        }
                        if (k % 30 == 0)
                        {
                            var now = new HashSet<long>(s.state.visitors.Select(v => v.id));
                            foreach (long id in was.Keys.ToArray()) if (!now.Contains(id)) { was.Remove(id); left++; }
                            foreach (var v in s.state.visitors) if (v.car != -2) longest = Math.Max(longest, (s.Tick - v.born) / (double)HZ / s.Visit);
                        }
                        if (k % 150 == 0) Sound(s);
                    }
                }
                Need(quits > 0, "personne n’a quitté de file");
                Need(longest < 1.9, "une visite dure " + F(longest) + " fois sa durée");
                return left + " visites finies, " + quits + " files quittées, au plus " + F(longest) + " fois la durée prévue";
            });

            Check("chacun repart dans sa voiture, portière ouverte, et elle attend le dernier", () =>
            {
                int gone = 0, doors = 0;
                foreach (int level in new[] { 1, 4, 10 })
                {
                    var s = level == 10 ? Session.Complete(site, 100) : Usual(level, 1, 0);
                    Dictionary<long, int> size = new Dictionary<long, int>(), back = new Dictionary<long, int>();
                    int Of(Dictionary<long, int> d, long id) => d.TryGetValue(id, out int n) ? n : 0;
                    for (int k = 0; k < 1200 * HZ; k++)
                    {
                        var before = s.state.visitors.Where(v => v.phase == Phase.parking).Select(v => (v.id, v.car)).ToArray();
                        var state = s.state.cars.ToDictionary(c => c.id, c => c.phase);
                        var known = new HashSet<long>(s.state.visitors.Select(v => v.id));
                        s.Step();
                        var here = new HashSet<long>(s.state.visitors.Select(v => v.id));
                        Car By(long id) => s.state.cars.First(c => c.id == id);
                        foreach (var v in before) if (!here.Contains(v.id)) { back[v.car] = Of(back, v.car) + 1; var c = By(v.car); Need(s.DoorOpen(c) || s.Tick - c.until <= 1, "monte portière fermée"); doors++; }
                        foreach (var v in s.state.visitors) if (v.car >= 0 && !known.Contains(v.id)) { size[v.car] = Of(size, v.car) + 1; Need(s.DoorOpen(By(v.car)), "descend portière fermée"); doors++; }
                        foreach (var c in s.state.cars)
                        {
                            if (c.phase != CarPhase.garee) Need(!s.DoorOpen(c), "roule portière ouverte");
                            if (c.phase == CarPhase.part && state.TryGetValue(c.id, out var p) && p == CarPhase.garee) { gone++; if (Of(size, c.id) == c.group) Need(Of(back, c.id) == c.group, "voiture " + c.id + " part avec " + Of(back, c.id) + " sur " + c.group); }
                        }
                    }
                }
                Need(gone > 60, "trop peu de départs : " + gone);
                return gone + " départs, " + doors + " passages de portière";
            });

            Check("les places se remplissent par rangées continues, et aucune place ouverte ne bouge", () =>
            {
                var P = site.parking;
                for (int k = 0; k < P.levels.Length; k++)
                {
                    string at = "niveau " + (k + 1);
                    var places = P.levels[k].places;
                    if (k > 0) Need(P.levels[k - 1].places.SequenceEqual(places.Take(P.levels[k - 1].places.Length)), at + " : une place a changé");
                    var rows = places.Select(id => P.spots.First(q => q.id == id)).GroupBy(q => q.z).ToList();
                    for (int r = 0; r < rows.Count; r++)
                    {
                        var xs = rows[r].Select(q => q.x).OrderBy(x => x).ToArray();
                        Need(rows[r].Select(q => q.nose).Distinct().Count() == 1, at + " : deux sens dans une rangée");
                        Need(r == rows.Count - 1 || xs.Length == P.spots.Count(q => q.z == rows[r].Key), at + " : une rangée s’ouvre avant que la précédente soit pleine");
                        for (int j = 1; j < xs.Length; j++) Need(xs[j] - xs[j - 1] < (xs[j - 1] < 0 && xs[j] > 0 ? 5.01 : 2.36), at + " : un trou dans la rangée");
                    }
                }
                return string.Join(", ", P.levels.Select(l => l.stalls)) + " places";
            });

            Check("quand les entrées ferment, tout le monde rentre en moins de quinze minutes", () =>
            {
                var told = new List<string>();
                foreach (int level in new[] { 1, 5, 10 })
                {
                    Session s;
                    if (level == 10) s = Session.Complete(site, 400); else { s = Usual(level, level > 1 ? 3 : 1, 2); Run(s, 500); }
                    int n = s.state.visitors.Count, t = 0;
                    s.closed = true;
                    while ((s.state.visitors.Count > 0 || s.state.cars.Count > 0) && t < 900) { Run(s, 1); t++; }
                    Need(s.state.visitors.Count == 0 && s.state.cars.Count == 0, "niveau " + level + " : il reste " + s.state.visitors.Count + " visiteurs et " + s.state.cars.Count + " voitures");
                    Sound(s);
                    told.Add(n + " en " + (t / 60.0).ToString("F1", Js.Inv) + " min");
                }
                return string.Join(", ", told);
            });

            string folder = new[] { "../tests/anciennes", "tests/anciennes", "../../tests/anciennes" }.FirstOrDefault(Directory.Exists);
            Check("une partie du 31 décembre se rouvre : chacun garde sa place, et le parc continue", () =>
            {
                Need(folder != null, "parties anciennes introuvables");
                var told = new List<string>();
                foreach (string name in new[] { "depart", "arret", "approche" })
                {
                    string text = File.ReadAllText(Path.Combine(folder, name + ".json"));
                    Session s = Session.Read(site, text), twin = Session.Read(site, s.Write());
                    // Ce que dit le fichier, lu sans passer par la session.
                    int people = Regex.Matches(text, "\"mood\":").Count, cars = Regex.Matches(text, "\"stall\":").Count;
                    double coins = double.Parse(Regex.Match(text, "\"coins\":([0-9.]+)").Groups[1].Value, Js.Inv);
                    Need(s.state.coins == coins && s.state.visitors.Count == people && s.state.cars.Count == cars, name + " : contenu, " + people + " et " + cars);
                    foreach (Match m in Regex.Matches(text, "\\{\"id\":([0-9]+),\"stall\":([0-9]+)")) Need(s.state.cars.Any(c => c.id == long.Parse(m.Groups[1].Value) && c.stall == int.Parse(m.Groups[2].Value)), name + " : une voiture a changé de place");
                    var bus = s.Shuttle(s.Tick * Session.STEP);
                    Need(bus != null && bus.Value.stopped == (name == "arret"), name + " : navette");
                    double least = 9; string who = ""; P here = bus.Value.at;
                    var first = new HashSet<long>(s.state.visitors.Select(v => v.id));
                    long n = s.state.nextVisitor;
                    for (int k = 0; k < 900 * HZ; k++)
                    {
                        s.Step();
                        if (k < 120 * HZ) twin.Step();
                        if (k == 120 * HZ - 1) Need(s.Write() == twin.Write(), name + " : la reprise diverge");
                        if (k % 3 == 0) { var c = s.Clearance(s.Tick * Session.STEP); if (c.gap < least) { least = c.gap; who = c.who; } }
                        if (k < 3 * HZ) { var b = s.Shuttle(s.Tick * Session.STEP); Need(b != null && Js.Hypot(b.Value.at.x - here.x, b.Value.at.z - here.z) < .5, name + " : la navette saute"); here = b.Value.at; }
                        if (k % 150 == 0) Sound(s);
                    }
                    int sent = s.state.visitors.Count(v => first.Contains(v.id));
                    Need(least > -.02, name + " : contact de " + F(least) + " m, " + who);
                    Need(s.state.nextVisitor > n + 20 && sent == 0, name + " : " + (s.state.nextVisitor - n) + " arrivées, " + sent + " visiteurs d’avant encore là");
                    told.Add(people + " visiteurs et " + cars + " voitures");
                }
                return string.Join(" ; ", told);
            });

            Console.WriteLine(bad > 0 ? bad + " épreuve(s) en échec" : "Toutes les épreuves passent.");
            return bad > 0 ? 1 : 0;
        }
    }
}
