using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Exists because the profiler is not available in the final build.
public class AllocCheck : MonoBehaviour
{
    Keyboard kb;
    KeyboardState right, left;
    bool oscillate;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (!Environment.CommandLine.Contains("-bren-alocacao")) return;
        Application.runInBackground = true;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var go = new GameObject("ChecagemDeAlocacao");
        DontDestroyOnLoad(go);
        go.AddComponent<AllocCheck>();
    }

    IEnumerator Start()
    {
        kb = InputSystem.AddDevice<Keyboard>("TecladoDaChecagem");
        right = new KeyboardState(Key.D, Key.LeftShift);
        left = new KeyboardState(Key.A, Key.LeftShift);
        yield return new WaitForSecondsRealtime(3f);
        yield return Sample("Menu");
        GameManager.Instance.NewGame();
        yield return new WaitForSecondsRealtime(4f);
        yield return Sample("Fase1 parada");
        oscillate = true;
        yield return new WaitForSecondsRealtime(3f);
        yield return Sample("Fase1 correndo de um lado para o outro");
        oscillate = false;
        Application.Quit();
    }

    void Update()
    {
        if (!oscillate) return;
        int phase = (int)(Time.time / 0.6f) & 1;
        InputSystem.QueueStateEvent(kb, phase == 0 ? right : left);
    }

    static IEnumerator Sample(string label)
    {
        GC.Collect();
        yield return null;
        long before = GC.GetTotalMemory(false);
        int collections = GC.CollectionCount(0);
        int frames = Time.frameCount;
        float end = Time.realtimeSinceStartup + 10f;
        while (Time.realtimeSinceStartup < end) yield return null;
        long after = GC.GetTotalMemory(false);
        frames = Time.frameCount - frames;
        int lives = GameManager.Instance != null ? GameManager.Instance.Stats.Lives : -1;
        Debug.Log($"[ALOCACAO] {label}: {frames} quadros, memória gerenciada {before} -> {after} B " +
                  $"({(after - before) / (float)frames:F1} B por quadro), coletas {GC.CollectionCount(0) - collections}, vidas {lives}");
    }
}
