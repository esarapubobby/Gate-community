using UnityEngine;

/// <summary>
/// Scene-wide audio hub: looping ambient beds (music + nature) and
/// one-shot UI sounds (welcome chime, discovery bell).
/// One instance lives on an "Audio" object in the scene.
/// </summary>
public class AudioDirector : MonoBehaviour
{
    public static AudioDirector Instance;

    [Header("Ambient loops")]
    public AudioClip music;
    public AudioClip nature;

    public AudioClip ButtonClick;
    [Range(0f, 1f)] public float musicVolume = 0.30f;
    [Range(0f, 1f)] public float natureVolume = 0.35f;

    [Header("One-shots")]
    public AudioClip welcome;
    public AudioClip bell;
    [Range(0f, 1f)] public float welcomeVolume = 0.85f;
    [Range(0f, 1f)] public float bellVolume = 0.55f;

    public AudioClip gateOpen;
    [Range(0f, 1f)] public float gateVolume = 0.8f;

    AudioSource musicSource;
    AudioSource natureSource;
    AudioSource oneShot;

    void Awake()
    {
        Instance = this;
        musicSource = AddSource("Music", musicVolume);
        natureSource = AddSource("Nature", natureVolume);
        oneShot = AddSource("OneShot", 1f);
    }

    AudioSource AddSource(string n, float v)
    {
        var go = new GameObject(n);
        go.transform.SetParent(transform, false);
        var s = go.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = false;
        s.spatialBlend = 0f;
        s.volume = v;
        s.ignoreListenerPause = true;
        return s;
    }

    void Start()
    {
        if (music != null)
        {
            musicSource.clip = music;
            musicSource.loop = true;
            musicSource.Play();
        }
        if (nature != null)
        {
            natureSource.clip = nature;
            natureSource.loop = true;
            natureSource.volume = natureVolume * 0.75f;
            natureSource.Play();
        }
    }
    public static void PlayGateOpen()
    {
        if (Instance != null)
            Instance.PlayOneShot(
                Instance.gateOpen,
                Instance.gateVolume
            );
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void PlayOneShot(AudioClip c, float v)
    {
        if (c == null || oneShot == null) return;
        oneShot.PlayOneShot(c, Mathf.Clamp01(v));
    }

    /// <summary>Soft chime when the welcome message appears.</summary>
    public static void PlayWelcome()
    {
        if (Instance != null) Instance.PlayOneShot(Instance.welcome, Instance.welcomeVolume);
    }

    /// <summary>Bell when a place is discovered.</summary>
    public static void PlayBell()
    {
        if (Instance != null) Instance.PlayOneShot(Instance.bell, Instance.bellVolume);
    }

    public void playButtonClick()
    {
        oneShot.PlayOneShot(ButtonClick);
    }
}
