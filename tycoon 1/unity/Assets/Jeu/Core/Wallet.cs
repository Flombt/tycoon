// Portefeuille : port de js/core/wallet.js. Joyaux, cadeau quotidien, retour d'absence, offres du décor.
// Seule la simulation écrit ces champs. Aucune conversion vers de l'argent réel.
using System;

namespace Usine
{
    public sealed class Wallet
    {
        public const int Welcome = 10, Daily = 5, PlaySeconds = 300, CoachSize = 50, Stay = 75;
        const int FirstPrime = 24, FirstCoach = 180, Interval = 480;
        public const long Max = 9007199254740991;                       // Number.MAX_SAFE_INTEGER, comme sur le web
        public static readonly (int minutes, int gems)[] Exchanges = { (10, 25), (30, 70), (60, 125) };
        // Lots du barème d'origine. Aucun service de paiement n'est branché : ils n'existent que dans le profil Essai.
        public static readonly (string id, int gems)[] Packs = { ("gems_25", 25), ("gems_100", 100), ("gems_300", 300) };

        public long gems = Welcome, activeToday, queue, day, dailyClaim, primeAt = FirstPrime, coachAt = FirstCoach;
        public long baseCash, absenceSeconds, ticket, clock, offerCash, shownAt, typicalMinute;
        public string offer;
        public bool quiet;

        public Wallet Copy() => (Wallet)MemberwiseClone();

        public void Validate()
        {
            foreach (long v in new[] { gems, activeToday, queue, day, dailyClaim, primeAt, coachAt, baseCash, absenceSeconds, ticket, clock, offerCash, shownAt, typicalMinute })
                if (v < 0 || v > Max) throw new FormatException("Portefeuille incohérent");
            if (dailyClaim > day || activeToday > PlaySeconds || queue > CoachSize || shownAt > clock || !(offer == null || offer == "prime" || offer == "coach") ||
                (offer == "prime") != (offerCash > 0) || absenceSeconds > 86400 || (baseCash > 0) != (absenceSeconds > 0) || (baseCash > 0 && ticket == 0))
                throw new FormatException("Portefeuille incohérent");
        }

        // Moyenne lente : un pic ou un creux de quelques minutes ne déplace pas le devis.
        public void SampleIncome(long observed, long floor)
        {
            long anchor = Math.Max(typicalMinute, floor), current = Math.Max(observed, floor);
            typicalMinute = anchor + (current - anchor) / 5;
        }
        public long QuoteMinute(long observed, long floor) => Math.Min(Math.Max(observed, floor), Math.Max(floor, typicalMinute));

        // L'heure UTC ne recule jamais ; ni l'absence ni la pause ne rapprochent du cadeau.
        public void PlayedSecond(long utc)
        {
            long date = (long)Math.Floor(utc / 86400.0);
            if (date > day) { day = date; activeToday = 0; }
            if (date == day && day > 0 && dailyClaim < day && activeToday < PlaySeconds) activeToday++;
        }
        public bool GiftReady => day > dailyClaim && activeToday == PlaySeconds;
        public long GiftLeft => dailyClaim >= day && day > 0 ? -1 : PlaySeconds - activeToday;
        public bool ClaimGift()
        {
            if (!GiftReady) return false;
            dailyClaim = day; gems += Daily;
            return true;
        }

        // Chaque opération rend le nouveau solde, ou null si elle est refusée.
        public long? Exchange(int tier, long quotedRate, long balance)
        {
            if (tier < 0 || tier >= Exchanges.Length || quotedRate <= 0) return null;
            var price = Exchanges[tier];
            if (gems < price.gems || (double)price.minutes * quotedRate > Max - balance) return null;
            gems -= price.gems;
            return balance + price.minutes * quotedRate;
        }

        public void RememberReturn(long credit, long seconds)
        {
            if (credit <= baseCash || seconds < 1800) return;
            ticket++; baseCash = credit; absenceSeconds = Math.Min(86400, seconds);
        }
        public long TriplePrice => baseCash == 0 ? 0 : Math.Max(15, Math.Min(50, (absenceSeconds + 719) / 720 * 5));
        public long? Collect(long expected, int multiplier, long balance)
        {
            if (expected != ticket || baseCash <= 0 || multiplier < 1 || multiplier > 3) return null;
            long price = multiplier == 3 ? TriplePrice : 0;
            if (gems < price) return null;
            balance += baseCash * (multiplier - 1);
            gems -= price; baseCash = absenceSeconds = 0;
            return balance;
        }

        // N'avance que lorsque la carte est réellement visible.
        public void MapSecond(long perMinute, bool coachAvailable, bool canShow)
        {
            if (quiet) return;
            clock++;
            if (offer != null) { if (clock - shownAt >= Stay) Dismiss(); return; }
            if (!canShow || baseCash > 0) return;
            if (clock >= primeAt && perMinute > 0) { offer = "prime"; offerCash = Math.Max(1, perMinute * 90 / 60); }
            else if (clock >= coachAt && queue == 0 && coachAvailable) offer = "coach";
            if (offer != null) shownAt = clock;
        }
        public void Dismiss()
        {
            if (offer == null) return;
            if (offer == "prime") primeAt = clock + Interval; else coachAt = clock + Interval;
            primeAt = Math.Max(primeAt, clock + 90);
            coachAt = Math.Max(coachAt, clock + 90);
            offer = null; offerCash = 0;
        }
        public long? Redeem(string expected, long stamp, long balance)
        {
            if (string.IsNullOrEmpty(expected) || expected != offer || stamp != shownAt) return null;
            if (offer == "prime") balance += offerCash;
            else { if (queue != 0) return null; queue = CoachSize; }
            Dismiss();
            return balance;
        }
        public void NewSeason() { baseCash = absenceSeconds = typicalMinute = 0; Dismiss(); }

        // Le solde et les joyaux partent dans la même révision, ou rien ne change.
        public static bool Transact(FactorySession session, Func<Wallet, long, long?> change, Func<bool> save)
        {
            var before = session.state.wallet; long coins = session.state.coins; var next = before.Copy();
            long? balance = change(next, coins);
            if (!(balance >= 0)) return false;
            next.Validate();
            session.state.wallet = next; session.state.coins = balance.Value;
            bool done = false;
            try { done = save(); }
            finally { if (!done) { session.state.wallet = before; session.state.coins = coins; } }
            return done;
        }
    }
}
