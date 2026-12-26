using System;

// Kept free of Unity so it can be tested.
public class LilyPadMotion
{
    public enum Phase { Floating, Sinking, Under, Rising }

    public const float SinkAfter = 1.6f, WarnAfter = 0.9f;
    const float Stiffness = 55f, Damping = 3.2f;
    const float RiddenDip = 0.1f;
    const float MaxDip = 0.33f, MaxRise = 0.2f;              // While swaying it must never reach the water that hurts.
    const float SinkSpeed = 1.1f, RiseSpeed = 1.2f, Bottom = 1f, UnderSeconds = 1f;
    const float ImpactShare = 0.08f, MaxKick = 1.6f;

    float speed, load, wait;

    public float Offset { get; private set; }
    public Phase State { get; private set; } = Phase.Floating;
    // Shakes to warn that it is about to sink.
    public bool Warning => State == Phase.Floating && load >= WarnAfter;
    public bool Solid => State == Phase.Floating || (State == Phase.Sinking && Offset > -0.7f);
    public bool AtRest => State == Phase.Floating && load == 0f && Offset == 0f && speed == 0f;

    public void Push(float impactSpeed)
    {
        if (State == Phase.Floating) speed -= Math.Min(MaxKick, Math.Abs(impactSpeed) * ImpactShare);
    }

    public void Tick(float dt, bool ridden)
    {
        switch (State)
        {
            case Phase.Floating: Float(dt, ridden); break;
            case Phase.Sinking:
                Offset -= SinkSpeed * dt;
                if (Offset <= -Bottom) { Offset = -Bottom; wait = UnderSeconds; State = Phase.Under; }
                break;
            case Phase.Under:
                wait -= dt;
                if (wait <= 0f) State = Phase.Rising;
                break;
            case Phase.Rising:
                Offset += RiseSpeed * dt;
                if (Offset >= 0f) { Offset = 0f; speed = 0.5f; load = 0f; State = Phase.Floating; }
                break;
        }
    }

    void Float(float dt, bool ridden)
    {
        load = ridden ? load + dt : Math.Max(0f, load - dt);
        if (load >= SinkAfter) { speed = 0f; State = Phase.Sinking; return; }

        float target = ridden ? -RiddenDip : 0f;
        speed += ((target - Offset) * Stiffness - speed * Damping) * dt;
        Offset += speed * dt;
        if (Offset < -MaxDip) { Offset = -MaxDip; speed = Math.Max(0f, speed); }
        if (Offset > MaxRise) { Offset = MaxRise; speed = Math.Min(0f, speed); }
        if (!ridden && Math.Abs(Offset) < 0.004f && Math.Abs(speed) < 0.03f) { Offset = 0f; speed = 0f; }
    }
}