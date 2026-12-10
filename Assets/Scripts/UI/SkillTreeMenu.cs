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
    static readonly Color PanelColor = new Color32(38, 16, 50, 245);

    // skill colors
    static readonly Color LearnedColor = new Color32(76, 150, 62, 255);     // learned
    static readonly Color AvailableColor = new Color32(214, 156, 42, 255);  // can learn
    static readonly Color NoPointsColor = new Color32(98, 54, 118, 255);    // no points
    static readonly Color LockedColor = new Color32(58, 48, 66, 255);       // locked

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
        public Outline glow;
        public TMP_Text state;
        public Image linkAbove;
    }

    static SkillTreeMenu instance;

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
        AddPanel(window, PanelColor);

        Label(window, "SKILL TREE", new Vector2(0, 400), new Vector2(600, 80), 58f, Cream, true);
        pointsText = Label(window, "", new Vector2(0, 340), new Vector2(700, 50), 36f, Cream, true);
        hintText = Label(window, "", new Vector2(0, 295), new Vector2(1100, 40), 24f, Dim);

        MakeButton(Box("Close", window, new Vector2(72, 64), new Vector2(600, 405)), "X", 34f, Close);

        float[] columnX = { -420f, 0f, 420f };
        float[] rowY = { 145f, -50f, -245f };

        for (int b = 0; b < 3; b++)
        {
            Label(window, BranchNames[b], new Vector2(columnX[b], 252), new Vector2(360, 42), 34f,
                BranchColors[b], true);
        }

        foreach (SkillDefinition skill in SkillTree.All)
        {
            int column = (int)skill.branch;
            Vector2 position = new Vector2(columnX[column], rowY[skill.tier]);
            Node node = new Node { skill = skill };

            // line to skill above
            if (skill.tier > 0)
            {
                RectTransform link = Box("Link", window, new Vector2(10, 70), position + new Vector2(0, 100));
                node.linkAbove = link.gameObject.AddComponent<Image>();
                node.linkAbove.raycastTarget = false;
            }

            RectTransform card = Box(skill.title, window, new Vector2(360, 140), position);
            node.background = AddPanel(card, LockedColor);
            node.glow = card.gameObject.AddComponent<Outline>();
            node.glow.effectColor = new Color32(255, 226, 120, 200);
            node.glow.effectDistance = new Vector2(4f, -4f);

            Button button = card.gameObject.AddComponent<Button>();
            button.targetGraphic = node.background;
            SkillId id = skill.id;
            button.onClick.AddListener(() => OnNodeClicked(id, card));

            Label(card, skill.title, new Vector2(0, 38), new Vector2(330, 44), 32f, Cream, true);
            Label(card, skill.description, new Vector2(0, -6), new Vector2(330, 44), 22f, Cream);
            node.state = Label(card, "", new Vector2(0, -46), new Vector2(330, 34), 24f, Cream, true);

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
                        $"3-star levels: {SaveManager.ThreeStarLevelCount}/{SaveManager.LevelCount}   |   " +
                        $"every {SaveManager.XpPerPlayerLevel} XP = +1 point";

        foreach (Node node in nodes)
        {
            SkillId id = node.skill.id;
            bool learned = SkillTree.IsLearned(id);
            bool unlocked = SkillTree.IsUnlocked(id);
            bool canLearn = SkillTree.CanLearn(id);

            if (learned)
            {
                node.background.color = LearnedColor;
                node.state.text = "LEARNED";
            }
            else if (canLearn)
            {
                node.background.color = AvailableColor;
                node.state.text = "LEARN  (" + CostLabel(node.skill.cost) + ")";
            }
            else if (unlocked)
            {
                node.background.color = NoPointsColor;
                node.state.text = "NEED " + CostLabel(node.skill.cost);
            }
            else
            {
                node.background.color = LockedColor;
                node.state.text = "LOCKED";
            }

            node.glow.enabled = canLearn;
            if (node.linkAbove != null)
                node.linkAbove.color = unlocked ? BranchColors[(int)node.skill.branch] : LockedColor;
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
