using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// English is the source language. The catalog also contains reusable HUD phrases,
// so numbers and rich-text tags can change without adding a key for every value.
public static class GameLocalization
{
    private static Dictionary<string, string> vietnamese;
    private static Regex phrases;
    private static readonly Regex Tags = new Regex("(<[^>]*>)", RegexOptions.Compiled);
    private static TMP_FontAsset font;
    private static string observedLanguage;
    public static event Action Changed;
    public static bool IsVietnamese => PlayerProfile.Current.language != "en";
    public static string LanguageLabel => IsVietnamese ? "LANGUAGE: VIETNAMESE" : "LANGUAGE: ENGLISH";
    public static TMP_FontAsset VietnameseFont => font != null ? font : (font = Resources.Load<TMP_FontAsset>("UI/BilingualFont"));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession() { Changed = null; observedLanguage = null; font = null; vietnamese = null; phrases = null; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
        observedLanguage = PlayerProfile.Current.language;
        PlayerProfile.Changed -= ProfileChanged; PlayerProfile.Changed += ProfileChanged;
        SceneManager.sceneLoaded -= SceneLoaded; SceneManager.sceneLoaded += SceneLoaded;
    }
    private static void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var label in root.GetComponentsInChildren<TMP_Text>(true)) LocalizedText.Bind(label);
    }
    private static void ProfileChanged()
    {
        string language = PlayerProfile.Current.language;
        if (observedLanguage == language) return;
        observedLanguage = language; Changed?.Invoke();
    }
    public static bool Toggle(out string error) => PlayerProfile.SaveLanguage(IsVietnamese ? "en" : "vi", out error);
    public static IReadOnlyDictionary<string, string> Catalog { get { LoadCatalog(); return vietnamese; } }
    private static void LoadCatalog()
    {
        if (vietnamese != null) return;
        vietnamese = new Dictionary<string, string>(StringComparer.Ordinal);
        var asset = Resources.Load<TextAsset>("Localization/Vietnamese");
        if (asset == null) { Debug.LogError("Vietnamese localization catalog is missing."); return; }
        foreach (string line in asset.text.Split('\n'))
        {
            if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;
            int tab = line.IndexOf('\t');
            if (tab <= 0) continue;
            vietnamese.Add(line.Substring(0, tab).Replace("\\n", "\n"), line.Substring(tab + 1).TrimEnd('\r').Replace("\\n", "\n"));
        }
        string alternatives = string.Join("|", vietnamese.Keys.OrderByDescending(k => k.Length).Select(Regex.Escape));
        phrases = new Regex(@"(?<![\p{L}\p{N}_])(?:" + alternatives + @")(?![\p{L}\p{N}_])", RegexOptions.Compiled);
    }
    public static string Translate(string source)
    {
        if (string.IsNullOrEmpty(source) || !IsVietnamese) return source;
        return TranslateToVietnamese(source);
    }
    public static string TranslateToVietnamese(string source)
    {
        if (string.IsNullOrEmpty(source)) return source;
        LoadCatalog();
        if (vietnamese.TryGetValue(source, out string exact)) return exact;
        if (phrases == null) return source;
        string[] segments = Tags.Split(source);
        for (int i = 0; i < segments.Length; i += 2)
            segments[i] = phrases.Replace(segments[i], match => vietnamese[match.Value]);
        return string.Concat(segments);
    }
}
