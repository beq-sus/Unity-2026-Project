using UnityEngine;
using UnityEngine.UI;

// Health of the player's tower. Enemies call TakeDamage; at 0 HP the level is lost.
public class TowerHealth : MonoBehaviour
{
    public float maxHealth = 100f;
    public RectTransform hpFill;
    public Image hpFillImage;

    [Header("Where enemies stand to attack")]
    [Tooltip("Height of the attack line above the bottom of the tower sprite, as a share of the sprite height.")]
    public float attackLineHeight = 0.1f;
    [Tooltip("How far out from the tower's centre enemies stand, as a share of the sprite's half width.")]
    public float attackSideDistance = 0.95f;

    // Health right now. Other scripts read it; only this script changes it.
    [HideInInspector] public float currentHealth;

    private SpriteRenderer spriteRenderer;
    private TowerDamageVisuals damageVisuals;
    private float fullWidth;
    private bool useStyledHealthBar;

    void Awake()
    {
        // Extra HP from the skill tree.
        maxHealth = maxHealth + SkillTree.BonusTowerHealth;

        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && spriteRenderer.sprite != null && spriteRenderer.enabled)
        {
            damageVisuals = gameObject.AddComponent<TowerDamageVisuals>();
            damageVisuals.Initialize(spriteRenderer);
        }
    }

    void Start()
    {
        currentHealth = maxHealth;
        useStyledHealthBar = TowerHealthBarArt.Apply(hpFillImage);

        if (hpFill != null)
        {
            fullWidth = hpFill.rect.width;
        }

        UpdateHealthBar();
    }

    public bool IsFullHealth()
    {
        return currentHealth >= maxHealth;
    }

    // Upgrade: raises max HP and heals by the same amount.
    public void IncreaseMaxHealth(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }
        maxHealth = maxHealth + amount;
        currentHealth = currentHealth + amount;
        UpdateHealthBar();
    }

    // Upgrade: repair. Never goes above max HP.
    public void Heal(float amount)
    {
        if (amount <= 0f || currentHealth <= 0f)
        {
            return;
        }
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        UpdateHealthBar();
    }

    // The tower sprite's rectangle in world space.
    public Bounds GetBounds()
    {
        if (spriteRenderer != null)
        {
            return spriteRenderer.bounds;
        }
        return new Bounds(transform.position, Vector3.one);
    }

    // Point at the foot of the tower, on the side the attacker comes from.
    // verticalOffset lets enemies spread out a little instead of stacking on one spot.
    public Vector2 GetAttackPoint(Vector2 attackerPosition, float verticalOffset)
    {
        Bounds b = GetBounds();

        float side = 1f;
        if (attackerPosition.x < b.center.x)
        {
            side = -1f;
        }

        float x = b.center.x + side * b.extents.x * attackSideDistance;
        float y = b.min.y + b.size.y * attackLineHeight + verticalOffset;
        return new Vector2(x, y);
    }

    // Damage with no known attacker: the number appears somewhere on the wall.
    public void TakeDamage(float damage)
    {
        ApplyDamage(damage, Vector3.zero, false);
    }

    // Damage from an enemy at attackerPosition: the number appears next to that enemy.
    public void TakeDamage(float damage, Vector3 attackerPosition)
    {
        ApplyDamage(damage, attackerPosition, true);
    }

    void ApplyDamage(float damage, Vector3 attackerPosition, bool hasAttacker)
    {
        if (currentHealth <= 0 || BattlePauseMenu.IsOpen)
        {
            return;
        }
        if (GameManager.Instance != null && GameManager.Instance.IsGameEnded)
        {
            return;
        }

        // Armor upgrade soaks up part of every hit.
        damage = PlayerStats.ApplyArmor(damage);
        if (damage <= 0f)
        {
            return;
        }

        currentHealth = currentHealth - damage;
        if (currentHealth > 0)
        {
            BattleAudio.PlayTowerHit();
        }
        else
        {
            BattleAudio.PlayTowerCollapse();
            currentHealth = 0f;
        }

        ShowDamageNumber(damage, attackerPosition, hasAttacker);
        UpdateHealthBar();

        if (damageVisuals != null)
        {
            float fraction = Mathf.Clamp01(currentHealth / maxHealth);
            if (hasAttacker)
            {
                damageVisuals.Hit(fraction, attackerPosition);
            }
            else
            {
                damageVisuals.Hit(fraction, null);
            }
        }

        if (currentHealth <= 0)
        {
            Debug.Log("GAME OVER! Tower destroyed!");
            if (GameManager.Instance != null)
            {
                GameManager.Instance.LoseGame();
            }
        }
    }

    // Red "-10" between the tower and the enemy that hit it (or on the wall if we don't know who).
    void ShowDamageNumber(float damage, Vector3 attackerPosition, bool hasAttacker)
    {
        Bounds b = GetBounds();
        Vector3 position;

        if (hasAttacker)
        {
            float side = 1f;
            if (attackerPosition.x < b.center.x)
            {
                side = -1f;
            }
            position = new Vector3(b.center.x + side * b.extents.x * 0.55f, attackerPosition.y + 0.75f, 0f);
        }
        else
        {
            float x = b.center.x + Random.Range(-0.35f, 0.35f) * b.extents.x;
            float y = b.center.y + Random.Range(-0.3f, 0f) * b.extents.y;
            position = new Vector3(x, y, 0f);
        }

        DamageNumber.Spawn(position, Mathf.RoundToInt(damage), DamageNumber.TowerHit, 1.2f);
    }

    void UpdateHealthBar()
    {
        float percentage = 0f;
        if (maxHealth > 0f)
        {
            percentage = Mathf.Clamp01(currentHealth / maxHealth);
        }

        if (damageVisuals != null)
        {
            damageVisuals.SetHealth(percentage);
        }
        if (hpFill == null)
        {
            return;
        }

        if (useStyledHealthBar)
        {
            hpFillImage.fillAmount = percentage;
        }
        else
        {
            hpFill.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, fullWidth * percentage);
        }

        // Green above half, orange above 20%, red below.
        if (hpFillImage != null)
        {
            if (percentage > 0.5f)
            {
                hpFillImage.color = new Color32(148, 218, 74, 255);
            }
            else if (percentage > 0.2f)
            {
                hpFillImage.color = new Color32(255, 192, 63, 255);
            }
            else
            {
                hpFillImage.color = new Color32(245, 89, 67, 255);
            }
        }
    }
}
