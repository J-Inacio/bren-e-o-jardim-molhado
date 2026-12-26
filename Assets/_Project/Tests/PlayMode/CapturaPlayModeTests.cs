#if UNITY_EDITOR
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class CapturaPlayModeTests
{
    [UnityTest, Explicit("Gera imagens em Logs/; não é um teste de regra.")]
    public IEnumerator Captura_Fases()
    {
        foreach ((string scene, float x, float y) in new[] { ("Fase1", 2f, 0.45f), ("Fase1", 106f, 0.45f), ("Fase1", 129.5f, 1.45f), ("Fase2", 2f, 0.45f), ("Fase2", 55f, 6.95f), ("Fase3", 2f, 0.45f), ("Fase2", 36f, 0.45f), ("Fase2", 44f, 4.5f), ("Fase3", 74f, 5.5f), ("Fase1", 65f, 3.95f), ("Fase2", 14f, 0.45f), ("Fase3", 34f, 0.45f), ("Fase1", 95f, 5.95f), ("Fase1", 78f, 3.95f), ("Fase2", 30f, 3.95f), ("Fase3", 9f, 2.45f), ("Fase2", 78.5f, 0.6f), ("Fase2", 108f, 0.6f), ("Fase2", 60f, 8.95f), ("Fase2", 160f, 2f), ("Fase3", 96f, 0.45f), ("Fase3", 198f, 3f), ("Fase3", 329f, 3f), ("Fase3", 420f, 1.45f), ("Fase2", -1f, 0f) })
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode($"Assets/_Project/Scenes/{scene}.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var rb = Object.FindFirstObjectByType<PlayerController>().GetComponent<Rigidbody2D>();
            Vector2 at = x >= 0f ? new Vector2(x, y) : (Vector2)Object.FindFirstObjectByType<LevelExit>().transform.position + new Vector2(-2f, -1.05f);
            rb.position = at;
            rb.transform.position = at;
            for (int i = 0; i < 90; i++) yield return null;
            var rain = Object.FindFirstObjectByType<ParticleSystem>();
            if (rain != null) { rain.Simulate(1.2f, true, true); rain.Play(); }
            Debug.Log($"[CHUVA] existe={rain != null} particulas={(rain != null ? rain.particleCount : -1)} tocando={(rain != null && rain.isPlaying)} pos={(rain != null ? rain.transform.position.ToString() : "")}");
            var rt = new RenderTexture(960, 540, 24);
            Camera cam = Camera.main;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            RenderTexture.active = rt;
            var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes($"Logs/captura_{scene}_{(int)x}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
            Object.Destroy(rt);
        }
    }

    [UnityTest, Explicit("Gera imagens em Logs/; não é um teste de regra.")]
    public IEnumerator Captura_Escada()
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Fase2.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var kb = InputSystem.AddDevice<Keyboard>("CapturaTeclado");
        var rb = Object.FindFirstObjectByType<PlayerController>().GetComponent<Rigidbody2D>();
        rb.position = new Vector2(38.6f, 0.45f);
        rb.transform.position = rb.position;
        for (int i = 0; i < 60; i++) yield return null;
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.W));
        var rt = new RenderTexture(960, 540, 24);
        var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        for (int shot = 0; shot < 4; shot++)
        {
            for (int i = 0; i < 9; i++) yield return new WaitForFixedUpdate();
            Camera cam = Camera.main;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes($"Logs/captura_escada_{shot}.png", tex.EncodeToPNG());
        }
        InputSystem.RemoveDevice(kb);
        Object.Destroy(tex);
        Object.Destroy(rt);
    }

    [UnityTest, Explicit("Gera imagens em Logs/; não é um teste de regra.")]
    public IEnumerator Captura_Vilao()
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Fase2.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return null;
        ChaseTrigger trig = null;
        foreach (ChaseTrigger t in Object.FindObjectsByType<ChaseTrigger>(FindObjectsSortMode.None))
            if (trig == null || t.transform.position.x < trig.transform.position.x) trig = t;
        var rb = Object.FindFirstObjectByType<PlayerController>().GetComponent<Rigidbody2D>();
        float x = trig.transform.position.x;
        foreach (float ahead in new[] { 0.3f, 1.6f })
        {
            rb.position = new Vector2(x + ahead, 0.45f);
            rb.transform.position = rb.position;
            for (int i = 0; i < 40; i++) yield return new WaitForFixedUpdate();
        }
        var scene = Object.FindFirstObjectByType<CatchScene>();
        float end = Time.realtimeSinceStartup + 20f;
        while (!scene.IsPlaying && Time.realtimeSinceStartup < end) yield return null;
        Assert.IsTrue(scene.IsPlaying, "ela não foi pega");
        var rt = new RenderTexture(960, 540, 24);
        var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        var sr = scene.GetComponent<SpriteRenderer>();
        Sprite last = null;
        while (scene.IsPlaying)
        {
            if (sr.sprite != last)
            {
                last = sr.sprite;
                Camera cam = Camera.main;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
                RenderTexture.active = null;
                File.WriteAllBytes($"Logs/{last.name}_no_jogo.png", tex.EncodeToPNG());
            }
            yield return null;
        }
        Object.Destroy(tex);
        Object.Destroy(rt);
        Time.timeScale = 1f;
    }

    [UnityTest, Explicit("Gera imagens em Logs/; não é um teste de regra.")]
    public IEnumerator Captura_Resultado()
    {
        foreach (bool won in new[] { true, false })
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Menu.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            PlayerStats s = GameManager.Instance.Stats;
            s.Reset();
            s.AddTime(won ? 312f : 95f);
            for (int i = 0; i < (won ? 26 : 14); i++) s.AddFirefly();
            if (won) s.Finish();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Fim.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            yield return SaveWithUi(Object.FindFirstObjectByType<EndScreenController>().GetComponent<Canvas>(), "captura_resultado_" + (won ? "fim" : "sem_vidas"));
        }
        GameManager.Instance.Stats.Reset();
    }

    // The UI is over the camera; attached to it for a moment, it gets into the picture.
    static IEnumerator SaveWithUi(Canvas canvas, string file)
    {
        Camera cam = Camera.main;
        var rt = new RenderTexture(960, 540, 24);
        cam.targetTexture = rt;
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 1f;
        canvas.sortingOrder = 100;
        yield return null;
        yield return null;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes($"Logs/{file}.png", tex.EncodeToPNG());
        Object.Destroy(tex);
        Object.Destroy(rt);
    }

    [UnityTest, Explicit("Gera imagens em Logs/; não é um teste de regra.")]
    public IEnumerator Captura_Interface()
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Menu.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return new WaitForSeconds(1f);
        yield return SaveWithUi(Object.FindFirstObjectByType<MenuController>().GetComponent<Canvas>(), "captura_menu");

        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Fase1.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return new WaitForSeconds(1f);
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var kb = InputSystem.AddDevice<Keyboard>("CapturaTeclado");
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.Escape));
        yield return null;
        yield return null;
        InputSystem.RemoveDevice(kb);
        var pause = Object.FindFirstObjectByType<PauseMenu>();
        Assert.IsTrue(pause.IsPaused);
        yield return SaveWithUi(pause.GetComponent<Canvas>(), "captura_pausa");
        foreach (int level in new[] { 1, 6 })
        {
            var volume = Object.FindFirstObjectByType<UnityEngine.UI.Slider>();
            volume.SetValueWithoutNotify(level);
            volume.Select();
            yield return null;
            yield return SaveWithUi(pause.GetComponent<Canvas>(), "captura_volume_" + level);
        }
        Time.timeScale = 1f;

        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Fase2.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return new WaitForSeconds(1f);
        PlayerStats stats = GameManager.Instance.Stats;
        stats.Reset();
        while (stats.Lives > 1) stats.LoseLife();
        Object.FindFirstObjectByType<HUDController>().transform.Find("BarraDoVilao").gameObject.SetActive(true);
        yield return SaveWithUi(Object.FindFirstObjectByType<HUDController>().GetComponent<Canvas>(), "captura_barra");
        Object.FindFirstObjectByType<PlayerHealth>().TakeHit(true);
        yield return new WaitForSecondsRealtime(1f);
        yield return SaveWithUi(Object.FindFirstObjectByType<DeathScreen>().GetComponent<Canvas>(), "captura_morte_sem_vidas");
        Time.timeScale = 1f;
        stats.Reset();
    }

    [UnityTest, Explicit("Gera imagens em Logs/; não é um teste de regra.")]
    public IEnumerator Captura_Tutorial()
    {
        foreach ((string scene, float x, float y, string hint) in new[]
                 { ("Fase1", 4f, 0.45f, "WalkTeclado"), ("Fase1", 9f, 0.45f, "JumpTeclado"), ("Fase1", 12f, 0.45f, "GlideTeclado"), ("Fase1", 25f, 1.95f, "AttackTeclado"),
                   ("Fase1", 12f, 0.45f, "GlideControle"), ("Fase2", 36.5f, 0.45f, "ClimbTeclado") })
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/" + scene + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var hints = Object.FindFirstObjectByType<TutorialHints>();
            hints.enabled = false;
            foreach (Transform t in hints.transform) t.gameObject.SetActive(t.name == hint);
            var rb = Object.FindFirstObjectByType<PlayerController>().GetComponent<Rigidbody2D>();
            rb.position = rb.transform.position = new Vector2(x, y);
            yield return new WaitForSeconds(1.2f);
            yield return SaveWithUi(Object.FindFirstObjectByType<HUDController>().GetComponent<Canvas>(), "captura_tutorial_" + hint);
        }
    }

    [UnityTest, Explicit("Gera imagens em Logs/; não é um teste de regra.")]
    public IEnumerator Captura_Derrota()
    {
        float[] melt = { 0.05f, 0.15f, 0.3f, 0.48f, 0.6f, 0.75f }, hurt = { 0f, 0.05f, 0.12f, 0.2f, 0.26f, 0.4f };
        foreach ((float x, string name, float[] moments) in new[] { (73f, "derrota_73", melt), (31f, "derrota_31", melt), (73f, "apanha", hurt) })
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Fase2.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var rb = Object.FindFirstObjectByType<PlayerController>().GetComponent<Rigidbody2D>();
            rb.position = new Vector2(x, 0.45f);
            rb.transform.position = rb.position;
            for (int i = 0; i < 60; i++) yield return null;
            foreach (EnemyHealth e in Object.FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
                if (Mathf.Abs(e.transform.position.x - x) < 15f) { if (moments == melt) e.Defeat(); else e.TakeHit(1f); }
            const int w = 480, h = 270;
            var rt = new RenderTexture(w, h, 24);
            var tex = new Texture2D(w * 2, h * 3, TextureFormat.RGB24, false);
            float start = Time.time;
            for (int shot = 0; shot < moments.Length; shot++)
            {
                while (Time.time - start < moments[shot]) yield return null;
                Camera cam = Camera.main;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), shot % 2 * w, (2 - shot / 2) * h);
                RenderTexture.active = null;
            }
            File.WriteAllBytes($"Logs/captura_{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
            Object.Destroy(rt);
        }
    }

    [UnityTest, Explicit("Gera imagens em Logs/; não é um teste de regra.")]
    public IEnumerator Captura_Estocada()
    {
        foreach ((string scene, float x) in new[] { ("Fase1", 8f), ("Fase2", 73f), ("Fase3", 20f) })
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/" + scene + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var player = Object.FindFirstObjectByType<PlayerController>();
            var rb = player.GetComponent<Rigidbody2D>();
            rb.position = new Vector2(x, 0.45f);
            rb.transform.position = rb.position;
            for (int i = 0; i < 60; i++) yield return null;
            const int w = 480, h = 270;
            var rt = new RenderTexture(w, h, 24);
            var tex = new Texture2D(w * 2, h * 2, TextureFormat.RGB24, false);
            var sr = player.GetComponentInChildren<SpriteRenderer>();
            for (int shot = 0; shot < 4; shot++)
            {
                player.ShowAttackPose(0.22f);
                for (int i = 0; i < 200 && sr.sprite.name != "bren_golpe_" + shot; i++) yield return null;
                Camera cam = Camera.main;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), shot % 2 * w, (1 - shot / 2) * h);
                RenderTexture.active = null;
                yield return new WaitForSeconds(0.4f);
            }
            File.WriteAllBytes($"Logs/captura_estocada_{scene}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
            Object.Destroy(rt);
        }
    }

    [UnityTest, Explicit("Gera imagens em Logs/; não é um teste de regra.")]
    public IEnumerator Captura_Final()
    {
        foreach ((float gap, string name, float step) in new[] { (0.15f, "colado", 0.45f), (2.5f, "longe", 0.62f) })
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Fase3.unity", new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var kb = InputSystem.AddDevice<Keyboard>("CapturaTeclado");
            var ending = Object.FindFirstObjectByType<HouseEnding>();
            var stalker = Object.FindFirstObjectByType<ShadowStalker>();
            var rb = Object.FindFirstObjectByType<PlayerController>().GetComponent<Rigidbody2D>();
            foreach (ChaseTrigger t in Object.FindObjectsByType<ChaseTrigger>(FindObjectsSortMode.None)) t.Disarm();
            rb.position = (Vector2)ending.transform.position + new Vector2(-7f - gap * 5.5f, 0.45f);
            rb.transform.position = rb.position;
            yield return new WaitForSeconds(2f);
            stalker.Configure(1f, 1f, gap);
            stalker.BeginChase();
            InputSystem.QueueStateEvent(kb, new KeyboardState(Key.D));
            float limit = Time.realtimeSinceStartup + 15f;
            while (!ending.IsPlaying && Time.realtimeSinceStartup < limit) yield return null;
            InputSystem.RemoveDevice(kb);
            Assert.IsTrue(ending.IsPlaying, "a cena não começou");
            const int w = 480, h = 270;
            var rt = new RenderTexture(w, h, 24);
            var tex = new Texture2D(w * 3, h * 4, TextureFormat.RGB24, false);
            float start = Time.time;
            for (int shot = 0; shot < 12; shot++)
            {
                while (Time.time - start < 0.05f + shot * step && ending != null && ending.IsPlaying) yield return null;
                if (ending == null) break;
                Camera cam = Camera.main;
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), shot % 3 * w, (3 - shot / 3) * h);
                RenderTexture.active = null;
            }
            File.WriteAllBytes($"Logs/captura_final_{name}.png", tex.EncodeToPNG());
            Object.Destroy(tex);
            Object.Destroy(rt);
            limit = Time.realtimeSinceStartup + 15f;
            while ((SceneManager.GetActiveScene().name != "Fim" || GameManager.Instance.IsLoading) && Time.realtimeSinceStartup < limit) yield return null;
        }
        GameManager.Instance.Stats.Reset();
    }

    [UnityTest, Explicit("Gera uma imagem em Logs/; não é um teste de regra.")]
    public IEnumerator Captura_Hud()
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Fase1.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return new WaitForSeconds(1f);
        GameManager.Instance.Stats.Reset();
        GameManager.Instance.Stats.LoseLife();
        var receiver = Object.FindFirstObjectByType<PowerUpReceiver>();
        foreach (string item in new[] { "PiaoDeCorda", "BotasDeMola", "Galocha", "BolinhasDeGude" })
            receiver.Collect(UnityEditor.AssetDatabase.LoadAssetAtPath<PowerUpData>("Assets/_Project/Data/PowerUps/" + item + ".asset"));
        Camera cam = Camera.main;
        var rt = new RenderTexture(960, 540, 24);
        cam.targetTexture = rt;
        var canvas = Object.FindFirstObjectByType<HUDController>().GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 1f;
        canvas.sortingOrder = 100;
        yield return null;
        yield return null;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes("Logs/captura_hud.png", tex.EncodeToPNG());
        Object.Destroy(tex);
        Object.Destroy(rt);
    }

    [UnityTest, Explicit("Gera uma imagem em Logs/; não é um teste de regra.")]
    public IEnumerator Captura_TelaDeMorte()
    {
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Fase1.unity", new LoadSceneParameters(LoadSceneMode.Single));
        yield return new WaitForSeconds(1f);
        GameManager.Instance.Stats.Reset();
        var screen = Object.FindFirstObjectByType<DeathScreen>();
        Camera cam = Camera.main;
        var rt = new RenderTexture(960, 540, 24);
        cam.targetTexture = rt;
        var canvas = screen.GetComponent<Canvas>();   // The HUD is over the camera; attached to it for a moment, it gets into the picture.
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.worldCamera = cam;
        canvas.planeDistance = 1f;
        canvas.sortingOrder = 100;
        Object.FindFirstObjectByType<PlayerHealth>().TakeHit(true);
        yield return new WaitForSecondsRealtime(1f);
        yield return null;
        cam.Render();
        RenderTexture.active = rt;
        var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        RenderTexture.active = null;
        cam.targetTexture = null;
        File.WriteAllBytes("Logs/captura_morte.png", tex.EncodeToPNG());
        Object.Destroy(tex);
        Object.Destroy(rt);
        Time.timeScale = 1f;
    }
}
#endif
