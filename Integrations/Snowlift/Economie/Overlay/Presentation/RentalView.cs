using UnityEngine;
using State = Snowlift.StationSimulation.VisitState;
using static UnityEngine.Mathf;

namespace Snowlift
{
    // Cet écran de la simulation lit uniquement les états confirmés. Tous
    // les pivots, outils, logements et variantes existent avant la partie.
    public sealed class RentalView : MonoBehaviour
    {
        public Transform[] sleeves=new Transform[3];
        public Transform[] hands = new Transform[3], heads = new Transform[3];
        public GameObject[] heelRests = new GameObject[4];
        public Transform bench, wheel, needle, coins, latch, tray;
        public Transform plaque;
        long awarded=-100;
        public MeshFilter drive, till;
        public Mesh[] drives = new Mesh[8], tills = new Mesh[8];
        public GameObject[] racks = new GameObject[5];
        public MeshFilter[] articles = new MeshFilter[RentalStock.Slots];
        public Mesh pairOnStand, pairOnReturn;
        public int SpeedGrade { get; private set; }
        public int FareGrade { get; private set; }
        public int StockLevel { get; private set; }
        public int Displayed(GearKind kind)
        {
            int n=0;
            for (int i=0;i<articles.Length;i++)
                if (RentalStock.Kind(i)==kind && articles[i].gameObject.activeInHierarchy) n++;
            return n;
        }
        public GearKind ReturnKind => state.Deposit < 0 ? GearKind.None : RentalStock.Kind(state.Deposit);
        public int ReturnNumber => state.Deposit < 0 ? 0 : RentalStock.Number(state.Deposit);
        readonly RentalStock state = new RentalStock();
        readonly float[] pose = new float[3];
        StationSimulation previous;
        int season, lastSpeed, lastFare, lastDeposit = -1;
        ulong lastMask;
        long lastTick, boost, sale;
        bool lastReduced;

        public static int Dye(GearKind kind,int number) =>
            number<=0 ? 0 : kind == GearKind.Snowboard ? (4 + 3*(number-1)) % 7 : (1 + 5*(number-1)) % 7;
        public static Vector3 DropPoint(GearKind kind,int blade=0) =>
            StationLayout.Point(-3.64f,7.75f+(kind==GearKind.Snowboard?0:blade==0?-.135f:.135f),1.09f);
        public static Quaternion DropRotation => Quaternion.Euler(-90,90,8);
        public static float TrayLift(float distance,bool reduced)
        {
            float t=SmoothStep(0,1,1-distance/.72f);
            return reduced ? (t>=1?1:0) : t*t;
        }

        // Les deux personnes se passent la même paire. Le bras de l'équipier
        // suit l'objet jusqu'à la prise de la moufle du visiteur.
        public const float Sleeve=.292f,Forearm=.309f;
        readonly Vector3[] handoff=new Vector3[3];
        readonly float[] reaching=new float[3];
        static Vector3 StandPosition(int desk,int i,bool board) =>
            StationLayout.RentalPoint(desk)+new Vector3(board?.475f:.415f+i*.112f,.829f,.735f);
        public static Vector3 PickupPosition(int desk,int i,bool board,Vector3 carried,float t) =>
            Vector3.Lerp(StandPosition(desk,i,board),carried,t)+Vector3.up*(.12f*Sin(PI*t));
        public static Vector3 Carried(int i,bool board) =>
            new Vector3(board?.347f:.29f+i*.112f,board?.782f:.704f,board?.188f:.243f);
        void Pass(StationSimulation.Visitor v,long tick,float pickup)
        {
            int i=v.Desk;
            bool board=v.LoanKind==GearKind.Snowboard;
            float reach=Smoothed(-32,-19,tick-v.FinishAt)*(1-Smoothed(.52f,.91f,pickup));
            if(reach<=0)return;
            var middle=board ? Carried(0,true) : (Carried(0,false)+Carried(1,false))*.5f;
            float u=Min(pickup,.565f);
            var grip=PickupPosition(i,0,true,v.Position+middle,u);
            handoff[i]=grip+new Vector3(board?-.085f:-.074f,board?-.022f:-.047f,.082f);
            reaching[i]=reach;
        }
        void BendArm(int i,float t)
        {
            var top=sleeves[i]; var middle=hands[i];
            var shoulder=top.localPosition;
            var rest=shoulder+new Vector3(.012f,-.21f+.066f*t,-.268f-.047f*t);
            var delta=Vector3.Lerp(rest,handoff[i],reaching[i])-shoulder;
            float d=Clamp(delta.magnitude,.092f,Sleeve+Forearm-.0005f);
            var dir=delta.normalized;
            float along=(d*d+Sleeve*Sleeve-Forearm*Forearm)/(2*d);
            float across=Sqrt(Max(0,Sleeve*Sleeve-along*along));
            Vector3 bend=dir*along+Vector3.ProjectOnPlane(new Vector3(1,-.28f,.24f),dir).normalized*across;
            top.localRotation=Quaternion.FromToRotation(Vector3.back,bend);
            middle.SetLocalPositionAndRotation(shoulder+bend,Quaternion.FromToRotation(Vector3.back,dir*d-bend));
        }

