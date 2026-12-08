using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(CampHub))]
public class CampHubUI : MonoBehaviour
{
    private CampHub hub;
    private CampaignCatalog catalog;
    private Transform canvas, body;
    private GameObject modal;
    private GameObject menuShade;
    private Button closeButton;
    private TextMeshProUGUI languageLabel;
    private bool mainMenuContext;
    private static bool enteredCamp;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => enteredCamp = false;
    private TextMeshProUGUI wallet, prompt, title, notice, description, buyText;
    private Button purchase;
    private Image selectedIcon;
    private int selected;
    private readonly TextMeshProUGUI[] ranks = new TextMeshProUGUI[6];
    private readonly Image[] choices = new Image[6];
    private string page;
    private float noticeUntil, saveAt;
    private float purchaseReady;
    private bool loading;
    private bool settingsDirty, fullscreen;
    private bool closing;
    private float master, music, sfx;
    public bool Open => modal != null && modal.activeSelf;
    private static readonly string[] Titles = { "VITALITY", "GEM REACH", "ARCANE SPARK", "SHARPENED ARMS", "QUICK RELOAD", "QUICKSTEP" };
    private static readonly Color Gold = new Color(1f, 0.85f, 0.55f), Ink = new Color(0.12f, 0.1f, 0.09f);
    private FrontEndTheme Theme => catalog.theme;
    private void Start()
    {
        hub = GetComponent<CampHub>(); catalog = hub.campaign;
        var root = new GameObject("Camp UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)); root.transform.SetParent(transform, false); canvas = root.transform;
        root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay; root.GetComponent<Canvas>().sortingOrder = 300;
        var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1280, 720); scaler.matchWidthOrHeight = 0.5f;
        Image("Header shade", canvas, new Vector2(0, 315), new Vector2(1280, 70), null, new Color(0.025f, 0.04f, 0.05f, 0.85f));
        Image("Prompt shade", canvas, new Vector2(0, -308), new Vector2(1280, 52), null, new Color(0.025f, 0.04f, 0.05f, 0.85f));
        var heading = Text("EREVALE  /  WAYFARER CAMP", canvas, new Vector2(-340, 315), new Vector2(560, 38), 24);
        wallet = Text("", canvas, new Vector2(450, 315), new Vector2(300, 38), 24);
        prompt = Text("", canvas, new Vector2(0, -308), new Vector2(1120, 40), 20);
        notice = Text("", canvas, new Vector2(0, -260), new Vector2(1060, 36), 19);
        menuShade = Image("Main menu backdrop", canvas, Vector2.zero, Vector2.zero, null, new Color(0.015f, 0.035f, 0.045f, 0.82f)).gameObject;
        var shadeRect = (RectTransform)menuShade.transform; shadeRect.anchorMin = Vector2.zero; shadeRect.anchorMax = Vector2.one; shadeRect.offsetMin = shadeRect.offsetMax = Vector2.zero;
        menuShade.GetComponent<Image>().raycastTarget = true; menuShade.SetActive(false);
        modal = Image("Camp Window", canvas, Vector2.zero, new Vector2(1130, 565), Theme.panel, Color.white).gameObject;
        modal.AddComponent<FrontEndMotion>();
        var shade = Image("Shade", modal.transform, Vector2.zero, new Vector2(1080, 515), null, new Color(0.035f, 0.06f, 0.075f, 0.97f));
        title = Text("", modal.transform, new Vector2(0, 230), new Vector2(850, 44), 30);
        var content = new GameObject("Content", typeof(RectTransform)); content.transform.SetParent(modal.transform, false); body = content.transform;
        ((RectTransform)body).sizeDelta = new Vector2(1030, 420);
        closeButton = Button("BACK", modal.transform, new Vector2(465, 230), new Vector2(120, 32), Close);
        modal.SetActive(false); RefreshWallet(); PlayerProfile.Changed += OnProfile;
        notice.transform.SetAsLastSibling();
        if (!enteredCamp) ShowMainMenu();
        if (!string.IsNullOrEmpty(PlayerProfile.LoadNotice)) Notify(PlayerProfile.LoadNotice);
    }
    private void Update()
    {
        if (notice != null) notice.color = new Color(1f, 0.9f, 0.6f, Mathf.Clamp01((noticeUntil - Time.unscaledTime) / 0.4f));
        if (settingsDirty && Time.unscaledTime >= saveAt) FlushSettings();
        if (selectedIcon != null) selectedIcon.transform.localScale = Vector3.Lerp(selectedIcon.transform.localScale, Vector3.one, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
    }
    public void SetPrompt(string value) { if (prompt != null) prompt.text = value; }
    public void Close()
    {
        if (closing || modal == null || !modal.activeSelf) return;
        if (mainMenuContext) { if (page != "MAIN MENU") ShowMainMenu(); return; }
        FlushSettings(); closing = true;
        modal.GetComponent<FrontEndMotion>().Close(() => closing = false);
    }
    private void Begin(string name)
    {
        FlushSettings(); page = name; modal.SetActive(true); title.text = name;
        closeButton.gameObject.SetActive(name != "MAIN MENU");
        // Deactivate before deferred destruction so old callbacks cannot be clicked this frame.
        foreach (Transform child in body) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
    }
    public void ShowMainMenu()
    {
        if (closing || loading) return;
        mainMenuContext = true; menuShade.SetActive(true); Begin("MAIN MENU");
        title.text = "WHISPER OF EREVALE";
        var spirit = Image("Snow companion", body, new Vector2(-260, 100), Vector2.one * 170, Theme.spiritFrames != null && Theme.spiritFrames.Length > 0 ? Theme.spiritFrames[0] : null, Color.white);
        spirit.preserveAspect = true; spirit.gameObject.AddComponent<FrontEndSpriteLoop>().frames = Theme.spiritFrames;
        Text("A CAMP. FOUR EXPEDITIONS.\nYOUR NEXT BUILD AWAITS.", body, new Vector2(-260, -40), new Vector2(430, 100), 26);
        Text("Enter camp, prepare your gear,\nthen choose a destination at the gate.", body, new Vector2(-260, -130), new Vector2(440, 65), 20);
        Button("ENTER CAMP", body, new Vector2(270, 138), new Vector2(330, 44), EnterCamp);
        Button("HOW TO PLAY", body, new Vector2(270, 76), new Vector2(330, 44), () => HowToPlayGuideUI.Show(Theme));
        Button("SETTINGS", body, new Vector2(270, 14), new Vector2(330, 44), ShowSettings);
        Button("CREDITS", body, new Vector2(270, -48), new Vector2(330, 44), ShowCredits);
        Button("QUIT GAME", body, new Vector2(270, -110), new Vector2(330, 44), Quit);
        LanguageButton(new Vector2(0, -210));
    }
    private void EnterCamp()
    {
        enteredCamp = true; mainMenuContext = false; menuShade.SetActive(false); Close();
    }
    private void LanguageButton(Vector2 position)
    {
        languageLabel = Button(GameLocalization.LanguageLabel, body, position, new Vector2(390, 38), () =>
        {
            FlushSettings();
            if (!GameLocalization.Toggle(out string error)) Notify(error);
            languageLabel.text = GameLocalization.LanguageLabel;
        }).GetComponentInChildren<TextMeshProUGUI>();
    }
    private void Quit()
    {
        FlushSettings();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    public void ShowShop()
    {
        Begin("CAMP MERCHANT");
        for (int i = 0; i < 6; i++)
        {
            int index = i; Vector2 position = new Vector2(-375 + (i % 2) * 245, 130 - (i / 2) * 120);
            var button = Button("", body, position, new Vector2(230, 104), () => { selected = index; RefreshShop(); }); choices[i] = button.GetComponent<Image>();
            Image("Icon", button.transform, new Vector2(-75, 10), Vector2.one * 38, catalog.shopIcons[i], Color.white).preserveAspect = true;
            Text(Titles[i], button.transform, new Vector2(25, 17), new Vector2(160, 40), 18);
            ranks[i] = Text("", button.transform, new Vector2(20, -24), new Vector2(170, 24), 16);
        }
        selectedIcon = Image("Selected", body, new Vector2(300, 126), Vector2.one * 76, catalog.shopIcons[selected], Color.white);
        description = Text("", body, new Vector2(300, -5), new Vector2(350, 170), 21);
        purchase = Button("", body, new Vector2(300, -140), new Vector2(300, 46), Buy); buyText = purchase.GetComponentInChildren<TextMeshProUGUI>();
        Text("PERMANENT UPGRADES  /  APPLY FROM THE NEXT RUN", body, new Vector2(0, -215), new Vector2(960, 28), 16);
        RefreshShop();
    }
    private static string Bonus(int kind, int rank)
    {
        switch (kind)
        {
            case 0: return "+" + rank * 5 + " MAX HP";
            case 1: return "+" + (rank * 0.35f).ToString("0.00") + " PICKUP RADIUS";
            case 2: return "+" + rank * 5 + " STARTING MANA";
            case 3: return "+" + rank * 2 + " DAMAGE";
            case 4: return "-" + rank * 8 + "% RELOAD TIME";
            default: return "-" + (rank * 0.5f).ToString("0.0") + "s DASH COOLDOWN";
        }
    }
    private void RefreshShop()
    {
        if (page != "CAMP MERCHANT" || description == null) return;
        for (int i = 0; i < 6; i++)
        {
            ranks[i].text = "RANK " + PlayerProfile.Rank((PlayerProfile.Upgrade)i) + "/3";
            choices[i].color = selected == i ? new Color(1f, 0.92f, 0.65f) : Color.white;
        }
        var kind = (PlayerProfile.Upgrade)selected; int rank = PlayerProfile.Rank(kind), price = PlayerProfile.Price(kind);
        selectedIcon.sprite = catalog.shopIcons[selected];
        description.text = Titles[selected] + "\n\nNOW  " + Bonus(selected, rank) + "\n" + (rank >= 3 ? "MAXIMUM RANK" : "NEXT  " + Bonus(selected, rank + 1));
        buyText.text = rank >= 3 ? "MAXED" : "UPGRADE  " + price + " GOLD";
        purchase.interactable = rank < 3 && PlayerProfile.Current.coins >= price;
        if (rank < 3 && !purchase.interactable) description.text += "\n<size=16>Need " + (price - PlayerProfile.Current.coins) + " more gold.</size>";
    }
    private void Buy()
    {
        if (Time.unscaledTime < purchaseReady) return;
        purchaseReady = Time.unscaledTime + 0.35f;
        if (!PlayerProfile.Purchase((PlayerProfile.Upgrade)selected, out string error)) { Notify(error); return; }
        selectedIcon.transform.localScale = Vector3.one * 1.15f;
        hub.PurchaseSound(); Notify("UPGRADE SAVED - READY FOR YOUR NEXT RUN");
    }
    public void ShowStages()
    {
        Begin("THE EXPEDITION GATE");
        for (int i = 0; i < catalog.stages.Length; i++)
        {
            int index = i; var stage = catalog.stages[i]; bool unlocked = catalog.Unlocked(i), cleared = PlayerProfile.Current.clearedStages.Contains(stage.id);
            var card = Image(stage.title, body, new Vector2(-390 + i * 260, 15), new Vector2(245, 365), Theme.panel, new Color(0.7f, 0.72f, 0.72f));
            Image("Portrait", card.transform, new Vector2(0, 84), new Vector2(140, 140), stage.portrait, unlocked ? Color.white : new Color(0.35f, 0.35f, 0.4f)).preserveAspect = true;
            Text((i + 1) + "  " + stage.title, card.transform, new Vector2(0, -5), new Vector2(220, 50), 21);
            Text(stage.description, card.transform, new Vector2(0, -65), new Vector2(215, 75), 16);
            var enter = Button(unlocked ? cleared ? "REPLAY" : "ENTER" : "LOCKED", card.transform, new Vector2(0, -143), new Vector2(205, 37), () => EnterStage(index));
            enter.interactable = unlocked;
            Text(cleared ? "CLEARED" : unlocked ? "AVAILABLE" : "CLEAR THE PREVIOUS STAGE", card.transform, new Vector2(0, 160), new Vector2(220, 24), 14);
        }
    }
    private void EnterStage(int index)
    {
        if (loading || !catalog.Unlocked(index)) return;
        loading = true;
        Time.timeScale = 1f; FrontEndUI.StartOnReload = false; SceneManager.LoadScene(catalog.stages[index].sceneName);
    }
    public void ShowSettings()
    {
        Begin("CAMP SETTINGS"); var profile = PlayerProfile.Current;
        master = profile.masterVolume; music = profile.musicVolume; sfx = profile.sfxVolume; fullscreen = profile.fullscreen;
        Slider("MASTER", 105, master, value => { master = value; SettingsChanged(); });
        Slider("MUSIC", 35, music, value => { music = value; SettingsChanged(); });
        Slider("SFX", -35, sfx, value => { sfx = value; SettingsChanged(); });
        Button("TOGGLE FULLSCREEN", body, new Vector2(0, -110), new Vector2(340, 42), () => { fullscreen = !fullscreen; PlayerProfile.ApplyDisplay(fullscreen); SettingsChanged(); });
        LanguageButton(new Vector2(0, -160));
        Button("CREDITS", body, new Vector2(-330, -215), new Vector2(260, 36), ShowCredits);
        Button("MAIN MENU", body, new Vector2(0, -215), new Vector2(260, 36), ShowMainMenu);
        Button("QUIT GAME", body, new Vector2(330, -215), new Vector2(260, 36), Quit);
    }
    private void ShowCredits() { Begin("CREDITS"); Text(Theme.credits, body, Vector2.zero, new Vector2(930, 350), 21); }
    private void SettingsChanged()
    {
        settingsDirty = true; saveAt = Time.unscaledTime + 0.4f; AudioListener.volume = master;
        PlayerProfile.ApplyAudio(master, music, sfx);
        if (hub.music != null) hub.music.volume = music; if (hub.sound != null) hub.sound.volume = sfx;
    }
    private void FlushSettings()
    {
        if (!settingsDirty) return;
        settingsDirty = false;
        if (!PlayerProfile.SaveSettings(master, music, sfx, fullscreen, out string error)) Notify(error);
    }
    private void Slider(string label, float y, float value, UnityEngine.Events.UnityAction<float> action)
    {
        Text(label, body, new Vector2(-280, y), new Vector2(220, 28), 20);
        var back = Image(label + " slider", body, new Vector2(110, y), new Vector2(470, 18), null, new Color(0.2f, 0.26f, 0.28f));
        back.raycastTarget = true;
        var slider = back.gameObject.AddComponent<Slider>(); slider.minValue = 0; slider.maxValue = 1;
        var handle = Image("Handle", back.transform, Vector2.zero, new Vector2(20, 32), Theme.button, Gold);
        handle.raycastTarget = true;
        slider.handleRect = handle.rectTransform; slider.targetGraphic = handle; slider.SetValueWithoutNotify(value); slider.onValueChanged.AddListener(action);
    }
    private void OnProfile() { RefreshWallet(); RefreshShop(); hub.ApplyAudio(); }
    private void RefreshWallet() { if (wallet != null) wallet.text = PlayerProfile.Current.coins + " GOLD"; }
    private void Notify(string value) { notice.text = value; noticeUntil = Time.unscaledTime + 4f; }
    private Image Image(string name, Transform parent, Vector2 position, Vector2 size, Sprite sprite, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image)); obj.transform.SetParent(parent, false);
        var rect = (RectTransform)obj.transform; rect.anchoredPosition = position; rect.sizeDelta = size;
        var image = obj.GetComponent<Image>(); image.sprite = sprite; image.color = color; image.raycastTarget = false;
        if (sprite == Theme.panel || sprite == Theme.button) image.type = UnityEngine.UI.Image.Type.Sliced; return image;
    }
    private TextMeshProUGUI Text(string text, Transform parent, Vector2 position, Vector2 size, int fontSize)
    {
        var obj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI)); obj.transform.SetParent(parent, false);
        var rect = (RectTransform)obj.transform; rect.anchoredPosition = position; rect.sizeDelta = size;
        var label = obj.GetComponent<TextMeshProUGUI>(); label.font = Theme.font; label.fontSize = fontSize; label.text = text;
        label.alignment = TextAlignmentOptions.Center; label.color = Gold; label.raycastTarget = false; LocalizedText.Bind(label); return label;
    }
    private Button Button(string text, Transform parent, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction action)
    {
        var image = Image(text, parent, position, size, Theme.button, Color.white); image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
        Text(text, image.transform, Vector2.zero, size - new Vector2(10, 4), 20).color = Ink;
        image.gameObject.AddComponent<FrontEndButtonMotion>(); return button;
    }
    private void OnDestroy() { PlayerProfile.Changed -= OnProfile; }
    private void OnApplicationQuit() => FlushSettings();
}
