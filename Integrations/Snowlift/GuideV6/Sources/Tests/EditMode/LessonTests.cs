using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using S=Snowlift.StationSimulation;
using static Snowlift.Facility;
using static Snowlift.UpgradeAxis;

namespace Snowlift.Tests
{
    public sealed class LessonTests
    {
        static void Steps(S s,int ticks)
        {
            for(int i=0;i<ticks;i++)s.Step(S.StepSeconds);
        }

        [Test]
        public void UnlockPricesTiersAndSeason()
        {
            var s=new S(1037,false){ArrivalsEnabled=false};
            Assert.IsFalse(s.Offer(Lessons).CanBuy);
            var save=s.Export();
            save.coinsCents=3540000;
            save.active[(int)Blue]=save.levels[(int)Blue]=1;
            save.runs[0]=save.seasonRuns[0]=42;
            save.runs[1]=save.seasonRuns[1]=8;
            for(int i=0;i<3;i++)save.active[i]=save.levels[i]=2;
            s=S.Restore(save);
            s.ArrivalsEnabled=false;
            Assert.IsFalse(s.Offer(Lessons,Pupils).CanBuy);
            void Buy(UpgradeAxis axis,int cost)
            {
                var offer=s.Offer(Lessons,axis);
                Assert.IsTrue(offer.CanBuy,offer.Reason);
                Assert.AreEqual(cost*100,offer.PriceCents);
                s.Request(offer); s.Request(offer);
                Steps(s,1);
                Assert.IsFalse(s.LastAccepted);
                Assert.AreEqual(offer.Level,s.ActiveLevel(Lessons,axis));
                Assert.IsFalse(s.Offer(Lessons).CanBuy);
                Steps(s,72);
                Assert.AreEqual(offer.Target,s.ActiveLevel(Lessons,axis));
            }
            int[] fares={3,4,5,6,8,10,12,15,18,22,27,32};
            int[] prices={6000,250,350,450,600,1200,1600,2000,2500,3000,4000,6500};
            for(int n=1;n<=12;n++)
            {
                Buy(Primary,prices[n-1]);
                Assert.AreEqual(fares[n-1]*100,s.LessonFare(n));
                if(n==5) { Assert.AreEqual(2,s.Lessons.Chalet); Buy(Coaches,1200); }
                if(n==8) { Assert.AreEqual(3,s.Lessons.Chalet); Buy(Coaches,4000); }
                Assert.AreEqual(n<3?1:n<5?2:n<8?3:4,s.Lessons.Chalet);
            }
            foreach(int price in new[]{200,300,450,800})Buy(Pupils,price);
            Assert.AreEqual(5,s.Lessons.Chalet);
            Assert.Zero(s.CoinsCents);
            s.Request(s.Offer(Season));Steps(s,1);
            Assert.AreEqual(2,s.Season,s.LastReason);
            Assert.AreEqual(5,s.Lessons.Chalet);
            Assert.IsTrue(s.Lessons.crew.All(c=>c.phase==LessonState.Phase.Gather && c.until==0));
            for(int i=0;i<12;i++)Assert.AreEqual(fares[i]*150,s.LessonFare(i+1));
        }

        [Test]
        public void FareTracksBothTrailsAndSurvivesReload()
        {
            var s=new S(1037,false,true){ArrivalsEnabled=false};
            ActivityTests.Upgrade(s,Blue,Primary,1);
            ActivityTests.Upgrade(s,Lessons,Primary,12);
            Assert.AreEqual(3200,s.LessonFare(12));
            int previous=3200;
            foreach(var trail in new[]{School,Blue})
            {
                for(int n=2;n<=Balance.UpgradeLimit;n++)
                {
                    ActivityTests.Upgrade(s,trail,Fare,n);
                    int current=s.LessonFare(12);
                    Assert.Greater(current,previous);
                    previous=current;
                    for(int i=1;i<=12;i++)Assert.Greater(s.LessonFare(i),s.LessonFare(i-1));
                }
                Assert.AreEqual(trail==School?21400:39600,s.LessonFare(12));
                Assert.AreEqual(s.LessonFare(12),S.Restore(s.Export()).LessonFare(12));
            }
            Assert.Zero(s.LessonFare(0));
            ActivityTests.Upgrade(s,Blue,Bumps,2);
            Assert.AreEqual(39600,s.LessonFare(12));
        }

        [Test]
        public void LegacyAndInvalidTeams()
        {
            var save=new S().Export();
            string json=JsonUtility.ToJson(save);
            json=json.Remove(json.IndexOf("\"lessons\""),json.IndexOf("\"version\"")-json.IndexOf("\"lessons\""));
            Assert.Zero(S.Restore(JsonUtility.FromJson<StationSave>(json)).Lessons.fare);
            save.lessons.crew=new LessonState.Coach[2];
            Assert.Throws<InvalidDataException>(()=>S.Restore(save));
        }

