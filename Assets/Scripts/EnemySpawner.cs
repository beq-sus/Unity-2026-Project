using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Runs the level: countdown, the waves of enemies, the breaks between them, then the boss.
// Each wave is a fixed number of kills (the HUD shows "0 / 24" and resets every wave).
public class EnemySpawner : MonoBehaviour
{
    [Header("Enemy Prefabs")]
    public GameObject[] enemyPrefabs;

    [Header("Wave Settings")]
    [Tooltip("Waves in the level. Beating the last one wins.")]
    public int waves = 5;
    [Tooltip("Enemies (kills) in every wave. A wolf pack counts each wolf.")]
    public int enemiesPerWave = 24;
    [Tooltip("Seconds between two spawns inside a wave. Set by the selected level at runtime.")]
    public float secondsBetweenSpawns = 2f;
    [Tooltip("Pause after a wave is cleared (\"NEXT WAVE IN 5\"), time to buy upgrades.")]
    public int breakBetweenWaves = 6;

    [Header("Packs (enemies with ThornWolf)")]
    public int minPackSize = 3;
    public int maxPackSize = 5;

    [Header("Wave Scaling (HP / damage set by the selected level at runtime)")]
    [Tooltip("Enemy HP grows by this much per wave (0.2 = +20%).")]
    public float healthPerWave = 0.2f;
    [Tooltip("Enemy damage to the tower grows by this much per wave.")]
    public float damagePerWave = 0.1f;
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

    // How much stronger enemies are in the current wave (1 in wave 1). Other scripts read these.
    public static float HealthMultiplier = 1f;
    public static float DamageMultiplier = 1f;
    public static float RewardMultiplier = 1f;

    // Wave that is running right now (1 = first wave). 0 before the first wave.
    public static int CurrentWave = 0;

    // Enemy type numbers: 0 Sprout, 1 Wolf, 2 Golem, 3 Guard, 4 Specialist.
    private int previousEnemyType = -1;
    private int typesToIntroduce = 0;

    // Every enemy of the current wave. The wave ends when all of them are destroyed.
    private List<GameObject> waveEnemies = new List<GameObject>();

    // Settings of the selected level, and the biome it is played in.
    // Only one of mountain / sea / elemental is set; all null = forest.
    private LevelConfig levelConfig;
    private MountainBiome mountain;
    private SeaBiome sea;
    private ElementalBiome elemental;
    private EnemyHealth activeBoss;

    private Color gold = new Color(1f, 0.83f, 0.28f);
    private Color goColor = new Color(0.55f, 1f, 0.4f);

    IEnumerator Start()
    {
        CurrentWave = 0;
        HealthMultiplier = 1f;
        DamageMultiplier = 1f;
        RewardMultiplier = 1f;

        ApplyLevelConfig();
        if (!PrefabsReady())
        {
            yield break;
        }
        SetUpBiome();

        Debug.Log("LEVEL " + levelConfig.levelNumber + " STARTED - " + waves + " waves.");

        // "3, 2, 1, GO!" before the first wave.
        yield return StartCoroutine(StartCountdown());

        for (int wave = 1; wave <= waves; wave++)
        {
            if (GameEnded())
            {
                yield break;
            }

            yield return StartCoroutine(PlayWave(wave));

            if (GameEnded())
            {
                yield break;
            }
            Debug.Log("WAVE " + wave + " COMPLETED!");

            // Break after every wave. After the last one it's the break before the boss.
            if (wave < waves || HasBoss())
            {
                yield return StartCoroutine(WaveBreak(wave));
            }
        }

        if (GameEnded())
        {
            yield break;
        }

        if (HasBoss())
        {
            yield return StartCoroutine(BossFight());
            if (GameEnded())
            {
                yield break;
            }
        }

        if (waveText != null)
        {
            waveText.text = "WAVES CLEARED!";
        }
        Debug.Log("ALL WAVES COMPLETED!");

        // Victory!
        if (GameManager.Instance != null)
        {
            GameManager.Instance.WinGame();
        }
    }

