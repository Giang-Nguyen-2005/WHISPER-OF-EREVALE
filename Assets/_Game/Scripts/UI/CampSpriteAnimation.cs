using System;
using UnityEngine;

[RequireComponent(typeof(SpriteRenderer))]
public class CampSpriteAnimation : MonoBehaviour
{
    public CampArtLibrary library;
    public string idleClip;
    public float phaseSeconds;
    private SpriteRenderer sprite;
    private CampArtLibrary.Clip clip;
    private float elapsed;
    private bool once;
    private Action finished;
    private void Awake() { sprite = GetComponent<SpriteRenderer>(); Play(idleClip); }
    public void Play(string id)
    {
        if (clip != null && clip.id == id && !once) return;
        clip = library != null ? library.Get(id) : null;
        elapsed = phaseSeconds; once = false; finished = null;
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();
        ShowFrame();
    }
    public float PlayOnce(string id, Action onFinished = null)
    {
        clip = library.Get(id); elapsed = 0f; once = true; finished = onFinished;
        if (sprite == null) sprite = GetComponent<SpriteRenderer>();
        ShowFrame(); return clip != null ? clip.Duration : 0f;
    }
    public void CancelOnce() { finished = null; clip = null; Play(idleClip); }
    private void Update()
    {
        if (clip == null || clip.frames.Length == 0) return;
        elapsed += Time.unscaledDeltaTime;
        if (once && elapsed >= clip.Duration)
        {
            var callback = finished; finished = null; clip = null;
            Play(idleClip); callback?.Invoke();
        }
        ShowFrame();
    }
    private void ShowFrame()
    {
        if (clip == null || clip.frames.Length == 0) { sprite.enabled = false; return; }
        sprite.enabled = true;
        int frame = Mathf.FloorToInt(elapsed * clip.fps);
        sprite.sprite = clip.frames[once || !clip.loop ? Mathf.Min(frame, clip.frames.Length - 1) : frame % clip.frames.Length];
    }
    private void OnDisable() { finished = null; }
}
