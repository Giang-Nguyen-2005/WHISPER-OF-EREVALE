using UnityEngine;

// The boss phase clock owns the pose and slam frame. No duplicate damage events.
[RequireComponent(typeof(BossEnemy), typeof(SpriteRenderer))]
public class BossVisualDriver : MonoBehaviour
{
    public BossAnimationLibrary library;
    public SpriteRenderer core, enraged, slam;
    private BossEnemy boss;
    private string lastState;
    private int facing;
    private float loopClock, deathClock;
    public float DeathDuration => library != null && library.Get("Death") != null ? library.Get("Death").Duration : 0f;
    public float SlamDuration => library != null && library.Get("SlamImpact") != null ? library.Get("SlamImpact").Duration : 0.16f;
    public float SlamImpactTime => library != null && library.Get("SlamImpact") != null ? library.Get("SlamImpact").ImpactTime : 0f;
    private void Awake() { boss = GetComponent<BossEnemy>(); if (core == null) core = GetComponent<SpriteRenderer>(); }
    public void ResetVisual()
    {
        lastState = null; facing = 0; loopClock = deathClock = 0f;
        if (enraged != null) enraged.enabled = false;
        if (slam != null) slam.enabled = false;
    }
    private void LateUpdate()
    {
        if (boss == null || library == null || core == null) return;
        string state = boss.VisualState;
        var clip = library.Get(state);
        if (clip == null || clip.directions == null || clip.directions.Length != 4) return;
        if (state != lastState)
        {
            lastState = state; loopClock = 0f;
            facing = Direction(boss.VisualDirection, facing);
        }
        if (clip.loop && state != "Charge") facing = Direction(boss.VisualDirection, facing);
        if (boss.IsDead) deathClock += Time.unscaledDeltaTime;
        else if (GameManager.AllowsGameplay && !boss.IsControlLocked && !boss.IsPushed) loopClock += Time.deltaTime;
        float progress = boss.IsDead ? deathClock / Mathf.Max(0.01f, clip.Duration) : boss.VisualProgress;
        int frame = clip.loop ? Mathf.FloorToInt(loopClock * clip.fps) % clip.frameCount : Mathf.Clamp(Mathf.FloorToInt(progress * clip.frameCount + 0.0001f), 0, clip.frameCount - 1);
        var sprites = clip.directions[facing];
        var body = boss.UsePhase2Art && state != "Phase2Transform" && sprites.phase2 != null && sprites.phase2.Length == clip.frameCount ? sprites.phase2 : sprites.core;
        if (body != null && frame < body.Length) core.sprite = body[frame];
        if (enraged != null)
        {
            enraged.enabled = boss.IsEnraged && sprites.enraged != null && frame < sprites.enraged.Length;
            if (enraged.enabled) enraged.sprite = sprites.enraged[frame];
        }
        if (slam != null)
        {
            slam.enabled = state == "SlamImpact";
            if (slam.enabled)
            {
                var effect = library.Get("SlamVFX");
                if (effect != null)
                {
                    int index = Mathf.Clamp(Mathf.FloorToInt(progress * effect.frameCount + 0.0001f), 0, effect.frameCount - 1);
                    slam.sprite = effect.directions[facing].core[index];
                    slam.transform.position = boss.SlamPosition;
                    slam.transform.localScale = Vector3.one * (boss.SlamRadius / 2f);
                }
            }
        }
    }
    private static int Direction(Vector2 direction, int previous)
    {
        if (direction.sqrMagnitude < 0.001f) return previous;
        if (Mathf.Abs(direction.x) > Mathf.Abs(direction.y)) return direction.x > 0f ? 2 : 3;
        return direction.y > 0f ? 1 : 0;
    }
    private void OnEnable() => ResetVisual();
    private void OnDisable() => ResetVisual();
}
