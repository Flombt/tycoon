using System;
using System.Collections.Generic;
using Snowlift;
using UnityEngine;
using static Snowlift.StationSimulation;

// Compile with the runtime sources. Each empty lift receives exactly 12 guests.
// Only for loading the queue, hold the next chair back and accelerate the till.
// Restore regular headways and fares before boarding, then follow all passengers.
static class Chairs
{
    static void Check(bool success, string reason)
    {
        if (!success) throw new InvalidOperationException(reason);
    }

    static void Advance(StationSimulation game, int ticks)
    {
        for (int i=0; i<ticks; ++i) game.Step(StepSeconds);
    }

    static void Wait(StationSimulation game, Func<bool> ready, int seconds, string what)
    {
        long end = game.Tick + seconds * Balance.Hz;
        while (!ready() && game.Tick < end) game.Step(StepSeconds);
        Check(ready(),what+" t="+game.Tick);
    }

    static void Buy(StationSimulation game, Facility f, UpgradeAxis axis, int target)
    {
        while (game.Level(f, axis)<target)
        {
            var offer=game.Offer(f,axis);
            Check(offer.CanBuy, f+" "+axis+" "+offer.Reason);
            game.Request(offer);
            game.Step(StepSeconds);
            Check(game.LastAccepted && game.Level(f,axis)==offer.Target,game.LastReason);
        }
    }

    // The sweep test uses the same compact pitch as the pivots of the new
    // seats. Interpolate the gap between two customers over a complete tick.
    static void Margins(StationSimulation game, int lift, ref float gap, ref float sweep)
    {
        for(int i=0;i<game.Visitors.Count;i++)
        {
            var guest=game.Visitors[i];
            if(guest.Lift!=lift) continue;
            bool leaving=guest.State==VisitState.Unloading;
            if(!leaving && guest.State!=VisitState.LiftQueue && guest.State!=VisitState.Boarding) continue;
            for(int j=0;j<i;j++)
            {
                var other=game.Visitors[j];
                if(other.Lift!=lift) continue;
                if(leaving ? other.State!=VisitState.Unloading :
                    other.State!=VisitState.LiftQueue && other.State!=VisitState.Boarding) continue;
                var start=guest.PreviousPosition-other.PreviousPosition;
                var delta=guest.Position-other.Position-start;
                float t=delta.sqrMagnitude<1e-7f ? 1 :
                    Mathf.Clamp01(-Vector3.Dot(start,delta)/delta.sqrMagnitude);
                gap=Math.Min(gap,(start+t*delta).magnitude);
            }
            if(lift==2 || guest.State!=VisitState.LiftQueue) continue;
            foreach(var chair in game.Chairs)
            {
                if(chair.Lift!=lift || chair.Distance<.72f*DomainLayout.Cable(lift).Length) continue;
                var d=guest.Position-chair.Position;
                var right=Vector3.Cross(Vector3.up,chair.Forward).normalized;
                float x=Math.Abs(Vector3.Dot(d,right))-.05f-.5f*chair.Capacity*DomainLayout.Pitch(lift,chair.Capacity);
                float z=Math.Abs(Vector3.Dot(d,Vector3.Cross(right,Vector3.up)))-.354f;
                sweep=Math.Min(sweep,Math.Max(x,z));
            }
        }
    }

    static void Retrofit()
    {
        var b=new Balance();
        var sim=new StationSimulation(seedStation:false,unlimited:true,balance:b) { ArrivalsEnabled=false };
        var f=Facility.Turquoise;
        Buy(sim,f,UpgradeAxis.Fare,49);
        Check(!sim.Offer(f).CanBuy,"Palier anticipé");
        Buy(sim,f,UpgradeAxis.Fare,50);
        Check(sim.SeatTarget(0)==2 && sim.Offer(f).CanBuy,"Palier sans achat séparé");
        Check(sim.DispatchGroup(true,true)>0,"Duo absent");
        Wait(sim,()=>sim.Boardings(0)>0,160,"Embarquement avant achat");
        int id=0, chairId=0, slot=0;
        foreach(var guest in sim.Visitors)
            if(guest.ChairId>0) {id=guest.Id; chairId=guest.ChairId; slot=guest.Seat; break;}
        Check(id>0,"Aucun passager");
        Buy(sim,f,UpgradeAxis.Primary,2);
        sim=Restore(sim.Export(),b);
        var chair=sim.FindChair(chairId);
        Check(chair.Capacity==2 && chair.Occupants[slot]==id && sim.SeatTarget(0)==3,
            "Une transaction a déplacé le passager en vol");
        Wait(sim,()=>sim.UpdatedChairs(0)==sim.FleetSize(0),100,"Remplacement à vide");
        Check(chair.Capacity==3 && chair.Occupants[slot]!=id,"Rénovation en charge");
        Console.WriteLine("OK palier 50, achat et reprise en vol, rééquipement au retour");
    }

