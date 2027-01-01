using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using S=Snowlift.StationSimulation;
using Stage=Snowlift.StationSimulation.PoolStage;
using static Snowlift.Facility;
using static Snowlift.UpgradeAxis;

namespace Snowlift.Tests
{
    public sealed class PoolTests
    {
        static StationSave basis;
        static void Steps(S s,int n){for(int i=0;i<n;i++)s.Step(S.StepSeconds);}
        // La station complète, bains compris, réglée ensuite au niveau voulu.
        static S Open(int level,int places=0,int time=1,int heat=5,int desks=1,int line=1)
        {
            basis??=S.CreateMaximum().Export();
            var save=JsonUtility.FromJson<StationSave>(JsonUtility.ToJson(basis));
            Assert.AreEqual(Facility.Pool,(Facility)19);
            Assert.IsFalse(save.visitors.Any(v=>v.bath!=Stage.None),"Point de départ sans baigneur");
            save.pool=new PoolState{level=level,places=level==0?1:places==0?PoolState.PlacesFor(level):places,time=time,heat=level==0?1:heat,desks=desks,line=line};
            var s=S.Restore(save);
            s.ArrivalsEnabled=true;
            return s;
        }

        [Test]
        public void WaitsForTheLastDomains()
        {
            var fresh=new S(1037,false);
            Assert.AreEqual("Accessible en saison 2",fresh.Offer(Facility.Pool).Reason);
            // En saison 2, les deux grands domaines d'abord.
            var save=MassifTrial.Create(0,3,false).Export();
            save.unlimited=false;save.coinsCents=2_000_000_000;
            var s=S.Restore(save);s.ArrivalsEnabled=false;
            Assert.AreEqual(2,s.Season);
            Assert.IsFalse(s.PoolUnlocked);
            StringAssert.StartsWith("Ouvrir ",s.Offer(Facility.Pool).Reason);
            Assert.IsFalse(s.Offer(Facility.Pool).CanBuy);
            Assert.AreEqual("Bloqué",new HudRowInfo(s,Facility.Pool,0).Action);
        }

        [Test]
        public void EveryUpgradeIsBoughtInOrder()
        {
            var save=Open(0).Export();
            save.unlimited=false;save.coinsCents=2_000_000_000;
            var s=S.Restore(save);
            s.ArrivalsEnabled=false;
            Assert.AreEqual("Construire les bains",s.Offer(Facility.Pool,PoolHeat).Reason);
            long spent=0;
            void Buy(UpgradeAxis axis)
            {
                var o=s.Offer(Facility.Pool,axis);
                Assert.IsTrue(o.CanBuy,axis+" "+o.Reason);
                Assert.AreEqual(100*PoolState.Price(axis,o.Level),o.PriceCents);
                spent+=o.PriceCents;
                s.Request(o);Steps(s,1);
                Assert.IsTrue(s.LastAccepted,s.LastReason);
                Assert.AreEqual("Chantier en cours",s.Offer(Facility.Pool).Reason);
                Assert.IsNotNull(S.Restore(s.Export()));
                Steps(s,PoolState.WorkTicks);
                Assert.AreEqual(o.Target,s.ActiveLevel(Facility.Pool,axis));
            }
            for(int n=1;n<=5;n++)
            {
                Buy(Primary);
                while(s.Pool.places<PoolState.PlacesFor(n))Buy(PoolPlaces);
                if(n<5)Assert.AreEqual("Bains niveau "+(n+1),s.Offer(Facility.Pool,PoolPlaces).Reason);
                Assert.AreEqual(PoolMarks.Baths[n-1].Length,s.Pool.Capacity);
            }
            foreach(var axis in PoolState.Axes)
            {
                while(s.Level(Facility.Pool,axis)<PoolState.Max(axis))Buy(axis);
                Assert.AreEqual("Niveau maximal",s.Offer(Facility.Pool,axis).Reason);
            }
            Assert.AreEqual(196_500_000,spent);
        }

        [TestCase(1),TestCase(2),TestCase(3),TestCase(4),TestCase(5)]
        public void BathersPaySwimAndLeave(int level)
        {
            var s=Open(level,line:3,desks:2);
            var paid=new Dictionary<int,int>();
            s.Happened+=e=>
            {
                if(e.Kind!=StationEventKind.ActivityTicket || e.Facility!=Facility.Pool)return;
                paid.TryGetValue((int)e.Id,out int n);paid[(int)e.Id]=n+1;
                Assert.AreEqual(s.PoolFare(level,1),e.AmountCents/(1));
            };
            var seen=new HashSet<Stage>();
            var stages=new HashSet<Stage>();
            for(int i=0;i<25*60*Balance.Hz && (s.Pool.completed<6 || stages.Count<10);i++)
            {
                s.Step(S.StepSeconds);
                bool fresh=false;
                foreach(var g in s.Visitors)
                {
                    if(g.bath==Stage.None)continue;
                    stages.Add(g.bath);
                    // Reprendre la partie au premier passage de chaque étape.
                    if(seen.Add(g.bath))fresh=true;
                    if(g.bath is Stage.ToWater or Stage.Bathing or Stage.Back)Assert.IsTrue(g.InRobe);
                    if(g.InRobe || g.Changing)Assert.IsFalse(g.Visible);
                }
                if(!fresh)continue;
                string Baths(S x)=>JsonUtility.ToJson(x.Pool)+string.Join("",x.Visitors.Where(g=>g.bath!=Stage.None).Select(g=>JsonUtility.ToJson(g)));
                var copy=S.Restore(JsonUtility.FromJson<StationSave>(JsonUtility.ToJson(s.Export())));
                Assert.AreEqual(Baths(s),Baths(copy));
                var twin=S.Restore(s.Export());
                Steps(copy,90);Steps(twin,90);
                Assert.AreEqual(Baths(twin),Baths(copy));
            }
            Assert.GreaterOrEqual(s.Pool.completed,6);
            Assert.AreEqual(10,stages.Count,string.Join(" ",stages));
            Assert.IsTrue(paid.Values.All(n=>n==1));
            Assert.AreEqual(s.Pool.sold,paid.Count);
        }

