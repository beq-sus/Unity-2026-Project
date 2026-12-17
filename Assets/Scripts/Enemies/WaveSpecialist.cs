using System.Collections;
using UnityEngine;

internal sealed class WaveSpecialist : MonoBehaviour
{
    private static readonly string[] Names =
        { "BRAMBLE BOAR", "SPORE ARCHER", "CRYSTAL SENTINEL", "SCREE RUNNER", "REEF TURTLE", "PEARL MENDER" };
    private static Sprite arrowSprite;
    // Set in the prefab (Prefabs/Enemies/Specialists).
    [SerializeField] private int variant;
    [SerializeField] private EnemyHealth health;
    [SerializeField] private EnemyMovement movement;
    [SerializeField] private EnemyAttack attack;
    [SerializeField] private EnemyVisual visual;
    [SerializeField] private BoxCollider2D hitbox;
    [SerializeField] private Vector2 hitboxCenter;
    private float age;
    private float healTimer;
    internal float VisualLift { get; private set; }

    private static int Variant(int level, int slot)
    {
        int biome = level == MountainBiome.Level ? 1 : level == SeaBiome.Level ? 2 : 0;
        return biome * 2 + slot - 3;
    }

    // Creates the specialist for this level and slot from its prefab (Prefabs/Enemies/Specialists).
    internal static GameObject Spawn(int level, int slot, Vector3 position)
    {
        int index = Variant(level, slot);
        GameObject enemy = EnemyPrefabCatalog.Create(EnemyPrefabCatalog.Specialist(index), position);
        enemy.name = Names[index];
        return enemy;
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
}
