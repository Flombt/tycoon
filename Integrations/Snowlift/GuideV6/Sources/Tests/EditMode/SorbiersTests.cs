using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using S=Snowlift.StationSimulation;
using static Snowlift.UpgradeAxis;

namespace Snowlift.Tests
{
    public sealed class SorbiersTests
    {
        const Facility F=Facility.Sorbiers;
        static S Station(bool max=false)
        {
            var sim=RestaurantEnduranceTests.OpenStation(1037,3,true);
            ActivityTests.Upgrade(sim,F,Primary,1);
            if(max)foreach(var axis in SorbiersLine.Axes)ActivityTests.Upgrade(sim,F,axis,Balance.MaxLevel(F,axis));
            return sim;
        }

        [Test]
        public void LockPriceAndV10()
        {
            var sim=new S(1040,unlimited:true);
            Assert.AreEqual("Ouvrir la Rouge",sim.Offer(F).Reason);
            var save=RestaurantEnduranceTests.OpenStation(1040,1,false).Export();
            save.version=10;
            save.sorbiers=null;
            save.fleet=null;
            save.coinsCents=10000000;
            sim=S.Restore(save);
            Assert.AreEqual(0,sim.Level(F));
            CollectionAssert.AreEqual(save.levels,sim.Export().levels);
            Assert.AreEqual(save.coinsCents,sim.CoinsCents);
            var quote=sim.Offer(F);
            Assert.AreEqual(100000,quote.Price);
            sim.Request(quote);
            sim.Request(quote);
            sim.Step(S.StepSeconds);
            Assert.False(sim.LastAccepted);
            Assert.AreEqual(0,sim.CoinsCents);
            Assert.AreEqual(1,sim.Level(F));
            Assert.AreEqual(12000,sim.SorbiersFare);
            Assert.AreEqual(45,SorbiersLine.Interest(sim.Activity(F)));
            for(int i=0;i<60*Balance.Hz && sim.ActiveLevel(F)==0;i++)sim.Step(S.StepSeconds);
            Assert.AreEqual(6,sim.Activity(F).Capacity);
            Assert.AreEqual(3,sim.Export().lines.Length);
            Assert.AreEqual(4,sim.Export().runs.Length);
        }

        [Test]
        public void QueueRefusesWithoutMovingVisitor()
        {
            var sim=Station();
            // Utiliser les visiteurs réels pour les six réservations.
            for(int t=0;t<3600 && sim.Visitors.Count<12;t++)sim.Step(S.StepSeconds);
            int reserved=0;
            foreach(var v in sim.Visitors)
            {
                v.state=S.VisitState.Activity;v.attraction=F;v.rideStage=S.RideStage.Waiting;
                if(++reserved==6)break;
            }
            Assert.AreEqual(6,reserved);
            for(int i=1;i<100 && sim.Activity(F).lost==0;i++)
            {
                var visitor=new S.Visitor{id=i,trail=0,state=S.VisitState.Skiing};
                Assert.False(sim.TrySorbiers(visitor));
                Assert.AreEqual(S.VisitState.Skiing,visitor.State);
            }
            Assert.AreEqual(1,sim.Activity(F).lost);
        }

        [Test]
        public void JourneyPaymentMergeAndSave()
        {
            var sim=Station();
            var sold=new HashSet<int>();
            var descents=new HashSet<int>();
            var stages=new HashSet<S.RideStage>();
            var seats=new HashSet<int>();
            void Observe(StationEvent e)
            {
                if(e.Kind==StationEventKind.ActivityTicket && e.Facility==F)
                {
                    Assert.True(sold.Add((int)e.Id));
                    Assert.AreEqual(12000,e.AmountCents);
                }
                if(e.Kind==StationEventKind.Descent)Assert.True(descents.Add((int)e.Id));
            }
            sim.Happened+=Observe;
            for(int t=0;t<Balance.Hz*600;t++)
            {
                int blue=sim.Runs(1);
                int normal=0;
                foreach(var v in sim.Visitors)if(v.IsSkiing && v.trail==1 && v.attraction!=F)normal++;
                sim.Step(S.StepSeconds);
                if(normal==0)Assert.AreEqual(blue,sim.Runs(1));
                seats.Clear();
                bool resume=false;
                foreach(var c in sim.RedCars)if(!c.AtBase && !c.AtPeak && c.Door!=0)Assert.Fail("Porte en ligne");
                foreach(var g in sim.Visitors)
                {
                    if(g.attraction!=F)continue;
                    if(g.rideStage==S.RideStage.Ascent)
                    {
                        if(g.linePlace>=sim.RedCars[g.course].Capacity || !seats.Add(g.course*10+g.linePlace))Assert.Fail("Place occupée");
                        if(!sold.Contains(g.Id))Assert.Fail("Montée sans paiement");
                        if(sim.RedCars[g.course].phase<.35)continue;
                    }
                    if(g.rideStage==S.RideStage.Joining && g.Trail!=1)Assert.Fail("Jonction absente");
                    if(g.rideStage is S.RideStage.Ascent or S.RideStage.Down or S.RideStage.Joining)
                        resume|=stages.Add(g.rideStage);
                }
                if(resume)
                {
                    var copy=S.Restore(JsonUtility.FromJson<StationSave>(JsonUtility.ToJson(sim.Export())));
                    foreach(var g in sim.Visitors)if(g.attraction==F)
                        Assert.Less(Vector3.Distance(g.Position,copy.FindVisitor(g.Id).Position),.001f);
                    sim=copy;
                    sim.Happened+=Observe;
                }
                if(sim.Activity(F).completed>=3)break;
            }
            Assert.AreEqual(3,stages.Count);
            Assert.GreaterOrEqual(sim.Activity(F).completed,3);
            Assert.AreEqual(sold.Count,sim.Activity(F).sold);
        }

