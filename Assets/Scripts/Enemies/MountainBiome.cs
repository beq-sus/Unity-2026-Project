using UnityEngine;

internal sealed class MountainBiome
{
    internal const int Level = 2;
    private static readonly Rect[] EnemyCrops =
    {
        new Rect(0f, 0.035f, 0.233f, 0.49f),
        new Rect(0.253f, 0.035f, 0.454f - 0.253f, 0.73f),
        new Rect(0.474f, 0.035f, 0.662f - 0.474f, 0.91f),
        new Rect(0.681f, 0.032f, 0.319f, 0.96f)
    };

    private static Sprite arena;
    private static Sprite[] sprites;
    private static Sprite[] crabWalk;
    private static Sprite[] boulderWalk;
    private readonly SpriteRenderer reference;

    internal MountainBiome(GameObject forestEnemy)
    {
        reference = forestEnemy.GetComponentInChildren<SpriteRenderer>(true);
        LoadSprites();
    }

    internal void ApplyArena()
    {
        SpriteRenderer background = GameObject.Find("ForestBackground")?.GetComponent<SpriteRenderer>();
        if (background == null || background.sprite == null)
            return;

        if (arena == null)
        {
            Texture2D texture = Resources.Load<Texture2D>("Doomspire/MountainArena");
            if (texture == null)
                return;

            arena = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), texture.width / background.sprite.bounds.size.x);
        }
        background.sprite = arena;
    }

    internal GameObject Spawn(int index, Vector3 position)
    {
        var kind = (MountainEnemy.Kind)index;
        var enemy = new GameObject(kind.ToString());
        enemy.transform.position = position;

        var visual = new GameObject("Visual");
        visual.transform.SetParent(enemy.transform, false);
        var art = visual.AddComponent<SpriteRenderer>();
        Sprite[] motion = index < 2 ? EnemyMotionArt.Load("MountainCoreMotionA", 1.04f, 1.28f)
            : EnemyMotionArt.Load("MountainCoreMotionB", 2.05f, 2.75f);
        int startFrame = index % 2 * 4;
        Sprite sprite = motion != null ? motion[startFrame] : sprites[index];
        art.sprite = sprite != null ? sprite : reference?.sprite;
        if (reference != null)
        {
            art.sharedMaterial = reference.sharedMaterial;
            art.sortingLayerID = reference.sortingLayerID;
            art.sortingOrder = reference.sortingOrder;
        }
        art.flipX = motion != null ? position.x > 0f : position.x < 0f;

        var collider = enemy.AddComponent<BoxCollider2D>();
        if (art.sprite != null)
        {
            collider.size = art.sprite.bounds.size * 0.85f;
            collider.offset = art.sprite.bounds.center;
        }

        var health = enemy.AddComponent<EnemyHealth>();
        var movement = enemy.AddComponent<EnemyMovement>();
        var attack = enemy.AddComponent<EnemyAttack>();
        var behavior = enemy.AddComponent<MountainEnemy>();
        Sprite[] walking = kind switch
        {
            MountainEnemy.Kind.Stonecrab => crabWalk,
            MountainEnemy.Kind.Boulderhurler => boulderWalk,
            _ => null
        };
        if (motion != null)
            walking = new[] { motion[startFrame], motion[startFrame + 1] };
        behavior.Initialize(kind, art, collider, health, movement, attack, walking,
            motion != null ? motion[startFrame + 2] : null, motion != null ? motion[startFrame + 3] : null);
        return enemy;
    }

    private static void LoadSprites()
    {
        if (sprites != null && sprites[0] != null)
            return;

        sprites = new Sprite[EnemyCrops.Length];
        Texture2D texture = Resources.Load<Texture2D>("Doomspire/MountainEnemies");
        if (texture == null)
            return;

        float[] worldHeights = { 0.82f, 1.05f, 1.90f, 2.55f };
        for (int i = 0; i < sprites.Length; i++)
        {
            Rect crop = EnemyCrops[i];
            var region = new Rect(crop.x * texture.width, crop.y * texture.height,
                crop.width * texture.width, crop.height * texture.height);
            sprites[i] = Sprite.Create(texture, region, new Vector2(0.5f, 0.06f),
                region.height / worldHeights[i], 0, SpriteMeshType.FullRect);
        }

        Texture2D walkArt = Resources.Load<Texture2D>("Doomspire/MountainWalk");
        if (walkArt == null)
            return;

        crabWalk = new[]
        {
            MakeWalkFrame(walkArt, new Rect(0.074f, 0.622f, 0.390f, 0.302f), worldHeights[0]),
            MakeWalkFrame(walkArt, new Rect(0.552f, 0.622f, 0.400f, 0.302f), worldHeights[0])
        };
        boulderWalk = new[]
        {
            MakeWalkFrame(walkArt, new Rect(0.117f, 0.042f, 0.313f, 0.502f), worldHeights[2]),
            MakeWalkFrame(walkArt, new Rect(0.583f, 0.042f, 0.291f, 0.502f), worldHeights[2])
        };
    }

    private static Sprite MakeWalkFrame(Texture2D texture, Rect crop, float height)
    {
        var region = new Rect(crop.x * texture.width, crop.y * texture.height,
            crop.width * texture.width, crop.height * texture.height);
        return Sprite.Create(texture, region, new Vector2(0.5f, 0.06f),
            region.height / height, 0, SpriteMeshType.FullRect);
    }
}
