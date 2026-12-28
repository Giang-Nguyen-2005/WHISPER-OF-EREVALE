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
    private static readonly Vector3 SpiritOffset = new Vector3(-0.55f, 0.58f, 0f);
    private float SpiritScale => snowLevel >= 5 ? 0.72f : 0.66f;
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
        PlaySound(name);
        return effect;
    }
    // Every skill shows itself through PlayEffect, so its sound starts here too. Effects without a line stay silent.
    private static void PlaySound(string effect)
    {
        switch (effect)
        {
            case "FlameExplosion": AudioManager.Play(GameSound.FlameBurst); break;
            case "PinDischarge": AudioManager.Play(GameSound.FlameBurst, 1.3f); break;
            case "SolarBurst": AudioManager.Play(GameSound.SolarBurst); break;
            case "FrostWind": case "FrostWind_Wide": case "FrostWind_Ascended": AudioManager.Play(GameSound.FrostWind); break;
            case "BlizzardArrival": AudioManager.Play(GameSound.Blizzard); break;
            case "IceShatter": AudioManager.Play(GameSound.IceShatter); break;
            case "ChainBolt": AudioManager.Play(GameSound.Lightning); break;
            case "GravityWell": AudioManager.Play(GameSound.GravityOpen); break;
            case "GravityCollapse": AudioManager.Play(GameSound.GravityCollapse); break;
            case "SkyLanceFall": AudioManager.Play(GameSound.SkyLance); break;
        }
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
        if (spiritIdle != null) spiritIdle.transform.localScale = Vector3.one * SpiritScale;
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
            spiritCast.transform.localScale = Vector3.one * SpiritScale;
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
            using var lease = targets.Snapshot(origin, radius, enemyLayer, out var enemies);
            foreach (EnemyBase enemy in enemies)
            {
                if (enemy == null || enemy.IsDead) continue;
                Vector2 delta = (Vector2)enemy.transform.position - origin;
                if (delta.sqrMagnitude > 0.01f && Vector2.Dot(delta.normalized, direction) < Mathf.Cos(cone * 0.5f * Mathf.Deg2Rad)) continue;
                if (!hit.Add(enemy)) continue;
                State(enemy).ApplyFrost(this, UnityEngine.Random.value < (rank >= 4 ? 0.35f : 0.25f), 0.3f, 2f, rank >= 4 ? 1.2f : 0.8f);
                enemy.TakeHit(player.combat.ScaleDamage(12 + 4 * (rank - 1)), DamageSource.Frost);
            }
        };
        var effect = PlayEffect(windName, origin, impact);
        if (effect != null) effect.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        else StartCoroutine(Delayed(vfx.Get(windName).impactDelay, impact));
    }
    public void Shatter(Vector3 position)
    {
        if (CanResolve) EffectWithFallback("IceShatter", position, () => DamageArea(position, 1f, player.combat.ScaleDamage(25), DamageSource.Frost));
    }
    public int BurnTick => player.combat.ScaleDamage(5f, 0f);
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
        if (CanResolve) EffectWithFallback("FlameExplosion", position, () => DamageArea(position, 1.5f, player.combat.ScaleDamage(35), DamageSource.Fire));
    }
    private void DamageArea(Vector3 position, float radius, int damage, DamageSource source)
    {
        if (!CanResolve) return;
        // Snapshot protects the query against nested death reactions.
        using var lease = targets.Snapshot(position, radius, enemyLayer, out var enemies);
        foreach (var enemy in enemies) if (enemy != null && !enemy.IsDead) enemy.TakeHit(damage, source);
    }
    private readonly StormFlash stormFlash = new StormFlash();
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
        if (initial.Count == 0) return false;
        bool storm = TryGetComponent<UltimateController>(out var ultimate) && ultimate.isUltimateActive;
        foreach (var first in initial) StartCoroutine(LightningChain(first, damage, chain ? 3 : 1, used, storm));
        if (storm) StartCoroutine(StormEchoes(damage, used));
        return true;
    }
    private IEnumerator StormEchoes(int damage, HashSet<EnemyBase> used)
    {
        // Let the normal chain choose its targets first.
        yield return Delayed(0.24f, null);
        for (int i = 0; i < 2 && CanResolve; i++)
        {
            var extra = Nearest(transform.position, 10f, used);
            if (extra == null) yield break;
            used.Add(extra);
            StartCoroutine(LightningChain(extra, Mathf.Max(1, damage / 2), 1, used, true));
            yield return Delayed(0.12f, null);
        }
    }
    private IEnumerator LightningChain(EnemyBase first, int damage, int count, HashSet<EnemyBase> used, bool storm)
    {
        EnemyBase current = first;
        Vector3 from = current.transform.position + Vector3.up * StormFlash.Height(storm);
        for (int i = 0; i < count && current != null && CanResolve; i++)
        {
            EnemyBase target = current;
            int version = target.SpawnVersion;
            Vector3 to = target.transform.position;
            if (i == 0) StartCoroutine(stormFlash.Play(to, storm));
            Action impact = () =>
            {
                if (!CanResolve || target == null || !target.gameObject.activeInHierarchy || target.IsDead || target.SpawnVersion != version) return;
                PlayEffect("ShockHit", target.transform.position);
                GetComponent<AmmoLoadout>()?.OnLightningHit(target);
                target.TakeHit(player.combat.ScaleDamage(damage), DamageSource.Storm);
            };
            var bolt = PlayEffect("ChainBolt", from, impact);
            if (bolt != null)
            {
                Vector2 delta = to - from;
                bolt.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                bolt.transform.localScale = new Vector3(Mathf.Max(0.05f, delta.magnitude / vfx.Get("ChainBolt").boltLength), 1f, 1f);
            }
            else StartCoroutine(Delayed(vfx.Get("ChainBolt").impactDelay, impact));
            // Do not reserve a neighbour for a bounce that will never fire.
            if (i + 1 == count) yield break;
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
            using var lease = targets.Snapshot(position, 2.5f, enemyLayer, out var enemies);
            foreach (var enemy in enemies)
            {
                Vector2 delta = (Vector2)enemy.transform.position - position;
                if (delta.x * delta.x / 6.25f + delta.y * delta.y / 2.44140625f > 1f) continue;
                if (gravityLevel >= 5) State(enemy).ApplyPull(position, 6f, 0.18f);
                enemy.TakeDamage(player.combat.ScaleDamage(gravityLevel >= 5 ? 65 : 25));
            }
        });
    }
    public static EnemyElementalState State(EnemyBase enemy)
    {
        if (enemy.Elements != null) return enemy.Elements;
        // Inactive objects may not have run Awake yet.
        var state = enemy.GetComponent<EnemyElementalState>() ?? enemy.gameObject.AddComponent<EnemyElementalState>();
        enemy.RegisterElementalState(state);
        return state;
    }
    private void Clear()
    {
        StopAllCoroutines();
        stormFlash.Hide();
        castingSnow = gravityActive = false;
        if (spiritIdle != null) spiritIdle.Release();
        if (spiritCast != null) spiritCast.Release();
        if (gravityVisual != null) gravityVisual.Release();
        spiritIdle = spiritCast = gravityVisual = null;
    }
    private void OnDestroy() => stormFlash.Dispose();
    private void OnDisable()
    {
        if (game != null) game.StateChanged -= OnStateChanged;
        Clear();
    }
}
