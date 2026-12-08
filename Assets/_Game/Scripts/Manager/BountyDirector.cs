using System;
using UnityEngine;

public enum BountyPhase { Idle, Warning, Hunting, Cache, Resolved }

// Optional run objectives. Uses gameplay time; never prevents the boss or victory.
public class BountyDirector : MonoBehaviour
{
    [Serializable] public class Hunt
    {
        public string title, poolTag;
        public float startsAt, duration = 30f;
        public int experience = 60, health = 10, mana = 20;
    }
    public Hunt[] hunts;
    public Sprite chestClosed, chestOpen;
    public Material chestMaterial;
    private GameManager game;
    private PlayerManager player;
    private PlayerHealth health;
    private EliteEnemy target;
    private SpriteRenderer chest;
    private CombatTelegraph warning, cacheRing;
    private Hunt current;
    private int nextHunt;
    private float deadline;
    private Vector2 location;
    private bool claimed;
    public BountyPhase Phase { get; private set; }
    public int CompletedHunts { get; private set; }
    public int CachesClaimed { get; private set; }
    public int TotalHunts => hunts != null ? hunts.Length : 0;
    public EliteEnemy Target => target;
    public string Title => current != null ? current.title : "";
    public string Message { get; private set; }
    public float Remaining => game != null ? Mathf.Max(0f, deadline - game.ElapsedTime) : 0f;
    public bool HasLocation => Phase == BountyPhase.Warning || Phase == BountyPhase.Hunting || Phase == BountyPhase.Cache;
    public Vector2 Location => target != null ? (Vector2)target.transform.position : location;
    public float Distance => player != null ? Vector2.Distance(player.transform.position, Location) : 0f;
    public bool CanClaim => Phase == BountyPhase.Cache && !claimed && Distance <= 1.6f;
    public string RewardLabel => current != null ? $"{current.experience} XP  +{current.health} HP  +{current.mana} MANA" : "";

    private void Start()
    {
        game = GetComponent<GameManager>();
        player = FindFirstObjectByType<PlayerManager>(); health = player != null ? player.GetComponent<PlayerHealth>() : null;
        warning = new CombatTelegraph(transform); cacheRing = new CombatTelegraph(transform);
        var obj = new GameObject("Bounty supply cache", typeof(SpriteRenderer)); obj.transform.SetParent(transform, false);
        chest = obj.GetComponent<SpriteRenderer>(); chest.sprite = chestClosed; chest.sharedMaterial = chestMaterial;
        chest.sortingLayerName = "Gun"; chest.sortingOrder = 30;
        if (chestClosed != null) obj.transform.localScale = Vector3.one * (0.9f / Mathf.Max(0.01f, chestClosed.bounds.size.x));
        obj.SetActive(false);
        if (game != null) game.StateChanged += OnState;
    }
    private void Update()
    {
        if (!GameManager.AllowsGameplay || game == null || player == null || health == null || health.IsDead) return;
        if (game.ElapsedTime >= game.SurvivalDuration) { CancelActive(); Phase = BountyPhase.Idle; return; }
        float now = game.ElapsedTime;
        switch (Phase)
        {
            case BountyPhase.Idle:
                if (hunts != null && nextHunt < hunts.Length && now >= hunts[nextHunt].startsAt) Begin(hunts[nextHunt++]);
                break;
            case BountyPhase.Warning:
                warning.Circle(location, 1.1f, 1f - Remaining / 3f, new Color(1f, 0.75f, 0.2f));
                if (now >= deadline) SpawnTarget();
                break;
            case BountyPhase.Hunting:
                if (target == null || !target.gameObject.activeInHierarchy)
                    Resolve("THE HUNT ENDED", 4f);
                else if (now >= deadline) { CancelTarget(); Resolve("TARGET ESCAPED - SURVIVAL CONTINUES", 4f); }
                break;
            case BountyPhase.Cache:
                cacheRing.Circle(location, 0.75f, (Mathf.Sin(now * 4f) + 1f) * 0.5f, new Color(0.5f, 1f, 0.65f));
                if (now >= deadline) { HideCache(); Resolve("SUPPLIES EXPIRED", 4f); }
                else if (CanClaim && Input.GetKeyDown(KeyCode.E)) Claim();
                break;
            case BountyPhase.Resolved:
                if (now >= deadline) { HideCache(); Phase = BountyPhase.Idle; }
                break;
        }
    }
    private void Begin(Hunt hunt)
    {
        current = hunt; claimed = false;
        // A fixed warning position lets the player choose to approach or keep moving.
        Vector2 direction = UnityEngine.Random.insideUnitCircle.normalized;
        if (direction.sqrMagnitude < 0.1f) direction = Vector2.up;
        location = (Vector2)player.transform.position + direction * 6f;
        deadline = game.ElapsedTime + 3f; Phase = BountyPhase.Warning;
    }
    private void SpawnTarget()
    {
        warning.Hide();
        var obj = ObjectPooler.Instance != null ? ObjectPooler.Instance.GetFromPool(current.poolTag, location, Quaternion.identity) : null;
        target = obj != null ? obj.GetComponent<EliteEnemy>() : null;
        if (target == null) { if (obj != null) obj.SetActive(false); Resolve("HUNT UNAVAILABLE - SURVIVAL CONTINUES", 4f); return; }
        target.SetTarget(player.transform); target.Defeated += TargetDefeated;
        deadline = game.ElapsedTime + current.duration; Phase = BountyPhase.Hunting;
    }
    private void TargetDefeated(EliteEnemy defeated)
    {
        if (Phase != BountyPhase.Hunting || defeated != target || !GameManager.AllowsGameplay) return;
        target.Defeated -= TargetDefeated; target = null;
        if (game.ElapsedTime >= deadline) { Resolve("TARGET DEFEATED TOO LATE", 4f); return; }
        CompletedHunts++; location = defeated.transform.position;
        Phase = BountyPhase.Cache; deadline = Mathf.Min(game.ElapsedTime + 20f, game.SurvivalDuration - 5f);
        chest.sprite = chestClosed; chest.transform.position = (Vector3)location + Vector3.up * 0.18f;
        chest.gameObject.SetActive(true);
    }
    public void Claim()
    {
        if (!GameManager.AllowsGameplay || health == null || health.IsDead || !CanClaim) return;
        claimed = true; CachesClaimed++;
        int restoredHealth = health.Heal(current.health);
        player.GetComponent<UltimateController>()?.AddMana(current.mana);
        chest.sprite = chestOpen; cacheRing.Hide();
        Resolve($"SUPPLIES CLAIMED: {current.experience} XP  +{restoredHealth} HP", 4f);
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.gemCollectSFX);
        // XP can open the level-up panel: finish the claim before publishing it.
        ExperienceManager.Instance?.AddExperience(current.experience);
    }
    private void Resolve(string message, float seconds)
    {
        warning.Hide(); Message = message; Phase = BountyPhase.Resolved; deadline = game.ElapsedTime + seconds;
    }
    private void CancelTarget()
    {
        if (target == null) return;
        target.Defeated -= TargetDefeated; target.gameObject.SetActive(false); target = null;
    }
    private void HideCache() { cacheRing?.Hide(); if (chest != null) chest.gameObject.SetActive(false); }
    private void CancelActive() { warning?.Hide(); CancelTarget(); HideCache(); }
    private void OnState(RunState state) { if (state == RunState.Ending || state == RunState.Ended) { CancelActive(); Phase = BountyPhase.Idle; } }
    private void OnDisable() { CancelActive(); Phase = BountyPhase.Idle; }
    private void OnDestroy() { if (game != null) game.StateChanged -= OnState; }
}
