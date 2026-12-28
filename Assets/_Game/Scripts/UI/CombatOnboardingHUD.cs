using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Layer 2 Player Guide: Lightweight, non-blocking first-run combat checklist.
/// Appears in the top-right corner during the player's first combat run only,
/// auto-ticks 3 core actions (move, dash through a marked enemy, pick up a gem and choose a card),
/// then saves tutorialDone = true to PlayerProfile and fades out cleanly.
/// </summary>
public class CombatOnboardingHUD : MonoBehaviour
{
    private static CombatOnboardingHUD instance;
    private static readonly Color BgColor = new Color(0.03f, 0.055f, 0.07f, 0.82f);
    private static readonly Color BorderColor = new Color(0.78f, 0.64f, 0.36f, 0.85f);
    private static readonly Color Gold = new Color(1f, 0.86f, 0.56f);
    private static readonly Color PendingColor = new Color(0.92f, 0.92f, 0.88f);
    private static readonly Color DoneColor = new Color(0.45f, 0.95f, 0.65f);
    private static readonly Color HintColor = new Color(0.66f, 0.78f, 0.82f);

    private GameObject canvasRoot;
    private CanvasGroup group;
    private TextMeshProUGUI titleLabel;
    private TextMeshProUGUI[] stepLabels = new TextMeshProUGUI[3];
    private TextMeshProUGUI hintLabel;

    private VongAmCombat vongAm;
    private ExperienceManager experience;
    private InputHandler input;
    private bool stepMoveDone;
    private bool stepDashDone;
    private bool stepCardDone;
    // Totals seen when the checklist starts, so earlier progress in this run does not tick a step.
    private int startDetonations = -1, startLevel = -1;
    private bool completed;
    private float completedAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => instance = null;

    /// <summary>Called by Settings > Replay tutorial so the checklist starts from step one.</summary>
    public static void ResetProgress()
    {
        if (instance == null) return;
        instance.stepMoveDone = instance.stepDashDone = instance.stepCardDone = false;
        instance.startDetonations = instance.startLevel = -1;
        instance.completed = false;
        if (instance.canvasRoot != null) instance.canvasRoot.SetActive(false);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("CombatOnboardingHUD");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<CombatOnboardingHUD>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        GameLocalization.Changed += RefreshText;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameLocalization.Changed -= RefreshText;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        vongAm = null;
        experience = null;
        input = null;
        startDetonations = startLevel = -1;
        if (canvasRoot != null) canvasRoot.SetActive(false);
    }

    private void Update()
    {
        if (PlayerProfile.Current.tutorialDone && !completed)
        {
            if (canvasRoot != null && canvasRoot.activeSelf) canvasRoot.SetActive(false);
            return;
        }

        if (GameManager.Instance == null || GameManager.Instance.State != RunState.Playing || HowToPlayGuideUI.IsOpen || BossTime)
        {
            if (canvasRoot != null && canvasRoot.activeSelf) canvasRoot.SetActive(false);
            return;
        }

        if (completed)
        {
            float elapsed = Time.unscaledTime - completedAt;
            if (elapsed >= 3.8f)
            {
                if (canvasRoot != null) canvasRoot.SetActive(false);
                completed = false;
                return;
            }
            if (canvasRoot != null && !canvasRoot.activeSelf) canvasRoot.SetActive(true);
            if (group != null) group.alpha = elapsed < 2.6f ? 1f : Mathf.Clamp01(1f - (elapsed - 2.6f) / 1.2f);
            return;
        }

        EnsureUI();
        if (!canvasRoot.activeSelf)
        {
            canvasRoot.SetActive(true);
            if (group != null) group.alpha = 1f;
            RefreshText();
        }

        if (vongAm == null) vongAm = FindFirstObjectByType<VongAmCombat>();
        if (experience == null) experience = FindFirstObjectByType<ExperienceManager>();
        if (input == null) input = FindFirstObjectByType<InputHandler>();
        if (startDetonations < 0 && vongAm != null) startDetonations = vongAm.Detonations;
        if (startLevel < 0 && experience != null) startLevel = experience.currentLevel;

        bool changed = false;

        if (!stepMoveDone && input != null && input.moveInput.sqrMagnitude > 0f)
        {
            stepMoveDone = true;
            changed = true;
        }

        if (!stepDashDone && vongAm != null && vongAm.Detonations > startDetonations)
        {
            stepDashDone = true;
            changed = true;
        }

        // Back in the Playing state with a higher level: the card for it has been chosen.
        if (!stepCardDone && experience != null && experience.currentLevel > startLevel)
        {
            stepCardDone = true;
            changed = true;
        }

        if (changed)
        {
            RefreshText();
            if (stepMoveDone && stepDashDone && stepCardDone)
            {
                completed = true;
                completedAt = Time.unscaledTime;
                PlayerProfile.MarkTutorialDone();
                RefreshText();
            }
        }
    }

