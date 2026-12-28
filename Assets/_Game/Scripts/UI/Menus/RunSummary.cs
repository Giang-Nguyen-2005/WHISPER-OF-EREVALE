using System.Collections.Generic;
using UnityEngine;

/// <summary>A snapshot of the current run for the pause and results screens.</summary>
public class RunSummary
{
    public struct Skill { public Sprite icon; public string name; public int level, max; }
    public bool won, hasNext, saved;
    public string saveError;
    public Sprite boss;
    public int seconds, kills, gold, level = 1, health, maxHealth;
    public readonly List<Skill> build = new List<Skill>();
    public readonly List<(string label, string value)> details = new List<(string, string)>();
    public string Time => Clock(seconds);
    private static string Clock(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";

    public static RunSummary From(GameManager game)
    {
        var stage = game.GetComponent<StageRun>();
        var run = new RunSummary
        {
            won = game.HasWon, saved = game.RewardSaved, saveError = game.RewardError, gold = game.CoinsEarned, kills = game.KillCount, seconds = Mathf.FloorToInt(game.ElapsedTime),
            hasNext = game.HasWon && stage != null && stage.stageIndex + 1 < stage.campaign.stages.Length,
        };
        if (stage != null) run.boss = stage.Stage.portrait;
        var health = Object.FindFirstObjectByType<PlayerHealth>();
        if (health != null) { run.health = Mathf.Max(0, health.CurrentHealth); run.maxHealth = health.GetTotalMaxHealth(); }
        var cards = Object.FindFirstObjectByType<LevelUpManager>();
        if (cards != null)
            foreach (var card in cards.Upgrades)
            {
                int owned = cards.GetActiveLevel(card.upgradeID);
                if (owned > 0) run.build.Add(new Skill { icon = card.icon, name = card.upgradeName, level = owned, max = card.maxLevel });
            }
        if (game.TryGetComponent(out RunTelemetry telemetry))
        {
            run.level = telemetry.Level;
            run.details.Add(("LEVEL REACHED", telemetry.Level.ToString()));
            run.details.Add(("DAMAGE DEALT", telemetry.DamageDealt.ToString("N0")));
            run.details.Add(("DAMAGE TAKEN", telemetry.DamageTaken.ToString()));
            if (telemetry.ReachedBoss) run.details.Add(("BOSS FIGHT", Clock(Mathf.Max(0, Mathf.FloorToInt(telemetry.BossFightSeconds)))));
        }
        if (game.TryGetComponent(out BountyDirector hunts))
        {
            run.details.Add(("HUNTS", $"{hunts.CompletedHunts}/{hunts.TotalHunts}"));
            run.details.Add(("CACHES", $"{hunts.CachesClaimed}/{hunts.TotalHunts}"));
        }
        return run;
    }
}
