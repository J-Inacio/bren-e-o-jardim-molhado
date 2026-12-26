using UnityEngine;

[DefaultExecutionOrder(100)]
[RequireComponent(typeof(SpriteRenderer))]
public class ParallaxLayer : MonoBehaviour
{
    const float Pixel = 1f / 16f;

    [SerializeField, Range(0f, 1f)] float factor = 0.3f;
    [Tooltip("Acima de 0,5, a base do fundo sobe além do chão de baixo quando ela está no alto, e aparece uma faixa vazia.")]
    [SerializeField] float verticalFactor = 0.5f;

    [Tooltip("Altura do meio da imagem com a câmera em y = 0.")]
    [SerializeField] float height = 1f;
    [Tooltip("Desligado: enfeite único, que aparece uma vez só. O x em que foi montado é o lugar dele com a câmera em x = 0.")]
    [SerializeField] bool repeats = true;

    public float Shift { get; set; }

    Transform cam;
    float period, homeX;

    void Awake()
    {
        Camera main = Camera.main;
        if (main == null)
        {
            Debug.LogError($"{name}: ParallaxLayer não achou a Main Camera.", this);
            enabled = false;
            return;
        }
        cam = main.transform;
        period = GetComponent<SpriteRenderer>().sprite.bounds.size.x;
        homeX = transform.position.x;
    }

    void LateUpdate()
    {
        Vector3 c = cam.position;
        float slide = c.x * factor;
        float x = Mathf.Round((repeats ? c.x - slide % period : homeX + Shift + c.x - slide) / Pixel) * Pixel;
        float y = Mathf.Round(c.y * verticalFactor / Pixel) * Pixel;
        transform.position = new Vector3(x, y + height, 0f);
    }
}
