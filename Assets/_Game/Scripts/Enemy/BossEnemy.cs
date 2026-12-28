using System.Collections;
using UnityEngine;

public class BossEnemy : EnemyBase
{
    private enum Phase { Arrival, Chase, ChargeWarning, Charge, SlamWarning, SlamImpact, Recovery }
    [SerializeField] private string displayName = "MIRE WARDEN";
    [SerializeField] private float chargeSpeed = 8.5f;
    private const float ChargeSeconds = 0.65f, ChargeRadius = 0.7f;
    private Phase phase;
    private float timer, phaseDuration, attackWait;
    private bool slamNext, chargeHit, slamHit;
    private Vector2 chargeDirection, chargeOrigin, slamCenter;
    private float slamRadius, slamWindup;
    private float SlamHitTime => visuals != null ? visuals.SlamImpactTime : 0f;
    protected CombatTelegraph warning;
    protected BossVisualDriver visuals;
    public float DeathPresentationDuration => visuals != null ? visuals.DeathDuration : 0f;
    public Vector2 SlamPosition => slamCenter;
    public float SlamRadius => slamRadius;
    public virtual float VisualProgress => 1f - Mathf.Clamp01(timer / Mathf.Max(0.01f, phaseDuration));
    public virtual Vector2 VisualDirection => phase == Phase.Charge || phase == Phase.ChargeWarning ? chargeDirection :
        playerTransform != null ? (Vector2)(playerTransform.position - transform.position) : Vector2.down;
    public virtual string VisualState => IsDead ? "Death" : phase == Phase.Arrival ? "Idle" : phase == Phase.Chase ? "Walk" :
        phase == Phase.ChargeWarning ? "ChargeWindup" : phase == Phase.Charge ? "Charge" :
        phase == Phase.SlamWarning ? "SlamWindup" : phase == Phase.SlamImpact ? "SlamImpact" : "Recovery";
    public virtual string DisplayName => displayName;
    public virtual bool UsePhase2Art => false;
    public virtual bool IsExposed => phase == Phase.Recovery;
    /// <summary>A telegraphed attack is about to land; the HUD shows ActionLabel as a warning.</summary>
    public virtual bool AttackIncoming => phase == Phase.ChargeWarning || phase == Phase.SlamWarning ||
        (phase == Phase.SlamImpact && !slamHit);
    public virtual float WarningProgress => phase == Phase.ChargeWarning ? VisualProgress :
        Mathf.Clamp01(((phase == Phase.SlamImpact ? slamWindup : 0f) + phaseDuration - timer) /
            Mathf.Max(0.01f, slamWindup + SlamHitTime));
    public virtual bool IsTransforming => false;
    public bool IsEnraged => !IsDead && CurrentHealth <= MaxHealth / 2;
    public float HealthFraction => Mathf.Clamp01((float)CurrentHealth / Mathf.Max(1, MaxHealth));
    protected override bool ScalesWithStage => false;
    public override float MaxFreezeDuration => 0.5f;
    public override float MaxSlowFraction => 0.2f;
    public override float PullMultiplier => 0f;
    public override float KnockbackMultiplier => 0.15f;
    protected override bool AllowsContactDamage => false;
    protected override GameSound DeathSound => GameSound.BossDeath;
    public virtual string ActionLabel => phase == Phase.Recovery ? "EXPOSED" : phase == Phase.ChargeWarning ? "CHARGE INCOMING" :
        AttackIncoming ? "SLAM INCOMING" : phase == Phase.Arrival ? "AWAKENING" : phase == Phase.Charge ? "CHARGING" :
        phase == Phase.SlamImpact ? "SLAM" : "PURSUING";

