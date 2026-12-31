// Port de js/core/economy.js : devis, achats, aperçus. Le devis est recalculé à l'appui, deux touches ne paient qu'une fois.
using System;

namespace Trone
{
    public enum Kind { Level, Speed, Fare, Zone, Parking }

    public sealed class Quote
    {
        public Kind kind; public int index, level; public double cost; public string reason;
        public bool Max => cost < 0;
        public bool Available => reason == null;
        public bool Poor => reason == Session.POOR;
    }
    public struct Apercu { public int slots, queue, fare; public double perMinute; }
    public sealed class BoostOffer { public double price; }

    public sealed partial class Session
    {
        public const string POOR = "Solde insuffisant";
        public const int BOOST = 30 * 60 * HZ;
        BoostOffer boostOffer;

        public Level LevelSpec(int i, int level) => site.facilities[i].levels[level - 1];
        public int Slots(int i) { int l = state.facilities[i].level; return l > 0 ? LevelSpec(i, l).slots : 0; }
        public int QueuePlaces(int i) { int l = state.facilities[i].level; return l > 0 ? LevelSpec(i, l).queue : 0; }
        public int Active(int i)
        {
            int n = 0;
            if (i == gate) { foreach (var c in state.carriers) if (c.until > Tick) n++; } else foreach (var it in slotsOf[i]) if (it != null) n++;
            return n;
        }
        public int Waiting(int i) => i == gate ? stock.Count : lines[i].Count;
        public double Seconds(int i, int level, int speed) => Math.Max(0.5, LevelSpec(i, level).seconds * (1 - 0.07 * (speed - 1)));
        public bool Building(int i) => state.facilities[i].finishAt > 0;
        public double BuildProgress(int i) { var f = state.facilities[i]; return f.finishAt != 0 ? Js.Clamp(1 - (double)(f.finishAt - Tick) / Ticks(LevelSpec(i, f.level + 1).workSeconds), 0, 1) : 1; }
        public double ParkingProgress() { var s = state; return s.parkingAt != 0 ? Js.Clamp(1 - (double)(s.parkingAt - s.tick) / Ticks(site.parking.levels[s.parking].workSeconds), 0, 1) : 1; }
        public Bay Dock(int level = 0) => site.parking.levels[(level != 0 ? level : state.parking) - 1];
        // Chaque cran vaut au moins une pièce de plus, même sur un petit tarif.
        public int Fare(int i, int level, int fare)
        {
            double b = Js.Round(site.facilities[i].fare * (1 + 0.3 * (level - 1)));
            return (int)Math.Max(b + fare - 1, Js.Round(b * (1 + 0.15 * (fare - 1))));
        }
        public double Income(double n) => Math.Floor(n * (100 + state.season * site.season.incomePercent) / 100);
        public Apercu Preview(int i, int level, int speed, int fare)
        {
            if (level == 0) return default;
            var f = site.facilities[i]; var l = LevelSpec(i, level); double sec = Seconds(i, level, speed);
            double rate = f.batch ? 60 * l.slots / (sec + l.slots * 0.47 + 0.9) : 60 * l.slots / (sec + (f.role == "work" ? 0.75 : 0.05));
            return new Apercu { slots = l.slots, queue = l.queue, perMinute = Js.Round(rate * 10) / 10, fare = Fare(i, level, fare) };
        }
        public Apercu Now(int i) { var f = state.facilities[i]; return Preview(i, f.level, f.speed, f.fare); }
        // Ce que le quai peut absorber : cadence des commandes ou rotation des portes, la plus lente des deux.
        public double Demand(int level = 0)
        {
            var d = Dock(level); var g = Now(gate); int n = Math.Min(d.bays, g.slots);
            double turn = 12 + d.load * 60 / (g.perMinute / Math.Max(1, n));
            return Js.Round(Math.Min(Math.Min(60 * d.load / d.gap * (0.8 + 0.4 * state.rating), 60 * d.bays * d.load / turn), g.perMinute) * 10) / 10;
        }
        public double Window => Math.Max(1, Math.Min(Tick, (BUCKETS - 1) * BUCKET + Tick % BUCKET)) / (60.0 * HZ);
        public double IncomePerMinute => Js.Sum(state.income) / Window;
        public double SalesPerMinute(int i) => Js.Sum(state.facilities[i].sales) / Window;
        public double MissRate(int i) { var f = state.facilities[i]; double m = Js.Sum(f.miss); return m != 0 ? m / (m + Js.Sum(f.sales)) : 0; }
        public int OpenCount { get { int n = 0; foreach (var f in state.facilities) if (f.level > 0) n++; return n; } }
        public double Stars => 1 + state.rating * 4;
        public double SeasonCost(double cost, int zone) => Math.Floor(cost * (100 + state.season * site.season.pricePercent * zone) / 100);

