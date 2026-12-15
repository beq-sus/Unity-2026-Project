using UnityEngine;
using UnityEngine.EventSystems;

// Health of one enemy. The player clicks (or taps) the enemy to hurt it.
//
// Other scripts on the same enemy can react by having one of these methods:
//   void OnEnemyDamaged()  - called after every hit
//   void OnEnemyDied()     - called right before the enemy is destroyed
public class EnemyHealth : MonoBehaviour, IWorldClickable
{
    [Header("Enemy Stats")]
    public int maxHealth = 30;
    public int clickDamage = 10;
    public int rewardCoins = 25;

    [Tooltip("Clicks are multiplied by this (Mossback Golem raises it when its moss falls off).")]
    public float damageTakenMultiplier = 1f;

    [Tooltip("Show a health bar above this enemy.")]
    public bool showHealthBar = true;

    [Tooltip("How much of the spawner's per-wave growth this enemy gets (1 = all, 0.6 = 60%). Tanks use less.")]
    [Range(0f, 1f)] public float waveScaling = 1f;

    // false = killing this enemy gives no coins and does not count for the wave
    // (used for summoned helpers like slime droplets).
    [HideInInspector] public bool countsAsWaveKill = true;

    // Health right now. Other scripts read it; only this script changes it.
    [HideInInspector] public int currentHealth;

    private EnemyHealthBar healthBar;

    void Start()
    {
        currentHealth = maxHealth;
        BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Spawn);

