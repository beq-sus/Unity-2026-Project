using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// skill tree window on the level map, built in code
// 3 branches, click a skill to learn it
internal sealed class SkillTreeMenu : MonoBehaviour
{
    static readonly Color Cream = new Color32(255, 239, 198, 255);
    static readonly Color Dim = new Color32(170, 150, 185, 255);
    static readonly Color Gold = new Color32(239, 180, 74, 255);
    static readonly Color Mint = new Color32(146, 224, 147, 255);
    static readonly Color PanelColor = new Color32(45, 15, 65, 255);
    static readonly Color LockedColor = new Color32(125, 111, 145, 255);
    static readonly Color NoPointsColor = new Color32(174, 141, 195, 255);

    static readonly string[] BranchNames = { "ATTACK", "DEFENSE", "GOLD" };
    static readonly Color[] BranchColors =
    {
        new Color32(255, 120, 96, 255),
        new Color32(120, 190, 255, 255),
        new Color32(255, 214, 90, 255),
    };

    class Node
    {
        public SkillDefinition skill;
        public Image background;
        public Image trim;
        public Image icon;
        public TMP_Text state;
        public Image linkAbove;
    }

    static SkillTreeMenu instance;
    static readonly Sprite[] SkillIcons = new Sprite[9];

    readonly List<Node> nodes = new List<Node>();
    RectTransform overlay;
    TMP_Text pointsText;
    TMP_Text hintText;

    // open window
    internal static void Open(MonoBehaviour host)
    {
        if (instance == null)
        {
            Canvas canvas = host.GetComponentInParent<Canvas>();
            if (canvas == null)
                canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning("SkillTreeMenu: no canvas in scene");
                return;
            }

            instance = canvas.rootCanvas.gameObject.AddComponent<SkillTreeMenu>();
            instance.Build(canvas.rootCanvas.transform);
        }

