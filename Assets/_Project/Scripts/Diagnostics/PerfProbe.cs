#if DEVELOPMENT_BUILD || BREN_SONDA
using System;
using System.Collections;
using System.IO;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public class PerfProbe : MonoBehaviour
{
    const int MaxFrames = 20000;
    const int SettleFrames = 90;

    string folder;
    readonly StringBuilder report = new StringBuilder();

    // Preallocated: measuring must not allocate.
    readonly float[] frameMs = new float[MaxFrames];
    readonly float[] cpuMs = new float[MaxFrames];
    readonly float[] gpuMs = new float[MaxFrames];
    readonly FrameTiming[] timing = new FrameTiming[1];
    readonly long[] gcBytes = new long[MaxFrames];
    readonly long[] batches = new long[MaxFrames];
    int count, skip, maxParticles, maxLights;
    bool measuring;

    ProfilerRecorder cpuRec, gcRec, batchRec, memRec;
    ParticleSystem[] systems = Array.Empty<ParticleSystem>();
    Light2D[] lights = Array.Empty<Light2D>();

    Keyboard kb;
    KeyboardState keys;
    Rigidbody2D rb;
    float[] hazards = Array.Empty<float>();
    int groundMask, holdJumpUntil, botStep;
    bool botOn;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] != "-bren-sonda") continue;
            var go = new GameObject("SondaDeDesempenho");
            DontDestroyOnLoad(go);
            go.AddComponent<PerfProbe>().folder = args[i + 1];
            return;
        }
    }

    void Start()
    {
        Directory.CreateDirectory(folder);
        Application.runInBackground = true;
        // With vSync the frame time includes waiting for the monitor; this frees the frames to measure the real cost.
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-bren-livre") >= 0)
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
        }
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        kb = InputSystem.AddDevice<Keyboard>("TecladoDaSonda");
        groundMask = 1 << LayerMask.NameToLayer("Ground");
        cpuRec = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "CPU Main Thread Frame Time");
        gcRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        batchRec = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        memRec = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
        report.AppendLine($"Sonda {DateTime.Now:yyyy-MM-dd HH:mm} | {SystemInfo.operatingSystem} | {SystemInfo.processorType} x{SystemInfo.processorCount} | {SystemInfo.systemMemorySize} MB | {SystemInfo.graphicsDeviceName} ({SystemInfo.graphicsMemorySize} MB)");
        report.AppendLine($"Perfil leve: {PerformanceProfile.Light} | Tela {Screen.width}x{Screen.height} | vSync {QualitySettings.vSyncCount}");
        report.AppendLine($"Contadores válidos: cpu={cpuRec.Valid} gc={gcRec.Valid} batches={batchRec.Valid} mem={memRec.Valid}");
        StartCoroutine(Run());
    }

    void OnDestroy()
    {
        cpuRec.Dispose();
        gcRec.Dispose();
        batchRec.Dispose();
        memRec.Dispose();
    }

    // The parts do not depend on each other, so they can run in separate processes.
    IEnumerator Run()
    {
        string part = Argument("-bren-parte");
        yield return Wait(2f);
        if (Wants(part, "menu"))
        {
            yield return Capture("01_menu");
            yield return Measure("Menu, parado", 4f, false);
            yield return Isolate();
        }
        if (Wants(part, "fase1"))
        {
            GameManager.Instance.NewGame();
            yield return Arrive("Fase1");
            yield return Wait(1.5f);
            yield return Capture("02_fase1");
            yield return Measure("Fase1, parada (robô desligado)", 4f, false);
            yield return Measure("Fase1, robô do início ao fim", 90f);
        }
        if (Wants(part, "fase2"))
        {
            yield return Next("Fase2");
            yield return Wait(1f);
            yield return Capture("03_fase2");
            yield return Measure("Fase2, robô do início", 40f);
            yield return GoToChase();
            yield return Measure("Fase2, perseguição", 4f);
            yield return Capture("05_perseguicao");
            yield return Measure("Fase2, perseguição (cont.)", 40f);
        }
        if (Wants(part, "fase3"))
        {
            yield return Next("Fase3");
            yield return Wait(1f);
            yield return Capture("04_fase3");
            yield return Measure("Fase3, robô do início", 40f);
            yield return GoToChase();
            yield return Measure("Fase3, perseguição final", 60f);
            yield return Capture("06_perseguicao_final");
        }
        if (Wants(part, "final"))
        {
            yield return Next("Fase3");
            yield return Wait(1f);
            Vector3 lamp = Object.FindFirstObjectByType<LevelExit>().transform.position;
            rb.position = rb.transform.position = new Vector2(lamp.x - 8f, Object.FindFirstObjectByType<HouseEnding>().transform.position.y + 0.45f);
            yield return Measure("Fase3, cena final na casa", 15f);
        }
        if (part == "telas") yield return Screens();
        if (Wants(part, "vazamento")) yield return LeakTest();

        report.AppendLine($"Build: {DirectorySize(Path.GetDirectoryName(Application.dataPath)) / 1048576f:F0} MB na pasta do jogo");
        File.WriteAllText(Path.Combine(folder, "sonda.txt"), report.ToString());
        Application.Quit();
    }

    static bool Wants(string part, string name) => part == null || part == name;

    static string Argument(string key)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == key) return args[i + 1];
        return null;
    }

    static IEnumerator Wait(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < end) yield return null;
    }


    IEnumerator Isolate()
    {
        var es = Object.FindFirstObjectByType<UnityEngine.EventSystems.EventSystem>();
        if (es != null) es.gameObject.SetActive(false);
        yield return Measure("Menu sem EventSystem", 3f, false);
        if (AudioManager.Instance != null) AudioManager.Instance.enabled = false;
        yield return Measure("Menu sem EventSystem e sem AudioManager", 3f, false);
        var canvas = Object.FindFirstObjectByType<Canvas>();
        if (canvas != null) canvas.gameObject.SetActive(false);
        yield return Measure("Menu sem EventSystem, áudio e Canvas", 3f, false);
        Camera cam = Camera.main;
        if (cam != null) cam.enabled = false;
        yield return Measure("Menu sem nada (câmera desligada)", 3f, false);
        if (cam != null) cam.enabled = true;
        if (canvas != null) canvas.gameObject.SetActive(true);
        if (AudioManager.Instance != null) AudioManager.Instance.enabled = true;
        if (es != null) es.gameObject.SetActive(true);
    }
    IEnumerator Next(string scene)
    {
        while (GameManager.Instance.IsLoading) yield return null;
        if (SceneManager.GetActiveScene().name != scene) GameManager.Instance.CompleteLevel(scene);
        yield return Arrive(scene);
    }

    IEnumerator Arrive(string scene)
    {
        while (SceneManager.GetActiveScene().name != scene || GameManager.Instance.IsLoading) yield return null;
        yield return null;
        var player = Object.FindFirstObjectByType<PlayerController>();
        rb = player != null ? player.GetComponent<Rigidbody2D>() : null;
        if (rb != null) rb.GetComponent<PlayerHealth>().HandlesDeath = false;
        var list = new System.Collections.Generic.List<float>();
        foreach (Hazard h in Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None))
            if (h.name == "LesmaDePoca") list.Add(h.transform.position.x);
            else if (h.name == "Espinhos") list.Add(h.GetComponent<Collider2D>().bounds.min.x + 1.5f);
        hazards = list.ToArray();
        systems = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None);
        lights = Object.FindObjectsByType<Light2D>(FindObjectsSortMode.None);
        skip = SettleFrames;
    }

    IEnumerator Capture(string name)
    {
        skip = SettleFrames;
        ScreenCapture.CaptureScreenshot(Path.Combine(folder, name + ".png"));
        yield return null;
        yield return null;
    }

    IEnumerator Screens()
    {
        yield return Capture("1_menu");
        GameManager.Instance.NewGame();
        yield return Arrive("Fase1");
        botOn = true;
        yield return Wait(2.5f);
        botOn = false;
        ReleaseAll();
        yield return Capture("2_fase1");
        yield return Tap(Key.Escape);
        yield return Wait(0.5f);
        yield return Capture("3_pausa");
        yield return Tap(Key.Escape);

        yield return Next("Fase2");
        yield return GoToChase();
        botOn = true;
        yield return Wait(5.5f);
        yield return Capture("4_fase2");
        botOn = false;
        ReleaseAll();
        PlayerHealth health = rb.GetComponent<PlayerHealth>();
        health.HandlesDeath = true;
        health.TakeHit(true);
        yield return Wait(1.5f);
        yield return Capture("5_morte");

        yield return Next("Fase3");
        var ending = Object.FindFirstObjectByType<HouseEnding>();
        rb.position = rb.transform.position = new Vector2(ending.transform.position.x - 9f, ending.transform.position.y + 0.45f);
        yield return Wait(1.5f);
        botOn = true;
        while (!ending.IsPlaying) yield return null;
        botOn = false;
        ReleaseAll();
        yield return Wait(4f);
        yield return Capture("6_final");
        yield return Arrive("Fim");
        yield return Wait(2f);
        yield return Capture("7_resultado");
        yield return Wait(0.5f);
    }

    IEnumerator Tap(Key key)
    {
        InputSystem.QueueStateEvent(kb, new KeyboardState(key));
        yield return null;
        yield return null;
        ReleaseAll();
        yield return null;
    }

    IEnumerator GoToChase()
    {
        ChaseTrigger first = null;
        foreach (ChaseTrigger t in Object.FindObjectsByType<ChaseTrigger>(FindObjectsSortMode.None))
            if (first == null || t.transform.position.x < first.transform.position.x) first = t;
        if (first == null || rb == null) yield break;
        Vector2 at = new Vector2(first.transform.position.x - 2f, first.transform.position.y - 3.5f);
        rb.position = at;
        rb.linearVelocity = Vector2.zero;
        rb.transform.position = at;
        skip = 10;
        yield return null;
    }

    IEnumerator Measure(string label, float seconds, bool bot = true)
    {
        count = 0;
        maxParticles = maxLights = 0;
        measuring = true;
        botOn = bot;
        float end = Time.realtimeSinceStartup + seconds;
        Scene scene = SceneManager.GetActiveScene();   // Comparing the scene struct does not allocate; reading its name does.
        while (Time.realtimeSinceStartup < end && SceneManager.GetActiveScene() == scene && !GameManager.Instance.IsLoading)
            yield return null;
        measuring = false;
        botOn = false;
        ReleaseAll();
        if (GameManager.Instance.IsLoading)
        {
            while (GameManager.Instance.IsLoading) yield return null;
            yield return Arrive(SceneManager.GetActiveScene().name);
        }
        Summarize(label);
    }

    void Update()
    {
        if (botOn)
        {
            Bot();
            if (GameManager.Instance.Stats.Lives == 1) GameManager.Instance.Stats.AddLife();   // With no lives left the measurement would end up on the result screen.
        }
        FrameTimingManager.CaptureFrameTimings();
        if (!measuring) return;
        if (skip > 0) { skip--; return; }
        if (count == MaxFrames) return;
        frameMs[count] = Time.unscaledDeltaTime * 1000f;
        cpuMs[count] = cpuRec.Valid ? cpuRec.LastValue * 1e-6f : 0f;
        gpuMs[count] = FrameTimingManager.GetLatestTimings(1, timing) > 0 ? (float)timing[0].gpuFrameTime : 0f;
        gcBytes[count] = gcRec.Valid ? gcRec.LastValue : 0;
        batches[count] = batchRec.Valid ? batchRec.LastValue : 0;
        count++;
        if ((count & 15) == 0)
        {
            int alive = 0;
            for (int i = 0; i < systems.Length; i++) if (systems[i] != null) alive += systems[i].particleCount;
            if (alive > maxParticles) maxParticles = alive;
            int on = 0;
            for (int i = 0; i < lights.Length; i++) if (lights[i] != null && lights[i].isActiveAndEnabled) on++;
            if (on > maxLights) maxLights = on;
        }
    }

    void Summarize(string label)
    {
        if (count == 0) { report.AppendLine($"{label}: sem amostras"); return; }
        float[] f = new float[count];
        Array.Copy(frameMs, f, count);
        Array.Sort(f);
        float[] c = new float[count];
        Array.Copy(cpuMs, c, count);
        Array.Sort(c);
        float[] g = new float[count];
        Array.Copy(gpuMs, g, count);
        Array.Sort(g);
        long[] b = new long[count];
        Array.Copy(batches, b, count);
        Array.Sort(b);
        long gcMax = 0, gcTotal = 0, batchMax = 0;
        int gcFrames = 0;
        for (int i = 0; i < count; i++)
        {
            if (gcBytes[i] > 0) { gcFrames++; gcTotal += gcBytes[i]; }
            if (gcBytes[i] > gcMax) gcMax = gcBytes[i];
            if (batches[i] > batchMax) batchMax = batches[i];
        }
        report.AppendLine($"{label}: {count} quadros | intervalo médio {Avg(f):F2} ms, p99 {f[(int)(count * 0.99f)]:F2}, pior {f[count - 1]:F2}" +
                          $" | CPU principal média {Avg(c):F2} ms, p99 {c[(int)(count * 0.99f)]:F2}, pior {c[count - 1]:F2}" +
                          $" | vídeo{(QualitySettings.vSyncCount > 0 ? " (com espera do monitor)" : "")} média {Avg(g):F2} ms, p99 {g[(int)(count * 0.99f)]:F2}, pior {g[count - 1]:F2}" +
                          $" | GC: {gcFrames} quadros com alocação, {gcTotal} B no total, pior {gcMax} B" +
                          $" | batches mediana {b[count / 2]}, p99 {b[(int)(count * 0.99f)]}, máx {batchMax} | partículas máx {maxParticles} | luzes 2D {maxLights}" +
                          $" | memória {memRec.LastValue / 1048576f:F0} MB | vidas {GameManager.Instance.Stats.Lives}" +
                          $" | x final {(rb != null ? rb.position.x : 0f):F0}");
    }

    static float Avg(float[] a)
    {
        double s = 0;
        for (int i = 0; i < a.Length; i++) s += a[i];
        return (float)(s / a.Length);
    }

    void Bot()
    {
        if (rb == null || Time.timeScale == 0f) return;
        botStep++;
        Vector2 p = rb.position;
        bool grounded = rb.linearVelocity.y <= 0.01f && Physics2D.Raycast(p, Vector2.down, 0.6f, groundMask).collider != null;
        if (grounded)
        {
            bool floorAhead = Physics2D.Raycast(p + Vector2.right * 0.55f, Vector2.down, 1.0f, groundMask).collider != null;
            bool wallAhead = Physics2D.Raycast(p, Vector2.right, 0.9f, groundMask).collider != null;
            bool hazardAhead = false;
            for (int i = 0; i < hazards.Length; i++)
                if (hazards[i] > p.x + 1.3f && hazards[i] < p.x + 2.1f) hazardAhead = true;
            if (!floorAhead || wallAhead || hazardAhead) holdJumpUntil = botStep + 30;
        }
        keys.Set(Key.D, true);
        keys.Set(Key.LeftShift, true);
        keys.Set(Key.Space, botStep < holdJumpUntil);
        keys.Set(Key.E, botStep % 90 == 60);
        InputSystem.QueueStateEvent(kb, keys);
    }

    void ReleaseAll()
    {
        keys = default;
        if (kb != null) InputSystem.QueueStateEvent(kb, keys);
    }

    IEnumerator LeakTest()
    {
        GameManager.Instance.LoadMenu();
        yield return Arrive("Menu");
        GameManager.Instance.NewGame();
        yield return Arrive("Fase1");
        yield return Wait(2f);
        yield return Unload();
        long before = memRec.LastValue;
        int objectsBefore = Resources.FindObjectsOfTypeAll<Object>().Length;

        for (int cycle = 0; cycle < 5; cycle++)
        {
            GameManager.Instance.LoadMenu();
            yield return Arrive("Menu");
            GameManager.Instance.CompleteLevel("Fase3");
            yield return Arrive("Fase3");
            yield return Wait(1f);
            PlayerHealth health = rb.GetComponent<PlayerHealth>();
            for (int hit = 0; hit < PlayerStats.MaxLives && !GameManager.Instance.IsLoading; hit++)
            {
                health.TakeHit(false);
                yield return Wait(1.2f);
            }
            yield return Arrive("Fim");
            yield return Wait(1f);
            GameManager.Instance.LoadMenu();
            yield return Arrive("Menu");
            GameManager.Instance.Stats.Reset();
        }

        GameManager.Instance.NewGame();
        yield return Arrive("Fase1");
        yield return Wait(2f);
        yield return Unload();
        long after = memRec.LastValue;
        int objectsAfter = Resources.FindObjectsOfTypeAll<Object>().Length;
        int stalkers = Resources.FindObjectsOfTypeAll<ShadowStalker>().Length;
        int managers = Object.FindObjectsByType<GameManager>(FindObjectsSortMode.None).Length;
        int audio = Object.FindObjectsByType<AudioManager>(FindObjectsSortMode.None).Length;
        report.AppendLine($"Vazamento: memória {before / 1048576f:F1} -> {after / 1048576f:F1} MB ({(after - before) / 1048576f:+0.0;-0.0} MB)" +
                          $" | objetos {objectsBefore} -> {objectsAfter} ({objectsAfter - objectsBefore:+0;-0})" +
                          $" | vilões da fase 3 ainda na memória: {stalkers} | GameManager: {managers} | AudioManager: {audio}");
    }

    static IEnumerator Unload()
    {
        GC.Collect();
        yield return Resources.UnloadUnusedAssets();
        GC.Collect();
        yield return null;
    }

    static long DirectorySize(string path)
    {
        long size = 0;
        foreach (string file in Directory.GetFiles(path, "*", SearchOption.AllDirectories))
            if (!file.Contains("DoNotShip")) size += new FileInfo(file).Length;
        return size;
    }
}
#endif
