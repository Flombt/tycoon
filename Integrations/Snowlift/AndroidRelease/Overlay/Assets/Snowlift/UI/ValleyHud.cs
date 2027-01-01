using Input=Snowlift.StationInput;
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Accessibility;
#endif

namespace Snowlift
{
    /// Une seule interface. Update traite le geste en temps réel avant les pas de simulation.
    /// Refresh consomme les réponses et rafraîchit les éléments déjà présents après le dernier pas.
    public sealed partial class ValleyHud : IDisposable
    {
        enum Page { None, Service, Name, Settings, Reset, Trails, Journal, Statistics, Season, Bonus, Office, Depot, Help, Privacy, Exit, Welcome, Guide, ReleaseNotes }

        readonly IValleyHost host;
        readonly VisualElement root, screen, panelRoot, top, dock, baseLayer, backdrop, notices;
        readonly Label amount, message, followState;
        readonly HudControl wallet, followBack;
        readonly HudIcon infinity, coat;
        readonly VisualElement hint, hintHand, follow;
        readonly Label hintLabel;
        bool hintPlaced;
        readonly List<HudControl> controls = new List<HudControl>(32);
        readonly int fixedControls;
        readonly HudActivationKeys activationKeys = new HudActivationKeys();
        int interruptedFrame = -1;
        StationSimulation sim;
        HudMinute minute;
        HudGesture gesture;
        HudControl upgrade;
        HudGauge gauge;
        VisualElement sheet, handle, body;
        ScrollView scroll;
        Action draw;
        Page page;
        double now, opened, hideAt, nextDraw, receiptAt = -10;
        float panelHeight = 640, safeBottom, logicalScale = 1;
        long lastCoins = -1;
        bool trial, dirty = true, closing;
        int dragPointer = -1, lastCoat = -1;
        Vector2 dragOrigin;
        Rect lastSafe;
        float lastWidth, lastHeight, keyboardHeight;
        int lastScreenHeight, lastScreenWidth;
        bool pointerCancelled;
        int season;
        bool wasComplete;
        int releasedFrame = -1;

        public bool IsOpen => page != Page.None;
        internal bool MapClear => !IsOpen && !closing && !InaugurationVisible && host.FollowId <= 0;
        internal Tycoon.Commerce.TradePanel Market { get; private set; }
        internal void SetupCommerce(StationEntrance station)
        {
            Market = new Tycoon.Commerce.TradePanel(screen,top,wallet,()=>station.Simulation,station.SavePurchase,
                HudText.Cents,ShowMessage,CancelInput,new Tycoon.Commerce.ThemeEvent("Vol alpin",
                    "La station reçoit une prime pour ce vol.","flight"));
            Market.OnCoach=station.FocusCharterStop;
        }
        public bool OfficeOpen => page == Page.Office;
        internal Rect MarkerBounds => screen.worldBound;

        // Le pilote peut aussi invalider une translation ou un pincement déjà commencé
        // avant qu'un raccourci clavier n'ouvre la fiche.
        public bool CapturesWorldInput
        {
            get
            {
                if (Market?.Blocking == true || IsOpen || closing || dragPointer >= 0 || gesture.Pressed ||
                    releasedFrame == Time.frameCount) return true;
                for (int i = 0; i < controls.Count; i++)
                    if (controls[i].HasInput) return true;
                return false;
            }
        }
        public bool EditingName => page == Page.Name;
        public Facility? Selected { get; private set; }

