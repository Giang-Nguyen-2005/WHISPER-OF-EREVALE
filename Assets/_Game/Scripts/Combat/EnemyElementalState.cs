using UnityEngine;

[RequireComponent(typeof(EnemyBase))]
public class EnemyElementalState : MonoBehaviour
{
    private EnemyBase enemy;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private ElementalSkills frostOwner, burnOwner;
    private VongAmEffect frozenVisual;
    private float frozenUntil, slowUntil, slowFraction, burnUntil, nextBurnTick, pullUntil;
    private Vector2 pullCenter;
    private float pullSpeed;
    private float normalAnimatorSpeed;
    private bool tickingBurn;
    public bool IsFrozen => Time.time < frozenUntil;
    public bool IsBurning => burnOwner != null && (Time.time < burnUntil || tickingBurn);
    public bool BlocksActions => IsFrozen || Time.time < pullUntil;
    public float MovementMultiplier => Time.time < slowUntil ? 1f - slowFraction : 1f;

    private void Awake()
    {
        enemy = GetComponent<EnemyBase>();
        if (enemy != null) enemy.RegisterElementalState(this);
        animator = GetComponentInChildren<Animator>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        normalAnimatorSpeed = animator != null ? animator.speed : 1f;
    }
    public void ApplyFrost(ElementalSkills owner, bool freeze, float slow, float slowSeconds, float freezeSeconds)
    {
        if (!GameManager.AllowsGameplay || enemy.IsDead) return;
        frostOwner = owner;
        if (freeze)
        {
            frozenUntil = Mathf.Max(frozenUntil, Time.time + Mathf.Min(freezeSeconds, enemy.MaxFreezeDuration));
            if (animator != null) animator.speed = 0f;
            if (frozenVisual == null || !frozenVisual.gameObject.activeSelf)
            {
                Collider2D collider = GetComponent<Collider2D>();
                Vector3 offset = new Vector3(0f, collider != null ? collider.bounds.min.y - transform.position.y + 0.02f : -0.35f, 0f);
                frozenVisual = owner.PlayEffect("FrozenStatus", transform.position + offset, null, transform, offset);
            }
        }
        else
        {
            if (Time.time >= slowUntil) slowFraction = 0f;
            slowFraction = Mathf.Max(slowFraction, Mathf.Clamp(slow, 0f, enemy.MaxSlowFraction));
            slowUntil = Mathf.Max(slowUntil, Time.time + slowSeconds);
        }
    }
    public void ApplyBurn(ElementalSkills owner)
    {
        if (!GameManager.AllowsGameplay || enemy.IsDead) return;
        var ammo = owner != null ? owner.GetComponent<AmmoLoadout>() : null;
        if (IsFrozen && ammo != null && owner.SnowLevel > 0 && owner.FlameLevel >= 3)
        {
            if (ammo.CreateSteam(transform.position)) ClearFreeze();
        }
        if (!IsBurning) nextBurnTick = Time.time + 0.5f;
        burnOwner = owner;
        burnUntil = Time.time + 2f;
    }
    public void ApplyPull(Vector2 center, float speed, float seconds)
    {
        if (!GameManager.AllowsGameplay || enemy.IsDead) return;
        if (enemy.PullMultiplier <= 0f) return;
        pullCenter = center;
        pullSpeed = speed * enemy.PullMultiplier;
        pullUntil = Time.time + seconds;
    }
    public bool TryGetControlledVelocity(out Vector2 velocity)
    {
        velocity = Vector2.zero;
        if (IsFrozen) return true;
        if (Time.time >= pullUntil) return false;
        Vector2 delta = pullCenter - (Vector2)transform.position;
        if (delta.magnitude > 0.08f) velocity = delta.normalized * Mathf.Min(pullSpeed, delta.magnitude / Time.fixedDeltaTime);
        return true;
    }
    public bool ShatterWithSpear()
    {
        if (!IsFrozen || frostOwner == null || frostOwner.SnowLevel < 5 || !GameManager.AllowsGameplay) return false;
        ElementalSkills owner = frostOwner;
        ClearFreeze();
        owner.Shatter(transform.position);
        return true;
    }
    public void OnEnemyDied()
    {
        if (IsBurning && burnOwner.FlameLevel >= 5) burnOwner.ExplodeFlame(transform.position);
        Clear();
    }
    private void Update()
    {
        if (GameManager.Instance != null && (GameManager.Instance.State == RunState.Ending || GameManager.Instance.State == RunState.Ended)) { Clear(); return; }
        if (!GameManager.AllowsGameplay) return;
        if (!IsFrozen && frozenVisual != null) ClearFreeze();
        if (!IsFrozen && animator != null) animator.speed = normalAnimatorSpeed;
        while (burnOwner != null && !enemy.IsDead && Time.time >= nextBurnTick && nextBurnTick <= burnUntil + 0.0001f)
        {
            nextBurnTick += 0.5f;
            tickingBurn = true;
            enemy.TakeHit(burnOwner.BurnTick, DamageSource.Tick);
            tickingBurn = false;
        }
        if (Time.time >= burnUntil && nextBurnTick > burnUntil) burnOwner = null;
    }
    private void LateUpdate()
    {
        if (spriteRenderer == null || enemy.IsDead || enemy.IsHitFlashing) return;
        Color tint = IsFrozen ? new Color(0.55f, 0.8f, 1f) : IsBurning ? new Color(1f, 0.65f, 0.4f) :
            MovementMultiplier < 1f ? new Color(0.75f, 0.9f, 1f) : Color.white;
        spriteRenderer.color = enemy.OriginalColor * tint;
    }
    private void ClearFreeze()
    {
        frozenUntil = 0f;
        frostOwner = null;
        if (frozenVisual != null) frozenVisual.Release();
        frozenVisual = null;
        if (animator != null) animator.speed = normalAnimatorSpeed;
    }
    public void Clear()
    {
        ClearFreeze();
        slowUntil = slowFraction = burnUntil = nextBurnTick = pullUntil = 0f;
        burnOwner = null;
        tickingBurn = false;
        if (spriteRenderer != null) spriteRenderer.color = enemy.OriginalColor;
    }
    private void OnDisable() => Clear();
}
