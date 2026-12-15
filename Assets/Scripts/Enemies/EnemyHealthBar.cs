using UnityEngine;

// Small health bar above an enemy. EnemyHealth adds it automatically, nothing to set up in prefabs.
//   - green → yellow → red as HP drops;
//   - a light "trail" shows the chunk that was just lost, then catches up;
//   - hidden while a Mossback Golem is still disguised as a rock.
// Built from plain SpriteRenderers, sized to the enemy's sprite.
[RequireComponent(typeof(EnemyHealth))]
public class EnemyHealthBar : MonoBehaviour
{
    [Tooltip("Bar width as a share of the enemy sprite's width.")]
    public float widthFactor = 0.6f;
    public float minWidth = 0.45f;
    public float maxWidth = 1.1f;
    public float height = 0.08f;
    [Tooltip("Space between the top of the sprite and the bar.")]
    public float gap = 0.02f;
    [Tooltip("Sprites have transparent padding at the top; pull the bar down by this share of the sprite height.")]
    public float topPadding = 0.1f;

    static readonly Color Background = new Color(0.12f, 0.06f, 0.1f, 0.9f);
    static readonly Color Trail = new Color(1f, 0.95f, 0.8f, 0.9f);
    static readonly Color Full = new Color(0.35f, 0.9f, 0.3f);
    static readonly Color Half = new Color(1f, 0.85f, 0.2f);
    static readonly Color Low = new Color(0.95f, 0.25f, 0.2f);

    static Sprite pixel;

    EnemyHealth health;
    MossbackGolem golem;
    MountainEnemy mountain;
    WaveSpecialist specialist;
    Transform bar;
    Vector3 barRestPosition;
    SpriteRenderer fill;
    SpriteRenderer trail;
    float width;
    float shown = 1f;
    float trailShown = 1f;
    float trailDelay;

    // World position just above the bar (damage numbers start here).
    public Vector3 TopPosition => bar != null
        ? bar.position + Vector3.up * (height + 0.05f)
        : transform.position + Vector3.up * 0.5f;

    void Awake()
    {
        health = GetComponent<EnemyHealth>();
        golem = GetComponent<MossbackGolem>();
        mountain = GetComponent<MountainEnemy>();
        specialist = GetComponent<WaveSpecialist>();
        Build();
    }

    // Sent by EnemyHealth after every hit.
    void OnEnemyDamaged()
    {
        trailDelay = 0.35f;
    }

    void Build()
    {
        // Size and place from the walking sprite (a disguised golem shows its smaller rock sprite at first).
        Bounds b = SpriteBounds(out float spriteHeight);
        width = Mathf.Clamp(b.size.x * widthFactor, minWidth, maxWidth);
        float top = b.max.y - spriteHeight * topPadding + gap;

        bar = new GameObject("HealthBar").transform;
        bar.SetParent(transform, false);
        bar.localPosition = new Vector3(b.center.x, top, 0f);
        barRestPosition = bar.localPosition;

        const float border = 0.025f;
        Make("Background", Background, 10, -width / 2f - border, width + border * 2f, height + border * 2f);
        trail = Make("Trail", Trail, 11, -width / 2f, width, height);
        fill = Make("Fill", Full, 12, -width / 2f, width, height);
    }

    // Local bounds of the enemy's sprite, including the Visual child's offset and scale.
    Bounds SpriteBounds(out float spriteHeight)
    {
        var visual = GetComponent<EnemyVisual>();
        SpriteRenderer sr = visual != null ? visual.visual : GetComponentInChildren<SpriteRenderer>();
        Sprite sprite = visual != null && visual.walkFrames != null && visual.walkFrames.Length > 0
            ? visual.walkFrames[0]
            : sr != null ? sr.sprite : null;

        if (sr == null || sprite == null)
        {
            spriteHeight = 1f;
            return new Bounds(Vector3.zero, Vector3.one);
        }

        Transform t = sr.transform;
        Vector3 scale = t == transform ? Vector3.one : t.localScale;
        Vector3 offset = t == transform ? Vector3.zero : t.localPosition;
        Bounds sb = sprite.bounds;
        var b = new Bounds(offset + Vector3.Scale(sb.center, scale), Vector3.Scale(sb.size, scale));
        spriteHeight = b.size.y;
        return b;
    }

    SpriteRenderer Make(string name, Color color, int order, float x, float w, float h)
    {
        var go = new GameObject(name);
        go.transform.SetParent(bar, false);
        go.transform.localPosition = new Vector3(x, 0f, 0f);
        go.transform.localScale = new Vector3(w, h, 1f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Pixel();
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    void LateUpdate()
    {
        bool visible = health.currentHealth > 0 && (golem == null || !golem.IsDormant);
        if (bar.gameObject.activeSelf != visible)
            bar.gameObject.SetActive(visible);
        if (!visible)
            return;

        if (mountain != null)
            bar.localPosition = barRestPosition + Vector3.up * mountain.HopHeight;
        else if (specialist != null)
            bar.localPosition = barRestPosition + Vector3.up * specialist.VisualLift;

        float target = Mathf.Clamp01(health.GetHealthFraction());
        shown = Mathf.MoveTowards(shown, target, Time.deltaTime * 4f);

        if (trailDelay > 0f)
            trailDelay -= Time.deltaTime;
        else
            trailShown = Mathf.MoveTowards(trailShown, shown, Time.deltaTime * 1.2f);
        trailShown = Mathf.Max(trailShown, shown);

        fill.transform.localScale = new Vector3(width * shown, height, 1f);
        trail.transform.localScale = new Vector3(width * trailShown, height, 1f);
        fill.color = target > 0.5f
            ? Color.Lerp(Half, Full, (target - 0.5f) * 2f)
            : Color.Lerp(Low, Half, target * 2f);
    }

    // 1×1 unit white sprite with its pivot on the left edge, so scaling X fills from the left.
    static Sprite Pixel()
    {
        if (pixel == null)
        {
            Texture2D tex = Texture2D.whiteTexture;
            pixel = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0f, 0.5f), tex.width);
            pixel.name = "HealthBarPixel";
        }
        return pixel;
    }
}
