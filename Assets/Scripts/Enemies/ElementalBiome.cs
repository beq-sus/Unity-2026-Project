using UnityEngine;

// Spawns the storm (level 4) and volcano (level 5) enemies from their prefabs
// in Prefabs/Enemies/Storm and Prefabs/Enemies/Volcano.
internal sealed class ElementalBiome
{
    internal const int StormLevel = 4;
    internal const int VolcanoLevel = 5;
    internal const int BossSlot = 5;
    internal const int PylonSlot = 6;
    internal const int DropletSlot = 7;
    private static readonly string[] StormNames =
        { "SPARK WISP", "STORM DRONE", "THUNDER GOLEM", "COIL SCARAB", "LIGHTNING MAGE", "STORM WARDEN", "POWER PYLON" };
    private static readonly string[] VolcanoNames =
        { "ASH IMP", "LAVA SLIME", "OBSIDIAN GUARD", "EMBER CENTIPEDE", "EMBER SALAMANDER", "MAGMAHORN", "", "LAVA DROPLET" };

    private readonly EnemySpawner spawner;
    internal bool IsStorm { get; }

    internal ElementalBiome(int level, EnemySpawner owner)
    {
        IsStorm = level == StormLevel;
        spawner = owner;
    }

    internal string Name(int slot) => (IsStorm ? StormNames : VolcanoNames)[slot];

    internal GameObject Spawn(int slot, Vector3 position)
    {
        GameObject prefab = IsStorm ? EnemyPrefabCatalog.Storm(slot) : EnemyPrefabCatalog.Volcano(slot);
        GameObject enemy = EnemyPrefabCatalog.Create(prefab, position);
        enemy.name = Name(slot);
        // Pylons, droplets and the boss name come from the biome.
        enemy.GetComponent<ElementalEnemy>().SetBiome(this);
        return enemy;
    }

    internal void SpawnDroplets(Vector3 position, int count)
    {
        for (int j = 0; j < count; j++)
        {
            GameObject droplet = Spawn(DropletSlot, position + Vector3.up * ((j - (count - 1) * 0.5f) * 0.46f));
            spawner.TrackWaveEnemy(droplet);
        }
    }
}
