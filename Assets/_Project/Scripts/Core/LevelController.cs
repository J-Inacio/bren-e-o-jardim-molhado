using UnityEngine;

public class LevelController : MonoBehaviour
{
    [SerializeField] LevelConfig config;
    [SerializeField] PlayerHealth health;
    [Tooltip("Opcional: fases sem perseguição não têm vilão.")]
    [SerializeField] ShadowStalker stalker;

    EnemyHealth[] enemies;

    public LevelConfig Config => config;

    void Awake()
    {
        if (config == null || health == null)
        {
            Debug.LogError($"{name}: LevelController sem 'config' ou 'health'.", this);
            enabled = false;
            return;
        }
        if (stalker != null) stalker.Configure(config.StalkerRate, config.StalkerCatchUpRate, config.StalkerStartGap);
        health.HandlesGameOver = true;
        enemies = FindObjectsByType<EnemyHealth>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (GameManager.Instance != null) GameManager.Instance.Stats.StartLevel(CountFireflies());
    }

    // Counted from the level itself, so changing the scene updates the HUD total.
    static int CountFireflies()
    {
        int total = 0;
        foreach (Collectible item in FindObjectsByType<Collectible>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (item.Data != null && item.Data.Kind == PowerUpKind.Firefly) total++;
        return total;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && !gm.IsLoading) gm.Stats.AddTime(Time.deltaTime);
    }

    void OnEnable() { health.GameOver += OnGameOver; health.Respawned += ReviveEnemies; }
    void OnDisable() { health.GameOver -= OnGameOver; health.Respawned -= ReviveEnemies; }

    // Defeated enemies come back so the level restarts whole.
    void ReviveEnemies()
    {
        for (int i = 0; i < enemies.Length; i++)
            if (enemies[i] != null) enemies[i].Revive();
    }

    void OnGameOver()
    {
        if (GameManager.Instance != null) GameManager.Instance.GameOver();
    }
}
