using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public partial class EnemySpawner : MonoBehaviour
{
    [Header("Enemy Prefabs")]
    public GameObject[] enemyPrefabs;

    [Header("Packs (enemies with ThornWolf)")]
    public int minPackSize = 3;
    public int maxPackSize = 5;

    [Tooltip("Coins per kill grow by this much per wave, so upgrades keep up.")]
    public float rewardPerWave = 0.15f;

    [Header("Boss (after the last wave)")]
    [Tooltip("Rotroot Ancient. Leave empty to win right after the last wave.")]
    public GameObject bossPrefab;
    [Tooltip("Where the boss walks in from (left or right edge).")]
    public float bossSpawnDistance = 6.5f;

    [Header("Start Countdown")]
    [Tooltip("Seconds counted down (3 = \"3, 2, 1, GO!\") before wave 1. 0 = start at once.")]
    public int startCountdown = 3;

    [Header("UI")]
    public TMP_Text waveText;

    // Multipliers for the current wave (1 in wave 1).
    public static float HealthMultiplier { get; private set; } = 1f;
    public static float DamageMultiplier { get; private set; } = 1f;
    public static float RewardMultiplier { get; private set; } = 1f;

    // Wave that is running right now (1-based). 0 before the first wave.
    public static int CurrentWave { get; private set; }

    private int previousEnemyType = -1;
    private int typesToIntroduce;

    // Selected level (LevelSelect): spawn speed, enemy mix and per-wave growth.
    private LevelConfig levelConfig;
    private MountainBiome mountain;
    private SeaBiome sea;
    private ElementalBiome elemental;
    private EnemyHealth activeBoss;
    private MountainBiome waveMountain;
    private SeaBiome waveSea;
    private ElementalBiome waveStorm;
    private ElementalBiome waveVolcano;
    internal int WaveCount => levelConfig != null ? Mathf.Max(1, levelConfig.enemiesByWave.Length) : 5;
    internal int? BossHealthPercent => activeBoss != null
        ? Mathf.Clamp(Mathf.CeilToInt(activeBoss.HealthFraction * 100f), 0, 100) : null;

    internal void TrackWaveEnemy(GameObject enemy) => waveEnemies.Add(enemy);
    private bool HasBoss => elemental != null || mountain != null || sea != null || (levelConfig.levelNumber == 1 && bossPrefab != null);

    private List<GameObject> waveEnemies =
        new List<GameObject>();

    private bool GameEnded()
    {
        return GameManager.Instance != null &&
               GameManager.Instance.IsGameEnded;
    }

    IEnumerator Start()
    {
        CurrentWave = 0;
        HealthMultiplier = DamageMultiplier = RewardMultiplier = 1f;

        levelConfig = LevelConfig.ForLevel(LevelSession.SelectedLevel);

        if (enemyPrefabs == null || enemyPrefabs.Length != 3)
        {
            Debug.LogError("EnemySpawner: assign Mushroom Sprout, Thorn Wolf and Mossback Golem in this order.");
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

        ApplyArena();

        if (levelConfig.levelNumber == MountainBiome.Level)
        {
            mountain = new MountainBiome(enemyPrefabs[0]);
        }
        else if (levelConfig.levelNumber == SeaBiome.Level)
        {
            sea = new SeaBiome(enemyPrefabs[0]);
        }
        else if (levelConfig.levelNumber == ElementalBiome.StormLevel || levelConfig.levelNumber == ElementalBiome.VolcanoLevel)
        {
            elemental = new ElementalBiome(levelConfig.levelNumber, enemyPrefabs[0], this);
        }

        Debug.Log("LEVEL " + levelConfig.levelNumber + " STARTED - " +
                  WaveCount + " waves.");

        // "3, 2, 1, GO!" before the first wave.
        yield return StartCountdown();

        for (int wave = 1; wave <= WaveCount; wave++)
        {
            if (GameEnded())
                yield break;

            CurrentWave = wave;
            int waveSize = levelConfig.enemiesByWave.Length == 0 ? 1 : Mathf.Max(1, levelConfig.enemiesByWave[wave - 1]);
            float spawnDelay = wave == 1 ? levelConfig.firstWaveInterval : levelConfig.spawnInterval;
            LevelConfig.WaveRoster roster = levelConfig.GetWaveRoster(wave);
            var groups = new List<(LevelConfig.EnemySlot enemy, int count)>();
            int fixedCount = SnapshotFixedEnemies(roster, groups);
            bool fixedWave = fixedCount > 0;
            if (fixedWave)
                waveSize = fixedCount;
            HealthMultiplier = Mathf.Pow(1f + levelConfig.healthPerWave, wave - 1);
            DamageMultiplier = Mathf.Pow(1f + levelConfig.damagePerWave, wave - 1);
            RewardMultiplier = 0.72f * Mathf.Pow(1f + rewardPerWave * 0.6f, wave - 1);

            if (waveText != null)
                waveText.text = "WAVE " + wave + " / " + WaveCount;

            // Each wave displays its own kill target.
            if (GameManager.Instance != null)
                GameManager.Instance.StartWave(waveSize);

            Canvas canvas = waveText != null ? waveText.canvas : FindFirstObjectByType<Canvas>();
            if (!fixedWave)
                yield return EnemyWaveCard.Preview(canvas, levelConfig.levelNumber, wave, GameEnded);
            if (GameEnded())
                yield break;

            Debug.Log("WAVE " + wave + " STARTED!");

            waveEnemies.Clear();
            previousEnemyType = -1;
            typesToIntroduce = fixedWave ? 0 : Mathf.Min(AvailableTypes(wave), waveSize);

            if (fixedWave)
                yield return SpawnFixedWave(groups, waveSize, spawnDelay);
            else
            {
                // A wolf pack fills several places in the wave.
                for (int i = 0; i < waveSize;)
                {
                    if (GameEnded())
                        yield break;

                    i += SpawnNext(wave, waveSize - i);
                    if (i < waveSize)
                        yield return new WaitForSeconds(spawnDelay);
                }
            }

            // The wave ends when every enemy in it is dead (or the tower fell).
            yield return new WaitUntil(
                () => GameEnded() ||
                waveEnemies.TrueForAll(enemy => enemy == null)
            );

            if (GameEnded())
                yield break;

            Debug.Log("WAVE " + wave + " COMPLETED!");

            // Break after every wave; after the last one it's the break before the boss.
            if (wave < WaveCount || HasBoss)
                yield return WaveBreak(wave);
        }

        if (GameEnded())
            yield break;

        if (HasBoss)
        {
            yield return BossFight();
            if (GameEnded())
                yield break;
        }

        if (waveText != null)
            waveText.text = "WAVES CLEARED!";

        Debug.Log("ALL WAVES COMPLETED!");

        // Automatic victory
        if (GameManager.Instance != null)
        {
            GameManager.Instance.WinGame();
        }
    }

    // Spawns one enemy, or a whole pack. Returns how many were spawned.
    private void ApplyArena()
    {
        Texture2D texture = levelConfig.arena;
        if (texture == null)
            return;

        SpriteRenderer background = GameObject.Find("ForestBackground")?.GetComponent<SpriteRenderer>();
        if (background == null || background.sprite == null)
            return;

        float pixelsPerUnit = texture.width / background.sprite.bounds.size.x;
        background.sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), pixelsPerUnit);
    }


    private static int SnapshotFixedEnemies(LevelConfig.WaveRoster roster, List<(LevelConfig.EnemySlot enemy, int count)> groups)
    {
        if (roster == null)
            return 0;

        long count = 0;
        foreach (LevelConfig.EnemyGroup group in roster.groups)
        {
            if (group == null || group.count <= 0)
                continue;
            groups.Add((group.enemy, group.count));
            count += group.count;
        }
        return (int)System.Math.Min(count, int.MaxValue);
    }

    private IEnumerator SpawnFixedWave(List<(LevelConfig.EnemySlot enemy, int count)> groups, int remaining, float delay)
    {
        foreach (var group in groups)
        {
            for (int i = 0; i < group.count && remaining > 0; i++)
            {
                if (GameEnded())
                    yield break;

                SpawnFixedEnemy(group.enemy);
                remaining--;
                if (remaining > 0)
                    yield return new WaitForSeconds(delay);
            }
        }
    }

    private void SpawnFixedEnemy(LevelConfig.EnemySlot choice)
    {
        int index = (int)choice;
        if (index < 5)
        {
            SpawnEnemy(index, 1, false);
            return;
        }

        // Named choices follow the catalog: five biomes with five enemies and one boss each.
        int sourceLevel = (index - 10) / 6 + 1;
        int slot = (index - 10) % 6;
        int encounterSlot = slot;
        switch (choice)
        {
            case LevelConfig.EnemySlot.KrakenTentacle:
                sourceLevel = SeaBiome.Level;
                slot = (int)SeaEnemy.Kind.Tentacle;
                encounterSlot = -1;
                break;
            case LevelConfig.EnemySlot.PowerPylon:
                sourceLevel = ElementalBiome.StormLevel;
                slot = ElementalBiome.PylonSlot;
                encounterSlot = -1;
                break;
            case LevelConfig.EnemySlot.LavaDroplet:
                sourceLevel = ElementalBiome.VolcanoLevel;
                slot = ElementalBiome.DropletSlot;
                encounterSlot = -1;
                break;
        }

        float x = Random.value < 0.5f ? -5f : 5f;
        Vector3 position = new Vector3(x, Random.Range(-2f, 2f), 0f);
        if (choice == LevelConfig.EnemySlot.KrakenTentacle)
            position = new Vector3(Mathf.Sign(x) * 2.35f, -1.45f, 0f);

        GameObject enemy = CreateCatalogEnemy(sourceLevel, slot, encounterSlot, position);
        LevelConfig source = sourceLevel == levelConfig.levelNumber ? levelConfig : LevelConfig.ForLevel(sourceLevel);
        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        if (encounterSlot == 5)
            health.maxHealth = source.bossHealth;
        if (encounterSlot >= 0)
        {
            source.ApplyEnemyStats(enemy, encounterSlot);
            SaveManager.RecordEncounter(sourceLevel, encounterSlot);
        }

        health.countsAsWaveKill = true;
        health.showHealthBar = true;
        health.ApplyWaveScaling(HealthMultiplier, DamageMultiplier, RewardMultiplier);
        waveEnemies.Add(enemy);
    }

    private GameObject CreateCatalogEnemy(int sourceLevel, int slot, int encounterSlot, Vector3 position)
    {
        if (sourceLevel == ElementalBiome.StormLevel)
            return (elemental != null && elemental.IsStorm ? elemental :
                (waveStorm ??= new ElementalBiome(sourceLevel, enemyPrefabs[0], this))).Spawn(slot, position);
        if (sourceLevel == ElementalBiome.VolcanoLevel)
            return (elemental != null && !elemental.IsStorm ? elemental :
                (waveVolcano ??= new ElementalBiome(sourceLevel, enemyPrefabs[0], this))).Spawn(slot, position);
        if (encounterSlot == 3 || encounterSlot == 4)
            return WaveSpecialist.Spawn(sourceLevel, slot, position, enemyPrefabs[0]);
        if (sourceLevel == MountainBiome.Level)
        {
            MountainBiome biome = mountain ?? (waveMountain ??= new MountainBiome(enemyPrefabs[0]));
            return biome.Spawn(slot == 5 ? (int)MountainEnemy.Kind.GraniteTitan : slot, position);
        }
        if (sourceLevel == SeaBiome.Level)
        {
            SeaBiome biome = sea ?? (waveSea ??= new SeaBiome(enemyPrefabs[0]));
            return biome.Spawn(encounterSlot == 5 ? SeaEnemy.Kind.TideKraken : (SeaEnemy.Kind)slot, position);
        }
        return Instantiate(slot == 5 ? bossPrefab : enemyPrefabs[slot], position, Quaternion.identity);
    }


    int SpawnNext(int wave, int remaining)
    {
        int type = typesToIntroduce > 0 ? --typesToIntroduce : ChooseEnemyType(wave);
        return SpawnEnemy(type, remaining, true);
    }

    private int SpawnEnemy(int type, int remaining, bool allowPack)
    {

        float x = Random.value < 0.5f ? -5f : 5f;
        float y = Random.Range(-2f, 2f);
        bool forestPrefab = levelConfig.levelNumber == 1 && type < enemyPrefabs.Length;
        int placesForPack = remaining - typesToIntroduce;
        bool isPack = allowPack && forestPrefab && placesForPack >= minPackSize &&
            enemyPrefabs[type].GetComponent<ThornWolf>() != null;
        previousEnemyType = type;

        if (!isPack)
        {
            GameObject enemy = CreateCatalogEnemy(levelConfig.levelNumber, type, type, new Vector3(x, y, 0f));
            ScaleEnemy(enemy, type);
            waveEnemies.Add(enemy);
            SaveManager.RecordEncounter(levelConfig.levelNumber, type);
            return 1;
        }

        // Pack: 3–5 wolves from the same side, bunched up behind the leader.
        int size = Random.Range(minPackSize, Mathf.Min(maxPackSize, placesForPack) + 1);
        return SpawnPackAt(x, y, size);
    }

    // A wolf pack coming in from x (one side of the screen). Also used by the boss's howl.
    public int SpawnPackAt(float x, float y, int size, bool summoned = false)
    {
        GameObject prefab = enemyPrefabs[1];
        y = Mathf.Clamp(y, -1.5f, 1.5f);
        float outward = Mathf.Sign(x);
        var members = new List<ThornWolf>();

        for (int k = 0; k < size; k++)
        {
            Vector3 position = new Vector3(
                x + outward * (0.55f * k + Random.Range(0f, 0.2f)),
                y + (k % 2 == 0 ? 1f : -1f) * 0.35f * ((k + 1) / 2),
                0f);

            GameObject wolf = Spawn(prefab, position, 1, summoned ? LevelConfig.ForLevel(1) : levelConfig);
            if (summoned && activeBoss == null)
                wolf.GetComponent<EnemyHealth>().countsAsWaveKill = false;
            waveEnemies.Add(wolf);
            ThornWolf member = wolf.GetComponent<ThornWolf>();
            if (member != null)
                members.Add(member);
        }

        ThornWolf.FormPack(members);
        if (size > 0)
            SaveManager.RecordEncounter(summoned ? 1 : levelConfig.levelNumber, 1);
        return size;
    }

    // One enemy of a type (0 Sprout, 1 Wolf, 2 Golem) at a position, as strong as the
    // current wave. Used by the boss to summon helpers.
    public GameObject SpawnMinion(int type, Vector3 position)
    {
        if (enemyPrefabs == null || type < 0 || type >= enemyPrefabs.Length || GameEnded())
            return null;
        GameObject enemy = Spawn(enemyPrefabs[type], position, type, LevelConfig.ForLevel(1));
        if (activeBoss == null)
            enemy.GetComponent<EnemyHealth>().countsAsWaveKill = false;
        waveEnemies.Add(enemy);
        SaveManager.RecordEncounter(1, type);
        return enemy;
    }

    // ---------------------------------------------------------------- boss

    IEnumerator BossFight()
    {
        Debug.Log("BOSS FIGHT!");
        waveEnemies.Clear();

        if (waveText != null)
            waveText.text = "BOSS FIGHT";
        if (GameManager.Instance != null)
            GameManager.Instance.StartBossFight();

        // Red "BOSS INCOMING" warning that pulses twice.
        TMP_Text label = CreateOverlay(190f, out Image dim);
        if (label != null)
        {
            dim.color = new Color(0.45f, 0.02f, 0.04f, 0.45f);
            label.text = "BOSS\nINCOMING!";
            label.color = new Color(1f, 0.35f, 0.25f);
            yield return Pop(label, 1.2f, null);
            label.alpha = 1f;
            yield return Pop(label, 1.4f, dim);
            Destroy(dim.gameObject);
        }

        if (GameEnded())
            yield break;

        // The boss walks in from one side.
        float side = Random.value < 0.5f ? -1f : 1f;
        Vector3 entrance = new Vector3(side * bossSpawnDistance, -0.3f, 0f);
        GameObject boss = CreateCatalogEnemy(levelConfig.levelNumber, 5, 5, entrance);
        EnemyHealth health = boss.GetComponent<EnemyHealth>();
        activeBoss = health;
        SaveManager.RecordEncounter(levelConfig.levelNumber, 5);
        if (health != null)
        {
            // HP comes from the level; damage to the tower grows like the last wave's.
            health.maxHealth = levelConfig.bossHealth;
            levelConfig.ApplyEnemyStats(boss, 5);
            EnemyAttack attack = boss.GetComponent<EnemyAttack>();
            if (attack != null)
                attack.damage *= DamageMultiplier;
        }

        RotrootBoss rotroot = boss.GetComponent<RotrootBoss>();
        Canvas canvas = waveText != null ? waveText.canvas : FindFirstObjectByType<Canvas>();
        if (rotroot != null && canvas != null)
            BossHealthBar.Create(rotroot, canvas, waveText != null ? waveText.font : null);
        else if (mountain != null && health != null && canvas != null)
            BossHealthBar.CreateTitan(health, boss.GetComponent<MountainEnemy>(), canvas,
                waveText != null ? waveText.font : null);
        else if (sea != null && health != null && canvas != null)
            BossHealthBar.CreateKraken(health, boss.GetComponent<SeaEnemy>(), canvas,
                waveText != null ? waveText.font : null);
        else if (elemental != null && health != null && canvas != null)
            BossHealthBar.CreateElemental(health, boss.GetComponent<ElementalEnemy>(), canvas,
                waveText != null ? waveText.font : null);

        yield return new WaitUntil(() => GameEnded() || boss == null);
        if (GameEnded())
            yield break;

        Debug.Log("BOSS DEFEATED!");

        // Its helpers flee into the forest.
        foreach (GameObject minion in waveEnemies)
        {
            if (minion != null)
                Destroy(minion);
        }

        TMP_Text win = CreateOverlay(170f, out Image winDim);
        if (win != null)
        {
            winDim.color = new Color(0.05f, 0.02f, 0.08f, 0.3f);
            string defeatedBoss = elemental != null ? elemental.Name(ElementalBiome.BossSlot)
                : sea != null ? "TIDE KRAKEN" : mountain != null ? "GRANITE TITAN" : "ROTROOT";
            win.text = defeatedBoss + "\nFALLS!";
            win.color = Gold;
            yield return Pop(win, 1.8f, winDim);
            Destroy(winDim.gameObject);
        }
    }

    // Instantiates an enemy and makes it as strong as the current wave.
    GameObject Spawn(GameObject prefab, Vector3 position, int slot, LevelConfig source = null)
    {
        GameObject enemy = Instantiate(prefab, position, Quaternion.identity);
        ScaleEnemy(enemy, slot, source);
        return enemy;
    }

    private void ScaleEnemy(GameObject enemy, int slot, LevelConfig source = null)
    {
        (source ?? levelConfig).ApplyEnemyStats(enemy, slot);
        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        if (health != null)
            health.ApplyWaveScaling(HealthMultiplier, DamageMultiplier, RewardMultiplier);
    }

    private static int AvailableTypes(int wave) => Mathf.Clamp(wave, 1, 5);

    int ChooseEnemyType(int wave)
    {
        int available = AvailableTypes(wave);
        if (available == 1)
            return 0;

        float ramp = (wave - 1) * 4f;
        float normalChance = Mathf.Max(15f, levelConfig.normalChance - ramp);
        float fastChance = available >= 2 ? levelConfig.fastChance + ramp * 0.4f : 0f;
        float heavyChance = available >= 3 && previousEnemyType != 2
            ? Mathf.Max(8f, 100f - normalChance - fastChance) : 0f;
        float guardChance = available >= 4 ? levelConfig.guardWeight : 0f;
        float specialistChance = available >= 5 ? levelConfig.specialistWeight : 0f;
        float roll = Random.value * (normalChance + fastChance + heavyChance + guardChance + specialistChance);
        if (roll < normalChance)
            return 0;
        roll -= normalChance;
        if (roll < fastChance || available == 2)
            return 1;
        roll -= fastChance;
        if (roll < heavyChance || available == 3)
            return heavyChance > 0f ? 2 : 1;
        roll -= heavyChance;
        return roll < guardChance || available == 4 ? 3 : 4;
    }
}
