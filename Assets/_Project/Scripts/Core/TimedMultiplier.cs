public sealed class TimedMultiplier
{
    float multiplier = 1f;
    float timeLeft;

    public float Value => timeLeft > 0f ? multiplier : 1f;
    public float TimeLeft => timeLeft > 0f ? timeLeft : 0f;
    public bool Active => timeLeft > 0f;

    public void Activate(float multiplier, float duration)
    {
        this.multiplier = multiplier;
        timeLeft = duration;
    }

    public void Tick(float dt)
    {
        if (timeLeft > 0f) timeLeft -= dt;
    }

    public void Cancel() { timeLeft = 0f; }
}
