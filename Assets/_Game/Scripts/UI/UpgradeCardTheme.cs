using System;
using TMPro;
using UnityEngine;

public enum UpgradeCardRarity { Common, Rare, Epic, Legendary }
[CreateAssetMenu(menuName="UI/Erevale Upgrade Card Theme")]
public class UpgradeCardTheme : ScriptableObject
{
    [Serializable]
    public class Variant
    {
        public UpgradeCardRarity rarity;
        public Sprite background, frame, emblem, edgeOrnament;
        public Color textColor = Color.white;
        public Color titleColor = Color.white;
        public Color accentColor = Color.white;
    }
    [Serializable] public class RarityRule { public string upgradeID; public UpgradeCardRarity[] levels; }
    public Sprite background, focus, glowHalo;
    public bool useSculptedFullFrame = true;
    public TMP_FontAsset font;
    public Vector2 nativeSize=new Vector2(320,448), ornamentSize=new Vector2(28,80), emblemSize=new Vector2(32,32);
    public float emblemBottomMargin=6;
    public Rect rarityRegion, levelRegion, iconRegion, titleRegion, descriptionRegion;
    public Color titleColor, descriptionColor, levelColor;
    public float titleFontSize=20, descriptionFontSize=16, labelFontSize=14;
    public Variant[] variants;
    public RarityRule[] rarityRules;
    [HideInInspector] public bool rarityDefaultsInitialized;
    private static UpgradeCardTheme current;
    public static UpgradeCardTheme Current => current!=null ? current : (current=Resources.Load<UpgradeCardTheme>("UI/UpgradeCardTheme"));
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void ResetCache()=>current=null;
    public UpgradeCardRarity GetRarity(string id,int nextLevel)
    {
        if(rarityRules!=null)foreach(var rule in rarityRules)
            if(rule.upgradeID==id && rule.levels!=null && rule.levels.Length>0)return rule.levels[Mathf.Clamp(nextLevel-1,0,rule.levels.Length-1)];
        return UpgradeCardRarity.Common;
    }
    public Variant GetVariant(UpgradeCardRarity rarity)
    {
        foreach(var variant in variants)if(variant.rarity==rarity)return variant;
        return variants[0];
    }
}
