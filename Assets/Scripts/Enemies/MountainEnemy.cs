using System.Collections;
using UnityEngine;

internal sealed class MountainEnemy : MonoBehaviour
{
    internal enum Kind { Stonecrab, Cliffclimber, Boulderhurler, GraniteTitan }

    private static Sprite boulderSprite;
    private static Sprite warningSprite;
    private Kind kind;
    private EnemyMovement movement;
    private EnemyAttack attack;
    private SpriteRenderer art;
    private Sprite idleSprite;
    private Sprite windupSprite;
    private Sprite strikeSprite;
    private Sprite[] walkFrames;
    private BoxCollider2D hitbox;
    private Vector2 hitboxCenter;
    private float stride;
    private float hitTime;
    private float strikeTime;
    private float windupLeft;
    private float windupDuration;
    internal float HopHeight { get; private set; }
    internal bool CoreExposed { get; private set; }

    internal void Initialize(Kind enemyKind, SpriteRenderer renderer, BoxCollider2D collider, EnemyHealth health,
        EnemyMovement walking, EnemyAttack striking, Sprite[] walkingSprites, Sprite windup, Sprite strike)
    {
        kind = enemyKind;
        movement = walking;
        attack = striking;
        art = renderer;
        idleSprite = art.sprite;
        walkFrames = walkingSprites;
        windupSprite = windup;
        strikeSprite = strike;
        hitbox = collider;
        hitboxCenter = hitbox.offset;

        switch (kind)
        {
            case Kind.Stonecrab:
                health.maxHealth = 42;
                health.rewardCoins = 12;
                movement.speed = 1.1f;
                attack.damage = 7f;
                break;
            case Kind.Cliffclimber:
                health.maxHealth = 26;
                health.rewardCoins = 11;
                movement.speed = 2.65f;
                movement.travelSpeedScale = 0f;
                attack.damage = 6f;
                break;
            case Kind.Boulderhurler:
                health.maxHealth = 95;
                health.rewardCoins = 24;
                health.waveScaling = 0.65f;
                movement.speed = 0.82f;
                movement.sideOffset = 2.45f;
                attack.damage = 17f;
                attack.enabled = false;
                break;
            case Kind.GraniteTitan:
                health.rewardCoins = 90;
                health.showHealthBar = false;
                movement.speed = 0.85f;
                movement.sideOffset = 1.55f;
                movement.attackSpread = 0f;
                attack.damage = 19f;
                attack.enabled = false;
                break;
        }
    }

    // Sent by EnemyHealth after every hit.
    private void OnEnemyDamaged()
    {
        hitTime = 0.16f;
    }

    internal void PlayMeleeStrike() => strikeTime = 0.23f;

    private void LateUpdate()
    {
        float dt = Time.deltaTime;
        bool walking = !movement.hasArrived;
        bool hopping = kind == Kind.Cliffclimber;
        float cadence = 1.25f;
        if (kind == Kind.Stonecrab)
            cadence = 3f;
        else if (hopping)
            cadence = 1.6f;
        else if (kind == Kind.Boulderhurler)
            cadence = 1.3f;
        stride = walking ? Mathf.Repeat(stride + dt * cadence, 1f) : 0f;
        float step = Mathf.Sin(stride * Mathf.PI);
        float airborneProgress = Mathf.Clamp01((stride - 0.26f) / 0.74f);
        float arc = 4f * airborneProgress * (1f - airborneProgress);
        if (hopping)
        {
            HopHeight = walking ? arc * 0.45f : Mathf.MoveTowards(HopHeight, 0f, dt * 3f);
            movement.travelSpeedScale = stride > 0.26f ? 1f : 0f;
        }
        hitbox.offset = hitboxCenter + Vector2.up * HopHeight;

        if (walkFrames != null)
            art.sprite = walking ? walkFrames[Mathf.Min((int)(stride * walkFrames.Length), walkFrames.Length - 1)] : idleSprite;

        hitTime = Mathf.Max(0f, hitTime - dt);
        strikeTime = Mathf.Max(0f, strikeTime - dt);
        windupLeft = Mathf.Max(0f, windupLeft - dt);
        float windup = windupLeft > 0f ? 1f - windupLeft / windupDuration : 0f;
        float swing = Mathf.Sin(strikeTime / 0.23f * Mathf.PI);
        float squash = Mathf.Sin(hitTime / 0.16f * Mathf.PI) * 0.17f;
        float forward = (windupSprite != null ? !art.flipX : art.flipX) ? 1f : -1f;
        if (strikeTime > 0f && strikeSprite != null)
            art.sprite = strikeSprite;
        else if (windupLeft > 0f && windupSprite != null)
            art.sprite = windupSprite;
        float lift = hopping ? HopHeight : walking ? step * 0.045f : 0f;
        float stretch = hopping ? arc * 0.09f : 0f;
        float sway = walking && windupSprite == null ? Mathf.Sin(stride * 2f * Mathf.PI) * (hopping ? 8f : 4f) : 0f;
        Transform visual = art.transform;
        visual.localPosition = new Vector3(forward * (swing * 0.16f - windup * 0.075f), lift, 0f);
        visual.localRotation = Quaternion.Euler(0f, 0f, sway + forward * (windup * 10f - swing * 13f));
        visual.localScale = new Vector3(1f + squash - stretch, 1f - squash + stretch, 1f);
    }

