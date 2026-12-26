using UnityEngine;

// Survives scene changes, so it holds only plain data, never level objects.
[DefaultExecutionOrder(-100)]   // Must exist before the HUD, health and items.
public class GameManager : MonoBehaviour
{
    public const string MenuScene = "Menu";
    public const string FirstLevelScene = "Fase1";
    public const string EndScene = "Fim";

    public static GameManager Instance { get; private set; }

    public PlayerStats Stats { get; } = new PlayerStats();

    SceneFader fader;

    public bool IsLoading => fader != null && fader.IsLoading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance = null; }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);   // Returning to the menu must not create a second manager.
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        var faderGo = new GameObject("SceneFader");
        faderGo.transform.SetParent(transform, false);
        fader = faderGo.AddComponent<SceneFader>();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void NewGame()
    {
        if (IsLoading) return;
        Stats.Reset();
        fader.Load(FirstLevelScene);
    }

    public void CompleteLevel(string nextScene)
    {
        if (nextScene == EndScene) Stats.Finish();
        fader.Load(nextScene);
    }

    // The clock stops here because the ending scene still has to play.
    public void StopClock() { Stats.Finish(); }

    public void GameOver()
    {
        if (IsLoading) return;
        fader.Load(EndScene);
    }

    public void LoadMenu()
    {
        fader.Load(MenuScene);
    }

    public void Quit()
    {
        Time.timeScale = 1f;
        Application.Quit();
    }
}
