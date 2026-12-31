// Port de js/core/wallet.js : joyaux, cadeau quotidien, échanges, retour d'absence, offres sur la carte.
using System;

namespace Trone
{
    public sealed class Exchange { public int minutes, gems; }

    public static class Wallet
    {
        public const int Welcome = 10, Daily = 5, PlaySeconds = 300, GroupSize = 50, Stay = 75, FirstPrime = 24, FirstGroup = 180, Interval = 480;
        public static readonly Exchange[] Exchanges = { new Exchange { minutes = 10, gems = 25 }, new Exchange { minutes = 30, gems = 70 }, new Exchange { minutes = 60, gems = 125 } };
        public static readonly int[] Packs = { 25, 100, 300 };
        public static bool Entier(double n) => n >= 0 && n <= 9007199254740991 && Math.Floor(n) == n;

        public static WalletState Fresh() => new WalletState { gems = Welcome, primeAt = FirstPrime, groupAt = FirstGroup, offer = "" };

        public static void Validate(WalletState w)
        {
            bool ok = w != null && w.gems >= 0 && w.activeToday >= 0 && w.queue >= 0 && w.day >= 0 && w.dailyClaim >= 0 && w.primeAt >= 0 && w.groupAt >= 0 && w.ticket >= 0 && w.clock >= 0 && w.shownAt >= 0 &&
                Entier(w.baseCash) && Entier(w.absenceSeconds) && Entier(w.offerCash) && Entier(w.typicalMinute) &&
                w.activeToday <= PlaySeconds && w.queue <= GroupSize && w.dailyClaim <= w.day && w.shownAt <= w.clock && (w.offer == "" || w.offer == "prime" || w.offer == "group") &&
                (w.offer == "prime") == (w.offerCash > 0) && (w.baseCash > 0) == (w.absenceSeconds > 0);
            if (!ok) throw new IncompatibleException("portefeuille incohérent");
        }
        // Regarder un prix ou recevoir un cadeau ne change jamais le cours.
        public static void SampleIncome(WalletState w, double seen, double floor) { double a = Math.Max(w.typicalMinute, floor); w.typicalMinute = Math.Max(0, Js.Round(a + (Math.Max(seen, floor) - a) / 5)); }
        public static double QuoteMinute(WalletState w, double seen, double floor) => Js.Round(Math.Min(Math.Max(seen, floor), Math.Max(floor, w.typicalMinute)));
        // L'heure UTC la plus avancée fait foi : reculer l'horloge ne donne rien.
        public static void PlayedSecond(WalletState w, double utc)
        {
            int date = (int)Math.Floor(utc / 86400);
            if (date > w.day) { w.day = date; w.activeToday = 0; }
            if (date == w.day && w.dailyClaim < w.day && w.activeToday < PlaySeconds) w.activeToday++;
        }
        public static bool GiftReady(WalletState w) => w.day > w.dailyClaim && w.activeToday == PlaySeconds;
        public static bool ClaimGift(WalletState w) { if (!GiftReady(w)) return false; w.dailyClaim = w.day; w.gems += Daily; return true; }
        public static bool Echanger(State s, int tier, double rate)
        {
            var e = tier >= 0 && tier < Exchanges.Length ? Exchanges[tier] : null;
            if (e == null || !(rate > 0) || s.wallet.gems < e.gems) return false;
            s.wallet.gems -= e.gems; s.coins += e.minutes * rate; return true;
        }
        public static void RememberReturn(WalletState w, double credit, double seconds)      // la base est déjà versée ; seul un supplément peut être réclamé
        {
            if (credit <= w.baseCash || seconds < 1800) return;
            w.ticket++; w.baseCash = credit; w.absenceSeconds = seconds;
        }
        public static int TriplePrice(WalletState w) => w.baseCash > 0 ? (int)Math.Max(15, Math.Min(50, Math.Ceiling(w.absenceSeconds / 720) * 5)) : 0;
        public static bool Collect(State s, int ticket, int times)
        {
            var w = s.wallet; int price = times == 3 ? TriplePrice(w) : 0;
            if (ticket != w.ticket || w.baseCash == 0 || times < 1 || times > 3 || w.gems < price) return false;
            s.coins += w.baseCash * (times - 1); w.gems -= price; w.baseCash = w.absenceSeconds = 0;
            return true;
        }
        // Une seconde de carte réellement visible. Une fiche ouverte arrête cette horloge.
        public static void MapSecond(WalletState w, double perMinute, bool groupFree)
        {
            if (w.quiet) return;
            w.clock++;
            if (w.offer != "") { if (w.clock - w.shownAt >= Stay) Dismiss(w); return; }
            if (w.baseCash > 0) return;
            if (w.clock >= w.primeAt && perMinute > 0) { w.offer = "prime"; w.offerCash = Math.Max(1, Js.Round(perMinute * 1.5)); }
            else if (w.clock >= w.groupAt && groupFree) w.offer = "group";
            if (w.offer != "") w.shownAt = w.clock;
        }
        public static void Dismiss(WalletState w)
        {
            if (w.offer == "") return;
            if (w.offer == "prime") w.primeAt = w.clock + Interval; else w.groupAt = w.clock + Interval;
            w.primeAt = Math.Max(w.primeAt, w.clock + 90); w.groupAt = Math.Max(w.groupAt, w.clock + 90);
            w.offer = ""; w.offerCash = 0;
        }
        public static bool Redeem(State s, string offer, int stamp)
        {
            var w = s.wallet;
            if (string.IsNullOrEmpty(offer) || offer != w.offer || stamp != w.shownAt) return false;
            if (offer == "prime") s.coins += w.offerCash; else { if (w.queue > 0) return false; w.queue = GroupSize; }
            Dismiss(w);
            return true;
        }
    }
}
