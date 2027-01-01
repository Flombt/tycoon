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
        Label guideSheetPrompt;
        VisualElement guideSheetHalo, guideSheetTarget;
        bool guideSheetSucceeded;
        GuideAction sheetGuideAction;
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
            welcomeGuide = new WelcomeGuidePanel(screen, WelcomeGuideAction, DismissWelcomeGuide);
            foreach (var control in new[] {welcomeGuide.PrimaryControl, welcomeGuide.DismissControl})
            {
                control.RegisterCallback<PointerUpEvent>(ReleaseButton,TrickleDown.TrickleDown);
                control.RegisterCallback<PointerMoveEvent>(TrackScroll,TrickleDown.TrickleDown);
                controls.Add(control);
            }
        }

        void BindWelcomeGuide()
        {
            HideWelcomeGuide();
            ClearGuideSheet();
            GuideOwner?.ResetGuideWalk();
            walkCue=default;
            welcomeGuide?.ResetPresentation();
            tracedGuide=null;
            // Profiles already in progress before this feature never acquire the guide.
            // A real fresh profile is marked before its first positive simulation tick.
            if (GuideCareer && sim.Tick==0 && GuideOwner.GuideFlags==0)
                GuideOwner.SetGuide(GuideEligible,0);
        }

        GuideCue EvaluateWelcomeGuide()
        {
            if (!GuideCanConfigure) return default;
            var owner=GuideOwner;
            int flags=owner.GuideFlags;
            bool started=(flags & GuideStarted)!=0;
            long elapsed=WelcomeGuideFlow.ElapsedTicks(sim.Tick,owner.GuideStartTick);
            var facts=new GuideFacts(elapsed,sim.Parked>0 || sim.Arrived>0,
                sim.Admitted>0,sim.Upgraded,sim.Descents>0,sim.Level(Facility.Blue)>0,true);
            return WelcomeGuideFlow.Evaluate(facts,started,(flags & GuideDismissed)!=0,
                (flags & GuideOfficeSeen)!=0);
        }

        void RefreshWelcomeGuide()
        {
            if (welcomeGuide==null) return;
            var fact=EvaluateWelcomeGuide();
            RefreshGuideSheetPrompt(fact);
            if (!fact.Visible)
            {
                walkCue=default;
                GuideOwner?.ResetGuideWalk();
                HideWelcomeGuide();
                return;
            }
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
            else if (cue.Action==GuideAction.Upgrade)
            {
                var offer=sim.Offer(Facility.School,UpgradeAxis.Slalom);
                description="Ajoute un slalom pour "+HudText.Cents(offer.PriceCents)+" pièces.";
            }
            if (!walking && WelcomeGuideFlow.ObservesMap(cue.Action)) button="Suivre Léa";
            if (fact.Action!=cue.Action && !walking && (cue.Action==GuideAction.Upgrade || cue.Action==GuideAction.Office))
                button="Suivre Léa";
            shownGuide=cue;
            GuideVisible=true;
            welcomeGuide.Present(cue.Title,description,button,cue.Progress,LargeText,
                host.ReducedMotion,Screen.width<=390 || panelHeight<=660);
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
            ClearGuideSheet();
        }

        void ToggleGuide()
        {
            if (!GuideCanConfigure) return;
            int flags=GuideOwner.GuideFlags;
            if (GuideEnabled)
                GuideOwner.SetGuide(flags|GuideDismissed,GuideOwner.GuideStartTick);
            else
            {
                GuideOwner.SetGuide(GuideEligible,sim.Tick);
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

        void WelcomeGuideAction()
        {
            if (!GuideActionReady(out var action)) return;
            GuideOwner.TraceGuide("Action "+action);
            if (GuideOwner.GuideWalking || WelcomeGuideFlow.ObservesMap(action) ||
                (action!=GuideAction.Start && action!=GuideAction.Finish && EvaluateWelcomeGuide().Action!=action))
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
                    OpenGuideService(Facility.School,UpgradeAxis.Slalom);
                    if (Selected==Facility.School) AddGuideSheetPrompt(action,"Léa : utilise le bouton Améliorer sur la ligne Slalom.");
                    break;
                case GuideAction.Office:
                    GuideOwner.StopGuideFollow(); GuideOwner.OpenOffice(); break;
                case GuideAction.Finish: DismissWelcomeGuide(); break;
            }
            RefreshWelcomeGuide();
        }

        void AddGuideSheetPrompt(GuideAction action,string message)
        {
            if (body==null) return;
            ClearGuideSheet();
            guideSheetPrompt=new Label(message){name="guide-fiche",pickingMode=PickingMode.Ignore};
            guideSheetPrompt.style.whiteSpace=WhiteSpace.Normal;
            guideSheetPrompt.style.color=(Color)HudIcon.RGB(0x087576);
            guideSheetPrompt.style.backgroundColor=(Color)HudIcon.RGB(0xe4f3ec);
            guideSheetPrompt.style.fontSize=LargeText ? 16 : 13;
            guideSheetPrompt.style.paddingLeft=guideSheetPrompt.style.paddingRight=10;
            guideSheetPrompt.style.paddingTop=guideSheetPrompt.style.paddingBottom=7;
            guideSheetPrompt.style.marginBottom=7;
            guideSheetPrompt.style.borderTopLeftRadius=guideSheetPrompt.style.borderTopRightRadius=9;
            guideSheetPrompt.style.borderBottomLeftRadius=guideSheetPrompt.style.borderBottomRightRadius=9;
            body.Insert(System.Math.Min(1,body.childCount),guideSheetPrompt);
            sheetGuideAction=action;
        }

        void ClearGuideSheet()
        {
            guideSheetPrompt?.RemoveFromHierarchy();
            guideSheetPrompt=null;
            sheetGuideAction=GuideAction.None;
            guideSheetSucceeded=false;
            HighlightGuideTarget(null);
        }

        void HighlightGuideTarget(VisualElement target)
        {
            if (guideSheetTarget!=target)
            {
                guideSheetHalo?.RemoveFromHierarchy();
                guideSheetHalo=null;
                guideSheetTarget=target;
                if (target!=null)
                {
                    guideSheetHalo=new VisualElement {name="guide-cible-fiche",pickingMode=PickingMode.Ignore};
                    var style=guideSheetHalo.style;
                    style.position=Position.Absolute; style.left=style.right=style.top=style.bottom=0;
                    style.borderTopLeftRadius=style.borderTopRightRadius=style.borderBottomLeftRadius=style.borderBottomRightRadius=12;
                    style.borderTopWidth=style.borderRightWidth=style.borderBottomWidth=style.borderLeftWidth=3;
                    target.Add(guideSheetHalo);
                }
            }
            if (guideSheetHalo==null) return;
            float alpha=host.ReducedMotion ? 1f : .65f+.35f*(.5f+.5f*Mathf.Sin((float)now*5f));
            var edge=new Color(1f,.77f,.21f,alpha);
            var halo=guideSheetHalo.style;
            halo.borderTopColor=halo.borderRightColor=halo.borderBottomColor=halo.borderLeftColor=edge;
        }

        void RefreshGuideSheetPrompt(GuideCue cue)
        {
            if (!cue.Visible || page!=Page.Service || closing || !Selected.HasValue)
            { ClearGuideSheet(); return; }
            if (Selected==Facility.School && (cue.Action==GuideAction.Upgrade || sheetGuideAction==GuideAction.Upgrade))
            {
                if (guideSheetPrompt==null || guideSheetPrompt.parent!=body) AddGuideSheetPrompt(GuideAction.Upgrade,"");
                if (sim.Upgraded)
                {
                    if (!guideSheetSucceeded) GuideOwner.TraceGuide("Investissement confirme");
                    guideSheetSucceeded=true;
                    guideSheetPrompt.text="Bravo, investissement réalisé ! Ferme la fiche pour observer la piste.";
                    HighlightGuideTarget(null);
                }
                else
                {
                    bool chosen=SelectedAxis==UpgradeAxis.Slalom;
                    string price=HudText.Cents(sim.Offer(Facility.School,UpgradeAxis.Slalom).PriceCents);
                    guideSheetPrompt.text=chosen ? "Léa : utilise le bouton Améliorer ("+price+" pièces)." : "Léa : sélectionne la ligne Slalom.";
                    HighlightGuideTarget(body.Q<HudControl>(chosen?"ameliorer":"axe-slalom"));
                }
            }
            else if (Selected==Facility.Tickets && (cue.Action==GuideAction.Tickets || sheetGuideAction==GuideAction.Tickets))
            {
                if (guideSheetPrompt==null || guideSheetPrompt.parent!=body) AddGuideSheetPrompt(GuideAction.Tickets,"");
                guideSheetPrompt.text=sim.Admitted>0 ? "Léa : premier forfait vendu ! Retourne sur la carte." :
                    "Léa : observe les premières ventes de forfaits. Aucun achat nécessaire.";
                HighlightGuideTarget(null);
            }
            else ClearGuideSheet();
        }

        void OpenGuideService(Facility facility, UpgradeAxis? axis=null)
        {
            if (facility==Facility.Tickets) ShowService(facility,StationLayout.GateIndex(0));
            else ShowService(facility);
            if (Selected!=facility) return;
            if (axis.HasValue) SelectAxis(axis.Value);
            host.FocusFacility(facility);
        }
    }
}
