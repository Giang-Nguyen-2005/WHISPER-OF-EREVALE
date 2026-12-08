using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class ArcaneLanceImporter
{
    private const string Art = "Assets/_Game/Art/PixelFX/ArcaneLance";
    private const string Output = "Assets/_Game/Animation/Vfx/ArcaneLance";
    private const string Prefab = "Assets/_Game/Prefabs/VongAm/ArcaneLance.prefab";
    [Serializable] private class Box { public int x, y, w, h; }
    [Serializable] private class Point { public float x, y; }
    [Serializable] private class Frame { public Box rect; }
    [Serializable] private class Sheet
    {
        public Box frameSize, sheet;
        public Point pivot, impactTip;
        public int frameCount, fps, ppu, impactFrame;
        public bool loop, trimmed, rotated;
        public Frame[] frames;
    }

    [MenuItem("Tools/PixelFX/Import Arcane Lance into GroundCleanA")]
    public static void ImportAndConfigure()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != VongAmImporter.DemoScene)
            throw new InvalidOperationException("Open GroundCleanA before importing Arcane Lance.");
        Sheet data = JsonUtility.FromJson<Sheet>(File.ReadAllText(Art + "/SpearThrust.json"));
        if (data == null || data.frameSize == null || data.sheet == null || data.pivot == null || data.impactTip == null ||
            data.frameCount != 12 || data.fps != 30 || data.ppu != 32 || data.impactFrame != 4 ||
            data.frameSize.w != 160 || data.frameSize.h != 96 || data.sheet.w != 1920 || data.sheet.h != 96 ||
            data.loop || data.trimmed || data.rotated || data.frames == null || data.frames.Length != data.frameCount ||
            data.pivot.x != 48 || data.pivot.y != 48 || data.impactTip.x != 112 || data.impactTip.y != 48 ||
            data.frames.Where((f, i) => f == null || f.rect == null || f.rect.x != i * 160 || f.rect.y != 0 ||
                f.rect.w != 160 || f.rect.h != 96).Any())
            throw new InvalidDataException("Arcane Lance metadata differs from the reviewed v1 contract.");
        EnsureFolder(Output);
        var core = Slice("Core", data, FilterMode.Point);
        var glow = Slice("Glow", data, FilterMode.Bilinear);
        float duration = (float)data.frameCount / data.fps;
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Output + "/ArcaneLance.anim");
        if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, Output + "/ArcaneLance.anim"); }
        clip.name = "ArcaneLance";
        clip.frameRate = data.fps;
        SetSprites(clip, "", core, data.fps);
        SetSprites(clip, "Glow", glow, data.fps);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.startTime = 0f;
        settings.stopTime = duration;
        settings.loopTime = false;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        AnimationUtility.SetAnimationEvents(clip, new[] {
            new AnimationEvent { time = (float)data.impactFrame / data.fps, functionName = nameof(VongAmEffect.Impact) },
            new AnimationEvent { time = duration - 0.0001f, functionName = nameof(VongAmEffect.Complete) }
        });
        EditorUtility.SetDirty(clip);
        string controllerPath = Output + "/ArcaneLance.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (controller == null) { controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath); controller.AddMotion(clip); }
        controller.layers[0].stateMachine.states[0].state.motion = clip;
        EditorUtility.SetDirty(controller);
        var root = new GameObject("ArcaneLance");
        try
        {
            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sprite = core[0];
            renderer.sharedMaterial = Material("Core", "Universal Render Pipeline/2D/Sprite-Unlit-Default");
            renderer.sortingLayerName = "Gun";
            renderer.sortingOrder = 80;
            var child = new GameObject("Glow", typeof(SpriteRenderer));
            child.transform.SetParent(root.transform, false);
            var halo = child.GetComponent<SpriteRenderer>();
            halo.sprite = glow[0];
            halo.sharedMaterial = Material("Glow", "Erevale/ArcaneLanceGlow");
            halo.color = new Color(1f, 1f, 1f, 0.7f);
            halo.sortingLayerID = renderer.sortingLayerID;
            halo.sortingOrder = 81;
            var animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            root.AddComponent<VongAmEffect>().Configure(duration, data.fps, false);
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }

        var player = UnityEngine.Object.FindFirstObjectByType<PlayerManager>();
        var pool = UnityEngine.Object.FindFirstObjectByType<ObjectPooler>();
        if (player == null || pool == null) throw new InvalidDataException("Missing demo player or pool.");
        var setting = pool.pools.FirstOrDefault(p => p.tag == "VongAmLance");
        if (setting == null) { setting = new ObjectPooler.Pool { tag = "VongAmLance" }; pool.pools.Add(setting); }
        setting.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        setting.size = 2;
        setting.maxSize = 4;
        var spear = new SerializedObject(player.GetComponent<SpearWeapon>());
        // The front edge coincides with the art tip: 1.1 + 1.8/2 = 2 world units.
        spear.FindProperty("sizeSpearHitbox").vector2Value = new Vector2(1.8f, 0.65f);
        spear.FindProperty("attackOffset").floatValue = 1.1f;
        spear.FindProperty("debugHitbox").vector2Value = Vector2.zero;
        spear.FindProperty("showReachCue").boolValue = false;
        spear.FindProperty("useArcaneLance").boolValue = true;
        spear.FindProperty("lanceImpactDelay").floatValue = (float)data.impactFrame / data.fps;
        spear.FindProperty("lanceDuration").floatValue = duration;
        spear.FindProperty("attackCooldown").floatValue = 3f;
        spear.ApplyModifiedPropertiesWithoutUndo();
        var controls = new SerializedObject(player.GetComponent<PlayerCombat>());
        controls.FindProperty("mouseCombat").boolValue = true;
        controls.ApplyModifiedPropertiesWithoutUndo();
        RetimePlayer(player, (float)data.impactFrame / data.fps, duration);
        EditorUtility.SetDirty(pool);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"ARCANE_LANCE_IMPORT_OK frames=12 fps=30 duration={clip.length} impact={4f / 30f} reach=2");
    }

    public static void BatchImport()
    {
        try
        {
            EditorSceneManager.OpenScene(VongAmImporter.DemoScene, OpenSceneMode.Single);
            ImportAndConfigure();
            EditorApplication.Exit(0);
        }
        catch (Exception error) { Debug.LogException(error); EditorApplication.Exit(1); }
    }

    private static Sprite[] Slice(string layer, Sheet data, FilterMode filter)
    {
        string path = Art + "/SpearThrust_" + layer + ".png";
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        if (width != data.sheet.w || height != data.sheet.h) throw new InvalidDataException("Invalid " + layer + " PNG size.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = data.ppu;
        importer.filterMode = filter;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 2048;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.SaveAndReimport();
        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var previous = provider.GetSpriteRects().ToDictionary(r => r.name);
        var rects = data.frames.Select((f, i) => {
            string name = "Lance_" + layer + "_" + i.ToString("D2");
            return new SpriteRect { name = name, spriteID = previous.TryGetValue(name, out var old) ? old.spriteID : GUID.Generate(),
                rect = new Rect(f.rect.x, height - f.rect.y - f.rect.h, f.rect.w, f.rect.h), alignment = SpriteAlignment.Custom,
                pivot = new Vector2(data.pivot.x / f.rect.w, 1f - data.pivot.y / f.rect.h) };
        }).ToArray();
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name);
        return rects.Select(r => sprites[r.name]).ToArray();
    }

    private static void SetSprites(AnimationClip clip, string path, Sprite[] sprites, int fps) =>
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve(path, typeof(SpriteRenderer), "m_Sprite"),
            sprites.Select((sprite, i) => new ObjectReferenceKeyframe { time = (float)i / fps, value = sprite }).ToArray());

    private static Material Material(string name, string shaderName)
    {
        string path = Art + "/ArcaneLance_" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader shader = Shader.Find(shaderName);
        if (shader == null) throw new InvalidDataException("Missing shader " + shaderName);
        if (material == null) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
        material.shader = shader;
        EditorUtility.SetDirty(material);
        return material;
    }

    internal static void RetimePlayer(PlayerManager player, float impact, float duration)
    {
        Animator animator = player.transform.Find("Visuals").GetComponent<Animator>();
        RuntimeAnimatorController original = animator.runtimeAnimatorController;
        while (original is AnimatorOverrideController existing) original = existing.runtimeAnimatorController;
        string path = Output + "/ArcaneLance_Player.overrideController";
        var overrides = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
        if (overrides == null) { overrides = new AnimatorOverrideController(original); AssetDatabase.CreateAsset(overrides, path); }
        overrides.runtimeAnimatorController = original;
        var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        overrides.GetOverrides(pairs);
        int count = 0;
        for (int i = 0; i < pairs.Count; i++)
        {
            var source = pairs[i].Key;
            if (!source.name.StartsWith("Attack_Spear_", StringComparison.Ordinal)) continue;
            var contact = source.events.First(e => e.functionName == "AttackAnimationTrigger");
            float oldImpact = contact.time;
            string clipPath = Output + "/Arcane_" + source.name + ".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, clipPath); }
            EditorUtility.CopySerialized(source, clip);
            clip.name = "Arcane_" + source.name;
            clip.frameRate = 30f;
            foreach (var binding in AnimationUtility.GetObjectReferenceCurveBindings(source))
            {
                var keys = AnimationUtility.GetObjectReferenceCurve(source, binding);
                for (int j = 0; j < keys.Length; j++)
                {
                    float time = keys[j].time <= oldImpact ? keys[j].time / oldImpact * impact :
                        impact + (keys[j].time - oldImpact) / (source.length - oldImpact) * (duration - impact);
                    // Unity extends sprite curves by one sample. Keep the last key one frame before the end,
                    // and collapse poses that land on the same native 30 FPS frame.
                    keys[j].time = Mathf.Clamp(Mathf.Round(time * 30f), 0f, Mathf.Max(0f, Mathf.Round(duration * 30f) - 1f)) / 30f;
                }
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keys.GroupBy(k => k.time).Select(g => g.Last()).ToArray());
            }
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.startTime = 0f;
            settings.stopTime = duration;
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            AnimationUtility.SetAnimationEvents(clip, Array.Empty<AnimationEvent>());
            EditorUtility.SetDirty(clip);
            pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(source, clip);
            count++;
        }
        if (count != 8) throw new InvalidDataException("Expected eight spear attack directions, found " + count);
        overrides.ApplyOverrides(pairs);
        EditorUtility.SetDirty(overrides);
        animator.runtimeAnimatorController = overrides;
        EditorUtility.SetDirty(animator);
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
        AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
    }
}
