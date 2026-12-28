using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Run-local passives. All delayed damage survives weapon changes and pauses,
// but is cancelled when this run ends or its owner is disabled.
[RequireComponent(typeof(ElementalSkills))]
public class SkillAscension : MonoBehaviour
{
    private ElementalSkills skills;
    private PlayerManager player;
    private GameManager game;
    private readonly EnemyQuery query = new EnemyQuery();
    private readonly HashSet<VongAmEffect> ownedLoops = new HashSet<VongAmEffect>();
    private VongAmEffect charge;
    private float nextContactEnergy, nextSolarTime;
    private int fieldCount, seedCount;
    private bool furnaceActive;
    public int SkyCharge { get; private set; }
    public int BlizzardCharge { get; private set; }
    public int SolarEnergy { get; private set; }
    public float SolarCooldown => Mathf.Max(0f, nextSolarTime - Time.time);
    private bool Active => isActiveAndEnabled && skills != null && skills.CombatActive;
    private int Scale(int damage) => player.combat.ScaleDamage(damage);
    // Ground ticks take the percentage, but not the camp's flat bonus five times over.
    private int ScaleTick(int damage) => player.combat.ScaleDamage(damage, 0f);

    private void Awake() { skills = GetComponent<ElementalSkills>(); player = GetComponent<PlayerManager>(); }
    private void Start() { game = GameManager.Instance; if (game != null) game.StateChanged += OnState; }
    private void OnState(RunState state) { if (state == RunState.Ending || state == RunState.Ended) Clear(); }

    private void Update()
    {
        if (!Active) return;
        if (skills.GravityActive && skills.FlameLevel >= 3 && !furnaceActive)
            StartCoroutine(Furnace(skills.GravityCenter));
        if (skills.FlameLevel < 5) return;
        if (SolarEnergy >= 8 && charge == null) charge = Loop("SolarCharge", transform.position, transform);
        if (SolarEnergy < 12 || Time.time < nextSolarTime || query.Find(transform.position, 4f, skills.enemyLayer).Count == 0) return;
        SolarEnergy = 0;
        nextSolarTime = Time.time + 8f;
        ReleaseLoop(charge); charge = null;
        Vector2 center = transform.position;
        Impact("SolarBurst", center, () => {
            HitArea(center, Vector2.one * 4f, Scale(80), true, null);
            StartField("ScorchPatch", center, 2.5f, 8, false);
        });
    }

    public void OnSpearHit(Vector2 center)
    {
        if (!Active || ++SkyCharge < 3) return;
        SkyCharge = 0;
        // The ground layer is synchronized artwork; only Fall owns the hit event.
        skills.PlayEffect("SkyLanceGround", center);
        Impact("SkyLanceFall", center, () => HitArea(center, new Vector2(2.2f, 1.4f), Scale(140), false, null));
    }

    public void OnSnowCast(Vector2 center)
    {
        if (!Active || ++BlizzardCharge < 3) return;
        BlizzardCharge = 0;
        Impact("BlizzardArrival", center, () => {
            var frozen = new HashSet<long>();
            HitArea(center, Ellipse("BlizzardArrival"), Scale(35), false, frozen);
            StartField("BlizzardField", center, 2.5f, 8, true, frozen);
        });
    }

    public void OnFlameContact()
    {
        if (!Active || skills.FlameLevel < 5 || Time.time < nextContactEnergy) return;
        nextContactEnergy = Time.time + 0.2f;
        SolarEnergy = Mathf.Min(12, SolarEnergy + 1);
    }

    public void OnBurningDeath(Vector3 position)
    {
        if (Active && skills.FlameLevel >= 5 && seedCount < 16) StartCoroutine(CollectSeed(position));
    }

    private IEnumerator CollectSeed(Vector3 origin)
    {
        seedCount++;
        var effect = Loop("EmberSeed", origin);
        float elapsed = 0f;
        while (elapsed < 0.45f)
        {
            if (Active)
            {
                elapsed += Time.deltaTime;
                if (effect != null) effect.transform.position = Vector3.Lerp(origin, transform.position, Mathf.SmoothStep(0f, 1f, elapsed / 0.45f));
            }
            yield return null;
        }
        ReleaseLoop(effect); seedCount--;
        if (Active) SolarEnergy = Mathf.Min(12, SolarEnergy + 3);
    }

