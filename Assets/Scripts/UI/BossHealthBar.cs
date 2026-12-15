using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Big boss health bar at the bottom of the screen: name, phase label, marks at the
// phase thresholds, and a light trail that catches up after each hit.
// EnemySpawner creates it when the boss appears; it removes itself when the boss dies.
public class BossHealthBar : MonoBehaviour
{
    RotrootBoss boss;
    EnemyHealth bossHealth;
    MountainEnemy titan;
    SeaEnemy kraken;
    ElementalEnemy elemental;
    RectTransform fill;
    RectTransform trail;
    Image fillImage;
    TMP_Text phaseText;
    float shown = 1f;
    float trailShown = 1f;
    float appear;

    const float Width = 900f;
    const float Height = 34f;

    static readonly Color FillColor = new Color(0.55f, 0.82f, 0.32f);
    static readonly Color ArmourColor = new Color(0.62f, 0.62f, 0.72f);
    static readonly Color RageColor = new Color(0.95f, 0.38f, 0.2f);

    public static BossHealthBar Create(RotrootBoss boss, Canvas canvas, TMP_FontAsset font)
    {
        return CreateBar(boss.health, boss, null, null, null, boss.bossName, canvas, font);
    }

    internal static BossHealthBar CreateTitan(EnemyHealth health, MountainEnemy titan, Canvas canvas, TMP_FontAsset font)
    {
        return CreateBar(health, null, titan, null, null, "GRANITE TITAN", canvas, font);
    }

    internal static BossHealthBar CreateKraken(EnemyHealth health, SeaEnemy kraken, Canvas canvas, TMP_FontAsset font)
    {
        return CreateBar(health, null, null, kraken, null, "TIDE KRAKEN", canvas, font);
    }

    internal static BossHealthBar CreateElemental(EnemyHealth health, ElementalEnemy elemental, Canvas canvas, TMP_FontAsset font)
    {
        return CreateBar(health, null, null, null, elemental, elemental.BossName, canvas, font);
    }

    private static BossHealthBar CreateBar(EnemyHealth health, RotrootBoss boss, MountainEnemy titan, SeaEnemy kraken, ElementalEnemy elemental, string title,
        Canvas canvas, TMP_FontAsset font)
    {
        var root = new GameObject("BossHealthBar", typeof(RectTransform));
        var rect = (RectTransform)root.transform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 40f);
        rect.sizeDelta = new Vector2(Width + 16f, Height + 80f);

