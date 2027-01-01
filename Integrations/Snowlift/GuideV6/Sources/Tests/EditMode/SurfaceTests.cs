using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using S=Snowlift.StationSimulation;
using static Snowlift.Facility;
using static Snowlift.UpgradeAxis;

namespace Snowlift.Tests
{
    public sealed class SurfaceTests
    {
        static void Step(S s,int ticks=1){while(ticks-->0)s.Step(S.StepSeconds);}
        static S Reload(S s)
        {
            var record=ValleyRecord.Capture(s,new ValleyPreferences(),0);
            record.revision=1;
            var copy=ValleyFormat.Decode(ValleyFormat.Encode(record),s.Unlimited,out bool migrated);
            Assert.False(migrated);
            return S.Restore(copy.state);
        }

        [Test]
        public void DoubleRopeKeepsBothHandlesOutsideTheCable()
        {
            var rope = SurfaceLine.Get(Rope,5);
            Assert.AreEqual(2,rope.Handles);
            Assert.AreEqual(68,rope.capacity);
            for (int lane = 0; lane < rope.lanes.Length; lane++)
            {
                for (float z=rope.board; z<rope.release; z+=.2f)
                {
                    var first = rope.Rider(lane,0,rope.RiderZ(z));
                    var second = rope.Rider(lane,1,rope.RiderZ(z));
                    Assert.AreEqual(first.x,second.x);
                }
            }
            float length = 2*rope.halfLoop;
            for (int tick=0; tick<2*Balance.Hz*length/rope.speed; tick++)
            {
                float a = rope.Phase(tick,0);
                float b = rope.Phase(tick,0,1);
                Assert.That(Mathf.Repeat(b-a,length), Is.EqualTo(rope.gap*.5f).Within(.0001f));
                for (int side = 0; side < rope.Handles; side++)
                {
                    float grip = rope.Phase(tick, rope.AtBoard(tick,side),side);
                    Assert.That(grip,Is.InRange(rope.board-.001f,rope.board+rope.gap+.001f));
                }
            }
        }

        [Test]
        public void LegacyAndLocks()
        {
            var save=new S(seedStation:false).Export();
            save.version=11;save.surface=null;save.coinsCents=80000;
            var old=S.Restore(JsonUtility.FromJson<StationSave>(JsonUtility.ToJson(save)));
            foreach(var f in SurfaceLine.Types){Assert.Zero(old.Level(f));Assert.False(old.Offer(f).CanBuy);}
            save.runs[0]=1;
            var s=S.Restore(save);
            Assert.False(s.ActivityUnlocked(Tow));
            var offer=s.Offer(Carpet);
            Assert.True(offer.CanBuy);
            s.Request(offer);s.Request(offer);Step(s);
            Assert.False(s.LastAccepted);Assert.Zero(s.CoinsCents);
            s=Reload(s);Step(s,72);
            Assert.AreEqual(1,s.ActiveLevel(Carpet));
            Assert.AreEqual(1,s.ActiveLevel(Carpet,Line));
            Assert.Zero(s.Level(Rope));Assert.AreEqual(1000,s.ActivityFare(Carpet,1,1));
        }
        [TestCase(Carpet,10400,2150)]
        [TestCase(Rope,15900,3100)]
        [TestCase(Tow,483000,9600)]
        public void PricesAndIndependentGates(Facility f,int rideCost,int gateCost)
        {
            var s=RestaurantEnduranceTests.OpenStation(1037,1,false);
            s.ArrivalsEnabled=false;
            long start=s.Spent;
            int[] capacity={12,16,24,30,40};
            int[] fares=f==Carpet?new[]{10,14,20,28,40}:f==Rope?new[]{12,18,26,36,50}:new[]{60,80,105,135,170};
            Assert.False(s.Offer(f,Line).CanBuy);
            for(int i=1;i<=5;i++)
            {
                ActivityTests.Upgrade(s,f,Primary,i);
                Assert.AreEqual(fares[i-1]*150,s.ActivityFare(f,i,1));
                Assert.AreEqual(1,s.Level(f,Line));
                Assert.AreEqual(2,HudRowInfo.Rows(s,f));
                Assert.AreEqual(Line,new HudRowInfo(s,f,1).Axis);
                s=Reload(s);
            }
            Assert.AreEqual(rideCost,s.Spent-start);
            for(int i=1;i<=5;i++)
            {
                ActivityTests.Upgrade(s,f,Line,i);
                Assert.AreEqual(capacity[i-1],s.Activity(f).Capacity);
                Assert.AreEqual(5,s.ActiveLevel(f));
                Assert.AreEqual(i,Reload(s).ActiveLevel(f,Line));
            }
            Assert.AreEqual(rideCost+gateCost,s.Spent-start);
            Assert.False(s.Offer(f).CanBuy);Assert.False(s.Offer(f,Line).CanBuy);
        }
        [TestCase(Carpet),TestCase(Rope),TestCase(Tow)]
        public void FullQueueReturnsNormally(Facility f)
        {
            var s=RestaurantEnduranceTests.OpenStation(1037,3,true);
            var line=s.Activity(f);
            line.level=1;
            for(int t=0;t<4000 && s.Visitors.Count<line.Capacity;t++)Step(s);
            Assert.GreaterOrEqual(s.Visitors.Count,line.Capacity);
            foreach(var v in s.Visitors.Take(line.Capacity))
            {
                v.state=S.VisitState.Activity;v.attraction=f;v.rideStage=S.RideStage.Waiting;
            }
            Assert.AreEqual(line.Capacity,s.ActivityQueue(f));
            long coins=s.CoinsCents;
            for(int i=1;i<=100 && line.lost==0;i++)
            {
                var guest=new S.Visitor{id=i,trail=f==Tow?3:0,state=S.VisitState.Skiing};
                Assert.False(s.TrySurface(guest));
                Assert.AreEqual(S.VisitState.Skiing,guest.State);
                Assert.False(guest.cancelled);
                Assert.Zero(guest.surfaceLap);
            }
            Assert.AreEqual(1,line.lost);
            Assert.AreEqual(coins,s.CoinsCents);
        }

