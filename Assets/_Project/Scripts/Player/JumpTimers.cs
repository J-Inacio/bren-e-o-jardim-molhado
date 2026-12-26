// Forgives jumps pressed slightly late at the edge or slightly early before landing.
public sealed class JumpTimers
{
    readonly float coyoteTime;
    readonly float bufferTime;
    float coyote;
    float buffer;

    public JumpTimers(float coyoteTime, float bufferTime)
    {
        this.coyoteTime = coyoteTime;
        this.bufferTime = bufferTime;
    }

    public float Coyote => coyote;
    public float Buffer => buffer;

    public void Tick(float dt, bool grounded, bool jumpPressed)
    {
        coyote = grounded ? coyoteTime : coyote - dt;
        buffer = jumpPressed ? bufferTime : buffer - dt;
    }

    public bool TryConsume(bool climbing)
    {
        if (buffer <= 0f || (coyote <= 0f && !climbing)) return false;
        buffer = 0f;
        coyote = 0f;
        return true;
    }

    public void Reset()
    {
        coyote = 0f;
        buffer = 0f;
    }
}