    // ---------------------------------------------------------------- one wave

    IEnumerator PlayWave(int wave)
    {
        CurrentWave = wave;

        // Wave 1 has 10 enemies, then 3 more every wave (+1 from wave 2), never more than enemiesPerWave.
        int waveSize = 10 + 3 * (wave - 1);
        if (wave >= 2)
        {
            waveSize = waveSize + 1;
        }
        waveSize = Mathf.Clamp(waveSize, 1, Mathf.Max(1, enemiesPerWave));

        // Wave 1 spawns faster so the player gets going.
        float spawnDelay = secondsBetweenSpawns;
        if (wave == 1)
        {
            spawnDelay = Mathf.Min(secondsBetweenSpawns, 0.70f);
        }

        // Enemies get stronger every wave.
        HealthMultiplier = Mathf.Pow(1f + healthPerWave, wave - 1);
        DamageMultiplier = Mathf.Pow(1f + damagePerWave, wave - 1);
        RewardMultiplier = 0.72f * Mathf.Pow(1f + rewardPerWave * 0.6f, wave - 1);

        if (waveText != null)
        {
            waveText.text = "WAVE " + wave + " / " + waves;
        }

        // Each wave shows its own kill target.
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StartWave(waveSize);
        }

        // Card that shows which enemies are coming.
        yield return StartCoroutine(EnemyWaveCard.Preview(GetCanvas(), levelConfig.levelNumber, wave, GameEnded));
        if (GameEnded())
        {
            yield break;
        }

        Debug.Log("WAVE " + wave + " STARTED!");

        waveEnemies.Clear();
        previousEnemyType = -1;
        typesToIntroduce = Mathf.Min(AvailableTypes(wave), waveSize);

        // A pack takes several places in the wave, so the wave total stays the same.
        int spawned = 0;
        while (spawned < waveSize)
        {
            if (GameEnded())
            {
                yield break;
            }

            spawned = spawned + SpawnNext(wave, waveSize - spawned);

            if (spawned < waveSize)
            {
                yield return new WaitForSeconds(spawnDelay);
            }
        }

