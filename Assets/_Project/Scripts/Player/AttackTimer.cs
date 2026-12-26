public sealed class AttackTimer
{
    readonly float activeTime, cooldown;
    float active, wait;

    public AttackTimer(float activeTime, float cooldown)
    {
        this.activeTime = activeTime;
        this.cooldown = cooldown < activeTime ? activeTime : cooldown;
    }

    public bool Active => active > 0f;

    public bool TryStart()
    {
        if (wait > 0f) return false;
        active = activeTime;
        wait = cooldown;
        return true;
    }

    public void Tick(float dt)
    {
        if (active > 0f) active -= dt;
        if (wait > 0f) wait -= dt;
    }

    public void Reset() { active = 0f; wait = 0f; }
}
