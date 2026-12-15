using System;
using UnityEngine;

public enum Biome { Forest, Mountain, Sea, Storm, Volcano }

[CreateAssetMenu(menuName = "Doomspire/Level Settings")]
public sealed class LevelConfig : ScriptableObject
{
    [Header("Level")]
    [HideInInspector] public int levelNumber = 1;
    public Biome biome;
    [Min(1)] public int bossHealth = 850;
    [Tooltip("Background for this level. Empty uses the forest from the Game scene.")]
    public Texture2D arena;
    [Tooltip("Tower artwork for this level. Empty uses the tower from the Game scene.")]
    public Sprite towerArtwork;

    [Header("Waves")]
    [Tooltip("One number per wave. The size of this list is the number of waves.")]
    public int[] enemiesByWave = { 10, 14, 17, 20, 23 };
    [Min(0.05f)] public float spawnInterval = 1.45f;
    [Min(0.05f)] public float firstWaveInterval = 0.70f;
    [Min(0)] public int breakBetweenWaves = 6;
    [Min(0)] public int firstWaveBreak = 5;
    [Min(0)] public float healthPerWave = 0.13f;
    [Min(0)] public float damagePerWave = 0.07f;

    [Tooltip("Optional fixed roster. Leave empty to use the usual weighted spawns.")]
    public WaveRoster[] customWaves = Array.Empty<WaveRoster>();

    [Header("Enemy selection")]
    [Tooltip("Relative weights. One more type becomes available each wave.")]
    [Range(0, 100)] public float normalChance = 65f;
    [Range(0, 100)] public float fastChance = 30f;
    [Min(0)] public float guardWeight = 15f;
    [Min(0)] public float specialistWeight = 14f;

    [Header("Enemy stats")]
    [Tooltip("Matches the order enemies are introduced. Boss is the last item. -1 keeps the base value.")]
    public EnemyStats[] enemies =
    {
        new EnemyStats(), new EnemyStats(), new EnemyStats(),
        new EnemyStats(), new EnemyStats(), new EnemyStats()
    };

    [Header("Biome upgrades")]
    [Tooltip("Replaces a basic shop upgrade on this level.")]
    public BiomeUpgrade[] biomeUpgrades = Array.Empty<BiomeUpgrade>();

    public static LevelConfig ForLevel(int selectedLevel)
    {
        int level = Mathf.Clamp(selectedLevel, 1, SaveManager.LevelCount);
        LevelConfig config = Resources.Load<LevelConfig>("Doomspire/Levels/Level" + level);
        if (config != null)
            return config;

        Debug.LogError("Missing level settings for level " + level);
        config = CreateInstance<LevelConfig>();
        config.levelNumber = level;
        config.biome = (Biome)(level - 1);
        return config;
    }

    public enum EnemySlot
    {
        First = 0, Second, Third, Fourth, Fifth, // Existing level-relative choices.
        MushroomSprout = 10, ThornWolf, MossbackGolem, BrambleBoar, SporeArcher, RotrootAncient,
        Stonecrab, Cliffclimber, Boulderhurler, CrystalSentinel, ScreeRunner, GraniteTitan,
        Shellguard, TideEel, BubbleJelly, ReefTurtle, PearlMender, TideKraken,
        SparkWisp, StormDrone, ThunderGolem, CoilScarab, LightningMage, StormWarden,
        AshImp, LavaSlime, ObsidianGuard, EmberCentipede, EmberSalamander, Magmahorn,
        KrakenTentacle, PowerPylon, LavaDroplet
    }

    [Serializable]
    public class EnemyGroup
    {
        [Tooltip("Power Pylon is a stationary shield object. Choose a combat enemy for an attacker.")]
        public EnemySlot enemy;
        [Min(1)] public int count = 1;
    }

    [Serializable]
    public class WaveRoster
    {
        [Min(1)] public int wave = 1;
        public EnemyGroup[] groups = Array.Empty<EnemyGroup>();
    }

    public WaveRoster GetWaveRoster(int wave)
    {
        foreach (WaveRoster roster in customWaves)
        {
            if (roster != null && roster.wave == wave && roster.groups.Length > 0)
                return roster;
        }
        return null;
    }


    public EnemyStats GetEnemy(int slot)
    {
        return slot >= 0 && slot < enemies.Length ? enemies[slot] : null;
    }

    public void ApplyEnemyStats(GameObject enemy, int slot)
    {
        EnemyStats stats = GetEnemy(slot);
        if (stats == null)
            return;
        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        EnemyMovement movement = enemy.GetComponent<EnemyMovement>();
        EnemyAttack attack = enemy.GetComponent<EnemyAttack>();
        if (health != null)
        {
            if (stats.health > 0) health.maxHealth = stats.health;
            if (stats.coins >= 0) health.rewardCoins = stats.coins;
        }
        if (movement != null && stats.speed >= 0) movement.speed = stats.speed;
        if (attack != null)
        {
            if (stats.damage >= 0) attack.damage = stats.damage;
            if (stats.attackInterval > 0) attack.attackInterval = stats.attackInterval;
            if (stats.attackRange > 0) attack.attackRange = stats.attackRange;
            if (stats.specialCooldown > 0) attack.specialCooldown = stats.specialCooldown;
            if (stats.specialWindup > 0) attack.specialWindup = stats.specialWindup;
            if (stats.specialDuration > 0) attack.specialDuration = stats.specialDuration;
            if (stats.specialAmount >= 0) attack.specialAmount = stats.specialAmount;
        }
    }

    [Serializable]
    public class BiomeUpgrade
    {
        public UpgradeType replaces;
        public UpgradeDefinition upgrade = new UpgradeDefinition();
    }

    [Serializable]
    public class EnemyStats
    {
        public string name;
        [TextArea] public string description;
        public string portraitSheet;
        [Min(-1)] public int health = -1;
        [Min(-1)] public int coins = -1;
        [Min(-1)] public float speed = -1;
        [Min(-1)] public float damage = -1;
        [Min(-1)] public float attackInterval = -1;
        [Min(-1)] public float attackRange = -1;
        [Tooltip("Delay for ranged attacks and special volleys that support this setting.")]
        [Min(-1)] public float specialCooldown = -1;
        [Tooltip("Charge time for ranged attacks that support this setting.")]
        [Min(-1)] public float specialWindup = -1;
        [Tooltip("Length of the Lightning Mage beam in seconds.")]
        [Min(-1)] public float specialDuration = -1;
        [Tooltip("Hit points healed by Pearl Mender or number of Lava Slime droplets.")]
        [Min(-1)] public int specialAmount = -1;
    }
}
