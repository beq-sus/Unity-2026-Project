using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

internal static class EnemyWaveCard
{
    private static readonly (string Name, string Ability, string Sheet)[][] Enemies =
    {
        new[] {
            ("MUSHROOM SPROUT", "From wave 2, leaves spores that weaken your hits.", "ForestSproutWalk"),
            ("THORN WOLF", "The pack speeds up whenever a wolf falls.", "ForestThornWolfRun"),
            ("MOSSBACK GOLEM", "Disguises itself as a rock. Speeds up when it loses its moss.", "ForestGolemWalk"),
            ("BRAMBLE BOAR", "Thick brambles absorb damage above half health.", "ForestSpecialistMotion"),
            ("SPORE ARCHER", "Stops at range and fires arrows at the tower.", "ForestSpecialistMotion"),
            ("ROTROOT ANCIENT", "Summons sprouts and wolves. Aim for the glowing weak spot as it moves.", "RotrootWalk"),
        },
        new[] {
            ("STONECRAB", "Click the rear side to bypass its armored shell.", "MountainCoreMotionA"),
            ("CLIFFCLIMBER", "Bounds toward the tower in leaps.", "MountainCoreMotionA"),
            ("BOULDERHURLER", "Slow tank that throws heavy boulders from range.", "MountainCoreMotionB"),
            ("CRYSTAL SENTINEL", "Its crystal shield hardens and drops in cycles.", "MountainSpecialistMotion"),
            ("SCREE RUNNER", "Closes the gap with quick, repeated jumps.", "MountainSpecialistMotion"),
            ("GRANITE TITAN", "Throws massive boulders. Its core opens after impact.", "MountainCoreMotionB"),
        },
        new[] {
            ("SHELLGUARD", "Shields a nearby ally, reducing the damage it takes.", "SeaCoreMotionA"),
            ("TIDE EEL", "Dives to move faster and resist clicks.", "SeaCoreMotionA"),
            ("BUBBLE JELLY", "Fires bubbles at the tower from range.", "SeaCoreMotionB"),
            ("REEF TURTLE", "Hides in its shell when it reaches the tower.", "SeaSpecialistMotion"),
            ("PEARL MENDER", "Heals wounded enemies nearby.", "SeaSpecialistMotion"),
            ("TIDE KRAKEN", "Its tentacles maintain a shield. Destroy each tentacle to expose the Kraken.", "SeaCoreMotionB"),
        },
        new[] {
            ("SPARK WISP", "Surges forward in bursts of speed.", "StormMotionA"),
            ("STORM DRONE", "Cycles its shield while firing from range.", "StormMotionA"),
            ("THUNDER GOLEM", "Slow, heavy hits follow a long windup.", "StormMotionB"),
            ("COIL SCARAB", "Armored between bursts, vulnerable while dashing.", "StormMotionB"),
            ("LIGHTNING MAGE", "Channels lightning that deals more damage the longer it lasts.", "StormMotionC"),
            ("STORM WARDEN", "Destroy both pylons, then hit the moving spark to bypass its armor.", "StormMotionC"),
        },
        new[] {
            ("ASH IMP", "Rushes to the tower and attacks up close.", "VolcanoMotionA"),
            ("LAVA SLIME", "Splits into two smaller droplets when defeated.", "VolcanoMotionA"),
            ("OBSIDIAN GUARD", "Bashes with its shield and opens its guard after striking.", "VolcanoMotionB"),
            ("EMBER CENTIPEDE", "Bites twice in quick succession.", "VolcanoMotionB"),
            ("EMBER SALAMANDER", "Breathes a cone of fire and leaves burning ground.", "VolcanoMotionC"),
            ("MAGMAHORN", "Hit three glowing weak points during its charge to stop the eruption.", "VolcanoMotionC"),
        }
    };

    // Face center (bottom-left origin) and crop size within the animation frame.
    private static readonly Vector3[][] PortraitCrops =
    {
        new[] { new Vector3(.57f, .39f, .57f), new Vector3(.82f, .52f, .36f), new Vector3(.66f, .56f, .48f),
            new Vector3(.71f, .55f, .52f), new Vector3(.55f, .66f, .52f) },
        new[] { new Vector3(.56f, .48f, .55f), new Vector3(.67f, .72f, .51f), new Vector3(.58f, .70f, .52f),
            new Vector3(.59f, .74f, .52f), new Vector3(.56f, .70f, .52f) },
        new[] { new Vector3(.56f, .47f, .51f), new Vector3(.83f, .53f, .36f), new Vector3(.58f, .56f, .59f),
            new Vector3(.82f, .57f, .40f), new Vector3(.57f, .75f, .48f) },
        new[] { new Vector3(.60f, .52f, .56f), new Vector3(.54f, .51f, .62f), new Vector3(.71f, .67f, .47f),
            new Vector3(.64f, .49f, .51f), new Vector3(.50f, .77f, .44f) },
        new[] { new Vector3(.64f, .61f, .50f), new Vector3(.62f, .43f, .62f), new Vector3(.62f, .70f, .46f),
            new Vector3(.82f, .46f, .37f), new Vector3(.78f, .47f, .44f) }
    };

    private static Sprite circle;

    internal static (string Name, string Ability, string Sheet) GetEntry(int level, int slot) =>
        Enemies[level - 1][slot];

