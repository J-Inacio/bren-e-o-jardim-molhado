using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public class ImageFlipbook : MonoBehaviour
{
    [SerializeField] Sprite[] frames;
    [SerializeField] float fps = 6f;
    [Tooltip("Quantos pixels sobe e desce; 0 = parado.")]
    [SerializeField] float sway;
    [Tooltip("Segundos de uma subida e descida completa.")]
    [SerializeField] float period = 4f;

    Image target;
    Vector2 home;
    int shown = -1, shownOffset;

    void Awake()
    {
        target = GetComponent<Image>();
        home = target.rectTransform.anchoredPosition;
        if (frames == null || frames.Length == 0 || fps <= 0f || period <= 0f)
        {
            Debug.LogError($"{name}: ImageFlipbook precisa de 'frames', 'fps' > 0 e 'period' > 0.", this);
            enabled = false;
        }
    }

    void Update()
    {
        int index = (int)(Time.time * fps) % frames.Length;
        if (index != shown) { shown = index; target.sprite = frames[index]; }
        int offset = Mathf.RoundToInt(Mathf.Sin(Time.time * 2f * Mathf.PI / period) * sway);
        if (offset == shownOffset) return;
        shownOffset = offset;
        target.rectTransform.anchoredPosition = home + new Vector2(0f, offset);
    }
}
