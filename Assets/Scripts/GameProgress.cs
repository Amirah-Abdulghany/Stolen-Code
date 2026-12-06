using UnityEngine;
using UnityEngine.SceneManagement;

// Remembers which levels the player has unlocked (saved on the computer with PlayerPrefs)
// and loads levels by number. Finish Level 1 to unlock Level 2, and so on.
public static class GameProgress
{
    // One scene per level, in order. Every scene here must also be in File > Build Settings.
    static readonly string[] levelScenes = { "SampleScene", "Level2", "Level3" };

    // Level 1's scene opens with the main menu, so "main menu" just means loading it.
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

    // Shortcut for testing (there's a button for it in the Level Select menu, in the Editor only).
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
