using System;
using UnityEngine;

namespace Snowlift
{
    public enum MobileQuality { Economy, Balanced, High }

    /// Les préférences du téléphone ne font partie d'aucune partie sauvegardée.
    public readonly struct MobileDisplayOptions
    {
        public readonly int FrameRate;
        public readonly MobileQuality Quality;
        public readonly bool Battery, Haptics, KeepScreenAwake;
        public static MobileDisplayOptions Defaults => new MobileDisplayOptions(60, 2, false, false);

        public MobileDisplayOptions(int fps, int quality, bool battery, bool haptics, bool keepScreenAwake = false)
        {
            FrameRate = fps == 30 ? 30 : 60;
            Quality = quality >= 0 && quality <= 2 ? (MobileQuality)quality : MobileQuality.High;
            Battery = battery;
            Haptics = haptics;
            KeepScreenAwake = keepScreenAwake;
        }

        public bool EffectiveKeepScreenAwake => KeepScreenAwake && !Battery;
        public int EffectiveFrameRate => Battery ? 30 : FrameRate;
        public MobileQuality EffectiveQuality => Battery ? MobileQuality.Economy : Quality;
        public int AntiAliasing => EffectiveQuality == MobileQuality.High ? 4 :
            EffectiveQuality == MobileQuality.Balanced ? 2 : 0;
        public float ShadowDistance => EffectiveQuality == MobileQuality.High ? 175 :
            EffectiveQuality == MobileQuality.Balanced ? 115 : 60;
    }

    /// Couche de présentation seulement : aucune règle du jeu ni horloge simulée.
    internal static class MobilePresentation
    {
        public static bool PublicEdition
        {
            get
            {
#if SNOWLIFT_PUBLIC || (UNITY_ANDROID && !DEVELOPMENT_BUILD && !UNITY_EDITOR)
                return true;
#else
                return false;
#endif
            }
        }

        public static bool Available => Application.platform == RuntimePlatform.Android || PublicEdition;
        const string Prefix = "snowlift.mobile.presentation.v1.";
        static double lastHaptic = -10;
        public static MobileDisplayOptions Current { get; private set; } = MobileDisplayOptions.Defaults;

        public static void Load()
        {
            if (!Available) return;
            Current = new MobileDisplayOptions(PlayerPrefs.GetInt(Prefix + "fps", 60),
                PlayerPrefs.GetInt(Prefix + "quality", 2), PlayerPrefs.GetInt(Prefix + "battery", 0) == 1,
                PlayerPrefs.GetInt(Prefix + "haptics", 0) == 1,
                PlayerPrefs.GetInt(Prefix + "keepScreenAwake", 0) == 1);
            Apply();
        }

        static void Set(MobileDisplayOptions value)
        {
            Current = value;
            PlayerPrefs.SetInt(Prefix + "fps", value.FrameRate);
            PlayerPrefs.SetInt(Prefix + "quality", (int)value.Quality);
            PlayerPrefs.SetInt(Prefix + "battery", value.Battery ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "haptics", value.Haptics ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "keepScreenAwake", value.KeepScreenAwake ? 1 : 0);
            PlayerPrefs.Save();
            Apply();
        }

        static void Apply()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = Current.EffectiveFrameRate;
            if (Application.platform == RuntimePlatform.Android)
                Screen.sleepTimeout = Current.EffectiveKeepScreenAwake ? SleepTimeout.NeverSleep : SleepTimeout.SystemSetting;
            QualitySettings.antiAliasing = Current.AntiAliasing;
            QualitySettings.shadowDistance = Current.ShadowDistance;
            QualitySettings.shadows = Current.EffectiveQuality == MobileQuality.Economy ?
                ShadowQuality.HardOnly : ShadowQuality.All;
        }

        public static void ToggleFps() => Set(new MobileDisplayOptions(Current.FrameRate == 60 ? 30 : 60,
            (int)Current.Quality, Current.Battery, Current.Haptics, Current.KeepScreenAwake));
        public static void NextQuality() => Set(new MobileDisplayOptions(Current.FrameRate,
            ((int)Current.Quality + 1) % 3, Current.Battery, Current.Haptics, Current.KeepScreenAwake));
        public static void ToggleBattery() => Set(new MobileDisplayOptions(Current.FrameRate, (int)Current.Quality,
            !Current.Battery, Current.Haptics, Current.KeepScreenAwake));
        public static void ToggleHaptics() => Set(new MobileDisplayOptions(Current.FrameRate, (int)Current.Quality,
            Current.Battery, !Current.Haptics, Current.KeepScreenAwake));
        public static void ToggleKeepScreenAwake() => Set(new MobileDisplayOptions(Current.FrameRate, (int)Current.Quality,
            Current.Battery, Current.Haptics, !Current.KeepScreenAwake));
        public static void ResetDisplayOptions() => Set(MobileDisplayOptions.Defaults);

        public static void ConfirmTap()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Current.Haptics || !Application.isFocused) return;
            double now = Time.unscaledTimeAsDouble;
            if (now - lastHaptic < .12) return;
            lastHaptic = now;
            // Retour tactile Android court, respecte la préférence système sans vibration longue.
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
                {
                    try
                    {
                        using var currentPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                        using var current = currentPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                        using var window = current.Call<AndroidJavaObject>("getWindow");
                        using var decor = window.Call<AndroidJavaObject>("getDecorView");
                        decor.Call<bool>("performHapticFeedback", 4); // CLOCK_TICK, sans forcer le réglage de l'OS.
                    }
                    catch (Exception) { }
                }));
            }
            catch (Exception) { }
#endif
        }
    }

    // Séparer la décision de quitter des API Unity : testable sans fermer l'application.
    public static class MobileExitDecision
    {
        public static bool Confirm(Func<bool> save, Action quit)
        {
            if (save == null || quit == null || !save()) return false;
            quit();
            return true;
        }
    }

    [Serializable]
    public sealed class SnowliftPublicLinks
    {
        public string privacyUrl = "";
        public string supportUrl = "";

        public static bool ValidUrl(string value) => Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
            uri.Scheme == Uri.UriSchemeHttps && !string.IsNullOrEmpty(uri.Host) &&
            !uri.IsLoopback && string.IsNullOrEmpty(uri.UserInfo);

        public static SnowliftPublicLinks Load()
        {
            var file = Resources.Load<TextAsset>("SnowliftPublicLinks");
            if (file == null) return new SnowliftPublicLinks();
            try { return JsonUtility.FromJson<SnowliftPublicLinks>(file.text) ?? new SnowliftPublicLinks(); }
            catch (ArgumentException) { return new SnowliftPublicLinks(); }
        }
    }
}
