using System;
using UnityEngine;

namespace Snowlift
{
    // Cinq voix fixes, même pour une file entière. Le son n'affecte pas les tirages de la partie.
    internal sealed class StationSound : IDisposable
    {
        readonly StationEntrance host;
        readonly Camera camera;
        readonly GameObject board;
        readonly AudioSource music, cable, turn, till, key;
        readonly AudioClip coin, left, right, paper, wood, tap;
        StationSimulation sim;
        float cableWeight, turnWeight, keyWeight, tillWeight;
        float bestSale, bestPan;
        double time, nextTurn, nextTill, nextTouch, lastPurchase=-1;
        int actions, ready, saleCount, saleId, boughtLevel, accent;
        // Trois sons ordinaires au plus dans la dernière seconde. La quatrième
        // place reste libre pour la capacité atteinte par le maintien en cours.
        readonly double[] recent={-2,-2,-2,-2};
        int slot;
        bool musicActive, fxActive, panel, awake;
        // Mixage fixe des sources du jeu. Le volume multimédia du système
        // agit sur l'ensemble, indépendamment des anciens réglages enregistrés.
        const float EffectsGain=.7f, MusicGain=.204f;
        bool Fx => host.SoundEnabled && !host.Suspended;
        internal event Action<string,int,float,float> Played;
        internal int SalesHeard { get; private set; }
        internal int SalesMerged { get; private set; }
        internal int TouchesHeard { get; private set; }
        internal int TurnsHeard { get; private set; }
        internal float CableLevel => cable.volume;
        internal float MusicLevel => music.volume;
        internal bool EffectsActive => fxActive;

