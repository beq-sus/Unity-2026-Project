
using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class EnemyHealth : MonoBehaviour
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

    private int currentHealth;
    private EnemyHealthBar healthBar;

    public int CurrentHealth => currentHealth;
    public float HealthFraction => maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;

    // Fired after a click hits this enemy (and it survives or dies).
    public event Action<EnemyHealth> Damaged;

    // Fired once, right before the enemy is destroyed by the player.
    public event Action<EnemyHealth> Died;

    // Called by EnemySpawner right after Instantiate (before Start), so the enemy
    // starts the wave with more HP, damage and reward. Multipliers are for this wave
    // (e.g. 1.44 = +44%); waveScaling softens them for tanks.
    public void ApplyWaveScaling(float healthMultiplier, float damageMultiplier, float rewardMultiplier)
    {
        float Soften(float m) => 1f + (m - 1f) * waveScaling;

        maxHealth = Mathf.Max(1, Mathf.RoundToInt(maxHealth * Soften(healthMultiplier)));
        rewardCoins = Mathf.Max(1, Mathf.RoundToInt(rewardCoins * Soften(rewardMultiplier)));

        EnemyAttack attack = GetComponent<EnemyAttack>();
        if (attack != null)
            attack.damage *= Soften(damageMultiplier);
    }

    void Start()
    {
        currentHealth = maxHealth;

        if (showHealthBar)
        {
            healthBar = GetComponent<EnemyHealthBar>();
            if (healthBar == null)
                healthBar = gameObject.AddComponent<EnemyHealthBar>();
        }
    }

    void OnMouseDown()
    {
        Hit();
    }

    // True when a click should not count as an attack (button, open upgrade panel).
    public static bool ClickBlocked()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return true;
        return UpgradeShop.IsOpen;
    }

    // One player click. extraMultiplier: e.g. ×2 for the boss's weak spot.
    // numberPosition: where the "-10" appears (defaults to above the health bar).
    public void Hit(float extraMultiplier = 1f, Vector3? numberPosition = null)
    {
        if (currentHealth <= 0 || ClickBlocked())
            return;

        // Spore clouds (Mushroom Sprout) weaken the player's attacks nearby.
        float multiplier = SporeCloud.AttackMultiplierAt(transform.position);
        multiplier *= damageTakenMultiplier * extraMultiplier;

        // Damage upgrade + crit roll, then spores / golem / weak-spot modifiers.
        int baseDamage = PlayerStats.RollClickDamage(clickDamage, out bool crit);
        int damage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * multiplier));
        currentHealth -= damage;

        // Floating "-10": yellow "-20!" for a crit, green when spores weakened the hit,
        // orange (and bigger) when it hit harder.
        Color color = crit ? DamageNumber.Crit
                    : multiplier < 0.99f ? DamageNumber.Weakened
                    : multiplier > 1.01f ? DamageNumber.Boosted
                    : DamageNumber.Normal;
        float size = crit ? 1.45f : multiplier > 1.01f ? 1.2f : 1f;
        DamageNumber.Spawn(numberPosition ?? NumberPosition(), damage, color, size, crit);

        Damaged?.Invoke(this);

        Debug.Log("Enemy HP: " + currentHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    Vector3 NumberPosition()
    {
        return healthBar != null
            ? healthBar.TopPosition
            : transform.position + Vector3.up * 0.5f;
    }

    void Die()
    {
        Died?.Invoke(this);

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

        Destroy(gameObject);
    }
}
