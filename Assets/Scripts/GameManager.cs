using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;

    [Header("Game Settings")]
    [Tooltip("Coins at the start of every level. Kills earn more; spend them in the upgrade panel.")]
    public int startingCoins = 0;
    [Tooltip("Kills needed in the current wave. EnemySpawner sets this at the start of every wave.")]
    public int totalEnemies = 24;

    [Header("HUD")]
    public TMP_Text coinsCounter;
    public TMP_Text enemyCounter;

    [Header("End Screen")]
    public GameObject endScreen;
    public TMP_Text resultTitle;

    private int coins;
    private int defeatedEnemies;
    private bool bossFight;
    private LevelConfig levelConfig;

    public bool IsGameEnded { get; private set; }
    public BattleResult Result { get; private set; }

    public int Coins => coins;

    // Fired whenever the coin total changes (kill rewards, purchases).
    public event Action<int> CoinsChanged;

    public readonly struct BattleResult
    {
        public readonly int Level;
        public readonly bool Victory;
        public readonly int Stars;
        public readonly int? TowerHealthPercent;
        public readonly int XpEarned;
        public readonly bool NextLevelAvailable;
        public readonly bool NextLevelNewlyUnlocked;
        public readonly bool ProgressSaved;
        public readonly int WaveReached;
        public readonly int WaveCount;
        public readonly int CoinsLeft;
        public readonly int? BossHealthPercent;

        public BattleResult(int level, bool victory, int stars = 0, int? towerHealthPercent = null,
            int xpEarned = 0, bool nextLevelAvailable = false, bool nextLevelNewlyUnlocked = false,
            bool progressSaved = true, int waveReached = 0, int waveCount = 0, int coinsLeft = 0,
            int? bossHealthPercent = null)
        {
            Level = level;
            Victory = victory;
            Stars = stars;
            TowerHealthPercent = towerHealthPercent;
            XpEarned = xpEarned;
            NextLevelAvailable = nextLevelAvailable;
            NextLevelNewlyUnlocked = nextLevelNewlyUnlocked;
            ProgressSaved = progressSaved;
            WaveReached = waveReached;
            WaveCount = waveCount;
            CoinsLeft = coinsLeft;
            BossHealthPercent = bossHealthPercent;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Level number and XP reward; waves and coins are the same on every level.
        levelConfig = LevelConfig.ForLevel(LevelSession.SelectedLevel);
        coins = startingCoins + SkillTree.BonusStartingCoins; // skill tree coins
        defeatedEnemies = 0;
    }

    private void Start()
    {
        Time.timeScale = 1f;
        IsGameEnded = false;

        if (endScreen != null)
            endScreen.SetActive(false);

        UpdateUI();
    }

    public void EnemyDefeated(int reward)
    {
        if (IsGameEnded)
            return;

        defeatedEnemies++;
        coins += reward;
        CoinsChanged?.Invoke(coins);

        UpdateUI();
        Debug.Log("Enemy defeated! Coins: " + coins);
    }

    // The boss is here: the kill counter shows "BOSS" instead of "0 / 24".
    public void StartBossFight()
    {
        bossFight = true;
        UpdateUI();
    }

    // A new wave: the kill counter goes back to "0 / killsNeeded".
    public void StartWave(int killsNeeded)
    {
        bossFight = false;
        defeatedEnemies = 0;
        totalEnemies = killsNeeded;
        UpdateUI();
    }

    // Spends coins if there are enough. Returns false (and spends nothing) otherwise.
    public bool TrySpend(int amount)
    {
        if (amount < 0 || coins < amount)
            return false;

        coins -= amount;
        UpdateUI();
        CoinsChanged?.Invoke(coins);
        return true;
    }

    private void UpdateUI()
    {
        if (coinsCounter != null)
            coinsCounter.text = coins.ToString();

        if (enemyCounter != null)
            enemyCounter.text = bossFight ? "BOSS" : defeatedEnemies + " / " + totalEnemies;
    }

    public void WinGame()
    {
        if (IsGameEnded)
            return;

        // Stars come from the tower's health (Tower Health upgrades raise maxHealth too).
        TowerHealth tower = FindFirstObjectByType<TowerHealth>();
        bool hasTowerHealth = tower != null && tower.maxHealth > 0f;
        int stars = hasTowerHealth ? SaveManager.StarsForHealth(tower.currentHealth, tower.maxHealth) : 1;
        int? healthPercent = hasTowerHealth
            ? Mathf.RoundToInt(Mathf.Clamp01(tower.currentHealth / tower.maxHealth) * 100f)
            : (int?)null;

        int level = levelConfig.levelNumber;
        int nextLevel = level + 1;
        bool nextWasAvailable = SaveManager.IsUnlocked(nextLevel);
        int previousXp = SaveManager.Data.totalXp;
        bool saved = SaveManager.CompleteLevel(level, stars, levelConfig.xpReward);
        bool nextIsAvailable = SaveManager.IsUnlocked(nextLevel);
        int xpEarned = SaveManager.Data.totalXp - previousXp;

        ShowEndScreen(new BattleResult(level, true, stars, healthPercent, xpEarned,
            nextIsAvailable, nextIsAvailable && !nextWasAvailable, saved));
    }

    public void LoseGame()
    {
        EnemySpawner spawner = FindFirstObjectByType<EnemySpawner>();
        int waveCount = 0;
        int? bossHealthPercent = null;
        if (spawner != null)
        {
            waveCount = spawner.waves;
            if (spawner.GetBossHealthPercent() >= 0)
                bossHealthPercent = spawner.GetBossHealthPercent();
        }
        ShowEndScreen(new BattleResult(levelConfig.levelNumber, false, waveReached: EnemySpawner.CurrentWave,
            waveCount: waveCount, coinsLeft: coins, bossHealthPercent: bossHealthPercent));
    }

    private void ShowEndScreen(BattleResult result)
    {
        if (IsGameEnded)
            return;

        Result = result;
        IsGameEnded = true;
        string message = result.Victory ? "VICTORY!" : "GAME OVER";

        if (resultTitle != null)
        {
            resultTitle.text = message;
            resultTitle.color = result.Victory ? Color.yellow : Color.red;
        }

        if (endScreen != null)
            endScreen.SetActive(true);

        Time.timeScale = 0f;
        Debug.Log(message);
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // The old Test Victory command was removed because it would unlock levels
    // and award XP without clearing enemies.
    [ContextMenu("Test Game Over")]
    private void TestGameOver()
    {
        if (Application.isPlaying)
            LoseGame();
    }
}
