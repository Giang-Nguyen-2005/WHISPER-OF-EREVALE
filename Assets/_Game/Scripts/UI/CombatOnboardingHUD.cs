using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Layer 2 Player Guide: Lightweight, non-blocking first-run combat checklist.
/// Appears in the top-right corner during the player's first combat run only,
/// auto-ticks 3 core actions (LMB Mark, RMB Detonate/Guard, Q Ammo or Space Dash),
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
    private PlayerMovement movement;
    private bool stepMarkDone;
    private bool stepDetonateDone;
    private bool stepMoveTechDone;
    private bool completed;
    private float completedAt;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => instance = null;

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
        movement = null;
        if (canvasRoot != null) canvasRoot.SetActive(false);
    }

    private void Update()
    {
        if (PlayerProfile.Current.tutorialDone && !completed)
        {
            if (canvasRoot != null && canvasRoot.activeSelf) canvasRoot.SetActive(false);
            return;
        }

        if (GameManager.Instance == null || GameManager.Instance.State != RunState.Playing || HowToPlayGuideUI.IsOpen)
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
        if (movement == null) movement = FindFirstObjectByType<PlayerMovement>();

        bool changed = false;

        if (!stepMarkDone && vongAm != null && vongAm.MarkedEnemyCount > 0)
        {
            stepMarkDone = true;
            changed = true;
        }

        if (!stepDetonateDone && vongAm != null && vongAm.IsGuardActive)
        {
            stepMarkDone = true;
            stepDetonateDone = true;
            changed = true;
        }

        if (!stepMoveTechDone && (Input.GetKeyDown(KeyCode.Q) || Input.GetKeyDown(KeyCode.Space) || (movement != null && movement.isDashing)))
        {
            stepMoveTechDone = true;
            changed = true;
        }

        if (changed)
        {
            RefreshText();
            if (stepMarkDone && stepDetonateDone && stepMoveTechDone)
            {
                completed = true;
                completedAt = Time.unscaledTime;
                PlayerProfile.MarkTutorialDone();
                RefreshText();
            }
        }
    }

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
        rect.anchoredPosition = new Vector2(-18f, -86f);
        rect.sizeDelta = new Vector2(310f, 148f);

        var bg = panelGo.GetComponent<Image>();
        bg.color = BgColor;
        bg.raycastTarget = false;
        group = panelGo.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        // Gold top border accent
        var accent = new GameObject("Accent", typeof(RectTransform), typeof(Image));
        accent.transform.SetParent(panelGo.transform, false);
        var accentRect = (RectTransform)accent.transform;
        accentRect.anchorMin = new Vector2(0f, 1f);
        accentRect.anchorMax = new Vector2(1f, 1f);
        accentRect.pivot = new Vector2(0.5f, 1f);
        accentRect.anchoredPosition = Vector2.zero;
        accentRect.sizeDelta = new Vector2(0f, 3f);
        var accentImg = accent.GetComponent<Image>();
        accentImg.color = BorderColor;
        accentImg.raycastTarget = false;

        titleLabel = MakeLine("Title", panelGo.transform, -14f, 15, Gold, FontStyles.Bold);
        stepLabels[0] = MakeLine("Step 1", panelGo.transform, -42f, 13.5f, PendingColor, FontStyles.Normal);
        stepLabels[1] = MakeLine("Step 2", panelGo.transform, -68f, 13.5f, PendingColor, FontStyles.Normal);
        stepLabels[2] = MakeLine("Step 3", panelGo.transform, -94f, 13.5f, PendingColor, FontStyles.Normal);
        hintLabel = MakeLine("Hint", panelGo.transform, -124f, 12.5f, HintColor, FontStyles.Italic);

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
        rect.sizeDelta = new Vector2(-24f, 24f);

        var label = go.GetComponent<TextMeshProUGUI>();
        label.font = ResolveFont();
        label.fontSize = fontSize;
        label.fontStyle = style;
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
            ? new[]
            {
                (stepMarkDone ? "[✓] " : "[ ] ") + "Bắn [LMB] gắn Ấn Vọng Âm",
                (stepDetonateDone ? "[✓] " : "[ ] ") + "Đâm thương [RMB] nổ Ấn + Khiên",
                (stepMoveTechDone ? "[✓] " : "[ ] ") + "Đổi đạn [Q] hoặc Lướt [Space]"
            }
            : new[]
            {
                (stepMarkDone ? "[✓] " : "[ ] ") + "Shoot [LMB] to apply Echo Mark",
                (stepDetonateDone ? "[✓] " : "[ ] ") + "Spear [RMB] to detonate + Guard",
                (stepMoveTechDone ? "[✓] " : "[ ] ") + "Switch Ammo [Q] or Dash [Space]"
            };

        bool[] states = { stepMarkDone, stepDetonateDone, stepMoveTechDone };
        for (int i = 0; i < 3; i++)
        {
            stepLabels[i].font = font;
            stepLabels[i].text = texts[i];
            stepLabels[i].color = states[i] ? DoneColor : PendingColor;
        }

        hintLabel.text = vi ? "Nhấn [H] mở Cẩm Nang bất cứ lúc nào" : "Press [H] anytime for Full Guide";
    }
}
