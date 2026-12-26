using UnityEngine;
using UnityEngine.SceneManagement;

// Lives on the GameManager object across scenes, so it must never hold a reference to a scene object.
[DefaultExecutionOrder(-90)]
public class AudioManager : MonoBehaviour
{
    const float Fade = 0.5f;
    const float MusicVolume = 0.45f;
    const float RainVolume = 0.25f;
    const string MusicKey = "audio.musicMuted", AllKey = "audio.allMuted";
    const string VolumeKey = "audio.volume";

    [SerializeField] AudioClip[] effects;
    [SerializeField] AudioClip explorationMusic;
    [SerializeField] AudioClip chaseMusic;
    [SerializeField] AudioClip heartbeat;
    [SerializeField] AudioClip rain;

    public static AudioManager Instance { get; private set; }

    AudioSource sfx, soft, exploration, chase, heart, rainSource;
    float chaseTarget, danger;

    public static void Click()
    {
        if (Instance != null) Instance.Play(Sfx.Button);
    }

    // The pitch varies a little so repeated sounds do not feel identical.
    public static void Soft(Sfx id)
    {
        if (Instance != null) Instance.PlaySoft(id);
    }

    public event System.Action<Sfx> Played;

    public event System.Action SettingsChanged;

    public bool ChaseMusicOn => chaseTarget > 0f;
    public float Danger => danger;
    public bool MusicMuted { get; private set; }
    public bool AllMuted { get; private set; }
    public int Volume { get; private set; } = AudioMath.MaxVolume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Instance = null;

    void Awake()
    {
        // Scene copies are destroyed together with the duplicated GameManager.
        if (Instance != null && Instance != this) { enabled = false; return; }
        if (effects == null || effects.Length != System.Enum.GetValues(typeof(Sfx)).Length
            || explorationMusic == null || chaseMusic == null || heartbeat == null || rain == null)
        {
            Debug.LogError($"{name}: AudioManager com clipes faltando.", this);
            enabled = false;
            return;
        }
        Instance = this;
        sfx = Source(null, false, 1f);
        soft = Source(null, false, 1f);
        exploration = Source(explorationMusic, true, MusicVolume);
        chase = Source(chaseMusic, true, 0f);
        heart = Source(heartbeat, true, 0f);
        rainSource = Source(rain, true, RainVolume);
        MusicMuted = PlayerPrefs.GetInt(MusicKey, 0) == 1;
        AllMuted = PlayerPrefs.GetInt(AllKey, 0) == 1;
        Volume = Mathf.Clamp(PlayerPrefs.GetInt(VolumeKey, AudioMath.MaxVolume), 0, AudioMath.MaxVolume);
        AudioListener.volume = AudioMath.Gain(Volume);
        ApplyMute();
        exploration.Play();
        rainSource.Play();
    }

    public void SetMusicMuted(bool muted)
    {
        MusicMuted = muted;
        Save(MusicKey, muted);
    }

    public void SetAllMuted(bool muted)
    {
        AllMuted = muted;
        Save(AllKey, muted);
    }

    public void SetVolume(int level)
    {
        Volume = Mathf.Clamp(level, 0, AudioMath.MaxVolume);
        AudioListener.volume = AudioMath.Gain(Volume);   // Global volume, so it never fights the music crossfade.
        PlayerPrefs.SetInt(VolumeKey, Volume);
        SetAllMuted(false);
    }

    void Save(string key, bool muted)
    {
        PlayerPrefs.SetInt(key, muted ? 1 : 0);
        PlayerPrefs.Save();
        ApplyMute();
        SettingsChanged?.Invoke();
    }

    // Uses mute instead of volume so the music crossfade stays correct underneath.
    void ApplyMute()
    {
        if (sfx == null) return;
        exploration.mute = chase.mute = AllMuted || MusicMuted;
        sfx.mute = soft.mute = heart.mute = rainSource.mute = AllMuted;
    }

    AudioSource Source(AudioClip clip, bool loop, float volume)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.clip = clip;
        s.loop = loop;
        s.volume = volume;
        s.playOnAwake = false;
        s.spatialBlend = 0f;
        return s;
    }

    void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
    void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        SetChase(false);
        SetDanger(0f);
    }

    public void Play(Sfx id)
    {
        if (sfx == null) return;
        sfx.PlayOneShot(effects[(int)id]);
        Played?.Invoke(id);
    }

    void PlaySoft(Sfx id)
    {
        if (soft == null) return;
        soft.pitch = Random.Range(0.92f, 1.08f);
        soft.PlayOneShot(effects[(int)id]);
        Played?.Invoke(id);
    }

    public void SetChase(bool on)
    {
        if (chase == null) return;
        chaseTarget = on ? 1f : 0f;
        if (on && !chase.isPlaying) chase.Play();
    }

    public void SetDanger(float value)
    {
        if (heart == null) return;
        danger = Mathf.Clamp01(value);
        if (danger > 0f && !heart.isPlaying) heart.Play();
    }

    void Update()
    {
        if (chase == null) return;
        float step = Time.unscaledDeltaTime / Fade;
        chase.volume = Mathf.MoveTowards(chase.volume, chaseTarget * MusicVolume, step * MusicVolume);
        exploration.volume = Mathf.MoveTowards(exploration.volume, (1f - chaseTarget) * MusicVolume, step * MusicVolume);
        if (chaseTarget == 0f && chase.volume == 0f && chase.isPlaying) chase.Stop();

        heart.volume = Time.timeScale == 0f ? 0f : danger;
        heart.pitch = 1f + 0.5f * danger;
        if (danger == 0f && heart.isPlaying) heart.Stop();
    }
}
