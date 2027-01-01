using System;
using Snowlift;
using Tycoon.Commerce;
class BusUnlockChecks
{
    static void Check(bool value,string label) { if(!value)throw new Exception(label);Console.WriteLine("PASS "+label); }
    static GuestWallet Coach() {
        var w=new GuestWallet{flightAt=long.MaxValue};
        for(int i=0;i<GuestWallet.FirstCoach;i++) w.MapSecond(100,true,true);
        return w;
    }
    static void Main() {
        var s=new StationSimulation(seedStation:false,unlimited:true){ArrivalsEnabled=false};
        var owner=(IGameEconomy)s; long cash=s.CoinsCents;
        Check(!owner.CoachAvailable,"new profile reward locked");
        var w=Coach(); Check(!w.Redeem(VisitOffer.Coach,w.shownAt,ref cash,owner.CoachAvailable),"locked callback refuses");
        s.Request(s.Offer(Facility.Parking,UpgradeAxis.BusStop));
        s.Step(StationSimulation.StepSeconds);
        Check(s.LastAccepted && !s.BusStopReady && !owner.CoachAvailable,"actual bus stop purchased, construction locked");
        for(int i=0;i<Balance.BusStopTicks;i++) s.Step(StationSimulation.StepSeconds);
        Check(s.BusStopReady && owner.CoachAvailable,"built bus stop enables offer");
        Check(w.Redeem(VisitOffer.Coach,w.shownAt,ref cash,owner.CoachAvailable) && w.queue==30,"reward reserves thirty");
        owner.Apply(w,cash);
        Check(!owner.CoachAvailable && !s.TryCallCharter(),"reserved group blocks overlap");
        s=StationSimulation.Restore(s.Export());
        Check(s.Wallet.queue==30,"queued new reward survives restore");
        s.Step(StationSimulation.StepSeconds);
        s=StationSimulation.Restore(s.Export());
        Check(s.Bus.Visitors==30 && s.Bus.IsCharter && s.Wallet.queue==0,"actual new coach with thirty passengers restores");
        var old=new StationSimulation(seedStation:false,unlimited:true){ArrivalsEnabled=false};
        old.Wallet.queue=50;
        old=StationSimulation.Restore(old.Export());
        Check(old.Wallet.queue==50 && !((IGameEconomy)old).CoachAvailable,"historical queue fifty restores locked");
        old.Step(StationSimulation.StepSeconds); old=StationSimulation.Restore(old.Export());
        Check(old.Bus.IsCharter && old.Bus.Visitors==50,"historical fifty starts and restores without added unlock");
        var manual=new StationSimulation(seedStation:false,unlimited:true){ArrivalsEnabled=false};
        Check(manual.TryCallCharter(),"manual historical charter remains separate");
        manual=StationSimulation.Restore(manual.Export());
        Check(manual.Bus.IsCharter && manual.Bus.Visitors==200,"manual two hundred restores");
    }
}
