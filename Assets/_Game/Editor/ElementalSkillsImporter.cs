using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class ElementalSkillsImporter
{
    private const string Art = "Assets/_Game/Art/PixelFX/ElementalSkills";
    private const string Anim = "Assets/_Game/Animation/Vfx/ElementalSkills";
    private const string Prefabs = "Assets/_Game/Prefabs/ElementalSkills";
    private const string Data = "Assets/_Game/Data/Demo";
    private static readonly string[] Names = { "ChainBolt", "ShockHit", "FlameExplosion", "GunHit", "FrozenStatus", "SnowSpiritIdle", "SnowSpiritCast", "FrostWind", "IceShatter", "GravityWell", "GravityCollapse" };
    [Serializable] private class Box { public int x, y, w, h; }
    [Serializable] private class Point { public float x, y; }
    [Serializable] private class Frame { public Box rect; }
    [Serializable] private class Layer { public string name, image; public float previewStrength = 1f; }
    [Serializable] private class Ellipse { public float radiusX, radiusY; }
    [Serializable] private class Sheet
    {
        public string name;
        public Box frameSize, sheet;
        public Point pivot, emitAnchor, startAnchor, endAnchor;
        public int frameCount, fps, ppu, impactFrame, emitFrame;
        public bool loop, trimmed, rotated;
        public Frame[] frames;
        public Layer[] layers;
        public float reachWorldUnits, rangeWorldUnits, coneAngle, radiusWorldUnits;
        public float mainReachWorldUnits, fanAngleDegrees;
        public Ellipse groundEllipse;
        public bool visualOnly;
    }
    [MenuItem("Tools/PixelFX/Import Elemental Skills into GroundCleanA")]
    public static void ImportAndConfigure()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != VongAmImporter.DemoScene) throw new InvalidOperationException("Open GroundCleanA first.");
        EnsureFolder(Anim); EnsureFolder(Prefabs);
        var library = AssetDatabase.LoadAssetAtPath<SkillVfxLibrary>(Data + "/ElementalVfx.asset");
        if (library == null) { library = ScriptableObject.CreateInstance<SkillVfxLibrary>(); AssetDatabase.CreateAsset(library, Data + "/ElementalVfx.asset"); }
        var retained = library.entries != null ? library.entries.Where(e => e != null && !Names.Contains(e.name)).ToArray() : Array.Empty<SkillVfxLibrary.Entry>();
        library.entries = Names.Select(name => ImportEffect(name)).Concat(retained).ToArray();
        EditorUtility.SetDirty(library);
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerManager>();
        var pool = UnityEngine.Object.FindFirstObjectByType<ObjectPooler>();
        var skills = player.GetComponent<ElementalSkills>();
        if (skills == null) skills = player.gameObject.AddComponent<ElementalSkills>();
        skills.vfx = library;
        skills.enemyLayer = LayerMask.GetMask("TargetSpear");
        foreach (var entry in library.entries)
        {
            var item = pool.pools.FirstOrDefault(p => p.tag == entry.poolTag);
            if (item == null) { item = new ObjectPooler.Pool { tag = entry.poolTag }; pool.pools.Add(item); }
            item.prefab = entry.prefab;
            item.size = entry.name.StartsWith("SnowSpirit", StringComparison.Ordinal) ? 1 : entry.name == "GunHit" ? 16 : 8;
            item.maxSize = entry.name.StartsWith("SnowSpirit", StringComparison.Ordinal) ? 1 : 64;
        }
        var snow = MakeUpgrade("SnowSpirit", "snow_spirit", "Snow Spirit", ElementalSkillModifier.Skill.SnowSpirit, library.Get("SnowSpiritIdle"), new[] {
            "Summon a snow spirit. Every 6s: frost wind; 25% freeze (0.8s), otherwise 30% slow (2s).",
            "Snow cooldown 6s > 5s. Wind damage 12 > 16.",
            "Wind splits into two fans. Each enemy is hit once per cast. Damage 16 > 20.",
            "Freeze chance 25% > 35%; duration 0.8s > 1.2s. Damage 20 > 24.",
            "Spear shatters frozen enemies: +25 area damage at ice impact. Wind damage 24 > 28."
        });
        var gravity = MakeUpgrade("GravityWell", "gravity_well", "Gravity Well", ElementalSkillModifier.Skill.Gravity, library.Get("GravityWell"), new[] {
            "Every 10s: pull enemies into a vortex for 2s, then collapse for 25 damage.",
            "Gravity cooldown 10s > 8s.",
            "Vortex duration 2s > 3s. Gather enemies for spear and flame combos.",
            "Pull speed 1.5 > 2.3. Stronger control of the marked area.",
            "Singularity: collapse damage 25 > 65, with one final inward pull."
        });
        var chain = MakeLightningChain();
        var levels = UnityEngine.Object.FindFirstObjectByType<LevelUpManager>();
        var config = new SerializedObject(levels);
        var upgrades = config.FindProperty("allUpgrades");
        for (int i = upgrades.arraySize - 1; i >= 0; i--)
        {
            var existing = upgrades.GetArrayElementAtIndex(i).objectReferenceValue as UpgradeData;
            if (existing == null || existing.modifier == null || string.IsNullOrEmpty(existing.upgradeID))
            {
                upgrades.GetArrayElementAtIndex(i).objectReferenceValue = null;
                upgrades.DeleteArrayElementAtIndex(i);
            }
        }
        foreach (var upgrade in new[] { snow, gravity })
        {
            bool found = false;
            for (int i = 0; i < upgrades.arraySize; i++) if (upgrades.GetArrayElementAtIndex(i).objectReferenceValue == upgrade) found = true;
            if (!found) { int index = upgrades.arraySize++; upgrades.GetArrayElementAtIndex(index).objectReferenceValue = upgrade; }
        }
        config.ApplyModifiedPropertiesWithoutUndo();
        var flame = AssetDatabase.LoadAssetAtPath<UpgradeData>(Data + "/FireBall_Buff.asset");
        flame.descriptionsPerLevel = new[] {
            "Add the first orbiting flame.", "Add a second flame.",
            "Add a third flame. Flame contact burns enemies for 2s (5 damage each 0.5s).",
            "Add a fourth flame for more coverage.",
            "Add a fifth flame. Burning enemies explode on death: 35 area damage at impact."
        };
        EditorUtility.SetDirty(flame);
        EditorUtility.SetDirty(skills); EditorUtility.SetDirty(pool);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Debug.Log("ELEMENTAL_IMPORT_OK effects=11 snow=5 gravity=5 burn=orbit3 explosion=orbit5");
    }
    public static void BatchImport()
    {
        try { EditorSceneManager.OpenScene(VongAmImporter.DemoScene, OpenSceneMode.Single); ImportAndConfigure(); EditorApplication.Exit(0); }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
    public static SkillVfxLibrary.Entry ImportEffect(string name, string artRoot = Art)
    {
        EnsureFolder(Anim); EnsureFolder(Prefabs);
        Sheet data = JsonUtility.FromJson<Sheet>(File.ReadAllText(artRoot + "/" + name + "/" + name + ".json"));
        if (data == null || data.name != name || data.frameSize == null || data.sheet == null || data.pivot == null || data.ppu != 32 ||
            data.frameCount < 1 || data.fps < 1 || data.frames == null || data.frames.Length != data.frameCount || data.layers == null ||
            data.layers.Length < 1 || data.trimmed || data.rotated || data.frames.Any(f => f == null || f.rect == null ||
                f.rect.w != data.frameSize.w || f.rect.h != data.frameSize.h || f.rect.x < 0 || f.rect.y < 0 ||
                f.rect.x + f.rect.w > data.sheet.w || f.rect.y + f.rect.h > data.sheet.h))
            throw new InvalidDataException("Invalid effect metadata: " + name);
        var sprites = new Dictionary<string, Sprite[]>();
        foreach (var layer in data.layers) sprites.Add(layer.name, Slice(name, layer, data, artRoot));
        if (!sprites.ContainsKey("Core")) throw new InvalidDataException("Missing Core: " + name);
        string path = Anim + "/" + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.name = name; clip.frameRate = data.fps;
        foreach (var layer in data.layers)
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve(layer.name == "Core" ? "" : layer.name, typeof(SpriteRenderer), "m_Sprite"),
                sprites[layer.name].Select((sprite, i) => new ObjectReferenceKeyframe { time = (float)i / data.fps, value = sprite }).ToArray());
        float duration = (float)data.frameCount / data.fps;
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.startTime = 0f; settings.stopTime = duration; settings.loopTime = data.loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        var events = new List<AnimationEvent>();
        int impact = data.emitAnchor != null ? data.emitFrame : data.impactFrame;
        if (!data.loop)
        {
            if (impact < 0 || impact >= data.frameCount) throw new InvalidDataException("Invalid event frame: " + name);
            if (!data.visualOnly && name != "SteamFade" && name != "SkyLanceGround") events.Add(new AnimationEvent { time = (float)impact / data.fps, functionName = nameof(VongAmEffect.Impact) });
            events.Add(new AnimationEvent { time = duration - 0.0001f, functionName = nameof(VongAmEffect.Complete) });
        }
        AnimationUtility.SetAnimationEvents(clip, events.ToArray()); EditorUtility.SetDirty(clip);
        string controllerPath = Anim + "/" + name + ".controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null) { controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath); controller.AddMotion(clip); }
        controller.layers[0].stateMachine.states[0].state.motion = clip; EditorUtility.SetDirty(controller);
        var root = new GameObject(name);
        string prefabPath = Prefabs + "/" + name + ".prefab";
        try
        {
            bool ground = name.StartsWith("Gravity", StringComparison.Ordinal) || name == "SkyLanceGround" || name.StartsWith("Blizzard", StringComparison.Ordinal) ||
                name == "SolarCharge" || name == "SolarBurst" || name == "ScorchPatch" || name == "HeavenlyThunderGround" || name.StartsWith("Steam", StringComparison.Ordinal);
            foreach (var layer in data.layers)
            {
                GameObject obj = layer.name == "Core" ? root : new GameObject(layer.name);
                if (obj != root) obj.transform.SetParent(root.transform, false);
                var renderer = obj.AddComponent<SpriteRenderer>();
                renderer.sprite = sprites[layer.name][0];
                renderer.sharedMaterial = GetMaterial(layer.name == "Glow");
                renderer.color = new Color(1, 1, 1, layer.previewStrength);
                renderer.sortingLayerName = ground ? "Default" : "Gun";
                renderer.sortingOrder = (name == "ScorchPatch" ? 10 : ground ? 12 : name == "SkyLanceFall" ? 110 : 90) + (layer.name == "Glow" ? 1 : 0);
            }
            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            root.AddComponent<VongAmEffect>().Configure(duration, data.fps, data.loop);
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        Debug.Log($"ELEMENTAL_CLIP {name} frames={data.frameCount} fps={data.fps} length={clip.length} loop={data.loop}");
        return new SkillVfxLibrary.Entry {
            name = name, poolTag = "Skill_" + name, prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), duration = duration,
            impactDelay = data.loop ? 0f : (float)impact / data.fps,
            emitOffset = data.emitAnchor != null ? new Vector2((data.emitAnchor.x - data.pivot.x) / data.ppu, (data.pivot.y - data.emitAnchor.y) / data.ppu) : Vector2.zero,
            boltLength = data.startAnchor != null && data.endAnchor != null ? Vector2.Distance(new Vector2(data.startAnchor.x, data.startAnchor.y), new Vector2(data.endAnchor.x, data.endAnchor.y)) / data.ppu : 2.5f,
            range = data.rangeWorldUnits > 0f ? data.rangeWorldUnits : data.reachWorldUnits > 0f ? data.reachWorldUnits : data.mainReachWorldUnits,
            coneAngle = data.coneAngle > 0f ? data.coneAngle : data.fanAngleDegrees, radius = data.radiusWorldUnits,
            ellipse = data.groundEllipse != null ? new Vector2(data.groundEllipse.radiusX, data.groundEllipse.radiusY) / data.ppu : Vector2.zero,
            visualOnly = data.visualOnly || name == "SteamFade" || name == "SkyLanceGround"
        };
    }
    private static Sprite[] Slice(string name, Layer layer, Sheet data, string artRoot)
    {
        string path = artRoot + "/" + name + "/" + layer.image;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        if (width != data.sheet.w || height != data.sheet.h) throw new InvalidDataException("PNG size mismatch: " + path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = data.ppu; importer.filterMode = layer.name == "Glow" ? FilterMode.Bilinear : FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None; importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 2048;
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        var factories = new SpriteDataProviderFactories(); factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
        var old = provider.GetSpriteRects().ToDictionary(r => r.name);
        var rects = data.frames.Select((f, i) => {
            string frameName = name + "_" + layer.name + "_" + i.ToString("D2");
            return new SpriteRect { name = frameName, spriteID = old.TryGetValue(frameName, out var previous) ? previous.spriteID : GUID.Generate(),
                rect = new Rect(f.rect.x, height - f.rect.y - f.rect.h, f.rect.w, f.rect.h), alignment = SpriteAlignment.Custom,
                pivot = new Vector2(data.pivot.x / f.rect.w, 1f - data.pivot.y / f.rect.h) };
        }).ToArray();
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply(); importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
        return rects.Select(r => sprites[r.name]).ToArray();
    }
    private static Material GetMaterial(bool glow)
    {
        string path = Art + (glow ? "/ElementalGlow.mat" : "/ElementalCore.mat");
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find(glow ? "Erevale/ArcaneLanceGlow" : "Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) throw new InvalidDataException("Missing elemental shader.");
            material = new Material(shader); AssetDatabase.CreateAsset(material, path);
        }
        return material;
    }
    internal static UpgradeData MakeUpgrade(string file, string id, string title, ElementalSkillModifier.Skill kind, SkillVfxLibrary.Entry icon, string[] descriptions)
    {
        string path = Data + "/" + file + "Modifier.asset";
        var modifier = AssetDatabase.LoadAssetAtPath<ElementalSkillModifier>(path);
        if (modifier == null) { modifier = ScriptableObject.CreateInstance<ElementalSkillModifier>(); AssetDatabase.CreateAsset(modifier, path); }
        modifier.skill = kind; EditorUtility.SetDirty(modifier);
        path = Data + "/" + file + "Upgrade.asset";
        var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeData>(path);
        if (upgrade == null)
        {
            // Existing cards keep the short texts edited in their assets.
            upgrade = ScriptableObject.CreateInstance<UpgradeData>(); upgrade.descriptionsPerLevel = descriptions; AssetDatabase.CreateAsset(upgrade, path);
        }
        upgrade.upgradeID = id; upgrade.upgradeName = title; upgrade.modifier = modifier; upgrade.requiredUpgradeID = "";
        upgrade.maxLevel = 5; upgrade.valuesPerLevel = new float[] { 1, 2, 3, 4, 5 }; upgrade.evolves = true;
        upgrade.icon = icon.prefab.GetComponent<SpriteRenderer>().sprite; EditorUtility.SetDirty(upgrade);
        return upgrade;
    }
    private static UpgradeData MakeLightningChain()
    {
        string path = Data + "/SmiteChainModifier.asset";
        var modifier = AssetDatabase.LoadAssetAtPath<SmiteModifier>(path);
        if (modifier == null) { modifier = ScriptableObject.CreateInstance<SmiteModifier>(); AssetDatabase.CreateAsset(modifier, path); }
        modifier.damageIncrease = 0; modifier.cooldownReduction = 0; modifier.strikeIncrease = 0; modifier.unlockChainLightning = true;
        EditorUtility.SetDirty(modifier);
        path = Data + "/Smite_Buff_05.asset";
        var upgrade = AssetDatabase.LoadAssetAtPath<UpgradeData>(path);
        if (upgrade == null) { upgrade = ScriptableObject.CreateInstance<UpgradeData>(); AssetDatabase.CreateAsset(upgrade, path); }
        upgrade.upgradeID = "smite_5"; upgrade.upgradeName = "Chain Lightning"; upgrade.requiredUpgradeID = "smite_4";
        upgrade.maxLevel = 1; upgrade.valuesPerLevel = new float[] { 0f }; upgrade.modifier = modifier;
        upgrade.icon = AssetDatabase.LoadAssetAtPath<UpgradeData>(Data + "/Smite_Buff_04.asset").icon;
        upgrade.descriptionsPerLevel = new[] { "Each lightning strike jumps to up to 2 more enemies within 2.5 units. Each enemy is hit once per cast." };
        EditorUtility.SetDirty(upgrade);
        return upgrade;
    }
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/'); EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
