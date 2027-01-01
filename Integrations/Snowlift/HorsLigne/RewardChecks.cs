using System;
using Tycoon.Commerce;
class RewardChecks
{
    static void Check(bool value,string label) { if(!value)throw new Exception(label);Console.WriteLine("PASS "+label); }
    static void Advance(GuestWallet w,int seconds,bool visible=true,bool ready=true,bool coach=true)
    { for(int i=0;i<seconds;i++)w.MapSecond(100,coach,ready,visible); }
    static void Main()
    {
        var w=new GuestWallet(); Advance(w,GuestWallet.FirstFlight-1);
        Check(w.offer==VisitOffer.None,"no early offer"); Advance(w,1);
        Check(w.offer==VisitOffer.Flight && w.OfferSecondsRemaining==300 && w.offerCash==150,"first reward 300 seconds");
        Advance(w,600,false); Check(w.OfferSecondsRemaining==300,"hidden reward does not expire");
        Advance(w,299); Check(w.OfferSecondsRemaining==1,"available through second 299");
        w=w.Copy(); w.Validate(); Advance(w,1);
        Check(w.offer==VisitOffer.None && w.CooldownSecondsRemaining==300,"expiry starts global cooldown");
        Advance(w,299); Check(w.offer==VisitOffer.None && w.CooldownSecondsRemaining==1,"no intervening alternative");
        Advance(w,1); Check(w.offer==VisitOffer.Coach && w.OfferSecondsRemaining==300,"alternate real bus after cooldown");
        long cash=100; long stamp=w.shownAt;
        Check(!w.Redeem(VisitOffer.Coach,stamp,ref cash,false) && w.queue==0,"locked or stale callback cannot redeem");
        Check(w.Redeem(VisitOffer.Coach,stamp,ref cash,true) && w.queue==30 && !w.Redeem(VisitOffer.Coach,stamp,ref cash,true),"30 visitors once only");
        w=w.Copy(); w.Validate(); Advance(w,299);
        Check(w.offer==VisitOffer.None && w.CooldownSecondsRemaining==1,"saved cooldown after successful claim");
        Advance(w,1); Check(w.offer==VisitOffer.Flight && !w.Dismiss(VisitOffer.Coach,stamp),"flight and stale callback protected");
        stamp=w.shownAt; Check(w.Dismiss(VisitOffer.Flight,stamp) && w.CooldownSecondsRemaining==300,"dismissed reward starts cooldown");
        w=new GuestWallet(); Advance(w,1000,true,false);
        Check(w.offer==VisitOffer.None,"offline unavailable provider offers nothing");
        w=new GuestWallet{flightAt=long.MaxValue}; Advance(w,1000,coach:false);
        Check(w.offer==VisitOffer.None,"locked bus never offered");
        Advance(w,1,coach:true); Check(w.offer==VisitOffer.Coach,"unlocked bus offered");
        stamp=w.shownAt; Advance(w,1,visible:false,coach:false);
        Check(w.offer==VisitOffer.None && !w.Redeem(VisitOffer.Coach,stamp,ref cash,true),"lost eligibility invalidates old button");
        w=new GuestWallet{queue=GuestWallet.LegacyCoachSize}; w.Validate();
        Check(w.Copy().queue==50,"previous durable 50-person queue preserved");
        w=new GuestWallet{clock=100,shownAt=24,flightAt=504,coachAt=180}; Advance(w,1);
        Check(w.CooldownSecondsRemaining==223 && w.offer==VisitOffer.None,"old cooldown migration");
    }
}
