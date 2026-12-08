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
    }
    public Stage[] stages;
    public FrontEndTheme theme;
    public Sprite[] shopIcons;
    public Sprite campTent, campShop, campGate, campFire;
    public Sprite heroSprite;
    public RuntimeAnimatorController heroController;
    public AudioClip purchaseSound;
    public bool Unlocked(int index) => stages != null && index >= 0 && index < stages.Length && index <= PlayerProfile.Current.unlockedStage;
}
