using UnityEngine;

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

    private static readonly Sprite[][] art = { new Sprite[6], new Sprite[6] };
    private static readonly Sprite[] arenas = new Sprite[2];
    private static Sprite pylon;
    private readonly SpriteRenderer source;
    private readonly EnemySpawner spawner;
    internal bool IsStorm { get; }

    internal ElementalBiome(int level, GameObject forestEnemy, EnemySpawner owner)
    {
        IsStorm = level == StormLevel;
        source = forestEnemy.GetComponentInChildren<SpriteRenderer>(true);
        spawner = owner;
        LoadArt();
    }

    internal string Name(int slot) => (IsStorm ? StormNames : VolcanoNames)[slot];

    internal void ApplyArena()
    {
        var background = GameObject.Find("ForestBackground")?.GetComponent<SpriteRenderer>();
        if (background == null || background.sprite == null)
            return;

        int index = IsStorm ? 0 : 1;
        if (arenas[index] == null)
        {
            Texture2D texture = Resources.Load<Texture2D>(IsStorm ? "Doomspire/StormArena" : "Doomspire/VolcanoArena");
            if (texture == null)
                return;
            arenas[index] = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), texture.width / background.sprite.bounds.size.x);
        }

        background.sprite = arenas[index];
    }

    internal GameObject Spawn(int slot, Vector3 position)
    {
        var enemy = new GameObject(Name(slot));
        enemy.SetActive(false);
        enemy.transform.position = position;

        var child = new GameObject("Visual");
        child.transform.SetParent(enemy.transform, false);
        var renderer = child.AddComponent<SpriteRenderer>();
        if (slot == PylonSlot && pylon == null)
            pylon = MakePylon();
        int variant = IsStorm ? 0 : 1;
        renderer.sprite = slot == PylonSlot ? pylon : art[variant][slot == DropletSlot ? 1 : slot];
        int motionSlot = slot == DropletSlot ? 1 : slot;
        Sprite[] motion = slot == PylonSlot ? EnemyMotionArt.Load("BossHelperMotion", 1.55f, 1.16f) : LoadMotion(motionSlot);
        int motionRow = slot == PylonSlot ? 1 : motionSlot % 2;
        if (motion != null)
            renderer.sprite = motion[motionRow * 4];
        bool fallback = renderer.sprite == null;
        if (fallback)
            renderer.sprite = source?.sprite;
        if (source != null)
        {
            renderer.sharedMaterial = source.sharedMaterial;
            renderer.sortingLayerID = source.sortingLayerID;
            renderer.sortingOrder = source.sortingOrder;
        }

        renderer.flipX = !fallback && (motion != null ? position.x > 0f : position.x < 0f);
        if (slot == PylonSlot)
            renderer.sortingOrder += 9;
        if (slot == DropletSlot)
            enemy.transform.localScale = Vector3.one * 0.53f;

        var box = enemy.AddComponent<BoxCollider2D>();
        if (renderer.sprite != null)
        {
            box.size = renderer.sprite.bounds.size * 0.84f;
            box.offset = renderer.sprite.bounds.center;
        }

        var health = enemy.AddComponent<EnemyHealth>();
        var movement = enemy.AddComponent<EnemyMovement>();
        var attack = enemy.AddComponent<EnemyAttack>();
        var visual = enemy.AddComponent<EnemyVisual>();
        visual.visual = renderer;
        visual.flipToFaceTower = fallback;
        visual.bobHeight = slot == PylonSlot ? 0f : 0.06f;
        visual.tiltDegrees = slot == BossSlot ? 3f : 7f;
        EnemyMotionArt.Apply(visual, motion, motionRow);
        visual.AnimateWhileIdle = slot == PylonSlot;
        var foe = enemy.AddComponent<ElementalEnemy>();
        foe.Configure(this, slot, health, movement, attack, visual);
        enemy.SetActive(true);
        return enemy;
    }

    internal void SpawnDroplets(Vector3 position)
    {
        for (int j = 0; j < 2; j++)
        {
            GameObject droplet = Spawn(DropletSlot, position + Vector3.up * (j == 0 ? -0.23f : 0.23f));
            spawner.TrackWaveEnemy(droplet);
        }
    }

    private void LoadArt()
    {
        int biome = IsStorm ? 0 : 1;
        if (art[biome][0] != null)
            return;
        Texture2D sheet = Resources.Load<Texture2D>(IsStorm ? "Doomspire/StormEnemies" : "Doomspire/VolcanoEnemies");
        if (sheet == null)
            return;

        float w = sheet.width / 3f;
        float h = sheet.height / 2f;
        float[] worldHeight = { 0.95f, 1.10f, 1.65f, 1.25f, 1.25f, 2.75f };
        for (int i = 0; i < worldHeight.Length; i++)
        {
            float left = i % 3 * w;
            float right = left + w;
            if (!IsStorm && i == 4) right = sheet.width * (990f / 1536f);
            if (!IsStorm && i == 5) left = sheet.width * (990f / 1536f);
            var rect = new Rect(left, (1 - i / 3) * h, right - left, h);
            art[biome][i] = Sprite.Create(sheet, rect, new Vector2(0.5f, 0.10f), h / worldHeight[i],
                0, SpriteMeshType.FullRect);
        }
    }

    private Sprite[] LoadMotion(int slot)
    {
        string prefix = IsStorm ? "StormMotion" : "VolcanoMotion";
        switch (slot / 2)
        {
            case 0: return EnemyMotionArt.Load(prefix + "A", 1.05f, 1.22f);
            case 1: return EnemyMotionArt.Load(prefix + "B", 1.9f, IsStorm ? 1.3f : 1.48f);
            default: return EnemyMotionArt.Load(prefix + "C", IsStorm ? 1.82f : 2.36f, 2.75f);
        }
    }

    private static Sprite MakePylon()
    {
        const int width = 24;
        const int height = 34;
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            int halfWidth = y < 6 ? 11 : y < 18 ? 5 : y < 27 ? 9 : 15 - y / 3;
            for (int x = 0; x < width; x++)
            {
                float edge = halfWidth - Mathf.Abs(x - 11.5f);
                if (edge <= 0) continue;
                pixels[y * width + x] = edge < 1.6f ? new Color32(47, 28, 76, 255)
                    : y >= 18 ? new Color32(133, 235, 255, 255) : new Color32(108, 85, 161, 255);
            }
        }
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.05f), 24f);
    }
}
