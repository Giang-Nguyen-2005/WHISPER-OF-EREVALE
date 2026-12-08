using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

// JSON fields are populated by JsonUtility, not by C# assignments.
#pragma warning disable 0649
public static class CampArtistImporter
{
    public const string ArtPath = "Assets/_Game/Art/Camp/ArtistV2";
    public const string LayoutPath = ArtPath + "/layout-unity.json";
    public const string DataPath = "Assets/_Game/Data/CampArtistV2";
    public const string LibraryPath = DataPath + "/Animations.asset";
    [Serializable] private class Footprint { public string shape; public float x, y, width, height; public float[] center, radius; }
    [Serializable] private class SpriteMeta { public string id, file, layer; public int width, height; public float[] pivotNormalizedUnity; public Footprint[] footprintColliders; }
    [Serializable] private class ClipMeta : SpriteMeta { public int frameWidth, frameHeight, frameCount, columns; public float fps; public bool loop; public string replacesStatic; }
    [Serializable] private class GroupMeta { public string id; public string[] parts, animatedParts; public Footprint[] footprintColliders; }
    [Serializable] private class Manifest { public SpriteMeta[] staticSprites; public GroupMeta[] groups; }
    [Serializable] private class AnimationMeta { public ClipMeta[] animations; }
    [Serializable] private class TileMeta { public string id; public int[] atlasRectTopLeft; }
    [Serializable] private class TileAtlas { public string file; public int width, height; }
    [Serializable] private class TileCatalog { public TileMeta[] tiles; public TileAtlas atlas; }
    [Serializable] private class Ground { public string id; public string[] tiles; }
    [Serializable] private class Instance { public string id, asset, kind, shadow, light; public float[] footPixels; }
    [Serializable] private class Zone { public string id; public float[] triggerRect; }
    [Serializable] private class Map { public int widthTiles, heightTiles, tileSize, widthPixels, heightPixels; }
    [Serializable] private class Spawn { public float[] footPixels; }
    [Serializable] private class Boundary { public Vector2[] points; }
    [Serializable] private class Layout { public Map map; public Spawn spawn; public Ground[] groundLayers; public Instance[] instances; public Zone[] interactionZones; public Boundary boundary; }
    private static T Read<T>(string file) => JsonUtility.FromJson<T>(File.ReadAllText(file));
    private static Material Core => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/PixelFX/ElementalSkills/ElementalCore.mat");
    private static Material Glow => AssetDatabase.LoadAssetAtPath<Material>("Assets/_Game/Art/PixelFX/ElementalSkills/ElementalGlow.mat");

