using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class Hazard : MonoBehaviour
{
    [Tooltip("Ligado em poças e buracos. Desligado em espinhos e inimigos: só tira uma vida e pisca.")]
    [SerializeField] bool sendsToCheckpoint;
    [Tooltip("Poça de água: de galocha, não machuca.")]
    [SerializeField] bool puddle;

    public bool IsPuddle => puddle;

    EnemyHealth enemy;

    void Awake()
    {
        if (!GetComponent<Collider2D>().isTrigger)
            Debug.LogError($"{name}: o colisor do Hazard deve ser trigger.", this);
        TryGetComponent(out enemy);
    }

    void OnTriggerEnter2D(Collider2D other) { Hit(other); }
    void OnTriggerStay2D(Collider2D other) { Hit(other); }   // Covers the end of the invincibility while she is still inside the thorns.

    void Hit(Collider2D other)
    {
        if (enemy != null && enemy.Defeated) return;   // Already falling: stepping on it does not hurt or defeat it.
        if (!other.TryGetComponent(out PlayerHealth health)) return;
        if (puddle && other.TryGetComponent(out PowerUpReceiver receiver) && receiver.PuddleProof) return;
        health.TakeHit(sendsToCheckpoint);
    }
}
