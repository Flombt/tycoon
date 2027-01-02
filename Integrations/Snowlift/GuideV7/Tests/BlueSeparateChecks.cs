using System;
using System.IO;
using Snowlift;
using S = Snowlift.StationSimulation;

// Standalone managed test runner. Compiled with Snowlift runtime sources.
internal static class BlueSeparateChecks
{
    static int checks;
    static void Check(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        checks++;
        Console.WriteLine("PASS " + name);
    }

    static S Empty(long funds = 534000, bool trial = false, Balance balance = null)
    {
        var state = new S(seedStation: false, unlimited: trial, balance: balance)
            { ArrivalsEnabled = false }.Export();
        state.coinsCents = trial ? 0 : funds;
        return S.Restore(state, balance);
    }

    static void Step(S game, int n = 1)
    {
        for (int i = 0; i < n; i++) game.Step(S.StepSeconds);
    }

    static void Wait(S game, Func<bool> test, int ticks = 12000)
    {
        while (!test() && ticks-- > 0) Step(game);
        if (!test()) throw new Exception("Timeout at tick " + game.Tick);
    }

    static void Buy(S game, Facility f, int expectedPrice, bool finish = true)
    {
        var offer = game.Offer(f);
        if (!offer.CanBuy || offer.PriceCents != expectedPrice)
            throw new Exception(f + " price/refusal: " + offer.PriceCents + " " + offer.Reason);
        long funds = game.CoinsCents, spent = game.SpentCents;
        game.Request(offer);
        Step(game);
        if (!game.LastAccepted || game.Level(f) != offer.Target ||
            !game.Unlimited && (game.CoinsCents != funds - expectedPrice || game.SpentCents != spent + expectedPrice))
            throw new Exception("Purchase accounting: " + f);
        if (finish) Wait(game, () => game.ActiveLevel(f) == offer.Target, 150);
    }

    static void Purchases()
    {
        var game = Empty();
        Check(game.Offer(Facility.Blue).PriceCents == 184000 &&
            game.Offer(Facility.Pisteurs).PriceCents == 50000 &&
            game.Offer(Facility.SpruceTow).PriceCents == 300000, "separate exact prices");
        Check(!game.RouteOpen(1) && game.Offer(Facility.Pisteurs).CanBuy &&
            !game.Offer(Facility.SpruceTow).CanBuy, "post independent; tow requires Blue");
        Check(!Empty(trial:true).Offer(Facility.SpruceTow).CanBuy,
            "no prerequisite bypass for unlimited mode");
        Buy(game, Facility.Blue, 184000, false);
        Check(!game.RouteOpen(1) && !game.Offer(Facility.SpruceTow).CanBuy &&
            game.Level(Facility.Pisteurs)==0 && game.Level(Facility.SpruceTow)==0, "Blue payment does not buy either project");
        Wait(game, () => game.RouteOpen(1), 100);
        Check(game.RouteOpen(1) && !game.LinkAvailable && !game.LoopRunning && game.LoopClock==0,
            "Blue operates normally with no extra tow and no post");
        Buy(game, Facility.Pisteurs, 50000, false);
        Check(game.Level(Facility.Pisteurs)==1 && game.ActiveLevel(Facility.Pisteurs)==0 &&
            game.Remaining(Facility.Pisteurs)>0 && game.Level(Facility.SpruceTow)==0, "post is separate construction");
        Step(game, 10);
        game = S.Restore(game.Export());
        Check(game.Progress(Facility.Pisteurs)>0 && game.Progress(Facility.Pisteurs)<1 &&
            game.SpentCents==234000 && !game.Upgraded, "save resumes post without payment or upgrade claim");
        Wait(game, () => game.ActiveLevel(Facility.Pisteurs)==1, 150);
        Check(game.ActiveLevel(Facility.Pisteurs)==1 && !game.LoopRunning, "post opens without tow");
        Buy(game, Facility.SpruceTow, 300000, false);
        Check(game.CoinsCents==0 && game.SpentCents==534000 && game.ActiveLevel(Facility.SpruceTow)==0 &&
            !game.LoopRunning, "tow charges independent exact balance and waits for construction");
        long due=game.Export().spruceTow.end;
        game=S.Restore(game.Export());
        Wait(game, () => game.ActiveLevel(Facility.SpruceTow)==1, 150);
        Check(game.Tick==due && game.LoopRunning && game.LinkAvailable && game.SpentCents==534000,
            "tow relaunch completes original deadline with no duplicate payment");
        Check(!game.Offer(Facility.Pisteurs).CanBuy && !game.Offer(Facility.SpruceTow).CanBuy &&
            !game.Offer(Facility.SpruceTow, UpgradeAxis.Speed).CanBuy, "no second purchase or unsupported axes");
        var postOnly=Empty(50000);
        Buy(postOnly, Facility.Pisteurs, 50000);
        Check(postOnly.ActiveLevel(Facility.Pisteurs)==1 && !postOnly.RouteOpen(1) &&
            postOnly.Level(Facility.SpruceTow)==0, "post can open before Blue");
        Check(!Empty(49999).Offer(Facility.Pisteurs).CanBuy, "exact insufficient-funds boundary");
        Check(new Balance().PriceCents(Facility.Lessons, UpgradeAxis.Primary, 0)==158000 &&
            new Balance().PriceCents(Facility.Tow, UpgradeAxis.Primary, 0)==1400000, "alpine construction quotes");
    }

