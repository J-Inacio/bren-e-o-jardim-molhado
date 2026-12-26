public sealed class FrogHop
{
    public enum Pose { Idle, Puff, Crouch, Rise, Fall }

    const float CrouchTime = 0.15f;   // Crouches before jumping to warn the player.

    readonly float minX, maxX, distance, height, hopTime, wait;
    float timer, fromX, toX;

    public float X { get; private set; }
    public float Height { get; private set; }
    public int Dir { get; private set; } = 1;
    public bool Airborne { get; private set; }
    public Pose CurrentPose
    {
        get
        {
            if (Airborne) return timer < hopTime * 0.5f ? Pose.Rise : Pose.Fall;
            if (timer >= wait - CrouchTime) return Pose.Crouch;
            return timer >= wait * 0.3f ? Pose.Puff : Pose.Idle;
        }
    }
    public float NextLandingX => X + Dir * distance;

    public FrogHop(float homeX, float patrol, float distance = 1.5f, float height = 1.2f, float hopTime = 0.55f, float wait = 0.8f)
    {
        minX = homeX - patrol;
        maxX = homeX + patrol;
        this.distance = distance;
        this.height = height;
        this.hopTime = hopTime;
        this.wait = wait;
        Reset(homeX);
    }

    public void Reset(float x)
    {
        X = x;
        Height = 0f;
        Dir = 1;
        Airborne = false;
        timer = 0f;
    }

    public void Knock(float dx)
    {
        float x = X + dx;
        x = x > maxX ? maxX : x < minX ? minX : x;
        dx = x - X;
        X = x;
        if (Airborne) { fromX += dx; toX += dx; }
        timer = Airborne ? timer : 0f;   // Restarts the wait so the hit stuns it for an instant.
    }

    public void Tick(float dt, bool landingHasGround)
    {
        timer += dt;
        if (!Airborne)
        {
            if (timer < wait) return;
            float target = NextLandingX;
            if (target > maxX + 0.001f || target < minX - 0.001f || !landingHasGround)
            {
                Dir = -Dir;
                timer = wait * 0.5f;
                return;
            }
            Airborne = true;
            fromX = X;
            toX = target;
            timer = 0f;
            return;
        }

        float t = timer >= hopTime ? 1f : timer / hopTime;
        X = fromX + (toX - fromX) * t;
        Height = 4f * height * t * (1f - t);
        if (t < 1f) return;
        Airborne = false;
        Height = 0f;
        timer = 0f;
    }
}
