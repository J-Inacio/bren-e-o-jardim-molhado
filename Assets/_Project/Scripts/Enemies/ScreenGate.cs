using UnityEngine;

// Off-screen enemies stay still to save CPU.
public static class ScreenGate
{
    public static bool IsOnScreen(Camera cam, Vector3 worldPos, float margin = 0.15f)
    {
        if (cam == null) return true;   // With no camera, nobody gets frozen.
        Vector3 v = cam.WorldToViewportPoint(worldPos);
        return v.z > 0f && v.x > -margin && v.x < 1f + margin && v.y > -margin && v.y < 1f + margin;
    }
}
