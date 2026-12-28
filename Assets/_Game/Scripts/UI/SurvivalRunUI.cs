using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// This component belongs to GroundCleanA. The existing combat HUD and cards stay in use.
[RequireComponent(typeof(GameManager))]
public class SurvivalRunUI : MonoBehaviour
{
    private static readonly Color Echo = new Color(0.44f, 0.94f, 1f), Reward = new Color(1f, 0.8f, 0.34f);
    private GameManager game;
    private TMP_FontAsset font;
    private GothicUIKit kit;
    private GameObject overlay;
    private TextMeshProUGUI heading, details, primaryLabel, secondaryLabel, clock, ultimateHint, elementalHint, encounterHint, bossHealthText, bossNameText, bossWarningText;
    private EnemySpawner spawner;
    private GameObject bossBar, clockRoot, bossWarning, elementalPill, hotbarRoot, bossBannerRoot;
    private PixelBar bossHealth;
    private string warningText, elementalText;
    private CanvasGroup bossBannerGroup;
    private TextMeshProUGUI bossBannerSub, bossBannerTitle;
    private Image bossBannerBorder;
    private Image warningMeter;
    private int lastBossHp = -1;
    private float hitFlashUntil;
    private bool victoryBanner;
    private BossEnemy announcedBoss;
    private bool announcedPhase2;
    private float bossBannerEnd, bossBannerDuration;

    private GunWeapon gun;
    private AmmoLoadout ammo;

    private ElementalSkills elemental;
    private SkillAscension ascension;
    private PlayerMovement movement;
    private Button secondary, pauseButton;
    private UltimateController ultimate;
    private PlayerCombat combat;
    private FrontEndUI frontEnd;
    private int displayedSecond = -1;
    private string stageText;
    private float stageShownAt = -100f;
    private const float StageTitleSeconds = 3f, StageFadeSeconds = 0.6f;

    // Hotbar slots are laid out from the visible set (ammo hides with auto-aim).
    private SkillSlot ammoSlot, dashSlot, ultSlot;
    private int hotbarLayoutKey = -1;

    // Bottom edge of the pause button / elemental panel column, for whatever is stacked under it.
    public float LeftColumnBottom => elementalPill != null && elementalPill.activeSelf
        ? ElementalTop - ((RectTransform)elementalPill.transform).sizeDelta.y : -46f;
    private const float ElementalTop = -54f;
    private static readonly Color WarningColor = new Color(1f, 0.70f, 0.42f), ExposedColor = new Color(0.55f, 0.98f, 0.86f);

    private void Awake()
    {
        game = GetComponent<GameManager>();
        frontEnd = GetComponent<FrontEndUI>();
        kit = GothicUIKit.Load();
        var existingText = FindFirstObjectByType<TextMeshProUGUI>(FindObjectsInactive.Include);
        font = GameLocalization.VietnameseFont != null ? GameLocalization.VietnameseFont : (existingText != null ? existingText.font : TMP_Settings.defaultFontAsset);
        BuildInterface();
    }

    private void OnEnable() => game.StateChanged += Refresh;
    private void OnDisable() => game.StateChanged -= Refresh;
    private void Start()
    {
        ultimate = FindFirstObjectByType<UltimateController>();
        combat = FindFirstObjectByType<PlayerCombat>();
        elemental = FindFirstObjectByType<ElementalSkills>();
        ascension = FindFirstObjectByType<SkillAscension>();
        movement = FindFirstObjectByType<PlayerMovement>();
        spawner = FindFirstObjectByType<EnemySpawner>();
        ammo = FindFirstObjectByType<AmmoLoadout>();
        if (combat != null) gun = combat.gunWeapon as GunWeapon;
        Refresh(game.State);
    }

