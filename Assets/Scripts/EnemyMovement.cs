using UnityEngine;

// Walks the enemy to the foot of the tower.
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

    // true once the enemy stands at the foot of the tower (EnemyAttack starts hitting then).
    [HideInInspector] public bool hasArrived;

    // Other scripts change this to slow down (0.5), stop (0) or speed up (2) the enemy.
    [HideInInspector] public float travelSpeedScale = 1f;

    private float verticalOffset;

    void Start()
    {
        // Find the tower automatically.
        if (target == null)
        {
            target = FindFirstObjectByType<TowerHealth>();
            if (target == null)
            {
                Debug.LogError("EnemyMovement: Tower not found!");
            }
        }

        verticalOffset = Random.Range(-attackSpread, attackSpread);
    }

    void Update()
    {
        if (target == null)
        {
            return;
        }

        // Walk to the foot of the tower on our side, not to its centre (that is halfway up the wall).
        Vector2 point = target.GetAttackPoint(transform.position, verticalOffset);
        if (transform.position.x < target.transform.position.x)
        {
            point.x = point.x - sideOffset;
        }
        else
        {
            point.x = point.x + sideOffset;
        }

        Vector3 destination = new Vector3(point.x, point.y, transform.position.z);

        if (Vector3.Distance(transform.position, destination) <= arriveDistance)
        {
            hasArrived = true;
            return;
        }

        hasArrived = false;
        float step = speed * travelSpeedScale * Time.deltaTime;
        transform.position = Vector3.MoveTowards(transform.position, destination, step);
    }
}
