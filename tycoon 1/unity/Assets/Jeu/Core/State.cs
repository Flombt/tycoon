// L'état enregistré de l'usine : les mêmes champs, sous les mêmes noms, que la sauvegarde du web.
using System;
using System.Collections.Generic;

namespace Usine
{
    public enum CarPhase { Work, Flow, Access, Stock, Sold, Out, Hand, Away, Gone, Seat, Lap, Grid }
    public enum ClientPhase { Queue, DeskWalk, Desk, SpotWalk, Wait, Home, Gone, Board }

    public sealed class Car
    {
        public long id, value, since, until, buyer;
        public int look, hue, parts, goal, slot, from;
        public CarPhase phase;
        public double d, a, pd, pa;            // pd, pa : pas précédent, pour lisser le dessin ; jamais enregistrés
        public long[] share;
    }

    public sealed class Client
    {
        public long id, since, until, car, stay;    // stay : patience, fixée à l'arrivée ; -1 quand la partie date d'avant
        public int look, desk = -1, spot = -1;
        public ClientPhase phase;
        public bool coach, sad;
        public double d, a, pd, pa;
        public P2? from;
    }

    public sealed class FacilityState
    {
        public string id;
        public int level, speed = 1, fare = 1;
        public long served, finishAt, boardAt, runFrom, runUntil;
        public bool draining;
        public long[] ready = new long[12], sales = new long[FactorySession.Buckets];
    }

    public sealed class FactoryState
    {
        public int schema = 1;
        public string site, name;
        public long tick, coins, earned, lastUtc, ticket, served, lost, parkingAt, nextClientAt, boostThrough;
        public int season, zones = 1, goal, parkingLevel = 1;
        public uint seed = 2463534242;
        public double rating = .5;
        public bool hintSeen;
        public long[] income = new long[FactorySession.Buckets];
        public Wallet wallet = new Wallet();
        public long coachArrival, coachEnd, nextPassenger, delivered;
        public FacilityState[] facilities;
        public List<Car> cars = new List<Car>();
        public List<Client> clients = new List<Client>();

        static readonly string[] CarNames = { "work", "flow", "access", "stock", "sold", "out", "hand", "away", "gone", "seat", "lap", "grid" };
        static readonly string[] ClientNames = { "queue", "desk-walk", "desk", "spot-walk", "wait", "home", "gone", "board" };

        static int Named(string[] names, string v)
        {
            int i = Array.IndexOf(names, v);
            return i >= 0 ? i : throw new FormatException("Étape inconnue · " + v);
        }

        public string Write()
        {
            var w = new JsonWriter().Open('{');
            w.Field("schema", schema).Field("site", site).Field("name", name).Field("tick", tick).Field("coins", coins).Field("earned", earned).Field("lastUtc", lastUtc).Field("ticket", ticket)
                .Field("served", served).Field("lost", lost).Field("season", season).Field("zones", zones).Field("goal", goal).Field("parkingLevel", parkingLevel).Field("parkingAt", parkingAt)
                .Field("nextClientAt", nextClientAt).Field("boostThrough", boostThrough).Field("seed", seed).Field("rating", rating).Field("hintSeen", hintSeen).Field("income", income);
            var u = wallet;
            w.Key("wallet").Open('{').Field("gems", u.gems).Field("activeToday", u.activeToday).Field("queue", u.queue).Field("day", u.day).Field("dailyClaim", u.dailyClaim).Field("primeAt", u.primeAt)
                .Field("coachAt", u.coachAt).Field("baseCash", u.baseCash).Field("absenceSeconds", u.absenceSeconds).Field("ticket", u.ticket).Field("clock", u.clock).Field("offerCash", u.offerCash)
                .Field("shownAt", u.shownAt).Field("typicalMinute", u.typicalMinute).Field("offer", u.offer).Field("quiet", u.quiet).Close('}');
            w.Field("coachArrival", coachArrival).Field("coachEnd", coachEnd).Field("nextPassenger", nextPassenger).Field("delivered", delivered);
            w.Key("facilities").Open('[');
            foreach (var f in facilities)
                w.Open('{').Field("id", f.id).Field("level", f.level).Field("speed", f.speed).Field("fare", f.fare).Field("served", f.served).Field("finishAt", f.finishAt).Field("draining", f.draining)
                    .Field("boardAt", f.boardAt).Field("runFrom", f.runFrom).Field("runUntil", f.runUntil).Field("ready", f.ready).Field("sales", f.sales).Close('}');
            w.Close(']').Key("cars").Open('[');
            foreach (var c in cars)
                w.Open('{').Field("id", c.id).Field("look", c.look).Field("hue", c.hue).Field("parts", c.parts).Field("value", c.value).Field("phase", CarNames[(int)c.phase]).Field("goal", c.goal).Field("slot", c.slot)
                    .Field("from", c.from).Field("d", c.d).Field("a", c.a).Field("since", c.since).Field("until", c.until).Field("buyer", c.buyer).Field("share", c.share).Close('}');
            w.Close(']').Key("clients").Open('[');
            foreach (var v in clients)
            {
                w.Open('{').Field("id", v.id).Field("look", v.look).Field("phase", ClientNames[(int)v.phase]).Field("coach", v.coach).Field("d", v.d).Field("a", v.a).Field("since", v.since).Field("until", v.until)
                    .Field("desk", v.desk).Field("spot", v.spot).Field("car", v.car).Field("sad", v.sad).Field("stay", v.stay);
                if (v.from is P2 p) w.Key("from").Open('[').Num(p.x).Num(p.z).Close(']').Close('}'); else w.Field("from", (string)null).Close('}');
            }
            return w.Close(']').Close('}').ToString();
        }

