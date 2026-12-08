using System;
using UnityEngine;
using Random = UnityEngine.Random;

public class EnemySpawner : MonoBehaviour
{
    [Serializable] public class EnemyMix { public string tag; [Min(0f)] public float weight = 1f; }
    [Serializable] public class Stage
    {
        public string title;
        public float startsAt;
        public float interval = 1f;
        public int batch = 1, maxAlive = 20;
        public EnemyMix[] mix;
    }
    [SerializeField] private string[] enemyTags;
    [SerializeField, Min(0.1f)] private float spawnInterval = 2f;
    [SerializeField, Min(0.1f)] private float finalSpawnInterval = 0.35f;
    [SerializeField, Min(1)] private int maxAlive = 80;
    [SerializeField] private float minDistance = 8f;
    [SerializeField] private float maxDistance = 12f;
    [SerializeField] private Transform player;
    private float spawnTimer;
    [SerializeField] private bool useEncounterTimeline;
    [SerializeField] private Stage[] stages;
    [SerializeField] private string bossPoolTag = "Boss_MireWarden";
    [SerializeField] private Vector2 bossSpawnOffset = new Vector2(0f, 5.5f);
    private int currentStage = -1;
    private bool bossSpawned;
    private float bossAddTimer;
    public bool UsesEncounterTimeline => useEncounterTimeline;
    public void SetBossTag(string tag) => bossPoolTag = tag;
    public void SetBossSpawnOffset(Vector2 offset) => bossSpawnOffset = offset;
    public float CurrentInterval => useEncounterTimeline && CurrentStage != null ? CurrentStage.interval : Mathf.Lerp(spawnInterval, finalSpawnInterval,
        GameManager.Instance != null ? GameManager.Instance.Progress : 0f);
    private Stage CurrentStage
    {
        get
        {
            if (stages == null || stages.Length == 0) return null;
            float elapsed = GameManager.Instance != null ? GameManager.Instance.ElapsedTime : 0f;
            Stage selected = stages[0];
            foreach (Stage stage in stages) if (stage != null && elapsed >= stage.startsAt) selected = stage;
            return selected;
        }
    }
    public string StageTitle => bossSpawned ? "THE MIRE WARDEN" : CurrentStage != null ? CurrentStage.title : "SURVIVE";
    public void ConfigureEncounter(Transform target, string[] regularTags, Stage[] timeline)
    {
        player = target; enemyTags = regularTags; stages = timeline; useEncounterTimeline = true;
        minDistance = 9f; maxDistance = 12f;
    }
    private void Update()
    {
        if (!GameManager.AllowsGameplay || player == null || enemyTags == null || enemyTags.Length == 0 || ObjectPooler.Instance == null) return;
        if (useEncounterTimeline) { UpdateEncounter(); return; }
        spawnTimer += Time.deltaTime;
        if (spawnTimer < Mathf.Max(0.1f, CurrentInterval)) return;
        spawnTimer = 0f;
        int alive = 0;
        foreach (string tag in enemyTags) alive += ObjectPooler.Instance.GetActiveCount(tag);
        if (alive >= maxAlive) return;
        float angle = Random.Range(0f, Mathf.PI * 2f);
        float distance = Random.Range(minDistance, maxDistance);
        Vector2 position = (Vector2)player.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
        GameObject obj = ObjectPooler.Instance.GetFromPool(enemyTags[Random.Range(0, enemyTags.Length)], position, Quaternion.identity);
        if (obj != null && obj.TryGetComponent(out EnemyBase enemy)) enemy.SetTarget(player);
    }
    private void UpdateEncounter()
    {
        var game = GameManager.Instance;
        if (game == null) return;
        if (game.RequiresBossVictory && game.ElapsedTime >= game.SurvivalDuration)
        {
            if (!bossSpawned)
            {
                var obj = ObjectPooler.Instance.GetFromPool(bossPoolTag, player.position + (Vector3)bossSpawnOffset, Quaternion.identity);
                var boss = obj != null ? obj.GetComponent<BossEnemy>() : null;
                if (boss == null) return;
                if (!game.RegisterBoss(boss)) { obj.SetActive(false); return; }
                boss.SetTarget(player); bossSpawned = true; spawnTimer = 0f;
            }
            if (game.ActiveBoss != null && game.ActiveBoss.IsEnraged && !game.ActiveBoss.IsDead)
            {
                bossAddTimer += Time.deltaTime;
                if (bossAddTimer >= 8f)
                {
                    bossAddTimer = 0f;
                    int alive = CountAlive();
                    for (int i = 0; i < 2 && alive < 8; i++) if (SpawnRegular(enemyTags[i % enemyTags.Length])) alive++;
                }
            }
            return;
        }
        Stage stage = CurrentStage;
        if (stage == null) return;
        int index = Array.IndexOf(stages, stage);
        if (index != currentStage) { currentStage = index; spawnTimer = 0f; }
        // The last stage gives the player time to finish enemies and collect gems.
        if (stage.batch <= 0 || stage.mix == null || stage.mix.Length == 0) return;
        spawnTimer += Time.deltaTime;
        if (spawnTimer < Mathf.Max(0.1f, stage.interval)) return;
        spawnTimer = 0f;
        int count = CountAlive();
        for (int i = 0; i < stage.batch && count < stage.maxAlive; i++) if (SpawnRegular(Pick(stage.mix))) count++;
    }
    private int CountAlive()
    {
        int count = 0;
        foreach (string tag in enemyTags) count += ObjectPooler.Instance.GetActiveCount(tag);
        return count;
    }
    private static string Pick(EnemyMix[] mix)
    {
        float total = 0f;
        foreach (var item in mix) total += Mathf.Max(0f, item.weight);
        float roll = UnityEngine.Random.value * total;
        foreach (var item in mix) { roll -= Mathf.Max(0f, item.weight); if (roll <= 0f) return item.tag; }
        return mix[mix.Length - 1].tag;
    }
    private bool SpawnRegular(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return false;
        float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
        float distance = UnityEngine.Random.Range(minDistance, maxDistance);
        Vector2 position = (Vector2)player.position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * distance;
        GameObject obj = ObjectPooler.Instance.GetFromPool(tag, position, Quaternion.identity);
        if (obj == null) return false;
        if (obj.TryGetComponent(out EnemyBase enemy)) enemy.SetTarget(player);
        return true;
    }
}
