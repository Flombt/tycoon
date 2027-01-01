using static Snowlift.HudText;
namespace Snowlift
{
    public sealed partial class ValleyHud
    {
        internal void ShowDepot()
        {
            Open(Page.Depot,HudSymbol.Chalet,"","Dameuses");
            int size=sim.GroomerCount;
            draw=()=>
            {
                int n=sim.GroomerCount;
                eyebrow.text="HANGAR NIV. "+n+"   ·   "+n+" / "+sim.OpenSlopes;
                if(size!=n && host is StationEntrance station)
                {
                    size=n;
                    station.FrameDepot();
                    ShowMessage("Hangar agrandi · Dameuse n° "+n);
                }
            };
            DepotRow(UpgradeAxis.GroomFleet,HudSymbol.Chalet,"Hangar",0);
            DepotRow(UpgradeAxis.GroomSpeed,HudSymbol.Timer,"Vitesse",1);
            DepotRow(UpgradeAxis.GroomWidth,HudSymbol.Tracks,"Lame",2);
            for(int i=0;i<4;i++)FollowBay(i);
            draw();
        }

        void FollowBay(int slot)
        {
            var followBay=Button(body,"suivre-dameuse-"+slot,"secondary","Suivre la dameuse",()=>
            {
                int trail=sim.AssignedTrail(slot);
                if(trail<0 || host is not StationEntrance station)return;
                Close(true);
                station.WatchGroomer(trail);
            });
            Icon(followBay.Face,HudSymbol.Tracks,22);
            var label=Text(followBay.Face,"","option-label");
            draw+=()=>
            {
                int trail=sim.AssignedTrail(slot);
                Visible(followBay,trail>=0);
                if(trail<0)return;
                var snow=sim.Snow(trail);
                string phase=snow.Dismounting?"Au hangar":snow.HeadingOut?"Départ":
                    snow.HeadingHome?"Retour":DomainLayout.TrailNames[trail];
                label.text="Suivre la n° "+(slot+1)+"  ·  "+phase;
            };
        }

        void DepotRow(UpgradeAxis axis,HudSymbol symbol,string heading,int tint)
        {
            var row=Box(body,"trail");
            var mark=Box(row,"axis-art");
            mark.AddToClassList("tint-"+tint);
            Icon(mark,symbol,28).SetAccent(Accent(tint));
            var copy=Box(row,"trail-caption");
            var name=Text(copy,heading,"trail-name");
            var detail=Text(copy,"","trail-condition");
            Offer displayed=default;
            var buy=Button(row,"atelier-"+axis,"open-trail",heading,()=>
            {
                if(sim!=host.Simulation || sim.Pending || !displayed.CanBuy)return;
                sim.Request(displayed);
                dirty=true;
            });
            var action=Text(buy.Face,"","trail-action");
            var price=Box(buy.Face,"trail-price");
            Icon(price,HudSymbol.Coin,18);
            var value=Text(price,"","cost");
            bool fleet=axis==UpgradeAxis.GroomFleet;
            draw+=()=>
            {
                displayed=sim.Offer(Facility.School,axis);
                int n=displayed.Level;
                bool max=n==Balance.MaxLevel(Facility.School,axis);
                bool locked=fleet && !max && n>=sim.OpenSlopes;
                buy.Available=displayed.CanBuy && !sim.Pending;
                buy.EnableInClassList("opened",max);
                buy.EnableInClassList("locked-trail",locked);
                action.text=max?"Maximum":locked?"Verrouillé":fleet?"Agrandir":"Améliorer";
                Visible(price,!max && !locked);
                value.text=Cents(displayed.PriceCents);
                name.text=fleet?heading:heading+" · Niv. "+n;
                string Speed(int level)=>Cents((long)System.Math.Round(sim.Effect(Facility.School,UpgradeAxis.GroomSpeed,0,level)*100));
                detail.text=fleet?(max?"4 dameuses":locked?"Ouvrir une autre piste":"+1 baie et 1 dameuse"):
                    axis==UpgradeAxis.GroomSpeed?Speed(n)+(max?"":" → "+Speed(n+1))+" m/s":
                    max?"Vitesse +30 %":"Vitesse +"+(15*(n-1))+" → +"+(15*n)+" %";
                buy.tooltip=heading+" · "+detail.text+(max || locked?"":" · "+value.text+" pièces");
            };
        }
    }
}