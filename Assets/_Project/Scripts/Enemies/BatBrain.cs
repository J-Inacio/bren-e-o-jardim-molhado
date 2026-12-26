using System;
using UnityEngine;

public sealed class BatBrain
{
    public enum Phase { Patrol, Dive, Return }

    readonly Vector2 home;
    readonly float range, amplitude, diveReach, maxDiveHeight, diveSpeed, riseSpeed, cooldown;
    float phase, depth, targetDepth, cool;
    Vector2 patrolPos;

    public Phase Current { get; private set; } = Phase.Patrol;
    public Vector2 Position => new Vector2(patrolPos.x, patrolPos.y - depth);

    public BatBrain(Vector2 home, float range = 2.5f, float amplitude = 0.5f, float diveReach = 0.8f,
                    float maxDiveHeight = 6f, float diveSpeed = 8f, float riseSpeed = 3f, float cooldown = 1.2f)
    {
        this.home = home;
        this.range = range;
        this.amplitude = amplitude;
        this.diveReach = diveReach;
        this.maxDiveHeight = maxDiveHeight;
        this.diveSpeed = diveSpeed;
        this.riseSpeed = riseSpeed;
        this.cooldown = cooldown;
        patrolPos = home;
    }

    public void Tick(float dt, Vector2 player)
    {
        switch (Current)
        {
            case Phase.Patrol:
                phase += dt;
                cool -= dt;
                patrolPos = new Vector2(home.x + range * (float)Math.Sin(phase * 0.8f),
                                        home.y + amplitude * (float)Math.Sin(phase * 2f));
                float below = patrolPos.y - player.y;
                if (cool <= 0f && Math.Abs(player.x - patrolPos.x) < diveReach && below > 0.8f && below < maxDiveHeight)
                {
                    Current = Phase.Dive;
                    targetDepth = below - 0.2f;
                }
                break;
            case Phase.Dive:
                depth += diveSpeed * dt;
                if (depth >= targetDepth) { depth = targetDepth; Current = Phase.Return; }
                break;
            case Phase.Return:
                depth -= riseSpeed * dt;
                if (depth <= 0f) { depth = 0f; Current = Phase.Patrol; cool = cooldown; }
                break;
        }
    }
}
