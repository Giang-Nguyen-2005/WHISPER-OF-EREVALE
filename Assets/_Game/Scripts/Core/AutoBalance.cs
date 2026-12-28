using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Development-only balance probe. Only active when the player is launched with
/// "-autobalance &lt;runs&gt; [-autostage &lt;scene&gt;] [-balancelabel &lt;name&gt;] [-balanceseed &lt;first&gt;] [-balanceshop &lt;rank&gt;] [-balanceout &lt;folder&gt;]":
/// a simple bot plays the stage with a clean profile (or a set shop rank) and writes one JSON line per run, then quits.
/// It walks away from near enemies while circling, picks up gems when nothing is near, dashes out when
/// surrounded or through marked groups, uses Awakening when it is full and picks random cards.
/// It never heals, never skips the timer and does not read attack warnings, so it plays worse than a careful
/// human in boss fights. Use it to compare two sets of numbers, not to predict a real win rate.
/// Every frame advances exactly 1/60 s of game time, however fast it renders, so physics match normal play.
/// The save file is never touched (PlayerProfile.DryRun).
/// </summary>
[DefaultExecutionOrder(-90)] // After InputHandler, so the bot's movement replaces the keyboard's.
public class AutoBalance : MonoBehaviour
{
    [Serializable]
    public class Result
    {
        public string label, stage, outcome;
        public int seed;
        public float seconds;
        public int[] hpLostPer30s, levelPer30s;
        public int hpLostFirst60s, hpLostTotal;
        public float firstLevelUpAt = -1f;
        public int kills, picks, picksAtBoss = -1;
        public int awakenUses, awakenShots, echoDetonations;
        public float bossFightSeconds = -1f;
        public int peakEnemies, gemsLeftAtEnd;
        public int linesOwned, linesAtFive;
        public string build;
        public float frameMsP95;
    }

    private const float StepSeconds = 1f / 60f, ThinkSeconds = 0.15f, TimeLimit = 420f;
    private const float ThreatRadius = 3f, SafeRadius = 2.4f, GemRadius = 9f, CrowdRadius = 1.6f, DashReach = 3.5f;

    private int runs = 10, firstSeed = 1000;
    private string scene = "Stage_MireFen", label = "run", folder;

    private GameManager game;
    private PlayerManager player;
    private UltimateController ultimate;
    private LayerMask enemyLayer;
    private readonly EnemyQuery query = new EnemyQuery();
    private readonly Collider2D[] gemHits = new Collider2D[256];
    private System.Random dice;
    private Vector2 move;
    private float nextThink, nextCount, circle;
    private int cardDelay;