        public static float Pickup(StationSimulation.Visitor v,long tick)
        {
            if(v.State!=State.Renting)return v.Rented?1:0;
            return Mathf.SmoothStep(0,1,1-Mathf.Clamp01((v.FinishAt-tick)/19f));
        }

        static float Smoothed(float a,float b,float t) => SmoothStep(0,1,InverseLerp(a,b,t));
        public static int Grade(int level) => Min(7,AlpineEconomy.Tier(level));

        void Place(int index,bool reduced)
        {
            MeshFilter slot = articles[index];
            bool inMotion = state.Deposit==index;
            bool docked = inMotion && state.Age<RentalStock.Under;
            if(index<RentalStock.PairSlots)
            {
                Mesh pair = docked ? pairOnReturn : pairOnStand;
                if(slot.sharedMesh!=pair)slot.sharedMesh=pair;
            }
            Vector3 p = docked ? DropPoint(GearKind.Snowboard) : RentalStock.Stand(index);
            var rotation = docked ? DropRotation : Quaternion.Euler(-90+RentalStock.Lean(index),0,0);
            if(inMotion && !reduced)
            {
                // Une seule pièce descend dans le bac puis sort du magasin
                // sous le bon peigne. Toute nouvelle réservation est prioritaire.
                float travel = docked ? Smoothed(RentalStock.Hold,RentalStock.Under,state.Age) :
                    1-Smoothed(RentalStock.Under,RentalStock.Finish,state.Age);
                p.y -= travel * (p.y + (index<RentalStock.PairSlots ? .815f : .749f) - .08f);
            }
            slot.transform.SetLocalPositionAndRotation(p,rotation);
        }

        void Inventory(StationSimulation sim,bool reset,bool reduced)
        {
            state.Sample(sim);
            int installed = sim.Level(Facility.Rental,UpgradeAxis.Stock);
            if(reset || installed!=StockLevel)
            {
                StockLevel=installed;
                for(int r=0;r<racks.Length;r++)
                {
                    bool open = r<installed;
                    if(racks[r].activeSelf!=open)racks[r].SetActive(open);
                }
            }
            ulong changed = reset ? ulong.MaxValue : state.Free ^ lastMask;
            if(changed!=0 || state.Deposit>=0 || lastDeposit>=0)
            {
                for(int i=0;i<articles.Length;i++)
                {
                    if((changed & (1UL<<i))==0 && lastDeposit!=i && state.Deposit!=i) continue;
                    bool open = state.IsFree(i);
                    if(open)Place(i,reduced);
                    var go=articles[i].gameObject;
                    if(go.activeSelf!=open)go.SetActive(open);
                }
                lastMask=state.Free;
            }
            if(reset || state.Deposit>=0 || lastDeposit>=0)
            {
                float press = reduced || state.Deposit<0 ? 0 :
                    Smoothed(0,4,state.Age)*(1-Smoothed(10,18,state.Age));
                latch.localRotation=Quaternion.Euler(0,0,32*press);
            }
            lastDeposit=state.Deposit;
        }

