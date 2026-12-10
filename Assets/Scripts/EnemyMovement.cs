
using UnityEngine;

public class EnemyMovement : MonoBehaviour
{
    public TowerHealth target;
    public float speed = 1.5f;

    [Tooltip("Enemies spread up/down along the tower's foot by up to this much, so they don't stack.")]
    public float attackSpread = 0.25f;

    [Tooltip("Extra distance away from the wall, for big enemies so they don't overlap the tower.")]
    public float sideOffset = 0f;

    [Tooltip("Counts as arrived when this close to the attack point.")]
    public float arriveDistance = 0.05f;

    // True once the enemy stands at the foot of the tower (EnemyAttack starts hitting then).
    public bool HasArrived { get; private set; }
    internal float TravelSpeedScale { get; set; } = 1f;

    private float verticalOffset;

    void Start()
    {
        // Автоматически находим башню
        if (target == null)
        {
            target = FindFirstObjectByType<TowerHealth>();

            if (target == null)
                Debug.LogError("EnemyMovement: Tower not found!");
        }

        verticalOffset = Random.Range(-attackSpread, attackSpread);
    }

    void Update()
    {
        if (target == null)
            return;

        // Walk to the foot of the tower on our side, not to its centre (that is halfway up the wall).
        Vector2 point = target.GetAttackPoint(transform.position, verticalOffset);
        point.x += (transform.position.x < target.transform.position.x ? -1f : 1f) * sideOffset;
        Vector2 toPoint = point - (Vector2)transform.position;
        float distance = toPoint.magnitude;

        if (distance <= arriveDistance)
        {
            HasArrived = true;
            return;
        }

        HasArrived = false;

        float step = Mathf.Min(speed * TravelSpeedScale * Time.deltaTime, distance);
        transform.position += (Vector3)(toPoint / distance * step);
    }
}
