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
using UnityEngine.UI;

public class SistemasPlayModeTests
{
    const string ScenePath = "Assets/_Project/Scenes/Sistemas_Teste.unity";
    const int LegSteps = 32;

    Keyboard kb;
    PlayerController player;
    PlayerHealth health;
    PowerUpReceiver receiver;
    ShadowStalker stalker;
    ChaseTrigger trigger;
    Rigidbody2D rb;
    PlayerStats stats;
    readonly List<Key> held = new List<Key>();

    [TearDown]
    public void Cleanup()
    {
        if (kb != null && kb.added) InputSystem.RemoveDevice(kb);
        held.Clear();
    }

    void Press(KeyControl k) { if (!held.Contains(k.keyCode)) held.Add(k.keyCode); Send(); }
    void Release(KeyControl k) { held.Remove(k.keyCode); Send(); }
    void Send() { InputSystem.QueueStateEvent(kb, new KeyboardState(held.ToArray())); }

    IEnumerator Load(bool disableEnemies = true)
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        kb = InputSystem.AddDevice<Keyboard>("TesteTeclado");
        player = Object.FindFirstObjectByType<PlayerController>();
        health = player.GetComponent<PlayerHealth>();
        receiver = player.GetComponent<PowerUpReceiver>();
        stalker = Object.FindFirstObjectByType<ShadowStalker>();
        trigger = Object.FindFirstObjectByType<ChaseTrigger>();
        rb = player.GetComponent<Rigidbody2D>();
        Assert.IsNotNull(GameManager.Instance, "GameManager");
        stats = GameManager.Instance.Stats;
        stats.Reset();
        if (disableEnemies)
        {
            GameObject.Find("GuardaChuvaMorcego").SetActive(false);
            GameObject.Find("LesmaDePoca").SetActive(false);
        }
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

    void GoTo(string itemName, float yOffset = -0.15f)
    {
        Vector3 p = GameObject.Find(itemName).transform.position;
        Teleport(new Vector2(p.x, p.y + yOffset));
    }

    IEnumerator RunUntilHunting()
    {
        bool right = true;
        int steps = 0;
        while (!stalker.IsHunting && steps < 800)
        {
            if (steps % LegSteps == 0)
            {
                if (right) { Release(kb.aKey); Press(kb.dKey); } else { Release(kb.dKey); Press(kb.aKey); }
                right = !right;
            }
            yield return new WaitForFixedUpdate();
            steps++;
        }
        Release(kb.dKey); Release(kb.aKey);
    }

    [UnityTest]
    public IEnumerator VagaLume_ContaUmaVezSo()
    {
        yield return Load();
        GoTo("Item_Firefly_A");
        yield return Steps(5);
        Assert.AreEqual(1, stats.Fireflies);
        Assert.IsFalse(GameObject.Find("Item_Firefly_A") != null, "o item some depois de coletado");
        GoTo("Item_Firefly_B");
        yield return Steps(5);
        Assert.AreEqual(2, stats.Fireflies);
    }

    [UnityTest]
    public IEnumerator Biscoito_DevolveVida_ENaoPassaDe3()
    {
        yield return Load();
        stats.LoseLife();
        GoTo("Item_Cookie");
        yield return Steps(5);
        Assert.AreEqual(3, stats.Lives);

        yield return Load();
        Assert.AreEqual(3, stats.Lives);
        GoTo("Item_Cookie");
        yield return Steps(5);
        Assert.AreEqual(3, stats.Lives);
        Assert.IsNotNull(GameObject.Find("Item_Cookie"), "o biscoito não é gasto à toa");
    }

    [UnityTest]
    public IEnumerator Piao_Acelera1_4Por6s_EDepoisVoltaA1()
    {
        yield return Load();
        GoTo("Item_Spinner");
        yield return Steps(5);
        Assert.AreEqual(1.4f, player.SpeedMultiplier, 0.001f);
        yield return Steps(280);
        Assert.AreEqual(1.4f, player.SpeedMultiplier, 0.001f);
        yield return Steps(40);
        Assert.AreEqual(1f, player.SpeedMultiplier, 0.001f);
    }

    [UnityTest]
    public IEnumerator Botas_PulamMaisAlto()
    {
        yield return Load();
        GoTo("Item_Springs");
        yield return Steps(5);
        Assert.AreEqual(1.2f, player.JumpMultiplier, 0.001f);
        Teleport(new Vector2(-3.4f, -3.55f));
        yield return Steps(20);
        float startY = rb.position.y, maxY = startY;
        Press(kb.spaceKey);
        for (int i = 0; i < 60; i++)
        {
            yield return new WaitForFixedUpdate();
            maxY = Mathf.Max(maxY, rb.position.y);
        }
        Release(kb.spaceKey);
        Assert.That(maxY - startY, Is.InRange(4.0f, 5.0f), "3 blocos sobem para cerca de 4,4");
    }

