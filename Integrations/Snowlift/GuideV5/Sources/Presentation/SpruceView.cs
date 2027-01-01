using UnityEngine;
using static UnityEngine.Mathf;
using S = Snowlift.SpruceWay;

namespace Snowlift
{
    // Tout le mouvement dépend du pas moteur. Un rechargement au milieu de
    // la prise ou du rappel ne réclame ni physique libre ni historique visuel.
    public sealed class SpruceView : MonoBehaviour
    {
        public const float RollerRadius=.131f;
        public static readonly Vector3 Hook = S.Disc(Vector3.zero)-S.Grip(Vector3.zero);
        public static readonly Vector3 Reel = new Vector3(-.045f,-.41f,0);

        [System.Serializable]
        public sealed class Bar
        {
            public Transform jaw, shaft, hook, disc;
        }

        [SerializeField] Transform[] wheels, rollers;
        [SerializeField] Bar[] bars;
        [SerializeField] GameObject[] signals, places;
        [SerializeField] GameObject award;
        [SerializeField] MeshRenderer[] solid, cutaway;

#if UNITY_EDITOR
        public void Set(Transform[] pulleys,Transform[] sheaves,Bar[] fleet,
            GameObject[] lights,GameObject[] queue,GameObject trophy,MeshRenderer[] front,MeshRenderer[] windows)
        {
            wheels=pulleys; rollers=sheaves; bars=fleet;
            signals=lights; places=queue; award=trophy;
            solid=front;cutaway=windows;
        }
#endif
        StationSimulation previous;
        long lastMotor=-1;
        bool reducedMotion;

        static void Visible(GameObject item,bool show)
        {
            if(item.activeSelf!=show)item.SetActive(show);
        }

        // Même découpe locale que le portique de la vallée. En plongée, le
        // bord aval de la poulie croise le casque au moment de la prise.
        static readonly int[] Centres={Shader.PropertyToID("_Guest0"),Shader.PropertyToID("_Guest1"),
            Shader.PropertyToID("_Guest2"),Shader.PropertyToID("_Guest3")};
        readonly Vector3[] focus=new Vector3[4];
        int inFront;
        MaterialPropertyBlock mask;
        bool looking;

        void OnEnable()=>Camera.onPreCull+=Project;
        void OnDisable()=>Camera.onPreCull-=Project;

        void Project(Camera camera)
        {
            if(!looking || !camera)return;
            if(mask==null)mask=new MaterialPropertyBlock();
            var world=camera.transform.worldToLocalMatrix;
            for(int i=0;i<Centres.Length;i++)
                mask.SetVector(Centres[i],world.MultiplyPoint3x4(focus[Min(i,inFront-1)]));
            for(int i=0;i<cutaway.Length;i++)cutaway[i].SetPropertyBlock(mask);
        }

        void ClearDeparture(StationSimulation sim)
        {
            inFront=0;
            var visitors=sim.Visitors;
            for(int i=0;i<visitors.Count;i++)
            {
                var v=visitors[i];
                if(v.Loop!=LoopPhase.Towing && v.Loop!=LoopPhase.Waiting)continue;
                if(v.Position.z<S.StartZ-1.42f || v.Position.z>S.StartZ+3.99f)continue;
                focus[inFront++]=v.Position+Vector3.up*.856f;
                if(inFront==focus.Length)break;
            }
            Cutaway(inFront>0);
#if UNITY_EDITOR
            if(looking && !Application.isPlaying)Project(Camera.main);
#endif
        }

        void Cutaway(bool near)
        {
            if(near==looking)return;
            looking=near;
            for(int i=0;i<solid.Length;i++)
            {
                solid[i].shadowCastingMode=near?UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly:
                    UnityEngine.Rendering.ShadowCastingMode.On;
                cutaway[i].enabled=near;
            }
        }