    [MenuItem("Tools/Erevale/Import Artist V2 Camp")]
    public static void Configure()
    {
        if (!File.Exists(LayoutPath)) throw new FileNotFoundException("Run Tools/import_artist_camp.py first.", LayoutPath);
        AssetDatabase.Refresh(); Folder(DataPath); Folder(DataPath + "/Tiles");
        var manifest = Read<Manifest>(ArtPath + "/manifest.json");
        var animations = Read<AnimationMeta>(ArtPath + "/animations.json").animations;
        var layout = Read<Layout>(LayoutPath);
        var tiles = Read<TileCatalog>(ArtPath + "/tiles.json");
        var statics = new Dictionary<string, Sprite>();
        foreach (var meta in manifest.staticSprites) statics.Add(meta.id, ImportSprite(meta));
        var library = AssetDatabase.LoadAssetAtPath<CampArtLibrary>(LibraryPath);
        if (library == null) { library = ScriptableObject.CreateInstance<CampArtLibrary>(); AssetDatabase.CreateAsset(library, LibraryPath); }
        library.clips = animations.Select(meta => new CampArtLibrary.Clip { id = meta.id, fps = meta.fps, loop = meta.loop, frames = ImportClip(meta) }).ToArray();
        EditorUtility.SetDirty(library);
        string paddedAtlasPath = BuildPaddedTileAtlas(tiles);
        const int pad = 2;
        int paddedHeight = (tiles.atlas.height / 32) * (32 + pad * 2);
        var tileSprites = ImportMultiple(paddedAtlasPath, tiles.tiles.Select(t =>
        {
            int col = t.atlasRectTopLeft[0] / 32;
            int rowFromTop = t.atlasRectTopLeft[1] / 32;
            int cell = 32 + pad * 2;
            float x = col * cell + pad;
            float y = paddedHeight - (rowFromTop + 1) * cell + pad;
            return new SpriteRect { name = t.id, rect = new Rect(x, y, 32, 32), alignment = SpriteAlignment.Custom, pivot = Vector2.one * 0.5f };
        }).ToArray());
        var tileAssets = new Dictionary<string, Tile>();
        var seamGuard = Matrix4x4.Scale(new Vector3(1.005f, 1.005f, 1f));
        foreach (var entry in tileSprites)
        {
            string path = DataPath + "/Tiles/" + entry.Key + ".asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
            tile.sprite = entry.Value; tile.color = Color.white; tile.colliderType = Tile.ColliderType.None;
            tile.transform = seamGuard;
            EditorUtility.SetDirty(tile); tileAssets.Add(entry.Key, tile);
        }
        AssetDatabase.SaveAssets();
        Assemble(manifest, animations, layout, statics, library, tileAssets);
        Debug.Log("ARTIST_CAMP_IMPORTED animations=" + library.clips.Length + " sourceInstances=" + layout.instances.Length + " tiles=" + tileAssets.Count);
    }
    private static void TextureSettings(TextureImporter importer)
    {
        importer.textureType = TextureImporterType.Sprite; importer.spritePixelsPerUnit = 32;
        importer.filterMode = FilterMode.Point; importer.mipmapEnabled = false; importer.alphaIsTransparency = true;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.npotScale = TextureImporterNPOTScale.None;
        importer.wrapMode = TextureWrapMode.Clamp; importer.maxTextureSize = 4096;
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect; settings.spriteGenerateFallbackPhysicsShape = false;
        importer.SetTextureSettings(settings);
    }
    private static Sprite ImportSprite(SpriteMeta meta)
    {
        string path = ArtPath + "/" + meta.file;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) throw new FileNotFoundException("Missing camp sprite", path);
        TextureSettings(importer); importer.spriteImportMode = SpriteImportMode.Single;
        var settings = new TextureImporterSettings(); importer.ReadTextureSettings(settings);
        settings.spriteAlignment = (int)SpriteAlignment.Custom; settings.spritePivot = new Vector2(meta.pivotNormalizedUnity[0], meta.pivotNormalizedUnity[1]);
        importer.SetTextureSettings(settings); importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    private static Sprite[] ImportClip(ClipMeta meta)
    {
        string path = ArtPath + "/" + meta.file;
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        if (importer == null) throw new FileNotFoundException("Missing animation sheet", path);
        importer.GetSourceTextureWidthAndHeight(out int width, out int height);
        var rects = Enumerable.Range(0, meta.frameCount).Select(i => new SpriteRect
        {
            name = meta.id + "_" + i.ToString("00"),
            rect = new Rect(i % meta.columns * meta.frameWidth, height - (i / meta.columns + 1) * meta.frameHeight, meta.frameWidth, meta.frameHeight),
            alignment = SpriteAlignment.Custom, pivot = new Vector2(meta.pivotNormalizedUnity[0], meta.pivotNormalizedUnity[1])
        }).ToArray();
        if (rects.Any(r => r.rect.xMax > width || r.rect.y < 0)) throw new InvalidDataException("Animation exceeds its sheet: " + meta.id);
        var sprites = ImportMultiple(path, rects);
        return rects.Select(r => sprites[r.name]).ToArray();
    }
    internal static Dictionary<string, Sprite> ImportMultiple(string path, SpriteRect[] rects)
    {
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        TextureSettings(importer); importer.spriteImportMode = SpriteImportMode.Multiple; importer.SaveAndReimport();
        var factories = new SpriteDataProviderFactories(); factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
        var previous = provider.GetSpriteRects().ToDictionary(r => r.name, r => r.spriteID);
        foreach (var rect in rects) rect.spriteID = previous.TryGetValue(rect.name, out GUID id) ? id : GUID.Generate();
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply(); importer.SaveAndReimport();
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s => s.name, s => s);
    }
    private static Vector2 World(float[] pixels, Layout layout) => new Vector2(pixels[0] / 32f, (layout.map.heightPixels - pixels[1]) / 32f);
    private static Rect WorldRect(float[] r, Layout layout) => new Rect(r[0] / 32f, (layout.map.heightPixels - r[1] - r[3]) / 32f, r[2] / 32f, r[3] / 32f);
    private static void Assemble(Manifest manifest, ClipMeta[] animations, Layout layout, Dictionary<string, Sprite> statics, CampArtLibrary library, Dictionary<string, Tile> tiles)
    {
        var scene = EditorSceneManager.OpenScene(CampaignImporter.HubScene, OpenSceneMode.Single);
        var hub = UnityEngine.Object.FindFirstObjectByType<CampHub>();
        if (hub == null) throw new InvalidDataException("CampHub is missing.");
        var catalog = hub.campaign;
        // Preserve the director/UI, audio, camera, EventSystem and lighting.
        foreach (var root in scene.GetRootGameObjects())
            if (root != hub.gameObject && root.GetComponent<Camera>() == null && root.GetComponent<EventSystem>() == null && root.GetComponent<AudioManager>() == null && root.GetComponent<Light2D>() == null)
                UnityEngine.Object.DestroyImmediate(root);
        var world = new GameObject("Artist V2 Camp", typeof(CampArtistWorld)).GetComponent<CampArtistWorld>();
        world.nativeSize = new Vector2(layout.map.widthPixels, layout.map.heightPixels); world.sourceInstanceCount = layout.instances.Length;
        hub.artistWorld = world; hub.useInteractionAreas = true; hub.initialFacing = Vector2.up;
        hub.shopArea = WorldRect(layout.interactionZones.Single(z => z.id == "shop").triggerRect, layout);
        hub.gateArea = WorldRect(layout.interactionZones.Single(z => z.id == "stage_select").triggerRect, layout);
        var camera = UnityEngine.Object.FindFirstObjectByType<Camera>();
        camera.transform.position = new Vector3(layout.map.widthPixels / 64f, layout.map.heightPixels / 64f, -10);
        camera.orthographic = true; camera.orthographicSize = layout.map.heightPixels / 64f;
        camera.backgroundColor = new Color(0.025f, 0.045f, 0.055f);
        var frame = camera.GetComponent<CampCameraFrame>(); if (frame == null) frame = camera.gameObject.AddComponent<CampCameraFrame>(); frame.nativeSize = world.nativeSize;
        BuildGround(world.transform, layout, tiles);
        var actor = Child("Camp Adventurer", world.transform, World(layout.spawn.footPixels, layout));
        var rb = actor.AddComponent<Rigidbody2D>(); rb.gravityScale = 0; rb.constraints = RigidbodyConstraints2D.FreezeRotation;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        actor.AddComponent<CircleCollider2D>().radius = 6f / 32f;
        var group = actor.AddComponent<SortingGroup>(); group.sortingLayerName = "Player"; actor.AddComponent<CampActorSort>();
        var visual = Sprite("Visuals", actor.transform, catalog.heroSprite, 0, false);
        // Existing hero cells are 25 px high. Keep its clips and anchor its feet
        // to the 6 px collider; 1.25x gives approximately 29 visible pixels.
        const float heroScale = 1.25f;
        visual.transform.localScale = Vector3.one * heroScale * catalog.heroSprite.pixelsPerUnit / 32f;
        visual.transform.localPosition = new Vector3(0, (catalog.heroSprite.pivot.y - 1f) * heroScale / 32f, 0);
        var animator = visual.gameObject.AddComponent<Animator>(); animator.runtimeAnimatorController = catalog.heroController;
        hub.avatar = rb; hub.animator = animator;
        var baseMetas = manifest.staticSprites.ToDictionary(m => m.id);
        var animationMetas = animations.ToDictionary(m => m.id);
        var groups = manifest.groups.ToDictionary(m => m.id);
        var replacements = animations.Where(a => !string.IsNullOrEmpty(a.replacesStatic)).ToDictionary(a => a.replacesStatic, a => a.id);
        for (int i = 0; i < layout.instances.Length; i++)
        {
            var inst = layout.instances[i]; Vector2 foot = World(inst.footPixels, layout); float phase = i * 0.37f % 2.1f;
            var root = Child(inst.id, world.transform, foot);
            var sort = root.AddComponent<SortingGroup>(); sort.sortingLayerName = "Player"; sort.sortingOrder = -Mathf.RoundToInt(foot.y * 100f);
            if (!string.IsNullOrEmpty(inst.shadow)) Sprite(inst.shadow, world.transform, statics[inst.shadow], -20000, false).transform.localPosition = foot;
            if (!string.IsNullOrEmpty(inst.light))
            {
                var light = Animation(inst.light, world.transform, library, -19000, phase, true);
                light.transform.localPosition = foot; light.GetComponent<SpriteRenderer>().color = new Color(1, 1, 1, 0.82f);
            }
            if (inst.kind == "group")
            {
                var meta = groups[inst.asset]; Colliders(root, meta.footprintColliders);
                foreach (string part in meta.parts)
                {
                    bool foreground = baseMetas[part].layer == "foreground";
                    SpriteRenderer renderer;
                    if (replacements.TryGetValue(part, out string replacement)) renderer = Animation(replacement, root.transform, library, foreground ? 2 : 0, phase, false).GetComponent<SpriteRenderer>();
                    else renderer = Sprite(part, root.transform, statics[part], foreground ? 2 : 0, false);
                    if (foreground) Occlusion(renderer, actor.transform, root.transform, baseMetas[part]);
                }
                if (meta.animatedParts != null)
                    foreach (string part in meta.animatedParts) Animation(part, root.transform, library, -1, 0, false);
                if (inst.asset == "portal")
                {
                    hub.gate = root.transform;
                    Animation("portal_runes", root.transform, library, 3, 0, true);
                    world.portalActivation = Animation("", root.transform, library, 4, 0, true);
                    world.portalActivation.gameObject.name = "portal_activate";
                }
            }
            else if (inst.kind == "animation")
            {
                Animation(inst.asset, root.transform, library, 0, phase, false); Colliders(root, animationMetas[inst.asset].footprintColliders);
            }
            else
            {
                if (inst.asset == "merchant_npc")
                {
                    world.merchant = Animation("merchant_npc_idle", root.transform, library, 0, phase, false); hub.shop = root.transform;
                }
                else if (replacements.TryGetValue(inst.asset, out string replacement)) Animation(replacement, root.transform, library, 0, phase, false);
                else Sprite(inst.asset, root.transform, statics[inst.asset], 0, false);
                Colliders(root, baseMetas[inst.asset].footprintColliders);
            }
        }
        var edge = Child("Walkable boundary", world.transform, Vector2.zero).AddComponent<EdgeCollider2D>();
        edge.points = layout.boundary.points.Select(p => new Vector2(p.x / 32f, (layout.map.heightPixels - p.y) / 32f)).Concat(new[] { World(new[] { layout.boundary.points[0].x, layout.boundary.points[0].y }, layout) }).ToArray();
        var fireflyPoints = new[] { new Vector2(184, 248), new Vector2(728, 256), new Vector2(224, 440) };
        for (int i = 0; i < fireflyPoints.Length; i++)
        {
            var flies = Animation("camp_fireflies", world.transform, library, 30000, i * 0.925f, true);
            flies.gameObject.name = "Forest fireflies " + i;
            flies.transform.localPosition = World(new[] { fireflyPoints[i].x, fireflyPoints[i].y }, layout);
            flies.GetComponent<SpriteRenderer>().color = new Color(1, 1, 1, 0.9f);
        }
        EditorUtility.SetDirty(hub); EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }
    private static void BuildGround(Transform parent, Layout layout, Dictionary<string, Tile> tiles)
    {
        // Reload tile assets after OpenScene(), because OpenScene(Single) unloads unreferenced ScriptableObjects.
        var loadedTiles = new Dictionary<string, Tile>();
        var grid = Child("Camp ground", parent, Vector2.zero); grid.AddComponent<Grid>();
        int totalPlaced = 0;
        for (int i = 0; i < layout.groundLayers.Length; i++)
        {
            var layer = layout.groundLayers[i]; var root = Child(layer.id, grid.transform, Vector2.zero);
            var map = root.AddComponent<Tilemap>(); var renderer = root.AddComponent<TilemapRenderer>();
            renderer.sharedMaterial = Core; renderer.sortingLayerName = "Player"; renderer.sortingOrder = -30000 + i;
            var positions = new List<Vector3Int>();
            var placed = new List<TileBase>();
            for (int j = 0; j < layer.tiles.Length; j++)
            {
                string id = layer.tiles[j];
                if (string.IsNullOrEmpty(id)) continue;
                if (!loadedTiles.TryGetValue(id, out Tile tile) || tile == null)
                {
                    tile = AssetDatabase.LoadAssetAtPath<Tile>(DataPath + "/Tiles/" + id + ".asset");
                    if (tile == null) throw new InvalidDataException("Missing ground tile asset: " + id);
                    loadedTiles[id] = tile;
                }
                positions.Add(new Vector3Int(j % layout.map.widthTiles, layout.map.heightTiles - j / layout.map.widthTiles - 1, 0));
                placed.Add(tile);
            }
            if (positions.Count > 0) map.SetTiles(positions.ToArray(), placed.ToArray());
            map.RefreshAllTiles();
            map.CompressBounds();
            EditorUtility.SetDirty(map);
            totalPlaced += positions.Count;
        }
        Debug.Log("ARTIST_CAMP_GROUND_BUILT layers=" + layout.groundLayers.Length + " placedTiles=" + totalPlaced);
    }
    private static GameObject Child(string name, Transform parent, Vector2 position)
    { var obj = new GameObject(name); obj.transform.SetParent(parent, false); obj.transform.localPosition = position; return obj; }
    private static SpriteRenderer Sprite(string name, Transform parent, Sprite sprite, int order, bool additive)
    {
        var obj = Child(name, parent, Vector2.zero); var renderer = obj.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite; renderer.sortingLayerName = "Player"; renderer.sortingOrder = order; renderer.sharedMaterial = additive ? Glow : Core;
        return renderer;
    }
    private static CampSpriteAnimation Animation(string id, Transform parent, CampArtLibrary library, int order, float phase, bool additive)
    {
        var clip = library.Get(id); var renderer = Sprite(id, parent, clip != null ? clip.frames[0] : null, order, additive);
        renderer.enabled = clip != null;
        var animation = renderer.gameObject.AddComponent<CampSpriteAnimation>(); animation.library = library; animation.idleClip = id; animation.phaseSeconds = phase;
        return animation;
    }
    private static void Occlusion(SpriteRenderer renderer, Transform player, Transform foot, SpriteMeta meta)
    {
        var fade = renderer.gameObject.AddComponent<CampArtOcclusion>(); fade.player = player; fade.footAnchor = foot; fade.widthPixels = meta.width; fade.heightPixels = meta.height;
    }
    private static void Colliders(GameObject root, Footprint[] shapes)
    {
        if (shapes == null) return;
        foreach (var shape in shapes)
        {
            if (shape.shape == "box")
            {
                var box = root.AddComponent<BoxCollider2D>(); box.size = new Vector2(shape.width / 32f, shape.height / 32f);
                box.offset = new Vector2((shape.x + shape.width / 2f) / 32f, -(shape.y + shape.height / 2f) / 32f);
            }
            else if (shape.shape == "ellipse")
            {
                var polygon = root.AddComponent<PolygonCollider2D>();
                polygon.points = Enumerable.Range(0, 16).Select(i =>
                {
                    float angle = i * Mathf.PI * 2f / 16f;
                    return new Vector2((shape.center[0] + Mathf.Cos(angle) * shape.radius[0]) / 32f, -(shape.center[1] + Mathf.Sin(angle) * shape.radius[1]) / 32f);
                }).ToArray();
            }
            else throw new InvalidDataException("Unknown footprint: " + shape.shape);
        }
    }
    private static string BuildPaddedTileAtlas(TileCatalog catalog)
    {
        const int size = 32;
        const int pad = 2;
        const int cell = size + pad * 2;
        string srcPath = ArtPath + "/" + catalog.atlas.file;
        string dstPath = ArtPath + "/tiles/ground_atlas_padded.png";
        var src = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        src.LoadImage(File.ReadAllBytes(srcPath));
        int cols = catalog.atlas.width / size;
        int rows = catalog.atlas.height / size;
        int dstW = cols * cell;
        int dstH = rows * cell;
        var dst = new Texture2D(dstW, dstH, TextureFormat.RGBA32, false);
        var clear = new Color32[dstW * dstH];
        dst.SetPixels32(clear);

        for (int r = 0; r < rows; r++)
        {
            for (int c = 0; c < cols; c++)
            {
                int sx = c * size;
                int sy = r * size;
                int dx = c * cell + pad;
                int dy = r * cell + pad;
                Color[] block = src.GetPixels(sx, sy, size, size);
                dst.SetPixels(dx, dy, size, size, block);

                // Extrude 2px border on all 4 edges + 4 corners to prevent sub-pixel UV seams.
                for (int p = 1; p <= pad; p++)
                {
                    dst.SetPixels(dx, dy - p, size, 1, src.GetPixels(sx, sy, size, 1));
                    dst.SetPixels(dx, dy + size - 1 + p, size, 1, src.GetPixels(sx, sy + size - 1, size, 1));
                    dst.SetPixels(dx - p, dy, 1, size, src.GetPixels(sx, sy, 1, size));
                    dst.SetPixels(dx + size - 1 + p, dy, 1, size, src.GetPixels(sx + size - 1, sy, 1, size));
                }
                Color bl = src.GetPixel(sx, sy);
                Color br = src.GetPixel(sx + size - 1, sy);
                Color tl = src.GetPixel(sx, sy + size - 1);
                Color tr = src.GetPixel(sx + size - 1, sy + size - 1);
                for (int px = 1; px <= pad; px++)
                    for (int py = 1; py <= pad; py++)
                    {
                        dst.SetPixel(dx - px, dy - py, bl);
                        dst.SetPixel(dx + size - 1 + px, dy - py, br);
                        dst.SetPixel(dx - px, dy + size - 1 + py, tl);
                        dst.SetPixel(dx + size - 1 + px, dy + size - 1 + py, tr);
                    }
            }
        }
        dst.Apply(false, false);
        File.WriteAllBytes(dstPath, dst.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(src);
        UnityEngine.Object.DestroyImmediate(dst);
        AssetDatabase.ImportAsset(dstPath, ImportAssetOptions.ForceSynchronousImport);
        return dstPath;
    }
    private static void Folder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        Folder(Path.GetDirectoryName(path).Replace('\\', '/')); AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
    }
}
#pragma warning restore 0649
