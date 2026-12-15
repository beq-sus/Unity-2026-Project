
using UnityEngine;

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
    private EnemyMovement movement;
    private MountainEnemy mountain;
    private EnemyVisual visual;
    private bool windingUp;

    void Start()
    {
        movement = GetComponent<EnemyMovement>();
        mountain = GetComponent<MountainEnemy>();
        visual = GetComponent<EnemyVisual>();

        // Автоматически находим башню
        if (target == null)
        {
            target = FindFirstObjectByType<TowerHealth>();

            if (target == null)
                Debug.LogError("EnemyAttack: Tower not found!");
        }
    }

    void Update()
    {
        if (target == null)
            return;

        // Attack once standing at the foot of the tower.
        // (Without EnemyMovement, fall back to the distance from the tower's centre.)
        bool inRange = movement != null
            ? movement.HasArrived
            : Vector2.Distance(transform.position, target.transform.position) <= attackRange;

        if (!inRange)
        {
            timer = 0f;
            windingUp = false;
            return;
        }

        timer += Time.deltaTime;
        if (visual != null && !windingUp && timer >= Mathf.Max(0f, attackInterval - 0.32f))
        {
            windingUp = true;
            visual.PlayMelee(Mathf.Max(0f, attackInterval - timer));
        }

        if (timer >= attackInterval)
        {
            timer = 0f;
            windingUp = false;
            if (visual != null)
                visual.PlayMeleeImpact();
            if (mountain != null)
                mountain.PlayMeleeStrike();
            BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Attack);
            target.TakeDamage(damage, transform.position);
        }
    }
}
