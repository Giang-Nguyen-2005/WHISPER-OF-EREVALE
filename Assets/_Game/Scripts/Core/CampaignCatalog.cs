using System;
using UnityEngine;

[CreateAssetMenu(menuName = "Erevale/Campaign Catalog")]
public class CampaignCatalog : ScriptableObject
{
    [Serializable] public class Stage
    {
        public string id, title, sceneName, bossTag, description;
        public Sprite portrait;
        public SurvivalBiome biome;
        public Color groundTint = Color.white, ambience = new Color(0.1f, 0.15f, 0.12f);
        [Header("Difficulty (regular enemies and elites; bosses use their own data)")]
        [Min(0.1f)] public float enemyHealth = 1f;
        [Min(0.1f)] public float enemyDamage = 1f;
        [Tooltip("Multiplies every wave spawn interval. Below 1 means faster spawns.")]
        [Min(0.1f)] public float spawnInterval = 1f;
        [Min(0)] public int victoryGoldBonus;
    }
    public Stage[] stages;
    public FrontEndTheme theme;
    public Sprite[] shopIcons;
    public Sprite campTent, campShop, campGate, campFire;
    public Sprite heroSprite;
    public RuntimeAnimatorController heroController;
    public bool Unlocked(int index) => stages != null && index >= 0 && index < stages.Length && index <= PlayerProfile.Current.unlockedStage;
}
