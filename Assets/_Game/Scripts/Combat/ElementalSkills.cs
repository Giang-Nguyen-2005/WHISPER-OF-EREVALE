using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerManager))]
public class ElementalSkills : MonoBehaviour
{
    public SkillVfxLibrary vfx;
    public LayerMask enemyLayer;
    [Range(0, 5)] public int snowLevel, gravityLevel;
    private PlayerManager player;
    private PlayerHealth health;
    private GameManager game;
    private readonly EnemyQuery targets = new EnemyQuery(), pullTargets = new EnemyQuery();
    private VongAmEffect spiritIdle, spiritCast, gravityVisual;
    private bool castingSnow, gravityActive, spiritFacingLeft;
    private float nextSnowTime, nextGravityTime, gravityEndsAt;
    private Vector2 gravityCenter;
    private static readonly Vector3 SpiritOffset = new Vector3(-0.6f, 0.7f, 0f);
    public int SnowLevel => snowLevel;
    public int GravityLevel => gravityLevel;
    public int FlameLevel => player != null && player.GetComponent<OrbitController>() != null ? player.GetComponent<OrbitController>().currentFireballCount : 0;
    public bool GravityActive => gravityActive;
    public Vector2 GravityCenter => gravityCenter;
    public bool CombatActive => CanResolve;
    private string IdleName => snowLevel >= 5 ? "SnowQueenIdle" : "SnowSpiritIdle";
    private string CastName => snowLevel >= 5 ? "SnowQueenCast" : "SnowSpiritCast";
    private string WindName => snowLevel >= 4 ? "FrostWind_Ascended" : snowLevel >= 2 ? "FrostWind_Wide" : "FrostWind";
    public float SnowCooldownRemaining => Mathf.Max(0f, nextSnowTime - Time.time);
    public float GravityCooldownRemaining => Mathf.Max(0f, nextGravityTime - Time.time);
    private bool CanResolve => this != null && isActiveAndEnabled && GameManager.AllowsGameplay && health != null && !health.IsDead;

