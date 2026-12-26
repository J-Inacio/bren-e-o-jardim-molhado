using UnityEngine;
using UnityEngine.UI;

public class SoundButtons : MonoBehaviour
{
    [SerializeField] Button musicButton, soundButton;
    [SerializeField] Image musicIcon, soundIcon;
    [SerializeField] Sprite musicOn, musicOff, soundOn, soundOff;

    AudioManager watched;   // Kept so the unsubscribe hits the same instance.

    void Awake()
    {
        if (musicButton == null || soundButton == null || musicIcon == null || soundIcon == null
            || musicOn == null || musicOff == null || soundOn == null || soundOff == null)
        {
            Debug.LogError($"{name}: SoundButtons com referência vazia.", this);
            enabled = false;
        }
    }

    void OnEnable()
    {
        musicButton.onClick.AddListener(ToggleMusic);
        soundButton.onClick.AddListener(ToggleSound);
        watched = AudioManager.Instance;
        if (watched != null) watched.SettingsChanged += Refresh;   // Changing the volume also unmutes.
        Refresh();
    }

    void OnDisable()
    {
        if (musicButton != null) musicButton.onClick.RemoveListener(ToggleMusic);
        if (soundButton != null) soundButton.onClick.RemoveListener(ToggleSound);
        if (watched != null) watched.SettingsChanged -= Refresh;
        watched = null;
    }

    void ToggleMusic()
    {
        AudioManager audio = AudioManager.Instance;
        if (audio == null) return;
        audio.SetMusicMuted(!audio.MusicMuted);
        AudioManager.Click();
    }

    void ToggleSound()
    {
        AudioManager audio = AudioManager.Instance;
        if (audio == null) return;
        audio.SetAllMuted(!audio.AllMuted);
        AudioManager.Click();
    }

    void Refresh()
    {
        AudioManager audio = AudioManager.Instance;
        musicIcon.sprite = audio != null && audio.MusicMuted ? musicOff : musicOn;
        soundIcon.sprite = audio != null && audio.AllMuted ? soundOff : soundOn;
    }
}
