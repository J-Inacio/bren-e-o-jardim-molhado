using UnityEngine;

public class CatchRespawn : MonoBehaviour
{
    [SerializeField] ShadowStalker stalker;
    [SerializeField] Rigidbody2D player;
    [SerializeField] ChaseTrigger trigger;
    [SerializeField] Transform respawnPoint;

    void Awake()
    {
        if (stalker == null || player == null || trigger == null || respawnPoint == null)
            Debug.LogError($"{name}: CatchRespawn com referência vazia.", this);
    }

    void OnEnable() { stalker.Caught += OnCaught; }
    void OnDisable() { stalker.Caught -= OnCaught; }

    // The stalker already called EndChase, so it is safe to move the player.
    void OnCaught()
    {
        player.position = respawnPoint.position;
        player.linearVelocity = Vector2.zero;
        trigger.Rearm();
    }
}
