using System;
using UnityEngine;

// The collider is disabled on the first touch so it cannot be collected twice.
[RequireComponent(typeof(Collider2D))]
public class Collectible : MonoBehaviour
{
    [SerializeField] PowerUpData data;

    bool taken;

    public PowerUpData Data => data;
    public event Action<PowerUpData> Collected;

    void Awake()
    {
        if (data == null) Debug.LogError($"{name}: Collectible sem 'data'.", this);
        if (!GetComponent<Collider2D>().isTrigger) Debug.LogError($"{name}: o colisor do Collectible deve ser trigger.", this);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (taken || data == null || !other.TryGetComponent(out PowerUpReceiver receiver)) return;
        // During a scene change the counter may already be reset, and this would count for the new run.
        if (GameManager.Instance != null && GameManager.Instance.IsLoading) return;
        if (!receiver.Collect(data)) return;
        taken = true;
        GetComponent<Collider2D>().enabled = false;
        Collected?.Invoke(data);
        gameObject.SetActive(false);
    }
}
