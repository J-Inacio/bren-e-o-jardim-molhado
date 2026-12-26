using UnityEngine;

public static class PerformanceProfile
{
    const string Key = "perf.light";

    public static bool Light { get; private set; }

    // Resets static state even when Domain Reload is off in the Editor.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        Light = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Detect()
    {
        int choice = PlayerPrefs.GetInt(Key, -1);
        bool weak = IsWeak(SystemInfo.systemMemorySize,
                           SystemInfo.graphicsMemorySize,
                           SystemInfo.processorCount);
        Light = Resolve(choice, weak);

        QualitySettings.vSyncCount = 1;        // Without a cap the GPU runs at 100%.
        Application.targetFrameRate = 60;
        Application.runInBackground = false;

        Debug.Log($"SO: {SystemInfo.operatingSystem} | GPU: {SystemInfo.graphicsDeviceName} | leve: {Light}");
    }

    // Kept apart from Unity calls so it can be tested in EditMode.
    public static bool IsWeak(int systemMemoryMB, int graphicsMemoryMB, int processorCount)
    {
        return systemMemoryMB <= 4096
            || graphicsMemoryMB <= 1024
            || processorCount <= 2;
    }

    public static bool Resolve(int choice, bool weak)
    {
        return choice == -1 ? weak : choice == 1;
    }

    public static void Choose(bool light)
    {
        Light = light;
        PlayerPrefs.SetInt(Key, light ? 1 : 0);
    }
}
