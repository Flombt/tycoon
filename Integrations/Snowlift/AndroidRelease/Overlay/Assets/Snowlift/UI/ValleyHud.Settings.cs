using System;
using System.Globalization;
using MobileTycoon.Core;
using UnityEngine.UIElements;

namespace Snowlift
{
    /// Couper un canal conserve son niveau. Régler le niveau ne remet jamais le son.
    public sealed class HudAudioChannel
    {
        readonly IValleyHost host;
        readonly bool music;

        public HudAudioChannel(IValleyHost host, bool music)
        {
            this.host = host ?? throw new ArgumentNullException(nameof(host));
            this.music = music;
        }

        public bool Enabled => music ? host.MusicEnabled : host.SoundEnabled;
        public int Percent
        {
            get
            {
                float value = music ? host.MusicVolume : host.SoundVolume;
                if (!float.IsFinite(value)) return 0;
                return (int)Math.Round(Math.Min(1f, Math.Max(0f, value)) * 100f,
                    MidpointRounding.AwayFromZero);
            }
        }

        public void Toggle()
        {
            if (music) host.MusicEnabled = !Enabled;
            else host.SoundEnabled = !Enabled;
        }

        public void Adjust(int direction)
        {
            int before = Percent;
            int after = Math.Min(100, Math.Max(0, before + 10 * Math.Sign(direction)));
            if (after == before) return;
            if (music) host.MusicVolume = after / 100f;
            else host.SoundVolume = after / 100f;
        }
    }

    public sealed partial class ValleyHud
    {
        public void ShowSettings()
        {
            Open(Page.Settings, HudSymbol.Settings, "", "Réglages");
            sheet.RegisterCallback<NavigationMoveEvent>(NavigateSettings, TrickleDown.TrickleDown);
            var rename = Button(body, "renommer", "option", "Renommer " + host.StationName, ShowName);
            Icon(rename.Face, HudSymbol.Peaks, 24);
            var pair = Box(rename.Face, "rename-pair");
            Text(pair, "Renommer la station", "rename-caption");
            string original = host.StationName ?? "";
            var name = Text(pair, original, "rename-name");
            name.RegisterCallback<GeometryChangedEvent>(e =>
            {
                float width = e.newRect.width;
                if (!(width > 0)) return;
                // Un nom sans espace peut dépasser la ligne en gros caractères.
                // La césure touche uniquement cet aperçu, jamais le nom enregistré.
                string[] words = original.Split(' ');
                for (int i = 0; i < words.Length; i++)
                {
                    if (words[i].Length < 2) continue;
                    float size = name.MeasureTextSize(words[i], 0, VisualElement.MeasureMode.Undefined,
                        0, VisualElement.MeasureMode.Undefined).x;
                    if (size <= width - 2) continue;
                    var starts = StringInfo.ParseCombiningCharacters(words[i]);
                    if (starts.Length > 1)
                        words[i] = words[i].Insert(starts[starts.Length / 2], "\n");
                }
                string wrapped = string.Join(" ", words);
                if (wrapped != name.text) name.text = wrapped;
            });
            Icon(rename.Face, HudSymbol.Pencil, 23);

            if (!MobilePresentation.PublicEdition)
            {
                Option(body, "illimite", HudSymbol.Coin, "Argent illimité", () => sim.Unlimited, SwitchProfile);
                if (host is StationEntrance owner)
                    Option(body, "maximum", HudSymbol.Sparkles, "Tout au maximum", () => owner.MaximumMode,
                        () => ToggleMaximum(owner));
                const string charterLabel = "Appeler un bus de 200 visiteurs";
                var charter = Button(body, "bus-200", "secondary", charterLabel, () =>
                {
                    var station = host.Simulation;
                    if (!station.TryCallCharter())
                    {
                        ShowMessage("Un bus de 200 visiteurs est déjà prévu ou en service");
                        return;
                    }
                    Close(true);
                    if (host is StationEntrance entrance) entrance.FocusCharterStop();
                    ShowMessage(station.Bus.IsCharter ? "Bus en route · 200 visiteurs" : "Prochain bus réservé · 200 visiteurs");
                    Refresh();
                });
                Icon(charter.Face, HudSymbol.Shuttle, 23);
                Text(charter.Face, charterLabel, "option-label");
            }
            if (MobilePresentation.Available) ShowMobileOptions();
            else Option(body, "son", HudSymbol.Audio, "Son", () => host.SoundEnabled,
                () => host.MusicEnabled = host.SoundEnabled = !host.SoundEnabled);
            if (TycoonNotifications.Supported && !MaximumMode)
                Option(body, "rappels", HudSymbol.Timer, "Rappels à 18 h 30", () => TycoonNotifications.Enabled,
                    () => TycoonNotifications.SetEnabled(!TycoonNotifications.Enabled), updateWhileOpen: true);
            if (!MaximumMode && host.Stage >= 17)
            {
                if(host is StationEntrance station && station.StorageProblem)
                {
                    var issue=Text(body,station.SaveStatus,"note");
                    issue.AddToClassList("error");
                    issue.name="erreur-sauvegarde";
                    draw+=()=>Visible(issue,station.StorageProblem);
                }
                var save = Button(body, "sauver", "secondary", "Sauvegarder la partie", host.Save);
                Icon(save.Face, HudSymbol.Book, 23);
                Text(save.Face, "Sauvegarder la partie", "option-label");
            }
            if (!MaximumMode && Market!=null)
                Option(body,"offres-carte",HudSymbol.Sparkles,"Offres sur la carte",()=>!sim.Wallet.quiet,Market.ToggleOffers);
            if (!MaximumMode && host is StationEntrance stationHost)
            {
                if (host.Stage >= 17) Box(body, "reset-divider");
                var reset = Button(body, "reinitialiser", "secondary", "Réinitialiser la progression", () => ConfirmReset(stationHost));
                Icon(reset.Face, HudSymbol.Back, 21);
                Text(reset.Face, "Réinitialiser la progression", "option-label").AddToClassList("error");
            }
            if (MobilePresentation.Available)
            {
                MobileLink("aide", "Aide et assistance", HudSymbol.Book, ShowMobileHelp);
                MobileLink("confidentialite", "Confidentialité", HudSymbol.Lock, ShowMobilePrivacy);
                Text(body, "Version " + UnityEngine.Application.version, "note");
            }
            if (screen.ClassListContains("keyboard"))
                rename.schedule.Execute(() => { if (page == Page.Settings) rename.Focus(); });
        }

