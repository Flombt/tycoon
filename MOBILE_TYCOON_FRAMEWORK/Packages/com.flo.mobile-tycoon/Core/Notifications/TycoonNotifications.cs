using System;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine;
using UnityEngine.Android;
#endif

namespace MobileTycoon.Core
{
    /// <summary>Local notifications. The game still owns profile and destination validation.</summary>
    public static class TycoonNotifications
    {
        public static DateTimeOffset NextSlot(DateTimeOffset now)
        {
            var localNow = now.LocalDateTime;
            var slot = localNow.Date.AddHours(18).AddMinutes(30);
            if (slot <= localNow) slot = slot.AddDays(1);
            return new DateTimeOffset(slot);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        const string PostPermission = "android.permission.POST_NOTIFICATIONS";
        static readonly AndroidJavaClass Bridge = new AndroidJavaClass("com.flo.tycoon.notifications.TycoonReminder");
        static PermissionCallbacks permissionRequest;
        static AndroidJavaObject Activity => AndroidApplication.currentActivity;

        public static bool Supported => true;
        public static bool Enabled => Bridge.CallStatic<bool>("isEnabled", Activity);

        public static void SetEnabled(bool enabled)
        {
            if (!enabled)
            {
                permissionRequest = null;
                Bridge.CallStatic("setEnabled", Activity, false);
                return;
            }

            if (!Bridge.CallStatic<bool>("requiresPermission", Activity))
            {
                Bridge.CallStatic("setEnabled", Activity, true);
                return;
            }

            if (permissionRequest != null) return;
            var callbacks = new PermissionCallbacks();
            permissionRequest = callbacks;
            callbacks.PermissionGranted += _ => FinishPermission(callbacks, true);
            callbacks.PermissionDenied += _ => FinishPermission(callbacks, false);
            Permission.RequestUserPermission(PostPermission, callbacks);
        }

        static void FinishPermission(PermissionCallbacks callbacks, bool granted)
        {
            if (permissionRequest != callbacks) return;
            permissionRequest = null;
            Bridge.CallStatic("setEnabled", Activity, granted);
        }

        public static void Schedule(string profile, string destination, string title, string body, DateTimeOffset slot)
        {
            Bridge.CallStatic("schedule", Activity, profile, destination, title, body, slot.ToUnixTimeMilliseconds());
        }

        public static void Cancel()
        {
            Bridge.CallStatic("cancel", Activity);
        }

        [Serializable]
        sealed class Route
        {
            public string profile;
            public string destination;
        }

        public static bool TryTakeRoute(out string profile, out string destination)
        {
            var payload = Bridge.CallStatic<string>("takeRoute", Activity);
            var route = string.IsNullOrEmpty(payload) ? null : JsonUtility.FromJson<Route>(payload);
            profile = route?.profile;
            destination = route?.destination;
            return !string.IsNullOrEmpty(profile) && !string.IsNullOrEmpty(destination);
        }
#else
        public static bool Supported => false;
        public static bool Enabled => false;
        public static void SetEnabled(bool enabled) { }
        public static void Schedule(string profile, string destination, string title, string body, DateTimeOffset slot) { }
        public static void Cancel() { }

        public static bool TryTakeRoute(out string profile, out string destination)
        {
            profile = null;
            destination = null;
            return false;
        }
#endif
    }
}