        void Tools(StationSimulation sim,bool reset,bool reduced)
        {
            int speed=sim.Level(Facility.Rental,UpgradeAxis.Speed);
            int fare=sim.Level(Facility.Rental,UpgradeAxis.Fare);
            if(reset || reduced)boost=sale=-100;
            bool driveChanged=reset || lastSpeed!=speed, tillChanged=reset || lastFare!=fare;
            if(driveChanged)
            {
                SpeedGrade=7*(speed-1)/(AlpineEconomy.SpeedLimit-1);
                drive.sharedMesh=drives[SpeedGrade];
                if(!reset&&!reduced)boost=sim.Tick;
                lastSpeed=speed;
            }
            if(tillChanged)
            {
                FareGrade=Grade(fare);
                till.sharedMesh=tills[FareGrade];
                if(!reset&&!reduced)sale=sim.Tick;
                lastFare=fare;
            }
            // Les deux jauges conservent leur réglage. Elles ne suivent pas la
            // vitesse globale du jeu, ni une vente au tarif précédent.
            const float span=AlpineEconomy.SpeedLimit-1f;
            float a=(speed-1)/span, b=(fare-1)/(Balance.UpgradeLimit-1f);
            float pad=Sin(PI*Clamp01((sim.Tick-boost)/12f));
            float pulse=Sin(PI*Clamp01((sim.Tick-sale)/12f));
            if(driveChanged || boost+12>=lastTick || reduced!=lastReduced)
            {
                needle.localRotation=Quaternion.Euler(0,0,Lerp(62,-62,a)-pad*11);
                drive.transform.localPosition=Vector3.back*(.061f*pad);
            }
            if(tillChanged || sale+12>=lastTick || reduced!=lastReduced)
            {
                coins.localScale=new Vector3(1,.14f+.86f*b+.08f*pulse,1);
                till.transform.localPosition=Vector3.back*(.061f*pulse);
            }
        }

        public void Sync(StationSimulation sim,bool reduced)
        {
            bool reset=sim!=previous || season!=sim.Season || lastTick>sim.Tick;
            if(plaque)
            {
                if(reset)awarded=-100;
                if(plaque.gameObject.activeSelf!=sim.Complete)
                {
                    plaque.gameObject.SetActive(sim.Complete);
                    if(!reset && sim.Complete)awarded=sim.Tick;
                }
                if(sim.Complete)
                {
                    float age=sim.Tick-awarded;
                    float size=age>=21 || reduced?1f:
                        .52f+.55f*Smoothed(0,13,age)-.07f*Smoothed(13,21,age);
                    plaque.localScale=Vector3.one*size;
                }
            }
            Inventory(sim,reset,reduced);
            Tools(sim,reset,reduced);
            for(int i=0;i<pose.Length;i++)pose[i]=reaching[i]=0;
            float phase=0;
            int pads = state.Deposit>=0 && state.Deposit<RentalStock.PairSlots &&
                state.Age < (reduced ? RentalStock.Under : RentalStock.Hold+1) ? 8 : 0;
            float lift=state.Deposit<0?0:reduced?(state.Age<RentalStock.Under?1:0):
                1-Smoothed(RentalStock.Hold,RentalStock.Under,state.Age);
            Vector3 drop = StationLayout.Point(-4.2f,7.77f,.12f);
            float nearest=.78f*.78f;
            for(int i=0;i<sim.Visitors.Count;i++)
            {
                var v=sim.Visitors[i];
                if(v.State==State.ReturningSkis)
                {
                    float d=(v.Position-drop).sqrMagnitude;
                    if(d<=nearest && (state.Deposit<0 || state.Age>=RentalStock.Under))
                    {
                        nearest=d;
                        lift=TrayLift(Sqrt(d),reduced);
                        if(v.LoanKind==GearKind.Skis && lift>.25f)pads|=8;
                        else pads&=7;
                    }
                }
                if(v.State!=State.Renting || v.Rented || (uint)v.Desk>=3)continue;
                float pickup=Pickup(v,sim.Tick);
                Pass(v,sim.Tick,pickup);
                if(v.LoanKind==GearKind.Skis && pickup<.19f)pads|=1<<v.Desk;
                if(reduced)continue;
                float progress=v.ServiceProgress(sim.Tick);
                float check=.34f*Sin(PI*progress)*(.5f-.5f*Cos(10*PI*progress));
                pose[v.Desk]=Max(check,Sin(PI*pickup));
                // Une rotation complète au terme de chaque passe, donc
                // aucun saut à la fin d'un des trois services simultanés.
                phase+=progress;
            }
            tray.localPosition=Vector3.down*((1-lift)*.206f);
            heelRests[3].transform.localPosition=Vector3.down*((1-lift)*.132f);
            for(int i=0;i<heelRests.Length;i++)
            {
                bool open=(pads & (1<<i))!=0;
                if(heelRests[i].activeSelf!=open)heelRests[i].SetActive(open);
            }
            for(int i=0;i<3;i++)
            {
                float t=pose[i];
                BendArm(i,t);
                heads[i].localRotation=Quaternion.Euler(-6*t,-22*t,4*t);
            }
            wheel.localRotation=Quaternion.Euler(0,0,phase*5*360);
            bench.localPosition=new Vector3(.49f*(1-Cos(phase*6*PI)),0,0);
            previous=sim; season=sim.Season; lastTick=sim.Tick; lastReduced=reduced;
        }
    }
}
