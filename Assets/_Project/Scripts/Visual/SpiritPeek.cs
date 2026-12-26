using UnityEngine;

[RequireComponent(typeof(SpriteRenderer), typeof(ParallaxLayer))]
public class SpiritPeek : MonoBehaviour
{
    const float HideSpeed = 2.6f, ReturnSpeed = 0.5f, BlinkStep = 0.07f;

    [SerializeField] Transform player;
    [Tooltip("Dois de respiração, olhos semicerrados, olhos fechados, encolhendo, quase sumido.")]
    [SerializeField] Sprite[] frames;
    [Tooltip("Blocos que ele desliza para trás do tronco. Zero: está num oco e some no escuro.")]
    [SerializeField] float hideX;
    [SerializeField] float nearDistance = 5f;

    Camera cam;
    SpriteRenderer sr;
    ParallaxLayer layer;
    float hidden;
    float clock, nextBlink;

    public float Hidden => hidden;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        layer = GetComponent<ParallaxLayer>();
        cam = Camera.main;
        if (player == null || frames == null || frames.Length < 6)
        {
            Debug.LogError($"{name}: SpiritPeek precisa de 'player' e 6 quadros.", this);
            enabled = false;
            return;
        }
        nextBlink = Random.Range(1f, 4f);
    }

    void Update()
    {
        if (!ScreenGate.IsOnScreen(cam, transform.position)) return;
        float dt = Time.deltaTime;
        bool near = Mathf.Abs(player.position.x - transform.position.x) < nearDistance;
        hidden = Mathf.MoveTowards(hidden, near ? 1f : 0f, (near ? HideSpeed : ReturnSpeed) * dt);
        float ease = Mathf.SmoothStep(0f, 1f, hidden);
        layer.Shift = hideX * ease;
        if (hideX == 0f) sr.color = new Color(1f, 1f, 1f, 1f - ease);

        clock += dt;
        Sprite frame = frames[FrameIndex()];
        if (sr.sprite != frame) sr.sprite = frame;
    }

    int FrameIndex()
    {
        if (hidden > 0.6f) return 5;
        if (hidden > 0.15f) return 4;
        float blink = clock - nextBlink;
        if (blink >= 0f)
        {
            if (blink < BlinkStep) return 2;
            if (blink < BlinkStep * 2.5f) return 3;
            if (blink < BlinkStep * 3.5f) return 2;
            nextBlink = clock + Random.Range(2.5f, 6f);
        }
        return ((int)(clock / 0.9f) & 1) == 0 ? 0 : 1;
    }
}