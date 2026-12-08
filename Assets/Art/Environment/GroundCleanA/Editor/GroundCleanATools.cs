using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

public static class GroundCleanATools
{
    private const string Folder = "Assets/Art/Environment/GroundCleanA";
    private const string AtlasPath = Folder + "/clean-a-atlas.png";
    private const string ScenePath = Folder + "/GroundCleanA_Test.unity";
    private const string TilesFolder = Folder + "/Tiles";
    private const string UnlitMaterialGuid = "9dfc825aed78fcd4ba02077103263b40";
    private const int TileSize = 32;
    private const int Columns = 9;
    private const int Rows = 8;
    private const int Width = 40;
    private const int Height = 30;
    private const float PixelsPerUnit = 32f;
    private static readonly Vector3 CellSize = new Vector3(TileSize / PixelsPerUnit, TileSize / PixelsPerUnit, 0);
    private static readonly Vector3 Anchor = new Vector3(0.5f, 0.5f, 0);
    private static readonly Vector3 CameraPosition = new Vector3(Width / 2f, Height / 2f, -10);

#pragma warning disable 0649 // JsonUtility fills these fields from the source files.
    [Serializable]
    private sealed class Mapping
    {
        public int tileSize;
        public Atlas atlas;
        public Entry[] tiles;
    }

    [Serializable]
    private sealed class Atlas
    {
        public string file;
        public int width, height, columns, rows;
    }

    [Serializable]
    private sealed class Entry
    {
        public string id;
        public Area atlasRect, unityRect;
    }

    [Serializable]
    private sealed class Area
    {
        public int x, y, width, height;
        public Rect Rect => new Rect(x, y, width, height);
    }

    [Serializable]
    private sealed class Sample
    {
        public int width, height, tileSize;
        public string[] tileIds;
    }
#pragma warning restore 0649