    protected override void Awake() { base.Awake(); warning = new CombatTelegraph(transform); visuals = GetComponent<BossVisualDriver>(); }
    public override void ResetEnemy()
    {
        base.ResetEnemy();
        phase = Phase.Arrival; timer = phaseDuration = 2.5f; attackWait = 0.8f;
        chargeHit = slamNext = slamHit = false; warning?.Hide(); visuals?.ResetVisual();
    }
    protected override void Update()
    {
        if (!GameManager.AllowsGameplay || IsDead)
        {
            if (IsDead || (GameManager.Instance != null && (GameManager.Instance.State == RunState.Ending || GameManager.Instance.State == RunState.Ended))) warning.Hide();
            return;
        }
        if (playerTransform == null || IsControlLocked || IsPushed) return;
        if (phase == Phase.Chase)
        {
            attackWait -= Time.deltaTime;
            if (attackWait <= 0f)
            {
                if (slamNext || Vector2.Distance(transform.position, playerTransform.position) < 2.1f) BeginSlam();
                else BeginCharge();
            }
            return;
        }
        timer -= Time.deltaTime;
        if (phase == Phase.SlamImpact && !slamHit && phaseDuration - timer + 0.00001f >= (visuals != null ? visuals.SlamImpactTime : 0f))
        {
            slamHit = true;
            HitPlayer(slamCenter, slamRadius, IsEnraged ? 18 : 14);
            warning.Land();
            AudioManager.Play(GameSound.BossSlam);
        }
        float progress = 1f - Mathf.Clamp01(timer / Mathf.Max(0.01f, phaseDuration));
        if (phase == Phase.Arrival) warning.Marker(transform.position, 1.2f, progress);
        else if (phase == Phase.ChargeWarning) warning.Lane(chargeOrigin, chargeDirection, chargeSpeed * ChargeSeconds, ChargeRadius, progress);
        else if (phase == Phase.Charge) warning.Lane(chargeOrigin, chargeDirection, chargeSpeed * ChargeSeconds, ChargeRadius, 1f);
        else if (AttackIncoming) warning.Circle(slamCenter, slamRadius, WarningProgress);
        if (timer > 0f) return;
        switch (phase)
        {
            case Phase.Arrival: warning.Hide(); phase = Phase.Chase; break;
            case Phase.ChargeWarning:
                Enter(Phase.Charge, ChargeSeconds); chargeHit = false; AudioManager.Play(GameSound.BossAttack); anim.SetTrigger("Attack"); break;
            case Phase.Charge: Recover(IsEnraged ? 0.85f : 1.2f); break;
            case Phase.SlamWarning:
                slamHit = false;
                if (visuals == null) { slamHit = true; HitPlayer(slamCenter, slamRadius, IsEnraged ? 18 : 14); warning.Land(); }
                Enter(Phase.SlamImpact, visuals != null ? visuals.SlamDuration : 0.16f); anim.SetTrigger("Attack"); break;
            case Phase.SlamImpact: Recover(IsEnraged ? 0.95f : 1.4f); break;
            case Phase.Recovery: phase = Phase.Chase; attackWait = IsEnraged ? 0.45f : 0.8f; break;
        }
    }
    protected override void FixedUpdate()
    {
        if (!GameManager.AllowsGameplay || IsDead || playerTransform == null) { rb.linearVelocity = Vector2.zero; return; }
        if (ApplyPushMovement() || ApplyElementalMovement()) return;
        if (phase == Phase.Charge)
        {
            rb.linearVelocity = chargeDirection * chargeSpeed;
            if (!chargeHit && HitPlayer(rb.position + chargeDirection * chargeSpeed * Time.fixedDeltaTime, ChargeRadius, IsEnraged ? 18 : 16)) chargeHit = true;
        }
        else if (phase == Phase.Chase) MoveTowardsPlayer();
        else rb.linearVelocity = Vector2.zero;
    }
    private void Enter(Phase value, float duration) { phase = value; timer = phaseDuration = duration; }
    private void BeginCharge()
    {
        chargeOrigin = rb.position;
        chargeDirection = ((Vector2)playerTransform.position - chargeOrigin).normalized;
        if (chargeDirection == Vector2.zero) chargeDirection = Vector2.down;
        anim.SetFloat("InputX", chargeDirection.x); anim.SetFloat("InputY", chargeDirection.y);
        PixelFx.Play("WindupGlint", chargeOrigin + Vector2.up * 0.8f);
        AudioManager.Play(GameSound.BossWarning);
        slamNext = true; Enter(Phase.ChargeWarning, IsEnraged ? 0.6f : 0.9f);
    }
    private void BeginSlam()
    {
        slamCenter = rb.position; slamRadius = IsEnraged ? 2.8f : 2.4f;
        PixelFx.Play("WindupGlint", slamCenter + Vector2.up * 0.8f);
        AudioManager.Play(GameSound.BossWarning);
        slamWindup = IsEnraged ? 0.75f : 1f;
        slamNext = false; Enter(Phase.SlamWarning, slamWindup);
    }
    private void Recover(float duration) { warning.Hide(); rb.linearVelocity = Vector2.zero; Enter(Phase.Recovery, duration); }
    private bool HitPlayer(Vector2 center, float radius, int damage)
    {
        if (!GameManager.AllowsGameplay || playerTransform == null) return false;
        var collider = playerTransform.GetComponent<Collider2D>();
        var health = playerTransform.GetComponent<PlayerHealth>();
        if (collider == null || health == null || health.IsDead || Vector2.Distance(collider.ClosestPoint(center), center) > radius) return false;
        health.TakeDamage(damage);
        if (data.shakeData != null) ManualCameraControl.Instance?.RequestShake(data.shakeData);
        return true;
    }
    public override void TakeDamage(int damage)
    {
        bool wasEnraged = IsEnraged;
        base.TakeDamage(IsExposed ? Mathf.CeilToInt(damage * 1.25f) : damage);
        if (IsEnraged && !wasEnraged) AudioManager.Play(GameSound.BossEnrage);
        if (!IsDead) anim.ResetTrigger("Hurt");
    }
    protected override void Die()
    {
        warning.Hide(); base.Die();
        if (DeathPresentationDuration > 0f)
        {
            CancelInvoke(); StartCoroutine(HideAfterDeath());
        }
        GameManager.Instance?.NotifyBossDefeated(this);
    }
    private IEnumerator HideAfterDeath()
    {
        yield return new WaitForSecondsRealtime(DeathPresentationDuration + 0.05f);
        gameObject.SetActive(false);
    }
    protected override bool FlashesWhite => false; // A boss is hit several times a second.
    protected override void AttackLogic() { }
    public override void PerformAttackLogic() { } // Boss damage belongs to telegraphed phases, not inherited clip events.
    protected override void OnDisable() { warning?.Hide(); base.OnDisable(); }
}
