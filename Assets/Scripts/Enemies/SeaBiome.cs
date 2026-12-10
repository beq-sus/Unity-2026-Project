using UnityEngine;

internal sealed class SeaBiome
{
    internal const int Level = 3;
    private static readonly Rect[] Crops =
    {
        new Rect(0.025f, 0.566f, 0.44f, 0.38f),
        new Rect(0.504f, 0.567f, 0.473f, 0.415f),
        new Rect(0.004f, 0.073f, 0.39f, 0.424f),
        new Rect(0.395f, 0.006f, 0.60f, 0.54f)
    };

    private static readonly Sprite[] sprites = new Sprite[5];
    private static Sprite arena;
    private readonly SpriteRenderer reference;

    internal SeaBiome(GameObject forestEnemy)
    {
        reference = forestEnemy.GetComponentInChildren<SpriteRenderer>(true);
        LoadArtwork();
    }

    internal void ApplyArena()
    {
        var background = GameObject.Find("ForestBackground")?.GetComponent<SpriteRenderer>();
        if (background == null || background.sprite == null)
            return;

        if (arena == null)
        {
            Texture2D texture = Resources.Load<Texture2D>("Doomspire/SeaArena");
            if (texture == null)
                return;
            arena = CreateSprite(texture, new Rect(0f, 0f, 1f, 1f),
                texture.height * background.sprite.bounds.size.x / texture.width, 0.5f);
        }

        background.sprite = arena;
    }

    internal GameObject Spawn(SeaEnemy.Kind kind, Vector3 position)
    {
        var enemy = new GameObject(kind.ToString());
        enemy.SetActive(false);
        enemy.transform.position = position;
        var visual = new GameObject("Visual");
        visual.transform.SetParent(enemy.transform, false);
        var art = visual.AddComponent<SpriteRenderer>();
        int index = (int)kind;
        Sprite[] motion = index < 2 ? EnemyMotionArt.Load("SeaCoreMotionA", 1.2f, 1.3f)
            : index < 4 ? EnemyMotionArt.Load("SeaCoreMotionB", 1.55f, 2.7f)
            : EnemyMotionArt.Load("BossHelperMotion", 1.55f, 1.16f);
        Sprite sprite = motion != null ? motion[index % 2 * 4] : sprites[index];
        art.sprite = sprite != null ? sprite : reference?.sprite;
        art.flipX = motion != null || kind == SeaEnemy.Kind.Tentacle ? position.x > 0f : position.x < 0f;
        if (reference != null)
        {
            art.sharedMaterial = reference.sharedMaterial;
            art.sortingLayerID = reference.sortingLayerID;
            art.sortingOrder = reference.sortingOrder;
        }

        var collider = enemy.AddComponent<BoxCollider2D>();
        if (art.sprite != null)
        {
            collider.size = art.sprite.bounds.size * 0.84f;
            Vector2 offset = art.sprite.bounds.center;
            if (art.flipX) offset.x *= -1f;
            collider.offset = offset;
        }

        var health = enemy.AddComponent<EnemyHealth>();
        var movement = enemy.AddComponent<EnemyMovement>();
        var attack = enemy.AddComponent<EnemyAttack>();
        var behavior = enemy.AddComponent<SeaEnemy>();
        behavior.Configure(this, kind, art, health, movement, attack);
        if (motion != null)
        {
            var animator = enemy.AddComponent<EnemyVisual>();
            animator.visual = art;
            animator.flipToFaceTower = false;
            animator.AnimateWhileIdle = kind == SeaEnemy.Kind.Tentacle;
            EnemyMotionArt.Apply(animator, motion, index % 2);
        }
        enemy.SetActive(true);
        return enemy;
    }

    private static void LoadArtwork()
    {
        if (sprites[0] == null)
        {
            Texture2D atlas = Resources.Load<Texture2D>("Doomspire/SeaEnemies");
            float[] heights = { 0.94f, 1.02f, 1.34f, 2.70f };
            if (atlas != null)
                for (int i = 0; i < Crops.Length; i++)
                    sprites[i] = CreateSprite(atlas, Crops[i], heights[i], 0.06f);
        }

        if (sprites[4] == null)
        {
            Texture2D tentacle = Resources.Load<Texture2D>("Doomspire/KrakenArm");
            if (tentacle != null)
                sprites[4] = CreateSprite(tentacle, new Rect(0.11f, 0.01f, 0.79f, 0.98f), 1.53f, 0.07f);
        }
    }

    private static Sprite CreateSprite(Texture2D art, Rect uv, float height, float pivotY)
    {
        var rect = new Rect(uv.x * art.width, uv.y * art.height, uv.width * art.width, uv.height * art.height);
        return Sprite.Create(art, rect, new Vector2(0.5f, pivotY), rect.height / height, 0,
            SpriteMeshType.FullRect);
    }
}
