using UnityEngine;
using UnityEngine.UI;

internal static class TowerHealthBarArt
{
    private static Sprite frame;
    private static Sprite fill;

    internal static bool Apply(Image meter)
    {
        if (meter == null || meter.transform.parent == null ||
            !meter.transform.parent.TryGetComponent(out Image background) ||
            background.name != "HPBarBackground")
            return false;

        if (frame == null)
            frame = DrawBar(true);
        if (fill == null)
            fill = DrawBar(false);

        background.sprite = frame;
        background.type = Image.Type.Simple;
        background.color = Color.white;

        meter.sprite = fill;
        meter.type = Image.Type.Filled;
        meter.fillMethod = Image.FillMethod.Horizontal;
        meter.fillOrigin = (int)Image.OriginHorizontal.Left;
        return true;
    }

    private static Sprite DrawBar(bool isFrame)
    {
        int width = isFrame ? 620 : 600;
        int height = isFrame ? 55 : 35;
        float radius = isFrame ? 16f : 9f;
        var pixels = new Color32[width * height];
        Color ink = new Color32(47, 25, 38, 255);
        Color topEdge = new Color32(232, 175, 88, 255);
        Color bottomEdge = new Color32(146, 86, 53, 255);

        for (int y = 0; y < height; y++)
        {
            float t = y / (height - 1f);
            for (int x = 0; x < width; x++)
            {
                float dx = Mathf.Max(radius - Mathf.Min(x + 0.5f, width - x - 0.5f), 0f);
                float dy = Mathf.Max(radius - Mathf.Min(y + 0.5f, height - y - 0.5f), 0f);
                float edge = radius - Mathf.Sqrt(dx * dx + dy * dy);
                if (edge <= 0f)
                    continue;

                Color color;
                if (isFrame)
                {
                    color = edge < 3f ? ink : edge < 6f
                        ? Color.Lerp(bottomEdge, topEdge, t)
                        : new Color32(74, 40, 48, 255);
                }
                else
                {
                    float shade = Mathf.Lerp(0.59f, 1f, Mathf.SmoothStep(0f, 1f, t));
                    color = Color.white * (edge < 1.5f ? shade * 0.7f : shade);
                }

                color.a = Mathf.Clamp01(edge);
                pixels[y * width + x] = color;
            }
        }

        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f),
            100f, 0, SpriteMeshType.FullRect);
    }
}
