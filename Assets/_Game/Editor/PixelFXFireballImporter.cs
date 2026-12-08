using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public static class PixelFXFireballImporter
{
    private const string Art = "Assets/_Game/Art/PixelFX";
    private const string Sheet = Art + "/fireball.png";
    private const string Metadata = Art + "/fireball.json";
    private const string Animation = "Assets/_Game/Animation/Vfx/PixelFX_Fireball";
    private const string Prefab = "Assets/_Game/Prefabs/FireballPrefab.prefab";

    [Serializable] private class Box { public int x, y, w, h; }
    [Serializable] private class Frame { public Box frame; public bool rotated, trimmed; }
    [Serializable] private class Effect { public int fps, frames; public bool loop; public int[] pivot; }
    [Serializable] private class Meta { public Box size; public Effect pixelfx; }
    [Serializable] private class SheetData { public Frame[] frames; public Meta meta; }

    [MenuItem("Tools/PixelFX/Import Player Fireball")]
    public static void Import()
    {
        string source = EditorUtility.OpenFolderPanel("Select PixelFX fireball folder", "", "");
        if (!string.IsNullOrEmpty(source)) ImportFrom(source);
    }

    public static void ImportFrom(string source)
    {
        string png = Path.Combine(source, "fireball.png");
        string json = Path.Combine(source, "fireball.json");
        var data = JsonUtility.FromJson<SheetData>(File.ReadAllText(json));
        var size = data.meta.size;
        var effect = data.meta.pixelfx;
        if (!File.Exists(png) || effect.frames != 36 || data.frames.Length != effect.frames ||
            effect.fps <= 0 || effect.pivot.Length != 2 || data.frames.Any(f =>
                f.rotated || f.trimmed || f.frame.x < 0 || f.frame.y < 0 || f.frame.w <= 0 ||
                f.frame.h <= 0 || f.frame.x + f.frame.w > size.w || f.frame.y + f.frame.h > size.h))
            throw new InvalidDataException("Unsupported PixelFX fireball sheet.");

        Directory.CreateDirectory(Art);
        if (Path.GetFullPath(source) != Path.GetFullPath(Art))
        {
            File.Copy(png, Sheet, true);
            File.Copy(json, Metadata, true);
        }
        AssetDatabase.Refresh();
        var importer = (TextureImporter)AssetImporter.GetAtPath(Sheet);
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        if (width != size.w || height != size.h) throw new InvalidDataException("Sheet dimensions differ from JSON.");
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 64; // Scale the artwork independently of the trigger.
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.mipmapEnabled = false;
        importer.SaveAndReimport();

        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var existing = provider.GetSpriteRects().ToDictionary(s => s.name);
        var rectangles = data.frames.Select((entry, i) =>
        {
            Box f = entry.frame;
            string name = $"fireball_{i:D2}";
            return new SpriteRect {
                name = name, spriteID = existing.TryGetValue(name, out var old) ? old.spriteID : GUID.Generate(),
                rect = new Rect(f.x, height - f.y - f.h, f.w, f.h), alignment = SpriteAlignment.Custom,
                pivot = new Vector2((float)effect.pivot[0] / f.w, 1f - (float)effect.pivot[1] / f.h)
            };
        }).ToArray();
        provider.SetSpriteRects(rectangles);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
            rectangles.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();

        var sprites = AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToDictionary(s => s.name);
        var keys = rectangles.Select((r, i) => new ObjectReferenceKeyframe {
            time = (float)i / effect.fps, value = sprites[r.name]
        }).ToArray();
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(Animation + ".anim");
        if (!clip)
        {
            clip = new AnimationClip();
            AssetDatabase.CreateAsset(clip, Animation + ".anim");
        }
        clip.frameRate = effect.fps;
        var binding = EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite");
        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = effect.loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Animation + ".controller");
        if (!controller)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(Animation + ".controller");
            controller.AddMotion(clip);
        }

        using (var contents = new PrefabUtility.EditPrefabContentsScope(Prefab))
        {
            var root = contents.prefabContentsRoot;
            Transform visual = root.transform.Find("PixelFX Visual");
            if (!visual)
            {
                visual = new GameObject("PixelFX Visual").transform;
                visual.SetParent(root.transform, false);
                var oldRenderer = root.GetComponent<SpriteRenderer>();
                var renderer = visual.gameObject.AddComponent<SpriteRenderer>();
                EditorUtility.CopySerialized(oldRenderer, renderer);
                UnityEngine.Object.DestroyImmediate(oldRenderer);
                UnityEngine.Object.DestroyImmediate(root.GetComponent<Animator>());
                visual.gameObject.AddComponent<Animator>();
                visual.gameObject.AddComponent<FireballVisualFacing>();
            }
            visual.GetComponent<SpriteRenderer>().sprite = sprites[rectangles[0].name];
            visual.GetComponent<Animator>().runtimeAnimatorController = controller;
        }
        AssetDatabase.SaveAssets();
    }
}
