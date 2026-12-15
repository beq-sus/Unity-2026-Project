using System.Collections;
using UnityEngine;

// Rotroot Ancient: the forest boss, spawned after the last wave of level one.
// A huge, angry old tree that walks slowly to the tower and gets angrier as it loses HP:
//   Phase 1 (100-66%)  ROOTS   - roots burst out of the ground and Mushroom Sprouts climb out.
//   Phase 2 (66-33%)   HOWL    - it howls and calls Thorn Wolf packs.
//   Phase 3 (33-0%)    ARMOUR  - stops and grows bark armour (takes very little damage),
//   Phase 4            RAGE    - the armour cracks off and it charges the tower, taking extra damage.
// Its weak spot (BossWeakSpot) hops around the body; clicking it does ×2 damage.
[RequireComponent(typeof(EnemyHealth))]
[RequireComponent(typeof(EnemyMovement))]
public class RotrootBoss : MonoBehaviour
{
    public string bossName = "ROTROOT ANCIENT";

    [Header("Phase 1 - Roots (always on)")]
    public Sprite rootBurstSprite;
    public float sproutInterval = 6f;
    public int sproutsPerBurst = 2;

    [Header("Phase 2 - Howl")]
    [Range(0f, 1f)] public float howlAtHealth = 0.66f;
    public float packInterval = 10f;
    public int packSize = 4;

    [Header("Phase 3 - Bark armour, then rage")]
    [Range(0f, 1f)] public float armourAtHealth = 0.33f;
    public Sprite armourSprite;
    public float armourTime = 4f;
    [Tooltip("Clicks do this share of their damage while the armour is up.")]
    public float armourDamageTaken = 0.2f;
    public Sprite[] rageFrames;
    public Sprite barkChunkSprite;
    public float rageSpeedMultiplier = 2.5f;
    public float rageDamageTaken = 1.3f;
    [Tooltip("Roots burst this much more often in rage.")]
    public float rageSproutRate = 1.6f;

    // 1 = roots, 2 = howl, 3 = armour, 4 = rage. BossHealthBar shows it.
    [HideInInspector] public int phase = 1;

    // The boss's health (BossHealthBar reads it).
    [HideInInspector] public EnemyHealth health;

    private EnemyMovement movement;
    private EnemyAttack attack;
    private EnemyVisual visual;
    private EnemySpawner spawner;
    private float sproutTimer;
    private float packTimer;

    // Animation frames, loaded once and shared.
    private static Sprite[] newWalk;
    private static Sprite[] actions;
    private Sprite[] combatPoses;

    // Camera shake (shared, so two shakes never fight over the camera).
    private static bool shaking = false;
    private static Vector3 cameraHome;
    private static int shakeId = 0;

    void Awake()
    {
        health = GetComponent<EnemyHealth>();
        movement = GetComponent<EnemyMovement>();
        attack = GetComponent<EnemyAttack>();
        visual = GetComponent<EnemyVisual>();
        shaking = false; // nothing else shakes the camera before the boss appears
    }

    void Start()
    {
        InstallArtwork();
        spawner = FindFirstObjectByType<EnemySpawner>();
        sproutTimer = sproutInterval * 0.5f; // first roots soon after it appears
        packTimer = packInterval;
    }

    void InstallArtwork()
    {
        if (visual == null || visual.visual == null)
        {
            return;
        }

        Sprite original = visual.visual.sprite;
        Sprite[] walk = ForestWalkArt.LoadFrames(ref newWalk, "RotrootWalk", original);
        if (walk != null)
        {
            visual.SetFrames(walk);
            visual.framesPerSecond = 5f;
            visual.bobHeight = 0.012f;
            visual.tiltDegrees = 0f;
            rageFrames = walk;
        }

        // Poses: 0 = arms up, 1 = slam, 2 = howl, 3 = armoured.
        combatPoses = ForestWalkArt.LoadFrames(ref actions, "RotrootActions", original);
        if (combatPoses != null)
        {
            armourSprite = combatPoses[3];
            visual.SetMeleeFrames(combatPoses[0], combatPoses[1]);
        }
    }

    void OnDestroy()
    {
        // A shake may have been cut short: put the camera back.
        if (shaking && Camera.main != null)
        {
            Camera.main.transform.position = cameraHome;
        }
        shaking = false;
    }