    [UnityTest]
    public IEnumerator MesmoItemDeNovo_ReiniciaOTempoSemSomar()
    {
        yield return Load();
        var spinner = System.Array.Find(Resources.FindObjectsOfTypeAll<PowerUpData>(), d => d.Kind == PowerUpKind.Spinner);
        receiver.Collect(spinner);
        yield return Steps(100);
        receiver.Collect(spinner);
        Assert.AreEqual(1.4f, player.SpeedMultiplier, 0.001f);
        Assert.AreEqual(spinner.Duration, receiver.SpeedEffect.TimeLeft, 0.05f);
    }

    [UnityTest]
    public IEnumerator Inventario_GuardaEUsaAsBolinhas()
    {
        yield return Load();
        GoTo("Item_Marbles");
        yield return Steps(5);
        Assert.AreEqual(1, receiver.Inventory.Count);
        Assert.AreEqual(PowerUpKind.Marbles, receiver.Inventory.Get(0).Kind);

        Press(kb.eKey);
        yield return Steps(3);
        Release(kb.eKey);
        Assert.AreEqual(0, receiver.Inventory.Count, "bolinhas usadas");
        Assert.AreEqual(1, Object.FindObjectsByType<MarbleTrap>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length, "bolinhas no chão");
        Assert.IsNull(GameObject.Find("Item_Umbrella"), "o guarda-chuva grande saiu do jogo");
    }

    [UnityTest]
    public IEnumerator Espinho_TiraVida_SemVoltarAoCheckpoint_ENaoPerdeDuas()
    {
        yield return Load();
        Teleport(new Vector2(2.6f, -3.55f));
        yield return Steps(5);
        GoTo("Espinhos", 0.45f);
        float x = rb.position.x;
        yield return Steps(5);
        Assert.AreEqual(2, stats.Lives);
        Assert.AreEqual(x, rb.position.x, 0.1f, "continua onde está");

        yield return Steps(30);
        Assert.AreEqual(2, stats.Lives, "1 s de invencibilidade, mesmo parada no espinho");

        yield return Steps(25);
        Assert.AreEqual(1, stats.Lives, "ficar no espinho machuca de novo");
        Assert.AreEqual(x, rb.position.x, 0.1f);
    }

    [UnityTest]
    public IEnumerator Buraco_LevaAoCheckpoint()
    {
        yield return Load();
        Teleport(new Vector2(0f, -4.6f));
        yield return Steps(15);
        Assert.AreEqual(2, stats.Lives);
        Assert.AreEqual(-8f, rb.position.x, 0.3f, "sem checkpoint novo, volta ao início");
    }

    [UnityTest]
    public IEnumerator Morrer_ComPiaoAtivo_DevolveAVelocidadeNormal()
    {
        yield return Load();
        GoTo("Item_Spinner");
        yield return Steps(5);
        Assert.AreEqual(1.4f, player.SpeedMultiplier, 0.001f);
        GoTo("ZonaDoBuraco");
        yield return Steps(5);
        Assert.AreEqual(1f, player.SpeedMultiplier, 0.001f);
        Assert.IsFalse(receiver.SpeedEffect.Active);
    }

    [UnityTest]
    public IEnumerator SemVidas_RecomecaComVidasIniciais()
    {
        yield return Load();
        bool gameOver = false;
        health.GameOver += () => gameOver = true;
        for (int i = 0; i < 3; i++)
        {
            yield return Steps(80);
            GoTo("ZonaDoBuraco");
            yield return Steps(5);
        }
        Assert.IsTrue(gameOver);
        Assert.AreEqual(PlayerStats.StartLives, stats.Lives);
    }

    [UnityTest]
    public IEnumerator Lesma_TiraUmaVidaSemMandarParaOCheckpoint()
    {
        yield return Load(false);
        GameObject.Find("GuardaChuvaMorcego").SetActive(false);
        float x = SlugX();
        Teleport(new Vector2(x, -3.55f));
        yield return Steps(30);
        Assert.AreEqual(2, stats.Lives);
        Assert.AreEqual(x, rb.position.x, 0.5f, "inimigo só tira vida, não leva ao checkpoint");
    }

