using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SpearWeapon : WeaponBase
{
    [Header("Hitbox Settings")]
    [SerializeField] private Vector2 sizeSpearHitbox = new Vector2(0.5f, 0.25f);
    [SerializeField] private float attackOffset = 0.4f;
    [SerializeField] private Vector2 debugHitbox = new Vector2(0.1f, 0f);
    [SerializeField] private LayerMask targetLayer;
    [SerializeField] private int damage = 30;
    [SerializeField] private float attackCooldown = 0.5f;
    [Header("GroundCleanA reach and space control")]
    [SerializeField] private float pushbackDistance;
    [SerializeField] private float pushbackDuration = 0.18f;
    [SerializeField] private bool showReachCue;
    [Header("Arcane Lance (GroundCleanA only)")]
    [SerializeField] private bool useArcaneLance;
    [SerializeField] private float lanceImpactDelay = 4f / 30f;
    [SerializeField] private float lanceDuration = 0.4f;
    private const string LancePool = "VongAmLance";
    private VongAmEffect activeLance;
    private Coroutine fallbackImpact;
    private Vector2 thrustDirection;
    public bool IsArcaneThrustActive => useArcaneLance && (attackPending ||
        (player != null && player.combat.currentWeapon == this && player.combat.IsQuickThrustActive));
    public Vector2 ThrustDirection => thrustDirection;
    public float CooldownRemaining => Mathf.Max(0f, nextAttackTime - Time.time);
    public bool IsHitPending => attackPending;
    public bool CanAttack => !attackPending && CooldownRemaining <= 0f;
    public float AttackDuration => useArcaneLance ? lanceDuration : attackCooldown;

    private PlayerManager player;
    private VongAmCombat resonance;
    private float nextAttackTime;
    private bool attackPending;
    private const float DashPathWidth = 1.1f, DashPathPadding = 0.5f;
    private bool dashThrust;
    private Vector2 dashFrom;
    private readonly Collider2D[] hits = new Collider2D[128];
    private readonly HashSet<IDamageable> damaged = new HashSet<IDamageable>();
    private SpriteRenderer reachLine, reachTip;
    private Sprite cueSprite;
    private float cueLeft;
    private Vector3 cueStart, cueEnd;
    [Header("Ascension (GroundCleanA only)")]
    public bool useAscension;
    public bool useSpearSuiteV2;
    [Range(0, 5)] public int ascensionLevel;
    private readonly List<VongAmEffect> sideLances = new List<VongAmEffect>();
    private int castLevel;
    private float castReach;
    public int AscensionLevel => ascensionLevel;
    public void SetAscensionLevel(int level) => ascensionLevel = Mathf.Clamp(level, 0, 5);

    public override void Setup(PlayerManager owner)
    {
        player = owner;
        resonance = owner.GetComponent<VongAmCombat>();
    }
    public override void Attack()
    {
        if (!GameManager.AllowsGameplay || player == null || player.combat.currentWeapon != this || attackPending || Time.time < nextAttackTime) return;
        if (activeLance != null) { activeLance.Release(); activeLance = null; }
        nextAttackTime = Time.time + attackCooldown;
        dashThrust = false;
        StartThrust(player.movement.lastDirection.sqrMagnitude > 0f ? player.movement.lastDirection.normalized : Vector2.right);
    }
    /// <summary>Thrusts as part of a dash. The hit also covers the path from dashStart; the dash owns the cooldown.</summary>
    public bool BeginDashThrust(Vector2 direction, Vector2 dashStart)
    {
        if (!GameManager.AllowsGameplay || player == null || player.combat.currentWeapon != this || direction.sqrMagnitude <= 0f) return false;
        OnUnequip(); // Drops whatever is left of the previous thrust.
        dashThrust = true;
        dashFrom = dashStart;
        StartThrust(direction.normalized);
        return true;
    }
    private void StartThrust(Vector2 direction)
    {
        attackPending = true;
        thrustDirection = direction;
        player.anim.TriggerAttack();
        if (useArcaneLance)
        {
            if (useAscension)
            {
                castLevel = ascensionLevel;
                castReach = castLevel >= 4 ? 6f : castLevel >= 2 ? 4.5f : 3f;
                activeLance = SpawnAscendedLance(thrustDirection, 1f, ResolveHit);
                if (castLevel >= 3 && (!useSpearSuiteV2 || castLevel >= 4))
                {
                    SpawnAscendedLance(Quaternion.Euler(0, 0, -15f) * thrustDirection, 0.85f, null);
                    SpawnAscendedLance(Quaternion.Euler(0, 0, 15f) * thrustDirection, 0.85f, null);
                }
                if (activeLance == null) fallbackImpact = StartCoroutine(ImpactWithoutVisual());
                return;
            }
            float angle = Mathf.Atan2(thrustDirection.y, thrustDirection.x) * Mathf.Rad2Deg;
            GameObject fx = ObjectPooler.Instance != null
                ? ObjectPooler.Instance.GetFromPool(LancePool, player.transform.position, Quaternion.Euler(0, 0, angle)) : null;
            activeLance = fx != null ? fx.GetComponent<VongAmEffect>() : null;
            if (activeLance != null) activeLance.Play(ResolveHit, player.transform);
            else fallbackImpact = StartCoroutine(ImpactWithoutVisual());
        }
    }
    public override void OnUnequip()
    {
        attackPending = dashThrust = false;
        if (fallbackImpact != null) { StopCoroutine(fallbackImpact); fallbackImpact = null; }
        if (activeLance != null) { activeLance.Release(); activeLance = null; }
        foreach (var effect in sideLances) if (effect != null) effect.Release();
        sideLances.Clear();
        HideCue();
    }
    // Called once the dash hit has landed: the lance art plays out while the gun is already back.
    public override void OnDashSwap() { }
    public override void OnAnimationAttackEvent()
    {
        // The imported lance event is the sole damage clock in the new scene.
        if (!useArcaneLance) ResolveHit();
    }
    private IEnumerator ImpactWithoutVisual()
    {
        yield return new WaitForSeconds(lanceImpactDelay);
        while (!GameManager.AllowsGameplay && GameManager.Instance != null &&
               (GameManager.Instance.State == RunState.Paused || GameManager.Instance.State == RunState.Upgrading))
            yield return null;
        fallbackImpact = null;
        ResolveHit();
    }
    private void ResolveHit()
    {
        if (!GameManager.AllowsGameplay || !attackPending || player == null || player.combat.currentWeapon != this) return;
        // The lance clips can report the impact on their first frame. A dash thrust lands when the dash
        // ends, so it covers the whole travelled path and the reach ahead of the final position.
        if (dashThrust && player.movement.isDashing) return;
        attackPending = false;
        if (useAscension) { ResolveAscendedHit(); return; }
        Vector2 direction = useArcaneLance ? thrustDirection : player.movement.lastDirection.normalized;
        Vector2 position = CalculateHitBoxPosition();
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        var filter = new ContactFilter2D();
        filter.SetLayerMask(targetLayer);
        filter.useTriggers = true;
        damaged.Clear();
        if (dashThrust) HitColliders(OverlapDashPath(filter), direction);
        HitColliders(Physics2D.OverlapBox(position, sizeSpearHitbox, angle, filter, hits), direction);
        if (damaged.Count > 0) AudioManager.Play(GameSound.LanceHit);
        dashThrust = false;
        if (showReachCue) ShowCue(direction);
    }
    private void FixedUpdate()
    {
        if (dashThrust && attackPending && !player.movement.isDashing) ResolveHit();
    }
    private void HitColliders(int count, Vector2 direction)
    {
        for (int i = 0; i < count; i++)
        {
            Collider2D collider = hits[i];
            hits[i] = null;
            if (collider.gameObject == player.gameObject) continue;
            EnemyBase enemy = collider.GetComponentInParent<EnemyBase>();
            IDamageable target = enemy != null ? enemy : collider.GetComponent<IDamageable>();
            if (target == null || target.IsDead || !damaged.Add(target)) continue;
            // Consume before damage: the spear itself may kill the marked enemy.
            if (enemy != null) resonance?.TryDetonate(enemy);
            if (enemy != null && enemy.Elements != null) enemy.Elements.ShatterWithSpear();
            target.TakeDamage(damage);
            if (enemy != null && !enemy.IsDead && pushbackDistance > 0f)
                enemy.ApplyPushback(PushDirection(enemy, direction), pushbackDistance, pushbackDuration);
        }
    }
    // Everything the player went through between the dash start and here.
    private int OverlapDashPath(ContactFilter2D filter)
    {
        Vector2 end = player.transform.position, path = end - dashFrom;
        if (path.sqrMagnitude < 0.0001f) return 0;
        return Physics2D.OverlapBox((dashFrom + end) * 0.5f, new Vector2(path.magnitude + DashPathPadding, DashPathWidth),
            Mathf.Atan2(path.y, path.x) * Mathf.Rad2Deg, filter, hits);
    }
    // An enemy left behind by the dash is pushed away from the player, not along the dash into their back.
    private Vector2 PushDirection(EnemyBase enemy, Vector2 direction)
    {
        Vector2 away = enemy.transform.position - player.transform.position;
        return dashThrust && Vector2.Dot(away, direction) < 0f ? away.normalized : direction;
    }
    private Vector2 CalculateHitBoxPosition()
    {
        Vector2 direction = useArcaneLance ? thrustDirection : player.movement.lastDirection.normalized;
        Vector2 result = (Vector2)player.transform.position + direction * attackOffset;
        if (direction == Vector2.down) result -= debugHitbox;
        else if (direction == Vector2.up) result += debugHitbox;
        return result;
    }

    private VongAmEffect SpawnAscendedLance(Vector2 direction, float branchScale, System.Action impact)
    {
        var skills = player.GetComponent<ElementalSkills>();
        string name = castLevel >= 4 ? "SpearThrust_Grand" : "SpearThrust_Long";
        if (useSpearSuiteV2) name = castLevel >= 4 ? "SpearLv4_Grand" : castLevel == 3 ? "SpearLv3_Triple" : castLevel == 2 ? "SpearLv2_Long" : "SpearLv1_Thrust";
        var effect = skills != null ? skills.PlayEffect(name, player.transform.position, impact, player.transform) : null;
        if (effect == null) return null;
        effect.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        effect.transform.localScale = Vector3.one * branchScale * (castLevel < 2 ? useSpearSuiteV2 ? 1.2f : 2f / 3f : 1f);
        if (impact == null) sideLances.Add(effect);
        return effect;
    }

    private void ResolveAscendedHit()
    {
        damaged.Clear();
        Vector2 sum = Vector2.zero;
        int enemiesHit = 0;
        var filter = new ContactFilter2D(); filter.SetLayerMask(targetLayer); filter.useTriggers = true;
        if (dashThrust) HitEnemies(OverlapDashPath(filter), thrustDirection, ref sum, ref enemiesHit);
        int branches = castLevel >= 3 ? 3 : 1;
        for (int branch = 0; branch < branches; branch++)
        {
            float offset = branch == 1 ? -15f : branch == 2 ? 15f : 0f;
            Vector2 direction = Quaternion.Euler(0, 0, offset) * thrustDirection;
            float length = castReach * (branch == 0 ? 1f : 0.85f);
            Vector2 center = (Vector2)player.transform.position + direction * (length * 0.5f);
            int count = Physics2D.OverlapBox(center, new Vector2(length, castLevel >= 4 ? 0.95f : 0.65f),
                Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, filter, hits);
            HitEnemies(count, direction, ref sum, ref enemiesHit);
        }
        dashThrust = false;
        if (enemiesHit > 0) AudioManager.Play(GameSound.LanceHit);
        if (castLevel >= 5 && enemiesHit > 0) player.GetComponent<SkillAscension>()?.OnSpearHit(sum / enemiesHit);
    }
    private void HitEnemies(int count, Vector2 direction, ref Vector2 sum, ref int enemiesHit)
    {
        for (int i = 0; i < count; i++)
        {
            Collider2D collider = hits[i]; hits[i] = null;
            EnemyBase enemy = collider.GetComponentInParent<EnemyBase>();
            if (enemy == null || enemy.IsDead || !damaged.Add(enemy)) continue;
            sum += (Vector2)enemy.transform.position; enemiesHit++;
            resonance?.TryDetonate(enemy);
            if (enemy.Elements != null) enemy.Elements.ShatterWithSpear();
            enemy.TakeDamage(player.combat.ScaleDamage(castLevel == 0 ? 60 : 70 + 10 * castLevel));
            if (!enemy.IsDead) enemy.ApplyPushback(PushDirection(enemy, direction), pushbackDistance, pushbackDuration);
        }
    }

    // A small native sprite cue makes the extended echo reach visible without stretching the character art.
    private void ShowCue(Vector2 direction)
    {
        if (reachLine == null)
        {
            cueSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.one * 0.5f, 1f);
            reachLine = MakeCue("Echo Thrust");
            reachTip = MakeCue("Echo Thrust Tip");
        }
        cueStart = player.transform.position + (Vector3)direction * 0.2f;
        cueEnd = player.transform.position + (Vector3)direction * (attackOffset + sizeSpearHitbox.x * 0.5f);
        cueLeft = 0.1f;
        reachLine.gameObject.SetActive(true);
        reachTip.gameObject.SetActive(true);
        UpdateCue();
    }
    private SpriteRenderer MakeCue(string name)
    {
        var obj = new GameObject(name, typeof(SpriteRenderer));
        obj.transform.SetParent(transform, false);
        var renderer = obj.GetComponent<SpriteRenderer>();
        renderer.sprite = cueSprite;
        renderer.sortingLayerName = "Gun";
        renderer.sortingOrder = 80;
        return renderer;
    }
    private void Update()
    {
        if (GameManager.Instance != null && (GameManager.Instance.State == RunState.Ending || GameManager.Instance.State == RunState.Ended))
        {
            if (attackPending || activeLance != null) OnUnequip();
            return;
        }
        if (reachLine == null || !reachLine.gameObject.activeSelf) return;
        if (!GameManager.AllowsGameplay) { HideCue(); return; }
        cueLeft -= Time.deltaTime;
        if (cueLeft <= 0f) { HideCue(); return; }
        UpdateCue();
    }
    private void UpdateCue()
    {
        float angle = Mathf.Atan2(cueEnd.y - cueStart.y, cueEnd.x - cueStart.x) * Mathf.Rad2Deg;
        reachLine.transform.SetPositionAndRotation((cueStart + cueEnd) * 0.5f, Quaternion.Euler(0, 0, angle));
        reachLine.transform.localScale = new Vector3(Vector3.Distance(cueStart, cueEnd), 0.045f, 1f);
        reachLine.color = new Color(0.333f, 0.784f, 0.812f, cueLeft / 0.1f * 0.8f);
        reachTip.transform.SetPositionAndRotation(cueEnd, Quaternion.Euler(0, 0, 45f));
        reachTip.transform.localScale = new Vector3(0.075f, 0.075f, 1f);
        reachTip.color = new Color(0.647f, 0.933f, 0.91f, cueLeft / 0.1f);
    }
    private void HideCue()
    {
        if (reachLine != null) reachLine.gameObject.SetActive(false);
        if (reachTip != null) reachTip.gameObject.SetActive(false);
    }
    private void OnDisable() => OnUnequip();
    private void OnDestroy() { if (cueSprite != null) Destroy(cueSprite); }
    private void OnDrawGizmosSelected()
    {
        if (player == null) return;
        Matrix4x4 previous = Gizmos.matrix;
        Vector2 direction = useArcaneLance && attackPending ? thrustDirection : player.movement.lastDirection;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Gizmos.color = Color.cyan;
        Gizmos.matrix = Matrix4x4.TRS(CalculateHitBoxPosition(), Quaternion.Euler(0, 0, angle), Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, sizeSpearHitbox);
        Gizmos.matrix = previous;
    }
}
