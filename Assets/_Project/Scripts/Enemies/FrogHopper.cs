using UnityEngine;

[RequireComponent(typeof(Hazard), typeof(Collider2D))]
public class FrogHopper : MonoBehaviour, IKnockback
{
    [SerializeField] SpriteRenderer sprite;
    [Tooltip("Quanto pode se afastar para cada lado do ponto inicial.")]
    [SerializeField] float patrolDistance = 2f;
    [SerializeField] float hopDistance = 1.5f;
    [SerializeField] float hopHeight = 1.2f;
    [SerializeField] float hopTime = 0.55f;
    [SerializeField] float waitTime = 0.8f;
    [Tooltip("Camada do chão, para não pular num buraco.")]
    [SerializeField] LayerMask groundMask;
    [Tooltip("Opcional: um sprite por pose, na ordem de FrogHop.Pose.")]
    [SerializeField] Sprite[] poses;

    Camera cam;
    Vector3 home;
    FrogHop hop;
    int shownDir, shownPose;

    void Awake()
    {
        cam = Camera.main;
        if (cam == null) Debug.LogError($"{name}: não há câmera com a tag MainCamera; o inimigo não vai congelar fora da tela.", this);
        if (sprite == null || groundMask.value == 0)
        {
            Debug.LogError($"{name}: FrogHopper precisa de 'sprite' e 'groundMask'.", this);
            enabled = false;
            return;
        }
        home = transform.position;
        hop = new FrogHop(home.x, patrolDistance, hopDistance, hopHeight, hopTime, waitTime);
    }

    void OnEnable()
    {
        if (hop == null) return;
        hop.Reset(home.x);
        transform.position = home;
        shownDir = 0;
        shownPose = -1;
    }

    void FixedUpdate()
    {
        if (!ScreenGate.IsOnScreen(cam, transform.position)) return;

        bool ground = hop.Airborne || Physics2D.Raycast(new Vector2(hop.NextLandingX, home.y + 0.1f), Vector2.down, 0.4f, groundMask);
        bool wasAirborne = hop.Airborne;
        hop.Tick(Time.fixedDeltaTime, ground);
        if (hop.Airborne && !wasAirborne) AudioManager.Soft(Sfx.Frog);
        transform.position = new Vector3(hop.X, home.y + hop.Height, home.z);
        if (hop.Dir != shownDir) { shownDir = hop.Dir; sprite.flipX = shownDir < 0; }
        int pose = (int)hop.CurrentPose;
        if (pose != shownPose && poses != null && pose < poses.Length) { shownPose = pose; sprite.sprite = poses[pose]; }
    }

    public void Knockback(float dx)
    {
        if (hop == null) return;
        if (!hop.Airborne && !Physics2D.Raycast(new Vector2(hop.X + dx, home.y + 0.1f), Vector2.down, 0.4f, groundMask)) return;
        hop.Knock(dx);
        transform.position = new Vector3(hop.X, home.y + hop.Height, home.z);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.3f, 0.8f, 0.3f, 0.8f);
        Vector3 c = Application.isPlaying ? home : transform.position;
        Gizmos.DrawLine(c + Vector3.left * patrolDistance, c + Vector3.right * patrolDistance);
    }
}
