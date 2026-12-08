using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Tilemaps;

public static class SurvivalBiomeImporter
{
    public const string Source = @"C:\Users\Giang\stylized-vfx-lab\public\erevale-biomes-v2";
    public const string ArtPath = "Assets/_Game/Art/SurvivalBiomesV2";
    public const string DataPath = "Assets/_Game/Data/SurvivalBiomes";
    public const string PrefabPath = "Assets/_Game/Prefabs/SurvivalTerrainChunk.prefab";
    private const string RipplePath = "Assets/_Game/Prefabs/SurvivalBiomesV2/OasisWaterRipple.prefab";
    private static readonly string[] Names = { "", "VenomForest", "FrozenBastion", "EclipseRuins", "AshenDesert" };
    public static SurvivalBiome LoadForStage(int index) => index > 0 && index < Names.Length ? AssetDatabase.LoadAssetAtPath<SurvivalBiome>(DataPath + "/" + Names[index] + ".asset") : null;
#pragma warning disable 0649
    [Serializable] private class Manifest { public int version, tilePixels, pixelsPerUnit, tilesPerChunkSide, canonicalColumns; public int[] maskLut; public Metadata[] biomes; }
    [Serializable] private class Metadata
    {
        public string biomeId, folder, weather; public int stageIndex, seed, macroCellTiles, stampChancePercent, microModulus;
        public float[] groundTint, propTint; public SurvivalBiome.NoiseSettings noise; public Sheets tilesets;
        public Prop[] props; public Item[] spawnProps; public string[] microProps; public Stamp[] stamps;
    }
    [Serializable] private class Sheets { public string sheetA, sheetB; public string[] sheetBAnimFrames; public float sheetBAnimFps; public Water waterFx; }
    [Serializable] private class Water { public Ripple ripple; }
    [Serializable] private class Ripple { public string file; public int frameWidth, frameHeight, frameCount, fps, ppu; public float[] pivot; }
    [Serializable] private class Prop { public string id, file; public int w, h; public float[] pivot, shadow; public float colliderRadiusPx; public Light light; }
    [Serializable] private class Light { public float offsetX, offsetY, radiusPx, alpha; public float[] color; }
    [Serializable] private class Item { public string prop; public float wx, wy, dx, dy; }
    [Serializable] private class Stamp { public string name, terrain; public Item[] items; }
#pragma warning restore 0649
    [MenuItem("Tools/Erevale/Import Survival Biomes")]
    public static void Configure() => ImportFrom(Source);
    public static void BatchImport()
    {
        try { Configure(); if (Application.isBatchMode) EditorApplication.Exit(0); }
        catch (Exception ex) { Debug.LogException(ex); if (Application.isBatchMode) EditorApplication.Exit(1); else throw; }
    }
    public static void ImportFrom(string source)
    {
        string raw = File.ReadAllText(Path.Combine(source, "biomes_manifest.json"));
        var manifest = JsonUtility.FromJson<Manifest>(NormalizeProps(raw));
        if (manifest.version != 2 || manifest.maskLut.Length != 256 || manifest.biomes.Length != 4 || manifest.canonicalColumns != 8 || manifest.pixelsPerUnit != 32 || manifest.tilePixels != 16)
            throw new InvalidDataException("Unsupported unified biome manifest.");
        foreach (string folder in new[] { "venom_forest", "frozen_bastion", "eclipse_ruins", "ashen_desert", "shared" })
        {
            string from = Path.Combine(source, folder);
            foreach (string file in Directory.GetFiles(from, "*", SearchOption.AllDirectories).Where(p => !p.Replace('\\', '/').Contains("/_raw/") && !p.EndsWith(".meta")))
            {
                string destination = ArtPath + "/" + folder + "/" + Path.GetRelativePath(from, file).Replace('\\', '/');
                Directory.CreateDirectory(Path.GetDirectoryName(destination)); File.Copy(file, destination, true);
            }
        }
        File.WriteAllText(ArtPath + "/biomes_manifest.json", raw);
        File.WriteAllText(ArtPath + "/biomes_unity.json", NormalizeProps(raw));
        AssetDatabase.Refresh(); Folder(DataPath + "/V2Tiles"); Folder("Assets/_Game/Prefabs/SurvivalBiomesV2");
        Folder("Assets/_Game/Animations/SurvivalBiomesV2");
        var shadow = ImportSingle(ArtPath + "/shared/contact_shadow.png", "ContactShadow", 64, 32, new[] { 32f, 16f });
        var glow = ImportSingle(ArtPath + "/shared/glow_halo.png", "GlowHalo", 128, 128, new[] { 64f, 64f });
        var core = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/PixelFX/ElementalSkills/ElementalCore.mat");
        var additive = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/PixelFX/ElementalSkills/ElementalGlow.mat");
        if (core == null || additive == null) throw new InvalidDataException("Existing elemental materials are required.");
        var weather = WeatherMaterial(glow.texture); var chunk = CreateChunk(core);
        foreach (var meta in manifest.biomes)
        {
            if (meta.stageIndex < 1 || meta.stageIndex > 4 || Names[meta.stageIndex] != meta.biomeId) throw new InvalidDataException("Unexpected biome stage.");
            string folder = ArtPath + "/" + meta.folder, tiles = DataPath + "/V2Tiles/" + meta.biomeId; Folder(tiles);
            var a = ImportGrid(ArtPath + "/" + meta.tilesets.sheetA);
            var b = ImportGrid(ArtPath + "/" + meta.tilesets.sheetB);
            Sprite[][] animated = meta.tilesets.sheetBAnimFrames == null ? null : meta.tilesets.sheetBAnimFrames.Select(f => ImportGrid(ArtPath + "/" + f)).ToArray();
            var biome = LoadForStage(meta.stageIndex);
            if (biome == null) { biome = ScriptableObject.CreateInstance<SurvivalBiome>(); AssetDatabase.CreateAsset(biome, DataPath + "/" + meta.biomeId + ".asset"); }
            biome.biomeId = meta.biomeId; biome.style = (SurvivalBiome.Style)(meta.stageIndex - 1); biome.seed = meta.seed;
            biome.tilesPerSide = manifest.tilesPerChunkSide; biome.tilePixels = manifest.tilePixels; biome.pixelsPerUnit = manifest.pixelsPerUnit;
            biome.unifiedTerrain = true; biome.enablePropColliders = false; biome.noise = meta.noise; biome.maskLut = manifest.maskLut.ToArray();
            biome.chunkPrefab = chunk; biome.groundColor = ColorOf(meta.groundTint); biome.propTint = ColorOf(meta.propTint); biome.detailColor = biome.groundColor;
            biome.macroCellTiles = meta.macroCellTiles; biome.stampChancePercent = meta.stampChancePercent; biome.microModulus = meta.microModulus; biome.weather = meta.weather;
            biome.contactShadow = shadow; biome.glowHalo = glow; biome.propMaterial = core; biome.glowMaterial = additive; biome.weatherMaterial = weather;
            biome.tier1Tiles = Enumerable.Range(0, 54).Select(i => MakeTile(tiles + "/A_" + i.ToString("00") + ".asset", a[i], null, 0)).ToArray();
            biome.tier2Tiles = Enumerable.Range(0, 54).Select(i => MakeTile(tiles + "/B_" + i.ToString("00") + ".asset", b[i], animated?.Select(f => f[i]).ToArray(), meta.tilesets.sheetBAnimFps)).ToArray();
            biome.groundTiles = biome.tier1Tiles; biome.detailTiles = Array.Empty<TileBase>(); biome.patchByMask = Array.Empty<TileBase>(); biome.patchFill = Array.Empty<TileBase>();
            var indices = meta.props.Select((p, i) => new { p.id, i }).ToDictionary(p => p.id, p => p.i);
            biome.props = meta.props.Select(p => new SurvivalBiome.Prop
            {
                id = p.id, sprite = ImportSingle(ArtPath + "/" + p.file, p.id, p.w, p.h, p.pivot), width = p.w, height = p.h,
                colliderRadiusPx = p.colliderRadiusPx, shadowSize = new Vector2(p.shadow[0], p.shadow[1]),
                light = p.light == null || p.light.color == null ? null : new SurvivalBiome.Light { offsetX = p.light.offsetX, offsetY = p.light.offsetY, radiusPx = p.light.radiusPx, alpha = p.light.alpha, color = ColorOf(p.light.color, 255) }
            }).ToArray();
            biome.spawnProps = meta.spawnProps.Select(p => new SurvivalBiome.Placement { propIndex = indices[p.prop], x = p.wx, y = p.wy }).ToArray();
            biome.stamps = meta.stamps.Select(s => new SurvivalBiome.Stamp { name = s.name, terrain = s.terrain, items = s.items.Select(p => new SurvivalBiome.Placement { propIndex = indices[p.prop], x = p.dx, y = p.dy }).ToArray() }).ToArray();
            biome.microProps = meta.microProps.Select(p => indices[p]).ToArray();
            if (meta.biomeId == "AshenDesert") BuildRipple(ArtPath, meta.tilesets.waterFx.ripple, core);
            EditorUtility.SetDirty(biome);
        }
        var campaign = AssetDatabase.LoadAssetAtPath<CampaignCatalog>("Assets/_Game/Data/Encounter/Campaign.asset");
        if (campaign == null || campaign.stages.Length != 4) throw new InvalidDataException("Four-stage campaign required; desert remains a bonus asset.");
        for (int i = 1; i <= 3; i++) campaign.stages[i].biome = LoadForStage(i);
        EditorUtility.SetDirty(campaign); AssetDatabase.SaveAssets();
        BiomeTerrainAtlas.Configure(); RegisterRipple(); AssetDatabase.SaveAssets();
        Debug.Log("SURVIVAL_BIOMES_V2_IMPORTED biomes=4 stages=3 bonus=AshenDesert tiles=432 ppu=32");
    }
    private static Color ColorOf(float[] values, float divisor = 1) => new Color(values[0] / divisor, values[1] / divisor, values[2] / divisor, 1);
    // JsonUtility cannot read dictionaries. Convert only each manifest props object,
    // retaining the source manifest verbatim alongside the derived import data.
    private static string NormalizeProps(string json)
    {
        var matches = Regex.Matches(json, "\\\"props\\\"\\s*:\\s*\\{").Cast<Match>().Reverse();
        foreach (var match in matches)
        {
            int start = json.IndexOf('{', match.Index), end = ObjectEnd(json, start), cursor = start + 1;
            var items = new List<string>();
            while (cursor < end)
            {
                while (cursor < end && (char.IsWhiteSpace(json[cursor]) || json[cursor] == ',')) cursor++;
                if (cursor >= end) break;
                int keyStart = cursor++, keyEnd = json.IndexOf('"', cursor); string key = json.Substring(keyStart, keyEnd - keyStart + 1);
                int valueStart = json.IndexOf('{', keyEnd), valueEnd = ObjectEnd(json, valueStart);
                items.Add("{\"id\":" + key + "," + json.Substring(valueStart + 1, valueEnd - valueStart - 1) + "}"); cursor = valueEnd + 1;
            }
            json = json.Substring(0, start) + "[" + string.Join(",", items) + "]" + json.Substring(end + 1);
        }
        return json;
    }
    private static int ObjectEnd(string json, int start)
    {
        int depth = 0; bool quoted = false, escaped = false;
        for (int i = start; i < json.Length; i++)
        {
            char c = json[i]; if (quoted) { if (escaped) escaped = false; else if (c == '\\') escaped = true; else if (c == '"') quoted = false; continue; }
            if (c == '"') quoted = true; else if (c == '{') depth++; else if (c == '}' && --depth == 0) return i;
        }
        throw new InvalidDataException("Unbalanced manifest object.");
    }
    private static Sprite ImportSingle(string path, string name, int width, int height, float[] pivot) =>
        CampArtistImporter.ImportMultiple(path, new[] { new SpriteRect { name = name, rect = new Rect(0, 0, width, height), alignment = SpriteAlignment.Custom, pivot = new Vector2(pivot[0] / width, 1 - pivot[1] / height) } })[name];
    private static Sprite[] ImportGrid(string path)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path); importer.GetSourceTextureWidthAndHeight(out int w, out int h);
        if (w != 128 || h != 112) throw new InvalidDataException("Expected canonical 8x7 tile sheet: " + path);
        var rects = Enumerable.Range(0, 54).Select(i => new SpriteRect { name = "tile_" + i.ToString("00"), rect = new Rect(i % 8 * 16, h - (i / 8 + 1) * 16, 16, 16), alignment = SpriteAlignment.Custom, pivot = Vector2.one * 0.5f }).ToArray();
        var sprites = CampArtistImporter.ImportMultiple(path, rects); return rects.Select(r => sprites[r.name]).ToArray();
    }
    private static TileBase MakeTile(string path, Sprite sprite, Sprite[] frames, float fps)
    {
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
        if (tile == null) { tile = frames == null ? ScriptableObject.CreateInstance<Tile>() : ScriptableObject.CreateInstance<BiomeAnimatedWaterTile>(); AssetDatabase.CreateAsset(tile, path); }
        tile.sprite = sprite; tile.colliderType = Tile.ColliderType.None; tile.color = Color.white;
        if (tile is BiomeAnimatedWaterTile water) { water.frames = frames; water.fps = fps; }
        EditorUtility.SetDirty(tile); return tile;
    }
    private static Material WeatherMaterial(Texture texture)
    {
        string path = DataPath + "/BiomeWeather.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null) { mat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit")); AssetDatabase.CreateAsset(mat, path); }
        mat.SetTexture("_BaseMap", texture); mat.SetFloat("_Surface", 1); mat.SetFloat("_Blend", 0); mat.SetFloat("_SrcBlend", 5); mat.SetFloat("_DstBlend", 10); mat.SetFloat("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); mat.renderQueue = 3000; EditorUtility.SetDirty(mat); return mat;
    }
    private static GameObject CreateChunk(Material material)
    {
        var root = new GameObject("Survival Terrain Chunk");
        try
        {
            var chunk = root.AddComponent<SurvivalTerrainChunk>(); var grid = new GameObject("Terrain Grid", typeof(Grid)); grid.transform.SetParent(root.transform, false);
            chunk.grid = grid.GetComponent<Grid>(); chunk.grid.cellSize = new Vector3(0.5f, 0.5f, 1); grid.transform.localPosition = new Vector3(-16, -16, 0);
            chunk.ground = Layer("Ground", grid.transform, -120, material); chunk.details = Layer("Low details", grid.transform, -110, material);
            return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
    private static Tilemap Layer(string name, Transform parent, int order, Material material)
    {
        var obj = new GameObject(name, typeof(Tilemap), typeof(TilemapRenderer)); obj.transform.SetParent(parent, false);
        var renderer = obj.GetComponent<TilemapRenderer>(); renderer.mode = TilemapRenderer.Mode.Chunk; renderer.sortingLayerName = "Default"; renderer.sortingOrder = order; renderer.sharedMaterial = material; return obj.GetComponent<Tilemap>();
    }
    private static void BuildRipple(string folder, Ripple meta, Material material)
    {
        string path = folder + "/" + meta.file;
        var rects = Enumerable.Range(0, meta.frameCount).Select(i => new SpriteRect { name = "OasisWaterRipple_" + i, rect = new Rect(i * meta.frameWidth, 0, meta.frameWidth, meta.frameHeight), alignment = SpriteAlignment.Custom, pivot = new Vector2(meta.pivot[0] / meta.frameWidth, 1 - meta.pivot[1] / meta.frameHeight) }).ToArray();
        var sprites = CampArtistImporter.ImportMultiple(path, rects); float duration = (float)meta.frameCount / meta.fps;
        string animPath = "Assets/_Game/Animations/SurvivalBiomesV2/OasisWaterRipple";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(animPath + ".anim"); if (clip == null) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, animPath + ".anim"); }
        clip.frameRate = meta.fps;
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), rects.Select((r, i) => new ObjectReferenceKeyframe { time = (float)i / meta.fps, value = sprites[r.name] }).ToArray());
        var settings = AnimationUtility.GetAnimationClipSettings(clip); settings.startTime = 0; settings.stopTime = duration; settings.loopTime = false; AnimationUtility.SetAnimationClipSettings(clip, settings);
        AnimationUtility.SetAnimationEvents(clip, new[] { new AnimationEvent { functionName = nameof(VongAmEffect.Complete), time = duration - 0.0001f } }); EditorUtility.SetDirty(clip);
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(animPath + ".controller") ?? AnimatorController.CreateAnimatorControllerAtPath(animPath + ".controller");
        var machine = controller.layers[0].stateMachine; var state = machine.states.FirstOrDefault(s => s.state.name == "Play").state ?? machine.AddState("Play"); state.motion = clip; machine.defaultState = state; EditorUtility.SetDirty(controller);
        var root = new GameObject("OasisWaterRipple");
        try
        {
            var renderer = root.AddComponent<SpriteRenderer>(); renderer.sprite = sprites[rects[0].name]; renderer.sharedMaterial = material; renderer.sortingLayerName = "Default"; renderer.sortingOrder = -105;
            var animator = root.AddComponent<Animator>(); animator.runtimeAnimatorController = controller; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            root.AddComponent<VongAmEffect>().Configure(duration, meta.fps, false); PrefabUtility.SaveAsPrefabAsset(root, RipplePath);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
    private static void RegisterRipple()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RipplePath); var library = AssetDatabase.LoadAssetAtPath<SkillVfxLibrary>("Assets/_Game/Data/Demo/ElementalVfx.asset");
        var entries = library.entries.ToList(); var entry = entries.FirstOrDefault(e => e.name == "OasisWaterRipple");
        if (entry == null) { entry = new SkillVfxLibrary.Entry { name = "OasisWaterRipple" }; entries.Add(entry); }
        entry.poolTag = "Biome_OasisRipple"; entry.prefab = prefab; entry.duration = 0.8f; entry.visualOnly = true; library.entries = entries.ToArray(); EditorUtility.SetDirty(library);
        var setup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (string path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/_Game/Scenes" }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single); var pools = UnityEngine.Object.FindObjectsByType<ObjectPooler>(FindObjectsInactive.Include, FindObjectsSortMode.None);
                if (pools.Length == 0) continue;
                foreach (var pool in pools)
                {
                    var item = pool.pools.FirstOrDefault(p => p.tag == entry.poolTag); if (item == null) { item = new ObjectPooler.Pool { tag = entry.poolTag }; pool.pools.Add(item); }
                    item.prefab = prefab; item.size = 4; item.maxSize = 16; EditorUtility.SetDirty(pool);
                }
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
        }
        finally
        {
            if (setup.Length > 0 && setup.All(s => !string.IsNullOrEmpty(s.path))) EditorSceneManager.RestoreSceneManagerSetup(setup);
            else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }
    }
    private static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return; string parent = Path.GetDirectoryName(path).Replace('\\', '/'); Folder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
    }
}
