using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(GameManager))]
public class FrontEndUI : MonoBehaviour
{
    private enum Page { Lobby, Shop, Settings, Credits, Pause, Results }
    public FrontEndTheme theme;
    public static bool StartOnReload;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => StartOnReload = false;
    private GameManager game;
    private GameObject root;
    private Transform content;
    private readonly Dictionary<Page, GameObject> pages = new Dictionary<Page, GameObject>();
    private Page currentPage;
    private bool navigating;
    private Canvas[] gameplayCanvases;
    private bool[] canvasVisibility;
    private TextMeshProUGUI wallet, pageTitle, toast, rewardText, rewardStatus;
    private readonly TextMeshProUGUI[] rankLabels = new TextMeshProUGUI[3], bonusLabels = new TextMeshProUGUI[3], buyLabels = new TextMeshProUGUI[3];
    private readonly Button[] buyButtons = new Button[3];
    private Button retryReward;
    private Image purchaseImage;
    private float walletFrom, walletTarget, walletShown, walletStart, toastUntil, resultsStart, purchaseStart = -10f, purchaseBusyUntil;
    private Slider master, music, sfx;
    private TextMeshProUGUI masterValue, musicValue, sfxValue, fullscreenLabel, languageLabel;
    private bool fullscreen, settingsDirty;
    private float settingsSaveAt;
    private static readonly Color Gold = new Color(1f, 0.85f, 0.55f), Ink = new Color(0.16f, 0.12f, 0.1f);

