using System.Collections.Generic;
using UnityEngine;

// Thorn Wolf — fast runner that comes in packs (EnemySpawner spawns 3–5 from one side).
// Twist: when a wolf dies, the rest of its pack get faster.
[RequireComponent(typeof(EnemyHealth))]
[RequireComponent(typeof(EnemyMovement))]
public class ThornWolf : MonoBehaviour
{
    [Tooltip("Each pack member that dies makes the others this much faster (0.3 = +30%).")]
    public float speedBonusPerDeath = 0.3f;

    [Tooltip("Speed never goes above base speed times this.")]
    public float maxSpeedMultiplier = 2.2f;

    [Tooltip("Colour flash when the wolf speeds up.")]
    public Color enrageColor = new Color(1f, 0.45f, 0.35f);

    List<ThornWolf> pack;
    EnemyMovement movement;
    EnemyVisual visual;
    float baseSpeed;
    float speedMultiplier = 1f;

    // Called by EnemySpawner with all members of one pack.
    public static void FormPack(List<ThornWolf> members)
    {
        var shared = new List<ThornWolf>(members);
        foreach (ThornWolf wolf in members)
            wolf.pack = shared;
    }

    void Awake()
    {
        movement = GetComponent<EnemyMovement>();
        visual = GetComponent<EnemyVisual>();
        baseSpeed = movement.speed;
    }

    // Sent by EnemyHealth right before this enemy is destroyed.
    void OnEnemyDied()
    {
        if (pack == null)
            return;

        pack.Remove(this);
        foreach (ThornWolf other in pack)
        {
            if (other != null)
                other.SpeedUp();
        }
    }

    void SpeedUp()
    {
        speedMultiplier = Mathf.Min(speedMultiplier + speedBonusPerDeath, maxSpeedMultiplier);
        movement.speed = baseSpeed * speedMultiplier;

        if (visual != null)
        {
            visual.animationSpeed = speedMultiplier;
            visual.Flash(enrageColor, 0.6f);
        }
    }
}
