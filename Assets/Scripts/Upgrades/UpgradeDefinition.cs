using UnityEngine;

public enum UpgradeType
{
    Damage,       // +value click damage per level
    CritChance,   // +value crit chance per level (0.05 = 5%)
    CritDamage,   // +value crit multiplier per level (0.5 = ×2 → ×2.5)
    TowerHealth,  // +value tower max HP per level (also heals that much)
    Armor,        // +value share of enemy damage ignored per level (0.08 = 8%)
    Repair,       // heals the tower by value (can be bought again and again)
    GoldBonus,    // +value coins per kill per level (0.15 = +15%)
    PiercingBallista,
    StoneGuard,
    Harpoon,
    AnchorNet,
    GroundRod,
    ChainCoil,
    CoolingCannon,
    HeatScreen,
}

// One row of the upgrade panel. Edit these on the UpgradeShop component in the Game scene.
[System.Serializable]
public class UpgradeDefinition
{
    public UpgradeType type;
    public string displayName = "Upgrade";
    public Sprite icon;

    [Tooltip("Price of the first level.")]
    public int baseCost = 20;

    [Tooltip("Each level costs this many times more than the previous one.")]
    public float costMultiplier = 1.5f;

    [Tooltip("0 = no limit (e.g. Repair).")]
    public int maxLevel = 10;

    [Tooltip("What one level adds — see UpgradeType for the unit.")]
    public float valuePerLevel = 5f;

    // Price to buy the next level when "level" levels are already bought.
    public int CostForLevel(int level)
    {
        return Mathf.RoundToInt(baseCost * Mathf.Pow(costMultiplier, level));
    }

    // true when no more levels can be bought.
    public bool IsMaxed(int level)
    {
        return maxLevel > 0 && level >= maxLevel;
    }
}
