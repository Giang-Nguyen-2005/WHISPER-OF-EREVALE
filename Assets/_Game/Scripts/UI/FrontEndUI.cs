using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Connects a stage to its menus: pause, results and the screens reached from them. Rewards and saving stay in GameManager.</summary>
[RequireComponent(typeof(GameManager))]
public class FrontEndUI : MonoBehaviour
{
    private const int MenuOrder = 400;
    public FrontEndTheme theme;
    public static bool StartOnReload;
    private GameManager game;
    private bool leavingResults;
    private MenuHost menus;
    private Canvas[] gameplayCanvases;
    private bool[] canvasVisibility;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => StartOnReload = false;

    private void Awake()
    {
        game = GetComponent<GameManager>();
        if (theme == null) { Debug.LogError("Front end theme is missing.", this); enabled = false; return; }
        menus = MenuHost.Create(transform, "Stage Menus", MenuOrder, theme);
        // Only a scene without a stage waits here; stages start from the camp.
        menus.Get<MainMenuScreen>().With("Play", game.BeginRun).With("Merchant", () => menus.Open(menus.Get<ShopScreen>())).With("Guide", ShowGuide).With("Settings", ShowSettings)
            .With("Credits", () => menus.Open(menus.Get<CreditsScreen>())).With("Quit", Quit);
        menus.Get<PauseScreen>().With(() => RunSummary.From(game)).With("Resume", Resume).With("Settings", ShowSettings).With("Guide", ShowGuide)
            .With("Restart", () => menus.Confirm("Start over?", "This run ends here and pays no gold.", "Restart", game.RestartGame))
            .With("Back to camp", () => menus.Confirm("Leave this run?", "This run ends here and pays no gold.", "Leave", game.ReturnToLobby)).Resume = Resume;
        menus.Get<ResultsScreen>().With(() => RunSummary.From(game), NextStage, PlayAgain, ReturnToCamp, RetryReward,
            game.GetComponent<StageRun>() != null ? (System.Action)VisitMerchant : null);
    }
    private void OnEnable() { if (game != null) game.StateChanged += OnStateChanged; }
    private void OnDisable() { if (game != null) game.StateChanged -= OnStateChanged; }
    private void Start()
    {
        gameplayCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.gameObject != menus.gameObject && c.sortingOrder < MenuOrder).ToArray();
        canvasVisibility = gameplayCanvases.Select(c => c.enabled).ToArray();
        var profile = PlayerProfile.Current;
        PlayerProfile.ApplyAudio(profile.masterVolume, profile.musicVolume, profile.sfxVolume);
        PlayerProfile.ApplyDisplay(profile.fullscreen);
        if (StartOnReload || game.GetComponent<StageRun>() != null) { StartOnReload = false; StartCoroutine(AutoStart()); }
        else OnStateChanged(game.State);
        if (!string.IsNullOrEmpty(PlayerProfile.LoadNotice)) menus.Notify(PlayerProfile.ConsumeLoadNotice());
    }
    private IEnumerator AutoStart() { yield return null; game.BeginRun(); }

    private void OnStateChanged(RunState state)
    {
        bool visible = state == RunState.Ready || state == RunState.Paused || state == RunState.Ended;
        // The run HUD hides behind every menu so the two never overlap.
        if (gameplayCanvases != null)
            for (int i = 0; i < gameplayCanvases.Length; i++) if (gameplayCanvases[i] != null) gameplayCanvases[i].enabled = canvasVisibility[i] && !visible;
        if (state == RunState.Ready) menus.OpenOnly(menus.Get<MainMenuScreen>());
        else if (state == RunState.Paused) menus.OpenOnly(menus.Get<PauseScreen>());
        else if (state == RunState.Ended) menus.OpenOnly(menus.Get<ResultsScreen>());
        else if (menus.IsOpen) menus.CloseAll();
    }
    /// <summary>GameManager asks here first; false lets it pause or resume.</summary>
    public bool HandleEscape()
    {
        if (HowToPlayGuideUI.IsOpen) { HowToPlayGuideUI.Hide(); return true; }
        if (!enabled || !menus.IsOpen) return false;
        menus.Current.Back(); return true;
    }

    // One frame later, or the Space that chose Resume would also dash.
    private void Resume() => StartCoroutine(ResumeNextFrame());
    private IEnumerator ResumeNextFrame() { yield return null; if (game.State == RunState.Paused) game.TogglePause(); }
    private void ShowSettings() => menus.Open(menus.Get<SettingsScreen>());
    private void ShowGuide() => HowToPlayGuideUI.Show(theme);
    private void Quit() => game.QuitGame();
    private void RetryReward()
    {
        if (leavingResults || game.State != RunState.Ended) return;
        game.TryClaimReward();
        menus.Get<ResultsScreen>().ShowSave(game.RewardSaved, game.RewardError, game.CoinsEarned);
    }
    // The reward must be on disk before the scene goes away.
    private bool CanLeaveResults()
    {
        if (leavingResults || game.State != RunState.Ended) return false;
        if (game.TryClaimReward()) return true;
        menus.Get<ResultsScreen>().ShowSave(false, game.RewardError, game.CoinsEarned);
        return false;
    }
    private void PlayAgain() { if (CanLeaveResults()) { leavingResults = true; game.RestartGame(); } }
    private void ReturnToCamp() { if (CanLeaveResults()) { leavingResults = true; game.ReturnToLobby(); } }
    private void VisitMerchant()
    {
        if (!CanLeaveResults()) return;
        leavingResults = true;
        CampHubUI.RequestMerchantOnReturn();
        game.ReturnToLobby();
    }
    private void NextStage()
    {
        if (!CanLeaveResults()) return;
        var stage = game.GetComponent<StageRun>();
        if (stage == null || !game.HasWon || !stage.campaign.Unlocked(stage.stageIndex + 1)) return;
        leavingResults = true;
        Time.timeScale = 1f;
        SceneManager.LoadScene(stage.campaign.stages[stage.stageIndex + 1].sceneName);
    }
}
