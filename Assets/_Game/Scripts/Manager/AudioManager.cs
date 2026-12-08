using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }
    [Header("Audio Sources")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource musicSource;

    [Header("Audio Clips")]
    public AudioClip backgroundMusic;
    public AudioClip shootSFX;
    public AudioClip hitSFX;
    public AudioClip enemyDeathSFX;
    public AudioClip levelUpSFX;
    public AudioClip gemCollectSFX;
    public AudioClip reloadSFX;
    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }
    void Start()
    {
        var profile = PlayerProfile.Current;
        PlayerProfile.ApplyAudio(profile.masterVolume, profile.musicVolume, profile.sfxVolume);
        if (backgroundMusic != null)
        {
            PlayMusic(backgroundMusic);
        }
    }
    // Start is called once before the first execution of Update after the MonoBehaviour is created

    public void PlaySFX(AudioClip clip)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip);
    }
    public void PlayMusic(AudioClip clip)
    {
        if (clip == null || musicSource == null) return;
        musicSource.clip = clip;
        musicSource.loop = true;
        musicSource.Play();
    }
    public void SetVolumes(float music, float sfx)
    {
        if (musicSource != null) musicSource.volume = Mathf.Clamp01(music);
        if (sfxSource != null) sfxSource.volume = Mathf.Clamp01(sfx);
    }
}
