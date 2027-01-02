using System;
using Snowlift;
using Tycoon.Commerce;
using static Snowlift.Facility;
using static Snowlift.UpgradeAxis;

internal static class GuideAidChecks
{
    static void Check(bool success, string message)
    {
        if (!success) throw new InvalidOperationException(message);
        Console.WriteLine("PASS " + message);
    }

    static StationSimulation Career(long coins = 0, bool secondGate = false)
    {
        var save = StationSimulation.NewProfile(false).Export();
        save.coinsCents = coins;
        save.arrivals = false;
        if (secondGate)
            save.levels[(int)Tickets] = save.active[(int)Tickets] = 2;
        return StationSimulation.Restore(save);
    }

    static void Fund(StationSimulation game, long coins) => ((IGameEconomy)game).Apply(game.Wallet, coins);
    static void Step(StationSimulation game) => game.Step(StationSimulation.StepSeconds);

    static void Buy(StationSimulation game, Offer offer)
    {
        if (!offer.CanBuy || game.Request(offer) <= 0)
            throw new InvalidOperationException("Devis refusé avant débit : " + offer.Reason);
        Step(game);
        if (!game.LastAccepted)
            throw new InvalidOperationException("Achat refusé : " + game.LastReason);
    }

    static void CheckAidAndResume()
    {
        var game = Career();
        Check(!game.GuideAidEnabled && !game.Offer(Turquoise, Fare).CanBuy, "aucune aide avant la visite");
        game.GuideAidEnabled = true;
        Check(!game.Offer(Turquoise, Fare).CanBuy, "aucune aide avant l’arrivée au stand");
        Check(game.RegisterGuideStand(Turquoise), "la visite ouvre une aide au télésiège");
        Check(game.CoinsCents == 0 && game.EarnedCents == 0 && game.Export().guideAidUsed == 0,
            "l’arrivée au stand ne crédite pas de pièces libres");
        var fare = game.Offer(Turquoise, Fare);
        Check(fare.CanBuy && fare.GuideAidCents == fare.PriceCents && fare.GuideAidCents > 0 &&
            fare.PlayerPriceCents == 0, "le devis couvre exactement le niveau à zéro pièce");
        Check(!game.Offer(Turquoise, Speed).CanBuy &&
            !game.Offer(School, Fare).CanBuy, "l’aide ne finance ni la vitesse ni un autre stand");
        Buy(game, fare);
        var state = game.Export();
        Check(game.CoinsCents == 0 && game.SpentCents == 0 && game.EarnedCents == 0 &&
            state.receipts.Count == 0 && game.Level(Turquoise, Fare) == fare.Target &&
            state.guideAidUsed != 0, "un niveau gagné sans créer de monnaie, de dépense fictive ou de recette");
        game.RegisterGuideStand(Turquoise);
        Check(!game.Offer(Turquoise, Fare).CanBuy &&
            game.Offer(Turquoise, Fare).GuideAidCents == 0, "repasser au même stand ne renouvelle pas l’aide");

        var reopened = StationSimulation.Restore(game.Export());
        reopened.GuideAidEnabled = true;
        Check(reopened.Export().guideAidStops == state.guideAidStops &&
            reopened.Export().guideAidUsed == state.guideAidUsed && !reopened.Offer(Turquoise, Fare).CanBuy,
            "la reprise conserve le droit déjà consommé");
        Check(reopened.RegisterGuideStand(School) && reopened.Offer(School, Fare).GuideAidCents > 0,
            "l’aide reste disponible à un autre arrêt visité");
        var secondPrice = reopened.Offer(Turquoise, Fare).PriceCents;
        Fund(reopened, secondPrice);
        var ownFunds = reopened.Offer(Turquoise, Fare);
        Check(ownFunds.CanBuy && ownFunds.GuideAidCents == 0 && ownFunds.PlayerPriceCents == secondPrice,
            "le deuxième niveau est achetable avec ses pièces pendant la visite");
        Buy(reopened, ownFunds);
        Check(reopened.CoinsCents == 0 && reopened.SpentCents == secondPrice &&
            reopened.Level(Turquoise, Fare) == ownFunds.Target, "le deuxième achat débite exactement le devis personnel");
        reopened.GuideAidEnabled = false;
        Check(!reopened.Offer(School, Fare).CanBuy && reopened.Offer(School, Fare).GuideAidCents == 0,
            "une aide inutilisée ne s’applique plus après la visite");

        var trial = StationSimulation.NewProfile(true);
        trial.GuideAidEnabled = true;
        Check(!trial.RegisterGuideStand(Turquoise) && trial.Offer(Turquoise, Fare).GuideAidCents == 0 &&
            trial.Export().guideAidStops == 0 && trial.Export().guideAidUsed == 0,
            "aucune aide de carrière sur le profil Essai");
    }

