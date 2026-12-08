using System;
using UnityEngine;

// Animation Events in the imported clips call Impact and Complete on this root.
[RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
public class VongAmEffect : MonoBehaviour, IPoolable
{
    [SerializeField] private float duration = 0.333333f;
    [SerializeField] private float framesPerSecond = 24f;
    [SerializeField] private bool loop;
    private Animator animator;
    private Action onImpact;
    private Action onComplete;
    private Transform followTarget;
    private Vector3 followOffset;
    private bool following;
    private bool impacted;
    private bool pendingImpact, pendingCompletion;
    private float elapsed;

    public float Duration => duration;
    public bool IsLooping => loop;

    private void Awake() => animator = GetComponent<Animator>();

    public void Configure(float seconds, float fps, bool looping)
    {
        duration = seconds;
        framesPerSecond = fps;
        loop = looping;
    }

    public void OnSpawn()
    {
        onImpact = null;
        onComplete = null;
        followTarget = null;
        following = impacted = false;
        pendingImpact = pendingCompletion = false;
        elapsed = 0f;
    }

    public void Play(Action impact = null, Transform target = null, Vector3 offset = default)
    {
        onComplete = null;
        onImpact = impact;
        followTarget = target;
        followOffset = offset;
        following = target != null;
        impacted = false;
        pendingImpact = pendingCompletion = false;
        elapsed = 0f;
        transform.localScale = Vector3.one;
        if (following) transform.position = target.position + offset;
        animator.Rebind();
        animator.Play(0, 0, 0f);
        animator.Update(0f);
    }

    public void PlayThen(Action impact, Action completed, Transform target, Vector3 offset)
    {
        Play(impact, target, offset);
        onComplete = completed;
    }

    // Idempotence also protects against duplicate events after reimporting a clip.
    public void Impact()
    {
        if (impacted || !gameObject.activeInHierarchy) return;
        if (!GameManager.AllowsGameplay)
        {
            RunState state = GameManager.Instance.State;
            pendingImpact = onImpact != null && (state == RunState.Paused || state == RunState.Upgrading);
            if (!pendingImpact) { impacted = true; onImpact = null; }
            return;
        }
        pendingImpact = false;
        impacted = true;
        Action callback = onImpact;
        onImpact = null;
        if (GameManager.AllowsGameplay) callback?.Invoke();
    }

    public void Complete()
    {
        if (pendingImpact) { pendingCompletion = true; return; }
        if (!loop)
        {
            Action completed = onComplete;
            Release();
            completed?.Invoke();
        }
    }

    public void Release()
    {
        onImpact = null;
        onComplete = null;
        following = false;
        pendingImpact = pendingCompletion = false;
        followTarget = null;
        gameObject.SetActive(false);
    }

    private void Update()
    {
        if (GameManager.Instance != null && (GameManager.Instance.State == RunState.Ending || GameManager.Instance.State == RunState.Ended))
        {
            Release();
            return;
        }
        if (!GameManager.AllowsGameplay) return;
        if (pendingImpact) Impact();
        if (pendingCompletion) { pendingCompletion = false; Complete(); }
        elapsed += Time.deltaTime;
        // Safety release if a clip/controller is manually changed and loses its end event.
        if (!loop && elapsed > duration + 1f / Mathf.Max(1f, framesPerSecond)) Complete();
    }

    private void LateUpdate()
    {
        if (!following) return;
        if (followTarget == null) { Release(); return; }
        transform.position = followTarget.position + followOffset;
    }

    private void OnDisable()
    {
        onImpact = null;
        onComplete = null;
        followTarget = null;
        following = false;
        pendingImpact = pendingCompletion = false;
    }
}
