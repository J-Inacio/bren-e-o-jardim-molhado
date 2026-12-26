using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

// Particles reuse one system per effect, so nothing is instantiated during play.
public class LevelFeedback : MonoBehaviour
{
    [SerializeField] PlayerController player;
    [SerializeField] PlayerHealth health;
    [SerializeField] PowerUpReceiver receiver;
    [Tooltip("Vazio nas fases sem perseguição.")]
    [SerializeField] ShadowStalker stalker;
    [SerializeField] LevelExit exit;
    [SerializeField] Collectible[] collectibles;
    [SerializeField] Checkpoint[] checkpoints;

    [SerializeField] ParticleSystem dust;
    [SerializeField] ParticleSystem sparkle;
    [SerializeField] ParticleSystem hit;
    [SerializeField] ParticleSystem rain;
    [SerializeField] CinemachineImpulseSource shake;
    [SerializeField] Image vignette;

    static readonly Color32 MudColor = new Color32(0x6B, 0x4A, 0x3A, 0xFF), WaterColor = new Color32(0x8F, 0xC7, 0xD6, 0xFF);

    bool villainVisible;
    float tension, beatPhase;

    void Awake()
    {
        if (player == null || health == null || receiver == null || dust == null || sparkle == null || hit == null
            || shake == null || vignette == null)
        {
            Debug.LogError($"{name}: LevelFeedback com referência faltando.", this);
            enabled = false;
            return;
        }
        for (int i = 0; i < collectibles.Length; i++)
            if (collectibles[i] == null) { Debug.LogError($"{name}: LevelFeedback com coletável vazio no índice {i}.", this); enabled = false; return; }
        for (int i = 0; i < checkpoints.Length; i++)
            if (checkpoints[i] == null) { Debug.LogError($"{name}: LevelFeedback com checkpoint vazio no índice {i}.", this); enabled = false; return; }
        SetVignette(0f);
        if (PerformanceProfile.Light) ApplyLightProfile();
    }

    // The light profile caps particles for weak machines.
    void ApplyLightProfile()
    {
        if (rain != null)
        {
            ParticleSystem.MainModule main = rain.main;
            main.maxParticles = 40;
            ParticleSystem.EmissionModule emission = rain.emission;
            emission.rateOverTime = 30f;
        }
        LimitParticles(dust, 20);
        LimitParticles(sparkle, 20);
        LimitParticles(hit, 20);
        Camera cam = Camera.main;
        if (cam != null && cam.TryGetComponent(out UniversalAdditionalCameraData data)) data.renderPostProcessing = false;
    }

    static void LimitParticles(ParticleSystem system, int max)
    {
        ParticleSystem.MainModule main = system.main;
        main.maxParticles = max;
    }

    void OnEnable()
    {
        player.Jumped += OnJumped;
        player.Landed += OnLanded;
        player.Stepped += OnStepped;
        player.GlideOpened += OnGlideOpened;
        health.Damaged += OnDamaged;
        receiver.ItemUsed += OnItemUsed;
        receiver.MudEntered += OnMudEntered;
        if (stalker != null)
        {
            stalker.ChaseStarted += OnChaseStarted;
            stalker.ChaseEnded += OnChaseEnded;
            stalker.GapChanged += OnGapChanged;
            stalker.Caught += OnCaught;
            stalker.Emerging += OnEmerging;
            stalker.Slowed += OnSlowed;
        }
        if (exit != null) exit.Completed += OnCompleted;
        for (int i = 0; i < collectibles.Length; i++) collectibles[i].Collected += OnCollected;
        for (int i = 0; i < checkpoints.Length; i++) checkpoints[i].Activated += OnCheckpoint;
    }

    void OnDisable()
    {
        player.Jumped -= OnJumped;
        player.Landed -= OnLanded;
        player.Stepped -= OnStepped;
        player.GlideOpened -= OnGlideOpened;
        health.Damaged -= OnDamaged;
        receiver.ItemUsed -= OnItemUsed;
        receiver.MudEntered -= OnMudEntered;
        if (stalker != null)
        {
            stalker.ChaseStarted -= OnChaseStarted;
            stalker.ChaseEnded -= OnChaseEnded;
            stalker.GapChanged -= OnGapChanged;
            stalker.Caught -= OnCaught;
            stalker.Emerging -= OnEmerging;
            stalker.Slowed -= OnSlowed;
        }
        if (exit != null) exit.Completed -= OnCompleted;
        for (int i = 0; i < collectibles.Length; i++)
            if (collectibles[i] != null) collectibles[i].Collected -= OnCollected;
        for (int i = 0; i < checkpoints.Length; i++)
            if (checkpoints[i] != null) checkpoints[i].Activated -= OnCheckpoint;
        villainVisible = false;   // Keeps the vignette from getting stuck in the middle of a pulse.
        tension = 0f;
        if (vignette != null) SetVignette(0f);
    }

