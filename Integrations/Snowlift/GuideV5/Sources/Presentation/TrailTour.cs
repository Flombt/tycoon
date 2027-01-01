using UnityEngine;
using static UnityEngine.Mathf;

namespace Snowlift
{
    public sealed partial class StationEntrance
    {
        int reveal=-1;
        float flight;
        Vector3 launch, panorama;
        float initialZoom, overviewWidth;
        public bool ShowingNewTrail => reveal>=0;

        void BeginReveal(Facility f)
        {
            if(ReducedMotion || FollowId>0 || f<Facility.Blue || f>Facility.Black)return;
            reveal=(int)f-(int)Facility.Blue+1;
            flight=0;
            launch=field.Center;
            initialZoom=field.Width;
            focusing=false;
            returnFromService=centerOnSheet=false;
            TrailOverview(reveal,out panorama,out overviewWidth);
            if(audit)TraceRun("Début de visite "+f);
        }

        // Cadre basé sur l'emprise du tracé projeté, avec place pour la barre
        // d'outils en bas et pour le portefeuille en haut.
        void TrailOverview(int trail,out Vector3 middle,out float width)
        {
            var path=DomainLayout.Slope(trail);
            middle=(path.Position(0)+path.Position(path.Length))*.5f;
            Vector3 x=viewCamera.transform.right,y=viewCamera.transform.up;
            float minX=0,maxX=0,minY=0,maxY=0;
            for(int i=0;i<=80;i++)
            {
                var delta=path.Position(i*path.Length/80)-middle;
                float px=Vector3.Dot(delta,x),py=Vector3.Dot(delta,y);
                minX=Min(px,minX);maxX=Max(px,maxX);
                minY=Min(py,minY);maxY=Max(py,maxY);
            }
            middle+=x*((minX+maxX)*.5f)+y*((minY+maxY)*.5f);
            width=Min(field.MaxWidth,Max(maxX-minX+10.5f,(maxY-minY+9.3f)*viewCamera.aspect/.79f));
        }

        void PreviewTrails()
        {
            if(!hud.IsOpen || FollowId>0 || ReducedMotion)return;
            if(!returnFromService)
            {
                beforeSheet=field.Center;
                returnWidth=field.Width;
                returnFromService=true;
            }
            var p=DomainLayout.Slope(1).Position(5.5f);
            FollowSheet(p+new Vector3(.78f,1.34f,.19f),Max(20.3f,Min(viewCamera.aspect*27,45)));
        }

        void StopReveal()
        {
            EndInauguration();
            if(reveal<0)return;
            if(audit)TraceRun("Fin de visite piste "+reveal);
            reveal=-1;
        }

        void StepReveal(float dt)
        {
            if(reveal<0)return;
            if(hud.IsOpen || FollowId>0 || gesture || pinching || ReducedMotion || focusing)
            {StopReveal();return;}
            flight+=Min(.067f,Max(dt,0));
            var path=DomainLayout.Slope(reveal);
            float width=Min(field.MaxWidth,Max(19.8f,viewCamera.aspect*20));
            float initial=reveal==1?5.5f:4.7f;
            Vector3 first=path.Position(initial)+new Vector3(.78f,1.34f,.19f);
            float duration=Clamp(path.Length/24,2.4f,4.7f);
            // Laisser le temps de repérer le départ de piste avant de suivre sa descente.
            // Le premier contact rend toujours la main dès BeginWorld.
            float wait=reveal==1?4.08f:1.17f;
            if(flight<wait)
            {
                float t=SmoothStep(0,1,flight/.58f);
                float rise=Min(18,(first-launch).magnitude*.33f);
                field.Set(Vector3.Lerp(launch,first,t),Min(field.MaxWidth,Lerp(initialZoom,width,t)+rise*Sin(PI*t)));
                return;
            }
            float along=SmoothStep(0,1,(flight-wait)/duration);
            float d=Lerp(initial,path.Length-3.1f,along);
            Vector3 sample=(path.Position(Max(0,d-3.5f))+path.Position(Min(path.Length,d+3.5f)))*.5f;
            Vector3 gaze=Vector3.Lerp(first,Vector3.Lerp(path.Position(d),sample,.65f)+Vector3.up*.62f,
                SmoothStep(0,1,along*7));
            float widen=SmoothStep(0,1,(flight-wait-duration+.1f)/.92f);
            float travel=width*(1+.132f*Sin(PI*along));
            field.Set(Vector3.Lerp(gaze,panorama,widen),Lerp(travel,overviewWidth,widen));
            if(widen>=1) StopReveal();
        }
    }
}
