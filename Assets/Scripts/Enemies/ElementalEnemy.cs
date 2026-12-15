using System.Collections;
using UnityEngine;

internal sealed partial class ElementalEnemy : MonoBehaviour
{
    private static Sprite effect;
    private static Sprite shockwave;
    private ElementalBiome biome;
    private EnemyHealth health;
    private EnemyMovement movement;
    private EnemyAttack attack;
    private EnemyVisual visual;
    private int slot;
    private float age;
    private float chilledUntil;
    private bool vulnerable;
    private bool pylonShield;
    private GameObject leftPylon;
    private GameObject rightPylon;
    private float nextShieldHint;
    private float ultimateCharge;
    private bool chargingUltimate;
    private BossWeakSpot weakPoint;
    private int coreHits;
    private int eruptionCount;

    internal string BossName => biome.Name(ElementalBiome.BossSlot);
    internal bool IsStorm => biome.IsStorm;
    internal string BossPhase => chargingUltimate
        ? IsStorm ? $"ULTIMATE {Mathf.FloorToInt(100f * ultimateCharge)}%"
            : $"BREAK THE CORE {coreHits}/3  ·  {Mathf.FloorToInt(100f * ultimateCharge)}%"
        : IsStorm
        ? pylonShield ? "DESTROY BOTH PYLONS" : "HIT THE SPARK"
        : vulnerable ? "CORE EXPOSED" : "MOLTEN ARMOR";

    internal void Configure(ElementalBiome owner, int type, EnemyHealth stats, EnemyMovement walker,
        EnemyAttack striker, EnemyVisual animator)
    {
        biome = owner;
        slot = type;
        health = stats;
        movement = walker;
        attack = striker;
        visual = animator;
        health.waveScaling = 0.75f;

        switch (slot)
        {
            case 0:
                health.maxHealth = 26;
                health.rewardCoins = 12;
                movement.speed = 1.72f;
                attack.damage = 6f;
                break;
            case 1:
                health.maxHealth = IsStorm ? 40 : 43;
                health.rewardCoins = 15;
                movement.speed = 1.25f;
                attack.damage = 7f;
                if (IsStorm)
                    MakeRanged(1.9f);
                break;
            case 2:
                health.maxHealth = 92;
                health.rewardCoins = 21;
                movement.speed = 0.77f;
                attack.damage = IsStorm ? 31f : 28f;
                MakeRanged(0.12f);
                break;
            case 3:
                health.maxHealth = 61;
                health.rewardCoins = 19;
                movement.speed = 1.08f;
                attack.damage = IsStorm ? 11f : 14f;
                MakeRanged(IsStorm ? 0.65f : 0.1f);
                break;
            case 4:
                health.maxHealth = 105;
                health.rewardCoins = 23;
                movement.speed = 1.23f;
                attack.damage = IsStorm ? 13f : 15f;
                MakeRanged(2.25f);
                break;
            case ElementalBiome.BossSlot:
                health.rewardCoins = 145;
                health.showHealthBar = false;
                pylonShield = IsStorm;
                movement.speed = 0.82f;
                movement.attackSpread = 0f;
                attack.damage = IsStorm ? 18f : 20f;
                MakeRanged(1.7f);
                break;
            case ElementalBiome.PylonSlot:
                health.maxHealth = 145;
                health.countsAsWaveKill = false;
                movement.enabled = false;
                attack.enabled = false;
                break;
            case ElementalBiome.DropletSlot:
                health.maxHealth = 13;
                health.countsAsWaveKill = false;
                movement.speed = 1.8f;
                attack.damage = 3f;
                break;
        }
    }

    private void MakeRanged(float offset)
    {
        movement.sideOffset = offset;
        attack.enabled = false;
    }

    // Sent by EnemyHealth right before this enemy is destroyed.
    // Only the (non-storm) slime splits into droplets.
    private void OnEnemyDied()
    {
        if (slot == 1 && !IsStorm && biome != null && !Ended())
            biome.SpawnDroplets(transform.position, attack.SpecialAmount(2));
    }

