using System;
using UnityEngine;

// Bounty target: pursue, telegraph a pulse, then leave a short punish window.
public class EliteEnemy : EnemyBase
{
    private enum Phase { Chase, Warning, Impact, Recovery }
    private Phase phase;
    private CombatTelegraph warning, marker;
    private float timer, attackWait;
    private Vector2 pulseCenter;
    private const float Radius = 1.9f, Windup = 0.85f;
    public event Action<EliteEnemy> Defeated;
    public float HealthFraction => Mathf.Clamp01((float)CurrentHealth / Mathf.Max(1, data.maxHealth));
    public bool Exposed => phase == Phase.Recovery;
    public override float MaxFreezeDuration => 0.8f;
    public override float MaxSlowFraction => 0.35f;
    public override float PullMultiplier => 0.5f;
    public override float KnockbackMultiplier => 0.35f;
    protected override bool AllowsContactDamage => false;

    protected override void Awake()
    {
        base.Awake(); warning = new CombatTelegraph(transform); marker = new CombatTelegraph(transform);
    }
    public override void ResetEnemy()
    {
        base.ResetEnemy(); Defeated = null;
        phase = Phase.Chase; timer = 0f; attackWait = 0.8f;
        warning?.Hide(); marker?.Hide();
    }
    protected override void Update()
    {
        if (!GameManager.AllowsGameplay || IsDead)
        {
            if (IsDead || GameManager.Instance != null && (GameManager.Instance.State == RunState.Ending || GameManager.Instance.State == RunState.Ended))
            { warning.Hide(); marker.Hide(); }
            return;
        }
        marker.Circle(transform.position, 0.62f, 0f, new Color(1f, 0.75f, 0.2f));
        if (playerTransform == null || IsControlLocked || IsPushed) return;
        if (phase == Phase.Chase)
        {
            attackWait -= Time.deltaTime;
            if (attackWait <= 0f && Vector2.Distance(transform.position, playerTransform.position) <= 2.6f)
            {
                phase = Phase.Warning; timer = Windup; pulseCenter = rb.position;
                Vector2 direction = (Vector2)playerTransform.position - rb.position;
                anim.SetFloat("InputX", direction.x); anim.SetFloat("InputY", direction.y);
            }
            return;
        }
        timer -= Time.deltaTime;
        if (phase == Phase.Warning) warning.Circle(pulseCenter, Radius, 1f - timer / Windup, new Color(1f, 0.3f, 0.12f));
        else if (phase == Phase.Impact) warning.Circle(pulseCenter, Radius, Mathf.Clamp01(timer / 0.15f), new Color(1f, 0.8f, 0.35f));
        if (timer > 0f) return;
        if (phase == Phase.Warning)
        {
            phase = Phase.Impact; timer = 0.15f; anim.SetTrigger("Attack");
            var collider = playerTransform.GetComponent<Collider2D>();
            if (collider != null && Vector2.Distance(collider.ClosestPoint(pulseCenter), pulseCenter) <= Radius)
                playerTransform.GetComponent<PlayerHealth>()?.TakeDamage(data.contactDamage);
        }
        else if (phase == Phase.Impact) { phase = Phase.Recovery; timer = 1.1f; warning.Hide(); }
        else { phase = Phase.Chase; attackWait = data.attackCooldown; }
    }
    protected override void FixedUpdate()
    {
        if (!GameManager.AllowsGameplay || IsDead || playerTransform == null) { rb.linearVelocity = Vector2.zero; return; }
        if (ApplyPushMovement() || ApplyElementalMovement()) return;
        if (phase == Phase.Chase) MoveTowardsPlayer();
        else rb.linearVelocity = Vector2.zero;
    }
    public override void TakeDamage(int damage)
    {
        base.TakeDamage(Exposed ? Mathf.CeilToInt(damage * 1.2f) : damage);
        if (!IsDead) anim.ResetTrigger("Hurt");
    }
    protected override void Die()
    {
        warning.Hide(); marker.Hide(); base.Die();
        var completed = Defeated; Defeated = null; completed?.Invoke(this);
    }
    protected override void AttackLogic() { }
    public override void PerformAttackLogic() { } // Clip events never add a second pulse hit.
    protected override void OnDisable()
    {
        Defeated = null; warning?.Hide(); marker?.Hide(); base.OnDisable();
    }
}
