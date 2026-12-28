using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>Imports what Tools/PixelFX/make_combat_fx.py and make_pixel_font.py generate. Safe to run again.</summary>
public static class PixelArtImporter
{
    private const string Effects = "Assets/_Game/Resources/CombatFX", Icons = "Assets/_Game/Art/UI/Icons", Bars = "Assets/_Game/Art/UI/PixelHud", Menus = "Assets/_Game/Art/UI/Menu";
    private const string MenuArtPath = "Assets/_Game/Resources/UI/MenuArt.asset";
    private const string FontSource = "Assets/_Game/Art/UI/PixelFont/ErevalePixel.ttf";
    public const string FontPath = "Assets/_Game/Resources/UI/PixelFont.asset";

    [MenuItem("Erevale/Art/Import Pixel Art")]
    public static void Run()
    {
        AssetDatabase.Refresh();
        foreach (string folder in new[] { Effects, Icons, Bars, Menus })
            if (Directory.Exists(folder)) foreach (string file in Directory.GetFiles(folder, "*.png")) ImportSprite(file.Replace('\\', '/'));
        BakeFont();
        Assign();
        AssetDatabase.SaveAssets();
        Debug.Log("PIXEL_ART_IMPORTED");
    }
    private static void ImportSprite(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        // UI art: 75 pixels per 100 canvas units, so one pixel is 4/3 units.
        importer.spritePixelsPerUnit = path.StartsWith(Bars) || path.StartsWith(Menus) ? 75 : 32; importer.spriteBorder = Border(Path.GetFileNameWithoutExtension(path), path); importer.filterMode = FilterMode.Point; importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.npotScale = TextureImporterNPOTScale.None; importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();
    }

    private static Vector4 Border(string name, string path)
    {
        if (path.StartsWith(Menus)) return name.StartsWith("Tile") ? Vector4.one * 5f : Vector4.zero;
        if (!path.StartsWith(Bars)) return Vector4.zero;
        switch (name)
        {
            case "Panel": return Vector4.one * 9f;
            case "Slot": case "SlotGlow": case "Divider": case "Crest": return Vector4.zero;
            case "BarFrame": case "Keycap": return Vector4.one * 5f;
            case "BarFill": return new Vector4(1f, 3f, 1f, 3f);
            default: return Vector4.one * 6f;
        }
    }
    // Points the shared kit, the themes and the cards at the generated art. Other importers may set their own icons: run this last.
    private static void Assign()
    {
        Sprite Bar(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Bars + "/" + name + ".png");
        Sprite Icon(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Icons + "/" + name + ".png");
        var kit = Resources.Load<GothicUIKit>("UI/GothicUIKit");
        kit.panel = Bar("Panel"); kit.pill = Bar("Pill"); kit.keycap = Bar("Keycap"); kit.divider = Bar("Divider"); kit.titleCrest = Bar("Crest");
        kit.buttonIdle = Bar("Button"); kit.buttonHover = Bar("ButtonHover"); kit.buttonPressed = Bar("ButtonPressed"); kit.buttonDisabled = Bar("ButtonDisabled");
        kit.buttonPrimary = Bar("Primary"); kit.primaryHover = Bar("PrimaryHover"); kit.primaryPressed = Bar("PrimaryPressed");
        kit.barFrame = Bar("BarFrame"); kit.barFill = Bar("BarFill"); kit.slot = Bar("Slot"); kit.slotGlow = Bar("SlotGlow");
        kit.dashIcon = Icon("EchoLance"); kit.awakenIcon = Icon("Awaken");
        kit.ammoIcons = new[] { null, Icon("PinShot"), Icon("ReturnShot") }; // the starting shot keeps its own icon
        EditorUtility.SetDirty(kit);
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        foreach (string guid in AssetDatabase.FindAssets("t:FrontEndTheme")) { var theme = AssetDatabase.LoadAssetAtPath<FrontEndTheme>(AssetDatabase.GUIDToAssetPath(guid)); theme.font = font; EditorUtility.SetDirty(theme); }
        foreach (string guid in AssetDatabase.FindAssets("t:UpgradeCardTheme")) { var theme = AssetDatabase.LoadAssetAtPath<UpgradeCardTheme>(AssetDatabase.GUIDToAssetPath(guid)); theme.font = font; EditorUtility.SetDirty(theme); }
        var icons = new System.Collections.Generic.Dictionary<string, string> { ["01"] = "Power", ["02"] = "RapidFire", ["03"] = "FleetFoot", ["04"] = "FlameOrbit", ["storm"] = "Storm",
            ["snow_spirit"] = "Snow", ["gravity_well"] = "Gravity", ["spear_ascension"] = "EchoLance", ["toughness"] = "Toughness", ["ammo_pin"] = "PinShot", ["ammo_return"] = "ReturnShot" };
        foreach (string guid in AssetDatabase.FindAssets("t:UpgradeData", new[] { "Assets/_Game/Data/Demo" }))
        {
            var card = AssetDatabase.LoadAssetAtPath<UpgradeData>(AssetDatabase.GUIDToAssetPath(guid));
            if (card == null || !icons.TryGetValue(card.upgradeID, out string icon)) continue;
            card.icon = Icon(icon); EditorUtility.SetDirty(card);
        }
        foreach (string guid in AssetDatabase.FindAssets("t:CampaignCatalog"))
        {
            var catalog = AssetDatabase.LoadAssetAtPath<CampaignCatalog>(AssetDatabase.GUIDToAssetPath(guid));
            if (catalog.shopIcons != null && catalog.shopIcons.Length == 6) { System.Array.Copy(ShopIcons(), catalog.shopIcons, 6); EditorUtility.SetDirty(catalog); }
        }
        AssignMenus();
        Debug.Log("PIXEL_KIT_ASSIGNED");
    }

