using System;

namespace Vallee
{
    // Flocons (monnaie rare), cadeau du jour, traîneau, chorale, retour ×3 : js/core/wallet.js.
    // Aucune publicité, aucun achat réel : ces deux branchements du kit restent volontairement absents.
    public sealed class Wallet
    {
        public const int Welcome = 10, Daily = 5, PlaySeconds = 300, CoachSize = 50, Stay = 75, FirstFlight = 24, FirstCoach = 180, Interval = 480;
        public static readonly (int minutes, int gems)[] Exchanges = { (10, 25), (30, 70), (60, 125) };

        public double gems = Welcome, baseCash, absenceSeconds, offerCash, typicalMinute;
        public int activeToday, queue;
        public long day, dailyClaim, flightAt = FirstFlight, coachAt = FirstCoach, ticket, clock, shownAt;
        public string offer = "";
        public bool quiet;

        public Wallet Copy() => (Wallet)MemberwiseClone();
        static bool Whole(double v) => v == Math.Floor(v) && v >= 0 && v <= 9007199254740991d;
        public void Validate()
        {
            bool ok = Whole(gems) && Whole(baseCash) && Whole(absenceSeconds) && Whole(offerCash) && Whole(typicalMinute) &&
                activeToday >= 0 && queue >= 0 && day >= 0 && dailyClaim >= 0 && flightAt >= 0 && coachAt >= 0 && ticket >= 0 && clock >= 0 && shownAt >= 0 &&
                dailyClaim <= day && activeToday <= PlaySeconds && queue <= CoachSize && shownAt <= clock &&
                (offer == "" || offer == "traineau" || offer == "chorale") && (offer == "traineau") == (offerCash > 0) &&
                (baseCash > 0) == (absenceSeconds > 0) && !(baseCash > 0 && ticket == 0);
            if (!ok) throw new FormatException("Portefeuille incohérent");
        }
        // Un relevé toutes les deux minutes actives : consulter un prix ou recevoir un cadeau ne le déplace pas.
        public void SampleIncome(double observed, double floor)
        {
            double anchor = Math.Max(typicalMinute, floor);
            typicalMinute = Math.Max(0, Js.Round(anchor + (Math.Max(observed, floor) - anchor) / 5));
        }
        public double QuoteMinute(double observed, double floor) => Math.Floor(Math.Min(Math.Max(observed, floor), Math.Max(floor, typicalMinute)));
        // La date ne recule jamais ; le temps passé hors du jeu ne compte pas pour le cadeau.
        public void PlayedSecond(double utc)
        {
            long date = (long)Math.Floor(utc / 86400);
            if (date > day) { day = date; activeToday = 0; }
            if (date == day && dailyClaim < day && activeToday < PlaySeconds) activeToday++;
        }
        public bool GiftReady => day > dailyClaim && activeToday == PlaySeconds;
        public bool ClaimGift()
        {
            if (!GiftReady) return false;
            dailyClaim = day;
            gems += Daily;
            return true;
        }
        // Chaque opération renvoie le nouveau solde de pièces, ou -1 si elle est refusée.
        public double Exchange(int tier, double minute, double cash)
        {
            if (tier < 0 || tier >= Exchanges.Length || minute <= 0 || gems < Exchanges[tier].gems) return -1;
            gems -= Exchanges[tier].gems;
            return cash + Exchanges[tier].minutes * minute;
        }
        public void RememberReturn(double credit, double seconds)
        {
            if (credit <= baseCash || seconds < 1800) return;
            ticket++;
            baseCash = credit;
            absenceSeconds = Math.Min(86400, Math.Floor(seconds));
        }
        public double TriplePrice => baseCash == 0 ? 0 : Math.Max(15, Math.Min(50, Math.Floor((absenceSeconds + 719) / 720) * 5));
        public double Collect(long expected, bool triple, double cash)
        {
            if (expected != ticket || baseCash <= 0) return -1;
            double price = triple ? TriplePrice : 0;
            if (gems < price) return -1;
            double next = cash + (triple ? baseCash * 2 : 0);
            gems -= price;
            baseCash = absenceSeconds = 0;
            return next;
        }
        // Cette horloge n'avance que carte visible et dégagée : une offre ne peut pas expirer derrière un panneau.
        public void MapSecond(double minute, bool coachAvailable, bool canShow)
        {
            if (quiet) return;
            clock++;
            if (offer != "") { if (clock - shownAt >= Stay) Dismiss(); return; }
            if (!canShow || baseCash > 0) return;
            if (clock >= flightAt && minute > 0) { offer = "traineau"; offerCash = Math.Max(1, Math.Floor(minute * 1.5)); }
            else if (clock >= coachAt && queue == 0 && coachAvailable) offer = "chorale";
            if (offer != "") shownAt = clock;
        }
        public void Dismiss()
        {
            if (offer == "") return;
            if (offer == "traineau") flightAt = clock + Interval; else coachAt = clock + Interval;
            flightAt = Math.Max(flightAt, clock + 90);
            coachAt = Math.Max(coachAt, clock + 90);
            offer = "";
            offerCash = 0;
        }
        public double Redeem(string expected, long stamp, double cash)
        {
            if (string.IsNullOrEmpty(expected) || expected != offer || stamp != shownAt) return -1;
            double next = cash;
            if (expected == "traineau") next += offerCash;
            else { if (queue != 0) return -1; queue = CoachSize; }
            Dismiss();
            return next;
        }
        public void NewSeason() { baseCash = absenceSeconds = typicalMinute = 0; Dismiss(); }

        // Pièces et flocons changent ensemble, ou pas du tout : si la sauvegarde échoue, tout revient en arrière.
        public static bool Transaction(Session session, Func<Wallet, double, double> change, Func<bool> save)
        {
            Wallet before = session.state.wallet, next = before.Copy();
            double cash = session.state.coins, balance = change(next, cash);
            if (!(balance >= 0)) return false;
            next.Validate();
            session.state.wallet = next;
            session.state.coins = balance;
            bool done = false;
            try { return done = save(); }
            finally { if (!done) { session.state.wallet = before; session.state.coins = cash; } }
        }

        public void Write(Js.Writer w) => w.Open("wallet").Put("gems", gems).Put("activeToday", activeToday).Put("queue", queue).Put("day", day).Put("dailyClaim", dailyClaim)
            .Put("flightAt", flightAt).Put("coachAt", coachAt).Put("baseCash", baseCash).Put("absenceSeconds", absenceSeconds).Put("ticket", ticket).Put("clock", clock)
            .Put("offerCash", offerCash).Put("shownAt", shownAt).Put("typicalMinute", typicalMinute).Put("offer", offer).Put("quiet", quiet).Close();
        public static Wallet Read(Js.Node n) => new Wallet
        {
            gems = n.Num("gems"), activeToday = n.Int("activeToday"), queue = n.Int("queue"), day = n.Long("day"), dailyClaim = n.Long("dailyClaim"),
            flightAt = n.Long("flightAt"), coachAt = n.Long("coachAt"), baseCash = n.Num("baseCash"), absenceSeconds = n.Num("absenceSeconds"), ticket = n.Long("ticket"),
            clock = n.Long("clock"), offerCash = n.Num("offerCash"), shownAt = n.Long("shownAt"), typicalMinute = n.Num("typicalMinute"), offer = n.Str("offer"), quiet = n.Bool("quiet")
        };
    }
}