    // The boss fight needs the whole screen; unfinished steps come back in the next run.
    private static bool BossTime => GameManager.Instance.RequiresBossVictory && GameManager.Instance.RemainingTime <= 0f;

    private void EnsureUI()
    {
        if (canvasRoot != null) return;

        canvasRoot = new GameObject("Onboarding Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasRoot.transform.SetParent(transform, false);
        var canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 210;

        var scaler = canvasRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        // Top-right corner box, strictly non-raycast so it NEVER blocks mouse aim or clicks
        var panelGo = new GameObject("Checklist Panel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        panelGo.transform.SetParent(canvasRoot.transform, false);
        var rect = (RectTransform)panelGo.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition = new Vector2(-16f, -96f); // Below the kill combo badge.
        rect.sizeDelta = new Vector2(316f, 136f);

        var bg = panelGo.GetComponent<Image>();
        var kit = GothicUIKit.Load(); bg.sprite = kit != null ? kit.pill : null; bg.type = Image.Type.Sliced; bg.color = kit != null ? Color.white : BgColor;
        bg.raycastTarget = false;
        group = panelGo.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        titleLabel = MakeLine("Title", panelGo.transform, -10f, 16f, Gold, FontStyles.Normal);
        stepLabels[0] = MakeLine("Step 1", panelGo.transform, -36f, 16f, PendingColor, FontStyles.Normal);
        stepLabels[1] = MakeLine("Step 2", panelGo.transform, -58f, 16f, PendingColor, FontStyles.Normal);
        stepLabels[2] = MakeLine("Step 3", panelGo.transform, -80f, 16f, PendingColor, FontStyles.Normal);
        hintLabel = MakeLine("Hint", panelGo.transform, -106f, 16f, HintColor, FontStyles.Normal);

        canvasRoot.SetActive(false);
    }

    private TextMeshProUGUI MakeLine(string name, Transform parent, float yFromTop, float fontSize, Color color, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, yFromTop);
        rect.sizeDelta = new Vector2(-24f, 20f);

        var label = go.GetComponent<TextMeshProUGUI>();
        label.font = ResolveFont();
        label.fontSize = fontSize;
        label.fontStyle = style; label.enableAutoSizing = true; label.fontSizeMin = 11f; label.fontSizeMax = fontSize; label.textWrappingMode = TextWrappingModes.NoWrap;
        label.color = color;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        return label;
    }

    private static TMP_FontAsset ResolveFont()
    {
        if (GameLocalization.VietnameseFont != null) return GameLocalization.VietnameseFont;
        return TMP_Settings.defaultFontAsset;
    }

    private void RefreshText()
    {
        if (canvasRoot == null) return;
        var font = ResolveFont();
        bool vi = GameLocalization.IsVietnamese;

        titleLabel.font = font;
        hintLabel.font = font;
        titleLabel.text = completed
            ? (vi ? "HOÀN TẤT HƯỚNG DẪN CƠ BẢN!" : "BASICS COMPLETE!")
            : (vi ? "LÀM QUEN CHIẾN ĐẤU" : "COMBAT BASICS");
        titleLabel.color = completed ? DoneColor : Gold;

        string[] texts = vi
            ? new[] { "Di chuyển bằng [WASD]", "Nhấn [Space] lao xuyên quái có Ấn", "Nhặt ngọc, lên cấp và chọn thẻ" }
            : new[] { "Move with [WASD]", "Press [Space] through a marked enemy", "Pick up gems, then choose a card" };

        bool[] states = { stepMoveDone, stepDashDone, stepCardDone };
        for (int i = 0; i < 3; i++)
        {
            stepLabels[i].font = font;
            stepLabels[i].text = (states[i] ? "[x] " : "[ ] ") + texts[i];
            stepLabels[i].color = states[i] ? DoneColor : PendingColor;
        }

        hintLabel.text = PlayerProfile.SimpleControls
            ? (vi ? "Súng tự bắn và gắn Ấn. [H] mở Cẩm Nang" : "The gun fires and marks by itself. [H] Guide")
            : (vi ? "Giữ chuột trái để bắn và gắn Ấn. [H] Cẩm Nang" : "Hold left click to fire and mark. [H] Guide");
    }
}
