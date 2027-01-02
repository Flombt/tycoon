#if UNITY_EDITOR || PARK_REVIEW
using System.Collections;
using System.IO;
using UnityEngine;

namespace MobileTycoon.Park
{
    // -park-follow <folder> : a picture of the running game every five seconds, for systems where the factory cannot
    // photograph another window. Nothing is touched: the game runs exactly as for the player.
    public sealed class ParkFollow : MonoBehaviour
    {
        const float Step = 5;
        string folder;

        public void Begin(string folder) { this.folder = folder; Directory.CreateDirectory(folder); Application.runInBackground = true; StartCoroutine(Run()); }

        IEnumerator Run()
        {
            float start = Time.realtimeSinceStartup;
            for (int n = 1; ; n++)
            {
                while (Time.realtimeSinceStartup < start + n * Step) yield return null;
                yield return new WaitForEndOfFrame();
                var t = ScreenCapture.CaptureScreenshotAsTexture();
                string file = Path.Combine(folder, $"{n:00}.png");
                File.WriteAllBytes(file + ".tmp", t.EncodeToPNG());      // never leave a half-written picture to the reader
                File.Move(file + ".tmp", file);
                Destroy(t);
            }
        }
    }
}
#endif
