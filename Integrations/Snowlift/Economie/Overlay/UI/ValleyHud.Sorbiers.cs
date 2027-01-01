using UnityEngine;
using UnityEngine.UIElements;
using static Snowlift.HudText;

namespace Snowlift
{
    public sealed partial class ValleyHud
    {
        int redTab;
        VisualElement redTabs,paintGrid;
        readonly HudControl[] redModes=new HudControl[3],paints=new HudControl[9];
        readonly Label[] paintPrice=new Label[9];
        readonly HudIcon[] paintCoin=new HudIcon[9];
        HudControl mix;
        Label mixState;

        void BuildRedTabs()
        {
            redTab=0;
            sheet.AddToClassList("sorbiers");
            redTabs=Box(header,"tabs");
            redTabs.PlaceBehind(header.Q("fermer"));
            string[] labels={"Ligne","Accueil","Style"};
            for(int i=0;i<3;i++)
            {
                int index=i;
                var tab=redModes[i]=Button(redTabs,"onglet-"+labels[i],"mode",labels[i],()=>RedTab(index));
                Text(tab.Face,labels[i],"mode-label");
            }
        }

        internal void RedTab(int index)
        {
            if(Selected!=Facility.Sorbiers || sim.ActiveLevel(Facility.Sorbiers)==0 || sim!=host.Simulation)return;
            CancelInput();
            redTab=index;
            focusedRow=index==1?6:0;
            revealIndex=-1;
            SetScroll(scroll,0);
            DrawService();
            ResizeSheet();
            host.FocusFacility(Facility.Sorbiers);
        }

        void BuildPaintGrid()
        {
            paintGrid=Box(body,"paint-grid");
            VisualElement line=null;
            for(int i=0;i<9;i++)
            {
                if(i%3==0)line=Box(paintGrid,"paint-row");
                int index=i;
                var label=StationSimulation.PaintNames[i];
                var button=paints[i]=Button(line,"couleur-"+i,"paint",label,()=>
                {
                    if(Selected==Facility.Sorbiers && sim==host.Simulation && sim.SelectPaint(index))SyncRedTabs();
                });
                var picture=Box(button.Face,"paint-img");
                picture.style.backgroundImage=Resources.Load<Texture2D>("Sorbiers/"+i);
                Text(button.Face,label,"paint-name");
                var price=Box(button.Face,"paint-cost");
                paintCoin[i]=Icon(price,HudSymbol.Coin,15);
                paintPrice[i]=Text(price,"","paint-text");
            }
            mix=Button(paintGrid,"melange","secondary","Mélanger mes couleurs",()=>
            {
                if(Selected!=Facility.Sorbiers || sim!=host.Simulation)return;
                sim.ToggleMix();
                SyncRedTabs();
            });
            Icon(mix.Face,HudSymbol.Sparkles,22);
            Text(mix.Face,"Mélanger mes couleurs","option-label");
            mixState=Text(mix.Face,"","mix-toggle");
        }

        void SyncRedTabs()
        {
            Visible(redTabs,sim.ActiveLevel(Facility.Sorbiers)>0);
            for(int i=0;i<3;i++)redModes[i].EnableInClassList("chosen",redTab==i);
            Visible(hero,redTab!=2);
            Visible(paintGrid,redTab==2);
            if(redTab!=2)return;
            for(int i=0;i<9;i++)
            {
                bool bought=sim.OwnsPaint(i);
                bool selected=bought && (sim.MixedPaint || sim.SelectedPaint==i);
                paints[i].EnableInClassList("chosen",selected);
                int price=sim.PaintPrice(i);
                paints[i].Available=sim.CoinsCents>=price*100;
                Visible(paintCoin[i],price>0);
                paintPrice[i].text=selected?"Choisi":bought?"Acquis":price==0?"Gratuit":Coins(price);
            }
            mix.EnableInClassList("chosen",sim.MixedPaint);
            mixState.text=sim.MixedPaint?"Oui":"Non";
        }
    }
}
