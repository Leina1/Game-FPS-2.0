using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class AutoOpenMainMenu
{
    private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";

    static AutoOpenMainMenu()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            Scene active = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && System.IO.File.Exists(MainMenuPath))
            {
                EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
            }
        };
    }
}
