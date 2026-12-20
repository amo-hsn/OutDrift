using UnityEngine;

// =============================================================
// SaveData
// PURPOSE: Saves progress between play sessions with PlayerPrefs:
//          the crystal bank, best score, best distance and upgrade levels.
// ATTACH TO: nothing. Static class used by GameManager, UpgradeShop and the menus.
// RESET: Tools > OutDrift > Reset Save Data (editor), or delete the keys.
// =============================================================
public static class SaveData
{
    const string CrystalsKey = "OutDrift.Crystals";
    const string BestScoreKey = "OutDrift.BestScore";
    const string BestDistanceKey = "OutDrift.BestDistance";
    const string UpgradeKeyPrefix = "OutDrift.Upgrade.";

    public static int Crystals
    {
        get => PlayerPrefs.GetInt(CrystalsKey, 0);
        set { PlayerPrefs.SetInt(CrystalsKey, Mathf.Max(0, value)); PlayerPrefs.Save(); }
    }

    public static int BestScore => PlayerPrefs.GetInt(BestScoreKey, 0);
    public static int BestDistance => PlayerPrefs.GetInt(BestDistanceKey, 0);

    /// <summary>Saves a finished run. Returns true if the score is a new best.</summary>
    public static bool RecordRun(int score, int distance, int crystalsEarned)
    {
        Crystals += crystalsEarned;
        bool best = score > BestScore;
        if (best) PlayerPrefs.SetInt(BestScoreKey, score);
        if (distance > BestDistance) PlayerPrefs.SetInt(BestDistanceKey, distance);
        PlayerPrefs.Save();
        return best;
    }

    public static int GetUpgradeLevel(UpgradeType type) => PlayerPrefs.GetInt(UpgradeKeyPrefix + type, 0);

    public static void SetUpgradeLevel(UpgradeType type, int level)
    {
        PlayerPrefs.SetInt(UpgradeKeyPrefix + type, level);
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(CrystalsKey);
        PlayerPrefs.DeleteKey(BestScoreKey);
        PlayerPrefs.DeleteKey(BestDistanceKey);
        foreach (UpgradeType t in System.Enum.GetValues(typeof(UpgradeType))) PlayerPrefs.DeleteKey(UpgradeKeyPrefix + t);
        PlayerPrefs.Save();
    }
}
