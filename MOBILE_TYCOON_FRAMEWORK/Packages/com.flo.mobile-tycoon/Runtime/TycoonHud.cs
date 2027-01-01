using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon
{
    public sealed class TycoonHud
    {
        static readonly CultureInfo French = CultureInfo.GetCultureInfo("fr-FR");
        readonly VisualElement root, safe, header, dock, sheet, catalogue, facility, options;
        readonly Label wallet, goal, count, toast, facilityName, activity, queue, storage;
        readonly Toggle reduced;
        readonly Button pause;
        readonly Button[] upgrades = new Button[3];
        readonly Button[] list;
        readonly Offer[] offers = new Offer[3];
        readonly SiteDefinition site;
        readonly TycoonGame game;
        long shownBalance = -1;
        int shownServed = -1;
        float toastUntil, nextFacilityRefresh;
        Rect lastArea;
        int lastWidth, lastHeight;

        public TycoonHud(VisualElement root, VisualTheme theme, SiteDefinition site, TycoonGame game)
        {
            this.root = root;
            this.site = site;
            this.game = game;
            theme.interfaceTree.CloneTree(root);
            root.styleSheets.Add(theme.interfaceStyle);
            safe = Find<VisualElement>("safe-area");
            header = Find<VisualElement>("header");
            dock = Find<VisualElement>("dock");
            sheet = Find<VisualElement>("sheet");
            catalogue = Find<VisualElement>("catalogue");
            facility = Find<VisualElement>("facility");
            options = Find<VisualElement>("options");
            wallet = Find<Label>("wallet");
            goal = Find<Label>("goal");
            count = Find<Label>("count");
            toast = Find<Label>("toast");
            facilityName = Find<Label>("facility-name");
            activity = Find<Label>("activity");
            queue = Find<Label>("queue");
            storage = Find<Label>("storage");
            reduced = Find<Toggle>("reduced");
            pause = Find<Button>("pause");
            Find<Label>("title").text = site.title;
            if (theme.interfaceIcon) Find<VisualElement>("icon").style.backgroundImage = new StyleBackground(theme.interfaceIcon);
            else Show(Find<VisualElement>("icon"), false);

            pause.clicked += game.TogglePause;
            Find<Button>("home").clicked += game.Recenter;
            Find<Button>("settings").clicked += () => { game.CloseSheet(); Open(options, "Réglages"); };
            Find<Button>("facilities").clicked += () => { game.CloseSheet(); Open(catalogue, "Bâtiments"); };
            Find<Button>("close").clicked += game.CloseSheet;
            reduced.RegisterValueChangedCallback(e => game.SetReducedMotion(e.newValue));
            list = new Button[site.facilities.Length];
            for (int i = 0; i < list.Length; i++)
            {
                int index = i;
                list[i] = new Button(() => game.Select(index));
                list[i].AddToClassList("choice");
                catalogue.Add(list[i]);
            }
            for (int i = 0; i < upgrades.Length; i++)
            {
                int kind = i;
                upgrades[i] = Find<Button>("upgrade-" + i);
                upgrades[i].clicked += () => game.Purchase(offers[kind]);
            }
            CloseSheet();
            Show(toast, false);
        }

        T Find<T>(string name) where T : VisualElement =>
            root.Q<T>(name) ?? throw new InvalidOperationException("Interface · élément manquant " + name);

        public static string Money(long cents) => (cents / 100m).ToString("N2", French);
        static void Show(VisualElement item, bool value) => item.style.display = value ? DisplayStyle.Flex : DisplayStyle.None;
        static bool Visible(VisualElement e) => e.resolvedStyle.display != DisplayStyle.None;

        public void SafeArea()
        {
            var area = Screen.safeArea;
            if (lastArea == area && lastWidth == Screen.width && lastHeight == Screen.height) return;
            lastArea = area;
            lastWidth = Screen.width;
            lastHeight = Screen.height;
            safe.style.left = Length.Percent(100 * area.xMin / Screen.width);
            safe.style.right = Length.Percent(100 * (Screen.width - area.xMax) / Screen.width);
            safe.style.top = Length.Percent(100 * (Screen.height - area.yMax) / Screen.height);
            safe.style.bottom = Length.Percent(100 * area.yMin / Screen.height);
        }

        public bool BlocksWorld(Vector2 point)
        {
            var p = RuntimePanelUtils.ScreenToPanel(root.panel, new Vector2(point.x, Screen.height - point.y));
            return Contains(header, p) || Contains(dock, p) || Contains(sheet, p);
        }

        static bool Contains(VisualElement e, Vector2 p) => Visible(e) && e.worldBound.Contains(p);

        public void ShowFacility() { nextFacilityRefresh = 0; Open(facility, "Activité"); }

        void Open(VisualElement content, string label)
        {
            Find<Label>("sheet-title").text = label;
            Show(catalogue, content == catalogue);
            Show(facility, content == facility);
            Show(options, content == options);
            Show(sheet, true);
            Find<ScrollView>("sheet-scroll").scrollOffset = Vector2.zero;
        }

        public void CloseSheet() => Show(sheet, false);
        public void Storage(string status) => storage.text = status;

        public void Notify(string message)
        {
            toast.text = message;
            Show(toast, true);
            toastUntil = Time.unscaledTime + 3.8f;
        }

        public void Fatal(string message)
        {
            toast.text = message;
            Show(toast, true);
            Show(dock, false);
        }

        public void Refresh(TycoonSession session, int selected, bool paused)
        {
            if (session.Balance != shownBalance) wallet.text = Money(shownBalance = session.Balance);
            if (session.Served != shownServed)
            {
                shownServed = session.Served;
                count.text = $"{shownServed} visites";
                string next = site.milestones.Length == 0 ? "" : "Objectifs atteints";
                foreach (var m in site.milestones)
                    if (shownServed < m.served)
                    {
                        next = $"{m.label} · {shownServed}/{m.served}";
                        break;
                    }
                goal.text = next;
                Show(goal, next.Length > 0);
            }
            string pauseLabel = paused ? "Reprendre" : "Pause";
            if (pause.text != pauseLabel) pause.text = pauseLabel;
            reduced.SetValueWithoutNotify(session.ReducedMotion);
            if (Visible(toast) && Time.unscaledTime >= toastUntil) Show(toast, false);
            if (!Visible(sheet) || Time.unscaledTime < nextFacilityRefresh) return;
            nextFacilityRefresh = Time.unscaledTime + .12f;

            if (Visible(catalogue))
                for (int i = 0; i < list.Length; i++)
                {
                    int level = session.Level(i, UpgradeKind.Capacity);
                    list[i].text = site.facilities[i].label + (level == 0 ? "   ·   À ouvrir" : $"   ·   Niveau {level}");
                }
            if (selected < 0 || !Visible(facility)) return;
            var spec = site.facilities[selected];
            int current = session.Level(selected, UpgradeKind.Capacity);
            facilityName.text = spec.label;
            activity.text = spec.activity;
            queue.text = session.Building(selected) ? "Travaux en cours" : current == 0 ?
                (session.Served < spec.unlockAfterServed ? $"Ouverture à {spec.unlockAfterServed} visites" : "Prêt à construire") :
                $"File {session.Waiting(selected)}/{session.Capacity(selected)}   ·   Tarif {Money(session.Fare(selected))}";
            for (int i = 0; i < upgrades.Length; i++)
            {
                var offer = session.Quote(selected, (UpgradeKind)i);
                offers[i] = offer;
                var button = upgrades[i];
                Show(button, i == 0 || current > 0);
                button.SetEnabled(offer.Available);
                string action = i == 0 ? (current == 0 ? "Construire" : "Capacité") : i == 1 ? "Vitesse" : "Tarif";
                bool poor = offer.Reason == "Solde insuffisant";
                button.text = offer.Available || poor ? $"{action}  ·  {Money(offer.Cost)}" : $"{action}  ·  {offer.Reason}";
            }
        }
    }
}
