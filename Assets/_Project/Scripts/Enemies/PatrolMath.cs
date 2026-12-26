public static class PatrolMath
{
    public static float Step(float x, ref int dir, float minX, float maxX, float speed, float dt, bool blockedAhead)
    {
        if (blockedAhead)
        {
            dir = -dir;
            return x;
        }
        x += dir * speed * dt;
        if (x >= maxX) { x = maxX; dir = -1; }
        else if (x <= minX) { x = minX; dir = 1; }
        return x;
    }
}
