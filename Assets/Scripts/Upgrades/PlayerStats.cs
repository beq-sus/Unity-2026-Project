using UnityEngine;

// Bonuses bought in the upgrade panel for the current level.
// UpgradeShop resets them when the Game scene starts and recalculates them after every purchase;
// gameplay code only reads them.
public static class PlayerStats
{
    // Added to every enemy's clickDamage.
    public static int BonusClickDamage { get; set; }

    // 0..1 chance that a click is a critical hit.
    public static float CritChance { get; set; }

    // Critical hits deal clickDamage × this.
    public static float CritMultiplier { get; set; } = DefaultCritMultiplier;

    // Coins from kills are multiplied by this.
    public static float CoinMultiplier { get; set; } = 1f;

    // 0..1 share of enemy damage the tower ignores.
    public static float TowerArmor { get; set; }

    public const float DefaultCritMultiplier = 2f;

    public static void Reset()
    {
        BonusClickDamage = 0;
        CritChance = 0f;
        CritMultiplier = DefaultCritMultiplier;
        CoinMultiplier = 1f;
        TowerArmor = 0f;
    }

    // Click damage before spores / golem modifiers. Rolls for a crit.
    public static int RollClickDamage(int baseDamage, out bool crit)
    {
        int damage = baseDamage + BonusClickDamage;
        crit = CritChance > 0f && Random.value < CritChance;
        if (crit)
            damage = Mathf.RoundToInt(damage * CritMultiplier);
        return damage;
    }

    public static int ApplyCoinBonus(int reward) => Mathf.RoundToInt(reward * CoinMultiplier);

    public static float ApplyArmor(float damage) => damage * (1f - Mathf.Clamp01(TowerArmor));
}
