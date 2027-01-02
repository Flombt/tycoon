using UnityEngine;

namespace Snowlift
{
    public sealed partial class StationEntrance
    {
        WelcomeGuideActor guideActor;
        GuideAction guideStop, guideDestination;
        Vector3[] guidePath;
        int guideNode;
        float guideWait, guideClock;
        Vector3 guideHeading=Vector3.forward;
        internal bool GuideActorVisible { get; private set; }
        internal bool GuideFollowing { get; private set; }
        internal bool GuideWalking => GuideActorVisible && guidePath!=null && guideNode<guidePath.Length;
        internal Vector3 GuideActorPosition => guideActor?.Position ?? Vector3.zero;
        internal bool GuideWalkReady => GuideActorVisible && !GuideWalking && guideWait>=1.15f;

        internal static Facility? GuideFacility(GuideAction action) => action switch
        {
            GuideAction.Parking => Facility.Parking, GuideAction.Tickets => Facility.Tickets,
            GuideAction.Upgrade => Facility.School, GuideAction.Lift => Facility.Turquoise, _ => null
        };

        internal void RegisterGuideStop(GuideAction action)
        {
            if (GuideActorVisible && !GuideWalking && guideStop==action && GuideFacility(action) is Facility facility &&
                simulation.RegisterGuideStand(facility)) RequestSave();
        }

        internal void ResetGuideWalk()
        {
            StopGuideFollow();
            guidePath=null; guideNode=0; guideWait=0; guideClock=0;
            guideStop=guideDestination=GuideAction.None;
            GuideActorVisible=false;
            guideActor?.SetVisible(false);
        }

        internal void SetGuideWalkTarget(GuideAction action)
        {
            if(action==GuideAction.None) { ResetGuideWalk(); return; }
            if(!GuideActorVisible)
            {
                guideActor ??= new WelcomeGuideActor(transform);
                guideStop=guideDestination=action==GuideAction.Finish?GuideAction.Office:GuideAction.Start;
                guideActor.SetVisible(true);
                guideActor.Place(WelcomeGuideRoute.Stop(guideStop));
                GuideActorVisible=true;
                guideWait=0;
            }
            // Never interrupt a leg already underway when simulation facts change.
            if(action==GuideAction.Finish || action==guideDestination || GuideWalking) return;
            guidePath=WelcomeGuideRoute.Path(guideStop,action);
            guideNode=0; guideWait=0; guideDestination=action;
            if(guidePath==null || guidePath.Length==0) guideStop=guideDestination;
        }

        internal bool TryGuideMapPoint(GuideAction action,out Vector2 panelPixel)
        {
            panelPixel=default;
            if(!GuideActorVisible || viewCamera==null) return false;
            Vector3 pixel=viewCamera.WorldToScreenPoint(GuideActorPosition+Vector3.up*2.08f);
            if(pixel.z<=0 || !float.IsFinite(pixel.x) || !float.IsFinite(pixel.y)) return false;
            panelPixel=new Vector2(pixel.x,Screen.height-pixel.y);
            return true;
        }

        bool TapGuideActor(Vector2 screen)
        {
            if(!GuideActorVisible || hud==null || !hud.GuideVisible || !hud.MapClear) return false;
            Vector3 body=viewCamera.WorldToScreenPoint(GuideActorPosition+Vector3.up*.92f);
            Vector2 difference=(Vector2)body-screen;
            float radius=Mathf.Clamp(Screen.width*.45f/field.Width,9f,22f);
            difference.y*=.58f;
            if(body.z<=0 || difference.sqrMagnitude>radius*radius) return false;
            FocusGuideTarget(guideDestination);
            return true;
        }

        Vector3 GuideCameraCenter(float width)
        {
            Vector2 desired=hud.GuideMapViewport();
            float aspect=Mathf.Max(.22f,viewCamera.aspect);
            Vector3 target=GuideActorPosition+Vector3.up*1.1f;
            return target-viewCamera.transform.right*((desired.x-.5f)*width)
                -viewCamera.transform.up*((desired.y-.5f)*width/aspect);
        }

        internal void FocusGuideTarget(GuideAction action)
        {
            if(!GuideActorVisible || viewCamera==null || field==null || hud==null || !hud.MapClear ||
                gesture || pinching) return;
            StopReveal(); watchedTrail=-1; FollowId=0;
            centerOnSheet=returnFromService=false;
            GuideFollowing=!ReducedMotion;
            if(ReducedMotion && GuideWalking) SnapGuideStop();
            const float width=13.2f;
            Aim(GuideCameraCenter(width),width,.65f);
            TraceGuide("Suivi Lea "+action);
        }

        internal void StopGuideFollow()
        {
            if(!GuideFollowing)return;
            GuideFollowing=false;
            focusing=false;
            TraceGuide("Suivi Lea interrompu");
        }

        void SnapGuideStop()
        {
            guideActor.Place(WelcomeGuideRoute.Stop(guideDestination));
            guideNode=guidePath?.Length??0;
            guideStop=guideDestination;
        }

        void StepGuideWalk(float dt)
        {
            if(!GuideActorVisible || guideActor==null || hud==null) return;
            if(!hud.MapClear || Market?.Blocking==true || FollowId>0)
            { StopGuideFollow(); return; }
            dt=Mathf.Clamp(dt,0,.1f);
            Vector3 p=GuideActorPosition;
            if(ReducedMotion)
            {
                StopGuideFollow();
                if(GuideWalking) SnapGuideStop();
                p=GuideActorPosition;
            }
            else if(GuideWalking)
            {
                float budget=3.0f*dt;
                while(guideNode<guidePath.Length)
                {
                    Vector3 delta=guidePath[guideNode]-p;
                    float length=delta.magnitude;
                    if(length>.025f) guideHeading=delta/length;
                    if(length>budget && length>.001f){p+=delta*(budget/length);break;}
                    p=guidePath[guideNode++];budget-=length;
                }
                if(!GuideWalking){guideStop=guideDestination;guideWait=0;TraceGuide("Lea arrivee "+guideStop);}
            }
            if(!GuideWalking)
            {
                guideWait+=dt;
                var direction=viewCamera.transform.position-p;
                direction.y=0; if(direction.sqrMagnitude>.01f)guideHeading=direction.normalized;
            }
            guideClock+=dt;
            guideActor.Pose(p,guideHeading,GuideWalking,ReducedMotion,guideClock);
            if(GuideFollowing)
            {
                const float width=13.2f;
                to=GuideCameraCenter(width); toWidth=width;
                if(!focusing)field.Set(Vector3.Lerp(field.Center,to,1-Mathf.Exp(-7*dt)),width);
            }
        }
    }
}
