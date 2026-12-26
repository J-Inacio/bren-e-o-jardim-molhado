using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Slider))]
public class VolumeControl : MonoBehaviour, ISelectHandler, IDeselectHandler, IPointerEnterHandler
{
    [SerializeField] Text label;
    [SerializeField] Image marker;
    [SerializeField] Color normal = Color.white;
    [SerializeField] Color chosen = Color.yellow;

    Slider slider;

    void Awake()
    {
        slider = GetComponent<Slider>();
        if (label != null && marker != null) return;
        Debug.LogError($"{name}: VolumeControl com referência vazia.", this);
        enabled = false;
    }

    void OnEnable()
    {
        if (AudioManager.Instance != null) slider.SetValueWithoutNotify(AudioManager.Instance.Volume);
        slider.onValueChanged.AddListener(Change);
        EventSystem events = EventSystem.current;
        Show(events != null && events.currentSelectedGameObject == gameObject);
    }

    void OnDisable() { slider.onValueChanged.RemoveListener(Change); }

    void Change(float value)
    {
        if (AudioManager.Instance == null) return;
        AudioManager.Instance.SetVolume(Mathf.RoundToInt(value));
        AudioManager.Click();   // Lets the player hear the new volume.
    }

    public void OnSelect(BaseEventData data)
    {
        Show(true);
        if (data is AxisEventData) AudioManager.Soft(Sfx.Select);
    }

    public void OnDeselect(BaseEventData data) { Show(false); }

    public void OnPointerEnter(PointerEventData data)
    {
        if (EventSystem.current.currentSelectedGameObject == gameObject) return;
        AudioManager.Soft(Sfx.Select);
        slider.Select();
    }

    void Show(bool on)
    {
        label.color = on ? chosen : normal;
        marker.enabled = on;
    }
}