using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class EnemyHealth : MonoBehaviour
{
    static readonly Color FlashColor = new Color(1f, 0.25f, 0.25f, 1f);

    [SerializeField, Min(1)] int maxHits = 1;
    [Tooltip("Quanto recua, em blocos, ao levar um golpe que não derrota.")]
    [SerializeField] float knockback = 0.6f;
    [SerializeField] float flashTime = 0.09f;
    [Tooltip("Quadros da reação a um golpe que não derrota. Vazio: só pisca.")]
    [SerializeField] Sprite[] hurtFrames;
    [Tooltip("Um golpe só conta uma vez, mesmo que a área do golpe fique em cima por vários quadros.")]
    [SerializeField] float hitCooldown = 0.2f;
    [Header("Vira água ao ser derrotado")]
    [Tooltip("Quadros do derretimento. Vazio: some na hora.")]
    [SerializeField] Sprite[] meltFrames;
    [Tooltip("Voa: derrete parado no ar e só depois a gota cai.")]
    [SerializeField] bool meltsInAir;
    [Tooltip("Do fim do desenho até a posição do objeto. Zero quando o pivô fica nos pés.")]
    [SerializeField] float bottomOffset;
    [SerializeField] LayerMask groundMask;
    [Tooltip("Camada da água: a gota para na superfície. Espinhos e lama, na mesma camada, não contam.")]
    [SerializeField] LayerMask waterMask;
    [SerializeField] SplashPool splashes;

    const float HurtFrameTime = 0.09f, MeltFrameTime = 0.09f, FallGravity = 45f, MaxFall = 30f;

    Collider2D body;
    MonoBehaviour[] brains;
    IKnockback knock;
    SpriteRenderer[] renderers;
    Color[] baseColors;
    HitCounter hits;
    SpriteFlipbook[] flipbooks;
    Sprite spriteBefore;
    Sprite spriteUnderHurt;
    Vector3 positionBefore;
    Coroutine vanishing, flashing;
    bool bodyWasOn = true;

    public bool Defeated { get; private set; }
    public int HitsLeft => hits.Left;

    void Awake()
    {
        body = GetComponent<Collider2D>();
        brains = GetComponents<MonoBehaviour>();
        knock = GetComponent<IKnockback>();
        renderers = GetComponentsInChildren<SpriteRenderer>(true);
        baseColors = new Color[renderers.Length];
        for (int i = 0; i < renderers.Length; i++) baseColors[i] = renderers[i].color;
        hits = new HitCounter(maxHits, hitCooldown);
        flipbooks = GetComponentsInChildren<SpriteFlipbook>(true);
    }

    void OnDisable()
    {
        if (vanishing != null) { StopCoroutine(vanishing); vanishing = null; }
        StopFlash();
    }

    public bool TakeHit(float dirX)
    {
        if (Defeated || !hits.TryHit(Time.time)) return false;
        if (hits.Dead) { Defeat(); return true; }
        if (knock != null) knock.Knockback(Mathf.Sign(dirX) * knockback);
        StopFlash();
        flashing = StartCoroutine(Flash());
        return true;
    }

    public void Defeat()
    {
        if (Defeated) return;
        Defeated = true;
        StopFlash();
        bodyWasOn = body.enabled;
        body.enabled = false;
        for (int i = 0; i < brains.Length; i++)   // Otherwise the slug would turn its own collider back on.
            if (brains[i] != null && brains[i] != this) brains[i].enabled = false;
        for (int i = 0; i < flipbooks.Length; i++) flipbooks[i].enabled = false;
        spriteBefore = renderers[0].sprite;
        positionBefore = transform.position;
        if (AudioManager.Instance != null) AudioManager.Instance.Play(Sfx.Defeat);
        vanishing = StartCoroutine(Melt());
    }

    public void Revive()
    {
        hits.Reset();
        if (!Defeated) return;
        if (vanishing != null) { StopCoroutine(vanishing); vanishing = null; }
        Defeated = false;
        transform.position = positionBefore;   // Before re-enabling: patrolling enemies return to the start on their own.
        renderers[0].sprite = spriteBefore;
        gameObject.SetActive(true);
        for (int i = 0; i < flipbooks.Length; i++) flipbooks[i].enabled = true;
        for (int i = 0; i < brains.Length; i++)
            if (brains[i] != null) brains[i].enabled = true;
        body.enabled = bodyWasOn;
    }

    IEnumerator Flash()
    {
        for (int i = 0; i < renderers.Length; i++) renderers[i].color = FlashColor;
        SpriteRenderer body = renderers[0];
        float hurtTime = hurtFrames != null ? hurtFrames.Length * HurtFrameTime : 0f;
        float length = Mathf.Max(flashTime, hurtTime);
        bool red = true;
        Sprite shown = null;
        for (float t = 0f; t < length; t += Time.deltaTime)
        {
            if (red && t >= flashTime) { red = false; RestoreColors(); }   // Only at the start, so it does not hide the reaction.
            if (t < hurtTime)
            {
                if (body.sprite != shown) spriteUnderHurt = body.sprite;
                shown = hurtFrames[Mathf.Min((int)(t / HurtFrameTime), hurtFrames.Length - 1)];
                body.sprite = shown;
            }
            yield return null;
        }
        if (body.sprite != shown) spriteUnderHurt = null;
        flashing = null;
        EndHurt();
    }

    void EndHurt()
    {
        if (spriteUnderHurt != null) { renderers[0].sprite = spriteUnderHurt; spriteUnderHurt = null; }
        RestoreColors();
    }

    void StopFlash()
    {
        if (flashing != null) { StopCoroutine(flashing); flashing = null; }
        if (renderers != null) EndHurt();
    }

    void RestoreColors()
    {
        for (int i = 0; i < renderers.Length; i++)
            if (renderers[i] != null) renderers[i].color = baseColors[i];
    }

    IEnumerator Melt()
    {
        float surface = SurfaceBelow(), rest = surface + bottomOffset, speed = 0f;
        float meltTime = meltFrames != null ? meltFrames.Length * MeltFrameTime : 0f;
        for (float t = 0f; t < meltTime || transform.position.y > rest; t += Time.deltaTime)
        {
            if (meltTime > 0f) renderers[0].sprite = meltFrames[Mathf.Min((int)(t / MeltFrameTime), meltFrames.Length - 1)];
            if (!meltsInAir || t >= meltTime)
            {
                speed += FallGravity * Time.deltaTime;
                Vector3 p = transform.position;
                p.y = Mathf.Max(rest, p.y - speed * Time.deltaTime);
                transform.position = p;
            }
            yield return null;
        }
        if (splashes != null) splashes.Play(new Vector2(transform.position.x, surface));
        vanishing = null;
        gameObject.SetActive(false);
    }

    float SurfaceBelow()
    {
        Vector2 from = (Vector2)transform.position + Vector2.up * 0.1f;
        RaycastHit2D ground = Physics2D.Raycast(from, Vector2.down, MaxFall, groundMask);
        float y = ground.collider != null ? ground.point.y : transform.position.y - bottomOffset;
        RaycastHit2D water = Physics2D.Raycast(from, Vector2.down, MaxFall, waterMask);
        if (water.collider != null && water.point.y > y && water.collider.TryGetComponent(out Hazard hazard) && hazard.IsPuddle) y = water.point.y;
        return y;
    }
}
