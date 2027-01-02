using System;
using Snowlift;
using static Snowlift.Facility;
using static Snowlift.UpgradeAxis;

static class EarlyEconomyChecks
{
    static void Check(bool success, string label)
    {
        if (!success) throw new InvalidOperationException(label);
        Console.WriteLine("PASS " + label);
    }

    static StationSimulation Fund(StationSimulation game, long cents)
    {
        var save = game.Export();
        save.coinsCents = cents;
        return StationSimulation.Restore(save);
    }

    static void Main()
    {
        var game = StationSimulation.NewProfile(false);
        var prices = new Balance();
        Check(game.CoinsCents == 10000, "100 pieces au depart");
        Check(prices.PriceCents(Parking, Primary, 1) == 40000 && prices.PriceCents(Parking, Primary, 2) == 160000, "parking 400 puis 1600");
        Check(prices.PriceCents(Rental, Primary, 1) == 50000 && prices.PriceCents(Rental, Primary, 2) == 330000 &&
              prices.PriceCents(Rental, Stock, 1) == 27500 && prices.PriceCents(Rental, Stock, 2) == 125000, "location et stock");
        Check(game.Offer(Turquoise, Speed).PriceCents == 20000, "premiere vitesse a 200");
        Check(game.FareCents(Turquoise) == 150, "recette affichee de 1,50");
        int boarded = 0;
        bool allPaid = true;
        game.Happened += e =>
        {
            if (e.Kind != StationEventKind.Boarded || e.Facility != Turquoise) return;
            boarded++;
            allPaid &= e.AmountCents == 150;
        };
        for (int i = 0; i < Balance.Hz * 300; i++) game.Step(StationSimulation.StepSeconds);
        Check(boarded > 0 && allPaid, "encaissements reels des Melezes");
        game = Fund(new StationSimulation(seedStation:false,unlimited:false) { ArrivalsEnabled = false }, 10000000);
        for (int target = 2; target <= 50; target++)
        {
            game.Request(game.Offer(Turquoise,Fare));
            game.Step(StationSimulation.StepSeconds);
            if (target == 49) Check(!game.Offer(Turquoise,Primary).CanBuy, "troisieme place verrouillee au niveau 49");
        }
        Check(game.Level(Turquoise,Fare) == 50 && game.Offer(Turquoise,Primary).PriceCents == 100000, "troisieme place a 1000 au niveau 50");
        Check(prices.PriceCents(Orange,Primary,1) == 404250, "capacite voisine");
        game = Fund(game,99999);
        Check(!game.Offer(Turquoise,Primary).CanBuy, "un centime sous le prix");
        game = Fund(game,100000);
        var offer = game.Offer(Turquoise,Primary);
        long spent=game.SpentCents;
        game.Request(offer);
        game.Request(offer);
        game.Step(StationSimulation.StepSeconds);
        Check(game.CoinsCents==0 && game.SpentCents==spent+100000 && game.SeatTarget(0)==3, "solde exact et un seul debit");
        var restored=StationSimulation.Restore(game.Export());
        Check(restored.SpentCents==game.SpentCents && restored.SeatTarget(0)==3, "place et depense conservees");
    }
}
