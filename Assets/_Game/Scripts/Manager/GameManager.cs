using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum RunState { Ready, Playing, Upgrading, Paused, Ending, Ended }

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }
    // A single gate is shared by input, damage, spawning and automatic skills.
    public static bool AllowsGameplay => Instance == null || Instance.State == RunState.Playing;

    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private bool waitForStart;
    [SerializeField, Min(1f)] private float survivalDuration = 180f;
    [SerializeField, Min(0f)] private float deathPresentationDuration = 0.65f;
    [SerializeField] private bool requireBossVictory;

    public RunState State { get; private set; }
    public float ElapsedTime { get; private set; }
    public float RemainingTime => Mathf.Max(0f, survivalDuration - ElapsedTime);
    public float Progress => Mathf.Clamp01(ElapsedTime / Mathf.Max(1f, survivalDuration));
    public int KillCount { get; private set; }
    public bool HasWon { get; private set; }
    public bool RequiresBossVictory => requireBossVictory;
    public float SurvivalDuration => survivalDuration;
    public BossEnemy ActiveBoss { get; private set; }
    private string runId;
    private bool metaApplied;
    public int CoinsEarned { get; private set; }
    public bool RewardSaved { get; private set; }
    public string RewardError { get; private set; }
    public event Action<RunState> StateChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (GetComponent<RunTelemetry>() == null) gameObject.AddComponent<RunTelemetry>();
        State = waitForStart ? RunState.Ready : RunState.Playing;
        Time.timeScale = waitForStart ? 0f : 1f;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
    }

    private void OnEnable() => EnemyBase.Killed += CountKill;
    private void Start() { if (State == RunState.Playing) ApplyProgression(); }
    private void OnDisable() => EnemyBase.Killed -= CountKill;
    private void OnDestroy()
    {
        if (Instance != this) return;
        Instance = null;
        Time.timeScale = 1f;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            var menu = GetComponent<FrontEndUI>();
            if (menu == null || !menu.HandleEscape()) TogglePause();
        }
        if (State != RunState.Playing) return;
        ElapsedTime = requireBossVictory ? ElapsedTime + Time.deltaTime : Mathf.Min(survivalDuration, ElapsedTime + Time.deltaTime);
        if (!requireBossVictory && RemainingTime <= 0f) FinishRun(true);
    }

    public void BeginRun()
    {
        if (State == RunState.Ready) { ApplyProgression(); SetState(RunState.Playing); }
    }

    public bool BeginUpgrade()
    {
        if (State != RunState.Playing) return false;
        SetState(RunState.Upgrading);
        return true;
    }

    public void EndUpgrade()
    {
        if (State == RunState.Upgrading) SetState(RunState.Playing);
    }

    public bool RegisterBoss(BossEnemy boss)
    {
        if (!requireBossVictory || State != RunState.Playing || boss == null || ActiveBoss != null) return false;
        ActiveBoss = boss;
        AudioManager.Play(GameSound.BossAppear);
        return true;
    }

    public void NotifyBossDefeated(BossEnemy boss)
    {
        if (requireBossVictory && State == RunState.Playing && boss != null && ActiveBoss == boss && boss.IsDead)
        {
            if (boss.DeathPresentationDuration <= 0f) { FinishRun(true); return; }
            SetState(RunState.Ending); StopPlayer();
            StartCoroutine(ShowVictory(boss.DeathPresentationDuration));
        }
    }
    private IEnumerator ShowVictory(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (State == RunState.Ending) FinishRun(true);
    }

    public void TogglePause()
    {
        if (State == RunState.Playing) SetState(RunState.Paused);
        else if (State == RunState.Paused) SetState(RunState.Playing);
    }

    public void EndGame()
    {
        if (State == RunState.Ending || State == RunState.Ended) return;
        // Freeze gameplay through State, while leaving scaled animation time alive.
        SetState(RunState.Ending);
        StopPlayer();
        StartCoroutine(ShowDefeat());
    }

    private IEnumerator ShowDefeat()
    {
        yield return new WaitForSecondsRealtime(deathPresentationDuration);
        FinishRun(false);
    }

    private void FinishRun(bool won)
    {
        if (State == RunState.Ended) return;
        HasWon = won;
        if (!requireBossVictory) ElapsedTime = Mathf.Min(ElapsedTime, survivalDuration);
        if (GetComponent<FrontEndUI>() != null) TryClaimReward();
        SetState(RunState.Ended);
        AudioManager.Play(won ? GameSound.Victory : GameSound.Defeat);
        StopPlayer();
        if (gameOverPanel != null) gameOverPanel.SetActive(true);
    }

    private void SetState(RunState state)
    {
        State = state;
        Time.timeScale = state == RunState.Playing || state == RunState.Ending ? 1f : 0f;
        StateChanged?.Invoke(state);
    }

    private void StopPlayer()
    {
        var player = FindFirstObjectByType<PlayerManager>();
        if (player == null) return;
        player.movement.StopMovement();
        player.combat.StopWeapons();
        player.GetComponent<UltimateController>()?.CancelUltimate();
    }

    private void CountKill() { if (State == RunState.Playing) KillCount++; }

    public void RestartGame()
    {
        if (GetComponent<FrontEndUI>() != null)
        {
            if (State == RunState.Ended && !TryClaimReward()) return;
            FrontEndUI.StartOnReload = true;
        }
        Time.timeScale = 1f;
        ReloadCurrentScene();
    }

    private void ApplyProgression()
    {
        if (metaApplied || GetComponent<FrontEndUI>() == null) return;
        metaApplied = true;
        runId = Guid.NewGuid().ToString("N");
        var profile = PlayerProfile.Current;
        var player = FindFirstObjectByType<PlayerManager>();
        if (player == null) return;
        player.GetComponent<PlayerHealth>().UpdateMaxHealth(profile.vitality * 5, StatModifier.StatOperation.Add);
        player.GetComponent<GemMagnet>()?.ApplyRank(profile.gemReach);
        player.GetComponent<UltimateController>()?.AddMana(profile.startingMana * 5);
        player.combat.bonusDamage += profile.damage * 2;
        if (player.combat.gunWeapon is GunWeapon gun) gun.ReloadTimeMultiplier = 1f - profile.reloadSpeed * 0.08f;
        player.movement.DashCooldownReduction = profile.quickstep * 0.5f;
    }
    public bool TryClaimReward()
    {
        if (RewardSaved) return true;
        if (string.IsNullOrEmpty(runId)) { CoinsEarned = 0; RewardSaved = true; return true; }
        // Harder stages pay a flat victory bonus so the campaign curve is also an economy curve.
        CoinsEarned = PlayerProfile.RewardAmount(KillCount, ElapsedTime, HasWon) + (HasWon ? StageDifficulty.VictoryGoldBonus : 0);
        var stage = GetComponent<StageRun>();
        bool saved = PlayerProfile.Reward(runId, CoinsEarned, out int awarded, out string error, stage != null ? stage.Stage.id : null, stage != null ? stage.stageIndex : -1, HasWon);
        RewardSaved = saved; RewardError = error;
        if (saved) CoinsEarned = awarded;
        return saved;
    }
    public void ReturnToLobby()
    {
        if (State == RunState.Ended && !TryClaimReward()) return;
        FrontEndUI.StartOnReload = false;
        if (GetComponent<StageRun>() != null) { Time.timeScale = 1f; SceneManager.LoadScene("CampHub"); return; }
        Time.timeScale = 1f;
        ReloadCurrentScene();
    }
    private void ReloadCurrentScene()
    {
        var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        if (scene.buildIndex < 0)
        {
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
            return;
        }
#endif
        SceneManager.LoadScene(scene.buildIndex);
    }

    public void QuitGame() => Application.Quit();
}
