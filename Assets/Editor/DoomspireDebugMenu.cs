using UnityEditor;
using UnityEngine;

// Cheats for testing, in the menu Tools > Doomspire > Debug.
// They change the save file (progress.json), so they work in and out of Play Mode.
// In Play Mode, open the level select screen again to see the change.
// Editing progress.json by hand: do it with Unity's Play Mode stopped.
public static class DoomspireDebugMenu
{
    // ---------------------------------------------------------------- levels

    [MenuItem("Tools/Doomspire/Debug/Unlock All Levels")]
    static void UnlockAllLevels()
    {
        SaveManager.Data.highestUnlockedLevel = SaveManager.LevelCount;
        SaveAndLog("All " + SaveManager.LevelCount + " levels unlocked.");
    }

    [MenuItem("Tools/Doomspire/Debug/Lock Levels (only Level 1 open)")]
    static void LockLevels()
    {
        ProgressData data = SaveManager.Data;
        data.highestUnlockedLevel = 1;
        for (int i = 0; i < data.stars.Length; i++) data.stars[i] = 0;
        data.threeStarPointsGiven = 0;
        SaveAndLog("Levels locked: only Level 1 is open, all stars removed.");
    }

    [MenuItem("Tools/Doomspire/Debug/Give 3 Stars On All Levels")]
    static void ThreeStarsEverywhere()
    {
        ProgressData data = SaveManager.Data;
        data.highestUnlockedLevel = SaveManager.LevelCount;
        for (int i = 0; i < data.stars.Length; i++) data.stars[i] = 3;
        SaveAndLog("All levels unlocked with 3 stars.");
    }

    // ---------------------------------------------------------------- skill tree

    [MenuItem("Tools/Doomspire/Debug/Give 10 Skill Points")]
    static void GiveSkillPoints()
    {
        SaveManager.Data.skillPoints = SaveManager.Data.skillPoints + 10;
        SaveAndLog("+10 skill points.");
    }

    [MenuItem("Tools/Doomspire/Debug/Learn All Skills")]
    static void LearnAllSkills()
    {
        int[] learned = SaveManager.Data.learnedSkills;
        for (int i = 0; i < learned.Length; i++) learned[i] = 1;
        SaveAndLog("All skills learned (no points spent).");
    }

    [MenuItem("Tools/Doomspire/Debug/Forget All Skills (points back)")]
    static void ForgetAllSkills()
    {
        SkillTree.ResetAll(); // also saves
        SaveAndLog("All skills forgotten, their points were given back.");
    }

    // ---------------------------------------------------------------- whole save

    [MenuItem("Tools/Doomspire/Debug/Show Progress In Console")]
    static void ShowProgress()
    {
        ProgressData data = SaveManager.Data;
        string text = "[Debug] Unlocked levels: " + data.highestUnlockedLevel + " / " + SaveManager.LevelCount;
        text = text + "\nStars: " + string.Join(", ", data.stars);
        text = text + "\nXP: " + data.totalXp + "   Skill points: " + data.skillPoints;
        text = text + "\nLearned skills:";
        for (int i = 0; i < SkillTree.All.Length; i++)
        {
            if (SkillTree.IsLearned(SkillTree.All[i].id)) text = text + " " + SkillTree.All[i].title + ",";
        }
        Debug.Log(text);
    }

    [MenuItem("Tools/Doomspire/Debug/Reset All Progress")]
    static void ResetProgress()
    {
        if (!EditorUtility.DisplayDialog("Reset progress",
            "Delete all levels, stars, XP and skills from the save file?", "Reset", "Cancel"))
            return;
        SaveManager.ResetProgress();
        Debug.Log("[Debug] Progress reset to a new game.");
    }

    [MenuItem("Tools/Doomspire/Debug/Open Save File Folder")]
    static void OpenSaveFolder()
    {
        EditorUtility.RevealInFinder(SaveManager.FilePath);
    }

    static void SaveAndLog(string message)
    {
        SaveManager.Save();
        Debug.Log("[Debug] " + message);
    }
}
