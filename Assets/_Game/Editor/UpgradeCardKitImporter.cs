using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public static class UpgradeCardKitImporter
{
    public const string Source = @"C:\Users\Giang\stylized-vfx-lab\public\erevale-cards-v1";
    public const string Art = "Assets/_Game/Art/UI/UpgradeCardsV3";
    public const string LegacyFocusPath = "Assets/_Game/Art/UI/UpgradeCardsV2/CardFocusOverlay.png";
    public const string ThemePath = "Assets/_Game/Resources/UI/UpgradeCardTheme.asset";

#pragma warning disable 0649
    [Serializable] private class Regions { public float[] rarityBadge, levelPips, icon, title, description; }
    [Serializable] private class RarityEntry { public string rarity, label, bgFile, frameFile, fullFile, textColor, titleColor, accentHex; }
    [Serializable] private class Manifest
    {
        public int version;
        public string style;
        public int[] nativeSize;
        public Regions regions;
        public RarityEntry[] rarities;
    }
#pragma warning restore 0649

    [MenuItem("Tools/Erevale/Import Upgrade Card Kit")]
    public static void Configure() => ImportFrom(Source);

    public static void BatchImport()
    {
        try
        {
            Configure();
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            else throw;
        }
    }

    public static void ImportFrom(string source)
    {
        string manifestPath = Path.Combine(source, "cards_manifest.json");
        string raw = File.Exists(manifestPath) ? File.ReadAllText(manifestPath) : File.ReadAllText(Art + "/cards_manifest.json");
        var manifest = JsonUtility.FromJson<Manifest>(raw);
        if (manifest == null || manifest.nativeSize == null || manifest.nativeSize.Length != 2 || manifest.rarities == null || manifest.rarities.Length != 4)
            throw new InvalidDataException("Unsupported Gothic Relic card manifest.");

        Directory.CreateDirectory(Art);
        if (Directory.Exists(source))
        {
            foreach (var r in manifest.rarities)
            {
                CopyIfExists(Path.Combine(source, r.bgFile), Art + "/" + r.bgFile);
                CopyIfExists(Path.Combine(source, r.frameFile), Art + "/" + r.frameFile);
            }
            File.WriteAllText(Art + "/cards_manifest.json", raw);
        }
        AssetDatabase.Refresh();

        foreach (var r in manifest.rarities)
        {
            ImportCardSprite(Art + "/" + r.bgFile, manifest.nativeSize[0], manifest.nativeSize[1], FilterMode.Point);
            ImportCardSprite(Art + "/" + r.frameFile, manifest.nativeSize[0], manifest.nativeSize[1], FilterMode.Point);
        }
        if (File.Exists(Art + "/CardGlowHalo.png"))
            ImportCardSprite(Art + "/CardGlowHalo.png", 128, 128, FilterMode.Bilinear);

        var theme = AssetDatabase.LoadAssetAtPath<UpgradeCardTheme>(ThemePath);
        if (theme == null)
        {
            theme = ScriptableObject.CreateInstance<UpgradeCardTheme>();
            AssetDatabase.CreateAsset(theme, ThemePath);
        }

        theme.useSculptedFullFrame = true;
        theme.nativeSize = new Vector2(manifest.nativeSize[0], manifest.nativeSize[1]);
        theme.glowHalo = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/CardGlowHalo.png");
        theme.focus = AssetDatabase.LoadAssetAtPath<Sprite>(LegacyFocusPath);
        theme.rarityRegion = ToRect(manifest.regions.rarityBadge); theme.rarityRegion.xMin += 12f; // clear of the corner piece
        theme.levelRegion = ToRect(manifest.regions.levelPips); theme.levelRegion.xMax -= 12f;
        theme.iconRegion = ToRect(manifest.regions.icon);
        theme.titleRegion = ToRect(manifest.regions.title);
        theme.descriptionRegion = ToRect(manifest.regions.description);

        theme.titleColor = ColorOf("#F4F8FC");
        theme.descriptionColor = ColorOf("#CAD7E4");
        theme.levelColor = ColorOf("#DFE9F5");
        theme.titleFontSize = 20f;
        theme.descriptionFontSize = 15.5f;
        theme.labelFontSize = 13.5f;
        theme.font = AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(PixelArtImporter.FontPath)
            ?? AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(LocalizationImporter.FontPath);
        if (theme.font == null) throw new InvalidDataException("Bilingual font is missing.");

        theme.variants = manifest.rarities.Select(r => new UpgradeCardTheme.Variant
        {
            rarity = (UpgradeCardRarity)Enum.Parse(typeof(UpgradeCardRarity), r.rarity),
            background = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/" + r.bgFile),
            frame = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "/" + r.frameFile),
            textColor = ColorOf(r.textColor),
            titleColor = ColorOf(r.titleColor),
            accentColor = ColorOf(r.accentHex),
        }).ToArray();
        theme.background = theme.GetVariant(UpgradeCardRarity.Common).background;

        if (!theme.rarityDefaultsInitialized)
        {
            var skill = new[] { UpgradeCardRarity.Rare, UpgradeCardRarity.Rare, UpgradeCardRarity.Epic, UpgradeCardRarity.Epic, UpgradeCardRarity.Legendary };
            theme.rarityRules = new[]
            {
                Rule("04", skill), Rule("snow_spirit", skill), Rule("gravity_well", skill), Rule("spear_ascension", skill),
                Rule("storm", skill), Rule("ammo_pin", UpgradeCardRarity.Rare), Rule("ammo_return", UpgradeCardRarity.Rare)
            };
            theme.rarityDefaultsInitialized = true;
        }

        EditorUtility.SetDirty(theme);
        AssetDatabase.SaveAssets();
        Debug.Log("UPGRADE_CARD_KIT_V3_IMPORTED style=GothicRelic_HD2D variants=4 size=320x448 sculpted=true");
    }

    private static void CopyIfExists(string src, string dst)
    {
        if (File.Exists(src)) File.Copy(src, dst, true);
    }

    private static Rect ToRect(float[] a) => new Rect(a[0], a[1], a[2], a[3]);
    private static UpgradeCardTheme.RarityRule Rule(string id, params UpgradeCardRarity[] levels) => new UpgradeCardTheme.RarityRule { upgradeID = id, levels = levels };
    private static Color ColorOf(string value) { if (!ColorUtility.TryParseHtmlString(value, out Color c)) throw new InvalidDataException("Invalid card colour " + value); return c; }

    private static void ImportCardSprite(string path, int expectedW, int expectedH, FilterMode filter)
    {
        var t = (TextureImporter)AssetImporter.GetAtPath(path);
        if (t == null) throw new InvalidDataException("Missing texture importer: " + path);
        t.GetSourceTextureWidthAndHeight(out int w, out int h);
        if (w != expectedW || h != expectedH) throw new InvalidDataException($"Unexpected card sprite size {w}x{h} for {path}");
        t.textureType = TextureImporterType.Sprite;
        t.spriteImportMode = SpriteImportMode.Single;
        t.spritePixelsPerUnit = 100;
        t.filterMode = filter;
        t.mipmapEnabled = false;
        t.textureCompression = TextureImporterCompression.Uncompressed;
        t.npotScale = TextureImporterNPOTScale.None;
        t.alphaIsTransparency = true;
        t.wrapMode = TextureWrapMode.Clamp;
        t.maxTextureSize = 512;
        t.spriteBorder = Vector4.zero;
        var settings = new TextureImporterSettings();
        t.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteAlignment = (int)SpriteAlignment.Center;
        settings.spriteGenerateFallbackPhysicsShape = false;
        t.SetTextureSettings(settings);
        t.SaveAndReimport();
    }
}
