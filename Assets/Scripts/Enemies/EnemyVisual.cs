using UnityEngine;

// Shared look for the sprite enemies (Mushroom Sprout, Thorn Wolf, Mossback Golem):
//   - walk cycle: swaps frames, bobs and tilts while the enemy moves;
//   - faces the tower (sprites are drawn facing right);
//   - squashes when clicked;
//   - optional colour flash (e.g. wolves when they enrage).
// The sprite sits on a child ("Visual") so the animation never moves the collider.
public class EnemyVisual : MonoBehaviour
{
    public SpriteRenderer visual;
    public Sprite[] walkFrames;

    [Header("Walk cycle")]
    public float framesPerSecond = 5f;
    public float bobHeight = 0.05f;
    public float tiltDegrees = 8f;
    [Tooltip("Sprites are drawn facing right; turn off for symmetric sprites.")]
    public bool flipToFaceTower = true;

    [Header("Hit squash")]
    public float squashAmount = 0.25f;
    public float squashDuration = 0.15f;

    // Turn off to freeze the walk cycle (e.g. a golem disguised as a rock).
    [HideInInspector] public bool animate = true;

    // Speeds the walk cycle up (wolves after a pack member dies, golem without moss).
    [HideInInspector] public float animationSpeed = 1f;
    [Tooltip("Keep the walk cycle running while standing (pylons, kraken tentacles).")]
    public bool animateWhileIdle;

    Transform tower;
    Vector3 basePosition;
    Vector3 baseScale;
    Vector3 lastPosition;
    float walkTime;
    float squashTimer;
    Color baseColor = Color.white;
    Color flashColor;
    float flashTimer;
    float flashDuration;
    Sprite actionWindup;
    Sprite actionRelease;
    [SerializeField, HideInInspector] Sprite meleeWindup;
    [SerializeField, HideInInspector] Sprite meleeRelease;
    float actionTime;
    float actionWindupTime;
    float actionLength;

    void Awake()
    {
        if (visual != null)
        {
            basePosition = visual.transform.localPosition;
            baseScale = visual.transform.localScale;
            baseColor = visual.color;
            ForestWalkArt.Apply(this);
        }
    }

    // Sent by EnemyHealth after every hit.
    void OnEnemyDamaged()
    {
        squashTimer = squashDuration;
    }

    void Start()
    {
        TowerHealth towerHealth = FindFirstObjectByType<TowerHealth>();
        if (towerHealth != null)
            tower = towerHealth.transform;

        lastPosition = transform.position;
        // Random phase so a group doesn't walk in sync.
        walkTime = Random.value * 10f;
        FaceTower();
    }

    public void SetFrames(Sprite[] frames)
    {
        walkFrames = frames;
        if (visual != null && frames != null && frames.Length > 0)
            visual.sprite = frames[(int)walkTime % frames.Length];
    }

    public void Flash(Color color, float duration)
    {
        flashColor = color;
        flashDuration = duration;
        flashTimer = duration;
    }

    internal void SetTint(Color tint)
    {
        baseColor = tint;
        if (visual != null && flashTimer <= 0f)
            visual.color = tint;
    }

    internal void SetMeleeFrames(Sprite windup, Sprite release)
    {
        meleeWindup = windup;
        meleeRelease = release;
    }

    internal void PlayMelee(float windup) => PlayAction(meleeWindup, meleeRelease, windup, 0.24f);

    internal void PlayMeleeImpact(float duration = 0.24f)
    {
        if (meleeRelease != null)
            PlayAction(meleeRelease, meleeRelease, 0f, duration, true);
    }

    internal void PlayAction(Sprite windup, Sprite release, float windupTime, float releaseTime, bool interrupt = false)
    {
        if (windup == null || release == null || !animate || (!interrupt && actionTime < actionLength))
            return;

        actionWindup = windup;
        actionRelease = release;
        actionWindupTime = Mathf.Max(0f, windupTime);
        actionLength = actionWindupTime + Mathf.Max(0f, releaseTime);
        actionTime = 0f;
    }

    internal void ClearAction() => actionTime = actionLength;

    void Update()
    {
        if (visual == null)
            return;

        bool moving = (transform.position - lastPosition).sqrMagnitude > 0.000001f;
        lastPosition = transform.position;
        Transform v = visual.transform;

        if (animate && moving)
        {
            walkTime += Time.deltaTime * framesPerSecond * animationSpeed;
            float phase = walkTime * Mathf.PI;

            if (walkFrames != null && walkFrames.Length > 0)
                visual.sprite = walkFrames[(int)walkTime % walkFrames.Length];

            v.localPosition = basePosition + Vector3.up * Mathf.Abs(Mathf.Sin(phase)) * bobHeight;
            v.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase) * tiltDegrees);
        }
        else if (animate)
        {
            // Standing at the tower: settle down on the first frame.
            if (walkFrames != null && walkFrames.Length > 0)
            {
                if (animateWhileIdle)
                    walkTime += Time.deltaTime * framesPerSecond * animationSpeed;
                visual.sprite = walkFrames[animateWhileIdle ? (int)walkTime % walkFrames.Length : 0];
            }
            v.localPosition = Vector3.Lerp(v.localPosition, basePosition, Time.deltaTime * 10f);
            v.localRotation = Quaternion.Slerp(v.localRotation, Quaternion.identity, Time.deltaTime * 10f);
        }

        // Squash & stretch after a hit (wider and shorter, then back).
        float squash = 0f;
        if (squashTimer > 0f)
        {
            squashTimer -= Time.deltaTime;
            squash = Mathf.Sin(Mathf.Clamp01(squashTimer / squashDuration) * Mathf.PI) * squashAmount;
        }
        v.localScale = new Vector3(baseScale.x * (1f + squash), baseScale.y * (1f - squash), baseScale.z);
        if (animate && actionTime < actionLength)
        {
            visual.sprite = actionTime < actionWindupTime ? actionWindup : actionRelease;
            actionTime += Time.deltaTime;
        }

        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            visual.color = Color.Lerp(baseColor, flashColor, Mathf.Clamp01(flashTimer / flashDuration));
        }

        FaceTower();
    }

    void FaceTower()
    {
        if (!flipToFaceTower || !animate || visual == null || tower == null)
            return;

        visual.flipX = tower.position.x < transform.position.x;
    }
}
