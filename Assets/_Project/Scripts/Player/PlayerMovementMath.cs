using System;

// Kept free of MonoBehaviour so it can be tested in EditMode.
public static class PlayerMovementMath
{
    public static float Approach(float current, float target, float maxDelta)
    {
        if (Math.Abs(target - current) <= maxDelta) return target;
        return current + Math.Sign(target - current) * maxDelta;
    }

    public static float GravityScale(float velocityY, bool climbing, float baseScale, float fallMultiplier)
    {
        if (climbing) return 0f;
        return velocityY < 0f ? baseScale * fallMultiplier : baseScale;
    }

    public static float CutJump(float velocityY, float factor)
    {
        return velocityY > 0f ? velocityY * factor : velocityY;
    }

    public static float ClampFall(float velocityY, float maxFallSpeed)
    {
        return Math.Max(velocityY, -maxFallSpeed);
    }

    public static float MudMultiplier(bool inMud, bool galoshes, float mudFactor) => inMud && !galoshes ? mudFactor : 1f;

    public static bool IsGliding(bool jumpHeld, bool grounded, bool climbing, float velocityY)
    {
        return jumpHeld && !grounded && !climbing && velocityY <= 0f;
    }

    // Opens once per jump: reopening it with quick taps used to slow the fall forever.
    public static float GlideLeft(float left, float max, bool gliding, bool grounded, bool climbing, float dt)
    {
        if (grounded || climbing) return max;
        if (gliding) return Math.Max(0f, left - dt);
        return left < max ? 0f : left;
    }

    // On the ladder there is no attack, so climbing wins.
    public static PlayerState PickState(bool climbing, bool grounded, float vx, float vy, bool gliding = false, bool attacking = false)
    {
        if (climbing) return PlayerState.Climb;
        if (attacking) return PlayerState.Attack;
        if (gliding) return PlayerState.Glide;
        if (!grounded) return vy > 0f ? PlayerState.Jump : PlayerState.Fall;
        return Math.Abs(vx) < 0.1f ? PlayerState.Idle : PlayerState.Walk;
    }
}