    void Update()
    {
        if (health.currentHealth <= 0 || spawner == null || phase == 3)
        {
            return;
        }
        if (GameManager.Instance != null && GameManager.Instance.IsGameEnded)
        {
            return;
        }

        // Roots burst every sproutInterval seconds (faster in rage).
        float rate = 1f;
        if (phase == 4)
        {
            rate = rageSproutRate;
        }
        sproutTimer = sproutTimer - Time.deltaTime * rate;
        if (sproutTimer <= 0f)
        {
            sproutTimer = sproutInterval;
            if (visual != null && combatPoses != null)
            {
                visual.PlayAction(combatPoses[0], combatPoses[1], 0.38f, 0.25f);
            }
            for (int i = 0; i < sproutsPerBurst; i++)
            {
                StartCoroutine(RootBurst(i));
            }
        }

        // From phase 2 on, a wolf pack every packInterval seconds.
        if (phase >= 2)
        {
            packTimer = packTimer - Time.deltaTime;
            if (packTimer <= 0f)
            {
                packTimer = packInterval;
                CallPack();
            }
        }
    }

    // ---------------------------------------------------------------- phases

    // Sent by EnemyHealth after every hit: check if the next phase starts.
    void OnEnemyDamaged()
    {
        if (health.currentHealth <= 0)
        {
            return;
        }

        float hp = health.GetHealthFraction();
        if (phase == 1 && hp <= howlAtHealth)
        {
            EnterHowl();
        }
        if (phase == 2 && hp <= armourAtHealth)
        {
            StartCoroutine(ArmourThenRage());
        }
    }

    void EnterHowl()
    {
        phase = 2;
        Announce("THE FOREST HOWLS!", new Color(0.75f, 0.95f, 1f));
        StartCoroutine(Shake(0.6f, 0.12f));
        if (visual != null)
        {
            visual.Flash(new Color(0.6f, 0.85f, 1f), 0.5f);
        }
        CallPack();
        packTimer = packInterval;
    }

