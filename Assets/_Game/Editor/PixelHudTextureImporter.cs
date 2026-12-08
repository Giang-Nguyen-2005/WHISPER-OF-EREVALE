using System.IO;
using UnityEditor;
using UnityEngine;

public class PixelHudTextureImporter : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith("Assets/_Game/Art/PixelFX/Resources/HudFX/")) return;
        var data = JsonUtility.FromJson<PixelHudEffects.Sheet>(File.ReadAllText(Path.ChangeExtension(assetPath, ".json")));
        if (data.frames.Length != data.meta.pixelfx.frames) throw new InvalidDataException(assetPath);
        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Default;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
    }
}
