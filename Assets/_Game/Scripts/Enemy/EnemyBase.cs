using System;
using System.Collections;
using UnityEngine;

public abstract class EnemyBase : MonoBehaviour, IDamageable, IPoolable
{
    public EnemyData data;
    [SerializeField, Min(0)] private int experienceReward = 10;
    [SerializeField, Range(0f, 1f)] private float pushbackScale = 1f;
    public static event Action Killed;
    /// <summary>Raised with the HP actually removed, for run statistics.</summary>
    public static event Action<int> Damaged;
    protected int currentHealth;
    protected bool isDead;
    protected bool isAttacking;
    [SerializeField] protected Transform playerTransform;
    protected Rigidbody2D rb;
    protected Animator anim;
    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private Coroutine hitFlash;
    private static DamageSource hitSource;
    private static readonly WaitForSeconds flashTime = new WaitForSeconds(0.07f);
    private static Material flashMaterial;
    private Material normalMaterial;
    protected virtual bool FlashesWhite => true;
    protected virtual GameSound DeathSound => GameSound.EnemyDeath;
    private Vector2 pushVelocity;
    private float pushUntil;
    private EnemyElementalState elementalState;
    private Collider2D bodyCollider;
    internal void RegisterElementalState(EnemyElementalState state) => elementalState = state;
    internal EnemyElementalState Elements => elementalState;
    protected float ElementalSpeed => elementalState != null ? elementalState.MovementMultiplier : 1f;
    public int SpawnVersion { get; private set; }
    public Color OriginalColor => originalColor;
    public bool IsHitFlashing => hitFlash != null;
    public bool IsControlLocked => elementalState != null && elementalState.BlocksActions;
    public bool IsDead => isDead;
    public int CurrentHealth => currentHealth;
    /// <summary>Max HP for this spawn after stage scaling. Use this instead of data.maxHealth.</summary>
    public int MaxHealth { get; private set; }
    /// <summary>Bosses are tuned per stage in their own data, so they opt out of stage scaling.</summary>
    protected virtual bool ScalesWithStage => true;
    protected int ContactDamage => ScalesWithStage ? StageDifficulty.ScaleDamage(data.contactDamage) : data.contactDamage;
    public bool IsPushed => Time.time < pushUntil;
    public virtual float MaxFreezeDuration => float.PositiveInfinity;
    public virtual float MaxSlowFraction => 0.8f;
    public virtual float PullMultiplier => 1f;
    public virtual float KnockbackMultiplier => pushbackScale;
    protected virtual bool AllowsContactDamage => true;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bodyCollider = GetComponent<Collider2D>();
        elementalState = GetComponent<EnemyElementalState>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        anim = GetComponentInChildren<Animator>();
        if (spriteRenderer != null) { originalColor = spriteRenderer.color; normalMaterial = spriteRenderer.sharedMaterial; }
    }
    public void OnSpawn() => ResetEnemy();
    public void SetTarget(Transform target) => playerTransform = target;
    public virtual void ResetEnemy()
    {
        SpawnVersion++;
        if (StageRun.Current != null && StageRun.Current.Stage.biome != null && StageRun.Current.Stage.biome.unifiedTerrain) BiomeDepthActor.Attach(gameObject);
        if (elementalState != null) elementalState.Clear();
        GetComponent<ResonanceMark>()?.Clear();
        CancelInvoke();
        StopAllCoroutines();
        EndFlash();
        isDead = isAttacking = false;
        MaxHealth = ScalesWithStage && data.healthScalesWithStage ? StageDifficulty.ScaleHealth(data.maxHealth) : data.maxHealth;
        currentHealth = MaxHealth;
        pushUntil = 0f;
        pushVelocity = Vector2.zero;
        playerTransform = null;
        bodyCollider.enabled = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (spriteRenderer != null) spriteRenderer.color = originalColor;
        if (anim != null) { anim.Rebind(); anim.Update(0f); }
    }
    protected virtual void OnDisable()
    {
        CancelInvoke();
        StopAllCoroutines();
        EndFlash();
    }
    protected virtual void FixedUpdate()
    {
        if (!GameManager.AllowsGameplay || isDead)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }
        if (ApplyPushMovement()) return;
        if (ApplyElementalMovement()) return;
        if (playerTransform == null || isAttacking) { rb.linearVelocity = Vector2.zero; return; }
        MoveTowardsPlayer();
    }
    protected virtual void Update()
    {
        if (!GameManager.AllowsGameplay || isDead || IsPushed || IsControlLocked || playerTransform == null) return;
        if (Vector2.Distance(transform.position, playerTransform.position) <= data.attackRange && !isAttacking) AttackLogic();
    }
    protected void MoveTowardsPlayer()
    {
        Vector2 direction = (playerTransform.position - transform.position).normalized;
        rb.linearVelocity = direction * data.baseSpeed * ElementalSpeed;
        anim.SetFloat("InputX", direction.x);
        anim.SetFloat("InputY", direction.y);
    }
    protected abstract void AttackLogic();
    /// <summary>Same as TakeDamage; the source only decides how the hit looks.</summary>
    public void TakeHit(int damage, DamageSource source)
    {
        DamageSource previous = hitSource;
        hitSource = source;
        try { TakeDamage(damage); } finally { hitSource = previous; }
    }
    public virtual void TakeDamage(int damage)
    {
        if (!GameManager.AllowsGameplay || isDead || damage <= 0) return;
        int before = currentHealth;
        currentHealth = Mathf.Max(0, currentHealth - damage);
        Damaged?.Invoke(before - currentHealth);
        CombatJuiceSystem.ShowHit(this, damage, hitSource);
        if (hitFlash != null) StopCoroutine(hitFlash);
        if (spriteRenderer != null) hitFlash = StartCoroutine(HitFlash());
        if (currentHealth == 0) Die();
        else anim.SetTrigger("Hurt");
    }
    protected virtual void Die()
    {
        GetComponent<ResonanceMark>()?.Clear();
        isDead = true;
        PixelFx.Play("DeathPuff", transform.position);
        if (elementalState != null) elementalState.OnEnemyDied();
        isAttacking = false;
        Killed?.Invoke();
        rb.linearVelocity = Vector2.zero;
        anim.SetTrigger("Death");
        bodyCollider.enabled = false;
        Invoke(nameof(Deactivate), 0.25f);
        var gem = ObjectPooler.Instance?.GetFromPool("ExpGem", transform.position, Quaternion.identity);
        if (gem != null) gem.GetComponent<ExpGem>()?.SetReward(experienceReward);
        AudioManager.Play(DeathSound);
    }
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!GameManager.AllowsGameplay || isDead || IsPushed || IsControlLocked || !AllowsContactDamage) return;
        if (collision.gameObject.CompareTag("Player") && collision.gameObject.TryGetComponent(out IDamageable health))
            health.TakeDamage(ContactDamage);
    }
    public virtual void PerformAttackLogic()
    {
        if (!GameManager.AllowsGameplay || isDead || IsPushed || IsControlLocked || playerTransform == null) return;
        if (Vector2.Distance(transform.position, playerTransform.position) > data.attackRange) return;
        if (playerTransform.TryGetComponent(out IDamageable health))
        {
            ManualCameraControl.Instance?.RequestShake(data.shakeData);
            health.TakeDamage(ContactDamage);
        }
    }
    private IEnumerator HitFlash()
    {
        if (FlashesWhite)
        {
            if (flashMaterial == null) flashMaterial = new Material(Resources.Load<Shader>("Shaders/SpriteSilhouette"));
            spriteRenderer.sharedMaterial = flashMaterial; spriteRenderer.color = Color.white;
        }
        else spriteRenderer.color = new Color(1.5f, 1.5f, 1.5f, 1f);
        yield return flashTime;
        EndFlash();
    }
    private void EndFlash()
    {
        hitFlash = null;
        if (spriteRenderer == null) return;
        spriteRenderer.color = originalColor;
        if (normalMaterial != null) spriteRenderer.sharedMaterial = normalMaterial;
    }
    private void Deactivate() => gameObject.SetActive(false);

    public void ApplyPushback(Vector2 direction, float distance, float seconds)
    {
        if (isDead || !GameManager.AllowsGameplay || seconds <= 0f) return;
        distance *= KnockbackMultiplier;
        if (distance <= 0f) return;
        pushVelocity = direction.normalized * (distance / seconds);
        pushUntil = Time.time + seconds;
        if (rb != null) rb.linearVelocity = pushVelocity;
    }

    protected bool ApplyPushMovement()
    {
        if (!IsPushed) return false;
        rb.linearVelocity = pushVelocity;
        return true;
    }
    protected bool ApplyElementalMovement()
    {
        if (elementalState == null || !elementalState.TryGetControlledVelocity(out Vector2 velocity)) return false;
        rb.linearVelocity = velocity;
        return true;
    }
}
