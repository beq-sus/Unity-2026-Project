using UnityEngine;
using UnityEngine.UI;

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

    private SpriteRenderer spriteRenderer;

    private float currentHealth;
    private float fullWidth;

    void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public float CurrentHealth => currentHealth;
    public float MaxHealth => maxHealth;
    public bool IsFullHealth => currentHealth >= maxHealth;

    // Upgrade: raises max HP and heals by the same amount.
    public void IncreaseMaxHealth(float amount)
    {
        if (amount <= 0f) return;
        maxHealth += amount;
        currentHealth += amount;
        UpdateHealthBar();
    }

    // Upgrade: repair. Never goes above max HP.
    public void Heal(float amount)
    {
        if (amount <= 0f || currentHealth <= 0f) return;
        currentHealth = Mathf.Min(maxHealth, currentHealth + amount);
        UpdateHealthBar();
    }

    // The tower sprite's rectangle in world space.
    public Bounds Bounds => spriteRenderer != null
        ? spriteRenderer.bounds
        : new Bounds(transform.position, Vector3.one);

    // Point at the foot of the tower, on the side the attacker comes from.
    // verticalOffset lets enemies spread out a little instead of stacking on one spot.
    public Vector2 GetAttackPoint(Vector2 attackerPosition, float verticalOffset)
    {
        Bounds b = spriteRenderer != null
            ? spriteRenderer.bounds
            : new Bounds(transform.position, Vector3.one);

        float side = attackerPosition.x < b.center.x ? -1f : 1f;
        float x = b.center.x + side * b.extents.x * attackSideDistance;
        float y = b.min.y + b.size.y * attackLineHeight + verticalOffset;
        return new Vector2(x, y);
    }

    void Start()
    {
        currentHealth = maxHealth;

        if (hpFill != null)
        {
            fullWidth = hpFill.rect.width;
        }

        UpdateHealthBar();
    }

    public void TakeDamage(float damage)
    {
        TakeDamage(damage, null);
    }

    // attackerPosition: where the hit came from, so the damage number appears next to that enemy.
    // numberColor: colour of the damage number (red by default; spore poison is green).
    public void TakeDamage(float damage, Vector3? attackerPosition, Color? numberColor = null)
    {
        if (currentHealth <= 0) return;

        if (GameManager.Instance != null &&
            GameManager.Instance.IsGameEnded)
            return;

        // Armor upgrade soaks up part of every hit.
        damage = PlayerStats.ApplyArmor(damage);

        currentHealth -= damage;
        currentHealth = Mathf.Max(currentHealth, 0f);

        ShowDamageNumber(damage, attackerPosition, numberColor ?? DamageNumber.TowerHit);

        UpdateHealthBar();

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
    void ShowDamageNumber(float damage, Vector3? attackerPosition, Color color)
    {
        Bounds b = spriteRenderer != null
            ? spriteRenderer.bounds
            : new Bounds(transform.position, Vector3.one);

        Vector3 position;
        if (attackerPosition.HasValue)
        {
            Vector3 a = attackerPosition.Value;
            float side = a.x < b.center.x ? -1f : 1f;
            position = new Vector3(b.center.x + side * b.extents.x * 0.55f, a.y + 0.75f, 0f);
        }
        else
        {
            position = new Vector3(
                b.center.x + Random.Range(-0.35f, 0.35f) * b.extents.x,
                b.center.y + Random.Range(-0.3f, 0f) * b.extents.y,
                0f);
        }

        DamageNumber.Spawn(position, Mathf.RoundToInt(damage), color, 1.2f);
    }

    void UpdateHealthBar()
    {
        if (hpFill == null) return;

        float percentage = maxHealth > 0f
            ? Mathf.Clamp01(currentHealth / maxHealth)
            : 0f;

        hpFill.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal,
            fullWidth * percentage
        );

        if (hpFillImage != null)
        {
            if (percentage > 0.5f)
                hpFillImage.color = Color.green;
            else if (percentage > 0.2f)
                hpFillImage.color = Color.yellow;
            else
                hpFillImage.color = Color.red;
        }
    }
}