        internal StationSound(StationEntrance owner,Camera eye)
        {
            host=owner;
            camera=eye;
            if(!eye.GetComponent<AudioListener>() && !UnityEngine.Object.FindFirstObjectByType<AudioListener>())
                eye.gameObject.AddComponent<AudioListener>();
            board=new GameObject("Paysage sonore");
            board.transform.SetParent(eye.transform,false);
            music=Channel(Clip("Vallon"));cable=Channel(Clip("Poulie"));
            turn=Channel();till=Channel();key=Channel();
            coin=Clip("Jeton");
            left=Clip("VirageA");right=Clip("VirageB");
            paper=Clip("Papier");wood=Clip("Menuiserie");tap=Clip("Clapet");
            Attach(owner.Simulation);
            host.Hud.BonusActivated+=Bonus;
        }
        static AudioClip Clip(string name)
        {
            var sound=Resources.Load<AudioClip>("SnowliftAudio/"+name);
            if(!sound)Debug.LogError("Prise audio absente "+name);
            return sound;
        }
        AudioSource Channel(AudioClip loop=null)
        {
            var a=board.AddComponent<AudioSource>();
            a.playOnAwake=false;
            a.volume=0;
            a.dopplerLevel=0;
            a.spatialBlend=0;
            a.clip=loop;
            a.loop=loop!=null;
            return a;
        }
        internal void Attach(StationSimulation state)
        {
            if(sim!=null)sim.Happened-=Change;
            sim=state;
            sim.Happened+=Change;
            Silence();
            panel=host.Hud.IsOpen;
        }
        internal void Suspend()
        {
            Silence();
            PauseMusic();
        }
        void PauseMusic()
        {
            if(!musicActive || !music)return;
            music.Pause();music.volume=0;musicActive=false;
        }
        void Silence()
        {
            fxActive=false;
            if(cable)
            {
                cable.Stop();turn.Stop();till.Stop();key.Stop();
                cable.volume=0;
            }
            bestSale=bestPan=cableWeight=0;
            saleCount=actions=ready=accent=0;
            nextTurn=nextTill=nextTouch=time;
            lastPurchase=-1;
        }
        public void Dispose()
        {
            if(sim!=null)sim.Happened-=Change;
            if(host.Hud!=null)host.Hud.BonusActivated-=Bonus;
            if(board)UnityEngine.Object.Destroy(board);
        }
        float Presence(Vector3 p,out float pan)
        {
            Vector3 q=camera.WorldToViewportPoint(p);
            pan=Mathf.Clamp((q.x-.5f)*.8f,-.42f,.42f);
            float edge=Mathf.Max(Mathf.Abs(q.x-.5f),Mathf.Abs(q.y-.5f));
            float visible=q.z<=0?0:1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.36f,.72f,edge));
            return visible*Mathf.Lerp(1f,.27f,Mathf.InverseLerp(9,60,host.Field.Width));
        }
        internal void Receipt(Vector3 where,int id)
        {
            if(!Fx || !fxActive)return;
            float weight=.42f+.58f*Presence(where,out var pan);
            if(weight>bestSale)
            {
                bestSale=weight;
                bestPan=pan;
                saleId=id;
            }
            saleCount++;
        }
        void Change(StationEvent e)
        {
            if(!Fx || !fxActive)return;
            switch(e.Kind)
            {
                case StationEventKind.Opened:
                case StationEventKind.Season: ready++; break;
                case StationEventKind.Bought:
                    actions++;
                    boughtLevel=e.Level;
                    if(e.Axis==UpgradeAxis.Fare && e.Level>1 && AlpineEconomy.Next(e.Level-1)==e.Level)
                        accent=e.Level;
                    break;
            }
        }
        void Bonus(){if(Fx && fxActive)ready++;}
        void Strike(AudioSource channel,AudioClip clip,float volume,float pitch,float pan,int id)
        {
            if(!clip)return;
            channel.clip=clip;
            channel.panStereo=pan;
            channel.pitch=pitch;
            channel.volume=volume*EffectsGain;
            channel.Play();
            Played?.Invoke(clip.name,id,channel.volume,pitch);
        }

        internal void Update(float delta)
        {
            time+=Mathf.Clamp(delta,0,.2f);
            bool playing=Fx;
            if(playing)
            {
                if(!musicActive)
                {
                    if(awake)music.UnPause();else music.Play();
                    awake=musicActive=true;
                }
                music.volume=Mathf.MoveTowards(music.volume,MusicGain,delta*.82f);
            }
            else PauseMusic();
            bool opening=!panel && host.Hud.IsOpen;
            panel=host.Hud.IsOpen;
            if(!Fx)
            {
                if(fxActive)Silence();
                return;
            }
            if(!fxActive)
            {
                fxActive=true;
                cable.Play();
            }
            Cable(delta);
            Turn();
            if(saleCount>0)
            {
                if(time>=nextTill)
                {
                    tillWeight=(.286f+Mathf.Min(.055f,(saleCount-1)*.021f))*bestSale;
                    Strike(till,coin,tillWeight,1f+((SalesHeard*3)%7-3)*.022f,bestPan,saleId);
                    nextTill=time+.255f;SalesHeard++;
                    saleCount--;
                }
                SalesMerged+=saleCount;
                bestSale=0;saleCount=0;
            }
            bool priority=ready>0 || accent>0;
            if((priority || (time>=nextTouch && (actions>0 || opening))) &&
                time-recent[slot]>1.002 && (priority || time-recent[(slot+1)%4]>1.002))
            {
                bool repeating=actions>0 && time-lastPurchase<.53f;
                bool full=accent>0;
                keyWeight=full?.335f:ready>0?.30f:actions>0?(repeating?.107f:.19f):.123f;
                if(actions>0)lastPurchase=time;
                float tone=full?.93f:ready>0?1.08f:actions>0?.97f+.026f*(TouchesHeard%5):1.035f;
                Strike(key,priority?wood:actions>0?tap:paper,keyWeight,tone,0,full?accent:actions>0?boughtLevel:0);
                recent[slot]=time;
                slot=(slot+1)%4;
                nextTouch=time+(priority?.398f:actions>0?.327f:.172f);
                TouchesHeard++;
            }
            ready=actions=accent=0;
            float v=EffectsGain;
            turn.volume=turnWeight*v;till.volume=tillWeight*v;key.volume=keyWeight*v;
        }
        void Cable(float dt)
        {
            float best=0,stereo=0,pitch=1;
            var here=host.Field.Center;
            for(int i=0;i<3;i++)
            {
                if(sim.LiftMetersPerSecond(i)<=0)continue;
                float z=Mathf.Clamp(here.z,DomainLayout.StartZ(i),DomainLayout.EndZ(i));
                float x=DomainLayout.CenterX(i);
                float rx=x+Mathf.Clamp(here.x-x,-DomainLayout.TurnRadius,DomainLayout.TurnRadius);
                var at=new Vector3(rx,DomainLayout.Height(rx,z)+DomainLayout.Drop,z);
                float distance=Vector2.Distance(new Vector2(here.x,here.z),new Vector2(rx,z));
                float value=Presence(at,out var pan)/(1f+.09f*distance);
                if(value<=best)continue;
                best=value;stereo=pan;pitch=.93f+.21f*(sim.LiftSpeed(i)-1);
            }
            float t=1-Mathf.Exp(-dt*5f);
            cableWeight=Mathf.Lerp(cableWeight,(panel?.06f:.088f)*best,t);
            cable.volume=cableWeight*EffectsGain;
            cable.panStereo=Mathf.Lerp(cable.panStereo,stereo,t);
            cable.pitch=Mathf.Lerp(cable.pitch,pitch,t);
        }
        void Turn()
        {
            if(time<nextTurn)return;
            StationSimulation.Visitor nearest=null;
            float best=.11f,stereo=0,sign=0;
            var guests=sim.Visitors;
            for(int i=0;i<guests.Count;i++)
            {
                var g=guests[i];
                if(!g.IsSkiing || g.SlopeDistance<.9f || g.Speed<1.6f)continue;
                float presence=Presence(g.Position,out var pan);
                if(presence<=best)continue;
                // Un changement de direction sur la trajectoire empruntée, y compris en slalom.
                var path=DomainLayout.Slope(g.Trail);
                float d=g.SlopeDistance;
                if(d>path.Length-1.6f)continue;
                var incoming=g.Position-sim.SlopePoint(g,d-1.3f);
                var outgoing=sim.SlopePoint(g,d+1.3f)-g.Position;
                float curve=Vector3.Cross(incoming.normalized,outgoing.normalized).y;
                float value=presence*Mathf.Clamp01(Mathf.Abs(curve)*3f);
                if(host.FollowId==g.Id)value*=1.24f;
                if(value<=best)continue;
                best=value;stereo=pan;nearest=g;sign=curve;
            }
            if(nearest==null)return;
            turnWeight=(panel?.085f:.131f)*Mathf.Min(1,best);
            float speed=Mathf.Clamp(.89f+.03f*nearest.Speed,.94f,1.15f);
            Strike(turn,sign<0?left:right,turnWeight,speed,stereo,nearest.Id);
            nextTurn=time+(host.FollowId==nearest.Id?1.86f:2.24f);
            TurnsHeard++;
        }
    }
}
