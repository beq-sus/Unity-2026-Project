using TMPro;
using UnityEngine;

// Floating "-10" that pops up, drifts upward and fades out.
// Shown only when Options > Show Damage Numbers is on (GameSettings.ShowDamageNumbers).
//
//   DamageNumber.Spawn(position, 10, DamageNumber.Normal);
public class DamageNumber : MonoBehaviour
{
    public static readonly Color Normal = Color.white;
    public static readonly Color Weakened = new Color(0.75f, 1f, 0.55f);   // inside a spore cloud
    public static readonly Color Boosted = new Color(1f, 0.65f, 0.2f);     // golem without moss
    public static readonly Color TowerHit = new Color(1f, 0.32f, 0.28f);   // enemy hitting the tower
    public static readonly Color Crit = new Color(1f, 0.9f, 0.2f);         // critical hit
    public static readonly Color Coins = new Color(1f, 0.82f, 0.25f);      // "+10" coins from a kill

    const float DefaultLifetime = 0.9f;

    // How long it stays (banners use longer).
    public float Lifetime { get; set; } = DefaultLifetime;

    TextMeshPro text;
    float age;
    float baseScale;
    Vector3 velocity;

    // "-10" (or "-20!" for a crit). Hidden when Show Damage Numbers is off.
    public static DamageNumber Spawn(Vector3 position, int amount, Color color, float size = 1f, bool crit = false)
    {
        if (!GameSettings.ShowDamageNumbers || amount <= 0)
            return null;

        return SpawnText(position, "-" + amount + (crit ? "!" : ""), color, size);
    }

    // Any short floating text, e.g. "+10" coins. Always shown.
    public static DamageNumber SpawnText(Vector3 position, string value, Color color, float size = 1f)
    {
        return SpawnText(position, value, color, size, false);
    }

    internal static DamageNumber SpawnBanner(Vector3 position, string value, float size)
    {
        return SpawnText(position, value, Color.white, size, true);
    }

    private static DamageNumber SpawnText(Vector3 position, string value, Color color, float size, bool banner)
    {
        var go = new GameObject(banner ? "Wave Announcement" : "DamageNumber");
        go.transform.position = banner ? position : position + new Vector3(Random.Range(-0.15f, 0.15f), 0f, 0f);

        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = value;
        tmp.fontSize = 4f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.horizontalAlignment = HorizontalAlignmentOptions.Center;
        tmp.verticalAlignment = VerticalAlignmentOptions.Middle;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.color = color;
        bool isSignedNumber = value != null && value.Length > 1 &&
            (value[0] == '+' || value[0] == '-') && char.IsDigit(value[1]);
        if (banner)
        {
            DoomspireTypography.Apply(tmp, true);
        }
        else if (!isSignedNumber || !DoomspireTypography.ApplyFloatingNumber(tmp))
        {
            tmp.outlineWidth = 0.25f;
            tmp.outlineColor = new Color32(35, 14, 24, 255);
        }
        tmp.sortingOrder = 20;
        tmp.rectTransform.sizeDelta = new Vector2(3f, 1f);

        var number = go.AddComponent<DamageNumber>();
        number.text = tmp;
        number.baseScale = size;
        number.velocity = banner ? Vector3.zero : new Vector3(Random.Range(-0.3f, 0.3f), 1.6f, 0f);
        number.Lifetime = DefaultLifetime;
        go.transform.localScale = Vector3.one * size * 0.5f;
        return number;
    }

    void Update()
    {
        // Unscaled time: numbers still finish when the game pauses on Victory / Game Over.
        float dt = Time.unscaledDeltaTime;
        age += dt;
        if (age >= Lifetime)
        {
            Destroy(gameObject);
            return;
        }

        float t = age / Lifetime;

        transform.position += velocity * dt;
        velocity *= Mathf.Pow(0.04f, dt); // slows down quickly, then hangs

        // Pop: overshoot to 1.3×, settle to 1×.
        float pop = t < 0.15f
            ? Mathf.Lerp(0.5f, 1.3f, t / 0.15f)
            : Mathf.Lerp(1.3f, 1f, Mathf.Clamp01((t - 0.15f) / 0.15f));
        transform.localScale = Vector3.one * baseScale * pop;

        Color c = text.color;
        c.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        text.color = c;
    }
}
