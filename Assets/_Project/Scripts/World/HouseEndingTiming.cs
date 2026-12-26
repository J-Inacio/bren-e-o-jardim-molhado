using UnityEngine;

// Kept free of Unity so it can be tested.
public static class HouseEndingTiming
{
    public const float GrowSeconds = 0.72f;
    public const float FastGrowSeconds = 0.25f;
    public const float LatestArrival = 3.1f;

    public static float Arrival(float gap, float inside) => Mathf.Clamp(gap - inside, 0f, LatestArrival);

    public static float RunRate(float gap, float inside) => Mathf.Max(1f, (gap - inside) / LatestArrival);

    public static float Grow(float arrival) => Mathf.Clamp(arrival, FastGrowSeconds, GrowSeconds);

    public static bool BubbleStarts(float time, bool doorClosed, float arrival) => doorClosed || time >= arrival - Grow(arrival);

    public static int Frame(float time, float step, int count) => Mathf.Clamp((int)(time / step), 0, count - 1);
}
