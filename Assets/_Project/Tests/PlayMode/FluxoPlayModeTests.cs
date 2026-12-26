#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Cinemachine;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public class FluxoPlayModeTests
{
    const string Folder = "Assets/_Project/Scenes/";

    Keyboard kb;
    PlayerController player;
    PlayerHealth health;
    Rigidbody2D rb;
    ShadowStalker stalker;
    PlayerStats stats;
    readonly List<Key> held = new List<Key>();
    float botX;

    [TearDown]
    public void Cleanup()
    {
        Time.timeScale = 1f;
        if (kb != null && kb.added) InputSystem.RemoveDevice(kb);
        held.Clear();
    }

    void Press(KeyControl k) { if (!held.Contains(k.keyCode)) held.Add(k.keyCode); Send(); }
    void Release(KeyControl k) { held.Remove(k.keyCode); Send(); }
    void Send() { InputSystem.QueueStateEvent(kb, new KeyboardState(held.ToArray())); }

    // With time stopped there are no physics steps and the test would wait forever.
    IEnumerator Steps(int n)
    {
        for (int i = 0; i < n; i++)
        {
            if (Time.timeScale == 0f)
                Assert.Fail($"o jogo parou no passo {i} de {n} em {SceneManager.GetActiveScene().name}: Bren em {(rb != null ? rb.position : Vector2.zero)}, " +
                            $"vidas {(stats != null ? stats.Lives : -1)}, vilão {(stalker != null ? $"caçando {stalker.IsHunting}, em {(Vector2)stalker.transform.position}" : "ausente")}");
            yield return new WaitForFixedUpdate();
        }
    }

    IEnumerator LoadByPath(string scene)
    {
        // A scene change from the previous test may still be running.
        while (GameManager.Instance != null && GameManager.Instance.IsLoading) yield return null;
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(Folder + scene + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        if (kb == null || !kb.added)
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            kb = InputSystem.AddDevice<Keyboard>("TesteTeclado");
        }
        Bind();
    }

    void Bind()
    {
        player = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        stalker = UnityEngine.Object.FindFirstObjectByType<ShadowStalker>();
        if (player != null)
        {
            health = player.GetComponent<PlayerHealth>();
            rb = player.GetComponent<Rigidbody2D>();
            health.HandlesDeath = false;
        }
        if (GameManager.Instance != null) stats = GameManager.Instance.Stats;
    }

    IEnumerator WaitForScene(string name, float seconds = 6f)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (SceneManager.GetActiveScene().name != name && Time.realtimeSinceStartup < end) yield return null;
        Assert.AreEqual(name, SceneManager.GetActiveScene().name, "a cena não carregou");
        yield return null;
        yield return null;
        while (GameManager.Instance != null && GameManager.Instance.IsLoading) yield return null;
        Bind();
    }

    void Teleport(Vector2 pos)
    {
        rb.position = pos;
        rb.linearVelocity = Vector2.zero;
        rb.transform.position = pos;
    }

    static Button FindButton(string name) => GameObject.Find(name).GetComponent<Button>();

    [UnityTest]
    public IEnumerator DoMenuAoFim_PassandoPelasTresFases_EVoltandoAoMenu()
    {
        yield return LoadByPath("Menu");
        Assert.AreEqual(1f, Time.timeScale);
        FindButton("Jogar").onClick.Invoke();
        yield return WaitForScene("Fase1");
        Assert.IsNotNull(player);
        Assert.AreEqual(1f, Time.timeScale);
        stats.AddFirefly();

        for (int i = 1; i <= 3; i++)
        {
            string current = "Fase" + i;
            string next = i == 3 ? "Fim" : "Fase" + (i + 1);
            Assert.AreEqual(current, SceneManager.GetActiveScene().name);
            LevelExit exit = UnityEngine.Object.FindFirstObjectByType<LevelExit>();
            Assert.IsNotNull(exit, "a fase tem saída");
            int completed = 0;
            exit.Completed += () => completed++;
            Teleport(exit.transform.position);
            yield return Steps(3);
            Teleport(exit.transform.position + Vector3.up * 0.2f);
            yield return Steps(3);
            yield return WaitForScene(next, i == 3 ? 20f : 6f);
            Assert.AreEqual(1, completed, "a saída dispara uma única vez");
        }

        Assert.AreEqual("Fim", SceneManager.GetActiveScene().name);
        Assert.AreEqual(1, stats.Fireflies, "o vaga-lume chegou ao final");
        Assert.Greater(stats.PlaySeconds, 0f, "o tempo chegou ao final");
        AssertResult("Os vaga-lumes voltaram para casa", "1/" + UnityEngine.Object.FindFirstObjectByType<EndScreenController>().TotalFireflies, "S", 3, "C", 0);
        FindButton("Menu").onClick.Invoke();
        yield return WaitForScene("Menu");
        Assert.AreEqual(0, GameManager.Instance.Stats.Fireflies, "novo jogo começa zerado");
        Assert.AreEqual(1f, Time.timeScale);
        Assert.AreEqual(1, UnityEngine.Object.FindObjectsByType<GameManager>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length,
            "voltar ao menu não duplica o GameManager");
    }

    static string TextOf(string name) => GameObject.Find(name).GetComponent<Text>().text;

    static int LitStars(string row)
    {
        int lit = 0;
        for (int i = 1; i <= 3; i++) if (GameObject.Find(row + "Estrela" + i).GetComponent<Image>().sprite.name == "ui_estrela") lit++;
        return lit;
    }

    void AssertResult(string title, string fireflies, string timeGrade, int timeStars, string firefliesGrade, int firefliesStars)
    {
        Assert.AreEqual(title, TextOf("Titulo"));
        Assert.AreEqual(fireflies, TextOf("VagaLumesValor"));
        Assert.AreEqual(ResultGrades.FormatTime(stats.PlaySeconds), TextOf("TempoValor"));
        Assert.AreEqual(timeGrade, TextOf("TempoNota"));
        Assert.AreEqual(timeStars, LitStars("Tempo"));
        Assert.AreEqual(firefliesGrade, TextOf("VagaLumesNota"));
        Assert.AreEqual(firefliesStars, LitStars("VagaLumes"));
    }

    [UnityTest]
    public IEnumerator Resultado_TotalDeVagaLumes_EhODasTresFases()
    {
        int total = 0;
        foreach (string scene in new[] { "Fase1", "Fase2", "Fase3" })
        {
            yield return LoadByPath(scene);
            total += stats.LevelTotal;
        }
        yield return LoadByPath("Fim");
        var end = UnityEngine.Object.FindFirstObjectByType<EndScreenController>();
        Assert.AreEqual(total, end.TotalFireflies);
        Assert.Greater(end.ReferenceSeconds, 0f);
    }

    [UnityTest]
    public IEnumerator Menu_SemBotaoDeDesempenho()
    {
        yield return LoadByPath("Menu");
        Assert.IsNull(GameObject.Find("Desempenho"), "o perfil leve é automático; o menu não oferece a escolha");
    }

    [UnityTest]
    public IEnumerator Fase1_HudAceitaCliqueDoMouse()
    {
        yield return LoadByPath("Fase1");
        Press(kb.escapeKey);
        yield return null;
        yield return null;
        Release(kb.escapeKey);
        yield return null;
        Assert.IsTrue(UnityEngine.Object.FindFirstObjectByType<PauseMenu>().IsPaused, "Esc pausa");
        foreach (string button in new[] { "Continuar", "VoltarAoMenu", "MudoMusica", "MudoSom" })
        {
            Transform target = FindButton(button).transform;
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = target.position };
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer, hits);
            Assert.Greater(hits.Count, 0, "o mouse não alcança nada em " + button);
            Assert.AreSame(target.gameObject, hits[0].gameObject, "algo cobre o botão " + button);
        }
    }

    static bool Lit(string button) => FindButton(button).transform.Find("VagaLume").GetComponent<Image>().enabled;

    [UnityTest]
    public IEnumerator Menu_SoUmBotaoAceso_PeloTecladoEPeloMouse()
    {
        yield return LoadByPath("Menu");
        yield return null; yield return null;
        Assert.IsTrue(Lit("Jogar") && !Lit("Sair"), "Jogar já vem escolhido");
        yield return Tap(kb.downArrowKey);
        Assert.IsTrue(!Lit("Jogar") && Lit("Sair"), "a seta muda o escolhido");

        var events = UnityEngine.EventSystems.EventSystem.current;
        var pointer = new UnityEngine.EventSystems.PointerEventData(events) { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left };
        GameObject play = FindButton("Jogar").gameObject;
        UnityEngine.EventSystems.ExecuteEvents.Execute(play, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler);
        Assert.IsTrue(Lit("Jogar") && !Lit("Sair"), "o mouse por cima também escolhe");

        var text = (RectTransform)play.transform.Find("Texto");
        float y = text.anchoredPosition.y;
        UnityEngine.EventSystems.ExecuteEvents.Execute(play, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
        Assert.AreEqual(y - 1f, text.anchoredPosition.y, 0.01f, "apertado, o texto desce um pixel");
        UnityEngine.EventSystems.ExecuteEvents.Execute(play, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerUpHandler);
        Assert.AreEqual(y, text.anchoredPosition.y, 0.01f, "e volta");

        events.SetSelectedGameObject(null);
        yield return null; yield return null;
        Assert.IsTrue(Lit("Jogar"), "sempre há um escolhido para o teclado");
    }

    static bool SourceMuted(string clip)
    {
        foreach (AudioSource s in AudioManager.Instance.GetComponents<AudioSource>())
            if (s.clip != null && s.clip.name == clip) return s.mute;
        Assert.Fail("sem fonte de áudio com " + clip);
        return false;
    }

    static bool EffectsMuted()
    {
        foreach (AudioSource s in AudioManager.Instance.GetComponents<AudioSource>()) if (s.clip == null) return s.mute;
        Assert.Fail("sem fonte de efeitos");
        return false;
    }

    static string IconOf(string button) => GameObject.Find(button).transform.Find("Icone").GetComponent<Image>().sprite.name;

    IEnumerator Reopen(string scene)
    {
        UnityEngine.Object.Destroy(GameManager.Instance.gameObject);
        yield return null;
        yield return LoadByPath(scene);
    }

    [UnityTest]
    public IEnumerator Mudo_DaMusicaEDoSom_NoMenuENaPausa_FicaSalvo()
    {
        const string musicKey = "audio.musicMuted", allKey = "audio.allMuted";
        int music = PlayerPrefs.GetInt(musicKey, 0), all = PlayerPrefs.GetInt(allKey, 0);
        try
        {
            PlayerPrefs.DeleteKey(musicKey);
            PlayerPrefs.DeleteKey(allKey);
            yield return LoadByPath("Menu");
            yield return Reopen("Menu");
            Assert.IsFalse(SourceMuted("musica_exploracao") || SourceMuted("chuva") || EffectsMuted(), "começa com som");

            FindButton("MudoMusica").onClick.Invoke();
            Assert.IsTrue(SourceMuted("musica_exploracao") && SourceMuted("musica_perseguicao"), "as duas músicas");
            Assert.IsFalse(SourceMuted("chuva") || SourceMuted("batimento") || EffectsMuted(), "só a música");
            Assert.AreEqual("ui_musica_muda", IconOf("MudoMusica"));

            yield return Reopen("Fase1");
            Assert.IsTrue(AudioManager.Instance.MusicMuted, "lembrado ao abrir de novo");
            Press(kb.escapeKey); yield return null; yield return null; Release(kb.escapeKey);
            Assert.AreEqual("ui_musica_muda", IconOf("MudoMusica"), "a pausa mostra a escolha do menu");
            Assert.AreEqual("ui_som", IconOf("MudoSom"));
            FindButton("MudoSom").onClick.Invoke();
            Assert.IsTrue(SourceMuted("chuva") && SourceMuted("batimento") && EffectsMuted() && SourceMuted("musica_exploracao"), "tudo mudo");
            FindButton("MudoMusica").onClick.Invoke();
            Assert.IsTrue(SourceMuted("musica_exploracao"), "religar a música não vence o mudo geral");

            yield return Reopen("Menu");
            Assert.IsTrue(AudioManager.Instance.AllMuted && EffectsMuted(), "mudo geral lembrado");
            FindButton("MudoSom").onClick.Invoke();
            Assert.IsFalse(SourceMuted("musica_exploracao") || SourceMuted("chuva") || EffectsMuted(), "tudo de volta");
        }
        finally
        {
            PlayerPrefs.SetInt(musicKey, music);
            PlayerPrefs.SetInt(allKey, all);
            PlayerPrefs.Save();
        }
    }

    static Slider VolumeSlider() => GameObject.Find("Volume").GetComponent<Slider>();

    [UnityTest]
    public IEnumerator Volume_PeloTecladoEPeloMouse_NoMenuENaPausa_FicaSalvo()
    {
        const string volumeKey = "audio.volume", allKey = "audio.allMuted";
        int volume = PlayerPrefs.GetInt(volumeKey, AudioMath.MaxVolume), all = PlayerPrefs.GetInt(allKey, 0);
        try
        {
            PlayerPrefs.DeleteKey(volumeKey);
            PlayerPrefs.DeleteKey(allKey);
            yield return LoadByPath("Menu");
            yield return Reopen("Menu");
            yield return null; yield return null;
            Assert.AreEqual(1f, AudioListener.volume, 0.001f, "começa no máximo");
            Assert.AreEqual(AudioMath.MaxVolume, VolumeSlider().value);

            yield return Tap(kb.downArrowKey);
            yield return Tap(kb.downArrowKey);
            Assert.AreSame(VolumeSlider().gameObject, UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject, "abaixo de Sair");
            Assert.IsTrue(VolumeSlider().transform.Find("VagaLume").GetComponent<Image>().enabled && !Lit("Jogar") && !Lit("Sair"), "só ele aceso");
            yield return Tap(kb.leftArrowKey);
            yield return Tap(kb.leftArrowKey);
            Assert.AreEqual(8, AudioManager.Instance.Volume, "um passo por toque");
            Assert.AreEqual(AudioMath.Gain(8), AudioListener.volume, 0.001f);
            yield return Tap(kb.upArrowKey);
            Assert.IsTrue(Lit("Sair"), "para cima, sai da barra");
            Assert.AreEqual(8, AudioManager.Instance.Volume);

            FindButton("MudoSom").onClick.Invoke();
            Assert.AreEqual("ui_som_mudo", IconOf("MudoSom"));
            VolumeSlider().value = 6f;
            Assert.IsFalse(AudioManager.Instance.AllMuted, "mexer no volume religa o som");
            Assert.AreEqual("ui_som", IconOf("MudoSom"), "e o ícone acompanha");

            yield return Reopen("Fase1");
            Assert.AreEqual(6, AudioManager.Instance.Volume, "lembrado ao abrir de novo");
            Press(kb.escapeKey); yield return null; yield return null; Release(kb.escapeKey);
            yield return null;
            Assert.AreEqual(6f, VolumeSlider().value, "a pausa mostra a escolha do menu");

            var events = UnityEngine.EventSystems.EventSystem.current;
            var area = (RectTransform)VolumeSlider().transform.Find("Vidro/Area");
            var corners = new Vector3[4];
            area.GetWorldCorners(corners);
            var pointer = new UnityEngine.EventSystems.PointerEventData(events)
            { button = UnityEngine.EventSystems.PointerEventData.InputButton.Left, position = Vector3.Lerp(corners[0], corners[2], 0.31f) };
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            events.RaycastAll(pointer, hits);
            Assert.Greater(hits.Count, 0, "o mouse alcança a barra");
            pointer.pointerCurrentRaycast = pointer.pointerPressRaycast = hits[0];
            GameObject target = UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(hits[0].gameObject, pointer, UnityEngine.EventSystems.ExecuteEvents.pointerDownHandler);
            Assert.AreSame(VolumeSlider().gameObject, target, "algo cobre a barra");
            Assert.AreEqual(3, AudioManager.Instance.Volume, "clicar leva o volume até ali");

            pointer.position = VolumeSlider().transform.Find("Texto").position;
            hits.Clear();
            events.RaycastAll(pointer, hits);
            Assert.IsTrue(hits.Count == 0 || hits[0].gameObject.GetComponentInParent<Slider>() == null, "clicar no texto não zera o volume");
        }
        finally
        {
            PlayerPrefs.SetInt(volumeKey, volume);
            PlayerPrefs.SetInt(allKey, all);
            PlayerPrefs.Save();
            AudioListener.volume = AudioMath.Gain(volume);
        }
    }

    [UnityTest]
    public IEnumerator Pausa_ParaOTempo_NaoDeixaPularAoVoltar_EVoltarAoMenuLiberaOTempo()
    {
        yield return LoadByPath("Fase1");
        stats.Reset();
        yield return Steps(40);
        PauseMenu pause = UnityEngine.Object.FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
        float y0 = rb.position.y;

        Press(kb.escapeKey); yield return null; yield return null; Release(kb.escapeKey);
        Assert.IsTrue(pause.IsPaused);
        Assert.AreEqual(0f, Time.timeScale);

        Press(kb.spaceKey); yield return null; yield return null; Release(kb.spaceKey);
        Press(kb.escapeKey); yield return null; yield return null; Release(kb.escapeKey);
        Assert.IsFalse(pause.IsPaused);
        Assert.AreEqual(1f, Time.timeScale);
        yield return Steps(15);
        Assert.AreEqual(y0, rb.position.y, 0.05f, "o pulo apertado na pausa não dispara ao voltar");

        Press(kb.escapeKey); yield return null; yield return null; Release(kb.escapeKey);
        Assert.IsTrue(pause.IsPaused);
        FindButton("VoltarAoMenu").onClick.Invoke();
        Assert.AreEqual(1f, Time.timeScale, "sair da pausa libera o tempo antes de trocar de cena");
        yield return WaitForScene("Menu");
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator Pausa_ContinuarComOBotaoDePuloDoControle_NaoFazPular()
    {
        yield return LoadByPath("Fase1");
        yield return Steps(40);
        var pause = UnityEngine.Object.FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
        float y0 = rb.position.y;
        Gamepad pad = InputSystem.AddDevice<Gamepad>("TesteControle");
        try
        {
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.Start));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return null;
            yield return null;
            Assert.IsTrue(pause.IsPaused);
            InputSystem.QueueStateEvent(pad, new GamepadState(GamepadButton.South));
            for (int i = 0; i < 10 && pause.IsPaused; i++) yield return null;
            Assert.IsFalse(pause.IsPaused, "o botão escolhe Continuar");
            float top = y0;
            for (int i = 0; i < 15; i++) { yield return Steps(1); top = Mathf.Max(top, rb.position.y); }
            Assert.AreEqual(y0, top, 0.05f, "ela não pula ao sair da pausa");
        }
        finally { InputSystem.RemoveDevice(pad); }
    }

    // The catch and the exit can happen on the same physics step: the death wins.
    [UnityTest]
    public IEnumerator Saida_TocadaNoMesmoPassoDaMorte_NaoTerminaAFase()
    {
        foreach (string scene in new[] { "Fase2", "Fase3" })
        {
            yield return LoadByPath(scene);
            stats.Reset();
            yield return Steps(20);
            Vector3 exit = UnityEngine.Object.FindFirstObjectByType<LevelExit>().transform.position;
            var house = UnityEngine.Object.FindFirstObjectByType<HouseEnding>();
            SimulationMode2D mode = Physics2D.simulationMode;
            Physics2D.simulationMode = SimulationMode2D.Script;
            try
            {
                health.HandlesDeath = true;
                Teleport(exit + Vector3.down);
                health.TakeHit(true);
                Physics2D.Simulate(0.02f);
            }
            finally { Physics2D.simulationMode = mode; }
            Assert.IsTrue(UnityEngine.Object.FindFirstObjectByType<DeathScreen>().IsOpen, scene + ": a tela de morte abriu");
            Assert.IsFalse(GameManager.Instance.IsLoading, scene + ": a próxima fase não carrega com ela morta");
            Assert.IsFalse(house != null && house.IsPlaying, scene + ": a cena final não começa com ela morta");
            Assert.IsFalse(stats.Finished, scene + ": morta não é vitória");
            Time.timeScale = 1f;
        }
    }

    static string Hint()
    {
        var t = UnityEngine.Object.FindFirstObjectByType<TutorialHints>();
        return t == null || t.Current == null ? "" : t.Current.activeInHierarchy ? t.Current.name : "apagada";
    }

    IEnumerator WaitHint(string name, string why)
    {
        for (int i = 0; i < 150 && Hint() != name; i++) yield return Steps(1);
        Assert.AreEqual(name, Hint(), why);
    }

    [UnityTest]
    public IEnumerator Tutorial_Fase1_CadaDicaSomeQuandoElaFazOQueEnsina()
    {
        yield return LoadByPath("Fase1");
        yield return WaitHint("WalkTeclado", "começa ensinando a andar");
        yield return Steps(100);
        Assert.AreEqual("WalkTeclado", Hint(), "parada, a dica continua");
        Press(kb.dKey);
        yield return Steps(35);
        Release(kb.dKey);
        yield return WaitHint("JumpTeclado", "depois de andar, o pulo");
        Press(kb.spaceKey);
        yield return Steps(3);
        Release(kb.spaceKey);
        yield return WaitHint("GlideTeclado", "depois de pular, o guarda-chuva");
        yield return Steps(40);
        Press(kb.spaceKey);
        for (int i = 0; i < 80 && player.State != PlayerState.Glide; i++) yield return Steps(1);
        Assert.AreEqual(PlayerState.Glide, player.State, "segurando o Espaço, ela plana");
        Release(kb.spaceKey);
        yield return WaitHint("", "tudo ensinado no começo: tela limpa");
        Teleport(new Vector2(23f, 1.95f));
        yield return WaitHint("AttackTeclado", "o golpe aparece antes da primeira lesma");
        Press(kb.jKey);
        yield return Steps(3);
        Release(kb.jKey);
        yield return WaitHint("", "depois do golpe, a dica some");
    }

    [UnityTest]
    public IEnumerator Tutorial_NoControle_MostraOsBotoesDele_EVoltaAoTeclado()
    {
        yield return LoadByPath("Fase1");
        yield return WaitHint("WalkTeclado", "sem controle em uso, mostra as teclas");
        Gamepad pad = InputSystem.AddDevice<Gamepad>("TesteControle");
        try
        {
            InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = Vector2.right });
            yield return WaitHint("WalkControle", "andou com o analógico");
            InputSystem.QueueStateEvent(pad, new GamepadState());
            yield return Steps(2);
            Press(kb.dKey);
            yield return Steps(5);
            StringAssert.EndsWith("Teclado", Hint(), "voltou às teclas");
            Release(kb.dKey);
        }
        finally { InputSystem.RemoveDevice(pad); }
    }

    [UnityTest]
    public IEnumerator Tutorial_Fase2_SoAEscada_EAFase3NaoTem()
    {
        yield return LoadByPath("Fase2");
        yield return Steps(20);
        Assert.AreEqual("", Hint(), "o começo da fase 2 não tem dica");
        Teleport(new Vector2(36.5f, 0.45f));
        yield return WaitHint("ClimbTeclado", "perto da escada, ensina a subir");
        Teleport(new Vector2(38.6f, 0.45f));
        Press(kb.wKey);
        yield return Steps(20);
        Release(kb.wKey);
        yield return WaitHint("", "subindo, a dica some");
        yield return LoadByPath("Fase3");
        Assert.IsNull(UnityEngine.Object.FindFirstObjectByType<TutorialHints>());
    }

    [UnityTest]
    public IEnumerator SemVidas_MostraOResultado_ERecomecaDaFase1()
    {
        yield return LoadByPath("Fase2");
        stats.Reset();
        stats.AddFirefly();
        for (int i = 0; i < 3; i++)
        {
            health.TakeHit(false);
            yield return Steps(60);
            if (SceneManager.GetActiveScene().name != "Fase2" || GameManager.Instance.IsLoading) break;
        }
        yield return WaitForScene("Fim");
        AssertResult("Acabaram as vidas", "1/" + UnityEngine.Object.FindFirstObjectByType<EndScreenController>().TotalFireflies, "C", 0, "C", 0);
        float shown = stats.PlaySeconds;
        Assert.Greater(shown, 0f);
        yield return Steps(20);
        Assert.AreEqual(shown, stats.PlaySeconds, "na tela final o tempo não corre");
        FindButton("JogarDeNovo").onClick.Invoke();
        yield return WaitForScene("Fase1");
        Assert.Less(stats.PlaySeconds, shown, "o tempo recomeça");
        Assert.AreEqual(PlayerStats.StartLives, stats.Lives);
        Assert.AreEqual(0, stats.Fireflies);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.AreEqual(2f, rb.position.x, 0.3f, "voltou ao início da fase");
    }

    DeathScreen death;

    IEnumerator LoadWithDeathScreen(string scene)
    {
        yield return LoadByPath(scene);
        stats.Reset();
        health.HandlesDeath = true;
        death = UnityEngine.Object.FindFirstObjectByType<DeathScreen>();
        Assert.IsNotNull(death, "a fase tem tela de morte");
        yield return Steps(40);
    }

    // On scene close Unity may destroy Bren before the screen: time must go back to normal anyway.
    [UnityTest]
    public IEnumerator Morte_CenaFechaComATelaAberta_NaoCongelaOJogo()
    {
        yield return LoadWithDeathScreen("Fase1");
        health.TakeHit(true);
        Assert.IsTrue(death.IsOpen, "a tela abriu");
        Assert.AreEqual(0f, Time.timeScale, "o jogo parou");
        UnityEngine.Object.DestroyImmediate(health.gameObject);
        UnityEngine.Object.DestroyImmediate(death.gameObject);
        Assert.AreEqual(1f, Time.timeScale, "o tempo voltou ao normal");
    }

    // The buttons do not respond before the fade ends.
    IEnumerator WaitButtons()
    {
        yield return null;
        Assert.IsTrue(death.IsOpen, "a tela de morte abriu");
        Assert.AreEqual(0f, Time.timeScale, "o jogo para");
        float end = Time.realtimeSinceStartup + 3f;
        while (!FindButton("VoltarAoCheckpoint").IsInteractable() && Time.realtimeSinceStartup < end) yield return null;
        yield return null;
    }

    IEnumerator Tap(KeyControl key)
    {
        Press(key); yield return null; yield return null;
        Release(key); yield return null; yield return null;
    }

    [UnityTest]
    public IEnumerator Morte_AbreATela_EOTecladoVoltaAoCheckpoint()
    {
        yield return LoadWithDeathScreen("Fase1");
        health.SetCheckpoint(new Vector2(8f, 0.45f));
        Vector2 where = rb.position;
        health.TakeHit(true);
        Assert.AreEqual(where.x, rb.position.x, 0.01f, "não teleporta antes da escolha");
        Press(kb.enterKey); yield return null; Release(kb.enterKey); yield return null;
        Assert.IsTrue(death.IsOpen, "uma tecla dada na hora da morte não escolhe");
        yield return WaitButtons();
        Assert.AreEqual("Vidas: " + (PlayerStats.StartLives - 1), GameObject.Find("VidasRestantes").GetComponent<Text>().text);

        yield return Tap(kb.escapeKey);
        Assert.IsFalse(UnityEngine.Object.FindFirstObjectByType<PauseMenu>().IsPaused, "Esc não pausa por cima");
        Assert.AreEqual(0f, Time.timeScale);
        yield return Tap(kb.spaceKey);

        yield return Tap(kb.enterKey);
        Assert.IsFalse(death.IsOpen);
        Assert.AreEqual(1f, Time.timeScale);
        yield return Steps(10);
        Assert.AreEqual(8f, rb.position.x, 0.1f, "voltou ao checkpoint");
        Assert.AreEqual(0.45f, rb.position.y, 0.1f, "o pulo apertado na tela não dispara");
        Assert.AreEqual(PlayerStats.StartLives - 1, stats.Lives, "uma morte tira uma vida");

        yield return Steps(60);
        health.TakeHit(true);
        yield return WaitButtons();
        yield return Tap(kb.escapeKey);
        FindButton("VoltarAoCheckpoint").onClick.Invoke();
        yield return null; yield return null;
        Assert.AreEqual(1f, Time.timeScale);
        yield return Tap(kb.escapeKey);
        Assert.IsTrue(UnityEngine.Object.FindFirstObjectByType<PauseMenu>().IsPaused, "depois de renascer, Esc pausa normalmente");
    }

    [UnityTest]
    public IEnumerator Morte_BotoesAceitamOMouse_EMenuPrincipalLiberaOTempo()
    {
        yield return LoadWithDeathScreen("Fase1");
        health.TakeHit(true);
        yield return WaitButtons();
        foreach (string button in new[] { "VoltarAoCheckpoint", "MenuPrincipal" })
        {
            Transform target = FindButton(button).transform;
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { position = target.position };
            var hits = new List<UnityEngine.EventSystems.RaycastResult>();
            UnityEngine.EventSystems.EventSystem.current.RaycastAll(pointer, hits);
            Assert.Greater(hits.Count, 0, "o mouse não alcança nada em " + button);
            Assert.AreSame(target.gameObject, hits[0].gameObject, "algo cobre o botão " + button);
        }
        yield return Tap(kb.downArrowKey);
        yield return Tap(kb.enterKey);
        Assert.AreEqual(1f, Time.timeScale, "sair libera o tempo antes de trocar de cena");
        yield return WaitForScene("Menu");
        Assert.AreEqual(1f, Time.timeScale);
    }

    [UnityTest]
    public IEnumerator Morte_SemVidas_LevaAoResultado_PeloTeclado()
    {
        yield return LoadWithDeathScreen("Fase1");
        stats.AddFirefly();
        Teleport(new Vector2(6f, 0.45f));
        while (stats.Lives > 1) stats.LoseLife();
        health.TakeHit(false);
        yield return WaitButtons();
        Assert.AreEqual("Ver resultado", FindButton("VoltarAoCheckpoint").GetComponentInChildren<Text>().text);
        yield return Tap(kb.enterKey);
        yield return WaitForScene("Fim");
        Assert.AreEqual("Acabaram as vidas", TextOf("Titulo"));
        yield return Tap(kb.enterKey);
        yield return WaitForScene("Fase1");
        Assert.AreEqual(PlayerStats.StartLives, stats.Lives);
        Assert.AreEqual(0, stats.Fireflies);
        Assert.AreEqual(1f, Time.timeScale);
        Assert.AreEqual(2f, rb.position.x, 0.3f, "voltou ao início da fase");
    }

    [UnityTest]
    public IEnumerator Morte_CapturaDoVilao_AbreATela_EGolpeComumNao()
    {
        yield return LoadWithDeathScreen("Fase2");
        health.TakeHit(false);
        yield return null;
        Assert.IsFalse(death.IsOpen, "perder uma vida para inimigo comum não interrompe o jogo");
        yield return Steps(60);

        ChaseTrigger trig = null;
        foreach (ChaseTrigger t in UnityEngine.Object.FindObjectsByType<ChaseTrigger>(FindObjectsSortMode.None))
            if (trig == null || t.transform.position.x < trig.transform.position.x) trig = t;
        float x = trig.transform.position.x;
        health.SetCheckpoint(new Vector2(x - 2f, 0.45f));
        Teleport(new Vector2(x + 0.3f, 0.45f));
        yield return Steps(5);
        Teleport(new Vector2(x + 1.6f, 0.45f));
        int lives = stats.Lives;
        float end = Time.realtimeSinceStartup + 10f;
        while (!death.IsOpen && Time.realtimeSinceStartup < end) yield return null;
        CatchScene scene = UnityEngine.Object.FindFirstObjectByType<CatchScene>();
        SpriteRenderer held = scene.GetComponent<SpriteRenderer>();
        SpriteRenderer bren = player.GetComponentInChildren<Animator>().GetComponent<SpriteRenderer>();
        CanvasGroup panel = GameObject.Find("PainelDeMorte").GetComponent<CanvasGroup>();
        Assert.IsTrue(scene.IsPlaying, "a cena da captura toca");
        var shown = new HashSet<string>();
        while (scene.IsPlaying && Time.realtimeSinceStartup < end + 5f)
        {
            shown.Add(held.sprite.name);
            Assert.AreEqual(0f, panel.alpha, "só escurece depois");
            Assert.IsTrue(held.enabled && !bren.enabled, "a Bren não aparece duas vezes");
            yield return null;
        }
        Assert.GreaterOrEqual(shown.Count, 6, "os quadros passam: " + string.Join(", ", shown));
        Assert.AreEqual(0f, scene.transform.position.y, 0.1f, "os pés do vilão ficam no chão");
        yield return WaitButtons();
        Assert.AreEqual(lives - 1, stats.Lives);
        Assert.IsTrue(held.enabled, "o último quadro fica atrás da tela");
        yield return Tap(kb.enterKey);
        Assert.IsFalse(held.enabled, "ao voltar, a cena some");
        yield return Steps(5);
        Assert.AreEqual(x - 2f, rb.position.x, 0.2f, "renasceu antes do bueiro");
        Assert.IsFalse(stalker.IsRecording, "a perseguição espera o gatilho");
        Assert.IsTrue(trig.Armed);
        yield return Steps(60);
        Assert.IsTrue(bren.enabled, "a Bren volta a aparecer");
    }

    [UnityTest]
    public IEnumerator Morte_SemSerCaptura_NaoTocaACena()
    {
        yield return LoadWithDeathScreen("Fase2");
        health.TakeHit(true);
        Assert.IsTrue(death.IsOpen);
        CatchScene scene = UnityEngine.Object.FindFirstObjectByType<CatchScene>();
        Assert.IsFalse(scene.IsPlaying);
        Assert.IsFalse(scene.GetComponent<SpriteRenderer>().enabled);
    }

    [UnityTest]
    public IEnumerator Fase1_FundoCobreATelaInteira_DoComecoAoFimENoAlto()
    {
        yield return BackdropCovers("Fase1", new Vector2(2f, 0.45f), new Vector2(40f, 0.45f), new Vector2(68f, 8f), new Vector2(90f, 5f), new Vector2(130f, 1.45f));
    }

    [UnityTest]
    public IEnumerator Fase2_FundoCobreATelaInteira_DoComecoAoFimENoAlto()
    {
        yield return BackdropCovers("Fase2", new Vector2(2f, 0.45f), new Vector2(55f, 6.95f), new Vector2(60f, 9f), new Vector2(113f, 0.45f), new Vector2(250f, 3f));
    }

    [UnityTest]
    public IEnumerator Fase3_FundoCobreATelaInteira_ETrocaAMataPeloCampo()
    {
        yield return BackdropCovers("Fase3", new Vector2(2f, 0.45f), new Vector2(62f, 7.95f), new Vector2(96f, 0.45f));
        SpriteRenderer Layer(string name) => GameObject.Find("FundoDaFase").transform.Find("fundo3_" + name).GetComponent<SpriteRenderer>();
        SpriteRenderer forest = Layer("medio"), field = Layer("campo_medio");
        Assert.AreEqual(1f, Mathf.Max(forest.color.a, field.color.a), 0.01f, "na passagem, um dos dois está inteiro");
        yield return BackdropCovers("Fase3", new Vector2(200f, 2f), new Vector2(420f, 1.45f));
        forest = Layer("medio"); field = Layer("campo_medio");
        Assert.IsFalse(forest.enabled, "na casa não sobra mata");
        Assert.IsTrue(field.enabled && field.color.a > 0.99f, "na casa, o campo está inteiro");
    }

    [UnityTest]
    public IEnumerator Fase3_ACasaDaBrenApareceInteira_EOPosteEhAChegada()
    {
        yield return LoadByPath("Fase3");
        yield return Steps(20);
        rb.simulated = false;
        LevelExit exit = UnityEngine.Object.FindFirstObjectByType<LevelExit>();
        var house = exit.transform.Find("CasaDaBren").GetComponent<SpriteRenderer>();
        Vector2 at = new Vector2(exit.transform.position.x + 1f, house.bounds.min.y + 0.45f);
        rb.position = at;
        rb.transform.position = at;
        float until = Time.realtimeSinceStartup + 3f;
        while (Time.realtimeSinceStartup < until) yield return null;
        Camera cam = Camera.main;
        float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
        Vector3 c = cam.transform.position;
        Assert.GreaterOrEqual(house.bounds.min.x, c.x - halfW, "não corta à esquerda");
        Assert.LessOrEqual(house.bounds.max.x, c.x + halfW, "não corta à direita");
        Assert.LessOrEqual(house.bounds.max.y, c.y + halfH, "não corta no alto");
        Bounds lamp = exit.GetComponent<Collider2D>().bounds;
        Assert.AreEqual(house.bounds.min.x + 4f / 16f, lamp.center.x, 0.05f, "a chegada fica no poste");
        Assert.AreEqual(house.bounds.min.y, lamp.min.y, 0.05f, "e encosta no chão");
        SpriteRenderer bubble = GameObject.Find("CenaFinal").transform.Find("Bolha").GetComponent<SpriteRenderer>();
        Assert.AreEqual(house.bounds.min.x + 68f / 16f, bubble.transform.parent.position.x, 0.05f, "a cena é centrada na porta");
        Vector3 b = bubble.transform.position;
        Assert.LessOrEqual(b.x + 90f / 16f, c.x + halfW, "a bolha não corta à direita");
        Assert.LessOrEqual(b.y + 140f / 16f, c.y + 135f / 16f, "nem no alto, na tela do jogo (270 px); a janela dos testes é mais baixa");
    }

    [UnityTest]
    public IEnumerator Fases1e2_TerminamNaPlacaDeMadeira_EAFase3NoPosteDaCasa()
    {
        foreach (string scene in new[] { "Fase1", "Fase2", "Fase3" })
        {
            yield return LoadByPath(scene);
            Transform exit = UnityEngine.Object.FindFirstObjectByType<LevelExit>().transform;
            Transform sign = exit.Find("Placa");
            if (scene == "Fase3") { Assert.IsNull(sign, "a casa não tem placa"); continue; }
            Assert.IsNotNull(sign, scene + ": falta a placa");
            var art = sign.GetComponent<SpriteRenderer>();
            StringAssert.StartsWith("placa_saida", art.sprite.name, scene);
            Bounds box = exit.GetComponent<Collider2D>().bounds;
            Assert.AreEqual(box.center.x, art.bounds.center.x, 0.01f, scene + ": a placa marca o ponto de chegada");
            Assert.AreEqual(box.min.y, art.bounds.min.y, 0.1f, scene + ": o pé da placa está no chão");
            Assert.AreEqual(3f, box.size.y, 0.01f, scene + ": a área de chegada não mudou");
            Assert.Less(art.bounds.max.x, GameObject.Find("ParedeFinal").GetComponent<Collider2D>().bounds.min.x, scene + ": a borda da tela não corta a ponta");
        }
    }

    HouseEnding ending;

    IEnumerator WalkToLamp(float gap)
    {
        yield return LoadByPath("Fase3");
        stats.Reset();
        yield return Steps(40);
        ending = UnityEngine.Object.FindFirstObjectByType<HouseEnding>();
        LevelExit exit = UnityEngine.Object.FindFirstObjectByType<LevelExit>();
        float ground = ending.transform.position.y;
        foreach (ChaseTrigger t in UnityEngine.Object.FindObjectsByType<ChaseTrigger>(FindObjectsSortMode.None)) t.Disarm();
        Teleport(new Vector2(exit.transform.position.x - Mathf.Max(3f, gap * 5.5f + 2.5f), ground + 0.45f));
        yield return Steps(20);
        if (gap > 0f)
        {
            stalker.Configure(1f, 1f, gap);
            stalker.BeginChase();
        }
        Press(kb.dKey);
        for (int i = 0; i < 600 && !ending.IsPlaying; i++) yield return Steps(1);
        Assert.IsTrue(ending.IsPlaying, "a cena começa no poste");
        Assert.AreEqual(gap > 0f, stalker.Gap > 0f, "o vilão vem atrás dela");
        Assert.Less(rb.position.x, ending.transform.position.x - 3f, "bem antes da porta");
        Assert.IsFalse(stalker.IsRecording, "a perseguição acabou");
    }

    [UnityTest]
    public IEnumerator Final_VilaoColadoPertoLongeOuAusente_ElaEntra_EEleNaoPassaDaBolha()
    {
        foreach (float gap in new[] { 0.15f, 0.6f, 2f, 2.4f, 0f })
        {
            yield return WalkToLamp(gap);
            string which = $"vilão a {gap} s: ";
            int lives = stats.Lives, caught = 0;
            float clock = stats.PlaySeconds, begun = Time.time, wall = ending.transform.position.x - 5.1f;
            stalker.Caught += () => caught++;
            var villain = ending.transform.Find("VilaoDaCena").GetComponent<SpriteRenderer>();
            var hits = new HashSet<string>();
            bool enclosed = false;
            Release(kb.dKey);
            Press(kb.aKey);
            Press(kb.spaceKey);
            while (ending != null && ending.IsPlaying && Time.time - begun < 20f)
            {
                yield return null;
                if (ending == null) break;
                if (villain.enabled && villain.sprite.name.StartsWith("casa_vilao")) hits.Add(villain.sprite.name);
                if (hits.Contains("casa_vilao_1"))
                {
                    enclosed = true;
                    Assert.IsTrue(ending.BubbleClosed, which + "a bolha está fechada quando ele empurra");
                    if (villain.enabled) Assert.LessOrEqual(villain.transform.position.x + 22f / 16f, wall + 0.1f, which + "ele não passa da bolha");
                }
            }
            Release(kb.aKey);
            Release(kb.spaceKey);
            Assert.IsTrue(enclosed, which + "ele bateu e empurrou");
            Assert.AreEqual(6, hits.Count, which + "todas as poses aparecem: " + string.Join(", ", hits));
            Assert.IsTrue(ending.InsideHouse && ending.VillainGone, which + "ela entrou e ele fugiu");
            Assert.AreEqual(0, caught, which + "ela não foi pega");
            Assert.AreEqual(lives, stats.Lives, which + "nem perdeu vida");
            Assert.AreEqual(clock, stats.PlaySeconds, 0.001f, which + "o relógio parou no poste");
            Debug.Log($"[FINAL] {which}{Time.time - begun:F1} s de cena");
            Assert.That(Time.time - begun, Is.InRange(3f, 11f), which + "duração da cena (na janela estreita dos testes ele some antes)");
            yield return WaitForScene("Fim");
        }
    }

    [UnityTest]
    public IEnumerator Final_PausaCongelaACena_OEnterDaPausaNaoPula_EDepoisOEnterPula()
    {
        yield return WalkToLamp(1f);
        Release(kb.dKey);
        yield return new WaitForSeconds(0.4f);
        Press(kb.escapeKey);
        yield return null;
        yield return null;
        Release(kb.escapeKey);
        var pause = UnityEngine.Object.FindFirstObjectByType<PauseMenu>();
        Assert.IsTrue(pause.IsPaused);
        Vector3 bren = player.transform.position, villain = stalker.transform.position;
        for (int i = 0; i < 30; i++) yield return null;
        Assert.AreEqual(bren, player.transform.position, "a Bren para");
        Assert.AreEqual(villain, stalker.transform.position, "o vilão para");
        Press(kb.enterKey);
        for (int i = 0; i < 10 && pause.IsPaused; i++) yield return null;
        Assert.IsFalse(pause.IsPaused, "a pausa fechou");
        for (int i = 0; i < 5; i++) yield return null;
        Release(kb.enterKey);
        Assert.IsTrue(ending.IsPlaying, "o Enter da pausa não pula a cena");
        yield return new WaitForSeconds(0.2f);
        Press(kb.enterKey);
        yield return WaitForScene("Fim");
        Release(kb.enterKey);
        Assert.IsTrue(stats.Finished, "pular a cena também conta como vitória");
    }

    [UnityTest]
    public IEnumerator PlaytestDoFinal_AsQuatroSituacoesChegamAoPoste()
    {
        yield return LoadByPath("Menu");
        var go = new GameObject("PlaytestFinal");
        UnityEngine.Object.DontDestroyOnLoad(go);
        var playtest = go.AddComponent<PlaytestFinal>();
        try
        {
            KeyControl[] keys = { kb.digit1Key, kb.digit2Key, kb.digit3Key, kb.digit4Key };
            for (int i = 0; i < keys.Length; i++)
            {
                string which = $"opção {i + 1}: ";
                Press(keys[i]);
                yield return null;
                yield return null;
                Release(keys[i]);
                Assert.AreEqual(i, playtest.Option, which + "a tecla escolhe");
                yield return WaitForScene("Fase3");
                ending = UnityEngine.Object.FindFirstObjectByType<HouseEnding>();
                float lamp = UnityEngine.Object.FindFirstObjectByType<LevelExit>().transform.position.x;
                yield return Steps(60);
                Assert.AreEqual(lamp - 16f, rb.position.x, 0.2f, which + "começa perto da casa");
                Assert.IsFalse(stalker.IsRecording, which + "parada, o vilão não vem");
                Assert.AreEqual(PlayerStats.StartLives, stats.Lives, which + "vidas cheias");
                Press(kb.dKey);
                bool seen = false;
                for (int s = 0; s < 400 && !ending.IsPlaying; s++) { seen |= stalker.IsHunting; yield return Steps(1); }
                Release(kb.dKey);
                Assert.IsTrue(ending.IsPlaying, which + "chega ao poste");
                Assert.AreEqual(i < 3, seen, which + "o vilão corre atrás dela, menos na opção 4");
                Assert.AreEqual(PlayerStats.StartLives, stats.Lives, which + "sem ser pega no caminho");
                Debug.Log($"[FINAL] playtest {which}vilão a {stalker.Gap:F2} s no poste");
                yield return WaitForScene("Fim", 15f);
            }
            GameManager.Instance.NewGame();
            yield return WaitForScene("Fase3");
        }
        finally { UnityEngine.Object.Destroy(go); }
    }

    IEnumerator BackdropCovers(string scene, params Vector2[] places)
    {
        yield return LoadByPath(scene);
        yield return Steps(20);
        rb.simulated = false;
        Camera cam = Camera.main;
        var layers = GameObject.Find("FundoDaFase").GetComponentsInChildren<ParallaxLayer>();
        foreach (Vector2 at in places)
        {
            rb.position = at;
            rb.transform.position = at;
            float end = Time.realtimeSinceStartup + 4f;
            Vector3 last;
            do { last = cam.transform.position; for (int i = 0; i < 10; i++) yield return null; }
            while ((cam.transform.position - last).sqrMagnitude > 0.0001f && Time.realtimeSinceStartup < end);
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            Vector3 c = cam.transform.position;
            int covering = 0;
            foreach (ParallaxLayer layer in layers)
            {
                Bounds b = layer.GetComponent<SpriteRenderer>().bounds;
                if (b.size.x < 100f) continue;
                covering++;
                Assert.LessOrEqual(b.min.x, c.x - halfW, $"{layer.name} acaba à esquerda em {at}");
                Assert.GreaterOrEqual(b.max.x, c.x + halfW, $"{layer.name} acaba à direita em {at}");
                Assert.GreaterOrEqual(b.max.y, c.y + halfH, $"{layer.name} acaba no alto em {at}");
                Assert.LessOrEqual(b.min.y, c.y - halfH, $"{layer.name} acaba embaixo em {at}");
            }
            Assert.AreEqual(scene == "Fase3" ? 6 : 4, covering, "todas as camadas");
        }
    }

    [UnityTest]
    public IEnumerator Fase2_Espirito_SeEscondeQuandoElaChega_EVoltaDepois()
    {
        yield return LoadByPath("Fase2");
        yield return Steps(20);
        rb.simulated = false;
        SpiritPeek[] all = UnityEngine.Object.FindObjectsByType<SpiritPeek>(FindObjectsSortMode.None);
        Assert.GreaterOrEqual(all.Length, 6, "há espíritos na fase");
        SpiritPeek seen = null;
        foreach (SpiritPeek s in all)
            if (ScreenGate.IsOnScreen(Camera.main, s.transform.position, 0f) && Mathf.Abs(s.transform.position.x - rb.position.x) > 6f) seen = s;
        Assert.IsNotNull(seen, "logo no começo dá para ver um");
        Assert.AreEqual(0f, seen.Hidden, 0.001f, "longe, ele olha");
        for (int i = 0; i < 600 && seen.Hidden < 1f; i++)
        {
            Vector2 p = new Vector2(Mathf.MoveTowards(rb.position.x, seen.transform.position.x, 0.1f), 0.45f);
            rb.position = p;
            rb.transform.position = p;
            yield return new WaitForFixedUpdate();
        }
        Assert.AreEqual(1f, seen.Hidden, 0.001f, "perto, ele se esconde");
    }

    static List<LilyPad> PadsByX()
    {
        var pads = new List<LilyPad>(UnityEngine.Object.FindObjectsByType<LilyPad>(FindObjectsSortMode.None));
        pads.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
        return pads;
    }

    [UnityTest]
    public IEnumerator VitoriaRegia_BalancaComElaEmCima_EDeixaPular()
    {
        yield return LoadByPath("Fase2");
        stats.Reset();
        yield return Steps(40);
        LilyPad pad = PadsByX()[0];
        float home = pad.transform.position.y;
        Teleport(new Vector2(pad.transform.position.x, home + 3f));
        for (int i = 0; i < 90 && !pad.Ridden; i++) yield return new WaitForFixedUpdate();
        Assert.IsTrue(pad.Ridden, "pousou");
        float min = 0f, rebound = -1f;
        int inAir = 0;
        for (int i = 0; i < 45; i++)
        {
            yield return new WaitForFixedUpdate();
            if (pad.Offset < min) { min = pad.Offset; rebound = min; }
            rebound = Mathf.Max(rebound, pad.Offset);
            if (i > 2 && player.State != PlayerState.Idle) inAir++;
            Assert.AreEqual(pad.GetComponent<Rigidbody2D>().position.y + 0.45f, rb.position.y, 0.09f, "ela vai junto, passo " + i);
        }
        Assert.Less(min, -0.15f, "desceu com o peso");
        Assert.Greater(rebound - min, 0.1f, "e voltou a subir");
        Assert.LessOrEqual(inAir, 1, "parada, ela não pisca para a pose de queda");
        Assert.AreEqual(PlayerStats.StartLives, stats.Lives, "balançar não a molha");
        Press(kb.spaceKey);
        yield return Steps(4);
        Release(kb.spaceKey);
        Assert.Greater(rb.linearVelocity.y, 3f, "pula de cima da folha");
    }

    [UnityTest]
    public IEnumerator VitoriaRegia_AfundaSeElaFicar_EVoltaABoiar()
    {
        yield return LoadByPath("Fase2");
        stats.Reset();
        yield return Steps(40);
        LilyPad pad = PadsByX()[0];
        float home = pad.transform.position.y;
        Teleport(new Vector2(pad.transform.position.x, home + 0.6f));
        int steps = 0;
        while (stats.Lives == PlayerStats.StartLives && steps++ < 200) yield return new WaitForFixedUpdate();
        Assert.AreEqual(PlayerStats.StartLives - 1, stats.Lives, "ficou parada: a água a pegou");
        Assert.Greater(steps * Time.fixedDeltaTime, 1.7f, "dá tempo de pular");
        yield return Steps(250);
        Assert.AreEqual(LilyPadMotion.Phase.Floating, pad.State, "voltou a boiar");
        Assert.AreEqual(home, pad.transform.position.y, 0.03f, "no mesmo lugar");
    }

    [UnityTest]
    public IEnumerator Lagos_AtravessaPulandoDeFolhaEmFolha_SemItem()
    {
        yield return LoadByPath("Fase2");
        yield return Steps(40);
        foreach (EnemyHealth e in UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) e.gameObject.SetActive(false);
        RemoveItems();
        int ground = LayerMask.GetMask("Ground"), lakes = 0;
        foreach (Hazard h in UnityEngine.Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None))
        {
            if (h.name != "Lago") continue;
            lakes++;
            Bounds b = h.GetComponent<Collider2D>().bounds;
            health.enabled = false;
            health.enabled = true;
            stats.Reset();
            Teleport(new Vector2(b.min.x - 2.5f, b.max.y + 0.75f));
            yield return Steps(10);
            Press(kb.dKey);
            int jumps = 0;
            for (int i = 0; i < 700 && rb.position.x < b.max.x + 0.6f; i++)
            {
                bool standing = player.State == PlayerState.Walk || player.State == PlayerState.Idle;
                if (standing && rb.position.x < b.max.x && Physics2D.Raycast(rb.position + Vector2.right * 0.25f, Vector2.down, 0.9f, ground).collider == null)
                {
                    jumps++;
                    Press(kb.spaceKey);
                    yield return Steps(18);
                    Release(kb.spaceKey);
                }
                yield return new WaitForFixedUpdate();
            }
            Release(kb.dKey);
            Assert.Greater(rb.position.x, b.max.x + 0.5f, $"não atravessou o lago de {b.size.x:F0} blocos (parou em {rb.position})");
            Assert.AreEqual(PlayerStats.StartLives, stats.Lives, $"caiu no lago de {b.size.x:F0} blocos");
            Assert.AreEqual(b.size.x > 12f ? 4 : 2, jumps, "um pulo por vão");
        }
        Assert.AreEqual(2, lakes, "um lago de uma folha e um de três");
    }

    // The camera offset uses the real clock; the tests do not (see TestSpeed).
    static IEnumerator WaitScreenX(CinemachinePositionComposer composer, float x)
    {
        float end = Time.realtimeSinceStartup + 3f;
        while (Mathf.Abs(composer.Composition.ScreenPosition.x - x) > 0.001f && Time.realtimeSinceStartup < end) yield return null;
    }

    [UnityTest]
    public IEnumerator Camera_SegueAProtagonista_ENaPerseguicaoDesloca()
    {
        yield return LoadByPath("Fase2");
        stats.Reset();
        yield return Steps(40);
        Camera cam = Camera.main;
        Assert.IsNotNull(cam.GetComponent<CinemachineBrain>());
        Teleport(new Vector2(30f, 0.45f));
        yield return Steps(150);
        Assert.AreEqual(30f, cam.transform.position.x, 1.5f, "a câmera acompanha");

        var composer = UnityEngine.Object.FindFirstObjectByType<CinemachinePositionComposer>();
        Assert.AreEqual(0f, composer.Composition.ScreenPosition.x, 0.001f);
        ChaseTrigger trig = null;
        foreach (ChaseTrigger t in UnityEngine.Object.FindObjectsByType<ChaseTrigger>(FindObjectsSortMode.None))
            if (trig == null || t.transform.position.x < trig.transform.position.x) trig = t;
        Teleport(trig.transform.position - Vector3.up * 3.5f + Vector3.left * 0.1f);
        yield return Steps(40);
        Assert.IsTrue(stalker.IsRecording, "a perseguição começou");
        yield return WaitScreenX(composer, 0.1f);
        Assert.AreEqual(0.1f, composer.Composition.ScreenPosition.x, 0.001f, "protagonista a 60% da tela");
        stalker.EndChase();
        yield return WaitScreenX(composer, 0f);
        Assert.AreEqual(0f, composer.Composition.ScreenPosition.x, 0.001f, "volta ao centro");
    }

    [UnityTest]
    public IEnumerator Fase2_VilaoSaiDoBueiro_SoQuandoElaSeAfasta()
    {
        yield return LoadByPath("Fase2");
        stats.Reset();
        yield return Steps(40);
        ChaseTrigger trig = null;
        foreach (ChaseTrigger t in UnityEngine.Object.FindObjectsByType<ChaseTrigger>(FindObjectsSortMode.None))
            if (trig == null || t.transform.position.x < trig.transform.position.x) trig = t;
        Transform drain = null;
        foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
            if (t.name == "Bueiro" && (drain == null || Mathf.Abs(t.position.x - trig.transform.position.x) < Mathf.Abs(drain.position.x - trig.transform.position.x))) drain = t;
        Assert.IsNotNull(drain, "cada gatilho tem um bueiro");

        Teleport(new Vector2(trig.transform.position.x + 0.3f, 0.45f));
        yield return Steps(400);   // Standing for 8 s: the villain used to come out at 6 s.
        Assert.IsTrue(stalker.IsRecording, "a perseguição começou");
        Assert.IsFalse(stalker.IsHunting, "parada perto do bueiro, o vilão não sai");

        yield return RunBot(rb.position.x, 600, () => stalker.IsHunting);
        Assert.IsTrue(stalker.IsHunting, "correndo para longe, o vilão sai (x " + botX + ")");
        Assert.GreaterOrEqual(rb.position.x - drain.position.x, 13.5f, "sai quando ela está à distância de sempre");
        Assert.AreEqual(drain.position.x, stalker.transform.position.x, 1f, "sai do bueiro");
        Debug.Log($"[BUEIRO] vantagem ao sair: {stalker.Gap:F2} s, Bren a {rb.position.x - drain.position.x:F1} blocos");
    }

    // Dying before the drain and staying close used to leave the villain idle.
    IEnumerator RespawnAndLureVillainOut()
    {
        yield return LoadByPath("Fase2");
        stats.Reset();
        yield return Steps(40);
        ChaseTrigger trig = null;
        foreach (ChaseTrigger t in UnityEngine.Object.FindObjectsByType<ChaseTrigger>(FindObjectsSortMode.None))
            if (trig == null || t.transform.position.x < trig.transform.position.x) trig = t;
        drainX = trig.transform.position.x;
        PlayerHealth health = player.GetComponent<PlayerHealth>();
        health.SetCheckpoint(new Vector2(drainX - 2f, 0.45f));
        Teleport(new Vector2(drainX + 0.3f, 0.45f));
        yield return Steps(5);
        Assert.IsTrue(stalker.IsRecording, "a perseguição começou");
        health.TakeHit(true);
        yield return Steps(60);
        Assert.IsFalse(stalker.IsRecording, "renasceu antes do bueiro: a perseguição espera");
        Teleport(new Vector2(drainX + 0.3f, 0.45f));
        yield return Steps(5);
        Teleport(new Vector2(drainX + 1.6f, 0.45f));
        yield return Steps(5);
        Assert.IsTrue(stalker.IsEmerging, "ele começa a sair");
        caught = 0;
        stalker.Caught += CountCaught;
    }

    float drainX;
    int caught;
    void CountCaught() { caught++; }

    [UnityTest]
    public IEnumerator Bueiro_ParadaPertoDepoisDeRenascer_VilaoAtaca()
    {
        yield return RespawnAndLureVillainOut();
        yield return Steps(100);
        Assert.AreEqual(0, caught, "enquanto ele sai, ela tem tempo de fugir");
        yield return Steps(200);
        stalker.Caught -= CountCaught;
        Assert.AreEqual(1, caught, "parada na frente dele, é pega");
    }

    [UnityTest]
    public IEnumerator Bueiro_EncostarNoVilaoForaDoBueiro_Pega()
    {
        yield return RespawnAndLureVillainOut();
        for (int i = 0; i < 200 && stalker.IsEmerging; i++) yield return Steps(1);
        Assert.AreEqual(0, caught, "ainda não encostou");
        Teleport(new Vector2(drainX + 0.2f, 0.45f));
        yield return Steps(5);
        stalker.Caught -= CountCaught;
        Assert.AreEqual(1, caught, "encostar nele fora do bueiro pega na hora");
    }

    [UnityTest]
    public IEnumerator Fases_NaoMostramOVazioNasPontas()
    {
        foreach (string scene in new[] { "Fase1", "Fase2", "Fase3" })
        {
            yield return LoadByPath(scene);
            LevelBoundsCamera bounds = UnityEngine.Object.FindFirstObjectByType<LevelBoundsCamera>();
            Assert.IsNotNull(bounds, scene + " sem limite de câmera");
            Vector3 exit = UnityEngine.Object.FindFirstObjectByType<LevelExit>().transform.position;
            foreach (Vector2 p in new[] { new Vector2(bounds.MinX + 0.4f, 0.45f), new Vector2(exit.x - 1.5f, exit.y - 0.5f) })
            {
                Teleport(p);
                yield return new WaitForSeconds(1.5f);
                Camera cam = Camera.main;
                float half = cam.orthographicSize * cam.aspect, x = cam.transform.position.x, bottom = cam.transform.position.y - cam.orthographicSize;
                Assert.GreaterOrEqual(x - half, bounds.MinX - 0.07f, $"{scene}: vazio à esquerda");
                Assert.LessOrEqual(x + half, bounds.MaxX + 0.07f, $"{scene}: vazio à direita");
                Assert.Less(Mathf.Abs(rb.position.x - x), half, "a Bren continua na tela");
                foreach (SpriteRenderer sr in UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None))
                    if (sr.name == "TerraFunda") Assert.Less(sr.bounds.min.y, bottom, $"{scene}: vazio embaixo em x {sr.bounds.center.x:F0}");
            }
            Assert.IsNull(GameObject.Find("Poca"), scene + ": poça provisória sob a lesma");
        }
    }

    [UnityTest]
    public IEnumerator Escada_AnimaSubindo_EParaQuandoElaPara()
    {
        yield return LoadByPath("Fase2");
        Animator anim = player.GetComponentInChildren<Animator>();
        SpriteRenderer sr = anim.GetComponent<SpriteRenderer>();
        Teleport(new Vector2(38.6f, 0.45f));
        yield return Steps(5);
        Press(kb.wKey);
        var seen = new HashSet<string>();
        for (int i = 0; i < 40; i++) { yield return new WaitForFixedUpdate(); if (player.Climbing) seen.Add(sr.sprite.name); }
        Assert.GreaterOrEqual(seen.Count, 4, "os 4 quadros aparecem: " + string.Join(", ", seen));
        Release(kb.wKey);
        yield return Steps(3);
        Assert.IsTrue(player.Climbing, "continua segurando na escada");
        StringAssert.StartsWith("bren_escalar", sr.sprite.name);
        string still = sr.sprite.name;
        for (int i = 0; i < 30; i++) { yield return new WaitForFixedUpdate(); Assert.AreEqual(still, sr.sprite.name, "parada, não mexe"); }
        Press(kb.spaceKey);
        yield return Steps(3);
        Release(kb.spaceKey);
        Assert.AreEqual(1f, anim.speed, "ao sair da escada a animação volta");
        StringAssert.DoesNotStartWith("bren_escalar", sr.sprite.name);
    }

    [UnityTest]
    public IEnumerator Morcego_FechaNoMergulho_EVoltaABaterAsAsas()
    {
        yield return LoadByPath("Fase2");
        stats.Reset();
        yield return Steps(40);
        UmbrellaBat bat = null;
        foreach (UmbrellaBat b in UnityEngine.Object.FindObjectsByType<UmbrellaBat>(FindObjectsSortMode.None))
            if (bat == null || b.transform.position.x < bat.transform.position.x) bat = b;
        var sr = bat.GetComponent<SpriteRenderer>();
        Teleport(new Vector2(33f, 0.45f));
        var flying = new HashSet<string>();
        bool dived = false;
        for (int i = 0; i < 500 && flying.Count < 4; i++)
        {
            yield return new WaitForFixedUpdate();
            bool closed = sr.sprite.name == "morcego_guardachuva_4";
            if (closed) dived = true;
            else if (dived) flying.Add(sr.sprite.name);
        }
        Assert.IsTrue(dived, "fecha ao mergulhar");
        Assert.AreEqual(4, flying.Count, "volta a bater as asas: " + string.Join(", ", flying));
    }

    [UnityTest]
    public IEnumerator Planar_DuraUmSegundoEMeio_EVoltaAoTocarOChao()
    {
        yield return LoadByPath("Fase1");
        yield return Steps(20);
        Teleport(new Vector2(2f, 16f));
        Press(kb.spaceKey);
        int waited = 0, gliding = 0;   // At high speed the key is read a few steps later, so it counts from the start of the glide.
        while (player.State != PlayerState.Glide && waited < 40) { yield return new WaitForFixedUpdate(); waited++; }
        while (player.State == PlayerState.Glide && gliding < 200) { yield return new WaitForFixedUpdate(); gliding++; }
        Debug.Log($"[VOO] começou {waited} passos depois da tecla, durou {gliding}, terminou em y={rb.position.y:0.0}");
        Assert.AreEqual(PlayerState.Fall, player.State, "o voo acabou no ar, não por tocar o chão");
        Assert.AreEqual(1.5f, gliding * Time.fixedDeltaTime, 0.05f, "segundos planando com o Espaço segurado");

        Teleport(new Vector2(2f, 16f));   // Still in the air: pressing again must not give the glide back.
        Release(kb.spaceKey);
        yield return Steps(3);
        Press(kb.spaceKey);
        yield return Steps(5);
        Assert.AreEqual(PlayerState.Fall, player.State, "sem tocar o chão, não plana de novo");
        Release(kb.spaceKey);
        for (int i = 0; i < 200 && player.State != PlayerState.Idle; i++) yield return new WaitForFixedUpdate();
        Assert.AreEqual(PlayerState.Idle, player.State, "pousou");

        Teleport(new Vector2(2f, 16f));
        Press(kb.spaceKey);
        for (int i = 0; i < 40 && player.State != PlayerState.Glide; i++) yield return new WaitForFixedUpdate();
        Assert.AreEqual(PlayerState.Glide, player.State, "depois do chão, plana de novo");
        Release(kb.spaceKey);
    }

    [UnityTest]
    public IEnumerator Planar_SoltouNoAr_NaoAbreDeNovo_ENaoDaParaBurlarComToques()
    {
        yield return LoadByPath("Fase1");
        yield return Steps(20);
        Teleport(new Vector2(2f, 16f));
        Press(kb.spaceKey);
        for (int i = 0; i < 40 && player.State != PlayerState.Glide; i++) yield return new WaitForFixedUpdate();
        Assert.AreEqual(PlayerState.Glide, player.State, "abriu");
        yield return Steps(15);
        int opened = 0;
        Action count = () => opened++;
        player.GlideOpened += count;
        for (int tap = 0; tap < 6 && player.State != PlayerState.Idle; tap++)
        {
            Release(kb.spaceKey);
            yield return Steps(4);
            Press(kb.spaceKey);
            yield return Steps(4);
        }
        Assert.AreEqual(0, opened, "aos toques, não abre outra vez no mesmo salto");
        Release(kb.spaceKey);
        for (int i = 0; i < 200 && player.State != PlayerState.Idle; i++) yield return new WaitForFixedUpdate();
        Assert.AreEqual(PlayerState.Idle, player.State, "pousou");
        Teleport(new Vector2(2f, 16f));
        Press(kb.spaceKey);
        for (int i = 0; i < 40 && player.State != PlayerState.Glide; i++) yield return new WaitForFixedUpdate();
        player.GlideOpened -= count;
        Assert.AreEqual(1, opened, "no salto seguinte, abre de novo");
        Release(kb.spaceKey);
    }

    static WaterSplash ActiveSplash() => UnityEngine.Object.FindFirstObjectByType<WaterSplash>();

    // On dry ground: during the chase some bats are over water.
    static EnemyHealth FirstEnemy(Type type)
    {
        Component first = null;
        foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsByType(type, FindObjectsSortMode.None))
        {
            var c = (Component)o;
            if (first == null || c.transform.position.x < first.transform.position.x) first = c;
        }
        Assert.IsNotNull(first, type.Name);
        return first.GetComponent<EnemyHealth>();
    }

    [UnityTest]
    public IEnumerator Monstros_ViramAgua_RespingamNoChao_EVoltamInteiros()
    {
        yield return LoadByPath("Fase2");
        stats.Reset();
        yield return Steps(40);
        foreach ((Type type, string sheet) in new[] { (typeof(PuddleSlug), "lesma_derrete"), (typeof(FrogHopper), "sapo_derrete"), (typeof(UmbrellaBat), "morcego_derrete") })
        {
            EnemyHealth enemy = FirstEnemy(type);
            var sr = enemy.GetComponentInChildren<SpriteRenderer>();
            string normal = sr.sprite.name;
            Vector3 before = enemy.transform.position;
            float floor = Physics2D.Raycast(before + Vector3.up * 0.1f, Vector2.down, 30f, LayerMask.GetMask("Ground")).point.y;
            Assert.IsNull(ActiveSplash());
            enemy.Defeat();
            var seen = new HashSet<string>();
            for (int i = 0; i < 150 && enemy.gameObject.activeSelf; i++) { yield return null; seen.Add(sr.sprite.name); }
            Assert.IsFalse(enemy.gameObject.activeSelf, sheet + ": some depois de virar água");
            Assert.IsTrue(seen.Contains(sheet + "_3") && seen.Count >= 2, sheet + ": " + string.Join(", ", seen));
            WaterSplash splash = ActiveSplash();
            Assert.IsNotNull(splash, sheet + ": respinga");
            Assert.AreEqual(before.x, splash.transform.position.x, 0.05f);
            Assert.AreEqual(floor, splash.transform.position.y, 0.05f, sheet + ": no chão");
            yield return Steps(40);
            Assert.IsNull(ActiveSplash(), "o respingo some e volta para a reserva");

            enemy.Revive();
            Assert.IsTrue(enemy.gameObject.activeSelf && !enemy.Defeated && enemy.GetComponent<Collider2D>().enabled);
            Assert.AreEqual(normal, sr.sprite.name, "volta com o desenho de antes");
            Assert.AreEqual(before.y, enemy.transform.position.y, 0.05f);
        }
    }

    [UnityTest]
    public IEnumerator Monstros_RenascerNoMeioDoDerretimento_TrazInteiros()
    {
        yield return LoadByPath("Fase2");
        yield return Steps(40);
        foreach (Type type in new[] { typeof(PuddleSlug), typeof(FrogHopper), typeof(UmbrellaBat) })
        {
            var enemy = ((MonoBehaviour)UnityEngine.Object.FindFirstObjectByType(type)).GetComponent<EnemyHealth>();
            var sr = enemy.GetComponentInChildren<SpriteRenderer>();
            enemy.Defeat();
            yield return Steps(8);
            Assert.IsTrue(enemy.gameObject.activeSelf, "ainda derretendo");
            StringAssert.Contains("derrete", sr.sprite.name);
            enemy.Revive();
            yield return Steps(60);
            Assert.IsTrue(enemy.gameObject.activeSelf && !enemy.Defeated, type.Name + " não some depois de renascer");
            Assert.IsFalse(sr.sprite.name.Contains("derrete"), type.Name + ": " + sr.sprite.name);
            Assert.IsNull(ActiveSplash(), "sem respingo de quem voltou");
        }
    }

    [UnityTest]
    public IEnumerator Estocada_NoChao_NoAr_EPlanando_MostraOGuardaChuva_EVoltaAoNormal()
    {
        yield return LoadByPath("Fase1");
        yield return Steps(20);
        var sr = player.GetComponentInChildren<SpriteRenderer>();
        foreach (string where in new[] { "chão", "ar", "planando" })
        {
            Teleport(new Vector2(2f, where == "chão" ? 0.45f : 16f));
            yield return Steps(where == "chão" ? 30 : 5);
            if (where == "planando")
            {
                Press(kb.spaceKey);
                for (int i = 0; i < 40 && player.State != PlayerState.Glide; i++) yield return new WaitForFixedUpdate();
                Assert.AreEqual(PlayerState.Glide, player.State, "abriu o guarda-chuva");
            }
            var seen = new HashSet<string>();
            Press(kb.jKey);
            float start = Time.time;
            while (Time.time - start < 0.4f)
            {
                yield return null;
                if (player.State == PlayerState.Attack) seen.Add(sr.sprite.name);
            }
            Release(kb.jKey);
            Assert.IsTrue(seen.Contains("bren_golpe_1") && seen.Contains("bren_golpe_2") && seen.Contains("bren_golpe_3"), where + ": " + string.Join(", ", seen));
            Assert.AreNotEqual(PlayerState.Attack, player.State, where + ": o golpe acabou");
            StringAssert.DoesNotContain("golpe", sr.sprite.name, where + ": voltou ao desenho normal");
            if (where == "planando") Assert.AreEqual(PlayerState.Glide, player.State, "segue planando depois do golpe");
            Release(kb.spaceKey);
            yield return Steps(10);
        }
    }

    [UnityTest]
    public IEnumerator Estocada_AcertaAteAPonteira_ENaoAlem()
    {
        yield return LoadByPath("Fase2");
        yield return Steps(40);
        EnemyHealth slug = FirstEnemy(typeof(PuddleSlug));
        slug.GetComponent<PuddleSlug>().enabled = false;
        Collider2D box = slug.GetComponent<Collider2D>();
        foreach (float side in new[] { 1f, -1f })
        {
            foreach ((float distance, bool hits) in new[] { (2.2f, false), (1.75f, true) })
            {
                Bounds b = box.bounds;
                float edge = side > 0f ? b.min.x : b.max.x;
                Teleport(new Vector2(edge - side * distance, b.min.y + 0.45f));
                KeyControl walk = side > 0f ? kb.dKey : kb.aKey;
                Press(walk);
                yield return Steps(2);
                Release(walk);
                yield return Steps(3);
                Teleport(new Vector2(edge - side * distance, b.min.y + 0.45f));
                slug.Revive();
                yield return Steps(25);
                Assert.AreEqual(side < 0f, player.FacingLeft, "virada para a lesma");
                int left = slug.HitsLeft;
                Press(kb.jKey);
                yield return Steps(15);
                Release(kb.jKey);
                Assert.AreEqual(hits ? left - 1 : left, slug.HitsLeft, $"lado {side}, a {distance} blocos, Bren em {rb.position}, lesma em {box.bounds}");
                yield return Steps(20);
            }
        }
    }

    [UnityTest]
    public IEnumerator Monstros_ApanhandoSemCair_LevamSusto_EVoltamAoNormal()
    {
        yield return LoadByPath("Fase2");
        yield return Steps(40);
        foreach ((Type type, string sheet) in new[] { (typeof(PuddleSlug), "lesma_apanha"), (typeof(FrogHopper), "sapo_apanha") })
        {
            EnemyHealth enemy = FirstEnemy(type);
            var sr = enemy.GetComponentInChildren<SpriteRenderer>();
            Assert.IsTrue(enemy.TakeHit(1f));
            var seen = new HashSet<string>();
            for (int i = 0; i < 100 && (i < 2 || sr.sprite.name.Contains("apanha")); i++) { yield return null; seen.Add(sr.sprite.name); }
            Assert.IsTrue(seen.Contains(sheet + "_0") || seen.Contains(sheet + "_1"), string.Join(", ", seen));
            Assert.IsTrue(seen.Contains(sheet + "_2"), string.Join(", ", seen));
            Assert.IsFalse(sr.sprite.name.Contains("apanha"), "voltou ao desenho normal: " + sr.sprite.name);
            Assert.AreEqual(Color.white, sr.color, "sem vermelho no fim");
            Assert.IsFalse(enemy.Defeated);
        }
    }

    [UnityTest]
    public IEnumerator Monstros_DerrotadosNoMeioDoSusto_VoltamComODesenhoNormal()
    {
        yield return LoadByPath("Fase2");
        yield return Steps(40);
        foreach (Type type in new[] { typeof(PuddleSlug), typeof(FrogHopper) })
        {
            EnemyHealth enemy = FirstEnemy(type);
            var sr = enemy.GetComponentInChildren<SpriteRenderer>();
            enemy.TakeHit(1f);
            yield return new WaitForFixedUpdate();
            enemy.Defeat();
            yield return Steps(5);
            StringAssert.Contains("derrete", sr.sprite.name);
            for (int i = 0; i < 150 && enemy.gameObject.activeSelf; i++) yield return null;
            Assert.IsFalse(enemy.gameObject.activeSelf);
            enemy.Revive();
            Assert.IsFalse(sr.sprite.name.Contains("apanha") || sr.sprite.name.Contains("derrete"), sr.sprite.name);
            Assert.AreEqual(Color.white, sr.color);
        }
    }

    // Thorns and mud share the water layer, but the splash must be on the ground.
    [UnityTest]
    public IEnumerator Morcego_DerrotadoSobreEspinhosOuLama_RespingaNoChao()
    {
        yield return LoadByPath("Fase2");
        yield return Steps(20);
        EnemyHealth bat = FirstEnemy(typeof(UmbrellaBat));
        foreach (string obstacle in new[] { "Espinhos", "PocaDeLama" })
        {
            GameObject go = GameObject.Find(obstacle);
            Assert.IsNotNull(go, obstacle);
            bat.GetComponent<UmbrellaBat>().enabled = false;
            var above = new Vector3(go.transform.position.x, go.transform.position.y + 2f, 0f);
            bat.GetComponent<Rigidbody2D>().position = above;
            bat.transform.position = above;
            yield return Steps(2);
            float floor = Physics2D.Raycast(above, Vector2.down, 30f, LayerMask.GetMask("Ground")).point.y;
            bat.Defeat();
            for (int i = 0; i < 200 && ActiveSplash() == null; i++) yield return null;
            Assert.IsNotNull(ActiveSplash(), obstacle);
            Assert.AreEqual(floor, ActiveSplash().transform.position.y, 0.05f, obstacle);
            yield return Steps(40);
            bat.Revive();
        }
    }

    // Some chase bats are over water: the drop must stop at the surface.
    [UnityTest]
    public IEnumerator Morcego_DerrotadoSobreAAgua_RespingaNaSuperficie()
    {
        yield return LoadByPath("Fase3");
        yield return Steps(20);
        int tested = 0;
        foreach (UmbrellaBat bat in UnityEngine.Object.FindObjectsByType<UmbrellaBat>(FindObjectsSortMode.None))
            foreach (Hazard h in UnityEngine.Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None))
            {
                if (h.name != "PocaDeAgua") continue;
                Bounds water = h.GetComponent<Collider2D>().bounds;
                float x = bat.transform.position.x;
                if (x < water.min.x + 0.1f || x > water.max.x - 0.1f) continue;
                bat.GetComponent<EnemyHealth>().Defeat();
                for (int i = 0; i < 200 && ActiveSplash() == null; i++) yield return null;
                Assert.IsNotNull(ActiveSplash());
                Assert.AreEqual(water.max.y, ActiveSplash().transform.position.y, 0.05f);
                yield return Steps(40);
                tested++;
            }
        Assert.Greater(tested, 0, "há morcego em cima de água");
    }

    [UnityTest]
    public IEnumerator Sapo_MostraAsCincoPoses_NasTresFases()
    {
        foreach (string scene in new[] { "Fase1", "Fase2", "Fase3" })
        {
            yield return LoadByPath(scene);
            stats.Reset();
            FrogHopper frog = UnityEngine.Object.FindFirstObjectByType<FrogHopper>();
            Assert.IsNotNull(frog, scene + " tem sapo");
            var sr = frog.GetComponentInChildren<SpriteRenderer>();
            Teleport((Vector2)frog.transform.position + new Vector2(-4f, 0.45f));
            var seen = new HashSet<string>();
            for (int i = 0; i < 200 && seen.Count < 5; i++) { yield return new WaitForFixedUpdate(); seen.Add(sr.sprite.name); }
            Assert.AreEqual(5, seen.Count, scene + ": " + string.Join(", ", seen));
            Assert.IsTrue(sr.sprite.name.StartsWith("sapo_"), "usa a arte do sapo");
        }
    }

    [UnityTest]
    public IEnumerator VagaLumes_ContadorPorFase_SobreviveAoCheckpoint()
    {
        foreach (string scene in new[] { "Fase1", "Fase2", "Fase3" })
        {
            yield return LoadByPath(scene);
            stats.Reset();
            var fireflies = new List<Collectible>();
            foreach (Collectible item in UnityEngine.Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None))
                if (item.Data.Kind == PowerUpKind.Firefly) fireflies.Add(item);
            Text text = GameObject.Find("VagaLumes").GetComponent<Text>();
            Assert.AreEqual("0/" + fireflies.Count, text.text, scene);
            Collectible first = fireflies.Find(f => f.name == "Item_Firefly_0") ?? fireflies[0];
            Teleport(first.transform.position);
            yield return Steps(5);
            Assert.AreEqual("1/" + fireflies.Count, text.text, scene);
            health.TakeHit(false);
            yield return Steps(5);
            Assert.AreEqual("1/" + fireflies.Count, text.text, scene + ": perder vida não mexe no contador");
            Assert.IsFalse(first.gameObject.activeSelf, scene + ": o vaga-lume pego não volta");
        }
    }

    [UnityTest]
    public IEnumerator Tempo_ParaNaPausa_EVoltaDepois()
    {
        yield return LoadByPath("Fase1");
        stats.Reset();
        yield return Steps(25);
        float playing = stats.PlaySeconds;
        Assert.Greater(playing, 0.3f, "conta jogando");
        Time.timeScale = 0f;
        yield return null;
        float paused = stats.PlaySeconds;
        for (int i = 0; i < 10; i++) yield return null;
        Assert.AreEqual(paused, stats.PlaySeconds, 0.0001f, "não conta parado");
        Time.timeScale = 1f;
        yield return Steps(25);
        Assert.Greater(stats.PlaySeconds, paused + 0.3f, "volta a contar");
    }

    [UnityTest]
    public IEnumerator Biscoito_ComTresVidas_FicaNoChao_NasTresFases()
    {
        foreach (string scene in new[] { "Fase1", "Fase2", "Fase3" })
        {
            yield return LoadByPath(scene);
            stats.Reset();
            Collectible cookie = null;
            foreach (Collectible item in UnityEngine.Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None))
                if (item.Data.Kind == PowerUpKind.Cookie) { cookie = item; break; }
            Vector3 place = cookie.transform.position;
            Teleport(place);
            yield return Steps(15);
            Assert.AreEqual(3, stats.Lives, scene);
            Assert.IsTrue(cookie.gameObject.activeSelf, scene + ": com 3 vidas o biscoito fica no chão");
            Teleport(place + Vector3.up * 4f);
            yield return Steps(2);
            stats.LoseLife();
            Teleport(place);
            yield return Steps(5);
            Assert.AreEqual(3, stats.Lives, scene + ": devolve a vida perdida");
            Assert.IsFalse(cookie.gameObject.activeSelf, scene + ": e some");
        }
    }

    // Items must be rare, apart, and never on the path of someone who only walks.
    [UnityTest]
    public IEnumerator Itens_SaoPoucos_EEspalhados()
    {
        int ground = LayerMask.GetMask("Ground");
        var expected = new Dictionary<string, int> { { "Fase1", 3 }, { "Fase2", 6 }, { "Fase3", 8 } };
        foreach (KeyValuePair<string, int> level in expected)
        {
            yield return LoadByPath(level.Key);
            var items = new List<Collectible>();
            foreach (Collectible item in UnityEngine.Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None))
                if (item.Data.Kind != PowerUpKind.Firefly) items.Add(item);
            Assert.AreEqual(level.Value, items.Count, level.Key);
            for (int i = 0; i < items.Count; i++)
            {
                Vector2 p = items[i].transform.position;
                Assert.IsNull(Physics2D.OverlapCircle(p, 0.35f, ground), $"{level.Key}: {items[i].name} dentro do chão");
                for (int j = i + 1; j < items.Count; j++)
                    Assert.GreaterOrEqual(Vector2.Distance(p, items[j].transform.position), 15f, $"{level.Key}: {items[i].name} e {items[j].name}");
            }
            foreach (Hazard h in UnityEngine.Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None))
                if (h.name == "PocaDeAgua") Assert.LessOrEqual(h.GetComponent<Collider2D>().bounds.size.x, 3.55f, level.Key + ": água larga demais para pular sem galocha");
        }
    }

    IEnumerator RunAndJump(Vector2 start, float dir, float[] jumps, Func<bool> done)
    {
        Teleport(start);
        yield return Steps(8);
        KeyControl walk = dir > 0f ? kb.dKey : kb.aKey;
        Press(walk);
        int next = 0;
        for (int i = 0; i < 250 && !done(); i++)
        {
            if (next < jumps.Length && (rb.position.x - jumps[next]) * dir >= 0f && Mathf.Abs(rb.linearVelocity.y) < 0.01f)
            {
                next++;
                Press(kb.spaceKey);
                yield return Steps(18);   // Holds until near the top: releasing early shortens the jump.
                Release(kb.spaceKey);
            }
            yield return new WaitForFixedUpdate();
        }
        Release(kb.spaceKey);
        Release(walk);
        yield return Steps(3);
    }

    // Hard but possible: no item may require another one.
    [UnityTest]
    public IEnumerator Itens_TodosDaoParaPegar_SoAndandoEPulando()
    {
        var routes = new Dictionary<string, (PowerUpKind kind, Vector2 start, float dir, float[] jumps)[]>
        {
            { "Fase1", new[] {
                (PowerUpKind.Springs, new Vector2(30.5f, 1.95f), 1f, new[] { 32.6f, 38.6f }),
                (PowerUpKind.Galoshes, new Vector2(75.4f, 3.95f), 1f, new[] { 75.4f }),
                (PowerUpKind.Cookie, new Vector2(88f, 3.95f), 1f, new[] { 90.6f, 95.6f }) } },
            { "Fase2", new[] {
                (PowerUpKind.Springs, new Vector2(8.7f, 0.45f), -1f, new[] { 8.4f, 4.4f }),
                (PowerUpKind.Spinner, new Vector2(28f, 3.95f), 1f, new[] { 30.6f }),
                (PowerUpKind.Cookie, new Vector2(54f, 6.95f), 1f, new[] { 56.6f }) } },
            { "Fase3", new[] {
                (PowerUpKind.Spinner, new Vector2(3.5f, 0.45f), 1f, new[] { 5.6f, 9.6f }),
                (PowerUpKind.Springs, new Vector2(35.5f, 3.95f), 1f, new[] { 36.1f }),
                (PowerUpKind.Galoshes, new Vector2(58.5f, 5.45f), 1f, new[] { 60.1f }),
                (PowerUpKind.Cookie, new Vector2(73.5f, 5.45f), 1f, new[] { 75.6f }) } }
        };
        foreach (var level in routes)
        {
            yield return LoadByPath(level.Key);
            yield return Steps(40);
            foreach (EnemyHealth e in UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) e.gameObject.SetActive(false);
            var receiver = player.GetComponent<PowerUpReceiver>();
            var left = new List<Collectible>();
            foreach (Collectible item in UnityEngine.Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None))
                if (item.Data.Kind != PowerUpKind.Firefly) left.Add(item);
            foreach (var route in level.Value)
            {
                receiver.enabled = false;
                receiver.enabled = true;
                stats.Reset();
                stats.LoseLife();           // With 3 lives the cookie would stay on the ground.
                Collectible target = null;
                foreach (Collectible item in left)
                    if (item.Data.Kind == route.kind && (target == null || Mathf.Abs(item.transform.position.x - route.start.x) < Mathf.Abs(target.transform.position.x - route.start.x))) target = item;
                yield return RunAndJump(route.start, route.dir, route.jumps, () => !target.gameObject.activeSelf);
                Assert.IsFalse(target.gameObject.activeSelf, $"{level.Key}: não alcançou {target.name} (Bren em {rb.position})");
                left.Remove(target);
            }
            foreach (Collectible target in left)
            {
                receiver.enabled = false;
                receiver.enabled = true;
                stats.Reset();
                if (stalker != null) stalker.EndChase();
                Vector2 p = target.transform.position;
                yield return RunAndJump(new Vector2(p.x - 3.2f, p.y - 2.35f), 1f, new float[0], () => rb.position.x > p.x + 0.8f);
                Assert.IsTrue(target.gameObject.activeSelf, $"{level.Key}: {target.name} não pode ser pego só andando");
                yield return RunAndJump(new Vector2(p.x - 3.2f, p.y - 2.35f), 1f, new[] { p.x - 1.7f }, () => !target.gameObject.activeSelf);
                Assert.IsFalse(target.gameObject.activeSelf, $"{level.Key}: não alcançou {target.name} (Bren em {rb.position})");
            }
        }
    }

    [UnityTest]
    public IEnumerator Itens_TemArtePropria_EBrilham()
    {
        var sheets = new Dictionary<string, string>
        {
            { "Cookie", "biscoito" }, { "Spinner", "piao_corda" }, { "Springs", "botas_mola" },
            { "Marbles", "bolinhas_gude" }, { "Galoshes", "galocha" }
        };
        var kinds = new HashSet<string>();
        foreach (string scene in new[] { "Fase1", "Fase2", "Fase3" })
        {
            yield return LoadByPath(scene);
            var items = new List<SpriteRenderer>();
            foreach (Collectible item in UnityEngine.Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None))
            {
                string kind = item.name.Split('_')[1];
                if (!sheets.TryGetValue(kind, out string sheet)) continue;
                kinds.Add(kind);
                var sr = item.GetComponent<SpriteRenderer>();
                StringAssert.StartsWith(sheet + "_", sr.sprite.name, scene + ": " + item.name);
                items.Add(sr);
            }
            Assert.IsNotEmpty(items, scene + " tem itens");
            var seen = new HashSet<string>();
            for (float t = 0f; t < 1.6f && seen.Count < 4; t += Time.deltaTime) { seen.Add(items[0].sprite.name); yield return null; }
            Assert.AreEqual(4, seen.Count, scene + ", " + items[0].name + ": " + string.Join(", ", seen));
        }
        Assert.AreEqual(5, kinds.Count, "os cinco itens aparecem no jogo: " + string.Join(", ", kinds));
    }

    [UnityTest]
    public IEnumerator Fases_VagaLumesPulsam_ENaoSeEmbolam()
    {
        int ground = LayerMask.GetMask("Ground");
        foreach (string scene in new[] { "Fase1", "Fase2", "Fase3" })
        {
            yield return LoadByPath(scene);
            Collectible[] items = UnityEngine.Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None);
            var kinds = new HashSet<int>();
            int count = 0;
            SpriteRenderer near = null;
            foreach (Collectible a in items)
            {
                if (a.Data.Kind != PowerUpKind.Firefly) continue;
                count++;
                var sr = a.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(a.GetComponent<SpriteFlipbook>(), a.name + " não é animado");
                kinds.Add(int.Parse(sr.sprite.name.Substring("vagalume_".Length)) / 4);
                Vector2 p = a.transform.position;
                Assert.IsNull(Physics2D.OverlapCircle(p, 0.35f, ground), $"{scene}: vaga-lume dentro do chão em {p}");
                foreach (Collectible b in items)
                    if (b != a) Assert.Greater(Vector2.Distance(p, b.transform.position), b.Data.Kind == PowerUpKind.Firefly ? 10f : 0.95f, $"{scene}: perto demais de {b.name}, em {p}");
                if (near == null || p.x < near.transform.position.x) near = sr;
            }
            Assert.AreEqual(3, kinds.Count, scene + ": laço, boné e cachecol");
            Debug.Log($"[VAGALUMES] {scene}: {count}");
            var shown = new HashSet<string>();
            for (int i = 0; i < 60; i++) { yield return new WaitForFixedUpdate(); shown.Add(near.sprite.name); }
            Assert.AreEqual(4, shown.Count, scene + ": a luz pulsa: " + string.Join(", ", shown));
        }
    }

    [UnityTest]
    public IEnumerator Fases_EspinhoTiraVida_SemTelaDeMorte()
    {
        int tested = 0;
        foreach (string scene in new[] { "Fase1", "Fase2", "Fase3" })
        {
            yield return LoadWithDeathScreen(scene);
            foreach (Hazard h in UnityEngine.Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None))
            {
                if (h.name != "Espinhos") continue;
                stats.Reset();
                Bounds b = h.GetComponent<Collider2D>().bounds;
                Teleport(new Vector2(b.center.x, b.min.y + 0.45f));
                yield return Steps(5);
                Assert.AreEqual(PlayerStats.StartLives - 1, stats.Lives, $"{scene}: o espinho em x {b.center.x:F1} não tirou vida");
                Assert.IsFalse(death.IsOpen, "o espinho não abre a tela de morte");
                Assert.AreEqual(b.center.x, rb.position.x, 0.3f, "continua onde está");
                Teleport(new Vector2(b.center.x, b.max.y + 12f));
                if (stalker != null) stalker.EndChase();
                yield return Steps(5);
                health.enabled = false;
                health.enabled = true;
                tested++;
            }
        }
        Assert.Greater(tested, 0, "as fases têm espinhos");
    }

    // Every thorn must be jumpable without items.
    [UnityTest]
    public IEnumerator Fases_TodoEspinhoDaParaPular()
    {
        int tested = 0, underPlatform = 0;
        foreach (string scene in new[] { "Fase1", "Fase2", "Fase3" })
        {
            yield return LoadByPath(scene);
            yield return Steps(40);
            foreach (Hazard h in UnityEngine.Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None))
            {
                if (h.name != "Espinhos") continue;
                Bounds b = h.GetComponent<Collider2D>().bounds;
                // Under a platform she hits her head, so only gliding or going over works.
                bool lowRoof = Physics2D.OverlapArea(new Vector2(b.min.x - 0.5f, b.min.y + 1.5f), new Vector2(b.max.x + 0.5f, b.min.y + 4f), LayerMask.GetMask("Ground")) != null;
                if (lowRoof) underPlatform++;
                foreach ((float takeoff, bool glide) in new[] { (0.45f, true), (0.7f, true), (0.45f, false) })
                {
                    if (!glide && lowRoof) continue;
                    if (stalker != null) stalker.EndChase();
                    health.enabled = false;
                    health.enabled = true;
                    stats.Reset();
                    Teleport(new Vector2(b.min.x - 2.5f, b.min.y + 0.45f));
                    yield return Steps(10);
                    Press(kb.dKey);
                    int n = 0;
                    while (rb.position.x < b.min.x - takeoff - 0.11f && n++ < 100) yield return new WaitForFixedUpdate();
                    Press(kb.spaceKey);
                    n = 0;
                    while (rb.position.x < b.max.x + 0.6f && n++ < 150)
                    {
                        if (!glide && n > 5 && rb.linearVelocity.y <= 0.8f) Release(kb.spaceKey);
                        yield return new WaitForFixedUpdate();
                    }
                    Release(kb.spaceKey);
                    Release(kb.dKey);
                    Assert.Greater(rb.position.x, b.max.x + 0.5f, $"{scene}: não passou do espinho em x {b.center.x:F1}");
                    Assert.AreEqual(PlayerStats.StartLives, stats.Lives, $"{scene}: o pulo a {takeoff} (planando: {glide}) do espinho em x {b.center.x:F1} tirou vida");
                    yield return Steps(5);
                }
                tested++;
            }
        }
        Debug.Log($"[ESPINHOS] {tested} puláveis, {underPlatform} debaixo de plataforma");
        Assert.LessOrEqual(underPlatform, 2, "só os dois da fase 3, que têm o caminho por cima");
        Assert.Greater(tested, 0, "as fases têm espinhos");
    }

    // Every water hole must be crossable without items.
    [UnityTest]
    public IEnumerator Fases_TodaAguaDaParaPular()
    {
        int tested = 0;
        foreach (string scene in new[] { "Fase1", "Fase2", "Fase3" })
        {
            yield return LoadByPath(scene);
            yield return Steps(40);
            foreach (EnemyHealth e in UnityEngine.Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None)) e.gameObject.SetActive(false);
            RemoveItems();
            foreach (Hazard h in UnityEngine.Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None))
            {
                if (h.name != "PocaDeAgua") continue;
                Bounds b = h.GetComponent<Collider2D>().bounds;
                foreach (float takeoff in new[] { 0f, 0.3f })
                {
                    if (stalker != null) stalker.EndChase();
                    health.enabled = false;
                    health.enabled = true;
                    stats.Reset();
                    Teleport(new Vector2(b.min.x - 2f, b.max.y + 0.3f + 0.45f));
                    yield return Steps(10);
                    Press(kb.dKey);
                    int n = 0;
                    while (rb.position.x < b.min.x - takeoff - 0.11f && n++ < 100) yield return new WaitForFixedUpdate();
                    Press(kb.spaceKey);
                    n = 0;
                    while (rb.position.x < b.max.x + 0.4f && n++ < 150) yield return new WaitForFixedUpdate();
                    Release(kb.spaceKey);
                    Release(kb.dKey);
                    Assert.Greater(rb.position.x, b.max.x + 0.3f, $"{scene}: não atravessou a água em x {b.center.x:F1}, largura {b.size.x:F1}, saindo a {takeoff}");
                    Assert.AreEqual(PlayerStats.StartLives, stats.Lives, $"{scene}: a água em x {b.center.x:F1}, largura {b.size.x:F1}, tirou vida saindo a {takeoff}");
                    yield return Steps(5);
                }
                tested++;
            }
        }
        Debug.Log($"[AGUA] {tested} puláveis");
        Assert.Greater(tested, 0, "as fases têm água");
    }

    IEnumerator EveryPuddleHurtsWhileChased(string scene)
    {
        yield return LoadByPath(scene);
        yield return Steps(40);
        var puddles = new List<Bounds>();
        foreach (Hazard h in UnityEngine.Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None))
            if (h.name == "PocaDeAgua") puddles.Add(h.GetComponent<Collider2D>().bounds);
        Assert.Greater(puddles.Count, 0, "a fase tem água");
        foreach (Bounds b in puddles)
        {
            stalker.EndChase();
            stats.Reset();
            yield return Steps(55);
            stalker.BeginChase();
            int lives = stats.Lives;
            Teleport(new Vector2(b.center.x, b.max.y + 1f));
            yield return Steps(30);
            Assert.AreEqual(lives - 1, stats.Lives, $"a água em x {b.center.x:F1} não tirou vida");
            Assert.IsFalse(b.Contains(rb.position), $"continuou na água em x {b.center.x:F1}");
        }
    }

    [UnityTest] public IEnumerator Fase2_TodaAguaMachucaNaPerseguicao() { yield return EveryPuddleHurtsWhileChased("Fase2"); }
    [UnityTest] public IEnumerator Fase3_TodaAguaMachucaNaPerseguicao() { yield return EveryPuddleHurtsWhileChased("Fase3"); }

    [UnityTest]
    public IEnumerator Agua_MachucaQuandoAGalochaAcaba_MesmoParada()
    {
        yield return LoadByPath("Fase1");
        stats.Reset();
        yield return Steps(40);
        PowerUpReceiver receiver = player.GetComponent<PowerUpReceiver>();
        var galoshes = UnityEditor.AssetDatabase.LoadAssetAtPath<PowerUpData>("Assets/_Project/Data/PowerUps/Galocha.asset");
        Bounds b = GameObject.Find("PocaDeAgua").GetComponent<Collider2D>().bounds;
        int lives = stats.Lives;
        receiver.Collect(galoshes);
        Teleport(new Vector2(b.center.x, b.min.y + 0.5f));
        yield return Steps(100);
        Assert.AreEqual(lives, stats.Lives, "de galocha, a água não machuca");
        Image icon = GameObject.Find("EfeitoIcone3").GetComponent<Image>();
        bool shown = false;
        for (int i = 0; i < 40 && !shown; i++) { yield return new WaitForFixedUpdate(); shown = icon.enabled; }
        Assert.IsTrue(shown, "o ícone da galocha mostra por que a água não machuca");
        yield return Steps(Mathf.CeilToInt(galoshes.Duration / Time.fixedDeltaTime));
        Assert.IsFalse(receiver.PuddleProof, "a galocha acabou");
        Assert.AreEqual(lives - 1, stats.Lives, "sem galocha, a água volta a machucar mesmo com ela parada");
    }

    [UnityTest]
    public IEnumerator Fase2_Lama_AtrasaSemMachucar_EDaParaSair()
    {
        yield return LoadByPath("Fase2");
        stats.Reset();
        yield return Steps(40);
        MudZone mud = null;
        foreach (MudZone m in UnityEngine.Object.FindObjectsByType<MudZone>(FindObjectsSortMode.None))
            if (mud == null || m.transform.position.x < mud.transform.position.x) mud = m;
        Assert.IsNotNull(mud, "a fase tem lama");
        Bounds b = mud.GetComponent<Collider2D>().bounds;
        int lives = stats.Lives;

        Teleport(new Vector2(b.min.x + 0.6f, b.min.y + 0.5f));
        yield return Steps(30);
        Assert.AreEqual(lives, stats.Lives, "a lama não tira vida");
        Assert.AreEqual(mud.SpeedFactor, player.SpeedMultiplier, 0.001f, "anda devagar");

        Press(kb.dKey);
        for (int i = 0; i < 400 && rb.position.x < b.max.x + 0.5f; i++)
        {
            if (rb.position.x > b.max.x - 1f && i % 40 == 0) Press(kb.spaceKey); else if (i % 40 == 30) Release(kb.spaceKey);
            yield return new WaitForFixedUpdate();
        }
        Release(kb.spaceKey); Release(kb.dKey);
        yield return Steps(10);
        Assert.Greater(rb.position.x, b.max.x, "pulou para fora");
        Assert.AreEqual(1f, player.SpeedMultiplier, 0.001f, "fora da lama volta ao normal");
    }

    IEnumerator ClimbLadderFrom(float x, float topY)
    {
        Teleport(new Vector2(x, 0.45f));
        yield return Steps(10);
        Press(kb.upArrowKey);
        int n = 0;
        while (rb.position.y < topY + 0.6f && n++ < 300) yield return new WaitForFixedUpdate();
        Release(kb.upArrowKey);
        Press(kb.dKey);
        yield return Steps(80);
        Release(kb.dKey);
        yield return Steps(50);
        Assert.Greater(rb.position.y, topY, "chegou ao trecho alto");
        Assert.Greater(rb.position.x, x + 0.8f);
    }

    [UnityTest]
    public IEnumerator Fase2_EscadaLevaAoTrechoAlto()
    {
        yield return LoadByPath("Fase2");
        stats.Reset();
        yield return Steps(40);
        yield return ClimbLadderFrom(38.2f, 4f);
    }

    [UnityTest]
    public IEnumerator Fase3_EscadaLevaAoTrechoAlto()
    {
        yield return LoadByPath("Fase3");
        stats.Reset();
        yield return Steps(40);
        yield return ClimbLadderFrom(56.2f, 5f);
    }

    // The levels must be possible without any item, so the bot uses none.
    static void RemoveItems()
    {
        foreach (Collectible item in UnityEngine.Object.FindObjectsByType<Collectible>(FindObjectsSortMode.None))
            if (item.Data.Kind != PowerUpKind.Firefly) item.gameObject.SetActive(false);
    }

    IEnumerator RunBot(float startX, int maxSteps, Func<bool> done)
    {
        var hazards = new List<float>();
        foreach (Hazard h in UnityEngine.Object.FindObjectsByType<Hazard>(FindObjectsSortMode.None))
            if (h.name == "LesmaDePoca") hazards.Add(h.transform.position.x);
            else if (h.name == "Espinhos") hazards.Add(h.GetComponent<Collider2D>().bounds.min.x + 1.5f);
        var muds = new List<float>();
        foreach (MudZone m in UnityEngine.Object.FindObjectsByType<MudZone>(FindObjectsSortMode.None))
            muds.Add(m.GetComponent<Collider2D>().bounds.min.x);
        health.Damaged += lives => Debug.Log($"[BOT] {(health.WasCaught ? "captura" : "dano")} em x={botX:F1} y={(rb != null ? rb.position.y : 0f):F1} vidas={lives}");
        int groundMask = 1 << LayerMask.NameToLayer("Ground");
        Press(kb.leftShiftKey);
        Press(kb.dKey);
        int holdUntil = -1;
        for (int i = 0; i < maxSteps && !done(); i++)
        {
            if (rb == null) { Debug.Log($"[BOT] rb destruído no passo {i}, x={botX:F1}, cena={SceneManager.GetActiveScene().name}, vidas={stats.Lives}"); yield break; }
            Vector2 p = rb.position;
            botX = p.x;
            bool grounded = rb.linearVelocity.y <= 0.01f && Physics2D.Raycast(p, Vector2.down, 0.6f, groundMask).collider != null;
            bool jump = false;
            if (grounded)
            {
                bool floorAhead = Physics2D.Raycast(p + Vector2.right * 0.2f, Vector2.down, 1.0f, groundMask).collider != null;
                bool wallAhead = Physics2D.Raycast(p, Vector2.right, 0.9f, groundMask).collider != null;
                bool hazardAhead = false;
                for (int h = 0; h < hazards.Count; h++)
                    if (hazards[h] > p.x + 1.3f && hazards[h] < p.x + 2.1f) hazardAhead = true;
                bool mudAhead = false;
                for (int m = 0; m < muds.Count; m++)
                    if (muds[m] > p.x && muds[m] < p.x + 0.55f) mudAhead = true;
                jump = !floorAhead || wallAhead || hazardAhead || mudAhead;
            }
            if (jump) holdUntil = i + 30;   // Holds the jump: releasing early shortens it.
            if (i < holdUntil) Press(kb.spaceKey); else Release(kb.spaceKey);
            if (i % 90 == 60) Press(kb.eKey); else if (i % 90 == 63) Release(kb.eKey);
            yield return new WaitForFixedUpdate();
        }
        Release(kb.spaceKey); Release(kb.dKey); Release(kb.leftShiftKey);
    }

    [UnityTest]
    public IEnumerator Robo_CompletaAFase1_DoInicioAoFim()
    {
        yield return LoadByPath("Fase1");
        RemoveItems();
        stats.Reset();
        yield return Steps(40);
        LevelExit exit = UnityEngine.Object.FindFirstObjectByType<LevelExit>();
        bool completed = false;
        exit.Completed += () => completed = true;
        yield return RunBot(2f, 6000, () => completed);
        Assert.IsTrue(completed, "o robô chegou à saída da fase 1 (x do robô: " + botX + ")");
        Debug.Log($"[ROBO] Fase1: {stats.PlaySeconds:F1} s do início à saída, vidas {stats.Lives}");
    }

    IEnumerator BotChase(string scene, float startX, float minSeconds, float maxSeconds)
    {
        yield return LoadByPath(scene);
        RemoveItems();
        stats.Reset();
        yield return Steps(40);
        Teleport(new Vector2(startX, 0.45f));
        yield return Steps(20);
        LevelExit exit = UnityEngine.Object.FindFirstObjectByType<LevelExit>();
        bool completed = false;
        exit.Completed += () => completed = true;
        bool lostAll = false;   // Lives go back to 3 at zero, so the final number does not tell the whole story.
        health.Damaged += lives => lostAll |= lives <= 0;
        int steps = 0;
        float chaseSteps = 0;
        float minGap = float.MaxValue;
        int catches = 0;
        stalker.GapChanged += gap => minGap = Mathf.Min(minGap, gap);
        stalker.Caught += () => catches++;
        yield return RunBotCounting(10000, () => completed, n => steps = n);
        chaseSteps = steps * Time.fixedDeltaTime;
        Assert.IsFalse(lostAll, "o robô perdeu todas as vidas na perseguição de " + scene + " (x final " + botX + ")");
        Assert.IsTrue(completed, "o robô terminou a perseguição de " + scene + " (x final " + botX + ", vidas " + stats.Lives + ")");
        Debug.Log($"[ROBO] {scene}: {chaseSteps:F1} s de jogo do gatilho à saída, vidas {stats.Lives}, capturas {catches}, menor vantagem {minGap:F2} s");
        Assert.That(chaseSteps, Is.InRange(minSeconds, maxSeconds), "duração do trecho de perseguição");
    }

    IEnumerator RunBotCounting(int maxSteps, Func<bool> done, Action<int> report)
    {
        int count = 0;
        var wrapper = RunBot(0f, maxSteps, () => { count++; report(count); return done(); });
        while (wrapper.MoveNext()) yield return wrapper.Current;
    }

    [UnityTest]
    public IEnumerator Robo_CorreATrechoDePerseguicaoDaFase2()
    {
        yield return BotChase("Fase2", 125.2f, 30f, 70f);
    }

    [UnityTest]
    public IEnumerator Robo_CorreATrechoDePerseguicaoDaFase3()
    {
        yield return BotChase("Fase3", 92.5f, 42f, 90f);
    }
}
#endif