    static void CheckSharedHelp()
    {
        var game = Career(secondGate: true);
        game.GuideAidEnabled = true;
        game.RegisterGuideStand(Tickets);
        int firstGate = StationLayout.GateIndex(0);
        int secondGate = StationLayout.GateIndex(1);
        int closedGate = StationLayout.GateIndex(2);
        var closed = game.Offer(Tickets, Fare, closedGate);
        Check(!closed.CanBuy && closed.GuideAidCents == 0, "un guichet fermé garde son refus");
        var first = game.Offer(Tickets, Fare, firstGate);
        var second = game.Offer(Tickets, Fare, secondGate);
        int bought = 0, refused = 0;
        game.Happened += item =>
        {
            if (item.Kind == StationEventKind.Bought) bought++;
            if (item.Kind == StationEventKind.Refused) refused++;
        };
        Check(first.CanBuy && second.CanBuy && first.GuideAidCents > 0 && second.GuideAidCents > 0 &&
            game.Request(first) > 0 && game.Request(second) > 0,
            "deux guichets ouverts soumettent chacun un devis aidé dans le même pas");
        Step(game);
        Check(bought == 1 && refused == 1 && game.Level(Tickets, Fare, firstGate) == first.Target &&
            game.Level(Tickets, Fare, secondGate) == second.Level && game.CoinsCents == 0 &&
            !game.Offer(Tickets, Fare, secondGate).CanBuy, "un seul guichet utilise l’aide commune au bâtiment");
    }

    static void CheckQuotedDebit()
    {
        var game = Career();
        game.GuideAidEnabled = true;
        game.RegisterGuideStand(School);
        var price = game.Offer(School, Fare).PriceCents;
        long personal = price - 1;
        Fund(game, personal);
        var partial = game.Offer(School, Fare);
        Check(partial.GuideAidCents == 1 && partial.PlayerPriceCents == personal,
            "il manque un centime : le devis ne finance qu’un centime");
        Check(game.Request(partial) > 0, "le devis partiellement financé est soumis");
        Fund(game, personal + 100);
        Step(game);
        Check(game.LastAccepted && game.SpentCents == personal && game.CoinsCents == 100 &&
            game.Level(School, Fare) == partial.Target, "des pièces reçues après la validation ne changent pas le débit annoncé");

        var ownFunds = Career(price);
        ownFunds.GuideAidEnabled = true;
        ownFunds.RegisterGuideStand(School);
        var offer = ownFunds.Offer(School, Fare);
        Check(offer.CanBuy && offer.GuideAidCents == 0 && ownFunds.Request(offer) > 0,
            "le joueur soumet un devis personnel alors que l’aide reste disponible");
        Fund(ownFunds, price - 1);
        Step(ownFunds);
        Check(!ownFunds.LastAccepted && ownFunds.SpentCents == 0 && ownFunds.CoinsCents == price - 1 &&
            ownFunds.Export().guideAidUsed == 0 &&
            ownFunds.Offer(School, Fare).GuideAidCents == 1,
            "une baisse du solde ne transforme pas le devis personnel en aide implicite");
        Fund(ownFunds, price);
        Buy(ownFunds, ownFunds.Offer(School, Fare));
        Check(ownFunds.Export().guideAidUsed == 0 && ownFunds.Offer(School, Fare).GuideAidCents > 0,
            "un achat entièrement personnel ne consomme pas l’aide du stand");
    }

    static void CheckGesture()
    {
        var game = Career();
        game.GuideAidEnabled = true;
        game.RegisterGuideStand(Parking);
        using var gesture = new HudGesture(game);
        Check(gesture.Begin(Parking, Fare, 0, 0), "le geste peut sélectionner le devis aidé");
        gesture.Update(HudGesture.Delay + .1);
        gesture.Update(HudGesture.Delay + .6);
        Check(!gesture.Repeating && !gesture.Waiting && !game.Pending,
            "le maintien ne déclenche aucun achat aidé sans relâcher");
        Check(gesture.End(true) && game.Pending, "un relâchement confirme une seule amélioration aidée");
        Step(game);
        Check(game.LastAccepted && game.Level(Parking, Fare) == 2 && game.SpentCents == 0,
            "l’aide est consommée par le clic explicite");

        var ownFunds = Career();
        ownFunds.GuideAidEnabled = true;
        ownFunds.RegisterGuideStand(Parking);
        Fund(ownFunds, ownFunds.Offer(Parking, Fare).PriceCents);
        using var repeated = new HudGesture(ownFunds);
        Check(repeated.Begin(Parking, Fare, 0, 0), "le maintien peut démarrer sur un achat personnel");
        repeated.Update(HudGesture.Delay + .1);
        Step(ownFunds);
        repeated.Update(HudGesture.Delay + 1);
        Check(ownFunds.Level(Parking, Fare) == 2 && !ownFunds.Pending && !repeated.Repeating &&
            ownFunds.Export().guideAidUsed == 0 && ownFunds.Offer(Parking, Fare).GuideAidCents > 0,
            "une série payée s’arrête quand le devis suivant demanderait l’aide");
    }

    static void CheckEmptyWalletRoute()
    {
        GuideCue Cue(bool schoolVisited, bool liftVisited, bool officeSeen = false) =>
            WelcomeGuideFlow.Evaluate(new GuideFacts(35 * Balance.Hz, true, true, false,
                false, false, true, schoolVisited, liftVisited), true, false, officeSeen);
        Check(Cue(false, false).Stage == GuideStage.Upgrade &&
            Cue(true, false).Stage == GuideStage.FirstDescent &&
            Cue(true, true).Stage == GuideStage.NextProject &&
            Cue(true, true, true).Stage == GuideStage.Complete,
            "le trajet de l’École à l’office peut se terminer sans achat ni descente");
    }

    public static void Main()
    {
        CheckAidAndResume();
        CheckSharedHelp();
        CheckQuotedDebit();
        CheckGesture();
        CheckEmptyWalletRoute();
    }
}
