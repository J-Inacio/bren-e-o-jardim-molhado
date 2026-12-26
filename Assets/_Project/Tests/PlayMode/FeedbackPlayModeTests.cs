#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class FeedbackPlayModeTests
{
    static IEnumerator Load(string scene)
    {
        while (GameManager.Instance != null && GameManager.Instance.IsLoading) yield return null;
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Project/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
    }

    static IEnumerator Steps(int n) { for (int i = 0; i < n; i++) yield return new WaitForFixedUpdate(); }

    static int Alive(string name) => GameObject.Find(name).GetComponent<ParticleSystem>().particleCount;

    [TearDown]
    public void Cleanup()
    {
        Time.timeScale = 1f;
        if (kb != null && kb.added) InputSystem.RemoveDevice(kb);
    }

    Keyboard kb;

    [UnityTest]
    public IEnumerator Coleta_Dano_ECheckpoint_SoltamParticulas_EAcendemOPoste()
    {
        yield return Load("Fase1");
        GameManager.Instance.Stats.Reset();
        yield return Steps(40);
        var player = Object.FindFirstObjectByType<PlayerController>();
        var rb = player.GetComponent<Rigidbody2D>();
        Assert.IsNotNull(AudioManager.Instance, "há um AudioManager");

        rb.position = GameObject.Find("Item_Firefly_0").transform.position;
        yield return Steps(3);
        yield return null;
        Assert.Greater(Alive("Brilho"), 0, "coletar solta brilho");

        player.GetComponent<PlayerHealth>().TakeHit(false);
        yield return null;
        Assert.Greater(Alive("Impacto"), 0, "dano solta partículas");

        var checkpoint = Object.FindFirstObjectByType<Checkpoint>();
        int activations = 0;
        checkpoint.Activated += _ => activations++;
        var post = checkpoint.GetComponentInChildren<SpriteRenderer>();
        Sprite before = post.sprite;
        rb.position = (Vector2)checkpoint.transform.position;
        yield return Steps(3);
        rb.position = (Vector2)checkpoint.transform.position + Vector2.right * 3f;
        yield return Steps(3);
        rb.position = (Vector2)checkpoint.transform.position;
        yield return Steps(3);
        Assert.AreEqual(1, activations, "o checkpoint avisa uma vez só");
        Assert.AreNotEqual(before, post.sprite, "o poste acende");
    }

    readonly System.Collections.Generic.HashSet<Sfx> heard = new System.Collections.Generic.HashSet<Sfx>();
    void Hear(Sfx id) => heard.Add(id);

    void Hold(params Key[] keys) => InputSystem.QueueStateEvent(kb, new KeyboardState(keys));

    void UseKeyboard()
    {
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        kb = InputSystem.AddDevice<Keyboard>("TesteTeclado");
    }

    static void Put(Rigidbody2D rb, Vector2 at)
    {
        rb.position = at;
        rb.transform.position = at;
        rb.linearVelocity = Vector2.zero;
    }

    [UnityTest]
    public IEnumerator CadaAcao_TemSom_PassoEscadaLamaGuardaChuvaEVilao()
    {
        yield return Load("Fase2");
        GameManager.Instance.Stats.Reset();
        yield return Steps(40);
        var player = Object.FindFirstObjectByType<PlayerController>();
        var rb = player.GetComponent<Rigidbody2D>();
        AudioManager audio = AudioManager.Instance;
        heard.Clear();
        audio.Played += Hear;
        try
        {
            UseKeyboard();
            Assert.IsFalse(heard.Contains(Sfx.Step), "parada, sem passos");
            Hold(Key.D);
            for (int i = 0; i < 60 && !heard.Contains(Sfx.Step); i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(heard.Contains(Sfx.Step), "passo");

            Hold(Key.Space);
            for (int i = 0; i < 90 && !heard.Contains(Sfx.GlideOpen); i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(heard.Contains(Sfx.GlideOpen), "guarda-chuva");
            Hold();
            yield return Steps(40);

            GameObject ladder = GameObject.FindGameObjectWithTag("Ladder");
            Put(rb, new Vector2(ladder.transform.position.x, 0.45f));
            yield return Steps(3);
            Hold(Key.W);
            for (int i = 0; i < 60 && !heard.Contains(Sfx.Climb); i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(heard.Contains(Sfx.Climb), "escada");
            Hold();

            Bounds mud = Object.FindFirstObjectByType<MudZone>().GetComponent<Collider2D>().bounds;
            Put(rb, new Vector2(mud.center.x, mud.max.y));
            yield return Steps(10);
            Assert.IsTrue(heard.Contains(Sfx.Mud), "lama");

            ChaseTrigger trigger = null;
            foreach (ChaseTrigger t in Object.FindObjectsByType<ChaseTrigger>(FindObjectsSortMode.None))
                if (trigger == null || t.transform.position.x < trigger.transform.position.x) trigger = t;
            float x = trigger.transform.position.x;
            Put(rb, new Vector2(x + 0.3f, 0.45f));
            yield return Steps(5);
            Put(rb, new Vector2(x + 1.6f, 0.45f));
            for (int i = 0; i < 60 && !heard.Contains(Sfx.Drain); i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(heard.Contains(Sfx.Drain), "vilão saindo do bueiro");
        }
        finally { audio.Played -= Hear; }
    }

    [UnityTest]
    public IEnumerator Monstros_AvisamComSom_EOMenuSoSoaQuandoAPessoaEscolhe()
    {
        yield return Load("Menu");
        AudioManager audio = AudioManager.Instance;
        heard.Clear();
        audio.Played += Hear;
        try
        {
            UseKeyboard();
            yield return null; yield return null;
            Assert.IsFalse(heard.Contains(Sfx.Select), "abrir a tela não faz som");
            Hold(Key.DownArrow);
            yield return null; yield return null;
            Hold();
            yield return null;
            Assert.IsTrue(heard.Contains(Sfx.Select), "trocar de botão faz");

            yield return Load("Fase2");
            GameManager.Instance.Stats.Reset();
            var rb = Object.FindFirstObjectByType<PlayerController>().GetComponent<Rigidbody2D>();
            rb.simulated = false;   // Only her position matters: she must not fall or be hit, or the death screen stops time.
            Transform frog = Object.FindFirstObjectByType<FrogHopper>().transform;
            Put(rb, (Vector2)frog.position + Vector2.left * 6f);
            for (int i = 0; i < 200 && !heard.Contains(Sfx.Frog); i++) yield return new WaitForFixedUpdate();
            Assert.IsTrue(heard.Contains(Sfx.Frog), "sapo");
            Transform bat = Object.FindFirstObjectByType<UmbrellaBat>().transform;
            for (int i = 0; i < 400 && !heard.Contains(Sfx.Dive); i++)
            {
                if (i % 20 == 0) Put(rb, (Vector2)bat.position + Vector2.down * 2.5f);
                yield return new WaitForFixedUpdate();
            }
            Assert.IsTrue(heard.Contains(Sfx.Dive), "mergulho do morcego");
        }
        finally { audio.Played -= Hear; }
    }

    [UnityTest]
    public IEnumerator Perseguicao_LigaMusicaEVinheta_EMorrerOuSairDesliga()
    {
        yield return Load("Fase2");
        GameManager.Instance.Stats.Reset();
        yield return Steps(40);
        var rb = Object.FindFirstObjectByType<PlayerController>().GetComponent<Rigidbody2D>();
        var stalker = Object.FindFirstObjectByType<ShadowStalker>();
        ChaseTrigger trigger = null;
        foreach (ChaseTrigger t in Object.FindObjectsByType<ChaseTrigger>(FindObjectsSortMode.None))
            if (trigger == null || t.transform.position.x < trigger.transform.position.x) trigger = t;
        Image vignette = GameObject.Find("HUD").transform.Find("Vinheta").GetComponent<Image>();
        Assert.IsFalse(AudioManager.Instance.ChaseMusicOn);

        Vector2 at = (Vector2)trigger.transform.position + new Vector2(-0.1f, -3.5f);
        rb.position = at;
        rb.transform.position = at;
        yield return Steps(5);
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        kb = InputSystem.AddDevice<Keyboard>("TesteTeclado");
        int ground = 1 << LayerMask.NameToLayer("Ground");
        int holdUntil = -1;
        for (int i = 0; i < 400 && !stalker.IsHunting; i++)
        {
            Vector2 p = rb.position;
            bool grounded = rb.linearVelocity.y <= 0.01f && Physics2D.Raycast(p, Vector2.down, 0.6f, ground).collider != null;
            bool floorAhead = Physics2D.Raycast(p + Vector2.right * 0.55f, Vector2.down, 1.0f, ground).collider != null;
            bool wallAhead = Physics2D.Raycast(p, Vector2.right, 0.9f, ground).collider != null;
            if (grounded && (!floorAhead || wallAhead) && i >= holdUntil) holdUntil = i + 30;
            InputSystem.QueueStateEvent(kb, i < holdUntil ? new KeyboardState(Key.D, Key.Space) : new KeyboardState(Key.D));
            yield return new WaitForFixedUpdate();
        }
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        Assert.IsTrue(stalker.IsHunting, $"o vilão saiu (gravando {stalker.IsRecording}, vantagem {stalker.Gap:F2}, x {rb.position.x:F1}, vidas {GameManager.Instance.Stats.Lives})");
        yield return Steps(3);
        yield return null;   // The vignette is drawn in Update, and all physics steps may land on the same frame.
        Assert.IsTrue(AudioManager.Instance.ChaseMusicOn, "música de perseguição");
        Assert.Greater(AudioManager.Instance.Danger, 0f, "coração");
        Assert.IsTrue(vignette.enabled && vignette.color.a > 0f, "vinheta");

        heard.Clear();
        AudioManager.Instance.Played += Hear;
        stalker.ApplyEffect(0.5f, 1f);
        AudioManager.Instance.Played -= Hear;
        Assert.IsTrue(heard.Contains(Sfx.Marbles), "escorregar nas bolinhas tem som");

        stalker.EndChase();
        yield return null;
        Assert.IsFalse(AudioManager.Instance.ChaseMusicOn);
        Assert.AreEqual(0f, AudioManager.Instance.Danger);
        Assert.IsFalse(vignette.enabled);

        yield return Load("Menu");
        Assert.IsFalse(AudioManager.Instance.ChaseMusicOn);
        Assert.AreEqual(1, Object.FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Length);
    }
}
#endif
