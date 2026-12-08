using System;
using System.Collections;
using UnityEngine;

public abstract class EnemyBase : MonoBehaviour, IDamageable, IPoolable
{
    public EnemyData data;
    [SerializeField, Min(0)] private int experienceReward = 10;
    [SerializeField, Range(0f, 1f)] private float pushbackScale = 1f;
    public static event Action Killed;
    protected int currentHealth;
    protected bool isDead;
    protected bool isAttacking;
    [SerializeField] protected Transform playerTransform;
    protected Rigidbody2D rb;
    protected Animator anim;
    private SpriteRenderer spriteRenderer;
    private Color originalColor;
    private Coroutine hitFlash;
    private Vector2 pushVelocity;
    private float pushUntil;
    private EnemyElementalState elementalState;
    public int SpawnVersion { get; private set; }
    public Color OriginalColor => originalColor;
    public bool IsHitFlashing => hitFlash != null;
    public bool IsControlLocked => (elementalState != null ? elementalState : elementalState = GetComponent<EnemyElementalState>()) != null && elementalState.BlocksActions;
    public bool IsDead => isDead;
    public int CurrentHealth => currentHealth;
    public bool IsPushed => Time.time < pushUntil;
    public virtual float MaxFreezeDuration => float.PositiveInfinity;
    public virtual float MaxSlowFraction => 0.8f;
    public virtual float PullMultiplier => 1f;
    public virtual float KnockbackMultiplier => pushbackScale;
    protected virtual bool AllowsContactDamage => true;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        anim = GetComponentInChildren<Animator>();
        if (spriteRenderer != null) originalColor = spriteRenderer.color;
    }
    public void OnSpawn() => ResetEnemy();
    public void SetTarget(Transform target) => playerTransform = target;
    public virtual void ResetEnemy()
    {
        SpawnVersion++;
        if (StageRun.Current != null && StageRun.Current.Stage.biome != null && StageRun.Current.Stage.biome.unifiedTerrain) BiomeDepthActor.Attach(gameObject);
        GetComponent<EnemyElementalState>()?.Clear();
        GetComponent<ResonanceMark>()?.Clear();
        CancelInvoke();
        StopAllCoroutines();
        hitFlash = null;
        isDead = isAttacking = false;
        currentHealth = data.maxHealth;
        pushUntil = 0f;
        pushVelocity = Vector2.zero;
        playerTransform = null;
        GetComponent<Collider2D>().enabled = true;
        if (rb != null) rb.linearVelocity = Vector2.zero;
        if (spriteRenderer != null) spriteRenderer.color = originalColor;
        if (anim != null) { anim.Rebind(); anim.Update(0f); }
    }
    protected virtual void OnDisable()
    {
        CancelInvoke();
        StopAllCoroutines();
        hitFlash = null;
        if (spriteRenderer != null) spriteRenderer.color = originalColor;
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
        rb.linearVelocity = direction * data.baseSpeed * (elementalState != null ? elementalState.MovementMultiplier : 1f);
        anim.SetFloat("InputX", direction.x);
        anim.SetFloat("InputY", direction.y);
    }
    protected abstract void AttackLogic();
    public virtual void TakeDamage(int damage)
    {
        if (!GameManager.AllowsGameplay || isDead || damage <= 0) return;
        currentHealth = Mathf.Max(0, currentHealth - damage);
        if (hitFlash != null) StopCoroutine(hitFlash);
        if (spriteRenderer != null) hitFlash = StartCoroutine(HitFlash());
        if (currentHealth == 0) Die();
        else anim.SetTrigger("Hurt");
    }
    protected virtual void Die()
    {
        GetComponent<ResonanceMark>()?.Clear();
        isDead = true;
        GetComponent<EnemyElementalState>()?.OnEnemyDied();
        isAttacking = false;
        Killed?.Invoke();
        rb.linearVelocity = Vector2.zero;
        anim.SetTrigger("Death");
        GetComponent<Collider2D>().enabled = false;
        Invoke(nameof(Deactivate), 0.25f);
        var gem = ObjectPooler.Instance?.GetFromPool("ExpGem", transform.position, Quaternion.identity);
        if (gem != null) gem.GetComponent<ExpGem>()?.SetReward(experienceReward);
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.enemyDeathSFX);
    }
    private void OnCollisionStay2D(Collision2D collision)
    {
        if (!GameManager.AllowsGameplay || isDead || IsPushed || IsControlLocked || !AllowsContactDamage) return;
        if (collision.gameObject.CompareTag("Player") && collision.gameObject.TryGetComponent(out IDamageable health))
            health.TakeDamage(data.contactDamage);
    }
    public virtual void PerformAttackLogic()
    {
        if (!GameManager.AllowsGameplay || isDead || IsPushed || IsControlLocked || playerTransform == null) return;
        if (Vector2.Distance(transform.position, playerTransform.position) > data.attackRange) return;
        if (playerTransform.TryGetComponent(out IDamageable health))
        {
            ManualCameraControl.Instance?.RequestShake(data.shakeData);
            health.TakeDamage(data.contactDamage);
        }
    }
    private IEnumerator HitFlash()
    {
        spriteRenderer.color = new Color(2f, 2f, 2f, 1f);
        yield return new WaitForSeconds(0.1f);
        spriteRenderer.color = originalColor;
        hitFlash = null;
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
        if (elementalState == null) elementalState = GetComponent<EnemyElementalState>();
        if (elementalState == null || !elementalState.TryGetControlledVelocity(out Vector2 velocity)) return false;
        rb.linearVelocity = velocity;
        return true;
    }
}
