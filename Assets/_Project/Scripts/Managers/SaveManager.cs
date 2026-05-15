using UnityEngine;

public static class SaveManager
{
    public const string UnlockedLevelIndexKey = "BLOX3D_UnlockedLevelIndex";
    public const string LastPlayedLevelIndexKey = "BLOX3D_LastPlayedLevelIndex";
    public const string SelectedLanguageKey = "SelectedLanguage";
    public const bool DevelopmentUnlockAllLevels = false;

    public static int GetUnlockedLevelIndex()
    {
        return Mathf.Clamp(PlayerPrefs.GetInt(UnlockedLevelIndexKey, 0), 0, LevelDatabase.LevelCount - 1);
    }

    public static int GetLastPlayedLevelIndex()
    {
        int maxPlayableLevel = DevelopmentUnlockAllLevels ? LevelDatabase.LevelCount - 1 : GetUnlockedLevelIndex();
        return Mathf.Clamp(PlayerPrefs.GetInt(LastPlayedLevelIndexKey, 0), 0, maxPlayableLevel);
    }

    public static bool IsLevelUnlocked(int levelIndex)
    {
        return DevelopmentUnlockAllLevels || levelIndex <= GetUnlockedLevelIndex();
    }

    public static void SetLastPlayedLevel(int levelIndex)
    {
        PlayerPrefs.SetInt(LastPlayedLevelIndexKey, Mathf.Clamp(levelIndex, 0, LevelDatabase.LevelCount - 1));
        PlayerPrefs.Save();
    }

    public static void UnlockThroughLevel(int levelIndex)
    {
        int clamped = Mathf.Clamp(levelIndex, 0, LevelDatabase.LevelCount - 1);
        if (clamped > GetUnlockedLevelIndex())
        {
            PlayerPrefs.SetInt(UnlockedLevelIndexKey, clamped);
            PlayerPrefs.Save();
        }
    }

    public static void SaveLevelResult(int levelIndex, int moves, float timeSeconds, int stars)
    {
        string prefix = GetLevelPrefix(levelIndex);
        int previousMoves = PlayerPrefs.GetInt(prefix + "_BestMoves", 0);
        float previousTime = PlayerPrefs.GetFloat(prefix + "_BestTime", 0f);
        int previousStars = PlayerPrefs.GetInt(prefix + "_Stars", 0);

        if (previousMoves == 0 || moves < previousMoves)
        {
            PlayerPrefs.SetInt(prefix + "_BestMoves", moves);
        }

        if (previousTime <= 0f || timeSeconds < previousTime)
        {
            PlayerPrefs.SetFloat(prefix + "_BestTime", timeSeconds);
        }

        if (stars > previousStars)
        {
            PlayerPrefs.SetInt(prefix + "_Stars", stars);
        }

        PlayerPrefs.Save();
    }

    public static int GetBestMoves(int levelIndex)
    {
        return PlayerPrefs.GetInt(GetLevelPrefix(levelIndex) + "_BestMoves", 0);
    }

    public static float GetBestTime(int levelIndex)
    {
        return PlayerPrefs.GetFloat(GetLevelPrefix(levelIndex) + "_BestTime", 0f);
    }

    public static int GetStars(int levelIndex)
    {
        return PlayerPrefs.GetInt(GetLevelPrefix(levelIndex) + "_Stars", 0);
    }

    public static void ResetProgress()
    {
        PlayerPrefs.SetInt(UnlockedLevelIndexKey, 0);
        PlayerPrefs.SetInt(LastPlayedLevelIndexKey, 0);
        for (int i = 0; i < LevelDatabase.LevelCount; i++)
        {
            string prefix = GetLevelPrefix(i);
            PlayerPrefs.DeleteKey(prefix + "_BestMoves");
            PlayerPrefs.DeleteKey(prefix + "_BestTime");
            PlayerPrefs.DeleteKey(prefix + "_Stars");
        }

        PlayerPrefs.Save();
    }

    private static string GetLevelPrefix(int levelIndex)
    {
        return "BLOX3D_Level_" + levelIndex;
    }
}