        VisualElement apron;
        // Pendant le gros plan, la limite suit le bas du monde réellement
        // visible. Les marges de la fiche ont un fond opaque jusqu'au bord.
        public float LowerMargin()
        {
            bool open=IsOpen && sheet!=null && Selected.HasValue && root.style.visibility.value!=Visibility.Hidden;
            if(!open)
            {
                if(apron!=null)apron.style.display=DisplayStyle.None;
                return 0;
            }
            float height=root.worldBound.height;
            if(!(height>0))return 0;
            // Le premier calcul de caméra précède parfois la première mise en page.
            // Pick actualise le panneau sans produire d'événement de pointeur.
            // Une fiche encore sans dimensions ne couvre aucune partie du monde.
            if(!(sheet.layout.height>0)) root.panel?.Pick(root.worldBound.center);
            float cover=sheet.layout.height>0 ? root.worldBound.yMax-sheet.worldBound.yMin-7 : 0;
            if(!float.IsFinite(cover))cover=0;
            cover=Mathf.Clamp(cover,0,height*.84f);
            if(apron==null)
            {
                apron=new VisualElement{name="fond-de-fiche",pickingMode=PickingMode.Ignore};
                apron.style.position=Position.Absolute;
                apron.style.left=apron.style.right=apron.style.bottom=0;
                apron.style.backgroundColor=(Color)new Color32(22,67,180,255);
                apron.generateVisualContent+=ctx=>HudPass.Paint(ctx,apron);
                root.Insert(0,apron);
            }
            apron.style.display=DisplayStyle.Flex;
            apron.style.height=cover;
            return cover/height;
        }

        public float HeightFraction
        {
            get
            {
                if (!IsOpen || sheet == null) return 0;
                float height = sheet.layout.height;
                return Mathf.Clamp01(((height > 0 ? height : 340) + safeBottom) / panelHeight);
            }
        }

        // L’ancien script de revue peut toujours comparer les deux dispositions.
        public bool TrailSignStyle
        {
            get => Layout == HudLayout.Panneaux;
            set => Layout = value ? HudLayout.Panneaux : HudLayout.Forfait;
        }

