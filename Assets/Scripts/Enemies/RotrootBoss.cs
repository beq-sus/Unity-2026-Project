using System;
using System.Collections;
using UnityEngine;

// Rotroot Ancient: the forest boss, spawned after the last wave of level one.
// A huge, angry old tree that walks slowly to the tower and gets angrier as it loses HP:
//   Phase 1 (100–66%)  ROOTS     — roots burst out of the ground and Mushroom Sprouts climb out.
//   Phase 2 (66–33%)   HOWL      — it howls and calls Thorn Wolf packs.
//   Phase 3 (33–0%)    ARMOUR    — stops and grows bark armour (takes very little damage),
//                      then RAGE — the armour cracks off and it charges the tower, taking extra damage.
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

    // The boss that is alive right now (BossHealthBar reads it).
    public static RotrootBoss Active { get; private set; }

    // 1 = roots, 2 = howl, 3 = armour, 4 = rage.
    public int Phase { get; private set; } = 1;
    public bool IsArmoured => Phase == 3;
    public EnemyHealth Health { get; private set; }

    public event Action<RotrootBoss> PhaseChanged;

    EnemyMovement movement;
    EnemyAttack attack;
    EnemyVisual visual;
    EnemySpawner spawner;
    float sproutTimer;
    float packTimer;
    private static Sprite[] newWalk;
    private static Sprite[] actions;
    private Sprite[] combatPoses;

    void Awake()
    {
        Health = GetComponent<EnemyHealth>();
        movement = GetComponent<EnemyMovement>();
        attack = GetComponent<EnemyAttack>();
        visual = GetComponent<EnemyVisual>();
        Health.Damaged += OnDamaged;
        Active = this;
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
            return;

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

        combatPoses = ForestWalkArt.LoadFrames(ref actions, "RotrootActions", original);
        if (combatPoses != null)
        {
            armourSprite = combatPoses[3];
            visual.SetMeleeFrames(combatPoses[0], combatPoses[1]);
        }
    }

    void OnDestroy()
    {
        if (Active == this)
            Active = null;
        // A shake may have been cut short: put the camera back.
        if (shaking && Camera.main != null)
            Camera.main.transform.position = cameraHome;
        shaking = false;
    }

    void Update()
    {
        if (Health.CurrentHealth <= 0 || spawner == null || IsArmoured)
            return;
        if (GameManager.Instance != null && GameManager.Instance.IsGameEnded)
            return;

        float rate = Phase == 4 ? rageSproutRate : 1f;
        sproutTimer -= Time.deltaTime * rate;
        if (sproutTimer <= 0f)
        {
            sproutTimer = sproutInterval;
            if (visual != null && combatPoses != null)
                visual.PlayAction(combatPoses[0], combatPoses[1], 0.38f, 0.25f);
            for (int i = 0; i < sproutsPerBurst; i++)
                StartCoroutine(RootBurst(i));
        }

        if (Phase >= 2)
        {
            packTimer -= Time.deltaTime;
            if (packTimer <= 0f)
            {
                packTimer = packInterval;
                CallPack();
            }
        }
    }

    // ---------------------------------------------------------------- phases

    void OnDamaged(EnemyHealth _)
    {
        if (Health.CurrentHealth <= 0)
            return;

        float hp = Health.HealthFraction;
        if (Phase == 1 && hp <= howlAtHealth)
            EnterHowl();
        if (Phase == 2 && hp <= armourAtHealth)
            StartCoroutine(ArmourThenRage());
    }

    void EnterHowl()
    {
        SetPhase(2);
        Announce("THE FOREST HOWLS!", new Color(0.75f, 0.95f, 1f));
        StartCoroutine(Shake(0.6f, 0.12f));
        if (visual != null)
            visual.Flash(new Color(0.6f, 0.85f, 1f), 0.5f);
        CallPack();
        packTimer = packInterval;
    }

    IEnumerator ArmourThenRage()
    {
        SetPhase(3);
        Announce("BARK ARMOUR!", new Color(0.8f, 0.8f, 0.9f));

        // Stand still behind thick bark.
        movement.enabled = false;
        if (attack != null) attack.enabled = false;
        Health.damageTakenMultiplier *= armourDamageTaken;
        if (visual != null)
        {
            visual.ClearAction();
            visual.animate = false;
            if (armourSprite != null)
                visual.visual.sprite = armourSprite;
        }

        yield return Shake(armourTime, 0.025f);

        if (Health == null || Health.CurrentHealth <= 0)
            yield break;

        // The armour cracks off: rage.
        SetPhase(4);
        Health.damageTakenMultiplier = Health.damageTakenMultiplier / armourDamageTaken * rageDamageTaken;
        movement.speed *= rageSpeedMultiplier;
        movement.enabled = true;
        if (attack != null) attack.enabled = true;

        if (visual != null)
        {
            visual.animate = true;
            if (rageFrames != null && rageFrames.Length > 0)
                visual.SetFrames(rageFrames);
            visual.animationSpeed = rageSpeedMultiplier * 0.8f;
            if (newWalk != null && newWalk[0] != null)
                visual.SetTint(new Color32(255, 179, 133, 255));
            visual.Flash(new Color(1f, 0.45f, 0.3f), 0.6f);
        }

        if (barkChunkSprite != null)
        {
            for (int i = 0; i < 10; i++)
                FallingDebris.Spawn(barkChunkSprite,
                    transform.position + new Vector3(UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(0.4f, 1.8f), 0f),
                    0.45f);
        }

        Announce("ENRAGED!", new Color(1f, 0.45f, 0.25f));
        StartCoroutine(Shake(0.7f, 0.18f));
    }

    void SetPhase(int phase)
    {
        Phase = phase;
        PhaseChanged?.Invoke(this);
    }

    // ---------------------------------------------------------------- attacks

    // Roots break through the ground between the boss and the tower, then a Sprout climbs out.
    IEnumerator RootBurst(int index)
    {
        BattleAudio.PlayCreature(gameObject, BattleAudio.CreatureCue.Attack);
        TowerHealth tower = FindFirstObjectByType<TowerHealth>();
        Vector3 from = transform.position;
        Vector3 to = tower != null ? tower.transform.position : Vector3.zero;

        float along = UnityEngine.Random.Range(0.25f, 0.6f);
        Vector3 position = Vector3.Lerp(from, to, along);
        position.y = Mathf.Clamp(position.y + UnityEngine.Random.Range(-1.6f, 1.6f) + (index % 2 == 0 ? 0.5f : -0.5f), -2.6f, 2.4f);
        position.z = 0f;

        GameObject burst = null;
        if (rootBurstSprite != null)
        {
            burst = new GameObject("RootBurst");
            burst.transform.position = position;
            var sr = burst.AddComponent<SpriteRenderer>();
            sr.sprite = rootBurstSprite;
            sr.sortingOrder = 0;
        }

        // Roots grow out of the ground.
        for (float t = 0f; t < 0.45f; t += Time.deltaTime)
        {
            if (burst != null)
            {
                float k = t / 0.45f;
                float s = Mathf.Sin(k * Mathf.PI * 0.5f) * 1.1f;
                burst.transform.localScale = new Vector3(s, s, 1f);
            }
            yield return null;
        }

        if (spawner != null && Health != null && Health.CurrentHealth > 0)
            spawner.SpawnMinion(0, position + Vector3.up * 0.15f);

        // ...and sink back.
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            if (burst != null)
            {
                float k = t / 0.6f;
                burst.transform.localScale = new Vector3(1.1f, 1.1f * (1f - k), 1f);
                burst.GetComponent<SpriteRenderer>().color = new Color(1f, 1f, 1f, 1f - k);
            }
            yield return null;
        }

        if (burst != null)
            Destroy(burst);
    }

    void CallPack()
    {
        if (spawner == null || (GameManager.Instance != null && GameManager.Instance.IsGameEnded))
            return;
        // Wolves come from the opposite side, so the player has to look both ways.
        if (visual != null && combatPoses != null)
            visual.PlayAction(combatPoses[2], combatPoses[2], 0f, 0.46f, true);
        float side = transform.position.x < 0f ? 1f : -1f;
        spawner.SpawnPackAt(side * 6f, UnityEngine.Random.Range(-1.5f, 1.5f), packSize, summoned: true);
    }

    // ---------------------------------------------------------------- feedback

    void Announce(string text, Color color)
    {
        // Above the boss, but kept inside the screen and below the top HUD.
        Vector3 position = transform.position + Vector3.up * 3.1f;
        Camera cam = Camera.main;
        if (cam != null)
        {
            Vector3 c = shaking ? cameraHome : cam.transform.position;
            float halfWidth = cam.orthographicSize * cam.aspect;
            position.x = Mathf.Clamp(position.x, c.x - halfWidth + 3.5f, c.x + halfWidth - 3.5f);
            position.y = Mathf.Min(position.y, c.y + cam.orthographicSize * 0.5f);
        }
        position.z = 0f;

        DamageNumber banner = DamageNumber.SpawnText(position, text, color, 1.5f);
        banner.Lifetime = 1.8f;
    }

    // Small camera shake around the camera's normal position.
    static bool shaking;
    static Vector3 cameraHome;
    static int shakeId;

    static IEnumerator Shake(float duration, float strength)
    {
        Camera cam = Camera.main;
        if (cam == null)
            yield break;

        if (!shaking)
            cameraHome = cam.transform.position;
        shaking = true;
        int id = ++shakeId; // a newer shake takes over

        for (float t = 0f; t < duration && id == shakeId; t += Time.deltaTime)
        {
            float fade = 1f - t / duration;
            cam.transform.position = cameraHome + (Vector3)(UnityEngine.Random.insideUnitCircle * strength * fade);
            yield return null;
        }

        if (id == shakeId)
        {
            cam.transform.position = cameraHome;
            shaking = false;
        }
    }
}