        public void Sync(StationSimulation sim,bool reduced)
        {
            if(sim.Level(Facility.SpruceTow)==0)
            {
                previous=null;
                Cutaway(false);
                return;
            }

            // Une fermeture ne retire ni les perches occupées ni les réservations.
            int mode=sim.LinkAvailable?2:sim.LoopRunning?1:0;
            for(int i=0;i<signals.Length;i++)Visible(signals[i],i%3==mode);
            int queue=sim.LoopQueue;
            for(int i=0;i<places.Length;i++)Visible(places[i],i<queue);
            Visible(award,sim.ExtraRuns>=10);

            long motor=sim.LoopClock;
            if(previous==sim && lastMotor==motor && reducedMotion==reduced)return;
            previous=sim;lastMotor=motor;reducedMotion=reduced;
            ClearDeparture(sim);
            // Phase absolue en double précision pour que le repère de la poulie
            // ne saute pas lorsque la perche 0 commence son deuxième tour.
            double advance=motor*(double)S.Step*Rad2Deg;
            var wheel=Quaternion.Euler(0,(float)(advance/S.Radius%360),0);
            for(int i=0;i<wheels.Length;i++)wheels[i].localRotation=wheel;
            float spin=(float)(advance/RollerRadius%360);
            Quaternion up=Quaternion.Euler(spin,0,0),down=Quaternion.Euler(-spin,0,0);
            for(int i=0;i<rollers.Length;i++)rollers[i].localRotation=(i&1)==0?up:down;

            int delay=sim.ToNextBar;
            var waiting=delay<=10?sim.NextTow:null;
            for(int i=0;i<bars.Length;i++)
            {
                var rider=sim.BarRider(i);
                int age=(int)(motor%S.Cycle)-i*S.Interval;
                if(age<0)age+=S.Cycle;
                if(rider!=null)age=rider.TowTicks(motor);
                int time=age>=S.Cycle-10?age-S.Cycle:age;
                bool taking=time<0 && time==-delay && waiting!=null;
                bool releasing=time>=S.RideTicks && time<S.RideTicks+18 && Released(sim,i,motor);
                var feet=rider!=null?rider.Position:taking?waiting.Position:releasing?S.Tow(S.RideTicks):default;
                Pose(bars[i],i,motor,time,feet,rider!=null||taking||releasing,reduced);
            }
        }

        static bool Released(StationSimulation sim,int index,long motor)
        {
            var riders=sim.Visitors;
            for(int i=0;i<riders.Count;i++)
            {
                var v=riders[i];
                if(v.Loop==LoopPhase.Traverse && v.bar==index &&
                    motor-v.boardClock<S.RideTicks+18)return true;
            }
            return false;
        }

        static void Pose(Bar b,int index,long motor,int age,Vector3 feet,bool occupied,bool reduced)
        {
            Vector3 head=S.Head(index,motor);
            var tangent=S.Head(index,motor,.25f)-S.Head(index,motor,-.25f);
            var heading=Quaternion.LookRotation(tangent);
            b.jaw.SetLocalPositionAndRotation(head,heading);
            Vector3 reel=head+heading*Reel;
            var flat=new Vector3(tangent.x,0,tangent.z).normalized;
            var yaw=Quaternion.LookRotation(flat);
            float swing=reduced?0:Sin((float)(motor%S.Cycle)*2*PI*19/S.Cycle+index*2.35f);
            var grip=reel-Vector3.up*.458f-flat*(.084f+.04f*swing);
            var hook=yaw*Quaternion.FromToRotation(Hook,new Vector3(.016f*swing,-.67f,-.081f));
            var disc=yaw*Quaternion.Euler(-8+4*swing,0,0);
            if(occupied)
            {
                float approach=SmoothStep(0,1,1+age/10f);
                float recoil=SmoothStep(0,1,(age-S.RideTicks)/18f);
                float load=SmoothStep(0,1,age/10f)*SmoothStep(0,1,(S.RideTicks-age)/9f);
                float travel=approach*(1-recoil);
                // Présentation du disque sur la tranche devant les spatules.
                // L'extrémité pivote sous le bassin sans raccourcir la crosse.
                var outside=Quaternion.FromToRotation(Hook,new Vector3(-.229f,-.586f,.215f));
                var reach=S.Grip(feet)+Vector3.forward*(.37f*recoil);
                grip=Vector3.Lerp(grip,reach,travel);
                grip+=Vector3.right*(2.14f*travel*(1-travel));
                hook=Quaternion.Slerp(hook,Quaternion.Slerp(outside,Quaternion.identity,load),travel);
                disc=Quaternion.Slerp(disc,Quaternion.Euler(-8*(1-load),0,73*(1-load)),travel);
            }
            var axis=reel-grip;
            b.shaft.SetLocalPositionAndRotation(grip,Quaternion.FromToRotation(Vector3.up,axis));
            b.shaft.localScale=new Vector3(1,axis.magnitude,1);
            b.hook.SetLocalPositionAndRotation(grip,hook);
            b.disc.SetLocalPositionAndRotation(grip+hook*Hook,disc);
        }
    }
}