        public ValleyHud(UIDocument doc, IValleyHost host)
        {
            this.host = host ?? throw new ArgumentNullException(nameof(host));
            MobilePresentation.Load();
            root = doc.rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            panelRoot = root.panel?.visualTree ?? root;
            var sheetStyle = Resources.Load<StyleSheet>("ValleyHud");
            if (sheetStyle == null) throw new InvalidOperationException("Feuille ValleyHud.uss introuvable.");
            screen = Box(root, "valley");
            screen.styleSheets.Add(sheetStyle);
            screen.name = "valley-hud";
            baseLayer = Box(screen, "base-layer");
            dock = Box(baseLayer, "dock");
            Box(dock, "grow");
            BuildNavigation();
            var settings = Button(dock, "reglages", "square", "Réglages", ShowSettings);
            Icon(settings.Face, HudSymbol.Settings, 24);
            MobileWelcomeIndicator(settings);


            var first = Button(baseLayer, "premier-forfait", "guichet-guide", "Ouvrir les guichets de forfaits", () =>
            {
                ShowService(Facility.Tickets, 1);
                if (Selected == Facility.Tickets) host.FocusFacility(Facility.Tickets);
            });
            hint = first;
            hintLabel = Text(first.Face, "Forfaits", "hint-label");
            hintHand = Icon(first.Face, HudSymbol.Hand, 21, true);
            hintHand.style.rotate = new Rotate(new Angle(90, AngleUnit.Degree));
            Visible(hint, false);

            follow = Box(baseLayer, "follow");
            coat = Icon(follow, HudSymbol.Coat, 31, true);
            followState = Text(follow, "", "follow-state");
            followBack = Button(follow, "retour", "back", "Quitter le suivi", host.StopFollowing);
            Icon(followBack.Face, HudSymbol.Back, 19);
            Text(followBack.Face, "Retour", "small-strong");

            backdrop = Box(screen, "backdrop");
            backdrop.pickingMode = PickingMode.Position;
            backdrop.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.target != backdrop || !e.isPrimary || e.button != 0) return;
                BeginDrag(backdrop, e);
            });
            backdrop.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId != dragPointer || !backdrop.HasPointerCapture(dragPointer)) return;
                if (((Vector2)e.position - dragOrigin).sqrMagnitude > 64) pointerCancelled = true;
            });
            backdrop.RegisterCallback<PointerUpEvent>(e =>
            {
                if (e.pointerId != dragPointer || !backdrop.HasPointerCapture(dragPointer)) return;
                bool tap = !pointerCancelled && ((Vector2)e.position - dragOrigin).sqrMagnitude <= 64;
                EndDrag();
                if (tap && IsOpen) Back();
            });
            backdrop.RegisterCallback<PointerCancelEvent>(_ => EndDrag());
            Visible(backdrop, false);

            top = Box(screen, "top");
            BuildBonusIndicator();
            Box(top, "grow");
            wallet = Button(top, "piece", "wallet", MobilePresentation.PublicEdition ? "Carnet et recettes" : "Changer de profil",
                () => { if (MobilePresentation.PublicEdition) ShowJournal(); else SwitchProfile(); });
            Icon(wallet.Face, HudSymbol.Coin, 27);
            infinity = Icon(wallet.Face, HudSymbol.Infinity, 26);
            amount = Text(wallet.Face, "", "balance");

            notices = Box(screen, "notices");
            message = Text(notices, "", "notice");
            Visible(notices, false);
            panelRoot.RegisterCallback<PointerDownEvent>(InterruptSecondTouch, TrickleDown.TrickleDown);
            panelRoot.RegisterCallback<KeyDownEvent>(OnPanelKeyDown, TrickleDown.TrickleDown);
            panelRoot.RegisterCallback<KeyUpEvent>(OnPanelKeyUp, TrickleDown.TrickleDown);
            screen.RegisterCallback<PointerUpEvent>(OnHudRelease, TrickleDown.TrickleDown);
            ApplyLayout();
            fixedControls = controls.Count;
            now = Time.unscaledTimeAsDouble;
            Bind();
            UpdateMargins();
            Refresh();
        }

        static VisualElement Box(VisualElement parent, string css)
        {
            var v = new VisualElement { pickingMode = PickingMode.Ignore };
            v.AddToClassList(css);
            parent.Add(v);
            return v;
        }

        static HudIcon Icon(VisualElement parent, HudSymbol symbol, float size, bool light = false)
        {
            var icon = new HudIcon(symbol, size, light);
            parent.Add(icon);
            return icon;
        }

        static Label Text(VisualElement parent, string value, string css)
        {
            var label = new Label(value) { pickingMode = PickingMode.Ignore, enableRichText = false };
            label.AddToClassList("copy");
            label.AddToClassList(css);
            parent.Add(label);
            return label;
        }

        HudControl Button(VisualElement parent, string id, string appearance, string title,
            Action action, Func<bool> begin = null, Action<bool> end = null)
        {
            var button = new HudControl(id, appearance, action, begin, end) { tooltip = title };
            button.RegisterCallback<PointerUpEvent>(ReleaseButton,TrickleDown.TrickleDown);
            button.RegisterCallback<PointerMoveEvent>(TrackScroll,TrickleDown.TrickleDown);
            controls.Add(button);
            parent.Add(button);
            return button;
        }

        static void Visible(VisualElement v, bool visible)
        {
            var mode = visible ? DisplayStyle.Flex : DisplayStyle.None;
            if (v.style.display.keyword != StyleKeyword.Undefined || v.style.display.value != mode)
                v.style.display = mode;
        }

        void Bind()
        {
            if (sim != null)
            {
                sim.Happened -= OnEvent;
                gesture.Dispose();
            }
            sim = host.Simulation;
            minute = new HudMinute(sim,true);
            gesture = new HudGesture(sim);
            sim.Happened += OnEvent;
            season = sim.Season;
            wasComplete = sim.Complete;
            trailToReveal = null;
            lastCoins = -1;
            lastBonusSecond = -1;
            receiptAt = -10;
            dirty = true;
        }

        public void Update(double realSeconds)
        {
            now = realSeconds;
            if (sim != host.Simulation)
            {
                Close(true);
                Bind();
            }
            UpdateMargins();
            if (activationKeys.Any && Application.isFocused)
            {
                ObserveKey(KeyCode.Space);
                ObserveKey(KeyCode.Return);
                ObserveKey(KeyCode.KeypadEnter);
            }
            // L'Update peut précéder le PointerDown ou le changement de focus.
            // Le contact qui vient d'annuler Espace ne doit pas racheter à sa levée.
            bool contact = Input.touchCount > 0 || Input.GetMouseButtonDown(0);
            if (Input.touchCount > 1 || (contact && HasKeyboardInput()))
            {
                if (CapturesWorldInput) InterruptContact();
            }
            else if (Input.GetKeyDown(KeyCode.Tab) && gesture.Pressed) CancelInput();
            else
            {
                if (gesture.Pressed && Input.mouseScrollDelta.y != 0) CancelInput();
                upgrade?.BeforeStep();
                gesture.Update(now);
            }
            if (hideAt > 0 && now >= hideAt)
            {
                Visible(notices, false);
                hideAt = 0;
            }
            if (closing && now - opened >= .12) RemoveSheet();
            Animate();
        }

        int workingMask;
        void ObserveGroomers()
        {
            int active = 0;
            for (int i = 0; i < 4; i++)
            {
                int bit = 1 << i;
                if (!sim.Snow(i).Working) continue;
                active |= bit;
                if ((workingMask & bit) == 0 && !IsOpen && host.FollowId <= 0 && hideAt <= now)
                    ShowMessage("Dameuse en route · " + DomainLayout.TrailNames[i]);
            }
            workingMask = active;
        }

        public void Refresh()
        {
            if (sim == host.Simulation) ObserveGroomers();
            if (sim != host.Simulation) { Close(true); Bind(); }
            minute.Sync();
            if (!wasComplete && sim.Complete)
            {
                wasComplete = true;
                ShowMessage("Domaine complet  ·  Plaque au chalet");
            }
            if (season != sim.Season)
            {
                season = sim.Season;
                Close(true);
                if (!InaugurationVisible) ShowMessage("Saison " + season + "  ·  La haute vallée est ouverte");
            }
            if (lastCoins != sim.CoinsCents || trial != sim.Unlimited)
            {
                trial = sim.Unlimited;
                lastCoins = sim.CoinsCents;
                amount.text = MaximumMode ? "Max" : trial ? "Essai" : HudText.WalletCents(lastCoins);
                amount.EnableInClassList("long-balance", amount.text.Length >= 8);
                amount.EnableInClassList("large-fortune", amount.text.Length >= 13);
                screen.EnableInClassList("wide-amount", amount.text.Length >= 10);
                Visible(infinity, trial);
                amount.EnableInClassList("trial", trial);
                wallet.tooltip = MobilePresentation.PublicEdition ? HudText.Cents(lastCoins) + " pièces, Carnet et recettes" :
                    trial ? "Argent illimité, passer au solde normal" :
                    HudText.Cents(lastCoins) + " pièces, passer à l'argent illimité";
                dirty = true;
            }
            RefreshBonusIndicator();
            if (!IsOpen && !closing) RefreshDock();
            if (IsOpen)
            {
                gesture.Presented(now);
                if (dirty || now >= nextDraw)
                {
                    dirty = false;
                    nextDraw = now + .125;
                    draw?.Invoke();
                }
                FinishReveal();
                AnimateService();
            }
            ReadableControls();
        }

        // Le repère se place à gauche du ticket. Son extrémité reste hors de la
        // silhouette du caissier et du cadran, y compris derrière une encoche.
        public void PlaceFirstTicket(Vector2 panelPoint)
        {
            var p = baseLayer.WorldToLocal(panelPoint);
            float left = p.x - 9;
            bool full = left >= 92;
            // 53 unités pour « Forfaits », plus bordures, marge et arrondis.
            bool shortLabel = !full && left >= 70;
            float width = full ? 88 : shortLabel ? 66 : 44;
            hintPlaced = left >= 47 && p.y >= 88 && p.y <= baseLayer.layout.height - 84;
            if (!hintPlaced) return;
            Visible(hintLabel, full || shortLabel);
            Visible(hintHand, !shortLabel);
            hint.style.width = width;
            hint.style.translate = new Translate(Mathf.Round(left-width), Mathf.Round(p.y-22), 0);
        }

        void RefreshDock()
        {
            var visitor = host.FollowId > 0 ? sim.FindVisitor(host.FollowId) : null;
            bool following = visitor != null && visitor.Trackable;
            Visible(dock, !following);
            if (bonusButton != null)
                Visible(bonusButton, !following && !InaugurationVisible && sim.PresentBonusOffer());
            Visible(follow, following);
            bool showHint = BeforeFirstUpgrade && hintPlaced && !host.HintSeen &&
                !following && !host.CameraMoved && now >= hideAt;
            Visible(hint, showHint);
            if (!following) return;
            followState.text = HudText.Journey(visitor);
            followState.tooltip=visitor.Regular ? "Fidèle · "+visitor.visits+" visites" : followState.text;
            if (lastCoat == visitor.Coat) return;
            lastCoat = visitor.Coat;
            coat.SetAccent(HudIcon.RGB(lastCoat switch
            {
                0 => 0xfbc342, 1 => 0x4385d2, 2 => 0xd05878, 3 => 0x2ca5a4,
                4 => 0xe97851, 5 => 0x82af48, _ => 0xb7cdd0
            }));
        }

        void SwitchProfile()
        {
            if (MobilePresentation.PublicEdition) return;
            var old = sim;
            Close(true);
            CancelInput();
            host.StopFollowing();
            host.SwitchProfile();
            if (old == host.Simulation) return;
            Bind();
            ShowMessage(sim.Unlimited ? "Essai  ·  Argent illimité" : "Partie normale");
            profileNotice = true;
            Refresh();
        }

        bool profileNotice;
        public void ShowMessage(string text)
        {
            profileNotice = false;
            message.text = text;
            hideAt = now + (text.Length > 50 ? 6 : 3.5);
            Visible(notices, true);
            Announce(text);
        }

        public void ShowAbsenceCents(long amountEarned)
        {
            if (amountEarned > 0) ShowMessage("Pendant ton absence  ·  +" + HudText.Cents(amountEarned) +
                (amountEarned < 200 ? " pièce" : " pièces"));
        }

        public void ShowAbsence(long amountEarned)
        {
            if (amountEarned > 0) ShowMessage("Pendant ton absence  ·  +" + HudText.Coins(amountEarned) +
                (amountEarned == 1 ? " pièce" : " pièces"));
        }

        static void Announce(string text)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (AssistiveSupport.isScreenReaderEnabled)
                AssistiveSupport.notificationDispatcher.SendAnnouncement(text);
