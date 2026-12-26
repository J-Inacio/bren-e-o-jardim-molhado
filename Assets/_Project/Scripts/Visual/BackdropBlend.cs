using UnityEngine;

// Depends only on the camera x, so respawning at a checkpoint already shows the right place.
[DefaultExecutionOrder(110)]
public class BackdropBlend : MonoBehaviour
{
    [Tooltip("Some na passagem: camadas e enfeites da mata.")]
    [SerializeField] SpriteRenderer[] forest;
    [Tooltip("Aparece na passagem, atrás da mata: camadas e enfeites do campo.")]
    [SerializeField] SpriteRenderer[] field;
    [Tooltip("Fica a fase toda: céu e copas.")]
    [SerializeField] SpriteRenderer[] always;

    [Header("x da câmera")]
    [SerializeField] float fadeFrom = 84f;
    [SerializeField] float fadeTo = 108f;
    [SerializeField] float middleX = 180f;
    [SerializeField] float endX = 390f;

    [Header("Tom do fundo")]
    [SerializeField] Color startTint = Color.white;
    [SerializeField] Color middleTint = Color.white;
    [SerializeField] Color endTint = Color.white;
    [Tooltip("Cor da câmera no tom branco: o alto das copas já com a luz da fase.")]
    [SerializeField] Color skyTop = Color.black;

    const float Step = 0.25f;   // Colors are recomputed only after the camera moves this much.

    Camera cam;
    float shownX = float.NegativeInfinity;

    void Awake()
    {
        cam = Camera.main;
        if (cam != null && forest != null && field != null && always != null) return;
        Debug.LogError($"{name}: BackdropBlend sem câmera ou sem camadas.", this);
        enabled = false;
    }

    void LateUpdate()
    {
        float x = cam.transform.position.x;
        if (Mathf.Abs(x - shownX) < Step) return;
        shownX = x;
        Color tint = BackdropBlendMath.Tint(x, startTint, middleTint, endTint, fadeFrom, middleX, endX);
        BackdropBlendMath.Fade(Mathf.InverseLerp(fadeFrom, fadeTo, x), out float forestAlpha, out float fieldAlpha);
        Paint(forest, tint, forestAlpha);
        Paint(field, tint, fieldAlpha);
        Paint(always, tint, 1f);
        Color sky = skyTop * tint;
        sky.a = 1f;
        cam.backgroundColor = sky;
    }

    static void Paint(SpriteRenderer[] group, Color tint, float alpha)
    {
        tint.a = alpha;
        for (int i = 0; i < group.Length; i++)
        {
            group[i].enabled = alpha > 0f;   // A fully transparent layer should not cost a draw call.
            group[i].color = tint;
        }
    }
}
