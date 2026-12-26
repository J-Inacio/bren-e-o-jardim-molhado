using UnityEngine;

// Kept out of MonoBehaviour so it can be tested in EditMode.
public static class AudioMath
{
    public const float SafeGap = 3.5f;
    public const float CloseGap = 0.5f;
    public const float ArrivalTension = 0.45f;

    public const int MaxVolume = 10;

    // Squared because the ear perceives the steps as more even.
    public static float Gain(int level)
    {
        float t = Mathf.Clamp01(level / (float)MaxVolume);
        return t * t;
    }

    public static float Danger(float gap) => Mathf.Clamp01((SafeGap - gap) / (SafeGap - CloseGap));

    // Never below the floor, so his arrival is already scary.
    public static float Tension(float gap) => Mathf.Max(Danger(gap), ArrivalTension);

    public static float BeatsPerSecond(float tension) => (70f + 80f * Mathf.Clamp01(tension)) / 60f;

    public static float BeatPulse(float phase)
    {
        float p = phase - Mathf.Floor(phase);
        return p < 0.25f ? 1f - p * 4f : 0f;
    }

    public static float VignetteAlpha(float tension, float pulse) => Mathf.Clamp01(tension * (0.55f + 0.25f * pulse));
}
