using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DeathScreen : MonoBehaviour
{
    [SerializeField] PlayerHealth health;
    [SerializeField] CanvasGroup panel;
    [SerializeField] Text title;
    [SerializeField] Text livesText;
    [Tooltip("As botas perdidas, no lugar do texto quando as vidas acabam.")]
    [SerializeField] GameObject lostLives;
    [SerializeField] Text retryLabel;
    [SerializeField] Button retryButton;
    [SerializeField] Button menuButton;
    [Tooltip("Opcional: animação do vilão segurando a Bren, tocada antes de escurecer quando a morte é captura.")]
    [SerializeField] CatchScene catchScene;
    [Tooltip("Segundos para escurecer. Os botões só respondem depois, para um toque dado ao morrer não escolher sozinho.")]
    [SerializeField] float fadeSeconds = 0.4f;

    bool open, retrying;

    public bool IsOpen => open;

    void Awake()
    {
        if (health == null || panel == null || title == null || livesText == null || lostLives == null || retryLabel == null || retryButton == null || menuButton == null)
        {
            Debug.LogError($"{name}: DeathScreen com referência vazia.", this);
            enabled = false;
            return;
        }
        panel.gameObject.SetActive(false);
    }

    void OnEnable()
    {
        health.HandlesDeath = true;
        health.Died += Open;
        retryButton.onClick.AddListener(Retry);
        menuButton.onClick.AddListener(GoToMenu);
    }

    void OnDisable()
    {
        if (open) Close();   // Never leave the game frozen, even if the scene is closing.
        if (health == null) return;
        health.HandlesDeath = false;
        health.Died -= Open;
        retryButton.onClick.RemoveListener(Retry);
        menuButton.onClick.RemoveListener(GoToMenu);
    }

    void Open(bool outOfLives)
    {
        open = true;
        retrying = false;
        title.text = outOfLives ? "Acabaram as vidas" : "Não foi dessa vez";
        retryLabel.text = outOfLives ? "Ver resultado" : "Voltar ao checkpoint";
        livesText.text = outOfLives ? "" : "Vidas: " + GameManager.Instance.Stats.Lives;
        lostLives.SetActive(outOfLives);
        menuButton.gameObject.SetActive(!outOfLives);
        panel.alpha = 0f;
        panel.interactable = false;
        panel.gameObject.SetActive(true);
        Time.timeScale = 0f;
        if (health.WasCaught && catchScene != null) catchScene.Play();
    }

    void Close()
    {
        open = retrying = false;
        Time.timeScale = 1f;
        if (catchScene != null) catchScene.Stop();
        if (panel != null) panel.gameObject.SetActive(false);   // The panel may already be destroyed when the scene is closing.
    }

    void Update()
    {
        if (!open) return;
        if (catchScene != null && catchScene.IsPlaying) return;   // He grabs her first; only then does it fade.
        if (panel.alpha < 1f)
        {
            panel.alpha = Mathf.MoveTowards(panel.alpha, 1f, Time.unscaledDeltaTime / fadeSeconds);
            if (panel.alpha < 1f) return;
            panel.interactable = true;
            retryButton.Select();
        }
        // Clicking outside the buttons clears the selection and the keyboard would stop responding.
        else if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null) retryButton.Select();
    }

    void Retry()
    {
        if (!open || retrying) return;
        AudioManager.Click();
        retrying = true;
    }

    // Runs after every Update so the key that picked the button does not become a jump.
    void LateUpdate()
    {
        if (!retrying) return;
        Close();
        health.ContinueAfterDeath();
    }

    void GoToMenu()
    {
        if (!open || retrying) return;
        AudioManager.Click();
        Close();
        if (GameManager.Instance != null) GameManager.Instance.LoadMenu();
    }
}
