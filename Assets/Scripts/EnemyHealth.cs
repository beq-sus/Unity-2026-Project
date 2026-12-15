
using System;
using UnityEngine;
using UnityEngine.EventSystems;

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
    internal bool countsAsWaveKill = true;

    [Tooltip("How much of the spawner's per-wave growth this enemy gets (1 = all, 0.6 = 60%). Tanks use less.")]
    [Range(0f, 1f)] public float waveScaling = 1f;

    private int currentHealth;
    private EnemyHealthBar healthBar;

    public int CurrentHealth => currentHealth;
    public float HealthFraction => maxHealth > 0 ? (float)currentHealth / maxHealth : 0f;

    internal int RestoreHealth(int amount)
    {
        if (currentHealth <= 0 || currentHealth >= maxHealth || amount <= 0)
            return 0;
        int healed = Mathf.Min(amount, maxHealth - currentHealth);
        currentHealth += healed;
        return healed;
    }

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
        BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Spawn);

        if (showHealthBar)
        {
            healthBar = GetComponent<EnemyHealthBar>();
            if (healthBar == null)
                healthBar = gameObject.AddComponent<EnemyHealthBar>();
        }
    }

    public void OnWorldClick()
    {
        Hit();
    }

    // True when a click should not count as an attack (button, open upgrade panel).
    public static bool ClickBlocked()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return true;
        return BattlePauseMenu.IsOpen || UpgradeShop.IsOpen;
    }

    // One player click. extraMultiplier: e.g. ×2 for the boss's weak spot.
    // numberPosition: where the "-10" appears (defaults to above the health bar).
    public void Hit(float extraMultiplier = 1f, Vector3? numberPosition = null, bool weakSpot = false)
    {
        if (currentHealth <= 0 || ClickBlocked())
            return;

        // Spore clouds (Mushroom Sprout) weaken the player's attacks nearby.
        float multiplier = SporeCloud.AttackMultiplierAt(transform.position);
        multiplier *= damageTakenMultiplier * extraMultiplier;
        if (TryGetComponent(out MountainEnemy mountainEnemy))
            multiplier *= mountainEnemy.ClickMultiplier();
        if (TryGetComponent(out WaveSpecialist specialist))
            multiplier *= specialist.ClickMultiplier();
        if (TryGetComponent(out ElementalEnemy elemental))
        {
            float elementalMultiplier = elemental.ClickMultiplier(weakSpot);
            if (elementalMultiplier <= 0f)
            {
                elemental.OnShieldHit();
                return;
            }
            multiplier *= elementalMultiplier;
        }
        if (TryGetComponent(out SeaEnemy seaEnemy))
        {
            float seaMultiplier = seaEnemy.ClickMultiplier();
            if (seaMultiplier <= 0f)
            {
                seaEnemy.ShowShieldHint();
                return;
            }
            multiplier *= seaMultiplier;
        }

        // Damage upgrade + crit roll, then spores / golem / weak-spot modifiers.
        int baseDamage = PlayerStats.RollClickDamage(clickDamage, out bool crit);
        int damage = Mathf.Max(1, Mathf.RoundToInt(baseDamage * multiplier));
        if (seaEnemy != null)
            damage = seaEnemy.LimitDamage(damage);
        // Floating "-10": yellow "-20!" for a crit, green when spores weakened the hit,
        // orange (and bigger) when it hit harder.
        Color color = crit ? DamageNumber.Crit
                    : multiplier < 0.99f ? DamageNumber.Weakened
                    : multiplier > 1.01f ? DamageNumber.Boosted
                    : DamageNumber.Normal;
        float size = crit ? 1.45f : multiplier > 1.01f ? 1.2f : 1f;
        ReceiveDamage(damage, numberPosition ?? NumberPosition(), color, size, crit);
        if (elemental != null && damage > 0)
            elemental.OnPlayerHit(damage, weakSpot);
    }

    internal void TakeChainDamage(int damage)
    {
        if (currentHealth <= 0 || !TryGetComponent(out ElementalEnemy enemy))
            return;
        float resistance = enemy.ClickMultiplier();
        if (resistance > 0f)
            ReceiveDamage(Mathf.Max(1, Mathf.RoundToInt(damage * resistance)), NumberPosition(),
                new Color32(150, 235, 255, 255), 0.88f, false);
    }

    private void ReceiveDamage(int damage, Vector3 position, Color color, float size, bool crit)
    {
        if (currentHealth <= 0 || damage <= 0)
            return;

        currentHealth -= damage;
        if (currentHealth > 0)
            BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Hurt);
        DamageNumber.Spawn(position, damage, color, size, crit);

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
        BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Death);
        Died?.Invoke(this);
        if (!countsAsWaveKill)
        {
            Destroy(gameObject);
            return;
        }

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