    static void Exercise(int lift, int level, bool accelerated)
    {
        var f = (Facility)((int)Facility.Turquoise+lift);
        var b = new Balance();
        var sim = new StationSimulation(seedStation:false,unlimited:true,balance:b) { ArrivalsEnabled=false };
        if (lift!=0)
        {
            var state=sim.Export();
            state.seasonRuns[0]=state.runs[0]=42;
            state.seasonRuns[1]=state.runs[1]=8;
            for (int i=0;i<3;i++) state.active[i]=state.levels[i]=2;
            sim=Restore(state,b);
            Buy(sim, Facility.Season, UpgradeAxis.Primary, 2);
            Wait(sim, ()=>sim.Occupied==0,400,"Vidange de saison");
            Buy(sim,lift==1 ? Facility.Red : Facility.Black,UpgradeAxis.Primary,1);
            Advance(sim,30);
        }
        void Equip(Facility facility,int size,bool fast)
        {
            Buy(sim,facility,UpgradeAxis.Fare,Balance.MaxLevel(facility,UpgradeAxis.Fare));
            Check(sim.Level(facility)==1, "Un palier ne doit pas offrir des sièges");
            Buy(sim,facility,UpgradeAxis.Primary,size);
            if(fast) Buy(sim,facility,UpgradeAxis.Speed,Balance.MaxLevel(facility,UpgradeAxis.Speed));
        }
        if(lift==1) Equip(Facility.Turquoise,7,true);
        Equip(f,level,accelerated);
        Advance(sim,Balance.SpeedRamp);
        int seats=lift==2 ? 2+level*2 : 1+level;
        Check(sim.SeatTarget(lift)==seats,"Capacité cible");
        Wait(sim,()=>sim.UpdatedChairs(lift)==sim.FleetSize(lift),110,"Atelier");
        int before=sim.SeatsOffered(lift);
        Wait(sim,()=>sim.SeatsOffered(lift)>before,30,"Retour de siège");
        int period=b.liftInterval[lift], ticket=b.ticketDuration[0];
        b.liftInterval[lift]=40000;
        b.ticketDuration[0]=15;
        Array.Clear(b.trailWeight,0,b.trailWeight.Length);
        b.trailWeight[lift==0 ? 0 : lift+1]=1;
        for(int i=0;i<3;i++)
        {
            Wait(sim,()=>sim.PassingCar==null,25,"Accès de groupe");
            Check(sim.DispatchGroup(true,true,true,true)>0,"Groupe refusé");
        }
        Wait(sim,()=>sim.LiftWaiting(lift)==12,260,"File complète");
        Advance(sim,100);
        b.liftInterval[lift]=period;
        b.ticketDuration[0]=ticket;

        var boarded=new HashSet<long>();
        var unloaded=new HashSet<long>();
        int peak=0;
        long earned=0;
        void Event(StationEvent e)
        {
            if(e.Facility!=f) return;
            if(e.Kind==StationEventKind.Boarded)
            {
                Check(boarded.Add(e.Id),"Double embarquement");
                Check(e.AmountCents==sim.FareCents(f),"Prix différent de la fiche");
                earned+=e.AmountCents;
            }
            if(e.Kind==StationEventKind.Unloaded)
                Check(boarded.Contains(e.Id) && unloaded.Add(e.Id),"Dépose incohérente");
        }
        sim.Happened+=Event;
        float gap=float.MaxValue, sweep=float.MaxValue;
        bool reloaded=false;
        long begin=sim.Tick;
        while(sim.Occupied>0 && sim.Tick<begin+430*Balance.Hz)
        {
            sim.Step(StepSeconds);
            Margins(sim,lift,ref gap,ref sweep);
            foreach(var chair in sim.Chairs)
            {
                if(chair.Lift!=lift) continue;
                Check(chair.Capacity==seats,"Capacité réelle");
                peak=Math.Max(peak,chair.Count);
                for(int slot=0;slot<chair.Capacity;slot++)
                {
                    if(chair.Occupants[slot]==0) continue;
                    var guest=sim.FindVisitor(chair.Occupants[slot]);
                    Check(guest.ChairId==chair.Id && guest.Seat==slot,"Place fantôme");
                    if(!guest.IsRiding) continue;
                    var seat=DomainLayout.Seat(lift,chair.Position,chair.Forward,slot,seats);
                    Check((seat-guest.Position).sqrMagnitude<.0001f,"Décalage passager");
                }
            }
            if(!reloaded && peak==seats)
            {
                long cash=sim.CoinsCents;
                sim=Restore(sim.Export(),b);
                sim.Happened+=Event;
                Check(sim.CoinsCents==cash,"Crédit pendant la reprise");
                reloaded=true;
            }
        }
        Check(gap>=(lift==2?.45f:.34f) && sweep>=.17f,"Interférence au quai");
        Console.WriteLine($"{f} {seats} places, vitesse={sim.LiftSpeed(lift):F2}, pic={peak}, montées={boarded.Count}, sorties={unloaded.Count}, centimes={earned}, durée={(sim.Tick-begin)/(double)Balance.Hz:F1}s, écart={gap:F3}m{(lift==2?"":$", marge={sweep:F3}m")}");
        Check(peak==seats && reloaded && boarded.Count==12 && unloaded.Count==12 &&
            earned==12L*sim.FareCents(f) && sim.Occupied==0, "Débit, tarif ou vidange incorrect");
    }

    static void Main()
    {
        Retrofit();
        for(int lift=0;lift<=2;lift++)
        {
            int max=lift==2 ? 3 : 7;
            for(int level=1;level<=max;level++) Exercise(lift,level,false);
            Exercise(lift,max,true);
        }
    }
}
