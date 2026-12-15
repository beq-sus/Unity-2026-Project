using System.Collections;
using UnityEngine;

internal sealed class WaveSpecialist : MonoBehaviour
{
    private static readonly string[] Names =
        { "BRAMBLE BOAR", "SPORE ARCHER", "CRYSTAL SENTINEL", "SCREE RUNNER", "REEF TURTLE", "PEARL MENDER" };
    private static readonly Sprite[] sprites = new Sprite[6];
    private static readonly string[] SpriteSheets = { "ForestReinforcements", "MountainReinforcements", "SeaReinforcements" };
    private static readonly float[] Heights = { 1.32f, 1.36f, 1.75f, 1.18f, 1.52f, 1.39f };
    private static Sprite arrowSprite;
    private int variant;
    private EnemyHealth health;
    private EnemyMovement movement;
    private EnemyAttack attack;
    private EnemyVisual visual;
    private BoxCollider2D hitbox;
    private Vector2 hitboxCenter;
    private float age;
    private float healTimer;
    internal float VisualLift { get; private set; }

    private static int Variant(int level, int slot)
    {
        int biome = level == MountainBiome.Level ? 1 : level == SeaBiome.Level ? 2 : 0;
        return biome * 2 + slot - 3;
    }

    internal static GameObject Spawn(int level, int slot, Vector3 position, GameObject styleReference)
    {
        int index = Variant(level, slot);
        SpriteRenderer reference = styleReference.GetComponentInChildren<SpriteRenderer>(true);
        var enemy = new GameObject(Names[index]);
        enemy.SetActive(false);
        enemy.transform.position = position;

        var child = new GameObject("Visual");
        child.transform.SetParent(enemy.transform, false);
        var art = child.AddComponent<SpriteRenderer>();
        Sprite[] motion;
        switch (index / 2)
        {
            case 0: motion = EnemyMotionArt.Load("ForestSpecialistMotion", 1.48f, 1.55f); break;
            case 1: motion = EnemyMotionArt.Load("MountainSpecialistMotion", 1.85f, 1.37f); break;
            default: motion = EnemyMotionArt.Load("SeaSpecialistMotion", 1.65f, 1.52f); break;
        }
        art.sprite = motion != null ? motion[index % 2 * 4] : GetSprite(index);
        bool usesReference = art.sprite == null;
        if (usesReference)
            art.sprite = reference?.sprite;
        if (reference != null)
        {
            art.sharedMaterial = reference.sharedMaterial;
            art.sortingLayerID = reference.sortingLayerID;
            art.sortingOrder = reference.sortingOrder;
        }
        bool drawnFacingRight = motion != null || index < 4;
        art.flipX = !usesReference && (position.x > 0f) == drawnFacingRight;

        var collider = enemy.AddComponent<BoxCollider2D>();
        if (art.sprite != null)
        {
            collider.size = art.sprite.bounds.size * 0.86f;
            Vector2 offset = art.sprite.bounds.center;
            if (art.flipX) offset.x *= -1f;
            collider.offset = offset;
        }

        var specialist = enemy.AddComponent<WaveSpecialist>();
        specialist.variant = index;
        specialist.hitbox = collider;
        specialist.hitboxCenter = collider.offset;
        specialist.health = enemy.AddComponent<EnemyHealth>();
        specialist.movement = enemy.AddComponent<EnemyMovement>();
        specialist.attack = enemy.AddComponent<EnemyAttack>();
        specialist.visual = enemy.AddComponent<EnemyVisual>();
        specialist.visual.visual = art;
        specialist.visual.flipToFaceTower = usesReference;
        specialist.Configure();
        EnemyMotionArt.Apply(specialist.visual, motion, index % 2);
        enemy.SetActive(true);
        return enemy;
    }

    private void Configure()
    {
        health.maxHealth = 64;
        health.rewardCoins = 21;
        health.waveScaling = 0.72f;
        movement.speed = 1.02f;
        attack.damage = 9f;

        switch (variant)
        {
            case 0:
                health.maxHealth = 84;
                movement.speed = 0.95f;
                visual.bobHeight = 0.045f;
                break;
            case 1:
                health.maxHealth = 45;
                movement.sideOffset = 2.5f;
                attack.damage = 11f;
                attack.enabled = false;
                break;
            case 2:
                health.maxHealth = 98;
                movement.speed = 0.78f;
                visual.bobHeight = 0.044f;
                break;
            case 3:
                health.maxHealth = 45;
                movement.speed = 2.75f;
                movement.travelSpeedScale = 0f;
                attack.damage = 12f;
                visual.bobHeight = 0f;
                break;
            case 4:
                health.maxHealth = 108;
                movement.speed = 0.73f;
                visual.bobHeight = 0.035f;
                break;
            case 5:
                health.maxHealth = 50;
                movement.speed = 1.23f;
                health.rewardCoins = 24;
                break;
        }
    }

