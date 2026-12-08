using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;

public static class FrontEndImporter
{
    private const string Source = "Assets/_Game/Art/UI";
    private const string Output = "Assets/_Game/Art/UI/FrontEnd";
    private const string ThemePath = "Assets/_Game/Data/UI/FrontEndTheme.asset";
    [MenuItem("Tools/Demo/Configure Lobby Shop and Save UI")]
    public static void Configure()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != VongAmImporter.DemoScene) throw new InvalidOperationException("Open GroundCleanA first.");
        EnsureFolder(Output); EnsureFolder("Assets/_Game/Data/UI");
        var theme = AssetDatabase.LoadAssetAtPath<FrontEndTheme>(ThemePath);
        if (theme == null) { theme = ScriptableObject.CreateInstance<FrontEndTheme>(); AssetDatabase.CreateAsset(theme, ThemePath); }
        theme.panel = CopySkin("RectangleBox_96x96.png", "Panel.png", new Vector4(8, 8, 8, 8));
        theme.button = CopySkin("Button_52x14.png", "Button.png", new Vector4(5, 4, 5, 4));
        theme.coin = First(Source + "/CoinIcon_16x18.png");
        theme.ornament = First(Source + "/TopPatternPanel_01_33x15.png");
        theme.vitalityIcon = First(Source + "/HeartIcons_32x32.png");
        theme.gemIcon = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/ExpGem.prefab").GetComponentInChildren<SpriteRenderer>().sprite;
        theme.manaIcon = AssetDatabase.LoadAllAssetsAtPath(Source + "/ItemsIcons_24x24.png").OfType<Sprite>()
            .OrderBy(s => Vector2.Distance(s.rect.center, new Vector2(16, 80))).First();
        theme.spiritFrames = AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/PixelFX/ElementalSkills/SnowSpiritIdle/SnowSpiritIdle_Core.png").OfType<Sprite>().OrderBy(s => s.name).ToArray();
        theme.purchaseFrames = AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/PixelFX/VongAm/GuardBreak.png").OfType<Sprite>().OrderBy(s => s.name).ToArray();
        theme.font = UnityEngine.Object.FindFirstObjectByType<TextMeshProUGUI>(FindObjectsInactive.Include).font;
        theme.credits = "WHISPER OF EREVALE\n\nUnity 6 / TextMesh Pro\nThaleah Pixel Font\nVFX: PixelFX / stylized-vfx-lab\n\nUI, character, environment and audio assets:\nimported project packs\nSource inventory: docs/ASSET_CREDITS.md";
        if (theme.spiritFrames.Length != 16 || theme.purchaseFrames.Length == 0 || theme.font == null) throw new InvalidDataException("Missing front end theme assets.");
        var game = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerManager>();
        var front = game.GetComponent<FrontEndUI>();
        if (front == null) front = game.gameObject.AddComponent<FrontEndUI>();
        front.theme = theme;
        if (player.GetComponent<GemMagnet>() == null) player.gameObject.AddComponent<GemMagnet>();
        var settings = new SerializedObject(game); settings.FindProperty("waitForStart").boolValue = true; settings.ApplyModifiedPropertiesWithoutUndo();
        if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() == null) new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        EditorUtility.SetDirty(theme); EditorUtility.SetDirty(front); EditorUtility.SetDirty(player);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Debug.Log("FRONTEND_CONFIGURED lobby shop=3 ranks=3 save=profile-v1.json settings=audio+fullscreen reusedUI=True");
    }
    public static void BatchConfigure()
    {
        try { EditorSceneManager.OpenScene(VongAmImporter.DemoScene, OpenSceneMode.Single); Configure(); EditorApplication.Exit(0); }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
    private static Sprite First(string path)
    {
        var sprite = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s => s.name).FirstOrDefault();
        if (sprite == null) throw new InvalidDataException("No sprite at " + path);
        return sprite;
    }
    private static Sprite CopySkin(string source, string target, Vector4 borders)
    {
        string path = Output + "/" + target;
        File.Copy(Source + "/" + source, path, true); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 32f; importer.spriteBorder = borders; importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false; importer.alphaIsTransparency = true; importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.npotScale = TextureImporterNPOTScale.None; importer.wrapMode = TextureWrapMode.Clamp;
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
        importer.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/'); EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
