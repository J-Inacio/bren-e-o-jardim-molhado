public sealed class DamageGate
{
    float invulnerable;
    float locked;

    public bool CanBeHit => invulnerable <= 0f && locked <= 0f;
    public bool IsInvulnerable => invulnerable > 0f || locked > 0f;

    public bool TryHit(float invulnerability)
    {
        if (!CanBeHit) return false;
        invulnerable = invulnerability;
        return true;
    }

    // Short lock so two hits at the same instant do not cost two lives.
    public void Lock(float seconds) { locked = seconds; }

    public void Tick(float dt)
    {
        if (invulnerable > 0f) invulnerable -= dt;
        if (locked > 0f) locked -= dt;
    }

    public void Reset() { invulnerable = 0f; locked = 0f; }
}
