using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

// Texts and icons change only when the value changes, to avoid allocations and Canvas rebuilds.
public class HUDController : MonoBehaviour
{
    const float BlinkPeriod = 0.25f, EndingSeconds = 2f, BlinkOn = 0.6f;

    const int PlatePadding = 32;
    const int MinFill = 6;         // Anything narrower would deform the ends of the bar.

    const string HintMarbles = "[E] soltar bolinhas no chão";

    [SerializeField] PowerUpReceiver receiver;
    [Tooltip("Opcional: sem vilão na fase, a barra nunca aparece.")]
    [SerializeField] ShadowStalker stalker;
    [Tooltip("Uma bota por vida, até o máximo.")]
    [SerializeField] Image[] lifeIcons;
    [SerializeField] Sprite lifeSprite, lostLifeSprite;
    [SerializeField] Text firefliesText;
    [Tooltip("Placa atrás do contador; acompanha a largura do texto.")]
    [SerializeField] RectTransform firefliesPlate;
    [Tooltip("Ícone de cada espaço de item; o primeiro é o próximo a ser usado.")]
    [SerializeField] Image[] slotIcons;
    [Tooltip("Como usar o item guardado.")]
    [FormerlySerializedAs("effectText")]
    [SerializeField] Text hintText;
    [Tooltip("Ícone de cada efeito com tempo: pião, botas de mola e galocha, nesta ordem.")]
    [SerializeField] Image[] effectIcons;
    [Tooltip("Pote azul de cada efeito, na mesma ordem. O ícone é filho dele.")]
    [SerializeField] Image[] effectFrames;
    [SerializeField] GameObject chaseRoot;
    [Tooltip("A largura montada na cena é a da barra cheia.")]
    [SerializeField] Image chaseFill;
    [Tooltip("Vantagem (s) que enche a barra por completo.")]
    [SerializeField] float fullGap = 6f;

    PlayerStats stats;
    int shownLives = -1, shownFireflies = -1, shownTotal = -1, shownEffects = -1;
    int shownWidth = -1;
    float fullWidth, effectX, effectStep;

    void Awake()
    {
        if (receiver == null || firefliesText == null || firefliesPlate == null || !Filled(lifeIcons, PlayerStats.MaxLives) || !Filled(slotIcons, ItemInventory<PowerUpData>.DefaultCapacity)
            || hintText == null || !Filled(effectIcons, 3) || !Filled(effectFrames, 3) || chaseRoot == null || chaseFill == null
            || lifeSprite == null || lostLifeSprite == null)
        {
            Debug.LogError($"{name}: HUDController com referência vazia.", this);
            enabled = false;
            return;
        }
        if (GameManager.Instance == null) { Debug.LogError($"{name}: não há GameManager na cena.", this); enabled = false; return; }
        stats = GameManager.Instance.Stats;
        fullWidth = chaseFill.rectTransform.sizeDelta.x;
        effectX = effectFrames[0].rectTransform.anchoredPosition.x;
        effectStep = effectFrames[1].rectTransform.anchoredPosition.x - effectX;
        hintText.horizontalOverflow = HorizontalWrapMode.Overflow;
    }

    static bool Filled(Image[] images, int count)
    {
        if (images == null || images.Length != count) return false;
        for (int i = 0; i < count; i++) if (images[i] == null) return false;
        return true;
    }

    void OnEnable()
    {
        stats.Changed += RefreshStats;
        receiver.Inventory.Changed += RefreshSlots;
        if (stalker != null)
        {
            stalker.ChaseStarted += ShowChase;
            stalker.ChaseEnded += HideChase;
            stalker.GapChanged += SetGap;
        }
        RefreshStats();
        RefreshSlots();
        chaseRoot.SetActive(stalker != null && stalker.IsRecording);
    }

    void OnDisable()
    {
        stats.Changed -= RefreshStats;
        receiver.Inventory.Changed -= RefreshSlots;
        if (stalker != null)
        {
            stalker.ChaseStarted -= ShowChase;
            stalker.ChaseEnded -= HideChase;
            stalker.GapChanged -= SetGap;
        }
    }

    void RefreshStats()
    {
        if (shownLives != stats.Lives)
        {
            shownLives = stats.Lives;
            for (int i = 0; i < lifeIcons.Length; i++) lifeIcons[i].sprite = i < shownLives ? lifeSprite : lostLifeSprite;
        }
        if (shownFireflies != stats.LevelFireflies || shownTotal != stats.LevelTotal)
        {
            shownFireflies = stats.LevelFireflies;
            shownTotal = stats.LevelTotal;
            firefliesText.text = shownFireflies + "/" + shownTotal;
            firefliesPlate.sizeDelta = new Vector2(Mathf.CeilToInt(firefliesText.preferredWidth) + PlatePadding, firefliesPlate.sizeDelta.y);
        }
    }

    void RefreshSlots()
    {
        for (int i = 0; i < slotIcons.Length; i++)
        {
            PowerUpData d = receiver.Inventory.Get(i);
            slotIcons[i].sprite = d == null ? null : d.Icon;
            slotIcons[i].enabled = d != null;
        }
        PowerUpData next = receiver.Inventory.Get(0);
        hintText.text = next == null ? string.Empty : HintMarbles;
    }

    void ShowChase()
    {
        chaseRoot.SetActive(true);
        shownWidth = -1;
    }

    // When the scene closes mid-chase the panel may already be destroyed.
    void HideChase() { if (chaseRoot != null) chaseRoot.SetActive(false); }

    void SetGap(float gap)
    {
        int width = Mathf.RoundToInt(Mathf.Clamp01(gap / fullGap) * fullWidth);
        if (width > 0) width = Mathf.Max(width, MinFill);
        if (width == shownWidth) return;
        shownWidth = width;
        chaseFill.enabled = width > 0;
        chaseFill.rectTransform.sizeDelta = new Vector2(width, chaseFill.rectTransform.sizeDelta.y);
    }

    void Update()
    {
        float speed = receiver.SpeedEffect.TimeLeft, jump = receiver.JumpEffect.TimeLeft, galoshes = receiver.GaloshesEffect.TimeLeft;
        int active = (speed > 0f ? 1 : 0) | (jump > 0f ? 2 : 0) | (galoshes > 0f ? 4 : 0);
        if (active != shownEffects) { shownEffects = active; PlaceEffects(); }
        effectIcons[0].enabled = Lit(speed);
        effectIcons[1].enabled = Lit(jump);
        effectIcons[2].enabled = Lit(galoshes);
    }

    static bool Lit(float timeLeft)
    {
        if (timeLeft <= 0f) return false;
        return timeLeft > EndingSeconds || Mathf.Repeat(timeLeft, BlinkPeriod) < BlinkPeriod * BlinkOn;
    }

    void PlaceEffects()
    {
        int place = 0;
        for (int i = 0; i < effectIcons.Length; i++)
        {
            bool active = (shownEffects & (1 << i)) != 0;
            effectFrames[i].enabled = active;
            if (!active) continue;
            RectTransform rt = effectFrames[i].rectTransform;
            rt.anchoredPosition = new Vector2(effectX + effectStep * place++, rt.anchoredPosition.y);
        }
    }
}
