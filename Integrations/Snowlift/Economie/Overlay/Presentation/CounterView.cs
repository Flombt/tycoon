using UnityEngine;
using static UnityEngine.Mathf;

namespace Snowlift
{
    // Un guichet n'emprunte jamais le niveau d'un autre. La géométrie des
    // paliers est partagée entre les petites échoppes.
    public sealed class CounterView : MonoBehaviour
    {
        public int gate;
        public MeshFilter model;
        public Mesh[] variants;
        public Transform clerkHead, rightHand, rate, ticket;
        public Renderer signal, sensor;
        public Material open, ready;
        public Transform[] badges;
        public int Look { get; private set; }=-1;
        public int FareGrade { get; private set; }=-1;
        public int SpeedLevel { get; private set; }
        float emphasis;
        StationSimulation previous;
        bool lit;
        long lastTick;
        public static int Grade(int level) => Min(7,AlpineEconomy.Tier(level));

        public void Sync(StationSimulation sim,bool reduced)
        {
            if(!gameObject.activeInHierarchy)return;
            int speed=Max(1,sim.Level(Facility.Tickets,UpgradeAxis.Speed,gate));
            int fare=Max(1,sim.Level(Facility.Tickets,UpgradeAxis.Fare,gate));
            int next=Grade(fare);
            bool reset=sim!=previous || lastTick>sim.Tick;
            if(next!=Look || reset)
            {
                emphasis=Look<0||reset||reduced?0:1;
                Look=next;
                model.sharedMesh=variants[Look];
            }
            int index=Grade(fare);
            if(index!=FareGrade || reset)
            {
                FareGrade=index;
                for(int i=0;i<badges.Length;i++)
                {
                    bool show=index>=i+1;
                    if(badges[i].gameObject.activeSelf!=show)badges[i].gameObject.SetActive(show);
                }
            }
            if(fare>0) rate.localScale=new Vector3(.1f+.9f*(fare-1)/(Balance.UpgradeLimit-1f),1,1);
            if(reduced)emphasis=0;
            if(emphasis>0 || SpeedLevel!=speed || reset || reduced)
            {
                float t=1-emphasis;
                float baseScale=1+.016f*((speed-1)/(AlpineEconomy.SpeedLimit-1f));
                float bounce=Sin(PI*t)*(t<.22f?-.045f:.047f);
                model.transform.localScale=new Vector3(1-bounce*.23f,baseScale+bounce,1-bounce*.23f);
                SpeedLevel=speed;
                if(emphasis>0)
                {
                    emphasis=Max(0,emphasis-(sim.Tick-lastTick)/14f);
                    if(emphasis==0)model.transform.localScale=new Vector3(1,baseScale,1);
                }
            }
            var isOpen=sim.GateOpen(gate);
            if(lit!=isOpen || reset)
            {
                signal.sharedMaterial=isOpen?open:ready;
                sensor.sharedMaterial=signal.sharedMaterial;
                lit=isOpen;
            }
            float progress=-1;
            for(int i=0;i<sim.Visitors.Count;i++)
            {
                var guest=sim.Visitors[i];
                if(guest.Gate!=gate || guest.State!=StationSimulation.VisitState.Paying || guest.Paid)continue;
                progress=guest.ServiceProgress(sim.Tick);
                break;
            }
            bool handing=progress>=.6f;
            if(ticket.gameObject.activeSelf!=handing)ticket.gameObject.SetActive(handing);
            float amount=progress>=0&&!reduced?SmoothStep(0,1,InverseLerp(.21f,.9f,progress)):0;
            clerkHead.localRotation=Quaternion.Euler(6*amount,-14-24*amount,0);
            rightHand.localRotation=Quaternion.Euler(4+33*amount,-8-27*amount,0);
            lastTick=sim.Tick;
            previous=sim;
        }
    }
}
