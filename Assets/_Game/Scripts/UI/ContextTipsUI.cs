using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Player Guide layer 3: one-time contextual tips. Each tip waits for the moment it is
/// relevant (first gem, first level-up, mana full, elite hunt, boss arrival, low HP...),
/// shows once above the combat hotbar without blocking input, and is remembered in the
/// profile. Settings > Replay tutorial clears the list. Timers only run while the game
/// is in the Playing state, so pause and upgrade cards never eat a tip.
/// </summary>
public class ContextTipsUI : MonoBehaviour
{
    private sealed class Tip
    {
        public readonly string id, english, vietnamese;
        public Tip(string id, string english, string vietnamese) { this.id = id; this.english = english; this.vietnamese = vietnamese; }
    }

    private const float Duration = 6.5f, FadeIn = 0.25f, FadeOut = 0.6f, Gap = 1.4f;
    private const string Key = "#F5C062";

    private static readonly Dictionary<string, Tip> Tips = new Dictionary<string, Tip>
    {
        ["goal"] = new Tip("goal",
            $"Survive until the boss timer ends to grow stronger, then defeat the boss. Press <color={Key}>[H]</color> for the full guide.",
            $"Sống sót tới khi hết giờ để mạnh lên, rồi hạ boss. Nhấn <color={Key}>[H]</color> để mở Cẩm Nang."),
        ["gems"] = new Tip("gems",
            "Defeated enemies drop experience gems. Walk over them to level up.",
            "Quái bị hạ sẽ rơi ngọc kinh nghiệm. Đi qua để nhặt và lên cấp."),
        ["levelup"] = new Tip("levelup",
            "Each level lets you pick one card. Elemental cards evolve at level 5.",
            "Mỗi lần lên cấp được chọn một thẻ. Thẻ nguyên tố tiến hóa ở cấp 5."),
        ["reload"] = new Tip("reload",
            $"Empty magazines reload automatically. Press <color={Key}>[F]</color> to reload early.",
            $"Hết đạn sẽ tự nạp. Nhấn <color={Key}>[F]</color> để nạp sớm."),
        ["elemental"] = new Tip("elemental",
            "Elemental skills cast on their own. Watch their cooldowns in the top-left panel.",
            "Kỹ năng nguyên tố tự kích hoạt. Thời gian hồi hiện ở bảng góc trên bên trái."),
        ["awaken"] = new Tip("awaken",
            $"Mana is full! Press <color={Key}>[R]</color> to Awaken: rapid fire and extra speed for 6 seconds.",
            $"Đầy mana! Nhấn <color={Key}>[R]</color> để Thức Tỉnh: bắn liên thanh và tăng tốc trong 6 giây."),
        ["hunt"] = new Tip("hunt",
            "Elite hunt! Follow the arrow and defeat the elite within 30 seconds to earn a cache.",
            "Săn tinh anh! Theo mũi tên và hạ mục tiêu trong 30 giây để nhận rương."),
        ["cache"] = new Tip("cache",
            "A cache dropped. Walk over it to get XP, HP and mana.",
            "Rương đã rơi. Đi tới để nhận XP, HP và mana."),
        ["boss"] = new Tip("boss",
            "Boss fight! Step out of red warning zones, then strike while the boss is EXPOSED for +25% damage.",
            "Đánh boss! Né khỏi vùng cảnh báo đỏ, phản công khi boss LỘ ĐIỂM YẾU để gây thêm 25% sát thương."),
        ["enraged"] = new Tip("enraged",
            "Below half HP the boss is enraged: it attacks faster and calls more enemies.",
            "Dưới nửa máu boss cuồng nộ: ra đòn nhanh hơn và gọi thêm quái."),
        ["lowhp"] = new Tip("lowhp",
            $"Low HP! <color={Key}>[Space]</color> dashes through enemies without taking damage. Hit a marked enemy to gain a Guard that blocks one hit.",
            $"Máu thấp! <color={Key}>[Space]</color> để lướt xuyên quái mà không mất máu. Lướt trúng quái có Ấn sẽ được Khiên chặn một đòn."),
    };

