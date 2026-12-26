using Unity.Cinemachine;
using UnityEngine;

// Shifts her to 60% of the screen so the villain fits behind her.
public class ChaseCamera : MonoBehaviour
{
    [SerializeField] ShadowStalker stalker;
    [SerializeField] CinemachinePositionComposer composer;
    [Tooltip("0 = centro da tela; +0,1 = 60% da largura.")]
    [SerializeField] float chaseOffset = 0.1f;
    [SerializeField] float speed = 0.5f;

    float current, target;

    void Awake()
    {
        if (stalker == null || composer == null)
        {
            Debug.LogError($"{name}: ChaseCamera com referência vazia.", this);
            enabled = false;
        }
    }

    void OnEnable()
    {
        stalker.ChaseStarted += OnStarted;
        stalker.ChaseEnded += OnEnded;
        current = target = 0f;
        Apply();
    }

    void OnDisable()
    {
        stalker.ChaseStarted -= OnStarted;
        stalker.ChaseEnded -= OnEnded;
    }

    void OnStarted() { target = chaseOffset; }
    void OnEnded() { target = 0f; }

    void LateUpdate()
    {
        if (current == target) return;
        current = Mathf.MoveTowards(current, target, speed * Time.unscaledDeltaTime);
        Apply();
    }

    void Apply()
    {
        ScreenComposerSettings c = composer.Composition;
        c.ScreenPosition = new Vector2(current, c.ScreenPosition.y);
        composer.Composition = c;
    }
}
