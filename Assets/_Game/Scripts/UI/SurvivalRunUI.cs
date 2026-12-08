using TMPro;
using UnityEngine;
using UnityEngine.UI;

// This component belongs to GroundCleanA. The existing combat HUD and cards stay in use.
[RequireComponent(typeof(GameManager))]
public class SurvivalRunUI : MonoBehaviour
{
    private GameManager game;
    private TMP_FontAsset font;
    private GameObject overlay;
    private TextMeshProUGUI heading, details, primaryLabel, secondaryLabel, clock, ultimateHint, resonanceHint, spearHint, elementalHint, encounterHint, bossHealthText;
    private EnemySpawner spawner;
    private GameObject bossBar;
    private RectTransform bossFill;
    private ElementalSkills elemental;
    private SkillAscension ascension;
    private SpearWeapon spear;
    private Button secondary, pauseButton;
    private UltimateController ultimate;
    private VongAmCombat resonance;
    private PlayerCombat combat;
    private FrontEndUI frontEnd;
    private int displayedGuardTick = -1, displayedMarks = -1;
    private bool displayedGuard;
    private int displayedSecond = -1, displayedKills = -1;

    private void Awake()
    {
        game = GetComponent<GameManager>();
        frontEnd = GetComponent<FrontEndUI>();
        var existingText = FindFirstObjectByType<TextMeshProUGUI>(FindObjectsInactive.Include);
        font = existingText != null ? existingText.font : TMP_Settings.defaultFontAsset;
        BuildInterface();
    }

    private void OnEnable() => game.StateChanged += Refresh;
    private void OnDisable() => game.StateChanged -= Refresh;
    private void Start()
    {
        ultimate = FindFirstObjectByType<UltimateController>();
        resonance = FindFirstObjectByType<VongAmCombat>();
        combat = FindFirstObjectByType<PlayerCombat>();
        elemental = FindFirstObjectByType<ElementalSkills>();
        ascension = FindFirstObjectByType<SkillAscension>();
        spear = FindFirstObjectByType<SpearWeapon>();
        spawner = FindFirstObjectByType<EnemySpawner>();
        Refresh(game.State);
    }