        void ToggleMaximum(StationEntrance station)
        {
            Close(true);
            CancelInput();
            host.StopFollowing();
            if (!station.ToggleMaximum()) return;
            Bind();
            if (MaximumMode)
            {
                recent[Profile] = default;
                lastSale[Profile] = null;
            }
            ShowMessage(MaximumMode ? "Tout au maximum · Essai temporaire" :
                sim.Unlimited ? "Retour à l’essai" : "Retour à la partie normale");
            Refresh();
        }

        void ConfirmReset(StationEntrance station)
        {
            var target = sim;
            Open(Page.Reset, HudSymbol.Peaks, target.Unlimited ? "ESSAI" : "PARTIE NORMALE", "Repartir à zéro ?");
            Text(body, "Pièces et améliorations perdues. Joyaux conservés.", "description");
            var cancel = Button(body, "annuler-reset", "secondary", "Annuler", ShowSettings);
            Text(cancel.Face, "Annuler", "option-label");
            var confirm = Button(body, "confirmer-reset", "secondary", "Confirmer la réinitialisation", () =>
            {
                if (page != Page.Reset || sim != target) return;
                if (!station.ResetProgress(target))
                {
                    ShowSettings();
                    ShowMessage("Réinitialisation impossible · Partie conservée");
                    return;
                }
                recent[Profile] = default;
                lastSale[Profile] = null;
                Close(true);
                Bind();
                ShowMessage(sim.Unlimited ? "Nouvelle partie Essai" : "Nouvelle partie normale");
                Refresh();
            });
            Text(confirm.Face, "Réinitialiser ce profil", "option-label").AddToClassList("error");
            cancel.Focus();
        }

        void NavigateSettings(NavigationMoveEvent e)
        {
            if (page != Page.Settings || e.target is not HudControl current) return;
            int step = e.direction switch
            {
                NavigationMoveEvent.Direction.Previous or NavigationMoveEvent.Direction.Up
                    or NavigationMoveEvent.Direction.Left => -1,
                NavigationMoveEvent.Direction.Next or NavigationMoveEvent.Direction.Down
                    or NavigationMoveEvent.Direction.Right => 1,
                _ => 0
            };
            if (step == 0) return;
            // La navigation est gérée ici, y compris au retour en bas du défilement.
            current.panel.focusController.IgnoreEvent(e);
            e.StopPropagation();
            if(tabFrame==UnityEngine.Time.frameCount && (e.direction==NavigationMoveEvent.Direction.Previous ||
                e.direction==NavigationMoveEvent.Direction.Next))return;
            MoveSettings(current,step);
        }

        void MoveSettings(HudControl current,int step)
        {
            if (current!=null && current.HasInput) return;
            screen.AddToClassList("keyboard");
            // La pièce reste cliquable, mais la tabulation reste dans les réglages.
            int index = controls.IndexOf(current);
            if(index<fixedControls)index=fixedControls;
            for (int i = fixedControls; i < controls.Count; i++)
            {
                index += step;
                if (index < fixedControls) index = controls.Count - 1;
                if (index >= controls.Count) index = fixedControls;
                var target = controls[index];
                if (!target.Available) continue;
                // En remontant depuis la croix, le dernier contrôle est encore
                // entièrement hors champ. Le rendre visible avant de lui donner le focus.
                if (body.Contains(target)) scroll.ScrollTo(target);
                target.Focus();
                return;
            }
        }

        void Option(VisualElement parent, string id, HudSymbol symbol, string label,
            Func<bool> read, Action toggle, bool updateWhileOpen = false)
        {
            Label state = null;
            HudControl button = null;
            void Sync()
            {
                bool value = read();
                state.text = value ? "Oui" : "Non";
                state.EnableInClassList("on", value);
                button.tooltip = label + ", " + state.text;
            }
            button = Button(parent, id, "option", label, () =>
            {
                toggle();
                if (page == Page.Settings) Sync();
            });
            Icon(button.Face, symbol, 23);
            Text(button.Face, label, "option-label");
            state = Text(button.Face, "", "switch");
            Sync();
            if (updateWhileOpen) button.schedule.Execute(Sync).Every(250);
        }


    }
}