    internal float ClickMultiplier()
    {
        switch (variant)
        {
            case 0:
                return health.GetHealthFraction() > 0.5f ? 0.61f : 1f;
            case 2:
                return Mathf.Repeat(age, 3.4f) < 1.75f
                    ? Mathf.Lerp(0.43f, 1f, PlayerStats.ArmorPiercing) : 1f;
            case 4:
                return movement.hasArrived ? 0.56f : 1f;
            default:
                return 1f;
        }
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (variant == 3)
        {
            float cycle = Mathf.Repeat(age, 0.86f);
            float air = Mathf.InverseLerp(0.27f, 0.86f, cycle);
            bool jumping = !movement.hasArrived && cycle > 0.27f;
            movement.travelSpeedScale = jumping ? 1f : 0f;
            VisualLift = jumping ? air * (1f - air) * 2.15f :
                Mathf.MoveTowards(VisualLift, 0f, Time.deltaTime * 3f);
            hitbox.offset = hitboxCenter + Vector2.up * VisualLift;
        }
        else if (variant == 5 && age >= healTimer)
        {
            healTimer = age + attack.SpecialCooldown(3f);
            HealAlly();
        }
    }

    private void LateUpdate()
    {
        if (variant == 3)
            visual.visual.transform.localPosition = Vector3.up * VisualLift;
    }

    private void HealAlly()
    {
        EnemyHealth target = null;
        float closest = 1.75f * 1.75f;
        foreach (EnemyHealth ally in FindObjectsByType<EnemyHealth>(FindObjectsSortMode.None))
        {
            if (ally == health || !ally.countsAsWaveKill || !ally.showHealthBar ||
                ally.currentHealth <= 0 || ally.GetHealthFraction() >= 1f)
                continue;
            float distance = (ally.transform.position - transform.position).sqrMagnitude;
            if (distance >= closest)
                continue;
            closest = distance;
            target = ally;
        }

        if (target != null)
        {
            int healed = target.RestoreHealth(attack.SpecialAmount(14));
            if (healed > 0)
                visual.PlayMeleeImpact();
            if (healed > 0 && GameSettings.ShowDamageNumbers)
                DamageNumber.SpawnText(target.transform.position + Vector3.up * 0.68f,
                    "+" + healed, new Color32(130, 255, 186, 255), 0.8f);
        }
    }

    private IEnumerator Start()
    {
        if (variant != 1)
            yield break;
        TowerHealth tower = FindFirstObjectByType<TowerHealth>();
        if (tower == null)
            yield break;
        yield return new WaitUntil(() => HasEnded() || movement.hasArrived);
        while (!HasEnded())
        {
            visual.PlayMelee(0.42f);
            visual.Flash(new Color32(232, 177, 248, 255), 0.38f);
            yield return new WaitForSeconds(0.42f);
            if (HasEnded())
                yield break;
            visual.PlayMeleeImpact();
            yield return Shoot(tower);
            yield return new WaitForSeconds(attack.SpecialCooldown(1.6f));
        }
    }

    private IEnumerator Shoot(TowerHealth tower)
    {
        Vector3 from = visual.visual.bounds.center;
        Vector3 to = tower.GetBounds().center;
        Vector2 direction = to - from;
        BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Attack);
        var arrow = new GameObject("Spore Arrow");
        arrow.transform.SetParent(transform, false);
        arrow.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        arrow.transform.localScale = new Vector3(0.35f, 0.067f, 1f);
        var art = arrow.AddComponent<SpriteRenderer>();
        if (arrowSprite == null)
        {
            var tex = Texture2D.whiteTexture;
            arrowSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
        }
        art.sprite = arrowSprite;
        art.sortingLayerID = visual.visual.sortingLayerID;
        art.sortingOrder = visual.visual.sortingOrder + 1;
        art.color = new Color32(188, 110, 220, 255);
        const float flight = 0.29f;
        for (float elapsed = 0f; elapsed < flight && !HasEnded(); elapsed += Time.deltaTime)
        {
            arrow.transform.position = Vector3.Lerp(from, to, elapsed / flight);
            yield return null;
        }
        Destroy(arrow);
        if (!HasEnded())
            tower.TakeDamage(attack.damage, transform.position);
    }

    private static bool HasEnded() => GameManager.Instance != null && GameManager.Instance.IsGameEnded;

    private static Sprite GetSprite(int index)
    {
        if (sprites[index] != null)
            return sprites[index];
        int pair = index / 2;
        Texture2D atlas = Resources.Load<Texture2D>("Doomspire/" + SpriteSheets[pair]);
        if (atlas == null)
            return null;

        float split = atlas.width * (pair == 2 ? 0.52f : 0.5f);
        float h = atlas.height;
        for (int i = 0; i < 2; i++)
        {
            int slot = pair * 2 + i;
            var region = i == 0 ? new Rect(0f, 0f, split, h) : new Rect(split, 0f, atlas.width - split, h);
            sprites[slot] = Sprite.Create(atlas, region, new Vector2(0.5f, 0.13f), h / Heights[slot],
                0, SpriteMeshType.FullRect);
        }
        return sprites[index];
    }
}
