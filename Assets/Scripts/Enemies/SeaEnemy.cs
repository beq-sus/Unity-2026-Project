using System.Collections;
using System.Collections.Generic;
using UnityEngine;

internal sealed class SeaEnemy : MonoBehaviour
{
    internal enum Kind { Shellguard, TideEel, BubbleJelly, TideKraken, Tentacle }

    private static readonly List<SeaEnemy> active = new List<SeaEnemy>();
    private static readonly Color NetTint = new Color32(146, 239, 230, 255);
    private static Sprite bubble;
    private static float nextNetTime;

    private SeaBiome biome;
    private Kind kind;
    private SpriteRenderer art;
    private EnemyHealth health;
    private EnemyMovement movement;
    private EnemyAttack attack;
    private SeaEnemy protectedAlly;
    private float age;
    private float hitTime;
    private float nextShieldScan;
    private float netTime;
    private float diveProgress;
    private float harpoonedUntil;
    private bool submerged;
    private int phaseHealthFloor;
    private float nextShieldHint;
    private GameObject shieldTentacle;

    internal bool Shielded { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        active.Clear();
        nextNetTime = 0f;
    }

    internal void Configure(SeaBiome owner, Kind type, SpriteRenderer renderer, EnemyHealth stats,
        EnemyMovement walker, EnemyAttack striker)
    {
        biome = owner;
        kind = type;
        art = renderer;
        health = stats;
        movement = walker;
        attack = striker;
        switch (kind)
        {
            case Kind.Shellguard:
                health.maxHealth = 52;
                health.rewardCoins = 14;
                movement.speed = 1.05f;
                attack.damage = 8f;
                break;
            case Kind.TideEel:
                health.maxHealth = 32;
                health.rewardCoins = 13;
                movement.speed = 1.55f;
                attack.damage = 7f;
                break;
            case Kind.BubbleJelly:
                health.maxHealth = 47;
                health.rewardCoins = 20;
                movement.speed = 1.12f;
                movement.sideOffset = 2.1f;
                attack.damage = 11f;
                attack.enabled = false;
                break;
            case Kind.TideKraken:
                health.rewardCoins = 110;
                health.showHealthBar = false;
                movement.speed = 0.85f;
                movement.sideOffset = 2.1f;
                movement.attackSpread = 0f;
                attack.damage = 15f;
                attack.enabled = false;
                Shielded = true;
                break;
            case Kind.Tentacle:
                health.maxHealth = 120;
                health.countsAsWaveKill = false;
                movement.enabled = false;
                attack.enabled = false;
                attack.damage = 12f;
                break;
        }
    }

    private void OnEnable() => active.Add(this);

    private void OnDisable() => active.Remove(this);

    // Sent by EnemyHealth after every hit.
    private void OnEnemyDamaged()
    {
        if (health == null)
            return;
        hitTime = 0.15f;
        if (kind == Kind.TideKraken && phaseHealthFloor > 0 && health.currentHealth <= phaseHealthFloor)
            Shielded = true;
        if (kind == Kind.TideEel && submerged && PlayerStats.HarpoonPower > 0f)
        {
            harpoonedUntil = age + 1.30f;
            submerged = false;
        }

        if (PlayerStats.AnchorNetSlow <= 0f || Time.time < nextNetTime || kind >= Kind.TideKraken)
            return;

        nextNetTime = Time.time + 2f;
        foreach (SeaEnemy foe in active)
            if (foe.kind < Kind.TideKraken && (foe.transform.position - transform.position).sqrMagnitude <= 2.1f * 2.1f)
                foe.netTime = 1.35f;
    }

    internal int LimitDamage(int damage)
    {
        if (kind != Kind.TideKraken || phaseHealthFloor <= 0)
            return damage;
        return Mathf.Min(damage, health.currentHealth - phaseHealthFloor);
    }