        [TestCase(Carpet),TestCase(Rope),TestCase(Tow)]
        public void UpgradeDuringService(Facility f)
        {
            var s=RestaurantEnduranceTests.OpenStation(1037,3,true);
            s.Activity(f).level=3;
            S.Visitor first=null;
            for(int t=0;t<30000 && first==null;t++)
            {
                Step(s);
                first=s.Visitors.FirstOrDefault(v=>v.attraction==f && v.rideStage==S.RideStage.Counter && v.ready>0);
            }
            Assert.NotNull(first);
            long start=s.Tick;
            Assert.AreEqual(start+4*Balance.Hz,first.ready);
            int id=first.Id;
            s.Request(s.Offer(f,Line));Step(s);
            Assert.True(s.LastAccepted);
            s=Reload(s);
            first=s.FindVisitor(id);
            while(s.Tick<start+4*Balance.Hz-1)
            {
                Assert.Zero(first.surfaceLap);
                Assert.AreEqual(1,s.ActiveLevel(f,Line));
                Step(s);
            }
            Step(s);Assert.AreEqual(1,first.surfaceLap);
            for(int t=0;t<600 && first.rideStage!=S.RideStage.Ascent;t++)Step(s);
            Assert.AreEqual(S.RideStage.Ascent,first.rideStage);
            // Les autres visiteurs engagés terminent sur l'ancienne file.
            // Le déplacement de la clôture ne doit pas les téléporter.
            for(int t=0;t<600 && s.ActiveLevel(f,Line)<2;t++)
            {
                var before=s.Visitors.Where(g=>g.attraction==f&&g.state==S.VisitState.Activity)
                    .ToDictionary(g=>g.Id,g=>g.Position);
                Step(s);
                foreach(var g in s.Visitors)
                    if(g.attraction==f && before.TryGetValue(g.Id,out var pos))
                        Assert.Less(Vector3.Distance(pos,g.Position),1.3f);
            }
            Assert.AreEqual(2,s.ActiveLevel(f,Line));
            s.Request(s.Offer(f));Step(s);
            Assert.True(s.LastAccepted);
            s.ArrivalsEnabled=false;
            Step(s,82);Assert.AreEqual(3,s.ActiveLevel(f));
            s=Reload(s);
            for(int t=0;t<30000 && s.Visitors.Count>0;t++)Step(s);
            Assert.Zero(s.Visitors.Count);
            Assert.AreEqual(4,s.ActiveLevel(f));
            Assert.AreEqual(s.Activity(f).completed,s.Activity(f).sold);
        }

        [Test]
        public void NewSeasonWhileRiding()
        {
            var save=new S(1127,false).Export();
            save.runs[0]=save.seasonRuns[0]=42;save.runs[1]=save.seasonRuns[1]=8;
            for(int i=0;i<3;i++)save.active[i]=save.levels[i]=2;
            save.surface[0].level=4;save.surface[0].line=3;save.surface[1].level=5;
            var s=S.Restore(save);
            for(int i=0;i<20000 && !s.Visitors.Any(g=>SurfaceLine.Is(g.attraction) && g.rideStage==S.RideStage.Ascent);i++)Step(s);
            Assert.True(s.Visitors.Any(g=>SurfaceLine.Is(g.attraction)));
            s=Reload(s);var ids=s.Visitors.Select(g=>g.Id).ToArray();
            Assert.True(s.Offer(Season).CanBuy);
            s.Request(s.Offer(Season));Step(s);
            Assert.AreEqual(2,s.Season);
            Assert.AreEqual(4,s.Level(Carpet));Assert.AreEqual(3,s.Level(Carpet,Line));
            foreach(int id in ids)Assert.Null(s.FindVisitor(id));
            foreach(var f in SurfaceLine.Types)Assert.Zero(s.ActivityQueue(f));
            s=Reload(s);Step(s,4000);
        }

