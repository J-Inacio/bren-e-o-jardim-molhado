using UnityEngine;

// DeathScreen controls it, so the fade waits for the animation to finish.
[RequireComponent(typeof(SpriteRenderer))]
public class CatchScene : MonoBehaviour
{
    const float FeetBelowRoot = 0.45f;
    const float MaxDrop = 5f;            // No ground nearby (pit): the scene plays in the air.
    const int LandFrames = 2;

    [SerializeField] PlayerController player;
    [SerializeField] SpriteRenderer playerSprite;
    [SerializeField] ShadowStalker stalker;
    [SerializeField] LayerMask groundMask;
    [SerializeField] Sprite[] frames;
    [SerializeField] float framesPerSecond = 7f;
    [Tooltip("Blocos do centro do quadro até a Bren no primeiro quadro, com o vilão virado para a direita.")]
    [SerializeField] float playerOffset = 1f;

    SpriteRenderer sprite;
    float time, startY, groundY, x;

    public bool IsPlaying { get; private set; }

    void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        sprite.enabled = false;
        if (player == null || playerSprite == null || stalker == null || groundMask.value == 0 || frames == null || frames.Length == 0)
        {
            Debug.LogError($"{name}: CatchScene com referência vazia.", this);
            enabled = false;
        }
    }

    void OnDisable() { Stop(); }

    public void Play()
    {
        if (!isActiveAndEnabled) return;
        Vector2 at = player.transform.position;
        float gap = at.x - stalker.transform.position.x;
        bool left = Mathf.Abs(gap) > 0.05f ? gap < 0f : player.FacingLeft;
        x = at.x - (left ? -playerOffset : playerOffset);
        startY = groundY = at.y - FeetBelowRoot;
        RaycastHit2D hit = Physics2D.Raycast(at, Vector2.down, MaxDrop, groundMask);
        if (hit.collider != null) groundY = hit.point.y;

        time = 0f;
        IsPlaying = true;
        sprite.flipX = left;
        playerSprite.enabled = false;
        sprite.enabled = true;
        Show();
    }

    public void Stop()
    {
        IsPlaying = false;
        if (sprite == null || !sprite.enabled) return;
        sprite.enabled = false;
        if (playerSprite != null) playerSprite.enabled = true;   // She may already be destroyed when the scene is closing.
    }

    void Update()
    {
        if (!IsPlaying) return;
        time += Time.unscaledDeltaTime;   // The game is stopped, so it uses unscaled time.
        Show();
    }

    void Show()
    {
        float step = time * framesPerSecond;
        int i = Mathf.Min((int)step, frames.Length - 1);
        sprite.sprite = frames[i];
        transform.position = new Vector3(x, Mathf.Lerp(startY, groundY, step / LandFrames), 0f);
        if (step >= frames.Length) IsPlaying = false;
    }
}
