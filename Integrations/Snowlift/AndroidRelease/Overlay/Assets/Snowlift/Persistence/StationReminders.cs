using System;
using MobileTycoon.Core;
using UnityEngine;

namespace Snowlift
{
    public sealed partial class StationEntrance
    {
        const string CareerReminderProfile = "carriere";
        const string BlackRunReminder = "piste-noire";
        bool reminderSnapshotSaved;

        internal static bool CanRemindBlackRun(StationSimulation game, int stage, long atUtcSeconds)
        {
            if (game.Unlimited || !new HudOfficeOffer(game, Facility.Black, stage).Insufficient)
                return false;

            long missing = game.Offer(Facility.Black).MissingCents;
            return game.ForecastAbsence(atUtcSeconds).Credit >= missing;
        }

        void ScheduleStationReminder()
        {
            if (!TycoonNotifications.Supported || !reminderSnapshotSaved || StorageDisabled ||
                archive == null || MaximumMode || !TycoonNotifications.Enabled)
                return;

            DateTimeOffset slot = TycoonNotifications.NextSlot(DateTimeOffset.Now);
            if (!CanRemindBlackRun(simulation, Stage, slot.ToUnixTimeSeconds())) return;

            TycoonNotifications.Schedule(CareerReminderProfile, BlackRunReminder, "On ouvre la piste noire ?",
                "Tes gains couvrent l’ouverture.", slot);
        }

        void ResumeStationReminder()
        {
            if (!TycoonNotifications.Supported || hud == null || Suspended) return;

            bool tapped = TycoonNotifications.TryTakeRoute(out string reminderProfile, out string destination);
            TycoonNotifications.Cancel();
            if (!tapped || MaximumMode || simulation.Unlimited ||
                reminderProfile != CareerReminderProfile || destination != BlackRunReminder ||
                !new HudOfficeOffer(simulation, Facility.Black, Stage).Available)
                return;

            hud.ShowOffice(3);
            FocusFacility(Facility.Black);
            hud.Refresh();
            if (Debug.isDebugBuild)
                Debug.Log($"SNOWLIFT RAPPEL piste-noire fiche=office-3 niveau={simulation.Level(Facility.Black)} solde={simulation.CoinsCents} dépensé={simulation.SpentCents}");
        }
    }
}
