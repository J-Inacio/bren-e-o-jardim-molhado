#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PerseguicaoPlayModeTests
{
    const string ScenePath = "Assets/_Project/Scenes/Perseguicao_Teste.unity";

    Keyboard kb;
    PlayerController player;
    Rigidbody2D rb;
    ShadowStalker stalker;
    ChaseTrigger trigger;
    readonly List<Key> held = new List<Key>();
    int started, caught;

    [TearDown]
    public void Cleanup()
    {
        if (stalker != null) { stalker.ChaseStarted -= OnStarted; stalker.Caught -= OnCaught; }
        if (kb != null && kb.added) InputSystem.RemoveDevice(kb);
        held.Clear();
    }

    void OnStarted() { started++; }
    void OnCaught() { caught++; }

    void Press(KeyControl k) { if (!held.Contains(k.keyCode)) held.Add(k.keyCode); Send(); }
    void Release(KeyControl k) { held.Remove(k.keyCode); Send(); }
    void Send() { InputSystem.QueueStateEvent(kb, new KeyboardState(held.ToArray())); }

    IEnumerator Load()
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        kb = InputSystem.AddDevice<Keyboard>("TesteTeclado");
        player = Object.FindFirstObjectByType<PlayerController>();
        stalker = Object.FindFirstObjectByType<ShadowStalker>();
        trigger = Object.FindFirstObjectByType<ChaseTrigger>();
        Assert.IsNotNull(player);
        Assert.IsNotNull(stalker);
        Assert.IsNotNull(trigger);
        rb = player.GetComponent<Rigidbody2D>();
        started = caught = 0;
        stalker.ChaseStarted += OnStarted;
        stalker.Caught += OnCaught;
        for (int i = 0; i < 40; i++) yield return new WaitForFixedUpdate();
    }

    const int LegSteps = 32;
    IEnumerator RunBackAndForth(int steps)
    {
        bool right = true;
        for (int i = 0; i < steps; i++)
        {
            if (i % LegSteps == 0)
            {
                if (right) { Release(kb.aKey); Press(kb.dKey); }
                else { Release(kb.dKey); Press(kb.aKey); }
                right = !right;
            }
            yield return new WaitForFixedUpdate();
        }
        Release(kb.dKey);
        Release(kb.aKey);
    }

    [UnityTest]
    public IEnumerator Gatilho_ComecaAPerseguicaoUmaUnicaVez()
    {
        yield return Load();
        Assert.IsFalse(stalker.IsRecording);
        yield return RunBackAndForth(100);
        Assert.AreEqual(1, started, "a perseguição não reinicia ao cruzar o gatilho de novo");
        Assert.IsFalse(trigger.Armed);
    }

    // The arena is short, so these tests use a 1.5 s lead and run only right: going back shrinks the trail on
    // purpose.
    const float TestGap = 1.5f;
    const float Rate = 1.08f;

    void ConfigureChase() { stalker.Configure(Rate, 1.25f, TestGap); }

    bool Grounded()
    {
        int mask = 1 << LayerMask.NameToLayer("Ground");
        return rb.linearVelocity.y <= 0.01f && Physics2D.Raycast(rb.position, Vector2.down, 0.6f, mask).collider != null;
    }

    bool WallAhead()
    {
        int mask = 1 << LayerMask.NameToLayer("Ground");
        return Physics2D.Raycast(rb.position, Vector2.right, 0.9f, mask).collider != null;
    }

    IEnumerator RunRight(System.Func<bool> done, int maxSteps, System.Action<int> report)
    {
        Press(kb.dKey);
        int holdUntil = -1, i = 0;
        for (; i < maxSteps && !done(); i++)
        {
            if (rb.position.x > 9.3f) break;
            if (Grounded() && WallAhead() && i >= holdUntil) holdUntil = i + 30;
            if (i < holdUntil) Press(kb.spaceKey); else Release(kb.spaceKey);
            yield return new WaitForFixedUpdate();
        }
        Release(kb.spaceKey);
        Release(kb.dKey);
        report(i);
    }

    [UnityTest]
    public IEnumerator Vilao_AparecePerto_DeUmaVantagemInicial()
    {
        yield return Load();
        ConfigureChase();
        yield return RunRight(() => stalker.IsHunting, 400, _ => { });
        Assert.IsTrue(stalker.IsHunting, "o vilão deve aparecer antes da parede (x " + rb.position.x + ")");
        Assert.AreEqual(TestGap, stalker.Gap, 0.15f, "vantagem inicial");
        Assert.AreEqual(0, caught);
    }

    [UnityTest]
    public IEnumerator Parada_EPegaQuandoAVantagemAcaba_ERenasceNoPontoInicial()
    {
        yield return Load();
        ConfigureChase();
        yield return RunRight(() => stalker.IsHunting, 400, _ => { });
        Assert.IsTrue(stalker.IsHunting);

        int waited = 0;
        while (caught == 0 && waited < 400)
        {
            yield return new WaitForFixedUpdate();
            waited++;
        }
        float seconds = waited * Time.fixedDeltaTime;
        Assert.AreEqual(1, caught, "deve ser pega");
        Assert.AreEqual(TestGap / Rate, seconds, 0.3f, "parada, é pega quando a vantagem acaba (vantagem / velocidade do vilão)");
        yield return new WaitForFixedUpdate();
        Assert.AreEqual(-8f, rb.position.x, 0.2f, "renasce no ponto inicial");
        Assert.IsTrue(trigger.Armed, "gatilho rearmado");
        Assert.IsFalse(stalker.IsRecording, "perseguição encerrada");
    }

    [UnityTest]
    public IEnumerator Correndo_AVantagemQuaseNaoDiminui()
    {
        yield return Load();
        ConfigureChase();
        yield return RunRight(() => stalker.IsHunting, 400, _ => { });
        Assert.IsTrue(stalker.IsHunting);
        float x0 = rb.position.x;
        int steps = 0;
        yield return RunRight(() => false, 400, n => steps = n);
        float seconds = steps * Time.fixedDeltaTime;
        Assert.Greater(rb.position.x - x0, 3f, "correu um bom trecho com o vilão atrás");
        Assert.AreEqual(0, caught, "correndo, não é pega");
        Assert.Greater(stalker.Gap, TestGap - 0.2f * seconds - 0.1f, $"a vantagem caiu demais em {seconds:F1} s");
    }
}
#endif
