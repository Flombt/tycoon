using System;

namespace MobileTycoon.Park
{
    // A drive known to the instant before it starts: distance as a function of time, with real
    // acceleration and braking. The rules and the picture read the same one.
    public sealed class Course
    {
        const float Grain = .2f;
        readonly float[] speed, clock;
        readonly float grain;
        public Line Line { get; }
        public float Seconds => clock[clock.Length - 1];

        public Course(Line line, Func<float, float> cap, float first, float last, float pull, float brake)
        {
            Line = line;
            int n = Math.Max(3, (int)MathF.Ceiling(line.Length / Grain) + 1);
            grain = line.Length / (n - 1);
            speed = new float[n];
            clock = new float[n];
            for (int i = 0; i < n; i++) speed[i] = cap(i * grain);
            speed[0] = MathF.Min(speed[0], first);
            speed[n - 1] = MathF.Min(speed[n - 1], last);
            for (int i = 1; i < n; i++) speed[i] = MathF.Min(speed[i], MathF.Sqrt(speed[i - 1] * speed[i - 1] + 2 * pull * grain));
            for (int i = n - 2; i >= 0; i--) speed[i] = MathF.Min(speed[i], MathF.Sqrt(speed[i + 1] * speed[i + 1] + 2 * brake * grain));
            for (int i = 1; i < n; i++) clock[i] = clock[i - 1] + 2 * grain / MathF.Max(.05f, speed[i] + speed[i - 1]);
        }

        public float At(float seconds)
        {
            if (seconds <= 0) return 0;
            if (seconds >= Seconds) return Line.Length;
            int i = Array.BinarySearch(clock, seconds);
            if (i >= 0) return i * grain;
            i = ~i;
            float t = seconds - clock[i - 1], a = (speed[i] * speed[i] - speed[i - 1] * speed[i - 1]) / (2 * grain);
            return (i - 1) * grain + MathF.Min(grain, speed[i - 1] * t + .5f * a * t * t);
        }
    }
}
