using System;
using Snowlift;
using S=Snowlift.StationSimulation;

internal static class WelcomeGuideSimChecks
{
    static int checks;
    static void Check(bool value,string label)
    {
        if(!value) throw new Exception(label);
        checks++; Console.WriteLine("PASS "+label);
    }
    static GuideCue Cue(S game,bool started=true,bool skipped=false,bool office=false)
    {
        var facts=new GuideFacts(game.Tick,game.Parked>0||game.Arrived>0,
            game.Admitted>0,game.Upgraded || game.SpentCents>0,game.Descents>0,game.Level(Facility.Blue)>0,!game.Unlimited);
        return WelcomeGuideFlow.Evaluate(facts,started,skipped,office);
    }
    static void Main()
    {
        var game=S.NewProfile(false);
        Check(game.Tick==0 && game.CoinsCents==10000 && game.Cars.Count==0 && game.Visitors.Count==0,"real career starts empty with 100 pieces");
        Check(Cue(game,false).Stage==GuideStage.Welcome && Cue(game).Stage==GuideStage.Arrival,"welcome and arrival on real career");
        var offer=game.Offer(Facility.School,UpgradeAxis.Slalom);
        Check(offer.CanBuy && offer.PriceCents==1200 && offer.Level==1 && game.SlalomCount(0)==0,"optional slalom still affordable, exact price and no preinstalled marker");
        for(int i=0;i<20;i++) Cue(game);
        Check(game.CoinsCents==10000 && !game.Upgraded && game.SpentCents==0,"consulting guide never changes money or purchases");
        while(game.Admitted==0 && game.Tick<25*Balance.Hz) game.Step(S.StepSeconds);
        Check(game.Admitted>0 && Cue(game).Stage==GuideStage.Upgrade,"actual first ticket triggers upgrade cue at tick "+game.Tick);
        long spent=game.SpentCents;
        offer=game.Offer(Facility.School,UpgradeAxis.Slalom);
        long id=game.Request(offer); game.Step(S.StepSeconds);
        Check(id>0 && game.LastAccepted && game.LastCommand==id && game.SpentCents==spent+1200 && game.Upgraded,"only explicit purchase charges exactly 12 pieces");
        while(game.SlalomCount(0)==0 && game.Tick<120*Balance.Hz)game.Step(S.StepSeconds);
        Check(game.SlalomCount(0)==1,"slalom is installed in simulation");
        Check(Cue(game).Stage==GuideStage.FirstDescent,"actual upgrade unlocks lift prompt");
        while(game.Descents==0 && game.Tick<150*Balance.Hz)game.Step(S.StepSeconds);
        Check(game.Descents>0 && Cue(game).Stage==GuideStage.NextProject,"actual descent unlocks project cue at tick "+game.Tick);
        Check(Cue(game,office:true).Stage==GuideStage.Complete,"office visited completes the tour");
        Check(!Cue(game,skipped:true).Visible,"natural completion remains persisted after purchase and descent");
        var alternative=S.NewProfile(false);
        var ticket=alternative.Offer(Facility.Tickets,UpgradeAxis.Speed,StationLayout.GateIndex(0));
        Check(ticket.CanBuy,"a different first upgrade is available");
        var otherId=alternative.Request(ticket); alternative.Step(S.StepSeconds);
        Check(otherId>0&&alternative.LastAccepted&&alternative.SpentCents==ticket.PriceCents&&
            alternative.Level(Facility.School,UpgradeAxis.Slalom)==1&&Cue(alternative).Stage==GuideStage.FirstDescent,
            "a ticket-speed upgrade advances the guide without buying the slalom");
        var trial=S.NewProfile(true); Check(!Cue(trial).Visible,"unlimited profile excluded");
        var prefs=new ValleyPreferences(){guideFlags=11,guideStartTick=700};
        var copy=prefs.Copy(); Check(copy.guideFlags==11&&copy.guideStartTick==700,"profile preference copy preserves guide state");
        Console.WriteLine("Live simulation checks: "+checks+" passed.");
    }
}
