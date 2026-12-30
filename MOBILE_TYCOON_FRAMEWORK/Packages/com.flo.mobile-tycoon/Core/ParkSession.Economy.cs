using System;

namespace MobileTycoon.Park
{
    public sealed partial class ParkSession
    {
        public readonly struct Figures
        {
            public readonly int Slots, Queue, Fare;
            public readonly float PerMinute;       // one decimal, as shown to the player
            public Figures(int slots, int queue, float perMinute, int fare) { Slots = slots; Queue = queue; PerMinute = perMinute; Fare = fare; }
        }

        LevelSpec Spec(int i, int level) => Site.facilities[i].levels[level - 1];
        public int Slots(int i) => state.facilities[i].level == 0 ? 0 : Spec(i, state.facilities[i].level).slots;
        public int QueuePlaces(int i) => state.facilities[i].level == 0 ? 0 :
            Math.Min(Spec(i, state.facilities[i].level).queue, (int)(queues[i].Length / Pitch));
        public int Waiting(int i) => lines[i].Count;
        public int Reserved(int i) => reserved[i];
        public int Active(int i) => active[i];
        public bool Building(int i) => state.facilities[i].finishAt != 0;
        // The build timer is a minimum. Works and Enlarge can keep the old layout
        // in use until the last guest, car or shuttle has cleared it.
        float WorkProgress(long finishAt, float seconds) =>
            Math.Clamp(1f - (finishAt - Tick) / (float)Ticks(seconds), 0f, .99f);
        public float BuildProgress(int i) => !Building(i) ? 1f :
            WorkProgress(state.facilities[i].finishAt, Spec(i, state.facilities[i].level + 1).workSeconds);
        public float ParkingBuildProgress => state.parkingAt == 0 ? 1f :
            WorkProgress(state.parkingAt, Site.parking.levels[state.parkingLevel].workSeconds);

        // Staff make an activity a little shorter and its departures closer, never absurdly so.
        float Seconds(int i, int level, int speed) => MathF.Max(.5f, Spec(i, level).seconds * (1 - .07f * (speed - 1)));
        float Headway(int i, int level, int speed) => MathF.Max(.4f, Spec(i, level).headway / (1 + .12f * (speed - 1)));
        float Board(int i, int speed) => MathF.Max(2, Site.facilities[i].boardSeconds / (1 + .15f * (speed - 1)));

        public int Fare(int i, int level, int fare)
        {
            // Every step is worth at least one coin more, even on a one-coin service.
            int standard = (int)MathF.Round(Site.facilities[i].fare * (1 + .3f * (level - 1)));
            return Site.facilities[i].fare == 0 ? 0 : Math.Max(standard + fare - 1, (int)MathF.Round(standard * (1 + .15f * (fare - 1))));
        }
        public long Income(int fare) => fare * (100L + state.season * Site.season.incomePercent) / 100;

        public Figures Preview(int i, int level, int speed, int fare)
        {
            if (level == 0) return default;
            var spec = Spec(i, level);
            var set = Set(i, level);
            float use = set.Walk / Site.walkSpeed + Seconds(i, level, speed), rate;
            if (Site.facilities[i].batch)
            {
                float boarding = IsCyclicRide(i) ? (spec.slots - 1) * .5f : MathF.Min(Board(i, speed), spec.slots * .5f);
                rate = 60f * spec.slots / (boarding + use + .5f);
            }
            else rate = MathF.Min(MathF.Min(60f * spec.slots / use, 60f * set.Lanes / Headway(i, level, speed)), 60 / .5f);
            return new Figures(spec.slots, Math.Min(spec.queue, (int)(queues[i].Length / Pitch)), MathF.Max(.1f, MathF.Round(rate * 10) / 10), Fare(i, level, fare));
        }

        public Figures Now(int i) => Preview(i, state.facilities[i].level, state.facilities[i].speed, state.facilities[i].fare);
        readonly int[] rateKey = new int[64];
        readonly float[] rateValue = new float[64];
        float PerMinute(int i)
        {
            var f = state.facilities[i];
            int key = f.level * 100 + f.speed + 1;
            if (rateKey[i] != key) { rateKey[i] = key; rateValue[i] = Now(i).PerMinute; }
            return rateValue[i];
        }

        double Window => Math.Max(1, Math.Min(Tick, (Buckets - 1) * BucketTicks + Tick % BucketTicks)) / (60.0 * Hz);
        public double IncomePerMinute { get { long sum = 0; foreach (int c in state.income) sum += c; return sum / Window; } }
        public double SalesPerMinute(int i) { int sum = 0; foreach (int c in state.facilities[i].sales) sum += c; return sum / Window; }
        public int OpenCount { get { int n = 0; foreach (var f in state.facilities) if (f.level > 0) n++; return n; } }

