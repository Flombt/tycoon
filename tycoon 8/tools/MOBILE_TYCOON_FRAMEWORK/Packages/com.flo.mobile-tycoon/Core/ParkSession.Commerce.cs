using System;
using Tycoon.Commerce;

namespace MobileTycoon.Park
{
    public sealed partial class ParkSession : IGameEconomy
    {
        public const int Excursion = -2, Travel = 6 * Hz, Departure = 10 * Hz;
        public GuestWallet Wallet => state.wallet;
        public long Cash => state.coins;
        public int UnservedGroup
        {
            get
            {
                int count=Wallet.queue;
                foreach (var v in state.visitors) if (v.car==Excursion && !v.paid) count++;
                return count;
            }
        }
        public bool Trial => Unlimited;
        public bool HasEvent => !string.IsNullOrWhiteSpace(Site.eventName);
        public bool CoachAvailable => HasEvent && state.coachArrival == 0 && Wallet.queue == 0;
        long MinuteFloor => Math.Max(1L,Site.facilities[gate].fare * 2L);
        public long StandardMinute => Wallet.QuoteMinute((long)IncomePerMinute,MinuteFloor);
        public void Apply(GuestWallet next,long cash) { state.wallet = next; state.coins = cash; }

        public ParkOffer? NextAbsenceUpgrade(long utc)
        {
            if (Unlimited) return null;
            long credit = ForecastAbsence(utc).Credit;
            if (credit <= 0) return null;

            ParkOffer? next = null;
            for (int i = 0; i < Site.facilities.Length; i++)
            {
                var offer = Quote(Upgrade.Level, i);
                // Only feature a place the existing map can frame above its sheet.
                if (offer.Level == 0 || offer.Cost <= Coins || offer.Reason != Purse(offer.Cost) ||
                    offer.Cost - Coins > credit) continue;

                if (next == null || offer.Cost < next.Value.Cost) next = offer;
            }
            return next;
        }

        public float CoachProgress => state.coachArrival == 0 ? 0 :
            Math.Clamp(state.coachEnd > 0 ? (state.coachEnd - Tick) / (float)Departure : (Tick + Travel - state.coachArrival) / (float)Travel, 0, 1);

        // The regular shuttle and the visiting vehicles share the lane east of its stop.
        // Nobody sets off while it uses this lane, or will within the time needed to clear it.
        public const float LaneClearance = 9.5f;
        public bool LaneBusy(float time)
        {
            if (Lot.shuttleSeats <= 0) return false;
            for (float t = 0; t <= LaneClearance; t += .2f)
                if (Shuttle(time + t, out var bus) && bus.At.x > Site.parking.shuttleX + 5) return true;
            return false;
        }

        // Seconds for a dismissed visit to wait for the lane, turn and leave.
        const int VisitClear = 25;

        // Independent of the public shuttle timetable and paid parking level.
        // Each person reserves an actual place, uses the counter and walks back to this same bay.
        void ServiceCoach()
        {
            if (state.coachArrival == 0)
            {
                if (Wallet.queue == 0 || LaneBusy(Tick * StepSeconds)) return;
                // On season changes, passengers who already bought their ticket never appear twice.
                state.delivered = state.returned = GuestWallet.CoachSize-Wallet.queue;
                state.coachArrival = Tick + Travel;
                state.nextPassenger = state.coachArrival + Hz / 2;
            }
            if (Wallet.queue > 0)
            {
                if (Tick < state.nextPassenger || reserved[gate] >= QueuePlaces(gate) ||
                    state.visitors.Count >= Site.maxVisitors + 12) return;
                var v = Newcomer(Site.parking.coachNode, Excursion);
                Go(v, gate);
                state.delivered++;
                Wallet.queue--;
                state.nextPassenger = Tick + Ticks(.9f);
            }
            else if (state.returned == state.delivered)
            {
                if (state.coachEnd == 0)
                {
                    if (Wallet.offer == VisitOffer.Flight || (Wallet.flightAt > Wallet.clock + GuestWallet.Interval - VisitClear && !Wallet.quiet)) return;
                    if (LaneBusy(Tick * StepSeconds)) return;
                    state.coachEnd = Tick + Departure;
                }
                if (Tick >= state.coachEnd) state.coachArrival = state.coachEnd = state.nextPassenger = 0;
            }
        }
    }
}
