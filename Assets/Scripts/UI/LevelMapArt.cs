using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Restyles the level select map (tower art, number badges, gem buttons, Bestiary button).
// Tools > Doomspire > Bake Level Select Look runs this once in the editor and saves the result
// into the scene, so the Scene view looks like the game. Unbaked scenes still get it at runtime.
public static class LevelMapArt
{
    private static readonly Color32 Ink = new Color32(53, 29, 38, 255);
    private static readonly Color32 Cream = new Color32(255, 240, 205, 255);
    private static readonly Color32 Gold = new Color32(255, 190, 55, 255);
    private static readonly Vector2 FirstTowerOffset = new Vector2(68f, 30f);
    private static Sprite frame;
    private static Sprite openTower;
    private static Sprite lockedTower;

    public static void Apply(LevelSelectManager map)
    {
        LoadTowers();
        if (frame == null)
            frame = CreateFrame();

        foreach (LevelNode node in map.levels)
        {
            if (node == null)
                continue;

            if (node.levelNumber == 1)
                node.OffsetOnMap(FirstTowerOffset);

            if (node.towerImage != null && openTower != null && lockedTower != null)
            {
                node.openSprite = openTower;
                node.lockedSprite = lockedTower;
                node.towerImage.preserveAspect = true;

                // The replacement tower roof sits inside the sprite's transparent padding.
                if (node.flag != null && node.flag.transform is RectTransform flag)
                    flag.anchoredPosition = new Vector2(4f, -52f);
            }

            if (node.glowRing != null && node.glowRing.TryGetComponent(out Image ring))
                ring.color = new Color32(255, 221, 129, 255);

            if (node.starEmpty != null && node.stars != null)
            {
                foreach (Image star in node.stars)
                    if (star != null) star.preserveAspect = true;
            }

            if (node.transform is RectTransform towerRect)
            {
                Image badge = AddFrame("Level Number", towerRect, new Vector2(0.5f, 0f),
                    new Vector2(0f, 4f), new Vector2(48f, 40f));
                AddLabel(badge.rectTransform, node.levelNumber.ToString(),
                    new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(38f, 34f), 26f, Cream);
            }
        }

        foreach (GameObject root in map.gameObject.scene.GetRootGameObjects())
        {
            foreach (RectTransform group in root.GetComponentsInChildren<RectTransform>(true))
            {
                if (group.name == "Path_1_2")
                    AlignFirstPath(group);
            }

            foreach (Image image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.name == "Dash" && image.transform.parent != null &&
                    image.transform.parent.name.StartsWith("Path_", System.StringComparison.Ordinal))
                    image.color = new Color32(235, 194, 138, 255);
            }
        }

        ApplyHud(map);
    }

    private static void ApplyHud(LevelSelectManager map)
    {
        Transform xpBar = map.backButton != null ? map.backButton.transform.parent?.Find("XPBar") : null;
        if (xpBar != null)
            xpBar.gameObject.SetActive(false);

        DoomspireTypography.ApplyGemBackButton(map.backButton);
        if (DoomspireTypography.ApplyGemButton(map.skillTreeButton))
        {
            var skillRect = (RectTransform)map.skillTreeButton.transform;
            AddLabel(skillRect, "SKILL TREE", new Vector2(0.5f, 0.5f), Vector2.zero,
                new Vector2(skillRect.rect.width * 0.8f, skillRect.rect.height * 0.68f), 39f, Cream);
        }
        BestiaryMenu.Attach(map.skillTreeButton);
    }

    private static void AlignFirstPath(RectTransform group)
    {
        if (group.childCount < 2 || group.GetChild(0) is not RectTransform first ||
            group.GetChild(group.childCount - 1) is not RectTransform last)
            return;

        Vector2 start = first.anchoredPosition + FirstTowerOffset * 0.82f;
        Vector2 end = last.anchoredPosition;
        Vector2 direction = end - start;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;

        for (int i = 0; i < group.childCount; i++)
        {
            if (group.GetChild(i) is not RectTransform dash)
                continue;

            dash.anchoredPosition = Vector2.Lerp(start, end, (float)i / (group.childCount - 1));
            dash.localRotation = Quaternion.Euler(0f, 0f, angle);
        }
    }

    private static void LoadTowers()
    {
        if (openTower != null && lockedTower != null)
            return;

        Texture2D art = Resources.Load<Texture2D>("Doomspire/MapTowers");
        if (art == null)
            return;

        openTower = Sprite.Create(art, new Rect(art.width * 0.105f, 0f, art.width * 0.33f, art.height),
            new Vector2(0.5f, 0.5f));
        lockedTower = Sprite.Create(art, new Rect(art.width * 0.565f, 0f, art.width * 0.33f, art.height),
            new Vector2(0.5f, 0.5f));
    }

    private static Image AddFrame(string name, RectTransform parent, Vector2 anchor, Vector2 offset, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
        var image = rect.GetComponent<Image>();
        image.raycastTarget = false;
        SetFrame(image);
        return image;
    }

    private static void SetFrame(Image image)
    {
        image.sprite = frame;
        image.color = Color.white;
        image.type = Image.Type.Sliced;
        image.preserveAspect = false;
    }

    private static void AddLabel(RectTransform parent, string text, Vector2 anchor, Vector2 offset,
        Vector2 size, float fontSize, Color color)
    {
        var label = new GameObject(text, typeof(RectTransform), typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        RectTransform rect = label.rectTransform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = offset;
        rect.sizeDelta = size;
        label.raycastTarget = false;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = fontSize;
        label.enableAutoSizing = true;
        label.fontSizeMin = fontSize * 0.65f;
        label.fontSizeMax = fontSize;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.text = text;
        label.color = color;
        DoomspireTypography.Apply(label, true);
    }

    private static Sprite CreateFrame()
    {
        const int size = 48;
        const int radius = 12;
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - size / 2f) - (size / 2f - radius));
                float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - size / 2f) - (size / 2f - radius));
                float edge = radius - Mathf.Sqrt(dx * dx + dy * dy);
                if (edge <= 0f) continue;
                Color color = edge < 2.5f ? Ink :
                    edge < 6f ? Color.Lerp(new Color32(169, 104, 47, 255), Gold, y / (size - 1f)) :
                    Color.Lerp(new Color32(26, 51, 103, 255), new Color32(55, 100, 172, 255), y / (size - 1f));
                color.a = Mathf.Clamp01(edge);
                pixels[y * size + x] = color;
            }
        }
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }
}
