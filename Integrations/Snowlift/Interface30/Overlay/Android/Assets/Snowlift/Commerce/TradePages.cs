using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tycoon.Commerce
{
    public sealed partial class TradePanel
    {
        void GiftLabel()
        {
            var w=owner.Wallet;
            if (gift==null) return;
            gift.SetEnabled(w.GiftReady);
            int seconds=GuestWallet.PlaySeconds-w.activeToday;
            giftTimer.text=w.GiftReady ? "Récupérer" : w.day!=0 && w.dailyClaim==w.day ? "Reçu" :
                (seconds/60)+":"+(seconds%60).ToString("00");
        }

        void Shop(bool packs)
        {
            bool packsAvailable=Desktop || store!=null;
            if (!packsAvailable) packs=false;
            Page("boutique","Boutique","gem",Close);
            var tabs=packsAvailable ? Box(content,"market-tabs") : null;
            void Tab(string key,string label,bool active,bool left,string art)
            {
                var tab=Command(tabs,key,"market-tab",() => Shop(!left));
                if (left) tab.AddToClassList("market-tab-left");
                if (active) tab.AddToClassList("market-video");
                tab.Add(new TradeArt(art,20));
                Text(tab,label);
            }
            if (packsAvailable)
            {
                Tab("onglet-pieces","Pièces",!packs,true,"cash");
                Tab("onglet-joyaux","Joyaux",packs,false,"gem");
            }
            rate=owner.StandardMinute;
            showingPacks=packs;
            if (packs)
            {
                bool demo=Desktop && owner.Trial;
                for (int k=0;k<GuestWallet.Packs.Count;k++)
                {
                    int i=k;
                    var pack=GuestWallet.Packs[i];
                    string display=PackPrice(pack);
                    var line=Row("+"+pack.Gems,"gem");
                    var buy=Command(line,"lot-"+i,"market-action",() => BuyPack(i,display));
                    buy.AddToClassList("market-ok");
                    Text(buy,string.IsNullOrEmpty(display) ? "Indisponible" : demo ? "Essai" : display);
                    buy.SetEnabled(demo || (!Desktop && !owner.Trial && !string.IsNullOrEmpty(display)));
                }
            }
            else
            {
                for (int k=0;k<GuestWallet.Exchanges.Count;k++)
                {
                    int i=k;
                    var formula=GuestWallet.Exchanges[i];
                    bool valid=rate>0 && rate<=long.MaxValue/formula.Minutes;
                    var line=Row(valid ? "+"+money(formula.Minutes*rate) : "Indisponible","cash");
                    var buy=Command(line,"change-"+i,"market-action",()=>ConfirmExchange(i));
                    buy.AddToClassList("market-pay");
                    buy.Add(new TradeArt("gem",24));
                    Text(buy,formula.Gems.ToString());
                    buy.SetEnabled(valid && owner.Wallet.gems>=formula.Gems);
                }
            }
            var giftLine=Row("+"+GuestWallet.Daily+" joyaux","gift");
            gift=Command(giftLine,"cadeau-jour","market-action",() =>
            {
                if (Commit((GuestWallet w, ref long cash) => w.ClaimGift())) Shop(packs);
            });
            gift.AddToClassList("market-ok");
            giftTimer=Text(gift,"");
            GiftLabel();
            if (store?.PrivacyRequired==true) Wide("confidentialite","Confidentialité des pubs","market-muted",()=>store.Privacy());
        }

        VisualElement Row(string heading,string icon)
        {
            var row=Box(content,"market-row");
            row.Add(new TradeArt(icon,30));
            var details=Box(row,"market-details");
            var value=Text(details,heading);
            value.tooltip=heading;
            if (value.text.Length>12) { value.style.fontSize=13; value.style.whiteSpace=WhiteSpace.Normal; }
            return row;
        }

        void ConfirmExchange(int index)
        {
            long quote=rate;
            var price=GuestWallet.Exchanges[index];
            var buyer=owner;
            Page("change","Échange","cash",()=>Shop(false));
            Prize(quote*price.Minutes);
            Wide("valider-change","Échanger "+price.Gems+" joyaux","market-pay",()=>
            {
                if (owner==buyer && Commit((GuestWallet w,ref long cash)=>w.ExchangeCash(index,quote,ref cash)))
                    Result("+"+money(quote*price.Minutes)+" pièces");
                else Shop(false);
            },"gem").SetEnabled(buyer.Wallet.gems>=price.Gems);
        }

        string PackPrice(GuestWallet.Pack pack) => Desktop ?
            (pack.EuroCents/100m).ToString("0.00",CultureInfo.InvariantCulture).Replace('.',',')+" €" : store?.Price(pack.Id);

        void BuyPack(int index,string displayed)
        {
            var pack=GuestWallet.Packs[index];
            bool demo=Desktop && owner.Trial;
            if (!demo && (Desktop || owner.Trial || store==null || string.IsNullOrEmpty(displayed))) return;
            Page("achat",demo ? "Achat d’essai" : "Achat de joyaux","gem",()=>Shop(true));
            Text(content,pack.Gems+" joyaux","market-number");
            Wide("valider-achat",demo ? "Simuler l’achat" : "Acheter · "+displayed,"market-ok",()=>
            {
                if (demo)
                {
                    if (owner.Trial && Commit((GuestWallet w,ref long balance)=>w.DeliverVerified(pack.Id,"demo-"+Guid.NewGuid().ToString("N"))))
                        Result("Essai · +"+pack.Gems+" joyaux");
                    return;
                }
                if (PackPrice(pack)!=displayed || owner.Trial) { Shop(true); return; }
                busy=true;
                int token=++interaction;
                store.Purchase(pack.Id,msg=>
                {
                    if (disposed || token!=interaction) return;
                    Result(msg);
                });
            });
            if (!demo) Wide("annuler-achat","Annuler","market-muted",()=>Shop(true));
        }

        void Return()
        {
            var w=owner.Wallet;
            if (w.baseCash<=0) { Close(); return; }
            long token=w.ticket;
            void Base()
            {
                if (Commit((GuestWallet next,ref long cash)=>next.Collect(token,1,ref cash))) Close();
                else { Close(); savedTicket=token; }
            }
            Page("absence","Hors ligne","gem",Base);
            Prize(w.baseCash);
            bool safe=w.baseCash<=long.MaxValue/3;
            if (safe)
            {
                void Paid(int multiplier)
                {
                    if (Commit((GuestWallet next,ref long cash)=>next.Collect(token,multiplier,ref cash)))
                        Result("Total reçu · "+money(w.baseCash*multiplier));
                    else Return();
                }
                Button Bonus(string id,int x,string price,string style,string icon,Action pay)
                {
                    var choice=Command(content,id,"market-wide",pay);
                    choice.AddToClassList(style);
                    var amount=Text(choice,"×"+x+"   "+money(w.baseCash*x),"market-total");
                    if (amount.text.Length>14) amount.style.fontSize=12;
                    amount.style.whiteSpace=WhiteSpace.Normal;
                    choice.Add(new TradeArt(icon,26));
                    Text(choice,price);
                    return choice;
                }
                if (Desktop || store!=null)
                {
                    var ad=Bonus("absence-double",2,VideoLabel,"market-video","play",
                        ()=>Watch("return_double",()=>Paid(2),Return));
                    ad.SetEnabled(VideoReady);
                    if (!VideoReady && store!=null) ready=Return;
                }
                int price=w.TriplePrice;
                var triple=Bonus("absence-triple",3,price.ToString(),"market-pay","gem",()=>
                {
                    Page("triple","Gains ×3","gem",Return);
                    Prize(w.baseCash*3,false);
                    Wide("payer-triple","Utiliser "+price+" joyaux","market-pay",()=>Paid(3),"gem").SetEnabled(owner.Wallet.gems>=price);
                });
                triple.SetEnabled(w.gems>=price);
            }
            Wide("absence-simple","Garder mes gains","market-ok",Base);
        }

        public void OpenOffer()
        {
            if (busy || owner==null || owner.Wallet.quiet || owner.Wallet.offer==VisitOffer.None || (!Desktop && store==null)) return;
            var w=owner.Wallet;
            var kind=w.offer;
            long stamp=w.shownAt;
            bool flight=kind==VisitOffer.Flight;
            if (flight && !Landed || !flight && !owner.CoachAvailable) return;
            string label=flight ? theme.Name : theme.Coach;
            void Skip()
            {
                var now=owner.Wallet;
                if (now.offer!=kind || now.shownAt!=stamp || Commit((GuestWallet next,ref long cash)=>next.Dismiss(kind,stamp))) Close();
            }
            Page("escale",label,flight ? theme.Icon : "bus",Skip);
            var hero=Box(content,"market-offer-hero");
            hero.style.height=124;
            hero.style.alignItems=Align.Center; hero.style.justifyContent=Justify.Center;
            hero.style.backgroundColor=flight ? (Color)new Color32(226,241,247,255) : (Color)new Color32(244,235,216,255);
            hero.style.borderTopLeftRadius=hero.style.borderTopRightRadius=hero.style.borderBottomLeftRadius=hero.style.borderBottomRightRadius=13;
            var illustration=new TradeArt(flight ? theme.Icon : "bus",120,true);
            illustration.style.width=182;
            hero.Add(illustration);
            string gain=flight ? "+"+OfferValue(w.offerCash) : "+"+GuestWallet.CoachSize+" visiteurs";
            if (!VideoReady && store!=null) ready=OpenOffer;
            void Reopen()
            {
                if (owner.Wallet.offer!=kind || owner.Wallet.shownAt!=stamp || (!flight && !owner.CoachAvailable)) Close();
                else OpenOffer();
            }
            var cta=Command(content,"voir-escale","market-wide",()=>
            {
                if (owner.Wallet.offer!=kind || owner.Wallet.shownAt!=stamp || (!flight && !owner.CoachAvailable)) { Close(); return; }
                Watch(flight?"event_cash":"event_coach",()=>
                {
                    if (Commit((GuestWallet next,ref long cash)=>next.Redeem(kind,stamp,ref cash,owner.CoachAvailable)))
                    {
                        Result(flight ? gain : "Car réservé · "+GuestWallet.CoachSize+" visiteurs");
                        if (!flight) OnCoach?.Invoke();
                    }
                    else Reopen();
                },Reopen);
            });
            cta.AddToClassList("market-video");
            cta.AddToClassList("market-offer-cta");
            cta.style.minHeight=52; cta.style.height=52;
            cta.style.marginTop=9; cta.style.marginBottom=1;
            cta.style.backgroundColor=(Color)new Color32(30,111,125,255);
            cta.style.borderBottomColor=(Color)new Color32(18,73,88,255);
            cta.style.borderBottomWidth=2;
            cta.style.borderTopLeftRadius=cta.style.borderTopRightRadius=cta.style.borderBottomLeftRadius=cta.style.borderBottomRightRadius=12;
            cta.Add(new TradeArt("play",22));
            var copy=Box(cta,"market-offer-copy");
            copy.style.flexGrow=1; copy.style.flexShrink=1;
            var amount=Text(copy,gain,"market-offer-gain");
            amount.style.color=Color.white; amount.style.fontSize=gain.Length>20 ? 13 : 19;
            amount.style.whiteSpace=WhiteSpace.Normal;
            var video=Text(copy,VideoLabel,"market-offer-condition");
            video.style.color=(Color)new Color32(224,243,243,255); video.style.fontSize=11;
            cta.SetEnabled(VideoReady);
        }

        void Watch(string placement,Action accept,Action retry)
        {
            if (!VideoReady || busy) return;
            busy=true;
            var profile=owner;
            int seq=++interaction;
            void Finish(bool earned)
            {
                if (disposed || seq!=interaction || owner!=profile || !busy) return;
                busy=false;
                interaction++;
                preview=0; demoComplete=null;
                if (earned) accept(); else retry();
            }
            if (!Desktop)
            {
                store.ShowReward(placement,Finish);
                return;
            }
            Page("demo","Vidéo démo","time",()=>Finish(false));
            var badge=Box(content,"market-count");
            badge.Add(new TradeArt(placement=="event_coach" ? "bus" : placement=="event_cash" ? theme.Icon : "cash",66));
            countdown=Text(content,"5 s");
            var rail=Box(content,"market-meter");
            meter=Box(rail,"market-meter-fill");
            meter.style.width=Length.Percent(0);
            preview=5;
            demoComplete=()=>Finish(true);
            Wide("annuler-video","Interrompre","market-muted",()=>Finish(false));
        }
    }
}