        [Test]
        public void DeadlineAndResume()
        {
            var save=new S(1037,unlimited:true).Export();
            save.lessons.fare=1; save.lessons.pupils=5;
            var s=S.Restore(save);
            s.ArrivalsEnabled=false;
            var seen=new HashSet<int>();
            long deadline=0,start=0;
            for(int t=0;t<9000;t++)
            {
                Steps(s,1);
                var c=s.Lessons.crew[0];
                if(c.phase==LessonState.Phase.Gather && c.until>0 && deadline==0)
                {
                    Assert.AreEqual(30*Balance.Hz,c.until-s.Tick);
                    deadline=c.until;
                }
                if(c.phase==LessonState.Phase.Warmup && start==0)
                {
                    Assert.AreEqual(deadline,s.Tick);
                    start=s.Tick;
                }
                var v=s.Visitors.FirstOrDefault(g=>g.State==S.VisitState.Lesson);
                int stage=c.phase==LessonState.Phase.Climb?5:c.phase==LessonState.Phase.Warmup?4:v?.lessonStage??-1;
                if(stage<0 || !seen.Add(stage))continue;
                if(stage==2)Assert.AreEqual(20*Balance.Hz,s.Tick-start);
                var snap=s.Export();
                if(stage==1)
                {
                    var bad=s.Export();
                    bad.visitors.First(g=>g.lesson==1).lesson=2;
                    Assert.Throws<InvalidDataException>(()=>S.Restore(bad));
                }
                var copy=S.Restore(JsonUtility.FromJson<StationSave>(JsonUtility.ToJson(snap)));
                Assert.AreEqual(c.phase,copy.Lessons.crew[0].phase);
                Assert.AreEqual(c.along,copy.Lessons.crew[0].along,.0001);
                if(v!=null)Assert.Less((v.Position-copy.Visitors.First(g=>g.Id==v.Id).Position).magnitude,.001);
                s=copy; s.ArrivalsEnabled=false;
                if(seen.Count==6)break;
            }
            CollectionAssert.AreEquivalent(new[]{0,1,2,3,4,5},seen);
        }

        [Test]
        public void ClearSlalomAndCapacity()
        {
            var cones=S.Cones.Select(c=>new Vector2(c.x,c.z)).ToArray();
            float margin=float.MaxValue;
            foreach(var path in S.lessonPaths.Concat(S.lessonReturns))
                for(float d=0;d<path.Length;d+=.01f)
                {
                    var p=path.Position(d);
                    foreach(var cone in cones)
                        margin=Mathf.Min(margin,Vector2.Distance(cone,new Vector2(p.x,p.z)));
                }
            TestContext.WriteLine($"Distance minimale centre/plot {margin:F3} m");
            Assert.Greater(margin,.43f);
            var s=S.CreateMaximum();
            for(int t=0;t<9000;t++)
            {
                Steps(s,1);
                var group=s.Visitors.Where(g=>g.lesson==1).ToList();
                if(group.Count<6)continue;
                Assert.AreEqual(6,group.Select(g=>g.linePlace).Distinct().Count());
                var invalid=s.Export();
                invalid.lessons.pupils=4;
                Assert.Throws<InvalidDataException>(()=>S.Restore(invalid));
                var copy=s.Export();
                var paired=copy.visitors.Where(g=>g.lesson==1).ToArray();
                paired[1].linePlace=paired[0].linePlace;
                Assert.Throws<InvalidDataException>(()=>S.Restore(copy));
                return;
            }
            Assert.Fail("Pas de groupe complet");
        }

        [Test,Category("Endurance"),Timeout(600000)]
        public void OneHour()
        {
            var s=S.CreateMaximum();
            Assert.AreEqual(18,s.Lessons.Seats*s.Lessons.coaches);
            var active=new Dictionary<int,long>();
            var paid=new HashSet<long>();
            long income=s.EarnedCents,lessons=0,sold=s.Lessons.sold,receipts=0;
            long refused=s.Lessons.lost;
            int eligibleRuns=0;
            int runs=0,peak=0;
            float separation=float.MaxValue;
            var skiers=new List<S.Visitor>(18);
            s.Happened+=e=>{
                if(e.AmountCents>0)receipts+=e.AmountCents;
                if(e.Kind==StationEventKind.Descent && (e.Facility==School || e.Facility==Blue))eligibleRuns++;
                if(e.Kind==StationEventKind.LessonPaid)
                {
                    Assert.IsTrue(paid.Add(e.Id));
                    Assert.AreEqual(59400,e.AmountCents);
                    lessons+=e.AmountCents;
                }
                if(e.Kind==StationEventKind.Descent && paid.Contains(e.Id))runs++;
            };
            for(int t=0;t<3600*Balance.Hz;t++)
            {
                Steps(s,1);
                if(t%3==0)
                {
                    skiers.Clear();
                    foreach(var g in s.Visitors)
                    {
                        if(g.lesson==0 || g.lessonStage!=2)continue;
                        foreach(var other in skiers)
                            if(other.lesson!=g.lesson)
                                separation=Mathf.Min(separation,Vector3.Distance(other.Position,g.Position));
                        skiers.Add(g);
                    }
                }
                if(t%Balance.Hz!=0)continue;
                int[] counts=new int[3];
                foreach(var g in s.Visitors)
                {
                    if(g.State!=S.VisitState.Lesson)continue;
                    if(!active.TryGetValue(g.Id,out var tick))active[g.Id]=s.Tick;
                    else if(s.Tick-tick>120*Balance.Hz)Assert.Fail($"Élève bloqué {g.Id} étape {g.lessonStage}");
                    if(g.lesson>0 && ++counts[g.lesson-1]>6)Assert.Fail("Groupe en surcharge");
                }
                peak=Math.Max(peak,counts.Max());
            }
            Assert.AreEqual(receipts,s.EarnedCents-income);
            double share=100d*lessons/receipts;
            TestContext.WriteLine($"En centimes, cours {lessons}, station {receipts}. Descentes École et Bleue {eligibleRuns}, refus {s.Lessons.lost-refused}.");
            TestContext.WriteLine($"60 min, paiements {paid.Count}, descentes {runs}, groupe max {peak}, part {share:F3} %");
            TestContext.WriteLine($"Écart minimal entre élèves de files différentes {separation:F2} m");
            Assert.Greater(separation,.55f);
            Assert.AreEqual(s.Lessons.sold-sold,paid.Count);
            Assert.Greater(runs,0);
            Assert.Less(share,8);
            Assert.That(share,Is.InRange(4.5d,5.5d));
            S.Restore(s.Export());
        }
    }
}
