using System;
using Snowlift;
class PacingChecks
{
    static void Check(bool yes,string label) { if(!yes)throw new Exception(label);Console.WriteLine("PASS "+label); }
    static void Main()
    {
        var game=StationSimulation.NewProfile(false); game.DeparturesEnabled=false;
        int launched=0,arrived=0; bool restored=false;
        long[] starts=new long[8],parked=new long[8]; int[] seconds={5,27,29,31,31,31,30,12};
        while(arrived<8 && game.Tick<300*Balance.Hz)
        {
            game.Step(StationSimulation.StepSeconds);
            if(game.Cars.Count>launched) starts[launched++]=game.Tick;
            if(game.Arrived>arrived)
            {
                parked[arrived]=game.Tick;
                if(game.Export().nextArrival-game.Tick != seconds[arrived]*Balance.Hz) throw new Exception("arrival deadline");
                arrived++;
            }
            if(!restored && arrived==2 && game.Tick==parked[1]+7*Balance.Hz)
            {
                long deadline=game.Export().nextArrival;
                game=StationSimulation.Restore(game.Export());
                restored=game.Export().gradualCareer && game.Export().nextArrival==deadline;
            }
        }
        Check(starts[0]==11,"first arrival unchanged tick 11");
        Check(arrived==8 && launched==8,"eight real cars");
        for(int i=1;i<8;i++) Check(starts[i]-parked[i-1]==seconds[i-1]*Balance.Hz,"parking-to-car "+(i+1)+" gap "+seconds[i-1]+"s");
        Check(restored,"opening deadline survives restore");
        Check(parked[7]>=225*Balance.Hz && parked[7]<=255*Balance.Hz,"eight parked near four minutes; tick="+parked[7]);
        Check(!StationSimulation.NewProfile(true).Export().gradualCareer,"trial unchanged");
        Console.WriteLine("SPAWN_TICKS "+string.Join(",",starts)); Console.WriteLine("PARK_TICKS "+string.Join(",",parked));
    }
}
