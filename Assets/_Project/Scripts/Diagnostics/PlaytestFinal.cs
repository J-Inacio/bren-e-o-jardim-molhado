#if PLAYTEST_FINAL || UNITY_EDITOR
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Separate build so the ending can be tested without playing the whole game.
public class PlaytestFinal : MonoBehaviour
{
    const string Level = "Fase3";
    const float StartDistance = 16f;
    const float HeadStart = 0.3f;      // Standing still would not start the chase, so she has to walk first.

    static readonly float[] Gaps = { 0.15f, 0.6f, 2f, 0f };
    static readonly string[] Names = { "colado", "perto", "longe", "sem vilão" };

    int option = 1;
    bool waiting;
    float startX;
    string legend;
    GUIStyle style;
    PlayerController player;
    PlayerHealth health;
    ShadowStalker stalker;

    public int Option => option;

#if PLAYTEST_FINAL && !UNITY_EDITOR
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        var playtest = new GameObject("PlaytestFinal").AddComponent<PlaytestFinal>();
        DontDestroyOnLoad(playtest.gameObject);
        playtest.OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        string[] args = System.Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == "-bren-captura") playtest.StartCoroutine(playtest.CaptureAndQuit(args[i + 1]));
    }
#endif

    void Awake() { WriteLegend(); }
    void OnEnable() { SceneManager.sceneLoaded += OnSceneLoaded; }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Unbind();
    }

    void Unbind()
    {
        if (health != null) health.Respawned -= OnRespawned;
        player = null;
        health = null;
        stalker = null;
        waiting = false;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Unbind();
        if (scene.name == GameManager.FirstLevelScene) { SceneManager.LoadScene(Level); return; }
        if (scene.name != Level) return;
        player = FindFirstObjectByType<PlayerController>();
        stalker = FindFirstObjectByType<ShadowStalker>();
        var exit = FindFirstObjectByType<LevelExit>();
        var ending = FindFirstObjectByType<HouseEnding>();
        if (player == null || stalker == null || exit == null || ending == null)
        {
            Debug.LogError("PlaytestFinal: a fase 3 está sem a Bren, o vilão, a chegada ou a cena final.", this);
            Unbind();
            return;
        }
        var at = new Vector2(exit.transform.position.x - StartDistance, ending.transform.position.y + 0.45f);
        player.transform.position = at;
        player.GetComponent<Rigidbody2D>().position = at;
        health = player.GetComponent<PlayerHealth>();
        health.SetCheckpoint(at);
        health.Respawned += OnRespawned;
        foreach (ChaseTrigger t in FindObjectsByType<ChaseTrigger>(FindObjectsSortMode.None)) t.Disarm();
        Prepare();
    }

    // The triggers restart the chase on respawn, but here it must wait for her to walk again.
    void OnRespawned() { Prepare(); }

    void Prepare()
    {
        stalker.EndChase();
        startX = health.Checkpoint.x;
        waiting = Gaps[option] > 0f;
        if (waiting) stalker.Configure(1f, 1f, Gaps[option]);   // Same speed as hers, so the chosen distance holds until the lamp post.
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) Restart(0);
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) Restart(1);
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) Restart(2);
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) Restart(3);
            else if (kb.rKey.wasPressedThisFrame) Restart(option);
        }
        if (!waiting || player == null || player.transform.position.x < startX + HeadStart) return;
        waiting = false;
        stalker.BeginChase();
    }

    void Restart(int chosen)
    {
        GameManager game = GameManager.Instance;
        if (game == null || game.IsLoading) return;
        option = chosen;
        WriteLegend();
        game.Stats.Reset();
        game.CompleteLevel(Level);
    }

    void WriteLegend()
    {
        legend = "PLAYTEST DO FINAL    vilão: " + Names[option] + "\n1 colado    2 perto    3 longe    4 sem vilão    R repetir    Enter pula a cena";
    }

    void OnGUI()
    {
        if (style == null) style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.LowerCenter };
        style.fontSize = Mathf.Max(12, Screen.height / 40);
        GUI.Label(new Rect(0f, 0f, Screen.width, Screen.height * 0.86f), legend, style);
    }

    IEnumerator CaptureAndQuit(string file)
    {
        Application.runInBackground = true;
        yield return new WaitForSecondsRealtime(3f);
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        ScreenCapture.CaptureScreenshot(file);
        yield return new WaitForSecondsRealtime(1f);
        Application.Quit();
    }
}
#endif
