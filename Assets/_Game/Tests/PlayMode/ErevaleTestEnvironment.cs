using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

// Test fixtures can load the sandbox without adding it to the release scenes.
// The temporary editor settings are restored after the test job.
public class ErevaleTestEnvironment : IPrebuildSetup, IPostBuildCleanup
{
    public const string ActiveKey = "Erevale.PlayModeTests.Active";
    public void Setup()
    {
#if UNITY_EDITOR
        if (UnityEditor.SessionState.GetBool(ActiveKey, false)) return;
        UnityEditor.SessionState.SetString(ActiveKey + ".Product", UnityEditor.PlayerSettings.productName);
        UnityEditor.SessionState.SetString(ActiveKey + ".StartScene", UnityEditor.AssetDatabase.GetAssetPath(UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene));
        UnityEditor.SessionState.SetBool(ActiveKey, true);
        UnityEditor.PlayerSettings.productName = "WhisperOfErevale-PlayModeTests";
        UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = null;
#endif
    }
    public void Cleanup()
    {
#if UNITY_EDITOR
        if (!UnityEditor.SessionState.GetBool(ActiveKey, false)) return;
        UnityEditor.PlayerSettings.productName = UnityEditor.SessionState.GetString(ActiveKey + ".Product", "WhisperOfErevale");
        string path = UnityEditor.SessionState.GetString(ActiveKey + ".StartScene", "");
        UnityEditor.SceneManagement.EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path) ? null : UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEditor.SceneAsset>(path);
        UnityEditor.SessionState.SetBool(ActiveKey, false);
#endif
    }
    /// <summary>
    /// Gives the test a fresh profile that lives in memory only, so no test reads or writes a real save.
    /// Auto-aim is the game's default; fixtures written for the mouse ask for it here.
    /// DryRun stays on for the rest of the test session.
    /// </summary>
    public static void UseMemoryProfile(bool mouseAim)
    {
        Type profile = ProfileType;
        const BindingFlags Any = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        profile.GetField("DryRun", Any).SetValue(null, true);
        profile.GetField("current", Any).SetValue(null, Activator.CreateInstance(profile.GetNestedType("Data")));
        profile.GetField("SimpleControlsOverride", Any).SetValue(null, mouseAim ? (object)false : null);
    }
    /// <summary>Replaces the open offer with one harmless card, so a random starting card cannot change a fixture.</summary>
    public static void OfferOnly(string id)
    {
        var levels = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None).First(x => x.GetType().Name == "LevelUpManager");
        levels.GetType().GetMethod("ShowForCapture", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(levels, new object[] { new System.Collections.Generic.Dictionary<string, int>(), new[] { id } });
    }
    public static void ResetControls() => ProfileType.GetField("SimpleControlsOverride").SetValue(null, null);
    public static Type ProfileType => AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("PlayerProfile")).First(t => t != null);
    public static void LoadSandbox()
    {
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/SampleScene_GroundCleanA.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene("SampleScene_GroundCleanA");
#endif
    }
}
