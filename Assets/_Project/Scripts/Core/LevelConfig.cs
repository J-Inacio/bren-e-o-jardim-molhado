using UnityEngine;

[CreateAssetMenu(menuName = "Bren/LevelConfig")]
public class LevelConfig : ScriptableObject
{
    [SerializeField] string displayName = "Fase";
    [Tooltip("Cena carregada ao tocar a saída.")]
    [SerializeField] string nextScene = GameManager.EndScene;
    [Tooltip("Música da fase (etapa 6).")]
    [SerializeField] AudioClip music;
    [Header("Vilão")]
    [Tooltip("Quantas vezes mais rápido que o rastro ele o consome. 1,05 fácil, 1,06 normal, 1,08 difícil. Quanto mais longa a fuga, menor deve ser.")]
    [SerializeField] float stalkerRate = 1.08f;
    [SerializeField] float stalkerCatchUpRate = 1.25f;
    [SerializeField] float stalkerStartGap = 2.5f;

    public string DisplayName => displayName;
    public string NextScene => nextScene;
    public AudioClip Music => music;
    public float StalkerRate => stalkerRate;
    public float StalkerCatchUpRate => stalkerCatchUpRate;
    public float StalkerStartGap => stalkerStartGap;
}