    private void Awake() { player = GetComponent<PlayerManager>(); health = GetComponent<PlayerHealth>(); }
    private void Start()
    {
        game = GameManager.Instance;
        if (game != null) game.StateChanged += OnStateChanged;
    }
    private void OnStateChanged(RunState state) { if (state == RunState.Ending || state == RunState.Ended) Clear(); }
    public void SetLevel(ElementalSkillModifier.Skill skill, int level)
    {
        if (skill == ElementalSkillModifier.Skill.Spear) { GetComponent<SpearWeapon>()?.SetAscensionLevel(level); return; }
        if (skill == ElementalSkillModifier.Skill.SnowSpirit)
        {
            if (spiritIdle != null) { spiritIdle.Release(); spiritIdle = null; }
            if (snowLevel == 0) nextSnowTime = Time.time + 0.6f;
            snowLevel = Mathf.Clamp(level, 0, 5);
        }
        else
        {
            if (gravityLevel == 0) nextGravityTime = Time.time + 0.8f;
            gravityLevel = Mathf.Clamp(level, 0, 5);
        }
    }
    private void Update()
    {
        if (!CanResolve) return;
        if (snowLevel > 0)
        {
            EnsureSpiritIdle();
            bool left = player.movement.lastDirection.x < 0f;
            if (!castingSnow && spiritIdle != null && left != spiritFacingLeft) { Face(spiritIdle, left); spiritFacingLeft = left; }
            if (Time.time >= nextSnowTime && !castingSnow)
            {
                if (!CastSnow()) nextSnowTime = Time.time + 0.5f;
            }
        }
        else if (spiritIdle != null) { spiritIdle.Release(); spiritIdle = null; }
        if (gravityActive && Time.time >= gravityEndsAt) CollapseGravity();
        if (gravityLevel > 0 && !gravityActive && Time.time >= nextGravityTime)
        {
            EnemyBase target = Nearest(transform.position, 5f, null);
            if (target != null) CastGravityAt(target.transform.position);
            else nextGravityTime = Time.time + 0.5f;
        }
    }
    private void FixedUpdate()
    {
        if (!CanResolve || !gravityActive) return;
        foreach (EnemyBase enemy in pullTargets.Find(gravityCenter, 2.5f, enemyLayer))
            if (InsideGravity(enemy.transform.position)) State(enemy).ApplyPull(gravityCenter, gravityLevel >= 4 ? 2.3f : 1.5f, 0.08f);
    }
    public VongAmEffect PlayEffect(string name, Vector3 position, Action impact = null, Transform follow = null, Vector3 offset = default)
    {
        var spec = vfx != null ? vfx.Get(name) : null;
        GameObject obj = spec != null && ObjectPooler.Instance != null
            ? ObjectPooler.Instance.GetFromPool(spec.poolTag, position, Quaternion.identity) : null;
        var effect = obj != null ? obj.GetComponent<VongAmEffect>() : null;
        if (effect != null) effect.Play(impact, follow, offset);
        return effect;
    }
    private float Duration(string name) => vfx.Get(name).duration;
    private void EffectWithFallback(string name, Vector3 position, Action impact)
    {
        if (PlayEffect(name, position, impact) == null) StartCoroutine(Delayed(vfx.Get(name).impactDelay, impact));
    }
    private IEnumerator Delayed(float seconds, Action action)
    {
        float elapsed = 0f;
        while (elapsed < seconds || !GameManager.AllowsGameplay)
        {
            if (this == null || !isActiveAndEnabled || (game != null && (game.State == RunState.Ending || game.State == RunState.Ended))) yield break;
            if (GameManager.AllowsGameplay) elapsed += Time.deltaTime;
            yield return null;
        }
        if (CanResolve) action?.Invoke();
    }
    private void EnsureSpiritIdle()
    {
        if (!CanResolve || snowLevel == 0 || castingSnow || (spiritIdle != null && spiritIdle.gameObject.activeSelf)) return;
        spiritIdle = PlayEffect(IdleName, transform.position + SpiritOffset, null, transform, SpiritOffset);
        spiritFacingLeft = player.movement.lastDirection.x < 0f;
        Face(spiritIdle, spiritFacingLeft);
    }
    private static void Face(VongAmEffect effect, bool left)
    {
        if (effect != null) foreach (var renderer in effect.GetComponentsInChildren<SpriteRenderer>()) renderer.flipX = left;
    }
    public bool CastSnow()
    {
        if (!CanResolve || snowLevel == 0 || castingSnow || Time.time < nextSnowTime) return false;
        float range = snowLevel >= 4 ? 6f : snowLevel >= 2 ? 4.5f : 3f;
        EnemyBase target = Nearest(transform.position + SpiritOffset, range - 0.4f, null);
        if (target == null) return false;
        castingSnow = true;
        nextSnowTime = Time.time + (snowLevel >= 2 ? 5f : 6f);
        Vector2 aim = ((Vector2)(target.transform.position - transform.position - SpiritOffset)).normalized;
        bool left = aim.x < 0f;
        if (spiritIdle != null) spiritIdle.Release();
        spiritIdle = null;
        string castName = CastName, windName = WindName;
        int rank = snowLevel;
        Vector2 blizzardCenter = target.transform.position;
        Action emit = () => {
            if (!CanResolve) return;
            EmitSnow(aim, left, castName, windName, rank);
            if (rank >= 5) GetComponent<SkillAscension>()?.OnSnowCast(blizzardCenter);
        };
        Action finished = () => { if (this == null) return; castingSnow = false; spiritCast = null; EnsureSpiritIdle(); };
        spiritCast = PlayEffect(castName, transform.position + SpiritOffset, null, transform, SpiritOffset);
        if (spiritCast != null)
        {
            spiritCast.PlayThen(emit, finished, transform, SpiritOffset);
            Face(spiritCast, left);
        }
        else StartCoroutine(SnowWithoutVisual(castName, emit, finished));
        return true;
    }
    private IEnumerator SnowWithoutVisual(string castName, Action emit, Action finished)
    {
        float delay = vfx.Get(castName).impactDelay;
        yield return Delayed(delay, emit);
        yield return Delayed(Duration(castName) - delay, finished);
    }
    private void EmitSnow(Vector2 aim, bool left, string castName, string windName, int rank)
    {
        Vector2 emit = vfx.Get(castName).emitOffset;
        if (left) emit.x = -emit.x;
        Vector2 origin = (Vector2)(transform.position + SpiritOffset) + emit;
        var hit = new HashSet<EnemyBase>();
        if (rank >= 3)
        {
            LaunchWind(origin, Quaternion.Euler(0, 0, -15) * aim, hit, windName, rank);
            LaunchWind(origin, Quaternion.Euler(0, 0, 15) * aim, hit, windName, rank);
        }
        else LaunchWind(origin, aim, hit, windName, rank);
    }
    private void LaunchWind(Vector2 origin, Vector2 direction, HashSet<EnemyBase> hit, string windName, int rank)
    {
        float radius = rank >= 4 ? 6f : rank >= 2 ? 4.5f : 3f;
        float cone = rank >= 4 ? 120f : rank >= 2 ? 90f : 60f;
        Action impact = () =>
        {
            if (!CanResolve) return;
            foreach (EnemyBase enemy in targets.Find(origin, radius, enemyLayer).ToArray())
            {
                if (enemy == null || enemy.IsDead) continue;
                Vector2 delta = (Vector2)enemy.transform.position - origin;
                if (delta.sqrMagnitude > 0.01f && Vector2.Dot(delta.normalized, direction) < Mathf.Cos(cone * 0.5f * Mathf.Deg2Rad)) continue;
                if (!hit.Add(enemy)) continue;
                State(enemy).ApplyFrost(this, UnityEngine.Random.value < (rank >= 4 ? 0.35f : 0.25f), 0.3f, 2f, rank >= 4 ? 1.2f : 0.8f);
                enemy.TakeDamage(12 + 4 * (rank - 1) + player.combat.bonusDamage);
            }
        };
        var effect = PlayEffect(windName, origin, impact);
        if (effect != null) effect.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        else StartCoroutine(Delayed(vfx.Get(windName).impactDelay, impact));
    }
    public void Shatter(Vector3 position)
    {
        if (CanResolve) EffectWithFallback("IceShatter", position, () => DamageArea(position, 1f, 25 + player.combat.bonusDamage));
    }
    public void Ignite(EnemyBase enemy)
    {
        if (CanResolve && FlameLevel >= 3 && enemy != null && !enemy.IsDead)
        {
            State(enemy).ApplyBurn(this);
            GetComponent<SkillAscension>()?.OnFlameContact();
        }
    }
    public void ExplodeFlame(Vector3 position)
    {
        if (CanResolve) GetComponent<SkillAscension>()?.OnBurningDeath(position);
        if (CanResolve) EffectWithFallback("FlameExplosion", position, () => DamageArea(position, 1.5f, 35 + player.combat.bonusDamage));
    }
    private void DamageArea(Vector3 position, float radius, int damage)
    {
        if (!CanResolve) return;
        // Snapshot protects the query against nested death reactions.
        var enemies = targets.Find(position, radius, enemyLayer).ToArray();
        foreach (var enemy in enemies) if (enemy != null && !enemy.IsDead) enemy.TakeDamage(damage);
    }
    public bool CastLightning(int damage, int strikes, bool chain)
    {
        if (!CanResolve) return false;
        var used = new HashSet<EnemyBase>();
        var initial = new List<EnemyBase>();
        for (int i = 0; i < Mathf.Max(1, strikes); i++)
        {
            var target = Nearest(transform.position, 8f, used);
            if (target == null) break;
            used.Add(target);
            initial.Add(target);
        }
        foreach (var first in initial) StartCoroutine(LightningChain(first, damage, chain ? 3 : 1, used));
        return initial.Count > 0;
    }
    private IEnumerator LightningChain(EnemyBase first, int damage, int count, HashSet<EnemyBase> used)
    {
        EnemyBase current = first;
        Vector3 from = current.transform.position + Vector3.up * 1.5f;
        for (int i = 0; i < count && current != null && CanResolve; i++)
        {
            EnemyBase target = current;
            int version = target.SpawnVersion;
            Vector3 to = target.transform.position;
            Action impact = () =>
            {
                if (!CanResolve || target == null || !target.gameObject.activeInHierarchy || target.IsDead || target.SpawnVersion != version) return;
                PlayEffect("ShockHit", target.transform.position);
                GetComponent<AmmoLoadout>()?.OnLightningHit(target);
                target.TakeDamage(damage + player.combat.bonusDamage);
            };
            var bolt = PlayEffect("ChainBolt", from, impact);
            if (bolt != null)
            {
                Vector2 delta = to - from;
                bolt.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                bolt.transform.localScale = new Vector3(Mathf.Max(0.05f, delta.magnitude / vfx.Get("ChainBolt").boltLength), 1f, 1f);
            }
            else StartCoroutine(Delayed(vfx.Get("ChainBolt").impactDelay, impact));
            yield return Delayed(vfx.Get("ChainBolt").impactDelay + 0.05f, null);
            from = to;
            current = Nearest(from, 2.5f, used);
            if (current != null) used.Add(current);
        }
    }
    private EnemyBase Nearest(Vector2 position, float radius, HashSet<EnemyBase> excluded)
    {
        EnemyBase best = null;
        float score = float.MaxValue;
        foreach (var enemy in targets.Find(position, radius, enemyLayer))
        {
            if (excluded != null && excluded.Contains(enemy)) continue;
            float value = ((Vector2)enemy.transform.position - position).sqrMagnitude;
            var mark = enemy.GetComponent<ResonanceMark>();
            if (mark != null && mark.IsMarked) value *= 0.2f;
            if (value < score) { score = value; best = enemy; }
        }
        return best;
    }
    public bool CastGravityAt(Vector2 position)
    {
        if (!CanResolve || gravityLevel == 0 || gravityActive || Time.time < nextGravityTime) return false;
        gravityCenter = (Vector2)transform.position + Vector2.ClampMagnitude(position - (Vector2)transform.position, 5f);
        gravityActive = true;
        nextGravityTime = Time.time + (gravityLevel >= 2 ? 8f : 10f);
        float period = Duration("GravityWell");
        gravityEndsAt = Time.time + Mathf.Ceil((gravityLevel >= 3 ? 3f : 2f) / period) * period;
        gravityVisual = PlayEffect("GravityWell", gravityCenter);
        return true;
    }
    private bool InsideGravity(Vector2 position)
    {
        Vector2 delta = position - gravityCenter;
        return delta.x * delta.x / 6.25f + delta.y * delta.y / 2.44140625f <= 1f;
    }
    private void CollapseGravity()
    {
        gravityActive = false;
        if (gravityVisual != null) gravityVisual.Release();
        gravityVisual = null;
        Vector2 position = gravityCenter;
        GetComponent<AmmoLoadout>()?.OnGravityCollapse(position);
        EffectWithFallback("GravityCollapse", position, () =>
        {
            if (!CanResolve) return;
            var enemies = targets.Find(position, 2.5f, enemyLayer).ToArray();
            foreach (var enemy in enemies)
            {
                Vector2 delta = (Vector2)enemy.transform.position - position;
                if (delta.x * delta.x / 6.25f + delta.y * delta.y / 2.44140625f > 1f) continue;
                if (gravityLevel >= 5) State(enemy).ApplyPull(position, 6f, 0.18f);
                enemy.TakeDamage((gravityLevel >= 5 ? 65 : 25) + player.combat.bonusDamage);
            }
        });
    }
    public static EnemyElementalState State(EnemyBase enemy) => enemy.GetComponent<EnemyElementalState>() ?? enemy.gameObject.AddComponent<EnemyElementalState>();
    private void Clear()
    {
        StopAllCoroutines();
        castingSnow = gravityActive = false;
        if (spiritIdle != null) spiritIdle.Release();
        if (spiritCast != null) spiritCast.Release();
        if (gravityVisual != null) gravityVisual.Release();
        spiritIdle = spiritCast = gravityVisual = null;
    }
    private void OnDisable()
    {
        if (game != null) game.StateChanged -= OnStateChanged;
        Clear();
    }
}
