using UnityEngine;

public enum Biome { Forest, Mountain, Sea, Storm, Volcano }

// level settings, one asset per level in Resources/Levels (Level1 ... Level5)
// edit numbers in the inspector
[CreateAssetMenu(menuName = "Doomspire/Level Config", fileName = "Level")]
public class LevelConfig : ScriptableObject
{
    public int levelNumber = 1;
    public Biome biome = Biome.Forest;
    public int xpReward = 200;

    [Header("spawn")]
    [Tooltip("seconds between spawns")]
    public float spawnInterval = 1.45f;
    [Tooltip("% chance of mushroom sprout in wave 1")]
    public float normalChance = 65f;
    [Tooltip("% chance of thorn wolf pack in wave 1, rest is golem")]
    public float fastChance = 30f;

    [Header("difficulty")]
    [Tooltip("enemy hp growth per wave (0.2 = +20%)")]
    public float healthPerWave = 0.13f;
    [Tooltip("enemy damage growth per wave")]
    public float damagePerWave = 0.07f;
    public int bossHealth = 850;

    public static LevelConfig ForLevel(int level)
    {
        level = Mathf.Clamp(level, 1, SaveManager.LevelCount);
        LevelConfig config = Resources.Load<LevelConfig>("Levels/Level" + level);
        if (config != null)
            return config;

        // asset missing: use defaults so the game still runs
        Debug.LogWarning("LevelConfig: Resources/Levels/Level" + level + " not found, using defaults");
        config = CreateInstance<LevelConfig>();
        config.levelNumber = level;
        return config;
    }
}
