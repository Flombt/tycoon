using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Snowlift
{
    /// Carte légère du guide : seule sa surface visible intercepte la carte.
    /// Les décisions, événements et états du parcours restent hors de cette vue.
    internal sealed class WelcomeGuidePanel
    {
        static readonly Color Ink = HudIcon.RGB(0x17354a);
        static readonly Color Teal = HudIcon.RGB(0x087576);
        static readonly Color Paper = HudIcon.RGB(0xfffcf4);
        static readonly Color Edge = HudIcon.RGB(0xd7e3de);
        static readonly Color Muted = HudIcon.RGB(0x4e6874);

        static readonly Color Honey=HudIcon.RGB(0xb57416), Track=HudIcon.RGB(0xe0e9e2);
        readonly Label heading, description, progress, primaryText, dismissText, identityName;
        readonly WelcomeGuideCharacter portrait;
        readonly VisualElement header, copy, progressBar, actions;
        readonly VisualElement[] segments=new VisualElement[6];
        bool displayed, configured, large, narrow, reduced, welcoming, complete;
        int currentStep;
        double animationAt=-1, progressAt=-1;
        float progressFrom, progressValue, progressTarget;
        bool animationRunning, progressRunning;

        internal VisualElement Element { get; }
        internal HudControl PrimaryControl { get; }
        internal HudControl DismissControl { get; }

        internal WelcomeGuidePanel(VisualElement parent, Action primary, Action dismiss)
        {
            Element = new VisualElement { name = "guide-accueil", pickingMode = PickingMode.Position };
            Element.style.position = Position.Absolute;
            Element.style.left = Element.style.right = 12;
            Element.style.top = 85;
            Element.style.backgroundColor = Paper;
            Element.style.flexDirection = FlexDirection.Column;
            Round(Element, 20);
            Border(Element, Edge, 1, 4, HudIcon.RGB(0xb7c9c4));
            // Ce bandeau compact ne remplace jamais la carte ni une fiche du jeu.
            parent.Add(Element);

            header = Row();
            header.style.alignItems = Align.FlexStart;
            Element.Add(header);
            portrait = new WelcomeGuideCharacter();
            header.Add(portrait);
            copy = new VisualElement { pickingMode = PickingMode.Ignore };
            copy.style.flexGrow = 1;
            copy.style.flexShrink = 1;
            copy.style.minWidth = 0;
            header.Add(copy);

            var identity = Row();
            identity.style.alignItems = Align.Center;
            copy.Add(identity);
            identityName = LabelText("L\u00e9a \u00b7 Guide", Teal, 13, true);
            identityName.style.flexGrow = 1;
            identityName.style.flexShrink = 1;
            identity.Add(identityName);
            progress = LabelText("", Teal, 12, true);
            progress.style.paddingLeft = progress.style.paddingRight = 7;
            progress.style.paddingTop = progress.style.paddingBottom = 1;
            progress.style.backgroundColor = (Color)HudIcon.RGB(0xe4f3ec);
            progress.style.flexShrink = 0;
            progress.style.marginLeft = 5;
            Round(progress, 10);
            identity.Add(progress);
            progressBar=Row();
            progressBar.name="guide-progression";
            progressBar.style.marginTop=4;
            progressBar.style.height=5;
            copy.Add(progressBar);
            for(int i=0;i<segments.Length;i++)
            {
                var track=new VisualElement{pickingMode=PickingMode.Ignore};
                track.style.flexGrow=1;
                track.style.flexBasis=0;
                track.style.backgroundColor=Track;
                track.style.overflow=Overflow.Hidden;
                if(i!=0)track.style.marginLeft=3;
                Round(track,3);
                progressBar.Add(track);
                var fill=new VisualElement{pickingMode=PickingMode.Ignore};
                fill.style.position=Position.Absolute;
                fill.style.left=fill.style.top=fill.style.bottom=0;
                fill.style.backgroundColor=Teal;
                fill.style.width=0;
                Round(fill,3);
                track.Add(fill);segments[i]=fill;
            }
            heading = LabelText("", Ink, 19, true);
            heading.style.marginTop = 4;
            copy.Add(heading);
            description = LabelText("", Muted, 15, false);
            description.style.marginTop = 4;
            copy.Add(description);

            actions = Row();
            actions.style.marginTop = 8;
            Element.Add(actions);
            PrimaryControl = MakeControl("guide-action", primary, true, out primaryText);
            PrimaryControl.style.flexGrow = 1;
            PrimaryControl.style.flexShrink = 1;
            actions.Add(PrimaryControl);
            DismissControl = MakeControl("guide-passer", dismiss, false, out dismissText);
            DismissControl.style.minWidth = 80;
            DismissControl.style.marginLeft = 8;
            dismissText.text = "Passer";
            DismissControl.tooltip = "Passer l'accompagnement";
            actions.Add(DismissControl);
            Hide();
        }

        static VisualElement Row()
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            return row;
        }

        static Label LabelText(string value, Color color, float size, bool bold)
        {
            var l = new Label(value) { pickingMode = PickingMode.Ignore, enableRichText = false };
            l.style.color = color;
            l.style.fontSize = size;
            l.style.unityFontStyleAndWeight = bold ? FontStyle.Bold : FontStyle.Normal;
            l.style.whiteSpace = WhiteSpace.Normal;
            l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
            l.style.paddingLeft = l.style.paddingRight = l.style.paddingTop = l.style.paddingBottom = 0;
            return l;
        }

        static HudControl MakeControl(string id, Action action, bool primary, out Label text)
        {
            var c = new HudControl(id, "guide-button", action);
            c.style.minHeight = 44;
            c.style.minWidth = 44;
            var face = c.Face;
            face.style.paddingLeft = face.style.paddingRight = 10;
            face.style.paddingTop = face.style.paddingBottom = 6;
            face.style.backgroundColor = primary ? Teal : (Color)HudIcon.RGB(0xf0f4ee);
            face.style.justifyContent = Justify.Center;
            Round(face, 13);
            Border(face, primary ? HudIcon.RGB(0x159992) : Edge, 1, 3,
                primary ? HudIcon.RGB(0x17505a) : HudIcon.RGB(0xc3d0c5));
            text = LabelText("", primary ? Paper : Ink, 15, true);
            text.style.unityTextAlign = TextAnchor.MiddleCenter;
            text.style.whiteSpace = WhiteSpace.NoWrap;
            text.style.flexGrow = 1;
            text.style.flexShrink = 1;
            text.style.minWidth = 0;
            face.Add(text);
            return c;
        }

        static void Round(VisualElement v, float radius)
        {
            v.style.borderTopLeftRadius = v.style.borderTopRightRadius = radius;
            v.style.borderBottomLeftRadius = v.style.borderBottomRightRadius = radius;
        }

        static void Border(VisualElement v, Color color, float width, float bottom, Color shadow)
        {
            v.style.borderTopWidth = v.style.borderLeftWidth = v.style.borderRightWidth = width;
            v.style.borderBottomWidth = bottom;
            v.style.borderTopColor = v.style.borderLeftColor = v.style.borderRightColor = color;
            v.style.borderBottomColor = shadow;
        }

        void ApplySize(bool largeText, bool reducedMotion, bool compact, bool welcome)
        {
            if(configured && largeText==large && compact==narrow && reducedMotion==reduced && welcome==welcoming)return;
            configured=true;
            large=largeText;narrow=compact;reduced=reducedMotion;welcoming=welcome;
            Element.EnableInClassList("reduced",reducedMotion);
            // La carte d'accueil est volontairement plus généreuse. Ensuite le
            // portrait se réduit, les actions conservent leur cible d'accès 44 px.
            Element.style.top=compact?70:84;
            Element.style.left=Element.style.right=compact?10:12;
            Element.style.paddingLeft=Element.style.paddingRight=welcome?(compact?12:15):(compact?9:11);
            Element.style.paddingTop=Element.style.paddingBottom=compact?7:9;
            portrait.style.display=DisplayStyle.None;
            portrait.style.width=0;
            portrait.style.height=0;
            portrait.style.marginRight=0;
            header.style.alignItems=welcome?Align.Center:Align.FlexStart;
            identityName.style.fontSize=largeText?15:compact?12:13;
            heading.style.fontSize=largeText?19:compact?16:18;
            description.style.fontSize=largeText?16:compact?13:14;
            heading.style.marginTop=welcome?6:3;
            description.style.marginTop=welcome?5:3;
            primaryText.style.fontSize=dismissText.style.fontSize=largeText?17:15;
            progress.style.fontSize=largeText?14:12;
            actions.style.marginTop=welcome?10:6;
            if(reduced)FinishAnimation();
        }

        static int Step(string value)
        {
            // Les six étapes sont affichées textuellement même si le rendu des
            // segments est désactivé ; aucun second compteur décoratif.
            if(value!=null && value.Length>0)
                for(int i=0;i<value.Length;i++)if(value[i]>='1'&&value[i]<='6')return value[i]-'0';
            return 0;
        }

        void PaintProgress(float value)
        {
            progressValue=value;
            for(int i=0;i<segments.Length;i++)
            {
                segments[i].style.width=Length.Percent(100*Mathf.Clamp01(value-i));
                segments[i].style.backgroundColor=complete||i+1<currentStep?Teal:Honey;
            }
        }

        void FinishAnimation()
        {
            animationRunning=progressRunning=false;
            copy.style.translate=new Translate(0,0);
            copy.style.opacity=1;
            portrait.style.scale=new Scale(Vector3.one);
            PaintProgress(progressTarget);
        }

        void Animate(double now)
        {
            if(reduced)return;
            // Un dessin peut se déplacer de quelques pixels, jamais les boutons
            // ni leurs zones tactiles. Pas de machine à écrire bloquant la lecture.
            if(animationRunning)
            {
                float u=Mathf.Clamp01((float)((now-animationAt)/.39));
                float ease=1-Mathf.Pow(1-u,3);
                float overshoot=Mathf.Sin(u*Mathf.PI)*Mathf.Sin(u*Mathf.PI*2)*.034f;
                copy.style.translate=new Translate(0,3.8f*(1-ease));
                copy.style.opacity=.86f+.14f*ease;
                float p=.955f+.045f*ease+overshoot;
                portrait.style.scale=new Scale(new Vector3(p,p,1));
                if(u>=1){animationRunning=false;copy.style.translate=new Translate(0,0);copy.style.opacity=1;portrait.style.scale=new Scale(Vector3.one);}
            }
            if(progressRunning)
            {
                float f=Mathf.Clamp01((float)((now-progressAt)/.48));
                PaintProgress(Mathf.Lerp(progressFrom,progressTarget,1-Mathf.Pow(1-f,3)));
                if(f>=1)progressRunning=false;
            }
        }

        internal void Present(string title,string text,string action,string step,
            bool largeText,bool reducedMotion,bool compact)
        {
            title??="";text??="";action??="";step??="";
            int next=Step(step);
            bool done=next==6 && string.Equals(action,"Continuer seul",StringComparison.Ordinal);
            bool milestone=next!=currentStep || complete!=done;
            double now=Time.unscaledTimeAsDouble;
            ApplySize(largeText,reducedMotion,compact,next==1);
            // Seul le vrai changement de jalon retrigger le mouvement. Une
            // estimation de prix réécrite pendant le jeu ne fait pas ressurgir Léa.
            if(milestone || primaryText.text!=action)
            {
                PrimaryControl.Cancel();DismissControl.Cancel();
            }
            if(milestone)
            {
                currentStep=next;complete=done;
                animationAt=progressAt=now;
                progressFrom=progressValue;
                progressTarget=next;
                animationRunning=progressRunning=!reduced;
                if(reduced)FinishAnimation();
            }
            if(heading.text!=title)heading.text=title;
            if(description.text!=text)description.text=text;
            if(progress.text!=step)progress.text=step;
            if(primaryText.text!=action){primaryText.text=action;PrimaryControl.tooltip=action;}
            bool hasAction=action.Length>0;
            SetVisible(progress,step.Length>0);
            SetVisible(progressBar,false);
            SetVisible(PrimaryControl,hasAction);
            DismissControl.style.marginLeft=hasAction?8:0;
            if(!displayed)
            {
                displayed=true;
                SetVisible(Element,true);
                // Le retour de fiche reprend la pose, sans rejouer le salut.
                if(!milestone)portrait.Resume(now);
            }
            // The character now plays in the scene, not inside the dialogue.
            Animate(now);
        }

        internal void ResetPresentation()
        {
            currentStep=0; complete=false; configured=false;
            progressValue=progressFrom=progressTarget=0;
            portrait.ResetPose();
            Hide();
        }

        internal void Hide()
        {
            PrimaryControl.Cancel();DismissControl.Cancel();
            displayed=false;
            FinishAnimation();
            SetVisible(Element,false);
        }

        static void SetVisible(VisualElement e, bool value)
        {
            var style = value ? DisplayStyle.Flex : DisplayStyle.None;
            if (e.style.display.value != style || e.style.display.keyword != StyleKeyword.Undefined)
                e.style.display = style;
        }
    }
}