    private void Update()
    {
        int seconds = Mathf.CeilToInt(game.RemainingTime);
        if (seconds != displayedSecond)
        {
            // Only the timer stays on screen; kills are summarized on the results page.
            displayedSecond = seconds;
            clock.text = game.RequiresBossVictory ? seconds > 0 ? $"BOSS IN  {seconds / 60:00}:{seconds % 60:00}" : "BOSS FIGHT" : $"SURVIVE  {seconds / 60:00}:{seconds % 60:00}";
        }
        bool showEncounter = game.RequiresBossVictory && (game.State == RunState.Playing || game.State == RunState.Paused || game.State == RunState.Upgrading);
        bool hintVisible = false;
        BossEnemy boss = game.ActiveBoss;
        bool showBoss = showEncounter && boss != null && !boss.IsDead;
        bossBar.SetActive(showBoss);
        // Once the timer is over the slim boss bar takes the clock's place.
        clockRoot.SetActive(!(game.RequiresBossVictory && seconds <= 0));
        bool combatVisible = game.State == RunState.Playing && !HowToPlayGuideUI.IsOpen;
        UpdateWarning(showBoss && combatVisible ? boss : null, !showBoss && combatVisible && spawner != null && spawner.SurgeIncoming);
        if (showEncounter)
        {
            string text = seconds <= 10 ? "THE BOSS APPROACHES" : spawner != null ? spawner.StageTitle : "PREPARE FOR THE BOSS";
            // Stage / wave titles flash for a few seconds when they change, then fade away.
            if (text != stageText) { stageText = text; stageShownAt = Time.time; }
            if (encounterHint.text != text) encounterHint.text = text;
            float shown = Time.time - stageShownAt;
            float stageAlpha = showBoss ? 0f : Mathf.Clamp01((StageTitleSeconds - shown) / StageFadeSeconds);
            if (game.State != RunState.Playing) stageAlpha = 0f; // Never over the cards.
            hintVisible = stageAlpha > 0f;
            Color hintColor = new Color(1f, 0.85f, 0.55f);
            hintColor.a = stageAlpha;
            encounterHint.color = hintColor;
            if (showBoss)
            {
                bossHealth.SetColor(boss.IsEnraged ? new Color(1f, 0.36f, 0.16f) : PixelBar.Health);
                if (!Mathf.Approximately(bossHealth.Value, boss.HealthFraction)) bossHealth.Set(boss.HealthFraction);
                if (boss != announcedBoss || lastBossHp != boss.CurrentHealth)
                {
                    hitFlashUntil = boss == announcedBoss && boss.CurrentHealth < lastBossHp ? Time.time + 0.10f : 0f;
                    lastBossHp = boss.CurrentHealth;
                    bossHealthText.text = $"{lastBossHp} / {boss.MaxHealth}";
                }
                bossHealthText.color = Time.time < hitFlashUntil ? (boss.IsExposed ? ExposedColor : WarningColor) : Color.white;
                if (boss != announcedBoss || boss.IsEnraged != announcedPhase2)
                    bossNameText.text = boss.DisplayName + (boss.IsEnraged ? (GameLocalization.IsVietnamese ? "  -  CUỒNG NỘ" : "  -  ENRAGED") : "");

                // Trigger Boss Arrival & Phase 2 Gothic Alert Banners
                if (boss != announcedBoss)
                {
                    announcedBoss = boss;
                    announcedPhase2 = boss.IsEnraged;
                    bool vi = GameLocalization.IsVietnamese;
                    ShowBossBanner(vi ? "BOSS XUẤT HIỆN" : "BOSS APPROACHES", boss.DisplayName, false, 1.8f);
                }
                else if (boss.IsEnraged && !announcedPhase2)
                {
                    announcedPhase2 = true;
                    bool vi = GameLocalization.IsVietnamese;
                    ShowBossBanner(vi ? "GIAI ĐOẠN 2  -  CUỒNG NỘ!" : "PHASE 2  -  ENRAGED!", boss.DisplayName, true, 1.45f);
                    CombatJuiceSystem.TriggerHitstop(0.045f);
                }
            }
        }
        if (encounterHint.gameObject.activeSelf != hintVisible) encounterHint.gameObject.SetActive(hintVisible);
        UpdateBossBanner();

        bool playing = game.State == RunState.Playing;
        if (hotbarRoot != null) hotbarRoot.SetActive(playing);

        bool ready = ultimate != null && !ultimate.isUltimateActive && ultimate.currentMana >= ultimate.maxMana;
        ultimateHint.text = "";
        bool showElemental = playing && elemental != null && (elemental.SnowLevel > 0 || elemental.GravityLevel > 0 || elemental.FlameLevel > 0);
        if (elementalPill != null) elementalPill.SetActive(showElemental);
        elementalHint.gameObject.SetActive(showElemental);
        if (showElemental)
        {
            string snow = elemental.SnowLevel > 0 ? $"SNOW {elemental.SnowLevel}  {Mathf.CeilToInt(elemental.SnowCooldownRemaining)}s" : "";
            if (elemental.SnowLevel >= 5 && ascension != null) snow += $"  BLIZZARD {ascension.BlizzardCharge}/3";
            string gravity = elemental.GravityLevel > 0 ? $"GRAVITY {elemental.GravityLevel}  {(elemental.GravityActive ? "PULLING" : Mathf.CeilToInt(elemental.GravityCooldownRemaining) + "s")}" : "";
            string text = snow + (snow.Length > 0 && gravity.Length > 0 ? "\n" : "") + gravity;
            if (elemental.FlameLevel > 0) text += (text.Length > 0 ? "\n" : "") + $"FLAME {elemental.FlameLevel}" +
                (elemental.FlameLevel >= 5 && ascension != null ? $"  SOLAR {ascension.SolarEnergy}/12  {Mathf.CeilToInt(ascension.SolarCooldown)}s" : "");
            if (text != elementalText) { elementalText = text; elementalHint.text = text; FitElementalPanel(text); }
        }

        if (playing) UpdateCombatHotbar(ready);
    }

