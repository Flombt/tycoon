// L'état d'une partie, écrit et relu dans l'ordre et l'écriture exacts de JSON.stringify :
// la version Unity et la version web se comparent octet par octet (Tests -- trace).
using System;
using System.Collections.Generic;
using System.Text;

namespace Orbitri
{
    // Un équipement ou une ligne. Speed et Fare restent à 0 quand l'équipement n'a pas ce réglage.
    public class Facility { public int Level, Speed, Fare; public long Finish; }
    public sealed class LineState : Facility
    {
        public List<Hop> Hop = new List<Hop>();
        public List<Job> Slots = new List<Job>();
        public long[] Sold = new long[State.BUCKETS], Lost = new long[State.BUCKETS];
    }
    public sealed class Hop { public long Id, At; public int V; }
    public sealed class Job { public long Id, From, Until; public int V; }
    public sealed class Item { public long Id, K, B; public int T, V, F, W; public double S, O; }
    public sealed class Good { public long Id, C, B; public int T; public double U, O; }
    public sealed class Bay { public int St, Left; public long Until, Next; public int Full = -1, Way = -1; public long Grab = -1; }
    public struct Cargo { public int T; public long At; }
    public sealed class Pad { public int St, N; public long Until, Cash, Last, Next; public List<Cargo> Load = new List<Cargo>(); }
    public sealed class WreckState { public int St, Left; public long Until, Next; }

    public sealed class State
    {
        public const int BUCKETS = 12;
        public int Schema = 1, Zones = 1, Season, Goal, Hint;
        public string Site;
        public uint Seed = 20250305;
        public long Tick, Id = 1, Coins, Earned, Utc, Sorted, Burnt, Hand, Clean, Boost, HandAt, FindAt;
        public double ScanFree;
        public long[] Finds;
        public Facility Dock = new Facility { Level = 1 }, Scanner = new Facility { Level = 1, Speed = 1 },
            Pad = new Facility { Level = 1, Fare = 1 }, Burner = new Facility { Level = 1 };
        public LineState[] Lines;
        public List<Item> Belt = new List<Item>();
        public List<Good> Out = new List<Good>();
        public List<Bay> Bays = new List<Bay>();
        public List<Pad> Pads = new List<Pad>();
        public WreckState Wreck;
        public long[] Income = new long[BUCKETS];
        public Wallet Wallet = new Wallet();

        public static State Fresh(Site site)
        {
            var s = new State { Site = site.Id, Coins = site.StartingCoins, FindAt = site.Find.First * Orbitri.Site.HZ, Finds = new long[site.Finds.Length] };
            s.Lines = new LineState[site.Lines.Length];
            for (int i = 0; i < s.Lines.Length; i++)
            {
                s.Lines[i] = new LineState { Level = i == 0 ? 1 : 0, Speed = 1, Fare = 1 };
                s.Lines[i].Slots.Add(null);
            }
            s.Bays.Add(new Bay { Until = site.Dock.First, Way = site.Dock.Travel });
            s.Pads.Add(new Pad());
            return s;
        }

        // ------------------------------------------------------------- écriture
        sealed class Pen
        {
            public readonly StringBuilder B = new StringBuilder(8192);
            bool first = true;
            void Comma() { if (first) first = false; else B.Append(','); }
            public Pen Open(char c) { Comma(); B.Append(c); first = true; return this; }
            public Pen Open(string key, char c) { Name(key); B.Append(c); first = true; return this; }
            public Pen Close(char c) { B.Append(c); first = false; return this; }
            void Name(string key) { Comma(); B.Append('"').Append(key).Append("\":"); }
            public Pen N(string key, double v) { Name(key); B.Append(Js.Text(v)); return this; }
            public Pen N(string key, bool v) { Name(key); B.Append(v ? "true" : "false"); return this; }
            public Pen N(string key, string v) { Name(key); B.Append(v == null ? "null" : Json.Quote(v)); return this; }
            public Pen Null() { Comma(); B.Append("null"); return this; }
            public Pen V(double v) { Comma(); B.Append(Js.Text(v)); return this; }
            public Pen List(string key, long[] v) { Open(key, '['); foreach (long n in v) V(n); return Close(']'); }
        }

