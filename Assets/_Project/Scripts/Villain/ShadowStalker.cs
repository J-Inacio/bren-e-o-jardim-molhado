using System;
using UnityEngine;

// Follows only her forward progress, slightly faster than she creates it, so standing still or going back is
// what gets her caught.
public class ShadowStalker : MonoBehaviour
{
    static readonly int StateId = Animator.StringToHash("State");
    static readonly int EmergeState = Animator.StringToHash("bueiro");
    const int NoState = -1;          // No AnyState transition uses this value, so the drain clip is not interrupted.
    const float DrainLift = 0.45f;
    const float TouchRadius = 0.5f;

    [SerializeField] PlayerController player;
    [SerializeField] SpriteRenderer sprite;
    [Tooltip("Opcional. Sem arte ainda, pode ficar vazio.")]
    [SerializeField] Animator animator;
    [SerializeField] float startGap = 2.5f;
    [SerializeField] float maxWait = 6f;
    [Tooltip("Blocos que a Bren passa do bueiro para o vilão começar a sair. Muito acima de 1, ele sai da tela antes de correr.")]
    [SerializeField] float emergeDistance = 1f;
    [Tooltip("Duração da saída, em segundos. Deve ser a do clipe vilao_bueiro.")]
    [SerializeField] float emergeSeconds = 3f;
    [Tooltip("Segundos que o vilão espera fora do bueiro, se a Bren ficar por perto, antes de atacar.")]
    [SerializeField] float outsideWait = 1f;
    [SerializeField] float rate = 1.08f;
    [SerializeField] float catchUpRate = 1.25f;
    [SerializeField] float catchUpGap = 3.5f;

    readonly TrailBuffer trail = new TrailBuffer();
    readonly DrainEmerge emerge = new DrainEmerge();
    Transform spawn;
    DrainCover cover;
    bool recording, hunting;
    bool runningFree;
    float waited, effectTimer, effectFactor = 1f, freeRate = 1f;

    public bool IsRecording => recording;
    public bool IsHunting => hunting;
    public bool IsEmerging => emerge.Current == DrainEmerge.Phase.Emerging;
    public float Gap => trail.Gap;

    public event Action<float> GapChanged;
    public event Action ChaseStarted, ChaseEnded, Caught;
    public event Action Emerging, Slowed;

    void Awake()
    {
        if (player == null || sprite == null)
        {
            Debug.LogError($"{name}: ShadowStalker precisa de 'player' e 'sprite'.", this);
            enabled = false;
            return;
        }
        sprite.enabled = false;
    }

    void OnDisable()
    {
        EndChase();   // Tells the HUD and heartbeat so nothing stays stuck in chase mode.
        ResetState();
    }

    void ResetState()
    {
        recording = hunting = runningFree = false;
        spawn = null;
        effectFactor = 1f;
        effectTimer = 0f;
        trail.Clear();
        emerge.Reset();
        CloseDrain();
        if (sprite != null) sprite.enabled = false;
    }

    public void Configure(float rate, float catchUpRate, float startGap)
    {
        this.rate = rate;
        this.catchUpRate = catchUpRate;
        this.startGap = startGap;
    }

    public void BeginChase(Transform spawnPoint = null)
    {
        if (recording) return;               // Already chasing: a second trigger must not restart it.
        trail.Clear();
        emerge.Reset();
        spawn = spawnPoint;
        if (spawn != null) trail.StartAt(spawn.position.x);   // What she walks behind the drain stays out of the trail.
        recording = true;
        hunting = false;
        waited = 0f;
        effectTimer = 0f;
        effectFactor = 1f;
        sprite.enabled = false;
        ChaseStarted?.Invoke();
    }

    // Also call on death, restart and level exit, BEFORE moving the player.
    public void EndChase()
    {
        if (!recording) return;
        recording = hunting = false;
        spawn = null;
        sprite.enabled = false;
        trail.Clear();
        emerge.Reset();
        CloseDrain();
        ChaseEnded?.Invoke();
    }

    // The chase ends for everyone, but he stays visible because the ending scene still needs him.
    public bool RunFreely(float rate)
    {
        if (!hunting) { EndChase(); return false; }
        recording = hunting = false;
        runningFree = true;
        freeRate = rate;
        ChaseEnded?.Invoke();
        return true;
    }

    public void StopRunning()
    {
        if (runningFree) ResetState();
    }

    public void ApplyEffect(float factor, float duration)
    {
        if (!hunting) return;
        effectFactor = factor;
        effectTimer = duration;
        Slowed?.Invoke();
    }

    void CloseDrain()
    {
        if (cover != null) cover.SetOpen(false);   // The drain may already be destroyed when the scene is closing.
        cover = null;
    }

    void ShowEmerging()
    {
        if (spawn.TryGetComponent(out cover)) cover.SetOpen(true);
        transform.position = spawn.position + Vector3.up * DrainLift;
        sprite.flipX = false;
        sprite.enabled = true;
        Emerging?.Invoke();
        if (animator == null) return;
        animator.SetInteger(StateId, NoState);
        animator.Play(EmergeState, 0, 0f);
    }

    bool Touches(Vector2 point) => ((Vector2)player.transform.position - point).sqrMagnitude < TouchRadius * TouchRadius;

    void Catch()
    {
        EndChase();   // Before the event, because listeners move the player.
        Caught?.Invoke();
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        if (runningFree)
        {
            trail.Advance(dt * freeRate);
            FollowTrail();
            return;
        }
        if (!recording) return;
        trail.Record(player.MakeTrailSample(dt));

        if (!hunting)
        {
            waited += dt;
            if (spawn != null)
            {
                // Harmless while coming out, so she has time to run.
                if (emerge.Current == DrainEmerge.Phase.Hidden)
                {
                    if (emerge.TryStart(player.transform.position.x - spawn.position.x, emergeDistance, emergeSeconds)) ShowEmerging();
                    return;
                }
                emerge.Tick(dt);
                if (emerge.Current != DrainEmerge.Phase.Out) return;
                if (Touches(transform.position)) { Catch(); return; }
                if (trail.Gap < startGap && emerge.OutTime < outsideWait) return;
            }
            else if (trail.Gap < startGap && waited < maxWait) return;
            hunting = true;
            sprite.enabled = true;
        }

        if (effectTimer > 0f) effectTimer -= dt; else effectFactor = 1f;
        float baseRate = trail.Gap > catchUpGap ? catchUpRate : rate;
        trail.Advance(dt * baseRate * effectFactor);

        GapChanged?.Invoke(trail.Gap);
        if (trail.Gap <= 0f || Touches(trail.Current.position)) { Catch(); return; }   // Touching him also catches her: running back must not be an escape.
        FollowTrail();
    }

    void FollowTrail()
    {
        TrailSample s = trail.Current;
        transform.position = s.position;
        sprite.flipX = s.facingLeft;
        if (animator != null) animator.SetInteger(StateId, s.animState);
    }
}
