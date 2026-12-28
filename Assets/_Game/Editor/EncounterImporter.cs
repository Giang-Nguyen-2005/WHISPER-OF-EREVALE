using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EncounterImporter
{
    private const string DataFolder = "Assets/_Game/Data/Encounter";
    private const string PrefabFolder = "Assets/_Game/Prefabs/Encounter";
    [MenuItem("Tools/Demo/Configure Wave and Mire Warden Encounter")]
    public static void Configure()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != VongAmImporter.DemoScene) throw new InvalidOperationException("Open GroundCleanA first.");
        EnsureFolder(DataFolder); EnsureFolder(PrefabFolder);
        var pool = UnityEngine.Object.FindFirstObjectByType<ObjectPooler>();
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerManager>();
        var spawner = UnityEngine.Object.FindFirstObjectByType<EnemySpawner>();
        var game = UnityEngine.Object.FindFirstObjectByType<GameManager>();
        if (pool == null || player == null || spawner == null || game == null) throw new InvalidDataException("Incomplete demo scene.");

        MakeRole(pool, "SlimeWater", "Encounter_Swarm", "Swarm", 50, 1.6f, 5, 0.65f, 1.6f, 0.85f, 10, 1f, Color.white);
        MakeRole(pool, "SlimeWind", "Encounter_Runner", "Runner", 70, 2.9f, 5, 0.65f, 1.4f, 0.95f, 15, 1f, new Color(0.85f, 1f, 0.85f));
        MakeRole(pool, "SlimeMagma", "Encounter_Bulwark", "Bulwark", 240, 0.8f, 12, 0.8f, 2.2f, 1.45f, 25, 0.3f, new Color(0.85f, 0.75f, 0.7f));
        MakeRole(pool, "Vampire", "Encounter_Ranged", "Hexcaster", 90, 1.05f, 7, 5f, 2.4f, 1f, 20, 1f, Color.white);
        MakeRole(pool, "SlimeMagma", "Boss_MireWarden", "MireWarden", 2600, 1.2f, 12, 2f, 2f, 2.6f, 100, 0.15f, new Color(0.65f, 0.85f, 0.55f), true);

        string[] tags = { "Encounter_Swarm", "Encounter_Runner", "Encounter_Bulwark", "Encounter_Ranged" };
        spawner.ConfigureEncounter(player.transform, tags, new[] {
            Stage("FIRST CONTACT", 0, 0.4f, 1, 30, Mix(tags[0], 100)),
            Stage("QUICKENING", 30, 0.6f, 2, 40, Mix(tags[0], 65), Mix(tags[1], 35)),
            Stage("CROSSFIRE", 60, 0.95f, 2, 38, Mix(tags[0], 45), Mix(tags[1], 30), Mix(tags[3], 25)),
            Stage("BREAK THE LINE", 100, 1, 3, 42, Mix(tags[0], 35), Mix(tags[1], 30), Mix(tags[2], 20), Mix(tags[3], 15)),
            Stage("LAST PUSH", 140, 0.8f, 3, 48, Mix(tags[0], 35), Mix(tags[1], 30), Mix(tags[2], 20), Mix(tags[3], 15)),
            Stage("GATHER YOUR STRENGTH", 165, 3f, 0, 18)
        }, new[] { // Surges
            new EnemySpawner.Surge { startsAt = 30, count = 30, maxAlive = 60, mix = new[] { Mix(tags[0], 30), Mix(tags[1], 70) } },
            new EnemySpawner.Surge { startsAt = 90, count = 26, maxAlive = 58, mix = new[] { Mix(tags[0], 50), Mix(tags[1], 50) } },
            new EnemySpawner.Surge { startsAt = 150, count = 28, maxAlive = 60, mix = new[] { Mix(tags[0], 55), Mix(tags[1], 45) } }
        });
        foreach (var legacy in UnityEngine.Object.FindObjectsByType<WaveSpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (legacy.gameObject.scene == scene) { legacy.enabled = false; EditorUtility.SetDirty(legacy); }
        // Retain the original pools for other tools, but stop prewarming unused enemies.
        foreach (string tag in new[] { "SlimeWater", "SlimeWind", "SlimeMagma", "Vampire" }) pool.pools.First(p => p.tag == tag).size = 0;
        var run = new SerializedObject(game);
        run.FindProperty("requireBossVictory").boolValue = true;
        run.FindProperty("survivalDuration").floatValue = 180f;
        run.ApplyModifiedPropertiesWithoutUndo();
        var xp = new SerializedObject(UnityEngine.Object.FindFirstObjectByType<ExperienceManager>());
        xp.FindProperty("useLinearThresholds").boolValue = true;
        xp.FindProperty("experienceStep").intValue = 105;
        xp.FindProperty("baseExperience").intValue = 120;
        xp.FindProperty("experienceToNextLevel").intValue = 120;
        xp.FindProperty("currentLevel").intValue = 1;
        xp.FindProperty("currentExperience").intValue = 0;
        xp.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(spawner); EditorUtility.SetDirty(pool);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Debug.Log("ENCOUNTER_CONFIGURED stages=6 roles=4 bossHP=2600 bossAt=180 victory=bossDeath xp=120+105_per_level");
    }
    public static void BatchConfigure()
    {
        try { EditorSceneManager.OpenScene(VongAmImporter.DemoScene, OpenSceneMode.Single); Configure(); EditorApplication.Exit(0); }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
    private static EnemySpawner.EnemyMix Mix(string tag, float weight) => new EnemySpawner.EnemyMix { tag = tag, weight = weight };
    private static EnemySpawner.Stage Stage(string name, float time, float interval, int batch, int cap, params EnemySpawner.EnemyMix[] mix) =>
        new EnemySpawner.Stage { title = name, startsAt = time, interval = interval, batch = batch, maxAlive = cap, mix = mix };

    internal static void MakeRole(ObjectPooler pool, string templateTag, string poolTag, string name, int hp, float speed, int damage, float range,
        float cooldown, float scale, int xp, float pushScale, Color tint, bool boss = false, bool elite = false)
    {
        GameObject template = pool.pools.First(p => p.tag == templateTag).prefab;
        EnemyData source = template.GetComponent<EnemyBase>().data;
        if (source == null) throw new InvalidDataException("Missing enemy data on " + templateTag);
        string dataPath = DataFolder + "/" + name + ".asset";
        var data = AssetDatabase.LoadAssetAtPath<EnemyData>(dataPath);
        if (data == null) { data = UnityEngine.Object.Instantiate(source); AssetDatabase.CreateAsset(data, dataPath); }
        EditorUtility.CopySerialized(source, data);
        data.name = name; data.actorName = name; data.maxHealth = hp; data.baseSpeed = speed;
        data.contactDamage = damage; data.attackRange = range; data.attackCooldown = cooldown;
        data.healthScalesWithStage = name != "Swarm";
        if (data is RangedEnemyData ranged) { ranged.stopDistance = 3.8f; ranged.bulletSpeed = 3.2f; ranged.bulletLifeTime = 5f; }
        EditorUtility.SetDirty(data);
        GameObject root = PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(template));
        string prefabPath = PrefabFolder + "/" + name + ".prefab";
        try
        {
            foreach (var legacy in root.GetComponentsInChildren<EnemyManager>(true)) UnityEngine.Object.DestroyImmediate(legacy);
            EnemyBase enemy = root.GetComponent<EnemyBase>();
            if (boss) { UnityEngine.Object.DestroyImmediate(enemy); enemy = root.AddComponent<BossEnemy>(); }
            else if (elite) { UnityEngine.Object.DestroyImmediate(enemy); enemy = root.AddComponent<EliteEnemy>(); }
            enemy.data = data;
            var settings = new SerializedObject(enemy);
            settings.FindProperty("experienceReward").intValue = xp;
            settings.FindProperty("pushbackScale").floatValue = pushScale;
            if (enemy is RangedEnemy) settings.FindProperty("warningSeconds").floatValue = 0.35f;
            settings.ApplyModifiedPropertiesWithoutUndo();
            root.name = name; root.transform.localScale *= scale;
            var sprite = root.GetComponentInChildren<SpriteRenderer>(); if (sprite != null) sprite.color = tint;
            var rb = root.GetComponent<Rigidbody2D>();
            if (rb != null) { rb.mass = boss ? 12f : elite ? 5f : name == "Bulwark" ? 3f : 1f; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; }
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        var setting = pool.pools.FirstOrDefault(p => p.tag == poolTag);
        if (setting == null) { setting = new ObjectPooler.Pool { tag = poolTag }; pool.pools.Add(setting); }
        setting.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
        setting.size = boss || elite ? 1 : name == "Swarm" ? 24 : name == "Runner" ? 16 : 8;
        setting.maxSize = boss || elite ? 1 : name == "Swarm" ? 64 : name == "Runner" ? 48 : 24;
    }
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/'); EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
