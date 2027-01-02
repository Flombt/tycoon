using UnityEngine;
using UnityEngine.UIElements;

namespace MobileTycoon
{
    /// <summary>Warm meteor trails and embers for a camera-sized overlay.</summary>
    public sealed class MeteorOverlay : WeatherOverlay
    {
        const int VisibleMeteors = 3;
        const int RibbonsPerMeteor = 9;
        const float Cadence = .92f;

        public MeteorOverlay() : base("pluie-de-meteorites") { }

        protected override void Draw(MeshGenerationContext context, float width, float height, float seconds)
        {
            var mesh = context.Allocate(VisibleMeteors * RibbonsPerMeteor * 4,
                VisibleMeteors * RibbonsPerMeteor * 6);
            float clock = seconds + .63f;
            int current = Mathf.FloorToInt(clock / Cadence);
            int vertex = 0;
            for (int i = VisibleMeteors - 1; i >= 0; i--)
            {
                int meteor = current - i;
                float age = clock - meteor * Cadence;
                DrawMeteor(mesh, ref vertex, meteor, age, width, height);
            }
        }

        static void DrawMeteor(MeshWriteData mesh, ref int vertex, int meteor, float age, float width, float height)
        {
            float life = Mathf.Lerp(1.34f, 1.94f, Sample(meteor, 1));
            float phase = age / life;
            float intensity = Mathf.SmoothStep(0, 1, Mathf.Clamp01(phase / .13f)) *
                Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - phase) / .32f));
            float progress = Mathf.Clamp01(phase);
            progress *= .64f + .36f * progress;

            var origin = new Vector2(
                Mathf.Lerp(-.06f, .66f, Sample(meteor, 2)) * width,
                Mathf.Lerp(.30f, .50f, Sample(meteor, 3)) * height);
            var path = new Vector2(Mathf.Lerp(.30f, .56f, Sample(meteor, 4)) * width,
                Mathf.Lerp(.32f, .52f, Sample(meteor, 5)) * height);
            var direction = path.normalized;
            var side = new Vector2(-direction.y, direction.x);
            var head = origin + path * progress;
            float scale = Mathf.Lerp(.78f, 1.42f, Sample(meteor, 6));
            float span = Mathf.Min(width * .32f, height * .21f) * scale *
                Mathf.Lerp(.42f, 1f, Mathf.Min(1, phase * 4));
            var tail = head - direction * span;
            var bend = head - direction * span * .42f;
            var glow = new Color32(255, 108, 38, 0);
            var hot = WithAlpha(255, 120, 35, .64f * intensity);
            var warm = WithAlpha(255, 172, 69, .84f * intensity);
            var core = WithAlpha(255, 246, 191, intensity);
            var rim = WithAlpha(156, 47, 21, .71f * intensity);

            Ribbon(mesh, vertex, tail, bend, .2f, 4.4f * scale, glow, hot); vertex += 4;
            Ribbon(mesh, vertex, bend, head, 4.4f * scale, 6.0f * scale, hot, hot); vertex += 4;
            Ribbon(mesh, vertex, head, head + direction * 7 * scale, 6.0f * scale, 0, hot, glow); vertex += 4;
            Ribbon(mesh, vertex, tail, head, .2f, 2.8f * scale, glow, rim); vertex += 4;
            Ribbon(mesh, vertex, bend, head + direction * 2 * scale, .15f, 1.95f * scale, warm, core); vertex += 4;

            Ribbon(mesh, vertex, head + direction * 2 * scale, head + direction * 6 * scale,
                1.95f * scale, 0, core, warm); vertex += 4;

            for (int i = 0; i < 3; i++)
            {
                float offset = .30f + i * .21f;
                float scatter = Mathf.Sin(age * 5 + i * 2.2f) * (4 + i * 2) * scale;
                var ember = head - direction * span * offset + side * scatter;
                Ribbon(mesh, vertex, ember - direction * (5 + 2 * i) * scale, ember,
                    0, .70f * scale, glow, WithAlpha(255, 174, 76, intensity * (.72f - i * .13f)));
                vertex += 4;
            }
        }

        static Color32 WithAlpha(byte r, byte g, byte b, float alpha) => new Color32(r, g, b, (byte)(255 * alpha));

        static float Sample(int meteor, int channel)
        {
            unchecked
            {
                uint value = (uint)meteor * 1970177u + (uint)channel * 1001831u;
                value = (value ^ (value >> 16)) * 0x7feb352du;
                value = (value ^ (value >> 15)) * 0x846ca68bu;
                return ((value ^ (value >> 16)) & 65535) / 65535f;
            }
        }
    }
}
