using UnityEngine;
using UnityEngine.UIElements;

namespace Snowlift
{
    public sealed partial class ValleyHud
    {
        const float GuidePinSize = 48f;
        const float GuidePinHalf = GuidePinSize * .5f;
        HudControl guideMapPin;
        GuideAction guideMapTarget;
        bool guideMapShown, guideMapOffscreen;
        Vector2 guidePinDirection = Vector2.down;
        float guidePinPulse;
        double guidePinNextPaint, guidePinStarted;

        void BuildGuideMap()
        {
            // Fixed HudControl, not a clickable overlay. World gestures outside its
            // 48-unit hit square still follow the normal panel-picking contract.
            guideMapPin = Button(baseLayer, "guide-repere", "guide-map-pin", "Repère de Léa", WelcomeGuideMapAction);
            guideMapPin.style.position = Position.Absolute;
            guideMapPin.style.left = 0;
            guideMapPin.style.top = 0;
            guideMapPin.style.width = guideMapPin.style.height = GuidePinSize;
            guideMapPin.style.minWidth = guideMapPin.style.minHeight = GuidePinSize;
            guideMapPin.style.maxWidth = guideMapPin.style.maxHeight = GuidePinSize;
            guideMapPin.Face.style.width = guideMapPin.Face.style.height = GuidePinSize;
            guideMapPin.Face.style.flexGrow = 0;
            // No generic cream button underneath the map marker: retain its full
            // hit area but let the real snow/building show through the pulse.
            var face = guideMapPin.Face.style;
            face.backgroundColor=Color.clear;
            face.borderTopWidth=face.borderBottomWidth=face.borderLeftWidth=face.borderRightWidth=0;
            face.paddingTop=face.paddingBottom=face.paddingLeft=face.paddingRight=0;
            guideMapPin.Face.generateVisualContent += PaintGuideMap;
            Visible(guideMapPin, false);
        }

        static bool UsableGuideRect(Rect r) => float.IsFinite(r.x) && float.IsFinite(r.y) &&
            float.IsFinite(r.width) && float.IsFinite(r.height) && r.width > 0 && r.height > 0;

        // The safe strip is measured from the real responsive widgets, rather
        // than guessed from desktop pixels or a fixed height for the tutorial.
        bool GuideMapWindow(out Rect area)
        {
            Rect bounds = baseLayer.worldBound;
            area = default;
            if (!UsableGuideRect(bounds)) return false;
            float left = bounds.xMin + 9, right = bounds.xMax - 9;
            float upper = bounds.yMin + 9, lower = bounds.yMax - 9;
            var bar = top.worldBound;
            var navigation = dock.worldBound;
            if (UsableGuideRect(bar)) upper = Mathf.Max(upper, bar.yMax + 6);
            if (UsableGuideRect(navigation)) lower = Mathf.Min(lower, navigation.yMin - 6);
            var card = welcomeGuide?.Element;
            if (card != null && card.resolvedStyle.display != DisplayStyle.None)
            {
                Rect box = card.worldBound;
                if (UsableGuideRect(box))
                {
                    // The onboarding card is anchored to the upper or lower
                    // screen. Keep the whole marker out of its strip in both cases.
                    if (box.center.y < bounds.center.y) upper = Mathf.Max(upper, box.yMax + 7);
                    else lower = Mathf.Min(lower, box.yMin - 7);
                }
            }
            if (right-left < GuidePinSize+4 || lower-upper < GuidePinSize+4) return false;
            area = Rect.MinMaxRect(left, upper, right, lower);
            return true;
        }

        internal Vector2 GuideMapViewport()
        {
            // The camera is orthographic. Aim the world point just under the
            // center of the unoccluded strip, leaving space for the arrow above it.
            if (!GuideMapWindow(out Rect area) || !UsableGuideRect(root.worldBound)) return new Vector2(.5f,.5f);
            Rect full = root.worldBound;
            Vector2 point = area.center + new Vector2(0, Mathf.Min(20, area.height*.16f));
            return new Vector2(Mathf.Clamp01((point.x-full.xMin)/full.width),
                1-Mathf.Clamp01((point.y-full.yMin)/full.height));
        }

