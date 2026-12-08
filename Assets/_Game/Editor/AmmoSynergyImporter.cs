using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AmmoSynergyImporter
{
    private const string Art = "Assets/_Game/Art/PixelFX/AmmoSynergy";
    private const string Icons = "Assets/_Game/Art/UI/AmmoSynergy";
    private static readonly string[] Names = {
        "RicochetProjectile", "RicochetHit", "PinProjectile", "PinStuck", "PinDischarge", "ReturnProjectile", "ReturnTurn", "ReturnHit",
        "CircuitLink", "CircuitNode", "CircuitHit", "FrostShard", "FrostSplit", "GravityAmmoCharge", "GravityAmmoRelease", "SteamForm", "SteamField", "SteamFade"
    };
    [MenuItem("Tools/PixelFX/Import Ammo and Synergies into GroundCleanA")]
    public static void Configure()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != VongAmImporter.DemoScene) throw new InvalidOperationException("Open GroundCleanA first.");
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerManager>();
        var pool = UnityEngine.Object.FindFirstObjectByType<ObjectPooler>();
        var skills = player.GetComponent<ElementalSkills>();
        if (skills == null || skills.vfx == null || pool == null) throw new InvalidOperationException("Missing base elemental configuration.");
        var retained = skills.vfx.entries.Where(e => !Names.Contains(e.name)).ToArray();
        skills.vfx.entries = retained.Concat(Names.Select(name => ElementalSkillsImporter.ImportEffect(name, Art))).ToArray();
        foreach (string name in Names)
        {
            var entry = skills.vfx.Get(name);
            var item = pool.pools.FirstOrDefault(p => p.tag == entry.poolTag);
            if (item == null) { item = new ObjectPooler.Pool { tag = entry.poolTag }; pool.pools.Add(item); }
            item.prefab = entry.prefab; item.size = name.EndsWith("Projectile", StringComparison.Ordinal) ? 8 : 4;
            item.maxSize = name.EndsWith("Projectile", StringComparison.Ordinal) || name == "FrostShard" ? 128 : name == "PinStuck" ? 96 : 32;
        }
        string projectilePath = "Assets/_Game/Prefabs/ElementalSkills/AmmoProjectile.prefab";
        var root = new GameObject("AmmoProjectile", typeof(ArcaneProjectile));
        try { PrefabUtility.SaveAsPrefabAsset(root, projectilePath); }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        var projectiles = pool.pools.FirstOrDefault(p => p.tag == "AmmoProjectile");
        if (projectiles == null) { projectiles = new ObjectPooler.Pool { tag = "AmmoProjectile" }; pool.pools.Add(projectiles); }
        projectiles.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(projectilePath); projectiles.size = 24; projectiles.maxSize = 128;
        var loadout = player.GetComponent<AmmoLoadout>() ?? player.gameObject.AddComponent<AmmoLoadout>();
        loadout.ammoIcons = new[] { Icon("Ricochet"), Icon("Pin"), Icon("Return") };
        loadout.synergyIcons = new[] { Icon("FrostReflection"), Icon("Circuit"), Icon("GravityAmmo"), Icon("Steam") };
        var hud = player.GetComponent<AmmoRunUI>() ?? player.gameObject.AddComponent<AmmoRunUI>();
        EditorUtility.SetDirty(loadout); EditorUtility.SetDirty(hud); EditorUtility.SetDirty(pool); EditorUtility.SetDirty(skills.vfx);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Debug.Log("AMMO_IMPORT_OK effects=" + skills.vfx.entries.Length + " new=18 icons=7 ammo=3 synergies=4");
    }
    private static Sprite Icon(string name)
    {
        string path = Icons + "/Icon_" + name + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 32f; importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.alphaIsTransparency = true;
        importer.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    public static void BatchConfigure()
    {
        try { EditorSceneManager.OpenScene(VongAmImporter.DemoScene, OpenSceneMode.Single); Configure(); EditorApplication.Exit(0); }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}
