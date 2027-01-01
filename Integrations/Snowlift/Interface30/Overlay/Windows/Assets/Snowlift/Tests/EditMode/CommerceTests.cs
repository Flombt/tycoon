using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using NUnit.Framework;
using Tycoon.Commerce;
using UnityEngine;
using S=Snowlift.StationSimulation;

namespace Snowlift.Tests
{
    public sealed class CommerceTests
    {
        static S Reload(S game)
        {
            var record=ValleyRecord.Capture(game,new ValleyPreferences(),0);
            record.revision=1;
            return S.Restore(ValleyFormat.Decode(ValleyFormat.Encode(record),game.Unlimited,out _).state);
        }
        static GuestWallet Coach()
        {
            var w=new GuestWallet{ flightAt=1000 };
            for(int i=0;i<GuestWallet.FirstCoach;i++) w.MapSecond(100,true,true);
            Assert.AreEqual(VisitOffer.Coach,w.offer);
            return w;
        }
        static void BuildBusStop(S s)
        {
            s.Request(s.Offer(Facility.Parking,UpgradeAxis.BusStop));
            s.Step(S.StepSeconds);
            Assert.True(s.LastAccepted,s.LastReason);
            for (int i=0;i<Balance.BusStopTicks;i++) s.Step(S.StepSeconds);
            Assert.True(s.BusStopReady);
        }