    internal void ShowShieldHint()
    {
        if (!Shielded || Time.time < nextShieldHint)
            return;

        nextShieldHint = Time.time + 0.85f;
        DamageNumber hint = DamageNumber.SpawnBanner(art.bounds.center + Vector3.up * art.bounds.extents.y,
            "<color=#B4EAFF>HIT THE TENTACLE</color>", 0.62f);
        hint.Lifetime = 0.8f;
        if (shieldTentacle != null)
        {
            DamageNumber marker = DamageNumber.SpawnBanner(shieldTentacle.transform.position + Vector3.up * 1.72f,
                "<color=#B4EAFF>▼</color>", 0.70f);
            marker.Lifetime = 0.75f;
        }
    }

    internal float ClickMultiplier()
    {
        if (Shielded)
            return 0f;

        if (kind == Kind.TideEel && submerged)
            return PlayerStats.HarpoonPower > 0f ? 1f + PlayerStats.HarpoonPower : 0.22f;

        foreach (SeaEnemy foe in active)
            if (foe.kind == Kind.Shellguard && foe.protectedAlly == this)
                return 0.64f;

        return 1f;
    }

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        age += dt;
        hitTime = Mathf.Max(0f, hitTime - dt);
        netTime = Mathf.Max(0f, netTime - dt);
        bool moving = movement.isActiveAndEnabled && !movement.hasArrived;
        submerged = kind == Kind.TideEel && moving && age >= harpoonedUntil &&
            Mathf.Repeat(age, 2.4f) > 1.45f;
        diveProgress = Mathf.MoveTowards(diveProgress, submerged ? 1f : 0f, dt * 6f);
        movement.travelSpeedScale = (submerged ? 1.72f : 1f) *
            (netTime > 0f ? 1f - PlayerStats.AnchorNetSlow : 1f);

        if (kind == Kind.Shellguard && age >= nextShieldScan)
        {
            nextShieldScan = age + 0.25f;
            protectedAlly = null;
            float best = 1.55f * 1.55f;
            foreach (SeaEnemy candidate in active)
            {
                if (candidate == this || candidate.kind >= Kind.TideKraken || candidate.health == null ||
                    candidate.health.currentHealth <= 0)
                    continue;
                float distance = (transform.position - candidate.transform.position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    protectedAlly = candidate;
                }
            }
        }

