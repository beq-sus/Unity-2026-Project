using UnityEngine;

// Five level configurations share the same Game.unity scene.
// LevelSelectManager already sets LevelSession.SelectedLevel before loading Game.
//
// Every level has the same shape (EnemySpawner: five waves with a shorter opener, coins start at 0).
// What changes per level is how hard it is: spawn speed, enemy mix and how fast
// enemies grow stronger from wave to wave.
public sealed class LevelConfig
{
    public readonly int levelNumber;
    public readonly int xpReward;

    // Seconds between two spawns inside a wave.
    public readonly float spawnInterval;

    // Wave 1 odds for Mushroom Sprout / Thorn Wolf pack (%). The rest is Mossback Golem.
    // Later waves shift a little towards wolves and golems.
    public readonly float normalChance;
    public readonly float fastChance;

    // Per-wave growth (0.2 = +20% per wave, compounding).
    public readonly float healthPerWave;
    public readonly float damagePerWave;

    // HP of this level's boss after the last wave.
    public readonly int bossHealth;

    private LevelConfig(
        int levelNumber, int xpReward, float spawnInterval,
        float normalChance, float fastChance,
        float healthPerWave, float damagePerWave, int bossHealth)
    {
        this.levelNumber = levelNumber;
        this.xpReward = xpReward;
        this.spawnInterval = spawnInterval;
        this.normalChance = normalChance;
        this.fastChance = fastChance;
        this.healthPerWave = healthPerWave;
        this.damagePerWave = damagePerWave;
        this.bossHealth = bossHealth;
    }

    public static LevelConfig ForLevel(int selectedLevel)
    {
        //                         level  xp  spawn  sprout wolf  hp/wave dmg/wave boss HP
        switch (Mathf.Clamp(selectedLevel, 1, SaveManager.LevelCount))
        {
            case 1:
                return new LevelConfig(1, 200, 1.45f, 65f, 30f, 0.13f, 0.07f, 850);
            case 2:
                return new LevelConfig(2, 300, 1.35f, 55f, 33f, 0.15f, 0.08f, 1100);
            case 3:
                return new LevelConfig(3, 400, 1.25f, 48f, 35f, 0.17f, 0.09f, 1450);
            case 4:
                return new LevelConfig(4, 500, 1.16f, 40f, 37f, 0.18f, 0.10f, 1700);
            default:
                return new LevelConfig(5, 600, 1.08f, 32f, 38f, 0.20f, 0.11f, 2000);
        }
    }
}