    IEnumerator ArmourThenRage()
    {
        phase = 3;
        Announce("BARK ARMOUR!", new Color(0.8f, 0.8f, 0.9f));

        // Stand still behind thick bark.
        movement.enabled = false;
        if (attack != null)
        {
            attack.enabled = false;
        }
        health.damageTakenMultiplier = health.damageTakenMultiplier * armourDamageTaken;
        if (visual != null)
        {
            visual.ClearAction();
            visual.animate = false;
            if (armourSprite != null)
            {
                visual.visual.sprite = armourSprite;
            }
        }

        yield return StartCoroutine(Shake(armourTime, 0.025f));

        if (health == null || health.currentHealth <= 0)
        {
            yield break;
        }

        // The armour cracks off: rage.
        phase = 4;
        health.damageTakenMultiplier = health.damageTakenMultiplier / armourDamageTaken * rageDamageTaken;
        movement.speed = movement.speed * rageSpeedMultiplier;
        movement.enabled = true;
        if (attack != null)
        {
            attack.enabled = true;
        }

        if (visual != null)
        {
            visual.animate = true;
            if (rageFrames != null && rageFrames.Length > 0)
            {
                visual.SetFrames(rageFrames);
            }
            visual.animationSpeed = rageSpeedMultiplier * 0.8f;
            if (newWalk != null && newWalk[0] != null)
            {
                visual.SetTint(new Color32(255, 179, 133, 255));
            }
            visual.Flash(new Color(1f, 0.45f, 0.3f), 0.6f);
        }

        // Bark chunks fall off.
        if (barkChunkSprite != null)
        {
            for (int i = 0; i < 10; i++)
            {
                Vector3 offset = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.4f, 1.8f), 0f);
                FallingDebris.Spawn(barkChunkSprite, transform.position + offset, 0.45f);
            }
        }

        Announce("ENRAGED!", new Color(1f, 0.45f, 0.25f));
        StartCoroutine(Shake(0.7f, 0.18f));
    }

    // ---------------------------------------------------------------- attacks

    // Roots break through the ground between the boss and the tower, then a Sprout climbs out.
    IEnumerator RootBurst(int index)
    {
        BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Attack);

        Vector3 from = transform.position;
        Vector3 to = Vector3.zero;
        TowerHealth tower = FindFirstObjectByType<TowerHealth>();
        if (tower != null)
        {
            to = tower.transform.position;
        }

        // Somewhere between 25% and 60% of the way to the tower, a bit above or below.
        Vector3 position = Vector3.Lerp(from, to, Random.Range(0.25f, 0.6f));
        float upOrDown = 0.5f;
        if (index % 2 != 0)
        {
            upOrDown = -0.5f;
        }
        position.y = Mathf.Clamp(position.y + Random.Range(-1.6f, 1.6f) + upOrDown, -2.6f, 2.4f);
        position.z = 0f;

        GameObject burst = null;
        SpriteRenderer burstRenderer = null;
        if (rootBurstSprite != null)
        {
            burst = new GameObject("RootBurst");
            burst.transform.position = position;
            burstRenderer = burst.AddComponent<SpriteRenderer>();
            burstRenderer.sprite = rootBurstSprite;
            burstRenderer.sortingOrder = 0;
        }

        // Roots grow out of the ground...
        float growTime = 0.45f;
        float t = 0f;
        while (t < growTime)
        {
            if (burst != null)
            {
                float s = Mathf.Sin(t / growTime * Mathf.PI * 0.5f) * 1.1f;
                burst.transform.localScale = new Vector3(s, s, 1f);
            }
            yield return null;
            t = t + Time.deltaTime;
        }

        if (spawner != null && health != null && health.currentHealth > 0)
        {
            spawner.SpawnMinion(0, position + Vector3.up * 0.15f);
        }

        // ...and sink back.
        float sinkTime = 0.6f;
        t = 0f;
        while (t < sinkTime)
        {
            if (burst != null)
            {
                float k = t / sinkTime;
                burst.transform.localScale = new Vector3(1.1f, 1.1f * (1f - k), 1f);
                burstRenderer.color = new Color(1f, 1f, 1f, 1f - k);
            }
            yield return null;
            t = t + Time.deltaTime;
        }

        if (burst != null)
        {
            Destroy(burst);
        }
    }

    void CallPack()
    {
        if (spawner == null)
        {
            return;
        }
        if (GameManager.Instance != null && GameManager.Instance.IsGameEnded)
        {
            return;
        }

        if (visual != null && combatPoses != null)
        {
            visual.PlayAction(combatPoses[2], combatPoses[2], 0f, 0.46f, true);
        }

        // Wolves come from the opposite side, so the player has to look both ways.
        float side = -1f;
        if (transform.position.x < 0f)
        {
            side = 1f;
        }
        spawner.SpawnPackAt(side * 6f, Random.Range(-1.5f, 1.5f), packSize);
    }

    // ---------------------------------------------------------------- feedback

    // Big text above the boss, kept inside the screen and below the top HUD.
    void Announce(string text, Color color)
    {
        Vector3 position = transform.position + Vector3.up * 3.1f;
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 c = cam.transform.position;
            if (shaking)
            {
                c = cameraHome;
            }
            float halfWidth = cam.orthographicSize * cam.aspect;
            position.x = Mathf.Clamp(position.x, c.x - halfWidth + 3.5f, c.x + halfWidth - 3.5f);
            position.y = Mathf.Min(position.y, c.y + cam.orthographicSize * 0.5f);
        }
        position.z = 0f;

        DamageNumber banner = DamageNumber.SpawnText(position, text, color, 1.5f);
        banner.Lifetime = 1.8f;
    }

    // Small camera shake around the camera's normal position.
    IEnumerator Shake(float duration, float strength)
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            yield break;
        }

        if (!shaking)
        {
            cameraHome = cam.transform.position;
        }
        shaking = true;

        // A newer shake takes over: this one stops when shakeId changes.
        shakeId = shakeId + 1;
        int myId = shakeId;

        float t = 0f;
        while (t < duration && myId == shakeId)
        {
            float fade = 1f - t / duration;
            Vector2 wobble = Random.insideUnitCircle * strength * fade;
            cam.transform.position = cameraHome + new Vector3(wobble.x, wobble.y, 0f);
            yield return null;
            t = t + Time.deltaTime;
        }

        if (myId == shakeId)
        {
            cam.transform.position = cameraHome;
            shaking = false;
        }
    }
}
