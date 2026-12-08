using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class VongAmImporter
{
    public const string DemoScene = "Assets/_Game/Scenes/SampleScene_GroundCleanA.unity";
    private const string Art = "Assets/_Game/Art/PixelFX/VongAm";
    private const string Animation = "Assets/_Game/Animation/Vfx/VongAm";
    private const string Prefabs = "Assets/_Game/Prefabs/VongAm";
    private static readonly string[] Names = { "Mark", "ResonanceBurst", "GuardLoop", "GuardBreak" };

    [Serializable] private class Box { public int x, y, w, h; }
    [Serializable] private class Pivot { public int x, y; }
    [Serializable] private class Frame { public Box frame; public bool rotated, trimmed; }
    [Serializable] private class Sheet
    {
        public string name;
        public Box frameSize, sheetSize;
        public int fps, frameCount, ppu, impactFrame;
        public bool loop;
        public Pivot pivot;
        public Frame[] frames;
    }

    [MenuItem("Tools/PixelFX/Import Vong Am Assets")]
    public static void ImportAssets()
    {
        EnsureFolder(Animation);
        EnsureFolder(Prefabs);
        Material material = GetMaterial();
        foreach (string name in Names) ImportEffect(name, material);
        AssetDatabase.SaveAssets();
        Debug.Log("VONGAM_IMPORT_OK effects=4");
    }

    [MenuItem("Tools/PixelFX/Configure Open GroundCleanA for Vong Am")]
    public static void ConfigureOpenScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != DemoScene)
            throw new InvalidOperationException("Open SampleScene_GroundCleanA before configuring the combo.");
        var player = UnityEngine.Object.FindFirstObjectByType<PlayerManager>();
        var pool = UnityEngine.Object.FindFirstObjectByType<ObjectPooler>();
        if (player == null || pool == null) throw new InvalidDataException("The demo needs a player and ObjectPooler.");

        VongAmCombat combat = player.GetComponent<VongAmCombat>();
        if (combat == null) combat = player.gameObject.AddComponent<VongAmCombat>();
        var config = new SerializedObject(combat);
        config.FindProperty("enemyLayer").intValue = LayerMask.GetMask("TargetSpear");
        Sheet burst = LoadSheet("ResonanceBurst");
        config.FindProperty("impactDelay").floatValue = (float)burst.impactFrame / burst.fps;
        config.ApplyModifiedPropertiesWithoutUndo();

        SetPool(pool, "VongAmMark", "Mark", 32, 128);
        SetPool(pool, "VongAmBurst", "ResonanceBurst", 12, 64);
        SetPool(pool, "VongAmGuard", "GuardLoop", 1, 1);
        SetPool(pool, "VongAmGuardBreak", "GuardBreak", 2, 8);

        var spear = new SerializedObject(player.GetComponent<SpearWeapon>());
        if (!spear.FindProperty("useArcaneLance").boolValue)
        {
            spear.FindProperty("sizeSpearHitbox").vector2Value = new Vector2(1.3f, 0.65f);
            spear.FindProperty("attackOffset").floatValue = 0.85f;
            spear.FindProperty("debugHitbox").vector2Value = Vector2.zero;
            spear.FindProperty("showReachCue").boolValue = true;
        }
        spear.FindProperty("pushbackDistance").floatValue = 0.45f;
        spear.FindProperty("pushbackDuration").floatValue = 0.18f;
        spear.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(pool);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("VONGAM_SCENE_OK " + scene.path);
    }

    // Command-line entry point is run only on the isolated test copy.
    public static void BatchImport()
    {
        try
        {
            ImportAssets();
            EditorSceneManager.OpenScene(DemoScene, OpenSceneMode.Single);
            ConfigureOpenScene();
            EditorApplication.Exit(0);
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            EditorApplication.Exit(1);
        }
    }

    private static Sheet LoadSheet(string name)
    {
        var data = JsonUtility.FromJson<Sheet>(File.ReadAllText(Art + "/" + name + ".json"));
        if (data == null || data.name != name || data.fps <= 0 || data.ppu != 32 || data.frameCount <= 0 ||
            data.frames == null || data.frameCount != data.frames.Length || data.frameSize == null ||
            data.sheetSize == null || data.pivot == null || data.frames.Any(f => f == null || f.frame == null ||
                f.rotated || f.trimmed || f.frame.w != data.frameSize.w || f.frame.h != data.frameSize.h ||
                f.frame.x < 0 || f.frame.y < 0 || f.frame.x + f.frame.w > data.sheetSize.w ||
                f.frame.y + f.frame.h > data.sheetSize.h))
            throw new InvalidDataException("Invalid Vong Am metadata: " + name);
        if (name == "ResonanceBurst" && (data.impactFrame < 0 || data.impactFrame >= data.frameCount))
            throw new InvalidDataException("Burst impactFrame is outside the clip.");
        return data;
    }

    private static void ImportEffect(string name, Material material)
    {
        Sheet data = LoadSheet(name);
        string texturePath = Art + "/" + name + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(texturePath);
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        if (width != data.sheetSize.w || height != data.sheetSize.h)
            throw new InvalidDataException("PNG dimensions differ from JSON: " + name);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = data.ppu;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        var textureSettings = new TextureImporterSettings();
        importer.ReadTextureSettings(textureSettings);
        textureSettings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(textureSettings);
        importer.SaveAndReimport();

        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var previous = provider.GetSpriteRects().ToDictionary(r => r.name);
        SpriteRect[] rects = data.frames.Select((entry, i) =>
        {
            string frameName = name + "_" + i.ToString("D2");
            Box frame = entry.frame;
            return new SpriteRect
            {
                name = frameName,
                spriteID = previous.TryGetValue(frameName, out var old) ? old.spriteID : GUID.Generate(),
                rect = new Rect(frame.x, height - frame.y - frame.h, frame.w, frame.h),
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2((float)data.pivot.x / frame.w, 1f - (float)data.pivot.y / frame.h)
            };
        }).ToArray();
        provider.SetSpriteRects(rects); // Explicit rects retain the fully transparent last frame.
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
            rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();

        var sprites = AssetDatabase.LoadAllAssetsAtPath(texturePath).OfType<Sprite>().ToDictionary(s => s.name);
        string clipPath = Animation + "/" + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, clipPath); }
        clip.name = name;
        clip.frameRate = data.fps;
        float duration = (float)data.frameCount / data.fps;
        var keys = rects.Select((r, i) => new ObjectReferenceKeyframe { time = (float)i / data.fps, value = sprites[r.name] }).ToList();
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys.ToArray());
        var clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
        clipSettings.loopTime = data.loop;
        clipSettings.startTime = 0f;
        clipSettings.stopTime = duration;
        AnimationUtility.SetAnimationClipSettings(clip, clipSettings);
        var events = new System.Collections.Generic.List<AnimationEvent>();
        if (name == "ResonanceBurst") events.Add(new AnimationEvent { time = (float)data.impactFrame / data.fps, functionName = nameof(VongAmEffect.Impact) });
        if (!data.loop) events.Add(new AnimationEvent { time = duration - 0.0001f, functionName = nameof(VongAmEffect.Complete) });
        AnimationUtility.SetAnimationEvents(clip, events.ToArray());
        EditorUtility.SetDirty(clip);

        string controllerPath = Animation + "/" + name + ".controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null) { controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath); controller.AddMotion(clip); }
        var machine = controller.layers[0].stateMachine;
        machine.states[0].state.motion = clip;
        machine.defaultState = machine.states[0].state;
        EditorUtility.SetDirty(controller);

        var root = new GameObject(name);
        try
        {
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = sprites[rects[0].name];
            renderer.sharedMaterial = material;
            renderer.sortingLayerName = name == "ResonanceBurst" ? "Default" : "Gun";
            renderer.sortingOrder = name == "ResonanceBurst" ? 10 : 100;
            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.updateMode = AnimatorUpdateMode.Normal;
            root.AddComponent<VongAmEffect>().Configure(duration, data.fps, data.loop);
            PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "/" + name + ".prefab");
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
        Debug.Log($"VONGAM_CLIP {name} sprites={sprites.Count} fps={data.fps} duration={clip.length} loop={data.loop}");
    }

    private static Material GetMaterial()
    {
        string path = Art + "/VongAm_Unlit.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (shader == null) throw new InvalidDataException("URP 2D unlit sprite shader is missing.");
        material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }
    private static void SetPool(ObjectPooler pool, string tag, string name, int initial, int limit)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + "/" + name + ".prefab");
        if (prefab == null) throw new InvalidDataException("Missing imported prefab " + name);
        var setting = pool.pools.FirstOrDefault(p => p.tag == tag);
        if (setting == null) { setting = new ObjectPooler.Pool { tag = tag }; pool.pools.Add(setting); }
        setting.prefab = prefab;
        setting.size = initial;
        setting.maxSize = limit;
    }
    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = Path.GetDirectoryName(path).Replace('\\', '/');
        EnsureFolder(parent);
        AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
