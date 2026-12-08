using UnityEditor;
using UnityEditor.SceneManagement;

// Editor Play and player builds share the same entrance. The currently edited
// scene stays open for authoring; Unity restores it after leaving Play Mode.
[InitializeOnLoad]
public static class StartupMenuEditor
{
    static StartupMenuEditor() { EditorApplication.delayCall += Configure; }
    public static void Configure()
    {
        if (SessionState.GetBool("Erevale.PlayModeTests.Active", false) || System.Array.Exists(System.Environment.GetCommandLineArgs(), a => a == "-runTests")) return;
        var hub = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Game/Scenes/CampHub.unity");
        if (hub != null) EditorSceneManager.playModeStartScene = hub;
    }
}
