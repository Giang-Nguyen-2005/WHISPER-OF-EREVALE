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
    [SerializeField] private UpgradeOffer.Rules offerRules = new UpgradeOffer.Rules();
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
        List<UpgradeData> offer = UpgradeOffer.Roll(allUpgrades, GetUpgradeLevel, upgradeButtons.Length, offerRules, () => Random.value);
        // Finite upgrade trees are allowed to run out. Never pause with no choices.
        if (offer.Count == 0)
        {
            pendingChoices = 0;
            levelUpPanel.SetActive(false);
            return;
        }
        ShowOffer(offer);
        IsShowingChoice = true;
        levelUpPanel.SetActive(true);
        if (game != null) game.BeginUpgrade();
        else Time.timeScale = 0f;
        AudioManager.Play(GameSound.LevelUp);
    }

    private void ShowOffer(List<UpgradeData> offer)
    {
        offeredUpgrades.Clear();
        for (int i = 0; i < upgradeButtons.Length; i++)
        {
            bool show = i < offer.Count;
            upgradeButtons[i].gameObject.SetActive(show);
            if (!show) continue;
            offeredUpgrades.Add(offer[i]);
            upgradeButtons[i].Setup(offer[i], this, GetUpgradeLevel(offer[i].upgradeID) + 1);
        }
    }
    /// <summary>Screenshot runner only: sets levels without their effects and shows exactly these cards.</summary>
    internal void ShowForCapture(Dictionary<string, int> levels, params string[] ids)
    {
        foreach (var pair in levels) playerUpgradeLevels[pair.Key] = pair.Value;
        ShowOffer(allUpgrades.FindAll(u => System.Array.IndexOf(ids, u.upgradeID) >= 0));
    }
    public IReadOnlyList<UpgradeData> Upgrades => allUpgrades;
    public IReadOnlyDictionary<string, int> OwnedLevels => playerUpgradeLevels;
    /// <summary>Like GetUpgradeLevel, but an ammo card only counts while its ammo is loaded.</summary>
    public int GetActiveLevel(string id)
    {
        int level = GetUpgradeLevel(id);
        if (level == 0 || player == null || !player.TryGetComponent(out AmmoLoadout ammo)) return level;
        if (id == "ammo_pin" && ammo.Kind != AmmoLoadout.AmmoKind.Pin) return 0;
        return id == "ammo_return" && ammo.Kind != AmmoLoadout.AmmoKind.Return ? 0 : level;
    }

    public int GetUpgradeLevel(string id) => playerUpgradeLevels.TryGetValue(id, out int level) ? level : 0;

    public void SelectUpgrade(UpgradeData data)
    {
        if (!IsShowingChoice || Time.frameCount < nextSelectionFrame || !offeredUpgrades.Contains(data)) return;
        if (game != null && game.State != RunState.Upgrading) return;
        AudioManager.Play(GameSound.CardPick);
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