        long Season(long cost, int zone) => cost * (100 + state.season * Site.season.pricePercent * zone) / 100;

        public ParkOffer Quote(Upgrade kind, int i)
        {
            if (kind == Upgrade.Zone)
            {
                if (i != state.zones) return new ParkOffer(kind, i, state.zones, -1, i < state.zones ? "Ouvert" : "Terrain précédent requis");
                var z = Site.zones[i];
                long price = Season(z.cost, i);
                return new ParkOffer(kind, i, state.zones, price, OpenCount < z.needOpen ? $"Ouvrir {z.needOpen} bâtiments ({OpenCount}/{z.needOpen})" : Purse(price));
            }
            if (kind == Upgrade.Parking)
            {
                if (state.parkingLevel >= Site.parking.levels.Length) return new ParkOffer(kind, 0, state.parkingLevel, -1, "Niveau maximum");
                long price = Site.parking.levels[state.parkingLevel].cost;
                return new ParkOffer(kind, 0, state.parkingLevel, price, state.parkingAt != 0 ? "Travaux en cours" : Purse(price));
            }
            var f = state.facilities[i];
            var spec = Site.facilities[i];
            int level = kind == Upgrade.Level ? f.level : kind == Upgrade.Speed ? f.speed : f.fare;
            if (kind == Upgrade.Fare && spec.fare == 0)
                return new ParkOffer(kind, i, level, -1, "Service gratuit");
            int[] steps = kind == Upgrade.Speed ? spec.speedCosts : spec.fareCosts;
            bool max = kind == Upgrade.Level ? level >= spec.levels.Length : level > steps.Length;
            if (max) return new ParkOffer(kind, i, level, -1, "Niveau maximum");
            long cost = Season(kind == Upgrade.Level ? spec.levels[level].cost : steps[level - 1], spec.zone);
            string reason = spec.zone >= state.zones ? "Terrain à acheter" :
                Building(i) ? "Travaux en cours" : f.level == 0 && kind != Upgrade.Level ? "À construire" : Purse(cost);
            return new ParkOffer(kind, i, level, cost, reason);
        }

        string Purse(long cost) => !Unlimited && Coins < cost ? "Solde insuffisant" : null;

        // The trial profile buys everything for free and lives in its own save folder.
        public bool Unlimited { get; set; }

        public const int BoostTicks = 30 * 60 * Hz;
        public const long BoostMinimum = 150;
        public int BoostTicksLeft => (int)Math.Clamp(state.boostThrough - Tick, 0, BoostTicks);

        // Thirty minutes of double receipts. The price is fixed when the sheet opens; only
        // that very quote can be paid, once, even if sales come in meanwhile.
        public sealed class BoostQuote { public long Price; }
        BoostQuote offered;
        public BoostQuote QuoteBoost() => offered = new BoostQuote { Price = Unlimited ? 0 : Math.Max(BoostMinimum, state.coins * 35 / 100) };
        public bool CanBoost(BoostQuote q) => q != null && q == offered && BoostTicksLeft == 0 && (Unlimited || state.coins >= q.Price);
        public bool BuyBoost(BoostQuote q)
        {
            if (!CanBoost(q)) return false;
            offered = null;
            state.coins -= q.Price;
            state.boostThrough = Tick + BoostTicks;
            return true;
        }

        // The quote is recomputed at the click: two taps can only spend once.
        public bool Buy(ParkOffer shown)
        {
            if (!shown.Available) return false;
            var now = Quote(shown.Kind, shown.Index);
            if (!now.Available || now.Level != shown.Level || now.Cost != shown.Cost) return false;
            if (!Unlimited) state.coins -= now.Cost;
            switch (shown.Kind)
            {
                case Upgrade.Level:
                    var f = state.facilities[shown.Index];
                    f.finishAt = Tick + Ticks(Spec(shown.Index, f.level + 1).workSeconds);
                    break;
                case Upgrade.Speed: state.facilities[shown.Index].speed++; break;
                case Upgrade.Fare: state.facilities[shown.Index].fare++; break;
                case Upgrade.Zone: state.zones++; break;
                case Upgrade.Parking: state.parkingAt = Tick + Ticks(Site.parking.levels[state.parkingLevel].workSeconds); break;
            }
            if (shown.Kind == Upgrade.Zone || shown.Kind == Upgrade.Level && now.Level == 0) Survey();
            Raise(new ParkEvent(ParkEventKind.Purchased, shown.Index, now.Cost, upgrade: shown.Kind));
            return true;
        }
    }
}
