using UnityEngine;

// Mushroom Sprout — the basic grunt.
// Walks at the tower (EnemyMovement), bites it on contact (EnemyAttack), dies in two clicks (EnemyHealth),
// waddles via EnemyVisual. This component adds the twist:
// from wave `sporesFromWave` on, it bursts into a SporeCloud when it dies.
[RequireComponent(typeof(EnemyHealth))]
public class MushroomSprout : MonoBehaviour
{
    [Header("Spores (later waves)")]
    public SporeCloud sporeCloudPrefab;
    public int sporesFromWave = 2;

    void Awake()
    {
        GetComponent<EnemyHealth>().Died += OnDied;
    }

    void OnDied(EnemyHealth _)
    {
        if (sporeCloudPrefab == null || EnemySpawner.CurrentWave < sporesFromWave)
            return;

        Instantiate(sporeCloudPrefab, transform.position, Quaternion.identity);
    }
}
