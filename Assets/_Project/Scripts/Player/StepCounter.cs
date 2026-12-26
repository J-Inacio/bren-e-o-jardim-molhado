// The first step comes at half a stride so it is heard as soon as she starts walking.
public class StepCounter
{
    float progress = 0.5f;

    public void Reset() { progress = 0.5f; }

    public bool Tick(float distance, float stride)
    {
        if (distance <= 0f) return false;
        progress += distance / stride;
        if (progress < 1f) return false;
        progress %= 1f;
        return true;
    }
}
