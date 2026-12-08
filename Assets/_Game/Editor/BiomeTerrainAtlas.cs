using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

// Packed sprite borders isolate neighbouring tile colours at fractional camera positions.
public static class BiomeTerrainAtlas
{
    public const string Path = SurvivalBiomeImporter.ArtPath + "/TerrainTiles.spriteatlas";
    [MenuItem("Tools/Erevale/Repack Biome Terrain Atlas")]
    public static void Configure()
    {
        string[] sheets = AssetDatabase.FindAssets("t:Texture2D", new[] { SurvivalBiomeImporter.ArtPath })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => System.IO.Path.GetFileName(p).StartsWith("tier", StringComparison.Ordinal) && p.EndsWith(".png", StringComparison.OrdinalIgnoreCase)).OrderBy(p => p).ToArray();
        if (sheets.Length != 12) throw new InvalidDataException("Expected twelve unified biome tile sheets.");
        var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(Path);
        if (atlas == null) { atlas = new SpriteAtlas(); AssetDatabase.CreateAsset(atlas, Path); }
        var packing = atlas.GetPackingSettings(); packing.padding = 4; packing.enableRotation = false; packing.enableTightPacking = false; atlas.SetPackingSettings(packing);
        var texture = atlas.GetTextureSettings(); texture.filterMode = FilterMode.Point; texture.generateMipMaps = false; texture.readable = false; texture.sRGB = true; atlas.SetTextureSettings(texture);
        var platform = atlas.GetPlatformSettings("DefaultTexturePlatform"); platform.maxTextureSize = 2048; platform.textureCompression = TextureImporterCompression.Uncompressed; platform.format = TextureImporterFormat.RGBA32; atlas.SetPlatformSettings(platform);
        atlas.SetIncludeInBuild(true); atlas.Remove(atlas.GetPackables()); atlas.Add(sheets.Select(AssetDatabase.LoadAssetAtPath<Texture2D>).Cast<UnityEngine.Object>().ToArray());
        EditorUtility.SetDirty(atlas); AssetDatabase.SaveAssets();
        SpriteAtlasUtility.PackAtlases(new[] { atlas }, EditorUserBuildSettings.activeBuildTarget);
        foreach (string sheet in sheets) foreach (var sprite in AssetDatabase.LoadAllAssetsAtPath(sheet).OfType<Sprite>())
            if (!atlas.CanBindTo(sprite)) throw new InvalidDataException("Tile was not packed: " + sheet + "/" + sprite.name);
        Debug.Log("BIOME_TERRAIN_ATLAS sheets=" + sheets.Length + " sprites=" + atlas.spriteCount + " padding=4 rotation=false tight=false point=true");
    }
}
