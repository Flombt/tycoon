using System;
using MobileTycoon.Core;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

namespace Snowlift
{
    public sealed partial class StationEntrance
    {
        const string CareerReminderProfile = "carriere";
        const string BlackRunReminder = "piste-noire";
        const string OfficeReminder = "office-tourisme";
        const string TicketReminder = "guichets";
        bool reminderSnapshotSaved;

        internal static bool CanRemindBlackRun(StationSimulation game, int stage, long atUtcSeconds)
        {
            if (game.Unlimited || !new HudOfficeOffer(game, Facility.Black, stage).Insufficient)
                return false;

            long missing = game.Offer(Facility.Black).MissingCents;
            return game.ForecastAbsence(atUtcSeconds).Credit >= missing;
        }

        internal bool CanRunTelephoneReminders =>
            simulation != null && !simulation.Unlimited && !StorageDisabled && archive != null;

        internal void ResetTelephoneReminders()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            TelephoneReminderBridge.Reset();
#endif
        }

        void ScheduleStationReminder()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!appPaused || !reminderSnapshotSaved || !CanRunTelephoneReminders ||
                !TycoonNotifications.Enabled || !TelephoneReminderBridge.IsArmed)
                return;

            bool blackRunVisible = BlackRunVisible;
            string firstDestination = blackRunVisible ? BlackRunReminder : OfficeReminder;
            string firstTitle = blackRunVisible ? "Test 1/2 · Piste Noire" : "Test 1/2 · Office du tourisme";
            string firstBody = blackRunVisible ? "Retrouve la piste Noire." : "Retrouve les chantiers de la station.";
            bool scheduled = TelephoneReminderBridge.Schedule(
                firstTitle, firstBody, firstDestination,
                "Test 2/2 · Guichets", "Retrouve la fiche des guichets.", TicketReminder);
            if (scheduled && Debug.isDebugBuild)
                Debug.Log($"SNOWLIFT RAPPEL TEST programmé rappel1={firstDestination} rappel2={TicketReminder} solde={simulation.CoinsCents} dépensé={simulation.SpentCents}");
#endif
        }

        void ResumeStationReminder()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (hud == null || Suspended || !CanRunTelephoneReminders)
                return;

            var route = TelephoneReminderBridge.TakeRoute();
            if (route?.profile != CareerReminderProfile)
                return;

            switch (route.destination)
            {
                case BlackRunReminder:
                    OpenTelephoneBlackRun();
                    break;
                case OfficeReminder:
                    hud.ShowOffice();
                    LogTelephoneReminder(OfficeReminder, "office", simulation.Season);
                    break;
                case TicketReminder:
                    hud.ShowService(Facility.Tickets);
                    FocusFacility(Facility.Tickets);
                    LogTelephoneReminder(TicketReminder, "guichets", simulation.Level(Facility.Tickets));
                    break;
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        bool BlackRunVisible => simulation.Season >= 2 && HudOfficeOffer.CanBuild(Facility.Black, Stage);

        void OpenTelephoneBlackRun()
        {
            int level = simulation.Level(Facility.Black);
            if (!BlackRunVisible)
            {
                hud.ShowOffice();
                LogTelephoneReminder(BlackRunReminder, "office", level);
                return;
            }

            bool open = simulation.ActiveLevel(Facility.Black) > 0;
            if (open)
                hud.ShowService(Facility.Black);
            else
                hud.ShowOffice(3);

            FocusFacility(Facility.Black);
            LogTelephoneReminder(BlackRunReminder, open ? "piste-noire" : "office-3", level);
        }

        void LogTelephoneReminder(string destination, string sheet, int level)
        {
            hud.Refresh();
            if (Debug.isDebugBuild)
                Debug.Log($"SNOWLIFT RAPPEL TEST {destination} fiche={sheet} niveau={level} solde={simulation.CoinsCents} dépensé={simulation.SpentCents} crédit={LastAbsenceCents}");
        }
#endif
    }

    public sealed partial class ValleyHud
    {
        void ShowTelephoneReminderOptions()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (host is not StationEntrance station || MaximumMode)
                return;

            Option(body, "rappels-test", HudSymbol.Timer, "Notifications de test",
                () => TycoonNotifications.Enabled, () =>
                {
                    if (TycoonNotifications.Enabled)
                    {
                        station.ResetTelephoneReminders();
                        TycoonNotifications.SetEnabled(false);
                    }
                    else
                    {
                        TycoonNotifications.SetEnabled(true);
                    }
                }, updateWhileOpen: true);

            var exact = Button(body, "alarmes-test", "option", "Alarmes et rappels", TelephoneReminderBridge.RequestExact);
            Icon(exact.Face, HudSymbol.Timer, 23);
            Text(exact.Face, "Alarmes et rappels", "option-label");

            const string armLabel = "Armer les 2 rappels";
            var arm = Button(body, "armer-rappels-test", "option", armLabel, () => ArmTelephoneReminderTest(station));
            Icon(arm.Face, HudSymbol.Timer, 23);
            var label = Text(arm.Face, armLabel, "option-label");

            void RefreshTelephoneOptions()
            {
                Visible(exact, TycoonNotifications.Enabled && !TelephoneReminderBridge.CanSchedule);
                label.text = TelephoneReminderBridge.IsArmed ? "Annuler le test" : armLabel;
                arm.tooltip = label.text;
            }

            RefreshTelephoneOptions();
            arm.schedule.Execute(RefreshTelephoneOptions).Every(500);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        void ArmTelephoneReminderTest(StationEntrance station)
        {
            if (TelephoneReminderBridge.IsArmed)
            {
                station.ResetTelephoneReminders();
                ShowMessage("Test des rappels annulé");
                return;
            }
            if (!station.CanRunTelephoneReminders)
            {
                ShowMessage("Ouvre la Carrière pour tester les rappels");
                return;
            }
            if (!TycoonNotifications.Enabled)
            {
                ShowMessage("Active Notifications de test");
                return;
            }
            if (!TelephoneReminderBridge.CanSchedule)
            {
                ShowMessage("Autorise Alarmes et rappels");
                return;
            }
            if (!TelephoneReminderBridge.Arm())
            {
                ShowMessage("Réessaie d’armer les rappels");
                return;
            }

            Close(true);
            ShowMessage("Test armé · Passe à l’accueil Android");
            if (Debug.isDebugBuild)
                Debug.Log("SNOWLIFT RAPPEL TEST armé");
        }
#endif
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    static class TelephoneReminderBridge
    {
        static readonly AndroidJavaClass Bridge = new AndroidJavaClass("com.flo.tycoon.notifications.TelephoneReminder");
        static AndroidJavaObject Activity => AndroidApplication.currentActivity;

        public static bool CanSchedule => Bridge.CallStatic<bool>("canSchedule", Activity);
        public static bool IsArmed => Bridge.CallStatic<bool>("isArmed", Activity);
        public static void RequestExact() => Bridge.CallStatic("requestExact", Activity);
        public static bool Arm() => Bridge.CallStatic<bool>("arm", Activity);
        public static void Reset() => Bridge.CallStatic("reset", Activity);

        public static bool Schedule(string title1, string body1, string destination1, string title2, string body2,
            string destination2) => Bridge.CallStatic<bool>("schedule", Activity, title1, body1, destination1,
                title2, body2, destination2);

        [Serializable]
        public sealed class Route
        {
            public string profile;
            public string destination;
        }

        public static Route TakeRoute()
        {
            string payload = Bridge.CallStatic<string>("takeRoute", Activity);
            return string.IsNullOrEmpty(payload) ? null : JsonUtility.FromJson<Route>(payload);
        }
    }
#endif
}
