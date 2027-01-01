using System;
using System.Collections.Generic;
using UnityEngine;
using static Snowlift.SorbiersLine;

namespace Snowlift
{
    public sealed partial class StationSimulation
    {
        public IReadOnlyList<SorbiersCar> RedCars=>s.fleet.cars;
        internal int SorbiersAmount(int coins)=>SeasonCents(100*coins);
        public int SorbiersFare=>ActivitySale(Facility.Sorbiers,100*SorbiersLine.Fare(1,s.sorbiers.size,s.sorbiers.terminals));
        const Facility RedLine=Facility.Sorbiers;

        internal bool TrySorbiers(Visitor g)
        {
            var a=s.sorbiers;
            if(a.level==0 || (uint)g.trail>=2 || g.attraction==RedLine)return false;
            uint draw=unchecked((uint)g.id*2246822519u+3266489917u);
            draw^=draw>>16;
            // Convertir le tirage complet en percentile sans privilégier les bits faibles.
            int percentile=(int)(((ulong)draw*100)>>32);
            if(percentile>=Interest(a))return false;
            // Une réservation pendant la marche évite d'envoyer un client vers une file déjà pleine.
            if(Incoming(RedLine)>=Places(a.line)){a.lost++;return false;}
            g.attraction=RedLine;
            g.rideStage=RideStage.Approach;
            g.bank=g.along=0;
            g.partner=g.window=g.model=g.course=g.linePlace=0;
            Walk(g,VisitState.Activity,ApproachFor(a.line));
            return true;
        }

        int Before(Visitor g,RideStage stage)
        {
            int rank=0;
            foreach(var v in s.visitors)
                if(At(v,RedLine) && v.rideStage==stage && v.rank<g.rank)rank++;
            return rank;
        }
        void SorbiersGate(Visitor g,ActivityState a)
        {
            int before=Before(g,RideStage.Waiting);
            int i=Math.Max(before,g.linePlace);
            int fence=Model(a.line);
            if(!ActivityMove(g,SorbiersLine.Queue(fence,i),2.25f))return;
            g.forward=Vector3.forward;
            if(i>before){g.linePlace--;return;}
            if(before>0 || a.end!=0 && a.building==UpgradeAxis.Gates)return;
            int busy=0;
            foreach(var v in s.visitors)
                if(At(v,RedLine) && v.rideStage==RideStage.Counter)
                {
                    if (v.waypoint < v.route.Length) return;
                    busy |= 1 << v.window;
                }
            for(int j=0;j<Readers(a.gates);j++)
            {
                if((busy&(1<<j))!=0)continue;
                g.window=j;
                g.rideStage=RideStage.Counter;
                g.ready=Tick+4*Balance.Hz;
                g.phaseTarget=Gate(Math.Max(a.gates,fence),j)+Vector3.up*.03f;
                var entry=g.phaseTarget+Vector3.back*.86f;
                // Attendre devant son lecteur, hors du couloir transversal.
                Walk(g, VisitState.Activity, new[]{new Vector3(g.position.x,entry.y,entry.z),entry,
                    g.phaseTarget+Vector3.back*.39f});
                return;
            }
        }

        void BoardRed(Visitor g)
        {
            if(!WalkLink(g))return;
            int place=Before(g,RideStage.Platform);
            int column=place%9;
            var pad=Dock+new Vector3((column+1)/2*(column%2==0?-.63f:.63f),0,-.12f-.62f*(place/9));
            if(!ActivityMove(g,pad,3.3f) || place>0)return;
            g.forward=Vector3.forward;
            for(int i=0;i<RedCars.Count;i++)
            {
                var car=RedCars[i];
                if(!car.AtBase || car.Door<.99f || car.phase>.074)continue;
                int taken=0;
                foreach(var v in s.visitors)
                    if(At(v,RedLine) && v.rideStage==RideStage.Ascent && v.course==i)taken++;
                if(taken>=car.Capacity)continue;
                g.course=i;
                g.linePlace=taken/2+(taken%2)*car.Capacity/2;
                g.rideStage=RideStage.Ascent;
                g.phaseOrigin=g.position;
                g.phaseStart=Tick;
                g.transition=0;
                return;
            }
        }

