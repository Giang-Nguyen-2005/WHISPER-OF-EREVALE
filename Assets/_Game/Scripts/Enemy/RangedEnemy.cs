using System.Collections;
using UnityEngine;

public class RangedEnemy : EnemyBase
{
    private RangedEnemyData rangedData;
    [SerializeField, Min(0f)] private float warningSeconds = 0.42f;
    private CombatTelegraph warning;
    private bool shotPending;
    private bool hasLockedAim;
    private Vector2 lockedDirection = Vector2.right;
    private float EffectiveWarningSeconds => warningSeconds > 0f ? warningSeconds : 0.42f;
    protected override void Awake()
    {
        base.Awake();
        rangedData = (RangedEnemyData)data;
        warning = new CombatTelegraph(transform);
    }
    public override void ResetEnemy() { base.ResetEnemy(); shotPending = false; hasLockedAim = false; warning?.Hide(); }

    protected override void FixedUpdate()
    {
        if (!GameManager.AllowsGameplay || isDead || playerTransform == null)
        {
            if (rb != null) rb.linearVelocity = Vector2.zero;
            return;
        }

        Vector2 direction = (playerTransform.position - transform.position).normalized;
        if (ApplyPushMovement()) return;
        if (ApplyElementalMovement()) return;
        anim.SetFloat("InputX", direction.x);
        anim.SetFloat("InputY", direction.y);

        if (isAttacking)
        {
            rb.linearVelocity = Vector2.zero;
            return;
        }

        float distanceToPlayer = Vector2.Distance(transform.position, playerTransform.position);

        if (distanceToPlayer > rangedData.stopDistance)
        {
            MoveTowardsPlayer();
        }
        else
        {
            rb.linearVelocity = Vector2.zero;
        }
    }
    protected override void AttackLogic()
    {
        if (!isAttacking)
        {
            StartCoroutine(ShootRoutine());
        }
    }
    IEnumerator ShootRoutine()
    {
        isAttacking = true;
        rb.linearVelocity = Vector2.zero;
        hasLockedAim = false;
        PixelFx.Play("WindupGlint", (Vector2)transform.position + Vector2.up * 0.3f);

        float warnTime = EffectiveWarningSeconds;
        float elapsed = 0f;
        Vector2 aimDir = playerTransform != null ? ((Vector2)(playerTransform.position - transform.position)).normalized : Vector2.right;
        if (aimDir.sqrMagnitude < 0.0001f) aimDir = Vector2.right;

        while (elapsed < warnTime)
        {
            if (!GameManager.AllowsGameplay || isDead || IsControlLocked || playerTransform == null)
            {
                warning?.Hide();
                isAttacking = false;
                yield break;
            }
            float progress = elapsed / warnTime;
            // Track player gently for the first 60% of the warning, then lock aim so the player can dodge!
            if (progress < 0.6f)
            {
                Vector2 toPlayer = playerTransform.position - transform.position;
                if (toPlayer.sqrMagnitude > 0.0001f) aimDir = toPlayer.normalized;
            }
            lockedDirection = aimDir;
            hasLockedAim = true;
            float dist = Mathf.Clamp(Vector2.Distance(transform.position, playerTransform.position), 2.2f, 4.5f);
            warning?.AimShot(transform.position, lockedDirection, dist, progress);
            elapsed += Time.deltaTime;
            yield return null;
        }
        warning?.Hide();

        if (GameManager.AllowsGameplay && !isDead && !IsControlLocked) { shotPending = true; anim.SetTrigger("Attack"); }
        
        yield return new WaitForSeconds(data.attackCooldown);

        isAttacking = false;
    }
    void SpawnBullet()
    {
        Vector2 direction = hasLockedAim
            ? lockedDirection
            : (playerTransform.position - transform.position).normalized;
        if (direction.sqrMagnitude < 0.0001f) direction = Vector2.right;
        hasLockedAim = false;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        Vector2 spawnPos = (Vector2)transform.position + direction * 0.5f;

        GameObject bulletObj = ObjectPooler.Instance.GetFromPool(rangedData.bulletTag,
        spawnPos,
        Quaternion.Euler(0, 0, angle));

        if (bulletObj != null && bulletObj.TryGetComponent(out Bullet bulletScpript))
        {
            LayerMask enemyLayer = LayerMask.GetMask("TargetSpear");
            bulletScpript.Init(ContactDamage, rangedData.bulletSpeed, enemyLayer, rangedData.bulletLifeTime , data.shakeData);
            AudioManager.Play(GameSound.EnemyShot);
        }
    }
    public override void PerformAttackLogic()
    {
        if (!GameManager.AllowsGameplay || isDead || IsPushed || IsControlLocked || playerTransform == null || !shotPending)
        {
            if (rb != null) rb.linearVelocity = Vector2.zero;
            return;
        }
        shotPending = false;
        SpawnBullet();
    }
    protected override void OnDisable() { shotPending = false; hasLockedAim = false; warning?.Hide(); base.OnDisable(); }
}
