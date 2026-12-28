using UnityEngine;

/// <summary>
/// Reads the difficulty block of the stage being played and scales regular enemies.
/// Every stage shares one wave timeline, so a per-stage multiplier keeps the campaign
/// curve in data (CampaignCatalog asset) instead of duplicating four timelines.
/// Outside a campaign stage (sandbox scenes, tests) every multiplier is 1.
/// </summary>
public static class StageDifficulty
{
    private static CampaignCatalog.Stage Current => StageRun.Current != null && StageRun.Current.campaign != null ? StageRun.Current.Stage : null;

    public static float HealthMultiplier => Current != null ? Mathf.Max(0.1f, Current.enemyHealth) : 1f;
    public static float DamageMultiplier => Current != null ? Mathf.Max(0.1f, Current.enemyDamage) : 1f;
    public static float SpawnIntervalMultiplier => Current != null ? Mathf.Max(0.1f, Current.spawnInterval) : 1f;
    public static int VictoryGoldBonus => Current != null ? Mathf.Max(0, Current.victoryGoldBonus) : 0;

    public static int ScaleHealth(int baseHealth) => Mathf.Max(1, Mathf.RoundToInt(baseHealth * HealthMultiplier));
    public static int ScaleDamage(int baseDamage) => baseDamage <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(baseDamage * DamageMultiplier));
}
