using UnityEngine;

[RequireComponent(typeof(Hazard), typeof(Rigidbody2D))]
public class UmbrellaBat : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float patrolRange = 2.5f;
    [Tooltip("Opcional: batida de asas, parada durante o mergulho.")]
    [SerializeField] SpriteFlipbook wings;
    [Tooltip("Opcional: guarda-chuva fechado, mostrado no mergulho.")]
    [SerializeField] Sprite diveSprite;

    BatBrain brain;
    Rigidbody2D body;
    Camera cam;
    SpriteRenderer sprite;
    bool diving;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        sprite = GetComponent<SpriteRenderer>();
        cam = Camera.main;
        if (cam == null) Debug.LogError($"{name}: não há câmera com a tag MainCamera; o inimigo não vai congelar fora da tela.", this);
        if (target == null)
        {
            Debug.LogError($"{name}: UmbrellaBat sem 'target'.", this);
            enabled = false;
            return;
        }
        brain = new BatBrain(transform.position, patrolRange);
    }

    void FixedUpdate()
    {
        if (!ScreenGate.IsOnScreen(cam, transform.position)) return;
        brain.Tick(Time.fixedDeltaTime, target.position);
        body.MovePosition(brain.Position);
        ShowDive(brain.Current == BatBrain.Phase.Dive);
    }

    void OnEnable() { diving = false; }

    void ShowDive(bool dive)
    {
        if (dive == diving || wings == null || diveSprite == null || sprite == null) return;
        diving = dive;
        wings.enabled = !dive;
        if (!dive) return;
        sprite.sprite = diveSprite;
        AudioManager.Soft(Sfx.Dive);   // Warns the player about the attack.
    }
}
