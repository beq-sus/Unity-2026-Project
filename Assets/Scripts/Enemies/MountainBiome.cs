using UnityEngine;

// Spawns the mountain enemies (level 2) from their prefabs in Prefabs/Enemies/Mountain.
internal sealed class MountainBiome
{
    internal const int Level = 2;

    internal GameObject Spawn(int index, Vector3 position)
    {
        GameObject enemy = EnemyPrefabCatalog.Create(EnemyPrefabCatalog.Mountain(index), position);
        enemy.name = ((MountainEnemy.Kind)index).ToString();
        return enemy;
    }
}
