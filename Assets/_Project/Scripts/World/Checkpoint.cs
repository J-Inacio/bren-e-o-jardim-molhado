using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Checkpoint : MonoBehaviour
{
    [Tooltip("Onde ela renasce. Vazio = posição deste objeto.")]
    [SerializeField] Transform respawnPoint;

    [Tooltip("Opcional: poste que acende quando o checkpoint é ativado.")]
    [SerializeField] SpriteRenderer post;
    [SerializeField] Sprite litSprite;

    bool active;
    public event System.Action<Checkpoint> Activated;

    void Awake()
    {
        if (!GetComponent<Collider2D>().isTrigger) Debug.LogError($"{name}: o colisor do Checkpoint deve ser trigger.", this);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out PlayerHealth health)) return;
        Vector2 p = respawnPoint != null ? (Vector2)respawnPoint.position : (Vector2)transform.position;
        health.SetCheckpoint(p);
        if (active) return;
        active = true;
        if (post != null) post.sprite = litSprite;
        Activated?.Invoke(this);
    }
}
