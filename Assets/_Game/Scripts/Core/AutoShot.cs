using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

/// <summary>
/// Portfolio screenshot runner. Only active when the player is launched with
/// "-autoshot &lt;folder&gt; [-autostage &lt;scene&gt;] [-autolang vi|en] [-autotutorial] [-autocards]": it plays one stage (Mire Fen by default)
/// with auto-aim and the dash lance, captures the menu, HUD, a level-up card, pause and results screens as PNGs, then quits.
/// -autocards only captures a few fixed level-up offers (new, level 3, evolution, combo) and quits.
/// -automenu captures every menu screen of the camp and of one stage. -autotutorial shows the first-run checklist and tips again. The save file is never
/// touched (PlayerProfile.DryRun). Used to review UI and to produce README/CV images.
/// </summary>
public class AutoShot : MonoBehaviour
{
    private string folder, scene = "Stage_MireFen";
    private int index;
    private bool tutorial, tookHit, cards, combat, menusOnly;
    private const float DashReach = 4f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Bootstrap()
    {
        string[] args = Environment.GetCommandLineArgs();
        int at = Array.IndexOf(args, "-autoshot");
        if (at < 0) return;
        PlayerProfile.DryRun = true;
        PlayerProfile.SimpleControlsOverride = true;
        Application.runInBackground = true; // Captures must keep playing when the window loses focus.
        int language = Array.IndexOf(args, "-autolang");
        if (language >= 0 && language + 1 < args.Length && !PlayerProfile.SaveLanguage(args[language + 1], out string error))
            Debug.LogWarning("-autolang: " + error);
        var go = new GameObject("AutoShot");
        DontDestroyOnLoad(go);
        var shot = go.AddComponent<AutoShot>();
        shot.folder = at + 1 < args.Length && !args[at + 1].StartsWith("-") ? args[at + 1] : Path.Combine(Application.persistentDataPath, "autoshot");
        Directory.CreateDirectory(shot.folder);
        int stage = Array.IndexOf(args, "-autostage");
        if (stage >= 0 && stage + 1 < args.Length) shot.scene = args[stage + 1];
        shot.combat = Array.IndexOf(args, "-autocombat") >= 0;
        shot.menusOnly = Array.IndexOf(args, "-automenu") >= 0;
        if (shot.menusOnly) ShowEveryState();
        shot.cards = Array.IndexOf(args, "-autocards") >= 0;
        shot.tutorial = Array.IndexOf(args, "-autotutorial") >= 0;
        if (shot.tutorial) PlayerProfile.ResetTutorial(out _); // In memory only, like everything else under DryRun.
    }

    private IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(combat ? 1.5f : 4f);
        if (combat) { SceneManager.LoadScene(scene); yield return new WaitForSecondsRealtime(2f); yield return CaptureCombat(); Application.Quit(); yield break; }
        yield return Capture("camp_menu");
        if (menusOnly) { yield return CaptureMenus(); Application.Quit(); yield break; }

        SceneManager.LoadScene(scene);
        yield return new WaitForSecondsRealtime(3f);
        if (cards) { yield return CaptureCards(); Application.Quit(); yield break; }
        yield return Capture("stage_start");