    // Only what needs a reaction is announced: a coming attack or surge, or the moment to strike back.
    private void UpdateWarning(BossEnemy boss, bool surge)
    {
        bool transforming = boss != null && boss.IsTransforming;
        bool incoming = surge || transforming || boss != null && boss.AttackIncoming;
        bool exposed = boss != null && boss.IsExposed;
        if (bossWarning.activeSelf != (incoming || exposed)) bossWarning.SetActive(incoming || exposed);
        if (!incoming && !exposed) return;
        warningMeter.enabled = !surge;
        if (!surge)
        {
            float progress = exposed ? 1f - boss.VisualProgress : transforming ? boss.VisualProgress : boss.WarningProgress;
            warningMeter.rectTransform.localScale = new Vector3(Mathf.Round(progress * 100f) / 100f, 1f, 1f);
            warningMeter.color = exposed ? ExposedColor : transforming ? Color.white : Color.Lerp(WarningColor, new Color(1f, 0.29f, 0.18f), progress);
        }
        bool vi = GameLocalization.IsVietnamese;
        string text = surge ? "SURGE - ENEMIES FROM ALL SIDES" :
            transforming ? (vi ? "BIẾN HÌNH · MIỄN SÁT THƯƠNG" : "TRANSFORMING · IMMUNE") :
            exposed ? (vi ? "SƠ HỞ · +25% SÁT THƯƠNG" : "EXPOSED · +25% DAMAGE") : boss.ActionLabel;
        if (text == warningText) return;
        warningText = text;
        bossWarningText.text = text;
        bossWarningText.color = incoming ? WarningColor : ExposedColor;
        float width = bossWarningText.GetPreferredValues(GameLocalization.Translate(text)).x;
        ((RectTransform)bossWarning.transform).sizeDelta = new Vector2(Mathf.Ceil(width) + 40f, 40f);
    }

    // The panel hugs its text, in steps so a ticking countdown does not make it jitter.
    private void FitElementalPanel(string text)
    {
        Vector2 needed = elementalHint.GetPreferredValues(GameLocalization.Translate(text));
        float width = Mathf.Ceil(needed.x / 12f) * 12f + 32f;
        ((RectTransform)elementalPill.transform).sizeDelta = new Vector2(width, Mathf.Ceil(needed.y) + 20f);
    }