        public string Text()
        {
            var p = new Pen();
            p.Open('{').N("schema", Schema).N("site", Site).N("seed", Seed).N("tick", Tick).N("id", Id).N("coins", Coins).N("earned", Earned)
                .N("zones", Zones).N("season", Season).N("goal", Goal).N("hint", Hint).N("utc", Utc).N("sorted", Sorted).N("burnt", Burnt)
                .N("hand", Hand).N("clean", Clean).N("boost", Boost).N("scanFree", ScanFree).N("handAt", HandAt).N("findAt", FindAt).List("finds", Finds);
            p.Open("fac", '{')
                .Open("dock", '{').N("level", Dock.Level).N("finish", Dock.Finish).Close('}')
                .Open("scanner", '{').N("level", Scanner.Level).N("speed", Scanner.Speed).N("finish", Scanner.Finish).Close('}')
                .Open("pad", '{').N("level", Pad.Level).N("fare", Pad.Fare).N("finish", Pad.Finish).Close('}')
                .Open("burner", '{').N("level", Burner.Level).N("finish", Burner.Finish).Close('}').Close('}');
            p.Open("lines", '[');
            foreach (var l in Lines)
            {
                p.Open('{').N("level", l.Level).N("speed", l.Speed).N("fare", l.Fare).N("finish", l.Finish).Open("hop", '[');
                foreach (var h in l.Hop) p.Open('{').N("id", h.Id).N("v", h.V).N("at", h.At).Close('}');
                p.Close(']').Open("slots", '[');
                foreach (var j in l.Slots)
                    if (j == null) p.Null(); else p.Open('{').N("id", j.Id).N("v", j.V).N("from", j.From).N("until", j.Until).Close('}');
                p.Close(']').List("sold", l.Sold).List("lost", l.Lost).Close('}');
            }
            p.Close(']').Open("belt", '[');
            foreach (var b in Belt)
                p.Open('{').N("id", b.Id).N("t", b.T).N("v", b.V).N("s", b.S).N("o", b.O).N("k", b.K).N("f", b.F).N("b", b.B).N("w", b.W).Close('}');
            p.Close(']').Open("out", '[');
            foreach (var o in Out) p.Open('{').N("id", o.Id).N("t", o.T).N("c", o.C).N("u", o.U).N("o", o.O).N("b", o.B).Close('}');
            p.Close(']').Open("bays", '[');
            foreach (var b in Bays)
            {
                p.Open('{').N("st", b.St).N("until", b.Until);
                if (b.Way >= 0) p.N("way", b.Way);
                p.N("left", b.Left).N("next", b.Next);
                if (b.Full >= 0) p.N("full", b.Full);
                if (b.Grab >= 0) p.N("grab", b.Grab);
                p.Close('}');
            }
            p.Close(']').Open("pads", '[');
            foreach (var q in Pads)
            {
                p.Open('{').N("st", q.St).N("until", q.Until).N("n", q.N).N("cash", q.Cash).N("last", q.Last).N("next", q.Next).Open("cargo", '[');
                foreach (var c in q.Load) p.Open('[').V(c.T).V(c.At).Close(']');
                p.Close(']').Close('}');
            }
            p.Close(']');
            if (Wreck == null) p.N("wreck", (string)null);
            else p.Open("wreck", '{').N("st", Wreck.St).N("until", Wreck.Until).N("left", Wreck.Left).N("next", Wreck.Next).Close('}');
            var w = Wallet;
            p.List("income", Income).Open("wallet", '{').N("gems", w.Gems).N("day", w.Day).N("claimed", w.Claimed).N("active", w.Active).N("clock", w.Clock)
                .N("wreckAt", w.WreckAt).N("offer", w.Offer).N("shownAt", w.ShownAt).N("quiet", w.Quiet).N("typical", w.Typical).N("base", w.Base)
                .N("away", w.Away).N("ticket", w.Ticket).Close('}').Close('}');
            return p.B.ToString();
        }

        // ------------------------------------------------------------- lecture
        static Exception Bad(string what) => new FormatException("Sauvegarde incompatible : " + what);
        sealed class Node
        {
            readonly Dictionary<string, object> map;
            public Node(object v, string what) { map = v as Dictionary<string, object> ?? throw Bad(what); }
            public bool Has(string k) => map.ContainsKey(k);
            public object Raw(string k) => map.TryGetValue(k, out object v) ? v : throw Bad(k);
            public double D(string k) => Raw(k) is double d && !double.IsNaN(d) && !double.IsInfinity(d) ? d : throw Bad(k);
            public long L(string k) => Whole(D(k), k);
            public int I(string k) { long v = L(k); return v >= int.MinValue && v <= int.MaxValue ? (int)v : throw Bad(k); }
            public bool B(string k) => Raw(k) is bool b ? b : throw Bad(k);
            public Node Sub(string k) => new Node(Raw(k), k);
            public List<object> List(string k) => Raw(k) as List<object> ?? throw Bad(k);
            public long[] Longs(string k)
            {
                var l = List(k);
                var r = new long[l.Count];
                for (int i = 0; i < r.Length; i++) r[i] = l[i] is double d ? Whole(d, k) : throw Bad(k);
                return r;
            }
        }
        static long Whole(double d, string k) => d == Math.Floor(d) && Math.Abs(d) <= Js.MaxSafe ? (long)d : throw Bad(k);

