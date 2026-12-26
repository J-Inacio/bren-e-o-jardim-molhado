using UnityEngine;

[DefaultExecutionOrder(-10)]   // Runs before PlayerController, which copies the lily pad speed on the same step.
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class LilyPad : MonoBehaviour
{
    const float RearmSeconds = 0.12f;   // Being off it for less than this is just swaying, not a new landing.
    const float RippleFps = 9f, DrawnBottom = -0.6f, Pixel = 1f / 16f;

    [SerializeField] LayerMask playerMask;
    [SerializeField] SpriteRenderer visual;
    [Tooltip("Boiando, pressionada, quase afundando, submersa.")]
    [SerializeField] Sprite[] frames;
    [Tooltip("Onda na superfície. Não acompanha a folha.")]
    [SerializeField] SpriteRenderer ripple;
    [SerializeField] Sprite[] rippleFrames;

    readonly LilyPadMotion motion = new LilyPadMotion();
    Rigidbody2D body;
    BoxCollider2D box;
    Vector2 rest;
    Vector3 visualHome;
    float away = RearmSeconds, rippleTime = -1f;
    bool ridden, armed = true;

    public LilyPadMotion.Phase State => motion.State;
    public float Offset => motion.Offset;
    public bool Ridden => ridden;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        if (visual == null || ripple == null || playerMask.value == 0 || frames == null || frames.Length < 4 || rippleFrames == null || rippleFrames.Length == 0)
        {
            Debug.LogError($"{name}: LilyPad precisa de 'visual', 'ripple', 'playerMask', 4 quadros e os quadros da onda.", this);
            enabled = false;
            return;
        }
        rest = body.position;
        visualHome = visual.transform.localPosition;
        ripple.enabled = false;
    }

    void OnDisable()
    {
        if (body != null) body.linearVelocity = Vector2.zero;
    }

    void FixedUpdate()
    {
        float dt = Time.fixedDeltaTime;
        Vector2 top = body.position + new Vector2(0f, 0.05f);
        bool now = motion.Solid && Physics2D.OverlapBox(top, new Vector2(box.size.x, 0.14f), 0f, playerMask) != null;
        if (!now && ridden) motion.Push(6f);
        ridden = now;
        away = ridden ? 0f : away + dt;
        if (away >= RearmSeconds) armed = true;

        if (motion.AtRest && !ridden) { body.linearVelocity = Vector2.zero; return; }

        LilyPadMotion.Phase before = motion.State;
        motion.Tick(dt, ridden);
        if (motion.State != before)
        {
            if (motion.State == LilyPadMotion.Phase.Sinking) { AudioManager.Soft(Sfx.LilySink); StartRipple(); }
            else if (motion.State == LilyPadMotion.Phase.Floating) StartRipple();
        }
        if (box.enabled != motion.Solid) box.enabled = motion.Solid;
        // Sets the exact speed that reaches the computed height, so physics carries her along.
        body.linearVelocity = new Vector2(0f, (rest.y + motion.Offset - body.position.y) / dt);
    }

    void OnCollisionEnter2D(Collision2D c)
    {
        float impact = Mathf.Abs(c.relativeVelocity.y);
        if (!armed || impact < 2f) return;
        armed = false;
        motion.Push(impact);
        AudioManager.Soft(Sfx.LilyLand);
        StartRipple();
    }

    void StartRipple()
    {
        rippleTime = 0f;
        ripple.enabled = true;
    }

    void Update()
    {
        Sprite frame = frames[FrameIndex()];
        if (visual.sprite != frame) visual.sprite = frame;
        float shake = motion.Warning ? (((int)(Time.time * 14f) & 1) == 0 ? Pixel : -Pixel) : 0f;
        float lift = Mathf.Max(0f, DrawnBottom - motion.Offset);
        visual.transform.localPosition = visualHome + new Vector3(shake, lift, 0f);

        if (rippleTime < 0f) return;
        rippleTime += Time.deltaTime;
        int i = (int)(rippleTime * RippleFps);
        if (i >= rippleFrames.Length) { rippleTime = -1f; ripple.enabled = false; }
        else ripple.sprite = rippleFrames[i];
    }

    int FrameIndex()
    {
        if (motion.Offset < -0.6f) return 3;
        if (motion.Offset < -0.36f) return 2;
        return motion.Offset < -0.12f ? 1 : 0;
    }
}