    private void UpdateCombatHotbar(bool ultReady)
    {
        // Mouse aim only: loaded ammo + magazine [F]
        LayoutHotbar();
        if (ammoSlot.gameObject.activeSelf)
        {
            if (gun == null && combat != null) gun = combat.gunWeapon as GunWeapon;
            if (ammo == null) ammo = FindFirstObjectByType<AmmoLoadout>();
            if (ammo != null && ammo.ammoIcons != null && (int)ammo.Kind < ammo.ammoIcons.Length) ammoSlot.SetIcon(ammo.ammoIcons[(int)ammo.Kind]);
            if (gun != null) ammoSlot.Show(gun.IsReloading ? 1f : 0f, false, gun.IsReloading ? "..." : Number(gun.CurrentAmmo));
        }
        if (movement != null)
        {
            float left = movement.DashCooldownRemaining;
            dashSlot.Show(left / Mathf.Max(0.01f, movement.DashCooldown), left <= 0f, left > 0f ? Number(Mathf.CeilToInt(left)) : "");
        }
        if (ultimate != null)
        {
            float full = ultimate.maxMana > 0 ? Mathf.Clamp01((float)ultimate.currentMana / ultimate.maxMana) : 0f;
            bool lit = ultReady || ultimate.isUltimateActive;
            ultSlot.Show(lit ? 0f : 1f - full, lit, "");
        }
    }
    // Small numbers are asked for every frame; keep their strings.
    private static readonly string[] numbers = new string[100];
    private static string Number(int value) => value < 0 || value >= numbers.Length ? value.ToString() : numbers[value] ?? (numbers[value] = value.ToString());

    private void ShowBossBanner(string subtitle, string bossName, bool enraged, float duration)
    {
        if (bossBannerRoot == null) return;
        bossBannerSub.text = subtitle;
        bossBannerTitle.text = bossName.ToUpperInvariant();
        bossBannerSub.color = enraged ? new Color(1f, 0.42f, 0.28f) : new Color(1f, 0.86f, 0.54f);
        bossBannerTitle.color = enraged ? new Color(1f, 0.90f, 0.80f) : new Color(1f, 0.94f, 0.78f);
        if (bossBannerBorder != null)
            bossBannerBorder.color = enraged ? new Color(1f, 0.62f, 0.5f) : Color.white;
        bossBannerDuration = duration;
        bossBannerEnd = Time.unscaledTime + duration;
        bossBannerRoot.SetActive(true);
    }

