using UnityEngine;

// Kept apart from Cinemachine so it can be tested.
public static class CameraBoundsMath
{
    public static float Clamp(float x, float halfWidth, float min, float max)
    {
        float lo = min + halfWidth, hi = max - halfWidth;
        return lo > hi ? (min + max) * 0.5f : Mathf.Clamp(x, lo, hi);
    }
}