    private static Sprite[] ShopIcons() => new[] { "ShopHeart", "ShopReach", "ShopMana", "ShopBlade", "ShopReload", "FleetFoot" }.Select(n => AssetDatabase.LoadAssetAtPath<Sprite>(Icons + "/" + n + ".png")).ToArray();
    private static void AssignMenus()
    {
        Sprite Menu(string name) => AssetDatabase.LoadAssetAtPath<Sprite>(Menus + "/" + name + ".png");
        var art = AssetDatabase.LoadAssetAtPath<MenuArt>(MenuArtPath);
        if (art == null) { art = ScriptableObject.CreateInstance<MenuArt>(); AssetDatabase.CreateAsset(art, MenuArtPath); }
        art.wordmark = Menu("Wordmark"); art.lance = Menu("Lance"); art.rule = Menu("Rule"); art.shadeSide = Menu("ShadeSide"); art.shadeFoot = Menu("ShadeFoot");
        art.tile = Menu("Tile"); art.tileFocus = Menu("TileFocus"); art.tileChosen = Menu("TileChosen");
        art.pipOn = Menu("PipOn"); art.pipOff = Menu("PipOff"); art.pipNext = Menu("PipNext"); art.lockIcon = Menu("Lock"); art.check = Menu("Check"); art.arrow = Menu("Arrow"); art.roadOn = Menu("LineOn"); art.roadOff = Menu("LineOff");
        art.stagePictures = new[] { "mire_fen", "venom_hollow", "frozen_bastion", "eclipse_sanctum" }.Select(n => Menu("Stage_" + n)).ToArray();
        art.guidePictures = new[] { "Shoot", "Dash", "Cards", "Danger", "Camp" }.Select(n => Menu("Guide_" + n)).ToArray();
        art.shopIcons = ShopIcons();
        EditorUtility.SetDirty(art);
    }

    [MenuItem("Erevale/Art/Bake Pixel Font")]
    public static void BakeFont()
    {
        var source = AssetDatabase.LoadAssetAtPath<Font>(FontSource);
        if (source == null) throw new FileNotFoundException(FontSource);
        // 48 = 4 texels per font pixel, so every edge falls on a texel.
        var baked = TMP_FontAsset.CreateFontAsset(source, 48, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
        string glyphs = new string(GameLocalization.Catalog.Values.Concat(GameLocalization.Catalog.Keys).SelectMany(v => v).Concat(Enumerable.Range(32, 95).Select(c => (char)c))
            .Concat(Enumerable.Range(0x1EA0, 90).Select(c => (char)c)).Concat("ÀÁÂÃÈÉÊÌÍÒÓÔÕÙÚÝàáâãèéêìíòóôõùúýĂăĐđĨĩŨũƠơƯư").Where(c => !char.IsControl(c)).Distinct().ToArray());
        if (!baked.TryAddCharacters(glyphs, out string missing)) Debug.LogWarning("PIXEL_FONT_MISSING " + missing);
        baked.atlasPopulationMode = AtlasPopulationMode.Static;
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (existing != null)
        {
            // Keep the asset and its references; only the contents change.
            var atlas = existing.atlasTexture; var material = existing.material;
            EditorUtility.CopySerialized(baked.atlasTexture, atlas); atlas.name = "Erevale Pixel Atlas";
            EditorUtility.CopySerialized(baked.material, material); material.name = "Erevale Pixel Material"; material.mainTexture = atlas;
            EditorUtility.CopySerialized(baked, existing); existing.name = "PixelFont"; existing.material = material; existing.atlasTextures = new[] { atlas };
            EditorUtility.SetDirty(existing);
        }
        else
        {
            AssetDatabase.CreateAsset(baked, FontPath);
            baked.material.name = "Erevale Pixel Material"; AssetDatabase.AddObjectToAsset(baked.material, baked);
            baked.atlasTexture.name = "Erevale Pixel Atlas"; AssetDatabase.AddObjectToAsset(baked.atlasTexture, baked);
        }
        Debug.Log("PIXEL_FONT_READY glyphs=" + glyphs.Length);
    }
}
