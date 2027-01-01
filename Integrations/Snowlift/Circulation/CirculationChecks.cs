using System;
using Snowlift;
using Snowlift.Tests;
class CirculationChecks {
 static void Check(bool value,string label){if(!value)throw new Exception(label);Console.WriteLine("PASS "+label);}
 static void Main(){
  var game=StationSimulation.NewProfile(false);
  Check(game.Tick==0 && game.CoinsCents==10000 && game.Parked==0 && game.Occupied==0 && game.Cars.Count==0 && game.Visitors.Count==0 && !game.Unlimited,"career-tick-zero-100-euros-empty");
  for(int i=0;i<150 && game.Cars.Count==0;i++)game.Step(StationSimulation.StepSeconds);
  Check(game.Cars.Count==1 && game.Tick<=150 && game.Parked==0 && game.CoinsCents==10000,"first-arrival-under-5-seconds tick="+game.Tick);
  var resumed=StationSimulation.Restore(game.Export()); Check(resumed.CoinsCents==game.CoinsCents && resumed.Cars.Count==game.Cars.Count && resumed.Cars[0].Position==game.Cars[0].Position,"restore-arrival-no-reset");
  var old=game.Export(); old.version=17; resumed=StationSimulation.Restore(old); Check(resumed.Export().version==18 && resumed.CoinsCents==game.CoinsCents,"migrate-v17-without-reset");
  Check(StationSimulation.NewProfile(true).Unlimited,"explicit-trial-preserved");
  var layout=new SimLayoutTests(); layout.SortieCoteDroitSurLesDeuxParkingsEtProlongementContinu(); Console.WriteLine("PASS right-lane-32-spaces");
  layout.RepriseDesDepartAncienEtNouveauSansChangerDePosition(); Console.WriteLine("PASS old-and-new-departure-restoration");
  layout.E10LesTrenteDeuxEmplacementsOntDesClesFixesEtUnTrajetContinu(); Console.WriteLine("PASS parking-joins");
  var parking=new SimParkingContactTests(); parking.E10PassagesForceChaqueSensEtLesDeuxOrdresDePriorite(); Console.WriteLine("PASS E10 crossings");
  parking.E10SATLesManoeuvresRespectentLesVoituresLesTrottoirsEtLesPietons(); Console.WriteLine("PASS E10 manoeuvres");
 }
}