    static StationSave Legacy(S game)
    {
        var old = game.Export();
        old.version=18;
        old.pisteurs=default;
        old.spruceTow=default;
        return old;
    }

    static void Migrations()
    {
        var virgin=S.Restore(Legacy(Empty()));
        Check(virgin.Level(Facility.Blue)==0 && virgin.Level(Facility.Pisteurs)==0 &&
            virgin.Level(Facility.SpruceTow)==0 && virgin.Export().version==StationSave.CurrentVersion, "unopened V18 has no free purchases");
        var game=Empty();
        Buy(game, Facility.Blue, 184000, false);
        var paid=S.Restore(Legacy(game));
        Check(paid.Level(Facility.Pisteurs)==1 && paid.Level(Facility.SpruceTow)==1 &&
            paid.ActiveLevel(Facility.Pisteurs)==0 && paid.ActiveLevel(Facility.SpruceTow)==0 &&
            paid.SpentCents==184000, "legacy pending bundle ownership preserved without new charge");
        Wait(paid, () => paid.RouteOpen(1), 100);
        Check(paid.ActiveLevel(Facility.Pisteurs)==1 && paid.ActiveLevel(Facility.SpruceTow)==1 &&
            paid.LoopRunning, "legacy pending bundle activates together at historic deadline");
        Wait(game, () => game.RouteOpen(1), 100);
        var opened=S.Restore(Legacy(game));
        Check(opened.LoopRunning && opened.ActiveLevel(Facility.Pisteurs)==1 &&
            opened.CoinsCents==game.CoinsCents && !opened.Upgraded, "legacy opened Blue includes two already-paid projects");
        var impossible=Empty().Export();
        impossible.spruceTow=new StationSave.MountainProject{paid=1,active=1};
        bool rejected=false;
        try { S.Restore(impossible); } catch(InvalidDataException) { rejected=true; }
        Check(rejected, "current archive rejects tow without Blue");
        // Season changes preserve paid mountain construction like the trails.
        var season=opened.Export();
        season.seasonRuns[0]=season.runs[0]=42;
        season.seasonRuns[1]=season.runs[1]=8;
        for (int i=0;i<3;i++) season.active[i]=season.levels[i]=2;
        season.coinsCents=100000000;
        var advanced=S.Restore(season);
        var next=advanced.Offer(Facility.Season);
        if(!next.CanBuy)throw new Exception(next.Reason);
        advanced.Request(next);
        Step(advanced);
        Check(advanced.Season==2 && advanced.ActiveLevel(Facility.Blue)==1 &&
            advanced.ActiveLevel(Facility.Pisteurs)==1 && advanced.ActiveLevel(Facility.SpruceTow)==1,
            "season change preserves independent paid mountain works");
    }

    static void Ski()
    {
        var balance=new Balance{trailWeight=new[]{0,1,0,0}};
        var game=Empty(balance:balance);
        Buy(game, Facility.Blue, 184000);
        int paid=0;
        game.Happened+=e=>{if(e.Kind==StationEventKind.Descent && e.Facility==Facility.Blue)paid++;};
        if(game.DispatchGroup(true)<=0)throw new Exception("No test skier");
        Wait(game, () => game.Runs(1)>0);
        Check(game.Runs(1)==1 && paid==1 && game.LoopGuests==0 && game.ExtraRuns==0 && game.LoopClock==0 &&
            game.ActiveLevel(Facility.Pisteurs)==0, "real Blue descent completes through Turquoise with no tow or post");
        var linked=Empty(trial:true,balance:balance);
        Buy(linked, Facility.Blue,184000);
        Buy(linked, Facility.SpruceTow,300000);
        if(linked.DispatchGroup(true)<=0)throw new Exception("No linked test skier");
        Wait(linked, ()=>linked.LoopRiders>0);
        long clock=linked.LoopClock;
        int riders=linked.LoopRiders;
        var resumed=S.Restore(Legacy(linked),balance);
        Check(resumed.LoopClock==clock && resumed.LoopRiders==riders && resumed.LoopRunning &&
            resumed.ActiveLevel(Facility.Pisteurs)==1, "legacy riders and cable clock preserved in migration");
        Wait(resumed, ()=>resumed.ExtraRuns>0);
        Check(resumed.Runs(1)==1 && resumed.ExtraRuns==1 && resumed.SpentCents==0,
            "migrated rider completes previously reserved loop without second charge");
    }

