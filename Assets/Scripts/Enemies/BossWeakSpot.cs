using UnityEngine;

// Glowing knot on the boss. It hops between a few spots on the body every couple of
// seconds; clicking it deals ×damageMultiplier (aim beats spam-clicking).
// Sits a little in front of the boss (z = -0.1) so its collider gets the click first.
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(CircleCollider2D))]
public class BossWeakSpot : MonoBehaviour, IWorldClickable
{
    public EnemyHealth target;
    [Tooltip("Spots on the body, in the boss's local space, for a boss facing right.")]
    public Vector2[] anchors =
    {
        new Vector2(-0.2f, 1.5f),
        new Vector2(-0.48f, 0.4f),
        new Vector2(-0.15f, 2.45f),
        new Vector2(1.1f, 0.65f),
        new Vector2(-0.55f, -0.15f),
    };
    public float hopInterval = 2.5f;
    public float damageMultiplier = 2f;
    public float size = 0.8f;
    internal bool Sequential { get; set; }

    SpriteRenderer sr;
    SpriteRenderer bossSprite;
    int current = -1;
    float timer;
    float popTimer;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (target == null)
            target = GetComponentInParent<EnemyHealth>();
        EnemyVisual visual = GetComponentInParent<EnemyVisual>();
        if (visual != null)
            bossSprite = visual.visual;
    }

    void Start()
    {
        Hop();
    }

    void Update()
    {
        timer -= Time.deltaTime;
        if (timer <= 0f)
            Hop();

        // Follow the boss when it turns around.
        PlaceAtAnchor();

        // Pulse, plus a pop when it lands somewhere new.
        float pulse = 1f + Mathf.Sin(Time.time * 7f) * 0.1f;
        float pop = 1f;
        if (popTimer > 0f)
        {
            popTimer -= Time.deltaTime;
            pop = 1f + Mathf.Sin(Mathf.Clamp01(popTimer / 0.25f) * Mathf.PI) * 0.5f;
        }
        float s = size * pulse * pop;
        transform.localScale = new Vector3(s, s, 1f);
    }

    internal void Advance() => Hop();

    void Hop()
    {
        timer = hopInterval;
        if (anchors == null || anchors.Length == 0)
            return;

        int next = Sequential ? (current + 1) % anchors.Length : Random.Range(0, anchors.Length);
        if (anchors.Length > 1 && next == current)
            next = (next + 1) % anchors.Length;
        current = next;
        popTimer = 0.25f;
        PlaceAtAnchor();
    }

    void PlaceAtAnchor()
    {
        if (current < 0)
            return;
        Vector2 a = anchors[current];
        if (bossSprite != null && bossSprite.flipX)
            a.x = -a.x;
        transform.localPosition = new Vector3(a.x, a.y, -0.1f);
    }

    public void OnWorldClick()
    {
        if (target == null || EnemyHealth.ClickBlocked())
            return;

        target.Hit(damageMultiplier, transform.position + Vector3.up * 0.35f, weakSpot: true);
        popTimer = 0.25f;
    }
}