        void AscendRed(Visitor g)
        {
            var car=RedCars[g.course];
            var seat=car.Seat(g.linePlace,out var look);
            float walk=Mathf.Clamp01((Tick-g.phaseStart)/(Balance.Hz*.62f));
            g.transition=walk;
            g.position=Vector3.Lerp(g.phaseOrigin,seat,walk);
            g.forward=Vector3.Lerp(Vector3.forward,look,walk).normalized;
            int row=car.Capacity/2;
            int order=2*(row-1-g.linePlace%row)+g.linePlace/row;
            // La rangée côté quai se dégage avant la suivante. Au réglage
            // le plus rapide, les dix places sortent avant la fermeture.
            if(!car.AtPeak || car.Door<.99f || car.phase<1.114+order*.0058)return;
            g.phaseOrigin=seat;
            g.phaseStart=Tick;
            g.rideStage=RideStage.ExitCabin;
        }

        void SlideRed(Visitor g)
        {
            var run=DomainLayout.SorbiersRun;
            float stop=StopBeforeMerge;
            float limit=run.Length;
            foreach(var v in s.visitors)
            {
                if(v==g)continue;
                if(At(v,RedLine) && v.rideStage==RideStage.Down && v.along>g.along)
                    limit=Mathf.Min(limit,v.along-2.15f);
                if(v.IsSkiing && v.trail==1 && v.slopeDistance>Merge-6 && v.slopeDistance<Merge+3 && g.along<=stop)
                    limit=Mathf.Min(limit,stop);
            }
            if(Snow(1).Closed && g.along<=stop)limit=Mathf.Min(limit,stop);
            float distance=Mathf.Min(6.7f,Mathf.Sqrt(4+g.along*4.2f))*StepSeconds;
            g.along=Mathf.Max(g.along,Mathf.Min(limit,g.along+distance));
            Vector3 Track(float d)
            {
                var point=run.Position(d);
                var dir=run.Direction(d);
                var side=Vector3.Cross(Vector3.up,dir).normalized;
                float lateral=.42f*Mathf.Sin(d*.45f+g.id)*Mathf.Clamp01(d/3)*Mathf.Clamp01((stop-d)/3);
                point+=side*lateral;
                point.y=DomainLayout.Height(point.x,point.z)+.14f+DomainLayout.SorbiersRoll(d,lateral);
                if(d>stop)
                {
                    var target=DomainLayout.RunPoint(1,Merge,0,g.id,BumpsCount(1),SlalomCount(1),Snow(1));
                    point=Vector3.Lerp(point,target,Mathf.SmoothStep(0,1,(d-stop)/(run.Length-stop)));
                }
                return point;
            }
            g.position=Track(g.along);
            g.forward=(Track(Mathf.Min(run.Length,g.along+.5f))-Track(Mathf.Max(0,g.along-.5f))).normalized;
            g.bank=Mathf.Clamp(-Vector3.Cross(run.Direction(g.along-.6f),run.Direction(g.along+.6f)).y*23,-17,17);
            if(g.along<run.Length)return;
            g.rideStage=RideStage.Joining;
            g.trail=1;
            g.skiLane=0;
            g.slopeDistance=Merge;
            g.bumpsLevel=Level(Facility.Blue,UpgradeAxis.Bumps);
            g.slalomLevel=Level(Facility.Blue,UpgradeAxis.Slalom);
            g.state=VisitState.Skiing;
            PlaceOnSlope(g,DomainLayout.Slope(1));
        }

