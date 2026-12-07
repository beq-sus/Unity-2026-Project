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

    void Awake()
    {
        if (visual != null)
        {
            basePosition = visual.transform.localPosition;
            baseScale = visual.transform.localScale;
            baseColor = visual.color;
        }

        EnemyHealth health = GetComponent<EnemyHealth>();
        if (health != null)
            health.Damaged += _ => squashTimer = squashDuration;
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
                visual.sprite = walkFrames[0];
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
