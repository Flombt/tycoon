using System;
using System.Linq;

namespace Vallee
{
    public struct Preview { public int slots, queue; public double perMinute, fare; }
    // kind : level, speed, fare, parking ou zone. cost vaut -1 au maximum ; reason est vide si l'achat est possible.
    public sealed class Quote
    {
        public string kind, reason;
        public int index, level;
        public double cost;
        public bool Max => cost < 0;
        public bool Open => reason.Length == 0;
    }
    public sealed class BoostQuote { public double price; }

    // Prix, débits, devis et achats : js/core/economy.js.
    public sealed partial class Session
    {
        const long BOOST = 30 * 60 * HZ;
        const double BOOST_MIN = 150;
        public const string Short = "Solde insuffisant";
        BoostQuote offered;

        Level Spec(int i, int level) => site.facilities[i].levels[level - 1];
        public int Slots(int i) { int l = state.facilities[i].level; return l == 0 ? 0 : Spec(i, l).slots; }
        public int QueuePlaces(int i) { int l = state.facilities[i].level; return l == 0 ? 0 : Math.Min(Spec(i, l).queue, (int)Math.Floor(queues[i].length / PITCH)); }
        public bool Building(int i) => state.facilities[i].finishAt != 0;
        public double BuildProgress(int i)
        {
            var f = state.facilities[i];
            return f.finishAt == 0 ? 1 : Js.Clamp(1 - (f.finishAt - Tick) * STEP / Spec(i, f.level + 1).workSeconds, 0, .99);
        }
        public double ParkingProgress => state.parkingAt == 0 ? 1 : Js.Clamp(1 - (state.parkingAt - Tick) * STEP / site.parking.levels[state.parkingLevel].workSeconds, 0, .99);
        // Travaux finis mais bâtiment encore occupé : ce qu'on attend pour l'ouvrir, ou rien.
        public string Awaited(int i)
        {
            var f = state.facilities[i];
            return !f.draining ? "" : site.facilities[i].batch && f.runUntil > Tick ? "Fin du tour" : "Derniers clients";
        }
        // Une équipe plus nombreuse raccourcit un peu le service, et rapproche les départs (ou la repousse).
        public double Seconds(int i, int level, int speed) => Math.Max(.5, Spec(i, level).seconds * (1 - .07 * (speed - 1)));
        public double Headway(int i, int level, int speed) => Math.Max(.4, Spec(i, level).headway / (1 + .12 * (speed - 1)));
        public double Fare(int i, int level, int fare)
        {
            double standard = Js.Round(site.facilities[i].fare * (1 + .3 * (level - 1)));
            return Math.Max(standard + fare - 1, Js.Round(standard * (1 + .15 * (fare - 1))));
        }
        public double Income(double fare) => Math.Floor(fare * (100 + state.season * site.incomePercent) / 100);

        public Preview See(int i, int level, int speed, int fare)
        {
            if (level == 0) return default;
            var f = site.facilities[i];
            var spec = Spec(i, level);
            var set = Set(i, level);
            double use = set.walk / site.walkSpeed + Seconds(i, level, speed), rate;
            if (f.batch) rate = 60 * spec.slots / ((spec.slots - 1) * .5 + use + .5);
            else if (f.role == "field") rate = 60 * spec.slots / (use + Headway(i, level, speed));
            else rate = Math.Min(60 * spec.slots / use, Math.Min(60 * set.lanes / Headway(i, level, speed), 120));
            return new Preview
            {
                slots = spec.slots, queue = Math.Min(spec.queue, (int)Math.Floor(queues[i].length / PITCH)),
                perMinute = Math.Max(.1, Js.Round(rate * 10) / 10), fare = Income(Fare(i, level, fare))
            };
        }
        public Preview Now(int i) { var f = state.facilities[i]; return See(i, f.level, f.speed, f.fare); }
        public double PerMinute(int i)
        {
            var f = state.facilities[i];
            int key = f.level * 100 + f.speed;
            if (rates[i].key == key) return rates[i].value;
            double value = Now(i).perMinute;
            rates[i] = (key, value);
            return value;
        }