    [MenuItem("Tools/Ground Clean A/Rebuild Test Scene")]
    private static void RebuildFromMenu()
    {
        RebuildForBatch();
        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath));
    }

    [MenuItem("Tools/Ground Clean A/Validate Test Scene")]
    public static void ValidateForBatch()
    {
        RequireEditMode();
        var (mapping, sample) = ReadInputs();
        var tiles = ReadTiles(ReadSprites(mapping), repair: false);
        Scene previous = SceneManager.GetActiveScene();
        Scene scene = SceneManager.GetSceneByPath(ScenePath);
        bool opened = !scene.isLoaded;
        if (opened)
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        try
        {
            ValidateScene(scene, sample, tiles);
        }
        finally
        {
            if (opened)
                EditorSceneManager.CloseScene(scene, true);
            RestoreActiveScene(previous);
        }
        Debug.Log("Ground Clean A: 72 sprites and Tile assets, 1,200 cells, render order and collision settings verified.");
    }

    public static void RebuildForBatch()
    {
        RequireEditMode();
        Scene previous = SceneManager.GetActiveScene();
        Scene existing = SceneManager.GetSceneByPath(ScenePath);
        bool wasOpen = existing.isLoaded;
        if (wasOpen && existing.isDirty)
            throw new InvalidOperationException("Save or discard changes to GroundCleanA_Test before rebuilding it.");
        bool startedUntitled = SceneManager.sceneCount == 1 && previous.IsValid() && string.IsNullOrEmpty(previous.path);
        if (startedUntitled && previous.isDirty)
            throw new InvalidOperationException("Save or close the unsaved scene before rebuilding GroundCleanA_Test.");

        var (mapping, sample) = ReadInputs();
        ConfigureAtlas(mapping);
        var tiles = ReadTiles(ReadSprites(mapping), repair: true);
        Material material = LoadUnlitMaterial();
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,
            startedUntitled ? NewSceneMode.Single : NewSceneMode.Additive);
        bool closedExisting = false;
        bool saved = false;
        try
        {
            if (SceneManager.GetActiveScene() != scene && !SceneManager.SetActiveScene(scene))
                throw new InvalidOperationException("Could not activate the Clean A test scene.");
            PopulateScene(sample, tiles, material);
            ValidateScene(scene, sample, tiles);
            if (wasOpen)
            {
                closedExisting = EditorSceneManager.CloseScene(existing, true);
                if (!closedExisting)
                    throw new InvalidOperationException("Could not close the previous Clean A test scene.");
            }
            saved = EditorSceneManager.SaveScene(scene, ScenePath);
            if (!saved)
                throw new IOException($"Could not save {ScenePath}.");
        }
        finally
        {
            if (startedUntitled)
            {
                if (!saved)
                    EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            }
            else if (!saved || !wasOpen)
            {
                RestoreActiveScene(previous);
                EditorSceneManager.CloseScene(scene, true);
                if (closedExisting && File.Exists(ScenePath))
                {
                    Scene restored = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
                    if (previous == existing)
                        SceneManager.SetActiveScene(restored);
                }
            }
            if (previous != existing || !wasOpen)
                RestoreActiveScene(previous);
        }
        Debug.Log($"Ground Clean A: rebuilt {ScenePath} from sample-map.json.");
    }

    private static (Mapping mapping, Sample sample) ReadInputs()
    {
        var mapping = ReadJson<Mapping>("tile-mapping.json");
        if (mapping?.atlas == null || mapping.tileSize != TileSize || mapping.atlas.file != "clean-a-atlas.png" ||
            mapping.atlas.columns != Columns || mapping.atlas.rows != Rows || mapping.atlas.width != Columns * TileSize ||
            mapping.atlas.height != Rows * TileSize || mapping.tiles?.Length != Columns * Rows)
            throw new InvalidDataException("Expected the Clean A mapping for a 288×256 atlas and 72 tiles.");

        var ids = new HashSet<string>(StringComparer.Ordinal);
        var rects = new HashSet<Rect>();
        foreach (Entry entry in mapping.tiles)
        {
            if (entry == null || string.IsNullOrEmpty(entry.id) || !entry.id.All(IsTileIdCharacter) || !ids.Add(entry.id))
                throw new InvalidDataException("The mapping has an invalid or duplicate tile ID.");
            Area area = entry.unityRect;
            if (area == null || area.width != TileSize || area.height != TileSize ||
                area.x < 0 || area.x > mapping.atlas.width - TileSize || area.y < 0 || area.y > mapping.atlas.height - TileSize ||
                area.x % TileSize != 0 || area.y % TileSize != 0 || !rects.Add(area.Rect) ||
                entry.atlasRect?.Rect != new Rect(area.x, mapping.atlas.height - area.y - TileSize, TileSize, TileSize))
                throw new InvalidDataException($"Invalid or duplicate atlas coordinates for {entry.id}.");
        }

        var sample = ReadJson<Sample>("sample-map.json");
        if (sample == null || sample.width != Width || sample.height != Height || sample.tileSize != TileSize ||
            sample.tileIds?.Length != Width * Height)
            throw new InvalidDataException("Expected 1,200 tile IDs in a 40×30 sample map.");
        for (int index = 0; index < sample.tileIds.Length; index++)
        {
            if (!ids.Contains(sample.tileIds[index]))
                throw new InvalidDataException($"Unknown tile ID '{sample.tileIds[index]}' at {CellAt(index)}.");
        }
        return (mapping, sample);
    }

    private static bool IsTileIdCharacter(char c) => c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-';

    private static T ReadJson<T>(string file) where T : class
    {
        var asset = AssetDatabase.LoadAssetAtPath<TextAsset>($"{Folder}/{file}");
        if (asset == null)
            throw new FileNotFoundException($"Missing {file} in {Folder}.");
        return JsonUtility.FromJson<T>(asset.text);
    }

    private static void ConfigureAtlas(Mapping mapping)
    {
        var importer = GetImporter();
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        if (width != mapping.atlas.width || height != mapping.atlas.height)
            throw new InvalidDataException("The atlas PNG dimensions differ from the mapping.");

        if (!HasImportSettings(importer))
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = PixelsPerUnit;
            importer.filterMode = FilterMode.Point;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.sRGBTexture = true;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.alphaIsTransparency = false;
            var settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            var platform = importer.GetDefaultPlatformTextureSettings();
            platform.maxTextureSize = 512;
            platform.format = TextureImporterFormat.Automatic;
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            platform.crunchedCompression = false;
            importer.SetPlatformTextureSettings(platform);
            importer.SaveAndReimport();
        }

        var factories = new SpriteDataProviderFactories();
        factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var existing = provider.GetSpriteRects().ToLookup(sprite => sprite.name, StringComparer.Ordinal);
        var names = provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
        var pairs = names.GetNameFileIdPairs().ToLookup(pair => pair.name, StringComparer.Ordinal);
        var slices = new SpriteRect[mapping.tiles.Length];
        bool unchanged = existing.Sum(group => group.Count()) == slices.Length && pairs.Sum(group => group.Count()) == slices.Length;
        for (int i = 0; i < slices.Length; i++)
        {
            Entry entry = mapping.tiles[i];
            SpriteRect old = existing[entry.id].FirstOrDefault();
            slices[i] = new SpriteRect
            {
                name = entry.id,
                spriteID = old?.spriteID ?? GUID.Generate(),
                rect = entry.unityRect.Rect,
                alignment = SpriteAlignment.Center,
                pivot = new Vector2(0.5f, 0.5f)
            };
            unchanged &= old != null && old.rect == slices[i].rect && old.alignment == SpriteAlignment.Center &&
                old.pivot == slices[i].pivot && pairs[entry.id].Any(pair => pair.GetFileGUID() == old.spriteID);
        }
        if (unchanged)
            return;

        provider.SetSpriteRects(slices);
        names.SetNameFileIdPairs(slices.Select(slice => new SpriteNameFileIdPair(slice.name, slice.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
    }

    private static TextureImporter GetImporter() => AssetImporter.GetAtPath(AtlasPath) as TextureImporter
        ?? throw new FileNotFoundException($"Missing {AtlasPath}.");

    private static bool HasImportSettings(TextureImporter importer)
    {
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        var platform = importer.GetDefaultPlatformTextureSettings();
        return importer.textureType == TextureImporterType.Sprite && importer.spriteImportMode == SpriteImportMode.Multiple &&
            importer.spritePixelsPerUnit == PixelsPerUnit && settings.spriteMeshType == SpriteMeshType.FullRect &&
            importer.filterMode == FilterMode.Point && importer.wrapMode == TextureWrapMode.Clamp &&
            importer.npotScale == TextureImporterNPOTScale.None && !importer.mipmapEnabled && importer.sRGBTexture &&
            importer.alphaSource == TextureImporterAlphaSource.FromInput && !importer.alphaIsTransparency &&
            platform.maxTextureSize >= 512 && platform.format == TextureImporterFormat.Automatic &&
            platform.textureCompression == TextureImporterCompression.Uncompressed && !platform.crunchedCompression;
    }

    private static Dictionary<string, Sprite> ReadSprites(Mapping mapping)
    {
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(AtlasPath);
        if (!HasImportSettings(GetImporter()) || texture == null || texture.width != mapping.atlas.width ||
            texture.height != mapping.atlas.height || texture.mipmapCount != 1 || texture.filterMode != FilterMode.Point ||
            GraphicsFormatUtility.IsCompressedFormat(texture.graphicsFormat))
            throw new InvalidDataException("Unexpected atlas import settings. Check any override for the active platform.");
        var sprites = AssetDatabase.LoadAllAssetRepresentationsAtPath(AtlasPath).OfType<Sprite>()
            .ToDictionary(sprite => sprite.name, StringComparer.Ordinal);
        if (sprites.Count != mapping.tiles.Length)
            throw new InvalidDataException($"Expected {mapping.tiles.Length} atlas sprites, found {sprites.Count}.");
        foreach (Entry entry in mapping.tiles)
        {
            if (!sprites.TryGetValue(entry.id, out Sprite sprite) || sprite.rect != entry.unityRect.Rect ||
                sprite.pixelsPerUnit != PixelsPerUnit || sprite.pivot != new Vector2(TileSize / 2f, TileSize / 2f))
                throw new InvalidDataException($"Atlas sprite '{entry.id}' has a missing or mismatched slice.");
        }
        return sprites;
    }

    private static Dictionary<string, Tile> ReadTiles(Dictionary<string, Sprite> sprites, bool repair)
    {
        if (repair && !AssetDatabase.IsValidFolder(TilesFolder))
            AssetDatabase.CreateFolder(Folder, "Tiles");

        var tiles = new Dictionary<string, Tile>(StringComparer.Ordinal);
        foreach (var (id, sprite) in sprites)
        {
            string path = $"{TilesFolder}/{id}.asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null)
            {
                if (!repair || File.Exists(path))
                    throw new InvalidDataException($"Could not load Tile asset {path}.");
                tile = ScriptableObject.CreateInstance<Tile>();
                tile.name = id;
                tile.sprite = sprite;
                tile.colliderType = Tile.ColliderType.None;
                AssetDatabase.CreateAsset(tile, path);
            }
            if (tile.name != id || tile.sprite != sprite || tile.colliderType != Tile.ColliderType.None ||
                tile.gameObject != null || tile.color != Color.white || tile.transform != Matrix4x4.identity ||
                tile.flags != TileFlags.LockColor)
            {
                if (!repair)
                    throw new InvalidDataException($"Unexpected sprite, collider or render settings on '{id}'.");
                tile.name = id;
                tile.sprite = sprite;
                tile.colliderType = Tile.ColliderType.None;
                tile.gameObject = null;
                tile.color = Color.white;
                tile.transform = Matrix4x4.identity;
                tile.flags = TileFlags.LockColor;
                EditorUtility.SetDirty(tile);
                AssetDatabase.SaveAssetIfDirty(tile);
            }
            tiles.Add(id, tile);
        }
        return tiles;
    }

    private static Material LoadUnlitMaterial() => AssetDatabase.LoadAssetAtPath<Material>(
        AssetDatabase.GUIDToAssetPath(UnlitMaterialGuid)) ?? throw new InvalidOperationException("Missing URP Sprite-Unlit-Default.");

    private static void PopulateScene(Sample sample, Dictionary<string, Tile> tiles, Material material)
    {
        var grid = new GameObject("Grid").AddComponent<Grid>();
        grid.cellSize = CellSize;
        grid.cellGap = Vector3.zero;
        grid.cellLayout = GridLayout.CellLayout.Rectangle;

        var ground = new GameObject("Ground");
        ground.transform.SetParent(grid.transform, false);
        var tilemap = ground.AddComponent<Tilemap>();
        tilemap.tileAnchor = Anchor;
        var renderer = ground.AddComponent<TilemapRenderer>();
        renderer.mode = TilemapRenderer.Mode.Chunk;
        renderer.sortingLayerName = "Default";
        renderer.sortingOrder = -10;
        renderer.sharedMaterial = material;

        var cells = new Vector3Int[sample.tileIds.Length];
        var assignments = new TileBase[cells.Length];
        for (int index = 0; index < cells.Length; index++)
        {
            cells[index] = CellAt(index);
            assignments[index] = tiles[sample.tileIds[index]];
        }
        tilemap.SetTiles(cells, assignments);
        tilemap.CompressBounds();

        var camera = new GameObject("Main Camera").AddComponent<Camera>();
        camera.tag = "MainCamera";
        camera.transform.position = CameraPosition;
        camera.orthographic = true;
        camera.orthographicSize = Height / 2f;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Color.black;
        camera.allowHDR = false;
        camera.allowMSAA = false;
        camera.useOcclusionCulling = false;
    }

    private static void ValidateScene(Scene scene, Sample sample, Dictionary<string, Tile> tiles)
    {
        GameObject[] roots = scene.GetRootGameObjects();
        if (roots.Any(root => root.GetComponentInChildren<Collider2D>(true) != null))
            throw new InvalidDataException("The Clean A test scene contains a 2D collider.");
        var grid = roots.Select(root => root.GetComponent<Grid>()).SingleOrDefault(component => component != null);
        var tilemap = grid != null ? grid.GetComponentInChildren<Tilemap>() : null;
        var renderer = tilemap != null ? tilemap.GetComponent<TilemapRenderer>() : null;
        if (grid == null || tilemap == null || grid.cellLayout != GridLayout.CellLayout.Rectangle ||
            grid.cellSize != CellSize || grid.cellGap != Vector3.zero || tilemap.tileAnchor != Anchor ||
            tilemap.cellBounds != new BoundsInt(0, 0, 0, Width, Height, 1) ||
            tilemap.CellToWorld(Vector3Int.zero) != Vector3.zero ||
            tilemap.CellToWorld(Vector3Int.right) != Vector3.right || tilemap.CellToWorld(Vector3Int.up) != Vector3.up)
            throw new InvalidDataException("The test Ground Tilemap does not cover the expected 40×30 unit grid.");
        if (renderer == null || !renderer.enabled || renderer.mode != TilemapRenderer.Mode.Chunk ||
            renderer.sortingLayerName != "Default" || renderer.sortingOrder != -10 || renderer.sharedMaterial != LoadUnlitMaterial())
            throw new InvalidDataException("Unexpected renderer configuration for the test Ground Tilemap.");

        for (int index = 0; index < sample.tileIds.Length; index++)
        {
            Vector3Int cell = CellAt(index);
            if (tilemap.GetTile(cell) != tiles[sample.tileIds[index]] || tilemap.GetColliderType(cell) != Tile.ColliderType.None ||
                tilemap.GetTransformMatrix(cell) != Matrix4x4.identity || tilemap.GetColor(cell) != Color.white)
                throw new InvalidDataException($"Unexpected tile at {cell}. Expected '{sample.tileIds[index]}'.");
        }

        var camera = roots.Select(root => root.GetComponent<Camera>()).SingleOrDefault(component => component != null);
        if (camera == null || !camera.orthographic || camera.orthographicSize != Height / 2f ||
            camera.transform.position != CameraPosition || camera.transform.rotation != Quaternion.identity)
            throw new InvalidDataException("Unexpected test camera. Use the overview camera for a 4:3 Game view.");
    }

    private static Vector3Int CellAt(int index) => new Vector3Int(index % Width, Height - 1 - index / Width, 0);

    private static void RestoreActiveScene(Scene previous)
    {
        if (previous.IsValid() && previous.isLoaded && SceneManager.GetActiveScene() != previous)
            SceneManager.SetActiveScene(previous);
    }

    private static void RequireEditMode()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Play Mode before running the Clean A editor tools.");
    }
}
