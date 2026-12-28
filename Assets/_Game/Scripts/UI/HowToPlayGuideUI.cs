using UnityEngine;

/// <summary>
/// Opens the guide from anywhere: the camp, the pause menu, or with H during a run, which stands still while it is open.
/// The pages themselves are GuideScreen.
/// </summary>
public class HowToPlayGuideUI : MonoBehaviour
{
    private static HowToPlayGuideUI instance;
    private MenuHost menus;
    private FrontEndTheme theme;
    private bool isOpen, pausedCombat;
    private int closedFrame = -1;
    private float previousTimeScale = 1f;

    /// <summary>Still true in the frame it closes, so the same Esc does not also act on the menu below.</summary>
    public static bool IsOpen => instance != null && (instance.isOpen || instance.closedFrame == Time.frameCount);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => instance = null;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap() => EnsureInstance();

    public static HowToPlayGuideUI EnsureInstance(FrontEndTheme providedTheme = null)
    {
        if (instance == null)
        {
            var go = new GameObject("HowToPlayGuideUI");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<HowToPlayGuideUI>();
        }
        if (providedTheme != null) instance.theme = providedTheme;
        return instance;
    }
    public static void Toggle(FrontEndTheme providedTheme = null)
    {
        var guide = EnsureInstance(providedTheme);
        if (guide.isOpen) guide.HideInternal(); else guide.ShowInternal();
    }
    public static void Show(FrontEndTheme providedTheme = null) => EnsureInstance(providedTheme).ShowInternal();
    public static void Hide() { if (instance != null && instance.isOpen) instance.HideInternal(); }
    public void SelectTab(int index) { if (menus != null) menus.Get<GuideScreen>().ShowPage(index); }

    private void OnDestroy()
    {
        if (pausedCombat) Time.timeScale = previousTimeScale;
        if (instance == this) instance = null;
    }
    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.H))
        {
            if (isOpen) HideInternal(); else if (CanOpenWithHotkey()) ShowInternal();
        }
        else if (isOpen && Input.GetKeyDown(KeyCode.Escape)) HideInternal();
    }
    private static bool CanOpenWithHotkey()
    {
        if (GameManager.Instance == null) return FindFirstObjectByType<CampHub>() != null;
        var state = GameManager.Instance.State;
        return state == RunState.Playing || state == RunState.Paused || state == RunState.Ready;
    }
    private void ShowInternal()
    {
        if (isOpen) return;
        if (menus == null) { menus = MenuHost.Create(transform, "Guide", 520, theme != null ? theme : FindTheme()); menus.Get<GuideScreen>().Finished = HideInternal; }
        // Resolve the transient hitstop before capturing the underlying play or pause speed.
        CombatJuiceSystem.FinishHitstopBeforePause();
        isOpen = true;
        pausedCombat = GameManager.AllowsGameplay && Time.timeScale > 0f;
        if (pausedCombat) { previousTimeScale = Time.timeScale; Time.timeScale = 0f; }
        menus.Get<GuideScreen>().ShowPage(0);
        menus.OpenOnly(menus.Get<GuideScreen>());
    }
    private static FrontEndTheme FindTheme()
    {
        var stage = FindFirstObjectByType<FrontEndUI>(); if (stage != null) return stage.theme;
        var camp = FindFirstObjectByType<CampHub>(); return camp != null ? camp.campaign.theme : null;
    }
    private void HideInternal()
    {
        if (!isOpen) return;
        isOpen = false; closedFrame = Time.frameCount; menus.CloseAll();
        if (pausedCombat && GameManager.AllowsGameplay) Time.timeScale = previousTimeScale;
        pausedCombat = false;
    }
}
