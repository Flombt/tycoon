using UnityEngine;
using UnityEngine.UIElements;

namespace Snowlift
{
    public sealed partial class ValleyHud
    {
        const int GuideStarted=1, GuideDismissed=2, GuideOfficeSeen=4, GuideEligible=8;
        WelcomeGuidePanel welcomeGuide;
        GuideCue shownGuide, walkCue;
        GuideStage? tracedGuide;
        internal bool GuideVisible { get; private set; }
        StationEntrance GuideOwner => host as StationEntrance;
        bool GuideCareer => GuideOwner != null && !GuideOwner.MaximumMode &&
            !sim.Unlimited && sim.Season == 1 && host.Stage >= 16;
        bool GuideCanConfigure => GuideCareer && (GuideOwner.GuideFlags & GuideEligible) != 0;
        bool GuideEnabled => GuideCanConfigure && EvaluateWelcomeGuide().Visible;
        internal bool GuideSuppressOffers => GuideEnabled;

        void BuildWelcomeGuide()
        {
            BuildGuideMap();
            welcomeGuide = new WelcomeGuidePanel(screen, WelcomeGuideAction);
            var control=welcomeGuide.PrimaryControl;
            control.RegisterCallback<PointerUpEvent>(ReleaseButton,TrickleDown.TrickleDown);
            control.RegisterCallback<PointerMoveEvent>(TrackScroll,TrickleDown.TrickleDown);
            controls.Add(control);
        }

        void BindWelcomeGuide()
        {
            HideWelcomeGuide();
            GuideOwner?.ResetGuideWalk();
            walkCue=default;
            welcomeGuide?.ResetPresentation();
            tracedGuide=null;
            // Profiles already in progress before this feature never acquire the guide.
            // A real fresh profile is marked before its first positive simulation tick.
            if (GuideCareer && sim.Tick==0 && GuideOwner.GuideFlags==0)
                GuideOwner.SetGuide(GuideEligible,0);
            sim.GuideAidEnabled = GuideEnabled && (GuideOwner.GuideFlags & GuideStarted)!=0;
        }

        GuideCue EvaluateWelcomeGuide()
        {
            if (!GuideCanConfigure) return default;
            var owner=GuideOwner;
            int flags=owner.GuideFlags;
            bool started=(flags & GuideStarted)!=0;
            long elapsed=WelcomeGuideFlow.ElapsedTicks(sim.Tick,owner.GuideStartTick);
            var facts=new GuideFacts(elapsed,sim.Parked>0 || sim.Arrived>0,
                sim.Admitted>0,sim.Upgraded || sim.SpentCents>0,sim.Descents>0,sim.Level(Facility.Blue)>0,true,
                schoolVisited:(flags & WelcomeGuideFlow.SchoolVisitedFlag)!=0,
                liftVisited:(flags & WelcomeGuideFlow.LiftVisitedFlag)!=0);
            return WelcomeGuideFlow.Evaluate(facts,started,(flags & GuideDismissed)!=0,
                (flags & GuideOfficeSeen)!=0);
        }

        void RefreshWelcomeGuide()
        {
            if (welcomeGuide==null) return;
            var fact=EvaluateWelcomeGuide();
            sim.GuideAidEnabled = fact.Visible && (GuideOwner.GuideFlags & GuideStarted)!=0;
            if (!fact.Visible)
            {
                walkCue=default;
                GuideOwner?.ResetGuideWalk();
                HideWelcomeGuide();
                return;
            }
            GuideOwner.RegisterGuideStop(walkCue.Action);
            // Finish each physical leg before presenting the next fact.
            if (!walkCue.Visible || walkCue.Action==GuideAction.Start || walkCue.Action==fact.Action ||
                GuideOwner.GuideWalkReady) walkCue=fact;
            var cue=walkCue;
            GuideOwner.SetGuideWalkTarget(cue.Action);
            if (!MapClear || Market?.Blocking==true || hideAt>now)
            {
                HideWelcomeGuide();
                return;
            }
            bool walking=GuideOwner.GuideWalking;
            string description=cue.Text;
            string button=cue.Button;
            if (walking && cue.Action!=GuideAction.Start)
            {
                description=GuideOwner.GuideFollowing ? "Suis-moi, je te montre le chemin." : "Retrouve-moi sur le chemin.";
                button="Suivre Léa";
            }
            else if (cue.Action==GuideAction.Tickets)
                description="Les forfaits rapportent "+HudText.Cents(sim.FareCents(Facility.Tickets,StationLayout.GateIndex(0)))+" pièces.";
            else if (cue.Action==GuideAction.Office)
                description="Voici l'office. Les chantiers sont indépendants.";
            if (!walking && StationEntrance.GuideFacility(cue.Action) is Facility facility &&
                sim.Offer(facility,UpgradeAxis.Fare,facility==Facility.Tickets ? StationLayout.GateIndex(0) : 0).GuideAidCents>0)
                description="Je complète le prix d’un niveau ici si tu en as besoin.";
            if (!walking && WelcomeGuideFlow.ObservesMap(cue.Action)) button="Suivre Léa";
            if (fact.Action!=cue.Action && !walking && (cue.Action==GuideAction.Upgrade || cue.Action==GuideAction.Office))
                button="Suivre Léa";
            if (cue.Action==fact.Action && CanContinueFromStand(cue.Action))
                button = cue.Action==GuideAction.Lift ? "Voir les projets" : "Continuer la visite";
            shownGuide=cue;
            GuideVisible=true;
            welcomeGuide.Present(cue.Title,description,button,cue.Progress,LargeText,
                host.ReducedMotion,Screen.width<=390 || panelHeight<=660,cue.Action==GuideAction.Finish);
            RefreshGuideMap(cue);
            if (tracedGuide!=cue.Stage)
            {
                tracedGuide=cue.Stage;
                GuideOwner.TraceGuide(cue.Stage.ToString());
            }
        }

