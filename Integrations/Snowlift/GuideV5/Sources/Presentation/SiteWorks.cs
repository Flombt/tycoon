using UnityEngine;
using System.Collections.Generic;

namespace Snowlift
{
    // Éléments préparés par l'éditeur. La géométrie n'est jamais recréée par un achat.
    public sealed class SiteWorks : MonoBehaviour
    {
        public enum Motion { Lift, Slide, Settle, Unroll, Raise, Markers, ClearSnow, Instant, Withdraw }
        [System.Serializable]
        public sealed class Piece
        {
            public Transform root;
            public Facility service;
            public int level;
            public int until;
            public Motion motion;
            public Vector3 rest, direction;
            public float start,end;
            public int season;
            public void Sync(StationSimulation sim,bool reduced)
            {
                bool early=sim.Season<season;
                int active=sim.ActiveLevel(service);
                int paid=sim.Level(service);
                bool building=active<level && paid>=level;
                bool temporary=motion==Motion.Markers || motion==Motion.ClearSnow;
                bool show=!early && (until==0 || active<until) && (temporary ? building : paid>=level);
                // Dégager les plantations avant la révélation du premier secteur damé.
                float clearAt=Balance.IsTrail(service)?TrailEquipment.RevealStart:.25f;
                if (until>0 && paid>=until && motion==Motion.Slide && sim.Progress(service)>clearAt && !reduced) show=false;
                if (!show)
                {
                    if(root.gameObject.activeSelf) root.gameObject.SetActive(false);
                    return;
                }
                float time=building?sim.Progress(service):1f;
                float t=Mathf.InverseLerp(start,end,time);
                if (motion==Motion.Withdraw)
                {
                    if(paid>=until) t=1-Mathf.InverseLerp(start,end,sim.Progress(service));
                    else t=building?Mathf.InverseLerp(.6f,.87f,time):1;
                }
                Animate(t,reduced,temporary,time);
            }
            internal void Animate(float t,bool reduced,bool temporary=false,float time=1)
            {
                if (reduced) t=t<.92f?0:1;
                float q=t*t*(3-2*t);
                if (!temporary && q<=0)
                {
                    if(root.gameObject.activeSelf) root.gameObject.SetActive(false);
                    return;
                }
                if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
                switch(motion)
                {
                    case Motion.Markers:
                        root.localScale=new Vector3(1,Mathf.Max(.001f,Mathf.Min(q,Mathf.Clamp01((1-time)/.09f))),1);
                        break;
                    case Motion.ClearSnow:
                        root.localPosition=rest+direction*q;
                        root.localScale=Vector3.one*Mathf.Max(.001f,1-q*q);
                        break;
                    case Motion.Unroll: root.localScale=new Vector3(Mathf.Max(.001f,q),1,1); break;
                    case Motion.Lift: root.localPosition=rest+(1-q)*direction; break;
                    case Motion.Slide: root.localPosition=rest+(1-q)*direction; break;
                    case Motion.Withdraw:
                    case Motion.Settle: root.localScale=new Vector3(q,q,q); break;
                    case Motion.Raise: root.localScale=new Vector3(1,Mathf.Max(.001f,q),1); break;
                }
            }
        }
        [SerializeField] List<Piece> pieces=new List<Piece>();
        readonly int[] applied=new int[StationSave.ServiceCount];
        StationSimulation owner;
        int season;
        bool reducedMotion;
        bool independentProjects;

        // Le lecteur Windows conserve la scène 1.3.0 déjà assemblée. Ses quatre
        // modules du poste et vingt pièces du téléski avaient service=Blue.
        // Identifier les ancêtres exacts, pas les préfixes des mots « Bleue ».
        // Les quatre secteurs de forêt « avant Blue » restent affectés à la piste.
        internal static Facility ProjectFor(Transform root,Facility service)
        {
            if(service!=Facility.Blue)return service;
            for(var parent=root;parent;parent=parent.parent)
            {
                if(parent.name=="Poste des pisteurs")return Facility.Pisteurs;
                if(parent.name=="Téléski des Épicéas")return Facility.SpruceTow;
            }
            return service;
        }

        public void Sync(StationSimulation sim,bool reduced,bool force=false)
        {
            if(!independentProjects)
            {
                foreach(var piece in pieces)piece.service=ProjectFor(piece.root,piece.service);
                independentProjects=true;
                force=true;
            }
            force |= owner!=sim || season!=sim.Season || reducedMotion!=reduced;
            int dirty=0;
            for(int i=0;i<applied.Length;i++)
            {
                int n=sim.ActiveLevel((Facility)i);
                bool building=sim.Level((Facility)i)!=n;
                if(force || applied[i]!=n || building) dirty|=1<<i;
                applied[i]=building?-1:n;
            }
            if(dirty!=0)
            {
                for(int i=0;i<pieces.Count;i++)
                    if((dirty&(1<<(int)pieces[i].service))!=0) pieces[i].Sync(sim,reduced);
            }
            owner=sim; season=sim.Season; reducedMotion=reduced;
        }

#if UNITY_EDITOR
        public void Add(Transform group,Facility f,int level,Motion motion,float start,float end,
            Vector3 direction,int until=0,int season=1)
        {
            pieces.Add(new Piece { root=group,service=f,level=level,motion=motion,start=start,end=end,
                rest=group.localPosition,direction=direction,until=until,season=season });
            bool initial=level<=(f==Facility.Restaurant || f>=Facility.Blue&&f<=Facility.Black ||
                f==Facility.Pisteurs || f==Facility.SpruceTow?0:1) && season==1
                && motion!=Motion.Markers && motion!=Motion.ClearSnow;
            group.gameObject.SetActive(initial);
        }
#endif
    }
}