        [Test]
        public void NobodyStepsThroughAnotherPersonInLine()
        {
            var s=Open(2,places:1,line:5,desks:3);
            int busiest=0;
            for(int i=0;i<20*60*Balance.Hz;i++)
            {
                s.Step(S.StepSeconds);
                if(i%10!=0)continue;
                var line=s.Visitors.Where(g=>g.bath is Stage.Waiting or Stage.Counter).ToArray();
                busiest=Math.Max(busiest,line.Length);
                for(int a=0;a<line.Length;a++)for(int b=a+1;b<line.Length;b++)
                    Assert.Greater((line[a].Position-line[b].Position).sqrMagnitude,.04f,$"{line[a].Id} {line[b].Id} à {s.Tick}");
                Assert.LessOrEqual(s.Bathers,s.Pool.Capacity);
            }
            Assert.GreaterOrEqual(busiest,6);
        }

        [Test]
        public void ConstructionEmptiesTheWaterFirst()
        {
            var s=Open(2);
            for(int i=0;i<30*60*Balance.Hz && s.Bathers<4;i++)s.Step(S.StepSeconds);
            Assert.GreaterOrEqual(s.Bathers,4);
            s.Request(s.Offer(Facility.Pool));
            for(int i=0;i<60*Balance.Hz && s.Pool.level==2;i++)
            {
                int before=s.Bathers;
                s.Step(S.StepSeconds);
                if(s.Pool.level==3)Assert.Zero(before);
            }
            Assert.AreEqual(3,s.Pool.level);
            Assert.IsNotNull(S.Restore(s.Export()));
        }

        [Test]
        public void EarlierSavesOpenWithoutThePool()
        {
            var save=Open(0).Export();
            save.version=14;save.pool=null;
            var s=S.Restore(JsonUtility.FromJson<StationSave>(JsonUtility.ToJson(save)));
            Assert.AreEqual(0,s.Pool.level);
            Assert.AreEqual(StationSave.CurrentVersion,s.Export().version);
            Steps(s,3000);
            Assert.Zero(s.Visitors.Count(g=>g.bath!=Stage.None));
        }

        [Test]
        public void BrokenPoolsAreRefused()
        {
            void Refuse(Action<PoolState> change)
            {
                var save=Open(2).Export();
                change(save.pool);
                Assert.Catch(()=>S.Restore(save));
            }
            Refuse(p=>p.level=6);
            Refuse(p=>p.places=9);
            Refuse(p=>p.desks=0);
            Refuse(p=>p.end=long.MaxValue);
            Refuse(p=>p.level=0);
        }

        [Test]
        public void SheetReadsTheSameNumbers()
        {
            var s=Open(3,time:2,heat:2,desks:2,line:2);
            Assert.AreEqual("Les Bains",HudText.Service(Facility.Pool));
            Assert.AreEqual(6,HudServiceInfo.AxisCount(Facility.Pool));
            for(int i=0;i<6;i++)
            {
                var row=new HudRowInfo(s,Facility.Pool,i);
                Assert.AreEqual(PoolState.Axes[i],row.Axis);
                Assert.IsNotEmpty(row.Name);
                Assert.IsNotEmpty(row.Value);
                Assert.LessOrEqual(row.Value.Length,24,row.Value);
            }
            var blocked=new HudRowInfo(s,Facility.Pool,1);
            Assert.AreEqual("Bains niveau 4",blocked.BlockReason);
        }

        [Test]
        public void RoutesStayOnTheReservedGround()
        {
            for(int level=1;level<=5;level++)
            foreach(var route in PoolMarks.Baths[level-1])
            foreach(var p in route)
            {
                Assert.LessOrEqual(Mathf.Abs(p.x),10);
                Assert.LessOrEqual(Mathf.Abs(p.z),9);
            }
            var way=new List<Vector3>();
            PoolLayout.In(way);
            way.AddRange(PoolLayout.Out());
            foreach(var p in way)
            {
                if(Mathf.Abs(p.x-PoolLayout.Origin.x)<10 && Mathf.Abs(p.z-PoolLayout.Origin.z)<9.5f)
                    Assert.AreEqual(PoolLayout.Origin.y,p.y,.25f,p.ToString());
                else Assert.AreEqual(DomainLayout.Ground(p.x,p.z).y,p.y,.25f,p.ToString());
            }
            for(int i=1;i<way.Count;i++)Assert.Less((way[i]-way[i-1]).magnitude,14f);
        }
    }
}