        public static FactoryState Read(string text)
        {
            var o = Json.Parse(text) as JsonObject ?? throw new FormatException("Partie absente");
            long[] Longs(JsonObject from, string key)
            {
                var l = from.List(key); var r = new long[l.Count];
                for (int i = 0; i < r.Length; i++) r[i] = l[i] is double d && d == Math.Floor(d) && Math.Abs(d) <= Wallet.Max ? (long)d : throw new FormatException("Entier attendu · " + key);
                return r;
            }
            var s = new FactoryState
            {
                schema = o.Int("schema"), site = o.Text("site"), name = o.Text("name"), tick = o.Whole("tick"), coins = o.Whole("coins"), earned = o.Whole("earned"), lastUtc = o.Whole("lastUtc"), ticket = o.Whole("ticket"),
                served = o.Whole("served"), lost = o.Whole("lost"), season = o.Int("season"), zones = o.Int("zones"), goal = o.Int("goal"), parkingLevel = o.Int("parkingLevel"), parkingAt = o.Whole("parkingAt"),
                nextClientAt = o.Whole("nextClientAt"), boostThrough = o.Whole("boostThrough"), seed = checked((uint)o.Whole("seed")), rating = o.Number("rating"), hintSeen = o.Bool("hintSeen"), income = Longs(o, "income"),
                coachArrival = o.Whole("coachArrival"), coachEnd = o.Whole("coachEnd"), nextPassenger = o.Whole("nextPassenger"), delivered = o.Whole("delivered")
            };
            // Un champ absent du portefeuille garde sa valeur de départ, comme sur le web.
            var w = o.Object("wallet"); var u = s.wallet;
            long W(string k, long v) => w.ContainsKey(k) ? w.Whole(k) : v;
            u.gems = W("gems", u.gems); u.activeToday = W("activeToday", 0); u.queue = W("queue", 0); u.day = W("day", 0); u.dailyClaim = W("dailyClaim", 0); u.primeAt = W("primeAt", u.primeAt); u.coachAt = W("coachAt", u.coachAt);
            u.baseCash = W("baseCash", 0); u.absenceSeconds = W("absenceSeconds", 0); u.ticket = W("ticket", 0); u.clock = W("clock", 0); u.offerCash = W("offerCash", 0); u.shownAt = W("shownAt", 0); u.typicalMinute = W("typicalMinute", 0);
            u.offer = w.ContainsKey("offer") ? w.Text("offer") : null; u.quiet = w.ContainsKey("quiet") && w.Bool("quiet");
            var fl = o.List("facilities"); s.facilities = new FacilityState[fl.Count];
            for (int i = 0; i < fl.Count; i++)
            {
                var f = fl[i] as JsonObject ?? throw new FormatException("Bâtiment attendu");
                s.facilities[i] = new FacilityState
                {
                    id = f.Text("id"), level = f.Int("level"), speed = f.Int("speed"), fare = f.Int("fare"), served = f.Whole("served"), finishAt = f.Whole("finishAt"), draining = f.Bool("draining"),
                    boardAt = f.Whole("boardAt"), runFrom = f.Whole("runFrom"), runUntil = f.Whole("runUntil"), ready = Longs(f, "ready"), sales = Longs(f, "sales")
                };
            }
            foreach (var x in o.List("cars"))
            {
                var c = x as JsonObject ?? throw new FormatException("Voiture attendue");
                s.cars.Add(new Car
                {
                    id = c.Whole("id"), look = c.Int("look"), hue = c.Int("hue"), parts = c.Int("parts"), value = c.Whole("value"), phase = (CarPhase)Named(CarNames, c.Text("phase")), goal = c.Int("goal"), slot = c.Int("slot"),
                    from = c.Int("from"), d = c.Number("d"), a = c.Number("a"), since = c.Whole("since"), until = c.Whole("until"), buyer = c.Whole("buyer"), share = Longs(c, "share")
                });
            }
            foreach (var x in o.List("clients"))
            {
                var v = x as JsonObject ?? throw new FormatException("Client attendu");
                P2? from = null;
                if (v.Need("from") is List<object> p) from = p.Count == 2 && p[0] is double px && p[1] is double pz ? new P2(px, pz) : throw new FormatException("Départ du client");
                s.clients.Add(new Client
                {
                    id = v.Whole("id"), look = v.Int("look"), phase = (ClientPhase)Named(ClientNames, v.Text("phase")), coach = v.Bool("coach"), d = v.Number("d"), a = v.Number("a"), since = v.Whole("since"), until = v.Whole("until"),
                    desk = v.Int("desk"), spot = v.Int("spot"), car = v.Whole("car"), sad = v.Bool("sad"), from = from, stay = v.ContainsKey("stay") ? v.Whole("stay") : -1
                });
            }
            return s;
        }
    }
}
