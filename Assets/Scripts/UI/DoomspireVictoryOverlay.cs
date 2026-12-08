using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Displays the battle result supplied by GameManager.
/// The original EndScreen children remain in the scene and are only hidden at runtime.
/// </summary>
public sealed class DoomspireVictoryOverlay : MonoBehaviour
{
    private static DoomspireVictoryOverlay current;
    private static Sprite roundedSprite;
    private static Sprite plaqueSprite;
    private static Sprite glossSprite;
    private static Sprite starSprite;

    private RectTransform card;
    private TMP_FontAsset uiFont;

    // A playful, old-school fantasy serif for the headline, reward values
    // and buttons. Generated from the user's OS fonts at runtime; the patch
    // does not distribute third-party font files.
    private static TMP_FontAsset gameDisplayFont;
    private static Material displayTextMaterial;
    private static Material readableTextMaterial;
    private static TMP_FontAsset materialSourceFont;
    private static bool fontsPrepared;
    private TextMeshProUGUI title;
    private TextMeshProUGUI levelDescription;
    private TextMeshProUGUI xpValue;
    private TextMeshProUGUI nextLevelValue;
    private TextMeshProUGUI healthNote;
    private TextMeshProUGUI topTag;
    private GameObject starRow;
    private GameObject rewardRow;
    private GameObject nextButtonRoot;
    private RectTransform bottomButtonRow;
    private Image[] stars = new Image[3];
    private Image[] starsBack = new Image[3];
    private bool built;
    private bool preview;

    private static readonly Color Gold = new Color(1f, 0.81f, 0.23f, 1f);
    private static readonly Color Muted = new Color(0.95f, 0.87f, 0.99f, 1f);
    private static readonly Color White = new Color(1f, 0.99f, 0.97f, 1f);
    private static readonly Color Purple = new Color(0.49f, 0.19f, 0.78f, 1f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        current = null;
        SceneManager.sceneLoaded -= SceneLoaded;
        SceneManager.sceneLoaded += SceneLoaded;
    }

