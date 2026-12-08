using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BountyImporter
{
    [MenuItem("Tools/Demo/Configure Optional Elite Hunts")]
    public static void Configure()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != VongAmImporter.DemoScene) throw new InvalidOperationException("Open GroundCleanA first.");
        var game = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        var pool = UnityEngine.Object.FindFirstObjectByType<ObjectPooler>();
        if (game == null || pool == null) throw new InvalidOperationException("Missing demo managers.");
        EncounterImporter.MakeRole(pool, "SlimeMagma", "Elite_AmberSentinel", "AmberSentinel", 600, 1.35f, 12, 2.6f, 2.4f, 1.8f, 20, 0.35f, new Color(1f, 0.8f, 0.45f), elite: true);
        EncounterImporter.MakeRole(pool, "SlimeWind", "Elite_DuskSentinel", "DuskSentinel", 900, 1.55f, 16, 2.6f, 2.1f, 1.9f, 30, 0.35f, new Color(0.85f, 0.7f, 1f), elite: true);
        var director = game.GetComponent<BountyDirector>() ?? game.gameObject.AddComponent<BountyDirector>();
        director.hunts = new[] {
            new BountyDirector.Hunt { title = "AMBER SENTINEL", poolTag = "Elite_AmberSentinel", startsAt = 60f, duration = 30f, experience = 60, health = 10, mana = 20 },
            new BountyDirector.Hunt { title = "DUSK SENTINEL", poolTag = "Elite_DuskSentinel", startsAt = 120f, duration = 30f, experience = 90, health = 15, mana = 25 }
        };
        var sprites = AssetDatabase.LoadAllAssetsAtPath("Assets/_Game/Art/Valley Ruin Asset Pack V0.3/Objects/ChestSheet.png").OfType<Sprite>().ToArray();
        director.chestClosed = sprites.Single(s => s.name == "ChestSheet_0");
        director.chestOpen = sprites.Single(s => s.name == "ChestSheet_4");
        director.chestMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/PixelFX/ElementalSkills/ElementalCore.mat");
        if (director.chestMaterial == null) throw new InvalidOperationException("Missing unlit cache material.");
        var hud = game.GetComponent<BountyRunUI>() ?? game.gameObject.AddComponent<BountyRunUI>();
        EditorUtility.SetDirty(director); EditorUtility.SetDirty(hud); EditorUtility.SetDirty(pool);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Debug.Log("BOUNTY_CONFIGURED hunts=2 starts=60,120 warning=3 duration=30 cache=20 eliteHP=600,900");
    }
    public static void BatchConfigure()
    {
        try { EditorSceneManager.OpenScene(VongAmImporter.DemoScene, OpenSceneMode.Single); Configure(); EditorApplication.Exit(0); }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}
