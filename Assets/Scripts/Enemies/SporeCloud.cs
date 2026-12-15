using System.Collections.Generic;
using UnityEngine;

// A short-lived puff of spores left behind by a dying Mushroom Sprout.
// While it lingers:
//   - attacks on anything inside it are weaker: player clicks (EnemyHealth) deal less damage,
//     and tower fire, once the game has it, should scale its fire rate / damage with AttackMultiplierAt();
//   - if it touches the tower, it poisons it: towerDamage every damageInterval seconds.
public class SporeCloud : MonoBehaviour
{
    static readonly List<SporeCloud> active = new List<SporeCloud>();

    [Tooltip("World-space radius of the slow area.")]
    public float radius = 1.3f;

    [Tooltip("How long the cloud lasts, in seconds.")]
    public float duration = 2.5f;

    [Tooltip("Attacks inside the cloud are multiplied by this (0.5 = half damage / half fire rate).")]
    [Range(0.1f, 1f)]
    public float attackMultiplier = 0.5f;

    [Header("Poison (tower)")]
    [Tooltip("Damage to the tower per tick while the cloud touches it. 0 = no poison.")]
    public float towerDamage = 2f;

    [Tooltip("Seconds between poison ticks.")]
    public float damageInterval = 0.5f;

    [Header("Visual")]
    public SpriteRenderer visual;
    [Tooltip("Share of the sprite's width that the puff actually covers.")]
    public float spriteFill = 0.85f;
    public float spinSpeed = 20f;

    float age;
    float baseAlpha = 1f;
    float damageTimer;
    TowerHealth tower;

    // Smallest multiplier among all clouds covering this point (1 = no clouds here).
    public static float AttackMultiplierAt(Vector2 position)
    {
        float result = 1f;
        foreach (SporeCloud cloud in active)
        {
            if (cloud != null && cloud.Covers(position))
                result = Mathf.Min(result, cloud.attackMultiplier);
        }
        return result;
    }

    public bool Covers(Vector2 position)
    {
        return ((Vector2)transform.position - position).sqrMagnitude <= radius * radius;
    }

    void OnEnable() => active.Add(this);
    void OnDisable() => active.Remove(this);

    void Start()
    {
        if (visual != null)
            baseAlpha = visual.color.a;
        tower = FindFirstObjectByType<TowerHealth>();
        UpdateVisual();
    }

    // Touching = the cloud's circle overlaps the tower's sprite rectangle.
    public bool TouchesTower()
    {
        if (tower == null)
            return false;

        Bounds b = tower.GetBounds();
        Vector2 c = transform.position;
        Vector2 closest = new Vector2(
            Mathf.Clamp(c.x, b.min.x, b.max.x),
            Mathf.Clamp(c.y, b.min.y, b.max.y));
        return (closest - c).sqrMagnitude <= radius * radius;
    }

    void PoisonTower()
    {
        if (towerDamage <= 0f || tower == null)
            return;

        damageTimer += Time.deltaTime;
        if (damageTimer < damageInterval)
            return;
        damageTimer -= damageInterval;

        if (TouchesTower())
            tower.TakeDamage(towerDamage, transform.position);
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= duration)
        {
            Destroy(gameObject);
            return;
        }
        PoisonTower();
        UpdateVisual();
    }

    void UpdateVisual()
    {
        if (visual == null)
            return;

        float t = age / duration;

        // Pops out fast, then slowly swells while it fades away.
        float grow = Mathf.Lerp(0.4f, 1f, Mathf.Clamp01(t / 0.15f)) + t * 0.1f;
        float diameter = radius * 2f / Mathf.Max(0.01f, spriteFill);
        float spriteWidth = visual.sprite != null ? visual.sprite.bounds.size.x : 1f;
        float scale = diameter / Mathf.Max(0.01f, spriteWidth) * grow;
        visual.transform.localScale = new Vector3(scale, scale, 1f);
        visual.transform.Rotate(0f, 0f, spinSpeed * Time.deltaTime);

        float fade = t < 0.7f ? 1f : 1f - (t - 0.7f) / 0.3f;
        Color c = visual.color;
        c.a = baseAlpha * fade;
        visual.color = c;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0.7f, 0.85f, 0.3f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
