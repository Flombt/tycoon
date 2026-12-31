using System;
using System.Globalization;
using UnityEngine;

namespace MobileTycoon.Park
{
    // A test never fills the room: the review and every launch made to look at the game stay quiet.
    // The player's own volume settings are neither read nor changed, only the output of this run.
    public static class ParkLoudness
    {
        public const float Test = .08f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-park-volume");
            bool said = i >= 0 && i + 1 < args.Length;
            if (!said && Array.IndexOf(args, "-park-review") < 0) return;
            float v = Test;
            if (said && float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out float asked)) v = Mathf.Clamp01(asked);
            AudioListener.volume = v;
            Debug.Log("Volume de l'essai : " + AudioListener.volume.ToString("0.00", CultureInfo.InvariantCulture));
        }
    }
}
