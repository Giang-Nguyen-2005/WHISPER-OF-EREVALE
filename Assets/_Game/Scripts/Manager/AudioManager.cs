using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plays every sound and the music. Game code only names the moment: AudioManager.Play(GameSound.Dash).
/// The clips and their levels are in Resources/Audio/SoundLibrary.
/// </summary>
public class AudioManager : MonoBehaviour
{
    private const int VoiceCount = 24;
    private const float MusicFadeSeconds = 1.2f, MenuDuck = 0.45f;
    private class Voice { public AudioSource source; public GameSound id; public bool paused; }
    public static AudioManager Instance { get; private set; }

    private readonly Voice[] voices = new Voice[VoiceCount];
    private readonly Dictionary<GameSound, float> lastPlayed = new Dictionary<GameSound, float>();
    private SoundLibrary library;
    private float musicVolume = 0.6f, sfxVolume = 0.8f;
    private AudioSource music, fadingMusic; // Two, so one track can fade into the other.
    private float lastPickup = -10f;
    private int pickupStreak;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => Instance = null;
    // The camp has no manager in its scene, so the first scene of the game makes one.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void EnsureInstance() { if (Instance == null) new GameObject("AudioManager").AddComponent<AudioManager>(); }

    private void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        library = Resources.Load<SoundLibrary>("Audio/SoundLibrary");
        for (int i = 0; i < VoiceCount; i++) voices[i] = new Voice { source = CreateSource("Voice " + i) };
        music = CreateMusic(); fadingMusic = CreateMusic();
        var profile = PlayerProfile.Current;
        PlayerProfile.ApplyAudio(profile.masterVolume, profile.musicVolume, profile.sfxVolume);
    }
    private AudioSource CreateSource(string label)
    {
        var child = new GameObject(label); child.transform.SetParent(transform, false);
        var source = child.AddComponent<AudioSource>(); source.playOnAwake = false; source.spatialBlend = 0f;
        return source;
    }
    private AudioSource CreateMusic()
    {
        var source = CreateSource("Music"); source.loop = true; source.volume = 0f; source.priority = 0;
        source.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 22000f;
        return source;
    }
    public void SetVolumes(float music, float sfx) { musicVolume = Mathf.Clamp01(music); sfxVolume = Mathf.Clamp01(sfx); }

    // ---- Sounds ----
    public static void Play(GameSound id, float pitch = 1f) { if (Instance != null) Instance.PlayNow(id, pitch); }
    private void PlayNow(GameSound id, float pitch)
    {
        var sound = library != null ? library.Find(id) : null;
        if (sound == null || sound.clips == null || sound.clips.Length == 0) return;
        var clip = sound.clips[Random(sound.clips.Length)];
        if (clip == null) return;
        if (lastPlayed.TryGetValue(id, out float last) && Time.unscaledTime - last < sound.cooldown) return;
        Voice free = null; int same = 0;
        foreach (var voice in voices)
        {
            if (!voice.source.isPlaying && !voice.paused) free ??= voice;
            else if (voice.id == id) same++;
        }
        if (free == null || same >= sound.maxVoices) return;
        lastPlayed[id] = Time.unscaledTime;
        free.id = id; free.source.clip = clip;
        free.source.volume = sound.volume * sfxVolume * (0.92f + 0.08f * Random01());
        free.source.pitch = pitch * (1f + sound.pitchSpread * (Random01() * 2f - 1f));
        free.source.Play();
#if EREVALE_VIDEO
        Played?.Invoke(id);
#endif
    }
#if EREVALE_VIDEO
    public static event System.Action<GameSound> Played; // Lets the capture log what was heard and when.
#endif
    /// <summary>Cuts a sound short, for example a reload that was interrupted.</summary>
    public static void Stop(GameSound id)
    {
        if (Instance == null) return;
        foreach (var voice in Instance.voices) if (voice.id == id && voice.source != null) { voice.source.Stop(); voice.paused = false; }
    }
    // The reload stands still behind cards and pause, so its sounds wait with it.
    private void PauseReload(bool stopped)
    {
        foreach (var voice in voices)
        {
            if (voice.id != GameSound.ReloadStart && voice.id != GameSound.ReloadEnd) continue;
            if (stopped && voice.source.isPlaying) { voice.source.Pause(); voice.paused = true; }
            else if (!stopped && voice.paused) { voice.source.UnPause(); voice.paused = false; }
        }
    }
    /// <summary>Seconds from the start of a sound to its key moment. 0 without a clip.</summary>
    public static float Lead(GameSound id)
    {
        var sound = Instance != null && Instance.library != null ? Instance.library.Find(id) : null;
        return sound != null && sound.clips != null && sound.clips.Length > 0 ? sound.lead : 0f;
    }
    /// <summary>Gems picked up in quick succession climb in pitch.</summary>
    public static void PlayPickup()
    {
        if (Instance == null) return;
        float now = Time.unscaledTime;
        if (now - Instance.lastPickup < 0.05f) return;
        Instance.pickupStreak = now - Instance.lastPickup <= 0.72f ? Mathf.Min(Instance.pickupStreak + 1, 12) : 0;
        Instance.lastPickup = now;
        Play(GameSound.Pickup, 0.9f + Instance.pickupStreak * 0.035f);
    }
    // Its own dice: sounds must not use up the random numbers of the game.
    private readonly System.Random dice = new System.Random();
    private int Random(int count) => dice.Next(count);
    private float Random01() => (float)dice.NextDouble();

    // ---- Music ----
    private void Update()
    {
        PauseReload(Time.timeScale == 0f);
        var game = GameManager.Instance;
        bool inRun = game != null && game.State != RunState.Ready;
        bool fighting = inRun && (game.State == RunState.Playing || game.State == RunState.Ending) && !HowToPlayGuideUI.IsOpen;
        var track = library != null ? library.Find(!inRun ? MusicTrack.Menu : game.ActiveBoss != null ? MusicTrack.Boss : MusicTrack.Battle) : null;
        var clip = track != null ? track.clip : null;
        if (music.clip != clip)
        {
            (music, fadingMusic) = (fadingMusic, music);
            music.clip = clip; music.volume = 0f;
            if (clip != null) music.Play();
        }
        float step = Time.unscaledDeltaTime / MusicFadeSeconds;
        if (track != null)
        {
            // Cards, pause and results step back so that their own sounds are clear.
            music.volume = Mathf.MoveTowards(music.volume, track.volume * musicVolume * (inRun && !fighting ? MenuDuck : 1f), step);
            var filter = music.GetComponent<AudioLowPassFilter>();
            filter.cutoffFrequency = Mathf.MoveTowards(filter.cutoffFrequency, track.cutoff, step * 20000f);
        }
        fadingMusic.volume = Mathf.MoveTowards(fadingMusic.volume, 0f, step);
        if (fadingMusic.volume <= 0f && fadingMusic.isPlaying) { fadingMusic.Stop(); fadingMusic.clip = null; }
    }
}