    private void Update()
    {
        int seconds = Mathf.CeilToInt(game.RemainingTime);
        if (seconds != displayedSecond || game.KillCount != displayedKills)
        {
            displayedSecond = seconds;
            displayedKills = game.KillCount;
            string objective = game.RequiresBossVictory ? seconds > 0 ? $"WARDEN IN  {seconds / 60:00}:{seconds % 60:00}" : "BOSS FIGHT" : $"SURVIVE  {seconds / 60:00}:{seconds % 60:00}";
            clock.text = objective + $"\n<size=18>ENEMIES DEFEATED  {game.KillCount}</size>";
        }
        bool showEncounter = game.RequiresBossVictory && (game.State == RunState.Playing || game.State == RunState.Paused || game.State == RunState.Upgrading);
        encounterHint.gameObject.SetActive(showEncounter);
        BossEnemy boss = game.ActiveBoss;
        bool showBoss = showEncounter && boss != null && !boss.IsDead;
        bossBar.SetActive(showBoss);
        if (showEncounter)
        {
            string text = showBoss ? boss.DisplayName + "  |  " + (boss.IsEnraged ? "ENRAGED - " : "") + boss.ActionLabel :
                seconds <= 10 ? "THE WARDEN APPROACHES" : spawner != null ? spawner.StageTitle : "PREPARE FOR THE WARDEN";
            if (encounterHint.text != text) encounterHint.text = text;
            encounterHint.color = showBoss && boss.IsEnraged ? new Color(1f, 0.55f, 0.3f) : new Color(1f, 0.85f, 0.55f);
            if (showBoss)
            {
                bossFill.anchorMax = new Vector2(boss.HealthFraction, 1f);
                bossHealthText.text = $"{boss.CurrentHealth} / {boss.data.maxHealth}";
            }
        }
        bool ready = ultimate != null && !ultimate.isUltimateActive && ultimate.currentMana >= ultimate.maxMana;
        ultimateHint.text = game.State == RunState.Playing && ready ? "R  -  AWAKENING READY" : "";
        bool showSpear = game.State == RunState.Playing && combat != null && combat.UsesMouseCombat;
        bool showElemental = game.State == RunState.Playing && elemental != null && (elemental.SnowLevel > 0 || elemental.GravityLevel > 0 || elemental.FlameLevel > 0);
        elementalHint.gameObject.SetActive(showElemental);
        if (showElemental)
        {
            string snow = elemental.SnowLevel > 0 ? $"SNOW {elemental.SnowLevel}  {Mathf.CeilToInt(elemental.SnowCooldownRemaining)}s" : "";
            if (elemental.SnowLevel >= 5 && ascension != null) snow += $"  BLIZZARD {ascension.BlizzardCharge}/3";
            string gravity = elemental.GravityLevel > 0 ? $"GRAVITY {elemental.GravityLevel}  {(elemental.GravityActive ? "PULLING" : Mathf.CeilToInt(elemental.GravityCooldownRemaining) + "s")}" : "";
            string text = snow + (snow.Length > 0 && gravity.Length > 0 ? "\n" : "") + gravity;
            if (elemental.FlameLevel > 0) text += (text.Length > 0 ? "\n" : "") + $"FLAME {elemental.FlameLevel}" +
                (elemental.FlameLevel >= 5 && ascension != null ? $"  SOLAR {ascension.SolarEnergy}/12  {Mathf.CeilToInt(ascension.SolarCooldown)}s" : "");
            if (elementalHint.text != text) elementalHint.text = text;
        }
        spearHint.gameObject.SetActive(showSpear);
        if (showSpear)
        {
            int tick = Mathf.CeilToInt(combat.SecondaryCooldownRemaining * 10f);
            string text = ultimate != null && ultimate.isUltimateActive ? "RMB SPEAR - AWAKENING ACTIVE" :
                combat.IsQuickThrustActive ? "RMB SPEAR - THRUSTING" : tick > 0 ? $"RMB SPEAR  {tick / 10f:0.0}s" : "RMB SPEAR READY";
            if (spear != null && spear.useAscension) text += $"  Lv.{spear.AscensionLevel}" +
                (spear.AscensionLevel >= 5 && ascension != null ? $"  SKY {ascension.SkyCharge}/3" : "");
            if (spearHint.text != text) spearHint.text = text;
            spearHint.color = tick == 0 ? new Color(0.647f, 0.933f, 0.91f) : new Color(0.88f, 0.89f, 0.83f);
        }
        resonanceHint.gameObject.SetActive(game.State == RunState.Playing && resonance != null);
        if (resonance != null)
        {
            int tick = Mathf.CeilToInt(resonance.GuardCooldownRemaining * 10f);
            if (tick != displayedGuardTick || resonance.MarkedEnemyCount != displayedMarks || resonance.IsGuardActive != displayedGuard)
            {
                displayedGuardTick = tick;
                displayedMarks = resonance.MarkedEnemyCount;
                displayedGuard = resonance.IsGuardActive;
                string guard = displayedGuard ? "GUARD ACTIVE" : tick > 0 ? $"GUARD {tick / 10f:0.0}s" : "GUARD READY";
                resonanceHint.text = $"GUN MARKS > SPEAR BURSTS\nMARKED {displayedMarks}  |  {guard}";
                resonanceHint.color = displayedGuard ? new Color(0.647f, 0.933f, 0.91f) : new Color(0.88f, 0.89f, 0.83f);
            }
        }
    }

