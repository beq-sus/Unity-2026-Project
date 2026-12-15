using UnityEngine;

// Bonuses bought in the upgrade panel for the current level.
// UpgradeShop resets them when the Game scene starts and sets them again after every purchase.
// Gameplay code only reads them.
public static class PlayerStats
{
    public const float DefaultCritMultiplier = 2f;

    // Added to every enemy's clickDamage.
    public static int BonusClickDamage = 0;

    // 0..1 chance that a click is a critical hit.
    public static float CritChance = 0f;

    // Critical hits deal damage × this.
    public static float CritMultiplier = DefaultCritMultiplier;

    // Coins from kills are multiplied by this.
    public static float CoinMultiplier = 1f;

    // 0..1 share of enemy damage the tower ignores.
    public static float TowerArmor = 0f;

    // Biome upgrades (0..1 strength each).
    public static float ArmorPiercing = 0f;
    public static float StoneGuard = 0f;
    public static float HarpoonPower = 0f;
    public static float AnchorNetSlow = 0f;
    public static float GroundRod = 0f;
    public static float ChainDamage = 0f;
    public static float CoolingPower = 0f;
    public static float HeatScreen = 0f;

    public static void Reset()
    {
        BonusClickDamage = 0;
        CritChance = 0f;
        CritMultiplier = DefaultCritMultiplier;
        CoinMultiplier = 1f;
        TowerArmor = 0f;
        ArmorPiercing = 0f;
        StoneGuard = 0f;
        HarpoonPower = 0f;
        AnchorNetSlow = 0f;
        GroundRod = 0f;
        ChainDamage = 0f;
        CoolingPower = 0f;
        HeatScreen = 0f;

        // Skill tree bonuses are added on top.
        SkillTree.ApplyToPlayerStats();
    }

    // true when this click is a critical hit.
    public static bool RollCrit()
    {
        if (CritChance <= 0f)
        {
            return false;
        }
        return Random.value < CritChance;
    }

    // Click damage with the damage upgrade (and the crit bonus when crit is true).
    public static int GetClickDamage(int baseDamage, bool crit)
    {
        int damage = baseDamage + BonusClickDamage;
        if (crit)
        {
            damage = Mathf.RoundToInt(damage * CritMultiplier);
        }
        return damage;
    }

    public static int ApplyCoinBonus(int reward)
    {
        return Mathf.RoundToInt(reward * CoinMultiplier);
    }

    public static float ApplyArmor(float damage)
    {
        return damage * (1f - Mathf.Clamp01(TowerArmor));
    }
}