    private void UpdateBossBanner()
    {
        if (bossBannerRoot == null || !bossBannerRoot.activeSelf) return;
        if (game.State == RunState.Ended || (game.State == RunState.Ending && !victoryBanner))
        {
            bossBannerRoot.SetActive(false);
            return;
        }
        if (!victoryBanner && (game.State != RunState.Playing || HowToPlayGuideUI.IsOpen))
        { bossBannerEnd += Time.unscaledDeltaTime; bossBannerGroup.alpha = 0f; return; }
        float remaining = bossBannerEnd - Time.unscaledTime;
        if (remaining <= 0f)
        {
            bossBannerRoot.SetActive(false);
            return;
        }
        float elapsed = bossBannerDuration - remaining;
        float enter = Mathf.Clamp01(elapsed / Mathf.Min(0.18f, bossBannerDuration * 0.25f));
        float exit = Mathf.Clamp01(remaining / Mathf.Min(0.3f, bossBannerDuration * 0.35f));
        bossBannerGroup.alpha = enter * exit;
        bossBannerRoot.transform.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, Mathf.SmoothStep(0f, 1f, enter));
    }

    // The pill art is see-through; on snow its text needs a darker ground.
    private static void AddBacking(Image pill)
    {
        var backing = new GameObject("Backing", typeof(RectTransform), typeof(Image));
        backing.transform.SetParent(pill.transform, false);
        backing.transform.SetAsFirstSibling();
        var rect = (RectTransform)backing.transform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(9f, 5f); rect.offsetMax = new Vector2(-9f, -5f);
        var image = backing.GetComponent<Image>();
        image.color = new Color(0.07f, 0.10f, 0.14f, 1f);
        image.raycastTarget = false;
    }

    private void Refresh(RunState ignored)
    {
        // Read the current state: a Playing notification can immediately open a queued upgrade.
        RunState state = game.State;
        victoryBanner = state == RunState.Ending && game.ActiveBoss != null && game.ActiveBoss.IsDead &&
            game.ActiveBoss.DeathPresentationDuration > 0f;
        if (victoryBanner)
            ShowBossBanner(GameLocalization.IsVietnamese ? "ĐÃ HẠ BOSS" : "BOSS DEFEATED",
                game.ActiveBoss.DisplayName, false, game.ActiveBoss.DeathPresentationDuration);
        pauseButton.gameObject.SetActive(state == RunState.Playing);
        // Space is also the UI submit key: a button clicked earlier must not be pressed again by a dash.
        if (state == RunState.Playing && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        if (state == RunState.Ready) { announcedBoss = null; announcedPhase2 = false; }
        if (frontEnd != null && frontEnd.theme != null) { if (overlay != null) overlay.SetActive(false); return; }
        overlay.SetActive(state == RunState.Ready || state == RunState.Paused || state == RunState.Ended);
        if (!overlay.activeSelf) return;
        secondary.gameObject.SetActive(state != RunState.Ready);
        if (state == RunState.Ready)
        {
            heading.text = "WHISPER OF EREVALE";
            bool mouseAim = !PlayerProfile.SimpleControls;
            string attacks = combat != null && combat.UsesMouseCombat
                ? (mouseAim ? "HOLD LEFT CLICK  Gun\n" : "") + "SPACE  Dash Lance    |    R  Awakening\nESC  Pause"
                : "HOLD LEFT CLICK  Attack    |    2 / 3  Spear / Gun\nSPACE  Dash    |    R  Awakening\nESC  Pause    |    1  Unequip";
            string goal = game.RequiresBossVictory ? "Build your strength for 3 minutes. Defeat the Mire Warden.\nDodge red warnings. Strike when the boss is exposed." : "Survive for 3 minutes. Collect gems and build your upgrades.\nGUN MARKS  >  DASH DETONATES  >  GAIN GUARD";
            details.text = goal + "\n\nWASD / ARROWS  Move" + (mouseAim ? "    |    MOUSE  Aim\n" : "\n") + attacks;
            primaryLabel.text = "BEGIN RUN";
        }
        else if (state == RunState.Paused)
        {
            heading.text = "TAKE A BREATH";
            details.text = game.RequiresBossVictory ? "The run is paused.\n\nCollect gems, build your skills, and defeat the Mire Warden.\n\nPress ESC or continue when you are ready." : "The run is paused.\n\nSurvive, collect gems, and choose your upgrades.\n\nPress ESC or continue when you are ready.";
            primaryLabel.text = "CONTINUE";
            secondaryLabel.text = "RESTART";
        }
        else
        {
            heading.text = game.HasWon ? game.RequiresBossVictory ? "THE WARDEN FALLS" : "YOU SURVIVED" : "THE WHISPER FADES";
            int seconds = Mathf.FloorToInt(game.ElapsedTime);
            details.text = $"{(game.HasWon ? "The dawn is yours." : "Another run. Another chance.")}\n\nTIME SURVIVED   {seconds / 60:00}:{seconds % 60:00}\nENEMIES DEFEATED   {game.KillCount}\n\nTry a different upgrade combination next time.";
            primaryLabel.text = "PLAY AGAIN";
            secondaryLabel.text = "QUIT";
        }
    }

    private void PrimaryAction()
    {
        if (game.State == RunState.Ready) game.BeginRun();
        else if (game.State == RunState.Paused) game.TogglePause();
        else if (game.State == RunState.Ended) game.RestartGame();
    }

    private void SecondaryAction()
    {
        if (game.State == RunState.Paused) game.RestartGame();
        else if (game.State == RunState.Ended) game.QuitGame();
    }

    private void BuildInterface()
    {
        var canvasObject = new GameObject("Survival Run UI", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = 0.5f;

        // Top-center Gothic Clock Pill
        var clockPill = MakeGraphic("Clock Pill", canvasObject.transform, new Vector2(0, -44), new Vector2(256, 40),
            kit != null ? kit.pill : null, kit != null && kit.pill != null ? Color.white : new Color(0.03f, 0.055f, 0.075f, 0.86f));
        clockPill.rectTransform.anchorMin = clockPill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        clockPill.rectTransform.pivot = new Vector2(0.5f, 1f);
        clockRoot = clockPill.gameObject;
        AddBacking(clockPill);

        clock = Label("Survival Clock", clockPill.transform, Vector2.zero, new Vector2(240, 36), 24);
        encounterHint = Label("Encounter Stage", canvasObject.transform, new Vector2(0, -92), new Vector2(620, 30), 24);
        encounterHint.rectTransform.anchorMin = encounterHint.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        encounterHint.rectTransform.pivot = new Vector2(0.5f, 1f);

        // Ten segments, with the middle one marking phase 2.
        bossHealth = PixelBar.Create("Boss Health", canvasObject.transform, new Vector2Int(420, 20), GothicUIKit.UnitsPerPixel, PixelBar.Health);
        bossHealth.SetSegments(10, 5);
        bossBar = bossHealth.gameObject;
        var barRect = (RectTransform)bossBar.transform;
        barRect.anchorMin = barRect.anchorMax = barRect.pivot = new Vector2(0.5f, 1f);
        barRect.anchoredPosition = new Vector2(0, -44);

        // Name on the left, HP on the right: one slim bar holds everything about the boss.
        bossNameText = Label("Boss Name", bossBar.transform, new Vector2(-85, 0), new Vector2(370, 24), 16);
        bossNameText.alignment = TextAlignmentOptions.MidlineLeft; bossNameText.color = new Color(1f, 0.97f, 0.9f);
        bossHealthText = Label("Boss Health Text", bossBar.transform, new Vector2(190, 0), new Vector2(160, 24), 16);
        bossHealthText.alignment = TextAlignmentOptions.MidlineRight;
        bossHealthText.color = Color.white;
        bossBar.SetActive(false);

        // Attack warning between the player and the bottom bars, near where the eyes already are.
        // The red area on the ground is still the main cue.
        var warningPill = MakeGraphic("Boss Warning", canvasObject.transform, new Vector2(0, 176), new Vector2(300, 40),
            kit != null ? kit.pill : null, kit != null && kit.pill != null ? Color.white : new Color(0.03f, 0.055f, 0.075f, 0.88f));
        warningPill.rectTransform.anchorMin = warningPill.rectTransform.anchorMax = warningPill.rectTransform.pivot = new Vector2(0.5f, 0f);
        AddBacking(warningPill);
        warningMeter = MakeGraphic("Timing", warningPill.transform, new Vector2(21f, -14f), new Vector2(-42f, 3f), null, WarningColor);
        warningMeter.rectTransform.anchorMin = new Vector2(0f, 0.5f);
        warningMeter.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        warningMeter.rectTransform.pivot = new Vector2(0f, 0.5f);
        bossWarningText = Label("Boss Warning Text", warningPill.transform, Vector2.zero, Vector2.zero, 24);
        bossWarningText.rectTransform.anchorMin = Vector2.zero; bossWarningText.rectTransform.anchorMax = Vector2.one;
        bossWarningText.textWrappingMode = TextWrappingModes.NoWrap;
        bossWarning = warningPill.gameObject;
        bossWarning.SetActive(false);

        // Boss Arrival & Phase 2 Alert Banner: under the boss bar, away from the fight and the warnings on the ground
        bossBannerRoot = new GameObject("Boss Alert Banner", typeof(RectTransform), typeof(CanvasGroup));
        bossBannerRoot.transform.SetParent(canvasObject.transform, false);
        var bannerRect = (RectTransform)bossBannerRoot.transform;
        bannerRect.anchorMin = bannerRect.anchorMax = new Vector2(0.5f, 1f);
        bannerRect.pivot = new Vector2(0.5f, 0.5f);
        bannerRect.anchoredPosition = new Vector2(0f, -112f);
        bannerRect.sizeDelta = new Vector2(400f, 64f);
        bossBannerGroup = bossBannerRoot.GetComponent<CanvasGroup>();
        bossBannerGroup.blocksRaycasts = false;
        bossBannerGroup.interactable = false;

        bossBannerBorder = MakeGraphic("Banner Frame", bossBannerRoot.transform, Vector2.zero, new Vector2(400f, 64f),
            kit != null && kit.titleCrest != null ? kit.titleCrest : (kit != null ? kit.pill : null), Color.white);
        bossBannerSub = Label("Banner Sub", bossBannerRoot.transform, new Vector2(0f, 13f), new Vector2(320f, 22f), 16);
        bossBannerTitle = Label("Banner Title", bossBannerRoot.transform, new Vector2(0f, -9f), new Vector2(330f, 30f), 24);
        bossBannerRoot.SetActive(false);

        ultimateHint = Label("Awakening Ready", canvasObject.transform, new Vector2(0, 96), new Vector2(450, 32), 20);
        ultimateHint.rectTransform.anchorMin = ultimateHint.rectTransform.anchorMax = new Vector2(0.5f, 0f);

        // Compact pause button; the guide stays reachable from the pause menu and the H key.
        pauseButton = MakeButton("Pause Run", canvasObject.transform, new Vector2(82, -30), new Vector2(132, 32), "PAUSE", out _); // Wide enough for "TẠM DỪNG".
        pauseButton.GetComponent<RectTransform>().anchorMin = pauseButton.GetComponent<RectTransform>().anchorMax = new Vector2(0f, 1f);
        pauseButton.onClick.AddListener(game.TogglePause);

        // Compact Gothic Pill for active Elemental Skills (top-left, below Pause/Guide)
        var ePill = MakeGraphic("Elemental Pill", canvasObject.transform, new Vector2(16, ElementalTop), new Vector2(120, 40),
            kit != null ? kit.pill : null, kit != null && kit.pill != null ? Color.white : new Color(0.03f, 0.055f, 0.075f, 0.82f));
        ePill.rectTransform.anchorMin = ePill.rectTransform.anchorMax = new Vector2(0f, 1f);
        ePill.rectTransform.pivot = new Vector2(0f, 1f);
        elementalPill = ePill.gameObject;
        AddBacking(ePill);
        elementalHint = Label("Elemental Skills", ePill.transform, Vector2.zero, Vector2.zero, 16);
        elementalHint.rectTransform.anchorMin = Vector2.zero; elementalHint.rectTransform.anchorMax = Vector2.one;
        elementalHint.rectTransform.offsetMin = new Vector2(16f, 8f); elementalHint.rectTransform.offsetMax = new Vector2(-12f, -8f);
        elementalHint.textWrappingMode = TextWrappingModes.NoWrap;
        elementalHint.alignment = TextAlignmentOptions.MidlineLeft;
        elementalPill.SetActive(false);

        BuildCombatHotbar(canvasObject.transform);

        if (frontEnd != null && frontEnd.theme != null) return;
        overlay = new GameObject("Run Overlay", typeof(RectTransform), typeof(Image));
        overlay.transform.SetParent(canvasObject.transform, false);
        var background = overlay.GetComponent<Image>();
        background.color = new Color(0.035f, 0.055f, 0.075f, 0.96f);
        var rect = overlay.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        heading = Label("Run Heading", overlay.transform, new Vector2(0, 200), new Vector2(900, 70), 40);
        details = Label("Run Instructions", overlay.transform, new Vector2(0, 20), new Vector2(800, 265), 23);
        details.color = new Color(0.88f, 0.89f, 0.83f);
        Button primary = MakeButton("Primary Run Action", overlay.transform, new Vector2(0, -160), new Vector2(280, 55), "BEGIN RUN", out primaryLabel);
        primary.onClick.AddListener(PrimaryAction);
        secondary = MakeButton("Secondary Run Action", overlay.transform, new Vector2(0, -230), new Vector2(220, 42), "QUIT", out secondaryLabel);
        secondary.onClick.AddListener(SecondaryAction);
    }

    private void BuildCombatHotbar(Transform parent)
    {
        hotbarRoot = new GameObject("Gothic Combat Hotbar", typeof(RectTransform));
        hotbarRoot.transform.SetParent(parent, false);
        var rootRect = (RectTransform)hotbarRoot.transform;
        rootRect.anchorMin = rootRect.anchorMax = rootRect.pivot = new Vector2(0.5f, 0f);
        rootRect.anchoredPosition = new Vector2(0f, 6f);
        rootRect.sizeDelta = new Vector2(300f, SkillSlot.Height);
        ammoSlot = SkillSlot.Create("Ammo Slot", hotbarRoot.transform, "F", null, Reward, font);
        dashSlot = SkillSlot.Create("Dash Slot", hotbarRoot.transform, "SPACE", kit != null ? kit.dashIcon : null, Echo, font);
        ultSlot = SkillSlot.Create("Ult Slot", hotbarRoot.transform, "R", kit != null ? kit.awakenIcon : null, Reward, font);
        LayoutHotbar();
        hotbarRoot.SetActive(false);
    }

    // Centers the visible slots.
    private void LayoutHotbar()
    {
        if (hotbarRoot == null) return;
        bool showAmmo = !PlayerProfile.SimpleControls;
        int key = showAmmo ? 1 : 0;
        if (key == hotbarLayoutKey) return;
        hotbarLayoutKey = key;
        ammoSlot.gameObject.SetActive(showAmmo);
        const float step = SkillSlot.Width + 12f;
        float x = -(showAmmo ? step : step * 0.5f);
        foreach (var slot in new[] { ammoSlot, dashSlot, ultSlot })
        {
            if (!slot.gameObject.activeSelf) continue;
            ((RectTransform)slot.transform).anchoredPosition = new Vector2(x, 0f); x += step;
        }
    }

    private Image MakeGraphic(string name, Transform parent, Vector2 position, Vector2 size, Sprite sprite, Color color)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image));
        obj.transform.SetParent(parent, false);
        var rect = (RectTransform)obj.transform;
        rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var img = obj.GetComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
        return img;
    }

    private TextMeshProUGUI Label(string name, Transform parent, Vector2 position, Vector2 size, float fontSize)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        obj.transform.SetParent(parent, false);
        var text = obj.GetComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(1f, 0.85f, 0.52f);
        text.raycastTarget = false;
        // Thin dark outline keeps HUD text readable over bright biomes and VFX.
        text.outlineWidth = 0.22f;
        text.outlineColor = new Color32(10, 12, 16, 220);
        var rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        LocalizedText.Bind(text);
        return text;
    }

    private Button MakeButton(string name, Transform parent, Vector2 position, Vector2 size, string title, out TextMeshProUGUI label)
    {
        var obj = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
        obj.transform.SetParent(parent, false);
        var rect = obj.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var img = obj.GetComponent<Image>();
        Sprite btnSprite = kit != null && kit.buttonIdle != null ? kit.buttonIdle : (frontEnd != null && frontEnd.theme != null ? frontEnd.theme.button : null);
        bool darkBtn = kit != null && btnSprite == kit.buttonIdle;
        if (btnSprite != null)
        {
            img.sprite = btnSprite; img.type = Image.Type.Sliced; img.color = Color.white;
        }
        else img.color = new Color(0.21f, 0.29f, 0.29f);
        var button = obj.GetComponent<Button>();
        button.targetGraphic = img; GothicUIKit.Style(button, false);
        var colors = button.colors;
        colors.highlightedColor = new Color(1.15f, 1.10f, 0.98f);
        colors.pressedColor = new Color(0.75f, 0.78f, 0.78f);
        button.colors = colors;
        label = Label(name + " Label", obj.transform, Vector2.zero, size, size.y > 45 ? 24 : 16);
        label.text = title;
        if (btnSprite != null) label.color = darkBtn ? new Color(0.98f, 0.87f, 0.58f) : new Color(0.16f, 0.12f, 0.1f);
        return button;
    }
}