    private Result result;
    private readonly List<int> hpLost = new List<int>(), levels = new List<int>();
    private readonly List<float> frameMs = new List<float>();
    private float lastFrameAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        string[] args = Environment.GetCommandLineArgs();
        if (Array.IndexOf(args, "-autobalance") < 0) return;
        string Value(string name, string fallback)
        {
            int at = Array.IndexOf(args, name);
            return at >= 0 && at + 1 < args.Length && !args[at + 1].StartsWith("-") ? args[at + 1] : fallback;
        }
        PlayerProfile.DryRun = true;
        PlayerProfile.SimpleControlsOverride = true;
        // A clean shop unless "-balanceshop <rank>" asks for every upgrade at one rank; in memory only.
        int.TryParse(Value("-balanceshop", "0"), out int shop);
        var profile = PlayerProfile.Current;
        profile.vitality = profile.gemReach = profile.startingMana = profile.damage = profile.reloadSpeed = profile.quickstep = shop;
        Application.runInBackground = true;
        QualitySettings.vSyncCount = 0;
        Application.targetFrameRate = -1;
        var go = new GameObject("AutoBalance");
        DontDestroyOnLoad(go);
        var bot = go.AddComponent<AutoBalance>();
        int.TryParse(Value("-autobalance", "10"), out bot.runs);
        int.TryParse(Value("-balanceseed", "1000"), out bot.firstSeed);
        bot.scene = Value("-autostage", bot.scene);
        bot.label = Value("-balancelabel", bot.label);
        bot.folder = Value("-balanceout", Path.Combine(Application.persistentDataPath, "balance"));
        Directory.CreateDirectory(bot.folder);
    }

    private void OnEnable()
    {
        PlayerEvents.OnDamageTaken += CountDamage;
        PlayerEvents.OnLevelUp += CountLevel;
    }
    private void OnDisable()
    {
        PlayerEvents.OnDamageTaken -= CountDamage;
        PlayerEvents.OnLevelUp -= CountLevel;
    }

    private IEnumerator Start()
    {
        AudioListener.volume = 0f;
        yield return null;
        for (int run = 0; run < runs; run++)
        {
            yield return Play(firstSeed + run);
            Time.captureDeltaTime = 0f;
        }
        Application.Quit();
    }

    private IEnumerator Play(int seed)
    {
        game = null; player = null;
        result = new Result { label = label, stage = scene, seed = seed };
        hpLost.Clear(); levels.Clear(); frameMs.Clear();
        dice = new System.Random(seed);
        move = Vector2.zero; nextThink = nextCount = 0f; cardDelay = 0;
        circle = dice.Next(2) == 0 ? 1f : -1f;
        Time.captureDeltaTime = StepSeconds;
        UnityEngine.Random.InitState(seed);
        SceneManager.LoadScene(scene);
        yield return null;
        while (GameManager.Instance == null || GameManager.Instance.State == RunState.Ready) yield return null;
        player = FindFirstObjectByType<PlayerManager>();
        ultimate = player.GetComponent<UltimateController>();
        enemyLayer = player.GetComponent<ElementalSkills>().enemyLayer;
        lastFrameAt = Time.realtimeSinceStartup;
        game = GameManager.Instance;
        while (game.State != RunState.Ended && game.ElapsedTime < TimeLimit) yield return null;

        var telemetry = game.GetComponent<RunTelemetry>();
        result.outcome = game.State != RunState.Ended ? "timeout" : game.HasWon ? "won" : telemetry.ReachedBoss ? "lost_to_boss" : "lost_before_boss";
        result.seconds = Mathf.Round(game.ElapsedTime * 10f) / 10f;
        result.kills = game.KillCount;
        var combat = telemetry.BuildRecord();
        result.awakenUses = combat.awakenUses;
        result.awakenShots = combat.awakenShots;
        result.echoDetonations = combat.echoDetonations;
        result.bossFightSeconds = telemetry.ReachedBoss ? Mathf.Round(telemetry.BossFightSeconds * 10f) / 10f : -1f;
        result.hpLostPer30s = hpLost.ToArray();
        result.levelPer30s = levels.ToArray();
        for (int i = 0; i < hpLost.Count; i++) { result.hpLostTotal += hpLost[i]; if (i < 2) result.hpLostFirst60s += hpLost[i]; }
        var build = new List<string>();
        foreach (var pair in FindFirstObjectByType<LevelUpManager>().OwnedLevels)
        {
            build.Add(pair.Key + ":" + pair.Value);
            if (!pair.Key.StartsWith("ammo_")) result.linesOwned++;
            if (pair.Value >= 5) result.linesAtFive++;
        }
        result.build = string.Join(" ", build);
        result.gemsLeftAtEnd = ObjectPooler.Instance != null ? ObjectPooler.Instance.GetActiveCount("ExpGem") : 0;
        frameMs.Sort();
        if (frameMs.Count > 0) result.frameMsP95 = Mathf.Round(frameMs[Mathf.Min(frameMs.Count - 1, (int)(frameMs.Count * 0.95f))] * 100f) / 100f;
        game = null;
        File.AppendAllText(Path.Combine(folder, label + ".jsonl"), JsonUtility.ToJson(result) + "\n");
    }

    private void CountDamage(int amount)
    {
        if (game == null) return;
        int slot = Mathf.FloorToInt(game.ElapsedTime / 30f);
        while (hpLost.Count <= slot) hpLost.Add(0);
        hpLost[slot] += amount;
    }
    private void CountLevel(int level)
    {
        if (result != null && level == 2 && result.firstLevelUpAt < 0f && GameManager.Instance != null)
            result.firstLevelUpAt = Mathf.Round(GameManager.Instance.ElapsedTime * 10f) / 10f;
    }

    private void Update()
    {
        if (game == null || player == null) return;
        float now = Time.realtimeSinceStartup;
        if (game.State == RunState.Playing) frameMs.Add((now - lastFrameAt) * 1000f);
        lastFrameAt = now;
        if (game.State == RunState.Upgrading) { PickCard(); return; }
        if (game.State != RunState.Playing) return;
        cardDelay = 0;

        while (hpLost.Count <= Mathf.FloorToInt(game.ElapsedTime / 30f)) hpLost.Add(0);
        while (levels.Count < Mathf.FloorToInt(game.ElapsedTime / 30f)) levels.Add(ExperienceManager.Instance.currentLevel);
        if (result.picksAtBoss < 0 && game.ActiveBoss != null) result.picksAtBoss = result.picks;
        if (game.ElapsedTime >= nextCount)
        {
            nextCount = game.ElapsedTime + 0.5f;
            int alive = 0;
            foreach (var enemy in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None)) if (!enemy.IsDead) alive++;
            result.peakEnemies = Mathf.Max(result.peakEnemies, alive);
        }
        if (game.ElapsedTime >= nextThink) { nextThink = game.ElapsedTime + ThinkSeconds; Think(); }
        player.inputHandler.moveInput = move;
    }

    private void PickCard()
    {
        if (++cardDelay < 5) return; // A new panel ignores clicks in the frame of the last choice.
        cardDelay = 0;
        var cards = FindObjectsByType<UpgradeUI>(FindObjectsSortMode.InstanceID);
        if (cards.Length == 0) return;
        cards[dice.Next(cards.Length)].OnClickUpgrade();
        result.picks++;
    }

    private void Think()
    {
        Vector2 here = player.transform.position;
        Vector2 away = Vector2.zero;
        float nearest = float.MaxValue;
        int crowd = 0;
        var enemies = query.Find(here, 5f, enemyLayer);
        foreach (EnemyBase enemy in enemies)
        {
            Vector2 offset = here - (Vector2)enemy.transform.position;
            // Big bodies need more room.
            float distance = Mathf.Max(0.05f, offset.magnitude - (enemy is BossEnemy ? 1.2f : 0f));
            nearest = Mathf.Min(nearest, distance);
            if (distance < CrowdRadius) crowd++;
            if (distance < ThreatRadius) away += offset.normalized / (distance * distance);
        }

        if (ultimate != null && ultimate.currentMana >= ultimate.maxMana && nearest < ThreatRadius) ultimate.ActivateUltimate();
        if (player.movement.DashReady)
        {
            Vector2 through = MarkedDirection(here, enemies);
            Vector2 dash = crowd >= 3 && away != Vector2.zero ? away.normalized : through;
            if (dash != Vector2.zero)
            {
                player.inputHandler.moveInput = move = dash;
                player.movement.TryDash();
                return;
            }
        }

        if (away != Vector2.zero)
        {
            Vector2 back = away.normalized;
            move = (back + new Vector2(-back.y, back.x) * circle * 0.7f).normalized;
            if (nearest < SafeRadius) return;
        }
        else if (move == Vector2.zero || dice.NextDouble() < 0.05)
        {
            double angle = dice.NextDouble() * Math.PI * 2.0;
            move = new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle));
        }
        Vector2 gem = NearestGem(here);
        if (gem != Vector2.zero) move = gem;
    }

    /// <summary>The direction of a dash through at least two marked enemies, or zero.</summary>
    private static Vector2 MarkedDirection(Vector2 here, List<EnemyBase> enemies)
    {
        Vector2 best = Vector2.zero;
        int most = 1;
        foreach (EnemyBase target in enemies)
        {
            if (!Marked(target)) continue;
            Vector2 direction = ((Vector2)target.transform.position - here).normalized;
            int count = 0;
            foreach (EnemyBase other in enemies)
            {
                if (!Marked(other)) continue;
                Vector2 offset = (Vector2)other.transform.position - here;
                float along = Vector2.Dot(offset, direction);
                if (along > 0f && along < DashReach && Mathf.Abs(offset.x * direction.y - offset.y * direction.x) < 0.6f) count++;
            }
            if (count > most) { most = count; best = direction; }
        }
        return best;
    }
    private static bool Marked(EnemyBase enemy) => enemy.TryGetComponent(out ResonanceMark mark) && mark.IsMarked;

    private Vector2 NearestGem(Vector2 here)
    {
        var filter = new ContactFilter2D { useTriggers = true };
        filter.SetLayerMask(LayerMask.GetMask("Gem"));
        int count = Physics2D.OverlapCircle(here, GemRadius, filter, gemHits);
        Vector2 best = Vector2.zero;
        float nearest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            Vector2 offset = (Vector2)gemHits[i].transform.position - here;
            if (offset.sqrMagnitude < nearest) { nearest = offset.sqrMagnitude; best = offset; }
        }
        return best.normalized;
    }
}
