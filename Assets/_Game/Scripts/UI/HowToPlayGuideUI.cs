using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Layer 1 Player Guide: 3-tab bilingual (VI/EN) modal accessible from Camp Hub,
/// Lobby, Pause menu, or anytime via hotkey [H]. Pauses combat cleanly while open.
/// </summary>
public class HowToPlayGuideUI : MonoBehaviour
{
    private static HowToPlayGuideUI instance;
    private static readonly Color Gold = new Color(1f, 0.86f, 0.56f);
    private static readonly Color Cream = new Color(0.94f, 0.93f, 0.88f);
    private static readonly Color Muted = new Color(0.70f, 0.78f, 0.80f);
    private static readonly Color Ink = new Color(0.11f, 0.09f, 0.08f);
    private static readonly Color PanelBg = new Color(0.035f, 0.06f, 0.078f, 0.97f);
    private static readonly Color CardBg = new Color(0.06f, 0.10f, 0.125f, 0.92f);
    private static readonly Color BorderGold = new Color(0.76f, 0.61f, 0.34f, 0.95f);
    private static readonly Color TabActive = new Color(0.95f, 0.78f, 0.42f, 1f);
    private static readonly Color TabIdle = new Color(0.14f, 0.20f, 0.24f, 0.95f);

    private FrontEndTheme theme;
    private GameObject canvasRoot;
    private TextMeshProUGUI headerTitle;
    private TextMeshProUGUI closeLabel;
    private TextMeshProUGUI footerHint;
    private readonly Image[] tabImages = new Image[3];
    private readonly TextMeshProUGUI[] tabLabels = new TextMeshProUGUI[3];
    private TextMeshProUGUI leftHeading;
    private TextMeshProUGUI leftBody;
    private TextMeshProUGUI rightHeading;
    private TextMeshProUGUI rightBody;

    private int activeTab;
    private bool isOpen;
    private bool pausedCombat;
    private float previousTimeScale = 1f;

