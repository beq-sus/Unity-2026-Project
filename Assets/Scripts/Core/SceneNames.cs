using UnityEngine;
using UnityEngine.SceneManagement;

// scene names in one place
public static class SceneNames
{
    public const string MainMenu = "MainMenu";
    public const string LevelSelect = "LevelSelect";
    public const string GameScene = "Game";

    // loads a scene if it is in build profiles, else warns and returns false
    public static bool TryLoad(string sceneName)
    {
        if (!Application.CanStreamedLevelBeLoaded(sceneName))
        {
            Debug.LogWarning("scene '" + sceneName + "' is not in the scene list (file > build profiles)");
            return false;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
        return true;
    }
}
