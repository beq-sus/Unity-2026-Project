using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Upgrade panel in the Game scene: spend coins from kills on damage, crits, tower HP and more.
// Upgrades last for the current level only (coins start at 0 every level).
// Built by Tools > Doomspire > Build Upgrade Panel; prices and values are editable in the `upgrades` list.
public class UpgradeShop : MonoBehaviour
{
    // True while the panel is open (enemy clicks are ignored then).
    public static bool IsOpen { get; private set; }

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

    int[] levels;
    readonly List<UpgradeRow> rows = new List<UpgradeRow>();
    TowerHealth tower;
    GameManager game;
    float lastTowerHealth = -1f;

    void Awake()
    {
        IsOpen = false;
        PlayerStats.Reset();
        if (LevelSession.SelectedLevel == MountainBiome.Level)
        {
            ReplaceBiomeUpgrade(UpgradeType.CritDamage, UpgradeType.PiercingBallista,
                "Piercing Ballista", 25, 0.25f);
            ReplaceBiomeUpgrade(UpgradeType.Armor, UpgradeType.StoneGuard,
                "Stone Guard", 32, 0.15f);
        }
        else if (LevelSession.SelectedLevel == SeaBiome.Level)
        {
            ReplaceBiomeUpgrade(UpgradeType.CritDamage, UpgradeType.Harpoon,
                "Harpoon", 24, 0.15f);
            ReplaceBiomeUpgrade(UpgradeType.Armor, UpgradeType.AnchorNet,
                "Anchor Net", 32, 0.12f);
        }
        else if (LevelSession.SelectedLevel == ElementalBiome.StormLevel)
        {
            ReplaceBiomeUpgrade(UpgradeType.CritDamage, UpgradeType.ChainCoil, "Chain Coil", 30, 0.18f);
            ReplaceBiomeUpgrade(UpgradeType.Armor, UpgradeType.GroundRod, "Lightning Rod", 34, 0.15f);
        }
        else if (LevelSession.SelectedLevel == ElementalBiome.VolcanoLevel)
        {
            ReplaceBiomeUpgrade(UpgradeType.CritDamage, UpgradeType.CoolingCannon, "Cooling Cannon", 32, 0.14f);
            ReplaceBiomeUpgrade(UpgradeType.Armor, UpgradeType.HeatScreen, "Heat Screen", 35, 0.18f);
        }
        levels = new int[upgrades.Count];

        if (rowTemplate != null)
        {
            rowTemplate.gameObject.SetActive(false);
            for (int i = 0; i < upgrades.Count; i++)
            {
                UpgradeRow row = Instantiate(rowTemplate, rowContainer);
                row.name = "Row_" + upgrades[i].type;
                row.gameObject.SetActive(true);
                int index = i;
                row.buyButton.onClick.AddListener(() => Buy(index));
                rows.Add(row);
            }
        }

        if (openButton != null) openButton.onClick.AddListener(Toggle);
        if (closeButton != null)
        {
            UpgradeRow.ApplySimpleButton(closeButton);
            closeButton.onClick.AddListener(Close);
        }
        Transform balanceIcon = coinsText != null ? coinsText.transform.parent?.Find("Icon") : null;
        if (balanceIcon != null)
            GameSceneNavigation.StyleCoin(balanceIcon.GetComponent<Image>());

        if (panel != null) panel.SetActive(false);
    }

    void ReplaceBiomeUpgrade(UpgradeType oldType, UpgradeType newType, string title, int price, float bonus)
    {
        int index = upgrades.FindIndex(def => def.type == oldType);
        if (index < 0)
            return;

        upgrades[index] = new UpgradeDefinition
        {
            type = newType,
            displayName = title,
            icon = upgrades[index].icon,
            baseCost = price,
            maxLevel = 4,
            valuePerLevel = bonus
        };
    }

    void Start()
    {
        tower = FindFirstObjectByType<TowerHealth>();
        game = GameManager.Instance;
        if (game != null)
            game.CoinsChanged += OnCoinsChanged;
        Refresh();
    }

    void OnDestroy()
    {
        IsOpen = false;
        if (game != null)
            game.CoinsChanged -= OnCoinsChanged;
    }