        double Window => Math.Max(1, Math.Min(Tick, (BUCKETS - 1) * BUCKET + Tick % BUCKET)) / (double)(60 * HZ);
        static double Sum(double[] a) { double t = 0; foreach (double v in a) t += v; return t; }
        public double IncomePerMinute => Sum(state.income) / Window;
        public double SalesPerMinute(int i) => Sum(state.facilities[i].sales) / Window;
        public int OpenCount => state.facilities.Count(f => f.level > 0);
        public double SeasonCost(double cost, int zone) => Math.Floor(cost * (100 + state.season * site.pricePercent * zone) / 100);
        string Purse(double cost) => !unlimited && state.coins < cost ? Short : "";

        public Quote Quote(string kind, int i)
        {
            var s = state;
            Quote Offer(int level, double cost, string reason) => new Quote { kind = kind, index = i, level = level, cost = cost, reason = reason };
            if (kind == "zone")
            {
                if (i >= site.zones.Length) return Offer(s.zones, -1, "Niveau maximum");
                if (i != s.zones) return Offer(s.zones, -1, i < s.zones ? "Ouvert" : "Terrain précédent requis");
                var z = site.zones[i];
                double price = SeasonCost(z.cost, i);
                return Offer(s.zones, price, OpenCount < z.needOpen ? "Ouvrir " + z.needOpen + " bâtiments (" + OpenCount + "/" + z.needOpen + ")" : Purse(price));
            }
            if (kind == "parking")
            {
                if (s.parkingLevel >= site.parking.levels.Length) return Offer(s.parkingLevel, -1, "Niveau maximum");
                double price = site.parking.levels[s.parkingLevel].cost;
                return Offer(s.parkingLevel, price, s.parkingAt != 0 ? "Travaux en cours" : Purse(price));
            }
            var f = s.facilities[i];
            var k = site.facilities[i];
            int at = kind == "level" ? f.level : kind == "speed" ? f.speed : f.fare;
            var steps = kind == "speed" ? k.speedCosts : k.fareCosts;
            if (kind == "level" ? at >= k.levels.Length : at > steps.Length) return Offer(at, -1, "Niveau maximum");
            double cost = SeasonCost(kind == "level" ? k.levels[at].cost : steps[at - 1], k.zone);
            return Offer(at, cost, k.zone >= s.zones ? "Terrain à acheter" : Building(i) ? "Travaux en cours" : f.level == 0 && kind != "level" ? "À construire" : Purse(cost));
        }
        // Le devis est refait au clic : deux appuis ne dépensent qu'une fois.
        public bool Buy(Quote shown)
        {
            if (shown == null || !shown.Open) return false;
            var s = state;
            var now = Quote(shown.kind, shown.index);
            if (!now.Open || now.level != shown.level || now.cost != shown.cost) return false;
            if (!unlimited) s.coins -= now.cost;
            var f = s.facilities[shown.kind == "zone" || shown.kind == "parking" ? 0 : shown.index];
            if (shown.kind == "level") f.finishAt = Tick + Ticks(Spec(shown.index, f.level + 1).workSeconds);
            else if (shown.kind == "speed") f.speed++;
            else if (shown.kind == "fare") f.fare++;
            else if (shown.kind == "zone") s.zones++;
            else s.parkingAt = Tick + Ticks(site.parking.levels[s.parkingLevel].workSeconds);
            if (shown.kind == "zone" || shown.kind == "level" && now.level == 0) Survey();
            Raise(new News { kind = "achat", index = shown.index, upgrade = shown.kind, coins = now.cost, level = now.level });
            return true;
        }

        // Trente minutes de recettes doublées. Le prix est figé à l'ouverture du panneau, et ne se paie qu'une fois.
        public long BoostLeft => Math.Max(0, Math.Min(BOOST, state.boostThrough - Tick));
        public BoostQuote QuoteBoost() => offered = new BoostQuote { price = unlimited ? 0 : Math.Max(BOOST_MIN, Math.Floor(state.coins * .35)) };
        public bool CanBoost(BoostQuote q) => q != null && q == offered && BoostLeft == 0 && (unlimited || state.coins >= q.price);
        public bool BuyBoost(BoostQuote q)
        {
            if (!CanBoost(q)) return false;
            offered = null;
            state.coins -= q.price;
            state.boostThrough = Tick + BOOST;
            return true;
        }
    }
}