        if (showHealthBar)
        {
            healthBar = GetComponent<EnemyHealthBar>();
            if (healthBar == null)
            {
                healthBar = gameObject.AddComponent<EnemyHealthBar>();
            }
        }
    }

    // 1 = full health, 0.5 = half, 0 = dead.
    public float GetHealthFraction()
    {
        if (maxHealth <= 0)
        {
            return 0f;
        }
        return (float)currentHealth / maxHealth;
    }

    // Heals up to "amount" HP (never above max). Returns how much was really healed.
    public int RestoreHealth(int amount)
    {
        if (currentHealth <= 0 || currentHealth >= maxHealth || amount <= 0)
        {
            return 0;
        }

        int healed = Mathf.Min(amount, maxHealth - currentHealth);
        currentHealth = currentHealth + healed;
        return healed;
    }

    // Called by EnemySpawner right after Instantiate (before Start), so the enemy
    // starts the wave with more HP, damage and reward.
    // The multipliers are for this wave (1.44 = +44%). waveScaling makes them weaker for tanks.
    public void ApplyWaveScaling(float healthMultiplier, float damageMultiplier, float rewardMultiplier)
    {
        maxHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * Soften(healthMultiplier)));
        rewardCoins = Mathf.Max(1, Mathf.RoundToInt(rewardCoins * Soften(rewardMultiplier)));

        EnemyAttack attack = GetComponent<EnemyAttack>();
        if (attack != null)
        {
            attack.damage = attack.damage * Soften(damageMultiplier);
        }
    }

    // waveScaling 1 keeps the multiplier, 0 turns it into 1 (no growth).
    float Soften(float multiplier)
    {
        return 1f + (multiplier - 1f) * waveScaling;
    }

    // WorldClickInput calls this when the player clicks this enemy.
    public void OnWorldClick()
    {
        Hit();
    }

    // True when a click should not count as an attack (clicked a button, or a menu is open).
    public static bool ClickBlocked()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
        {
            return true;
        }
        if (BattlePauseMenu.IsOpen || UpgradeShop.IsOpen)
        {
            return true;
        }
        return false;
    }

    // A normal click on the enemy.
    public void Hit()
    {
        HitWithBonus(1f, GetNumberPosition(), false);
    }

    // A click with an extra multiplier (the boss weak spot uses ×2).
    // numberPosition: where the floating "-10" appears.
    // weakSpot: true when the click landed on a weak spot.
    public void HitWithBonus(float extraMultiplier, Vector3 numberPosition, bool weakSpot)
    {
        if (currentHealth <= 0 || ClickBlocked())
        {
            return;
        }

        // Spore clouds (Mushroom Sprout) weaken the player's attacks nearby.
        float multiplier = SporeCloud.AttackMultiplierAt(transform.position);
        multiplier = multiplier * damageTakenMultiplier * extraMultiplier;

        // Special enemies change how much a click hurts them.
        MountainEnemy mountainEnemy = GetComponent<MountainEnemy>();
        if (mountainEnemy != null)
        {
            multiplier = multiplier * mountainEnemy.ClickMultiplier();
        }

        WaveSpecialist specialist = GetComponent<WaveSpecialist>();
        if (specialist != null)
        {
            multiplier = multiplier * specialist.ClickMultiplier();
        }

        ElementalEnemy elemental = GetComponent<ElementalEnemy>();
        if (elemental != null)
        {
            float elementalMultiplier = elemental.ClickMultiplier(weakSpot);
            if (elementalMultiplier <= 0f)
            {
                // Shield is up: the click does nothing.
                elemental.OnShieldHit();
                return;
            }
            multiplier = multiplier * elementalMultiplier;
        }

        SeaEnemy seaEnemy = GetComponent<SeaEnemy>();
        if (seaEnemy != null)
        {
            float seaMultiplier = seaEnemy.ClickMultiplier();
            if (seaMultiplier <= 0f)
            {
                seaEnemy.ShowShieldHint();
                return;
            }
            multiplier = multiplier * seaMultiplier;
        }

        // Damage upgrade + critical hit roll, then all the multipliers above.
        bool crit = PlayerStats.RollCrit();
        int baseDamage = PlayerStats.GetClickDamage(clickDamage, crit);
        int damage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * multiplier));
        if (seaEnemy != null)
        {
            damage = seaEnemy.LimitDamage(damage);
        }

        // Colour and size of the floating number:
        // yellow and big for a crit, green when weakened, orange when boosted.
        Color color = DamageNumber.Normal;
        float size = 1f;
        if (crit)
        {
            color = DamageNumber.Crit;
            size = 1.45f;
        }
        else if (multiplier < 0.99f)
        {
            color = DamageNumber.Weakened;
        }
        else if (multiplier > 1.01f)
        {
            color = DamageNumber.Boosted;
            size = 1.2f;
        }

        ReceiveDamage(damage, numberPosition, color, size, crit);

        if (elemental != null && damage > 0)
        {
            elemental.OnPlayerHit(damage, weakSpot);
        }
    }

    // Damage that jumps from another enemy (Chain Lightning upgrade). Only elemental enemies take it.
    public void TakeChainDamage(int damage)
    {
        if (currentHealth <= 0)
        {
            return;
        }

        ElementalEnemy elemental = GetComponent<ElementalEnemy>();
        if (elemental == null)
        {
            return;
        }

        float resistance = elemental.ClickMultiplier();
        if (resistance > 0f)
        {
            int chainDamage = Mathf.Max(1, Mathf.RoundToInt(damage * resistance));
            Color lightBlue = new Color32(150, 235, 255, 255);
            ReceiveDamage(chainDamage, GetNumberPosition(), lightBlue, 0.88f, false);
        }
    }

    void ReceiveDamage(int damage, Vector3 numberPosition, Color color, float size, bool crit)
    {
        if (currentHealth <= 0 || damage <= 0)
        {
            return;
        }

        currentHealth = currentHealth - damage;
        if (currentHealth > 0)
        {
            BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Hurt);
        }
        DamageNumber.Spawn(numberPosition, damage, color, size, crit);

        // Tell the other scripts on this enemy (health bar, boss, golem...) that it was hit.
        SendMessage("OnEnemyDamaged", SendMessageOptions.DontRequireReceiver);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // Just above the health bar, or a little above the enemy when it has no bar.
    Vector3 GetNumberPosition()
    {
        if (healthBar != null)
        {
            return healthBar.TopPosition;
        }
        return transform.position + Vector3.up * 0.5f;
    }

    void Die()
    {
        BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Death);

        // Tell the other scripts on this enemy (wolf pack, mushroom spores...) that it died.
        SendMessage("OnEnemyDied", SendMessageOptions.DontRequireReceiver);

        if (countsAsWaveKill)
        {
            if (GameManager.Instance != null)
            {
                // Gold Bonus upgrade; "+12" pops up where the enemy died.
                int reward = PlayerStats.ApplyCoinBonus(rewardCoins);
                GameManager.Instance.EnemyDefeated(reward);
                DamageNumber.SpawnText(transform.position + Vector3.up * 0.2f, "+" + reward, DamageNumber.Coins, 0.9f);
            }
            else
            {
                Debug.LogError("GameManager not found!");
            }
        }

        Destroy(gameObject);
    }
}
