using System;
using System.IO;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using static Snowlift.StationSimulation;

namespace Snowlift.Tests
{
    public sealed class ArchiveBasicsTests
    {
        string root;
        [SetUp]public void Setup()=>root=Path.Combine(Path.GetTempPath(),"Snowlift-17-"+Guid.NewGuid().ToString("N"));
        [TearDown]public void Cleanup()
        {
            if(Directory.Exists(root))
            {
                foreach(string file in Directory.GetFiles(root))File.Delete(file);
                Directory.Delete(root);
            }
        }

        [Test] public void PublicEditionFreshStartUsesCareerAndPreservesTrial()
        {
            using(var files=new ValleyArchive(root))
            {
                Assert.IsTrue(files.SelectedTrial);
                Assert.IsFalse(files.ChooseTrialForEdition(true));
                Assert.IsTrue(files.ChooseTrialForEdition(false));
                Assert.IsFalse(files.Open(files.ChooseTrialForEdition(true),100).Game.Unlimited);
                files.Open(true,110);
                string trialPath=files.FileName(true);
                byte[] original=File.ReadAllBytes(trialPath);
                Assert.IsFalse(files.ChooseTrialForEdition(true));
                Assert.IsFalse(files.Open(files.ChooseTrialForEdition(true),120).Game.Unlimited);
                CollectionAssert.AreEqual(original,File.ReadAllBytes(trialPath));
            }
        }

        [Test] public void VehicleAndFutureUnchangedInRealFileRoundTrip()
        {
            var game=new StationSimulation(420,true,true);
            var p=new ValleyPreferences{name="Le Pré d’Iris",hintSeen=true,music=false,effectsVolume=.2f};
            int[] targets={1,67,68,617,1043,1820,2407,3928,5042};
            foreach(int target in targets)
            {
                while(game.Tick<target)game.Step(StepSeconds);
                using(var files=new ValleyArchive(root))
                {
                    Assert.True(files.SelectedTrial);
                    var write=Task.Run(()=>files.Save(game,p,321));
                    Assert.That(write.GetAwaiter().GetResult(),Is.GreaterThanOrEqualTo(1));
                }
                using(var files=new ValleyArchive(root))
                {
                    var active=files.Open(files.SelectedTrial,321);
                    Assert.IsTrue(active.Game.Unlimited);
                    Assert.False(active.Options.music);
                    Assert.That(active.Options.name,Is.EqualTo(p.name));
                    Assert.That(active.Options.effectsVolume,Is.EqualTo(.2f));
                    Assert.That(active.Credit,Is.Zero);
                    var clone=active.Game;
                    string Mirror(StationSimulation g)=>JsonUtility.ToJson(g.Export());
                    string expected=Mirror(game), actual=Mirror(clone);
                    Assert.That(actual,Is.EqualTo(expected),"Relecture au pas "+target);
                    var control=Restore(game.Export());
                    for(int i=0;i<195;i++)
                    {
                        clone.Step(StepSeconds);
                        control.Step(StepSeconds);
                    }
                    Assert.That(Mirror(clone),Is.EqualTo(Mirror(control)),"Suite au pas "+target);
                }
            }
        }

