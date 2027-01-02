// La partie : règles, économie et tapis (portage de js/core/session.js). Aucune dépendance à Unity.
// La vue lit l'état et vide la file d'événements ; elle ne crédite jamais rien elle-même.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace Thock
{
    public sealed class Stats
    {
        public double keys, words, sold, gold, crates, combo, frenzies, drones;
    }

    public sealed class State
    {
        public double coins = Site.WELCOME_COINS, run, total, gems = Site.WELCOME_GEMS, plates;
        public int generation;
        public int[] stations = new int[Site.STATIONS.Length];
        public int cadence, model, halls = 1;
        public Dictionary<string, int> kits = new Dictionary<string, int> { { "creme", 1 } };
        public string kit = "creme";
        public int pity;
        public List<int> goals = new List<int>();
        public double combo;
        public Stats stats = new Stats();
        public double charge, frenzy;
        public int word, typed;
        public double drone = Site.DRONE.first, active;
        public string giftDay = "";
        public double giftClock, seen;
        public uint seed;
    }

    public sealed class Item
    {
        public int id, hall, parts, model;
        public double s, prev, age;
        public bool gold, landed;
        // à l'usage de la vue seulement
        public double hit = double.NaN, view = double.NaN;
    }

    public sealed class Ev
    {
        public string type, kind, word;
        public Item item;
        public double amount;
        public int station, index, count, gems, gain;
        public bool hit, gem, opened, milestone, isNew;
        public Kit kit;
        public bool placed; public float x, y;       // point touché à l'écran, posé par la vue
    }

    public sealed class Quote
    {
        public string kind, reason;
        public int index, level, count;
        public double cost;
        public bool available;
    }

    public sealed class Triple { public int cost; public double extra; }
    public sealed class Return { public double minutes, @base; public Triple triple; }
    public sealed class Crate { public Kit kit; public bool isNew; }

    public sealed class Session
    {
        static readonly Station[] S = Site.STATIONS;
        public static readonly RoadPath route = new RoadPath(Site.ROUTE, 4);
        // les rangées sont droites : on cherche seulement dans la bonne
        public static readonly double[] stationAt = S.Select(s => route.Locate(s.x, Site.ROUTE[s.row * 2][1])).ToArray();

        public State state;
        public IRandom rng;
        public List<Ev> events = new List<Ev>();
        public readonly List<Item> items = new List<Item>();
        public readonly double[] halls = new double[3];
        public double combo, idle, frenzy, droneLeft, exit;
        public int serial;
        public bool unlimited;
        public Triple away;

        public static State Fresh(uint seed) { var s = new State { seed = seed }; s.stations[0] = 1; return s; }

        public Session(State state)
        {
            this.state = state;
            rng = new Mulberry(state.seed);
            ResetHalls(state.active == 0);
            combo = state.combo;
            frenzy = Num.Clamp(state.frenzy, 0, Site.FRENZY.seconds);        // un bonus lancé survit à la fermeture
            exit = ExitTarget();
        }
        // Une usine neuve ouvre vide : le moule se remplit sous les yeux, rien n'est déjà en route. Une partie reprise moule tout de suite.
        void ResetHalls(bool empty) { for (int h = 0; h < 3; h++) halls[h] = empty && h == 0 ? 0 : 0.99 - h / 3.0; }

        // ---- sauvegarde : même JSON que la version web ----
        public static Session Open(string body)
        {
            var raw = Json.Parse(body) as Dictionary<string, object> ?? throw new FormatException("Format inconnu.");
            if (!raw.TryGetValue("v", out var v) || !(v is double version) || version != 1 || !raw.TryGetValue("stations", out var list) || !(list is List<object> levels)) throw new FormatException("Format inconnu.");
            var st = Fresh(1);
            double D(string k, double or) => raw.TryGetValue(k, out var o) ? (o is double d && !double.IsNaN(d) && !double.IsInfinity(d) ? d : throw new FormatException("Valeurs invalides.")) : or;
            double Sum(string k, double or) { double d = D(k, or); return d >= 0 ? d : throw new FormatException("Valeurs invalides."); }
            int I(string k, int or, int max) => checked((int)Num.Clamp(D(k, or), 0, max));
            string T(string k, string or) => raw.TryGetValue(k, out var o) && o is string t ? t : or;
            st.coins = Sum("coins", 0); st.run = Sum("run", 0); st.total = Sum("total", 0); st.gems = Sum("gems", st.gems); st.plates = Sum("plates", 0);
            if (levels.Count != S.Length || !levels.All(l => l is double d && d >= 0 && d < 1e6)) throw new FormatException("Valeurs invalides.");
            st.stations = levels.Select(l => (int)(double)l).ToArray();
            st.generation = I("generation", 0, int.MaxValue); st.cadence = I("cadence", 0, Site.CADENCE.max); st.model = I("model", 0, Site.MODELS.Length - 1); st.halls = Math.Max(1, I("halls", 1, 3));
            if (raw.TryGetValue("kits", out var kits) && kits is Dictionary<string, object> owned) { st.kits.Clear(); foreach (var p in owned) if (p.Value is double n && n >= 1) st.kits[p.Key] = (int)Math.Min(n, 1e9); }
            st.kit = T("kit", "creme"); if (!Site.KITS.Any(k => k.id == st.kit)) st.kit = "creme";
            st.pity = I("pity", 0, int.MaxValue);
            if (raw.TryGetValue("goals", out var goals) && goals is List<object> done) st.goals = done.OfType<double>().Select(d => (int)d).ToList();
            if (raw.TryGetValue("stats", out var stats) && stats is Dictionary<string, object> marks)
            {
                double M(string k) => marks.TryGetValue(k, out var o) && o is double d ? d : 0;
                st.stats = new Stats { keys = M("keys"), words = M("words"), sold = M("sold"), gold = M("gold"), crates = M("crates"), combo = M("combo"), frenzies = M("frenzies"), drones = M("drones") };
            }
            st.combo = D("combo", 0); st.charge = D("charge", 0); st.frenzy = D("frenzy", 0); st.word = I("word", 0, int.MaxValue); st.typed = I("typed", 0, 100);
            if (st.typed >= Site.WORDS[st.word % Site.WORDS.Length].Length) st.typed = 0;
            st.drone = D("drone", st.drone); st.active = D("active", 0); st.giftDay = T("giftDay", ""); st.giftClock = D("giftClock", 0); st.seen = D("seen", 0);
            st.seed = unchecked((uint)(long)Num.Clamp(D("seed", 1), 0, uint.MaxValue));
            return new Session(st);
        }
        public string Serialize()
        {
            var s = state; s.seed = rng.State; s.combo = 0; s.frenzy = frenzy;
            string N(double d) => Json.Number(d);
            var b = new StringBuilder("{\"v\":1");
            void A(string k, string v) => b.Append(",\"").Append(k).Append("\":").Append(v);
            A("coins", N(s.coins)); A("run", N(s.run)); A("total", N(s.total)); A("gems", N(s.gems)); A("plates", N(s.plates)); A("generation", N(s.generation));
            A("stations", "[" + string.Join(",", s.stations.Select(l => N(l))) + "]"); A("cadence", N(s.cadence)); A("model", N(s.model)); A("halls", N(s.halls));
            A("kits", "{" + string.Join(",", s.kits.Select(p => Json.Quote(p.Key) + ":" + N(p.Value))) + "}"); A("kit", Json.Quote(s.kit)); A("pity", N(s.pity));
            A("goals", "[" + string.Join(",", s.goals.Select(g => N(g))) + "]"); A("combo", "0");
            var t = s.stats;
            A("stats", "{\"keys\":" + N(t.keys) + ",\"words\":" + N(t.words) + ",\"sold\":" + N(t.sold) + ",\"gold\":" + N(t.gold) + ",\"crates\":" + N(t.crates) + ",\"combo\":" + N(t.combo) + ",\"frenzies\":" + N(t.frenzies) + ",\"drones\":" + N(t.drones) + "}");
            A("charge", N(s.charge)); A("frenzy", N(s.frenzy)); A("word", N(s.word)); A("typed", N(s.typed)); A("drone", N(s.drone)); A("active", N(s.active)); A("giftDay", Json.Quote(s.giftDay)); A("giftClock", N(s.giftClock)); A("seen", N(s.seen)); A("seed", N(s.seed));
            return b.Append('}').ToString();
        }

        void Emit(Ev e) => events.Add(e);
        void Emit(string type) => events.Add(new Ev { type = type });
        static readonly List<Ev> none = new List<Ev>();
        public List<Ev> Drain() { if (events.Count == 0) return none; var e = events; events = new List<Ev>(); return e; }

        // ---- chiffres ----
        public int Opened { get { int n = 0; while (n < S.Length && state.stations[n] > 0) n++; return n; } }
        public double ExitTarget() => stationAt[Opened - 1] + Site.EXIT_GAP;
        public static int Milestones(int level) { int n = 0; foreach (int m in Site.MILESTONES) if (level >= m) n++; return n; }
        public double StationValue(int i) => StationValue(i, state.stations[i]);
        public double StationValue(int i, int level) => S[i].value * level * Num.Pow(2, Milestones(level));
        public double KitBonus { get { double b = 0; foreach (var k in Site.KITS) if (state.kits.TryGetValue(k.id, out int n) && n > 0) b += Site.RARITY[k.r].bonus * (1 + 0.25 * (Math.Min(n, 9) - 1)); return b; } }
        public double PlateBonus => state.plates * Site.PRESTIGE.bonus;
        public double Multiplier => Site.MODELS[state.model].mult * (1 + KitBonus) * (1 + PlateBonus);
        public double Period => Site.CADENCE.start * Num.Pow(Site.CADENCE.ratio, state.cadence);
        public double UnitValue { get { double v = 0; for (int i = 0, n = Opened; i < n; i++) v += StationValue(i); return v * Multiplier; } }
        public double Rate => UnitValue * state.halls / Period;          // recettes ordinaires, sans combo ni frénésie
        public double ComboBoost => Math.Min(1, combo / Site.COMBO.full);
        public double LineSpeed => (1 + Site.COMBO.speed * ComboBoost) * (frenzy > 0 ? Site.FRENZY.speed : 1);
        public double LiveRate => Rate * LineSpeed * (frenzy > 0 ? Site.FRENZY.value : 1);
        public double Belt => Math.Max(Site.BELT_MIN, Site.SPACING / Period) * LineSpeed;
        public double PressValue => Math.Max(Site.PRESS.floor, Math.Floor(Rate * Site.PRESS.share)) * (frenzy > 0 ? Site.FRENZY.value : 1);
        public string Word => Site.WORDS[state.word % Site.WORDS.Length];
        public double WordReward => Math.Max(Site.WORD.floor, Math.Floor(Rate * Site.WORD.seconds * Word.Length / 6));

        double Earn(double amount) { amount = Math.Floor(amount); state.coins += amount; state.run += amount; state.total += amount; return amount; }

        // ---- boucle à pas fixe ----
        public void Step()
        {
            var st = state; const double dt = Site.STEP;
            st.active += dt;
            if (st.giftClock < Site.GIFT.seconds) st.giftClock += dt;
            idle += dt;
            if (idle > Site.COMBO.hold && combo > 0) combo = Math.Max(0, combo - Math.Max(12, combo * 0.9) * dt);
            if (frenzy > 0 && (frenzy -= dt) <= 0) { frenzy = 0; Emit("frenzyEnd"); }
            StepDrone(dt);

            // le collecteur glisse jusqu'à la nouvelle machine
            double goal = ExitTarget();
            if (exit < goal) exit = Math.Min(goal, exit + 9 * dt);

            double flow = dt * LineSpeed / Period;
            for (int h = 0; h < st.halls; h++)
            {
                halls[h] += flow;
                if (halls[h] >= 1) { halls[h] -= 1; Spawn(h); }
            }
            double move = Belt * dt; int open = Opened, kept = 0;
            for (int n = 0; n < items.Count; n++)
            {
                var it = items[n];
                it.prev = it.s; it.age += dt;
                if (it.age < Site.DROP_TIME) { items[kept++] = it; continue; }   // encore en l'air sous le moule
                if (!it.landed) { it.landed = true; Emit(new Ev { type = "part", station = 0, item = it }); }
                it.s += move;
                for (int i = 1; i < open; i++)
                {
                    double at = stationAt[i];
                    if (it.prev < at && it.s >= at && (it.parts & 1 << i) == 0) { it.parts |= 1 << i; Emit(new Ev { type = "part", station = i, item = it }); }
                }
                if (it.s >= exit) Sell(it); else items[kept++] = it;
            }
            items.RemoveRange(kept, items.Count - kept);
        }

        public void Spawn(int hall)
        {
            bool gold = state.stats.sold > 12 && rng.Next() < Site.GOLD.odds;
            double s = stationAt[0];
            var it = new Item { id = ++serial, hall = hall, s = s, prev = s, parts = 1, model = state.model, gold = gold };
            items.Add(it);
            Emit(new Ev { type = "spawn", item = it });
        }

        // Seules les pièces réellement posées sur ce clavier sont payées.
        public double ItemValue(Item it)
        {
            double v = 0;
            for (int i = 0; i < S.Length; i++) if ((it.parts & 1 << i) != 0) v += StationValue(i);
            return v * Site.MODELS[it.model].mult * (1 + KitBonus) * (1 + PlateBonus) * (frenzy > 0 ? Site.FRENZY.value : 1) * (it.gold ? Site.GOLD.sale : 1);
        }
        void Sell(Item it)
        {
            state.stats.sold++;
            Emit(new Ev { type = "sell", item = it, amount = Earn(Math.Max(1, ItemValue(it))) });
        }
        public bool CatchGold(int id)
        {
            int k = items.FindIndex(i => i.id == id && i.gold);
            if (k < 0) return false;
            var it = items[k];
            items.RemoveAt(k);
            state.stats.gold++;
            state.gems++;
            double amount = Earn(Math.Max(20, Rate * Site.GOLD.tap));
            Emit(new Ev { type = "gold", item = it, amount = amount });
            return true;
        }

        // ---- frappe ---- (letter vaut '\0' quand la touche n'est pas une lettre)
        public bool Press(char letter)
        {
            var st = state;
            idle = 0;
            combo++;
            st.stats.keys++;
            if (combo > st.stats.combo) st.stats.combo = Math.Floor(combo);
            double amount = Earn(PressValue);
            bool wasReady = st.charge >= 100;
            if (frenzy <= 0) st.charge = Math.Min(100, st.charge + Site.FRENZY.perKey);
            bool hit = false;
            if (letter != '\0' && letter == Word[st.typed])
            {
                hit = true; st.typed++;
                Emit(new Ev { type = "letter", index = st.typed });
                if (st.typed >= Word.Length) FinishWord();
            }
            if (!wasReady && st.charge >= 100) Emit("ready");
            Emit(new Ev { type = "press", amount = amount, hit = hit });
            return hit;
        }
        void FinishWord()
        {
            var st = state; string word = Word; double amount = Earn(WordReward);
            st.stats.words++;
            bool gem = st.stats.words % Site.WORD.gemEvery == 0;
            if (gem) st.gems++;
            if (frenzy <= 0) st.charge = Math.Min(100, st.charge + Site.FRENZY.perWord);
            // jamais deux fois le même mot d'affilée
            st.word = (st.word + 1 + (int)Math.Floor(rng.Next() * (Site.WORDS.Length - 1))) % Site.WORDS.Length;
            st.typed = 0;
            Emit(new Ev { type = "word", word = word, amount = amount, gem = gem });
        }
        public bool StartFrenzy()
        {
            if (state.charge < 100 || frenzy > 0) return false;
            state.charge = 0;
            frenzy = Site.FRENZY.seconds;
            state.stats.frenzies++;
            Emit("frenzy");
            return true;
        }

        // ---- drone du collectionneur ----
        void StepDrone(double dt)
        {
            if (droneLeft > 0) { if ((droneLeft -= dt) <= 0) { droneLeft = 0; Emit("droneGone"); } return; }
            if ((state.drone -= dt) <= 0)
            {
                state.drone = Site.DRONE.min + rng.Next() * (Site.DRONE.max - Site.DRONE.min);
                droneLeft = Site.DRONE.stay;
                Emit("drone");
            }
        }
        public bool OpenDrone()
        {
            if (droneLeft <= 0) return false;
            droneLeft = 0;
            state.stats.drones++;
            Emit(new Ev { type = "droneGift", amount = Earn(Math.Max(Site.DRONE.floor, Rate * Site.DRONE.seconds)) });
            return true;
        }

        // ---- achats ----
        public double LevelCost(int i, int level) => Math.Floor(S[i].@base * Num.Pow(Site.LEVEL_GROWTH, level - 1));
        string Purse(double cost) => unlimited || state.coins >= cost ? null : "Solde insuffisant";
        static Quote Offer(string kind, int index, int level, double cost, int count, string reason) => new Quote { kind = kind, index = index, level = level, cost = cost, count = count, reason = reason, available = reason == null };
        // count : 1, 10 ou 0 pour « autant que possible »
        public Quote Quote(string kind, int index = 0, int count = 1)
        {
            var st = state;
            if (kind == "station")
            {
                int level = st.stations[index];
                if (level == 0) return Offer(kind, index, 0, S[index].open, 1, index != Opened ? "Machine précédente requise" : Purse(S[index].open));
                double cost = 0; int n = 0, limit = count != 0 ? count : unlimited ? 25 : 1000;
                while (n < limit)
                {
                    double c = LevelCost(index, level + n);
                    if (count == 0 && n > 0 && !unlimited && cost + c > st.coins) break;
                    cost += c; n++;
                }
                return Offer(kind, index, level, cost, n, Purse(cost));
            }
            if (kind == "cadence")
            {
                if (st.cadence >= Site.CADENCE.max) return Offer(kind, index, st.cadence, -1, 0, "Niveau maximum");
                double cost = Math.Floor(Site.CADENCE.@base * Num.Pow(Site.CADENCE.growth, st.cadence));
                return Offer(kind, index, st.cadence, cost, 1, Purse(cost));
            }
            bool model = kind == "model"; int to = model ? st.model + 1 : st.halls, size = model ? Site.MODELS.Length : Site.HALLS.Length;
            if (to >= size) return Offer(kind, index, to, -1, 0, "Niveau maximum");
            double price = model ? Site.MODELS[to].cost : Site.HALLS[to];
            return Offer(kind, index, to, price, 1, Purse(price));
        }
        // Le devis est recalculé au clic : deux appuis ne paient qu'une fois.
        public bool Buy(Quote shown)
        {
            if (shown == null || !shown.available) return false;
            var now = Quote(shown.kind, shown.index, shown.count);
            if (!now.available || now.level != shown.level || now.cost != shown.cost) return false;
            var st = state;
            if (!unlimited) st.coins -= now.cost;
            int before = now.level; bool station = now.kind == "station";
            if (station) st.stations[now.index] += now.count;
            else if (now.kind == "cadence") st.cadence++;
            else if (now.kind == "model") st.model++;
            else st.halls++;
            bool milestone = station && before > 0 && Milestones(before + now.count) > Milestones(before);
            Emit(new Ev { type = "buy", kind = now.kind, index = now.index, opened = station && before == 0, milestone = milestone, count = now.count });
            return true;
        }

        // ---- coffrets ----
        public Crate OpenCrate()
        {
            var st = state;
            if (st.gems < Site.CRATE.cost) return null;
            st.gems -= Site.CRATE.cost;
            st.stats.crates++;
            double roll = rng.Next(); int r = 0;
            while (r < Site.RARITY.Length - 1 && roll >= Site.RARITY[r].odds) roll -= Site.RARITY[r++].odds;
            if (++st.pity >= Site.CRATE.pity && r < 3) r = 3;
            if (r >= 3) st.pity = 0;
            var pool = Site.KITS.Where(k => k.r == r).ToArray(); var kit = pool[(int)Math.Floor(rng.Next() * pool.Length)];
            st.kits.TryGetValue(kit.id, out int had);
            st.kits[kit.id] = had + 1;
            Emit(new Ev { type = "crate", kit = kit, isNew = had == 0 });
            return new Crate { kit = kit, isNew = had == 0 };
        }
        public bool Equip(string id) { if (!state.kits.TryGetValue(id, out int n) || n == 0) return false; state.kit = id; Emit("equip"); return true; }

        // ---- objectifs, cadeau, génération, retour ----
        public double Metric(string name)
        {
            var st = state;
            if (name.StartsWith("station:", StringComparison.Ordinal)) return st.stations[name[8] - '0'];
            switch (name)
            {
                case "kits": return st.kits.Count;
                case "keys": return st.stats.keys;
                case "words": return st.stats.words;
                case "sold": return st.stats.sold;
                case "gold": return st.stats.gold;
                case "crates": return st.stats.crates;
                case "combo": return st.stats.combo;
                case "frenzies": return st.stats.frenzies;
                case "drones": return st.stats.drones;
                case "model": return st.model;
                case "halls": return st.halls;
                case "generation": return st.generation;
                default: throw new ArgumentException("Mesure inconnue : " + name);
            }
        }
        public bool Claim(int k)
        {
            if (k < 0 || k >= Site.GOALS.Length) return false;
            var g = Site.GOALS[k];
            if (state.goals.Contains(k) || Metric(g.metric) < g.n) return false;
            state.goals.Add(k);
            state.gems += g.gems;
            Emit(new Ev { type = "goal", gems = g.gems });
            return true;
        }
        public int Claimable { get { int n = 0; for (int k = 0; k < Site.GOALS.Length; k++) if (!state.goals.Contains(k) && Metric(Site.GOALS[k].metric) >= Site.GOALS[k].n) n++; return n; } }

        public bool GiftReady(string day) => string.CompareOrdinal(state.giftDay, day) < 0 && state.giftClock >= Site.GIFT.seconds;
        public bool TakeGift(string day)
        {
            if (!GiftReady(day)) return false;
            state.giftDay = day; state.giftClock = 0; state.gems += Site.GIFT.gems;
            Emit(new Ev { type = "goal", gems = Site.GIFT.gems });
            return true;
        }

        public int PlatesReady => state.run < Site.PRESTIGE.need ? 0 : (int)Math.Floor(Math.Sqrt(state.run / Site.PRESTIGE.scale) * 4);
        public double PlateBonusNext => (state.plates + PlatesReady) * Site.PRESTIGE.bonus;
        // La jauge et le temps restant de frénésie passent dans la nouvelle usine.
        public bool Prestige()
        {
            int gain = PlatesReady;
            if (gain == 0) return false;
            State o = state, n = Fresh(rng.State);
            n.total = o.total; n.gems = o.gems; n.kits = o.kits; n.kit = o.kit; n.pity = o.pity; n.goals = o.goals; n.stats = o.stats; n.charge = o.charge; n.word = o.word; n.giftDay = o.giftDay; n.giftClock = o.giftClock; n.active = o.active;
            n.coins = 0; n.plates = o.plates + gain; n.generation = o.generation + 1; n.drone = o.drone;
            state = n;
            items.Clear(); combo = 0; droneLeft = 0; exit = ExitTarget();
            ResetHalls(true);
            Emit(new Ev { type = "prestige", gain = gain });
            return true;
        }

        // Crédit d'absence : versé une seule fois, l'horloge avance dans la même révision.
        public Return ReturnFrom(double now)
        {
            double seen = state.seen;
            state.seen = Math.Max(seen, now);
            if (seen == 0 || now <= seen) return null;
            double minutes = Math.Min((now - seen) / 60000, Site.AWAY.capMinutes);
            if (minutes < 1) return null;
            double b = Earn(Rate * 60 * minutes * Site.AWAY.share);
            if (b <= 0) return null;
            var triple = minutes >= Site.AWAY.offerMinutes ? new Triple { cost = (int)Num.Clamp(5 * Math.Ceiling(minutes / 12), 15, 50), extra = b * 2 } : null;
            away = triple;
            return new Return { minutes = minutes, @base = b, triple = triple };
        }
        public bool TakeTriple()
        {
            var t = away;
            if (t == null || state.gems < t.cost) return false;
            away = null;
            state.gems -= t.cost;
            Earn(t.extra);
            return true;
        }
    }
}
