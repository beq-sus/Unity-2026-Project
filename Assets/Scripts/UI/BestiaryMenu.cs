using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

internal sealed class BestiaryMenu : MonoBehaviour
{
    private const int EntriesPerPage = 5;
    private static Sprite wolfBookIcon;
    private static TMP_FontAsset bookFont;
    private static readonly Color Ink = new Color32(67, 31, 35, 255);
    private static readonly Color Cream = new Color32(255, 239, 198, 255);
    private static readonly Color Plum = new Color32(69, 27, 84, 255);
    private static readonly string[] Biomes = { "FOREST", "MOUNTAIN", "SEA", "STORM", "VOLCANO" };
    private readonly List<(int Level, int Slot)> entries = new List<(int, int)>();
    private readonly List<GameObject> rows = new List<GameObject>();
    private RectTransform overlay;
    private RectTransform leftPage;
    private RawImage artwork;
    private TMP_Text enemyName;
    private TMP_Text biomeName;
    private TMP_Text ability;
    private TMP_Text pageLabel;
    private TMP_Text empty;
    private Button previous;
    private Button next;
    private int page;

    // A baked Bestiary button (saved in the scene) connects its click here.
    void Awake()
    {
        Button button = GetComponent<Button>();
        if (button != null) button.onClick.AddListener(Open);
    }

