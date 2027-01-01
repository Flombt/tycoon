using UnityEngine;
using static UnityEngine.Mathf;
using static Snowlift.SpruceWay;

namespace Snowlift
{
    // Une réservation vaut pour toute la traversée. Une fermeture ne la révoque jamais.
    public sealed partial class StationSimulation
    {
        // Le téléski des Épicéas est un achat autonome; le second tour reste inclus dans le forfait.
        public long LoopClock => s.linkClock;
        public int ExtraRuns => s.extraRuns;
        public int LoopQueue => CountLink(LoopPhase.Approach, LoopPhase.Waiting);
        public int LoopRiders => CountLink(LoopPhase.Towing, LoopPhase.Towing);
        public int LoopGuests => CountLink(LoopPhase.Approach, LoopPhase.Encore);
        public int ToNextBar => Interval - (int)(LoopClock % Interval);
        public bool LinkAvailable => ActiveLevel(Facility.Blue) == 1 && ActiveLevel(Facility.SpruceTow) == 1 &&
            !Snow(1).Closed && LoopQueue < Seats;
        public bool LoopRunning => ActiveLevel(Facility.Blue) == 1 && ActiveLevel(Facility.SpruceTow) == 1 &&
            (!Snow(1).Closed || Draining);

        bool Draining
        {
            get
            {
                foreach(var v in s.visitors)
                    if(v.OnLink && (v.loop!=LoopPhase.Traverse || Tick-v.phaseStart<=20))return true;
                return false;
            }
        }

        int CountLink(LoopPhase first, LoopPhase last)
        {
            int n=0;
            foreach(var v in s.visitors) if(v.loop>=first && v.loop<=last) n++;
            return n;
        }

        public Visitor BarRider(int bar)
        {
            foreach(var v in s.visitors) if(v.loop==LoopPhase.Towing && v.bar==bar)return v;
            return null;
        }
        public Visitor NextTow
        {
            get
            {
                foreach(var v in s.visitors)
                    if(v.loop==LoopPhase.Waiting && v.linkDistance>=Spur.Length &&
                       Tick-v.phaseStart+ToNextBar>=10)return v;
                return null;
            }
        }

        // Les scolaires ont un horaire court. Un groupe sur cinq a réservé un retour express.
        // On utilise son identifiant et non un tirage dans la séquence des voitures.
        public bool CanRepeat(Visitor v)
        {
            if(FrontReserved || v==null || v.trail!=1 || v.loop!=LoopPhase.None || v.cancelled || v.completed ||
                v.Gear!=GearKind.Skis || v.schoolBus || !v.paid || !LinkAvailable || v.attraction!=default)return false;
            if(v.ByBus)return true;
            return v.carId%5!=0 && vehicles.TryGetValue(v.carId,out var car) && car.returned==0;
        }

        bool TryLink(Visitor g)
        {
            if(!CanRepeat(g))return false;
            g.enteredLink=Tick;
            g.linkDistance=0;
            g.phaseOrigin=g.position;
            g.loop=LoopPhase.Approach;
            g.segment++;
            return true;
        }

        void AdvanceCable()
        {
            if(!LoopRunning)return;
            var guest=ToNextBar==1?NextTow:null;
            s.linkClock++;
            if(guest==null)return;
            guest.loop=LoopPhase.Towing;
            guest.boardClock=LoopClock;
            guest.bar=(int)(LoopClock%Cycle)/Interval;
            guest.phaseStart=Tick;

        }

        float LimitOnSpur(Visitor g)
        {
            float end=Spur.Length;
            foreach(var other in s.visitors)
            {
                if(g==other)continue;
                if(other.loop==LoopPhase.Towing)
                    end=Min(end,Spur.Length+other.TowTicks(LoopClock)*SpruceWay.Step-1.68f);
                else if((other.loop==LoopPhase.Approach || other.loop==LoopPhase.Waiting) &&
                    (other.enteredLink<g.enteredLink || other.enteredLink==g.enteredLink && other.id<g.id))
                    end=Min(end,other.linkDistance-1.68f);
            }
            return Max(g.linkDistance,end);
        }

        bool MergeBusy(Visitor g)
        {
            foreach(var other in s.visitors)
            {
                if(g==other || other.trail!=1)continue;
                if(other.IsSkiing && !other.OnLink && other.slopeDistance>Join-6 && other.slopeDistance<Join+2.35f)return true;
                if(other.loop==LoopPhase.Traverse && other.linkDistance>g.linkDistance &&
                   other.linkDistance<g.linkDistance+2.15f)return true;
            }
            return false;
        }

        static Vector3 OnSpur(Visitor g,float d)
        {
            var p=Spur.Position(d);
            return p+(g.phaseOrigin-Spur.Position(0))*(1f-SmoothStep(0,1,d/2.1f));
        }

