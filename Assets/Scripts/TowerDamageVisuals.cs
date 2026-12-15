using System.Collections;
using UnityEngine;

internal sealed class TowerDamageVisuals : MonoBehaviour
{
    private static readonly Color32 Ink = new Color32(66, 36, 42, 255);
    private static readonly Color32 StoneEdge = new Color32(222, 164, 110, 255);
    private static readonly Vector2Int[][] CrackPaths =
    {
        new[] { new Vector2Int(39, 120), new Vector2Int(32, 113), new Vector2Int(35, 105), new Vector2Int(28, 99), new Vector2Int(27, 88) },
        new[] { new Vector2Int(81, 108), new Vector2Int(74, 101), new Vector2Int(79, 94), new Vector2Int(70, 88), new Vector2Int(67, 74) },
        new[] { new Vector2Int(45, 68), new Vector2Int(37, 59), new Vector2Int(40, 51), new Vector2Int(29, 43), new Vector2Int(24, 32) }
    };

    private static readonly Sprite[] CrackSprites = new Sprite[3];
    private static Sprite chipSprite;

    private readonly SpriteRenderer[] cracks = new SpriteRenderer[3];
    private readonly System.Random random = new System.Random();
    private SpriteRenderer source;
    private Transform visual;
    private Coroutine shake;
    private int activeChips;

    internal void Initialize(SpriteRenderer tower, Sprite skin)
    {
        source = tower;
        visual = new GameObject("Tower Artwork").transform;
        visual.SetParent(transform, false);
        Bounds bounds = tower.sprite.bounds;
        SpriteRenderer artwork = CreateRenderer("Stone Tower", visual, skin != null ? skin : tower.sprite, 0);
        if (skin != null)
        {
            Bounds skinBounds = skin.bounds;
            float scale = bounds.size.y / skinBounds.size.y;
            artwork.transform.localScale = new Vector3(scale, scale, 1f);
            artwork.transform.localPosition = new Vector3(
                bounds.center.x - skinBounds.center.x * scale,
                bounds.min.y - skinBounds.min.y * scale,
                0f);
            bounds = new Bounds(skinBounds.center * scale + artwork.transform.localPosition, skinBounds.size * scale);
        }
        artwork.color = tower.color;
        artwork.flipX = tower.flipX;
        artwork.flipY = tower.flipY;
        tower.enabled = false;

        for (int i = 0; i < cracks.Length; i++)
        {
            if (CrackSprites[i] == null)
                CrackSprites[i] = CreateCrack(CrackPaths[i]);

            SpriteRenderer crack = CreateRenderer("Crack " + (i + 1), visual, CrackSprites[i], 1);
            crack.transform.localPosition = bounds.center;
            Vector3 overlaySize = crack.sprite.bounds.size;
            crack.transform.localScale = new Vector3(bounds.size.x / overlaySize.x, bounds.size.y / overlaySize.y, 1f);
            crack.enabled = false;
            cracks[i] = crack;
        }
    }

    internal void SetHealth(float fraction)
    {
        cracks[0].enabled = fraction <= 0.75f;
        cracks[1].enabled = fraction <= 0.50f;
        cracks[2].enabled = fraction <= 0.25f;
    }