        // The wave ends when every enemy in it is dead (or the tower fell).
        while (!GameEnded() && !AllWaveEnemiesDead())
        {
            yield return null;
        }
    }

    bool AllWaveEnemiesDead()
    {
        foreach (GameObject enemy in waveEnemies)
        {
            if (enemy != null)
            {
                return false;
            }
        }
        return true;
    }

    bool GameEnded()
    {
        return GameManager.Instance != null && GameManager.Instance.IsGameEnded;
    }

    bool HasBoss()
    {
        if (elemental != null || mountain != null || sea != null)
        {
            return true;
        }
        return levelConfig.biome == Biome.Forest && bossPrefab != null;
    }

    // Spawn speed and wave growth come from the level asset.
    void ApplyLevelConfig()
    {
        levelConfig = LevelConfig.ForLevel(LevelSession.SelectedLevel);
        secondsBetweenSpawns = levelConfig.spawnInterval;
        healthPerWave = levelConfig.healthPerWave;
        damagePerWave = levelConfig.damagePerWave;
    }

    bool PrefabsReady()
    {
        if (enemyPrefabs == null || enemyPrefabs.Length != 3)
        {
            Debug.LogError("EnemySpawner: assign Mushroom Sprout, Thorn Wolf and Mossback Golem in this order.");
            return false;
        }
        foreach (GameObject prefab in enemyPrefabs)
        {
            if (prefab == null)
            {
                Debug.LogError("EnemySpawner: missing enemy prefab.");
                return false;
            }
        }
        return true;
    }

    // The biome picks the arena and the enemy set (the forest uses the default prefabs).
    void SetUpBiome()
    {
        if (levelConfig.biome == Biome.Mountain)
        {
            mountain = new MountainBiome(enemyPrefabs[0]);
            mountain.ApplyArena();
        }
        else if (levelConfig.biome == Biome.Sea)
        {
            sea = new SeaBiome(enemyPrefabs[0]);
            sea.ApplyArena();
        }
        else if (levelConfig.biome == Biome.Storm)
        {
            elemental = new ElementalBiome(ElementalBiome.StormLevel, enemyPrefabs[0], this);
            elemental.ApplyArena();
        }
        else if (levelConfig.biome == Biome.Volcano)
        {
            elemental = new ElementalBiome(ElementalBiome.VolcanoLevel, enemyPrefabs[0], this);
            elemental.ApplyArena();
        }
    }

    // ---------------------------------------------------------------- spawning

    // Spawns one enemy, or a whole pack. Returns how many were spawned.
    int SpawnNext(int wave, int remaining)
    {
        // The first enemies of a wave show every type once; after that the type is random.
        int type;
        if (typesToIntroduce > 0)
        {
            typesToIntroduce = typesToIntroduce - 1;
            type = typesToIntroduce;
        }
        else
        {
            type = ChooseEnemyType(wave);
        }

        // Left or right edge of the screen.
        float x = 5f;
        if (Random.value < 0.5f)
        {
            x = -5f;
        }
        float y = Random.Range(-2f, 2f);
        Vector3 position = new Vector3(x, y, 0f);

        // Biome enemies and the special types (3, 4) are made by their own scripts.
        if (type >= 3 || mountain != null || sea != null || elemental != null)
        {
            GameObject special;
            if (elemental != null)
            {
                special = elemental.Spawn(type, position);
            }
            else if (type >= 3)
            {
                special = WaveSpecialist.Spawn(levelConfig.levelNumber, type, position, enemyPrefabs[0]);
            }
            else if (sea != null)
            {
                special = sea.Spawn((SeaEnemy.Kind)type, position);
            }
            else
            {
                special = mountain.Spawn(type, position);
            }

            special.GetComponent<EnemyHealth>().ApplyWaveScaling(HealthMultiplier, DamageMultiplier, RewardMultiplier);
            waveEnemies.Add(special);
            SaveManager.RecordEncounter(levelConfig.levelNumber, type);
            previousEnemyType = type;
            return 1;
        }

        // Forest enemy from the prefab list.
        GameObject prefab = enemyPrefabs[type];
        bool isPack = prefab.GetComponent<ThornWolf>() != null;

        // Keep one place for each type still to be introduced; a lone wolf can fill this slot.
        int placesForPack = remaining - typesToIntroduce;
        if (placesForPack < minPackSize)
        {
            isPack = false;
        }

        previousEnemyType = type;

        if (!isPack)
        {
            waveEnemies.Add(Spawn(prefab, position));
            SaveManager.RecordEncounter(levelConfig.levelNumber, type);
            return 1;
        }

        // Pack: 3-5 wolves from the same side, bunched up behind the leader.
        int size = Random.Range(minPackSize, Mathf.Min(maxPackSize, placesForPack) + 1);
        return SpawnPackAt(x, y, size);
    }

    // A wolf pack coming in from x (one side of the screen). Also used by the boss's howl.
    public int SpawnPackAt(float x, float y, int size)
    {
        GameObject prefab = enemyPrefabs[1];
        y = Mathf.Clamp(y, -1.5f, 1.5f);
        float outward = Mathf.Sign(x);
        List<ThornWolf> members = new List<ThornWolf>();

        for (int k = 0; k < size; k++)
        {
            // Each wolf a bit further out, alternating above and below the leader.
            float wolfX = x + outward * (0.55f * k + Random.Range(0f, 0.2f));
            float upOrDown = 1f;
            if (k % 2 != 0)
            {
                upOrDown = -1f;
            }
            float wolfY = y + upOrDown * 0.35f * ((k + 1) / 2);

            GameObject wolf = Spawn(prefab, new Vector3(wolfX, wolfY, 0f));
            waveEnemies.Add(wolf);

            ThornWolf member = wolf.GetComponent<ThornWolf>();
            if (member != null)
            {
                members.Add(member);
            }
        }

        ThornWolf.FormPack(members);
        if (size > 0)
        {
            SaveManager.RecordEncounter(levelConfig.levelNumber, 1);
        }
        return size;
    }

    // One enemy of a type (0 Sprout, 1 Wolf, 2 Golem) at a position, as strong as the
    // current wave. Used by the boss to summon helpers.
    public GameObject SpawnMinion(int type, Vector3 position)
    {
        if (enemyPrefabs == null || type < 0 || type >= enemyPrefabs.Length || GameEnded())
        {
            return null;
        }
        GameObject enemy = Spawn(enemyPrefabs[type], position);
        waveEnemies.Add(enemy);
        SaveManager.RecordEncounter(levelConfig.levelNumber, type);
        return enemy;
    }

    // Adds an enemy that another script spawned (like slime droplets) to the current wave.
    public void TrackWaveEnemy(GameObject enemy)
    {
        waveEnemies.Add(enemy);
    }

    // Instantiates an enemy and makes it as strong as the current wave.
    GameObject Spawn(GameObject prefab, Vector3 position)
    {
        GameObject enemy = Instantiate(prefab, position, Quaternion.identity);
        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        if (health != null)
        {
            health.ApplyWaveScaling(HealthMultiplier, DamageMultiplier, RewardMultiplier);
        }
        return enemy;
    }

    // Wave 1 has 1 enemy type, wave 2 has 2 types ... up to 5.
    int AvailableTypes(int wave)
    {
        return Mathf.Clamp(wave, 1, 5);
    }

    // Random enemy type. Each type has a chance; later waves get more fast and heavy enemies.
    int ChooseEnemyType(int wave)
    {
        int available = AvailableTypes(wave);
        if (available == 1)
        {
            return 0;
        }

        float ramp = (wave - 1) * 4f;
        float normalChance = Mathf.Max(15f, levelConfig.normalChance - ramp);

        float fastChance = 0f;
        if (available >= 2)
        {
            fastChance = levelConfig.fastChance + ramp * 0.4f;
        }

        // Never two golems in a row.
        float heavyChance = 0f;
        if (available >= 3 && previousEnemyType != 2)
        {
            heavyChance = Mathf.Max(8f, 100f - normalChance - fastChance);
        }

        float guardChance = 0f;
        if (available >= 4)
        {
            guardChance = 15f;
        }

        float specialistChance = 0f;
        if (available >= 5)
        {
            specialistChance = 14f;
        }

        float total = normalChance + fastChance + heavyChance + guardChance + specialistChance;
        float roll = Random.value * total;

        if (roll < normalChance)
        {
            return 0;
        }
        roll = roll - normalChance;

        if (roll < fastChance || available == 2)
        {
            return 1;
        }
        roll = roll - fastChance;

        if (roll < heavyChance || available == 3)
        {
            if (heavyChance > 0f)
            {
                return 2;
            }
            return 1;
        }
        roll = roll - heavyChance;

        if (roll < guardChance || available == 4)
        {
            return 3;
        }
        return 4;
    }

    // ---------------------------------------------------------------- boss

    IEnumerator BossFight()
    {
        Debug.Log("BOSS FIGHT!");
        waveEnemies.Clear();

        if (waveText != null)
        {
            waveText.text = "BOSS FIGHT";
        }
        if (GameManager.Instance != null)
        {
            GameManager.Instance.StartBossFight();
        }

        // Red "BOSS INCOMING" warning that pulses twice.
        GameObject warning = CreateOverlay(190f);
        if (warning != null)
        {
            TMP_Text label = warning.GetComponentInChildren<TMP_Text>();
            Image dim = warning.GetComponent<Image>();
            dim.color = new Color(0.45f, 0.02f, 0.04f, 0.45f);
            label.text = "BOSS\nINCOMING!";
            label.color = new Color(1f, 0.35f, 0.25f);
            yield return StartCoroutine(Pop(label, 1.2f, null, null));
            label.alpha = 1f;
            yield return StartCoroutine(Pop(label, 1.4f, dim, null));
            Destroy(warning);
        }

        if (GameEnded())
        {
            yield break;
        }

        // The boss walks in from one side.
        float side = 1f;
        if (Random.value < 0.5f)
        {
            side = -1f;
        }
        Vector3 entrance = new Vector3(side * bossSpawnDistance, -0.3f, 0f);

        GameObject boss;
        string bossName;
        if (elemental != null)
        {
            boss = elemental.Spawn(ElementalBiome.BossSlot, entrance);
            bossName = elemental.Name(ElementalBiome.BossSlot);
        }
        else if (sea != null)
        {
            boss = sea.Spawn(SeaEnemy.Kind.TideKraken, entrance);
            bossName = "TIDE KRAKEN";
        }
        else if (mountain != null)
        {
            boss = mountain.Spawn((int)MountainEnemy.Kind.GraniteTitan, entrance);
            bossName = "GRANITE TITAN";
        }
        else
        {
            boss = Instantiate(bossPrefab, entrance, Quaternion.identity);
            bossName = "ROTROOT";
        }

        EnemyHealth health = boss.GetComponent<EnemyHealth>();
        activeBoss = health;
        SaveManager.RecordEncounter(levelConfig.levelNumber, 5);
        if (health != null)
        {
            // HP comes from the level; damage to the tower grows like the last wave's.
            health.maxHealth = levelConfig.bossHealth;
            EnemyAttack attack = boss.GetComponent<EnemyAttack>();
            if (attack != null)
            {
                attack.damage = attack.damage * DamageMultiplier;
            }
        }

        CreateBossHealthBar(boss, health);

        // Wait until the boss is dead (or the tower fell).
        while (!GameEnded() && boss != null)
        {
            yield return null;
        }
        if (GameEnded())
        {
            yield break;
        }

        Debug.Log("BOSS DEFEATED!");

        // Its helpers run away.
        foreach (GameObject minion in waveEnemies)
        {
            if (minion != null)
            {
                Destroy(minion);
            }
        }

        GameObject victory = CreateOverlay(170f);
        if (victory != null)
        {
            TMP_Text label = victory.GetComponentInChildren<TMP_Text>();
            Image dim = victory.GetComponent<Image>();
            dim.color = new Color(0.05f, 0.02f, 0.08f, 0.3f);
            label.text = bossName + "\nFALLS!";
            label.color = gold;
            yield return StartCoroutine(Pop(label, 1.8f, dim, null));
            Destroy(victory);
        }
    }

    // Each boss has its own health bar style at the bottom of the screen.
    void CreateBossHealthBar(GameObject boss, EnemyHealth health)
    {
        Canvas canvas = GetCanvas();
        if (canvas == null)
        {
            return;
        }

        TMP_FontAsset font = null;
        if (waveText != null)
        {
            font = waveText.font;
        }

        RotrootBoss rotroot = boss.GetComponent<RotrootBoss>();
        if (rotroot != null)
        {
            BossHealthBar.Create(rotroot, canvas, font);
        }
        else if (health == null)
        {
            return;
        }
        else if (mountain != null)
        {
            BossHealthBar.CreateTitan(health, boss.GetComponent<MountainEnemy>(), canvas, font);
        }
        else if (sea != null)
        {
            BossHealthBar.CreateKraken(health, boss.GetComponent<SeaEnemy>(), canvas, font);
        }
        else if (elemental != null)
        {
            BossHealthBar.CreateElemental(health, boss.GetComponent<ElementalEnemy>(), canvas, font);
        }
    }

    // Boss HP left in percent (0-100), for the defeat screen. -1 when there is no boss.
    public int GetBossHealthPercent()
    {
        if (activeBoss == null)
        {
            return -1;
        }
        int percent = Mathf.CeilToInt(activeBoss.GetHealthFraction() * 100f);
        return Mathf.Clamp(percent, 0, 100);
    }

    // ---------------------------------------------------------------- big messages

    // Big "3", "2", "1", "GO!" in the middle of the screen over a dimmed battlefield.
    // Uses scaled time, so it waits while the game is paused (e.g. the upgrade panel is open).
    IEnumerator StartCountdown()
    {
        if (startCountdown <= 0)
        {
            yield break;
        }

        if (waveText != null)
        {
            DoomspireTypography.Apply(waveText, true);
            waveText.text = "GET READY";
        }

        GameObject overlay = CreateOverlay(420f);
        if (overlay == null)
        {
            yield return new WaitForSeconds(startCountdown);
            yield break;
        }
        TMP_Text label = overlay.GetComponentInChildren<TMP_Text>();
        Image dim = overlay.GetComponent<Image>();

        // The digits 3, 2, 1 are pictures side by side in one texture.
        RawImage digitArt = null;
        Texture2D digits = Resources.Load<Texture2D>("Doomspire/CountdownDigits");
        if (digits != null)
        {
            GameObject digitObject = new GameObject("CountdownDigit", typeof(RectTransform));
            digitArt = digitObject.AddComponent<RawImage>();
            digitArt.rectTransform.SetParent(label.transform, false);
            float height = 350f;
            float width = height * digits.width / (3f * digits.height);
            digitArt.rectTransform.sizeDelta = new Vector2(width, height);
            digitArt.texture = digits;
            digitArt.raycastTarget = false;
        }

        for (int n = startCountdown; n >= 0; n--)
        {
            bool go = n == 0;
            bool showDigit = digitArt != null && n >= 1 && n <= 3;

            if (digitArt != null)
            {
                digitArt.gameObject.SetActive(showDigit);
            }

            if (showDigit)
            {
                // Show only the third of the texture with this digit.
                digitArt.uvRect = new Rect((3 - n) / 3f, 0f, 1f / 3f, 1f);
                label.text = "";
            }
            else if (go)
            {
                label.text = "GO!";
            }
            else
            {
                label.text = n.ToString();
            }

            if (go)
            {
                label.color = goColor;
                // The battlefield brightens as "GO!" appears.
                yield return StartCoroutine(Pop(label, 0.7f, dim, null));
            }
            else if (showDigit)
            {
                label.color = gold;
                yield return StartCoroutine(Pop(label, 1f, null, digitArt));
            }
            else
            {
                label.color = gold;
                yield return StartCoroutine(Pop(label, 1f, null, null));
            }

            if (GameEnded())
            {
                break;
            }
        }

        Destroy(overlay);
    }

    // Short countdown between waves, time to buy upgrades.
    IEnumerator WaveBreak(int wave)
    {
        if (waveText != null)
        {
            waveText.text = "WAVE " + wave + " CLEARED!";
        }

        GameObject overlay = CreateOverlay(170f);
        if (overlay != null)
        {
            TMP_Text label = overlay.GetComponentInChildren<TMP_Text>();
            label.text = "WAVE " + wave + "\nCLEARED!";
            label.color = goColor;
            // Runs on its own while the countdown below goes on.
            StartCoroutine(ShowThenRemove(overlay, 1.8f));
        }

        int breakSeconds = breakBetweenWaves;
        if (wave == 1)
        {
            breakSeconds = Mathf.Min(5, breakBetweenWaves);
        }

        for (int s = breakSeconds; s > 0; s--)
        {
            if (GameEnded())
            {
                yield break;
            }

            // The first 2 seconds still show "WAVE X CLEARED!".
            if (waveText != null && s <= breakSeconds - 2)
            {
                if (wave >= waves)
                {
                    waveText.text = "BOSS IN " + s;
                }
                else
                {
                    waveText.text = "NEXT WAVE IN " + s;
                }
            }
            yield return new WaitForSeconds(1f);
        }
    }

    IEnumerator ShowThenRemove(GameObject overlay, float duration)
    {
        TMP_Text label = overlay.GetComponentInChildren<TMP_Text>();
        Image dim = overlay.GetComponent<Image>();
        yield return StartCoroutine(Pop(label, duration, dim, null));
        if (overlay != null)
        {
            Destroy(overlay);
        }
    }

    // Pops the text in big, settles, then fades it out at the end.
    // If dim is not null, the dark backdrop fades out with it.
    // If artwork is not null (countdown digit picture), it fades with the text.
    IEnumerator Pop(TMP_Text label, float duration, Image dim, RawImage artwork)
    {
        float dimAlpha = 0f;
        if (dim != null)
        {
            dimAlpha = dim.color.a;
        }
        CanvasGroup visibility = label.transform.parent.GetComponent<CanvasGroup>();

        float t = 0f;
        while (t < duration)
        {
            if (GameEnded())
            {
                yield break;
            }

            // Hide the message while the pause menu is open, and stop the animation.
            if (BattlePauseMenu.IsOpen)
            {
                visibility.alpha = 0f;
                yield return null;
                t = t + Time.deltaTime;
                continue;
            }
            visibility.alpha = 1f;

            // k goes from 0 to 1 over the whole animation.
            float k = t / duration;

            // Scale: starts at 1.8, shrinks to 0.9, then settles at 1.
            float scale = 1f;
            if (k < 0.15f)
            {
                scale = Mathf.Lerp(1.8f, 0.9f, k / 0.15f);
            }
            else if (k < 0.3f)
            {
                scale = Mathf.Lerp(0.9f, 1f, (k - 0.15f) / 0.15f);
            }
            label.transform.localScale = Vector3.one * scale;

            // Fully visible for 75% of the time, then fades out.
            float fade = 1f;
            if (k >= 0.75f)
            {
                fade = 1f - (k - 0.75f) / 0.25f;
            }
            label.alpha = fade;

            if (artwork != null)
            {
                artwork.color = new Color(1f, 1f, 1f, fade);
            }

            if (dim != null)
            {
                Color c = dim.color;
                c.a = dimAlpha * fade;
                dim.color = c;
            }

            yield return null;
            t = t + Time.deltaTime;
        }
        label.alpha = 0f;
    }

    // Full-screen dark backdrop + big text on top of the HUD, in the same font as the wave text.
    // Returns the backdrop object (it has the Image); the text is its child.
    // Destroy the returned object to remove both. Returns null when there is no canvas.
    GameObject CreateOverlay(float fontSize)
    {
        Canvas canvas = GetCanvas();
        if (canvas == null)
        {
            return null;
        }

        GameObject root = new GameObject("BigMessage", typeof(RectTransform));
        RectTransform rect = root.GetComponent<RectTransform>();
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        // Own sorting so it draws over everything else on the HUD.
        Canvas overlayCanvas = root.AddComponent<Canvas>();
        overlayCanvas.overrideSorting = true;
        overlayCanvas.sortingOrder = 100;
        root.AddComponent<CanvasGroup>();

        Image dim = root.AddComponent<Image>();
        dim.color = new Color(0.05f, 0.02f, 0.08f, 0.45f);
        dim.raycastTarget = false; // the UPGRADES button stays clickable

        GameObject textObject = new GameObject("Text", typeof(RectTransform));
        RectTransform textRect = textObject.GetComponent<RectTransform>();
        textRect.SetParent(rect, false);
        textRect.anchorMin = new Vector2(0.5f, 0.5f);
        textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(1600f, 700f);
        textRect.anchoredPosition = new Vector2(0f, 60f);

        TextMeshProUGUI text = textObject.AddComponent<TextMeshProUGUI>();
        if (waveText != null)
        {
            text.font = waveText.font;
        }
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.lineSpacing = -10f;
        text.raycastTarget = false;
        text.outlineWidth = 0.3f;
        text.outlineColor = new Color32(45, 18, 40, 255);
        DoomspireTypography.Apply(text, true);

        return root;
    }

    // The HUD canvas (the one the wave text is on).
    Canvas GetCanvas()
    {
        if (waveText != null)
        {
            return waveText.canvas;
        }
        return FindFirstObjectByType<Canvas>();
    }
}
