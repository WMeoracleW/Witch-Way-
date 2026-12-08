using System;
using UnityEngine;


public static class LevelProgressManager
{
    private const string UnlockKey = "WitchWay_HighestUnlockedLevel";
    public const int TotalLevels = 50;


    public static int HighestUnlockedLevel
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(UnlockKey, 1), 1, TotalLevels);
        private set
        {
            int clamped = Mathf.Clamp(value, 1, TotalLevels);
            PlayerPrefs.SetInt(UnlockKey, clamped);
            PlayerPrefs.Save();
        }
    }

    public static bool IsUnlocked(int levelNumber) => levelNumber <= HighestUnlockedLevel;

    public static bool IsCompleted(int levelNumber) => levelNumber < HighestUnlockedLevel;

    public static bool IsCurrent(int levelNumber) => levelNumber == HighestUnlockedLevel;


    public static void CompleteLevel(int levelNumber)
    {
        if (levelNumber >= HighestUnlockedLevel && levelNumber < TotalLevels)
        {
            HighestUnlockedLevel = levelNumber + 1;
        }
    }

    public static void CompleteLevelBySceneName(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName)) return;
        const string prefix = "Level_";
        if (sceneName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            string numPart = sceneName.Substring(prefix.Length);
            if (int.TryParse(numPart, out int lvl))
            {
                CompleteLevel(lvl);
            }
        }
    }

    public static void ResetProgress()
    {
        HighestUnlockedLevel = 1;
    }
}