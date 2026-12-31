// Joyaux, cadeau du jour, retour d'absence, offre latérale. Équivalent de js/core/wallet.js.
// Aucun achat réel ni publicité.
using System;

namespace Orbitri
{
    public sealed class Exchange { public int Minutes, Gems; }

    public sealed class Wallet
    {
        public const int WELCOME = 10, DAILY = 5, PLAY = 300, STAY = 75, FIRST = 150, EVERY = 480, LEAST = 1800;
        public static readonly Exchange[] Exchanges =
        {
            new Exchange { Minutes = 10, Gems = 25 }, new Exchange { Minutes = 30, Gems = 70 }, new Exchange { Minutes = 60, Gems = 125 },
        };

        public long Gems = WELCOME, Day, Claimed, Active, Clock, WreckAt = FIRST, ShownAt, Typical, Base, Away, Ticket;
        public bool Offer, Quiet;

        public bool Valid()
        {
            foreach (long v in new[] { Gems, Day, Claimed, Active, Clock, WreckAt, ShownAt, Typical, Base, Away, Ticket })
                if (v < 0 || v > Js.MaxSafe) return false;
            return Claimed <= Day && Active <= PLAY && Base > 0 == Away > 0;
        }

        // Recette de référence : lissée toutes les deux minutes, un cadeau ne la déplace pas.
        public void Sample(double observed, double floor)
        {
            double from = Math.Max(Typical, floor), now = Math.Max(observed, floor);
            Typical = (long)Js.Round(from + (now - from) / 5);
        }
        public long Minute(double observed, double floor) =>
            (long)Js.Round(Math.Min(Math.Max(observed, floor), Math.Max(floor, Typical)));

        public void Second(long utc)
        {
            long date = (long)Math.Floor(utc / 86400.0);
            if (date > Day) { Day = date; Active = 0; }
            if (date == Day && Claimed < Day && Active < PLAY) Active++;
        }
        public bool GiftReady => Day > Claimed && Active == PLAY;
        public bool Gift()
        {
            if (!GiftReady) return false;
            Claimed = Day; Gems += DAILY;
            return true;
        }
        public void Remember(long credit, long seconds)
        {
            if (credit <= Base || seconds < LEAST) return;
            Ticket++; Base = credit; Away = Math.Min(86400, seconds);
        }
        public long Triple => Base > 0 ? Math.Max(15, Math.Min(50, (Away + 719) / 720 * 5)) : 0;

        // Horloge de la carte dégagée seulement : une fiche ouverte ne fait pas expirer l'offre.
        public void MapSecond(bool can)
        {
            if (Quiet) return;
            Clock++;
            if (Offer) { if (Clock - ShownAt >= STAY) Dismiss(); return; }
            if (can && Base == 0 && Clock >= WreckAt) { Offer = true; ShownAt = Clock; }
        }
        public void Dismiss() { if (Offer) { Offer = false; WreckAt = Clock + EVERY; } }
    }
}
