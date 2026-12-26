using System;
using UnityEngine;

// Locks on the first touch so the next level does not load twice.
[RequireComponent(typeof(Collider2D))]
public class LevelExit : MonoBehaviour
{
    [SerializeField] LevelConfig config;
    [Tooltip("Opcional: perseguição encerrada ao sair.")]
    [SerializeField] ShadowStalker stalker;

    [Tooltip("Opcional: cena que passa entre a chegada e a próxima tela (a casa da Bren).")]
    [SerializeField] HouseEnding ending;

    bool used;

    public event Action Completed;

    void Awake()
    {
        if (config == null) Debug.LogError($"{name}: LevelExit sem 'config'.", this);
        if (!GetComponent<Collider2D>().isTrigger) Debug.LogError($"{name}: o colisor do LevelExit deve ser trigger.", this);
    }

    void OnEnable() { if (ending != null) ending.Finished += LoadNext; }
    void OnDisable() { if (ending != null) ending.Finished -= LoadNext; }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (used || config == null || !other.TryGetComponent(out PlayerController _)) return;
        if (GameManager.Instance == null) return;
        if (other.TryGetComponent(out PlayerHealth health) && health.IsDead) return;   // Caught on the same physics step: the death wins.
        used = true;
        GetComponent<Collider2D>().enabled = false;
        if (ending != null && ending.isActiveAndEnabled)   // Disabled by a setup error: the level still ends.
        {
            GameManager.Instance.StopClock();
            ending.Play();   // It takes over the villain, who still appears in the scene.
            Completed?.Invoke();
            return;
        }
        if (stalker != null) stalker.EndChase();
        Completed?.Invoke();
        LoadNext();
    }

    void LoadNext() { GameManager.Instance.CompleteLevel(config.NextScene); }
}
