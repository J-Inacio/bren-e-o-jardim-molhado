using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class MudZone : MonoBehaviour
{
    [Tooltip("Fração da velocidade de andar dentro da lama.")]
    [SerializeField, Range(0.1f, 1f)] float speedFactor = 0.5f;

    public float SpeedFactor => speedFactor;

    void Awake()
    {
        if (!GetComponent<Collider2D>().isTrigger)
            Debug.LogError($"{name}: o colisor da MudZone deve ser trigger.", this);
    }
}