    private void Update()
    {
        age += Time.deltaTime;
        bool cold = age < chilledUntil;
        float surge = IsStorm && slot == 0 && Mathf.Repeat(age, 2.25f) > 1.68f ? 1.9f : 1f;
        if (slot == 3 && !movement.hasArrived)
            surge = IsStorm ? (Mathf.Repeat(age, 1.9f) > 1.45f ? 2.7f : 0.85f) : 1.3f;
        movement.travelSpeedScale = surge * (cold ? 1f - PlayerStats.CoolingPower : 1f);
        visual.animationSpeed = surge;
        Color tint = cold ? new Color32(147, 228, 255, 255) :
            IsStorm && (pylonShield || (slot == 1 && DroneShield)) ? new Color32(151, 166, 255, 255) :
            vulnerable ? new Color32(255, 181, 146, 255) : Color.white;
        visual.SetTint(tint);
    }

    private bool DroneShield => Mathf.Repeat(age, 3.1f) < 1.35f;

    internal float ClickMultiplier(bool weakSpot = false)
    {
        if (pylonShield)
            return 0f;
        if (slot == ElementalBiome.BossSlot)
        {
            if (weakSpot) return 1f;
            return IsStorm ? 0.48f : vulnerable ? 0.8f : Mathf.Lerp(0.24f, 0.5f, PlayerStats.CoolingPower);
        }
        if (IsStorm && slot == 1 && DroneShield)
            return 0.42f;
        if (!IsStorm && slot == 2 && !vulnerable)
            return Mathf.Lerp(0.51f, 1f, PlayerStats.CoolingPower);
        if (slot == 3 && IsStorm)
            return Mathf.Repeat(age, 1.9f) > 1.45f ? 1.35f : 0.72f;
        return 1f;
    }

    internal void OnShieldHit()
    {
        if (!pylonShield || Time.time < nextShieldHint)
            return;

        nextShieldHint = Time.time + 0.85f;
        DamageNumber hint = DamageNumber.SpawnBanner(visual.visual.bounds.max - Vector3.right * visual.visual.bounds.extents.x,
            "<color=#B4EAFF>SHIELDED</color>", 0.70f);
        hint.Lifetime = 0.8f;
        HighlightPylon(leftPylon);
        HighlightPylon(rightPylon);
    }

    private void HighlightPylon(GameObject pylon)
    {
        if (pylon == null)
            return;

        EnemyVisual targetVisual = pylon.GetComponent<EnemyVisual>();
        targetVisual.Flash(new Color32(167, 239, 255, 255), 0.55f);
        SpriteRenderer ring = MakeEffect("Target Pylon", pylon.transform.position + Vector3.up * 0.14f,
            new Vector3(1.35f, 0.48f, 1f), new Color32(123, 221, 255, 220));
        ring.sprite = shockwave != null ? shockwave : (shockwave = CreateEffectSprite(true));
        Destroy(ring.gameObject, 0.55f);
    }

    internal void OnPlayerHit(int damage, bool weakSpot)
    {
        if (!IsStorm)
        {
            if (chargingUltimate && weakSpot && coreHits < 3)
            {
                coreHits++;
                if (coreHits < 3)
                    weakPoint.Advance();
            }
            if (PlayerStats.CoolingPower > 0f)
                chilledUntil = age + 1.35f;
            return;
        }

        if (PlayerStats.ChainDamage <= 0f || slot == ElementalBiome.PylonSlot)
            return;

        EnemyHealth nearest = null;
        float best = 1.75f * 1.75f;
        foreach (ElementalEnemy other in FindObjectsByType<ElementalEnemy>(FindObjectsSortMode.None))
        {
            if (other == this || other.health.currentHealth <= 0 || other.slot == ElementalBiome.PylonSlot ||
                other.ClickMultiplier() <= 0f)
                continue;
            float distance = (other.transform.position - transform.position).sqrMagnitude;
            if (distance < best)
            {
                nearest = other.health;
                best = distance;
            }
        }

        if (nearest != null)
        {
            DrawArc(nearest.transform.position, visual.visual.bounds.center);
            nearest.TakeChainDamage(Mathf.Max(1, Mathf.RoundToInt(damage * PlayerStats.ChainDamage)));
        }
    }