        [TestCase(1,5),TestCase(2,4),TestCase(3,3),TestCase(4,2),TestCase(5,1)]
        public void WholeVisit(int level,int gates)
        {
            var save=RestaurantEnduranceTests.OpenStation(1037,3,true).Export();
            foreach(var a in save.surface){a.level=level;a.line=gates;}
            save.luge.level=1;save.lessons.fare=1;
            var s=S.Restore(save);
            var paid=new HashSet<long>();var runs=new HashSet<long>(s.Visitors.Where(g=>g.Completed).Select(g=>(long)g.Id));
            var trips=new Dictionary<int,int>();var last=new Dictionary<int,S.RideStage>();
            var seen=new HashSet<Facility>();var resumed=new HashSet<Facility>();
            bool bus=false,car=false,hire=false,meal=false,lesson=false;
            var ate=new HashSet<long>();var trained=new HashSet<long>();
            var pending=new HashSet<int>();
            void Sale(StationEvent e)
            {
                if(e.Kind==StationEventKind.Meal)ate.Add(e.Id);
                if(e.Kind==StationEventKind.LessonPaid)trained.Add(e.Id);
                if(e.Kind==StationEventKind.Descent)Assert.True(runs.Add(e.Id),"Double paiement de piste");
                if(e.Kind!=StationEventKind.ActivityTicket || !SurfaceLine.Is(e.Facility))return;
                Assert.True(paid.Add(e.Id),"Double billet");
                Assert.AreEqual(s.ActivityFare(e.Facility,level,1),e.AmountCents);
                seen.Add(e.Facility);pending.Add((int)e.Id);
                var g=s.FindVisitor((int)e.Id);
                Assert.AreEqual(g.FirstActivity==default,runs.Contains(e.Id),"Une piste classique est facturée uniquement si elle a été parcourue");
                bus|=g.ByBus;car|=!g.ByBus;hire|=g.Rented;
                meal|=ate.Contains(e.Id);lesson|=trained.Contains(e.Id);
            }
            s.Happened+=Sale;
            for(int t=0;t<50000;t++)
            {
                if(t==23000)s.ArrivalsEnabled=false;
                Step(s);
                bool reload=false;
                foreach(var g in s.Visitors)
                {
                    if(!SurfaceLine.Is(g.attraction))continue;
                    if((g.Position-g.PreviousPosition).magnitude>.6f)Assert.Fail($"{g.Id} {g.attraction} {g.rideStage} au pas {t} {g.PreviousPosition} vers {g.Position}");
                    if(g.rideStage==S.RideStage.Ascent)
                    {
                        if(!last.TryGetValue(g.Id,out var prior)||prior!=g.rideStage)
                            trips[g.Id]=(trips.TryGetValue(g.Id,out int n)?n:0)+1;
                        if(g.along>4 && resumed.Add(g.attraction))reload=true;
                    }
                    if(g.rideStage==S.RideStage.Return)
                    {
                        Assert.AreEqual(g.attraction==Tow?2:3,trips[g.Id]);
                        pending.Remove(g.Id);
                    }
                    last[g.Id]=g.rideStage;
                    if(!g.ByBus && t%30==0)Assert.True(s.Cars.Any(c=>c.Id==g.CarId));
                }
                if(reload)
                {
                    var copy=Reload(s);
                    foreach(var g in s.Visitors)Assert.Less((copy.FindVisitor(g.Id).Position-g.Position).magnitude,.001f);
                    s=copy;s.Happened+=Sale;
                }
                if(!s.ArrivalsEnabled && s.Visitors.Count==0)break;
            }
            Assert.AreEqual(3,seen.Count);Assert.AreEqual(3,resumed.Count);
            Assert.IsTrue(bus && car && hire && meal && lesson,$"bus={bus} auto={car} loc={hire} repas={meal} cours={lesson}");
            Assert.Zero(pending.Count,string.Join(",",pending));
            Assert.Zero(s.Visitors.Count,string.Join(" ",s.Visitors.Select(g=>$"{g.Id}:{g.State}/{g.attraction}/{g.rideStage}")));
            foreach(var f in seen)Assert.AreEqual(s.Activity(f).sold,s.Activity(f).completed);
            TestContext.WriteLine($"{paid.Count} billets, {trips.Values.Sum()} montées");
        }
    }
}
