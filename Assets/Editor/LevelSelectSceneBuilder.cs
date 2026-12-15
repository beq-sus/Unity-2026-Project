using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// builds LevelSelect.unity: tools > doomspire > build level select scene
// running it again rebuilds the scene from scratch
public static class LevelSelectSceneBuilder
{
    const string ScenePath = "Assets/Scenes/LevelSelect.unity";
    const string GameScenePath = "Assets/Scenes/Game.unity";
    const string SpriteFolder = "Assets/Sprites/UI/LevelSelect";
    const string BackgroundPath = "Assets/Sprites/Backgrounds/ForestBackground.jpg";

    // reference ui resolution
    const float RefW = 1920f;
    const float RefH = 1080f;

    // tower positions in 1920x1080 px, from top left
    static Vector2[] CastleBase =
    {
        new Vector2(250, 800),
        new Vector2(560, 545),
        new Vector2(880, 800),
        new Vector2(1180, 545),
        new Vector2(1480, 730),
    };

    static Vector2 TowerSize = new Vector2(210, 250);

    [MenuItem("Tools/Doomspire/Build Level Select Scene")]
    public static void Build()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null &&
            !EditorUtility.DisplayDialog("LevelSelect already exists",
                "Scene " + ScenePath + " will be rebuilt and manual changes will be lost. Continue?",
                "Rebuild", "Cancel"))
        {
            return;
        }

        ConfigureSprites();

        Sprite background = AssetDatabase.LoadAssetAtPath<Sprite>(BackgroundPath);
        Sprite towerOpen = LoadSprite("TowerOpen");
        Sprite towerLocked = LoadSprite("TowerLocked");
        Sprite starGold = LoadSprite("StarGold");
        Sprite starEmpty = LoadSprite("StarEmpty");
        Sprite flag = LoadSprite("Flag");
        Sprite ring = LoadSprite("GlowRing");
        Sprite dash = LoadSprite("PathDash");
        Sprite backButton = LoadSprite("BackButton");
        Sprite xpFrame = LoadSprite("XPBarFrame");
        Sprite xpFill = LoadSprite("XPBarFill");
        Sprite skillTreeButton = LoadSprite("SkillTreeButton");
        Sprite skillTreeIcon = LoadSprite("SkillTreeIcon");

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        CreateCamera();
        CreateEventSystem();

        // --- Canvas ---
        GameObject canvasGO = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(RefW, RefH);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        RectTransform canvasRT = canvasGO.GetComponent<RectTransform>();

        // background fills the screen
        Image bg = CreateImage("Background", canvasRT, background, false);
        Stretch(bg.rectTransform);
        bg.raycastTarget = false;
        bg.preserveAspect = false;

        // fixed 1920x1080 map in the center so towers stay in place
        RectTransform map = CreateRect("Map", canvasRT);
        map.anchorMin = new Vector2(0.5f, 0.5f);
        map.anchorMax = new Vector2(0.5f, 0.5f);
        map.sizeDelta = new Vector2(RefW, RefH);

        // dashed paths (under towers)
        RectTransform paths = CreateRect("Paths", map);
        Stretch(paths);
        for (int i = 0; i < CastleBase.Length - 1; i++)
        {
            CreateDashedPath(paths, dash, i);
        }

        // towers
        RectTransform levelsRoot = CreateRect("Levels", map);
        Stretch(levelsRoot);
        List<LevelNode> nodes = new List<LevelNode>();
        for (int i = 0; i < CastleBase.Length; i++)
        {
            nodes.Add(CreateLevelNode(levelsRoot, i + 1, CastleBase[i], towerOpen, towerLocked, starGold, starEmpty, flag, ring));
        }

        // skill tree icon, bottom right
        if (skillTreeIcon != null)
        {
            Image icon = CreateImage("SkillTreeIcon", map, skillTreeIcon, true);
            Place(icon.rectTransform, new Vector2(1715, 800), new Vector2(250, 128));
            icon.raycastTarget = false;
        }

        // --- HUD ---
        RectTransform hud = CreateRect("HUD", canvasRT);
        Stretch(hud);

        // back button, top left
        Button back = CreateButton("BackButton", hud, backButton);
        RectTransform backRT = back.GetComponent<RectTransform>();
        backRT.anchorMin = new Vector2(0f, 1f);
        backRT.anchorMax = new Vector2(0f, 1f);
        backRT.pivot = new Vector2(0f, 1f);
        backRT.sizeDelta = new Vector2(110, 108);
        backRT.anchoredPosition = new Vector2(48, -44);

        // xp bar, top right
        Image frame = CreateImage("XPBar", hud, xpFrame, true);
        RectTransform frameRT = frame.rectTransform;
        frameRT.anchorMin = new Vector2(1f, 1f);
        frameRT.anchorMax = new Vector2(1f, 1f);
        frameRT.pivot = new Vector2(1f, 1f);
        frameRT.sizeDelta = new Vector2(470, 131);
        frameRT.anchoredPosition = new Vector2(-50, -44);
        frame.raycastTarget = false;

        // bar track inside the frame (sprite 502x140: x 133..466, y 31..64 from top)
        RectTransform track = CreateRect("Track", frameRT);
        SetAnchorsFromPixels(track, 502, 140, 133, 31, 466, 64);

        Image fill = CreateImage("Fill", track, xpFill, false);
        fill.type = Image.Type.Sliced;
        fill.raycastTarget = false;
        RectTransform fillRT = fill.rectTransform;
        fillRT.anchorMin = new Vector2(0f, 0f);
        fillRT.anchorMax = new Vector2(0.2f, 1f);
        fillRT.offsetMin = new Vector2(1f, 2f);
        fillRT.offsetMax = new Vector2(-1f, -2f);

        RectTransform textArea = CreateRect("XPText", frameRT);
        SetAnchorsFromPixels(textArea, 502, 140, 250, 70, 470, 116);
        TextMeshProUGUI xpText = textArea.gameObject.AddComponent<TextMeshProUGUI>();
        xpText.text = "200/1000";
        xpText.fontSize = 30;
        xpText.fontStyle = FontStyles.Bold;
        xpText.color = Color.white;
        xpText.alignment = TextAlignmentOptions.Right;
        xpText.raycastTarget = false;

        // skill tree button, bottom right
        Button skill = CreateButton("SkillTreeButton", hud, skillTreeButton);
        RectTransform skillRT = skill.GetComponent<RectTransform>();
        skillRT.anchorMin = new Vector2(1f, 0f);
        skillRT.anchorMax = new Vector2(1f, 0f);
        skillRT.pivot = new Vector2(1f, 0f);
        skillRT.sizeDelta = new Vector2(330, 102);
        skillRT.anchoredPosition = new Vector2(-420, 56);

        // manager
        GameObject managerGO = new GameObject("LevelSelectManager");
        LevelSelectManager manager = managerGO.AddComponent<LevelSelectManager>();
        manager.levels = nodes.ToArray();
        manager.xpFill = fillRT;
        manager.xpText = xpText;
        manager.backButton = back;
        manager.skillTreeButton = skill;

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AddScenesToBuildList();

        Debug.Log("LevelSelect built and saved: " + ScenePath);
    }

    // ---------------- helpers ----------------

    static LevelNode CreateLevelNode(RectTransform parent, int level, Vector2 basePx,
        Sprite open, Sprite locked, Sprite starFull, Sprite starEmpty, Sprite flagSprite, Sprite ringSprite)
    {
        RectTransform root = CreateRect("Level_" + level, parent);
        root.anchorMin = new Vector2(0.5f, 0.5f);
        root.anchorMax = new Vector2(0.5f, 0.5f);
        root.pivot = new Vector2(0.5f, 0f);
        root.sizeDelta = TowerSize;
        root.anchoredPosition = ToMap(basePx);

        // ring under the tower
        Image ring = CreateImage("GlowRing", root, ringSprite, true);
        RectTransform ringRT = ring.rectTransform;
        ringRT.anchorMin = new Vector2(0.5f, 0f);
        ringRT.anchorMax = new Vector2(0.5f, 0f);
        ringRT.sizeDelta = new Vector2(260, 98);
        ringRT.anchoredPosition = new Vector2(0, 12);
        ring.raycastTarget = false;

        // tower is the button
        Image tower = CreateImage("Tower", root, open, true);
        Stretch(tower.rectTransform);
        Button button = tower.gameObject.AddComponent<Button>();
        button.targetGraphic = tower;
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(1f, 1f, 0.85f);
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
        button.colors = colors;

        // flag over current level
        Image flag = CreateImage("Flag", root, flagSprite, true);
        RectTransform flagRT = flag.rectTransform;
        flagRT.anchorMin = new Vector2(0.5f, 1f);
        flagRT.anchorMax = new Vector2(0.5f, 1f);
        flagRT.pivot = new Vector2(0.2f, 0f);
        flagRT.sizeDelta = new Vector2(92, 114);
        flagRT.anchoredPosition = new Vector2(-10, -8);
        flag.raycastTarget = false;

        // three stars over a finished level
        RectTransform starsRT = CreateRect("Stars", root);
        starsRT.anchorMin = new Vector2(0.5f, 1f);
        starsRT.anchorMax = new Vector2(0.5f, 1f);
        starsRT.pivot = new Vector2(0.5f, 0f);
        starsRT.sizeDelta = new Vector2(180, 70);
        starsRT.anchoredPosition = new Vector2(0, 4);

        Image[] stars = new Image[3];
        float[] xs = { -58f, 0f, 58f };
        float[] ys = { 0f, 14f, 0f };
        for (int s = 0; s < 3; s++)
        {
            Image star = CreateImage("Star_" + (s + 1), starsRT, starFull, true);
            RectTransform srt = star.rectTransform;
            srt.anchorMin = new Vector2(0.5f, 0f);
            srt.anchorMax = new Vector2(0.5f, 0f);
            srt.pivot = new Vector2(0.5f, 0f);
            srt.sizeDelta = new Vector2(54, 54);
            srt.anchoredPosition = new Vector2(xs[s], ys[s]);
            star.raycastTarget = false;
            stars[s] = star;
        }

        LevelNode node = root.gameObject.AddComponent<LevelNode>();
        node.levelNumber = level;
        node.button = button;
        node.towerImage = tower;
        node.openSprite = open;
        node.lockedSprite = locked;
        node.starsRoot = starsRT.gameObject;
        node.stars = stars;
        node.starFull = starFull;
        node.starEmpty = starEmpty;
        node.flag = flag.gameObject;
        node.glowRing = ring.gameObject;

        // editor preview: level 1 current, rest locked
        node.Refresh(level == 1, 0, level == 1);

        return node;
    }

    static void CreateDashedPath(RectTransform parent, Sprite dash, int index)
    {
        // connect tower centers with a gap at the ends
        Vector2 a = ToMap(CastleBase[index]) + new Vector2(0, TowerSize.y * 0.4f);
        Vector2 b = ToMap(CastleBase[index + 1]) + new Vector2(0, TowerSize.y * 0.4f);
        Vector2 dir = (b - a).normalized;
        float length = Vector2.Distance(a, b);
        float margin = 120f; // no dashes this close to a tower
        float step = 46f;    // distance between two dashes
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

        RectTransform group = CreateRect("Path_" + (index + 1) + "_" + (index + 2), parent);
        Stretch(group);

        for (float d = margin; d <= length - margin; d += step)
        {
            Image img = CreateImage("Dash", group, dash, true);
            RectTransform rt = img.rectTransform;
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(38, 22);
            rt.anchoredPosition = a + dir * d;
            rt.localRotation = Quaternion.Euler(0, 0, angle);
            img.raycastTarget = false;
        }
    }

    static Vector2 ToMap(Vector2 px)
    {
        return new Vector2(px.x - RefW / 2f, RefH / 2f - px.y);
    }

    static void Place(RectTransform rt, Vector2 centerPx, Vector2 size)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = ToMap(centerPx);
    }

    // anchors from a sprite pixel rect (y from top)
    static void SetAnchorsFromPixels(RectTransform rt, float w, float h, float x0, float yTop0, float x1, float yTop1)
    {
        rt.anchorMin = new Vector2(x0 / w, 1f - yTop1 / h);
        rt.anchorMax = new Vector2(x1 / w, 1f - yTop0 / h);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static Image CreateImage(string name, Transform parent, Sprite sprite, bool preserveAspect)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.preserveAspect = preserveAspect;
        return img;
    }

    static Button CreateButton(string name, Transform parent, Sprite sprite)
    {
        Image img = CreateImage(name, parent, sprite, true);
        Button b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        ColorBlock colors = b.colors;
        colors.highlightedColor = new Color(1f, 0.95f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        b.colors = colors;
        return b;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void CreateCamera()
    {
        GameObject camGO = new GameObject("Main Camera");
        camGO.tag = "MainCamera";
        Camera cam = camGO.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.08f, 0.18f, 0.08f);
        camGO.transform.position = new Vector3(0, 0, -10);
    }

    static void CreateEventSystem()
    {
        // The project uses the new Input System, so the UI needs its input module.
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    static Sprite LoadSprite(string name)
    {
        string path = SpriteFolder + "/" + name + ".png";
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null)
        {
            Debug.LogWarning("sprite not found " + path);
        }
        return s;
    }

    // all pngs in LevelSelect import as ui sprites, xp bar is 9-sliced
    static void ConfigureSprites()
    {
        string[] folders = { SpriteFolder };
        string[] guids = AssetDatabase.FindAssets("t:Texture2D", folders);
        foreach (string guid in guids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null)
            {
                continue;
            }

            bool changed = false;
            if (ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                changed = true;
            }
            if (ti.spriteImportMode != SpriteImportMode.Single)
            {
                ti.spriteImportMode = SpriteImportMode.Single;
                changed = true;
            }
            if (ti.mipmapEnabled)
            {
                ti.mipmapEnabled = false;
                changed = true;
            }
            if (!ti.alphaIsTransparency)
            {
                ti.alphaIsTransparency = true;
                changed = true;
            }

            if (path.EndsWith("XPBarFill.png"))
            {
                Vector4 border = new Vector4(14, 0, 14, 0);
                if (ti.spriteBorder != border)
                {
                    ti.spriteBorder = border;
                    changed = true;
                }
            }

            if (changed)
            {
                ti.SaveAndReimport();
            }
        }
    }

    static void AddScenesToBuildList()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        EnsureInBuildList(scenes, ScenePath);
        EnsureInBuildList(scenes, GameScenePath);
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    static void EnsureInBuildList(List<EditorBuildSettingsScene> scenes, string path)
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
        {
            return;
        }

        foreach (EditorBuildSettingsScene s in scenes)
        {
            if (s.path == path)
            {
                s.enabled = true;
                return;
            }
        }

        scenes.Add(new EditorBuildSettingsScene(path, true));
    }
}
