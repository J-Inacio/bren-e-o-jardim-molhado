using System;

public sealed class PlayerStats
{
    public const int MaxLives = 3;
    public const int StartLives = 3;

    public int Lives { get; private set; } = StartLives;
    public int Fireflies { get; private set; }
    public int LevelFireflies { get; private set; }
    public int LevelTotal { get; private set; }
    public float PlaySeconds { get; private set; }

    public bool Finished { get; private set; }

    public event Action Changed;

    public void Reset()
    {
        Lives = StartLives;
        Fireflies = 0;
        LevelFireflies = 0;
        PlaySeconds = 0f;
        Finished = false;
        Changed?.Invoke();
    }

    public void StartLevel(int fireflyTotal)
    {
        LevelTotal = fireflyTotal;
        LevelFireflies = 0;
        Changed?.Invoke();
    }

    public void AddTime(float seconds) { if (!Finished) PlaySeconds += seconds; }

    public void Finish() { Finished = true; }

    public bool AddLife()
    {
        if (Lives >= MaxLives) return false;
        Lives++;
        Changed?.Invoke();
        return true;
    }

    public bool LoseLife()
    {
        if (Lives > 0) Lives--;
        Changed?.Invoke();
        return Lives > 0;
    }

    public void AddFirefly()
    {
        Fireflies++;
        LevelFireflies++;
        Changed?.Invoke();
    }
}
