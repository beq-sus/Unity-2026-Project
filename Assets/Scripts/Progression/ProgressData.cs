using System;

// everything saved between sessions, stored as json (JsonUtility)
[Serializable]
public class ProgressData
{
    public int version = 1;

    // furthest unlocked level, level 1 is always open
    public int highestUnlockedLevel = 1;

    // stars per level, stars[0] = level 1, 0 = not finished
    public int[] stars = new int[0];

    // total xp
    public int totalXp = 0;

    // skill tree points
    public int skillPoints = 0;

    // learned skills, 1 = learned
    public int[] learnedSkills = new int[0];

    // 3 star levels already paid
    public int threeStarPointsGiven = 0;

    // Six encounter slots per biome: five wave enemies and the boss.
    public int encounteredEnemies = 0;

    public void Normalize(int levelCount)
    {
        if (stars == null || stars.Length != levelCount)
        {
            int[] fixedStars = new int[levelCount];
            if (stars != null)
                Array.Copy(stars, fixedStars, Math.Min(stars.Length, levelCount));
            stars = fixedStars;
        }

        for (int i = 0; i < stars.Length; i++)
            stars[i] = Math.Max(0, Math.Min(3, stars[i]));

        highestUnlockedLevel = Math.Max(1, Math.Min(levelCount, highestUnlockedLevel));
        totalXp = Math.Max(0, totalXp);
        skillPoints = Math.Max(0, skillPoints);

        int skillCount = Enum.GetValues(typeof(SkillId)).Length;
        if (learnedSkills == null || learnedSkills.Length != skillCount)
        {
            int[] fixedSkills = new int[skillCount];
            if (learnedSkills != null)
                Array.Copy(learnedSkills, fixedSkills, Math.Min(learnedSkills.Length, skillCount));
            learnedSkills = fixedSkills;
        }
        threeStarPointsGiven = Math.Max(0, threeStarPointsGiven);
        encounteredEnemies &= 0x3FFFFFFF;
    }
}
