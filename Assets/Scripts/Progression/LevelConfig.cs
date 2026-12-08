using UnityEngine;

// Five level configurations share the same Game.unity scene.
// LevelSelectManager already sets LevelSession.SelectedLevel before loading Game.
public sealed class LevelConfig
{
    public readonly int levelNumber;
    public readonly int waveCount;
    public readonly int firstWaveEnemies;
    public readonly int extraEnemiesPerWave;
    public readonly float spawnInterval;
    public readonly float timeBetweenWaves;
    public readonly int startingCoins;
    public readonly int xpReward;
    public readonly float normalChance;
    public readonly float fastChance;

    private LevelConfig(
        int levelNumber, int waveCount, int firstWaveEnemies,
        int extraEnemiesPerWave, float spawnInterval,
        float timeBetweenWaves, int startingCoins, int xpReward,
        float normalChance, float fastChance)
    {
        this.levelNumber = levelNumber;
        this.waveCount = waveCount;
        this.firstWaveEnemies = firstWaveEnemies;
        this.extraEnemiesPerWave = extraEnemiesPerWave;
        this.spawnInterval = spawnInterval;
        this.timeBetweenWaves = timeBetweenWaves;
        this.startingCoins = startingCoins;
        this.xpReward = xpReward;
        this.normalChance = normalChance;
        this.fastChance = fastChance;
    }

    public int TotalEnemies
    {
        get
        {
            return waveCount * firstWaveEnemies +
                   extraEnemiesPerWave * waveCount * (waveCount - 1) / 2;
        }
    }

    public static LevelConfig ForLevel(int selectedLevel)
    {
        switch (Mathf.Clamp(selectedLevel, 1, SaveManager.LevelCount))
        {
            case 1:
                return new LevelConfig(1, 3, 6, 2, 4.0f, 3f, 1000, 200, 65f, 30f);
            case 2:
                return new LevelConfig(2, 3, 7, 2, 3.7f, 3f, 1000, 300, 55f, 35f);
            case 3:
                return new LevelConfig(3, 3, 8, 2, 3.4f, 3f, 1000, 400, 45f, 40f);
            case 4:
                return new LevelConfig(4, 4, 8, 2, 3.2f, 3f, 1000, 500, 40f, 35f);
            default:
                return new LevelConfig(5, 4, 9, 3, 3.0f, 3f, 1000, 600, 30f, 35f);
        }
    }
}
