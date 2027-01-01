using UnityEngine;
using UnityEngine.UIElements;

namespace Snowlift
{
    /// Illustration vectorielle originale : la pose est reconstruite par le temps
    /// réel de l'interface, pas par la simulation ni par des images externes.
    internal sealed class WelcomeGuideCharacter : VisualElement
    {
        static readonly Color Ink=HudIcon.RGB(0x17354a), Paper=HudIcon.RGB(0xfffcf4),
            Jacket=HudIcon.RGB(0x18a39e), Shade=HudIcon.RGB(0x087576), Ice=HudIcon.RGB(0xc9f0e9),
            Coral=HudIcon.RGB(0xe96658), Gold=HudIcon.RGB(0xffc34f), Wool=HudIcon.RGB(0xffe6aa),
            Skin=HudIcon.RGB(0xffc69f), Cheek=HudIcon.RGB(0xf59989), Hair=HudIcon.RGB(0x6a3d32);
        Painter2D pen;
        Vector2 cursor,first,origin;
        float unit,shiftY,t;
        int stage=1;
        bool finished,reduced,initialized,win;
        double started,lastDraw=-1;
        Vector2 oldWrist;

        internal WelcomeGuideCharacter()
        {
            name="lea-guide-personnage";
            pickingMode=PickingMode.Ignore;
            style.flexShrink=0;
            generateVisualContent+=Paint;
            oldWrist=Target(1,false);
        }

        // Le même personnage garde un langage corporel propre à chaque conseil.
        static Vector2 Target(int step,bool complete) => complete?new Vector2(102,30):step switch
        {
            1=>new Vector2(104,35), 2=>new Vector2(112,60), 3=>new Vector2(91,86),
            4=>new Vector2(96,65), 5=>new Vector2(105,33), _=>new Vector2(106,57)
        };

        internal void Pose(int step,bool complete,bool still,double now)
        {
            bool changed=!initialized || stage!=step || finished!=complete;
            if(changed)
            {
                oldWrist=initialized?Wrist(t):Target(step,complete);
                win=complete || initialized && (stage==4 && step==5 || stage==5 && step==6);
                stage=step;finished=complete;started=now;initialized=true;
                t=0;lastDraw=-1;
            }
            if(reduced!=still)
            {
                reduced=still;lastDraw=-1;
                if(still)t=3;
                MarkDirtyRepaint();
            }
            if(still)
            {
                if(changed){t=3;MarkDirtyRepaint();}
                return;
            }
            t=(float)System.Math.Max(0,now-started);
            // Animation de pose à 24 i/s ; hors salutation le portrait dort
            // puis se réveille doucement pour un clignement et une respiration.
            float cycle=t%4.6f;
            bool lively=t<2.15f || cycle>3.64f && cycle<4.02f;
            if(lastDraw<0 || now-lastDraw>=(lively?1d/24:1d/9))
            {
                lastDraw=now;
                MarkDirtyRepaint();
            }
        }

        internal void ResetPose()
        {
            initialized=false; stage=1; finished=false; win=false;
            t=0; lastDraw=-1; oldWrist=Target(1,false);
        }

        internal void Resume(double now)
        {
            // Ne pas rejouer le salut ou une victoire à la fermeture d'une fiche.
            started=now-3;lastDraw=-1;t=3;
        }

