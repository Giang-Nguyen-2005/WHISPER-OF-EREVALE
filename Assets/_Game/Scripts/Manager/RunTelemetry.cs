using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Collects balance numbers for one run (damage dealt/taken, level at boss, boss fight
/// length) through existing events, shows them on the results page and appends one JSON
/// line per finished run to balance-log.jsonl in persistentDataPath. Tuning the stage
/// multipliers then starts from recorded runs instead of guesses.
/// </summary>
[RequireComponent(typeof(GameManager))]
public class RunTelemetry : MonoBehaviour
{
    [Serializable]
    public class Record
    {
        public string utc, stage;
        public int awakenUses, awakenShots, echoDetonations;
        public bool won;
        public float seconds, bossFightSeconds = -1f;
        public int kills, level, levelAtBoss = -1, damageDealt, damageTaken, hitsTaken, lowestHealth = -1, maxHealth;
        public float enemyHealthMultiplier = 1f, enemyDamageMultiplier = 1f, spawnIntervalMultiplier = 1f;
    }

    public const string LogFileName = "balance-log.jsonl";
    public static string LogPath => Path.Combine(Application.persistentDataPath, LogFileName);

    private GameManager game;
    private float bossStartedAt = -1f, bossEndedAt = -1f;
    private bool logged;

    public int DamageDealt { get; private set; }
    public int DamageTaken { get; private set; }
    public int HitsTaken { get; private set; }
    public int LevelAtBoss { get; private set; } = -1;
    public int LowestHealth { get; private set; } = -1;
    public int MaxHealthSeen { get; private set; }
    public int Level => ExperienceManager.Instance != null ? ExperienceManager.Instance.currentLevel : 1;
    public bool ReachedBoss => bossStartedAt >= 0f;
    public float BossFightSeconds => !ReachedBoss ? -1f : (bossEndedAt >= 0f ? bossEndedAt : game.ElapsedTime) - bossStartedAt;

    private void Awake() => game = GetComponent<GameManager>();

    private void OnEnable()
    {
        EnemyBase.Damaged += OnEnemyDamaged;
        PlayerEvents.OnDamageTaken += OnPlayerDamaged;
        PlayerEvents.OnHealthChanged += OnHealthChanged;
        if (game != null) game.StateChanged += OnStateChanged;
    }

    private void OnDisable()
    {
        EnemyBase.Damaged -= OnEnemyDamaged;
        PlayerEvents.OnDamageTaken -= OnPlayerDamaged;
        PlayerEvents.OnHealthChanged -= OnHealthChanged;
        if (game != null) game.StateChanged -= OnStateChanged;
    }

    private void Update()
    {
        if (!ReachedBoss && game.ActiveBoss != null)
        {
            bossStartedAt = game.ElapsedTime;
            LevelAtBoss = Level;
        }
    }

    private void OnEnemyDamaged(int amount) { if (game.State == RunState.Playing) DamageDealt += amount; }

    private void OnPlayerDamaged(int amount)
    {
        if (amount <= 0) return;
        DamageTaken += amount;
        HitsTaken++;
    }

    private void OnHealthChanged(int current, int max)
    {
        MaxHealthSeen = Mathf.Max(MaxHealthSeen, max);
        if (game.State == RunState.Playing && (LowestHealth < 0 || current < LowestHealth)) LowestHealth = current;
    }

    private void OnStateChanged(RunState state)
    {
        if (state == RunState.Ending && ReachedBoss && bossEndedAt < 0f) bossEndedAt = game.ElapsedTime;
        if (state != RunState.Ended || logged) return;
        if (ReachedBoss && bossEndedAt < 0f) bossEndedAt = game.ElapsedTime;
        logged = true;
        if (!PlayerProfile.DryRun) Append(BuildRecord()); // Captures and tests must not skew the balance data.
    }

    public Record BuildRecord()
    {
        var stage = GetComponent<StageRun>();
        var player = FindFirstObjectByType<PlayerManager>(FindObjectsInactive.Include);
        var ultimate = player != null ? player.GetComponent<UltimateController>() : null;
        var echo = player != null ? player.GetComponent<VongAmCombat>() : null;
        return new Record
        {
            awakenUses = ultimate != null ? ultimate.Activations : 0,
            awakenShots = ultimate != null ? ultimate.ShotsFired : 0,
            echoDetonations = echo != null ? echo.Detonations : 0,
            utc = DateTime.UtcNow.ToString("o"),
            stage = stage != null && stage.campaign != null ? stage.Stage.id : UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
            won = game.HasWon,
            seconds = Mathf.Round(game.ElapsedTime * 10f) / 10f,
            kills = game.KillCount,
            level = Level,
            levelAtBoss = LevelAtBoss,
            bossFightSeconds = ReachedBoss ? Mathf.Round(BossFightSeconds * 10f) / 10f : -1f,
            damageDealt = DamageDealt,
            damageTaken = DamageTaken,
            hitsTaken = HitsTaken,
            lowestHealth = LowestHealth,
            maxHealth = MaxHealthSeen,
            enemyHealthMultiplier = StageDifficulty.HealthMultiplier,
            enemyDamageMultiplier = StageDifficulty.DamageMultiplier,
            spawnIntervalMultiplier = StageDifficulty.SpawnIntervalMultiplier
        };
    }

    private static void Append(Record record)
    {
        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.AppendAllText(LogPath, JsonUtility.ToJson(record) + "\n");
        }
        catch (Exception error) { Debug.LogWarning("Balance log could not be written: " + error.Message); }
    }
}
