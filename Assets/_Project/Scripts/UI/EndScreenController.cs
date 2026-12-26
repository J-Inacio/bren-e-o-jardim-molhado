using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class EndScreenController : MonoBehaviour
{
    [SerializeField] Text title;
    [SerializeField] Text timeText, timeGrade, firefliesText, firefliesGrade;
    [Tooltip("Três por nota, da esquerda para a direita.")]
    [SerializeField] Image[] timeStars, firefliesStars;
    [SerializeField] Sprite starOn, starOff;
    [Tooltip("Cor da nota S ou A, e das outras.")]
    [SerializeField] Color goodGrade = Color.yellow, plainGrade = Color.white;
    [Tooltip("Explica a nota C de tempo de quem perdeu todas as vidas.")]
    [SerializeField] Text note;
    [SerializeField] Button againButton, menuButton;
    [Header("Preenchidos ao gerar as fases")]
    [Tooltip("Vaga-lumes das três fases somadas, inclusive das que a pessoa não alcançou.")]
    [SerializeField] int totalFireflies;
    [Tooltip("Tempo de uma boa partida, em segundos.")]
    [SerializeField] float referenceSeconds;

    public int TotalFireflies => totalFireflies;
    public float ReferenceSeconds => referenceSeconds;

    void Awake()
    {
        if (title == null || timeText == null || timeGrade == null || firefliesText == null || firefliesGrade == null || note == null
            || !Filled(timeStars) || !Filled(firefliesStars) || againButton == null || menuButton == null
            || starOn == null || starOff == null)
        {
            Debug.LogError($"{name}: EndScreenController com referência vazia.", this);
            enabled = false;
            return;
        }
        Time.timeScale = 1f;
    }

    static bool Filled(Image[] stars)
    {
        if (stars == null || stars.Length != ResultGrades.MaxStars) return false;
        for (int i = 0; i < stars.Length; i++) if (stars[i] == null) return false;
        return true;
    }

    void OnEnable()
    {
        againButton.onClick.AddListener(PlayAgain);
        menuButton.onClick.AddListener(BackToMenu);
        if (GameManager.Instance != null) Show(GameManager.Instance.Stats);
        againButton.Select();
    }

    void OnDisable()
    {
        againButton.onClick.RemoveListener(PlayAgain);
        menuButton.onClick.RemoveListener(BackToMenu);
    }

    void Show(PlayerStats s)
    {
        title.text = s.Finished ? "Os vaga-lumes voltaram para casa" : "Acabaram as vidas";
        note.text = s.Finished ? string.Empty : "Sem terminar o jogo, a nota do tempo é C.";
        timeText.text = ResultGrades.FormatTime(s.PlaySeconds);
        firefliesText.text = s.Fireflies + "/" + totalFireflies;
        ShowGrade(ResultGrades.ForTime(s.PlaySeconds, referenceSeconds, s.Finished), timeGrade, timeStars);
        ShowGrade(ResultGrades.ForFireflies(s.Fireflies, totalFireflies), firefliesGrade, firefliesStars);
    }

    void ShowGrade(Grade grade, Text label, Image[] stars)
    {
        label.text = grade.ToString();
        label.color = grade <= Grade.A ? goodGrade : plainGrade;
        int lit = ResultGrades.Stars(grade);
        for (int i = 0; i < stars.Length; i++) stars[i].sprite = i < lit ? starOn : starOff;
    }

    // Clicking outside the buttons clears the selection and the keyboard would stop responding.
    void Update()
    {
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null) againButton.Select();
    }

    void PlayAgain()
    {
        if (GameManager.Instance == null || GameManager.Instance.IsLoading) return;
        AudioManager.Click();
        GameManager.Instance.NewGame();
    }

    void BackToMenu()
    {
        if (GameManager.Instance == null || GameManager.Instance.IsLoading) return;
        AudioManager.Click();
        GameManager.Instance.Stats.Reset();
        GameManager.Instance.LoadMenu();
    }
}
