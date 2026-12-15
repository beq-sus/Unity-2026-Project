using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Upgrade panel in the Game scene: spend coins from kills on damage, crits, tower HP and more.
// Upgrades last for the current level only (coins start at 0 every level).
// Built by Tools > Doomspire > Build Upgrade Panel; prices and values are editable in the `upgrades` list.
public class UpgradeShop : MonoBehaviour
{
    // true while the panel is open (enemy clicks are ignored then).
    public static bool IsOpen = false;

    public List<UpgradeDefinition> upgrades = new List<UpgradeDefinition>();

    [Tooltip("Shown in the Damage row; should match the enemies' clickDamage.")]
    public int baseClickDamage = 10;

    [Tooltip("Freeze the battle while the panel is open.")]
    public bool pauseWhileOpen = true;

    [Header("UI")]
    public Button openButton;
    public GameObject panel;
    public RectTransform rowContainer;
    public UpgradeRow rowTemplate;
    public TMP_Text coinsText;
    public Button closeButton;
    [Tooltip("Small marker on the UPGRADES button, shown when something can be bought.")]
    public GameObject affordableBadge;

    // levels[i] = how many times upgrades[i] was bought.
    private int[] levels;
    private List<UpgradeRow> rows = new List<UpgradeRow>();
    private TowerHealth tower;
    private GameManager game;

    // Last values shown, so the panel is refreshed only when they change.
    private float lastTowerHealth = -1f;
    private int lastCoins = -1;

    void Awake()
    {
        IsOpen = false;
        PlayerStats.Reset();
        SetUpBiomeUpgrades();
        levels = new int[upgrades.Count];

        // One row per upgrade, copied from the hidden template row.
        if (rowTemplate != null)
        {
            rowTemplate.gameObject.SetActive(false);
            for (int i = 0; i < upgrades.Count; i++)
            {
                UpgradeRow row = Instantiate(rowTemplate, rowContainer);
                row.name = "Row_" + upgrades[i].type;
                row.gameObject.SetActive(true);
                row.shop = this;
                row.index = i;
                row.buyButton.onClick.AddListener(row.OnBuyClicked);
                rows.Add(row);
            }
        }

        if (openButton != null)
        {
            openButton.onClick.AddListener(Toggle);
        }
        if (closeButton != null)
        {
            UpgradeRow.ApplySimpleButton(closeButton);
            closeButton.onClick.AddListener(Close);
        }

        // Coin icon next to the balance.
        if (coinsText != null && coinsText.transform.parent != null)
        {
            Transform balanceIcon = coinsText.transform.parent.Find("Icon");
            if (balanceIcon != null)
            {
                GameSceneNavigation.StyleCoin(balanceIcon.GetComponent<Image>());
            }
        }

        if (panel != null)
        {
            panel.SetActive(false);
        }
    }

    // Some biomes swap two upgrades for their own ones.
    void SetUpBiomeUpgrades()
    {
        int level = LevelSession.SelectedLevel;
        if (level == MountainBiome.Level)
        {
            ReplaceBiomeUpgrade(UpgradeType.CritDamage, UpgradeType.PiercingBallista, "Piercing Ballista", 25, 0.25f);
            ReplaceBiomeUpgrade(UpgradeType.Armor, UpgradeType.StoneGuard, "Stone Guard", 32, 0.15f);
        }
        else if (level == SeaBiome.Level)
        {
            ReplaceBiomeUpgrade(UpgradeType.CritDamage, UpgradeType.Harpoon, "Harpoon", 24, 0.15f);
            ReplaceBiomeUpgrade(UpgradeType.Armor, UpgradeType.AnchorNet, "Anchor Net", 32, 0.12f);
        }
        else if (level == ElementalBiome.StormLevel)
        {
            ReplaceBiomeUpgrade(UpgradeType.CritDamage, UpgradeType.ChainCoil, "Chain Coil", 30, 0.18f);
            ReplaceBiomeUpgrade(UpgradeType.Armor, UpgradeType.GroundRod, "Lightning Rod", 34, 0.15f);
        }
        else if (level == ElementalBiome.VolcanoLevel)
        {
            ReplaceBiomeUpgrade(UpgradeType.CritDamage, UpgradeType.CoolingCannon, "Cooling Cannon", 32, 0.14f);
            ReplaceBiomeUpgrade(UpgradeType.Armor, UpgradeType.HeatScreen, "Heat Screen", 35, 0.18f);
        }
    }

    void ReplaceBiomeUpgrade(UpgradeType oldType, UpgradeType newType, string title, int price, float bonus)
    {
        for (int i = 0; i < upgrades.Count; i++)
        {
            if (upgrades[i].type == oldType)
            {
                UpgradeDefinition replacement = new UpgradeDefinition();
                replacement.type = newType;
                replacement.displayName = title;
                replacement.icon = upgrades[i].icon;
                replacement.baseCost = price;
                replacement.maxLevel = 4;
                replacement.valuePerLevel = bonus;
                upgrades[i] = replacement;
                return;
            }
        }
    }