    private IEnumerator Start()
    {
        if (slot != ElementalBiome.BossSlot && slot != 2 && slot != 3 && slot != 4 && !(IsStorm && slot == 1))
            yield break;

        TowerHealth tower = FindFirstObjectByType<TowerHealth>();
        if (tower == null)
            yield break;
        yield return new WaitUntil(() => Ended() || movement.hasArrived);
        if (Ended())
            yield break;

        if (slot == ElementalBiome.BossSlot && IsStorm)
        {
            Vector3 foot = tower.GetBounds().center - Vector3.up * tower.GetBounds().extents.y;
            leftPylon = biome.Spawn(ElementalBiome.PylonSlot, foot + new Vector3(-1.75f, -1.55f, 0f));
            rightPylon = biome.Spawn(ElementalBiome.PylonSlot, foot + new Vector3(1.75f, -1.55f, 0f));
            leftPylon.transform.SetParent(transform, true);
            rightPylon.transform.SetParent(transform, true);
            HighlightPylon(leftPylon);
            HighlightPylon(rightPylon);
            yield return new WaitUntil(() => Ended() || (leftPylon == null && rightPylon == null));
            if (Ended())
                yield break;
            pylonShield = false;
            ShowWeakPoint(true);
        }

        float cooldown = slot == 2 ? 3f : 2f;
        while (!Ended())
        {
            yield return new WaitForSeconds(attack.SpecialCooldown(cooldown));
            if (Ended())
                yield break;
            if (slot == 2 || (slot == 3 && !IsStorm))
                yield return Strike(tower);
            else if (slot == 4)
                yield return PlayVoicedAttack(IsStorm ? LightningBeam(tower) : FlameBreath(tower));
            else if (slot == ElementalBiome.BossSlot && !IsStorm)
                yield return PlayVoicedAttack(Eruption(tower));
            else
                yield return Fire(tower);
        }
    }

