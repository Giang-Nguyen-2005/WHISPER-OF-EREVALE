using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class AscensionImporter
{
    private const string Art = "Assets/_Game/Art/PixelFX/Ascension";
    private const string Data = "Assets/_Game/Data/Demo";
    private static readonly string[] Names = {
        "SpearThrust_Long", "SpearThrust_Grand", "SkyLanceFall", "SkyLanceGround",
        "FrostWind_Wide", "FrostWind_Ascended", "SnowQueenIdle", "SnowQueenCast", "BlizzardArrival", "BlizzardField",
        "SolarOrb", "SolarCharge", "SolarBurst", "ScorchPatch", "EmberSeed"
    };

    [MenuItem("Tools/PixelFX/Import Ascensions into GroundCleanA")]
    public static void Configure()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != VongAmImporter.DemoScene) throw new InvalidOperationException("Open GroundCleanA first.");
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerManager>();
        var skills = player.GetComponent<ElementalSkills>();
        if (skills == null || skills.vfx == null) throw new InvalidOperationException("Import base elemental skills first.");
        var library = skills.vfx;
        var retained = library.entries.Where(e => !Names.Contains(e.name)).ToArray();
        library.entries = retained.Concat(Names.Select(name => ElementalSkillsImporter.ImportEffect(name, Art))).ToArray();
        EditorUtility.SetDirty(library);
        var pool = UnityEngine.Object.FindFirstObjectByType<ObjectPooler>();
        foreach (string name in Names)
        {
            var entry = library.Get(name);
            var item = pool.pools.FirstOrDefault(p => p.tag == entry.poolTag);
            if (item == null) { item = new ObjectPooler.Pool { tag = entry.poolTag }; pool.pools.Add(item); }
            item.prefab = entry.prefab;
            bool spirit = name.StartsWith("SnowQueen", StringComparison.Ordinal);
            item.size = spirit ? 1 : name == "SolarOrb" ? 6 : 4;
            item.maxSize = spirit ? 1 : name == "EmberSeed" ? 16 : 32;
        }
        var ascension = player.GetComponent<SkillAscension>() ?? player.gameObject.AddComponent<SkillAscension>();
        var spear = player.GetComponent<SpearWeapon>();
        spear.useAscension = true; spear.ascensionLevel = 0;
        var serialized = new SerializedObject(spear);
        serialized.FindProperty("lanceImpactDelay").floatValue = 5f / 30f;
        serialized.FindProperty("lanceDuration").floatValue = 16f / 30f;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        ArcaneLanceImporter.RetimePlayer(player, 5f / 30f, 16f / 30f);

        var spearUpgrade = ElementalSkillsImporter.MakeUpgrade("SpearAscension", "spear_ascension", "Echo Lance", ElementalSkillModifier.Skill.Spear, library.Get("SpearThrust_Long"), new[] {
            "Thrust damage 60 > 80. Marked targets still detonate and grant guard. Cooldown 3s.",
            "Long Lance: reach 3 > 4.5 units; damage 80 > 90.",
            "Triple Lance: three piercing rays. Each enemy takes one hit per cast. Damage 90 > 100.",
            "Grand Lance: reach 4.5 > 6 units, wider thrusts. Damage 100 > 110.",
            "Sky Lance: every 3 successful thrusts summon a lance from above for 140 area damage. Thrust damage 110 > 120."
        });
        spearUpgrade.icon = AssetDatabase.LoadAllAssetsAtPath(Art + "/SpearThrust_Long/SpearThrust_Long_Core.png").OfType<Sprite>().First(s => s.name.EndsWith("_05", StringComparison.Ordinal));
        EditorUtility.SetDirty(spearUpgrade);
        ElementalSkillsImporter.MakeUpgrade("SnowSpirit", "snow_spirit", "Snow Spirit", ElementalSkillModifier.Skill.SnowSpirit, library.Get("SnowQueenIdle"), new[] {
            "Summon a snow spirit. Every 6s: 3-unit frost fan; 25% freeze, otherwise slow. Damage 12.",
            "Wide Wind: reach 3 > 4.5, cone 60 > 90 degrees. Cooldown 6s > 5s. Damage 16.",
            "Wind splits into two fans; one hit per enemy per cast. Damage 20.",
            "Ascended Wind: reach 6, cone 120 degrees; 35% freeze for 1.2s. Damage 24.",
            "Snow Queen: every 3 casts creates a 2.5s blizzard. Spear shatters frozen enemies for 25 area damage. Wind damage 28."
        });
        var flame = AssetDatabase.LoadAssetAtPath<UpgradeData>(Data + "/FireBall_Buff.asset");
        flame.descriptionsPerLevel = new[] {
            "Add the first orbiting flame.", "Add a second flame.",
            "Add a third flame. Contact burns for 2s. Gravity + Flame creates a burning vortex.",
            "Add a fourth flame for more coverage.",
            "Solar Ascension: five solar orbs. Hits and burning deaths charge an 80-damage burst plus scorched ground (8s minimum cooldown). Burning deaths also explode."
        };
        EditorUtility.SetDirty(flame);
        var levels = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<LevelUpManager>());
        var list = levels.FindProperty("allUpgrades");
        if (!Enumerable.Range(0, list.arraySize).Any(i => list.GetArrayElementAtIndex(i).objectReferenceValue == spearUpgrade))
        {
            int index = list.arraySize++; list.GetArrayElementAtIndex(index).objectReferenceValue = spearUpgrade;
        }
        levels.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(pool); EditorUtility.SetDirty(spear); EditorUtility.SetDirty(ascension);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Debug.Log("ASCENSION_IMPORT_OK effects=" + library.entries.Length + " spear=5 snow=5 flame=5 storm=unchanged");
    }
    public static void BatchImport()
    {
        try { EditorSceneManager.OpenScene(VongAmImporter.DemoScene, OpenSceneMode.Single); Configure(); EditorApplication.Exit(0); }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}
