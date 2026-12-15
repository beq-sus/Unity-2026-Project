using System;
using System.IO;
using UnityEngine;

// saves progress to persistentDataPath/progress.json
// static, works from any scene
public static class SaveManager
{
    public const int LevelCount = 5;
    public const int XpPerPlayerLevel = 1000;
    public const int SkillPointsPerPlayerLevel = 1;

    const string FileName = "progress.json";

    static ProgressData data;
    static bool primaryIsValid;

    public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    public static ProgressData Data
    {
        get
        {
            if (data == null)
                Load();
            return data;
        }
    }

    public static void Load()
    {
        data = ReadProgress(FilePath);
        primaryIsValid = data != null;
        data = data ?? ReadProgress(FilePath + ".bak") ?? ReadProgress(FilePath + ".tmp")
            ?? new ProgressData();
        data.Normalize(LevelCount);
        // old saves get their points
        if (GrantThreeStarPoints())
            Save();
    }

    // +1 point per new 3 star level
    static bool GrantThreeStarPoints()
    {
        int threeStarLevels = 0;
        foreach (int s in data.stars)
            if (s >= 3) threeStarLevels++;

        if (threeStarLevels <= data.threeStarPointsGiven)
            return false;

        data.skillPoints += threeStarLevels - data.threeStarPointsGiven;
        data.threeStarPointsGiven = threeStarLevels;
        return true;
    }

    public static int ThreeStarLevelCount
    {
        get
        {
            int count = 0;
            foreach (int s in Data.stars)
                if (s >= 3) count++;
            return count;
        }
    }

    static ProgressData ReadProgress(string path)
    {
        try
        {
            if (!File.Exists(path))
                return null;

            var progress = new ProgressData { version = 0, stars = null };
            JsonUtility.FromJsonOverwrite(File.ReadAllText(path), progress);
            if (progress.version < 1 || progress.stars == null)
                throw new InvalidDataException("missing version or stars");
            return progress;
        }
        catch (Exception e)
        {
            Debug.LogWarning("could not read " + path + ": " + e.Message);
            return null;
        }
    }

    public static bool Save()
    {
        try
        {
            Data.Normalize(LevelCount);
            string json = JsonUtility.ToJson(Data, true);

            string path = FilePath;
            Directory.CreateDirectory(Application.persistentDataPath);
            // Keep the legacy .tmp available for recovery until the new save is committed.
            string tmp = path + ".writing";
            File.WriteAllText(tmp, json);
            if (File.Exists(path))
            {
                // A corrupt main file must not replace the last good backup.
                File.Replace(tmp, path, primaryIsValid ? path + ".bak" : null);
            }
            else
                File.Move(tmp, path);

            primaryIsValid = true;
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("save failed: " + e.Message);
            return false;
        }
    }

    internal static bool HasEncountered(int level, int slot) =>
        (Data.encounteredEnemies & EncounterBit(level, slot)) != 0;

    internal static void RecordEncounter(int level, int slot)
    {
        int bit = EncounterBit(level, slot);
        ProgressData progress = Data;
        if (bit == 0 || (progress.encounteredEnemies & bit) != 0)
            return;

        progress.encounteredEnemies |= bit;
        Save();
    }

    private static int EncounterBit(int level, int slot) =>
        level >= 1 && level <= LevelCount && slot >= 0 && slot < 6
            ? 1 << ((level - 1) * 6 + slot) : 0;

    public static void ResetProgress()
    {
        if (data == null)
            Load();
        data = new ProgressData();
        data.Normalize(LevelCount);
        Save();
    }

    // level starts at 1
    public static bool IsUnlocked(int level)
    {
        return level >= 1 && level <= Data.highestUnlockedLevel;
    }

    public static int GetStars(int level)
    {
        if (level < 1 || level > LevelCount) return 0;
        return Data.stars[level - 1];
    }

    public static bool IsCompleted(int level)
    {
        return GetStars(level) > 0;
    }

    // after victory: keep best stars, unlock next level, add xp
    public static bool CompleteLevel(int level, int stars, int xpReward)
    {
        if (level < 1 || level > LevelCount)
        {
            Debug.LogWarning("CompleteLevel: wrong level " + level);
            return false;
        }

        stars = Mathf.Clamp(stars, 1, 3);
        Data.stars[level - 1] = Mathf.Max(Data.stars[level - 1], stars);

        if (level < LevelCount && Data.highestUnlockedLevel < level + 1)
            Data.highestUnlockedLevel = level + 1;

        AddXp(xpReward);
        GrantThreeStarPoints();
        return Save();
    }

    // adds xp, every XpPerPlayerLevel xp gives skill points
    public static void AddXp(int amount)
    {
        if (amount <= 0) return;

        int levelBefore = Data.totalXp / XpPerPlayerLevel;
        Data.totalXp += amount;
        int levelAfter = Data.totalXp / XpPerPlayerLevel;

        if (levelAfter > levelBefore)
            Data.skillPoints += (levelAfter - levelBefore) * SkillPointsPerPlayerLevel;
    }

    // xp inside current player level, e.g. 200 of 1000
    public static int XpInCurrentLevel => Data.totalXp % XpPerPlayerLevel;

    // stars from tower hp left
    public static int StarsForHealth(float currentHp, float maxHp)
    {
        if (maxHp <= 0f) return 1;
        float ratio = currentHp / maxHp;
        if (ratio >= 0.75f) return 3;
        if (ratio >= 0.4f) return 2;
        return 1;
    }
}
