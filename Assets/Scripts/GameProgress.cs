using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameProgress
{
    static readonly string[] levelScenes = { "SampleScene", "Level2", "Level3" };

    const string MainMenuScene = "SampleScene";
    const string SaveKey = "StolenCode_HighestUnlockedLevel";

    public static int LevelCount
    {
        get { return levelScenes.Length; }
    }

    public static int HighestUnlockedLevel
    {
        get { return PlayerPrefs.GetInt(SaveKey, 1); }
    }

    public static bool IsUnlocked(int level)
    {
        return level <= HighestUnlockedLevel;
    }

    public static void Unlock(int level)
    {
        if (level <= HighestUnlockedLevel) return;
        PlayerPrefs.SetInt(SaveKey, Mathf.Min(level, LevelCount));
        PlayerPrefs.Save();
    }

    public static void UnlockAll()
    {
        Unlock(LevelCount);
    }

    public static void LoadLevel(int level)
    {
        SceneManager.LoadScene(levelScenes[level - 1]);
    }

    public static void RestartCurrentLevel()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public static void LoadMainMenu()
    {
        SceneManager.LoadScene(MainMenuScene);
    }
}
