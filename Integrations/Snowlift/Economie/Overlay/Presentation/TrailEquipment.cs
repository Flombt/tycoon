using UnityEngine;
using static UnityEngine.Mathf;

namespace Snowlift
{
    // Équipement attaché à la piste. La pose en scène ne doit jamais devancer
    // le passage réel d'un skieur déjà engagé dans le secteur.
    public sealed class TrailEquipment : MonoBehaviour
    {
        internal const float RevealStart=.05f;
        [SerializeField] int trail;
        [SerializeField] GameObject[] bumps;
        [SerializeField] GameObject[] gates;
        [SerializeField] MeshFilter timing;
        [SerializeField] Mesh[] versions;
        [SerializeField] GameObject[] strips;
        [SerializeField] MeshFilter[] fields;
        [SerializeField] Transform[] shutters;
        [SerializeField] Transform cursor;
        StationSimulation owner;
        GroomingView grooming;
        void OnDestroy() => grooming?.Dispose();
        long change=-1;
        int previousBumps=-1,previousGates=-1,grade=-1,price=-1,shown=-1;
        float opening=-1;
        public int Trail=>trail;
        public int FareGrade=>grade;

        static Facility Route(int trail)=>trail==0?Facility.School:(Facility)((int)Facility.Blue+trail-1);
        public static int Grade(int level)=>Min(7,AlpineEconomy.Tier(level));

        public void Set(int index,GameObject[] mounds,GameObject[] markers)
        {
            trail=index; bumps=mounds; gates=markers;
            Display(0,0);
        }

        public void SetFinish(MeshFilter gantry,Mesh[] flags,Transform priceIndicator,GameObject[] grooming,Transform[] closure)
        {
            timing=gantry;versions=flags;strips=grooming;shutters=closure;cursor=priceIndicator;
            fields=new MeshFilter[strips.Length];
            for(int i=0;i<fields.Length;++i)
                fields[i]=strips[i].transform.Find("Damage").GetComponent<MeshFilter>();
            Show(trail==0?1:0);
        }

        public void Sync(StationSimulation sim)=>Sync(sim,false);

        public void Sync(StationSimulation sim,bool reduced)
        {
            var facility=Route(trail);
            bool open=trail==0 || sim.ActiveLevel(facility)>0;
            float t=open?1:reduced || sim.Level(facility)==0?0:sim.Progress(facility);
            Show(t);
            bool working = sim.Snow(trail).Working;
            Display(open?sim.BumpsCount(trail):0,open && !working?sim.SlalomCount(trail):0);
            if (open && grooming == null && fields!=null && fields.Length>0)
                grooming = new GroomingView(transform,trail,fields);
            grooming?.Sync(sim, open, reduced);
            if(!timing)return;
            int fare=sim.Level(facility,UpgradeAxis.Fare);
            int next=Grade(fare);
            if(owner!=sim || reduced || !open || change>sim.Tick)change=-1;
            if(grade!=next)
            {
                if(open && owner==sim && !reduced && next>grade)change=sim.Tick;
                timing.sharedMesh=versions[next];
                grade=next;
            }
            if(cursor && fare!=price)
            {
                // Anneau jaune sur les deux montants. Affine le tarif entre deux silhouettes.
                var p=cursor.localPosition;
                p.y=timing.transform.localPosition.y+.19f+.32f*Clamp01((fare-1)/(float)(Balance.UpgradeLimit-1));
                cursor.localPosition=p;
                price=fare;
            }
            if(change>=0)
            {
                float u=Clamp01((sim.Tick-change)/10f);
                float rise=.85f+.15f*SmoothStep(0,1,u*2)+.052f*Sin(PI*u);
                timing.transform.localScale=new Vector3(1,rise,1);
                if(u==1)change=-1;
            }
            else if(timing.transform.localScale.y!=1)timing.transform.localScale=Vector3.one;
            owner=sim;
        }

        void Show(float t)
        {
            if(strips==null || opening==t)return;
            opening=t;
            int visible=t>=1?strips.Length:CeilToInt(Clamp01((t-RevealStart)/.8f)*strips.Length);
            if(visible!=shown)
            {
                for(int i=0;i<strips.Length;i++)
                {
                    bool show=i<visible;
                    if(strips[i].activeSelf!=show)strips[i].SetActive(show);
                }
                shown=visible;
            }
            if(shutters==null)return;
            float swing=SmoothStep(0,1,InverseLerp(.36f,.98f,t));
            for(int i=0;i<shutters.Length;i++)
            {
                // Le groupe de fermeture est frère de la piste verrouillée.
                var arm=shutters[i];
                if(arm.gameObject.activeSelf!=(t<1))arm.gameObject.SetActive(t<1);
                if(t<1)arm.localRotation=Quaternion.AngleAxis((i==0?1:-1)*85*swing,Vector3.forward);
            }
        }

        void Display(int raised,int built)
        {
            if(raised!=previousBumps)
            {
                for(int i=0;i<bumps.Length;i++)bumps[i].SetActive(i<raised);
                previousBumps=raised;
            }
            if(built!=previousGates)
            {
                for(int i=0;i<gates.Length;i++)gates[i].SetActive(i<built);
                previousGates=built;
            }
        }
    }
}
