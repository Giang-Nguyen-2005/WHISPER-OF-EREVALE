using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class GothicUIKitImporter
{
    private const string ArtDir = "Assets/_Game/Art/UI/GothicUIKit";
    private const string AssetPath = "Assets/_Game/Resources/UI/GothicUIKit.asset";

    [MenuItem("Tools/Erevale/Import Gothic UI Kit")]
    public static void Configure()
    {
        AssetDatabase.Refresh();
        EnsureFolder("Assets/_Game/Resources/UI");

        var kit = AssetDatabase.LoadAssetAtPath<GothicUIKit>(AssetPath);
        if (kit == null)
        {
            kit = ScriptableObject.CreateInstance<GothicUIKit>();
            AssetDatabase.CreateAsset(kit, AssetPath);
        }

        kit.panel         = ImportSliced("ui_panel_9slice.png",  new Vector4(24, 24, 24, 24));
        kit.pill          = ImportSliced("ui_pill_9slice.png",   new Vector4(16, 12, 16, 12));
        kit.buttonIdle    = ImportSliced("ui_button_idle.png",   new Vector4(16, 10, 16, 10));
        kit.buttonPrimary = ImportSliced("ui_button_primary.png", new Vector4(16, 10, 16, 10));
        kit.keycap        = ImportSliced("ui_keycap.png",        new Vector4(7, 7, 7, 7));
        kit.divider       = ImportSliced("ui_divider.png",       Vector4.zero);
        kit.titleCrest    = ImportSliced("ui_title_crest.png",   Vector4.zero);
        kit.spiritFrames  = ImportGrid("erevale_spirit_idle.png", 64, 64, 4, 4);

        EditorUtility.SetDirty(kit);
        AssetDatabase.SaveAssets();
        Debug.Log("GOTHIC_UI_KIT_IMPORTED asset=" + AssetPath + " spiritFrames=" + kit.spiritFrames.Length);
    }

    private static Sprite ImportSliced(string fileName, Vector4 border)
    {
        string path = ArtDir + "/" + fileName;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) throw new FileNotFoundException("Missing Gothic UI sprite", path);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 32;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.spriteBorder = border;

        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteGenerateFallbackPhysicsShape = false;
        importer.SetTextureSettings(settings);

        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite[] ImportGrid(string fileName, int cellW, int cellH, int cols, int rows)
    {
        string path = ArtDir + "/" + fileName;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) throw new FileNotFoundException("Missing Gothic UI sprite sheet", path);

        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 32;
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.SaveAndReimport();

        int totalH = rows * cellH;
        var rects = new SpriteRect[cols * rows];
        for (int i = 0; i < rects.Length; i++)
        {
            int c = i % cols;
            int r = i / cols;
            rects[i] = new SpriteRect
            {
                name = "erevale_spirit_" + i.ToString("00"),
                rect = new Rect(c * cellW, totalH - (r + 1) * cellH, cellW, cellH),
                alignment = SpriteAlignment.Center,
                pivot = Vector2.one * 0.5f,
                spriteID = GUID.Generate()
            };
        }

        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
            rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();

        var loaded = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name, s => s);
        return rects.Select(r => loaded[r.name]).ToArray();
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