    internal static void Attach(Button skillTree)
    {
        if (skillTree == null || skillTree.transform is not RectTransform skill)
            return;

        float height = skill.rect.height;
        float width = skill.rect.width;
        RectTransform control = Box("BestiaryButton", skill.parent, new Vector2(width, height), skill.anchoredPosition);
        control.anchorMin = skill.anchorMin;
        control.anchorMax = skill.anchorMax;
        control.pivot = skill.pivot;
        control.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        control.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        control.anchoredPosition = skill.anchoredPosition - new Vector2(width + 26f, 0f);

        BestiaryMenu menu = control.gameObject.AddComponent<BestiaryMenu>();
        MakeButton(control, null, 0f, menu.Open);

        if (wolfBookIcon == null)
        {
            Texture2D texture = Resources.Load<Texture2D>("Doomspire/BestiaryWolfBook");
            if (texture != null)
            {
                wolfBookIcon = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f));
            }
        }

        float labelOffset = 0f;
        if (wolfBookIcon != null)
        {
            RectTransform badge = Box("Wolf Book Icon", control, Vector2.one * (height * 0.82f),
                new Vector2(-width * 0.30f, 0f));
            Image emblem = AddPanel(badge, Color.white, false);
            emblem.sprite = wolfBookIcon;
            emblem.preserveAspect = true;
            emblem.raycastTarget = false;
            labelOffset = width * 0.10f;
        }

        Label(control, "BESTIARY", new Vector2(labelOffset, 0f),
            new Vector2(width * 0.57f, height * 0.68f), 39f, Cream, true);
    }

    private void Open()
    {
        if (overlay == null)
            Build();

        entries.Clear();
        for (int level = 1; level <= SaveManager.LevelCount; level++)
        for (int slot = 0; slot < 6; slot++)
            if (SaveManager.HasEncountered(level, slot))
                entries.Add((level, slot));

        overlay.SetAsLastSibling();
        overlay.gameObject.SetActive(true);
        ShowPage(0);
    }

    private void Close() => overlay.gameObject.SetActive(false);

    private void Update()
    {
        if (overlay != null && overlay.gameObject.activeSelf && Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            Close();
    }

    private void Build()
    {
        Canvas canvas = GetComponentInParent<Canvas>().rootCanvas;
        overlay = Box("Bestiary", canvas.transform, Vector2.zero, Vector2.zero);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        AddPanel(overlay, new Color32(17, 7, 28, 197), false);

        RectTransform book = Box("Open Book", overlay, new Vector2(1240, 820), Vector2.zero);
        Texture2D bookArt = Resources.Load<Texture2D>("Doomspire/BestiaryBook");
        if (bookArt != null)
        {
            RawImage image = book.gameObject.AddComponent<RawImage>();
            image.texture = bookArt;
            image.raycastTarget = false;
        }
        else
        {
            AddPanel(book, new Color32(247, 221, 166, 255));
        }

        MakeButton(Box("Heading", book, new Vector2(435, 78), new Vector2(0, 336)),
            "BESTIARY", 46f, null);
        MakeButton(Box("Close", book, new Vector2(72, 64), new Vector2(489, 335)), "X", 34f, Close);

        leftPage = Box("Discovered Enemies", book, new Vector2(470, 499), new Vector2(-263, -18));
        Label(leftPage, "Encounters", new Vector2(0, 273), new Vector2(435, 42), 29f, Ink, true);
        empty = Label(leftPage, "No enemies discovered yet.", Vector2.zero, new Vector2(390, 100), 34f, Ink);
        previous = MakeButton(Box("Previous", leftPage, new Vector2(58, 44), new Vector2(-154, -273)), "<", 25f,
            () => ShowPage(page - 1));
        next = MakeButton(Box("Next", leftPage, new Vector2(58, 44), new Vector2(154, -273)), ">", 25f,
            () => ShowPage(page + 1));
        pageLabel = Label(leftPage, "", new Vector2(0, -273), new Vector2(180, 42), 24f, Ink);

        RectTransform rightPage = Box("Enemy Details", book, new Vector2(480, 575), new Vector2(255, -10));
        enemyName = Label(rightPage, "", new Vector2(0, 228), new Vector2(455, 55), 38f, Ink, true);
        biomeName = Label(rightPage, "", new Vector2(0, 181), new Vector2(425, 35), 23f, Ink);
        biomeName.fontStyle = FontStyles.Italic;
        artwork = Box("Enemy Artwork", rightPage, Vector2.zero, new Vector2(0, 16))
            .gameObject.AddComponent<RawImage>();
        artwork.raycastTarget = false;
        ability = Label(rightPage, "", new Vector2(0, -168), new Vector2(410, 115), 29f, Ink);
    }

    private void ShowPage(int requestedPage)
    {
        int pages = Mathf.CeilToInt(entries.Count / (float)EntriesPerPage);
        page = Mathf.Clamp(requestedPage, 0, Mathf.Max(0, pages - 1));

        foreach (GameObject row in rows)
        {
            row.SetActive(false);
            Destroy(row);
        }
        rows.Clear();
        previous.gameObject.SetActive(pages > 1);
        next.gameObject.SetActive(pages > 1);
        previous.interactable = page > 0;
        next.interactable = page + 1 < pages;
        pageLabel.text = pages > 1 ? $"{page + 1} / {pages}" : "";
        empty.gameObject.SetActive(entries.Count == 0);

        int first = page * EntriesPerPage;
        int end = Mathf.Min(first + EntriesPerPage, entries.Count);
        for (int index = first; index < end; index++)
        {
            var entry = entries[index];
            var item = EnemyWaveCard.GetEntry(entry.Level, entry.Slot);
            RectTransform row = Box(item.Name, leftPage, new Vector2(438, 76), new Vector2(0, 197 - (index - first) * 87f));
            Image background = AddPanel(row, Plum);
            Button button = row.gameObject.AddComponent<Button>();
            button.targetGraphic = background;
            button.onClick.AddListener(() => SelectEntry(entry, background));
            EnemyWaveCard.AddPortrait(row, entry.Level, entry.Slot, new Vector2(-173, 0), 62f);
            TMP_Text label = Label(row, item.Name, new Vector2(40, 0), new Vector2(316, 60), 27f, Cream, true, bookText: true);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            rows.Add(row.gameObject);
        }

        if (first < entries.Count)
        {
            SelectEntry(entries[first], rows[0].GetComponent<Image>());
        }
        else
        {
            enemyName.text = "";
            biomeName.text = "";
            artwork.enabled = false;
            ability.text = "Meet an enemy in battle to add it to this book.";
        }
    }

    private void SelectEntry((int Level, int Slot) entry, Image selectedRow)
    {
        foreach (GameObject row in rows)
            row.GetComponent<Image>().color = Plum;
        selectedRow.color = new Color32(118, 55, 134, 255);

        var item = EnemyWaveCard.GetEntry(entry.Level, entry.Slot);
        enemyName.text = BookTitle(item.Name);
        biomeName.text = BookTitle(entry.Slot == 5 ? Biomes[entry.Level - 1] + " BOSS" : Biomes[entry.Level - 1]);
        ability.text = item.Ability;
        EnemyWaveCard.SetFullArtwork(artwork, entry.Level, entry.Slot, new Vector2(410, 255));
    }

    private static Button MakeButton(RectTransform rect, string caption, float size, UnityEngine.Events.UnityAction action)
    {
        Image image = AddPanel(rect, Plum);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        DoomspireTypography.ApplyGemButton(button);
        if (action != null)
            button.onClick.AddListener(action);
        else
        {
            button.enabled = false;
            image.raycastTarget = false;
        }

        if (!string.IsNullOrEmpty(caption))
            Label(rect, caption, Vector2.zero, rect.sizeDelta - new Vector2(12, 6), size, Cream, true);
        return button;
    }

    private static Image AddPanel(RectTransform rect, Color color, bool rounded = true)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        if (rounded)
        {
            image.sprite = DoomspireVictoryOverlay.GetRoundedSprite();
            image.type = Image.Type.Sliced;
        }
        return image;
    }

    private static string BookTitle(string text) =>
        System.Globalization.CultureInfo.InvariantCulture.TextInfo.ToTitleCase(text.ToLowerInvariant());

    private static TMP_Text Label(Transform parent, string text, Vector2 position, Vector2 size, float fontSize,
        Color color, bool heading = false, bool bookText = false)
    {
        TMP_Text label = Box(text, parent, size, position).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = label.fontSizeMax = fontSize;
        label.fontSizeMin = fontSize * 0.68f;
        label.enableAutoSizing = true;
        label.raycastTarget = false;
        if (bookText || color == Ink)
        {
            if (bookFont == null)
            {
                Font source = Resources.Load<Font>("Doomspire/AveriaSerifLibre-Regular");
                if (source != null)
                    bookFont = TMP_FontAsset.CreateFontAsset(source);
            }

            if (bookFont != null)
            {
                label.font = bookFont;
                label.fontSharedMaterial = bookFont.material;
                label.fontStyle = heading ? FontStyles.Bold : FontStyles.Normal;
                label.characterSpacing = heading ? 0.75f : 0f;

                // Warm, uneven tones suggest faded ink on paper and worn gold on tabs.
                Color32 light = color == Ink
                    ? new Color32(133, 85, 56, 255)
                    : new Color32(255, 233, 183, 255);
                Color32 dark = color == Ink
                    ? new Color32(74, 40, 36, 255)
                    : new Color32(213, 168, 105, 255);
                label.color = Color.white;
                label.enableVertexGradient = true;
                label.colorGradient = new VertexGradient(light, Color.Lerp(light, dark, 0.35f), dark, dark);
                return label;
            }
        }

        DoomspireTypography.Apply(label, heading && color != Ink);
        return label;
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