    static float SlugX() => GameObject.Find("LesmaDePoca").transform.position.x;

    [UnityTest]
    public IEnumerator Lesma_PularEmCima_Machuca_ENaoDerrota()
    {
        yield return Load(false);
        GameObject.Find("GuardaChuvaMorcego").SetActive(false);
        GameObject slug = GameObject.Find("LesmaDePoca");
        Assert.IsTrue(slug.GetComponent<Collider2D>().enabled, "a lesma fica sempre à vista e perigosa");
        Teleport(new Vector2(slug.transform.position.x, -2.2f));
        yield return Steps(40);
        Assert.AreEqual(2, stats.Lives, "pular em cima agora machuca");
        Assert.IsFalse(slug.GetComponent<EnemyHealth>().Defeated, "só o guarda-chuva e as bolinhas derrotam");
    }

    [UnityTest]
    public IEnumerator Lesma_AndaDeUmLadoParaOOutro()
    {
        yield return Load(false);
        GameObject.Find("GuardaChuvaMorcego").SetActive(false);
        Teleport(new Vector2(-6f, -3.55f));
        Transform slug = GameObject.Find("LesmaDePoca").transform;
        float start = slug.position.x, min = start, max = start;
        for (int i = 0; i < 300; i++)
        {
            yield return new WaitForFixedUpdate();
            min = Mathf.Min(min, slug.position.x);
            max = Mathf.Max(max, slug.position.x);
        }
        Assert.Greater(max - start, 0.5f, "andou para a direita");
        Assert.Less(min, max - 1f, "e voltou");
    }

    [UnityTest]
    public IEnumerator Lesma_BatendoDeLado_AindaMachuca()
    {
        yield return Load(false);
        GameObject.Find("GuardaChuvaMorcego").SetActive(false);
        Teleport(new Vector2(SlugX() + 0.5f, -3.55f));
        yield return Steps(30);
        Assert.AreEqual(2, stats.Lives, "encostar de lado machuca");
        Assert.IsFalse(GameObject.Find("LesmaDePoca").GetComponent<EnemyHealth>().Defeated);
    }

    [UnityTest]
    public IEnumerator Bolinhas_DerrubamInimigo()
    {
        yield return Load(false);
        GameObject.Find("GuardaChuvaMorcego").SetActive(false);
        GameObject slug = GameObject.Find("LesmaDePoca");
        GoTo("Item_Marbles");
        yield return Steps(5);
        Teleport(new Vector2(3.05f, -3.55f));
        yield return Steps(30);
        Press(kb.eKey);
        yield return Steps(3);
        Release(kb.eKey);
        MarbleTrap trap = Object.FindFirstObjectByType<MarbleTrap>();
        Assert.IsNotNull(trap, "bolinhas no chão");
        trap.transform.position = slug.transform.position + Vector3.up * 0.4f;
        yield return Steps(5);
        Assert.IsTrue(slug.GetComponent<EnemyHealth>().Defeated, "as bolinhas derrubaram a lesma");
        Assert.AreEqual(3, stats.Lives);
        Assert.AreEqual(0, Object.FindObjectsByType<MarbleTrap>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length, "bolinhas gastas");
    }

    [UnityTest]
    public IEnumerator Inimigo_Derrotado_VoltaQuandoElaRenasce_EAPerseguicaoRecomeca()
    {
        yield return Load(false);
        GameObject.Find("GuardaChuvaMorcego").SetActive(false);
        EnemyHealth slug = GameObject.Find("LesmaDePoca").GetComponent<EnemyHealth>();
        slug.Defeat();
        yield return Steps(30);
        Assert.IsFalse(slug.gameObject.activeSelf);
        slug.Revive();
        Assert.IsTrue(slug.gameObject.activeSelf);
        Assert.IsFalse(slug.Defeated);

        trigger.ResetFor(new Vector2(trigger.transform.position.x + 5f, 0f));
        Assert.IsTrue(stalker.IsRecording, "renasceu depois do gatilho: a fuga recomeça ali");
        Assert.IsFalse(trigger.Armed);
        stalker.EndChase();
        trigger.ResetFor(new Vector2(trigger.transform.position.x - 5f, 0f));
        Assert.IsTrue(trigger.Armed, "renasceu antes do gatilho: ele fica armado");
        Assert.IsFalse(stalker.IsRecording);
    }

