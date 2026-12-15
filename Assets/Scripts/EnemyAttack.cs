using UnityEngine;

// Hits the tower every attackInterval seconds once the enemy has reached it.
public class EnemyAttack : MonoBehaviour
{
    public TowerHealth target;
    public float damage = 10f;
    public float attackInterval = 1f;
    public float attackRange = 1.05f;
    [Tooltip("Optional delay between special attacks. -1 keeps the enemy default.")]
    [Min(-1)] public float specialCooldown = -1f;

    [Min(-1)] public float specialWindup = -1f;
    [Min(-1)] public float specialDuration = -1f;
    [Min(-1)] public int specialAmount = -1;

    internal float SpecialWindup(float fallback) => specialWindup > 0f ? specialWindup : fallback;
    internal float SpecialDuration(float fallback) => specialDuration > 0f ? specialDuration : fallback;
    internal int SpecialAmount(int fallback) => specialAmount >= 0 ? specialAmount : fallback;
    internal float SpecialCooldown(float fallback) => specialCooldown > 0f ? specialCooldown : fallback;

    private float timer = 0f;
    private bool windingUp = false;

    private EnemyMovement movement;
    private MountainEnemy mountain;
    private EnemyVisual visual;

    void Start()
    {
        movement = GetComponent<EnemyMovement>();
        mountain = GetComponent<MountainEnemy>();
        visual = GetComponent<EnemyVisual>();

        // Find the tower automatically.
        if (target == null)
        {
            target = FindFirstObjectByType<TowerHealth>();
            if (target == null) Debug.LogError("EnemyAttack: Tower not found!");
        }
    }

    void Update()
    {
        if (target == null) return;

        if (!IsInRange())
        {
            timer = 0f;
            windingUp = false;
            return;
        }

        timer = timer + Time.deltaTime;

        // Start the swing animation a moment (0.32 s) before the hit lands.
        float windUpTime = Mathf.Max(0f, attackInterval - 0.32f);
        if (visual != null && !windingUp && timer >= windUpTime)
        {
            windingUp = true;
            visual.PlayMelee(Mathf.Max(0f, attackInterval - timer));
        }

        if (timer >= attackInterval)
        {
            timer = 0f;
            windingUp = false;

            if (visual != null) visual.PlayMeleeImpact();
            if (mountain != null) mountain.PlayMeleeStrike();
            BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Attack);
            target.TakeDamage(damage, transform.position);
        }
    }

    // Attack once standing at the foot of the tower.
    // (Without EnemyMovement, use the distance from the tower's centre instead.)
    bool IsInRange()
    {
        if (movement != null) return movement.hasArrived;
        float distance = Vector2.Distance(transform.position, target.transform.position);
        return distance <= attackRange;
    }
}