        instance.overlay.SetAsLastSibling();
        instance.overlay.gameObject.SetActive(true);
        instance.Refresh();
    }

    void Close() => overlay.gameObject.SetActive(false);

    void Update()
    {
        if (overlay != null && overlay.gameObject.activeSelf &&
            Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            Close();
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    // build ui

    void Build(Transform canvas)
    {
        overlay = Box("SkillTree", canvas, Vector2.zero, Vector2.zero);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        AddPanel(overlay, new Color32(17, 7, 28, 205), false);

        RectTransform window = Box("Window", overlay, new Vector2(1320, 900), Vector2.zero);
        AddPanel(window, new Color32(38, 12, 46, 255));
        AddDecoration(window, "Gold Frame", new Vector2(1310, 890), new Color32(163, 107, 58, 255));
        AddDecoration(window, "Purple Bevel", new Vector2(1302, 882), new Color32(78, 34, 105, 255));
        AddDecoration(window, "Inner Panel", new Vector2(1288, 868), PanelColor);

        Label(window, "SKILL TREE", new Vector2(0, 393), new Vector2(460, 62), 49f, Cream, true);
        pointsText = Label(window, "", new Vector2(0, 327), new Vector2(700, 46), 36f, Gold, true);
        hintText = Label(window, "", new Vector2(0, 285), new Vector2(1100, 36), 24f, Dim);
        MakeButton(Box("Close", window, new Vector2(72, 64), new Vector2(602, 392)), "X", 34f, Close);

        float[] columnX = { -420f, 0f, 420f };
        float[] rowY = { 145f, -50f, -245f };

        for (int b = 0; b < 3; b++)
        {
            Label(window, BranchNames[b], new Vector2(columnX[b], 238), new Vector2(360, 42), 34f,
                BranchColors[b], true);
        }

        foreach (SkillDefinition skill in SkillTree.All)
        {
            int column = (int)skill.branch;
            Vector2 position = new Vector2(columnX[column], rowY[skill.tier]);
            Node node = new Node { skill = skill };

            const float iconX = -112f;
            RectTransform card = Box(skill.title, window, new Vector2(370, 144), position);
            Vector2 iconPosition = new Vector2(iconX + (skill.tier == 1 ? 20f : 0f), 0f);
            if (skill.tier > 0)
            {
                float previousX = iconX + (skill.tier == 2 ? 20f : 0f);
                Vector2 start = position + iconPosition;
                Vector2 end = position + new Vector2(previousX, rowY[skill.tier - 1] - position.y);
                Vector2 delta = end - start;
                RectTransform link = Box("Link", window, new Vector2(delta.magnitude, 5), (start + end) * 0.5f);
                link.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
                link.SetSiblingIndex(4); // Above the window fill and behind every skill.
                node.linkAbove = AddPanel(link, LockedColor, false);
                node.linkAbove.raycastTarget = false;
            }

            AddDiamond(card, "Shadow", 104f, iconPosition + new Vector2(0, -5), new Color32(27, 8, 38, 255));
            node.trim = AddDiamond(card, "Gold Rim", 100f, iconPosition, Gold);
            AddDiamond(card, "Inner Edge", 87f, iconPosition, new Color32(54, 17, 59, 255));
            node.background = AddDiamond(card, "Gem", 80f, iconPosition, BranchColors[column]);
            node.icon = AddSkillIcon(card, iconPosition, skill);

            AddPanel(card, Color.clear, false);
            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = node.background;
            SkillId id = skill.id;
            button.onClick.AddListener(() => OnNodeClicked(id, card));

            Label(card, skill.title, new Vector2(84, 35), new Vector2(196, 38), 30f, Cream, true);
            Label(card, skill.description, new Vector2(84, -3), new Vector2(196, 44), 22f, Cream);
            node.state = Label(card, "", new Vector2(84, -42), new Vector2(196, 28), 22f, Cream, true);

            nodes.Add(node);
        }

        MakeButton(Box("Reset", window, new Vector2(300, 70), new Vector2(0, -385)), "RESET SKILLS", 30f,
            () => { SkillTree.ResetAll(); Refresh(); });
    }

    // refresh

    void Refresh()
    {
        int points = SkillTree.Points;
        pointsText.text = "SKILL POINTS: " + points;
        hintText.text = $"Finish a level with 3 stars = +1 point (first time)   |   " +
                        $"3-star levels: {SaveManager.ThreeStarLevelCount}/{SaveManager.LevelCount}";

        foreach (Node node in nodes)
        {
            SkillId id = node.skill.id;
            bool learned = SkillTree.IsLearned(id);
            bool unlocked = SkillTree.IsUnlocked(id);
            bool canLearn = SkillTree.CanLearn(id);

            if (learned)
            {
                node.background.color = Color.Lerp(BranchColors[(int)node.skill.branch], PanelColor, 0.15f);
                node.trim.color = Mint;
                node.state.text = "LEARNED";
            }
            else if (canLearn)
            {
                node.background.color = Color.Lerp(BranchColors[(int)node.skill.branch], PanelColor, 0.3f);
                node.trim.color = Gold;
                node.state.text = "LEARN  (" + CostLabel(node.skill.cost) + ")";
            }
            else if (unlocked)
            {
                node.background.color = Color.Lerp(BranchColors[(int)node.skill.branch], PanelColor, 0.6f);
                node.trim.color = new Color32(151, 108, 176, 255);
                node.state.text = "NEED " + CostLabel(node.skill.cost);
            }
            else
            {
                node.background.color = new Color32(68, 48, 85, 255);
                node.trim.color = new Color32(84, 65, 101, 255);
                node.state.text = "LOCKED";
            }

            node.icon.color = unlocked ? Color.white : new Color(0.78f, 0.75f, 0.84f);
            Color stateColor = learned ? Mint : canLearn ? Gold : Dim;
            node.state.colorGradient = new VertexGradient(stateColor);
            if (node.linkAbove != null)
                node.linkAbove.color = unlocked ? Gold : new Color32(86, 61, 103, 255);
        }
    }

    static string CostLabel(int cost) => cost == 1 ? "1 POINT" : cost + " POINTS";

    void OnNodeClicked(SkillId id, RectTransform card)
    {
        if (SkillTree.Learn(id))
        {
            BattleAudio.PlayPurchase();
            StartCoroutine(Punch(card));
        }
        Refresh();
    }

    System.Collections.IEnumerator Punch(Transform target)
    {
        const float duration = 0.2f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float s = 1f + Mathf.Sin(Mathf.Clamp01(t / duration) * Mathf.PI) * 0.08f;
            target.localScale = new Vector3(s, s, 1f);
            yield return null;
        }
        target.localScale = Vector3.one;
    }

    // ui helpers

    static Button MakeButton(RectTransform rect, string caption, float size, UnityEngine.Events.UnityAction action)
    {
        Image image = AddPanel(rect, NoPointsColor);
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        DoomspireTypography.ApplyGemButton(button);
        button.onClick.AddListener(action);
        Label(rect, caption, Vector2.zero, rect.sizeDelta - new Vector2(12, 6), size, Cream, true);
        return button;
    }

    static Image AddDiamond(Transform parent, string name, float size, Vector2 position, Color color)
    {
        RectTransform diamond = Box(name, parent, new Vector2(size, size), position);
        diamond.localRotation = Quaternion.Euler(0, 0, 45f);
        Image image = AddPanel(diamond, color);
        image.raycastTarget = false;
        return image;
    }

    static Image AddSkillIcon(Transform parent, Vector2 position, SkillDefinition skill)
    {
        const float size = 91f;
        Image image = Box("Skill Icon", parent, new Vector2(size, size), position).gameObject.AddComponent<Image>();
        int index = (int)skill.branch * 3 + skill.tier;
        if (SkillIcons[index] == null)
        {
            Texture2D atlas = Resources.Load<Texture2D>("Doomspire/SkillIcons");
            if (atlas != null)
            {
                // Cell boundaries follow the transparent gutters in the artwork.
                int[] columns = { 0, 420, 815, 1254 };
                int[] rows = { 0, 418, 817, 1254 };
                int row = (int)skill.branch;
                int column = skill.tier;
                // Each atlas row contains a branch in tier order.
                float scaleX = atlas.width / 1254f;
                float scaleY = atlas.height / 1254f;
                Rect crop = new Rect(columns[column] * scaleX, atlas.height - rows[row + 1] * scaleY,
                    (columns[column + 1] - columns[column]) * scaleX, (rows[row + 1] - rows[row]) * scaleY);
                SkillIcons[index] = Sprite.Create(atlas, crop, new Vector2(0.5f, 0.5f),
                    100f, 0, SpriteMeshType.FullRect);
            }
        }

        image.sprite = SkillIcons[index];
        image.enabled = image.sprite != null;
        image.preserveAspect = true;
        image.raycastTarget = false;
        return image;
    }


    static void AddDecoration(Transform parent, string name, Vector2 size, Color color)
    {
        Image image = AddPanel(Box(name, parent, size, Vector2.zero), color);
        image.raycastTarget = false;
    }


    static Image AddPanel(RectTransform rect, Color color, bool rounded = true)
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

    static TMP_Text Label(Transform parent, string text, Vector2 position, Vector2 size, float fontSize,
        Color color, bool heading = false)
    {
        TMP_Text label = Box("Label", parent, size, position).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.color = color;
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = label.fontSizeMax = fontSize;
        label.fontSizeMin = fontSize * 0.6f;
        label.enableAutoSizing = true;
        label.raycastTarget = false;
        DoomspireTypography.Apply(label, heading);
        if (heading)
        {
            // keep branch color
            label.color = Color.white;
            label.enableVertexGradient = true;
            Color bottom = Color.Lerp(color, Color.black, 0.25f);
            label.colorGradient = new VertexGradient(color, color, bottom, bottom);
        }
        return label;
    }

    static RectTransform Box(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }
}
