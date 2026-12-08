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
    public static void LoadSandbox()
    {
#if UNITY_EDITOR
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/_Game/Scenes/SampleScene_GroundCleanA.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene("SampleScene_GroundCleanA");
#endif
    }
}
