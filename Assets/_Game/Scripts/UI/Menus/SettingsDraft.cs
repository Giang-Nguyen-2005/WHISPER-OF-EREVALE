using System;
using UnityEngine;

/// <summary>Volume and display values while they are being changed: heard at once, saved a moment after the last change.</summary>
public sealed class SettingsDraft
{
    private const float SaveDelay = 0.4f, RetryDelay = 2f;
    public float Master, Music, Effects;
    public bool Fullscreen;
    private bool dirty;
    private float saveAt;
    public event Action<string> Failed;
    public event Action Changed;

    public void Load()
    {
        if (dirty) return;
        var saved = PlayerProfile.Current;
        Master = saved.masterVolume; Music = saved.musicVolume; Effects = saved.sfxVolume; Fullscreen = saved.fullscreen;
    }
    public void SetVolumes(float master, float music, float effects)
    {
        Master = master; Music = music; Effects = effects;
        PlayerProfile.ApplyAudio(master, music, effects); Touch();
    }
    public void SetFullscreen(bool value) { Fullscreen = value; PlayerProfile.ApplyDisplay(value); Touch(); }
    private void Touch() { dirty = true; saveAt = Time.unscaledTime + SaveDelay; Changed?.Invoke(); }
    public void Tick() { if (dirty && Time.unscaledTime >= saveAt) Flush(); }
    public void Flush()
    {
        if (!dirty) return;
        if (PlayerProfile.SaveSettings(Master, Music, Effects, Fullscreen, out string error)) dirty = false;
        else { saveAt = Time.unscaledTime + RetryDelay; Failed?.Invoke(error); }
    }
}
