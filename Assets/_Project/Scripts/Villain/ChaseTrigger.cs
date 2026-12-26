using UnityEngine;

// Fires once so crossing it again does not restart the chase.
[RequireComponent(typeof(Collider2D))]
public class ChaseTrigger : MonoBehaviour
{
    [SerializeField] ShadowStalker stalker;
    [Tooltip("Bueiro de onde o vilão sai. Vazio: sai de onde a perseguição começou (cenas de teste).")]
    [SerializeField] Transform spawnPoint;
    bool armed = true;

    public bool Armed => armed;

    void Awake()
    {
        if (stalker == null) Debug.LogError($"{name}: ChaseTrigger sem 'stalker'.", this);
        if (!GetComponent<Collider2D>().isTrigger) Debug.LogError($"{name}: o colisor do ChaseTrigger deve ser trigger.", this);
    }

    public void Rearm() => armed = true;
    public void Disarm() => armed = false;

    // Past the trigger the chase restarts without the drain: it is behind her and the villain would come out right
    // on top of her.
    public void ResetFor(Vector2 respawn)
    {
        if (respawn.x > transform.position.x) { armed = false; stalker.BeginChase(); }
        else armed = true;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (!armed || !other.TryGetComponent(out PlayerController _)) return;
        armed = false;
        stalker.BeginChase(spawnPoint);
    }
}
