using System;
using System.Collections.Generic;
using System.IO;

namespace Tycoon.Commerce
{
    public interface IGameEconomy
    {
        GuestWallet Wallet { get; }
        long Cash { get; }
        long StandardMinute { get; }
        bool Trial { get; }
        bool CoachAvailable { get; }
        void Apply(GuestWallet next, long cash);
    }

    public delegate bool Reward(GuestWallet wallet, ref long cash);

    public static class WalletTransaction
    {
        public static bool Try(IGameEconomy current, IGameEconomy owner, Reward change, Func<bool> save)
        {
            if (owner == null || !ReferenceEquals(current, owner)) return false;
            var before = owner.Wallet;
            var next = before.Copy();
            long previous = owner.Cash, balance = previous;
            if (!change(next, ref balance) || balance < 0) return false;
            next.Validate();
            owner.Apply(next, balance);
            bool published = false;
            try { return published = save(); }
            finally { if (!published) owner.Apply(before, previous); }
        }
    }

    public enum VisitOffer { None, Flight, Coach }

    // Only the simulation owns these fields. Cash is expressed in the game's smallest unit.
    // Both currencies are published in the same revision. Prizes are never ticket receipts.
    [Serializable]
    public sealed class GuestWallet
    {
        public const int Welcome = 10, Daily = 5, PlaySeconds = 300, CoachSize = 30;
        // Previous careers may already have paid/deferred a larger group. Never discard it.
        public const int LegacyCoachSize = 50;
        public const int Stay = 300, FirstFlight = 24, FirstCoach = 180, Interval = 300;
        public int gems = Welcome;
        public int activeToday, queue;
        public long day, dailyClaim, flightAt = FirstFlight, coachAt = FirstCoach;
        public long baseCash, absenceSeconds, ticket, clock, offerCash, shownAt;
        public long typicalMinute;
        // Both types share this persisted deadline; lastOffer only determines which eligible type goes first.
        public long nextOfferAt;
        public VisitOffer lastOffer;
        public int OfferSecondsRemaining => offer == VisitOffer.None ? 0 : (int)Math.Max(0, Stay - (clock - shownAt));
        public int CooldownSecondsRemaining => (int)Math.Min(int.MaxValue, Math.Max(0, EffectiveOfferAt(out _) - clock));

        // Sample once per two active minutes. Reading a price or receiving a prize cannot move it.
        public void SampleIncome(long observed,long floor)
        {
            long anchor=Math.Max(typicalMinute,floor);
            long current=Math.Max(observed,floor);
            typicalMinute=anchor+(current-anchor)/5;
        }

        public long QuoteMinute(long observed,long floor)
        {
            long recent=Math.Max(observed,floor);
            return Math.Min(recent,Math.Max(floor,typicalMinute));
        }
        public VisitOffer offer;
        public bool quiet;
        public List<string> orders = new List<string>();

        public GuestWallet Copy()
        {
            var next = (GuestWallet)MemberwiseClone();
            next.orders = orders == null ? null : new List<string>(orders);
            return next;
        }

        public void Validate()
        {
            if (typicalMinute < 0 || gems < 0 || day < 0 || dailyClaim < 0 || dailyClaim > day ||
                (uint)activeToday > PlaySeconds || (uint)queue > LegacyCoachSize ||
                flightAt < 0 || coachAt < 0 || clock < 0 || shownAt < 0 || shownAt > clock || nextOfferAt < 0 ||
                (uint)lastOffer > (uint)VisitOffer.Coach ||
                (uint)offer > (uint)VisitOffer.Coach || offerCash < 0 || (offer == VisitOffer.Flight) != (offerCash > 0) ||
                baseCash < 0 || absenceSeconds < 0 || absenceSeconds > 86400 ||
                (baseCash > 0) != (absenceSeconds > 0) || ticket < 0 || (baseCash > 0 && ticket == 0) ||
                orders == null) throw new InvalidDataException("Portefeuille incohérent");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in orders)
                if (string.IsNullOrWhiteSpace(id) || id.Length > 160 || !seen.Add(id))
                    throw new InvalidDataException("Commande illisible ou en double");
        }

        // UTC is a high-water mark. No offline or suspended play counts towards the gift.
        public void PlayedSecond(long utc)
        {
            long date = utc / 86400;
            if (date > day) { day = date; activeToday = 0; }
            if (date == day && day > 0 && dailyClaim < day && activeToday < PlaySeconds) activeToday++;
        }

        public bool GiftReady => day > dailyClaim && activeToday == PlaySeconds;
        public bool ClaimGift()
        {
            if (!GiftReady || gems > int.MaxValue - Daily) return false;
            dailyClaim = day;
            gems += Daily;
            return true;
        }

        public static long ForSeconds(long perMinute, long seconds) =>
            perMinute > 0 && seconds > 0 ? checked((long)((decimal)perMinute * seconds / 60)) : 0;

        public readonly struct Pack
        {
            public readonly string Id;
            public readonly int Gems, EuroCents;
            public Pack(string id, int gems, int euroCents) { Id = id; Gems = gems; EuroCents = euroCents; }
        }

        public static readonly IReadOnlyList<Pack> Packs = Array.AsReadOnly(new[]
        {
            new Pack("gems_25", 25, 49), new Pack("gems_100", 100, 189), new Pack("gems_300", 300, 529)
        });

        public readonly struct Exchange
        {
            public readonly int Minutes, Gems;
            public Exchange(int minutes, int gems) { Minutes = minutes; Gems = gems; }
        }

        public static readonly IReadOnlyList<Exchange> Exchanges = Array.AsReadOnly(new[]
        {
            new Exchange(10, 25), new Exchange(30, 70), new Exchange(60, 125)
        });