#endif
        }

        public bool BlocksWorld(Vector2 screenPosition)
        {
            if (CapturesWorldInput) return true;
            if (root.panel == null) return false;
            screenPosition.y = Screen.height - screenPosition.y;
            var picked = root.panel.Pick(RuntimePanelUtils.ScreenToPanel(root.panel, screenPosition));
            return picked != null && screen.Contains(picked);
        }

        void OnHudRelease(PointerUpEvent e)
        {
            // Les événements de relâchement peuvent précéder le traitement de la souris
            // par la carte, notamment sans animation de fermeture.
            if (e.button != 0) return;
            releasedFrame = Time.frameCount;
            if (e.pointerId == swipeId && (sheet == null || e.target is not VisualElement target ||
                target != sheet && !sheet.Contains(target))) EndScroll();
        }

        bool HasKeyboardInput()
        {
            for (int i = 0; i < controls.Count; i++)
                if (controls[i].HasKey) return true;
            return false;
        }

        void ObserveKey(KeyCode key) => activationKeys.Observe(key, Input.GetKey(key), Input.GetKeyUp(key));

        int escapeFrame=-1,tabFrame=-1;
        public void Escape()
        {
            if(escapeFrame==Time.frameCount)return;
            escapeFrame=Time.frameCount;
            if (MobilePresentation.Available && Market?.IsOpen != true && !IsOpen && !closing && host.FollowId <= 0)
            {
                ShowExitConfirmation();
                return;
            }
            Back();
        }

        // Le panneau peut livrer un dernier appui après l'annulation du geste
        // et avant la reprise de la boucle de la station. Préserver le clavier du nom.
        bool InputSuspended => host is StationEntrance station && station.Suspended;
        // Android peut retirer le focus du jeu pendant la saisie.
        // Garder les seules actions du nom tant que l'application est au premier plan.
        bool CanActivate(HudControl c) => (Market?.IsOpen != true && !InputSuspended) ||
            (EditingName && keyboardHeight > 0 && host is StationEntrance s && !s.Background &&
                (c.name == "valider" || c.name == "annuler"));
        internal bool ActivateControl(HudControl c) => CanActivate(c) && c.Activate();

        void OnPanelKeyDown(KeyDownEvent e)
        {
            if (e.target is HudControl target && !CanActivate(target))
            {
                e.StopImmediatePropagation();
                return;
            }
            // Les frappes très brèves arrivent parfois entièrement entre deux Update.
            if(e.keyCode==KeyCode.Escape && (MobilePresentation.Available || Market?.IsOpen==true || IsOpen || host.FollowId>0))
            {
                panelRoot.panel?.focusController.IgnoreEvent(e);
                e.StopPropagation();
                Escape();
                return;
            }
            if (e.keyCode == KeyCode.Tab)
            {
                screen.AddToClassList("keyboard");
                if (HasKeyboardInput() || gesture.Pressed) CancelInput();
                if(page==Page.Settings)
                {
                    panelRoot.panel?.focusController.IgnoreEvent(e);
                    e.StopPropagation();
                    tabFrame=Time.frameCount;
                    MoveSettings(e.target as HudControl,e.shiftKey?-1:1);
                }
                return;
            }
            if (!HudActivationKeys.Accepts(e.keyCode)) return;
            bool first = activationKeys.Press(e.keyCode, Input.GetKeyDown(e.keyCode));
            // La saisie dans le champ du nom suit son traitement habituel.
            if (!(e.target is HudControl)) return;
            if (!first || dragPointer >= 0 || gesture.Pressed || Input.touchCount != 0 ||
                Input.GetMouseButton(0) || interruptedFrame == Time.frameCount)
            {
                e.StopImmediatePropagation();
                return;
            }
            screen.AddToClassList("keyboard");
        }

        void OnPanelKeyUp(KeyUpEvent e) => activationKeys.Release(e.keyCode);

        void InterruptContact()
        {
            interruptedFrame = releasedFrame = Time.frameCount;
            CancelInput();
        }

        void InterruptSecondTouch(PointerDownEvent e)
        {
            if (e.target is HudControl target && !CanActivate(target))
            {
                e.StopImmediatePropagation();
                return;
            }
            screen.RemoveFromClassList("keyboard");
            if (e.pointerId == swipeId && e.button == 0) EndScroll();
            if (e.isPrimary && Input.touchCount < 2 && !HasKeyboardInput() &&
                !gesture.Pressed && interruptedFrame != Time.frameCount) return;
            if (CapturesWorldInput) InterruptContact();
            e.StopImmediatePropagation();
        }

        public void CancelInput()
        {
            for (int i = 0; i < controls.Count; i++) controls[i].Cancel();
            gesture?.Cancel();
            EndScroll();
            EndDrag();
        }

        public void Back()
        {
            if (Market?.IsOpen==true) { Market.Back(); return; }
            if (page == Page.Season || page == Page.Statistics) { ShowJournal(); return; }
            if (page == Page.Reset) { ShowSettings(); return; }
            if (MobileBack()) return;
            if (page == Page.Privacy) { ShowSettings(); return; }
            if (EditingName && renameFromSettings) { ShowSettings(); return; }
            if (IsOpen) { Close(); return; }
            if (closing) return;
            if (host.FollowId > 0) { host.StopFollowing(); return; }
        }

        public void Dispose()
        {
            Market?.Dispose();
            CancelInput();
            ClearBonus();
            panelRoot.UnregisterCallback<PointerDownEvent>(InterruptSecondTouch, TrickleDown.TrickleDown);
            panelRoot.UnregisterCallback<KeyDownEvent>(OnPanelKeyDown, TrickleDown.TrickleDown);
            panelRoot.UnregisterCallback<KeyUpEvent>(OnPanelKeyUp, TrickleDown.TrickleDown);
            screen.UnregisterCallback<PointerUpEvent>(OnHudRelease, TrickleDown.TrickleDown);
            gesture?.Dispose();
            if (sim != null) sim.Happened -= OnEvent;
            ReleaseReader();
            apron?.RemoveFromHierarchy();
            screen.RemoveFromHierarchy();
        }
    }
}
