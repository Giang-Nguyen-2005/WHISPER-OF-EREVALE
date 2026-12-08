using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class RangedEnemy : EnemyBase
{
    private RangedEnemyData rangedData;
    [SerializeField, Min(0f)] private float warningSeconds;
    private CombatTelegraph warning;
    private bool shotPending;
    protected override void Awake()
    {
        base.Awake();
        rangedData = (RangedEnemyData)data;
        if (warningSeconds > 0f) warning = new CombatTelegraph(transform);
    }
    public override void ResetEnemy() { base.ResetEnemy(); shotPending = false; warning?.Hide(); }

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

        if (warningSeconds > 0f)
        {
            warning?.Circle(transform.position, 0.45f, 0.5f, new Color(1f, 0.65f, 0.2f));
            yield return new WaitForSeconds(warningSeconds);
            warning?.Hide();
        }
        if (GameManager.AllowsGameplay && !isDead && !IsControlLocked) { shotPending = true; anim.SetTrigger("Attack"); }
        
        yield return new WaitForSeconds(data.attackCooldown);

        isAttacking = false;
    }
    void SpawnBullet()
    {
        Vector2 direction = (playerTransform.position - transform.position).normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        Vector2 spawnPos = (Vector2)transform.position + direction * 0.5f;

        GameObject bulletObj = ObjectPooler.Instance.GetFromPool(rangedData.bulletTag,
        spawnPos,
        Quaternion.Euler(0, 0, angle));

        if (bulletObj != null && bulletObj.TryGetComponent(out Bullet bulletScpript))
        {
            LayerMask enemyLayer = LayerMask.GetMask("TargetSpear");
            bulletScpript.Init(data.contactDamage, rangedData.bulletSpeed, enemyLayer, rangedData.bulletLifeTime , data.shakeData);
        }
    }
    public override void PerformAttackLogic()
    {
        if (!GameManager.AllowsGameplay || isDead || IsPushed || IsControlLocked || playerTransform == null || (warningSeconds > 0f && !shotPending))
        {
            if (rb != null) rb.linearVelocity = Vector2.zero;
            return;
        }
        shotPending = false;
        SpawnBullet();
    }
    protected override void OnDisable() { shotPending = false; warning?.Hide(); base.OnDisable(); }
}