    private static void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneNames.GameScene)
            return;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            // true is important because EndScreen is inactive until the battle ends.
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "EndScreen")
                    continue;

                var overlay = t.GetComponent<DoomspireVictoryOverlay>();
                if (overlay == null)
                    overlay = t.gameObject.AddComponent<DoomspireVictoryOverlay>();

                overlay.Build();
                current = overlay;
                // During editing EndScreen may be checked; do not leave it open
                // over gameplay when the player enters the Game scene.
                if (overlay.gameObject.activeSelf &&
                    (GameManager.Instance == null || !GameManager.Instance.IsGameEnded))
                    overlay.gameObject.SetActive(false);
                return;
            }
        }

        Debug.LogWarning("[DoomspireVictoryOverlay] Cannot find Canvas/EndScreen in Game scene.");
    }

    public static bool PreviewVictory()
    {
        if (current == null)
            return false;

        current.preview = true;
        current.Build();
        current.gameObject.SetActive(true);
        int level = Mathf.Clamp(LevelSession.SelectedLevel, 1, SaveManager.LevelCount);
        bool hasNext = level < SaveManager.LevelCount;
        current.Render(new GameManager.BattleResult(level, true, 3, 82,
            LevelConfig.ForLevel(level).xpReward, hasNext, hasNext));
        Time.timeScale = 0f;
        return true;
    }

    public static bool PreviewDefeat()
    {
        if (current == null)
            return false;

        current.preview = true;
        current.Build();
        current.gameObject.SetActive(true);
        int level = Mathf.Clamp(LevelSession.SelectedLevel, 1, SaveManager.LevelCount);
        current.Render(new GameManager.BattleResult(level, false));
        Time.timeScale = 0f;
        return true;
    }

    private void LateUpdate()
    {
        if (!built || card == null)
            return;

        RectTransform viewport = transform as RectTransform;
        if (viewport == null)
            return;

        // Keep the entire ornate frame and all buttons visible. Designed at
        // 1130x1162 on a 1920x1080 canvas, with 7% vertical breathing room.
        float widthScale = viewport.rect.width * 0.84f / 1130f;
        float heightScale = viewport.rect.height * 0.93f / 1162f;
        float scale = Mathf.Min(widthScale, heightScale);
        if (float.IsNaN(scale) || float.IsInfinity(scale) || scale <= 0f)
            scale = 1f;
        card.localScale = Vector3.one * scale;
    }

    private void OnEnable()
    {
        if (!built)
            return;

        if (preview)
            return;

        GameManager game = GameManager.Instance;
        if (game == null || !game.IsGameEnded)
            return;

        Render(game.Result);
    }

    private void OnDisable()
    {
        preview = false;
    }

    private void Build()
    {
        if (built)
            return;

        Transform oldTitle = transform.Find("ResultTitle");
        if (oldTitle != null)
        {
            TextMeshProUGUI oldTmp = oldTitle.GetComponent<TextMeshProUGUI>();
            if (oldTmp != null)
                uiFont = oldTmp.font;
        }

        PrepareGameFonts();

        // Leave the scene and original buttons unchanged; only hide them at runtime.
        for (int i = transform.childCount - 1; i >= 0; i--)
            transform.GetChild(i).gameObject.SetActive(false);

        // Decorative fantasy plaque: actual game artwork with castle, vines and gold edging.
        card = MakeRect("DoomspireFantasyVictoryPlaque", transform,
            new Vector2(1130, 1162), Vector2.zero);
        Image plaque = card.gameObject.AddComponent<Image>();
        Sprite artwork = LoadArtSprite("Doomspire/VictoryPlaque", Vector4.zero);
        if (artwork != null)
        {
            plaque.sprite = artwork;
            plaque.type = Image.Type.Simple;
            plaque.preserveAspect = true;
            plaque.color = Color.white;
        }
        else
        {
            // If assets were not copied, show usable UI rather than a blank panel.
            plaque.sprite = GetRoundedSprite();
            plaque.type = Image.Type.Sliced;
            plaque.color = new Color(0.24f, 0.025f, 0.28f, 0.98f);
            Debug.LogWarning("[DoomspireVictoryOverlay] Missing Resources/Doomspire/VictoryPlaque.png");
        }
        plaque.raycastTarget = false;

        // Content sits below the ornate castle crest, inside the gold-trimmed plaque.
        topTag = MakeText("CampaignTag", card, "THE ENCHANTED FOREST", 27,
            new Vector2(0, 226), new Vector2(800, 42),
            new Color(0.90f, 1f, 0.57f, 1f), FontStyles.Bold);
        title = MakeText("VictoryTitle", card, "VICTORY!", 105,
            new Vector2(0, 156), new Vector2(860, 120), Gold, FontStyles.Bold);
        AddTextShadow(title, new Color(0.13f, 0.04f, 0.08f, 0.93f), new Vector2(3, -4));
        levelDescription = MakeText("LevelDescription", card, "LEVEL 1 COMPLETE", 36,
            new Vector2(0, 70), new Vector2(800, 52), White, FontStyles.Bold);

        RectTransform starsParent = MakeRect("StarRating", card,
            new Vector2(600, 101), new Vector2(0, -22));
        starRow = starsParent.gameObject;
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 131f;
            RectTransform bg = MakeRect("StarGlow_" + (i + 1), starsParent,
                new Vector2(110, 110), new Vector2(x, -4));
            Image shadow = bg.gameObject.AddComponent<Image>();
            shadow.sprite = GetStarSprite();
            shadow.color = new Color(0.40f, 0.11f, 0.10f, 0.83f);
            shadow.raycastTarget = false;
            starsBack[i] = shadow;

            RectTransform fg = MakeRect("GoldStar_" + (i + 1), starsParent,
                new Vector2(100, 100), new Vector2(x, 4));
            Image star = fg.gameObject.AddComponent<Image>();
            star.sprite = GetStarSprite();
            star.color = Gold;
            star.raycastTarget = false;
            stars[i] = star;
        }

        RectTransform rewards = MakeRect("RewardCards", card,
            new Vector2(824, 126), new Vector2(0, -147));
        rewardRow = rewards.gameObject;
        MakeRewardPanel("XPCard", rewards, -194);
        MakeRewardPanel("UnlockCard", rewards, 194);
        MakeText("XPLabel", rewards, "XP EARNED", 22,
            new Vector2(-194, 34), new Vector2(332, 33), Muted, FontStyles.Bold);
        xpValue = MakeText("XPValue", rewards, "+200 XP", 42,
            new Vector2(-194, -21), new Vector2(335, 56), Gold, FontStyles.Bold);
        MakeText("UnlockLabel", rewards, "CAMPAIGN PROGRESS", 21,
            new Vector2(194, 34), new Vector2(335, 33), Muted, FontStyles.Bold);
        nextLevelValue = MakeText("NextLevelValue", rewards, "LEVEL 2 UNLOCKED", 32,
            new Vector2(194, -21), new Vector2(345, 56),
            new Color(0.63f, 1f, 0.42f, 1f), FontStyles.Bold);

        // Subtle gold dividers frame the result text like the game's menu.
        MakePanel("TagLineLeft", card, 62, 3, new Color(1f, 0.81f, 0.35f, 0.9f),
            new Vector2(-264, 226), false);
        MakePanel("TagLineRight", card, 62, 3, new Color(1f, 0.81f, 0.35f, 0.9f),
            new Vector2(264, 226), false);

        healthNote = MakeText("TowerIntegrity", card, "RATING BASED ON TOWER HEALTH", 23,
            new Vector2(0, -245), new Vector2(850, 38), White, FontStyles.Normal);

        Button next = MakeButton("NextLevelButton", card, "NEXT LEVEL", 435, 84,
            new Vector2(0, -307), Purple, 38, GoToNextLevel);
        nextButtonRoot = next.gameObject;

        bottomButtonRow = MakeRect("BottomButtonRow", card,
            new Vector2(840, 78), new Vector2(0, -407));
        MakeButton("RetryButton", bottomButtonRow, "RETRY", 238, 78,
            new Vector2(-271, 0), Purple, 28, Retry);
        MakeButton("LevelSelectButton", bottomButtonRow, "LEVEL SELECT", 256, 78,
            new Vector2(0, 0), Purple, 27, GoToMap);
        MakeButton("MainMenuNewButton", bottomButtonRow, "MAIN MENU", 238, 78,
            new Vector2(271, 0), Purple, 28, GoToMenu);

        built = true;
    }

    private RectTransform MakeRewardPanel(string panelName, Transform parent, float x)
    {
        RectTransform panel = MakePanel(panelName, parent, 371, 124,
            new Color(0.19f, 0.065f, 0.23f, 0.87f), new Vector2(x, 0), true);
        Outline outline = panel.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.95f, 0.66f, 0.17f, 0.7f);
        outline.effectDistance = new Vector2(2f, -2f);
        MakePanel("Gloss", panel, 334, 3,
            new Color(1f, 0.86f, 0.42f, 0.82f), new Vector2(0, 54), false);
        return panel;
    }

    private static void AddTextShadow(Graphic text, Color color, Vector2 offset)
    {
        Shadow shadow = text.gameObject.AddComponent<Shadow>();
        shadow.effectColor = color;
        shadow.effectDistance = offset;
    }

    private void Render(GameManager.BattleResult result)
    {
        if (!built)
            return;

        int level = result.Level;
        bool victory = result.Victory;
        title.text = victory ? "VICTORY!" : "GAME OVER";
        title.color = victory ? Gold : new Color(1f, 0.42f, 0.43f);
        levelDescription.text = victory
            ? "LEVEL " + level + " COMPLETE"
            : "LEVEL " + level + " FAILED";
        topTag.text = victory ? "THE ENCHANTED FOREST" : "DEFEND YOUR KINGDOM";
        if (victory && !result.ProgressSaved)
            topTag.text = "PROGRESS NOT SAVED";

        starRow.SetActive(victory);
        rewardRow.SetActive(victory);
        healthNote.gameObject.SetActive(victory);

        bool next = victory && result.NextLevelAvailable;
        nextButtonRoot.SetActive(next && !preview);
        bottomButtonRow.anchoredPosition = new Vector2(0, next ? -407 : -298);
        title.rectTransform.anchoredPosition = new Vector2(0, victory ? 156 : 90);
        levelDescription.rectTransform.anchoredPosition =
            new Vector2(0, victory ? 70 : 7);

        if (!victory)
            return;

        xpValue.text = "+" + result.XpEarned + " XP";
        if (result.NextLevelNewlyUnlocked)
            nextLevelValue.text = "LEVEL " + (level + 1) + " UNLOCKED";
        else if (next)
            nextLevelValue.text = "LEVEL " + (level + 1) + " AVAILABLE";
        else
            nextLevelValue.text = "FINAL LEVEL COMPLETE";

        healthNote.text = result.Stars + "/3 STARS";
        if (result.TowerHealthPercent.HasValue)
            healthNote.text = "TOWER INTEGRITY: " + result.TowerHealthPercent.Value + "%  -  " + healthNote.text;

        for (int i = 0; i < stars.Length; i++)
        {
            bool won = i < result.Stars;
            stars[i].color = won ? Gold : new Color(0.32f, 0.30f, 0.40f, 1f);
            starsBack[i].color = won
                ? new Color(0.42f, 0.27f, 0.07f, 0.8f)
                : new Color(0.19f, 0.17f, 0.24f, 0.7f);
        }
    }

    private static void Retry()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.RestartGame();
            return;
        }
        Time.timeScale = 1f;
        SceneNames.TryLoad(SceneNames.GameScene);
    }

    private static void GoToNextLevel()
    {
        GameManager game = GameManager.Instance;
        if (game == null || !game.IsGameEnded || !game.Result.NextLevelAvailable)
            return;
        int nextLevel = game.Result.Level + 1;
        if (!SaveManager.IsUnlocked(nextLevel))
        {
            Debug.LogWarning("Next level is locked. Complete the current level first.");
            return;
        }

        LevelSession.SelectedLevel = nextLevel;
        SceneNames.TryLoad(SceneNames.GameScene);
    }

    private static void GoToMap()
    {
        SceneNames.TryLoad(SceneNames.LevelSelect);
    }

    private static void GoToMenu()
    {
        SceneNames.TryLoad(SceneNames.MainMenu);
    }

    private RectTransform MakeRect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.localScale = Vector3.one;
        return rect;
    }

    private RectTransform MakePanel(string name, Transform parent, float w, float h,
        Color color, Vector2 pos, bool rounded)
    {
        RectTransform r = MakeRect(name, parent, new Vector2(w, h), pos);
        Image image = r.gameObject.AddComponent<Image>();
        image.color = color;
        if (rounded)
        {
            image.sprite = GetRoundedSprite();
            image.type = Image.Type.Sliced;
        }
        image.raycastTarget = false;
        return r;
    }

    /// <summary>
    /// Matches the chunky outlined lettering of the Doomspire main menu.
    /// Cooper Black (when installed) is the closest cartoon-fantasy look;
    /// Rockwell/Georgia and other common OS fonts provide safe fallbacks.
    /// All text remains editable/live TMP text, not a flattened image.
    /// </summary>
    private void PrepareGameFonts()
    {
        if (fontsPrepared)
            return;

        fontsPrepared = true;
        string[] preferences =
        {
            "Cooper Black", "Rockwell Extra Bold", "Rockwell",
            "Georgia", "Cambria", "Arial Rounded MT Bold", "Segoe UI Black"
        };

        try
        {
            string[] installed = Font.GetOSInstalledFontNames();
            string chosen = null;
            foreach (string candidate in preferences)
            {
                foreach (string available in installed)
                {
                    if (string.Equals(candidate, available, StringComparison.OrdinalIgnoreCase))
                    {
                        chosen = available;
                        break;
                    }
                }
                if (chosen != null)
                    break;
            }

            if (chosen != null)
            {
                Font osFont = Font.CreateDynamicFontFromOSFont(chosen, 100);
                if (osFont != null)
                {
                    osFont.hideFlags = HideFlags.DontSave;
                    gameDisplayFont = TMP_FontAsset.CreateFontAsset(osFont);
                    if (gameDisplayFont != null)
                    {
                        gameDisplayFont.hideFlags = HideFlags.DontSave;
                        displayTextMaterial = MakeLetteringMaterial(gameDisplayFont.material,
                            0.11f, 0.13f);
                        Debug.Log("[DOOMSPIRE] Victory lettering: " + chosen);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[DOOMSPIRE] OS cartoon font unavailable: " + ex.Message);
        }

        // Keep fine print readable; match the main menu's outlined SDF text.
        if (uiFont != null)
        {
            materialSourceFont = uiFont;
            readableTextMaterial = MakeLetteringMaterial(uiFont.material,
                0.04f, 0.055f);
        }
    }

    private static Material MakeLetteringMaterial(Material baseMaterial,
        float faceDilate, float outlineWidth)
    {
        if (baseMaterial == null)
            return null;
        Material m = new Material(baseMaterial);
        m.hideFlags = HideFlags.DontSave;
        if (m.HasProperty("_FaceDilate"))
            m.SetFloat("_FaceDilate", faceDilate);
        if (m.HasProperty("_OutlineWidth"))
            m.SetFloat("_OutlineWidth", outlineWidth);
        if (m.HasProperty("_OutlineColor"))
            m.SetColor("_OutlineColor", new Color(0.19f, 0.035f, 0.26f, 1f));
        return m;
    }

    private TextMeshProUGUI MakeText(string name, Transform parent, string value,
        float fontSize, Vector2 position, Vector2 size, Color color, FontStyles style)
    {
        RectTransform rect = MakeRect(name, parent, size, position);
        TextMeshProUGUI tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        // Headings and button captions use a playful chunky serif. Small labels
        // stay on the original readable font so the panel never looks cramped.
        bool display = name == "VictoryTitle" || name == "LevelDescription" ||
                       name == "XPValue" || name == "NextLevelValue" ||
                       name == "Caption";
        if (display && gameDisplayFont != null)
        {
            tmp.font = gameDisplayFont;
            if (displayTextMaterial != null)
                tmp.fontSharedMaterial = displayTextMaterial;
        }
        else if (uiFont != null)
        {
            tmp.font = uiFont;
            if (readableTextMaterial != null && materialSourceFont == uiFont)
                tmp.fontSharedMaterial = readableTextMaterial;
        }
        tmp.characterSpacing = name == "VictoryTitle" ? 1.1f :
            (display ? 0.3f : 0.6f);
        tmp.text = value;
        tmp.fontSize = fontSize;
        tmp.fontStyle = style;
        tmp.color = color;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableAutoSizing = true;
        tmp.fontSizeMin = fontSize * 0.78f;
        tmp.fontSizeMax = fontSize;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Truncate;
        tmp.raycastTarget = false;
        return tmp;
    }

    private Button MakeButton(string name, Transform parent, string caption,
        float w, float h, Vector2 position, Color color, float fontSize, Action click)
    {
        RectTransform rect = MakeRect(name, parent, new Vector2(w, h), position);
        Image image = rect.gameObject.AddComponent<Image>();
        Sprite glossySprite = LoadArtSprite("Doomspire/VictoryGlossButton", new Vector4(72, 54, 72, 54));
        if (glossySprite != null)
        {
            image.sprite = glossySprite;
            image.type = Image.Type.Sliced;
            image.color = Color.white;
        }
        else
        {
            image.sprite = GetRoundedSprite();
            image.type = Image.Type.Sliced;
            image.color = color;
        }
        image.raycastTarget = true;

        // Thin golden outer edge on the glossy purple button.
        Outline goldRim = rect.gameObject.AddComponent<Outline>();
        goldRim.effectColor = new Color(1.0f, 0.69f, 0.22f, 0.87f);
        goldRim.effectDistance = new Vector2(2f, -2f);
        goldRim.useGraphicAlpha = true;

        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.08f, 1.06f, 1.08f, 1f);
        colors.pressedColor = new Color(0.74f, 0.7f, 0.81f, 1f);
        button.colors = colors;
        button.onClick.AddListener(() => click());

        TextMeshProUGUI label = MakeText("Caption", rect, caption, fontSize, Vector2.zero,
            new Vector2(w - 22, h - 3), White, FontStyles.Bold);
        AddTextShadow(label, new Color(0.24f, 0.015f, 0.30f, 0.9f), new Vector2(1.5f, -2.5f));
        return button;
    }

    private static Sprite LoadArtSprite(string resourcePath, Vector4 nineSliceBorder)
    {
        bool plaque = resourcePath.EndsWith("VictoryPlaque");
        Sprite existing = plaque ? plaqueSprite : glossSprite;
        if (existing != null)
            return existing;

        Texture2D texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null)
            return null;

        // A runtime Sprite supports imported PNG textures without manual Inspector setup.
        Sprite sprite = Sprite.Create(texture,
            new Rect(0, 0, texture.width, texture.height),
            new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
            nineSliceBorder);
        if (plaque)
            plaqueSprite = sprite;
        else
            glossSprite = sprite;
        return sprite;
    }

    private static Sprite GetRoundedSprite()
    {
        if (roundedSprite != null)
            return roundedSprite;

        const int n = 64;
        const float radius = 14f;
        var texture = new Texture2D(n, n, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.DontSave;
        texture.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Max(Mathf.Abs(x + 0.5f - n / 2f) - (n / 2f - radius), 0f);
                float dy = Mathf.Max(Mathf.Abs(y + 0.5f - n / 2f) - (n / 2f - radius), 0f);
                float a = Mathf.Clamp01(radius + 0.5f - Mathf.Sqrt(dx * dx + dy * dy));
                pixels[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        roundedSprite = Sprite.Create(texture, new Rect(0, 0, n, n),
            new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect,
            new Vector4(16f, 16f, 16f, 16f));
        roundedSprite.hideFlags = HideFlags.DontSave;
        return roundedSprite;
    }

    private static Sprite GetStarSprite()
    {
        if (starSprite != null)
            return starSprite;

        const int n = 128;
        var texture = new Texture2D(n, n, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.DontSave;
        texture.filterMode = FilterMode.Bilinear;
        Color32[] pixels = new Color32[n * n];
        Vector2[] vertex = new Vector2[10];
        for (int i = 0; i < 10; i++)
        {
            float angle = -Mathf.PI / 2f + i * Mathf.PI / 5f;
            float radius = (i % 2 == 0) ? 0.47f : 0.22f;
            vertex[i] = new Vector2(0.5f + Mathf.Cos(angle) * radius,
                                    0.5f + Mathf.Sin(angle) * radius);
        }

        // 2x2 subpixel sampling avoids sharp edges and missing fonts/Unicode glyphs.
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                int covered = 0;
                for (int oy = 0; oy < 2; oy++)
                {
                    for (int ox = 0; ox < 2; ox++)
                    {
                        Vector2 p = new Vector2((x + (ox + 0.5f) / 2f) / n,
                                                 (y + (oy + 0.5f) / 2f) / n);
                        if (InsidePolygon(vertex, p))
                            covered++;
                    }
                }
                pixels[y * n + x] = new Color32(255, 255, 255, (byte)(covered * 255 / 4));
            }
        }
        texture.SetPixels32(pixels);
        texture.Apply();
        starSprite = Sprite.Create(texture, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
        starSprite.hideFlags = HideFlags.DontSave;
        return starSprite;
    }

    private static bool InsidePolygon(Vector2[] points, Vector2 p)
    {
        bool inside = false;
        for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
        {
            bool crossed = (points[i].y > p.y) != (points[j].y > p.y) &&
                           p.x < (points[j].x - points[i].x) * (p.y - points[i].y) /
                           (points[j].y - points[i].y) + points[i].x;
            if (crossed)
                inside = !inside;
        }
        return inside;
    }
}
