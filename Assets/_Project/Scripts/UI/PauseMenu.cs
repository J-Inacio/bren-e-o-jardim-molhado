using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class PauseMenu : MonoBehaviour
{
    [SerializeField] GameObject panel;
    [SerializeField] Button resumeButton;
    [SerializeField] Button menuButton;
    [Tooltip("Opcional: com a tela de morte aberta, Esc não pausa.")]
    [SerializeField] DeathScreen deathScreen;

    InputAction pauseAction;
    bool paused, resuming;

    public bool IsPaused => paused;

    void Awake()
    {
        if (panel == null || resumeButton == null || menuButton == null)
        {
            Debug.LogError($"{name}: PauseMenu com referência vazia.", this);
            enabled = false;
            return;
        }
        pauseAction = new InputAction("Pause", InputActionType.Button);
        pauseAction.AddBinding("<Keyboard>/escape");
        pauseAction.AddBinding("<Gamepad>/start");
        panel.SetActive(false);
    }

    void OnEnable()
    {
        pauseAction.Enable();
        resumeButton.onClick.AddListener(Resume);
        menuButton.onClick.AddListener(GoToMenu);
    }

    void OnDisable()
    {
        pauseAction.Disable();
        resumeButton.onClick.RemoveListener(Resume);
        menuButton.onClick.RemoveListener(GoToMenu);
        if (paused) SetPaused(false);   // Never leave the game frozen.
    }

    void OnDestroy() { pauseAction?.Dispose(); }

    void Update()
    {
        // Clicking outside the buttons clears the selection and the keyboard would stop responding.
        if (paused && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null) resumeButton.Select();
        if (!pauseAction.WasPressedThisFrame()) return;
        if (deathScreen != null && deathScreen.IsOpen) return;
        if (GameManager.Instance != null && GameManager.Instance.IsLoading) return;
        AudioManager.Click();
        SetPaused(!paused);
    }

    void Resume()
    {
        AudioManager.Click();
        resuming = true;
    }

    // Runs after every Update: on the gamepad, the button that picks Resume is also the jump button.
    void LateUpdate()
    {
        if (resuming) SetPaused(false);
    }

    void GoToMenu()
    {
        AudioManager.Click();
        SetPaused(false);
        if (GameManager.Instance != null) GameManager.Instance.LoadMenu();
    }

    void SetPaused(bool value)
    {
        paused = value;
        resuming = false;
        Time.timeScale = value ? 0f : 1f;
        panel.SetActive(value);
        if (value) resumeButton.Select();
    }
}