    private IEnumerator PlayVoicedAttack(IEnumerator action)
    {
        BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Attack);
        yield return action;
    }

    private IEnumerator Fire(TowerHealth tower)
    {
        bool isBoss = slot == ElementalBiome.BossSlot;
        Color32 color = IsStorm ? new Color32(132, 223, 255, 255) : new Color32(255, 111, 48, 255);
        Vector3 impactPoint = tower.GetBounds().center - Vector3.up * tower.GetBounds().extents.y * 0.62f;
        float chargeTime = attack.SpecialWindup(isBoss ? 4.5f : 0.65f);
        visual.PlayMelee(chargeTime);
        visual.Flash(color, chargeTime);
        var warning = MakeEffect("Incoming Attack", impactPoint, new Vector3(0.84f, 0.35f, 1f),
            new Color(color.r / 255f, color.g / 255f, color.b / 255f, 0.5f));
        chargingUltimate = isBoss;
        int warningStep = 0;
        if (isBoss)
            warning.sprite = shockwave != null ? shockwave : (shockwave = CreateEffectSprite(true));
        for (float t = 0f; t < chargeTime && !Ended(); t += Time.deltaTime)
        {
            ultimateCharge = t / chargeTime;
            if (isBoss)
            {
                UpdateWarningCue(ref warningStep);
                warning.transform.localScale = new Vector3(2.2f, 0.74f, 1f) * (0.78f + ultimateCharge * 0.3f);
                warning.color = new Color(0.41f, 0.85f, 1f, 0.52f + 0.35f * ultimateCharge);
            }
            else
            {
                warning.transform.localScale = new Vector3(0.84f, 0.35f, 1f) * (0.5f + ultimateCharge);
            }
            yield return null;
        }
        chargingUltimate = false;
        BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Attack);
        visual.PlayMeleeImpact();
        if (Ended())
        {
            Destroy(warning.gameObject);
            yield break;
        }

        Vector3 launch = visual.visual.bounds.center;
        var shot = MakeEffect("Elemental Shot", launch, Vector3.one * (isBoss ? 0.57f : 0.32f), color);
        const float flight = 0.38f;
        for (float t = 0f; t < flight && !Ended(); t += Time.deltaTime)
        {
            float k = t / flight;
            shot.transform.position = Vector3.Lerp(launch, impactPoint, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.6f;
            shot.transform.localScale = Vector3.one * (isBoss ? 0.57f : 0.32f) * (1f + 0.21f * Mathf.Sin(k * 25f));
            if (Time.frameCount % 3 == 0)
                Destroy(MakeEffect("Shot Trail", shot.transform.position, shot.transform.localScale * 0.47f, color).gameObject, 0.12f);
            yield return null;
        }
        Destroy(shot.gameObject);
        if (Ended())
        {
            Destroy(warning.gameObject);
            yield break;
        }

        yield return Impact(impactPoint, color, isBoss ? 0.6f : 0.33f, tower);
        Destroy(warning.gameObject);
    }

    private IEnumerator Strike(TowerHealth tower)
    {
        const float windup = 0.95f;
        Color32 color = IsStorm ? new Color32(170, 228, 255, 255) : new Color32(255, 135, 64, 255);
        Vector3 point = tower.GetAttackPoint(transform.position, 0f);
        var mark = MakeEffect("Melee Warning", point, new Vector3(0.68f, 0.21f, 1f), color);
        visual.PlayMelee(windup);
        yield return new WaitForSeconds(windup);
        Destroy(mark.gameObject);
        if (Ended())
            yield break;

        BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Attack);
        visual.PlayMeleeImpact();
        vulnerable = !IsStorm && slot == 2;
        yield return Impact(point, color, slot == 2 ? 0.58f : 0.34f, tower);
        if (!IsStorm && slot == 3)
        {
            // The centipede bites twice in quick succession.
            yield return new WaitForSeconds(0.32f);
            if (!Ended())
            {
                BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Attack);
                visual.PlayMeleeImpact();
                tower.TakeDamage(attack.damage * 0.65f, transform.position);
            }
        }
        yield return new WaitForSeconds(0.9f);
        vulnerable = false;
    }

    private IEnumerator Impact(Vector3 point, Color color, float radius, TowerHealth tower)
    {
        tower.TakeDamage(attack.damage * (IsStorm ? 1f - PlayerStats.GroundRod : 1f), transform.position);
        var burst = MakeEffect("Impact Burst", point, Vector3.one * radius, color);
        if (shockwave == null)
            shockwave = CreateEffectSprite(true);
        burst.sprite = shockwave;
        var sparks = new SpriteRenderer[6];
        for (int i = 0; i < sparks.Length; i++)
            sparks[i] = MakeEffect("Impact Spark", point, Vector3.one * 0.12f, color);
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            burst.transform.localScale = Vector3.one * radius * (1f + t * 7f);
            burst.color = new Color(color.r, color.g, color.b, 1f - t / 0.25f);
            for (int i = 0; i < sparks.Length; i++)
            {
                float angle = i * Mathf.PI * 2f / sparks.Length;
                Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                sparks[i].transform.position = point + direction * (radius * 0.32f + t * 2.7f);
                sparks[i].color = burst.color;
            }
            yield return null;
        }
        Destroy(burst.gameObject);
        foreach (SpriteRenderer spark in sparks)
            Destroy(spark.gameObject);
    }

    private void DrawArc(Vector3 target, Vector3 from)
    {
        Vector2 delta = target - from;
        if (delta.sqrMagnitude < 0.001f)
            return;
        var line = MakeEffect("Chain Arc", (target + from) * 0.5f,
            new Vector3(delta.magnitude, 0.09f, 1f), new Color32(146, 239, 255, 255));
        line.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        Destroy(line.gameObject, 0.12f);
    }

    private SpriteRenderer MakeEffect(string effectName, Vector3 position, Vector3 scale, Color color)
    {
        if (effect == null)
            effect = CreateEffectSprite();
        var child = new GameObject(effectName);
        child.transform.SetParent(transform, false);
        child.transform.position = position;
        child.transform.localScale = scale;
        SpriteRenderer renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = effect;
        renderer.sortingLayerID = visual.visual.sortingLayerID;
        renderer.sortingOrder = visual.visual.sortingOrder + 2;
        renderer.color = color;
        return renderer;
    }

    private static Sprite CreateEffectSprite(bool ring = false)
    {
        const int size = 20;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float distance = new Vector2(x - 9.5f, y - 9.5f).magnitude;
                if (distance < 9.5f && (!ring || distance > 6.4f))
                    pixels[y * size + x] = distance > 8f ? new Color32(76, 40, 63, 255) : new Color32(255, 255, 255, 255);
            }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    private static bool Ended() => GameManager.Instance != null && GameManager.Instance.IsGameEnded;
}