        public Quote QuoteOf(Kind kind, int i = 0)
        {
            var s = state;
            string Purse(double cost) => !unlimited && s.coins < cost ? POOR : null;
            Quote Offer(int level, double cost, string reason) => new Quote { kind = kind, index = i, level = level, cost = cost, reason = reason };
            if (kind == Kind.Zone)
            {
                if (i != s.zones || i >= site.zones.Length) return Offer(s.zones, -1, i < s.zones ? "Ouvert" : "Hall précédent requis");
                var z = site.zones[i]; double prix = SeasonCost(z.cost, i); int n = OpenCount;
                return Offer(s.zones, prix, n < z.needOpen ? $"Ouvrir {z.needOpen} ateliers ({n}/{z.needOpen})" : Purse(prix));
            }
            if (kind == Kind.Parking)
            {
                if (s.parking >= site.parking.levels.Length) return Offer(s.parking, -1, "Niveau maximum");
                double prix = site.parking.levels[s.parking].cost;
                return Offer(s.parking, prix, s.parkingAt != 0 ? "Travaux en cours" : Purse(prix));
            }
            var f = s.facilities[i]; var spec = site.facilities[i]; int l = kind == Kind.Level ? f.level : kind == Kind.Speed ? f.speed : f.fare, steps = kind == Kind.Level ? spec.levels.Length : 5;
            if (l >= steps) return Offer(l, -1, "Niveau maximum");
            double cost = SeasonCost(kind == Kind.Level ? spec.levels[l].cost : (kind == Kind.Speed ? spec.speedCosts : spec.fareCosts)[l - 1], spec.zone);
            return Offer(l, cost, spec.zone >= s.zones ? "Hall à construire" : f.finishAt != 0 ? "Travaux en cours" : f.level == 0 && kind != Kind.Level ? "À construire" : Purse(cost));
        }
        public bool Buy(Quote shown)
        {
            if (shown == null || !shown.Available) return false;
            var now = QuoteOf(shown.kind, shown.index); var s = state;
            if (!now.Available || now.level != shown.level || now.cost != shown.cost) return false;
            if (!unlimited) s.coins -= now.cost;
            var f = s.facilities[shown.index];
            if (shown.kind == Kind.Level) f.finishAt = s.tick + Ticks(LevelSpec(shown.index, f.level + 1).workSeconds);
            else if (shown.kind == Kind.Zone) s.zones++;
            else if (shown.kind == Kind.Parking) s.parkingAt = s.tick + Ticks(site.parking.levels[s.parking].workSeconds);
            else if (shown.kind == Kind.Speed) f.speed++; else f.fare++;
            Raise("purchased", new Signal { quote = now });
            return true;
        }

        // Trente minutes jouées de recettes doublées. Le prix est figé à l'ouverture de la fiche.
        public int BoostLeft => (int)Js.Clamp(state.boostThrough - Tick, 0, BOOST);
        public BoostOffer QuoteBoost() => boostOffer = new BoostOffer { price = unlimited ? 0 : Math.Max(150, Math.Floor(Coins * 0.35)) };
        public bool CanBoost(BoostOffer q) => q != null && q == boostOffer && BoostLeft == 0 && (unlimited || Coins >= q.price);
        public bool BuyBoost(BoostOffer q)
        {
            if (!CanBoost(q)) return false;
            boostOffer = null;
            state.coins -= q.price; state.boostThrough = Tick + BOOST;
            return true;
        }
        public double MinuteFloor => 20;
        public double StandardMinute => Wallet.QuoteMinute(state.wallet, Js.Round(IncomePerMinute), MinuteFloor);
        public bool GroupFree => state.wallet.queue == 0 && !state.vans.Exists(v => v.kind == 1);
    }
}