        [Test]
        public void StylesAndStationUpgrades()
        {
            var sim=Station();
            long before=sim.SpentCents;
            Assert.True(sim.SelectPaint(1));
            Assert.True(sim.SelectPaint(1));
            Assert.True(sim.SelectPaint(7));
            Assert.AreEqual(before+550000,sim.SpentCents);
            sim.ToggleMix();
            sim=S.Restore(sim.Export());
            Assert.True(sim.MixedPaint);
            Assert.AreEqual(0,sim.CarPaint(0));
            Assert.AreEqual(1,sim.CarPaint(1));
            Assert.AreEqual(7,sim.CarPaint(2));
            Assert.AreEqual(0,sim.CarPaint(3));
            Assert.Less(Math.Abs(SorbiersLine.Merge-18),2);
            float plan=0;
            var points=DomainLayout.SorbiersRun.Points;
            for(int i=1;i<points.Count;i++)plan+=Vector3.ProjectOnPlane(points[i]-points[i-1],Vector3.up).magnitude;
            Assert.Less(Math.Abs(plan-101),3);
            TestContext.WriteLine($"Parcours {plan:F2} m en plan et {DomainLayout.SorbiersRun.Length:F2} m sur neige, jonction à {SorbiersLine.Merge:F2} m");
            var prior=new Vector3[10];
            for(int i=0;i<3;i++)sim.RedCars[i].Pose(out prior[i],out _);
            sim.Request(sim.Offer(F,CabinCount));
            for(int t=0;t<310*Balance.Hz;t++)
            {
                int n=sim.RedCars.Count;
                sim.Step(S.StepSeconds);
                if(sim.RedCars.Count>n)Assert.True(sim.RedCars[n].AtBase);
                for(int i=0;i<sim.RedCars.Count;i++)
                {
                    sim.RedCars[i].Pose(out var pos,out _);
                    if(i<n && Vector3.Distance(prior[i],pos)>.16f)Assert.Fail("Déplacement instantané");
                    prior[i]=pos;
                }
            }
            Assert.AreEqual(4,sim.RedCars.Count);
        }

        [Test]
        public void ReferenceStationsRoundTrip()
        {
            string[] args=Environment.GetCommandLineArgs();
            int output=Array.IndexOf(args,"-sorbiersSamples");
            for(int n=0;n<=3;n++)
            {
                var sim=RestaurantEnduranceTests.OpenStation(1037,3,true);
                var state=sim.Export();
                state.coinsCents=60000000;
                sim=S.Restore(state);
                if(n>0)
                {
                    ActivityTests.Upgrade(sim,F,Primary,1);
                    foreach(var axis in SorbiersLine.Axes)
                    {
                        if(axis==Primary)continue;
                        ActivityTests.Upgrade(sim,F,axis,Balance.MaxLevel(F,axis)==3?n:n*2-1);
                    }
                    int frames=0;
                    while(++frames<Balance.Hz*480)
                    {
                        sim.Step(S.StepSeconds);
                        if(frames<Balance.Hz*165 || frames%10!=0 || sim.RedCars.Count<SorbiersLine.Cars(sim.Activity(F).count))continue;
                        bool ready=false;
                        foreach(var g in sim.Visitors)
                            if(g.attraction==F && g.rideStage==S.RideStage.Down && g.along>72)ready=true;
                        if(ready)break;
                    }
                    Assert.AreEqual(SorbiersLine.Cars(sim.Activity(F).count),sim.RedCars.Count);
                }
                var save=JsonUtility.ToJson(sim.Export());
                Assert.AreEqual(sim.CoinsCents,S.Restore(JsonUtility.FromJson<StationSave>(save)).CoinsCents);
                if(output>=0)
                {
                    string dir=System.IO.Path.Combine(args[output+1],"N"+n);
                    System.IO.Directory.CreateDirectory(dir);
                    System.IO.File.WriteAllText(System.IO.Path.Combine(dir,"Station.json"),save);
                }
            }
        }

