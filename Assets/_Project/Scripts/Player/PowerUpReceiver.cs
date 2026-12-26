using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Pool;

[RequireComponent(typeof(PlayerController))]
public class PowerUpReceiver : MonoBehaviour
{
    const int MaxTraps = 5;

    [SerializeField] PlayerHealth health;
    [Tooltip("Dados das bolinhas de gude (o ícone vira o sprite da armadilha).")]
    [SerializeField] PowerUpData marblesData;

    readonly TimedMultiplier speed = new TimedMultiplier();
    readonly TimedMultiplier jump = new TimedMultiplier();
    readonly TimedMultiplier galoshes = new TimedMultiplier();
    readonly MarbleTrap[] activeTraps = new MarbleTrap[MaxTraps];
    readonly ItemInventory<PowerUpData> inventory = new ItemInventory<PowerUpData>();

    PlayerController controller;
    PlayerStats stats;
    InputAction useAction;
    ObjectPool<MarbleTrap> trapPool;
    Action<MarbleTrap> releaseCallback;
    float lastSpeed = 1f, lastJump = 1f;
    int trapCount;
    int mudZones;
    float mudFactor = 1f;

    public event Action<PowerUpKind> ItemUsed;
    public event Action MudEntered;
    public bool InMud => mudZones > 0;
    public ItemInventory<PowerUpData> Inventory => inventory;
    public TimedMultiplier SpeedEffect => speed;
    public TimedMultiplier JumpEffect => jump;
    public TimedMultiplier GaloshesEffect => galoshes;
    public bool PuddleProof => galoshes.Active;

    void Awake()
    {
        controller = GetComponent<PlayerController>();
        if (health == null || marblesData == null) { Debug.LogError($"{name}: PowerUpReceiver sem 'health' ou 'marblesData'.", this); enabled = false; return; }
        if (GameManager.Instance == null) { Debug.LogError($"{name}: não há GameManager na cena.", this); enabled = false; return; }
        stats = GameManager.Instance.Stats;

        useAction = new InputAction("UseItem", InputActionType.Button);
        useAction.AddBinding("<Keyboard>/e");
        useAction.AddBinding("<Gamepad>/buttonNorth");

        releaseCallback = ReleaseTrap;
        trapPool = new ObjectPool<MarbleTrap>(CreateTrap, t => t.gameObject.SetActive(true),
            t => t.gameObject.SetActive(false), DestroyTrap, false, MaxTraps, MaxTraps);
        // Prewarmed so nothing is created during the chase.
        var warm = new MarbleTrap[MaxTraps];
        for (int i = 0; i < MaxTraps; i++) warm[i] = trapPool.Get();
        for (int i = 0; i < MaxTraps; i++) trapPool.Release(warm[i]);
    }

    void OnEnable()
    {
        useAction.Enable();
        health.Respawning += CancelAll;
    }

    void OnDisable()
    {
        useAction.Disable();
        health.Respawning -= CancelAll;
        mudZones = 0;
        CancelAll();
    }

    void OnDestroy()
    {
        useAction?.Dispose();
        trapPool?.Dispose();
    }

    // On scene close the traps are already destroyed: never touch dead objects.
    static void DestroyTrap(MarbleTrap t)
    {
        if (t != null) Destroy(t.gameObject);
    }

    MarbleTrap CreateTrap()
    {
        var go = new GameObject("MarbleTrap");
        go.layer = LayerMask.NameToLayer("Collectible");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = marblesData.Icon;
        sr.sortingOrder = 1;
        go.transform.localScale = Vector3.one;
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.25f;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        return go.AddComponent<MarbleTrap>();
    }

    public bool Collect(PowerUpData data)
    {
        switch (data.Kind)
        {
            case PowerUpKind.Firefly: stats.AddFirefly(); return true;
            case PowerUpKind.Cookie: return stats.AddLife();
            case PowerUpKind.Spinner: speed.Activate(data.Multiplier, data.Duration); return true;
            case PowerUpKind.Springs: jump.Activate(data.Multiplier, data.Duration); return true;
            case PowerUpKind.Galoshes: galoshes.Activate(1f, data.Duration); return true;
            default: return inventory.TryAdd(data);
        }
    }

    void Update()
    {
        if (Time.timeScale == 0f) return;
        if (useAction.WasPressedThisFrame()) UseNext();
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        speed.Tick(dt);
        jump.Tick(dt);
        galoshes.Tick(dt);
        Apply();
    }

    void Apply()
    {
        float walk = speed.Value * PlayerMovementMath.MudMultiplier(mudZones > 0, PuddleProof, mudFactor);
        if (walk != lastSpeed) { lastSpeed = walk; controller.SpeedMultiplier = lastSpeed; }
        if (jump.Value != lastJump) { lastJump = jump.Value; controller.JumpMultiplier = lastJump; }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.TryGetComponent(out MudZone mud)) return;
        mudZones++;
        mudFactor = mud.SpeedFactor;
        if (mudZones == 1) MudEntered?.Invoke();
    }

    void OnTriggerExit2D(Collider2D other)
    {
        if (other.TryGetComponent(out MudZone _)) mudZones = Mathf.Max(0, mudZones - 1);
    }

    public void UseNext()
    {
        PowerUpData next = inventory.Peek();
        if (next == null) return;
        if (next.Kind == PowerUpKind.Marbles)
        {
            inventory.TryUse();
            DropMarbles(next);
            ItemUsed?.Invoke(next.Kind);
        }
    }

    void DropMarbles(PowerUpData data)
    {
        if (trapCount == MaxTraps) ReleaseTrapAt(0);
        MarbleTrap trap = trapPool.Get();
        trap.Setup(data.Multiplier, data.Duration, releaseCallback);
        trap.transform.position = transform.position + Vector3.down * 0.4f;
        activeTraps[trapCount++] = trap;
    }

    void ReleaseTrap(MarbleTrap trap)
    {
        for (int i = 0; i < trapCount; i++)
            if (activeTraps[i] == trap) { ReleaseTrapAt(i); return; }
    }

    void ReleaseTrapAt(int index)
    {
        MarbleTrap trap = activeTraps[index];
        for (int i = index; i < trapCount - 1; i++) activeTraps[i] = activeTraps[i + 1];
        activeTraps[--trapCount] = null;
        if (trap != null) trapPool.Release(trap);
    }

    void CancelAll()
    {
        speed.Cancel();
        jump.Cancel();
        galoshes.Cancel();
        Apply();
        while (trapCount > 0) ReleaseTrapAt(trapCount - 1);
    }
}