        // A store callback is acknowledged only after the revision containing the order is durable.
        public bool DeliverVerified(string product, string order)
        {
            if (string.IsNullOrWhiteSpace(order) || order.Length > 160 || orders.Contains(order)) return false;
            foreach (var pack in Packs)
                if (pack.Id == product && gems <= int.MaxValue - pack.Gems)
                {
                    gems += pack.Gems;
                    orders.Add(order);
                    return true;
                }
            return false;
        }

        public bool ExchangeCash(int tier, long quotedRate, ref long balance)
        {
            if ((uint)tier >= Exchanges.Count || quotedRate <= 0) return false;
            var price = Exchanges[tier];
            if (gems < price.Gems || balance < 0 || quotedRate > (long.MaxValue - balance) / price.Minutes) return false;
            balance += price.Minutes * quotedRate;
            gems -= price.Gems;
            return true;
        }

        // Base cash has already been paid. Only a supplement may be claimed, even on restart.
        public void RememberReturn(long credit, long seconds)
        {
            // Preserve the better outstanding supplement when the app is closed on the return screen.
            if (credit <= baseCash || seconds < 1800) return;
            ticket = checked(ticket + 1);
            baseCash = credit;
            absenceSeconds = Math.Min(86400, seconds);
        }

        public int TriplePrice => baseCash == 0 ? 0 : (int)Math.Max(15, Math.Min(50, (absenceSeconds + 719) / 720 * 5));
        public bool Collect(long expected, int multiplier, ref long balance)
        {
            if (expected != ticket || baseCash <= 0 || multiplier < 1 || multiplier > 3 || balance < 0) return false;
            int price = multiplier == 3 ? TriplePrice : 0;
            if (gems < price || (multiplier > 1 && baseCash > (long.MaxValue - balance) / (multiplier - 1))) return false;
            balance += baseCash * (multiplier - 1);
            gems -= price;
            baseCash = absenceSeconds = 0;
            return true;
        }

        // A pre-300s wallet did not store the shared deadline. Its most recent type deadline was
        // set 480s after dismissal (the other type got at most 90s). Recover that dismissal when possible.
        long EffectiveOfferAt(out VisitOffer previous)
        {
            previous = lastOffer;
            if (nextOfferAt != 0 || offer != VisitOffer.None || shownAt == 0) return nextOfferAt;
            const int oldInterval = 480;
            long due = Math.Max(flightAt, coachAt);
            if (due < oldInterval) return 0;
            long dismissed = due - oldInterval;
            if (dismissed < shownAt || dismissed > clock) return 0;
            previous = flightAt >= coachAt ? VisitOffer.Flight : VisitOffer.Coach;
            return dismissed + Interval;
        }

        // Active-map seconds only. A reward in approach, hidden by another panel, or paused for an
        // ad does not consume any of its five visible minutes. One clock makes cooldowns resumable.
        public void MapSecond(long perMinute, bool coachAvailable, bool canShow, bool offerVisible = true)
        {
            // A restored or newly-invalidated coach offer must not block other rewards indefinitely.
            if (offer == VisitOffer.Coach && !coachAvailable) { Dismiss(); return; }
            if (quiet || clock == long.MaxValue || (offer != VisitOffer.None && !offerVisible)) return;
            if (nextOfferAt == 0)
            {
                long migrated = EffectiveOfferAt(out VisitOffer previous);
                if (migrated > 0)
                {
                    nextOfferAt = migrated;
                    lastOffer = previous;
                    if (previous == VisitOffer.Flight) flightAt = migrated;
                    else coachAt = migrated;
                }
            }
            clock++;
            if (offer != VisitOffer.None)
            {
                if (OfferSecondsRemaining == 0) Dismiss();
                return;
            }
            if (!canShow || baseCash > 0 || clock < nextOfferAt) return;
            bool flight = clock >= flightAt && perMinute > 0;
            bool coach = clock >= coachAt && queue == 0 && coachAvailable;
            if (coach && (lastOffer == VisitOffer.Flight || !flight)) offer = VisitOffer.Coach;
            else if (flight)
            {
                offer = VisitOffer.Flight;
                offerCash = ForSeconds(Math.Min(perMinute, long.MaxValue / 2), 90);
            }
            if (offer != VisitOffer.None) shownAt = clock;
        }

        public void Dismiss()
        {
            if (offer == VisitOffer.None) return;
            lastOffer = offer;
            nextOfferAt = clock > long.MaxValue - Interval ? long.MaxValue : clock + Interval;
            if (offer == VisitOffer.Flight) flightAt = nextOfferAt;
            else coachAt = nextOfferAt;
            offer = VisitOffer.None;
            offerCash = 0;
        }

        // For a UI callback, a stale button must never dismiss a different offer.
        public bool Dismiss(VisitOffer expected, long stamp)
        {
            if (expected == VisitOffer.None || expected != offer || stamp != shownAt) return false;
            Dismiss();
            return true;
        }

        public bool Redeem(VisitOffer expected, long stamp, ref long balance, bool coachAvailable = false)
        {
            if (expected == VisitOffer.None || expected != offer || stamp != shownAt || balance < 0) return false;
            if (offer == VisitOffer.Flight)
            {
                if (offerCash <= 0 || balance > long.MaxValue - offerCash) return false;
                balance += offerCash;
            }
            else
            {
                if (!coachAvailable || queue != 0) return false;
                queue = CoachSize;
            }
            Dismiss();
            return true;
        }

        public void NewSeason()
        {
            // No old cash multiplier in the fresh economy. Preserve the paid balance and unserved coach.
            baseCash = absenceSeconds = typicalMinute = 0;
            Dismiss();
        }
    }
}
