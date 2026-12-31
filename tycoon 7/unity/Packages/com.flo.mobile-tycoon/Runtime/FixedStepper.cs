using System;

namespace MobileTycoon
{
    public sealed class FixedStepper
    {
        double accumulator;
        public float Interpolation => (float)(accumulator / TycoonSession.StepSeconds);

        public void Advance(float delta, bool paused, Action step)
        {
            if (paused) { accumulator = 0; return; }
            // Limit catch-up to eight ticks; background time is handled by the archive.
            accumulator = Math.Min(accumulator + delta, 8 * TycoonSession.StepSeconds);
            while (accumulator >= TycoonSession.StepSeconds)
            {
                step();
                accumulator -= TycoonSession.StepSeconds;
            }
        }
    }
}
