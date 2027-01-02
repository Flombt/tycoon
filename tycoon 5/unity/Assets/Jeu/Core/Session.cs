// L'usine avance ici, à 30 pas par seconde, affichée ou non. Équivalent de js/core/session.js :
// la simulation décide et l'image suit, un devis est revérifié au clic, l'argent est compté en entiers.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Orbitri
{
    // Ce que l'on inspecte ou améliore : un numéro de ligne (0 à 6) ou un équipement.
    public static class What
    {
        public const int None = -1, Dock = 100, Scanner = 101, Pad = 102, Burner = 103;
        public static readonly int[] Facilities = { Dock, Scanner, Pad, Burner };
        public static bool Line(int what) => what >= 0 && what < 100;
    }

    // Reason : null si l'achat est possible, sinon max, coins, need, zone, works ou closed.
    public sealed class Quote { public string Kind, Reason; public int What = Orbitri.What.None, Level; public long Cost; }
    public sealed class BoostQuote { public long Price; }
    public sealed class Event { public string Type, Kind; public int I, T, F = -1, Level, What = Orbitri.What.None; public long Cash; public bool First; }
    public sealed class Saved { public int Find = -1, T; public bool First; public long Cash; }

    public sealed class Session
    {
        const int HZ = Site.HZ, BUCKETS = State.BUCKETS, BUCKET = 10 * HZ;
        static long Ticks(double s) => (long)Math.Max(1, Js.Round(s * HZ));

        public readonly Site Site;
        public readonly Plan Plan;
        public readonly List<Event> Events = new List<Event>();
        public State State;
        public bool Unlimited, Showcase;
        BoostQuote quote2;
        int wkey;
        double[] wval;

        public Session(Site site, State saved = null)
        {
            Site = site; Plan = new Plan(site);
            State = saved ?? State.Fresh(site);
            Check();
        }

        // « Tout au maximum » : l'usine terminée, à regarder. Jamais enregistrée.
        public static Session Complete(Site site, int season = 0)
        {
            var s = State.Fresh(site);
            s.Zones = site.Zones.Length; s.Goal = site.Goals.Length; s.Hint = 9; s.Season = season; s.Clean = site.CleanTarget;
            for (int i = 0; i < s.Finds.Length; i++) s.Finds[i] = 1;
            s.Dock.Level = 10; s.Burner.Level = 5; s.Scanner.Level = 5; s.Scanner.Speed = 10; s.Pad.Level = 5; s.Pad.Fare = 10;
            foreach (var l in s.Lines) { l.Level = 5; l.Speed = l.Fare = 10; }
            s.Bays.Clear(); s.Pads.Clear();
            for (int i = 0; i < 4; i++) s.Bays.Add(new Bay { Until = 20 + 50 * i, Way = site.Dock.Travel });
            for (int i = 0; i < 3; i++) s.Pads.Add(new Pad());
            var game = new Session(site, s) { Unlimited = true, Showcase = true };
            for (int i = 110 * HZ; i > 0; i--) game.Step();
            game.Events.Clear();
            return game;
        }

        double Random()
        {
            uint x = State.Seed;
            x ^= x << 13; x ^= x >> 17; x ^= x << 5;
            State.Seed = x;
            return (x >> 8) / (double)0x1000000;
        }
        void Raise(Event e) { if (Events.Count < 400) Events.Add(e); }

        // ------------------------------------------------------------- un pas
        public void Step()
        {
            var s = State;
            s.Tick++;
            if (s.Tick % BUCKET == 0)
            {
                int b = B;
                s.Income[b] = 0;
                foreach (var l in s.Lines) l.Sold[b] = l.Lost[b] = 0;
            }
            Works(); Dock(); Wreck(); MoveBelt(); Machines(); MoveOut(); Launches();
            if (s.Tick % HZ == 0) Goals();
            if (s.Tick % (120 * HZ) == 0) s.Wallet.Sample(IncomePerMinute, Floor);
        }
        int B => (int)(State.Tick / BUCKET % BUCKETS);

        public Facility Of(int what)
        {
            switch (what)
            {
                case What.Dock: return State.Dock;
                case What.Scanner: return State.Scanner;
                case What.Pad: return State.Pad;
                case What.Burner: return State.Burner;
                default: return State.Lines[what];
            }
        }

        public void Works()
        {
            void End(Facility f, int what)
            {
                if (f.Finish == 0 || State.Tick < f.Finish) return;
                f.Finish = 0; f.Level++;
                Fit(); Raise(new Event { Type = "built", What = what, Level = f.Level });
            }
            foreach (int k in What.Facilities) End(Of(k), k);
            for (int i = 0; i < State.Lines.Length; i++) End(State.Lines[i], i);
        }

        // Les places suivent les niveaux ; ce qui est en cours continue sans être déplacé.
        void Fit()
        {
            var s = State;
            while (s.Bays.Count < Site.Dock.Bays[s.Dock.Level - 1]) s.Bays.Add(new Bay { Until = s.Tick + Site.Dock.Travel, Way = Site.Dock.Travel });
            while (s.Pads.Count < Site.Pad.Pads[s.Pad.Level - 1]) s.Pads.Add(new Pad());
            foreach (var l in s.Lines) while (l.Level > 0 && l.Slots.Count < Site.Slots[l.Level - 1]) l.Slots.Add(null);
        }

        // Les matières visibles : les lignes des modules ouverts, plus la première du module suivant,
        // que l'on voit partir en fumée et qui donne envie d'ouvrir.
        double[] Weights()
        {
            var s = State;
            int key = s.Zones * 100 + OpenCount;
            if (wkey == key) return wval;
            bool ahead = false;
            double total = 0;
            var w = new double[Site.Lines.Length];
            for (int i = 0; i < w.Length; i++)
            {
                var l = Site.Lines[i];
                double v = l.Share;
                if (l.Zone >= s.Zones) { v = ahead || l.Zone > s.Zones ? 0 : v * .5; ahead = true; }
                total += v; w[i] = v;
            }
            for (int i = 0; i < w.Length; i++) w[i] /= total;
            wkey = key;
            return wval = w;
        }
        int Pick(bool openOnly)
        {
            var w = Weights();
            for (int guard = 0; guard < 30; guard++)
            {
                double r = Random();
                for (int i = 0; i < w.Length; i++) if ((r -= w[i]) < 0) { if (openOnly && State.Lines[i].Level == 0) break; return i; }
            }
            return 0;
        }
        // un objet n'est posé que si le tapis est libre à cet endroit
        int Room(double at)
        {
            var B = State.Belt;
            double gap = Site.Belt.Gap - 1e-6;
            int i = 0;
            while (i < B.Count && B[i].S > at) i++;
            return i > 0 && B[i - 1].S - at < gap || i < B.Count && at - B[i].S < gap ? -1 : i;
        }
        bool Drop(double at, bool fromWreck = false)
        {
            var s = State;
            var B = s.Belt;
            int i = Room(at);
            if (i < 0) return false;
            int find = -1, t = 0;
            if (!fromWreck && s.Tick >= s.FindAt && (FindCount == 0 || Random() < Site.Find.Chance))
            {
                find = PickFind(); s.FindAt = s.Tick + Site.Find.Every * HZ;
            }
            else t = Pick(fromWreck);
            B.Insert(i, new Item { Id = s.Id++, T = t, V = (int)Math.Floor(Random() * 3), S = at, O = at, K = 0, F = find, B = s.Tick, W = fromWreck ? 1 : 0 });
            return true;
        }
        int PickFind()
        {
            double total = 0;
            var w = new double[Site.Finds.Length];
            for (int i = 0; i < w.Length; i++) { w[i] = State.Finds[i] > 0 ? Site.Finds[i].W * .25 : Site.Finds[i].W; total += w[i]; }
            double r = Random() * total;
            for (int i = 0; i < w.Length; i++) if ((r -= w[i]) < 0) return i;
            return 0;
        }

        // Chaque barge pose au pas du tapis. Si une barge d’aval attend depuis trop longtemps, celle-ci lui laisse sa place.
        bool Turn(int i)
        {
            var s = State;
            var C = Site.Belt;
            if ((s.Tick + Plan.Beat[i]) % C.Beat != 0) return false;
            for (int j = 0; j < i; j++) { var o = s.Bays[j]; if (o.St == 1 && o.Left > 0 && s.Tick - o.Next > C.Hold) return false; }
            return true;
        }
        void Dock()
        {
            var s = State;
            var D = Site.Dock;
            int load = D.Load[s.Dock.Level - 1];
            for (int i = 0; i < s.Bays.Count; i++)
            {
                var b = s.Bays[i];
                if (b.St == 0 && s.Tick >= b.Until) { b.St = 1; b.Left = b.Full = load; b.Next = s.Tick + 8; Raise(new Event { Type = "berth", I = i }); }
                else if (b.St == 1)
                {
                    if (b.Left > 0) { if (s.Tick >= b.Next && Turn(i) && Drop(Plan.Bay[i])) { b.Left--; b.Next = s.Tick + D.Drop; b.Grab = s.Tick; } }
                    else { b.St = 2; b.Until = s.Tick + D.Leave; }
                }
                else if (b.St == 2 && s.Tick >= b.Until) { int n = Gap(); b.St = 0; b.Until = s.Tick + n; b.Way = Math.Min(D.Travel, n); }
            }
        }
        // Les barges ne reviennent pas au métronome : l’écart est tiré au sort, et s’allonge quand le tapis est presque plein devant le Portique.
        public int Gap()
        {
            var s = State;
            var D = Site.Dock;
            double from = Plan.Bay[s.Bays.Count - 1], full = (Plan.Scan - from) / Site.Belt.Gap;
            int n = 0;
            foreach (var b in s.Belt) if (b.S >= from && b.S <= Plan.Scan) n++;
            return D.Gap[0] + (int)Math.Floor(Random() * (D.Gap[1] - D.Gap[0] + 1)) + (n >= full * .9 ? D.Crowd : 0);
        }

        // L'épave : arrivée, déchargement réel, départ. St 0 approche, 1 découpe, 2 départ.
        public bool CallWreck()
        {
            var s = State;
            if (s.Wreck != null || !s.Wallet.Offer) return false;
            s.Wallet.Dismiss();
            s.Wreck = new WreckState { Until = s.Tick + Site.Wreck.Travel, Left = Site.Wreck.Size };
            Raise(new Event { Type = "wreck" });
            return true;
        }
        void Wreck()
        {
            var s = State;
            var w = s.Wreck;
            if (w == null) return;
            if (w.St == 0 && s.Tick >= w.Until) w.St = 1;
            else if (w.St == 1)
            {
                if (w.Left > 0) { if (s.Tick >= w.Next && Drop(Plan.Wreck, true)) { w.Left--; w.Next = s.Tick + Site.Wreck.Drop; } }
                else { w.St = 2; w.Until = s.Tick + Site.Wreck.Travel; }
            }
            else if (w.St == 2 && s.Tick >= w.Until) s.Wreck = null;
        }

        void MoveBelt()
        {
            var s = State;
            var B = s.Belt;
            double v = Site.Belt.Speed / HZ, gap = Site.Belt.Gap, end = Plan.InEnd[s.Zones - 1], ahead = 1e9;
            for (int i = 0; i < B.Count; i++)
            {
                var it = B[i];
                it.O = it.S;
                double to = Math.Min(it.S + v, ahead - gap);
                if (to < it.S) to = it.S;
                if (it.K == 0 && to >= Plan.Scan)
                {
                    to = Plan.Scan;
                    if (s.Tick >= s.ScanFree) { it.K = s.Tick; s.ScanFree = Math.Max(s.ScanFree, s.Tick - 1) + 60 * HZ / ScanRate(); Raise(new Event { Type = "scan", T = it.T, F = it.F }); }
                }
                double from = it.S;
                it.S = ahead = to;
                if (it.K != 0 && it.F < 0)
                {
                    var L = s.Lines[it.T];
                    double at = Plan.Line[it.T].S;
                    if (L.Level > 0 && from < at && to >= at)
                    {
                        if (L.Hop.Count < Site.Hopper[L.Level - 1])
                        {
                            L.Hop.Add(new Hop { Id = it.Id, V = it.V, At = s.Tick + 14 });
                            B.RemoveAt(i--); Raise(new Event { Type = "grab", T = it.T });
                            continue;
                        }
                        L.Lost[this.B]++;
                    }
                }
                if (to >= end)
                {
                    B.RemoveAt(i--);
                    if (it.F < 0)
                    {
                        if (s.Lines[it.T].Level == 0) s.Lines[it.T].Lost[this.B]++;
                        s.Burnt++; Pay(BurnPay()); Raise(new Event { Type = "burn", T = it.T });
                    }
                    else Raise(new Event { Type = "missed" });
                }
            }
        }

        void Machines()
        {
            var s = State;
            double gap = Site.Belt.OutGap;
            for (int i = 0; i < s.Lines.Length; i++)
            {
                var L = s.Lines[i];
                if (L.Level == 0) continue;
                for (int k = 0; k < L.Slots.Count; k++)
                {
                    var p = L.Slots[k];
                    if (p != null && s.Tick >= p.Until)
                    {
                        // fini : attend une place libre sur le tapis de sortie avant de libérer la machine
                        double u = Plan.Line[i].U;
                        var R = s.Out;
                        int j = 0;
                        while (j < R.Count && R[j].U < u) j++;
                        if (j > 0 && u - R[j - 1].U < gap || j < R.Count && R[j].U - u < gap) continue;
                        R.Insert(j, new Good { Id = p.Id, T = i, C = Fare(i), U = u, O = u, B = s.Tick });
                        L.Slots[k] = null; L.Sold[B]++;
                        s.Sorted++; s.Clean++; Raise(new Event { Type = "made", T = i });
                    }
                    if (L.Slots[k] == null && L.Hop.Count > 0 && s.Tick >= L.Hop[0].At)
                    {
                        var it = L.Hop[0];
                        L.Hop.RemoveAt(0);
                        L.Slots[k] = new Job { Id = it.Id, V = it.V, From = s.Tick, Until = s.Tick + Ticks(Seconds(i)) };
                    }
                }
            }
        }

        void MoveOut()
        {
            var s = State;
            var R = s.Out;
            var T = Site.Pad;
            double v = Site.Belt.OutSpeed / HZ, last = Plan.Pad[s.Pads.Count - 1], ahead = -1e9;
            int cap = T.Cap[s.Pad.Level - 1];
            for (int i = 0; i < R.Count; i++)
            {
                var it = R[i];
                it.O = it.U;
                double from = it.U, to = Math.Min(from, Math.Max(Math.Max(from - v, ahead + Site.Belt.OutGap), last));
                bool loaded = false;
                for (int k = 0; k < s.Pads.Count; k++)
                {
                    double at = Plan.Pad[k];
                    var p = s.Pads[k];
                    // un objet arrêté juste avant un pas de tir libre y monte : la file ne laisse jamais une fusée vide devant elle
                    if ((to <= at ? from > at || to == last && at == last : to == from && to - at < Site.Belt.OutGap) && p.St == 0 && p.N < cap && s.Tick >= p.Next)
                    {
                        p.N++; p.Cash += it.C; p.Last = s.Tick; p.Next = s.Tick + T.Load; p.Load.Add(new Cargo { T = it.T, At = s.Tick });
                        loaded = true; break;
                    }
                }
                if (loaded) { R.RemoveAt(i--); continue; }
                it.U = ahead = to;
            }
        }

        // Départ à plein, ou après un moment sans nouveau chargement.
        void Launches()
        {
            var s = State;
            var T = Site.Pad;
            int cap = T.Cap[s.Pad.Level - 1];
            for (int i = 0; i < s.Pads.Count; i++)
            {
                var p = s.Pads[i];
                if (p.St == 0 && p.N > 0 && (p.N >= cap || s.Tick - p.Last >= T.Quiet) && s.Tick - p.Last >= T.Seal)
                {
                    long cash = Income(p.Cash);
                    p.St = 1; p.Until = s.Tick + T.Flight; p.N = 0; p.Cash = 0; p.Load.Clear();
                    Pay(cash); Raise(new Event { Type = "launch", I = i, Cash = cash });
                }
                else if (p.St == 1 && s.Tick >= p.Until) p.St = 0;
            }
        }

        void Pay(long n) { State.Coins += n; State.Earned += n; State.Income[B] += n; }

        // ------------------------------------------------------------- la main du joueur
        // Un objet scanné se rattrape du doigt : il vaut le gain de sa ligne, même si elle n'est pas installée.
        public Saved Salvage(long id)
        {
            var s = State;
            int i = s.Belt.FindIndex(b => b.Id == id);
            if (i < 0 || s.Belt[i].K == 0 || s.Tick < s.HandAt || Showcase) return null;
            var it = s.Belt[i];
            s.Belt.RemoveAt(i); s.HandAt = s.Tick + 7;
            if (it.F >= 0)
            {
                bool first = s.Finds[it.F] == 0;
                long prize = (long)Math.Max(20, Js.Round(Minute * .2));
                s.Finds[it.F]++; if (first) s.Wallet.Gems += 2;
                Pay(prize); Raise(new Event { Type = "find", F = it.F, First = first, Cash = prize });
                return new Saved { Find = it.F, First = first, Cash = prize };
            }
            long cash = Income(Fare(it.T));
            Pay(cash); s.Hand++; s.Sorted++; s.Clean++;
            Raise(new Event { Type = "hand", T = it.T, Cash = cash });
            return new Saved { T = it.T, Cash = cash };
        }

        // ------------------------------------------------------------- chiffres
        public double ScanRate() => ScanRate(State.Scanner.Level, State.Scanner.Speed);
        public double ScanRate(int level, int speed) => Site.Scanner.Rate * (1 + Site.Scanner.LevelGain * (level - 1)) * (1 + Site.Scanner.SpeedGain * (speed - 1));
        public double Seconds(int i) => Seconds(i, State.Lines[i].Speed);
        // neuf pas de Cadence, du plus sensible au plus fin : le premier achat se voit tout de suite
        public double Seconds(int i, int speed) => Site.Lines[i].Sec / (1 + Site.SpeedGain * Site.Steps * Math.Pow((speed - 1) / (double)Site.Steps, Site.SpeedCurve));
        public double LineRate(int i) => LineRate(i, Math.Max(1, State.Lines[i].Level), State.Lines[i].Speed);
        public double LineRate(int i, int level, int speed) => 60 * Site.Slots[level - 1] / Seconds(i, speed);
        public long Fare(int i) => Fare(i, Math.Max(1, State.Lines[i].Level), State.Lines[i].Fare);
        public long Fare(int i, int level, int fare)
        {
            double pay = Js.Round(Site.Lines[i].Base * (1 + Site.LevelGain * (level - 1)));
            return (long)Math.Max(pay + fare - 1, Js.Round(pay * (1 + Site.FareGain * (fare - 1))));
        }
        public double DockRate() => DockRate(State.Dock.Level);
        public double DockRate(int level)
        {
            // entre deux chargements : départ, retour, accostage, puis le premier pas de tapis libre
            var D = Site.Dock;
            int n = D.Load[level - 1], beat = Site.Belt.Beat, wait = (int)Math.Ceiling((D.Leave + (D.Gap[0] + D.Gap[1]) / 2.0 + 9) / beat) * beat;
            return D.Bays[level - 1] * n * 60 * HZ / (double)((n - 1) * D.Drop + wait);
        }
        public double PadRate() => PadRate(State.Pad.Level);
        public double PadRate(int level)
        {
            var P = Site.Pad;
            int n = P.Cap[level - 1];
            return P.Pads[level - 1] * n * 60 * HZ / (double)((n - 1) * P.Load + P.Seal + P.Flight + 1);
        }
        // secondes de travaux restantes, 0 quand rien n'est en cours
        public int WorksLeft(int what) { var f = Of(what); return f.Finish > 0 ? (int)Math.Max(1, Math.Ceiling((f.Finish - State.Tick) / (double)HZ)) : 0; }
        public int FindCount { get { int n = 0; foreach (long f in State.Finds) if (f > 0) n++; return n; } }
        // contrats de l'Envol, saison, trouvailles et gains ×2
        public long Income(long n)
        {
            var s = State;
            double pct = (100 + s.Season * Site.Season.Income) * (1 + Site.Pad.FareGain * (s.Pad.Fare - 1)) * (1 + Site.Find.Bonus / 100 * FindCount);
            return (long)Math.Max(1, Js.Round(n * pct / 100)) * (s.Boost > s.Tick ? 2 : 1);
        }
        public long BurnPay() => BurnPay(State.Burner.Level);
        public long BurnPay(int level) => (long)Js.Round(Site.Burner.Pay[level - 1] * (1 + State.Season * Site.Season.Income / 100.0));

        double Window => Math.Max(20 * HZ, Math.Min(State.Tick, (BUCKETS - 1) * BUCKET + State.Tick % BUCKET)) / (double)(60 * HZ);
        public double Per(long[] list) { long n = 0; foreach (long v in list) n += v; return n / Window; }
        public long IncomePerMinute => (long)Js.Round(Per(State.Income));
        public long Floor => 25;
        public long Minute => State.Wallet.Minute(IncomePerMinute, Floor);
        public int OpenCount { get { int n = 0; foreach (var l in State.Lines) if (l.Level > 0) n++; return n; } }
        public double Clean => Math.Min(1, State.Clean / (double)Site.CleanTarget);

        // ------------------------------------------------------------- achats
        public long ModuleCost(int zone) => (long)Round(Price(Site.Zones[zone].Cost));
        double Price(double cost) => Js.Round(cost * (1 + State.Season * Site.Season.Price / 100.0));
        static double Along(double[] c, double t) => c[0] * Math.Pow(c[1] / c[0], t);
        static double Round(double n)
        {
            double d = n < 100 ? 5 : n < 1000 ? 10 : n < 1e4 ? 100 : Math.Pow(10, Math.Floor(Math.Log10(n)) - 1);
            return Js.Round(n / d) * d;
        }

        // kind : level | speed | fare | zone
        public Quote Quote(string kind, int what = What.None)
        {
            var s = State;
            var T = Site;
            Quote Max(int level) => new Quote { Kind = kind, What = what, Level = level, Cost = -1, Reason = "max" };
            Quote Offer(int level, double price, string block)
            {
                long cost = (long)Round(Price(price));
                return new Quote { Kind = kind, What = what, Level = level, Cost = cost, Reason = block ?? (!Unlimited && s.Coins < cost ? "coins" : null) };
            }
            if (kind == "zone")
            {
                if (s.Zones >= T.Zones.Length) return Max(s.Zones);
                var z = T.Zones[s.Zones];
                return Offer(s.Zones, z.Cost, OpenCount < z.Need ? "need" : null);
            }
            bool line = What.Line(what);
            var f = Of(what);
            if (kind == "level")
            {
                if (f.Level >= (what == What.Dock ? 10 : 5)) return Max(f.Level);
                double cost;
                if (!line) cost = (what == What.Dock ? T.Dock.Cost : what == What.Scanner ? T.Scanner.Cost : what == What.Pad ? T.Pad.Cost : T.Burner.Cost)[f.Level - 1];
                else if (f.Level == 0) cost = T.Lines[what].Open;
                else cost = Along(T.Lines[what].Cost, (f.Level - 1) / 3.0) * (T.LevelCost[0] + (T.LevelCost[1] - T.LevelCost[0]) * (f.Level - 1) / 3);
                return Offer(f.Level, cost, line && T.Lines[what].Zone >= s.Zones ? "zone" : f.Finish > 0 ? "works" : null);
            }
            int n = kind == "speed" ? f.Speed : f.Fare;
            if (n > T.Steps) return Max(n);
            var spec = line ? T.Lines[what].Cost : kind == "speed" ? T.Scanner.Speed : T.Pad.Fare;
            return Offer(n, Along(spec, (n - 1) / (double)(T.Steps - 1)) * (line && kind == "fare" ? 1.1 : 1), f.Level > 0 ? null : "closed");
        }

        // Le devis est recalculé au clic : deux appuis ne peuvent payer qu'une fois.
        public bool Buy(Quote shown)
        {
            if (shown == null || shown.Reason != null || Showcase) return false;
            var now = Quote(shown.Kind, shown.What);
            var s = State;
            if (now.Reason != null || now.Level != shown.Level || now.Cost != shown.Cost) return false;
            if (!Unlimited) s.Coins -= now.Cost;
            if (now.Kind == "zone") { s.Zones++; Raise(new Event { Type = "zone", I = s.Zones - 1 }); }
            else
            {
                var f = Of(now.What);
                if (now.Kind == "speed") f.Speed++;
                else if (now.Kind == "fare") f.Fare++;
                else if (What.Line(now.What) && f.Level == 0) { f.Level = 1; Fit(); Raise(new Event { Type = "built", What = now.What, Level = 1 }); }
                else f.Finish = s.Tick + Ticks(Site.LevelWork[Math.Min(3, f.Level - 1)]);
            }
            Raise(new Event { Type = "bought", Kind = now.Kind, What = now.What, Cash = now.Cost });
            return true;
        }
        public List<Quote> Best
        {
            get
            {
                var all = new List<Quote> { Quote("zone") };
                for (int i = 0; i < State.Lines.Length; i++) { all.Add(Quote("level", i)); all.Add(Quote("speed", i)); all.Add(Quote("fare", i)); }
                foreach (int k in What.Facilities) all.Add(Quote("level", k));
                all.Add(Quote("speed", What.Scanner)); all.Add(Quote("fare", What.Pad));
                all.RemoveAll(q => q.Reason != null);
                return all;
            }
        }

        // Trente minutes de recettes doublées ; seul le devis affiché peut être payé.
        public BoostQuote QuoteBoost() => quote2 = new BoostQuote { Price = Unlimited ? 0 : (long)Math.Max(150, Math.Floor(State.Coins * .35)) };
        public double BoostLeft => Math.Max(0, Math.Min(1800 * HZ, State.Boost - State.Tick)) / (double)HZ;
        public bool CanBoost(BoostQuote q) => q != null && q == quote2 && BoostLeft == 0 && (Unlimited || State.Coins >= q.Price);
        public bool BuyBoost(BoostQuote q)
        {
            if (!CanBoost(q)) return false;
            quote2 = null; State.Coins -= q.Price; State.Boost = State.Tick + 1800 * HZ;
            return true;
        }
        public bool Exchange(int k, long rate)
        {
            var w = State.Wallet;
            if (k < 0 || k >= Wallet.Exchanges.Length || rate <= 0 || w.Gems < Wallet.Exchanges[k].Gems) return false;
            w.Gems -= Wallet.Exchanges[k].Gems; State.Coins += Wallet.Exchanges[k].Minutes * rate;
            return true;
        }

        // ------------------------------------------------------------- objectifs, absence, nouvelle orbite
        public long Progress(GoalSpec goal)
        {
            var s = State;
            switch (goal.Kind)
            {
                case "hand": return s.Hand;
                case "sorted": return s.Sorted;
                case "zone": return s.Zones;
                case "open": return s.Lines[goal.Target].Level > 0 ? 1 : 0;
                case "level": return s.Lines[goal.Target].Level;
                case "dock": return s.Dock.Level;
                case "finds": return FindCount;
                case "clean": return (long)Math.Floor(Clean * 100);
            }
            return 0;
        }
        void Goals()
        {
            var s = State;
            if (s.Goal >= Site.Goals.Length) return;
            var goal = Site.Goals[s.Goal];
            if (Progress(goal) < goal.Count) return;
            s.Goal++; s.Coins += goal.Reward;
            Raise(new Event { Type = "goal", I = s.Goal - 1, Cash = goal.Reward });
        }

        // Une fraction bornée du revenu observé, créditée une seule fois.
        public long Absence(long utc)
        {
            var s = State;
            long credit = 0;
            if (s.Utc > 0 && utc > s.Utc && s.Tick >= 60 * HZ)
            {
                long seconds = Math.Min(Site.OfflineLimit, utc - s.Utc);
                double plain = IncomePerMinute / (s.Boost > s.Tick ? 2.0 : 1);
                credit = (long)Math.Floor(plain / 60 * seconds * Site.OfflineRate);
                s.Coins += credit; s.Wallet.Remember(credit, seconds);
            }
            s.Utc = Math.Max(s.Utc, utc);
            return credit;
        }
        public bool Collect(long ticket, int times)
        {
            var w = State.Wallet;
            long cost = times == 3 ? w.Triple : 0;
            if (ticket != w.Ticket || w.Base == 0 || times != 1 && times != 3 || w.Gems < cost) return false;
            w.Gems -= cost; State.Coins += w.Base * (times - 1); w.Base = w.Away = 0;
            return true;
        }

        public bool CanLeave => State.Zones >= Site.Zones.Length && State.Lines.All(l => l.Level >= Site.Season.Level);
        public bool Leave()
        {
            if (Showcase || !CanLeave) return false;
            var old = State;
            var s = State.Fresh(Site); long left = Math.Max(0, old.Boost - old.Tick);
            s.Season = old.Season + 1; s.Seed = old.Seed; s.Finds = old.Finds; s.Wallet = old.Wallet; s.Goal = old.Goal; s.Hand = old.Hand; s.Hint = 9; s.Utc = old.Utc;
            s.Wallet.Base = s.Wallet.Away = s.Wallet.Typical = 0; s.Wallet.Dismiss();
            State = s; wkey = 0; Events.Clear();
            s.Boost = left;     // les gains ×2 en cours suivent
            Raise(new Event { Type = "season", I = s.Season });
            return true;
        }

        // ------------------------------------------------------------- reprise
        void Check()
        {
            var s = State;
            var T = Site;
            void Need(bool ok, string what) { if (!ok) throw new FormatException("Sauvegarde incompatible : " + what); }
            bool Int(long v, long a, long b) => v >= a && v <= b;
            Need(s.Schema == 1 && s.Site == T.Id, "version");
            foreach (long v in new[] { s.Tick, s.Coins, s.Earned, s.Sorted, s.Burnt, s.Hand, s.Clean, s.Boost, s.Season, s.Utc, s.Hint, s.HandAt, s.FindAt }) Need(Int(v, 0, Js.MaxSafe), "compteurs");
            Need(s.Seed >= 1 && Int(s.Id, 1, Js.MaxSafe) && Int(s.Zones, 1, T.Zones.Length) && Int(s.Goal, 0, T.Goals.Length), "compteurs");
            Need(s.ScanFree >= 0 && s.Finds.Length == T.Finds.Length && s.Income.Length == BUCKETS && s.Wallet.Valid(), "portefeuille");
            Need(Int(s.Dock.Level, 1, 10) && Int(s.Scanner.Level, 1, 5) && Int(s.Scanner.Speed, 1, 10) && Int(s.Pad.Level, 1, 5)
                && Int(s.Pad.Fare, 1, 10) && Int(s.Burner.Level, 1, 5), "équipements");
            Need(s.Lines.Length == T.Lines.Length, "lignes");
            for (int i = 0; i < s.Lines.Length; i++)
            {
                var l = s.Lines[i];
                Need(Int(l.Level, 0, 5) && Int(l.Speed, 1, 10) && Int(l.Fare, 1, 10) && l.Sold.Length == BUCKETS && l.Lost.Length == BUCKETS, "ligne " + i);
                Need(l.Level == 0 || T.Lines[i].Zone < s.Zones, "module de la ligne " + i);
                Need(l.Slots.Count <= T.Slots[Math.Max(0, l.Level - 1)] && l.Hop.Count <= T.Hopper[Math.Max(0, l.Level - 1)], "places de la ligne " + i);
            }
            Need(s.Bays.Count <= T.Dock.Bays[s.Dock.Level - 1] && s.Pads.Count <= T.Pad.Pads[s.Pad.Level - 1], "quais");
            for (int i = 1; i < s.Belt.Count; i++) Need(s.Belt[i].S < s.Belt[i - 1].S, "ordre du tapis");
            for (int i = 1; i < s.Out.Count; i++) Need(s.Out[i].U > s.Out[i - 1].U, "ordre de la sortie");
            Need(s.Belt.All(b => Int(b.T, 0, 6) && Int(b.V, 0, 2) && Int(b.F, -1, T.Finds.Length - 1)) && s.Out.All(o => Int(o.T, 0, 6) && o.C >= 0), "objets");
            Need(s.Pads.All(p => p.Cash >= 0 && p.N == p.Load.Count && p.Load.All(c => Int(c.T, 0, 6))), "capsules");
            Fit();
        }
    }
}
