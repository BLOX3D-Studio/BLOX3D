using UnityEngine;
using UnityEngine.SceneManagement;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class SceneLoader : MonoBehaviour
{
    public const string MainMenuSceneName = "MainMenu";
    public const string GameplaySceneName = "Main";

    public static int RequestedLevelIndex { get; private set; }
    private static bool openLevelSelectOnMainMenu;

    public void LoadGameplay()
    {
        LoadGameplayLevel(0);
    }

    public void LoadGameplayLevel(int levelIndex)
    {
        RequestedLevelIndex = Mathf.Clamp(levelIndex, 0, LevelDatabase.LevelCount - 1);
        Time.timeScale = 1f;
        SceneManager.LoadScene(GameplaySceneName);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(MainMenuSceneName);
    }

    public static void RequestOpenLevelSelectOnMainMenu()
    {
        openLevelSelectOnMainMenu = true;
    }

    public static bool ConsumeOpenLevelSelectOnMainMenu()
    {
        bool value = openLevelSelectOnMainMenu;
        openLevelSelectOnMainMenu = false;
        return value;
    }

    public void RestartCurrentScene()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