        float rhythm = age * (kind == Kind.TideEel ? 13f : 6f);
        float bob = kind == Kind.BubbleJelly ? 0.1f : moving ? 0.055f : 0.025f;
        art.transform.localPosition = Vector3.up * (Mathf.Sin(rhythm) * bob - diveProgress * 0.22f);
        if (!TryGetComponent<EnemyVisual>(out _))
            art.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(rhythm) * (moving ? 7f : 2f));
        float squash = (hitTime / 0.15f) * 0.13f;
        art.transform.localScale = new Vector3(1f + squash, 1f - squash - diveProgress * 0.38f, 1f);

        Color color = Shielded ? new Color32(142, 197, 223, 255) :
            netTime > 0f || IsProtected() ? NetTint : Color.white;
        color.a = Mathf.Lerp(1f, 0.44f, diveProgress);
        art.color = color;
    }

    private bool IsProtected()
    {
        foreach (SeaEnemy foe in active)
            if (foe.kind == Kind.Shellguard && foe.protectedAlly == this)
                return true;
        return false;
    }

    private IEnumerator Start()
    {
        if (kind < Kind.BubbleJelly)
            yield break;
        TowerHealth tower = FindFirstObjectByType<TowerHealth>();
        if (tower == null)
            yield break;

        if (kind != Kind.Tentacle)
            yield return new WaitUntil(() => Ended() || movement.hasArrived);

        if (kind == Kind.TideKraken)
        {
            yield return FightAsKraken(tower);
            yield break;
        }

        while (!Ended())
        {
            yield return new WaitForSeconds(attack.SpecialCooldown(kind == Kind.Tentacle ? 1.85f : 2.2f));
            if (!Ended())
                yield return Launch(tower);
        }
    }

    private IEnumerator FightAsKraken(TowerHealth tower)
    {
        float[] thresholds = { 0.68f, 0.32f, 0f };
        float side = transform.position.x >= 0f ? -1f : 1f;
        for (int phase = 0; phase < thresholds.Length && !Ended(); phase++)
        {
            Shielded = true;
            GameObject tentacle = biome.Spawn(Kind.Tentacle,
                new Vector3(tower.transform.position.x + side * 2.35f, tower.GetBounds().min.y - 1.45f, 0f));
            shieldTentacle = tentacle;
            EnemyHealth armHealth = tentacle.GetComponent<EnemyHealth>();
            armHealth.maxHealth = 105 + phase * 25;
            tentacle.GetComponent<EnemyAttack>().damage *= EnemySpawner.DamageMultiplier;
            side *= -1f;

            yield return new WaitUntil(() => Ended() || tentacle == null);
            if (Ended())
            {
                if (tentacle != null) Destroy(tentacle);
                yield break;
            }

            phaseHealthFloor = Mathf.CeilToInt(health.maxHealth * thresholds[phase]);
            Shielded = false;
            while (!Ended() && health.currentHealth > phaseHealthFloor)
            {
                float nextShot = Time.time + 1.9f;
                yield return new WaitUntil(() => Ended() || Shielded || Time.time >= nextShot);
                if (!Ended() && !Shielded)
                    yield return Launch(tower);
            }
        }
    }

    private IEnumerator Launch(TowerHealth tower)
    {
        EnemyVisual animation = GetComponent<EnemyVisual>();
        float chargeTime = attack.SpecialWindup(kind == Kind.TideKraken ? 1.05f : 0.48f);
        animation?.PlayMelee(chargeTime);
        if (kind == Kind.TideKraken)
            BattleAudio.PlayChargeWarning(1);
        yield return new WaitForSeconds(chargeTime);
        if (Ended() || (kind == Kind.TideKraken && Shielded))
            yield break;
        animation?.PlayMeleeImpact();
        if (bubble == null)
            bubble = CreateBubble();

        BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Attack);
        var shot = new GameObject("Tidal Shot");
        shot.transform.SetParent(transform, false);
        var renderer = shot.AddComponent<SpriteRenderer>();
        renderer.sprite = bubble;
        renderer.sharedMaterial = art.sharedMaterial;
        renderer.sortingLayerID = art.sortingLayerID;
        renderer.sortingOrder = art.sortingOrder + 2;
        renderer.color = kind == Kind.BubbleJelly ? new Color32(206, 127, 250, 255) : NetTint;
        shot.transform.localScale = Vector3.one * (kind == Kind.Tentacle ? 0.44f : 0.34f);
        Vector3 from = art.bounds.center;
        Vector3 to = tower.GetBounds().center - Vector3.up * tower.GetBounds().extents.y * 0.55f;
        const float duration = 0.48f;
        for (float t = 0f; t < duration && !Ended(); t += Time.deltaTime)
        {
            float k = t / duration;
            shot.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * 0.35f);
            shot.transform.localScale = Vector3.one * (0.34f + Mathf.Sin(k * 18f) * 0.07f);
            yield return null;
        }

        Destroy(shot);
        if (!Ended())
            tower.TakeDamage(attack.damage, transform.position);
    }

    private static bool Ended() => GameManager.Instance != null && GameManager.Instance.IsGameEnded;

    private static Sprite CreateBubble()
    {
        const int size = 24;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float radius = new Vector2(x - 11.5f, y - 11.5f).magnitude;
                if (radius < 10.8f)
                    pixels[y * size + x] = radius > 8.5f ? new Color32(71, 34, 95, 255) :
                        x < 11 && y > 13 ? new Color32(255, 255, 255, 255) : new Color32(222, 216, 251, 255);
            }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
