using System;
using System.Collections.Generic;
using UnityEngine;

internal enum BoosterType
{
    Undo,
    Hint
}

internal static class BoosterInventory
{
    internal const int UndoPrice = 50;
    internal const int HintPrice = 50;
    internal const int FirstClearReward = 10;
    internal const int AdLimit = 2;
    private const int FreeAllowance = 3;
    private const string SaveKey = "WitchWay.BoosterInventory.v1";
    private static readonly TimeSpan RefillPeriod = TimeSpan.FromHours(24);

    [Serializable]
    private sealed class LevelProgress
    {
        public string sceneName;
        public bool cleared;
    }

    [Serializable]
    private sealed class SaveData
    {
        public int runes;
        public int freeUndo = FreeAllowance;
        public int freeHint = FreeAllowance;
        public int paidUndo;
        public int paidHint;
        public long refillAtUtcTicks;
        public long adRefillAtUtcTicks;
        public int adsClaimed;
        public List<string> fulfilledPurchases = new List<string>();
        public List<LevelProgress> levels = new List<LevelProgress>();
    }

    private static SaveData data;
    private static SaveData Data => data ??= Load();

    internal static int Runes => Data.runes;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        data = null;
    }

#if UNITY_EDITOR
    [UnityEditor.MenuItem("Witch Way/Reset Test Progress")]
    private static void ResetTestProgress()
    {
        if (!UnityEditor.EditorUtility.DisplayDialog(
                "Reset Witch Way Test Progress",
                "Set Runes to 0 and refill 3 Undo and 3 Hint uses? This also clears extra uses, ad limits and first-clear rewards for this Editor.",
                "Reset", "Cancel"))
            return;

        PlayerPrefs.DeleteKey(SaveKey);
        PlayerPrefs.Save();
        ResetCache();
        Debug.Log("Witch Way test progress reset. 0 Runes, 3 Undo and 3 Hint.");
    }

    [UnityEditor.MenuItem("Witch Way/Reset Test Progress", true)]
    private static bool CanResetTestProgress() =>
        !UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode;
#endif

    internal static void RefreshDailyAllowance()
    {
        long resetAt = Data.refillAtUtcTicks;
        if (resetAt == 0 || DateTime.UtcNow.Ticks < resetAt)
            return;

        Data.freeUndo = FreeAllowance;
        Data.freeHint = FreeAllowance;
        Data.refillAtUtcTicks = 0;
        Save();
    }

    internal static int FreeUses(BoosterType type) =>
        type == BoosterType.Undo ? Data.freeUndo : Data.freeHint;

    internal static int PurchasedUses(BoosterType type) =>
        type == BoosterType.Undo ? Data.paidUndo : Data.paidHint;

    internal static int TotalUses(BoosterType type) => FreeUses(type) + PurchasedUses(type);

    internal static string RefillText()
    {
        if (Data.refillAtUtcTicks == 0)
            return "Your 24h timer starts with your next free use.";

        long remainingTicks = Math.Max(0, Data.refillAtUtcTicks - DateTime.UtcNow.Ticks);
        TimeSpan remaining = TimeSpan.FromTicks(remainingTicks);
        return $"Free refill in {(int)remaining.TotalHours:00}:{remaining.Minutes:00}:{remaining.Seconds:00}";
    }

    internal static bool TryUse(BoosterType type)
    {
        if (!TrySpendUse(type))
            return false;

        Save();
        return true;
    }

    internal static int AdsRemaining
    {
        get
        {
            if (Data.adsClaimed > 0 && DateTime.UtcNow.Ticks >= Data.adRefillAtUtcTicks)
            {
                Data.adsClaimed = 0;
                Data.adRefillAtUtcTicks = 0;
                Save();
            }
            return Math.Max(0, AdLimit - Data.adsClaimed);
        }
    }

    internal static bool GrantAd(WitchAdReward reward)
    {
        if (AdsRemaining == 0) return false;
        if (Data.adsClaimed == 0)
            Data.adRefillAtUtcTicks = DateTime.UtcNow.Add(RefillPeriod).Ticks;
        Data.adsClaimed++;
        switch (reward)
        {
            case WitchAdReward.Undo: Data.paidUndo++; break;
            case WitchAdReward.Hint: Data.paidHint++; break;
            case WitchAdReward.Runes: Data.runes += 10; break;
        }
        Save();
        return true;
    }

    internal static bool FulfillRunePurchase(string transactionId, int amount)
    {
        if (string.IsNullOrWhiteSpace(transactionId) || amount <= 0 || amount % 100 != 0) return false;
        if (Data.fulfilledPurchases.Contains(transactionId)) return true;
        if (Data.runes > int.MaxValue - amount) return false;
        Data.fulfilledPurchases.Add(transactionId);
        Data.runes += amount;
        Save();
        return true;
    }

    internal static bool TryBuy(BoosterType type)
    {
        int price = type == BoosterType.Undo ? UndoPrice : HintPrice;
        if (Data.runes < price)
            return false;

        Data.runes -= price;
        if (type == BoosterType.Undo)
            Data.paidUndo++;
        else
            Data.paidHint++;

        Save();
        return true;
    }

    internal static int RewardFirstClear(string sceneName)
    {
        LevelProgress level = GetLevelProgress(sceneName);
        if (level.cleared)
            return 0;

        level.cleared = true;
        Data.runes += FirstClearReward;
        Save();
        return FirstClearReward;
    }

    private static bool TrySpendUse(BoosterType type)
    {
        RefreshDailyAllowance();
        if (FreeUses(type) > 0)
        {
            StartRefillIfNeeded();

            if (type == BoosterType.Undo)
                Data.freeUndo--;
            else
                Data.freeHint--;

            return true;
        }

        if (PurchasedUses(type) == 0)
            return false;

        if (type == BoosterType.Undo)
            Data.paidUndo--;
        else
            Data.paidHint--;

        return true;
    }

    private static void StartRefillIfNeeded()
    {
        if (Data.refillAtUtcTicks == 0)
            Data.refillAtUtcTicks = DateTime.UtcNow.Add(RefillPeriod).Ticks;
    }

    private static LevelProgress GetLevelProgress(string sceneName)
    {
        LevelProgress level = Data.levels.Find(item => item.sceneName == sceneName);
        if (level == null)
        {
            level = new LevelProgress { sceneName = sceneName };
            Data.levels.Add(level);
        }

        return level;
    }

    private static SaveData Load()
    {
        string json = PlayerPrefs.GetString(SaveKey, "");
        SaveData saved = null;

        if (!string.IsNullOrEmpty(json))
        {
            try
            {
                saved = JsonUtility.FromJson<SaveData>(json);
            }
            catch (ArgumentException)
            {
                Debug.LogWarning("Could not load Witch Way booster progress.");
            }
        }

        saved ??= new SaveData();
        saved.levels ??= new List<LevelProgress>();
        saved.fulfilledPurchases ??= new List<string>();
        if (saved.adsClaimed > 0 && saved.adRefillAtUtcTicks == 0)
            saved.adRefillAtUtcTicks = saved.refillAtUtcTicks;
        return saved;
    }

    private static void Save()
    {
        PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Data));
        PlayerPrefs.Save();
    }
}
