using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Hovering also selects, so two buttons are never lit at once.
[RequireComponent(typeof(Button))]
public class MenuButton : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler, IPointerDownHandler, IPointerUpHandler
{
    [Tooltip("Opcional: os botões de mudo só têm ícone.")]
    [SerializeField] Text label;
    [Tooltip("Opcional: o vaga-lume ao lado do botão.")]
    [SerializeField] Image marker;
    [Tooltip("Texto ou ícone: desce um pixel com o botão apertado.")]
    [SerializeField] RectTransform content;
    [SerializeField] Color normal = Color.white;
    [SerializeField] Color chosen = Color.yellow;

    Button button;
    bool pressed;

    void Awake()
    {
        button = GetComponent<Button>();
        if (content != null) return;
        Debug.LogError($"{name}: MenuButton sem 'content'.", this);
        enabled = false;
    }

    void OnEnable()
    {
        EventSystem events = EventSystem.current;
        Show(events != null && events.currentSelectedGameObject == gameObject);
    }

    void OnDisable() { Press(false); }   // The click may close the panel mid-press.

    // The sound is only for the player's choice: screens also select a button when they open.
    public void OnSelect(BaseEventData data)
    {
        Show(true);
        if (data is AxisEventData) AudioManager.Soft(Sfx.Select);
    }

    public void OnDeselect(BaseEventData data) { Show(false); }

    public void OnPointerEnter(PointerEventData data)
    {
        if (!button.IsInteractable()) return;
        if (EventSystem.current.currentSelectedGameObject != gameObject) AudioManager.Soft(Sfx.Select);
        button.Select();
    }

    public void OnPointerDown(PointerEventData data) { if (button.IsInteractable()) Press(true); }
    public void OnPointerUp(PointerEventData data) { Press(false); }

    void Press(bool down)
    {
        if (down == pressed) return;
        pressed = down;
        content.anchoredPosition += down ? Vector2.down : Vector2.up;
    }

    void Show(bool on)
    {
        if (label != null) label.color = on ? chosen : normal;
        if (marker != null) marker.enabled = on;
    }
}
