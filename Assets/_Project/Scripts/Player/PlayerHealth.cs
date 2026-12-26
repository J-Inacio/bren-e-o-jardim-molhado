using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D), typeof(PlayerController))]
public class PlayerHealth : MonoBehaviour
{
    [SerializeField] SpriteRenderer sprite;
    [Tooltip("Opcional: vilão a encerrar (EndChase) antes de mover a protagonista.")]
    [SerializeField] ShadowStalker stalker;
    [Tooltip("Opcional: gatilhos de perseguição a rearmar ao renascer.")]
    [SerializeField] ChaseTrigger[] chaseTriggers;
    [SerializeField] float invulnerability = 1f;
    [SerializeField] float respawnLock = 0.5f;

    readonly DamageGate gate = new DamageGate();
    Rigidbody2D body;
    PlayerController controller;
    PlayerStats stats;
    Vector2 checkpoint, startPoint;
    bool blinkVisible = true;
    bool dead, outOfLives;

    public event Action<int> Damaged;
    public event Action Respawning;        // Must run BEFORE moving the player.
    public event Action Respawned;
    public event Action GameOver;
    public event Action<bool> Died;

    public bool IsInvulnerable => gate.IsInvulnerable;
    public bool IsDead => dead;
    // Set by LevelController so a game over reloads the level instead of restarting in place.
    public bool HandlesGameOver { get; set; }
    // Set by DeathScreen so she waits for the choice instead of respawning at once.
    public bool HandlesDeath { get; set; }
    public Vector2 Checkpoint => checkpoint;
    public bool WasCaught { get; private set; }

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        controller = GetComponent<PlayerController>();
        if (sprite == null) { Debug.LogError($"{name}: PlayerHealth sem 'sprite'.", this); enabled = false; return; }
        if (GameManager.Instance == null) { Debug.LogError($"{name}: não há GameManager na cena.", this); enabled = false; return; }
        stats = GameManager.Instance.Stats;
        startPoint = checkpoint = body.position;
    }

    void OnEnable()
    {
        if (stalker != null) stalker.Caught += OnCaught;
    }

    void OnDisable()
    {
        if (stalker != null) stalker.Caught -= OnCaught;
        gate.Reset();
        dead = WasCaught = false;
        SetBlink(true);
    }

    public void SetCheckpoint(Vector2 position) { checkpoint = position; }

    public bool TakeHit(bool sendToCheckpoint)
    {
        if (dead || !isActiveAndEnabled) return false;
        if (GameManager.Instance != null && GameManager.Instance.IsLoading) return false;   // Nothing hurts during a scene change.
        if (!gate.TryHit(invulnerability))
        {
            // Blinking protects the life, but water, pits and catches still send her to the checkpoint.
            if (sendToCheckpoint) Die(false);
            return false;
        }
        bool alive = stats.LoseLife();
        Damaged?.Invoke(stats.Lives);
        if (!alive) { Die(true); return true; }
        if (sendToCheckpoint) Die(false);
        return true;
    }

    void Die(bool noLives)
    {
        outOfLives = noLives;
        dead = true;
        SetBlink(true);   // Before the event, because the catch scene hides the sprite on its own.
        if (HandlesDeath) Died?.Invoke(noLives);
        else ContinueAfterDeath();
    }

    public void ContinueAfterDeath()
    {
        if (!dead) return;
        dead = WasCaught = false;
        if (outOfLives) HandleGameOver();
        else Respawn(checkpoint);
    }

    // The villain already called EndChase before reporting the catch.
    void OnCaught()
    {
        if (dead) return;
        WasCaught = true;
        TakeHit(true);
        if (!dead) WasCaught = false;
    }

    void HandleGameOver()
    {
        GameOver?.Invoke();
        if (HandlesGameOver)
        {
            gate.Lock(10f);
            return;
        }
        stats.Reset();
        checkpoint = startPoint;
        Respawn(startPoint);
    }

    void Respawn(Vector2 point)
    {
        if (stalker != null) stalker.EndChase();   // Before moving, so the villain does not teleport.
        Respawning?.Invoke();
        controller.ResetMotion();
        body.position = point;
        body.linearVelocity = Vector2.zero;
        // If a trigger lies ahead the chase restarts there, from its own drain; otherwise it restarts right here so the
        // villain does not vanish.
        bool triggerAhead = false;
        for (int i = 0; i < chaseTriggers.Length; i++)
            if (chaseTriggers[i] != null && chaseTriggers[i].transform.position.x > point.x) triggerAhead = true;
        for (int i = 0; i < chaseTriggers.Length; i++)
        {
            if (chaseTriggers[i] == null) continue;
            if (triggerAhead && chaseTriggers[i].transform.position.x <= point.x) chaseTriggers[i].Disarm();
            else chaseTriggers[i].ResetFor(point);
        }
        gate.Lock(respawnLock);
        Respawned?.Invoke();
    }

    void FixedUpdate() { gate.Tick(Time.fixedDeltaTime); }

    void Update()
    {
        if (dead || !gate.IsInvulnerable) { SetBlink(true); return; }
        SetBlink(((int)(Time.time * 12f) & 1) == 0);
    }

    void SetBlink(bool visible)
    {
        if (blinkVisible == visible || sprite == null) return;
        blinkVisible = visible;
        sprite.enabled = visible;
    }
}