    public static bool IsOpen => instance != null && instance.isOpen;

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
        var ui = EnsureInstance(providedTheme);
        if (ui.isOpen) ui.HideInternal();
        else ui.ShowInternal();
    }

    public static void Show(FrontEndTheme providedTheme = null) => EnsureInstance(providedTheme).ShowInternal();

    public static void Hide()
    {
        if (instance != null && instance.isOpen) instance.HideInternal();
    }

    private void OnEnable() => GameLocalization.Changed += RefreshLanguage;
    private void OnDisable() => GameLocalization.Changed -= RefreshLanguage;

    private void OnDestroy()
    {
        if (pausedCombat)
        {
            Time.timeScale = previousTimeScale;
            pausedCombat = false;
        }
        if (instance == this) instance = null;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.H))
        {
            if (isOpen) HideInternal();
            else if (CanOpenWithHotkey()) ShowInternal();
            return;
        }

        if (!isOpen) return;

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            HideInternal();
            return;
        }

        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectTab(0);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectTab(1);
        else if (Input.GetKeyDown(KeyCode.Alpha3)) SelectTab(2);
    }

    private static bool CanOpenWithHotkey()
    {
        if (GameManager.Instance != null)
        {
            var state = GameManager.Instance.State;
            return state == RunState.Playing || state == RunState.Paused || state == RunState.Ready;
        }
        return FindFirstObjectByType<CampHub>() != null;
    }

    private void ShowInternal()
    {
        EnsureUI();
        if (isOpen) return;
        isOpen = true;
        canvasRoot.SetActive(true);

        if (GameManager.AllowsGameplay && Time.timeScale > 0f)
        {
            previousTimeScale = Time.timeScale;
            Time.timeScale = 0f;
            pausedCombat = true;
        }
        else
        {
            pausedCombat = false;
        }

        RefreshLanguage();
    }

    private void HideInternal()
    {
        if (!isOpen) return;
        isOpen = false;
        if (canvasRoot != null) canvasRoot.SetActive(false);

        if (pausedCombat)
        {
            if (GameManager.AllowsGameplay) Time.timeScale = previousTimeScale;
            pausedCombat = false;
        }
    }

    private void SelectTab(int index)
    {
        activeTab = Mathf.Clamp(index, 0, 2);
        RefreshContent();
    }

    private void RefreshLanguage()
    {
        if (canvasRoot == null || !isOpen) return;
        ApplyFonts();
        RefreshContent();
    }

    private TMP_FontAsset ResolveFont()
    {
        if (GameLocalization.IsVietnamese && GameLocalization.VietnameseFont != null)
            return GameLocalization.VietnameseFont;
        if (theme != null && theme.font != null) return theme.font;
        if (GameLocalization.VietnameseFont != null) return GameLocalization.VietnameseFont;
        return TMP_Settings.defaultFontAsset;
    }

    private void ApplyFonts()
    {
        var font = ResolveFont();
        if (font == null) return;
        foreach (var label in canvasRoot.GetComponentsInChildren<TextMeshProUGUI>(true))
            label.font = font;
    }

    private void EnsureUI()
    {
        if (canvasRoot != null) return;

        canvasRoot = new GameObject("Guide Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasRoot.transform.SetParent(transform, false);
        var canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 520;

        var scaler = canvasRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        // Dim backdrop (blocks clicks behind guide)
        var backdrop = MakeImage("Backdrop", canvasRoot.transform, Vector2.zero, Vector2.zero, null, new Color(0.01f, 0.02f, 0.03f, 0.84f));
        Stretch(backdrop.rectTransform, 0f);
        backdrop.raycastTarget = true;

        // Outer frame
        Sprite panelSprite = theme != null ? theme.panel : null;
        var frame = MakeImage("Guide Frame", canvasRoot.transform, Vector2.zero, new Vector2(1080, 600), panelSprite, panelSprite != null ? Color.white : BorderGold);
        if (panelSprite != null) frame.type = Image.Type.Sliced;

        var inner = MakeImage("Inner Shade", frame.transform, Vector2.zero, Vector2.zero, null, PanelBg);
        Stretch(inner.rectTransform, panelSprite != null ? 24f : 4f);

        // Header
        headerTitle = MakeText("Header Title", inner.transform, new Vector2(-80, 244), new Vector2(760, 42), 28, Gold, TextAlignmentOptions.MidlineLeft);
        headerTitle.fontStyle = FontStyles.Bold;

        var closeBtn = MakeButton("Close Button", inner.transform, new Vector2(415, 244), new Vector2(150, 36), "", HideInternal, out closeLabel);
        closeBtn.GetComponent<Image>().color = TabActive;
        closeLabel.color = Ink;
        closeLabel.fontSize = 18;
        closeLabel.fontStyle = FontStyles.Bold;

        // Divider line
        MakeImage("Top Rule", inner.transform, new Vector2(0, 214), new Vector2(980, 2), null, new Color(0.76f, 0.61f, 0.34f, 0.45f));

        // 3 Tab Buttons
        float[] tabX = { -325f, 0f, 325f };
        for (int i = 0; i < 3; i++)
        {
            int idx = i;
            var btn = MakeButton("Tab " + i, inner.transform, new Vector2(tabX[i], 178), new Vector2(310, 42), "", () => SelectTab(idx), out tabLabels[i]);
            tabImages[i] = btn.GetComponent<Image>();
            tabLabels[i].fontSize = 17;
            tabLabels[i].fontStyle = FontStyles.Bold;
        }

        // Two content cards
        var leftCard = MakeImage("Left Card", inner.transform, new Vector2(-248, -32), new Vector2(476, 356), null, CardBg);
        MakeImage("Left Accent", leftCard.transform, new Vector2(0, 176), new Vector2(476, 3), null, BorderGold);
        leftHeading = MakeText("Left Heading", leftCard.transform, new Vector2(0, 146), new Vector2(440, 34), 21, Gold, TextAlignmentOptions.MidlineLeft);
        leftHeading.fontStyle = FontStyles.Bold;
        leftBody = MakeText("Left Body", leftCard.transform, new Vector2(0, -18), new Vector2(440, 290), 17, Cream, TextAlignmentOptions.TopLeft);
        leftBody.lineSpacing = 6f;

        var rightCard = MakeImage("Right Card", inner.transform, new Vector2(248, -32), new Vector2(476, 356), null, CardBg);
        MakeImage("Right Accent", rightCard.transform, new Vector2(0, 176), new Vector2(476, 3), null, BorderGold);
        rightHeading = MakeText("Right Heading", rightCard.transform, new Vector2(0, 146), new Vector2(440, 34), 21, Gold, TextAlignmentOptions.MidlineLeft);
        rightHeading.fontStyle = FontStyles.Bold;
        rightBody = MakeText("Right Body", rightCard.transform, new Vector2(0, -18), new Vector2(440, 290), 17, Cream, TextAlignmentOptions.TopLeft);
        rightBody.lineSpacing = 6f;

        // Footer
        footerHint = MakeText("Footer Hint", inner.transform, new Vector2(0, -242), new Vector2(960, 28), 16, Muted, TextAlignmentOptions.Center);

        canvasRoot.SetActive(false);
    }

    private void RefreshContent()
    {
        bool vi = GameLocalization.IsVietnamese;

        headerTitle.text = vi ? "CẨM NANG SINH TỒN  ·  WHISPER OF EREVALE" : "SURVIVOR'S GUIDE  ·  WHISPER OF EREVALE";
        closeLabel.text = vi ? "ĐÓNG [ESC]" : "CLOSE [ESC]";
        footerHint.text = vi
            ? "[1 / 2 / 3] Chuyển mục    |    [H] hoặc [ESC] Đóng cẩm nang"
            : "[1 / 2 / 3] Switch Tabs    |    [H] or [ESC] Close Guide";

        string[] tabs = vi
            ? new[] { "1. ĐIỀU KHIỂN & VỌNG ÂM", "2. ĐẠN & NGUYÊN TỐ", "3. TRẠI, THẺ & BOSS" }
            : new[] { "1. CONTROLS & ECHO", "2. AMMO & SYNERGIES", "3. CAMP, CARDS & BOSS" };

        for (int i = 0; i < 3; i++)
        {
            bool active = i == activeTab;
            tabImages[i].color = active ? TabActive : TabIdle;
            tabLabels[i].text = tabs[i];
            tabLabels[i].color = active ? Ink : Gold;
        }

        if (activeTab == 0)
        {
            if (vi)
            {
                leftHeading.text = "PHÍM ĐIỀU KHIỂN CHÍNH";
                leftBody.text =
                    "<color=#F5D076><b>WASD / Mũi tên</b></color>  Di chuyển\n" +
                    "<color=#F5D076><b>Chuột trái (LMB)</b></color>  Bắn súng · gắn Ấn Vọng Âm\n" +
                    "<color=#F5D076><b>Chuột phải (RMB)</b></color>  Đâm Thương · kích nổ Ấn\n" +
                    "<color=#F5D076><b>Q</b></color>  Chuyển đổi 3 loại đạn\n" +
                    "<color=#F5D076><b>F</b></color>  Nạp đạn · kích nổ toàn bộ đạn Ghim\n" +
                    "<color=#F5D076><b>Space</b></color>  Lướt né đòn (Dash)\n" +
                    "<color=#F5D076><b>Z</b></color>  Kỹ năng Chạy nhanh (10 giây)\n" +
                    "<color=#F5D076><b>R</b></color>  Thức Tỉnh (Tuyệt kỹ khi đầy Mana)\n" +
                    "<color=#F5D076><b>ESC / H</b></color>  Tạm dừng / Mở Cẩm nang";

                rightHeading.text = "VÒNG LẶP COMBO VỌNG ÂM";
                rightBody.text =
                    "<color=#7BE3F5><b>Bước 1 · Gắn Ấn (LMB)</b></color>\n" +
                    "Mỗi phát súng gắn <b>Ấn Vọng Âm</b> lên kẻ địch (tồn tại 4 giây).\n\n" +
                    "<color=#F5D076><b>Bước 2 · Kích Nổ (RMB)</b></color>\n" +
                    "Đâm Thương trúng địch đang mang Ấn sẽ kích nổ sóng xung kích gây sát thương diện rộng!\n\n" +
                    "<color=#7BE3F5><b>Bước 3 · Khiên Hộ Thể Lam</b></color>\n" +
                    "Kích nổ thành công sẽ ban cho bạn <b>Khiên Lam</b> chặn đòn đánh tiếp theo.\n\n" +
                    "<color=#A8C4C8><i>Mẹo: Bắn → Đâm thương đều tay giúp vừa dọn đàn quái vừa giữ khiên sống sót cực bền!</i></color>";
            }
            else
            {
                leftHeading.text = "CORE CONTROLS";
                leftBody.text =
                    "<color=#F5D076><b>WASD / Arrows</b></color>  Move\n" +
                    "<color=#F5D076><b>Left Click (LMB)</b></color>  Fire Gun · apply Echo Mark\n" +
                    "<color=#F5D076><b>Right Click (RMB)</b></color>  Spear Thrust · detonate Mark\n" +
                    "<color=#F5D076><b>Q</b></color>  Cycle 3 Ammo Types\n" +
                    "<color=#F5D076><b>F</b></color>  Reload · detonate pinned spikes\n" +
                    "<color=#F5D076><b>Space</b></color>  Dash / Evade\n" +
                    "<color=#F5D076><b>Z</b></color>  Sprint Skill (10s speed boost)\n" +
                    "<color=#F5D076><b>R</b></color>  Awakening Ultimate (100% Mana)\n" +
                    "<color=#F5D076><b>ESC / H</b></color>  Pause / Toggle Guide";

                rightHeading.text = "ECHO RESONANCE COMBO";
                rightBody.text =
                    "<color=#7BE3F5><b>Step 1 · Mark (LMB)</b></color>\n" +
                    "Gunshots apply an <b>Echo Mark</b> onto enemies for 4 seconds.\n\n" +
                    "<color=#F5D076><b>Step 2 · Detonate (RMB)</b></color>\n" +
                    "Landing a Spear Thrust on a marked enemy triggers an AoE shockwave burst!\n\n" +
                    "<color=#7BE3F5><b>Step 3 · Cyan Guard Shield</b></color>\n" +
                    "A successful detonation grants a <b>Cyan Guard</b> that absorbs the next incoming hit.\n\n" +
                    "<color=#A8C4C8><i>Tip: Alternate gunfire and spear thrusts to clear packs while keeping your shield up!</i></color>";
            }
        }
        else if (activeTab == 1)
        {
            if (vi)
            {
                leftHeading.text = "3 LOẠI ĐẠN CHIẾN THUẬT (PHÍM Q)";
                leftBody.text =
                    "<color=#F5D076><b>1. Đạn Nảy · RICOCHET (12 viên)</b></color>\n" +
                    "Nảy liên tiếp sang mục tiêu lân cận. Kết hợp Băng sẽ tách mảnh lan rộng.\n\n" +
                    "<color=#7BE3F5><b>2. Đạn Ghim · PIN (8 viên)</b></color>\n" +
                    "Găm tối đa 3 mũi ghim lên quái. Nhấn <b>[F] Nạp đạn</b> để kích nổ toàn bộ mũi ghim cùng lúc (kết hợp Sét tạo Mạch Điện!).\n\n" +
                    "<color=#C9A0FF><b>3. Đạn Hồi · RETURN (6 viên)</b></color>\n" +
                    "Bay xuyên qua địch rồi quay ngược như boomerang, cắt sát thương lần thứ 2 trên đường về.";

                rightHeading.text = "4 CỘNG HƯỞNG NGUYÊN TỐ";
                rightBody.text =
                    "<color=#7BE3F5><b>Băng + Đâm Thương (RMB)</b></color>\n" +
                    "→ <b>Băng Toái</b>: Đập vỡ mục tiêu đóng băng, bắn mảnh băng ra xung quanh.\n\n" +
                    "<color=#F5A26B><b>Băng + Thiêu Đốt</b></color>\n" +
                    "→ <b>Mây Hơi Nước</b>: Tạo vùng sương nóng làm chậm và rút máu liên tục.\n\n" +
                    "<color=#FF785A><b>Trọng Trường + Lửa</b></color>\n" +
                    "→ <b>Lò Luyện</b>: Hút đàn quái vào tâm lửa thiêu đốt cực mạnh.\n\n" +
                    "<color=#C9A0FF><b>Trọng Trường + Đạn</b></color>\n" +
                    "→ <b>Hấp Thụ & Bùng Nổ 360°</b>: Gom đạn rồi phóng tỏa ra tứ phía!";
            }
            else
            {
                leftHeading.text = "3 TACTICAL AMMO TYPES (KEY Q)";
                leftBody.text =
                    "<color=#F5D076><b>1. RICOCHET (12 rounds)</b></color>\n" +
                    "Bounces to nearby targets. Splits into frost shards when paired with Ice.\n\n" +
                    "<color=#7BE3F5><b>2. PIN (8 rounds)</b></color>\n" +
                    "Sticks up to 3 spikes into enemies. Press <b>[F] Reload</b> to detonate all pins at once (forms Lightning Circuits with Shock!).\n\n" +
                    "<color=#C9A0FF><b>3. RETURN (6 rounds)</b></color>\n" +
                    "Pierces forward and boomerangs back, slicing through enemies a second time.";

                rightHeading.text = "4 ELEMENTAL SYNERGIES";
                rightBody.text =
                    "<color=#7BE3F5><b>Frozen + Spear Thrust (RMB)</b></color>\n" +
                    "→ <b>Ice Shatter</b>: Breaks frozen targets into an AoE shard burst.\n\n" +
                    "<color=#F5A26B><b>Frozen + Burn</b></color>\n" +
                    "→ <b>Steam Cloud</b>: Lingering scalding mist that slows and damages foes.\n\n" +
                    "<color=#FF785A><b>Gravity + Flame</b></color>\n" +
                    "→ <b>Furnace</b>: Pulls enemies into a blazing vortex.\n\n" +
                    "<color=#C9A0FF><b>Gravity + Bullets</b></color>\n" +
                    "→ <b>Capture & 360° Burst</b>: Orbits bullets then unleashes them outward!";
            }
        }
        else
        {
            if (vi)
            {
                leftHeading.text = "TRẠI LỮ HÀNH & THẺ ĐỘ HIẾM";
                leftBody.text =
                    "<color=#F5D076><b>Thương Nhân Trại (E)</b></color>\n" +
                    "Dùng Vàng kiếm được sau mỗi trận để nâng cấp vĩnh viễn: Máu tối đa, Tầm hút ngọc, Mana đầu trận, Sát thương, Tốc nạp, Lướt nhanh.\n\n" +
                    "<color=#F5D076><b>Cổng Viễn Chinh (E)</b></color>\n" +
                    "Chọn 1 trong 4 Vùng Đất để chinh phục theo tiến trình.\n\n" +
                    "<color=#F5D076><b>4 Bậc Thẻ Nâng Cấp Trong Trận</b></color>\n" +
                    "<color=#B8C0C4>■ Thường</color>  ·  <color=#5EB8FF>■ Hiếm</color>  ·  <color=#C97BFF>■ Sử Thi</color>  ·  <color=#FFD25A>■ Huyền Thoại</color>";

                rightHeading.text = "ĐẤU BOSS & GIAI ĐOẠN 2";
                rightBody.text =
                    "<color=#F5D076><b>Sống Sót 3 Phút</b></color>\n" +
                    "Thu thập Ngọc EXP để lên cấp nhanh và hoàn thiện bộ kỹ năng trước khi Boss xuất hiện.\n\n" +
                    "<color=#FF785A><b>Biến Hình 50% HP (Phase 2)</b></color>\n" +
                    "Khi Boss mất nửa máu, nó nổi giận bước vào <b>Giai đoạn 2</b> với tốc độ và chuỗi chiêu mới nguy hiểm hơn!\n\n" +
                    "<color=#7BE3F5><b>Mẹo Hạ Boss</b></color>\n" +
                    "Luôn giữ <b>Lướt (Space)</b> cho đòn diện rộng, và dùng <b>LMB → RMB</b> lấy Khiên Lam trước khi áp sát.";
            }
            else
            {
                leftHeading.text = "CAMP HUB & RARITY CARDS";
                leftBody.text =
                    "<color=#F5D076><b>Camp Merchant (E)</b></color>\n" +
                    "Spend Gold earned from runs on permanent upgrades: Max HP, Gem Reach, Starting Mana, Damage, Reload Speed, Quickstep.\n\n" +
                    "<color=#F5D076><b>Expedition Gate (E)</b></color>\n" +
                    "Choose from 4 distinct biomes as you unlock them.\n\n" +
                    "<color=#F5D076><b>4 In-Run Upgrade Rarities</b></color>\n" +
                    "<color=#B8C0C4>■ Common</color>  ·  <color=#5EB8FF>■ Rare</color>  ·  <color=#C97BFF>■ Epic</color>  ·  <color=#FFD25A>■ Legendary</color>";

                rightHeading.text = "BOSS ENCOUNTERS & PHASE 2";
                rightBody.text =
                    "<color=#F5D076><b>Survive 3 Minutes</b></color>\n" +
                    "Collect EXP Gems to level up and assemble elemental synergies before the Stage Boss arrives.\n\n" +
                    "<color=#FF785A><b>50% HP Phase 2 Transform</b></color>\n" +
                    "At half health, every Boss shifts into <b>Phase 2</b> with faster tempo and deadlier attack patterns!\n\n" +
                    "<color=#7BE3F5><b>Boss Survival Tip</b></color>\n" +
                    "Save <b>Dash (Space)</b> for telegraphed AoEs, and refresh your Cyan Guard with <b>LMB → RMB</b>.";
            }
        }
    }

    private static Image MakeImage(string name, Transform parent, Vector2 position, Vector2 size, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private TextMeshProUGUI MakeText(string name, Transform parent, Vector2 position, Vector2 size, float fontSize, Color color, TextAlignmentOptions align)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var label = go.GetComponent<TextMeshProUGUI>();
        label.font = ResolveFont();
        label.fontSize = fontSize;
        label.color = color;
        label.alignment = align;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        return label;
    }

    private Button MakeButton(string name, Transform parent, Vector2 position, Vector2 size, string text, UnityEngine.Events.UnityAction onClick, out TextMeshProUGUI label)
    {
        var img = MakeImage(name, parent, position, size, null, TabIdle);
        img.raycastTarget = true;
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        label = MakeText(name + " Label", img.transform, Vector2.zero, size - new Vector2(12, 4), 18, Gold, TextAlignmentOptions.Center);
        label.text = text;
        return btn;
    }

    private static void Stretch(RectTransform rect, float inset)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * inset;
        rect.offsetMax = Vector2.one * -inset;
    }
}