    internal float ClickMultiplier()
    {
        if (kind == Kind.GraniteTitan && CoreExposed)
            return 1.9f;
        if (kind == Kind.Stonecrab && Camera.main != null)
        {
            float clickX = Camera.main.ScreenToWorldPoint(WorldClickInput.PointerScreenPosition).x;
            bool onFront = (clickX >= art.bounds.center.x) == (windupSprite != null ? !art.flipX : art.flipX);
            if (!onFront)
                return 1f;
        }
        if (kind == Kind.Stonecrab || kind == Kind.GraniteTitan)
        {
            float unpierced = kind == Kind.Stonecrab ? 0.55f : 0.65f;
            return Mathf.Lerp(unpierced, 1f, PlayerStats.ArmorPiercing);
        }
        return 1f;
    }

    private IEnumerator Start()
    {
        if (kind != Kind.Boulderhurler && kind != Kind.GraniteTitan)
            yield break;

        TowerHealth tower = FindFirstObjectByType<TowerHealth>();
        if (tower == null)
            yield break;

        bool titan = kind == Kind.GraniteTitan;
        if (boulderSprite == null)
            boulderSprite = MakeStoneMark(false);
        if (warningSprite == null)
            warningSprite = MakeStoneMark(true);

        yield return new WaitUntil(() => HasEnded() || movement.hasArrived);
        while (!HasEnded())
        {
            Vector3 destination = new Vector3(tower.GetBounds().center.x,
                tower.GetBounds().min.y + tower.GetBounds().size.y * 0.15f, tower.transform.position.z);
            SpriteRenderer marker = MakeEffect("Impact Warning", warningSprite, destination,
                titan ? 1.15f : 0.63f, new Color(1f, 0.38f, 0.22f, 0.85f));
            art.color = new Color(1f, 0.77f, 0.58f);
            windupLeft = windupDuration = titan ? 1.35f : 0.45f;
            if (titan)
            {
                BattleAudio.PlayChargeWarning(0);
                yield return new WaitForSeconds(0.75f);
                if (!HasEnded()) BattleAudio.PlayChargeWarning(2);
                yield return new WaitForSeconds(0.60f);
            }
            else
            {
                yield return new WaitForSeconds(windupDuration);
            }
            if (HasEnded())
                yield break;

            windupLeft = 0f;
            BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Attack);
            PlayMeleeStrike();
            Vector3 from = titan ? destination + Vector3.up * 2.6f :
                new Vector3(art.bounds.center.x, art.bounds.max.y, transform.position.z);
            SpriteRenderer rock = MakeEffect("Incoming Boulder", boulderSprite, from,
                titan ? 0.78f : 0.46f, Color.white);
            const float flight = 0.42f;
            for (float elapsed = 0f; elapsed < flight && !HasEnded(); elapsed += Time.deltaTime)
            {
                float t = elapsed / flight;
                rock.transform.position = Vector3.Lerp(from, destination, t);
                if (!titan)
                    rock.transform.position += Vector3.up * (Mathf.Sin(t * Mathf.PI) * 0.75f);
                rock.transform.Rotate(0f, 0f, Time.deltaTime * 250f);
                yield return null;
            }

            Destroy(marker.gameObject);
            Destroy(rock.gameObject);
            if (HasEnded())
                yield break;

            tower.TakeDamage(attack.damage * (1f - PlayerStats.StoneGuard), transform.position);
            CoreExposed = titan;
            art.color = titan ? new Color(0.72f, 1f, 1f) : Color.white;
            yield return new WaitForSeconds(attack.SpecialCooldown(titan ? 2.3f : 2.1f));
            CoreExposed = false;
            art.color = Color.white;
            if (titan)
                yield return new WaitForSeconds(0.8f);
        }
    }

    private SpriteRenderer MakeEffect(string effectName, Sprite sprite, Vector3 position, float size, Color color)
    {
        var effect = new GameObject(effectName);
        effect.transform.SetParent(transform, false);
        effect.transform.position = position;
        effect.transform.localScale = Vector3.one * size;
        SpriteRenderer renderer = effect.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.color = color;
        renderer.sharedMaterial = art.sharedMaterial;
        renderer.sortingLayerID = art.sortingLayerID;
        renderer.sortingOrder = art.sortingOrder + 1;
        return renderer;
    }

    private static bool HasEnded() => GameManager.Instance != null && GameManager.Instance.IsGameEnded;

    private static Sprite MakeStoneMark(bool ring)
    {
        const int size = 32;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                Vector2 point = new Vector2(x - 15.5f, (y - 15.5f) * (ring ? 1.55f : 1f));
                float distance = point.magnitude;
                if (distance > 14f || (ring && distance < 11f))
                    continue;
                pixels[y * size + x] = ring ? new Color32(255, 255, 255, 255) :
                    distance > 12f ? new Color32(65, 38, 47, 255) :
                    y >= x * 0.5f + 10f ? new Color32(220, 185, 147, 255) : new Color32(143, 112, 100, 255);
            }
        }

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f),
            size, 0, SpriteMeshType.FullRect);
    }
}