        float until = Time.realtimeSinceStartup + 75f;
        int dashShots = 0, warningShots = 0;
        bool hitShot = false, bannerShot = false, bossDashShot = false;
        int surgeShots = 0;
        PlayerEvents.OnDamageTaken += _ => tookHit = true;
        bool cardShot = false, pauseShot = false, bossForced = false;
        float nextHud = Time.realtimeSinceStartup + 12f;
        while (Time.realtimeSinceStartup < until)
        {
            var game = GameManager.Instance;
            if (game == null) { yield return null; continue; }
            KeepPlayerAlive();
            // Take the hit flash in its first frames, before anything else can delay it.
            if (tookHit && !hitShot && game.State == RunState.Playing) { hitShot = true; yield return Capture("player_hit"); }
            tookHit = false;
            var spawner = FindFirstObjectByType<EnemySpawner>();
            if (surgeShots == 0 && spawner != null && spawner.SurgeIncoming && game.State == RunState.Playing)
            {
                surgeShots = 1;
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Capture("surge_warning");
            }
            if (surgeShots == 1 && spawner != null && !spawner.SurgeIncoming && game.State == RunState.Playing)
            {
                yield return new WaitForSecondsRealtime(1.5f); // The ring starts outside the view.
                if (game.State != RunState.Playing) continue;
                surgeShots = 2;
                yield return Capture("surge");
            }
            var boss = game.ActiveBoss;
            bool fighting = boss != null && !boss.IsDead && game.State == RunState.Playing;
            if (fighting && !bannerShot)
            {
                yield return new WaitForSecondsRealtime(0.8f);
                if (game.State != RunState.Playing) continue; // A level-up card opened; try again after it.
                bannerShot = true;
                yield return Capture("boss_arrival");
            }
            if (fighting && boss.AttackIncoming && warningShots < 3)
            {
                warningShots++;
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Capture("boss_warning");
            }
            if (DashThroughMarkedEnemy() && (dashShots < 3 || (fighting && !bossDashShot)))
            {
                dashShots++;
                bossDashShot |= fighting;
                yield return new WaitForSecondsRealtime(dashShots % 2 == 1 ? 0.1f : 0.2f); // In motion / as it lands.
                if (game.State != RunState.Playing) { dashShots--; continue; }
                yield return Capture("dash_lance");
            }
            if (game.State == RunState.Upgrading)
            {
                yield return new WaitForSecondsRealtime(0.8f);
                if (!cardShot) { yield return Capture("level_up_card"); cardShot = true; }
                var card = FindFirstObjectByType<UpgradeUI>();
                if (card != null) card.OnClickUpgrade();
                yield return new WaitForSecondsRealtime(0.5f);
                continue;
            }
            if (!pauseShot && Time.realtimeSinceStartup > until - 45f && game.State == RunState.Playing)
            {
                game.TogglePause();
                yield return new WaitForSecondsRealtime(1f);
                yield return Capture("pause");
                game.TogglePause();
                pauseShot = true;
            }
            if (Time.realtimeSinceStartup >= nextHud && game.State == RunState.Playing)
            {
                yield return Capture("hud");
                nextHud = Time.realtimeSinceStartup + 15f;
            }
            if (!bossForced && Time.realtimeSinceStartup > until - 20f && game.State == RunState.Playing)
            {
                // Skip the wave timer so the boss HUD can be captured too.
                typeof(GameManager).GetProperty("ElapsedTime").SetValue(game, game.SurvivalDuration);
                bossForced = true;
            }
            yield return null;
        }
        yield return Capture("boss_hud");