    private void Refresh(RunState ignored)
    {
        // Read the current state: a Playing notification can immediately open a queued upgrade.
        RunState state = game.State;
        pauseButton.gameObject.SetActive(state == RunState.Playing);
        if (frontEnd != null && frontEnd.theme != null) { if (overlay != null) overlay.SetActive(false); return; }
        overlay.SetActive(state == RunState.Ready || state == RunState.Paused || state == RunState.Ended);
        if (!overlay.activeSelf) return;
        secondary.gameObject.SetActive(state != RunState.Ready);
        if (state == RunState.Ready)
        {
            heading.text = "WHISPER OF EREVALE";
            string attacks = combat != null && combat.UsesMouseCombat
                ? "HOLD LEFT CLICK  Gun    |    RIGHT CLICK  Spear (3s)\nSPACE  Dash    |    Z  Sprint    |    R  Awakening\nESC  Pause"
                : "HOLD LEFT CLICK  Attack    |    2 / 3  Spear / Gun\nSPACE  Dash    |    Z  Sprint    |    R  Awakening\nESC  Pause    |    1  Unequip";
            string goal = game.RequiresBossVictory ? "Build your strength for 3 minutes. Defeat the Mire Warden.\nDodge red warnings. Strike when the boss is exposed." : "Survive for 3 minutes. Collect gems and build your upgrades.\nGUN MARKS  >  SPEAR DETONATES  >  GAIN GUARD";
            details.text = goal + "\n\nWASD / ARROWS  Move    |    MOUSE  Aim\n" + attacks;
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

        clock = Label("Survival Clock", canvasObject.transform, new Vector2(0, -24), new Vector2(360, 60), 26);
        clock.rectTransform.anchorMin = clock.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        clock.rectTransform.pivot = new Vector2(0.5f, 1f);
        encounterHint = Label("Encounter Stage", canvasObject.transform, new Vector2(0, -88), new Vector2(620, 28), 18);
        encounterHint.rectTransform.anchorMin = encounterHint.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        encounterHint.rectTransform.pivot = new Vector2(0.5f, 1f);
        bossBar = new GameObject("Boss Health", typeof(RectTransform), typeof(Image));
        bossBar.transform.SetParent(canvasObject.transform, false);
        var barRect = bossBar.GetComponent<RectTransform>();
        barRect.anchorMin = barRect.anchorMax = new Vector2(0.5f, 1f); barRect.pivot = new Vector2(0.5f, 1f);
        barRect.anchoredPosition = new Vector2(0, -121); barRect.sizeDelta = new Vector2(440, 18);
        var back = bossBar.GetComponent<Image>(); back.color = new Color(0.12f, 0.14f, 0.16f, 0.9f); back.raycastTarget = false;
        var fill = new GameObject("Boss Health Fill", typeof(RectTransform), typeof(Image)); fill.transform.SetParent(bossBar.transform, false);
        bossFill = fill.GetComponent<RectTransform>(); bossFill.anchorMin = Vector2.zero; bossFill.anchorMax = Vector2.one; bossFill.offsetMin = bossFill.offsetMax = Vector2.zero;
        var fillImage = fill.GetComponent<Image>(); fillImage.color = new Color(0.75f, 0.25f, 0.2f); fillImage.raycastTarget = false;
        bossHealthText = Label("Boss Health Text", bossBar.transform, Vector2.zero, new Vector2(440, 18), 14);
        bossBar.SetActive(false);
        ultimateHint = Label("Awakening Ready", canvasObject.transform, new Vector2(0, 32), new Vector2(450, 40), 22);
        ultimateHint.rectTransform.anchorMin = ultimateHint.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        pauseButton = MakeButton("Pause Run", canvasObject.transform, new Vector2(95, -32), new Vector2(150, 38), "ESC  PAUSE", out _);
        pauseButton.GetComponent<RectTransform>().anchorMin = pauseButton.GetComponent<RectTransform>().anchorMax = new Vector2(0f, 1f);
        pauseButton.onClick.AddListener(game.TogglePause);
        resonanceHint = Label("Resonance Status", canvasObject.transform, new Vector2(20, -65), new Vector2(320, 55), 18);
        resonanceHint.rectTransform.anchorMin = resonanceHint.rectTransform.anchorMax = new Vector2(0f, 1f);
        resonanceHint.rectTransform.pivot = new Vector2(0f, 1f);
        resonanceHint.alignment = TextAlignmentOptions.TopLeft;
        spearHint = Label("Spear Cooldown", canvasObject.transform, new Vector2(20, -115), new Vector2(330, 30), 18);
        spearHint.rectTransform.anchorMin = spearHint.rectTransform.anchorMax = new Vector2(0f, 1f);
        spearHint.rectTransform.pivot = new Vector2(0f, 1f);
        spearHint.alignment = TextAlignmentOptions.TopLeft;
        elementalHint = Label("Elemental Skills", canvasObject.transform, new Vector2(20, -150), new Vector2(330, 55), 16);
        elementalHint.rectTransform.anchorMin = elementalHint.rectTransform.anchorMax = new Vector2(0f, 1f);
        elementalHint.rectTransform.pivot = new Vector2(0f, 1f);
        elementalHint.alignment = TextAlignmentOptions.TopLeft;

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
        obj.GetComponent<Image>().color = new Color(0.21f, 0.29f, 0.29f);
        if (frontEnd != null && frontEnd.theme != null)
        {
            var skin = obj.GetComponent<Image>(); skin.sprite = frontEnd.theme.button; skin.type = Image.Type.Sliced; skin.color = Color.white;
        }
        var button = obj.GetComponent<Button>();
        button.targetGraphic = obj.GetComponent<Image>();
        var colors = button.colors;
        colors.highlightedColor = new Color(1f, 0.9f, 0.65f);
        colors.pressedColor = new Color(0.7f, 0.75f, 0.6f);
        button.colors = colors;
        label = Label(name + " Label", obj.transform, Vector2.zero, size, size.y > 45 ? 25 : 19);
        label.text = title;
        if (frontEnd != null && frontEnd.theme != null) label.color = new Color(0.16f, 0.12f, 0.1f);
        return button;
    }
}