        void AdvanceLink(Visitor g)
        {
            var prev=g.position;
            if(g.loop==LoopPhase.Towing)
            {
                int k=g.TowTicks(LoopClock);
                g.position=Tow(k);
                g.forward=(Tow(k+7)-Tow(k-7)).normalized;
                if(k>=RideTicks)
                {
                    g.loop=LoopPhase.Traverse;
                    g.phaseStart=Tick;
                    g.linkDistance=0;
                    TryLesson(g);
                }
            }
            else if(g.loop==LoopPhase.Traverse)
            {
                float d=g.linkDistance;
                float next=Min(SpruceWay.Summit.Length,d+Min(3.43f,2.4f+d*.42f)*StepSeconds);
                if(next>SpruceWay.Summit.Length-2.7f && MergeBusy(g))
                    next=Max(d,SpruceWay.Summit.Length-2.7f);
                g.linkDistance=next;
                g.position=SpruceWay.Summit.Position(next);
                float blend=SmoothStep(0,1,(next-SpruceWay.Summit.Length+2.4f)/2.4f);
                if(blend>0)g.position=Vector3.Lerp(g.position,
                    DomainLayout.RunPoint(1,Join,0,g.id,BumpsCount(1),SlalomCount(1),Snow(1)),blend);
                g.forward=SpruceWay.Summit.Direction(next);
                if(next>=SpruceWay.Summit.Length)
                {
                    g.loop=LoopPhase.Encore;
                    g.slopeDistance=Join;
                    // Même billet et même tarif. Reprendre sur les bosses réellement présentes.
                    g.skiLane=0;
                    g.segment++;
                    PlaceOnSlope(g,DomainLayout.Slope(1));
                }
            }
            else
            {
                float d=g.linkDistance;
                float end=LimitOnSpur(g);
                float pace=Min(3.24f,Min(1.35f+d*.98f,1.14f+Max(0,end-d)*1.13f));
                g.linkDistance=Min(end,d+pace*StepSeconds);
                g.position=OnSpur(g,g.linkDistance);
                var dir=OnSpur(g,g.linkDistance+.29f)-OnSpur(g,Max(0,g.linkDistance-.29f));
                if(dir.sqrMagnitude>.0001f)g.forward=dir.normalized;
                if(g.linkDistance>=Spur.Length)
                {
                    if(d<Spur.Length)g.phaseStart=Tick;
                    g.loop=LoopPhase.Waiting;
                    g.forward=Vector3.forward;
                }
                else if(g.linkDistance>=Spur.Length-4.9f)g.loop=LoopPhase.Waiting;
            }
            g.speed=(g.position-prev).magnitude*Balance.Hz;
            g.distanceWalked+=(g.position-prev).magnitude;
        }

        void ValidateLink()
        {
            bool ready=ActiveLevel(Facility.Blue)>0 && ActiveLevel(Facility.SpruceTow)>0;
            Require(LoopClock>=0 && LoopClock<=Tick && s.extraRuns>=0 &&
                s.extraRuns<=Runs(1) && LoopQueue<=Seats && (ready || LoopClock==0 && ExtraRuns==0),"Exploitation des Épicéas incohérente");
            int used=0;
            foreach(var v in s.visitors)
            {
                if(v.loop==LoopPhase.None)continue;
                Require(ready && v.trail==1 && v.paid && !v.cancelled && !v.schoolBus &&
                    v.enteredLink>0 && v.enteredLink<=Tick && (uint)v.loop<=(uint)LoopPhase.Finished,
                    "Visite hors itinéraire");
                if(v.loop==LoopPhase.Finished)
                {
                    Require(v.completed && ExtraRuns>0,"Retour de la boucle absent");
                    continue;
                }
                if(v.state==VisitState.Lesson && v.loop==LoopPhase.Traverse)continue;
                Require(v.IsSkiing && v.Gear==GearKind.Skis && !v.completed &&
                    !Snow(1).Working,"Réservation de boucle invalide");
                if(v.loop==LoopPhase.Towing)
                {
                    Require((uint)v.bar<Bars && (used&(1<<v.bar))==0 && v.boardClock>=0 &&
                        v.boardClock%Cycle==v.bar*Interval && v.boardClock<=LoopClock &&
                        LoopClock-v.boardClock<RideTicks &&
                        (Tow(v.TowTicks(LoopClock))-v.position).sqrMagnitude<.0004f,"Perche occupée ou hors trajet");
                    used|=1<<v.bar;
                }
                else if(v.loop==LoopPhase.Traverse)
                    Require(v.linkDistance>=0 && v.linkDistance<=SpruceWay.Summit.Length,"Sortie vers la Bleue invalide");
                else if(v.loop==LoopPhase.Encore)
                    Require(v.slopeDistance>=Join,"Seconde descente hors piste");
                else Require(v.linkDistance>=0 && v.linkDistance<=Spur.Length &&
                        (v.position-OnSpur(v,v.linkDistance)).sqrMagnitude<.0004f,"Sas invalide");
            }
        }
    }
}