    internal void Hit(float fraction, Vector3? attackerPosition)
    {
        Bounds bounds = source.bounds;
        float side = !attackerPosition.HasValue || attackerPosition.Value.x >= bounds.center.x ? 1f : -1f;
        if (GameSettings.ScreenShake)
        {
            if (shake != null)
                StopCoroutine(shake);
            shake = StartCoroutine(Shake(side * source.sprite.bounds.size.x * 0.075f));
        }

        if (chipSprite == null)
            chipSprite = CreateChip();
        int count = Mathf.RoundToInt(Mathf.Lerp(9f, 3f, fraction));
        for (int i = 0; i < count && activeChips < 36; i++)
        {
            SpriteRenderer chip = CreateRenderer("Stone Chip", transform, chipSprite, 2);
            float hitY = attackerPosition.HasValue
                ? Mathf.Clamp(attackerPosition.Value.y, bounds.min.y + bounds.size.y * 0.15f, bounds.center.y)
                : bounds.center.y;
            chip.transform.position = new Vector3(bounds.center.x + side * bounds.extents.x * 0.72f,
                hitY + Range(-0.12f, 0.19f), bounds.center.z);
            float size = bounds.size.x * Range(0.05f, 0.115f);
            chip.transform.localScale = new Vector3(size, size, 1f) / Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
            chip.color = Color.Lerp(new Color32(137, 98, 76, 255), new Color32(251, 205, 148, 255), Range(0.2f, 1f));
            activeChips++;
            StartCoroutine(Fly(chip, new Vector2(side * Range(0.75f, 2.6f), Range(1.25f, 3.4f)), Range(-480f, 480f)));
        }
    }

    private IEnumerator Shake(float amount)
    {
        const float duration = 0.20f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float k = t / duration;
            visual.localPosition = Vector3.left * (amount * Mathf.Cos(k * 13f) * (1f - k));
            yield return null;
        }
        visual.localPosition = Vector3.zero;
        shake = null;
    }

    private IEnumerator Fly(SpriteRenderer chip, Vector2 speed, float spin)
    {
        const float duration = 0.48f;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            float dt = Time.unscaledDeltaTime;
            chip.transform.position += (Vector3)(speed * dt);
            chip.transform.Rotate(0f, 0f, spin * dt);
            speed.y -= 9f * dt;
            Color color = chip.color;
            color.a = 1f - Mathf.InverseLerp(0.23f, duration, t);
            chip.color = color;
            yield return null;
        }
        Destroy(chip.gameObject);
        activeChips--;
    }

    private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

    private SpriteRenderer CreateRenderer(string name, Transform parent, Sprite sprite, int sortingOffset)
    {
        var child = new GameObject(name);
        child.layer = gameObject.layer;
        child.transform.SetParent(parent, false);
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = source.sharedMaterial;
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder + sortingOffset;
        return renderer;
    }

    private static Sprite CreateCrack(Vector2Int[] path)
    {
        const int width = 120;
        const int height = 180;
        var pixels = new Color32[width * height];
        for (int i = 1; i < path.Length; i++)
            DrawCrackSegment(pixels, width, path[i - 1], path[i], 2);

        Vector2Int fork = path[2];
        int forkX = fork.x < width / 2 ? -9 : 10;
        DrawCrackSegment(pixels, width, fork, fork + new Vector2Int(forkX, -4), 1);
        return MakeSprite(pixels, width, height);
    }

    private static void DrawCrackSegment(Color32[] pixels, int width, Vector2Int from, Vector2Int to, int radius)
    {
        int steps = Mathf.Max(Mathf.Abs(to.x - from.x), Mathf.Abs(to.y - from.y));
        for (int step = 0; step <= steps; step++)
        {
            Vector2Int point = Vector2Int.RoundToInt(Vector2.Lerp(from, to, (float)step / steps));
            for (int x = -radius; x <= radius; x++)
                for (int y = -radius; y <= radius; y++)
                    pixels[(point.y + y) * width + point.x + x] = y == -radius ? StoneEdge : Ink;
        }
    }

    private static Sprite CreateChip()
    {
        const int size = 12;
        var pixels = new Color32[size * size];
        for (int y = 1; y < size - 1; y++)
        {
            int left = y >= 7 ? y - 6 : 1;
            int right = y <= 4 ? y + 5 : 10;
            for (int x = left; x <= right; x++)
                pixels[y * size + x] = x == left || x == right || y == 1
                    ? Ink
                    : y >= 5 ? new Color32(255, 242, 223, 255) : new Color32(169, 141, 124, 255);
        }
        return MakeSprite(pixels, size, size);
    }

    private static Sprite MakeSprite(Color32[] pixels, int width, int height)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f),
            width, 0, SpriteMeshType.FullRect);
    }
}