    void OnCoinsChanged(int _) => Refresh();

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
                openButton.gameObject.SetActive(false);
            return;
        }

        // Repair depends on tower HP, so refresh when HP changes.
        if (tower != null && !Mathf.Approximately(tower.CurrentHealth, lastTowerHealth))
        {
            lastTowerHealth = tower.CurrentHealth;
            Refresh();
        }
    }

    // ---------------------------------------------------------------- open / close

    public void Toggle()
    {
        if (IsOpen) Close();
        else Open();
    }

    public void Open()
    {
        if (panel == null || BattlePauseMenu.IsOpen || (game != null && game.IsGameEnded))
            return;

        panel.SetActive(true);
        IsOpen = true;
        if (pauseWhileOpen)
            Time.timeScale = 0f;
        Refresh();
    }

    public void Close()
    {
        if (panel != null)
            panel.SetActive(false);
        IsOpen = false;
        if (pauseWhileOpen && (game == null || !game.IsGameEnded))
            Time.timeScale = 1f;
    }

    // ---------------------------------------------------------------- buying

    public void Buy(int index)
    {
        if (index < 0 || index >= upgrades.Count || game == null)
            return;

        UpgradeDefinition def = upgrades[index];
        int level = levels[index];
        if (def.IsMaxed(level) || BlockedReason(def) != null)
            return;

        if (!game.TrySpend(def.CostForLevel(level)))
            return;

        levels[index]++;
        BattleAudio.PlayPurchase();

        switch (def.type)
        {
            case UpgradeType.TowerHealth:
                if (tower != null) tower.IncreaseMaxHealth(def.valuePerLevel);
                break;
            case UpgradeType.Repair:
                if (tower != null) tower.Heal(def.valuePerLevel);
                break;
        }

        ApplyStats();
        Refresh();
        if (index < rows.Count)
            StartCoroutine(Punch(rows[index].transform));
    }

    // Recalculates PlayerStats from the bought levels.
    void ApplyStats()
    {
        PlayerStats.Reset();
        for (int i = 0; i < upgrades.Count; i++)
        {
            UpgradeDefinition def = upgrades[i];
            float total = def.valuePerLevel * levels[i];
            switch (def.type)
            {
                case UpgradeType.Damage: PlayerStats.BonusClickDamage += Mathf.RoundToInt(total); break;
                case UpgradeType.CritChance: PlayerStats.CritChance += total; break;
                case UpgradeType.CritDamage: PlayerStats.CritMultiplier += total; break;
                case UpgradeType.Armor: PlayerStats.TowerArmor += total; break;
                case UpgradeType.GoldBonus: PlayerStats.CoinMultiplier += total; break;
                case UpgradeType.PiercingBallista: PlayerStats.ArmorPiercing = Mathf.Clamp01(total); break;
                case UpgradeType.StoneGuard: PlayerStats.StoneGuard = Mathf.Clamp01(total); break;
                case UpgradeType.Harpoon: PlayerStats.HarpoonPower = total; break;
                case UpgradeType.AnchorNet: PlayerStats.AnchorNetSlow = Mathf.Clamp01(total); break;
                case UpgradeType.GroundRod: PlayerStats.GroundRod = Mathf.Clamp01(total); break;
                case UpgradeType.ChainCoil: PlayerStats.ChainDamage = total; break;
                case UpgradeType.CoolingCannon: PlayerStats.CoolingPower = Mathf.Clamp01(total); break;
                case UpgradeType.HeatScreen: PlayerStats.HeatScreen = Mathf.Clamp01(total); break;
            }
        }
    }

    string BlockedReason(UpgradeDefinition def)
    {
        if (def.type == UpgradeType.Repair && tower != null && tower.IsFullHealth)
            return "FULL";
        return null;
    }

    // ---------------------------------------------------------------- display

    void Refresh()
    {
        int coins = game != null ? game.Coins : 0;
        if (coinsText != null)
            coinsText.text = coins.ToString();

        bool anyAffordable = false;

        for (int i = 0; i < upgrades.Count && i < rows.Count; i++)
        {
            UpgradeDefinition def = upgrades[i];
            int level = levels[i];
            bool maxed = def.IsMaxed(level);
            string blocked = BlockedReason(def);
            int price = def.CostForLevel(level);
            bool canBuy = !maxed && blocked == null && coins >= price;
            anyAffordable |= canBuy;

            rows[i].Show(def.icon, def.displayName, Describe(def, level, maxed), LevelLabel(def, level),
                price, canBuy, maxed, blocked);
        }

        if (affordableBadge != null)
            affordableBadge.SetActive(anyAffordable && !IsOpen);
    }

    string Describe(UpgradeDefinition def, int level, bool maxed)
    {
        float now = def.valuePerLevel * level;
        float next = def.valuePerLevel * (level + 1);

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
                float max = tower != null ? tower.MaxHealth : 100f;
                return maxed ? $"Max HP {max:0}" : $"Max HP {max:0} → {max + def.valuePerLevel:0}";
            case UpgradeType.Armor:
                return Step("Blocks damage ", "", now * 100f, next * 100f, "%", maxed);
            case UpgradeType.Repair:
                float hp = tower != null ? tower.CurrentHealth : 0f;
                float hpMax = tower != null ? tower.MaxHealth : 100f;
                return $"Restore {def.valuePerLevel:0} HP  ({hp:0}/{hpMax:0})";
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

    // "Crit chance 5% → 10%"  (prefix goes before both numbers, e.g. "×" or "+").
    static string Step(string label, string prefix, float now, float next, string unit, bool maxed)
    {
        return maxed
            ? $"{label}{prefix}{now:0.##}{unit}"
            : $"{label}{prefix}{now:0.##}{unit}  →  {prefix}{next:0.##}{unit}";
    }

    static string LevelLabel(UpgradeDefinition def, int level)
    {
        if (def.maxLevel > 0)
            return $"Lv {level}/{def.maxLevel}";
        return level > 0 ? $"x{level}" : "";
    }

    // Quick bump on the row that was just bought (unscaled: the game is paused).
    System.Collections.IEnumerator Punch(Transform row)
    {
        const float duration = 0.18f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float s = 1f + Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI) * 0.04f;
            row.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        row.localScale = Vector3.one;
    }
}