    private static ContextTipsUI instance;

    private readonly List<Tip> queue = new List<Tip>();
    private readonly HashSet<string> requested = new HashSet<string>();
    private GameObject canvasRoot;
    private CanvasGroup group;
    private TextMeshProUGUI titleLabel, bodyLabel;
    private Tip showing;
    private float shownFor, gapLeft;

    private GameManager game;
    private GunWeapon gun;
    private UltimateController ultimate;
    private BountyDirector bounty;
    private ElementalSkills elemental;
    private bool sceneReferencesResolved;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() => instance = null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null) return;
        var go = new GameObject("ContextTipsUI");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<ContextTipsUI>();
    }

    /// <summary>Exposed for tests and debug menus.</summary>
    public static IReadOnlyCollection<string> TipIds => Tips.Keys;
    public static string TipText(string id, bool vietnamese) => Tips.TryGetValue(id, out Tip tip) ? (vietnamese ? tip.vietnamese : tip.english) : null;

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        GameLocalization.Changed += RefreshText;
        EnemyBase.Killed += OnEnemyKilled;
        PlayerEvents.OnLevelUp += OnLevelUp;
        PlayerEvents.OnHealthChanged += OnHealthChanged;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        GameLocalization.Changed -= RefreshText;
        EnemyBase.Killed -= OnEnemyKilled;
        PlayerEvents.OnLevelUp -= OnLevelUp;
        PlayerEvents.OnHealthChanged -= OnHealthChanged;
    }

    private void OnDestroy() { if (instance == this) instance = null; }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        queue.Clear();
        requested.Clear();
        showing = null;
        gapLeft = 0f;
        game = null; gun = null; ultimate = null; bounty = null; elemental = null;
        sceneReferencesResolved = false;
        if (canvasRoot != null) canvasRoot.SetActive(false);
    }

    private void OnEnemyKilled() => Request("gems");
    private void OnLevelUp(int level) { if (level >= 2) Request("levelup"); }
    private void OnHealthChanged(int current, int max)
    {
        if (current > 0 && max > 0 && current <= max * 0.35f) Request("lowhp", true);
    }

    private void Request(string id, bool urgent = false)
    {
        if (GameManager.Instance == null || requested.Contains(id) || PlayerProfile.HasSeenTip(id)) return;
        if (!Tips.TryGetValue(id, out Tip tip)) return;
        requested.Add(id);
        if (urgent) queue.Insert(0, tip); else queue.Add(tip);
    }

    private void Update()
    {
        if (game == null) game = GameManager.Instance;
        bool active = game != null && game.State == RunState.Playing && !HowToPlayGuideUI.IsOpen;
        if (!active)
        {
            if (canvasRoot != null && canvasRoot.activeSelf) canvasRoot.SetActive(false);
            return;
        }

        ResolveSceneReferences();
        DetectMoments();

        float dt = Time.unscaledDeltaTime;
        if (showing != null)
        {
            if (!canvasRoot.activeSelf) canvasRoot.SetActive(true);
            shownFor += dt;
            float alpha = shownFor < FadeIn ? shownFor / FadeIn : Mathf.Clamp01((Duration - shownFor) / FadeOut);
            group.alpha = alpha;
            if (shownFor >= Duration)
            {
                showing = null;
                gapLeft = Gap;
                canvasRoot.SetActive(false);
            }
            return;
        }

        if (gapLeft > 0f) { gapLeft -= dt; return; }
        if (queue.Count == 0) return;
        Show(queue[0]);
        queue.RemoveAt(0);
    }

    private void ResolveSceneReferences()
    {
        if (sceneReferencesResolved) return;
        sceneReferencesResolved = true;
        var combat = FindFirstObjectByType<PlayerCombat>();
        gun = combat != null ? combat.gunWeapon as GunWeapon : null;
        ultimate = FindFirstObjectByType<UltimateController>();
        bounty = game.GetComponent<BountyDirector>();
        if (bounty == null) bounty = FindFirstObjectByType<BountyDirector>();
        elemental = FindFirstObjectByType<ElementalSkills>();
    }

    // Polling a handful of cached fields is cheaper than adding events to every system.
    private void DetectMoments()
    {
        if (game.ElapsedTime > 1.5f) Request("goal");
        if (!PlayerProfile.SimpleControls && gun != null && gun.IsReloading) Request("reload");
        if (ultimate != null && !ultimate.isUltimateActive && ultimate.maxMana > 0 && ultimate.currentMana >= ultimate.maxMana) Request("awaken", true);
        if (elemental != null && (elemental.SnowLevel > 0 || elemental.GravityLevel > 0 || elemental.FlameLevel > 0)) Request("elemental");
        if (bounty != null)
        {
            if (bounty.Phase == BountyPhase.Warning || bounty.Phase == BountyPhase.Hunting) Request("hunt", true);
            else if (bounty.Phase == BountyPhase.Cache) Request("cache", true);
        }
        var boss = game.ActiveBoss;
        if (boss != null && !boss.IsDead)
        {
            Request("boss", true);
            if (boss.IsEnraged) Request("enraged", true);
        }
    }

    private void Show(Tip tip)
    {
        EnsureUI();
        showing = tip;
        shownFor = 0f;
        group.alpha = 0f;
        canvasRoot.SetActive(true);
        RefreshText();
        PlayerProfile.MarkTipSeen(tip.id);
    }

    private void RefreshText()
    {
        if (canvasRoot == null || showing == null) return;
        bool vi = GameLocalization.IsVietnamese;
        TMP_FontAsset font = GameLocalization.VietnameseFont != null ? GameLocalization.VietnameseFont : TMP_Settings.defaultFontAsset;
        titleLabel.font = font;
        bodyLabel.font = font;
        titleLabel.text = vi ? "MẸO" : "TIP";
        bodyLabel.text = vi ? showing.vietnamese : showing.english;
    }

    private void EnsureUI()
    {
        if (canvasRoot != null) return;
        canvasRoot = new GameObject("Context Tips Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        canvasRoot.transform.SetParent(transform, false);
        var canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 205;
        var scaler = canvasRoot.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        // Sits just above the combat hotbar; never a raycast target so aiming is never blocked.
        var panel = new GameObject("Tip Panel", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
        panel.transform.SetParent(canvasRoot.transform, false);
        var rect = (RectTransform)panel.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        // Sits above the combat hotbar and the player HP bar (which ends at y = 115 on this canvas).
        rect.anchoredPosition = new Vector2(0f, 112f);
        rect.sizeDelta = new Vector2(500f, 56f);
        var background = panel.GetComponent<Image>();
        var kit = GothicUIKit.Load(); background.sprite = kit != null ? kit.pill : null; background.type = Image.Type.Sliced;
        background.raycastTarget = false;
        group = panel.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;

        titleLabel = MakeLabel("Tip Title", panel.transform, new Vector2(16f, 0f), new Vector2(44f, 0f), 16f, new Color(1f, 0.86f, 0.56f), FontStyles.Normal);
        bodyLabel = MakeLabel("Tip Body", panel.transform, new Vector2(62f, 0f), new Vector2(-76f, 0f), 16f, new Color(0.93f, 0.93f, 0.88f), FontStyles.Normal);
        bodyLabel.enableAutoSizing = true;
        bodyLabel.fontSizeMin = 11f;
        bodyLabel.fontSizeMax = 16f;
        canvasRoot.SetActive(false);
    }

    private static TextMeshProUGUI MakeLabel(string name, Transform parent, Vector2 left, Vector2 width, float size, Color color, FontStyles style)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = new Vector2(0f, 0f);
        rect.anchorMax = width.x > 0f ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
        rect.pivot = new Vector2(0f, 0.5f);
        rect.anchoredPosition = new Vector2(left.x, 0f);
        rect.sizeDelta = new Vector2(width.x, -8f);
        var label = go.GetComponent<TextMeshProUGUI>();
        label.fontSize = size;
        label.fontStyle = style;
        label.color = color;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        label.outlineWidth = 0.18f;
        label.outlineColor = new Color32(10, 12, 16, 220);
        return label;
    }
}
