using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Snowlift
{
    public sealed partial class ValleyHud
    {
        const string WelcomeRead = "snowlift.mobile.welcome.v1.read";
        VisualElement mobileWelcomeMarker;
        HudControl mobileSettingsButton;
        bool helpFromWelcome, guideFromHelp, notesFromHelp;

        // Le guide reste facultatif : aucun écran ne recouvre la première minute.
        void MobileWelcomeIndicator(HudControl settings)
        {
            if (!MobilePresentation.Available) return;
            mobileSettingsButton = settings;
            if (PlayerPrefs.GetInt(WelcomeRead, 0) != 0) return;
            var dot = mobileWelcomeMarker = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.style.position = Position.Absolute;
            dot.style.top = 4; dot.style.right = 5;
            dot.style.width = 9; dot.style.height = 9;
            dot.style.borderTopLeftRadius = dot.style.borderTopRightRadius = 5;
            dot.style.borderBottomLeftRadius = dot.style.borderBottomRightRadius = 5;
            dot.style.backgroundColor = new StyleColor((Color)new Color32(255, 190, 43, 255));
            settings.Face.Add(dot);
            settings.tooltip = "Réglages, accueil et guide disponibles";
        }

        void MarkWelcomeRead()
        {
            if (PlayerPrefs.GetInt(WelcomeRead, 0) == 0)
            {
                PlayerPrefs.SetInt(WelcomeRead, 1);
                PlayerPrefs.Save();
            }
            if (mobileWelcomeMarker != null) Visible(mobileWelcomeMarker, false);
            if (mobileSettingsButton != null) mobileSettingsButton.tooltip = "Réglages";
        }

        static string QualityLabel(MobileQuality quality) => quality switch
        {
            MobileQuality.Economy => "Éco",
            MobileQuality.Balanced => "Équilibrée",
            _ => "Élevée"
        };

        void MobileValue(string id, HudSymbol symbol, string label, Func<string> value,
            Action change, Func<bool> enabled = null)
        {
            var button = Button(body, id, "option", label, () => { change(); dirty = true; });
            Icon(button.Face, symbol, 23);
            Text(button.Face, label, "option-label");
            var state = Text(button.Face, "", "switch");
            void Sync()
            {
                state.text = value();
                button.tooltip = label + ", " + state.text;
                button.Available = enabled == null || enabled();
            }
            draw += Sync;
            Sync();
        }

        void MobileAudio(string id, string label, bool music)
        {
            var channel = new HudAudioChannel(host, music);
            Option(body, id, music ? HudSymbol.Music : HudSymbol.Audio, label,
                () => channel.Enabled, channel.Toggle);
            var row = Box(body, "mobile-volume");
            row.name = id + "-volume";
            var minus = Button(row, id + "-moins", "secondary", label + " : réduire le volume", () =>
            {
                channel.Adjust(-1); dirty = true;
            });
            Icon(minus.Face, HudSymbol.Minus, 19);
            var level = Text(row, "", "mobile-volume-level");
            var plus = Button(row, id + "-plus", "secondary", label + " : augmenter le volume", () =>
            {
                channel.Adjust(1); dirty = true;
            });
            Icon(plus.Face, HudSymbol.Plus, 19);
            void Sync()
            {
                level.text = channel.Percent + " %";
                level.tooltip = "Volume " + label + " : " + level.text;
                minus.Available = channel.Percent > 0;
                plus.Available = channel.Percent < 100;
            }
            draw += Sync;
            Sync();
        }

        void ShowMobileOptions()
        {
            MobileLink("accueil-mobile", "Accueil et guide", HudSymbol.Peaks, ShowMobileWelcome);
            MobileAudio("musique", "Musique", true);
            MobileAudio("effets", "Effets sonores", false);
            Option(body, "mouvements", HudSymbol.Motion, "Mouvements réduits", () => host.ReducedMotion,
                () => host.ReducedMotion = !host.ReducedMotion);
            Option(body, "texte-agrandi", HudSymbol.Type, "Texte agrandi", () => LargeText,
                () => LargeText = !LargeText);
            Option(body, "particules", HudSymbol.Sparkles, "Particules", () => host.ParticlesEnabled,
                () => host.ParticlesEnabled = !host.ParticlesEnabled);
            Option(body, "batterie", HudSymbol.Timer, "Économie de batterie",
                () => MobilePresentation.Current.Battery, MobilePresentation.ToggleBattery, updateWhileOpen: true);
            MobileValue("frequence", HudSymbol.Timer, "Fluidité", () => MobilePresentation.Current.EffectiveFrameRate + " i/s",
                MobilePresentation.ToggleFps, () => !MobilePresentation.Current.Battery);
            MobileValue("qualite", HudSymbol.Peaks, "Qualité graphique", () => QualityLabel(MobilePresentation.Current.EffectiveQuality),
                MobilePresentation.NextQuality, () => !MobilePresentation.Current.Battery);
            MobileValue("ecran-allume", HudSymbol.Timer, "Garder l’écran allumé",
                () => MobilePresentation.Current.EffectiveKeepScreenAwake ? "Oui" : "Non",
                MobilePresentation.ToggleKeepScreenAwake, () => !MobilePresentation.Current.Battery);
            Option(body, "vibrations", HudSymbol.Hand, "Vibrations tactiles", () => MobilePresentation.Current.Haptics,
                MobilePresentation.ToggleHaptics, updateWhileOpen: true);
            MobileLink("reset-affichage", "Réinitialiser l’affichage", HudSymbol.Back, () =>
            {
                MobilePresentation.ResetDisplayOptions();
                dirty = true;
                ShowMessage("Affichage réinitialisé");
            });
        }

        void MobileLink(string id, string label, HudSymbol symbol, Action action)
        {
            var button = Button(body, id, "secondary", label, action);
            Icon(button.Face, symbol, 23);
            Text(button.Face, label, "option-label");
        }

        void ShowMobileHelp()
        {
            helpFromWelcome = page == Page.Welcome;
            MarkWelcomeRead();
            RenderMobileHelp();
        }

        void ShowMobileWelcome()
        {
            MarkWelcomeRead();
            Open(Page.Welcome, HudSymbol.Peaks, "SNOWLIFT VALLEY", "Bienvenue à la station");
            ActionButton("reprendre-station", "Reprendre ma station", () => Close(true), parent: body);
            MobileLink("guide-mobile", "Guide de prise en main", HudSymbol.Book, ShowMobileGuide);
            MobileLink("nouveautes-mobile", "Nouveautés de cette version", HudSymbol.Sparkles, ShowMobileNotes);
            MobileLink("aide-mobile", "Aide et assistance", HudSymbol.Office, ShowMobileHelp);
            Text(body, "Version " + Application.version, "note");
        }

        void ShowMobileGuide()
        {
            guideFromHelp = page == Page.Help;
            MarkWelcomeRead();
            Open(Page.Guide, HudSymbol.Book, "", "Prendre la station en main");
            Text(body, "Déplace la carte avec un doigt et pince avec deux doigts pour zoomer.", "description");
            Text(body, "Touche les guichets ou un bâtiment pour découvrir son activité et ses améliorations.", "description");
            Text(body, "Le Carnet suit les objectifs de la station et indique la prochaine étape.", "description");
            Text(body, "La progression se sauvegarde automatiquement. Les gains disponibles t’attendent au retour.", "description");
            if (host.Stage >= 14) MobileLink("guide-carnet", "Ouvrir le Carnet", HudSymbol.Book, ShowJournal);
            ActionButton("retour-guide", "Retour", Back, true, body);
        }

        void ShowMobileNotes()
        {
            notesFromHelp = page == Page.Help;
            Open(Page.ReleaseNotes, HudSymbol.Sparkles, "VERSION " + Application.version, "Nouveautés");
            Text(body, "Réglages mobiles : qualité graphique, fluidité et économie de batterie.", "description");
            Text(body, "Musique et effets réglables séparément, texte agrandi et vibrations facultatives.", "description");
            Text(body, "Rappels Android, guide et accès à l’assistance.", "description");
            Text(body, "La progression, l’économie et le contenu de la station restent les mêmes.", "description");
            if (MobilePresentation.PublicEdition)
                Text(body, "Cette édition gratuite fonctionne hors ligne, sans compte, sans publicité ni achat intégré.", "description");
            ActionButton("retour-nouveautes", "Retour", Back, true, body);
        }

        static string SupportDiagnostic()
        {
            var display = MobilePresentation.Current;
            return "Snowlift Valley " + Application.version + "\nPlateforme : " + Application.platform +
                "\nFluidité : " + display.EffectiveFrameRate + " i/s\nQualité : " + QualityLabel(display.EffectiveQuality) +
                "\nÉconomie de batterie : " + (display.Battery ? "Oui" : "Non") +
                "\nVibrations : " + (display.Haptics ? "Oui" : "Non") +
                "\nÉcran allumé : " + (display.EffectiveKeepScreenAwake ? "Oui" : "Non");
        }

        void RenderMobileHelp()
        {
            Open(Page.Help, HudSymbol.Book, "", "Aide");
            MobileLink("aide-guide", "Guide de prise en main", HudSymbol.Book, ShowMobileGuide);
            MobileLink("aide-nouveautes", "Nouveautés de cette version", HudSymbol.Sparkles, ShowMobileNotes);
            var links = SnowliftPublicLinks.Load();
            if (SnowliftPublicLinks.ValidUrl(links.supportUrl))
                MobileLink("assistance", "Assistance", HudSymbol.Office, () => Application.OpenURL(links.supportUrl));
            else Text(body, "Pour signaler un problème, utilise les coordonnées d’assistance de la fiche du jeu une fois publiée.", "description");
            Label copied = null;
            MobileLink("copier-diagnostic", "Copier le diagnostic", HudSymbol.Book, () =>
            {
                try
                {
                    GUIUtility.systemCopyBuffer = SupportDiagnostic();
                    copied.text = "Diagnostic copié (version, plateforme, affichage uniquement).";
                }
                catch (Exception)
                {
                    copied.text = "Copie impossible. " + SupportDiagnostic();
                }
                Visible(copied, true);
                Announce(copied.text);
            });
            copied = Text(body, "", "description");
            Visible(copied, false);
            Text(body, "Snowlift Valley · " + Application.version, "description");
        }

        bool MobileBack()
        {
            if (page == Page.Guide) { if (guideFromHelp) RenderMobileHelp(); else ShowMobileWelcome(); return true; }
            if (page == Page.ReleaseNotes) { if (notesFromHelp) RenderMobileHelp(); else ShowMobileWelcome(); return true; }
            if (page == Page.Help) { if (helpFromWelcome) ShowMobileWelcome(); else ShowSettings(); return true; }
            if (page == Page.Welcome) { ShowSettings(); return true; }
            return false;
        }

        void ShowMobilePrivacy()
        {
            Open(Page.Privacy, HudSymbol.Lock, "", "Confidentialité");
            Text(body, "La progression et les réglages sont conservés sur cet appareil. Aucun compte de jeu n’est nécessaire.", "description");
            Text(body, "Si la sauvegarde Android est activée, le système peut sauvegarder la carrière pour une restauration ultérieure. Ce n’est pas une synchronisation instantanée.", "description");
            Text(body, "Les rappels Android sont facultatifs. Ils peuvent être désactivés dans les réglages du jeu.", "description");
            Text(body, MobilePresentation.PublicEdition ?
                "Cette édition gratuite fonctionne hors ligne, sans compte, sans publicité ni achat intégré." :
                "Les achats et publicités en ligne dépendent de la configuration de la version distribuée.", "description");
            var links = SnowliftPublicLinks.Load();
            if (SnowliftPublicLinks.ValidUrl(links.privacyUrl))
                MobileLink("politique-confidentialite", "Politique de confidentialité", HudSymbol.Lock,
                    () => Application.OpenURL(links.privacyUrl));
            else Text(body, "La politique en ligne n’est pas encore configurée dans cette version.", "note");
        }

        void ShowExitConfirmation()
        {
            Open(Page.Exit, HudSymbol.Peaks, "", "Quitter la station ?");
            var error = Text(body, "", "description");
            error.AddToClassList("error");
            Visible(error, false);
            ActionButton("rester", "Continuer à jouer", () => Close(true), true);
            ActionButton("quitter-jeu", "Sauvegarder et quitter", () =>
            {
                if (host is StationEntrance station && MobileExitDecision.Confirm(station.TrySaveForExit, Application.Quit)) return;
                error.text = "Sauvegarde impossible. Réessaie ou continue à jouer.";
                Visible(error, true);
                Announce(error.text);
            });
        }
    }
}