    [UnityTest]
    public IEnumerator Morcego_MergulhaQuandoElaPassaPorBaixo()
    {
        yield return Load(false);
        GameObject.Find("LesmaDePoca").SetActive(false);
        Transform bat = GameObject.Find("GuardaChuvaMorcego").transform;
        float lowest = 99f;
        Teleport(new Vector2(4.5f, -3.55f));
        for (int i = 0; i < 200; i++)
        {
            yield return new WaitForFixedUpdate();
            lowest = Mathf.Min(lowest, bat.position.y);
            Teleport(new Vector2(bat.position.x, -3.55f));
            if (stats.Lives < 3) break;
        }
        Assert.Less(lowest, -2f, "mergulhou");
        Assert.AreEqual(2, stats.Lives, "o mergulho machuca");
    }


    [UnityTest]
    public IEnumerator Captura_Completa()
    {
        yield return Load();
        yield return RunUntilHunting();
        Assert.IsTrue(stalker.IsHunting);
        int waited = 0;
        while (stats.Lives == 3 && waited < 400)
        {
            yield return new WaitForFixedUpdate();
            waited++;
        }
        Assert.AreEqual(2, stats.Lives, "a captura custa uma vida");
        yield return Steps(2);
        Assert.AreEqual(-8f, rb.position.x, 0.3f);
        Assert.IsTrue(trigger.Armed, "gatilho rearmado");
        Assert.IsFalse(stalker.IsRecording);
    }

    [UnityTest]
    public IEnumerator Buraco_DuranteAFuga_EncerraAPerseguicaoAntesDeMover()
    {
        yield return Load();
        yield return RunUntilHunting();
        Assert.IsTrue(stalker.IsHunting);
        bool ended = false;
        float xWhenEnded = 99f;
        // Kept to unsubscribe: otherwise the villain calls it on scene change with Bren already destroyed.
        System.Action onEnded = () => { ended = true; xWhenEnded = rb.position.x; };
        stalker.ChaseEnded += onEnded;
        Teleport(new Vector2(2.6f, -3.55f));
        yield return Steps(3);
        GoTo("ZonaDoBuraco");
        yield return Steps(5);
        stalker.ChaseEnded -= onEnded;
        Assert.IsTrue(ended, "ChaseEnded disparou");
        Assert.AreEqual(0f, xWhenEnded, 0.7f, "o vilão foi encerrado antes de mover a protagonista (ainda no buraco)");
        Assert.IsTrue(stalker.IsRecording, "renasceu depois do gatilho: a fuga recomeça no checkpoint");
        Assert.IsFalse(trigger.Armed);
    }

    [UnityTest]
    public IEnumerator Bolinhas_SomemQuandoOVilaoPassa()
    {
        yield return Load();
        GoTo("Item_Marbles");
        yield return Steps(5);
        Teleport(new Vector2(-8f, -3.55f));
        yield return Steps(10);
        yield return RunUntilHunting();
        Assert.IsTrue(stalker.IsHunting);
        // The villain cuts her back and forth, so she must get away before dropping the marbles.
        Teleport(new Vector2(Mathf.Min(stalker.transform.position.x + 3.5f, -3f), -3.55f));
        yield return Steps(2);
        Press(kb.eKey);
        yield return Steps(3);
        Release(kb.eKey);
        Assert.AreEqual(1, Object.FindObjectsByType<MarbleTrap>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length);
        MarbleTrap trap = Object.FindFirstObjectByType<MarbleTrap>();
        trap.transform.position = stalker.transform.position;
        yield return Steps(5);
        Assert.AreEqual(3, stats.Lives, "as bolinhas sumiram porque o vilão passou, não porque ela foi pega");
        Assert.AreEqual(0, Object.FindObjectsByType<MarbleTrap>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Length,
            "o vilão passou pelas bolinhas e elas foram usadas");
    }

