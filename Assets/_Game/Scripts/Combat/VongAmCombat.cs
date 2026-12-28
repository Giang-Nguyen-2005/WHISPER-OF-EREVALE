using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(PlayerManager), typeof(PlayerHealth))]
public class VongAmCombat : MonoBehaviour
{
    [Header("Mark and burst")]
    [SerializeField, Min(0.1f)] private float markDuration = 4f;
    [SerializeField, Min(0.1f)] private float burstRadius = 1.25f;
    [SerializeField, Min(0)] private int burstDamage = 35;
    [SerializeField] private LayerMask enemyLayer;
    [SerializeField, Min(0f)] private float impactDelay = 2f / 24f;

    [Header("Guard reward")]
    [SerializeField, Min(0.1f)] private float guardDuration = 0.75f;
    [SerializeField, Min(0.1f)] private float guardCooldown = 3f;
    [SerializeField] private Vector3 guardOffset = new Vector3(0f, 0.2f, 0f);

    [Header("Pool tags")]
    [SerializeField] private string markTag = "VongAmMark";
    [SerializeField] private string burstTag = "VongAmBurst";
    [SerializeField] private string guardTag = "VongAmGuard";
    [SerializeField] private string guardBreakTag = "VongAmGuardBreak";

    private readonly List<ResonanceMark> marks = new List<ResonanceMark>();
    private readonly Collider2D[] hitBuffer = new Collider2D[128];
    private readonly HashSet<EnemyBase> hitEnemies = new HashSet<EnemyBase>();
    private PlayerManager player;
    private PlayerHealth health;
    private GameManager game;
    private VongAmEffect guardVisual;
    private float guardLeft, cooldownLeft;
    public static bool IsResolvingBurst { get; private set; }
    public bool IsGuardActive => guardLeft > 0f;
    public float GuardRemaining => guardLeft;
    public float GuardCooldownRemaining => cooldownLeft;
    public int MarkedEnemyCount => marks.Count;
    public float BurstRadius => burstRadius;
    public int Detonations { get; private set; }

    private void Awake()
    {
        player = GetComponent<PlayerManager>();
        health = GetComponent<PlayerHealth>();
    }
    private void Start()
    {
        game = GameManager.Instance;
        if (game != null) game.StateChanged += OnRunStateChanged;
    }
    private void OnDisable()
    {
        if (game != null) game.StateChanged -= OnRunStateChanged;
        ClearRunState();
    }
    private void OnRunStateChanged(RunState state)
    {
        if (state == RunState.Ending || state == RunState.Ended) ClearRunState();
    }
    private void Update()
    {
        if (!GameManager.AllowsGameplay) return;
        cooldownLeft = Mathf.Max(0f, cooldownLeft - Time.deltaTime);
        guardLeft = Mathf.Max(0f, guardLeft - Time.deltaTime);
        if (guardLeft == 0f && guardVisual != null)
        {
            guardVisual.Release();
            guardVisual = null;
        }
    }

    public void ApplyMark(EnemyBase enemy)
    {
        if (!isActiveAndEnabled || !GameManager.AllowsGameplay || enemy == null || enemy.IsDead || health.IsDead) return;
        var mark = enemy.GetComponent<ResonanceMark>();
        if (mark == null) mark = enemy.gameObject.AddComponent<ResonanceMark>();
        mark.Apply(this, markDuration);
    }

    public bool TryDetonate(EnemyBase enemy)
    {
        if (!isActiveAndEnabled || !GameManager.AllowsGameplay || enemy == null || enemy.IsDead || health.IsDead) return false;
        var mark = enemy.GetComponent<ResonanceMark>();
        if (mark == null || !mark.Consume(this)) return false;
        Detonations++;
        AudioManager.Play(GameSound.EchoBurst);
        if (player.anim.Fx != null) player.anim.Fx.DetonationFlash(enemy);
        Vector3 position = enemy.transform.position;
        VongAmEffect effect = SpawnEffect(burstTag, position);
        if (effect != null) effect.Play(() => ResolveBurst(position));
        else StartCoroutine(BurstWithoutVisual(position));
        return true;
    }

    private IEnumerator BurstWithoutVisual(Vector3 position)
    {
        // A full visual pool must never remove gameplay damage or the guard reward.
        yield return new WaitForSeconds(impactDelay);
        ResolveBurst(position);
    }

    private void ResolveBurst(Vector3 position)
    {
        if (this == null || !isActiveAndEnabled || !GameManager.AllowsGameplay || health.IsDead) return;
        var filter = new ContactFilter2D();
        filter.SetLayerMask(enemyLayer);
        filter.useTriggers = true;
        int count = Physics2D.OverlapCircle(position, burstRadius, filter, hitBuffer);
        hitEnemies.Clear();
        int damage = player.combat.ScaleDamage(burstDamage);
        int hitCount = 0;
        IsResolvingBurst = true;
        try
        {
            for (int i = 0; i < count; i++)
            {
                EnemyBase target = hitBuffer[i].GetComponentInParent<EnemyBase>();
                if (target != null && !target.IsDead && hitEnemies.Add(target))
                {
                    target.TakeDamage(damage);
                    hitCount++;
                }
                hitBuffer[i] = null;
            }
        }
        finally
        {
            IsResolvingBurst = false;
        }
        if (hitCount > 0)
        {
            CombatJuiceSystem.TriggerHitstop(0.032f);
            CombatJuiceSystem.ShowCallout(position + Vector3.up * 0.85f, GameLocalization.IsVietnamese ? "VỌNG ÂM!" : "ECHO!", new Color(0.52f, 0.96f, 1f));
        }
        GrantGuard();
    }

    private void GrantGuard()
    {
        // A burst can kill the boss and end the run before this callback returns.
        if (!GameManager.AllowsGameplay || health.IsDead || cooldownLeft > 0f) return;
        guardLeft = guardDuration;
        cooldownLeft = guardCooldown;
        if (guardVisual != null) guardVisual.Release();
        guardVisual = SpawnEffect(guardTag, transform.position + guardOffset);
        if (guardVisual != null) guardVisual.Play(null, transform, guardOffset);
    }

    public bool TryBlockDamage()
    {
        if (!GameManager.AllowsGameplay || !IsGuardActive) return false;
        guardLeft = 0f;
        if (guardVisual != null) guardVisual.Release();
        guardVisual = null;
        var broken = SpawnEffect(guardBreakTag, transform.position + guardOffset);
        if (broken != null) broken.Play(null, transform, guardOffset);
        return true;
    }

    public VongAmEffect PlayMark(Transform target, Vector3 offset)
    {
        var effect = SpawnEffect(markTag, target.position + offset);
        if (effect != null) effect.Play(null, target, offset);
        return effect;
    }

    private static VongAmEffect SpawnEffect(string tag, Vector3 position)
    {
        if (ObjectPooler.Instance == null) return null;
        GameObject obj = ObjectPooler.Instance.GetFromPool(tag, position, Quaternion.identity);
        return obj != null ? obj.GetComponent<VongAmEffect>() : null;
    }

    public void RegisterMark(ResonanceMark mark) { if (!marks.Contains(mark)) marks.Add(mark); }
    public void ForgetMark(ResonanceMark mark) => marks.Remove(mark);

    private void ClearRunState()
    {
        StopAllCoroutines();
        while (marks.Count > 0)
        {
            var mark = marks[marks.Count - 1];
            if (mark != null) mark.Clear();
            else marks.RemoveAt(marks.Count - 1);
        }
        guardLeft = cooldownLeft = 0f;
        if (guardVisual != null) guardVisual.Release();
        guardVisual = null;
    }
}
