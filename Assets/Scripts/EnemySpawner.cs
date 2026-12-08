using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class EnemySpawner : MonoBehaviour
{
    [Header("Enemy Prefabs (Normal / Fast / Tank)")]
    public GameObject[] enemyPrefabs;

    [Header("Wave Settings (overridden by selected level at runtime)")]
    public int waveCount = 3;
    public int firstWaveEnemies = 6;
    public int extraEnemiesPerWave = 2;
    public float spawnInterval = 4f;
    public float timeBetweenWaves = 3f;

    [Header("UI")]
    public TMP_Text waveText;

    private int previousEnemyType = -1;
    private LevelConfig levelConfig;
    private readonly List<GameObject> waveEnemies = new List<GameObject>();

    private bool GameEnded()
    {
        return GameManager.Instance != null && GameManager.Instance.IsGameEnded;
    }

    private IEnumerator Start()
    {
        levelConfig = LevelConfig.ForLevel(LevelSession.SelectedLevel);

        // Ignore old test values serialized in Game.unity (1 wave / 1 enemy).
        waveCount = levelConfig.waveCount;
        firstWaveEnemies = levelConfig.firstWaveEnemies;
        extraEnemiesPerWave = levelConfig.extraEnemiesPerWave;
        spawnInterval = levelConfig.spawnInterval;
        timeBetweenWaves = levelConfig.timeBetweenWaves;

        if (enemyPrefabs == null || enemyPrefabs.Length != 3)
        {
            Debug.LogError("EnemySpawner: assign Normal, Fast and Tank in this order.");
            yield break;
        }

        foreach (GameObject prefab in enemyPrefabs)
        {
            if (prefab == null)
            {
                Debug.LogError("EnemySpawner: missing enemy prefab.");
                yield break;
            }
        }

        Debug.Log("LEVEL " + levelConfig.levelNumber + " STARTED - " +
                  levelConfig.TotalEnemies + " enemies in " + waveCount + " waves.");

        for (int wave = 1; wave <= waveCount; wave++)
        {
            if (GameEnded())
                yield break;

            if (waveText != null)
                waveText.text = "WAVE " + wave + " / " + waveCount;

            waveEnemies.Clear();
            previousEnemyType = -1;

            int enemyCount = firstWaveEnemies + (wave - 1) * extraEnemiesPerWave;
            Debug.Log("LEVEL " + levelConfig.levelNumber +
                      " - WAVE " + wave + " STARTED (" + enemyCount + " enemies)");

            for (int i = 0; i < enemyCount; i++)
            {
                if (GameEnded())
                    yield break;

                SpawnEnemy(wave, i);

                if (i < enemyCount - 1)
                    yield return new WaitForSeconds(spawnInterval);
            }

            yield return new WaitUntil(() =>
                GameEnded() || waveEnemies.TrueForAll(enemy => enemy == null));

            if (GameEnded())
                yield break;

            Debug.Log("WAVE " + wave + " COMPLETED!");

            if (wave < waveCount)
                yield return new WaitForSeconds(timeBetweenWaves);
        }

        if (GameEnded())
            yield break;

        if (waveText != null)
            waveText.text = "WAVES CLEARED!";

        Debug.Log("ALL WAVES COMPLETED!");

        if (GameManager.Instance != null)
            GameManager.Instance.WinGame();
    }

    private void SpawnEnemy(int wave, int index)
    {
        int type = ChooseEnemyType(wave, index);
        GameObject prefab = enemyPrefabs[type];

        float x = Random.value < 0.5f ? -5f : 5f;
        float y = Random.Range(-2f, 2f);
        Vector3 spawnPosition = new Vector3(x, y, 0f);

        GameObject enemy = Instantiate(prefab, spawnPosition, Quaternion.identity);
        waveEnemies.Add(enemy);
        previousEnemyType = type;
    }

    private int ChooseEnemyType(int wave, int index)
    {
        if (index == 0)
            return 0; // First enemy of each wave is always Normal.

        // Normal decreases a little in later waves; Fast and Tank become more common.
        float ramp = (wave - 1) * 4f;
        float normalChance = Mathf.Max(15f, levelConfig.normalChance - ramp);
        float fastChance = levelConfig.fastChance + ramp * 0.4f;

        if (previousEnemyType == 2) // Never spawn two Tanks consecutively.
        {
            float safeRoll = Random.Range(0f, normalChance + fastChance);
            return safeRoll < normalChance ? 0 : 1;
        }

        float roll = Random.Range(0f, 100f);
        if (roll < normalChance)
            return 0;
        if (roll < normalChance + fastChance)
            return 1;
        return 2;
    }
}
