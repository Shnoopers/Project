using UnityEngine;

public static class SceneManager
{
    private static bool _isPaused = false;
    public static void LoadScene(string sceneName)
    {
        UnityEngine.SceneManagement.SceneManager.LoadScene(sceneName);
    }
    public static bool TogglePause()
    {
        if (_isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
        return _isPaused;
    }
    public static void PauseGame()
    {
        _isPaused = true;
        Time.timeScale = 0f;
    }
    public static void ResumeGame()
    {
        _isPaused = false;
        Time.timeScale = 1f;
    }
    public static bool IsPaused
    {
        get { return _isPaused; } 
    }
}