    [UnityTest]
    public IEnumerator Hud_MostraVidasVagaLumesItensEBarra()
    {
        yield return Load();
        stats.StartLevel(4);
        Image life3 = GameObject.Find("Vida3").GetComponent<Image>();
        Text fireflies = GameObject.Find("VagaLumes").GetComponent<Text>();
        Image slot1 = GameObject.Find("Item1").GetComponent<Image>();
        Assert.AreEqual("hud_bota", life3.sprite.name, "3 botas acesas");
        Assert.IsNull(GameObject.Find("Vida4"), "no máximo 3 vidas");
        Assert.IsNull(GameObject.Find("Pontos"), "sem pontos na tela");
        Assert.AreEqual("0/4", fireflies.text);
        Assert.IsFalse(slot1.enabled, "espaço vazio");

        GoTo("Item_Firefly_A");
        yield return Steps(5);
        Assert.AreEqual("1/4", fireflies.text);
        stats.LoseLife();
        Assert.AreEqual("ui_bota_perdida", life3.sprite.name, "a bota perdida fica cinza");
        GoTo("Item_Cookie");
        yield return Steps(5);
        Assert.AreEqual("hud_bota", life3.sprite.name, "o biscoito acende a bota de novo");
        GoTo("Item_Marbles");
        yield return Steps(5);
        Assert.IsTrue(slot1.enabled);
        StringAssert.StartsWith("bolinhas_gude", slot1.sprite.name, "ícone das bolinhas no primeiro espaço");
        GoTo("Item_Spinner");
        yield return Steps(5);
        Image top = GameObject.Find("EfeitoIcone1").GetComponent<Image>();
        StringAssert.StartsWith("piao_corda", top.sprite.name);
        Image frame = top.transform.parent.GetComponent<Image>();
        Assert.AreEqual("ui_pote_uso", frame.sprite.name);
        Assert.IsFalse(GameObject.Find("EfeitoMoldura2").GetComponent<Image>().enabled, "moldura só no item em uso");
        while (receiver.SpeedEffect.TimeLeft > 2.3f)
        {
            Assert.IsTrue(top.enabled && frame.enabled, "em uso: ícone aceso e moldura azul, sem piscar");
            yield return new WaitForFixedUpdate();
        }
        int changes = 0;
        bool lit = top.enabled;
        while (receiver.SpeedEffect.TimeLeft > 0.1f)
        {
            yield return new WaitForFixedUpdate();
            Assert.IsTrue(frame.enabled, "a moldura fica até o fim");
            if (top.enabled != lit) { lit = top.enabled; changes++; }
        }
        Assert.GreaterOrEqual(changes, 4, "acabando, o ícone do pião pisca");
        Assert.AreEqual("[E] soltar bolinhas no chão", GameObject.Find("Dica").GetComponent<Text>().text, "sem tempo na tela, só a dica");
        yield return Steps(20);
        for (int i = 0; i < 20; i++) { yield return new WaitForFixedUpdate(); Assert.IsFalse(top.enabled || frame.enabled, "acabou o efeito, somem o ícone e a moldura"); }

        var barRoot = Object.FindFirstObjectByType<HUDController>(FindObjectsInactive.Include)
            .transform.Find("BarraDoVilao").gameObject;
        Assert.IsFalse(barRoot.activeSelf, "barra escondida fora da perseguição");
        Teleport(new Vector2(-8f, -3.55f));
        yield return Steps(10);
        yield return RunUntilHunting();
        Assert.IsTrue(barRoot.activeSelf, "barra aparece na perseguição");

        stats.LoseLife();
        stats.LoseLife();
        Assert.IsTrue(life3.enabled, "a vida perdida continua visível");
        Assert.AreEqual("ui_bota_perdida", life3.sprite.name, "e fica apagada");
        Assert.AreEqual(1f, life3.color.a, "sem ficar transparente no fundo escuro");
    }

    [UnityTest]
    public IEnumerator Piscando_CairNoBuraco_AindaVoltaAoCheckpoint()
    {
        yield return Load(false);
        GameObject.Find("GuardaChuvaMorcego").SetActive(false);
        Teleport(new Vector2(SlugX(), -3.55f));
        yield return Steps(20);
        Assert.AreEqual(2, stats.Lives);
        Assert.IsTrue(health.IsInvulnerable);
        Teleport(new Vector2(0f, -4.6f));
        yield return Steps(15);
        Assert.AreEqual(-8f, rb.position.x, 0.3f, "voltou ao checkpoint");
        Assert.AreEqual(2, stats.Lives, "a piscada não cobra outra vida");
    }

    [UnityTest]
    public IEnumerator Capturada_Piscando_AindaRenasce_ERearmaOGatilho()
    {
        yield return Load();
        yield return RunUntilHunting();
        Assert.IsTrue(stalker.IsHunting);
        int w = 0;
        while (stalker.IsHunting && stalker.Gap > 0.4f && w < 300) { yield return new WaitForFixedUpdate(); w++; }
        health.TakeHit(false);
        Assert.AreEqual(2, stats.Lives);
        yield return Steps(40);
        Assert.AreEqual(-8f, rb.position.x, 0.3f, "renasceu");
        Assert.IsTrue(trigger.Armed, "gatilho rearmado");
        Assert.IsFalse(stalker.IsRecording);
        Assert.AreEqual(2, stats.Lives, "a captura durante a piscada não cobra vida");
    }
}
#endif