    private void StartField(string name, Vector2 center, float duration, int damage, bool frost, HashSet<long> frozen = null)
    {
        if (fieldCount < 6) StartCoroutine(Field(name, center, duration, damage, frost, frozen));
    }
    private IEnumerator Field(string name, Vector2 center, float duration, int damage, bool frost, HashSet<long> frozen)
    {
        fieldCount++;
        var effect = Loop(name, center);
        float elapsed = 0f, nextTick = 0.5f;
        while (elapsed < duration)
        {
            if (Active)
            {
                elapsed += Time.deltaTime;
                while (elapsed >= nextTick && nextTick <= duration + 0.001f)
                {
                    nextTick += 0.5f;
                    HitArea(center, Ellipse(name), ScaleTick(damage), !frost, frost ? frozen : null, DamageSource.Tick);
                }
            }
            yield return null;
        }
        ReleaseLoop(effect); fieldCount--;
    }

    private IEnumerator Furnace(Vector2 center)
    {
        furnaceActive = true;
        var effect = Loop("ScorchPatch", center);
        if (effect != null) effect.transform.localScale = Vector3.one * 1.25f;
        float elapsed = 0f;
        while (skills.GravityActive)
        {
            if (Active)
            {
                elapsed += Time.deltaTime;
                if (elapsed >= 0.5f)
                {
                    elapsed -= 0.5f;
                    HitArea(center, new Vector2(2.5f, 1.5625f), ScaleTick(6), true, null, DamageSource.Tick);
                }
            }
            yield return null;
        }
        ReleaseLoop(effect); furnaceActive = false;
    }

    private Vector2 Ellipse(string name)
    {
        var spec = skills.vfx.Get(name);
        return spec != null && spec.ellipse.x > 0f && spec.ellipse.y > 0f ? spec.ellipse : Vector2.one;
    }

    private void HitArea(Vector2 center, Vector2 ellipse, int damage, bool burn, HashSet<long> frozen, DamageSource source = DamageSource.Evolved)
    {
        if (!Active) return;
        using var lease = query.Snapshot(center, Mathf.Max(ellipse.x, ellipse.y), skills.enemyLayer, out var enemies);
        foreach (var enemy in enemies)
        {
            if (enemy == null || enemy.IsDead || !enemy.gameObject.activeInHierarchy) continue;
            Vector2 delta = (Vector2)enemy.transform.position - center;
            if (delta.x * delta.x / (ellipse.x * ellipse.x) + delta.y * delta.y / (ellipse.y * ellipse.y) > 1f) continue;
            var state = ElementalSkills.State(enemy);
            if (burn) state.ApplyBurn(skills);
            if (frozen != null)
            {
                long life = ((long)enemy.GetInstanceID() << 32) ^ (uint)enemy.SpawnVersion;
                bool first = frozen.Add(life);
                state.ApplyFrost(skills, first, 0.4f, 1f, 1f);
            }
            enemy.TakeHit(damage, source);
        }
    }

    private void Impact(string name, Vector2 position, Action action)
    {
        Action guarded = () => { if (Active) action(); };
        if (skills.PlayEffect(name, position, guarded) == null)
            StartCoroutine(After(skills.vfx.Get(name)?.impactDelay ?? 0.2f, guarded));
    }
    private IEnumerator After(float delay, Action action)
    {
        float elapsed = 0f;
        while (elapsed < delay) { if (Active) elapsed += Time.deltaTime; yield return null; }
        if (Active) action();
    }
    private VongAmEffect Loop(string name, Vector3 position, Transform follow = null)
    {
        var effect = skills.PlayEffect(name, position, null, follow);
        if (effect != null) ownedLoops.Add(effect);
        return effect;
    }
    private void ReleaseLoop(VongAmEffect effect)
    {
        if (effect == null) return;
        ownedLoops.Remove(effect); effect.Release();
    }

    public void RefreshOrbs(List<GameObject> orbs)
    {
        if (skills.FlameLevel < 5) return;
        for (int i = 0; i < orbs.Count; i++)
        {
            var visual = orbs[i].GetComponent<SolarOrbVisual>() ?? orbs[i].AddComponent<SolarOrbVisual>();
            visual.Setup(skills, (float)i / orbs.Count);
        }
    }

    private void Clear()
    {
        StopAllCoroutines();
        foreach (var effect in ownedLoops) if (effect != null) effect.Release();
        ownedLoops.Clear(); charge = null;
        furnaceActive = false; fieldCount = seedCount = SolarEnergy = SkyCharge = BlizzardCharge = 0;
    }
    private void OnDisable() => Clear();
    private void OnDestroy() { if (game != null) game.StateChanged -= OnState; }
}
