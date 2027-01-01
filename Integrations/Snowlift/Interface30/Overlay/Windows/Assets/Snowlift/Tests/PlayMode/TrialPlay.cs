#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Snowlift.Tests
{
    public sealed class TrialPlay
    {
        // Même horloge de geste et mêmes fiches que dans le joueur. Aucune recette ne peut masquer un échec.
        [UnityTest]
        public IEnumerator EssaiSansAucunPassageEnCaissePuisBasculeEtRetour()
        {
            yield return SceneManager.LoadSceneAsync("ValDesPins");
            yield return null;
            var game=Object.FindFirstObjectByType<StationEntrance>();
            game.enabled=false;
            var trial=new StationSimulation(unlimited:true,seedStation:false){ArrivalsEnabled=false};
            game.SetTestStation(trial);
            var hud=game.Hud;
            var root=game.GetComponent<UIDocument>().rootVisualElement;
            double now=Time.unscaledTimeAsDouble;
            var rows=new StringBuilder("tick,service,niveau,prix_centimes,progression,solde_centimes,depenses_centimes\n");
            void Step(int n=1)
            {
                for(int i=0;i<n;i++)
                {
                    now+=1d/30;
                    hud.Update(now);
                    game.Advance(1d/30);
                    hud.Refresh();
                }
            }
            Step();
            const Facility Lift=Facility.Turquoise;
            var sim=game.Simulation;
            foreach(var f in new[]{Facility.Parking,Facility.Tickets,Facility.Rental})
            {
                hud.ShowService(f);
                Step(12);
                Assert.AreEqual(f,hud.Selected);
                for(int i=1;i<Balance.MaxLevel(f);i++)
                {
                    hud.SelectAxis(UpgradeAxis.Primary);
                    Step();
                    Assert.AreEqual(UpgradeAxis.Primary,hud.SelectedAxis);
                    if(f==Facility.Tickets)
                        Assert.IsTrue(root.Q("ameliorer").ClassListContains("acheter-guichet-"+(i+1)));
                    Assert.IsTrue(hud.BeginUpgrade(now));
                    Step(3);
                    int cost=sim.Offer(f).PriceCents;
                    Assert.IsTrue(hud.EndUpgrade(true));
                    Step();
                    Assert.AreEqual(i+1,sim.Level(f));
                    Assert.AreEqual(0,sim.Coins);
                    Assert.IsFalse(sim.Offer(f).CanBuy);
                    rows.AppendLine($"{sim.Tick},{f},{i+1},{cost},{i+1},{sim.Coins},{sim.Spent}");
                    Step(125);
                }
                if(f==Facility.Tickets)
                {
                    Assert.IsFalse(sim.Offer(Facility.Tickets).CanBuy);
                    Assert.IsNotNull(root.Q("ligne-guichet-5"));
                    Assert.IsNull(root.Q("ligne-guichet-6"));
                    Assert.AreEqual(5,root.Query(className:"row-card").ToList().Count);
                    Assert.IsFalse(root.Query<Label>(className:"purchase-action").ToList().Any(b=>b.text=="Construire"));
                    Assert.AreEqual(UpgradeAxis.Speed,hud.SelectedAxis);
                }
                else Assert.IsFalse(hud.BeginUpgrade(now));
                hud.Back();Step(9);
            }
            Assert.IsTrue(sim.Capacity==StationLayout.MaxSlots && sim.GateCount==5 && sim.RentalCount==3);
            hud.ShowService(Lift);
            Step(11);
            var sheet=root.Q("fiche");
            var price=sheet.Q<Label>(className:"cost");
            var bar=sheet.Q<Label>(className:"step");
            Assert.AreEqual(1,sheet.Query("ameliorer").ToList().Count);
            Assert.AreEqual("Améliorer",sheet.Q<Label>(className:"purchase-action").text);
            Assert.AreEqual("20",price.text);
            Assert.IsTrue(hud.BeginUpgrade(now));
            Step(3);
            Assert.AreEqual(1,sim.Level(Lift));
            Assert.IsTrue(hud.EndUpgrade(true));
            Step();
            Assert.AreEqual(2,sim.Level(Lift));
            int sum=2000,unit=2000;
            rows.AppendLine($"{sim.Tick},{Lift},2,2000,2,0,0");
            Step(12);
            Assert.IsTrue(hud.BeginUpgrade(now));
            int previous=2;
            int attempts=0;
            while(previous<400 && attempts++<630)
            {
                int expected=Balance.StepCostCents(Lift,UpgradeAxis.Primary,previous);
                string tag=HudText.Cents(expected);
                Assert.AreEqual(tag,price.text,"Niveau "+previous);
                Assert.AreEqual(expected,sim.Offer(Lift).PriceCents);
                Step();
                int current=sim.Level(Lift);
                if(current==previous)continue;
                Assert.AreEqual(previous+1,current);
                unit=expected;
                int span=current<=100?25:100;
                int progress=(current-1)%span+1;
                Assert.AreEqual(progress+" / "+span,bar.text);
                Assert.AreEqual((current-1)%span+1,HudGesture.Count(current));
                Assert.AreEqual(current%span==0,HudGesture.Milestone(current));
                Assert.AreEqual("Niv. "+current,sheet.Q("progression").Q<Label>(className:"level-text").text);
                Assert.AreEqual(100f*progress/span, sheet.Q("progression").Q(className:"fill").style.width.value.value, .001f);
                Assert.AreEqual(0,sim.CoinsCents);
                Assert.AreEqual(0,sim.EarnedCents);
                Assert.AreEqual(0,sim.SpentCents);
                Assert.AreEqual(0,sim.Coins);
                Assert.AreEqual(0,sim.Earned);
                Assert.AreEqual(0,sim.Spent);
                rows.AppendLine($"{sim.Tick},{Lift},{current},{unit},{progress},{sim.Coins},{sim.Spent}");
                sum+=unit;previous=current;
                if(Balance.SeatMilestone(Lift,UpgradeAxis.Primary,current))
                {
                    Assert.IsFalse(hud.EndUpgrade(true));
                    Assert.IsTrue(hud.BeginUpgrade(now));
                }
            }
            hud.EndUpgrade(true);
            Step(24);
            Assert.AreEqual(400,previous);
            Assert.AreEqual(400,sim.Level(Lift));
            Assert.AreEqual(498875700,sum);
            Assert.IsFalse(sim.Offer(Lift).CanBuy);
            Assert.IsFalse(sim.Offer(Facility.Black).CanBuy);
            Assert.IsTrue(sim.Offer(Facility.Blue).CanBuy);
            game.SwitchProfile();hud.Refresh();
            Assert.IsFalse(hud.Selected.HasValue);
            Assert.AreEqual(100,game.Simulation.Coins);
            Assert.Zero(game.Simulation.Occupied);
            Assert.AreEqual(1,game.Simulation.Level(Lift));
            Assert.IsFalse(game.Simulation.Unlimited);
            // Resume the historical low-wallet validation with its explicit seeded fixture.
            game.SetTestStation(new StationSimulation(420, true, false));
            hud.Refresh();
            hud.ShowService(Lift);Step(9);
            Assert.IsTrue(hud.BeginUpgrade(now));
            Step(1);
            Assert.IsTrue(hud.EndUpgrade(true));
            Step();
            Assert.AreEqual(0,game.Simulation.CoinsCents);
            Assert.AreEqual(2000,game.Simulation.SpentCents);
            Assert.IsFalse(hud.BeginUpgrade(now));
            while (!game.Simulation.Offer(Lift).CanBuy && game.Simulation.Tick < 900) Step();
            long savedBalance=game.Simulation.CoinsCents;
            Assert.IsTrue(hud.BeginUpgrade(now));
            Step(5);
            game.SwitchProfile();hud.Refresh();
            hud.EndUpgrade(true);Step(18);
            Assert.IsTrue(game.Simulation==trial && trial.Level(Lift)==400 && trial.Spent==0 && trial.Coins==0);
            game.SwitchProfile();hud.Refresh();
            Assert.AreEqual(2,game.Simulation.Level(Lift));
            Assert.AreEqual(savedBalance,game.Simulation.CoinsCents);
            var args=System.Environment.GetCommandLineArgs();
            int a=System.Array.IndexOf(args,"-proof");
            if(a>=0)File.WriteAllText(Path.Combine(args[a+1],"EssaiSansRecette.csv"),rows.ToString());
            Debug.Log($"SNOWLIFT ESSAI zéro recette, parc {trial.Capacity}, postes {trial.GateCount}/{trial.RentalCount}, {previous} pour {sum} centimes affichés et {trial.Spent} prélevé. Normal {game.Simulation.Coins} et niveau {game.Simulation.Level(Lift)}.");
            yield return null;
        }
    }
}
#endif
