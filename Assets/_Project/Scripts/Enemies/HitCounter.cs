public sealed class HitCounter
{
    readonly int maxHits;
    readonly float cooldown;
    float lastHit = float.NegativeInfinity;

    public int Left { get; private set; }
    public bool Dead => Left <= 0;

    public HitCounter(int maxHits, float cooldown)
    {
        this.maxHits = maxHits < 1 ? 1 : maxHits;
        this.cooldown = cooldown;
        Reset();
    }

    public bool TryHit(float now)
    {
        if (Dead || now - lastHit < cooldown) return false;
        lastHit = now;
        Left--;
        return true;
    }

    public void Reset()
    {
        Left = maxHits;
        lastHit = float.NegativeInfinity;
    }
}
