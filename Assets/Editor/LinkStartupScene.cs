using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
internal static class LinkStartupScene
{
    private const string ScenePath = "Assets/Scenes/LinkPlayground.unity";

    static LinkStartupScene()
    {
        if (!SessionState.GetBool("Link.PlaygroundWasOffered", false))
            EditorApplication.delayCall += OpenIfEmpty;
    }

    private static void OpenIfEmpty()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return;

        Scene scene = SceneManager.GetActiveScene();
        if (scene.isDirty || !string.IsNullOrEmpty(scene.path) || scene.rootCount > 2 ||
            AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
            return;

        SessionState.SetBool("Link.PlaygroundWasOffered", true);
        EditorSceneManager.OpenScene(ScenePath);
    }

    [MenuItem("Tools/Link/Open Playground")]
    private static void OpenFromMenu()
    {
        if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            EditorSceneManager.OpenScene(ScenePath);
    }
}