    static void Play(Sfx id)
    {
        if (AudioManager.Instance != null) AudioManager.Instance.Play(id);
    }

    static void Burst(ParticleSystem system, Vector3 position, int count)
    {
        var at = new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true };
        system.Emit(at, count);
    }

    static void Burst(ParticleSystem system, Vector3 position, int count, Color32 color)
    {
        var at = new ParticleSystem.EmitParams { position = position, applyShapeToPosition = true, startColor = color };
        system.Emit(at, count);
    }

    Vector3 Feet => player.transform.position + Vector3.down * 0.45f;

    void OnJumped() { Play(Sfx.Jump); Burst(dust, Feet, 4); }
    void OnLanded() { Play(Sfx.Land); Burst(dust, Feet, 7); }

    void OnStepped()
    {
        if (player.Climbing) { AudioManager.Soft(Sfx.Climb); return; }
        bool mud = receiver.InMud;
        AudioManager.Soft(mud ? Sfx.Mud : Sfx.Step);
        Burst(dust, Feet, mud ? 3 : 1, mud ? MudColor : WaterColor);
    }

    void OnMudEntered() { Play(Sfx.Mud); Burst(dust, Feet, 8, MudColor); }

    void OnGlideOpened() { Play(Sfx.GlideOpen); Burst(dust, player.transform.position + Vector3.up, 6, WaterColor); }

    void OnDamaged(int lives)
    {
        Play(Sfx.Damage);
        if (!health.WasCaught) Burst(hit, player.transform.position, 10);   // The game stops during the catch, so they would freeze over the scene.
        shake.GenerateImpulseWithForce(1f);
    }

    void OnCollected(PowerUpData data)
    {
        Play(Sfx.Collect);
        Burst(sparkle, player.transform.position, 8);
    }

    void OnItemUsed(PowerUpKind kind)
    {
        Play(Sfx.UseItem);
        Burst(sparkle, player.transform.position, 12);
    }

    void OnCheckpoint(Checkpoint checkpoint)
    {
        Play(Sfx.Checkpoint);
        Burst(sparkle, checkpoint.transform.position, 16);
    }

    void OnCompleted() { Play(Sfx.LevelEnd); Burst(sparkle, player.transform.position, 24); }

    void OnEmerging()
    {
        Play(Sfx.Drain);
        Burst(dust, stalker.transform.position + Vector3.down * 0.45f, 12);
        shake.GenerateImpulseWithForce(0.6f);
    }

    void OnSlowed() { Play(Sfx.Marbles); Burst(sparkle, stalker.transform.position + Vector3.down * 0.45f, 10); }

    void OnChaseStarted()
    {
        if (AudioManager.Instance != null) AudioManager.Instance.SetChase(true);
        shake.GenerateImpulseWithForce(0.5f);
    }

    void OnChaseEnded()
    {
        villainVisible = false;
        tension = 0f;
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetChase(false);
            AudioManager.Instance.SetDanger(0f);
        }
        // Do not revalidate the lists here: when the scene reloads, the chase ends with the items already destroyed.
        SetVignette(0f);
    }

    void OnGapChanged(float gap)
    {
        if (!villainVisible)
        {
            villainVisible = true;
            beatPhase = 0f;
            shake.GenerateImpulseWithForce(0.6f);
        }
        tension = AudioMath.Tension(gap);
        if (AudioManager.Instance != null) AudioManager.Instance.SetDanger(tension);
    }

    void Update()
    {
        if (!villainVisible) return;
        beatPhase += Time.deltaTime * AudioMath.BeatsPerSecond(tension);
        SetVignette(AudioMath.VignetteAlpha(tension, AudioMath.BeatPulse(beatPhase)));
    }

    void OnCaught()
    {
        Play(Sfx.Caught);
        shake.GenerateImpulseWithForce(1.8f);
    }

    // Steps of 1/64 so the Canvas is rebuilt only when the opacity really changes.
    void SetVignette(float opacity)
    {
        // When the scene closes mid-chase the destruction order is not guaranteed and the vignette may already be gone.
        if (vignette == null) return;
        float alpha = Mathf.Round(opacity * 64f) / 64f;
        Color c = vignette.color;
        if (c.a == alpha && vignette.enabled == alpha > 0f) return;
        c.a = alpha;
        vignette.color = c;
        vignette.enabled = alpha > 0f;
    }
}
