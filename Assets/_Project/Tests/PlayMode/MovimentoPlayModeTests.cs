#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class MovimentoPlayModeTests
{
    const string ScenePath = "Assets/_Project/Scenes/Movimento_Teste.unity";

    Keyboard kb;
    PlayerController player;
    Rigidbody2D rb;

    readonly System.Collections.Generic.List<Key> held = new System.Collections.Generic.List<Key>();

    [TearDown]
    public void Cleanup()
    {
        if (kb != null && kb.added) InputSystem.RemoveDevice(kb);
        held.Clear();
    }

    void Press(UnityEngine.InputSystem.Controls.KeyControl k) { if (!held.Contains(k.keyCode)) held.Add(k.keyCode); Send(); }
    void Release(UnityEngine.InputSystem.Controls.KeyControl k) { held.Remove(k.keyCode); Send(); }
    void Send() { InputSystem.QueueStateEvent(kb, new KeyboardState(held.ToArray())); }

    IEnumerator LoadAndSettle()
    {
        var p = new LoadSceneParameters(LoadSceneMode.Single);
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, p);
        yield return null;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        kb = InputSystem.AddDevice<Keyboard>("TesteTeclado");
        player = Object.FindFirstObjectByType<PlayerController>();
        Assert.IsNotNull(player, "PlayerController não encontrado na cena");
        rb = player.GetComponent<Rigidbody2D>();
        yield return Steps(40);
    }

    static IEnumerator Steps(int n)
    {
        for (int i = 0; i < n; i++) yield return new WaitForFixedUpdate();
    }

    void Teleport(Vector2 pos)
    {
        rb.position = pos;
        rb.linearVelocity = Vector2.zero;
        rb.transform.position = pos;
    }

    [UnityTest]
    public IEnumerator Parada_NoChao_FicaIdle()
    {
        yield return LoadAndSettle();
        Assert.AreEqual(PlayerState.Idle, player.State);
        Assert.AreEqual(-3.55f, rb.position.y, 0.05f, "deve apoiar sobre o bloco esquerdo");
    }

    [UnityTest]
    public IEnumerator Andar_AtingeAproximadamente5e5()
    {
        yield return LoadAndSettle();
        Teleport(new Vector2(-9f, -3.55f));
        Press(kb.dKey);
        yield return Steps(25);
        Assert.AreEqual(5.5f, rb.linearVelocity.x, 0.2f);
        Assert.AreEqual(PlayerState.Walk, player.State);
        Release(kb.dKey);
    }

    [UnityTest]
    public IEnumerator Shift_NaoCorreMais()
    {
        yield return LoadAndSettle();
        Teleport(new Vector2(-9f, -3.55f));
        Press(kb.dKey);
        Press(kb.leftShiftKey);
        yield return Steps(25);
        Assert.AreEqual(5.5f, rb.linearVelocity.x, 0.2f);
        Assert.AreEqual(PlayerState.Walk, player.State);
        Release(kb.dKey);
        Release(kb.leftShiftKey);
    }

    [UnityTest]
    public IEnumerator Pulo_ChegaPerto_De3Blocos()
    {
        yield return LoadAndSettle();
        Teleport(new Vector2(5f, -3.55f));
        yield return Steps(10);
        float startY = rb.position.y, maxY = startY;
        Press(kb.spaceKey);
        for (int i = 0; i < 80; i++)
        {
            yield return new WaitForFixedUpdate();
            maxY = Mathf.Max(maxY, rb.position.y);
        }
        Release(kb.spaceKey);
        Assert.That(maxY - startY, Is.InRange(2.9f, 3.4f), "altura do pulo");
    }

    [UnityTest]
    public IEnumerator PuloCurto_SoltandoCedo_EMenorQueOCompleto()
    {
        yield return LoadAndSettle();
        Teleport(new Vector2(5f, -3.55f));
        yield return Steps(10);
        float startY = rb.position.y, maxY = startY;
        Press(kb.spaceKey);
        yield return Steps(3);
        Release(kb.spaceKey);
        for (int i = 0; i < 80; i++)
        {
            yield return new WaitForFixedUpdate();
            maxY = Mathf.Max(maxY, rb.position.y);
        }
        Assert.Less(maxY - startY, 2.2f);
        Assert.Greater(maxY - startY, 0.3f);
    }

    [UnityTest]
    public IEnumerator Andando_Pula_AtravessaOBuracoDe4Blocos()
    {
        yield return LoadAndSettle();
        Teleport(new Vector2(-3.5f, -3.55f));
        Press(kb.dKey);
        bool jumped = false;
        for (int i = 0; i < 150; i++)
        {
            yield return new WaitForFixedUpdate();
            if (!jumped && rb.position.x > -2.4f)
            {
                Press(kb.spaceKey);
                jumped = true;
            }
        }
        Release(kb.dKey);
        Release(kb.spaceKey);
        Assert.IsTrue(jumped);
        Assert.Greater(rb.position.x, 2f, "deve ter passado do buraco");
        Assert.AreEqual(-3.55f, rb.position.y, 0.1f, "deve estar no bloco direito");
    }

    [UnityTest]
    public IEnumerator Escada_SobeAteAPlataformaAlta()
    {
        yield return LoadAndSettle();
        Teleport(new Vector2(-4.2f, -3.55f));
        yield return Steps(5);
        Press(kb.upArrowKey);
        bool climbed = false;
        for (int i = 0; i < 120; i++)
        {
            yield return new WaitForFixedUpdate();
            if (player.State == PlayerState.Climb) climbed = true;
        }
        Release(kb.upArrowKey);
        Assert.IsTrue(climbed, "deve entrar no estado Climb");
        Assert.Greater(rb.position.y, -0.2f, "deve ter chegado ao topo da escada");
    }

    [UnityTest]
    public IEnumerator Escada_PararNaEscadaFicaParado()
    {
        yield return LoadAndSettle();
        Teleport(new Vector2(-4.2f, -3.55f));
        yield return Steps(5);
        Press(kb.upArrowKey);
        yield return Steps(25);
        Release(kb.upArrowKey);
        float y = rb.position.y;
        yield return Steps(25);
        Assert.AreEqual(y, rb.position.y, 0.05f, "sem tecla, não deve cair da escada");
    }
}
#endif
