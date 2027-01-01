using UnityEngine;
using UnityEngine.UIElements;

namespace Snowlift
{
    public sealed partial class StationEntrance
    {
        sealed class CounterPin : VisualElement
        {
            readonly Label value;
            int number;
            public CounterPin()
            {
                pickingMode=PickingMode.Ignore;
                name="guichet-choisi";
                style.position=Position.Absolute;
                style.left=style.top=0;
                style.width=25;
                style.height=29;
                style.display=DisplayStyle.None;
                generateVisualContent+=Render;
                value=new Label{pickingMode=PickingMode.Ignore};
                value.style.position=Position.Absolute;
                value.style.left=value.style.top=0;
                value.style.width=25;
                value.style.height=24;
                value.style.paddingTop=value.style.paddingBottom=value.style.paddingLeft=value.style.paddingRight=0;
                value.style.marginTop=value.style.marginBottom=value.style.marginLeft=value.style.marginRight=0;
                value.style.unityTextAlign=TextAnchor.MiddleCenter;
                value.style.fontSize=14;
                value.style.unityFontStyleAndWeight=FontStyle.Bold;
                value.style.color=(Color)HudIcon.RGB(0x132d51);
                Add(value);
            }

            public void Mark(int n)
            {
                if(n==number)return;
                number=n;
                value.text=n>0?n.ToString():"+";
            }

            static void Render(MeshGenerationContext ctx)
            {
                var p=ctx.painter2D;
                void Marker(float x,float y,float radius,int color)
                {
                    p.fillColor=HudIcon.RGB(color);
                    p.BeginPath();
                    p.MoveTo(new Vector2(12.5f,y));
                    p.LineTo(new Vector2(12.5f-x,17f));
                    p.LineTo(new Vector2(12.5f+x,17f));
                    p.ClosePath();p.Fill();
                    p.BeginPath();
                    p.Arc(new Vector2(12.5f,12),radius,0,360);p.ClosePath();p.Fill();
                }
                Marker(8.7f,29,12,0x173352);
                Marker(6.6f,26.9f,10.45f,0xffcb45);
            }
        }

        CounterPin selectedPost;
        int gateFocus;
        void MakePostNotice(UIDocument doc)
        {
            selectedPost=new CounterPin();
            doc.rootVisualElement.Insert(0,selectedPost);
        }
        void ShowPostNotice()
        {
            if(selectedPost==null)return;
            bool show=hud.Selected==Facility.Tickets && hud.IsOpen;
            if(show)
            {
                bool newPost=hud.SelectedAxis==UpgradeAxis.Primary;
                int gate=newPost?StationLayout.GateIndex(simulation.GateCount):hud.SelectedGate;
                if((uint)gate>=StationLayout.GateCount)show=false;
                else
                {
                    int level=simulation.Level(Facility.Tickets,UpgradeAxis.Fare,gate);
                    int grade=CounterView.Grade(level);
                    float y=newPost?.61f:grade==0?1.82f:grade<3?2.45f:3.18f;
                    var target=StationLayout.Point(StationLayout.BoothX(gate),.66f,y);
                    selectedPost.Mark(newPost?-1:HudServiceInfo.GateNumber(gate));
                    show=FitMarker(selectedPost,target,25,29,15);
                }
            }
            selectedPost.style.display=show?DisplayStyle.Flex:DisplayStyle.None;
        }
    }
}
