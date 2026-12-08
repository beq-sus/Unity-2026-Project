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

    // Selected level (LevelSelect): spawn speed, enemy mix and per-wave growth.
    private LevelConfig levelConfig;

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

        // Every level is 5 waves x 24 kills; higher levels spawn faster, send more
        // wolves and golems, and make enemies grow stronger quicker.
        levelConfig = LevelConfig.ForLevel(LevelSession.SelectedLevel);
        secondsBetweenSpawns = levelConfig.spawnInterval;
        healthPerWave = levelConfig.healthPerWave;
        damagePerWave = levelConfig.damagePerWave;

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

        Debug.Log("LEVEL " + levelConfig.levelNumber + " STARTED - " +
                  waves + " waves x " + enemiesPerWave + " enemies.");

        // "3, 2, 1, GO!" before the first wave.
        yield return StartCountdown();

        for (int wave = 1; wave <= waves; wave++)
        {
            if (GameEnded())
                yield break;

            CurrentWave = wave;
            HealthMultiplier = Mathf.Pow(1f + healthPerWave, wave - 1);
            DamageMultiplier = Mathf.Pow(1f + damagePerWave, wave - 1);
            RewardMultiplier = Mathf.Pow(1f + rewardPerWave, wave - 1);

            if (waveText != null)
                waveText.text = "WAVE " + wave + " / " + waves;

            // Kill counter starts again at "0 / 24".
            if (GameManager.Instance != null)
                GameManager.Instance.StartWave(enemiesPerWave);

            AnnounceWave(wave);

            Debug.Log("WAVE " + wave + " STARTED!");

            waveEnemies.Clear();
            previousEnemyType = -1;

            // A pack takes several places in the wave, so the wave total stays the same.
            for (int i = 0; i < enemiesPerWave;)
            {
                if (GameEnded())
                    yield break;

                i += SpawnNext(wave, i, enemiesPerWave - i);

                if (i < enemiesPerWave)
                    yield return new WaitForSeconds(secondsBetweenSpawns);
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
            if (wave < waves || bossPrefab != null)
                yield return WaveBreak(wave);
        }

        if (GameEnded())
            yield break;

        if (bossPrefab != null)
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
    int SpawnNext(int wave, int index, int remaining)
    {
        int type = ChooseEnemyType(wave, index);
        GameObject prefab = enemyPrefabs[type];

        float x = Random.value < 0.5f ? -5f : 5f;
        float y = Random.Range(-2f, 2f);

        bool isPack = prefab.GetComponent<ThornWolf>() != null;
        if (isPack && remaining < minPackSize)
        {
            // Not enough places left in this wave for a pack: send a normal enemy instead.
            type = 0;
            prefab = enemyPrefabs[0];
            isPack = false;
        }

        previousEnemyType = type;

        if (!isPack)
        {
            waveEnemies.Add(Spawn(prefab, new Vector3(x, y, 0f)));
            return 1;
        }

        // Pack: 3–5 wolves from the same side, bunched up behind the leader.
        int size = Random.Range(minPackSize, Mathf.Min(maxPackSize, remaining) + 1);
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
        GameObject boss = Instantiate(bossPrefab, new Vector3(side * bossSpawnDistance, -0.3f, 0f), Quaternion.identity);
        EnemyHealth health = boss.GetComponent<EnemyHealth>();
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
            win.text = "ROTROOT\nFALLS!";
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
            waveText.text = "GET READY";

        TMP_Text label = CreateOverlay(420f, out Image dim);
        if (label == null)
        {
            yield return new WaitForSeconds(startCountdown);
            yield break;
        }

        for (int n = startCountdown; n >= 0; n--)
        {
            bool go = n == 0;
            label.text = go ? "GO!" : n.ToString();
            label.color = go ? GoColor : Gold;

            // The battlefield brightens as "GO!" appears.
            yield return Pop(label, go ? 0.7f : 1f, go ? dim : null);
            if (GameEnded())
                break;
        }

        Destroy(dim.gameObject);
    }

    // "WAVE 1 CLEARED!" then "NEXT WAVE IN 6 … 1" on the wave label: time to shop.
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

        for (int s = breakBetweenWaves; s > 0; s--)
        {
            if (GameEnded())
                yield break;
            if (waveText != null && s <= breakBetweenWaves - 2)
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
    IEnumerator Pop(TMP_Text label, float duration, Image dim)
    {
        float dimAlpha = dim != null ? dim.color.a : 0f;

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            if (GameEnded())
                yield break;

            float k = t / duration;
            float scale = k < 0.15f ? Mathf.Lerp(1.8f, 0.9f, k / 0.15f)
                        : k < 0.3f ? Mathf.Lerp(0.9f, 1f, (k - 0.15f) / 0.15f)
                        : 1f;
            label.transform.localScale = Vector3.one * scale;
            label.alpha = k < 0.75f ? 1f : 1f - (k - 0.75f) / 0.25f;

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

    // From wave 2 on, a short "Enemies +20% HP" banner below the tower (clear of the top HUD).
    void AnnounceWave(int wave)
    {
        if (wave <= 1)
            return;

        int hp = Mathf.RoundToInt((HealthMultiplier - 1f) * 100f);
        int dmg = Mathf.RoundToInt((DamageMultiplier - 1f) * 100f);

        Camera cam = Camera.main;
        Vector3 position = cam != null
            ? cam.transform.position + Vector3.down * cam.orthographicSize * 0.45f
            : Vector3.down * 2f;
        position.z = 0f;

        DamageNumber banner = DamageNumber.SpawnText(position,
            $"WAVE {wave}\n<size=70%>Enemies +{hp}% HP  +{dmg}% DMG</size>",
            new Color(1f, 0.55f, 0.35f), 1.3f);
        banner.Lifetime = 2.5f;
    }

    // 0 = Mushroom Sprout, 1 = Thorn Wolf pack, 2 = Mossback Golem.
    int ChooseEnemyType(int wave, int index)
    {
        if (index == 0)
            return 0; // First enemy of each wave is always a Sprout.

        // Odds come from the level; Sprouts get a little rarer in later waves,
        // wolves and golems more common.
        float ramp = (wave - 1) * 4f;
        float normalChance = Mathf.Max(15f, levelConfig.normalChance - ramp);
        float fastChance = levelConfig.fastChance + ramp * 0.4f;

        if (previousEnemyType == 2) // Never two Golems in a row.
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
