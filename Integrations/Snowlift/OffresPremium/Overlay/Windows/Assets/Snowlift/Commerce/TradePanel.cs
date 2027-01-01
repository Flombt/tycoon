using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tycoon.Commerce
{
    // One small paired wallet and a single temporary map offer. No purchase on pointer-down.
    public sealed partial class TradePanel : IDisposable
    {
        readonly Func<IGameEconomy> game;
        readonly Func<bool> save;
        readonly Func<long,string> money;
        readonly Action<string> toast;
        readonly Action cancelGestures;
        readonly ThemeEvent theme;
        readonly IStoreServices store;
        readonly VisualElement screen, overlay, card;
        readonly Button shortcut, chip;
        readonly Label gemCount, chipText, chipTime;
        readonly VisualElement chipFill;
        VisitOffer chipKind;
        readonly TradeArt chipIcon;
        readonly Dictionary<string,Action> actions = new Dictionary<string,Action>();
        IGameEconomy owner;
        VisualElement content, meter;
        Label countdown, giftTimer;
        Action back, demoComplete, ready;
        Button gift;
        long savedTicket, rate;
        float active, visibleTime, preview;
        int transition = -1, pointer = -1, interaction, oldGems = -1;
        bool outside, busy, disposed, showingPacks;
        int shopRevision;
        public void ToggleOffers()
        {
            if (busy || IsOpen || owner==null || owner!=game()) return;
            Commit((GuestWallet w, ref long balance)=>
            {
                w.quiet=!w.quiet;
                if (w.quiet) w.Dismiss();
                return true;
            });
        }
        Vector2 start;
        string screenId;
        public bool IsOpen => screenId != null;
        public bool Blocking => IsOpen || pointer >= 0 || transition == Time.frameCount;
        public bool ShowingFlight => owner != null && owner.Wallet.offer == VisitOffer.Flight && !owner.Wallet.quiet;
#if SNOWLIFT_PUBLIC
        bool Desktop => false;
#else
        bool Desktop => Application.isEditor || Application.platform == RuntimePlatform.WindowsPlayer ||
            Application.platform == RuntimePlatform.LinuxPlayer || Application.platform == RuntimePlatform.OSXPlayer;
#endif
        bool VideoReady => Desktop || (store?.CanWatch ?? false);
        string VideoLabel => !VideoReady ? "Indisponible" : Desktop ? "Vidéo démo" : "Voir la pub";
        public bool Landed { get; set; }
        public bool BayFree { get; set; } = true;
        public string ScreenId => screenId;
        public Action OnCoach;

        public TradePanel(VisualElement screen, VisualElement top, VisualElement coin, Func<IGameEconomy> game,
            Func<bool> save, Func<long,string> money, Action<string> toast, Action cancelGestures, ThemeEvent theme)
        {
            this.screen = screen;
            this.game = game;
            this.save = save;
            this.money = money;
            this.toast = toast;
            this.cancelGestures = cancelGestures;
            this.theme = theme;
            owner = game();
            screen.styleSheets.Add(Resources.Load<StyleSheet>("TycoonCommerce/Market"));
            screen.AddToClassList("market-map");
            shortcut = Command(null,"boutique","market-gem",() => Shop(false));
            shortcut.tooltip = "Boutique et joyaux";
            shortcut.Add(new TradeArt("gem",27));
            gemCount = Text(shortcut,"");
            var plus = new Label("+") { pickingMode=PickingMode.Ignore };
            plus.AddToClassList("market-plus");
            shortcut.Add(plus);
            top.Insert(top.IndexOf(coin),shortcut);
            chip = Command(screen,"escale","market-chip",OpenOffer);
            // Inline styling keeps the updated offers compatible with the bundled stylesheet.
            chip.style.width=74;
            chip.style.height=74;
            chip.style.minHeight=74;
            chip.style.left=StyleKeyword.Auto;
            chip.style.right=7;
            chip.style.paddingTop=2; chip.style.paddingBottom=2;
            chip.style.paddingLeft=3; chip.style.paddingRight=3;
            chip.style.borderTopLeftRadius=chip.style.borderTopRightRadius=chip.style.borderBottomLeftRadius=chip.style.borderBottomRightRadius=14;
            chip.style.borderTopWidth=chip.style.borderLeftWidth=chip.style.borderRightWidth=1;
            chip.style.borderBottomWidth=2;
            chip.style.flexDirection=FlexDirection.Column;
            chip.style.alignItems=Align.Stretch;
            chip.style.justifyContent=Justify.Center;
            var crest=Box(chip,"market-offer-crest");
            crest.style.alignItems=Align.Center;
            crest.style.justifyContent=Justify.Center;
            crest.style.height=36;
            chipIcon = new TradeArt(theme.Icon,36,true);
            chipIcon.style.width=51;
            crest.Add(chipIcon);
            chipText=OfferLabel(chip,13);
            chipText.style.height=15;
            chipTime=OfferLabel(chip,10);
            chipTime.style.height=12;
            var rail=Box(chip,"market-offer-rail");
            rail.style.height=2;
            rail.style.backgroundColor=(Color)new Color32(185,204,217,255);
            rail.style.overflow=Overflow.Hidden;
            chipFill=Box(rail,"market-offer-fill");
            chipFill.style.height=2;
            chipFill.style.backgroundColor=(Color)new Color32(10,109,153,255);
            Show(chip,false);
            overlay = Box(screen,"market-shade");
            overlay.name = "market-shade";
            overlay.pickingMode = PickingMode.Position;
            overlay.RegisterCallback<PointerDownEvent>(e =>
            {
                outside = e.isPrimary && e.target == overlay;
                startOutside=e.position;
            });
            overlay.RegisterCallback<PointerUpEvent>(e =>
            {
                if (outside && e.isPrimary && e.target == overlay && ((Vector2)e.position-startOutside).sqrMagnitude<64) Back();
                outside=false;
            });
            overlay.RegisterCallback<PointerCancelEvent>(_ => outside=false);
            card = Box(overlay,"market-card");
            card.pickingMode = PickingMode.Position;
            card.name = "market-card";
            Show(overlay,false);
            if (!Desktop) store = StoreServices.Connect?.Invoke(DeliverOrder);
            RestoreActions();
        }

        Vector2 startOutside;
        void RestoreActions()
        {
            actions.Clear();
            actions["boutique"] = () => Shop(false);
            actions["escale"] = OpenOffer;
        }

        public void Dispose()
        {
            disposed = true;
            interaction++;
            store?.Dispose();
            shortcut.RemoveFromHierarchy();
            chip.RemoveFromHierarchy();
            overlay.RemoveFromHierarchy();
            screen.RemoveFromClassList("market-open");
        }

        static VisualElement Box(VisualElement parent,string name)
        {
            var v = new VisualElement { pickingMode=PickingMode.Ignore };
            v.AddToClassList(name);
            parent.Add(v);
            return v;
        }
        static Label OfferLabel(VisualElement parent,int size)
        {
            var label=Text(parent,"");
            label.style.fontSize=size;
            label.style.height=16;
            label.style.marginLeft=0; label.style.marginRight=0;
            label.style.paddingLeft=0; label.style.paddingRight=0;
            label.style.unityTextAlign=TextAnchor.MiddleCenter;
            label.style.unityFontStyleAndWeight=FontStyle.Bold;
            label.style.color=(Color)new Color32(18,52,87,255);
            label.style.whiteSpace=WhiteSpace.NoWrap;
            return label;
        }
        void StyleOffer(bool flight)
        {
            var kind=flight ? VisitOffer.Flight : VisitOffer.Coach;
            if (chipKind==kind) return;
            chipKind=kind;
            chipIcon.Set(flight ? theme.Icon : "bus");
            chip.style.backgroundColor=(Color)new Color32(255,252,245,250);
            chip.style.borderTopColor=chip.style.borderRightColor=chip.style.borderLeftColor=Color.white;
            chip.style.borderBottomColor=flight ? (Color)new Color32(32,112,166,255) : (Color)new Color32(186,119,34,255);
            chipFill.style.backgroundColor=flight ? (Color)new Color32(10,109,153,255) : (Color)new Color32(179,111,21,255);
        }
        // The Park economy uses whole coins; do not round or abbreviate the claimed sum on the offer sheet.
        string OfferValue(long amount) => money(amount) + " €";
        static void Show(VisualElement v,bool visible)
        {
            var wanted = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (v.style.display.keyword != StyleKeyword.Undefined || v.style.display.value != wanted) v.style.display = wanted;
        }
        static Label Text(VisualElement parent,string value,string kind=null)
        {
            var l = new Label(value) { enableRichText=false,pickingMode=PickingMode.Ignore };
            l.AddToClassList("market-copy");
            if (kind!=null) l.AddToClassList(kind);
            parent.Add(l);
            return l;
        }
        Button Command(VisualElement parent,string id,string style,Action action)
        {
            var b = new Button { name=id, text="", focusable=true };
            b.AddToClassList("market-button");
            b.AddToClassList(style);
            parent?.Add(b);
            bool moved = false;
            b.RegisterCallback<PointerDownEvent>(e =>
            {
                moved = !e.isPrimary || e.button!=0;
                pointer=e.pointerId;
                start=e.position;
            },TrickleDown.TrickleDown);
            b.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (pointer==e.pointerId && ((Vector2)e.position-start).sqrMagnitude>64) moved=true;
            },TrickleDown.TrickleDown);
            b.RegisterCallback<PointerCancelEvent>(_ => { moved=true; pointer=-1; });
            b.RegisterCallback<PointerCaptureOutEvent>(_ => pointer=-1);
            b.RegisterCallback<PointerUpEvent>(e =>
            {
                if (pointer!=e.pointerId || ((Vector2)e.position-start).sqrMagnitude>64) moved=true;
                pointer=-1;
            },TrickleDown.TrickleDown);
            b.RegisterCallback<KeyDownEvent>(_ => moved=false);
            void Activate()
            {
                if (disposed || moved || b.panel==null || !b.enabledInHierarchy || !b.visible ||
                    b.resolvedStyle.display==DisplayStyle.None || transition==Time.frameCount ||
                    (busy && id!="annuler-video" && id!="fermer-commerce") ||
                    ((b==shortcut || b==chip) && IsOpen) || !ReferenceEquals(owner,game())) return;
                transition=Time.frameCount;
                action();
            }
            b.clicked += Activate;
            actions[id]=Activate;
            return b;
        }

