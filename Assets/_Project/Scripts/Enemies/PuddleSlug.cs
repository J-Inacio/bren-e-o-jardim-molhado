using UnityEngine;

[RequireComponent(typeof(Hazard), typeof(Collider2D))]
public class PuddleSlug : MonoBehaviour, IKnockback
{
    [SerializeField] SpriteRenderer sprite;
    [SerializeField] float speed = 1f;
    [Tooltip("Quanto anda para cada lado a partir do ponto inicial.")]
    [SerializeField] float patrolDistance = 1.5f;
    [Tooltip("Camada do chão, para virar antes de cair de uma borda.")]
    [SerializeField] LayerMask groundMask;
    [Tooltip("Distância à frente em que procura o chão.")]
    [SerializeField] float edgeProbe = 0.5f;

    Camera cam;
    Vector3 home;
    int dir = 1;
    bool ready;   // Without this, home is not valid yet.

    void Awake()
    {
        cam = Camera.main;
        if (cam == null) Debug.LogError($"{name}: não há câmera com a tag MainCamera; o inimigo não vai congelar fora da tela.", this);
        if (sprite == null || groundMask.value == 0)
        {
            Debug.LogError($"{name}: PuddleSlug precisa de 'sprite' e 'groundMask'.", this);
            enabled = false;
            return;
        }
        home = transform.position;
        GetComponent<Collider2D>().enabled = true;
        Transform t = sprite.transform;
        float bottom = sprite.sprite != null ? sprite.sprite.bounds.min.y * t.localScale.y : 0f;
        t.localPosition = new Vector3(t.localPosition.x, -bottom, t.localPosition.z);
        sprite.enabled = true;
        ready = true;
    }

    void OnEnable()
    {
        if (!ready) return;
        transform.position = home;
        dir = 1;
        sprite.flipX = false;
    }

    void FixedUpdate()
    {
        if (!ScreenGate.IsOnScreen(cam, transform.position)) return;

        Vector3 p = transform.position;
        Vector2 probe = new Vector2(p.x + dir * edgeProbe, p.y + 0.1f);
        bool edge = !Physics2D.Raycast(probe, Vector2.down, 0.4f, groundMask);

        int before = dir;
        p.x = PatrolMath.Step(p.x, ref dir, home.x - patrolDistance, home.x + patrolDistance, speed, Time.fixedDeltaTime, edge);
        transform.position = p;
        if (dir != before) sprite.flipX = dir < 0;
    }

    public void Knockback(float dx)
    {
        if (!ready) return;
        Vector3 p = transform.position;
        float x = Mathf.Clamp(p.x + dx, home.x - patrolDistance, home.x + patrolDistance);
        if (!Physics2D.Raycast(new Vector2(x, p.y + 0.1f), Vector2.down, 0.4f, groundMask)) return;
        transform.position = new Vector3(x, p.y, p.z);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.6f, 0.4f, 0.9f, 0.8f);
        Vector3 c = Application.isPlaying ? home : transform.position;
        Gizmos.DrawLine(c + Vector3.left * patrolDistance, c + Vector3.right * patrolDistance);
    }
}