    private void Awake()
    {
        game = GetComponent<GameManager>();
        if (theme == null) { Debug.LogError("Front end theme is missing.", this); enabled = false; return; }
        Build();
        walletShown = walletTarget = PlayerProfile.Current.coins;
    }
    private void OnEnable() { if (game != null) game.StateChanged += OnStateChanged; PlayerProfile.Changed += ProfileChanged; }
    private void OnDisable() { if (game != null) game.StateChanged -= OnStateChanged; PlayerProfile.Changed -= ProfileChanged; }
    private void Start()
    {
        gameplayCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include, FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.gameObject != root).ToArray();
        canvasVisibility = gameplayCanvases.Select(c => c.enabled).ToArray();
        var profile = PlayerProfile.Current;
        PlayerProfile.ApplyAudio(profile.masterVolume, profile.musicVolume, profile.sfxVolume);
        PlayerProfile.ApplyDisplay(profile.fullscreen);
        if (StartOnReload || game.GetComponent<StageRun>() != null) { StartOnReload = false; root.SetActive(false); StartCoroutine(AutoStart()); }
        else OnStateChanged(game.State);
        if (!string.IsNullOrEmpty(PlayerProfile.LoadNotice)) Notify(PlayerProfile.LoadNotice);
    }
    private IEnumerator AutoStart() { yield return null; game.BeginRun(); }
    private void OnStateChanged(RunState ignored)
    {
        if (root == null) return;
        bool visible = game.State == RunState.Ready || game.State == RunState.Paused || game.State == RunState.Ended;
        root.SetActive(visible);
        if (gameplayCanvases != null)
            for (int i = 0; i < gameplayCanvases.Length; i++) if (gameplayCanvases[i] != null)
                gameplayCanvases[i].enabled = canvasVisibility[i] && game.State != RunState.Ready && game.State != RunState.Ended;
        navigating = false;
        if (visible) Show(game.State == RunState.Ready ? Page.Lobby : game.State == RunState.Paused ? Page.Pause : Page.Results);
    }
    public bool HandleEscape()
    {
        if (HowToPlayGuideUI.IsOpen) { HowToPlayGuideUI.Hide(); return true; }
        if (!enabled || root == null || !root.activeSelf) return false;
        if (currentPage == Page.Settings || currentPage == Page.Credits || currentPage == Page.Shop) { Navigate(game.State == RunState.Paused ? Page.Pause : Page.Lobby); return true; }
        return false;
    }
    private void Update()
    {
        if (root == null) return;
        if (settingsDirty && Time.unscaledTime >= settingsSaveAt) FlushSettings();
        if (!root.activeSelf) return;
        float t = Mathf.Clamp01((Time.unscaledTime - walletStart) / 0.45f);
        walletShown = Mathf.Lerp(walletFrom, walletTarget, 1f - (1f - t) * (1f - t));
        string coins = Mathf.RoundToInt(walletShown) + " GOLD"; if (wallet.text != coins) wallet.text = coins;
        toast.color = new Color(1f, 0.9f, 0.65f, Mathf.Clamp01((toastUntil - Time.unscaledTime) / 0.5f));
        if (currentPage == Page.Results)
        {
            float progress = Mathf.Clamp01((Time.unscaledTime - resultsStart) / 0.8f);
            rewardText.text = "+" + Mathf.RoundToInt(game.CoinsEarned * (1f - Mathf.Pow(1f - progress, 3f))) + " GOLD";
        }
        if (purchaseImage != null && theme.purchaseFrames != null && theme.purchaseFrames.Length > 0)
        {
            int frame = Mathf.FloorToInt((Time.unscaledTime - purchaseStart) * 24f);
            purchaseImage.enabled = frame >= 0 && frame < theme.purchaseFrames.Length;
            if (purchaseImage.enabled) purchaseImage.sprite = theme.purchaseFrames[frame];
        }
    }
    private void Navigate(Page target)
    {
        if (navigating || currentPage == target) return;
        if (currentPage == Page.Settings) FlushSettings();
        navigating = true;
        pages[currentPage].GetComponent<FrontEndMotion>().Close(() => { Show(target); navigating = false; });
    }
    private void Show(Page page)
    {
        foreach (var pair in pages) pair.Value.SetActive(false);
        currentPage = page; pages[page].SetActive(true);
        pageTitle.text = page == Page.Lobby ? "THE MIRE WARDEN" : page == Page.Shop ? "CAMP UPGRADES" : page.ToString().ToUpperInvariant();
        RefreshShop();
        if (page == Page.Settings) LoadSettings();
        if (page == Page.Results)
        {
            resultsStart = Time.unscaledTime;
            rewardStatus.text = game.RewardSaved ? "PROGRESS SAVED" : "REWARD NOT SAVED - RETRY BELOW";
            retryReward.gameObject.SetActive(!game.RewardSaved);
            pages[page].transform.Find("Outcome").GetComponent<TextMeshProUGUI>().text = game.HasWon ? "THE WARDEN FALLS" : "THE WHISPER FADES";
            var currentStage = game.GetComponent<StageRun>();
            if (currentStage != null) pages[page].transform.Find("Outcome").GetComponent<TextMeshProUGUI>().text = game.HasWon ? "STAGE CLEARED" : "THE WHISPER FADES";
            int seconds = Mathf.FloorToInt(game.ElapsedTime);
            pages[page].transform.Find("Run Stats").GetComponent<TextMeshProUGUI>().text = $"TIME  {seconds / 60:00}:{seconds % 60:00}\nENEMIES DEFEATED  {game.KillCount}";
            var hunts = game.GetComponent<BountyDirector>();
            if (hunts != null) pages[page].transform.Find("Run Stats").GetComponent<TextMeshProUGUI>().text += $"\nHUNTS  {hunts.CompletedHunts}/{hunts.TotalHunts}    CACHES  {hunts.CachesClaimed}/{hunts.TotalHunts}";
            var nextStage = pages[page].transform.Find("Next stage");
            if (nextStage != null) nextStage.gameObject.SetActive(game.HasWon && currentStage != null && currentStage.stageIndex + 1 < currentStage.campaign.stages.Length);
        }
    }
    private void ProfileChanged()
    {
        if (root == null) return;
        walletFrom = walletShown; walletTarget = PlayerProfile.Current.coins; walletStart = Time.unscaledTime;
        RefreshShop();
    }
    private void RefreshShop()
    {
        if (buyButtons[0] == null) return;
        for (int i = 0; i < 3; i++)
        {
            var kind = (PlayerProfile.Upgrade)i; int rank = PlayerProfile.Rank(kind), price = PlayerProfile.Price(kind);
            rankLabels[i].text = $"RANK {rank} / {PlayerProfile.MaxRank}";
            bonusLabels[i].text = i == 0 ? $"TOTAL  +{rank * 5} MAX HP" : i == 1 ? $"PICKUP RADIUS  {1f + rank * 0.35f:0.00}" : $"START WITH  {rank * 5} MANA";
            buyLabels[i].text = rank == PlayerProfile.MaxRank ? "MAXIMUM" : price + " GOLD";
            buyButtons[i].interactable = game.State == RunState.Ready && rank < PlayerProfile.MaxRank && PlayerProfile.Current.coins >= price;
            buyLabels[i].color = buyButtons[i].interactable ? Ink : Gold;
        }
    }
    private void Buy(int index)
    {
        if (game.State != RunState.Ready || Time.unscaledTime < purchaseBusyUntil) return;
        purchaseBusyUntil = Time.unscaledTime + 0.3f;
        if (!PlayerProfile.Purchase((PlayerProfile.Upgrade)index, out string error)) { Notify(error); return; }
        purchaseStart = Time.unscaledTime;
        purchaseImage.rectTransform.anchoredPosition = new Vector2((index - 1) * 310f, 30f);
        Notify("UPGRADE SAVED - ACTIVE FROM YOUR NEXT RUN");
        AudioManager.Instance?.PlaySFX(AudioManager.Instance.gemCollectSFX);
    }
    private void Notify(string message) { if (toast == null) return; toast.text = message; toastUntil = Time.unscaledTime + 3.5f; }
    private void RetryReward()
    {
        game.TryClaimReward(); rewardStatus.text = game.RewardSaved ? "PROGRESS SAVED" : game.RewardError;
        retryReward.gameObject.SetActive(!game.RewardSaved);
    }
    private bool CanLeaveResults()
    {
        if (game.State != RunState.Ended || game.TryClaimReward()) return true;
        rewardStatus.text = game.RewardError; retryReward.gameObject.SetActive(true); Notify(game.RewardError); return false;
    }
    private void PlayAgain() { if (CanLeaveResults()) game.RestartGame(); }
    private void Lobby() { if (CanLeaveResults()) game.ReturnToLobby(); }
    private void NextStage()
    {
        if (!CanLeaveResults()) return;
        var stage = game.GetComponent<StageRun>();
        if (stage == null || !game.HasWon || !stage.campaign.Unlocked(stage.stageIndex + 1)) return;
        Time.timeScale = 1f;
        UnityEngine.SceneManagement.SceneManager.LoadScene(stage.campaign.stages[stage.stageIndex + 1].sceneName);
    }
    private void Quit() { FlushSettings(); game.QuitGame(); }
    private void LoadSettings()
    {
        if (settingsDirty) return;
        var data = PlayerProfile.Current;
        master.SetValueWithoutNotify(data.masterVolume); music.SetValueWithoutNotify(data.musicVolume); sfx.SetValueWithoutNotify(data.sfxVolume);
        fullscreen = data.fullscreen; RefreshSettingsLabels();
    }
    private void SettingsChanged()
    {
        settingsDirty = true; settingsSaveAt = Time.unscaledTime + 0.35f;
        PlayerProfile.ApplyAudio(master.value, music.value, sfx.value); RefreshSettingsLabels();
    }
    private void RefreshSettingsLabels()
    {
        masterValue.text = Mathf.RoundToInt(master.value * 100f) + "%"; musicValue.text = Mathf.RoundToInt(music.value * 100f) + "%"; sfxValue.text = Mathf.RoundToInt(sfx.value * 100f) + "%";
        fullscreenLabel.text = "FULLSCREEN  " + (fullscreen ? "ON" : "OFF");
    }
    private void FlushSettings()
    {
        if (!settingsDirty) return;
        if (PlayerProfile.SaveSettings(master.value, music.value, sfx.value, fullscreen, out string error)) settingsDirty = false;
        else { settingsSaveAt = Time.unscaledTime + 2f; Notify(error); }
    }
    private void OnApplicationQuit() => FlushSettings();
    private void Build()
    {
        root = new GameObject("Erevale Front End", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        root.transform.SetParent(transform, false);
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 400; canvas.pixelPerfect = true;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1280, 720); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var shade = MakeImage("World shade", root.transform, Vector2.zero, Vector2.zero, null, new Color(0.015f, 0.035f, 0.045f, 0.85f)); Stretch(shade.rectTransform, 0f); shade.raycastTarget = true;
        Label("Game title", root.transform, new Vector2(0, 306), new Vector2(850, 56), 40, "WHISPER OF EREVALE");
        pageTitle = Label("Page title", root.transform, new Vector2(0, 265), new Vector2(700, 30), 20, "THE MIRE WARDEN");
        MakeImage("Gold icon", root.transform, new Vector2(330, 307), new Vector2(24, 27), theme.coin, Color.white);
        wallet = Label("Gold balance", root.transform, new Vector2(430, 307), new Vector2(160, 32), 23, "0 GOLD"); wallet.alignment = TextAlignmentOptions.Right;
        var frame = MakeImage("Gold frame", root.transform, new Vector2(0, -10), new Vector2(1040, 480), theme.panel, Color.white); frame.type = Image.Type.Sliced;
        var inside = MakeImage("Panel shade", frame.transform, Vector2.zero, Vector2.zero, null, new Color(0.035f, 0.07f, 0.085f, 0.9f)); Stretch(inside.rectTransform, 28f);
        content = frame.transform;
        if (theme.ornament != null)
        {
            MakeImage("Left ornament", content, new Vector2(-420, 204), new Vector2(100, 45), theme.ornament, Gold);
            var right = MakeImage("Right ornament", content, new Vector2(420, 204), new Vector2(100, 45), theme.ornament, Gold); right.rectTransform.localScale = new Vector3(-1, 1, 1);
        }
        toast = Label("Menu message", root.transform, new Vector2(0, -291), new Vector2(1050, 40), 18, "");
        BuildLobby(); BuildShop(); BuildSettings(); BuildCredits(); BuildPause(); BuildResults();
        purchaseImage = MakeImage("Purchase burst", content, Vector2.zero, new Vector2(180, 180), null, Color.white); purchaseImage.enabled = false;
        foreach (var page in pages.Values) page.SetActive(false);
    }
    private GameObject PageRoot(Page page)
    {
        var obj = new GameObject(page.ToString(), typeof(RectTransform)); obj.transform.SetParent(content, false);
        ((RectTransform)obj.transform).sizeDelta = new Vector2(980, 420); obj.AddComponent<FrontEndMotion>(); pages.Add(page, obj); return obj;
    }
    private void BuildLobby()
    {
        Transform page = PageRoot(Page.Lobby).transform;
        Label("Journey title", page, new Vector2(-230, 140), new Vector2(480, 45), 28, "PREPARE FOR THE WARDEN");
        Label("Journey details", page, new Vector2(-230, 10), new Vector2(470, 190), 20,
            "Build your skills through 3 minutes of waves.\nDefeat the Mire Warden to finish the run.\n\nLMB - Gun     RMB - Spear\nWASD - Move   Space - Dash\nZ - Sprint    R - Awakening");
        Label("Progress hint", page, new Vector2(-230, -151), new Vector2(460, 65), 18, "Earn gold after runs.\nCamp upgrades stay with you.");
        var spirit = MakeImage("Snow companion", page, new Vector2(-30, 165), new Vector2(144, 144), theme.spiritFrames != null && theme.spiritFrames.Length > 0 ? theme.spiritFrames[0] : null, Color.white);
        spirit.gameObject.AddComponent<FrontEndSpriteLoop>().frames = theme.spiritFrames;
        MakeButton("Begin run", page, new Vector2(260, 155), new Vector2(280, 42), "BEGIN RUN", () => game.BeginRun(), out _);
        MakeButton("How to play", page, new Vector2(260, 98), new Vector2(280, 42), "HOW TO PLAY", () => HowToPlayGuideUI.Show(theme), out _);
        MakeButton("Open shop", page, new Vector2(260, 41), new Vector2(280, 42), "CAMP UPGRADES", () => Navigate(Page.Shop), out _);
        MakeButton("Open settings", page, new Vector2(260, -16), new Vector2(280, 42), "SETTINGS", () => Navigate(Page.Settings), out _);
        MakeButton("Open credits", page, new Vector2(260, -73), new Vector2(280, 42), "CREDITS", () => Navigate(Page.Credits), out _);
        MakeButton("Quit game", page, new Vector2(260, -130), new Vector2(280, 42), "QUIT", Quit, out _);
    }
    private void BuildShop()
    {
        Transform page = PageRoot(Page.Shop).transform;
        string[] titles = { "VITALITY", "GEM REACH", "ARCANE SPARK" };
        string[] descriptions = { "+5 maximum health per rank.\nStart each run healthier.", "+0.35 pickup radius per rank.\nPull nearby experience gems.", "+5 starting mana per rank.\nAwakening charges sooner." };
        Sprite[] icons = { theme.vitalityIcon, theme.gemIcon, theme.manaIcon };
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            var card = MakeImage(titles[i], page, new Vector2((i - 1) * 310, 20), new Vector2(280, 320), theme.panel, Color.white); card.type = Image.Type.Sliced;
            var shade = MakeImage("Card shade", card.transform, Vector2.zero, Vector2.zero, null, new Color(0.05f, 0.08f, 0.09f, 0.85f)); Stretch(shade.rectTransform, 25f);
            MakeImage("Upgrade icon", card.transform, new Vector2(0, 105), new Vector2(54, 54), icons[i], Color.white).preserveAspect = true;
            Label("Upgrade title", card.transform, new Vector2(0, 58), new Vector2(235, 35), 24, titles[i]);
            rankLabels[i] = Label("Rank", card.transform, new Vector2(0, 27), new Vector2(230, 28), 18, "");
            Label("Effect", card.transform, new Vector2(0, -20), new Vector2(230, 65), 18, descriptions[i]);
            bonusLabels[i] = Label("Total bonus", card.transform, new Vector2(0, -76), new Vector2(230, 34), 18, "");
            buyButtons[i] = MakeButton("Buy", card.transform, new Vector2(0, -123), new Vector2(220, 40), "BUY", () => Buy(index), out buyLabels[i]);
        }
        MakeButton("Back", page, new Vector2(0, -195), new Vector2(220, 38), "BACK", () => Navigate(Page.Lobby), out _);
    }
    private void BuildSettings()
    {
        Transform page = PageRoot(Page.Settings).transform;
        master = MakeSlider(page, "MASTER", 110, out masterValue); music = MakeSlider(page, "MUSIC", 40, out musicValue); sfx = MakeSlider(page, "SOUND EFFECTS", -30, out sfxValue);
        MakeButton("Fullscreen", page, new Vector2(0, -108), new Vector2(330, 40), "FULLSCREEN", () => { fullscreen = !fullscreen; PlayerProfile.ApplyDisplay(fullscreen); SettingsChanged(); }, out fullscreenLabel);
        MakeButton("Language", page, new Vector2(0, -155), new Vector2(390, 36), GameLocalization.LanguageLabel, () =>
        {
            FlushSettings();
            if (!GameLocalization.Toggle(out string error)) Notify(error);
            languageLabel.text = GameLocalization.LanguageLabel;
        }, out languageLabel);
        MakeButton("Back", page, new Vector2(0, -205), new Vector2(220, 38), "BACK", () => Navigate(game.State == RunState.Paused ? Page.Pause : Page.Lobby), out _);
    }
    private void BuildCredits()
    {
        Transform page = PageRoot(Page.Credits).transform;
        Label("Credits", page, new Vector2(0, 15), new Vector2(780, 285), 22, theme.credits);
        MakeButton("Back", page, new Vector2(0, -195), new Vector2(220, 38), "BACK", () => Navigate(Page.Lobby), out _);
    }
    private void BuildPause()
    {
        Transform page = PageRoot(Page.Pause).transform;
        Label("Pause title", page, new Vector2(0, 180), new Vector2(700, 42), 32, "TAKE A BREATH");
        MakeButton("Continue", page, new Vector2(0, 118), new Vector2(300, 40), "CONTINUE", () => game.TogglePause(), out _);
        MakeButton("How to play", page, new Vector2(0, 66), new Vector2(300, 40), "HOW TO PLAY", () => HowToPlayGuideUI.Show(theme), out _);
        MakeButton("Settings", page, new Vector2(0, 14), new Vector2(300, 40), "SETTINGS", () => Navigate(Page.Settings), out _);
        MakeButton("Restart", page, new Vector2(0, -38), new Vector2(300, 40), "RESTART RUN", () => game.RestartGame(), out _);
        MakeButton("Lobby", page, new Vector2(0, -90), new Vector2(300, 40), "ABANDON TO LOBBY", Lobby, out _);
        MakeButton("Quit", page, new Vector2(0, -142), new Vector2(300, 40), "QUIT", Quit, out _);
        Label("Abandon note", page, new Vector2(0, -190), new Vector2(750, 26), 17, "Unfinished runs do not grant gold.");
    }
    private void BuildResults()
    {
        Transform page = PageRoot(Page.Results).transform;
        Label("Outcome", page, new Vector2(0, 150), new Vector2(850, 55), 38, "");
        Label("Run Stats", page, new Vector2(0, 68), new Vector2(700, 88), 22, "");
        rewardText = Label("Run gold", page, new Vector2(0, -15), new Vector2(650, 55), 38, "+0 GOLD");
        rewardStatus = Label("Save status", page, new Vector2(0, -66), new Vector2(800, 28), 18, "");
        retryReward = MakeButton("Retry save", page, new Vector2(0, -105), new Vector2(200, 32), "RETRY SAVE", RetryReward, out _);
        MakeButton("Play again", page, new Vector2(-285, -170), new Vector2(240, 42), "PLAY AGAIN", PlayAgain, out _);
        MakeButton("Return lobby", page, new Vector2(0, -170), new Vector2(240, 42), "LOBBY", Lobby, out _);
        MakeButton("Quit", page, new Vector2(285, -170), new Vector2(240, 42), "QUIT", Quit, out _);
        MakeButton("Next stage", page, new Vector2(0, -225), new Vector2(240, 36), "NEXT STAGE", NextStage, out _);
    }
    private Image MakeImage(string name, Transform parent, Vector2 position, Vector2 size, Sprite sprite, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
        var rect = (RectTransform)obj.transform; rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f; rect.anchoredPosition = position; rect.sizeDelta = size;
        var image = obj.GetComponent<Image>(); image.sprite = sprite; image.color = color; image.raycastTarget = false; return image;
    }
    private TextMeshProUGUI Label(string name, Transform parent, Vector2 position, Vector2 size, float fontSize, string value)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)); obj.transform.SetParent(parent, false);
        var text = obj.GetComponent<TextMeshProUGUI>(); text.font = theme.font != null ? theme.font : TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize; text.alignment = TextAlignmentOptions.Center; text.color = Gold; text.raycastTarget = false; text.text = value;
        var rect = text.rectTransform; rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f; rect.anchoredPosition = position; rect.sizeDelta = size; LocalizedText.Bind(text); return text;
    }
    private Button MakeButton(string name, Transform parent, Vector2 position, Vector2 size, string title, UnityEngine.Events.UnityAction action, out TextMeshProUGUI label)
    {
        var image = MakeImage(name, parent, position, size, theme.button, Color.white); image.type = Image.Type.Sliced; image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var colors = button.colors; colors.highlightedColor = new Color(1f, 1f, 0.85f); colors.pressedColor = new Color(0.75f, 0.8f, 0.75f); colors.disabledColor = new Color(0.45f, 0.45f, 0.45f, 0.8f); colors.fadeDuration = 0.08f; button.colors = colors;
        label = Label(name + " Label", image.transform, Vector2.zero, size - new Vector2(20, 2), size.y < 38 ? 18 : 22, title); label.color = Ink;
        button.onClick.AddListener(action); image.gameObject.AddComponent<FrontEndButtonMotion>(); return button;
    }
    private Slider MakeSlider(Transform parent, string title, float y, out TextMeshProUGUI value)
    {
        Label(title, parent, new Vector2(-300, y), new Vector2(250, 35), 23, title);
        value = Label(title + " value", parent, new Vector2(340, y), new Vector2(100, 35), 21, "");
        var bar = MakeImage(title + " slider", parent, new Vector2(55, y), new Vector2(390, 22), theme.button, new Color(0.35f, 0.4f, 0.4f)); bar.type = Image.Type.Sliced; bar.raycastTarget = true;
        var area = new GameObject("Fill area", typeof(RectTransform)); area.transform.SetParent(bar.transform, false); Stretch((RectTransform)area.transform, 3f);
        var fill = MakeImage("Fill", area.transform, Vector2.zero, Vector2.zero, theme.button, Color.white); fill.type = Image.Type.Sliced; Stretch(fill.rectTransform, 0f);
        var handle = MakeImage("Handle", bar.transform, Vector2.zero, new Vector2(22, 5), theme.coin, Color.white); handle.raycastTarget = true; handle.preserveAspect = true;
        var slider = bar.gameObject.AddComponent<Slider>(); slider.targetGraphic = handle; slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform; slider.minValue = 0f; slider.maxValue = 1f;
        slider.onValueChanged.AddListener(_ => SettingsChanged()); return slider;
    }
    private static void Stretch(RectTransform rect, float inset) { rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = Vector2.one * inset; rect.offsetMax = Vector2.one * -inset; }
}
