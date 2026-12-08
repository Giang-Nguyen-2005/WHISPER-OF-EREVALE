using System.Collections.Generic;
using UnityEngine;

public class LevelUpManager : MonoBehaviour
{
    public PlayerManager player;
    [Header("UI Reference")]
    [SerializeField] private GameObject levelUpPanel;
    [SerializeField] private UpgradeUI[] upgradeButtons;
    [Header("Data")]
    [SerializeField] private List<UpgradeData> allUpgrades;
    private readonly Dictionary<string, int> playerUpgradeLevels = new Dictionary<string, int>();
    private readonly List<UpgradeData> offeredUpgrades = new List<UpgradeData>();
    private GameManager game;
    private int pendingChoices;
    private int nextSelectionFrame;
    public int PendingChoices => pendingChoices;
    public bool IsShowingChoice { get; private set; }

    private void OnEnable() => PlayerEvents.OnLevelUp += QueueChoice;
    private void Start()
    {
        game = GameManager.Instance;
        if (game != null) game.StateChanged += OnRunStateChanged;
        if (!IsShowingChoice) levelUpPanel.SetActive(false);
        TryShowNextChoice();
    }
    private void OnDisable()
    {
        PlayerEvents.OnLevelUp -= QueueChoice;
        if (game != null) game.StateChanged -= OnRunStateChanged;
    }

    private void QueueChoice(int level)
    {
        if (GameManager.Instance != null && (GameManager.Instance.State == RunState.Ending || GameManager.Instance.State == RunState.Ended)) return;
        pendingChoices++;
        TryShowNextChoice();
    }
    private void OnRunStateChanged(RunState state)
    {
        if (state == RunState.Playing) TryShowNextChoice();
        else if (state == RunState.Ending || state == RunState.Ended)
        {
            pendingChoices = 0;
            IsShowingChoice = false;
            offeredUpgrades.Clear();
            levelUpPanel.SetActive(false);
        }
    }
    private void TryShowNextChoice()
    {
        if (game == null) game = GameManager.Instance;
        if (pendingChoices == 0 || IsShowingChoice || (game != null && game.State != RunState.Playing)) return;
        var candidates = new List<UpgradeData>();
        foreach (UpgradeData data in allUpgrades)
        {
            if (data == null || string.IsNullOrEmpty(data.upgradeID) || data.modifier == null || data.maxLevel < 1) continue;
            if (GetUpgradeLevel(data.upgradeID) >= data.maxLevel) continue;
            if (!string.IsNullOrEmpty(data.requiredUpgradeID) && GetUpgradeLevel(data.requiredUpgradeID) == 0) continue;
            if (!candidates.Exists(u => u.upgradeID == data.upgradeID)) candidates.Add(data);
        }
        // Finite upgrade trees are allowed to run out. Never pause with no choices.
        if (candidates.Count == 0 || upgradeButtons.Length == 0)
        {
            pendingChoices = 0;
            levelUpPanel.SetActive(false);
            return;
        }
        offeredUpgrades.Clear();
        for (int i = 0; i < upgradeButtons.Length; i++)
        {
            bool show = candidates.Count > 0;
            upgradeButtons[i].gameObject.SetActive(show);
            if (!show) continue;
            int index = Random.Range(0, candidates.Count);
            UpgradeData data = candidates[index];
            candidates.RemoveAt(index);
            offeredUpgrades.Add(data);
            upgradeButtons[i].Setup(data, this, GetUpgradeLevel(data.upgradeID) + 1);
        }
        IsShowingChoice = true;
        levelUpPanel.SetActive(true);
        if (game != null) game.BeginUpgrade();
        else Time.timeScale = 0f;
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.levelUpSFX);
    }

    public int GetUpgradeLevel(string id) => playerUpgradeLevels.TryGetValue(id, out int level) ? level : 0;

    public void SelectUpgrade(UpgradeData data)
    {
        if (!IsShowingChoice || Time.frameCount < nextSelectionFrame || !offeredUpgrades.Contains(data)) return;
        if (game != null && game.State != RunState.Upgrading) return;
        IsShowingChoice = false;
        nextSelectionFrame = Time.frameCount + 1;
        offeredUpgrades.Clear();
        int level = GetUpgradeLevel(data.upgradeID) + 1;
        playerUpgradeLevels[data.upgradeID] = level;
        data.modifier.Apply(player, data.GetValueForLevel(level));
        pendingChoices--;
        levelUpPanel.SetActive(false);
        if (game != null) game.EndUpgrade();
        else { Time.timeScale = 1f; TryShowNextChoice(); }
    }
}
