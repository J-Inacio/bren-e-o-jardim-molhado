using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class SceneFader : MonoBehaviour
{
    const float FadeTime = 0.3f;

    CanvasGroup group;
    Coroutine running;

    public bool IsLoading => running != null;

    void Awake()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        gameObject.AddComponent<GraphicRaycaster>();   // Blocks clicks during the fade.
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;
        var img = gameObject.AddComponent<Image>();
        img.color = Color.black;
        img.raycastTarget = true;
    }

    // Requests during a transition are ignored so a level never loads twice.
    public bool Load(string sceneName)
    {
        if (running != null) return false;
        running = StartCoroutine(LoadRoutine(sceneName));
        return true;
    }

    IEnumerator LoadRoutine(string sceneName)
    {
        Time.timeScale = 1f;   // Never load a scene with time stopped.
        group.blocksRaycasts = true;
        yield return Fade(0f, 1f);
        SceneManager.LoadScene(sceneName);
        yield return null;
        yield return Fade(1f, 0f);
        group.blocksRaycasts = false;
        running = null;
    }

    IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime)
        {
            group.alpha = Mathf.Lerp(from, to, t / FadeTime);
            yield return null;
        }
        group.alpha = to;
    }

    void OnDisable()
    {
        // Never leave the screen black or time stopped.
        running = null;
        if (group != null) { group.alpha = 0f; group.blocksRaycasts = false; }
    }
}
