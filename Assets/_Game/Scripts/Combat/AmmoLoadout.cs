using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(ElementalSkills))]
public class AmmoLoadout : MonoBehaviour
{
    public enum AmmoKind { Ricochet, Pin, Return }
    public static AmmoLoadout Instance { get; private set; }
    public Sprite[] ammoIcons, synergyIcons;
    public AmmoKind Kind { get; private set; }
    public ElementalSkills Skills { get; private set; }
    public int MagazineSize => Kind == AmmoKind.Ricochet ? 12 : Kind == AmmoKind.Pin ? 8 : 6;
    public bool CombatActive => isActiveAndEnabled && Skills != null && Skills.CombatActive;
    public int CapturedCount { get { int count = 0; foreach (var shot in shots) if (shot != null && shot.IsCaptured) count++; return count; } }
    public string DisplayName => Kind == AmmoKind.Ricochet ? "RICOCHET" : Kind == AmmoKind.Pin ? "PIN" : "RETURN";
    public int PinCount { get { int count = 0; foreach (var pin in pins) count += pin.count; return count; } }
    private PlayerManager player;
    private GunWeapon gun;
    private VongAmCombat resonance;
    private GameManager game;
    private readonly EnemyQuery query = new EnemyQuery();
    private UltimateController ultimate;
    private readonly HashSet<ArcaneProjectile> shots = new HashSet<ArcaneProjectile>();
    private readonly HashSet<VongAmEffect> loops = new HashSet<VongAmEffect>();
    private readonly List<Pins> pins = new List<Pins>();
    private readonly List<Vector2> steam = new List<Vector2>();
    private VongAmEffect gravityRing;
    private float nextCircuit, nextSteam;
    private int circuits, formingSteam;
    private class Pins
    {
        public EnemyBase enemy;
        public int version, count;
        public float power, expires;
        public readonly List<VongAmEffect> effects = new List<VongAmEffect>();
        public bool Valid => enemy != null && !enemy.IsDead && enemy.gameObject.activeInHierarchy && enemy.SpawnVersion == version;
    }
    private void Awake()
    {
        Skills = GetComponent<ElementalSkills>(); player = GetComponent<PlayerManager>();
        ultimate = GetComponent<UltimateController>();
        gun = GetComponent<PlayerCombat>().gunWeapon as GunWeapon; resonance = GetComponent<VongAmCombat>();
    }
    private void OnEnable() => Instance = this;
    private void Start() { game = GameManager.Instance; if (game != null) game.StateChanged += OnState; }
    private void OnState(RunState state) { if (state == RunState.Ending || state == RunState.Ended) Clear(); }
    private void Update()
    {
        if (!CombatActive || HowToPlayGuideUI.IsOpen) return;
        // The ammo kind only changes through upgrade cards (AmmoModifier), in both aiming modes.
        if (!PlayerProfile.SimpleControls && Input.GetKeyDown(KeyCode.F) && player.combat.currentWeapon == gun && (ultimate == null || !ultimate.isUltimateActive)) gun.RequestReload();
        for (int i = pins.Count - 1; i >= 0; i--)
            if (!pins[i].Valid || Time.time >= pins[i].expires) { ReleasePins(pins[i]); pins.RemoveAt(i); }
        if (Skills.GravityActive && CapturedCount > 0 && gravityRing == null) gravityRing = Loop("GravityAmmoCharge", Skills.GravityCenter);
    }
    public void SetKind(AmmoKind kind) => Kind = kind;
    public bool Shoot(Vector2 position, Vector2 direction, float damage, float speed) => Spawn(position, direction, damage, speed, Kind, false) != null;
    private ArcaneProjectile Spawn(Vector2 position, Vector2 direction, float damage, float speed, AmmoKind kind, bool shard)
    {
        if (!CombatActive || shots.Count >= 128 || ObjectPooler.Instance == null) return null;
        var obj = ObjectPooler.Instance.GetFromPool("AmmoProjectile", position, Quaternion.identity);
        var shot = obj != null ? obj.GetComponent<ArcaneProjectile>() : null;
        if (shot != null) shot.Init(this, kind, direction, damage, speed, shard);
        else if (obj != null) obj.SetActive(false);
        return shot;
    }
    public void Register(ArcaneProjectile shot) => shots.Add(shot);
    public void Unregister(ArcaneProjectile shot) => shots.Remove(shot);
    public static long Life(EnemyBase enemy) => ((long)enemy.GetInstanceID() << 32) ^ (uint)enemy.SpawnVersion;
    public EnemyBase Nearest(Vector2 point, float radius, HashSet<long> excluded)
    {
        EnemyBase best = null; float closest = float.MaxValue;
        foreach (var enemy in query.Find(point, radius, Skills.enemyLayer))
        {
            if (excluded != null && excluded.Contains(Life(enemy))) continue;
            float distance = ((Vector2)enemy.transform.position - point).sqrMagnitude;
            if (distance < closest) { closest = distance; best = enemy; }
        }
        return best;
    }
    public void Hit(EnemyBase enemy, AmmoKind type, float damage, Vector2 direction, Vector2 point, bool fragment)
    {
        if (!CombatActive || enemy == null || enemy.IsDead) return;
        string effect = fragment ? "FrostSplit" : type == AmmoKind.Ricochet ? "RicochetHit" : type == AmmoKind.Return ? "ReturnHit" : "GunHit";
        Skills.PlayEffect(effect, point);
        enemy.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(damage * (type == AmmoKind.Pin && !fragment ? 0.65f : 1f))));
        if (!CombatActive || enemy.IsDead) return;
        if (!fragment) resonance?.ApplyMark(enemy);
        if (type == AmmoKind.Pin && !fragment) AttachPin(enemy, damage, direction, point);
    }
    public void SplitFrost(Vector2 point, Vector2 direction, float damage, EnemyBase source)
    {
        if (!CombatActive || Skills.SnowLevel == 0) return;
        Skills.PlayEffect("FrostSplit", point);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 aim = Quaternion.Euler(0, 0, side * 32f) * direction;
            var shard = Spawn(point + aim * 0.2f, aim, damage * 0.45f, 12f, AmmoKind.Ricochet, true);
            if (shard != null) shard.IgnoreEnemy(source);
        }
    }
    private void AttachPin(EnemyBase enemy, float damage, Vector2 direction, Vector2 point)
    {
        Pins group = pins.Find(p => p.enemy == enemy && p.version == enemy.SpawnVersion);
        if (group == null) { group = new Pins { enemy = enemy, version = enemy.SpawnVersion }; pins.Add(group); }
        group.expires = Time.time + 8f;
        if (group.count >= 3) return;
        group.count++; group.power += damage * 0.6f;
        Vector3 offset = (Vector3)(point - (Vector2)enemy.transform.position) + Vector3.up * ((group.count - 2) * 0.12f);
        var visual = Loop("PinStuck", enemy.transform.position + offset, enemy.transform, offset);
        if (visual != null) { visual.transform.right = direction; group.effects.Add(visual); }
    }
    public void OnReload()
    {
        if (!CombatActive || Kind != AmmoKind.Pin) return;
        using var lease = UnityEngine.Pool.ListPool<Pins>.Get(out var detonate);
        detonate.AddRange(pins);
        pins.Clear();
        foreach (var pin in detonate)
        {
            ReleasePins(pin);
            if (!pin.Valid) continue;
            Impact("PinDischarge", pin.enemy.transform.position, () => {
                if (pin.Valid) pin.enemy.TakeDamage(Mathf.RoundToInt(pin.power));
            }, pin.enemy.transform);
        }
    }
    public void OnLightningHit(EnemyBase target)
    {
        if (!CombatActive || target == null || Time.time < nextCircuit || circuits >= 4) return;
        var source = pins.Find(p => p.enemy == target && p.Valid);
        if (source == null) return;
        Pins next = null; float nearest = 36f;
        foreach (var pin in pins)
        {
            if (pin == source || !pin.Valid) continue;
            float distance = (pin.enemy.transform.position - target.transform.position).sqrMagnitude;
            if (distance < nearest) { nearest = distance; next = pin; }
        }
        if (next == null) return;
        nextCircuit = Time.time + 0.3f;
        StartCoroutine(Circuit(source, next));
    }
    private IEnumerator Circuit(Pins source, Pins target)
    {
        circuits++;
        Vector2 a = source.enemy.transform.position, b = target.enemy.transform.position;
        var nodeA = Loop("CircuitNode", a); var nodeB = Loop("CircuitNode", b); var link = Loop("CircuitLink", a);
        float age = 0f, tick = 0f;
        while (age < 1.2f)
        {
            if (CombatActive)
            {
                age += Time.deltaTime; tick += Time.deltaTime;
                if (source.Valid) a = source.enemy.transform.position;
                if (target.Valid) b = target.enemy.transform.position;
                if (nodeA != null) nodeA.transform.position = a;
                if (nodeB != null) nodeB.transform.position = b;
                if (link != null)
                {
                    Vector2 delta = b - a; link.transform.position = a; link.transform.right = delta.sqrMagnitude > 0f ? delta : Vector2.right;
                    link.transform.localScale = new Vector3(Mathf.Max(0.02f, delta.magnitude / Skills.vfx.Get("CircuitLink").boltLength), 1f, 1f);
                }
                if (tick >= 0.4f)
                {
                    tick -= 0.4f;
                    using var lease = query.Snapshot((a + b) * 0.5f, Vector2.Distance(a, b) * 0.5f + 0.3f, Skills.enemyLayer, out var enemies);
                    foreach (var enemy in enemies)
                    {
                        if (!CombatActive) yield break;
                        if (enemy == null || enemy.IsDead) continue;
                        Vector2 ab = b - a;
                        float t = ab.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot((Vector2)enemy.transform.position - a, ab) / ab.sqrMagnitude) : 0f;
                        if (Vector2.Distance(enemy.transform.position, a + ab * t) > 0.35f) continue;
                        Skills.PlayEffect("CircuitHit", enemy.transform.position);
                        enemy.TakeHit(player.combat.ScaleDamage(8f, 0.5f), DamageSource.Storm);
                    }
                }
            }
            yield return null;
        }
        Release(nodeA); Release(nodeB); Release(link); circuits--;
    }
    public bool TryCapture(ArcaneProjectile shot)
    {
        if (!Skills.GravityActive || CapturedCount >= 12) return false;
        Vector2 delta = (Vector2)shot.transform.position - Skills.GravityCenter;
        return delta.x * delta.x / 6.25f + delta.y * delta.y / 2.44140625f <= 1f;
    }
    public void OnGravityCollapse(Vector2 center)
    {
        var captured = new List<ArcaneProjectile>();
        foreach (var shot in shots) if (shot != null && shot.IsCaptured) captured.Add(shot);
        Release(gravityRing); gravityRing = null;
        if (captured.Count == 0) return;
        Impact("GravityAmmoRelease", center, () => {
            for (int i = 0; i < captured.Count; i++)
                if (captured[i] != null && captured[i].gameObject.activeSelf && captured[i].IsCaptured)
                {
                    Vector2 outward = (Vector2)captured[i].transform.position - center;
                    if (outward.sqrMagnitude < 0.001f) outward = Quaternion.Euler(0, 0, 360f * i / captured.Count) * Vector2.right;
                    captured[i].LaunchFromWell(outward);
                }
        });
    }
    public bool CreateSteam(Vector2 position)
    {
        if (!CombatActive || Time.time < nextSteam || steam.Count + formingSteam >= 2) return false;
        nextSteam = Time.time + 1.5f; formingSteam++;
        Impact("SteamForm", position, () => { formingSteam--; StartCoroutine(Steam(position)); });
        return true;
    }
    private IEnumerator Steam(Vector2 position)
    {
        steam.Add(position); var field = Loop("SteamField", position);
        float age = 0f;
        while (age < 3f) { if (CombatActive) age += Time.deltaTime; yield return null; }
        steam.Remove(position); Release(field);
        if (CombatActive) Skills.PlayEffect("SteamFade", position);
    }
    public float SteamMultiplier(Vector2 point)
    {
        if (!CombatActive) return 1f;
        foreach (var center in steam)
        {
            Vector2 d = point - center;
            if (d.x * d.x / 6.25f + d.y * d.y / 2.25f <= 1f) return 0.45f;
        }
        return 1f;
    }
    private VongAmEffect Loop(string name, Vector3 position, Transform follow = null, Vector3 offset = default)
    {
        var effect = Skills.PlayEffect(name, position, null, follow, offset); if (effect != null) loops.Add(effect); return effect;
    }
    private void Release(VongAmEffect effect) { if (effect == null) return; loops.Remove(effect); effect.Release(); }
    private void ReleasePins(Pins pin) { foreach (var effect in pin.effects) Release(effect); pin.effects.Clear(); }
    private void Impact(string name, Vector2 position, Action action, Transform follow = null)
    {
        Action guarded = () => { if (CombatActive) action(); };
        if (Skills.PlayEffect(name, position, guarded, follow) == null) StartCoroutine(After(Skills.vfx.Get(name).impactDelay, guarded));
    }
    private IEnumerator After(float seconds, Action action)
    {
        float age = 0f; while (age < seconds) { if (CombatActive) age += Time.deltaTime; yield return null; }
        if (CombatActive) action();
    }
    private void Clear()
    {
        StopAllCoroutines();
        foreach (var shot in new List<ArcaneProjectile>(shots)) if (shot != null) shot.Release(); shots.Clear();
        foreach (var effect in loops) if (effect != null) effect.Release(); loops.Clear(); pins.Clear(); steam.Clear();
        gravityRing = null; circuits = formingSteam = 0;
    }
    private void OnDisable() { Clear(); if (Instance == this) Instance = null; }
    private void OnDestroy() { if (game != null) game.StateChanged -= OnState; }
}
