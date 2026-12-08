using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class LocalizationImporter
{
    public const string FontPath = "Assets/_Game/Resources/UI/BilingualFont.asset";
    [MenuItem("Tools/Erevale/Configure Startup Menu and Vietnamese Font")]
    public static void Configure()
    {
        StartupMenuEditor.Configure();
        string glyphs = new string(Enumerable.Range(32, 95).Concat(Enumerable.Range(0x1EA0, 90)).Select(c => (char)c)
            .Concat("ĂăÂâĐđÊêÔôƠơƯư")
            .Concat(string.Concat(GameLocalization.Catalog.Values).Where(c => !char.IsControl(c))).Distinct().ToArray());
        var existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
        if (existing != null && glyphs.All(c => existing.HasCharacter(c))) return;
        // This generated Resources atlas has no scene references. Regenerate it
        // when the catalog needs new glyphs, including the full Vietnamese range.
        if (existing != null) AssetDatabase.DeleteAsset(FontPath);
        System.IO.Directory.CreateDirectory("Assets/_Game/Resources/UI"); AssetDatabase.Refresh();
        var source = AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
        if (source == null) throw new InvalidOperationException("Liberation Sans font source is missing.");
        var font = TMP_FontAsset.CreateFontAsset(source, 48, 6, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic);
        font.name = "Erevale Bilingual";
        if (!font.TryAddCharacters(glyphs, out string missing))
            throw new InvalidOperationException("Vietnamese font is missing glyphs: " + missing);
        font.atlasPopulationMode = AtlasPopulationMode.Static;
        AssetDatabase.CreateAsset(font, FontPath);
        font.material.name = "Erevale Bilingual Material"; AssetDatabase.AddObjectToAsset(font.material, font);
        foreach (var texture in font.atlasTextures)
        {
            texture.name = "Erevale Bilingual Atlas"; AssetDatabase.AddObjectToAsset(texture, font);
        }
        EditorUtility.SetDirty(font); AssetDatabase.SaveAssets();
        Debug.Log("BILINGUAL_FONT_READY glyphs=" + glyphs.Length);
    }
}
