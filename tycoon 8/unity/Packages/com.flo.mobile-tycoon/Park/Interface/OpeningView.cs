using UnityEngine;

namespace MobileTycoon.Park
{
    // +Z is the depth of the map, regardless of which side holds the first shop.
    internal static class OpeningView
    {
        internal const float Pitch = 46f;
        internal const float Yaw = -11.5f;

        // Measure the rendered ground plane in pixels, independent of pan and zoom.
        // Unity screen coordinates grow upwards. In exported PNGs Y grows downwards.
        internal static bool Matches(Camera camera, out float rightPerRise)
        {
            Vector3 from = camera.WorldToScreenPoint(Vector3.zero);
            Vector3 depth = camera.WorldToScreenPoint(Vector3.forward * 10f) - from;
            Vector3 across = camera.WorldToScreenPoint(Vector3.right * 10f) - from;
            rightPerRise = depth.y > 0 ? depth.x / depth.y : 0f;
            // Snowlift moves about 28 px right per 100 px up, with level text.
            return camera.orthographic && depth.y > 0 && across.x > 0 && across.y < 0
                && Mathf.Abs(rightPerRise - .283f) < .02f;
        }
    }
}
