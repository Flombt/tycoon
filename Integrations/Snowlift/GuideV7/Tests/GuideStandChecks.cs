using System;
using Snowlift;

internal static class GuideStandChecks
{
    static void Check(bool success, string message)
    {
        if (!success) throw new InvalidOperationException(message);
        Console.WriteLine("PASS " + message);
    }

    static StationSimulation Career(long coins = 2_000_000)
    {
        var save = StationSimulation.NewProfile(false).Export();
        save.coinsCents = coins;
        save.arrivals = false;
        return StationSimulation.Restore(save);
    }

    static void Buy(StationSimulation game, Offer offer)
    {
        if (!offer.CanBuy || game.Request(offer) <= 0)
            throw new InvalidOperationException("Devis refusé avant débit : " + offer.Reason);
        game.Step(StationSimulation.StepSeconds);
        if (!game.LastAccepted)
            throw new InvalidOperationException("Achat refusé : " + game.LastReason);
    }

    static void CheckLimit()
    {
        var game = Career();
        Check(!game.LimitGuidePurchases, "le plafond est inactif hors visite");
        game.LimitGuidePurchases = true;
        var fare = game.Offer(Facility.Parking, UpgradeAxis.Fare);
        var speed = game.Offer(Facility.Parking, UpgradeAxis.Speed);
        long balance = game.CoinsCents;
        int accepted = 0, refused = 0;
        game.Happened += item =>
        {
            if (item.Kind == StationEventKind.Bought) accepted++;
            if (item.Kind == StationEventKind.Refused) refused++;
        };
        Check(fare.CanBuy && speed.CanBuy && game.Request(fare) > 0 && game.Request(speed) > 0,
            "deux axes du même stand sont soumis avant le même pas");
        game.Step(StationSimulation.StepSeconds);
        Check(accepted == 1 && refused == 1 && game.LastReason == StationSimulation.GuidePurchaseLimitReason &&
            game.CoinsCents == balance - fare.PriceCents && game.SpentCents == fare.PriceCents &&
            game.Level(Facility.Parking, UpgradeAxis.Fare) == fare.Target &&
            game.Level(Facility.Parking, UpgradeAxis.Speed) == speed.Level,
            "le second axe est refusé avec un seul débit au parking");

        int firstGate = StationLayout.GateIndex(0);
        foreach (var stand in new[] { Facility.Tickets, Facility.School, Facility.Turquoise })
        {
            int unit = stand == Facility.Tickets ? firstGate : 0;
            Buy(game, game.Offer(stand, UpgradeAxis.Fare, unit));
            Check(game.Offer(stand, UpgradeAxis.Fare, unit).Reason == StationSimulation.GuidePurchaseLimitReason,
                "chaque autre stand a son propre premier achat : " + stand);
        }
        Check(game.Export().guidePurchases == 15, "les quatre stands ont un état indépendant");

        var bus = game.Offer(Facility.Parking, UpgradeAxis.BusStop);
        Buy(game, bus);
        Check(game.Export().guidePurchases == 15, "le devis du bus ne dépend pas du plafond Autos");
        var busFirst = Career();
        busFirst.LimitGuidePurchases = true;
        Buy(busFirst, busFirst.Offer(Facility.Parking, UpgradeAxis.BusStop));
        Check(busFirst.Export().guidePurchases == 0 && busFirst.Offer(Facility.Parking, UpgradeAxis.Fare).CanBuy,
            "un achat de bus ne consomme aucune amélioration de la visite");

        var reopened = StationSimulation.Restore(game.Export());
        reopened.LimitGuidePurchases = true;
        Check(reopened.Export().guidePurchases == game.Export().guidePurchases &&
            reopened.Offer(Facility.Parking, UpgradeAxis.Speed).Reason == StationSimulation.GuidePurchaseLimitReason &&
            reopened.Offer(Facility.Tickets, UpgradeAxis.Fare, firstGate).Reason == StationSimulation.GuidePurchaseLimitReason,
            "la reprise conserve les achats de la visite");
        reopened.LimitGuidePurchases = false;
        Buy(reopened, reopened.Offer(Facility.Parking, UpgradeAxis.Speed));
        Check(reopened.Level(Facility.Parking, UpgradeAxis.Speed) == speed.Target,
            "le même axe redevient achetable après la visite");

        var trial = StationSimulation.NewProfile(true);
        Check(!trial.LimitGuidePurchases && trial.Export().guidePurchases == 0 &&
            trial.Offer(Facility.Parking, UpgradeAxis.Fare).CanBuy,
            "le profil Essai utilise ses propres règles et son propre état");
    }

    static void CheckEmptyWallet()
    {
        var game = Career(0);
        game.LimitGuidePurchases = true;
        var liftOffer = game.Offer(Facility.Turquoise, UpgradeAxis.Fare);
        Check(!liftOffer.CanBuy && liftOffer.MissingCents == liftOffer.PriceCents,
            "le télésiège est hors budget sur la banque vide");
        Check(game.Request(liftOffer) > 0, "la simulation vérifie aussi la demande sans fonds");
        game.Step(StationSimulation.StepSeconds);
        Check(!game.LastAccepted && game.Export().guidePurchases == 0,
            "un refus ne consomme pas le droit à une amélioration");

        GuideCue Cue(bool schoolVisited, bool liftVisited, bool officeSeen = false) =>
            WelcomeGuideFlow.Evaluate(new GuideFacts(35 * Balance.Hz, true, true, game.Upgraded,
                game.Descents > 0, false, true, schoolVisited, liftVisited), true, false, officeSeen);

        Check(Cue(false, false).Stage == GuideStage.Upgrade &&
            Cue(true, false).Stage == GuideStage.FirstDescent &&
            Cue(true, true).Stage == GuideStage.NextProject &&
            Cue(true, true, true).Stage == GuideStage.Complete,
            "à zéro pièce, l’École mène au télésiège puis à l’office sans achat ni descente");
        Check(game.CoinsCents == 0 && game.SpentCents == 0 && game.Descents == 0,
            "la suite de la visite laisse le portefeuille et les descentes intacts");
    }

    public static void Main()
    {
        CheckLimit();
        CheckEmptyWallet();
    }
}
