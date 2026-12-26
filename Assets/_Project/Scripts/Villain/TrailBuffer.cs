using UnityEngine;

public struct TrailSample
{
    public Vector2 position;
    public bool facingLeft;
    public int animState;
    public float cost;
}

// Steps backwards are dropped so the villain goes straight after her instead of repeating the back and forth.
public class TrailBuffer
{
    public const int MaxSamples = 4096;   // Hard limit: the queue must never grow without control.
    public const float BackTolerance = 0.05f;

    readonly TrailSample[] buffer = new TrailSample[MaxSamples];   // Fixed ring so nothing is reallocated during the chase.
    int head, count;
    float headSpent;
    bool hasCurrent;
    float frontier;
    bool hasFrontier;

    public float Gap { get; private set; }
    public TrailSample Current { get; private set; }
    public int Count => count;

    public void Clear() { head = count = 0; headSpent = 0f; Gap = 0f; Current = default; hasCurrent = false; hasFrontier = false; }

    public void StartAt(float x) { frontier = x; hasFrontier = true; }

    public TrailSample At(int i) => buffer[(head + i) % MaxSamples];

    public void Record(TrailSample s)
    {
        if (s.cost <= 0f) return;
        if (hasFrontier && s.position.x < frontier - BackTolerance) return;
        if (!hasFrontier || s.position.x > frontier) { frontier = s.position.x; hasFrontier = true; }
        if (!hasCurrent) { Current = s; hasCurrent = true; }

        if (count >= MaxSamples)
        {
            Gap -= buffer[head].cost - headSpent;
            headSpent = 0f;
            Current = buffer[head];
            head = (head + 1) % MaxSamples;
            count--;
        }
        buffer[(head + count) % MaxSamples] = s;
        count++;
        Gap += s.cost;
    }

    public void Advance(float seconds)
    {
        while (count > 0 && seconds > 0f)
        {
            TrailSample first = buffer[head];
            float left = first.cost - headSpent;
            if (seconds < left) { headSpent += seconds; Gap -= seconds; return; }
            seconds -= left;
            Gap -= left;
            headSpent = 0f;
            Current = first;
            head = (head + 1) % MaxSamples;
            count--;
        }
        if (count == 0) Gap = 0f;
    }
}