        var bar = root.AddComponent<BossHealthBar>();
        bar.boss = boss;
        bar.bossHealth = health;
        bar.titan = titan;
        bar.kraken = kraken;
        bar.elemental = elemental;
        bar.Build(rect, font, title);
        return bar;
    }

    void Build(RectTransform rect, TMP_FontAsset font, string title)
    {
        // Frame
        Image frame = Box("Frame", rect, new Vector2(Width + 16f, Height + 16f), Vector2.zero,
            new Color(0.12f, 0.06f, 0.1f, 0.92f));
        RectTransform frameRect = frame.rectTransform;
        // Bar at the bottom of this panel, labels above it.
        frameRect.anchorMin = frameRect.anchorMax = new Vector2(0.5f, 0f);
        frameRect.anchoredPosition = new Vector2(0f, (Height + 16f) / 2f);

        // Back, trail, fill (left-anchored so width = health).
        Box("Back", frameRect, new Vector2(Width, Height), Vector2.zero, new Color(0.25f, 0.12f, 0.16f));
        trail = Box("Trail", frameRect, new Vector2(Width, Height), Vector2.zero, new Color(1f, 0.95f, 0.7f)).rectTransform;
        fillImage = Box("Fill", frameRect, new Vector2(Width, Height), Vector2.zero, FillColor);
        fill = fillImage.rectTransform;
        foreach (RectTransform r in new[] { trail, fill })
        {
            // Pivot on the left edge, so changing the width shrinks it towards the left.
            r.pivot = new Vector2(0f, 0.5f);
            r.anchoredPosition = new Vector2(-Width / 2f, 0f);
        }

        // Marks at the phase thresholds.
        if (boss != null)
        {
            foreach (float at in new[] { boss.howlAtHealth, boss.armourAtHealth })
            {
                Image mark = Box("Mark", frameRect, new Vector2(4f, Height + 10f),
                    new Vector2(-Width / 2f + Width * at, 0f), new Color(0.12f, 0.06f, 0.1f));
                mark.raycastTarget = false;
            }
        }

        // Name above the bar, phase on the right.
        TMP_Text name = Label("Name", rect, font, title, 38f,
            new Color(1f, 0.86f, 0.35f), TextAlignmentOptions.Left);
        name.rectTransform.anchoredPosition = new Vector2(0f, Height + 16f + 26f);

        phaseText = Label("Phase", rect, font, "", 30f, Color.white, TextAlignmentOptions.Right);
        phaseText.rectTransform.anchoredPosition = new Vector2(0f, Height + 16f + 26f);

        UpdatePhase();

        rect.localScale = new Vector3(1f, 0f, 1f);
    }

    static Image Box(string name, RectTransform parent, Vector2 size, Vector2 position, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.sizeDelta = size;
        r.anchoredPosition = position;
        var img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static TMP_Text Label(string name, RectTransform parent, TMP_FontAsset font, string text, float fontSize,
        Color color, TextAlignmentOptions alignment)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var r = (RectTransform)go.transform;
        r.SetParent(parent, false);
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0f);
        r.sizeDelta = new Vector2(Width, 50f);
        var t = go.AddComponent<TextMeshProUGUI>();
        if (font != null) t.font = font;
        t.text = text;
        t.fontSize = fontSize;
        t.fontStyle = FontStyles.Bold;
        t.color = color;
        t.alignment = alignment;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.raycastTarget = false;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(35, 14, 24, 255);
        return t;
    }

    void UpdatePhase()
    {
        if (boss == null || phaseText == null)
            return;

        switch (boss.phase)
        {
            case 1: phaseText.text = "ROOTS"; phaseText.color = new Color(0.75f, 1f, 0.55f); break;
            case 2: phaseText.text = "HOWL"; phaseText.color = new Color(0.7f, 0.9f, 1f); break;
            case 3: phaseText.text = "BARK ARMOUR"; phaseText.color = ArmourColor; break;
            default: phaseText.text = "ENRAGED"; phaseText.color = RageColor; break;
        }
    }

    void Update()
    {
        // Unfold when it appears.
        if (appear < 1f)
        {
            appear = Mathf.Min(1f, appear + Time.unscaledDeltaTime * 4f);
            transform.localScale = new Vector3(1f, Mathf.SmoothStep(0f, 1f, appear), 1f);
        }

        // Gone when the boss dies, or when the game ends (it would cover the Game Over panel).
        if (bossHealth == null || (GameManager.Instance != null && GameManager.Instance.IsGameEnded))
        {
            Destroy(gameObject);
            return;
        }

        // Rotroot's phase name follows its current phase.
        UpdatePhase();

        float target = Mathf.Clamp01(bossHealth.GetHealthFraction());
        shown = Mathf.MoveTowards(shown, target, Time.deltaTime * 2f);
        trailShown = trailShown > shown ? Mathf.MoveTowards(trailShown, shown, Time.deltaTime * 0.6f) : shown;

        fill.sizeDelta = new Vector2(Width * shown, Height);
        trail.sizeDelta = new Vector2(Width * trailShown, Height);

        if (elemental != null)
        {
            phaseText.text = elemental.BossPhase;
            phaseText.color = elemental.IsStorm ? new Color32(145, 227, 255, 255) : new Color32(255, 159, 109, 255);
            fillImage.color = phaseText.color;
            return;
        }

        if (kraken != null)
        {
            phaseText.text = kraken.Shielded ? "DEFEAT THE TENTACLE" : "KRAKEN EXPOSED";
            phaseText.color = kraken.Shielded ? new Color32(139, 206, 245, 255) : new Color32(255, 156, 119, 255);
            fillImage.color = phaseText.color;
            return;
        }

        if (titan != null)
        {
            Color exposedColor = new Color32(96, 244, 218, 255);
            phaseText.text = titan.CoreExposed ? "CORE EXPOSED" : "STONE ARMOR";
            phaseText.color = titan.CoreExposed ? exposedColor : ArmourColor;
            fillImage.color = phaseText.color;
            return;
        }

        fillImage.color = boss.phase == 3 ? ArmourColor
                        : boss.phase == 4 ? Color.Lerp(RageColor, new Color(1f, 0.7f, 0.3f), Mathf.PingPong(Time.time * 3f, 1f))
                        : FillColor;
    }
}
