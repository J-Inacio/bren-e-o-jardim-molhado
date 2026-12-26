// Kept free of Unity so it can be tested.
public class DrainEmerge
{
    public enum Phase { Hidden, Emerging, Out }

    float left;

    public Phase Current { get; private set; }
    public float OutTime { get; private set; }

    public void Reset()
    {
        Current = Phase.Hidden;
        left = 0f;
        OutTime = 0f;
    }

    public bool TryStart(float distance, float trigger, float duration)
    {
        if (Current != Phase.Hidden || distance < trigger) return false;
        left = duration;
        Current = duration > 0f ? Phase.Emerging : Phase.Out;
        return true;
    }

    public void Tick(float dt)
    {
        if (Current == Phase.Out) OutTime += dt;
        if (Current != Phase.Emerging) return;
        left -= dt;
        if (left <= 0f) Current = Phase.Out;
    }
}
