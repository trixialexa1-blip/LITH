using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
internal static class PlayMenuStartup
{
    private const string StartupScenePath = "Assets/Scenes/PlayMenu.unity";

    static PlayMenuStartup()
    {
        EditorApplication.delayCall += SetPlayModeStartScene;
    }

    private static void SetPlayModeStartScene()
    {
        SceneAsset startupScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(StartupScenePath);
        if (startupScene != null && EditorSceneManager.playModeStartScene != startupScene)
            EditorSceneManager.playModeStartScene = startupScene;
    }
}