        void HideWelcomeGuide()
        {
            HideGuideMap();
            if (GuideVisible) welcomeGuide?.Hide();
            GuideVisible=false;
            shownGuide=default;
        }

        void DismissWelcomeGuide()
        {
            if (!GuideVisible || !GuideCanConfigure) return;
            GuideOwner.SetGuide(GuideOwner.GuideFlags|GuideDismissed,GuideOwner.GuideStartTick);
            GuideOwner.TraceGuide("Desactive");
            GuideOwner.ResetGuideWalk();
            walkCue=default;
            HideWelcomeGuide();
        }

        void RememberGuideRename()
        {
            var owner=GuideOwner;
            owner.SetGuide(owner.GuideFlags|WelcomeGuideFlow.GuideRenameUsedFlag,owner.GuideStartTick);
        }

        void ToggleGuide()
        {
            if (!GuideCanConfigure) return;
            int flags=GuideOwner.GuideFlags;
            if (GuideEnabled)
                GuideOwner.SetGuide(flags|GuideDismissed,GuideOwner.GuideStartTick);
            else
            {
                int usedRename=flags&WelcomeGuideFlow.GuideRenameUsedFlag;
                GuideOwner.SetGuide(GuideEligible|usedRename,sim.Tick);
                welcomeGuide?.ResetPresentation();
            }
            tracedGuide=null;
            walkCue=default;
            GuideOwner.ResetGuideWalk();
        }

        void RememberGuideOffice()
        {
            if (!GuideCanConfigure || (GuideOwner.GuideFlags&GuideStarted)==0) return;
            GuideOwner.SetGuide(GuideOwner.GuideFlags|GuideOfficeSeen,GuideOwner.GuideStartTick);
        }

        bool GuideActionReady(out GuideAction action)
        {
            action=shownGuide.Action;
            if (!GuideVisible || !GuideCanConfigure || !MapClear || Market?.Blocking==true || hideAt>now) return false;
            var current=EvaluateWelcomeGuide();
            return current.Visible && walkCue.Visible && walkCue.Action==action;
        }

        void WelcomeGuideMapAction()
        {
            if (!GuideActionReady(out var action)) return;
            if (action==GuideAction.Start) WelcomeGuideAction();
            else GuideOwner.FocusGuideTarget(action);
        }

        bool CanContinueFromStand(GuideAction action) => GuideOwner.GuideWalkReady &&
            (action==GuideAction.Lift || action==GuideAction.Upgrade &&
                ((GuideOwner.GuideFlags & WelcomeGuideFlow.SchoolExplainedFlag)!=0 ||
                !sim.Offer(Facility.School,UpgradeAxis.Fare).CanBuy));

        void WelcomeGuideAction()
        {
            if (!GuideActionReady(out var action)) return;
            GuideOwner.TraceGuide("Action "+action);
            var current=EvaluateWelcomeGuide();
            if (current.Action==action && CanContinueFromStand(action))
            {
                int completed = action==GuideAction.Lift ? WelcomeGuideFlow.LiftVisitedFlag : WelcomeGuideFlow.SchoolVisitedFlag;
                GuideOwner.SetGuide(GuideOwner.GuideFlags|completed,GuideOwner.GuideStartTick);
                RefreshWelcomeGuide();
                GuideOwner.FocusGuideTarget(walkCue.Action);
                return;
            }
            if (GuideOwner.GuideWalking || WelcomeGuideFlow.ObservesMap(action) ||
                (action!=GuideAction.Start && action!=GuideAction.Finish && current.Action!=action))
                GuideOwner.FocusGuideTarget(action);
            else switch (action)
            {
                case GuideAction.Start:
                    GuideOwner.SetGuide(GuideOwner.GuideFlags|GuideStarted,sim.Tick);
                    RefreshWelcomeGuide();
                    GuideOwner.FocusGuideTarget(walkCue.Action);
                    break;
                case GuideAction.Upgrade:
                    GuideOwner.StopGuideFollow();
                    // Optional discovery only: normal service rows, no forced choice.
                    ShowService(Facility.School);
                    if (Selected==Facility.School)
                    {
                        GuideOwner.SetGuide(GuideOwner.GuideFlags|WelcomeGuideFlow.SchoolExplainedFlag,GuideOwner.GuideStartTick);
                        host.FocusFacility(Facility.School);
                    }
                    break;
                case GuideAction.Office:
                    GuideOwner.StopGuideFollow(); GuideOwner.OpenOffice(); break;
                case GuideAction.Finish:
                    DismissWelcomeGuide();
                    ShowName(fromGuide:true);
                    break;
            }
            RefreshWelcomeGuide();
        }

    }
}
