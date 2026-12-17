using UnityEngine;

// List of the biome enemy prefabs (mountain, sea, storm, volcano and the wave specialists).
// The forest enemies are on the EnemySpawner instead. This asset lives in
// Resources/Doomspire so the spawning code can load it by name.
[CreateAssetMenu(menuName = "Doomspire/Enemy Prefab Catalog")]
public class EnemyPrefabCatalog : ScriptableObject
{
    public const string ResourcePath = "Doomspire/EnemyPrefabCatalog";

    [Tooltip("0 Stonecrab, 1 Cliffclimber, 2 Boulderhurler, 3 Granite Titan (boss)")]
    public GameObject[] mountain = new GameObject[4];
    [Tooltip("0 Shellguard, 1 Tide Eel, 2 Bubble Jelly, 3 Tide Kraken (boss), 4 Kraken Tentacle")]
    public GameObject[] sea = new GameObject[5];
    [Tooltip("0-4 wave enemies, 5 boss, 6 Power Pylon")]
    public GameObject[] storm = new GameObject[8];
    [Tooltip("0-4 wave enemies, 5 boss, 7 Lava Droplet (6 is empty)")]
    public GameObject[] volcano = new GameObject[8];
    [Tooltip("0 Bramble Boar, 1 Spore Archer, 2 Crystal Sentinel, 3 Scree Runner, 4 Reef Turtle, 5 Pearl Mender")]
    public GameObject[] specialists = new GameObject[6];

    static EnemyPrefabCatalog loaded;

    public static EnemyPrefabCatalog Get()
    {
        if (loaded == null) loaded = Resources.Load<EnemyPrefabCatalog>(ResourcePath);
        return loaded;
    }

    public static GameObject Mountain(int index)
    {
        if (Get() == null) return null;
        return Pick(Get().mountain, index);
    }

    public static GameObject Sea(int index)
    {
        if (Get() == null) return null;
        return Pick(Get().sea, index);
    }

    public static GameObject Storm(int index)
    {
        if (Get() == null) return null;
        return Pick(Get().storm, index);
    }

    public static GameObject Volcano(int index)
    {
        if (Get() == null) return null;
        return Pick(Get().volcano, index);
    }

    public static GameObject Specialist(int index)
    {
        if (Get() == null) return null;
        return Pick(Get().specialists, index);
    }

    // The prefab at index, or null when the list is too short or the slot is empty.
    static GameObject Pick(GameObject[] list, int index)
    {
        if (list == null || index < 0 || index >= list.Length) return null;
        return list[index];
    }

    // Makes an enemy from its prefab at position.
    // The prefabs face right (towards the tower from the left edge), so enemies from the right are flipped.
    public static GameObject Create(GameObject prefab, Vector3 position)
    {
        GameObject enemy = Instantiate(prefab, position, Quaternion.identity);
        if (position.x > 0f)
        {
            SpriteRenderer art = enemy.GetComponentInChildren<SpriteRenderer>();
            art.flipX = !art.flipX;
        }
        return enemy;
    }
}
