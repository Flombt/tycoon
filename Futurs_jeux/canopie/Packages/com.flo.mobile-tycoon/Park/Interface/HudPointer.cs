namespace MobileTycoon.Park
{
    // One threshold for every press: past it the gesture is a scroll and nothing is bought.
    public static class HudPointer
    {
        public const int Threshold = 8;
        public static bool Moved(float dx, float dy) => dx * dx + dy * dy > Threshold * Threshold;
    }
}
