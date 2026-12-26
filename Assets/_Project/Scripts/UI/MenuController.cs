using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
    [SerializeField] Button playButton;
    [SerializeField] Button quitButton;

    void Awake()
    {
        if (playButton == null || quitButton == null)
        {
            Debug.LogError($"{name}: MenuController com referência vazia.", this);
            enabled = false;
            return;
        }
        Time.timeScale = 1f;   // Returning to the menu must never leave the game frozen.
    }

    void OnEnable()
    {
        playButton.onClick.AddListener(Play);
        quitButton.onClick.AddListener(Quit);
        playButton.Select();
    }

    void OnDisable()
    {
        playButton.onClick.RemoveListener(Play);
        quitButton.onClick.RemoveListener(Quit);
    }

    // The EventSystem may not exist yet when the scene opens, and clicking outside clears the selection.
    void Update()
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null) playButton.Select();
    }

    void Play()
    {
        AudioManager.Click();
        if (GameManager.Instance != null) GameManager.Instance.NewGame();
    }

    void Quit()
    {
        AudioManager.Click();
        if (GameManager.Instance != null) GameManager.Instance.Quit();
    }
}
