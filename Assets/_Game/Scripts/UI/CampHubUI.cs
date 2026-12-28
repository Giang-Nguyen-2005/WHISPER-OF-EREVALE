using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Connects the camp to its menus: which screen opens, what the camera looks at and what a choice does.</summary>
[RequireComponent(typeof(CampHub))]
public class CampHubUI : MonoBehaviour
{
    // Three and five screen pixels per art pixel at 1080p, so the sprites stay even while the camera is close.
    private const float CampView = 5.625f, MerchantView = 3.375f;
    private static readonly Vector2 BesideFire = new Vector2(15.75f, 7.5f);
    private static bool enteredCamp;
    private static bool visitMerchant;
    public static void RequestMerchantOnReturn() => visitMerchant = true;
    private CampHub hub;
    private CampaignCatalog catalog;
    private CampCameraFrame frame;
    private MenuHost menus;
    private SettingsScreen settings;
    private GameObject walkingHud;
    private KeyHints keys, prompt;
    private bool loading;

    public bool Open => menus != null && menus.IsOpen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => enteredCamp = visitMerchant = false;

    private void Start()
    {
        hub = GetComponent<CampHub>(); catalog = hub.campaign; frame = FindFirstObjectByType<CampCameraFrame>();
        BuildWalkingHud();
        menus = MenuHost.Create(transform, "Camp Menus", 300, catalog.theme);
        menus.Emptied += () => { if (frame != null) frame.Walk(); };
        menus.Get<MainMenuScreen>().With("Play", ShowStages).With("Camp", EnterCamp).With("Guide", () => HowToPlayGuideUI.Show(catalog.theme)).With("Settings", ShowSettings).With("Credits", ShowCredits).With("Quit", AskQuit).Escaped = () =>
        {
            if (enteredCamp) EnterCamp(); else AskQuit();
        };
        menus.Get<StageSelectScreen>().With(catalog, EnterStage);
        menus.Get<ShopScreen>().Bought = () => { AudioManager.Play(GameSound.Purchase); menus.Notify("Upgrade saved"); };
        settings = menus.Get<SettingsScreen>();
        PlayerProfile.Changed += hub.ApplyAudio;
        if (visitMerchant)
        {
            visitMerchant = false;
            enteredCamp = true;
            ShowShop();
        }
        else if (!enteredCamp) { hub.Stand(BesideFire, new Vector2(-1f, -1f)); ShowMainMenu(true); }
        if (!string.IsNullOrEmpty(PlayerProfile.LoadNotice)) menus.Notify(PlayerProfile.ConsumeLoadNotice());
    }
    private void OnDestroy() { if (hub != null) PlayerProfile.Changed -= hub.ApplyAudio; }

    private void BuildWalkingHud()
    {
        walkingHud = MenuHost.CreateCanvas(transform, "Camp Hud", 290);
        var foot = MenuUi.Paint(MenuUi.Rect("Shade", walkingHud.transform, MenuUi.Bottom, 0f, 0f, 0f, 90f * GothicUIKit.UnitsPerPixel), MenuArt.Load().shadeFoot);
        foot.type = UnityEngine.UI.Image.Type.Tiled; foot.rectTransform.anchorMin = Vector2.zero; foot.rectTransform.anchorMax = new Vector2(1f, 0f);
        foot.rectTransform.sizeDelta = new Vector2(0f, 90f * GothicUIKit.UnitsPerPixel);
        keys = KeyHints.Create(walkingHud.transform, MenuUi.BottomLeft, MenuUi.Margin, 28f);
        keys.Show(("W A S D", "Move"), ("H", "Guide"), ("Esc", "Menu"));
        prompt = KeyHints.Create(walkingHud.transform, MenuUi.Bottom, 0f, 84f, true, MenuUi.Body);
    }
    public void SetPrompt(CampPrompt value)
    {
        walkingHud.SetActive(value != CampPrompt.Hidden);
        if (value == CampPrompt.Merchant) prompt.Show(("E", "Talk to the merchant"));
        else if (value == CampPrompt.Gate) prompt.Show(("E", "Choose a stage"));
        else if (value == CampPrompt.GateOpening) prompt.Show(("Esc", "Close the gate"));
        else prompt.Show();
    }

    /// <summary>Esc: one step back, and out of the menus from the first screen.</summary>
    public void Close() { if (menus.Current != null) menus.Current.Back(); }
    public void ShowMainMenu() => ShowMainMenu(false);
    private void ShowMainMenu(bool immediately)
    {
        if (loading) return;
        Look(new Vector2(14f, 8f), new Vector2(0.66f, 0.45f), CampView, immediately);
        menus.OpenOnly(menus.Get<MainMenuScreen>());
    }
    public void ShowShop()
    {
        Look(hub.shop.position, new Vector2(0.17f, 0.42f), MerchantView);
        var shop = menus.Get<ShopScreen>();
        shop.PrepareVisit();
        menus.Open(shop);
    }
    public void ShowStages() => menus.Open(menus.Get<StageSelectScreen>());
    public void ShowSettings() => menus.Open(settings);
    public void ShowCredits() => menus.Open(menus.Get<CreditsScreen>());
    private void Look(Vector2 point, Vector2 place, float halfHeight, bool immediately = false) { if (frame != null) frame.Shot(point, place, halfHeight, immediately); }

    private void EnterCamp()
    {
        enteredCamp = true; menus.CloseAll();
        if (frame != null) frame.Walk();
    }
    private void EnterStage(int index)
    {
        if (loading || !catalog.Unlocked(index)) return;
        loading = true; enteredCamp = true;
        Time.timeScale = 1f; FrontEndUI.StartOnReload = false; SceneManager.LoadScene(catalog.stages[index].sceneName);
    }
    private void AskQuit()
    {
#if !UNITY_WEBGL
        menus.Confirm("Leave the game?", "Gold and upgrades are already saved.", "Quit", Quit);
#endif
    }
    private void Quit()
    {
        settings.Draft.Flush();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