        void RefreshGuideMap(GuideCue cue)
        {
            if (guideMapPin == null) return;
            if (!cue.Visible || !MapClear || Market?.Blocking == true || root.panel == null ||
                GuideOwner == null || !GuideOwner.TryGuideMapPoint(cue.Action, out Vector2 pixel) ||
                !GuideMapWindow(out Rect area))
            { HideGuideMap(); return; }
            if (guideMapTarget != cue.Action)
            {
                // A simulation event can advance the guide while the pin is held.
                // Releasing that contact must never trigger the new target.
                guideMapPin.Cancel();
                guideMapTarget = cue.Action;
                guidePinStarted=now;
                guideMapPin.tooltip = "Suivre Léa";
            }
            if (guideMapShown && guideMapPin.HasInput) return;
            Vector2 goal = RuntimePanelUtils.ScreenToPanel(root.panel, pixel);
            if (!float.IsFinite(goal.x) || !float.IsFinite(goal.y)) { HideGuideMap(); return; }
            Vector2 ideal = goal - new Vector2(0, 21f);
            Vector2 center = new Vector2(Mathf.Clamp(ideal.x, area.xMin+GuidePinHalf, area.xMax-GuidePinHalf),
                Mathf.Clamp(ideal.y, area.yMin+GuidePinHalf, area.yMax-GuidePinHalf));
            // On-screen the little tip touches the target. Off-screen, or when
            // covered by the guide, the same arrow points in its real direction.
            guideMapOffscreen = (center-ideal).sqrMagnitude > 16f;
            Vector2 direction = goal-center;
            if (direction.sqrMagnitude < 4) direction = new Vector2(0,1);
            else direction.Normalize();
            if ((direction-guidePinDirection).sqrMagnitude > .0001f)
            { guidePinDirection = direction; guideMapPin.Face.MarkDirtyRepaint(); }
            Vector2 local = baseLayer.WorldToLocal(center) - Vector2.one * GuidePinHalf;
            guideMapPin.style.translate = new Translate(Mathf.Round(local.x), Mathf.Round(local.y), 0);
            if (!guideMapShown)
            { guideMapShown = true; Visible(guideMapPin, true); }
            float age=(float)(now-guidePinStarted);
            float pulse = host.ReducedMotion ? 0f : .5f+.5f*Mathf.Sin(age*(age<1.6f?6.1f:3.4f));
            if ((host.ReducedMotion && guidePinPulse != 0) || (!host.ReducedMotion && now >= guidePinNextPaint))
            {
                guidePinPulse = pulse;
                guidePinNextPaint = now + .06;
                guideMapPin.Face.MarkDirtyRepaint();
            }
        }

        void HideGuideMap()
        {
            if (guideMapPin == null || !guideMapShown) return;
            guideMapPin.Cancel();
            Visible(guideMapPin, false);
            guideMapShown = false;
            guideMapTarget = GuideAction.None;
            guideMapOffscreen = false;
        }

        static string GuideTargetName(GuideAction action) => action switch
        {
            GuideAction.Parking => "Parking – repère de Léa",
            GuideAction.Tickets => "Guichets – repère de Léa",
            GuideAction.Upgrade => "Piste école – repère de Léa",
            GuideAction.Lift => "Télésiège – repère de Léa",
            GuideAction.Office => "Office du tourisme – repère de Léa",
            _ => "Repère de Léa"
        };

        void PaintGuideMap(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            Vector2 center = new Vector2(GuidePinHalf, GuidePinHalf);
            Vector2 d = guidePinDirection;
            Vector2 side = new Vector2(-d.y,d.x);
            var teal = (Color)HudIcon.RGB(0x087576);
            var ink = (Color)HudIcon.RGB(0x17354a);
            var paper = (Color)HudIcon.RGB(0xfffcf4);
            // Tiny pulse and shadow only; never veil the surrounding playable map.
            p.BeginPath(); p.Arc(center, 15f+guidePinPulse*2f, 0, 360);
            p.fillColor = new Color(.10f,.69f,.70f,.10f+.12f*(1-guidePinPulse)); p.Fill();
            p.strokeColor=new Color(.08f,.58f,.59f,.42f+.18f*(1-guidePinPulse)); p.lineWidth=1.6f; p.Stroke();
            p.BeginPath(); p.Arc(center+new Vector2(0,2), 12.4f, 0, 360);
            p.fillColor = new Color(.06f,.18f,.24f,.32f); p.Fill();
            p.BeginPath(); p.MoveTo(center+d*20); p.LineTo(center+d*10+side*5);
            p.LineTo(center+d*10-side*5); p.ClosePath(); p.fillColor=teal; p.Fill();
            p.strokeColor=paper; p.lineWidth=1.5f; p.Stroke();
            p.BeginPath(); p.Arc(center, 11.5f, 0, 360);
            p.fillColor=teal; p.Fill(); p.strokeColor=paper; p.lineWidth=2f; p.Stroke();
            p.BeginPath(); p.Arc(center, 7.1f, 0, 360);
            p.fillColor=paper; p.Fill();
            p.BeginPath(); p.Arc(center, 3.7f, 0, 360);
            p.fillColor=HudIcon.RGB(0xffca5e); p.Fill(); p.strokeColor=ink; p.lineWidth=1.3f; p.Stroke();
        }
    }
}