    internal static IEnumerator Preview(Canvas canvas, int level, int wave, System.Func<bool> ended)
    {
        if (canvas == null || level < 1 || level > Enemies.Length || wave < 1 || wave > 5)
            yield break;

        var enemy = Enemies[level - 1][wave - 1];
        RectTransform root = Box("Enemy Introduction", canvas.transform, new Vector2(680, 176), new Vector2(0, -260));
        var sorting = root.gameObject.AddComponent<Canvas>();
        sorting.overrideSorting = true;
        sorting.sortingLayerID = canvas.sortingLayerID;
        sorting.sortingOrder = 50;
        var group = root.gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        Panel(root, new Color32(214, 152, 63, 255));
        Panel(Box("Face", root, new Vector2(674, 170), Vector2.zero), new Color32(57, 21, 81, 248));
        AddPortrait(root, level, wave - 1, new Vector2(-251, 0), 138f);
        Label(root, $"WAVE {wave}  /  NEW ENEMY", new Vector2(66, 56), new Vector2(468, 27), 21,
            new Color32(255, 200, 88, 255), true);
        Label(root, enemy.Name, new Vector2(66, 17), new Vector2(468, 46), 34, Color.white, true);
        Label(root, enemy.Ability, new Vector2(66, -43), new Vector2(468, 58), 25,
            new Color32(244, 228, 249, 255), false);

        const float duration = 2.65f;
        for (float t = 0f; t < duration && !ended(); t += Time.deltaTime)
        {
            group.alpha = BattlePauseMenu.IsOpen || UpgradeShop.IsOpen ? 0f :
                Mathf.Clamp01(Mathf.Min(t / 0.18f, (duration - t) / 0.23f));
            yield return null;
        }
        Object.Destroy(root.gameObject);
    }

    internal static void AddPortrait(Transform root, int level, int slot, Vector2 position, float diameter)
    {
        if (circle == null)
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            var center = Vector2.one * (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                byte alpha = (byte)(255f * Mathf.Clamp01(size * 0.5f - Vector2.Distance(center, new Vector2(x, y))));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            circle = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        RectTransform rim = Box("Portrait Rim", root, Vector2.one * diameter, position);
        Vector2 innerSize = Vector2.one * (diameter * 0.93f);
        MakeImage(rim, circle, new Color32(247, 182, 60, 255));
        RectTransform mask = Box("Portrait Mask", rim, innerSize, Vector2.zero);
        MakeImage(mask, circle, Color.white);
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        RectTransform background = Box("Portrait Background", mask, innerSize, Vector2.zero);
        MakeImage(background, circle, new Color32(95, 36, 131, 255));
        Texture2D textureArt = Resources.Load<Texture2D>("Doomspire/" + GetEntry(level, slot).Sheet);
        if (textureArt == null)
            return;

        var art = Box("Enemy Portrait", mask, innerSize, Vector2.zero).gameObject.AddComponent<RawImage>();
        art.texture = textureArt;
        art.raycastTarget = false;
        Rect frame = SourceFrame(textureArt, level, slot);
        Vector3 crop = slot == 5 ? new Vector3(.65f, .69f, .52f) : PortraitCrops[level - 1][slot];
        float portraitSize = Mathf.Min(frame.width, frame.height) * crop.z;
        float half = portraitSize / 2f;
        float portraitX = Mathf.Clamp(frame.width * crop.x, half, frame.width - half);
        float portraitY = frame.y + Mathf.Clamp(frame.height * crop.y, half, frame.height - half);
        art.uvRect = new Rect((portraitX - portraitSize / 2f) / textureArt.width,
            (portraitY - portraitSize / 2f) / textureArt.height, portraitSize / textureArt.width, portraitSize / textureArt.height);
    }

    internal static void SetFullArtwork(RawImage image, int level, int slot, Vector2 maxSize)
    {
        Texture2D art = Resources.Load<Texture2D>("Doomspire/" + GetEntry(level, slot).Sheet);
        image.enabled = art != null;
        if (art == null)
            return;

        Rect frame = SourceFrame(art, level, slot);
        image.texture = art;
        image.uvRect = new Rect(frame.x / art.width, frame.y / art.height,
            frame.width / art.width, frame.height / art.height);
        image.rectTransform.sizeDelta = frame.size * Mathf.Min(maxSize.x / frame.width, maxSize.y / frame.height);
    }

    private static Rect SourceFrame(Texture2D texture, int level, int slot)
    {
        bool forestArt = level == 1 && (slot <= 2 || slot == 5);
        bool specialist = level <= 3 && (slot == 3 || slot == 4);
        int row = forestArt ? 0 : specialist ? slot - 3 : slot % 2;
        float width = texture.width / (forestArt ? 2f : 4f);
        if (slot == 5 && level == 4) width = texture.width * (410f / 1774f);
        float height = texture.height / 2f;
        return new Rect(0f, (1 - row) * height, width, height);
    }

    private static void Panel(RectTransform rect, Color color)
    {
        MakeImage(rect, DoomspireVictoryOverlay.GetRoundedSprite(), color).type = Image.Type.Sliced;
    }

    private static Image MakeImage(RectTransform rect, Sprite sprite, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static void Label(Transform parent, string text, Vector2 position, Vector2 size, float fontSize,
        Color color, bool important)
    {
        var label = Box(text, parent, size, position).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.fontSizeMin = fontSize * 0.8f;
        label.fontSizeMax = fontSize;
        label.enableAutoSizing = true;
        label.color = color;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        DoomspireTypography.Apply(label, important);
    }

    private static RectTransform Box(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }
}
