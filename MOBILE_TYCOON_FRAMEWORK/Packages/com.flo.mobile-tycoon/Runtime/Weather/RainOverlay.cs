using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon
{
    /// <summary>A camera-sized, input-transparent rainfall effect for a UI Toolkit game view.</summary>
    public sealed class RainOverlay : WeatherOverlay
    {
        const int DropCount = 148;
        const int SplashCount = 18;
        const float Slant = .30f;
        const float SplashDuration = .24f;

        readonly Drop[] drops = new Drop[DropCount];
        readonly Splash[] splashes = new Splash[SplashCount];

        readonly struct Drop
        {
            internal readonly float X, Y, Speed, Depth;

            internal Drop(System.Random random)
            {
                X = (float)random.NextDouble();
                Y = (float)random.NextDouble();
                Depth = (float)random.NextDouble();
                Speed = Mathf.Lerp(.70f, 1.53f, Depth) * Mathf.Lerp(.88f, 1.12f, (float)random.NextDouble());
            }
        }

        readonly struct Splash
        {
            internal readonly float X, Y, Offset, Interval;

            internal Splash(System.Random random)
            {
                X = (float)random.NextDouble();
                Y = Mathf.Lerp(.58f, .97f, (float)random.NextDouble());
                Interval = Mathf.Lerp(1.2f, 2.8f, (float)random.NextDouble());
                Offset = Interval * (float)random.NextDouble();
            }

            internal float Age(float seconds) => Mathf.Repeat(seconds + Offset, Interval) / SplashDuration;
        }

        public RainOverlay() : base("rainfall")
        {
            var random = new System.Random(4292);
            for (int i = 0; i < drops.Length; i++) drops[i] = new Drop(random);
            for (int i = 0; i < splashes.Length; i++) splashes[i] = new Splash(random);
        }

        protected override void Draw(MeshGenerationContext context, float width, float height, float seconds)
        {
            int ribbons = 2 * drops.Length;
            foreach (var splash in splashes)
                if (splash.Age(seconds) < 1f) ribbons += 3;

            var mesh = context.Allocate(4 * ribbons, 6 * ribbons);
            float shortSide = Mathf.Min(width, height);
            float margin = shortSide * .05f;
            float spanX = width + 2 * margin, spanY = height + 2 * margin;
            int vertex = 0;
            foreach (var drop in drops)
            {
                float travel = seconds * drop.Speed;
                float y = Mathf.Repeat(drop.Y + travel, 1f) * spanY - margin;
                float x = Mathf.Repeat(drop.X + travel * spanY * Slant / spanX, 1f) * spanX - margin;
                float length = shortSide * Mathf.Lerp(.016f, .050f, drop.Depth);
                float radius = Mathf.Lerp(.32f, .92f, drop.Depth) * Mathf.Clamp(shortSide / 360f, .8f, 1.4f);
                var head = new Vector2(x, y);
                var tail = head - new Vector2(Slant * length, length);

                var blue = new Color32(57, 110, 156, (byte)Mathf.Lerp(69, 150, drop.Depth));
                var light = new Color32(218, 243, 255, (byte)Mathf.Lerp(84, 182, drop.Depth));
                Ribbon(mesh, vertex, tail, head, .2f * radius, radius, new Color32(57, 110, 156, 0), blue);
                vertex += 4;
                Ribbon(mesh, vertex, Vector2.Lerp(tail, head, .16f), head, .12f * radius, .54f * radius,
                    new Color32(218, 243, 255, 0), light);
                vertex += 4;
            }

            float splashSize = Mathf.Clamp(shortSide / 360f, .8f, 1.4f);
            foreach (var splash in splashes)
            {
                float age = splash.Age(seconds);
                if (age >= 1f) continue;
                float fade = 1 - age;
                var origin = new Vector2(splash.X * width, splash.Y * height);
                for (int ray = -1; ray <= 1; ray++)
                {
                    float lift = (ray == 0 ? 5 : 3.2f) * age * (2 - age);
                    var arc = new Vector2(ray * (2.5f + 4f * age), -lift);
                    var tail = origin + arc * (.65f * splashSize);
                    var head = origin + arc * splashSize;
                    Ribbon(mesh, vertex, tail, head, .16f, .46f,
                        new Color32(121, 183, 219, 0), new Color32(209, 240, 255, (byte)(162 * fade)));
                    vertex += 4;
                }
            }
        }
    }
}
