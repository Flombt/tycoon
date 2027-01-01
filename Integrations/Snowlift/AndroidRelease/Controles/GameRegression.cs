using System;
using Snowlift;
class GameRegression {
 static void Main(){
  var game=new StationSimulation(420,true,false);
  for(int i=1;i<=9000;i++){
   game.Step(StationSimulation.StepSeconds);
   if(i%900==0) Console.WriteLine(string.Join("|",game.Tick,game.CoinsCents,game.SpentCents,game.Departed,game.Descents,game.Capacity,game.GateCount,game.RentalCount,game.Season,game.Level(Facility.Turquoise)));
  }
  game.MarkTime(1000);
  foreach(long moment in new long[]{1000,2800,2800,14000}) Console.WriteLine("absence|"+moment+"|"+game.ApplyAbsenceCents(moment)+"|"+game.CoinsCents);
  var early=new StationSimulation(420,true,false); early.MarkTime(1000); for(int i=0;i<30;i++)early.Step(StationSimulation.StepSeconds); Console.WriteLine("early|"+early.ApplyAbsenceCents(2800)+"|"+early.CoinsCents);
 }
}
