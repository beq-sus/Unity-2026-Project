using UnityEngine;

// Spawns the sea enemies (level 3) from their prefabs in Prefabs/Enemies/Sea.
internal sealed class SeaBiome
{
    internal const int Level = 3;

    internal GameObject Spawn(SeaEnemy.Kind kind, Vector3 position)
    {
        GameObject enemy = EnemyPrefabCatalog.Create(EnemyPrefabCatalog.Sea((int)kind), position);
        enemy.name = kind.ToString();
        // The kraken uses its biome to raise tentacles.
        enemy.GetComponent<SeaEnemy>().SetBiome(this);
        return enemy;
    }
}