        [Test] public void DerniereMinuteDeChaqueServiceAuRedemarrage()
        {
            var game=new StationSimulation(420,true,true);
            var active=new HudMinute(game);
            game.Happened+=active.Record;
            game.Request(game.Offer(Facility.Blue));
            using(var files=new ValleyArchive(root))
            {
                for(int i=1;i<=9200;i++)
                {
                    game.Step(StepSeconds);
                    active.Sync();
                    if(i%900!=0)continue;
                    files.Save(game,new ValleyPreferences(),12345);
                    var copy=files.Open(true,12345).Game;
                    var stats=new HudMinute(copy,true);
                    foreach(var f in new[]{Facility.Tickets,Facility.Rental,Facility.Parking,Facility.School,Facility.Blue})
                    {
                        Assert.AreEqual(active.RevenueCents(f),stats.RevenueCents(f),i+" "+f);
                        Assert.AreEqual(active.Count(f),stats.Count(f),i+" "+f);
                    }
                    Assert.AreEqual(active.Refused,stats.Refused,i+" refus");
                }
            }
        }
        [TestCase("bref",true)]
        [TestCase("long",false)]
        [TestCase("conflit",true)]
        [TestCase("conflit",false)]
        public void EcritureConcurrente(string kind,bool trial)
        {
            using(var files=new ValleyArchive(root))
            {
                files.Open(!trial,111);
                var player=files.Open(trial,120);
                player.Game.Step(StepSeconds);
                files.Save(player.Game,player.Options,124);
                string file=files.FileName(trial),other=files.FileName(!trial);
                var original=File.ReadAllBytes(file);
                var untouched=File.ReadAllBytes(other);
                long rev=files.Revision;
                int calls=0;
                files.BeforeInstall=(source,target)=>{
                    if(file!=target)return;
                    calls++;
                    if(kind=="conflit" && calls==1)
                    {
                        File.AppendAllText(file,"extern");
                        original=File.ReadAllBytes(file);
                    }
                    if(kind=="long" || calls<3)throw new IOException("fichier occupé");
                };
                player.Game.Step(StepSeconds);
                void Save()=>files.Save(player.Game,player.Options,125);
                if(kind=="bref")
                {
                    Save();
                    Assert.AreEqual(3,calls);
                    Assert.AreEqual(rev+1,files.Revision);
                    CollectionAssert.AreEqual(original,File.ReadAllBytes(file+".bak"));
                    CollectionAssert.AreEqual(File.ReadAllBytes(file),File.ReadAllBytes(file+".reprise"));
                    Assert.AreEqual(125,files.ReadCopy(trial).state.lastUtc);
                }
                else
                {
                    if(kind=="conflit")
                    {
                        Assert.Throws<ArchiveException>(Save);
                        Assert.AreEqual(1,calls);
                    }
                    else
                    {
                        Assert.Throws<IOException>(Save);
                        Assert.That(calls,Is.InRange(2,6));
                    }
                    Assert.AreEqual(rev,files.Revision);
                    CollectionAssert.AreEqual(original,File.ReadAllBytes(file));
                }
                CollectionAssert.AreEqual(untouched,File.ReadAllBytes(other));
                Assert.IsEmpty(Directory.GetFiles(root,"*.tmp-*"));
            }
        }


#if UNITY_EDITOR_WIN
        [Test] public void LectureBreveDuSecoursNePerdPasLeDernierNiveau()
        {
            using(var files=new ValleyArchive(root))
            {
                var player=files.Open(true,111);
                files.Save(player.Game,player.Options,112);
                string file=files.FileName(true);
                long rev=files.Revision;
                var before=File.ReadAllBytes(file);
                FileStream reader=null;
                int attempts=0;
                files.BeforeInstall=(source,target)=>{
                    if(file!=target)return;
                    if(++attempts==1)reader=new FileStream(file+".bak",FileMode.Open,FileAccess.Read,FileShare.Read);
                    else reader?.Dispose();
                };
                try
                {
                    player.Game.Request(player.Game.Offer(Facility.Turquoise,UpgradeAxis.Speed));
                    player.Game.Step(StepSeconds);
                    Assert.IsTrue(player.Game.LastAccepted,player.Game.LastReason);
                    files.Save(player.Game,player.Options,113);
                }
                finally{reader?.Dispose();}
                Assert.AreEqual(rev+1,files.Revision);
                CollectionAssert.AreEqual(before,File.ReadAllBytes(file+".bak"));
                Assert.AreEqual(2,StationSimulation.Restore(files.ReadCopy(true).state).Level(Facility.Turquoise,UpgradeAxis.Speed));
                Debug.Log($"SNOWLIFT SECOURS {attempts} tentatives pour une seule révision. Niveau 2 conservé.");
            }
        }
#endif

        [Test] public void ExternalChangesAreNeverReplaced()
        {
            using(var files=new ValleyArchive(root))
            {
                var player=files.Open(false,123);
                string path=files.FileName(false);
                File.AppendAllText(path,"!");
                byte[] original=File.ReadAllBytes(path);
                Assert.Throws<ArchiveException>(()=>files.Save(player.Game,player.Options,321));
                CollectionAssert.AreEqual(original,File.ReadAllBytes(path));
            }
        }
    }
}
