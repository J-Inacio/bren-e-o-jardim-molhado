using UnityEngine;

[CreateAssetMenu(menuName = "Bren/PowerUpData")]
public class PowerUpData : ScriptableObject
{
    [SerializeField] PowerUpKind kind;
    [Tooltip("Pião e botas: multiplicador do jogador. Bolinhas: fator de velocidade do vilão (0,7 = 70%). Galocha: só a duração conta.")]
    [SerializeField] float multiplier = 1f;
    [SerializeField] float duration;
    [SerializeField] Sprite icon;
    [SerializeField] AudioClip sound;

    public PowerUpKind Kind => kind;
    public float Multiplier => multiplier;
    public float Duration => duration;
    public Sprite Icon => icon;
    public AudioClip Sound => sound;
    public bool IsStored => kind == PowerUpKind.Marbles;
}