        void AdvanceSorbiers(Visitor g)
        {
            var a=s.sorbiers;
            switch(g.rideStage)
            {
                case RideStage.Approach:
                    if(!WalkLink(g))return;
                    g.rank=++s.nextQueue;
                    g.linePlace=LastMark(Model(a.line));
                    a.peak=Math.Max(a.peak,ActivityQueue(RedLine)+1);
                    g.rideStage=RideStage.Waiting;
                    break;
                case RideStage.Waiting:SorbiersGate(g,a);break;
                case RideStage.Counter:
                    if(!WalkLink(g) || Tick<g.ready-Balance.Hz/2)return;
                    if(!ActivityMove(g,g.phaseTarget,2.4f) || Tick<g.ready)return;
                    a.sold++;
                    g.rideStage=RideStage.Platform;
                    Walk(g,VisitState.Activity,new[]{g.phaseTarget+Vector3.forward*1.04f});
                    g.rank=++s.nextQueue;
                    Credit(g.id,StationEventKind.ActivityTicket,RedLine,SorbiersFare,0,UpgradeAxis.Primary);
                    break;
                case RideStage.Platform:BoardRed(g);break;
                case RideStage.Ascent:AscendRed(g);break;
                case RideStage.ExitCabin:
                    float t=Mathf.Clamp01((Tick-g.phaseStart)/(Balance.Hz*.62f));
                    g.transition=1-t;
                    g.position=Vector3.Lerp(g.phaseOrigin,Exit,t);
                    g.forward=Vector3.forward;
                    if(t<1)return;
                    g.rideStage=RideStage.Summit;
                    Walk(g,VisitState.Activity,new[]{Exit+Vector3.left*5.6f,DomainLayout.SorbiersRun.Position(0)});
                    break;
                case RideStage.Summit:
                    if(!WalkLink(g) || Tick<a.release)return;
                    foreach(var ahead in s.visitors)
                        if(At(ahead,RedLine) && ahead.rideStage==RideStage.Down && ahead.along<2.15f)return;
                    a.release=Tick+Balance.Hz*2;
                    g.rideStage=RideStage.Down;
                    g.along=0;
                    break;
                case RideStage.Down:SlideRed(g);break;
            }
        }

        void ValidateSorbiers()
        {
            var a=s.sorbiers;
            var fleet=s.fleet;
            foreach(var axis in Axes)
                Require(a.Current(axis)>=(axis==UpgradeAxis.Primary?0:1) && a.Paid(axis)<=Max(axis),"Niveau de télécabine invalide");
            Require((a.Paid(UpgradeAxis.Primary)==0 || ActivityUnlocked(RedLine)) &&
                (a.end==0 || a.end>Tick && Max(a.building)>0) && a.lost>=0 && a.sold>=a.completed && a.completed>=0 &&
                (a.level==0?RedCars.Count==0:RedCars.Count>=3 && RedCars.Count<=Cars(a.count)) &&
                (uint)fleet.selected<9 && (fleet.owned&1)==1 && (uint)fleet.owned<512 && (fleet.owned&(1<<fleet.selected))!=0,
                "Télécabine incohérente");
            foreach(var c in RedCars)
                Require(c.phase>=0 && c.phase<2.2 && c.size>=1 && c.size<=a.size,"Cabine invalide");
            int reserved=0,readers=0;
            var seatsTaken=new HashSet<int>();
            foreach(var g in s.visitors)
            {
                if(!At(g,RedLine))continue;
                Require(a.level>0 && g.paid && (g.completed || g.Direct) && !g.cancelled && (uint)g.trail<2 &&
                    g.rideStage is RideStage.Approach or RideStage.Waiting or RideStage.Counter or RideStage.Platform or
                        RideStage.Ascent or RideStage.ExitCabin or RideStage.Summit or RideStage.Down,
                    "Trajet de télécabine invalide");
                if(g.rideStage==RideStage.Ascent || g.rideStage==RideStage.ExitCabin)
                    Require((uint)g.course<RedCars.Count && (uint)g.linePlace<RedCars[g.course].Capacity &&
                        seatsTaken.Add(g.course*10+g.linePlace),"Place de télécabine indisponible");
                if(g.rideStage==RideStage.Waiting)Require((uint)g.linePlace<=LastMark(Model(a.line)),"File invalide");
                if(g.rideStage is RideStage.Waiting or RideStage.Approach)
                    Require(++reserved<=a.Capacity,"File des Sorbiers saturée");
                if(g.rideStage==RideStage.Counter)
                {
                    Require((uint)g.window<Readers(a.gates) && (readers&(1<<g.window))==0,"Portillon invalide");
                    readers|=1<<g.window;
                }
            }
        }
    }
}