    static readonly (Facility project, int coins)[] ProjectPrices = {
        (Facility.Pisteurs,500), (Facility.Carpet,710), (Facility.Lessons,1580),
        (Facility.Blue,1840), (Facility.Rope,2060), (Facility.Restaurant,2380),
        (Facility.SpruceTow,3000), (Facility.Luge,4160), (Facility.Tow,14000),
        (Facility.Red,14100), (Facility.Snowpark,22800), (Facility.Sorbiers,35200),
        (Facility.Black,48600), (Facility.Pool,65000)
    };

    static void Catalogue()
    {
        var balance = new Balance();
        var game=Empty(10000);
        var trial=Empty(trial:true);
        var seen=new System.Collections.Generic.HashSet<Facility>();
        var icons=new System.Collections.Generic.HashSet<HudSymbol>();
        int last=0;
        foreach(var p in ProjectPrices)
        {
            var offer=new HudOfficeOffer(game,p.project,19);
            var free=new HudOfficeOffer(trial,p.project,19);
            Check(p.coins>last && seen.Add(p.project) && icons.Add(ValleyHud.ProjectSymbol(p.project)) &&
                balance.PriceCents(p.project,UpgradeAxis.Primary,0)==100*p.coins &&
                offer.Cost==HudText.Cents(100*p.coins) && free.Cost==offer.Cost &&
                Math.Abs(offer.Funding-100f/p.coins)<.00001f && free.Funding==1f,
                "catalogue increasing distinct project and price/finance "+p.project);
            last=p.coins;
        }
        Check(seen.Count==14 && icons.Count==14 && Array.TrueForAll(HudOfficeOffer.Projects,seen.Contains),
            "catalogue is complete; each project has a unique icon");
        var fifty=Empty(25000);
        var half = new HudOfficeOffer(fifty,Facility.Pisteurs,19);
        Check(half.Insufficient && !half.Available && Math.Abs(half.Funding-.5f)<.001f,
            "exact half-funded project is unaffordable");
        var paid=Empty(50000);
        var ready=new HudOfficeOffer(paid,Facility.Pisteurs,19);
        Check(ready.Available && ready.Funding==1f,"full funding permits exact purchase");
        Buy(paid,Facility.Pisteurs,50000);
        Check(new HudOfficeOffer(paid,Facility.Pisteurs,19).Open && paid.CoinsCents==0,
            "funded project opens with exact debit");
    }

    // Real simulation yields, no real-time shortcuts or gifts. The trials establish
    // representative income rates after building and investment tiers, not a proof
    // of the exact time needed to bankroll a full career from zero.
    static void IncomeTrajectory()
    {
        S game=S.NewProfile(false);
        long start=game.EarnedCents;
        Step(game,10*60*Balance.Hz);
        double early=(game.EarnedCents-start)/1000d;
        Check(early>0,"career generates income without boosts");
        Console.WriteLine($"INCOME initial {early:F1} coins/min; Blue gross funding {1500/early:F1} minutes");
        var peak=S.CreateMaximum();
        // CreateMaximum has already run 90 seconds of real simulation. Stop here,
        // before Sorbiers passengers need native Unity rotations in the standalone runner.
        double max=peak.IncomePerMinute;
        Check(max>early,"developed station income exceeds opening");
        Console.WriteLine($"INCOME maximum snapshot 90s {max:F1} coins/min; equivalents Black {250000/max:F1}, Tow {450000/max:F1}, Bains {800000/max:F1} minutes");
    }

    static void Main()
    {
        Purchases();
        Migrations();
        Ski();
        Catalogue();
        IncomeTrajectory();
        var maximum=S.CreateMaximum();
        Check(maximum.ActiveLevel(Facility.Pisteurs)==1 && maximum.ActiveLevel(Facility.SpruceTow)==1 &&
            maximum.ActiveLevel(Facility.Blue)==1 && maximum.SpentCents==0, "maximum includes separate projects");
        Console.WriteLine("Blue separate: " + checks + " checks passed.");
    }
}