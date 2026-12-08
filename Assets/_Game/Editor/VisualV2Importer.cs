using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class VisualV2Importer
{
    private const string Pixel = "Assets/_Game/Art/PixelFX";
    private const string BossArt = "Assets/_Game/Art/Bosses/MireWarden";
    private const string BossData = "Assets/_Game/Data/Encounter/MireWardenAnimations.asset";
    private static readonly string[] Suite = { "SpearLv1_Thrust", "SpearLv2_Long", "SpearLv3_Triple", "SpearLv4_Grand", "SkyLanceFall", "SkyLanceGround" };
    private static readonly string[] Octo = { "FrostWind", "GravityWell", "GravityCollapse", "SolarBurst", "SpearThrust_Long" };
    private static readonly string[] Clips = { "Idle", "Walk", "ChargeWindup", "Charge", "SlamWindup", "SlamImpact", "Recovery", "Death", "SlamVFX" };
    private static readonly string[] Directions = { "South", "North", "East", "West" };
    [Serializable] private class Box { public int x, y, w, h; }
    [Serializable] private class Point { public float x, y; }
    [Serializable] private class Frame { public Box rect; }
    [Serializable] private class Frames { public Frame[] frames; }
    [Serializable] private class Views
    {
        public Frames South, North, East, West;
        public Frames Get(int direction) => direction == 0 ? South : direction == 1 ? North : direction == 2 ? East : West;
    }
    [Serializable] private class Sheet
    {
        public string name, image, enragedOverlayImage;
        public Box frameSize, sheet;
        public Point pivot;
        public int frameCount, fps, ppu, impactFrame;
        public bool loop;
        public Views directions;
    }

    [MenuItem("Tools/PixelFX/Apply Spear Octopath and Mire Warden v2")]
    public static void Configure()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != VongAmImporter.DemoScene) throw new InvalidOperationException("Open GroundCleanA first.");
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerManager>();
        var pool = UnityEngine.Object.FindFirstObjectByType<ObjectPooler>();
        var library = player.GetComponent<ElementalSkills>().vfx;
        var replacements = Octo.Select(n => ElementalSkillsImporter.ImportEffect(n, Pixel + "/OctopathV2"))
            .Concat(Suite.Select(n => ElementalSkillsImporter.ImportEffect(n, Pixel + "/SpearSuiteV2"))).ToArray();
        var names = replacements.Select(e => e.name).ToArray();
        library.entries = library.entries.Where(e => !names.Contains(e.name)).Concat(replacements).ToArray();
        foreach (var entry in replacements)
        {
            var setting = pool.pools.FirstOrDefault(p => p.tag == entry.poolTag);
            if (setting == null) { setting = new ObjectPooler.Pool { tag = entry.poolTag }; pool.pools.Add(setting); }
            setting.prefab = entry.prefab; setting.size = 4; setting.maxSize = 32;
        }
        var spear = player.GetComponent<SpearWeapon>();
        spear.useAscension = spear.useSpearSuiteV2 = true;
        var config = new SerializedObject(spear);
        config.FindProperty("lanceImpactDelay").floatValue = 6f / 30f;
        config.FindProperty("lanceDuration").floatValue = 20f / 30f;
        config.ApplyModifiedPropertiesWithoutUndo();
        ArcaneLanceImporter.RetimePlayer(player, 6f / 30f, 20f / 30f);
        ConfigureBoss(pool);
        EditorUtility.SetDirty(library); EditorUtility.SetDirty(pool); EditorUtility.SetDirty(spear);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        Debug.Log("VISUAL_V2_OK effects=" + library.entries.Length + " spear=20f@30 impact=6 sky=32f impact=15 boss=9_clips_4_directions");
    }

    private static void ConfigureBoss(ObjectPooler pool)
    {
        var library = AssetDatabase.LoadAssetAtPath<BossAnimationLibrary>(BossData);
        if (library == null) { library = ScriptableObject.CreateInstance<BossAnimationLibrary>(); AssetDatabase.CreateAsset(library, BossData); }
        var clips = new List<BossAnimationLibrary.Clip>();
        foreach (string name in Clips)
        {
            var sheet = JsonUtility.FromJson<Sheet>(File.ReadAllText(BossArt + "/MireWarden_" + name + ".json"));
            if (sheet == null || sheet.name != "MireWarden_" + name || sheet.ppu != 32 || sheet.frameCount < 1 || sheet.fps < 1 ||
                sheet.pivot == null || sheet.frameSize == null || sheet.sheet == null || sheet.directions == null)
                throw new InvalidDataException("Invalid boss metadata: " + name);
            var core = Slice(sheet.image, sheet);
            var overlay = !string.IsNullOrEmpty(sheet.enragedOverlayImage) ? Slice(sheet.enragedOverlayImage, sheet) : null;
            clips.Add(new BossAnimationLibrary.Clip {
                name = name, fps = sheet.fps, frameCount = sheet.frameCount, impactFrame = sheet.impactFrame, loop = sheet.loop,
                directions = Enumerable.Range(0, 4).Select(d => new BossAnimationLibrary.Facing {
                    core = core[d], enraged = overlay != null ? overlay[d] : Array.Empty<Sprite>()
                }).ToArray()
            });
        }
        library.clips = clips.ToArray(); EditorUtility.SetDirty(library);
        string path = AssetDatabase.GetAssetPath(pool.pools.Single(p => p.tag == "Boss_MireWarden").prefab);
        var root = PrefabUtility.LoadPrefabContents(path);
        try
        {
            var old = root.GetComponentInChildren<SpriteRenderer>();
            int layer = old != null ? old.sortingLayerID : SortingLayer.NameToID("Enemy");
            foreach (var renderer in root.GetComponentsInChildren<SpriteRenderer>(true)) if (renderer.gameObject != root) renderer.enabled = false;
            var core = root.GetComponent<SpriteRenderer>();
            if (core == null) core = root.AddComponent<SpriteRenderer>();
            core.enabled = true; core.sprite = library.Get("Idle").directions[0].core[0]; core.color = Color.white;
            core.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Pixel + "/ElementalSkills/ElementalCore.mat");
            core.sortingLayerID = layer; core.sortingOrder = 0;
            var driver = root.GetComponent<BossVisualDriver>();
            if (driver == null) driver = root.AddComponent<BossVisualDriver>();
            driver.library = library; driver.core = core;
            driver.enraged = Renderer(root.transform, "Mire Warden Enraged", layer, 1, true);
            driver.slam = Renderer(root.transform, "Mire Warden Slam", SortingLayer.NameToID("Default"), 20, false);
            driver.enraged.enabled = driver.slam.enabled = false;
            root.transform.localScale = Vector3.one;
            var collider = root.GetComponent<CircleCollider2D>();
            if (collider == null) throw new InvalidDataException("Expected boss CircleCollider2D.");
            collider.radius = 0.8f; collider.offset = new Vector2(0f, 0.85f);
            PrefabUtility.SaveAsPrefabAsset(root, path);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
        Debug.Log("MIRE_WARDEN_ART_OK body=8_clips slamVFX=1 directions=4 nativePPU=32 slamImpact=" + library.Get("SlamImpact").ImpactTime + " death=" + library.Get("Death").Duration);
    }
    private static SpriteRenderer Renderer(Transform root, string name, int layer, int order, bool glow)
    {
        var child = root.Find(name);
        if (child == null) { var obj = new GameObject(name, typeof(SpriteRenderer)); obj.transform.SetParent(root, false); child = obj.transform; }
        var renderer = child.GetComponent<SpriteRenderer>();
        renderer.sortingLayerID = layer; renderer.sortingOrder = order;
        renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(Pixel + "/ElementalSkills/Elemental" + (glow ? "Glow" : "Core") + ".mat");
        renderer.color = new Color(1, 1, 1, glow ? 0.8f : 1f); return renderer;
    }
    private static Sprite[][] Slice(string image, Sheet data)
    {
        string path = BossArt + "/" + image;
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) throw new InvalidDataException("Missing boss image " + image);
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        if (width != data.sheet.w || height != data.sheet.h) throw new InvalidDataException("Boss image size mismatch " + image);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = data.ppu; importer.maxTextureSize = Mathf.NextPowerOfTwo(Mathf.Max(width, height));
        importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.npotScale = TextureImporterNPOTScale.None; importer.wrapMode = TextureWrapMode.Clamp;
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings); settings.spriteMeshType = SpriteMeshType.FullRect; importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        var factories = new SpriteDataProviderFactories(); factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
        var old = provider.GetSpriteRects().ToDictionary(r => r.name);
        var rects = new List<SpriteRect>(); var keys = new List<string[]>();
        for (int direction = 0; direction < 4; direction++)
        {
            var frames = data.directions.Get(direction)?.frames;
            if (frames == null || frames.Length != data.frameCount) throw new InvalidDataException("Missing direction frames: " + image);
            var frameNames = new string[frames.Length];
            for (int i = 0; i < frames.Length; i++)
            {
                var box = frames[i].rect;
                if (box == null || box.w != data.frameSize.w || box.h != data.frameSize.h || box.x < 0 || box.y < 0 || box.x + box.w > width || box.y + box.h > height)
                    throw new InvalidDataException("Invalid boss frame " + image);
                string name = Path.GetFileNameWithoutExtension(image) + "_" + Directions[direction] + "_" + i.ToString("D2"); frameNames[i] = name;
                rects.Add(new SpriteRect { name = name, spriteID = old.TryGetValue(name, out var previous) ? previous.spriteID : GUID.Generate(),
                    rect = new Rect(box.x, height - box.y - box.h, box.w, box.h), alignment = SpriteAlignment.Custom,
                    pivot = new Vector2(data.pivot.x / box.w, 1f - data.pivot.y / box.h) });
            }
            keys.Add(frameNames);
        }
        provider.SetSpriteRects(rects.ToArray());
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply(); importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
        return keys.Select(names => names.Select(name => sprites[name]).ToArray()).ToArray();
    }
    public static void BatchConfigure()
    {
        try { EditorSceneManager.OpenScene(VongAmImporter.DemoScene, OpenSceneMode.Single); Configure(); EditorApplication.Exit(0); }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }
}
