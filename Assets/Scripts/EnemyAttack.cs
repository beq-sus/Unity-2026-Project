
using UnityEngine;

public class EnemyAttack : MonoBehaviour
{
    public TowerHealth target;
    public float damage = 10f;
    public float attackInterval = 1f;
    public float attackRange = 1.05f;

    private float timer = 0f;
    private EnemyMovement movement;

    void Start()
    {
        movement = GetComponent<EnemyMovement>();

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
            return;
        }

        timer += Time.deltaTime;

        if (timer >= attackInterval)
        {
            timer = 0f;
            target.TakeDamage(damage, transform.position);
        }
    }
}