        [Test]
        public void FullCabinBoardsOnceAndLeavesTheNextGuestOnThePlatform()
        {
            var sim=Station();
            for(int t=0;t<6000 && sim.Visitors.Count<8;t++)sim.Step(S.StepSeconds);
            Assert.GreaterOrEqual(sim.Visitors.Count,8);
            for(int i=0;i<8;i++)
            {
                var g=sim.Visitors[i];
                g.state=S.VisitState.Activity;
                g.rideStage=S.RideStage.Platform;
                g.attraction=F;
                // Les visiteurs déplacés sur le quai n'ont plus de chemin
                // d'accès à terminer en sortant du guichet.
                g.route=Array.Empty<Vector3>();g.waypoint=0;
                g.position=SorbiersLine.Dock;
                g.rank=i+1;
            }
            sim.RedCars[0].phase=.015;
            for(int t=0;t<6*Balance.Hz;t++)sim.Step(S.StepSeconds);
            int aboard=0,waiting=0;
            var seats=new HashSet<int>();
            foreach(var g in sim.Visitors)if(g.attraction==F)
            {
                if(g.rideStage==S.RideStage.Ascent)
                {
                    Assert.True(seats.Add(g.linePlace));
                    aboard++;
                }
                if(g.rideStage==S.RideStage.Platform)waiting++;
            }
            Assert.AreEqual(6,aboard);
            Assert.AreEqual(2,waiting);
            Assert.AreEqual(0,sim.RedCars[0].Door);
        }

        [Test]
        public void TenCarsStayClearInBothStations()
        {
            var car=new SorbiersCar{size=3};
            var next=new SorbiersCar{size=3};
            for(int i=0;i<2200;i++)
            {
                car.phase=i*.001;
                next.phase=(car.phase+.22)%2.2;
                car.Pose(out var p,out var q);
                next.Pose(out var other,out var heading);
                var a=q*Vector3.right;var b=q*Vector3.forward;
                var c=heading*Vector3.right;var d=heading*Vector3.forward;
                bool Apart(Vector3 axis)
                {
                    float Extent(Vector3 x,Vector3 z)=>1.66f*Mathf.Abs(Vector3.Dot(axis,x))+1.26f*Mathf.Abs(Vector3.Dot(axis,z));
                    return Mathf.Abs(Vector3.Dot(other-p,axis))>Extent(a,b)+Extent(c,d);
                }
                if(!Apart(a) && !Apart(b) && !Apart(c) && !Apart(d))Assert.Fail($"Cabines en conflit à {car.phase}");
            }
        }

        [Test,Category("Endurance"),Timeout(600000)]
        public void FiveHoursAtCapacity()
        {
            var sim=Station(true);
            Assert.AreEqual(89,SorbiersLine.Interest(sim.Activity(F)));
            Assert.AreEqual(29250,sim.SorbiersFare);
            var track=new Dictionary<int,(Vector3 p,int time)>();
            for(int t=0;t<18000*Balance.Hz;t++)
            {
                sim.Step(S.StepSeconds);
                if(t%Balance.Hz!=0)continue;
                foreach(var v in sim.Visitors)
                {
                    if(!v.Visible){track.Remove(v.Id);continue;}
                    if(!track.TryGetValue(v.Id,out var last) || (v.Position-last.p).sqrMagnitude>.0001f)
                        track[v.Id]=(v.Position,t);
                    else if(t-last.time>=300*Balance.Hz)Assert.Fail($"Visiteur {v.Id} bloqué à {t} {v.State} {v.rideStage} {v.Position}");
                }
            }
            sim.ArrivalsEnabled=false;
            for(int t=0;t<1800*Balance.Hz && sim.Visitors.Count!=0;t++)sim.Step(S.StepSeconds);
            Assert.Zero(sim.Visitors.Count);
            Assert.AreEqual(10,sim.RedCars.Count);
            Assert.Greater(sim.Activity(F).sold,0);
            Assert.AreEqual(sim.Activity(F).sold,sim.Activity(F).completed);
            TestContext.WriteLine($"5 h, {sim.Activity(F).completed} passages terminés");
        }
    }
}