    void Start()
    {
        tower = FindFirstObjectByType<TowerHealth>();
        game = GameManager.Instance;
        Refresh();
    }

    void OnDestroy()
    {
        IsOpen = false;
    }

    void Update()
    {
        bool ended = game != null && game.IsGameEnded;

        if (ended)
        {
            // Victory / Game Over: close without un-pausing, hide the button.
            if (IsOpen)
            {
                panel.SetActive(false);
                IsOpen = false;
            }
            if (openButton != null && openButton.gameObject.activeSelf)
            {
                openButton.gameObject.SetActive(false);
            }
            return;
        }

        // Prices turn green/grey with the coins, and Repair depends on tower HP,
        // so refresh the panel when either changes.
        if (game != null && game.Coins != lastCoins)
        {
            lastCoins = game.Coins;
            Refresh();
        }
        if (tower != null && !Mathf.Approximately(tower.currentHealth, lastTowerHealth))
        {
            lastTowerHealth = tower.currentHealth;
            Refresh();
        }
    }

    // ---------------------------------------------------------------- open / close

    public void Toggle()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    public void Open()
    {
        if (panel == null || BattlePauseMenu.IsOpen)
        {
            return;
        }
        if (game != null && game.IsGameEnded)
        {
            return;
        }

        panel.SetActive(true);
        IsOpen = true;
        if (pauseWhileOpen)
        {
            Time.timeScale = 0f;
        }
        Refresh();
    }

    public void Close()
    {
        if (panel != null)
        {
            panel.SetActive(false);
        }
        IsOpen = false;

        bool ended = game != null && game.IsGameEnded;
        if (pauseWhileOpen && !ended)
        {
            Time.timeScale = 1f;
        }
    }

    // ---------------------------------------------------------------- buying

    public void Buy(int index)
    {
        if (index < 0 || index >= upgrades.Count || game == null)
        {
            return;
        }

        UpgradeDefinition def = upgrades[index];
        int level = levels[index];
        if (def.IsMaxed(level) || BlockedReason(def) != null)
        {
            return;
        }
        if (!game.TrySpend(def.CostForLevel(level)))
        {
            return;
        }

        levels[index] = levels[index] + 1;
        BattleAudio.PlayPurchase();

        // Tower upgrades act right away; the rest change PlayerStats.
        if (def.type == UpgradeType.TowerHealth && tower != null)
        {
            tower.IncreaseMaxHealth(def.valuePerLevel);
        }
        if (def.type == UpgradeType.Repair && tower != null)
        {
            tower.Heal(def.valuePerLevel);
        }

        ApplyStats();
        Refresh();
        if (index < rows.Count)
        {
            StartCoroutine(Punch(rows[index].transform));
        }
    }

    // Sets PlayerStats again from all the bought levels.
    void ApplyStats()
    {
        PlayerStats.Reset();
        for (int i = 0; i < upgrades.Count; i++)
        {
            UpgradeDefinition def = upgrades[i];
            float total = def.valuePerLevel * levels[i];

            switch (def.type)
            {
                case UpgradeType.Damage:
                    PlayerStats.BonusClickDamage += Mathf.RoundToInt(total);
                    break;
                case UpgradeType.CritChance:
                    PlayerStats.CritChance += total;
                    break;
                case UpgradeType.CritDamage:
                    PlayerStats.CritMultiplier += total;
                    break;
                case UpgradeType.Armor:
                    PlayerStats.TowerArmor += total;
                    break;
                case UpgradeType.GoldBonus:
                    PlayerStats.CoinMultiplier += total;
                    break;
                case UpgradeType.PiercingBallista:
                    PlayerStats.ArmorPiercing = Mathf.Clamp01(total);
                    break;
                case UpgradeType.StoneGuard:
                    PlayerStats.StoneGuard = Mathf.Clamp01(total);
                    break;
                case UpgradeType.Harpoon:
                    PlayerStats.HarpoonPower = total;
                    break;
                case UpgradeType.AnchorNet:
                    PlayerStats.AnchorNetSlow = Mathf.Clamp01(total);
                    break;
                case UpgradeType.GroundRod:
                    PlayerStats.GroundRod = Mathf.Clamp01(total);
                    break;
                case UpgradeType.ChainCoil:
                    PlayerStats.ChainDamage = total;
                    break;
                case UpgradeType.CoolingCannon:
                    PlayerStats.CoolingPower = Mathf.Clamp01(total);
                    break;
                case UpgradeType.HeatScreen:
                    PlayerStats.HeatScreen = Mathf.Clamp01(total);
                    break;
            }
        }
    }

    // Text shown instead of the price when this upgrade can't be bought right now, or null.
    string BlockedReason(UpgradeDefinition def)
    {
        if (def.type == UpgradeType.Repair && tower != null && tower.IsFullHealth())
        {
            return "FULL";
        }
        return null;
    }