        public static State Parse(string text)
        {
            var n = new Node(Json.Parse(text), "contenu");
            if (n.I("schema") != 1) throw Bad("version");
            long seed = n.L("seed");
            if (seed < 1 || seed > uint.MaxValue) throw Bad("graine");
            var s = new State
            {
                Schema = 1, Site = n.Raw("site") as string, Seed = (uint)seed, Tick = n.L("tick"), Id = n.L("id"), Coins = n.L("coins"), Earned = n.L("earned"),
                Zones = n.I("zones"), Season = n.I("season"), Goal = n.I("goal"), Hint = n.I("hint"), Utc = n.L("utc"), Sorted = n.L("sorted"), Burnt = n.L("burnt"),
                Hand = n.L("hand"), Clean = n.L("clean"), Boost = n.L("boost"), ScanFree = n.D("scanFree"), HandAt = n.L("handAt"), FindAt = n.L("findAt"),
                Finds = n.Longs("finds"), Income = n.Longs("income"),
            };
            var fac = n.Sub("fac");
            Facility F(string k, bool speed, bool fare)
            {
                var f = fac.Sub(k);
                return new Facility { Level = f.I("level"), Finish = f.L("finish"), Speed = speed ? f.I("speed") : 0, Fare = fare ? f.I("fare") : 0 };
            }
            s.Dock = F("dock", false, false); s.Scanner = F("scanner", true, false); s.Pad = F("pad", false, true); s.Burner = F("burner", false, false);
            s.Lines = n.List("lines").ConvertAll(v =>
            {
                var l = new Node(v, "lignes");
                return new LineState
                {
                    Level = l.I("level"), Speed = l.I("speed"), Fare = l.I("fare"), Finish = l.L("finish"), Sold = l.Longs("sold"), Lost = l.Longs("lost"),
                    Hop = l.List("hop").ConvertAll(h => { var q = new Node(h, "trémie"); return new Hop { Id = q.L("id"), V = q.I("v"), At = q.L("at") }; }),
                    Slots = l.List("slots").ConvertAll(j =>
                    {
                        if (j == null) return null;
                        var q = new Node(j, "place");
                        return new Job { Id = q.L("id"), V = q.I("v"), From = q.L("from"), Until = q.L("until") };
                    }),
                };
            }).ToArray();
            s.Belt = n.List("belt").ConvertAll(v =>
            {
                var b = new Node(v, "tapis");
                return new Item { Id = b.L("id"), T = b.I("t"), V = b.I("v"), S = b.D("s"), O = b.D("o"), K = b.L("k"), F = b.I("f"), B = b.L("b"), W = b.I("w") };
            });
            s.Out = n.List("out").ConvertAll(v =>
            {
                var b = new Node(v, "sortie");
                return new Good { Id = b.L("id"), T = b.I("t"), C = b.L("c"), U = b.D("u"), O = b.D("o"), B = b.L("b") };
            });
            s.Bays = n.List("bays").ConvertAll(v =>
            {
                var b = new Node(v, "quais");
                return new Bay { St = b.I("st"), Until = b.L("until"), Left = b.I("left"), Next = b.L("next"), Full = b.Has("full") ? b.I("full") : -1, Way = b.Has("way") ? b.I("way") : -1, Grab = b.Has("grab") ? b.L("grab") : -1 };
            });
            s.Pads = n.List("pads").ConvertAll(v =>
            {
                var b = new Node(v, "capsules");
                return new Pad
                {
                    St = b.I("st"), Until = b.L("until"), N = b.I("n"), Cash = b.L("cash"), Last = b.L("last"), Next = b.L("next"),
                    Load = b.List("cargo").ConvertAll(c =>
                    {
                        if (!(c is List<object> q) || q.Count != 2 || !(q[0] is double t) || !(q[1] is double at)) throw Bad("cargaison");
                        return new Cargo { T = (int)Whole(t, "cargaison"), At = Whole(at, "cargaison") };
                    }),
                };
            });
            if (n.Raw("wreck") != null)
            {
                var b = n.Sub("wreck");
                s.Wreck = new WreckState { St = b.I("st"), Until = b.L("until"), Left = b.I("left"), Next = b.L("next") };
            }
            var w = n.Sub("wallet");
            s.Wallet = new Wallet
            {
                Gems = w.L("gems"), Day = w.L("day"), Claimed = w.L("claimed"), Active = w.L("active"), Clock = w.L("clock"), WreckAt = w.L("wreckAt"), Offer = w.B("offer"),
                ShownAt = w.L("shownAt"), Quiet = w.B("quiet"), Typical = w.L("typical"), Base = w.L("base"), Away = w.L("away"), Ticket = w.L("ticket"),
            };
            return s;
        }
    }
}
