using UnityEngine;

public class BubbleSparkles : MonoBehaviour
{
    const float HalfWidth = 90f, HalfHeight = 88f, CenterY = 48f, Rise = 100f, RiseSpeed = 9f;

    [SerializeField] SpriteRenderer[] bubbles;
    [Tooltip("Em pixels: x a partir do meio e altura no começo.")]
    [SerializeField] Vector2[] bubbleStarts;
    [SerializeField] SpriteRenderer[] fireflies;
    [SerializeField] Vector2[] fireflyPlaces;
    [SerializeField] Sprite fireflyDim, fireflyBright;

    float time;

    void Awake()
    {
        if (bubbles == null || bubbleStarts == null || bubbles.Length != bubbleStarts.Length || fireflies == null || fireflyPlaces == null
            || fireflies.Length != fireflyPlaces.Length || fireflyDim == null || fireflyBright == null)
        {
            Debug.LogError($"{name}: BubbleSparkles com referência vazia.", this);
            enabled = false;
            return;
        }
        gameObject.SetActive(false);
    }

    public void Show()
    {
        if (!gameObject.activeSelf) gameObject.SetActive(true);
    }

    void Update()
    {
        time += Time.deltaTime;
        for (int i = 0; i < bubbles.Length; i++)
        {
            Vector2 start = bubbleStarts[i];
            float y = (start.y + time * RiseSpeed) % Rise;
            float up = (y + 6f - CenterY) / HalfHeight;
            float limit = HalfWidth * Mathf.Sqrt(Mathf.Max(0f, 1f - up * up)) - 5f;
            float x = Mathf.Sign(start.x) * Mathf.Min(Mathf.Abs(start.x), limit) + Mathf.Sin(time * 2f + start.y);
            Place(bubbles[i], x, y + 6f);
            bubbles[i].color = new Color(1f, 1f, 1f, 0.9f * Mathf.Clamp01(Mathf.Min(y, Rise - y) / 8f));
        }
        for (int i = 0; i < fireflies.Length; i++)
        {
            float glow = Mathf.Sin(time * 2.2f + i * 1.9f);
            fireflies[i].enabled = glow > -0.35f;
            fireflies[i].sprite = glow > 0.4f ? fireflyBright : fireflyDim;
            Place(fireflies[i], fireflyPlaces[i].x + Mathf.Sin(time * 0.9f + i) * 3f, fireflyPlaces[i].y + Mathf.Cos(time * 0.7f + i * 2f) * 2f);
        }
    }

    static void Place(SpriteRenderer r, float x, float y)
    {
        r.transform.localPosition = new Vector3(Mathf.Round(x) / 16f, Mathf.Round(y) / 16f, 0f);
    }
}
