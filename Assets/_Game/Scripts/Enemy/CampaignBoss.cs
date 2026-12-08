using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CampaignBoss : BossEnemy
{
    public enum Kind { Blight, Rime, Eclipse }
    private enum Phase { Arrival, Move, WindLight, CastLight, WindHeavy, CastHeavy, Recovery, Transform }
    public Kind kind;
    public string title, prefix;
    public SkillVfxLibrary effects;
    private Phase state;
    private float age, duration, nextAttack, trailTimer;
    private int cycle, heavyCount, dashPass;
    private bool emitted, readyPhase2, dashHit, clearedForEnd;
    private Vector2 aim, attackOrigin, targetPoint;
    private readonly HashSet<HostileProjectile> projectiles = new HashSet<HostileProjectile>();
    private readonly HashSet<VongAmEffect> loops = new HashSet<VongAmEffect>();
    private readonly Dictionary<EnemyBase, int> minions = new Dictionary<EnemyBase, int>();
    public Transform Target => playerTransform;
    public bool CanResolve => isActiveAndEnabled && !IsDead && GameManager.AllowsGameplay;
    public override string DisplayName => title;
    public override bool UsePhase2Art => readyPhase2;
    protected override bool IsExposed => state == Phase.Recovery;
    public override float VisualProgress => Mathf.Clamp01(age / Mathf.Max(0.01f, duration));
    public override Vector2 VisualDirection => state == Phase.Move && playerTransform != null ? (Vector2)(playerTransform.position - transform.position) : aim;
    public override string VisualState => IsDead ? "Death" : state == Phase.Arrival ? "Idle" : state == Phase.Move ? MoveClip :
        state == Phase.WindLight ? LightWindup : state == Phase.CastLight ? LightCast : state == Phase.WindHeavy ? HeavyWindup :
        state == Phase.CastHeavy ? HeavyCast : state == Phase.Transform ? "Phase2Transform" : "Recovery";
    public override string ActionLabel => state == Phase.Transform ? "TRANSFORMING" : IsExposed ? "EXPOSED" :
        state == Phase.WindLight ? "PROJECTILES INCOMING" : state == Phase.WindHeavy ? "HEAVY ATTACK INCOMING" : state == Phase.Move ? "PURSUING" : "ATTACKING";
    private string MoveClip => kind == Kind.Blight ? "Skitter" : kind == Kind.Rime ? "March" : "Float";
    private string LightWindup => kind == Kind.Blight ? "SpitWindup" : kind == Kind.Rime ? "ThrowWindup" : "VolleyWindup";
    private string LightCast => kind == Kind.Blight ? "SpitCast" : kind == Kind.Rime ? "ThrowCast" : "VolleyCast";
    private string HeavyWindup => kind == Kind.Blight ? "LungeWindup" : kind == Kind.Rime ? "SlamWindup" : "BarrageWindup";
    private string HeavyCast => kind == Kind.Blight ? "LungeDash" : kind == Kind.Rime ? "SlamCast" : "BarrageCast";
    private BossAnimationLibrary.Clip Clip(string name) => visuals.library.Get(name);
    public override void ResetEnemy()
    {
        ClearOwned(); base.ResetEnemy();
        readyPhase2 = emitted = dashHit = clearedForEnd = false; cycle = heavyCount = dashPass = 0;
        aim = Vector2.down; Enter(Phase.Arrival, 1.8f); nextAttack = 0.6f;
    }
    protected override void Update()
    {
        if (!CanResolve)
        {
            if (!clearedForEnd && (IsDead || GameManager.Instance != null && (GameManager.Instance.State == RunState.Ending || GameManager.Instance.State == RunState.Ended)))
            { clearedForEnd = true; warning.Hide(); ClearOwned(); if (!IsDead) StopAllCoroutines(); }
            return;
        }
        if (playerTransform == null || IsPushed || IsControlLocked) return;
        if (!readyPhase2 && IsEnraged && state != Phase.Transform)
        { warning.Hide(); Enter(Phase.Transform, Clip("Phase2Transform").Duration); }
        age += Time.deltaTime;
        if (state == Phase.Move)
        {
            nextAttack -= Time.deltaTime;
            if (nextAttack <= 0f) BeginAttack((cycle++ % 2) != 0);
            return;
        }
        if (state == Phase.WindLight) warning.Lane(attackOrigin, aim, 8f, 0.8f, VisualProgress);
        if (state == Phase.WindHeavy)
        {
            if (kind == Kind.Rime) warning.Circle(attackOrigin, 2.6f, VisualProgress, new Color(0.7f, 0.85f, 1f));
            else warning.Lane(attackOrigin, aim, kind == Kind.Blight ? 4.5f : 9f, kind == Kind.Blight ? 1.5f : 0.7f, VisualProgress);
        }
        if ((state == Phase.CastLight || state == Phase.CastHeavy) && !emitted && age + 0.000001f >= Clip(VisualState).ImpactTime)
        {
            emitted = true;
            if (state == Phase.CastLight) LightAttack(); else HeavyAttack();
        }
        if (state == Phase.CastHeavy && kind == Kind.Blight && emitted && readyPhase2)
        {
            trailTimer -= Time.deltaTime;
            if (trailTimer <= 0f) { trailTimer = 0.3f; Pool(transform.position, true); }
        }
        if (age < duration) return;
        switch (state)
        {
            case Phase.Arrival: Enter(Phase.Move, 1f); break;
            case Phase.WindLight: warning.Hide(); Enter(Phase.CastLight, Clip(LightCast).Duration); break;
            case Phase.WindHeavy:
                warning.Hide(); dashHit = false; trailTimer = 0f; Enter(Phase.CastHeavy, Clip(HeavyCast).Duration); break;
            case Phase.CastHeavy:
                if (kind == Kind.Blight && readyPhase2 && dashPass == 0) { dashPass = 1; BeginAttack(true, true); break; }
                if (kind == Kind.Blight && readyPhase2) Ring("ChitinSpine", 16, 5.5f, 5);
                Enter(Phase.Recovery, readyPhase2 ? 0.9f : 1.2f); break;
            case Phase.CastLight: Enter(Phase.Recovery, readyPhase2 ? 0.75f : 1f); break;
            case Phase.Recovery: Enter(Phase.Move, 1f); nextAttack = readyPhase2 ? 0.7f : 1f; break;
            case Phase.Transform: readyPhase2 = true; Enter(Phase.Recovery, 1f); break;
        }
    }
    protected override void FixedUpdate()
    {
        if (!CanResolve || playerTransform == null) { rb.linearVelocity = Vector2.zero; return; }
        if (ApplyPushMovement() || ApplyElementalMovement()) return;
        if (state == Phase.CastHeavy && kind == Kind.Blight && emitted)
        {
            rb.linearVelocity = aim * (readyPhase2 ? 10f : 8f);
            if (!dashHit && HitPlayer(rb.position + aim * Time.fixedDeltaTime * 8f, 0.85f, readyPhase2 ? 14 : 10)) dashHit = true;
        }
        else if (state == Phase.Move)
        {
            Vector2 delta = playerTransform.position - transform.position;
            Vector2 direction = delta.normalized;
            float desired = kind == Kind.Blight ? 3f : 4.5f;
            if (delta.magnitude < desired - 1f) direction = -direction;
            else if (delta.magnitude < desired) direction = Vector2.Perpendicular(direction) * 0.55f;
            float slow = GetComponent<EnemyElementalState>()?.MovementMultiplier ?? 1f;
            rb.linearVelocity = direction * data.baseSpeed * slow * (readyPhase2 ? 1.15f : 1f);
            anim.SetFloat("InputX", direction.x); anim.SetFloat("InputY", direction.y);
        }
        else rb.linearVelocity = Vector2.zero;
    }
    private void Enter(Phase phase, float seconds) { state = phase; age = 0f; duration = seconds; emitted = false; }
    private void BeginAttack(bool heavy, bool secondDash = false)
    {
        targetPoint = playerTransform.position; attackOrigin = rb.position;
        aim = (targetPoint - attackOrigin).normalized; if (aim.sqrMagnitude == 0f) aim = Vector2.down;
        if (heavy && !secondDash) { heavyCount++; dashPass = 0; }
        Enter(heavy ? Phase.WindHeavy : Phase.WindLight, secondDash ? 0.3f : Clip(heavy ? HeavyWindup : LightWindup).Duration * (readyPhase2 ? 0.8f : 1f));
    }
    private void LightAttack()
    {
        if (kind == Kind.Blight)
        {
            Fan("VenomGlob", readyPhase2 ? 5 : 3, 18f, 4.5f, 7, HostileProjectile.Motion.Straight, true);
            if (readyPhase2) SpawnBrood();
        }
        else if (kind == Kind.Rime)
            Fan(readyPhase2 ? "FrostChakram" : "CryoShard", readyPhase2 ? 5 : 3, 20f, 6f, 9, readyPhase2 ? HostileProjectile.Motion.Return : HostileProjectile.Motion.Straight);
        else
        {
            Fx("CastMuzzle", transform.position);
            Fan(readyPhase2 ? "SolarLance" : "OrbProjectile", readyPhase2 ? 5 : 3, 16f, readyPhase2 ? 7f : 5f, 9);
        }
    }
    private void HeavyAttack()
    {
        if (kind == Kind.Blight) return; // Movement/hit belongs to the dash phase.
        if (kind == Kind.Rime)
        {
            Vector2 center = attackOrigin;
            Impact("FrostNova", center, () => HitPlayer(center, 2.6f, readyPhase2 ? 15 : 11));
            if (readyPhase2) for (int i = 0; i < 6; i++)
            {
                Vector2 position = targetPoint + (Vector2)(Quaternion.Euler(0, 0, i * 60f) * Vector2.right) * 2.3f;
                Impact("GlacialSpire", position, () => { HitPlayer(position, 0.65f, 9); });
            }
        }
        else if (!readyPhase2)
        {
            Ring("OrbProjectile", 10, 4.3f, 8);
            StartCoroutine(After(0.25f, () => Ring("OrbProjectile", 10, 4.3f, 8, 18f)));
        }
        else if ((heavyCount % 2) == 0)
        {
            Ring("SolarLance", 12, 5f, 9); StartCoroutine(After(0.3f, () => Ring("SolarLance", 12, 5f, 9, 15f)));
            for (int i = 0; i < 5; i++)
            {
                Vector2 point = targetPoint + (i == 0 ? Vector2.zero : UnityEngine.Random.insideUnitCircle * 2.4f);
                Impact("MeteorZone", point, () => HitPlayer(point, 1.2f, 12));
            }
        }
        else StartCoroutine(Beam());
    }
    public void Shot(Vector2 position, Vector2 direction, string effect, float speed, int damage, HostileProjectile.Motion motion = HostileProjectile.Motion.Straight, bool poison = false)
    {
        if (!CanResolve || projectiles.Count >= 72) return;
        var visual = Fx(effect, position);
        var shot = visual != null ? visual.GetComponent<HostileProjectile>() : null;
        if (shot != null) { shot.Init(this, direction, speed, damage, motion, poison); projectiles.Add(shot); }
        else if (visual != null) visual.Release();
    }
    private void Fan(string name, int count, float spread, float speed, int damage, HostileProjectile.Motion motion = HostileProjectile.Motion.Straight, bool poison = false)
    {
        for (int i = 0; i < count; i++) Shot(transform.position + (Vector3)aim * 0.7f, Quaternion.Euler(0, 0, (i - (count - 1) * 0.5f) * spread) * aim, name, speed, damage, motion, poison);
    }
    private void Ring(string name, int count, float speed, int damage, float offset = 0f)
    {
        for (int i = 0; i < count; i++) Shot(transform.position, Quaternion.Euler(0, 0, offset + 360f * i / count) * Vector2.right, name, speed, damage);
    }
    public void Unregister(HostileProjectile shot) => projectiles.Remove(shot);
    public void ProjectileImpact(Vector2 point) { if (CanResolve) Fx(kind == Kind.Blight ? "VenomSplash" : kind == Kind.Rime ? "FrostImpact" : "OrbHit", point); }
    public void PoisonLand(Vector2 position) { if (CanResolve) Pool(position, readyPhase2); }
    private void Pool(Vector2 point, bool mutated)
    {
        if (loops.Count >= 12) return;
        StartCoroutine(Puddle(point, mutated ? "MutagenPool" : "AcidPuddle"));
    }
    private IEnumerator Puddle(Vector2 point, string name)
    {
        var effect = Fx(name, point); if (effect != null) loops.Add(effect);
        float elapsed = 0f, tick = 0f;
        while (elapsed < 4f)
        {
            if (CanResolve)
            {
                elapsed += Time.deltaTime; tick += Time.deltaTime;
                if (tick >= 0.8f)
                {
                    tick = 0f; Vector2 ellipse = effects.Get(prefix + "_" + name).ellipse;
                    Vector2 delta = (Vector2)playerTransform.position - point;
                    if (ellipse.x > 0f && ellipse.y > 0f && delta.x * delta.x / (ellipse.x * ellipse.x) + delta.y * delta.y / (ellipse.y * ellipse.y) <= 1f)
                        HitPlayer(playerTransform.position, 0.5f, 5);
                }
            }
            yield return null;
        }
        Release(effect);
    }
    private IEnumerator Beam()
    {
        Vector2 origin = transform.position, initial = aim;
        var effect = Fx("EclipseBeam", origin); if (effect != null) loops.Add(effect);
        float elapsed = 0f, tick = 0f;
        while (elapsed < 1.5f)
        {
            if (CanResolve)
            {
                elapsed += Time.deltaTime; tick += Time.deltaTime;
                Vector2 direction = Quaternion.Euler(0, 0, Mathf.Lerp(-35f, 35f, elapsed / 1.5f)) * initial;
                if (effect != null) { effect.transform.right = direction; effect.transform.localScale = new Vector3(9f / effects.Get(prefix + "_EclipseBeam").boltLength, 1f, 1f); }
                if (tick >= 0.35f)
                {
                    tick = 0f; Vector2 delta = (Vector2)playerTransform.position - origin;
                    float t = Mathf.Clamp(Vector2.Dot(delta, direction), 0f, 9f);
                    if (Vector2.Distance(origin + direction * t, playerTransform.position) < 0.55f) HitPlayer(playerTransform.position, 0.6f, 10);
                }
            }
            yield return null;
        }
        Release(effect);
    }
    private void SpawnBrood()
    {
        int alive = 0; foreach (var pair in minions) if (pair.Key != null && pair.Key.gameObject.activeSelf && !pair.Key.IsDead && pair.Key.SpawnVersion == pair.Value) alive++;
        for (int i = 0; i < 3 && alive < 6; i++, alive++)
        {
            var obj = ObjectPooler.Instance.GetFromPool("Boss_BroodMite", transform.position + (Vector3)(UnityEngine.Random.insideUnitCircle * 1.2f), Quaternion.identity);
            var enemy = obj != null ? obj.GetComponent<EnemyBase>() : null;
            if (enemy != null) { enemy.SetTarget(playerTransform); minions[enemy] = enemy.SpawnVersion; }
        }
    }
    private VongAmEffect Fx(string suffix, Vector2 point, Action impact = null)
    {
        var entry = effects.Get(prefix + "_" + suffix);
        var obj = entry != null ? ObjectPooler.Instance.GetFromPool(entry.poolTag, point, Quaternion.identity) : null;
        var effect = obj != null ? obj.GetComponent<VongAmEffect>() : null;
        effect?.Play(impact); return effect;
    }
    private void Impact(string name, Vector2 point, Action action)
    {
        int life = SpawnVersion;
        Action hit = () => { if (CanResolve && life == SpawnVersion) action(); };
        if (Fx(name, point, hit) == null) StartCoroutine(After(effects.Get(prefix + "_" + name).impactDelay, hit));
    }
    private IEnumerator After(float delay, Action action)
    {
        float elapsed = 0f; while (elapsed < delay) { if (CanResolve) elapsed += Time.deltaTime; yield return null; }
        if (CanResolve) action();
    }
    private bool HitPlayer(Vector2 point, float radius, int damage)
    {
        if (!CanResolve || playerTransform == null) return false;
        var collider = playerTransform.GetComponent<Collider2D>(); var health = playerTransform.GetComponent<PlayerHealth>();
        if (collider == null || health == null || health.IsDead || Vector2.Distance(collider.ClosestPoint(point), point) > radius) return false;
        health.TakeDamage(damage); return true;
    }
    private void Release(VongAmEffect effect) { if (effect != null) { loops.Remove(effect); effect.Release(); } }
    private void ClearOwned()
    {
        foreach (var shot in new List<HostileProjectile>(projectiles)) if (shot != null) shot.gameObject.SetActive(false);
        projectiles.Clear();
        foreach (var fx in loops) if (fx != null) fx.Release(); loops.Clear();
        foreach (var pair in minions) if (pair.Key != null && pair.Key.SpawnVersion == pair.Value) pair.Key.gameObject.SetActive(false);
        minions.Clear();
    }
    public override void TakeDamage(int damage) { if (state != Phase.Transform) base.TakeDamage(damage); }
    protected override void Die() { clearedForEnd = true; ClearOwned(); StopAllCoroutines(); base.Die(); }
    protected override void OnDisable() { ClearOwned(); base.OnDisable(); }
}