        if (GameManager.Instance != null) GameManager.Instance.EndGame();
        yield return new WaitForSecondsRealtime(3f);
        yield return Capture("results");
        Application.Quit();
    }

    // One stage beaten, one open, two locked; prices on both sides of the wallet. In memory only (DryRun).
    private static void ShowEveryState()
    {
        var profile = PlayerProfile.Current;
        profile.coins = 48; profile.unlockedStage = 1; profile.clearedStages.Clear(); profile.clearedStages.Add("mire_fen");
        profile.vitality = 1; profile.gemReach = 3; profile.startingMana = 0; profile.damage = 1; profile.reloadSpeed = 2; profile.quickstep = 0;
    }
    /// <summary>One key press on the focused item; None is confirm.</summary>
    private static void Press(MoveDirection direction)
    {
        var events = EventSystem.current; var target = events.currentSelectedGameObject;
        if (direction == MoveDirection.None) ExecuteEvents.Execute(target, new BaseEventData(events), ExecuteEvents.submitHandler);
        else ExecuteEvents.Execute(target, new AxisEventData(events) { moveDir = direction }, ExecuteEvents.moveHandler);
    }
    private IEnumerator CaptureMenus()
    {
        var camp = FindFirstObjectByType<CampHubUI>(); var host = camp.GetComponentInChildren<MenuHost>();
        IEnumerator Settled(string label) { yield return new WaitForSecondsRealtime(0.6f); yield return Capture(label); }
        // The same way a player gets there: confirm on Play, one step right, Esc back.
        Press(MoveDirection.None); yield return Settled("stages");
        Press(MoveDirection.Right); yield return Settled("stage_next");
        camp.Close(); yield return new WaitForSecondsRealtime(0.4f); Debug.Log("MENU_BACK " + host.Current + " focus " + EventSystem.current.currentSelectedGameObject);
        Press(MoveDirection.Down); Debug.Log("MENU_DOWN focus " + EventSystem.current.currentSelectedGameObject);
        camp.ShowStages(); yield return new WaitForSecondsRealtime(0.4f);
        host.Get<StageSelectScreen>().Choose(2); yield return Settled("stage_locked");
        camp.ShowShop(); yield return Settled("shop");
        camp.ShowSettings();
        for (int tab = 0; tab < 4; tab++) { host.Get<SettingsScreen>().ShowTab(tab); yield return Settled("settings_" + (tab + 1)); }
        camp.ShowCredits(); yield return Settled("credits");
        camp.ShowMainMenu(); host.Get<MainMenuScreen>().Back(); yield return Settled("confirm");
        HowToPlayGuideUI.Show();
        for (int page = 0; page < GuideScreen.PageCount; page++) { HowToPlayGuideUI.EnsureInstance().SelectTab(page); yield return Settled("guide_" + (page + 1)); }
        HowToPlayGuideUI.Hide(); host.CloseAll();
        FindFirstObjectByType<CampCameraFrame>().Walk(); yield return Settled("camp_walking");

        for (int round = 0; round < 2; round++)
        {
            SceneManager.LoadScene(scene);
            yield return new WaitForSecondsRealtime(2f);
            for (float until = Time.realtimeSinceStartup + 14f; Time.realtimeSinceStartup < until;)
            {
                KeepPlayerAlive(); DashThroughMarkedEnemy();
                if (GameManager.Instance.State == RunState.Upgrading) { yield return new WaitForSecondsRealtime(0.3f); FindFirstObjectByType<UpgradeUI>()?.OnClickUpgrade(); }
                yield return null;
            }
            var game = GameManager.Instance;
            while (game.State != RunState.Playing) { FindFirstObjectByType<UpgradeUI>()?.OnClickUpgrade(); yield return new WaitForSecondsRealtime(0.3f); }
            if (round == 0)
            {
                game.TogglePause(); yield return Settled("pause");
                Press(MoveDirection.Down); Press(MoveDirection.None); yield return Settled("pause_settings");
                bool handled = game.GetComponent<FrontEndUI>().HandleEscape(); yield return new WaitForSecondsRealtime(0.4f);
                Debug.Log("MENU_PAUSE_BACK " + handled + " " + game.State + " focus " + EventSystem.current.currentSelectedGameObject);
                Press(MoveDirection.Up); Press(MoveDirection.None); yield return new WaitForSecondsRealtime(0.4f);
                Debug.Log("MENU_RESUMED " + game.State + " open " + game.GetComponentInChildren<MenuHost>().IsOpen);
            }
            typeof(GameManager).GetMethod("FinishRun", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).Invoke(game, new object[] { round == 0 });
            yield return new WaitForSecondsRealtime(0.8f); yield return Settled(round == 0 ? "results_won" : "results_lost");
        }
    }

    // The starting card is already open; its three slots are refilled with each fixed offer.
    private IEnumerator CaptureCards()
    {
        while (GameManager.Instance == null || GameManager.Instance.State != RunState.Upgrading) yield return null;
        var levels = FindFirstObjectByType<LevelUpManager>();
        var offers = new (string label, System.Collections.Generic.Dictionary<string, int> owned, string[] ids)[]
        {
            ("cards_new", new() { }, new[] { "01", "storm", "toughness" }),
            ("cards_ammo", new() { }, new[] { "ammo_pin", "ammo_return", "snow_spirit" }),
            ("cards_level3", new() { ["02"] = 2, ["storm"] = 2, ["spear_ascension"] = 2 }, new[] { "02", "storm", "spear_ascension" }),
            ("cards_evolves", new() { ["04"] = 4, ["snow_spirit"] = 4, ["01"] = 4 }, new[] { "04", "snow_spirit", "01" }),
            ("cards_combo", new() { ["04"] = 2, ["gravity_well"] = 1, ["storm"] = 2, ["snow_spirit"] = 0, ["01"] = 3 }, new[] { "04", "ammo_pin", "01" }),
        };
        foreach (var offer in offers)
        {
            levels.ShowForCapture(offer.owned, offer.ids);
            yield return new WaitForSecondsRealtime(0.6f);
            yield return Capture(offer.label);
        }
    }

    // A short round for reviewing hits and warnings: a minute of enemies, then the boss in both phases.
    private IEnumerator CaptureCombat()
    {
        float started = Time.realtimeSinceStartup, nextHud = started + 9f;
        int warnings = 0, late = 0, aims = 0;
        bool forced = false, wounded = false;
        while (Time.realtimeSinceStartup < started + 85f && late < 5)
        {
            var game = GameManager.Instance;
            if (game == null) { yield return null; continue; }
            KeepPlayerAlive();
            if (game.State == RunState.Upgrading)
            {
                yield return new WaitForSecondsRealtime(0.3f);
                FindFirstObjectByType<UpgradeUI>()?.OnClickUpgrade();
                yield return new WaitForSecondsRealtime(0.3f);
                continue;
            }
            if (game.State != RunState.Playing) { yield return null; continue; }
            DashThroughMarkedEnemy();
            var boss = game.ActiveBoss;
            if (boss != null && !boss.IsDead)
            {
                if (boss.AttackIncoming && (wounded ? late < 5 : warnings < 4))
                {
                    yield return new WaitForSecondsRealtime(0.4f);
                    yield return Capture(wounded ? "phase2_warning" : "boss_warning");
                    yield return Capture("follow");
                    if (wounded) late++; else warnings++;
                }
                if (warnings >= 4 && !wounded) { wounded = true; boss.TakeDamage(Mathf.RoundToInt(boss.CurrentHealth * 0.55f)); }
            }
            else if (Time.realtimeSinceStartup >= nextHud)
            {
                nextHud += aims++ % 2 == 0 ? 0.5f : 5f;
                yield return Capture("hits");
            }
            if (!forced && Time.realtimeSinceStartup > started + 28f)
            {
                typeof(GameManager).GetProperty("ElapsedTime").SetValue(game, game.SurvivalDuration);
                forced = true;
            }
            yield return null;
        }
    }

    private static void KeepPlayerAlive()
    {
        var health = FindFirstObjectByType<PlayerHealth>();
        if (health != null && health.CurrentHealth < health.GetTotalMaxHealth() / 2) health.Heal(health.GetTotalMaxHealth());
    }

    private static bool DashThroughMarkedEnemy()
    {
        var movement = FindFirstObjectByType<PlayerMovement>();
        if (movement == null || !movement.DashReady) return false;
        // The aim already points at this enemy, so a dash without movement input goes through it.
        EnemyBase target = movement.GetComponent<InputHandler>().AutoAimTarget;
        if (target == null || target.IsDead || Vector2.Distance(target.transform.position, movement.transform.position) > DashReach) return false;
        var mark = target.GetComponent<ResonanceMark>();
        return mark != null && mark.IsMarked && movement.TryDash();
    }

    private IEnumerator Capture(string label)
    {
        yield return new WaitForEndOfFrame();
        string path = Path.Combine(folder, $"{++index:00}_{label}.png");
        ScreenCapture.CaptureScreenshot(path);
        yield return new WaitForSecondsRealtime(0.4f);
    }
}
