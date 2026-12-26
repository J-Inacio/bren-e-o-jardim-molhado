using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class SpriteFlipbook : MonoBehaviour
{
    [SerializeField] Sprite[] frames;
    [SerializeField] float fps = 4f;
    [Tooltip("Quadros de avanço, para vários iguais lado a lado não andarem juntos.")]
    [SerializeField, Min(0f)] float offset;

    SpriteRenderer target;
    int shown = -1;

    void Awake()
    {
        target = GetComponent<SpriteRenderer>();
        if (frames == null || frames.Length == 0 || fps <= 0f)
        {
            Debug.LogError($"{name}: SpriteFlipbook precisa de 'frames' e 'fps' > 0.", this);
            enabled = false;
        }
    }

    void OnEnable() { shown = -1; }   // Another component may have changed the sprite while this one was disabled.

    void Update()
    {
        int index = (int)(Time.time * fps + offset) % frames.Length;
        if (index == shown) return;
        shown = index;
        target.sprite = frames[index];
    }
}
