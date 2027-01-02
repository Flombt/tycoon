using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Snowlift
{
    public sealed partial class ValleyHud
    {
        Label title, eyebrow, category;
        VisualElement header, hero, rankLine;
        AlpineIcon portrait;

        bool largeText;
        float sheetInset;
        public bool LargeText
        {
            get => largeText;
            set
            {
                if (largeText == value) return;
                CancelInput();
                largeText = value;
                screen.EnableInClassList("large-type", value);
                ResizeSheet();
                dirty = true;
                TextSizeChanged?.Invoke(value);
            }
        }
        public event Action<bool> TextSizeChanged;

        void BeginDrag(VisualElement owner, PointerDownEvent e)
        {
            if (dragPointer >= 0) return;
            pointerCancelled = false;
            dragPointer = e.pointerId;
            dragOrigin = e.position;
            owner.CapturePointer(dragPointer);
            e.StopPropagation();
        }

        void EndDrag()
        {
            int id = dragPointer;
            pointerCancelled = true;
            dragPointer = -1;
            if (id < 0) return;
            if (backdrop.HasPointerCapture(id)) backdrop.ReleasePointer(id);
            if (handle != null && handle.HasPointerCapture(id)) handle.ReleasePointer(id);
        }

        void Open(Page next, HudSymbol symbol, string label, string heading)
        {
            HideWelcomeGuide();
            Close(true);
            if (profileNotice)
            {
                profileNotice=false;
                hideAt=0;
                Visible(notices,false);
            }
            page = next;
            opened = now;
            dirty = true;
            Visible(baseLayer, false);
            Visible(backdrop, true);
            sheet = Box(backdrop, "pass");
            sheet.name = "fiche";
            sheet.pickingMode = PickingMode.Position;
            var surface = sheet;
            sheet.generateVisualContent += ctx => HudPass.Paint(ctx, surface);
            handle = Box(sheet, "handle");
            handle.pickingMode = PickingMode.Position;
            Box(handle, "grip");
            header = Box(handle, "header");
            string tab = next switch
            {
                Page.Settings or Page.Privacy => "Réglages", Page.Office => "Chantiers",
                Page.Welcome => "Accueil", Page.Help or Page.Guide or Page.ReleaseNotes => "Aide",
                Page.Trails => "Domaine", Page.Journal or Page.Statistics => "Bilan", Page.Season => "Saison",
                Page.Depot => "Hangar", Page.Name => "Enseigne", Page.Bonus => "Gains ×2",
                _ => "Station"
            };
            category = Text(header, tab, "section-tab");
            Box(header, "grow");
            var close = Button(header, "fermer", "close", "Fermer la fiche", Back);
            Icon(close.Face, HudSymbol.Close, 21);

            handle.RegisterCallback<PointerDownEvent>(e =>
            {
                if (e.target == handle && e.button == 0 && e.isPrimary) BeginDrag(handle, e);
            });
            handle.RegisterCallback<PointerUpEvent>(e =>
            {
                if (dragPointer != e.pointerId || !handle.HasPointerCapture(dragPointer)) return;
                bool finish = !pointerCancelled && e.position.y - dragOrigin.y >= 28;
                EndDrag();
                if (finish) Back();
            });
            handle.RegisterCallback<PointerCaptureOutEvent>(e => { if (dragPointer == e.pointerId) EndDrag(); });
            scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Hidden,
                touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped,
                mouseWheelScrollSize = 24
            };
            scroll.AddToClassList("pass-scroll");
            sheet.Add(scroll);
            body = Box(scroll, "body");
            SetupScroll();
            hero = Box(body, "hero");
            // Ne pas forcer Flex en ligne. Sur petit écran, les règles USS
            // masquent le bandeau pour laisser la place au nom et au motif de refus.
            if (next == Page.Settings) Visible(hero, false);
            var summary = Box(hero, "summary");
            if (next == Page.Service)
                summary.Add(portrait = new AlpineIcon());
            else
            {
                var badge = Box(summary, "badge");
                Icon(badge, symbol, 38);
            }
            var headingBox = Box(summary, "headcopy");
            title = Text(headingBox, heading, "title");
            Box(headingBox, "dash");
            rankLine = Box(headingBox, "rank-line");
            eyebrow = Text(rankLine, label, "eyebrow");
            ResizeSheet();
            Animate();
        }

        void Close(bool immediate = false)
        {
            if (IsOpen) releasedFrame = Time.frameCount;
            CancelInput();
            if (page == Page.Bonus) ClearBonus();
            if (page == Page.Trails || page == Page.Office) trailToReveal = null;
            page = Page.None;
            Selected = null;
            SelectedGate = 0;
            SelectedAxis = UpgradeAxis.Primary;
            draw = null;
            gauge = null;
            upgrade = null;
            Visible(top, true);
            screen.RemoveFromClassList("typing-name");
            if (sheet == null || immediate || host.ReducedMotion) RemoveSheet();
            else
            {
                closing = true;
                opened = now;
                sheet.SetEnabled(false);
            }
        }

        void RemoveSheet()
        {
            closing = false;
            if (controls.Count > fixedControls)
                controls.RemoveRange(fixedControls, controls.Count - fixedControls);
            sheet?.RemoveFromHierarchy();
            sheet = handle = body = null;
            title = eyebrow = category = null;
            header = hero = rankLine = thumb = null;
            forecastLine = advice = seatGesture = null;
            rows = null;
            revealIndex = -1;
            cells = null;
            stars = null;
            portrait = null;
            priceTab = speedTab = null;
            scroll = null;
            Visible(backdrop, false);
            Visible(baseLayer, true);
        }

        void Animate()
        {
            screen.EnableInClassList("reduced", host.ReducedMotion);
            wallet.EnableInClassList("receipt", !host.ReducedMotion && now - receiptAt < .24);
            if (sheet == null || gesture.Pressed) return;
            float t = Mathf.Clamp01((float)((now - opened) / (closing ? .12 : .22)));
            if (host.ReducedMotion) t = 1;
            float y = closing ? 23 * t * t : 30 * Mathf.Pow(1 - t, 3);
            // Pas de déplacement continu sous le doigt pendant une transaction.
            sheet.style.translate = new Translate(0, y);
            sheet.style.opacity = closing ? 1 - t : .42f + .58f * t;
        }

#if UNITY_EDITOR || SNOWLIFT_REVIEW
        // Éprouver le calcul du panneau sur des écrans à encoche et clavier logiciel
        // sans emprunter la configuration ni les préférences d'un autre appareil.
        Rect? previewSafe;
        float previewKeyboard;
        public void PreviewInsets(Rect? rect, float keyboard = 0)
        {
            previewSafe = rect;
            previewKeyboard = keyboard;
            UpdateMargins();
        }
#endif
        internal void RefreshKeyboard(double time)
        {
            now=time;
            UpdateMargins();
            Animate();
        }

        // Unity Android ne fournit pas de rectangle de clavier. Réserver en haut
        // la place d'un champ, d'une aide et d'une rangée de deux commandes.
        internal static float UnreportedKeyboard(Rect area,float logicalHeight,float physicalHeight)
            => Mathf.Max(0,area.yMax-156*physicalHeight/Mathf.Max(1,logicalHeight));

        void UpdateMargins()
        {
            Rect area = Screen.safeArea;
            float width = root.layout.width, height = root.layout.height;
            if (!(width > 0) || !(height > 0) || Screen.width == 0 || Screen.height == 0) return;
            float keyboard = EditingName && TouchScreenKeyboard.visible ?
                Mathf.Max(TouchScreenKeyboard.area.height, Screen.height * .32f) : 0;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (EditingName && TouchScreenKeyboard.area.height<=0)
                keyboard=UnreportedKeyboard(area,height,Screen.height);
#endif
#if UNITY_EDITOR || SNOWLIFT_REVIEW
            if (previewSafe.HasValue)
            {
                area = previewSafe.Value;
                keyboard = EditingName ? previewKeyboard : 0;
            }
#endif
            if (lastSafe == area && lastWidth == width && lastHeight == height &&
                lastScreenHeight == Screen.height && lastScreenWidth == Screen.width && keyboardHeight == keyboard)
                return;
            lastSafe = area;
            lastWidth = width;
            lastHeight = panelHeight = height;
            lastScreenWidth = Screen.width;
            lastScreenHeight = Screen.height;
            keyboardHeight = keyboard;
            logicalScale = height / Screen.height;
            safeBottom = area.yMin * logicalScale;
            screen.style.left = area.xMin * width / Screen.width;
            screen.style.right = (Screen.width - area.xMax) * width / Screen.width;
            screen.style.top = (Screen.height - area.yMax) * logicalScale;
            screen.style.bottom = safeBottom;
            float usableWidth = area.width * width / Screen.width;
            // Centrer uniquement la fiche dans la zone sûre. La barre du haut,
            // le quai des commandes et le cache du monde gardent leurs ancrages.
            sheetInset = Mathf.Max(0, (usableWidth - 510f) * .5f);
            screen.EnableInClassList("tall", area.height * logicalScale >= 720);
            screen.EnableInClassList("narrow", usableWidth < 357);
            screen.EnableInClassList("tight", usableWidth < 320);
            ResizeSheet();
        }

        void ResizeSheet()
        {
            if (sheet == null) return;
            float keyboard = EditingName ? Mathf.Max(0, keyboardHeight * logicalScale - safeBottom) : 0;
            float safeHeight = lastSafe.height > 0 ? lastSafe.height * logicalScale : panelHeight;
            // Le clavier recouvre aussi la marge basse. Ne pas limiter sa hauteur
            // pour faire tenir la fiche, sinon les boutons passent dessous.
            float free = Mathf.Max(0, safeHeight - keyboard);
            bool typing = EditingName && keyboard > 0;
            bool compact = typing && free < 296;
            float room = typing ? Mathf.Max(0, free - (compact ? 0 : 66)) : Mathf.Max(195, safeHeight - 66);
            if (EditingName)
            {
                Visible(top, !compact);
                screen.EnableInClassList("typing-name", typing);
                sheet.EnableInClassList("compact-name", compact);
                sheet.EnableInClassList("short-name", compact && free < 180);
            }
            sheet.style.left = sheet.style.right = sheetInset;
            sheet.style.bottom = keyboard;
            sheet.EnableInClassList("short-screen", safeHeight < 500);
            sheet.EnableInClassList("short-service", page == Page.Service && safeHeight < 580);
            if (page == Page.Service && rows != null && Selected.HasValue && !gesture.Pressed)
            {
                SetRowDensity(HudRowInfo.Rows(sim, Selected.Value));
                RevealRow(focusedRow);
            }
            sheet.EnableInClassList("typing", typing && room < 350);
            float limit = page == Page.Name ? 450 : safeHeight * (largeText ? .72f : .695f);
            if (page == Page.Journal || page == Page.Statistics || (page == Page.Bonus && safeHeight < 560))
                limit = room;
            if (page == Page.Service)
            {
                serviceRoom = Mathf.Min(room, Mathf.Clamp(limit, 265, 620));
                FitServiceRows();
                return;
            }
            sheet.style.maxHeight = Mathf.Min(room, Mathf.Clamp(limit, 265, 620));
        }

        HudControl ActionButton(string id, string label, Action action, bool secondary = false, VisualElement parent = null)
        {
            var b = Button(parent ?? sheet, id, secondary ? "secondary" : "buy", label, action);
            Text(b.Face, label, "action-copy");
            return b;
        }

        bool renameFromSettings;

        public void ShowName()
        {
            renameFromSettings = page == Page.Settings;
            Open(Page.Name, HudSymbol.Pencil, "NOM DE LA STATION", "Renommer");
            var field = new TextField
            {
                name = "nom-station", value = host.StationName, multiline = false,
                isDelayed = false, autoCorrection = false
            };
            field.AddToClassList("station-input");
            body.Add(field);
            var validation = Text(body, "", "note");
            validation.name = "conseil-nom";
            // Les revenus peuvent évoluer pendant la saisie. Seule la fiche de ce
            // profil peut débiter, y compris si le clavier envoie aussi Entrée.
            var owner=host.Simulation;
            var panel=sheet;
            bool submitted=false;
            var actions=Box(sheet, "name-actions");
            HudControl apply=null;
            void Submit()
            {
                if(submitted || panel!=sheet || !EditingName || !CanActivate(apply) ||
                    owner!=host.Simulation || !HudText.TryName(field.value,out string name,out _) ||
                    (name!=host.StationName && !owner.TryPayForSign()))return;
                submitted=true;
                host.StationName=name;
                field.Blur();
                Back();
            }
            apply=ActionButton("valider", "Valider", Submit, parent: actions);
            ActionButton("annuler", "Annuler", Back, true, actions);
            long previous=-1;
            void Check()
            {
                previous=owner.CoinsCents;
                bool valid=HudText.TryName(field.value,out string name,out string why);
                bool unchanged=name==host.StationName;
                bool funds=unchanged || owner.CanPayForSign;
                apply.Available=valid && funds && !submitted;
                bool signTooExpensive = !owner.Unlimited && !unchanged && previous < owner.SignPriceCents;
                validation.text=!valid ? why : owner.Unlimited ? "Gratuit · 1 à 18 caractères" :
                    !funds && !signTooExpensive ? "Caisse indisponible" :
                    (unchanged ? "Nouveau nom · " : "Coût · ")+HudText.Cents(owner.SignPriceCents)+" pièces";
                validation.EnableInClassList("error", !valid || !funds && !signTooExpensive);
            }
            draw=()=>{ if(previous!=owner.CoinsCents)Check(); };
            field.RegisterValueChangedCallback(_ => Check());
            field.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode != KeyCode.Return && e.keyCode != KeyCode.KeypadEnter) return;
                e.StopPropagation();
                Submit();
            }, TrickleDown.TrickleDown);
            field.schedule.Execute(() => { if (EditingName) { field.Focus(); field.SelectAll(); } });
            Check();
            UpdateMargins();
        }
    }
}
