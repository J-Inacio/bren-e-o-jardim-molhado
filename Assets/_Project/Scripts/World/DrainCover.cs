using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class DrainCover : MonoBehaviour
{
    [SerializeField] Sprite closed;
    [SerializeField] Sprite open;

    SpriteRenderer target;

    void Awake()
    {
        target = GetComponent<SpriteRenderer>();
        if (closed == null || open == null) Debug.LogError($"{name}: DrainCover sem 'closed' ou 'open'.", this);
    }

    public void SetOpen(bool isOpen)
    {
        if (target != null) target.sprite = isOpen ? open : closed;
    }
}
