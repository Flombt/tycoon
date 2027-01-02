// Application de test uniquement. Compiler avec les sources d'exécution de Snowlift.
// Aucun chargement de profil utilisateur. Les recettes sont rapprochées du registre de la simulation.
using System;
using Snowlift;
using static Snowlift.UpgradeAxis;

static class Fiches
{
    static int lines, meters, locks;
    static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    static void CheckRows(StationSimulation game, bool allDone)
    {
        foreach (Facility site in Enum.GetValues(typeof(Facility)))
        {
            if (site == Facility.Season) continue;
            bool tickets = site == Facility.Tickets;
            for (int tab = 0; tab < (tickets ? 2 : 1); ++tab)
            for (int index = 0; index < HudRowInfo.Rows(game, site); ++index)
            {
                var row = new HudRowInfo(game, site, index, tab == 0);
                string key = site + " / " + row.Axis + " / " + row.Unit;
                var quote = game.Offer(site, row.Axis, row.Unit);
                Check(row.PriceCents == quote.PriceCents && quote.CanBuy == row.Available, "Devis " + key);
                if (row.Price != "")
                    Check(row.Price == HudText.Cents(quote.PriceCents), "Prix " + key);
                if (row.BlockReason != "")
                    Check(!row.Available && row.Price == "", "Verrou " + key);
                if (allDone)
                    Check(row.Complete && row.Price == "" && !row.Available && row.Value.Length > 0, "Maximum " + key);
                if (tickets && !row.Construction)
                    Check(row.Unit == StationLayout.GateIndex(index) && row.Axis == (tab == 0 ? Fare : Speed),
                        "Onglet guichet " + key);
                if (!tickets && index == 0)
                    Check(row.Axis == (Balance.IsSeparateProject(site) ? Primary : Fare), "Première ligne " + key);
                ++lines;

                if (row.Axis != Fare || game.ActiveLevel(site) == 0) continue;
                var page = new HudPageInfo(game, site, row, row.Unit);
                long income = 0;
                foreach (var sale in game.RecentSales)
                    if (sale.serviceKey == (int)site + 1 && sale.tick > game.Tick - 60 * Balance.Hz &&
                        !sale.busFare && (!tickets || sale.unit == row.Unit))
                        income += sale.amountCents;
                Check(page.First.Value == HudText.Cents(income), "Recettes minute " + key);
                Check(page.Second.Value == HudText.Cents(game.FareCents(site, row.Unit)), "Tarif " + key);
                Check(row.Continuous && row.Maximum == 1000 && page.RankCount == 9, "Paliers " + key);
                ++meters;
            }
        }
    }

    static void Main()
    {
        CheckRows(StationSimulation.NewProfile(false), false);
        CheckRows(StationSimulation.CreateMaximum(), true);
        var game = new StationSimulation(seedStation: false, unlimited: true) { ArrivalsEnabled = false };
        const Facility site = Facility.Turquoise;
        int[] steps = { 25, 50, 100, 150, 300, 500, 800, 1000 };
        int[] seats = { 50, 150, 300, 500, 800, 1000 };
        int rank = 1, fitted = 0;
        void Buy(UpgradeAxis axis)
        {
            var offer = game.Offer(site, axis);
            Check(offer.CanBuy, offer.Reason);
            game.Request(offer);
            game.Step(StationSimulation.StepSeconds);
            Check(game.LastAccepted, game.LastReason);
        }
        for (int n = 1; n <= 1000; ++n)
        {
            if (n == steps[rank-1]) ++rank;
            var row = new HudRowInfo(game, site, 0);
            var capacity = new HudRowInfo(game, site, 1);
            var page = new HudPageInfo(game, site, row);
            int next = rank == 9 ? 1000 : steps[rank-1];
            Check(row.Level == n && page.Rank == rank && Math.Abs(row.Fill - n/(float)next) < .00001f,
                "Jauge ou rang " + n);
            Check(capacity.Axis == Primary && game.SeatTarget(0) == 2 + fitted, "Places gratuites " + n);
            if (n < seats[fitted])
            {
                Check(!capacity.Available && capacity.Price == "" && capacity.BlockReason == "au niv. " + seats[fitted],
                    "Verrou avant palier " + n);
                ++locks;
            }
            else
            {
                Check(capacity.Available && capacity.Price == HudText.Cents(game.Offer(site).PriceCents) &&
                    capacity.BlockReason == "", "Devis déverrouillé " + n);
                Buy(Primary);
                ++fitted;
            }
            if (n == 1000) break;
            int before = game.FareCents(site);
            Buy(Fare);
            int gain = game.FareCents(site) - before;
            Check(gain > 0 && row.Value == "+" + HudText.Cents(gain), "Gain annoncé au niveau " + n);
        }
        Check(game.SeatTarget(0) == 8 && new HudRowInfo(game,site,1).Complete, "Capacité finale");
        for (int n = 1; n < 41; ++n)
        {
            var speed = new HudRowInfo(game, site, 2);
            double before = game.LiftSeconds(site, n);
            Buy(Speed);
            double after = game.LiftSeconds(site, n+1);
            Check(speed.Axis == Speed && before > after && after > 0 &&
                  speed.Value == HudText.TimeChange(before, after), "Durée annoncée " + n);
        }
        Console.WriteLine($"OK {lines} lignes, {meters} relevés de recettes et tarifs, deux onglets guichets, " +
            $"1 000 niveaux des Mélèzes, {locks} états verrouillés, {fitted} déblocages payants, 40 vitesses achetées.");
    }
}
