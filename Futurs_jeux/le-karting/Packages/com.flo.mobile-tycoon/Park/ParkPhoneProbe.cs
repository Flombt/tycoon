#if UNITY_EDITOR || (UNITY_ANDROID && DEVELOPMENT_BUILD && PARK_PHONE_DIAGNOSTIC)
using System;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;

namespace MobileTycoon.Park
{
    // Only the separate Android diagnostic player attaches this component.
    // Time between LateUpdates includes stalls hidden by the simulation's clamped delta.
    public sealed class ParkPhoneProbe : MonoBehaviour
    {
        const int Warmup = 25, Duration = 600, Severe = 3;
        const long EndUs = Duration * 1_000_000L;

        struct Sample
        {
            public long us, tick;
            public int visitors, thermal, memory;
        }

        ParkGame game;
        AndroidJavaObject power;
        string header;
        Sample[] samples;
        int count, width, height, status = -1;
        double start, nextPoll;
        Vector3 center;
        float viewWidth;
        bool active;

        internal static string Prepare()
        {
            if (Application.platform != RuntimePlatform.Android || !Debug.isDebugBuild ||
                !Application.identifier.EndsWith(".diagnostic", StringComparison.Ordinal) ||
                string.IsNullOrEmpty(Application.version) ||
                (Application.identifier + Application.version).IndexOfAny(new[] { ';', '\r', '\n' }) >= 0)
                throw new InvalidOperationException("Identité du diagnostic Android invalide.");
            var resource = Resources.Load<TextAsset>("ParkDiagnostic");
            var fingerprint = resource ? resource.text.Trim() : "";
            if (fingerprint.Length != 64) throw new InvalidDataException("Empreinte de diagnostic absente.");
            foreach (char c in fingerprint)
                if (!(c >= '0' && c <= '9' || c >= 'a' && c <= 'f'))
                    throw new InvalidDataException("Empreinte de diagnostic invalide.");
            global::Tycoon.Commerce.StoreServices.Connect = null;
            return fingerprint;
        }

        internal void Begin(ParkGame host, string fingerprint)
        {
            game = host;
            width = Screen.width;
            height = Screen.height;
            using var version = new AndroidJavaClass("android.os.Build$VERSION");
            int api = version.GetStatic<int>("SDK_INT");
            header = FormattableString.Invariant($"parc-1;android;{fingerprint};{Application.identifier};{Application.version};{width};{height};{api}");
            // No list growth, per-frame formatting or disk activity during the run.
            samples = new Sample[Duration * 120 + 2];
            active = true;
            if (api >= 29)
            {
                try { power = AndroidApplication.currentActivity?.Call<AndroidJavaObject>("getSystemService", "power"); }
                catch (AndroidJavaException) { power = null; }
            }
            Poll(Time.realtimeSinceStartupAsDouble);
            if (status >= Severe) { Finish("thermique"); return; }
            game.ToggleMaximum();
            if (!game.Maximum || width <= 0 || height <= width) { Finish("interruption"); return; }
            start = Time.realtimeSinceStartupAsDouble + Warmup;
        }

        // Android reports throttling status, not a temperature. -1 means unavailable.
        void Poll(double now)
        {
            nextPoll = now + 5;
            if (power == null) return;
            try
            {
                int value = power.Call<int>("getCurrentThermalStatus");
                status = value >= 0 && value <= 6 ? value : -1;
            }
            catch (AndroidJavaException) { status = -1; }
        }

        bool Unchanged()
        {
            if (!game.isActiveAndEnabled || !game.Maximum || !game.Session.Showcase ||
                game.Session.State.reducedMotion || game.Speed != 1 || Time.timeScale != 1 ||
                !Application.isFocused || Screen.width != width || Screen.height != height ||
                !game.Hud.FreeMap || game.Hud.Market.IsOpen || Touch.activeTouches.Count != 0 ||
                Mouse.current?.leftButton.isPressed == true || Keyboard.current?.anyKey.isPressed == true)
                return false;
            // Switching to Maximum closes the store once on the very first frame.
            return count == 0 || (!game.Hud.Market.Blocking && center == game.View.Center && viewWidth == game.View.Width);
        }

        void LateUpdate()
        {
            if (!active) return;
            double now = Time.realtimeSinceStartupAsDouble;
            if (!Unchanged()) { Finish("interruption"); return; }
            if (count == 0 && now < start)
            {
                if (now >= nextPoll) Poll(now);
                if (status >= Severe) Finish("thermique");
                return;
            }
            if (count == 0)
            {
                start = now;
                center = game.View.Center;
                viewWidth = game.View.Width;
            }
            long us = (long)Math.Round((now - start) * 1_000_000);
            long delta = count == 0 ? 0 : us - samples[count - 1].us;
            if (count == samples.Length || count > 0 && (delta <= 0 || delta > 2_000_000))
            {
                Finish("interruption");
                return;
            }
            if (count == 0 || now >= nextPoll || us >= EndUs) Poll(now);
            Append(us);
            if (status >= Severe) Finish("thermique");
            else if (us >= EndUs) Finish("termine");
        }

        void Append(long us)
        {
            samples[count++] = new Sample
            {
                us = us, tick = game.Session.State.tick, visitors = game.Session.State.visitors.Count,
                thermal = status, memory = (int)(Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024))
            };
        }

        void Finish(string reason)
        {
            if (!active) return;
            active = false;
            power?.Dispose();
            // An interrupted warmup still records its actual state at time zero.
            if (count == 0) Append(0);
            try
            {
                string name = "parc-" + Guid.NewGuid().ToString("N") + ".csv";
                string path = Path.Combine(Application.persistentDataPath, name);
                using (var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(file, new UTF8Encoding(false)))
                {
                    writer.WriteLine(header);
                    writer.WriteLine("us;tick;visiteurs;thermique;memoire_mio");
                    for (int i = 0; i < count; i++)
                    {
                        var s = samples[i];
                        writer.WriteLine(FormattableString.Invariant($"{s.us};{s.tick};{s.visitors};{s.thermal};{s.memory}"));
                    }
                    writer.WriteLine("fin;" + reason);
                }
                Debug.Log($"Diagnostic Android · {reason} · {name}");
            }
            finally
            {
                samples = null;
                Application.Quit();
            }
        }

        void OnApplicationPause(bool paused) { if (paused) Finish("interruption"); }
        void OnApplicationFocus(bool focused) { if (!focused) Finish("interruption"); }
        void OnDisable() => Finish("interruption");
    }
}
#endif
