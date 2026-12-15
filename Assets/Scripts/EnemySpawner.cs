using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class EnemySpawner : MonoBehaviour
{
    [Header("Enemy Prefabs")]
    public GameObject[] enemyPrefabs;

    // Each wave is a fixed number of kills (the HUD shows "0 / 24" and resets every wave).
    // Clearing the last wave wins the level.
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

    // Multipliers for the current wave (1 in wave 1).
    public static float HealthMultiplier { get; private set; } = 1f;
    public static float DamageMultiplier { get; private set; } = 1f;
    public static float RewardMultiplier { get; private set; } = 1f;

    // Wave that is running right now (1-based). 0 before the first wave.
    public static int CurrentWave { get; private set; }

    private int previousEnemyType = -1;
    private int typesToIntroduce;

    // level asset of the selected level
    private LevelConfig levelConfig;
    private MountainBiome mountain;
    private SeaBiome sea;
    private ElementalBiome elemental;
    private EnemyHealth activeBoss;
    internal int WaveCount => waves;
    internal int? BossHealthPercent => activeBoss != null
        ? Mathf.Clamp(Mathf.CeilToInt(activeBoss.HealthFraction * 100f), 0, 100) : null;

    internal void TrackWaveEnemy(GameObject enemy) => waveEnemies.Add(enemy);
    private bool HasBoss => elemental != null || mountain != null || sea != null || (levelConfig.biome == Biome.Forest && bossPrefab != null);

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

        ApplyLevelConfig();
        if (!PrefabsReady())
            yield break;
        SetUpBiome();

        Debug.Log("LEVEL " + levelConfig.levelNumber + " STARTED - " +
                  waves + " waves.");

        // "3, 2, 1, GO!" before the first wave.
        yield return StartCountdown();

        for (int wave = 1; wave <= waves; wave++)
        {
            if (GameEnded())
                yield break;

            CurrentWave = wave;
            int waveSize = Mathf.Clamp(10 + 3 * (wave - 1) + (wave >= 2 ? 1 : 0), 1, Mathf.Max(1, enemiesPerWave));
            float spawnDelay = wave == 1 ? Mathf.Min(secondsBetweenSpawns, 0.70f) : secondsBetweenSpawns;
            HealthMultiplier = Mathf.Pow(1f + healthPerWave, wave - 1);
            DamageMultiplier = Mathf.Pow(1f + damagePerWave, wave - 1);
            RewardMultiplier = 0.72f * Mathf.Pow(1f + rewardPerWave * 0.6f, wave - 1);

            if (waveText != null)
                waveText.text = "WAVE " + wave + " / " + waves;

            // Each wave displays its own kill target.
            if (GameManager.Instance != null)
                GameManager.Instance.StartWave(waveSize);

            Canvas canvas = waveText != null ? waveText.canvas : FindFirstObjectByType<Canvas>();
            yield return EnemyWaveCard.Preview(canvas, levelConfig.levelNumber, wave, GameEnded);
            if (GameEnded())
                yield break;

            Debug.Log("WAVE " + wave + " STARTED!");

            waveEnemies.Clear();
            previousEnemyType = -1;
            typesToIntroduce = Mathf.Min(AvailableTypes(wave), waveSize);

            // A pack takes several places in the wave, so the wave total stays the same.
            for (int i = 0; i < waveSize;)
            {
                if (GameEnded())
                    yield break;

                i += SpawnNext(wave, waveSize - i);

                if (i < waveSize)
                    yield return new WaitForSeconds(spawnDelay);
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
            if (wave < waves || HasBoss)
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

    // spawn speed and wave growth come from the level asset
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

    // biome picks the arena and enemy set (forest uses the default prefabs)
    void SetUpBiome()
    {
        switch (levelConfig.biome)
        {
            case Biome.Mountain:
                mountain = new MountainBiome(enemyPrefabs[0]);
                mountain.ApplyArena();
                break;
            case Biome.Sea:
                sea = new SeaBiome(enemyPrefabs[0]);
                sea.ApplyArena();
                break;
            case Biome.Storm:
                elemental = new ElementalBiome(ElementalBiome.StormLevel, enemyPrefabs[0], this);
                elemental.ApplyArena();
                break;
            case Biome.Volcano:
                elemental = new ElementalBiome(ElementalBiome.VolcanoLevel, enemyPrefabs[0], this);
                elemental.ApplyArena();
                break;
        }
    }

    // Spawns one enemy, or a whole pack. Returns how many were spawned.
    int SpawnNext(int wave, int remaining)
    {
        int type = typesToIntroduce > 0 ? --typesToIntroduce : ChooseEnemyType(wave);

        float x = Random.value < 0.5f ? -5f : 5f;
        float y = Random.Range(-2f, 2f);
        if (type >= 3 || mountain != null || sea != null || elemental != null)
        {
            Vector3 position = new Vector3(x, y, 0f);
            GameObject enemy;
            if (elemental != null)
                enemy = elemental.Spawn(type, position);
            else if (type >= 3)
                enemy = WaveSpecialist.Spawn(levelConfig.levelNumber, type, position, enemyPrefabs[0]);
            else if (sea != null)
                enemy = sea.Spawn((SeaEnemy.Kind)type, position);
            else
                enemy = mountain.Spawn(type, position);
            enemy.GetComponent<EnemyHealth>().ApplyWaveScaling(HealthMultiplier, DamageMultiplier, RewardMultiplier);
            waveEnemies.Add(enemy);
            SaveManager.RecordEncounter(levelConfig.levelNumber, type);
            previousEnemyType = type;
            return 1;
        }

        GameObject prefab = enemyPrefabs[type];
        bool isPack = prefab.GetComponent<ThornWolf>() != null;
        int placesForPack = remaining - typesToIntroduce;
        if (isPack && placesForPack < minPackSize)
        {
            // Reserve one place for each remaining introduction; a lone wolf can fill this slot.
            isPack = false;
        }

        previousEnemyType = type;

        if (!isPack)
        {
            waveEnemies.Add(Spawn(prefab, new Vector3(x, y, 0f)));
            SaveManager.RecordEncounter(levelConfig.levelNumber, type);
            return 1;
        }

        // Pack: 3–5 wolves from the same side, bunched up behind the leader.
        int size = Random.Range(minPackSize, Mathf.Min(maxPackSize, placesForPack) + 1);
        return SpawnPackAt(x, y, size);
    }

    // A wolf pack coming in from x (one side of the screen). Also used by the boss's howl.
    public int SpawnPackAt(float x, float y, int size)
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

            GameObject wolf = Spawn(prefab, position);
            waveEnemies.Add(wolf);
            ThornWolf member = wolf.GetComponent<ThornWolf>();
            if (member != null)
                members.Add(member);
        }

        ThornWolf.FormPack(members);
        if (size > 0)
            SaveManager.RecordEncounter(levelConfig.levelNumber, 1);
        return size;
    }

    // One enemy of a type (0 Sprout, 1 Wolf, 2 Golem) at a position, as strong as the
    // current wave. Used by the boss to summon helpers.
    public GameObject SpawnMinion(int type, Vector3 position)
    {
        if (enemyPrefabs == null || type < 0 || type >= enemyPrefabs.Length || GameEnded())
            return null;
        GameObject enemy = Spawn(enemyPrefabs[type], position);
        waveEnemies.Add(enemy);
        SaveManager.RecordEncounter(levelConfig.levelNumber, type);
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
        GameObject boss;
        if (elemental != null)
            boss = elemental.Spawn(ElementalBiome.BossSlot, entrance);
        else if (sea != null)
            boss = sea.Spawn(SeaEnemy.Kind.TideKraken, entrance);
        else if (mountain != null)
            boss = mountain.Spawn((int)MountainEnemy.Kind.GraniteTitan, entrance);
        else
            boss = Instantiate(bossPrefab, entrance, Quaternion.identity);
        EnemyHealth health = boss.GetComponent<EnemyHealth>();
        activeBoss = health;
        SaveManager.RecordEncounter(levelConfig.levelNumber, 5);
        if (health != null)
        {
            // HP comes from the level; damage to the tower grows like the last wave's.
            health.maxHealth = levelConfig.bossHealth;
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

    // Big "3", "2", "1", "GO!" in the middle of the screen over a dimmed battlefield.
    // Uses scaled time, so it waits while the game is paused (e.g. the upgrade panel is open).
    IEnumerator StartCountdown()
    {
        if (startCountdown <= 0)
            yield break;

        if (waveText != null)
        {
            DoomspireTypography.Apply(waveText, true);
            waveText.text = "GET READY";
        }

        TMP_Text label = CreateOverlay(420f, out Image dim);
        if (label == null)
        {
            yield return new WaitForSeconds(startCountdown);
            yield break;
        }

        Texture2D digits = Resources.Load<Texture2D>("Doomspire/CountdownDigits");
        RawImage digitArt = null;
        if (digits != null)
        {
            var digitObject = new GameObject("CountdownDigit", typeof(RectTransform));
            digitArt = digitObject.AddComponent<RawImage>();
            digitArt.rectTransform.SetParent(label.transform, false);
            const float height = 350f;
            digitArt.rectTransform.sizeDelta = new Vector2(height * digits.width / (3f * digits.height), height);
            digitArt.texture = digits;
            digitArt.raycastTarget = false;
        }

        for (int n = startCountdown; n >= 0; n--)
        {
            bool go = n == 0;
            bool showDigit = digitArt != null && n >= 1 && n <= 3;
            if (digitArt != null)
                digitArt.gameObject.SetActive(showDigit);
            if (showDigit)
                digitArt.uvRect = new Rect((3 - n) / 3f, 0f, 1f / 3f, 1f);
            label.text = showDigit ? string.Empty : go ? "GO!" : n.ToString();
            label.color = go ? GoColor : Gold;

            // The battlefield brightens as "GO!" appears.
            yield return Pop(label, go ? 0.7f : 1f, go ? dim : null, showDigit ? digitArt : null);
            if (GameEnded())
                break;
        }

        Destroy(dim.gameObject);
    }

    // Show a short countdown with time to shop between waves.
    IEnumerator WaveBreak(int wave)
    {
        if (waveText != null)
            waveText.text = "WAVE " + wave + " CLEARED!";

        TMP_Text label = CreateOverlay(170f, out Image dim);
        if (label != null)
        {
            label.text = "WAVE " + wave + "\nCLEARED!";
            label.color = GoColor;
            StartCoroutine(ShowThenRemove(label, 1.8f, dim));
        }

        int intermission = wave == 1 ? Mathf.Min(5, breakBetweenWaves) : breakBetweenWaves;
        for (int s = intermission; s > 0; s--)
        {
            if (GameEnded())
                yield break;
            if (waveText != null && s <= intermission - 2)
                waveText.text = (wave >= waves ? "BOSS IN " : "NEXT WAVE IN ") + s;
            yield return new WaitForSeconds(1f);
        }
    }

    IEnumerator ShowThenRemove(TMP_Text label, float duration, Image dim)
    {
        yield return Pop(label, duration, dim);
        if (dim != null)
            Destroy(dim.gameObject);
    }

    static readonly Color Gold = new Color(1f, 0.83f, 0.28f);
    static readonly Color GoColor = new Color(0.55f, 1f, 0.4f);

    // Pops the text in big, settles, then fades it out at the end. If dim is given,
    // the dark backdrop fades out with it.
    IEnumerator Pop(TMP_Text label, float duration, Image dim, RawImage artwork = null)
    {
        float dimAlpha = dim != null ? dim.color.a : 0f;
        CanvasGroup visibility = label.transform.parent.GetComponent<CanvasGroup>();

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (GameEnded())
                yield break;

            bool paused = BattlePauseMenu.IsOpen;
            visibility.alpha = paused ? 0f : 1f;
            if (paused)
            {
                yield return null;
                continue;
            }

            float k = t / duration;
            float scale = k < 0.15f ? Mathf.Lerp(1.8f, 0.9f, k / 0.15f)
                        : k < 0.3f ? Mathf.Lerp(0.9f, 1f, (k - 0.15f) / 0.15f)
                        : 1f;
            label.transform.localScale = Vector3.one * scale;
            label.alpha = k < 0.75f ? 1f : 1f - (k - 0.75f) / 0.25f;
            if (artwork != null)
                artwork.color = new Color(1f, 1f, 1f, label.alpha);

            if (dim != null)
            {
                Color c = dim.color;
                c.a = k < 0.75f ? dimAlpha : dimAlpha * (1f - (k - 0.75f) / 0.25f);
                dim.color = c;
            }
            yield return null;
        }
        label.alpha = 0f;
    }

    // Full-screen dim + big text on top of the HUD, in the same font as the wave text.
    // dim is the root object: destroy dim.gameObject to remove both.
    TMP_Text CreateOverlay(float fontSize, out Image dim)
    {
        dim = null;
        Canvas canvas = waveText != null ? waveText.canvas : FindFirstObjectByType<Canvas>();
        if (canvas == null)
            return null;

        var root = new GameObject("BigMessage", typeof(RectTransform));
        var rect = (RectTransform)root.transform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        // Own sorting so it draws over everything else on the HUD.
        var overlay = root.AddComponent<Canvas>();
        overlay.overrideSorting = true;
        overlay.sortingOrder = 100;
        root.AddComponent<CanvasGroup>();

        dim = root.AddComponent<Image>();
        dim.color = new Color(0.05f, 0.02f, 0.08f, 0.45f);
        dim.raycastTarget = false; // the UPGRADES button stays clickable

        var textObject = new GameObject("Text", typeof(RectTransform));
        var textRect = (RectTransform)textObject.transform;
        textRect.SetParent(rect, false);
        textRect.anchorMin = textRect.anchorMax = new Vector2(0.5f, 0.5f);
        textRect.sizeDelta = new Vector2(1600f, 700f);
        textRect.anchoredPosition = new Vector2(0f, 60f);

        var text = textObject.AddComponent<TextMeshProUGUI>();
        if (waveText != null)
            text.font = waveText.font;
        text.fontSize = fontSize;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.lineSpacing = -10f;
        text.raycastTarget = false;
        text.outlineWidth = 0.3f;
        text.outlineColor = new Color32(45, 18, 40, 255);
        DoomspireTypography.Apply(text, true);
        return text;
    }

    // Instantiates an enemy and makes it as strong as the current wave.
    GameObject Spawn(GameObject prefab, Vector3 position)
    {
        GameObject enemy = Instantiate(prefab, position, Quaternion.identity);
        EnemyHealth health = enemy.GetComponent<EnemyHealth>();
        if (health != null)
            health.ApplyWaveScaling(HealthMultiplier, DamageMultiplier, RewardMultiplier);
        return enemy;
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
        float guardChance = available >= 4 ? 15f : 0f;
        float specialistChance = available >= 5 ? 14f : 0f;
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