    // ---------------------------------------------------------------- display

    void Refresh()
    {
        int coins = 0;
        if (game != null)
        {
            coins = game.Coins;
        }
        if (coinsText != null)
        {
            coinsText.text = coins.ToString();
        }

        bool anyAffordable = false;

        for (int i = 0; i < upgrades.Count && i < rows.Count; i++)
        {
            UpgradeDefinition def = upgrades[i];
            int level = levels[i];
            bool maxed = def.IsMaxed(level);
            string blocked = BlockedReason(def);
            int price = def.CostForLevel(level);
            bool canBuy = !maxed && blocked == null && coins >= price;
            if (canBuy)
            {
                anyAffordable = true;
            }

            rows[i].Show(def.icon, def.displayName, Describe(def, level, maxed), LevelLabel(def, level),
                price, canBuy, maxed, blocked);
        }

        if (affordableBadge != null)
        {
            affordableBadge.SetActive(anyAffordable && !IsOpen);
        }
    }

    // The "now → next" line of a row.
    string Describe(UpgradeDefinition def, int level, bool maxed)
    {
        float now = def.valuePerLevel * level;
        float next = def.valuePerLevel * (level + 1);

        float towerHp = 0f;
        float towerMax = 100f;
        if (tower != null)
        {
            towerHp = tower.currentHealth;
            towerMax = tower.maxHealth;
        }

        switch (def.type)
        {
            case UpgradeType.Damage:
                return Step("Click damage ", "", baseClickDamage + now, baseClickDamage + next, "", maxed);
            case UpgradeType.CritChance:
                return Step("Crit chance ", "", now * 100f, next * 100f, "%", maxed);
            case UpgradeType.CritDamage:
                return Step("Crit damage ", "×", PlayerStats.DefaultCritMultiplier + now,
                    PlayerStats.DefaultCritMultiplier + next, "", maxed);
            case UpgradeType.TowerHealth:
                if (maxed)
                {
                    return "Max HP " + towerMax.ToString("0");
                }
                return "Max HP " + towerMax.ToString("0") + " → " + (towerMax + def.valuePerLevel).ToString("0");
            case UpgradeType.Armor:
                return Step("Blocks damage ", "", now * 100f, next * 100f, "%", maxed);
            case UpgradeType.Repair:
                return "Restore " + def.valuePerLevel.ToString("0") + " HP  (" +
                       towerHp.ToString("0") + "/" + towerMax.ToString("0") + ")";
            case UpgradeType.GoldBonus:
                return Step("Coins per kill ", "+", now * 100f, next * 100f, "%", maxed);
            case UpgradeType.PiercingBallista:
                return Step("Bypass stone armor ", "", now * 100f, next * 100f, "%", maxed);
            case UpgradeType.StoneGuard:
                return Step("Blocks rock damage ", "", now * 100f, next * 100f, "%", maxed);
            case UpgradeType.Harpoon:
                return Step("Pulls eels out. Dive damage ", "+", now * 100f, next * 100f, "%", maxed);
            case UpgradeType.AnchorNet:
                return Step("Nearby enemies slowed ", "", now * 100f, next * 100f, "%", maxed);
            case UpgradeType.GroundRod:
                return Step("Blocks lightning damage ", "", now * 100f, next * 100f, "%", maxed);
            case UpgradeType.ChainCoil:
                return Step("Damage to a nearby enemy ", "", now * 100f, next * 100f, "%", maxed);
            case UpgradeType.CoolingCannon:
                return Step("Slows and pierces armor ", "", now * 100f, next * 100f, "%", maxed);
            case UpgradeType.HeatScreen:
                return Step("Blocks burn damage ", "", now * 100f, next * 100f, "%", maxed);
        }
        return "";
    }

    // "Crit chance 5% → 10%". The prefix goes before both numbers (e.g. "×" or "+").
    string Step(string label, string prefix, float now, float next, string unit, bool maxed)
    {
        string text = label + prefix + now.ToString("0.##") + unit;
        if (!maxed)
        {
            text = text + "  →  " + prefix + next.ToString("0.##") + unit;
        }
        return text;
    }

    // "Lv 2/4", or "x3" for upgrades without a limit (Repair).
    string LevelLabel(UpgradeDefinition def, int level)
    {
        if (def.maxLevel > 0)
        {
            return "Lv " + level + "/" + def.maxLevel;
        }
        if (level > 0)
        {
            return "x" + level;
        }
        return "";
    }

    // Quick bump on the row that was just bought (unscaled time: the game is paused).
    IEnumerator Punch(Transform row)
    {
        float duration = 0.18f;
        float t = 0f;
        while (t < duration)
        {
            t = t + Time.unscaledDeltaTime;
            float s = 1f + Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI) * 0.04f;
            row.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        row.localScale = Vector3.one;
    }
}
