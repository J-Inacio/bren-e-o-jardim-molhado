using UnityEngine;
using UnityEngine.InputSystem;

// Her only way to defeat enemies; the villain is immune on purpose.
[RequireComponent(typeof(PlayerController))]
public class UmbrellaAttack : MonoBehaviour
{
    const int MaxHits = 4;

    [SerializeField] float activeTime = 0.15f;
    [SerializeField] float cooldown = 0.4f;
    [Tooltip("Quanto tempo a pose do golpe fica na tela (o clipe bren_golpe dura 0,22 s).")]
    [SerializeField] float poseTime = 0.22f;
    [Tooltip("Distância do centro da Bren ao centro da área do golpe, para o lado em que ela olha.")]
    [SerializeField] float reach = 1.1f;
    [SerializeField] Vector2 hitSize = new Vector2(1.6f, 0.9f);
    [Tooltip("Camadas dos inimigos comuns (Hazard).")]
    [SerializeField] LayerMask enemyMask;

    PlayerController player;
    InputAction attackAction;
    AttackTimer timer;
    ContactFilter2D filter;
    readonly Collider2D[] hits = new Collider2D[MaxHits];
    bool attackPressed;

    public event System.Action Swung;
    public bool Active => timer != null && timer.Active;

    void Awake()
    {
        player = GetComponent<PlayerController>();
        if (enemyMask.value == 0)
        {
            Debug.LogError($"{name}: UmbrellaAttack precisa de 'enemyMask' (camada Hazard).", this);
            enabled = false;
            return;
        }

        timer = new AttackTimer(activeTime, cooldown);
        filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(enemyMask);

        attackAction = new InputAction("Attack", InputActionType.Button);
        attackAction.AddBinding("<Keyboard>/j");
        attackAction.AddBinding("<Gamepad>/buttonEast");
    }

    void OnEnable() => attackAction?.Enable();

    void OnDisable()
    {
        attackAction?.Disable();
        attackPressed = false;
        timer?.Reset();
    }

    void OnDestroy() => attackAction?.Dispose();

    void Update()
    {
        if (Time.timeScale == 0f) return;
        if (attackAction.WasPressedThisFrame()) attackPressed = true;
    }

    void FixedUpdate()
    {
        timer.Tick(Time.fixedDeltaTime);

        if (attackPressed && !player.Climbing && timer.TryStart())
        {
            player.ShowAttackPose(poseTime);
            Play(Sfx.Swing);
            Swung?.Invoke();
        }
        attackPressed = false;

        if (!timer.Active) return;
        // The hit interval in EnemyHealth is longer than the active window, so one swing counts once per enemy.
        float side = player.FacingLeft ? -1f : 1f;
        bool landed = false;
        int count = Physics2D.OverlapBox(HitCenter(), hitSize, 0f, filter, hits);
        for (int i = 0; i < count; i++)
        {
            if (hits[i].TryGetComponent(out EnemyHealth enemy) && enemy.TakeHit(side)) landed = true;
            hits[i] = null;   // Does not keep references to enemies that may be destroyed.
        }
        if (landed) Play(Sfx.Hit);
    }

    static void Play(Sfx id)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.Play(id);
    }

    Vector2 HitCenter()
    {
        float side = player.FacingLeft ? -1f : 1f;
        return (Vector2)transform.position + new Vector2(side * reach, 0f);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.1f, 0.6f);
        float side = Application.isPlaying && player != null && player.FacingLeft ? -1f : 1f;
        Gizmos.DrawWireCube(transform.position + new Vector3(side * reach, 0f, 0f), hitSize);
    }
}