        [Test]
        public void RewardRequiresBuiltBusStopAndRejectsLateCallback()
        {
            var s=new S(seedStation:false,unlimited:true);
            var economy=(IGameEconomy)s;
            Assert.False(economy.CoachAvailable);
            var w=new GuestWallet{flightAt=long.MaxValue};
            for(int i=0;i<900;i++) w.MapSecond(100,economy.CoachAvailable,true);
            Assert.AreEqual(VisitOffer.None,w.offer);
            var stale=Coach();
            long cash=s.CoinsCents;
            Assert.False(stale.Redeem(VisitOffer.Coach,stale.shownAt,ref cash,economy.CoachAvailable));
            Assert.Zero(stale.queue);
            stale.MapSecond(100,economy.CoachAvailable,true,false);
            Assert.AreEqual(VisitOffer.None,stale.offer);
            Assert.AreEqual(GuestWallet.Interval,stale.CooldownSecondsRemaining);
            BuildBusStop(s);
            Assert.True(economy.CoachAvailable);
            w=Coach(); long stamp=w.shownAt;
            Assert.True(w.Redeem(VisitOffer.Coach,stamp,ref cash,economy.CoachAvailable));
            Assert.AreEqual(30,w.queue);
            economy.Apply(w,cash);
            Assert.False(economy.CoachAvailable);
            Assert.False(w.Redeem(VisitOffer.Coach,stamp,ref cash,economy.CoachAvailable));
            Assert.AreEqual(30,Reload(s).Wallet.queue);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void RewardHasThirtyRealVisitorsAcrossSaveAndReload(bool full)
        {
            var s=full ? S.CreateMaximum() : new S(seed:312,unlimited:true);
            if(!full) BuildBusStop(s);
            var paid=new HashSet<long>();var returned=new HashSet<long>();var ids=new HashSet<long>();
            var w=Coach();long cash=s.CoinsCents;
            long stamp=w.shownAt;
            Assert.True(w.Redeem(VisitOffer.Coach,stamp,ref cash,((IGameEconomy)s).CoachAvailable));
            Assert.False(w.Redeem(VisitOffer.Coach,stamp,ref cash,((IGameEconomy)s).CoachAvailable));
            ((IGameEconomy)s).Apply(w,cash);
            Assert.False(s.TryCallCharter());
            s=Reload(s);
            void Track(StationEvent e)
            {
                if(!ids.Contains(e.Id)) return;
                if(e.Kind==StationEventKind.Ticket) Assert.True(paid.Add(e.Id));
                if(e.Kind==StationEventKind.Returned) Assert.True(returned.Add(e.Id));
            }
            s.Happened+=Track;
            int last=0;
            for(int i=0;i<Balance.Hz*2400;i++)
            {
                s.Step(S.StepSeconds);
                if(s.Bus?.IsCharter==true && ids.Count==0)
                {
                    foreach(int id in s.Bus.Passengers) ids.Add(id);
                    Assert.AreEqual(GuestWallet.CoachSize,ids.Count);
                    Assert.AreEqual(0,s.Wallet.queue);
                }
                if(i==17*Balance.Hz || i==44*Balance.Hz) { s=Reload(s); s.Happened+=Track; }
                if(returned.Count==GuestWallet.CoachSize && !s.CharterStopInUse) {last=i;break;}
            }
            CollectionAssert.AreEquivalent(ids,paid);
            CollectionAssert.AreEquivalent(ids,returned);
            Assert.That(last,Is.Positive);
            Assert.AreEqual(GuestWallet.CoachSize,returned.Count);
            Assert.Zero(Reload(s).Wallet.queue);
            Debug.Log($"SNOWLIFT_REWARD normal={!full} visiteurs={ids.Count} forfaits={paid.Count} retours={returned.Count} fin={last/Balance.Hz}s");
        }

        [TestCase(1)]
        [TestCase(7)]
        [TestCase(49)]
        public void LegacyFiftyUnpaidPassengersAreTransferred(int alreadyPaid)
        {
            var game = new S(seed: 234);
            game.Wallet.queue = GuestWallet.LegacyCoachSize;
            game.Step(S.StepSeconds);
            var ids = new HashSet<long>(game.Bus.Passengers.Select(v => (long)v));
            var paid = new HashSet<long>();
            game.Happened += e => {
                if (e.Kind == StationEventKind.Ticket && ids.Contains(e.Id)) Assert.True(paid.Add(e.Id));
            };
            for (int i=0;i<Balance.Hz*1800 && paid.Count<alreadyPaid;i++) game.Step(S.StepSeconds);
            Assert.AreEqual(alreadyPaid,paid.Count);
            var restarted = new S(seed: 19);
            restarted.KeepWallet(Reload(game));
            restarted = Reload(restarted);
            int remaining = GuestWallet.LegacyCoachSize-alreadyPaid;
            Assert.AreEqual(remaining,restarted.Wallet.queue);
            restarted.Step(S.StepSeconds);
            restarted = Reload(restarted);
            Assert.AreEqual(remaining,restarted.Bus.Visitors);
            Assert.IsTrue(restarted.Bus.IsCharter);
            Assert.False(restarted.TryCallCharter());
            ids = new HashSet<long>(restarted.Bus.Passengers.Select(v => (long)v));
            var extra = new HashSet<long>();
            restarted.Happened += e => {
                if (e.Kind == StationEventKind.Ticket && ids.Contains(e.Id)) Assert.True(extra.Add(e.Id));
            };
            for(int i=0;i<Balance.Hz*1800 && restarted.CharterStopInUse;i++) restarted.Step(S.StepSeconds);
            Assert.False(restarted.CharterStopInUse);
            Assert.AreEqual(GuestWallet.LegacyCoachSize,extra.Count + paid.Count);
            Assert.Zero(Reload(restarted).Wallet.queue);
        }

        [Test]
        public void NewSeasonKeepsOutstandingTicketsButNotTheDebugBus()
        {
            var initial = new S(seed: 733, unlimited: true).Export();
            initial.runs[0] = initial.seasonRuns[0] = 42;
            initial.runs[1] = initial.seasonRuns[1] = 8;
            for (int i=0;i<3;i++) initial.active[i]=initial.levels[i]=2;
            var game = S.Restore(initial);
            game.Wallet.queue=GuestWallet.LegacyCoachSize;
            game.Wallet.gems=137;
            game.Step(S.StepSeconds);
            var group = new HashSet<long>(game.Bus.Passengers.Select(v => (long)v));
            int sold=0;
            game.Happened += e => { if (e.Kind==StationEventKind.Ticket && group.Contains(e.Id)) sold++; };
            for (int i=0;i<Balance.Hz*240 && sold<8;i++) game.Step(S.StepSeconds);
            Assert.AreEqual(8,sold);
            game = Reload(game);
            var season=game.Offer(Facility.Season);
            Assert.True(season.CanBuy,season.Reason);
            game.Request(season);
            game.Step(S.StepSeconds);
            Assert.True(game.LastAccepted,game.LastReason);
            game=Reload(game);
            Assert.AreEqual(2,game.Season);
            Assert.AreEqual(137,game.Wallet.gems);
            game.Step(S.StepSeconds);
            Assert.AreEqual(GuestWallet.LegacyCoachSize-8,game.Bus.Visitors);
            var manual=new S();
            Assert.True(manual.TryCallCharter());
            var fresh=new S();
            fresh.KeepWallet(Reload(manual));
            Assert.Zero(fresh.Wallet.queue);
        }

        [TestCase(1799,0)]
        [TestCase(1800,15)]
        [TestCase(3600,25)]
        [TestCase(7200,50)]
        [TestCase(26000,50)]
        public void OnlyOneSupplementAndNoCompounding(int seconds,int price)
        {
            var s=new S();
            for(int i=0;i<120*Balance.Hz;i++) s.Step(S.StepSeconds);
            s.MarkTime(1000);
            var before=s.CoinsCents;
            long baseValue=s.ApplyAbsenceCents(1000+seconds);
            Assert.That(baseValue,Is.Positive);
            s=Reload(s);
            Assert.AreEqual(price,s.Wallet.TriplePrice);
            Assert.Zero(s.ApplyAbsenceCents(1000+seconds));
            Assert.Zero(s.ApplyAbsenceCents(999));
            if(price==0){ Assert.Zero(s.Wallet.baseCash); return; }
            s.Wallet.gems=price-1;
            var id=s.Wallet.ticket;
            long cash=s.CoinsCents;
            Assert.False(s.Wallet.Collect(id,3,ref cash));
            Assert.AreEqual(price-1,s.Wallet.gems);
            s.Wallet.gems=price;
            Assert.True(WalletTransaction.Try(s,s,(GuestWallet copy,ref long b)=>copy.Collect(id,3,ref b),()=>true));
            s=Reload(s);
            Assert.Zero(s.Wallet.gems);
            Assert.AreEqual(before+3*baseValue,s.CoinsCents);
            Assert.False(s.Wallet.Collect(id,2,ref cash));
            Assert.Zero(s.Wallet.baseCash);
        }
        [Test]
        public void OrdersAndCashCommitTogether()
        {
            var s=new S();
            s.Wallet.gems=0;
            long before=s.CoinsCents;
            bool Charge(GuestWallet w,ref long c)=>w.DeliverVerified("gems_25","txn-1");
            bool Spend(GuestWallet w,ref long c)=>w.ExchangeCash(0,200,ref c);
            Assert.False(WalletTransaction.Try(s,new S(),Charge,()=>true));
            Assert.False(WalletTransaction.Try(s,s,Charge,()=>false));
            Assert.Zero(s.Wallet.orders.Count);
            Assert.True(WalletTransaction.Try(s,s,Charge,()=>true));
            s=Reload(s);
            Assert.False(WalletTransaction.Try(s,s,Charge,()=>true));
            Assert.False(WalletTransaction.Try(s,s,Spend,()=>false));
            Assert.AreEqual(25,s.Wallet.gems);
            Assert.AreEqual(before,s.CoinsCents);
            Assert.True(WalletTransaction.Try(s,s,Spend,()=>true));
            Assert.False(WalletTransaction.Try(s,s,Spend,()=>true));
            Assert.AreEqual(before+2000,Reload(s).CoinsCents);
            Assert.Zero(s.WindowIncomeCents);
            Assert.Zero(s.EarnedCents);
            Assert.Zero(s.Wallet.gems);
            Assert.False(s.Wallet.DeliverVerified("inconnu","x"));
        }
        [Test]
        public void MigrationDoesNotMintASecondGift()
        {
            var data=new S().Export();
            data.version=16;
            data.wallet=null;
            var s=S.Restore(data);
            Assert.AreEqual(GuestWallet.Welcome,s.Wallet.gems);
            for(int i=0;i<300;i++)s.Wallet.PlayedSecond(86400+i);
            Assert.True(s.Wallet.ClaimGift());
            s=Reload(s);
            for(int i=0;i<300;i++)s.Wallet.PlayedSecond(300+i);
            Assert.False(s.Wallet.ClaimGift());
            Assert.AreEqual(15,s.Wallet.gems);
            var other=new S();
            other.KeepWallet(s);
            Assert.AreEqual(15,other.Wallet.gems);
            Assert.False(other.Wallet.ClaimGift());
        }
        [Test]
        public void SmootherHasNoReadSideEffects()
        {
            var game=new S();
            var w=game.Wallet;
            Assert.AreEqual(80,w.QuoteMinute(580,80));
            w.SampleIncome(580,80);
            for (int n=0;n<100;n++) Assert.AreEqual(180,w.QuoteMinute(580,80));
            Assert.AreEqual(110,w.QuoteMinute(110,80));
            w=Reload(game).Wallet;
            Assert.AreEqual(180,w.QuoteMinute(580,80));
            w.NewSeason();
            Assert.Zero(w.typicalMinute);
        }
        [Test]
        public void BestPendingReturnSurvivesTwoResumes()
        {
            var game=new S();
            game.Wallet.RememberReturn(1920,7200);
            long token=game.Wallet.ticket;
            var w=Reload(game).Wallet;
            w.RememberReturn(480,1800);
            Assert.AreEqual(token,w.ticket);
            Assert.AreEqual(1920,w.baseCash);
            Assert.AreEqual(50,w.TriplePrice);
            w.RememberReturn(2060,3600);
            long cash=0;
            Assert.False(w.Collect(token,2,ref cash));
            Assert.True(w.Collect(w.ticket,2,ref cash));
            Assert.AreEqual(2060,cash);
        }
        [TestCase("claim")]
        [TestCase("dismiss")]
        [TestCase("expire")]
        public void VisibleFiveMinutesAndSharedCooldownSurviveResume(string ending)
        {
            var game = new S();
            var w = game.Wallet;
            Assert.That(GuestWallet.FirstFlight, Is.InRange(24,60));
            Assert.AreEqual(300,GuestWallet.Stay);
            Assert.AreEqual(300,GuestWallet.Interval);
            for(int i=1;i<GuestWallet.FirstFlight;i++) w.MapSecond(100,true,true);
            Assert.AreEqual(VisitOffer.None,w.offer);
            w.MapSecond(100,true,true);
            Assert.AreEqual(VisitOffer.Flight,w.offer);
            Assert.AreEqual(300,w.OfferSecondsRemaining);
            long stamp=w.shownAt, before=game.CoinsCents;

            // An approaching plane or hidden offer is not an exposed offer.
            for(int i=0;i<45;i++) w.MapSecond(100,true,true,offerVisible:false);
            Assert.AreEqual(300,w.OfferSecondsRemaining);
            for(int i=0;i<299;i++) w.MapSecond(100,true,true);
            Assert.AreEqual(VisitOffer.Flight,w.offer);
            Assert.AreEqual(1,w.OfferSecondsRemaining);
            game=Reload(game); w=game.Wallet;
            Assert.AreEqual(1,w.OfferSecondsRemaining);
            Assert.AreEqual(stamp,w.shownAt);

            if(ending=="claim")
            {
                bool Claim(GuestWallet copy,ref long b)=>copy.Redeem(VisitOffer.Flight,stamp,ref b);
                Assert.False(WalletTransaction.Try(game,game,Claim,()=>false));
                Assert.AreEqual(before,game.CoinsCents);
                Assert.AreEqual(VisitOffer.Flight,game.Wallet.offer);
                Assert.AreEqual(1,game.Wallet.OfferSecondsRemaining);
                Assert.True(WalletTransaction.Try(game,game,Claim,()=>true));
                Assert.AreEqual(before+150,game.CoinsCents);
                Assert.False(WalletTransaction.Try(game,game,Claim,()=>true));
            }
            else if(ending=="dismiss")
            {
                bool Ignore(GuestWallet copy,ref long b)=>copy.Dismiss(VisitOffer.Flight,stamp);
                Assert.False(WalletTransaction.Try(game,game,Ignore,()=>false));
                Assert.AreEqual(VisitOffer.Flight,game.Wallet.offer);
                Assert.True(WalletTransaction.Try(game,game,Ignore,()=>true));
                Assert.AreEqual(before,game.CoinsCents);
            }
            else
            {
                w.MapSecond(100,true,true);
                Assert.AreEqual(before,game.CoinsCents);
            }
            w=game.Wallet;
            Assert.AreEqual(VisitOffer.None,w.offer);
            Assert.AreEqual(300,w.CooldownSecondsRemaining);
            Assert.AreEqual(w.clock+300,w.nextOfferAt);
            Assert.AreEqual(VisitOffer.Flight,w.lastOffer);

            game=Reload(game); w=game.Wallet;
            Assert.AreEqual(300,w.CooldownSecondsRemaining);
            // Neither quiet mode nor changing season can buy or reset the remaining delay.
            w.quiet=true;
            for(int i=0;i<60;i++) w.MapSecond(100,true,true);
            w.quiet=false; w.NewSeason();
            Assert.AreEqual(300,w.CooldownSecondsRemaining);
            for(int i=0;i<299;i++) w.MapSecond(100,true,true);
            Assert.AreEqual(VisitOffer.None,w.offer);
            Assert.AreEqual(1,w.CooldownSecondsRemaining);
            game=Reload(game); w=game.Wallet;
            Assert.AreEqual(1,w.CooldownSecondsRemaining);
            w.MapSecond(100,true,true);
            Assert.AreEqual(VisitOffer.Coach,w.offer);
            Assert.AreEqual(300,w.OfferSecondsRemaining);
            Assert.False(w.Dismiss(VisitOffer.Coach,stamp));
            long cash=game.CoinsCents;
            Assert.False(w.Redeem(VisitOffer.Flight,stamp,ref cash));
            Assert.AreEqual(VisitOffer.Coach,w.offer);
            Assert.True(w.Dismiss(VisitOffer.Coach,w.shownAt));
            for(int i=0;i<299;i++) w.MapSecond(100,true,true);
            Assert.AreEqual(VisitOffer.None,w.offer);
            w.MapSecond(100,true,true);
            Assert.AreEqual(VisitOffer.Flight,w.offer);
        }

        [Test]
        public void NoOfferWithoutServiceAndNoCoachWhileBusy()
        {
            var w=new GuestWallet();
            for(int i=0;i<900;i++) w.MapSecond(100,true,false);
            Assert.AreEqual(VisitOffer.None,w.offer);
            Assert.AreEqual(0,w.OfferSecondsRemaining);
            Assert.Zero(w.offerCash);
            Assert.Zero(w.queue);
            w.MapSecond(100,true,true);
            Assert.AreEqual(VisitOffer.Flight,w.offer);
            w.Dismiss();
            w.queue=GuestWallet.CoachSize;
            for(int i=0;i<300;i++) w.MapSecond(100,true,true);
            Assert.AreEqual(VisitOffer.Flight,w.offer);
            w.Dismiss();
            w.queue=0;
            for(int i=0;i<300;i++) w.MapSecond(100,true,true);
            Assert.AreEqual(VisitOffer.Coach,w.offer);
        }

        [Test]
        public void LegacyDismissalPreservesTheNewGlobalCooldown()
        {
            var game=new S();
            var old=game.Wallet;
            old.clock=120; old.shownAt=24;
            old.flightAt=540; old.coachAt=180; // 60+480 and the older minimum 180
            var w=Reload(game).Wallet;
            Assert.AreEqual(240,w.CooldownSecondsRemaining);
            for(int i=0;i<239;i++) w.MapSecond(100,true,true);
            Assert.AreEqual(VisitOffer.None,w.offer);
            Assert.AreEqual(1,w.CooldownSecondsRemaining);
            w.MapSecond(100,true,true);
            Assert.AreEqual(VisitOffer.Coach,w.offer);
        }

        [Test]
        public void BoundariesAndDismissal()
        {
            long cash=long.MaxValue;
            var w=new GuestWallet {gems=60};
            w.RememberReturn(500,3600);
            Assert.False(w.Collect(w.ticket,3,ref cash));
            Assert.False(w.ExchangeCash(0,1,ref cash));
            Assert.AreEqual(60,w.gems);
            Assert.True(w.Collect(w.ticket,1,ref cash));
            for(int i=0;i<24;i++)w.MapSecond(100,true,true);
            Assert.AreEqual(VisitOffer.Flight,w.offer);
            Assert.AreEqual(150,w.offerCash);
            long stamp=w.shownAt;
            Assert.False(w.Redeem(VisitOffer.Flight,stamp,ref cash));
            cash=0; w.Dismiss();
            Assert.False(w.Redeem(VisitOffer.Flight,stamp,ref cash));
            Assert.Zero(cash);
        }
    }
}