        Vector2 Wrist(float age)
        {
            var end=Target(stage,finished);
            if(reduced)return end;
            float f=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.32f));
            var hand=Vector2.Lerp(oldWrist,end,f);
            float wave=(stage==1||stage==5||finished)?Mathf.Sin(age*12)*Mathf.Clamp01((2.1f-age)*1.25f):0;
            float signal=stage==2||stage==6?Mathf.Sin(age*7)*Mathf.Clamp01((1.45f-age)*1.25f):0;
            return hand+new Vector2(5.2f*wave+2.6f*signal,2.1f*wave-2.1f*signal);
        }

        Vector2 V(float x,float y)=>origin+new Vector2(x,y+shiftY)*unit;
        void Begin(float x,float y){pen.BeginPath();pen.MoveTo(first=cursor=V(x,y));}
        void To(float x,float y){pen.LineTo(cursor=V(x,y));}
        void Bend(float x,float y,float endX,float endY)
        {
            var a=cursor;var b=V(x,y);var c=V(endX,endY);
            for(int i=1;i<=6;i++){float u=i/6f;pen.LineTo((1-u)*(1-u)*a+2*u*(1-u)*b+u*u*c);}
            cursor=c;
        }
        void Stroke(Color color,float width){pen.strokeColor=color;pen.lineWidth=unit*width;pen.Stroke();}
        void Shape(Color color,float border=0)
        {
            if((cursor-first).sqrMagnitude>.0001f)pen.LineTo(first);
            pen.fillColor=color;pen.Fill();if(border>0)Stroke(Ink,border);
        }
        void Dot(Color color,float x,float y,float radius,float border=0)
        {
            pen.BeginPath();pen.Arc(V(x,y),radius*unit,0,360);pen.fillColor=color;pen.Fill();
            if(border>0)Stroke(Ink,border);
        }
        void Line(Color color,float width,float x,float y,float endX,float endY)
        {Begin(x,y);To(endX,endY);Stroke(color,width);}
        void Curve(Color color,float width,float x,float y,float bx,float by,float ex,float ey)
        {Begin(x,y);Bend(bx,by,ex,ey);Stroke(color,width);}

        void Paint(MeshGenerationContext ctx)
        {
            unit=Mathf.Min(contentRect.width/120f,contentRect.height/128f);
            if(!(unit>0))return;
            origin=new Vector2((contentRect.width-120*unit)*.5f,(contentRect.height-128*unit)*.5f);
            pen=ctx.painter2D;pen.lineCap=LineCap.Round;pen.lineJoin=LineJoin.Round;
            shiftY=0;
            Background();
            Vector2 wrist=Wrist(t);
            Arm(wrist);
            Body();
            shiftY=reduced?0:Mathf.Sin(t*2.7f)*.65f;
            Face();
            shiftY=0;
            Foreground(wrist);
            Sparkles();
            pen=null;
        }

        void Background()
        {
            Dot(Ice,59,64,48);
            Dot(HudIcon.RGB(0xe9f9f4),59,62,43);
            Begin(18,73);To(38,42);To(52,59);To(73,35);To(100,74);Bend(60,102,18,73);
            Shape(HudIcon.RGB(0xb9e0db));
            Begin(29,55);To(38,42);To(48,55);To(39,51);To(34,58);Shape(Paper);
            Begin(61,52);To(73,35);To(84,52);To(75,48);To(71,54);Shape(Paper);
            Dot(Paper,28,30,2);Dot(Paper,93,29,2.8f);Dot(Paper,98,72,1.8f);
            // Disque de neige discret, uniquement un ancrage visuel.
            Begin(19,108);Bend(60,98,100,108);Bend(60,125,19,108);Shape(HudIcon.RGB(0xd0e6dc));
        }

        void Arm(Vector2 wrist)
        {
            float elbowX=stage==3?87:91;
            float elbowY=stage==1||stage==5||finished?77:stage==2||stage==6?77:91;
            Begin(77,83);Bend(elbowX+5,elbowY+6,elbowX,elbowY);Bend(elbowX+6,wrist.y+8,wrist.x,wrist.y);
            Stroke(Ink,16);
            Begin(77,83);Bend(elbowX+5,elbowY+6,elbowX,elbowY);Bend(elbowX+6,wrist.y+8,wrist.x,wrist.y);
            Stroke(Jacket,11.8f);
            Line(Shade,3.8f,elbowX-4,elbowY+2,elbowX+3,elbowY-1);
            Dot(Wool,wrist.x,wrist.y,6.7f,2.8f);
            Dot(Wool,wrist.x-5,wrist.y+1,3.4f,1.9f);
        }

        void Body()
        {
            // Épaule gauche et écharpe visible, distinctes du bras animé.
            Begin(39,78);Bend(23,78,19,93);To(19,106);Bend(23,113,31,110);To(38,95);
            Shape(Jacket,3.3f);
            Begin(36,74);To(48,68);To(68,68);Bend(84,72,89,85);To(89,111);
            Bend(61,125,29,112);To(31,88);Bend(32,79,36,74);Shape(Jacket,3.5f);
            Begin(35,90);To(43,83);To(44,115);To(37,114);Shape(Paper);
            Begin(77,83);To(83,90);To(83,113);To(76,115);Shape(Shade);
            Line(Ink,2.6f,58,87,58,119);Line(Paper,2,58,91,58,111);
            Begin(39,73);To(48,67);To(58,74);To(68,67);To(78,73);To(71,85);To(58,81);To(46,85);Shape(Shade,2.8f);
            Begin(45,76);To(69,76);Bend(73,82,67,86);To(44,83);Shape(Coral,2.8f);
            Begin(65,84);To(75,83);To(80,100);To(70,98);Shape(Coral,2.4f);
            Line(Paper,1.8f,72,90,77,90);
            Dot(Paper,68,106,7.2f,2);
            Begin(63,108);To(67,102);To(70,106);To(73,104);To(74,108);Shape(Shade);
        }

        void Face()
        {
            // Cheveux châtains et deux mèches sous le bonnet, puis traits mobiles.
            Begin(30,40);Bend(26,22,44,23);Bend(60,11,76,26);Bend(86,39,81,62);
            To(84,85);Bend(76,90,66,79);To(45,83);Bend(32,91,25,81);To(29,59);Shape(Hair,3.2f);
            Dot(Skin,34,52,5.3f,2.5f);Dot(Skin,78,52,5.3f,2.5f);
            Begin(33,40);Bend(35,30,55,30);Bend(76,30,79,42);To(77,59);
            Bend(72,73,56,74);Bend(40,74,34,59);To(33,40);Shape(Skin,3.1f);
            Begin(32,43);Bend(40,27,51,31);Bend(48,44,33,48);Shape(Hair,2.3f);
            Begin(77,43);Bend(71,34,64,34);To(73,47);Bend(78,54,78,43);Shape(Hair,2.2f);
            Dot(Cheek,43,59,4.2f);Dot(Cheek,69,59,4.2f);
            bool celebrate=finished||win&&t<1.6f;
            float cycle=t%4.6f;
            bool blink=!reduced && cycle>3.74f && cycle<3.89f;
            Curve(Ink,2.2f,40,47,44,44,49,47);
            Curve(Ink,2.2f,63,47,68,44,72,47);
            if(blink||celebrate)
            {
                Curve(Ink,3,41,53,45,48,49,53);
                Curve(Ink,3,63,53,67,48,71,53);
            }
            else
            {
                float gaze=stage==2||stage==6?1f:0;
                Dot(Ink,45+gaze,52,2.8f);Dot(Ink,67+gaze,52,2.8f);
                Dot(Paper,44+gaze,51,1);Dot(Paper,66+gaze,51,1);
            }
            Curve(HudIcon.RGB(0xd68d72),1.9f,55,54,53,57,57,58);
            float opening=reduced||t>1.15f?0:Mathf.Abs(Mathf.Sin(t*16))*3.8f;
            Begin(50,63);Bend(56,66,63,63);
            Bend(57,68+opening,50,63);Shape(HudIcon.RGB(0x923f40),1.3f);
            if(opening>1.6f)Line(Paper,1.5f,53,65,58,65);
            // Bonnet épais, pompon et écusson : silhouette de guide alpin intacte.
            Dot(Wool,55,11,7.3f,2.6f);
            Begin(30,35);Bend(30,17,50,16);Bend(72,14,80,31);To(80,40);To(30,40);Shape(Gold,3.4f);
            Curve(Wool,3.3f,40,30,42,19,51,18);
            Curve(Wool,3.3f,55,29,55,21,55,17);
            Curve(Wool,3.3f,69,30,67,22,63,18);
            Begin(29,35);Bend(54,31,81,35);To(80,43);Bend(54,40,30,43);Shape(Shade,3.1f);
            Dot(Paper,56,37,5.8f,1.8f);
            Begin(52,39);To(55,34);To(59,39);Shape(Shade);
        }

        void Foreground(Vector2 wrist)
        {
            if(stage==3)
            {
                // Le guichet : petit forfait illustré, attaché à la main.
                float x=wrist.x+1,y=wrist.y-15;
                Begin(x-9,y);To(x+9,y-3);To(x+12,y+15);To(x-6,y+18);Shape(Paper,2.6f);
                Line(TealSafe,3,x-5,y+4,x+7,y+2);
                Line(HudIcon.RGB(0xb4c9c4),1.8f,x-3,y+10,x+6,y+9);
                Dot(Wool,wrist.x,wrist.y,6,2.5f);
            }
            else if(stage==4)
            {
                float x=wrist.x+4,y=wrist.y-17;
                Line(Ink,2.9f,x,y,x,wrist.y+10);
                Begin(x,y);To(x+17,y+4);To(x,y+10);Shape(Coral,2);
                Dot(Wool,wrist.x,wrist.y,5.8f,2.5f);
            }
        }

        static readonly Color TealSafe=HudIcon.RGB(0x087576);
        void Sparkles()
        {
            if(!(finished||win||stage==1))return;
            if(reduced&&!finished)return;
            float strength=reduced?1:Mathf.Clamp01((1.8f-t)*1.9f);
            if(strength<=0)return;
            float size=3.5f+2.4f*(reduced?0:Mathf.Sin(Mathf.Clamp01(t/.85f)*Mathf.PI));
            Star(98,17-4*(1-strength),size,strength);
            Star(18,29+3*(1-strength),size*.75f,strength);
        }
        void Star(float x,float y,float r,float strength)
        {
            Begin(x,y-r);To(x+r*.27f,y-r*.27f);To(x+r,y);
            To(x+r*.27f,y+r*.27f);To(x,y+r);To(x-r*.27f,y+r*.27f);
            To(x-r,y);To(x-r*.27f,y-r*.27f);
            var color=Gold;color.a=strength;Shape(color);
        }
    }
}
