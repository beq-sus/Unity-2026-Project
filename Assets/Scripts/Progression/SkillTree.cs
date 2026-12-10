using UnityEngine;

// skill tree: permanent tower skills, kept between levels
// points: +1 for first 3 stars on a level, +1 per 1000 xp
public enum SkillBranch { Attack, Defense, Gold }

public enum SkillId
{
    // attack
    SharpArrows,
    EagleEye,
    DeadlyBlow,
    // defense
    ThickWalls,
    StoneSkin,
    Fortress,
    // gold
    WarChest,
    LuckyCoin,
    Treasury,
}

public sealed class SkillDefinition
{
    public readonly SkillId id;
    public readonly SkillBranch branch;
    public readonly int tier;        // 0 top, 2 bottom
    public readonly string title;
    public readonly string description;
    public readonly int cost;        // skill points

    public SkillDefinition(SkillId id, SkillBranch branch, int tier, string title, string description, int cost)
    {
        this.id = id;
        this.branch = branch;
        this.tier = tier;
        this.title = title;
        this.description = description;
        this.cost = cost;
    }
}

public static class SkillTree
{
    // balance numbers

    public const int SharpArrowsDamage = 3;        // click damage
    public const float EagleEyeCrit = 0.05f;       // crit chance
    public const float DeadlyBlowCritMult = 0.5f;  // crit x2 -> x2.5

    public const float ThickWallsHealth = 25f;     // tower hp
    public const float StoneSkinArmor = 0.05f;     // armor
    public const float FortressHealth = 50f;       // tower hp

    public const int WarChestCoins = 30;           // start coins
    public const float LuckyCoinBonus = 0.10f;     // coins per kill
    public const int TreasuryCoins = 70;           // start coins

    public static readonly SkillDefinition[] All =
    {
        new SkillDefinition(SkillId.SharpArrows, SkillBranch.Attack, 0, "Sharp Arrows",
            $"+{SharpArrowsDamage} click damage", 1),
        new SkillDefinition(SkillId.EagleEye, SkillBranch.Attack, 1, "Eagle Eye",
            $"+{EagleEyeCrit * 100f:0}% crit chance", 1),
        new SkillDefinition(SkillId.DeadlyBlow, SkillBranch.Attack, 2, "Deadly Blow",
            $"Crits deal +{DeadlyBlowCritMult * 100f:0}% more damage", 2),

        new SkillDefinition(SkillId.ThickWalls, SkillBranch.Defense, 0, "Thick Walls",
            $"+{ThickWallsHealth:0} tower max HP", 1),
        new SkillDefinition(SkillId.StoneSkin, SkillBranch.Defense, 1, "Stone Skin",
            $"Tower ignores {StoneSkinArmor * 100f:0}% of damage", 1),
        new SkillDefinition(SkillId.Fortress, SkillBranch.Defense, 2, "Fortress",
            $"+{FortressHealth:0} tower max HP", 2),

        new SkillDefinition(SkillId.WarChest, SkillBranch.Gold, 0, "War Chest",
            $"Start every level with +{WarChestCoins} coins", 1),
        new SkillDefinition(SkillId.LuckyCoin, SkillBranch.Gold, 1, "Lucky Coin",
            $"+{LuckyCoinBonus * 100f:0}% coins per kill", 1),
        new SkillDefinition(SkillId.Treasury, SkillBranch.Gold, 2, "Treasury",
            $"Start every level with +{TreasuryCoins} more coins", 2),
    };

    public static SkillDefinition Get(SkillId id) => All[(int)id];

    // state

    public static int Points => SaveManager.Data.skillPoints;

    public static bool IsLearned(SkillId id)
    {
        int[] learned = SaveManager.Data.learnedSkills;
        int index = (int)id;
        return learned != null && index < learned.Length && learned[index] > 0;
    }

    // skill above in same branch
    public static SkillDefinition Previous(SkillDefinition skill)
    {
        foreach (SkillDefinition other in All)
            if (other.branch == skill.branch && other.tier == skill.tier - 1)
                return other;
        return null;
    }

    public static bool IsUnlocked(SkillId id)
    {
        SkillDefinition previous = Previous(Get(id));
        return previous == null || IsLearned(previous.id);
    }

    public static bool CanLearn(SkillId id) =>
        !IsLearned(id) && IsUnlocked(id) && Points >= Get(id).cost;

    public static bool Learn(SkillId id)
    {
        if (!CanLearn(id))
            return false;

        ProgressData data = SaveManager.Data;
        data.skillPoints -= Get(id).cost;
        data.learnedSkills[(int)id] = 1;
        return SaveManager.Save();
    }

    // reset skills, give points back
    public static void ResetAll()
    {
        ProgressData data = SaveManager.Data;
        for (int i = 0; i < All.Length; i++)
        {
            if (IsLearned(All[i].id))
            {
                data.skillPoints += All[i].cost;
                data.learnedSkills[i] = 0;
            }
        }
        SaveManager.Save();
    }

    // battle bonuses

    // called from PlayerStats.Reset
    public static void ApplyToPlayerStats()
    {
        if (IsLearned(SkillId.SharpArrows)) PlayerStats.BonusClickDamage += SharpArrowsDamage;
        if (IsLearned(SkillId.EagleEye)) PlayerStats.CritChance += EagleEyeCrit;
        if (IsLearned(SkillId.DeadlyBlow)) PlayerStats.CritMultiplier += DeadlyBlowCritMult;
        if (IsLearned(SkillId.StoneSkin)) PlayerStats.TowerArmor += StoneSkinArmor;
        if (IsLearned(SkillId.LuckyCoin)) PlayerStats.CoinMultiplier += LuckyCoinBonus;
    }

    // used in TowerHealth
    public static float BonusTowerHealth =>
        (IsLearned(SkillId.ThickWalls) ? ThickWallsHealth : 0f) +
        (IsLearned(SkillId.Fortress) ? FortressHealth : 0f);

    // used in GameManager
    public static int BonusStartingCoins =>
        (IsLearned(SkillId.WarChest) ? WarChestCoins : 0) +
        (IsLearned(SkillId.Treasury) ? TreasuryCoins : 0);
}