#if UNITY_EDITOR || SNOWLIFT_REVIEW || PARK_REVIEW
        public bool InspectPress(string id)
        {
            if (!actions.TryGetValue(id,out var a)) return false;
            int previous=transition;
            a();
            return previous!=transition || screenId!=null;
        }
#endif

        public bool Hit(VisualElement v) => v!=null && (v==shortcut || v==chip ||
            shortcut.Contains(v) || chip.Contains(v) || overlay.Contains(v));
        public void CancelPointer() { pointer=-1; outside=false; }

        void Page(string id,string title,string art,Action leave)
        {
            cancelGestures();
            screenId=id;
            transition=Time.frameCount;
            ready=null;
            back=leave;
            CancelPointer();
            Show(overlay,true);
            overlay.BringToFront();
            screen.AddToClassList("market-open");
            RestoreActions();
            card.Clear();
            bool offer=id=="escale";
            card.EnableInClassList("market-offer-card",offer);
            SetCompactOffer(offer);
            gift=null;
            giftTimer=null;
            var header = Box(card,"market-head");
            if (!offer) header.Add(new TradeArt(id=="change" ? "gem" : art,34));
            if (id=="boutique" || id=="absence" || id=="change" || id=="triple")
            {
                var count=Box(header,"market-balance");
                int gems=owner.Wallet.gems;
                var balance=Text(count,gems.ToString());
                if (gems>=10000) balance.style.fontSize=12;
            }
            var heading=Text(header,title,"market-title");
            if (offer)
            {
                header.style.height=46; header.style.paddingLeft=10; header.style.paddingRight=0;
                heading.style.color=(Color)new Color32(35,61,84,255);
                heading.style.fontSize=19; heading.style.marginLeft=0;
                heading.style.whiteSpace=WhiteSpace.Normal;
            }
            var close = Command(header,"fermer-commerce","market-close",Back);
            close.Add(new TradeArt("close",offer ? 15 : 22));
            close.tooltip="Fermer";
            if (offer)
            {
                close.style.width=44; close.style.height=44; close.style.minHeight=44;
                close.style.backgroundColor=Color.clear;
                close.style.borderBottomWidth=0;
            }
            var paper=Box(card,"market-paper");
            if (offer)
            {
                paper.style.backgroundColor=(Color)new Color32(255,252,245,255);
                paper.style.paddingTop=0; paper.style.paddingBottom=3;
                paper.style.paddingLeft=3; paper.style.paddingRight=3;
                content=paper;
                return;
            }
            var scroll=new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility=ScrollerVisibility.Hidden,
                verticalScrollerVisibility=ScrollerVisibility.Auto,
                touchScrollBehavior=ScrollView.TouchScrollBehavior.Clamped
            };
            scroll.AddToClassList("market-scroll");
            paper.Add(scroll);
            content=scroll.contentContainer;
        }

        void SetCompactOffer(bool offer)
        {
            card.style.width=offer ? new StyleLength(Length.Percent(76)) : new StyleLength(StyleKeyword.Null);
            card.style.maxWidth=offer ? new StyleLength(292) : new StyleLength(StyleKeyword.Null);
            card.style.backgroundColor=offer ? new StyleColor(new Color32(255,252,245,255)) : new StyleColor(StyleKeyword.Null);
            StyleColor edge=offer ? new StyleColor(new Color32(242,236,220,255)) : new StyleColor(StyleKeyword.Null);
            card.style.borderTopColor=card.style.borderLeftColor=card.style.borderRightColor=edge;
            card.style.borderBottomColor=offer ? new StyleColor(new Color32(178,198,205,255)) : new StyleColor(StyleKeyword.Null);
            card.style.borderBottomWidth=offer ? new StyleFloat(3) : new StyleFloat(StyleKeyword.Null);
            StyleLength radius=offer ? new StyleLength(21) : new StyleLength(StyleKeyword.Null);
            card.style.borderTopLeftRadius=card.style.borderTopRightRadius=card.style.borderBottomLeftRadius=card.style.borderBottomRightRadius=radius;
        }

        void Close()
        {
            transition=Time.frameCount;
            busy=false;
            interaction++;
            preview=0; demoComplete=ready=null;
            screenId=null;
            back=null; gift=null;
            Show(overlay,false);
            screen.RemoveFromClassList("market-open");
            CancelPointer();
            card.Clear();
            RestoreActions();
        }

        public void Back()
        {
            if (busy && preview<=0) return;
            back?.Invoke();
        }

        public void Tick(float seconds,long utc,bool clear,bool disabled,bool reduced)
        {
            if (disposed) return;
            var current=game();
            if (owner!=current)
            {
                Close(); owner=current; savedTicket=0; active=visibleTime=0; oldGems=-1;
            }
            if (disabled || owner==null)
            {
                if (IsOpen) Close();
                Show(shortcut,false); Show(chip,false);
                return;
            }
            store?.Poll();
            if (store!=null && shopRevision!=store.Revision && !busy && pointer<0)
            {
                shopRevision=store.Revision;
                if (screenId=="boutique") Shop(showingPacks);
            }
            var state=owner.Wallet;
            if (state.gems!=oldGems)
            {
                oldGems=state.gems;
                gemCount.text=oldGems<100000 ? oldGems.ToString() : (oldGems/1000).ToString()+" k";
                shortcut.tooltip="Boutique · "+oldGems+" joyaux";
            }
            Show(shortcut,clear && !IsOpen);
            shortcut.EnableInClassList("gift",state.GiftReady);
            if (state.baseCash>0 && savedTicket!=state.ticket && !busy && (!IsOpen || screenId=="absence" || screenId=="triple") && clear)
            {
                savedTicket=state.ticket;
                Return();
            }
            float dt=Mathf.Clamp(seconds,0,.2f);
            if (!busy)
            {
                active+=dt;
                if (active>=1) { active-=1; state.PlayedSecond(utc); if (gift!=null) GiftLabel(); }
            }
            if (clear && !IsOpen && !busy)
            {
                visibleTime+=dt;
                if (visibleTime>=1)
                {
                    visibleTime-=1;
                    long income=owner.StandardMinute;
                    bool coach=owner.CoachAvailable, canShow=VideoReady && BayFree;
                    bool offerVisible=VideoReady && (state.offer==VisitOffer.Flight ? Landed : state.offer==VisitOffer.Coach && coach);
                    // Save offer transitions atomically; ordinary clock ticks are handled by autosave.
                    var probe=state.Copy();
                    probe.MapSecond(income,coach,canShow,offerVisible);
                    if (probe.offer!=state.offer)
                    {
                        Commit((GuestWallet w,ref long cash)=>{w.MapSecond(income,coach,canShow,offerVisible);return true;});
                        state=owner.Wallet;
                    }
                    else state.MapSecond(income,coach,canShow,offerVisible);
                }
            }
            bool flight=state.offer==VisitOffer.Flight;
            bool available=flight ? Landed : state.offer==VisitOffer.Coach && owner.CoachAvailable;
            bool display=available && clear && !IsOpen && !state.quiet && VideoReady;
            Show(chip,display);
            if (display)
            {
                StyleOffer(flight);
                string reward=flight ? "+"+OfferValue(state.offerCash) : "+"+GuestWallet.CoachSize+" pers.";
                // The exact long sum remains in the modal and tooltip; use the game's short display on this fixed-size chip.
                if(flight && reward.Length>12) reward="+"+money(state.offerCash);
                if(chipText.text!=reward)
                {
                    chipText.text=reward;
                    chipText.style.fontSize=reward.Length>10 ? 9 : reward.Length>7 ? 11 : 13;
                }
                int left=state.OfferSecondsRemaining;
                string mode=Desktop ? "Démo" : "Pub";
                string remains=mode+" · "+left/60+":"+(left%60).ToString("00");
                if(chipTime.text!=remains) chipTime.text=remains;
                chipFill.style.width=Length.Percent(100f*Mathf.Clamp01((float)left/GuestWallet.Stay));
                chip.tooltip=(flight ? theme.Name+" · +"+OfferValue(state.offerCash) : theme.Coach+" · +"+GuestWallet.CoachSize+" visiteurs")+" · "+VideoLabel;
            }
            if (preview>0)
            {
                preview-=dt;
                meter.style.width=Length.Percent(100*Mathf.Clamp01(1-preview/5));
                countdown.text=Mathf.Max(1,Mathf.CeilToInt(preview))+" s";
                if (preview<=0)
                {
                    var finish=demoComplete;
                    demoComplete=null;
                    finish?.Invoke();
                }
            }
            if (ready!=null && pointer<0 && VideoReady) { var draw=ready; ready=null; draw(); }
        }

        bool Commit(Reward change)
        {
            if (disposed) return false;
            bool ok = WalletTransaction.Try(game(),owner,change,save);
            if (!ok) toast("Action non enregistrée");
            return ok;
        }
        bool DeliverOrder(string id,string order)
        {
            if (disposed || game()==null || game().Trial || !ReferenceEquals(game(),owner)) return false;
            if (owner.Wallet.orders.Contains(order)) return true;
            if (IsOpen && screenId!="achat") return false;
            bool ok = Commit((GuestWallet w, ref long balance) => w.DeliverVerified(id,order));
            if (ok) { Close(); toast("Joyaux crédités"); }
            return ok;
        }
        void Result(string msg) { Close(); toast(msg); }
        void Prize(long value,bool addition=true)
        {
            var block = Box(content,"market-prize");
            block.Add(new TradeArt("cash",43));
            var amount=Text(block,(addition ? "+" : "")+money(value),"market-number");
            if(amount.text.Length>14) amount.style.fontSize=17;
        }

        Button Wide(string id,string label,string style,Action onTap,string icon=null)
        {
            var btn = Command(content,id,"market-wide",onTap);
            btn.AddToClassList(style);
            if (icon!=null) btn.Add(new TradeArt(icon,22));
            var title=Text(btn,label);
            if (label.Length>30) title.style.fontSize=13;
            title.style.whiteSpace=WhiteSpace.Normal;
            return btn;
        }
    }
}
