using UnityEngine;

public static class BackdropBlendMath
{
    // The second one is fully visible before the first starts to fade, so the camera color never leaks through.
    public static void Fade(float t, out float first, out float second)
    {
        second = Mathf.Clamp01(t * 2f);
        first = Mathf.Clamp01(2f - t * 2f);
    }

    public static Color Tint(float x, Color start, Color middle, Color end, float startX, float middleX, float endX)
    {
        return x < middleX
            ? Color.Lerp(start, middle, Mathf.InverseLerp(startX, middleX, x))
            : Color.Lerp(middle, end, Mathf.InverseLerp(middleX, endX, x));
    }
}
