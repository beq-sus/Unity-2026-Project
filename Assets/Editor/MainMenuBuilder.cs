using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Generates the rounded UI sprites and builds Assets/Scenes/MainMenu.unity.
// Run from: Tools > Doomspire > Build Main Menu Scene. Safe to run again (rebuilds the menu).
public static class MainMenuBuilder
{
    const string ScenePath = "Assets/Scenes/MainMenu.unity";
    const string ArtDir = "Assets/UI/MainMenu";
    const string GenDir = "Assets/UI/MainMenu/Generated";
    const string FallbackFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

    const float ButtonWidth = 340f;
    const float ButtonHeight = 100f;
    const float Slant = 115f;

    // Colours of the menu.
    static Color panelPurple = Hex("#3A1446");
    static Color panelEdge = Hex("#5E2470");
    static Color buttonPurple = Hex("#9B30D9");
    static Color frameOrange = Hex("#C8691E");
    static Color frameDark = Hex("#4A2208");
    static Color background = Hex("#12081A");
    static Color textOutline = Hex("#3C0E57");
    static Color controlDark = Hex("#1E0A26");
    static Color itemNormal = Hex("#2E1239");

    // Generated sprites, material and font (set by GenerateAssets).
    static Sprite pillShaded;
    static Sprite pillFlat;
    static Sprite roundedRect;
    static Sprite arrowDown;
    static Material buttonTextMaterial;
    static TMP_FontAsset font;

    [MenuItem("Tools/Doomspire/Build Main Menu Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Main Menu Builder", "Exit Play Mode first.", "OK");
            return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
        {
            return;
        }

        Sprite logo = LoadArtSprite("logo.png");
        Sprite tower = LoadArtSprite("tower_art.png");
        if (logo == null || tower == null)
        {
            EditorUtility.DisplayDialog("Main Menu Builder", "logo.png / tower_art.png not found in " + ArtDir + ".", "OK");
            return;
        }

        GenerateAssets();

        // Build into the existing MainMenu scene (keeps its settings and other objects); create it only if missing.
        Scene scene;
        if (File.Exists(ScenePath))
        {
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
        else
        {
            scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        // Running it again replaces only the menu canvas built last time.
        foreach (GameObject old in scene.GetRootGameObjects())
        {
            if (old.name == "MainMenuCanvas")
            {
                Object.DestroyImmediate(old);
            }
        }

        SetupCamera();
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            CreateEventSystem();
        }

        // ---- Canvas ----
        GameObject canvasGo = new GameObject("MainMenuCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.layer = LayerMask.NameToLayer("UI");
        Canvas canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f; // keep the vertical layout stable; wider screens just get more art
        MainMenu menu = canvasGo.AddComponent<MainMenu>();
        Transform root = canvasGo.transform;

        // ---- Background ----
        Image bg = AddImage("Background", root, null, background);
        Stretch(bg.rectTransform, 0f);
        bg.raycastTarget = false;

        // ---- Right: tower art in an orange rounded frame ----
        // Its left edge sits under the slanted panel, so the frame seems to start at the slant.
        Image frameOuter = AddImage("ArtFrame", root, roundedRect, frameDark);
        frameOuter.type = Image.Type.Sliced;
        frameOuter.raycastTarget = false;
        SetAnchors(frameOuter.rectTransform, new Vector2(0.36f, 0f), Vector2.one, new Vector2(0, 16), new Vector2(-16, -16));

        Image frame = AddImage("Border", frameOuter.transform, roundedRect, frameOrange);
        frame.type = Image.Type.Sliced;
        frame.raycastTarget = false;
        Stretch(frame.rectTransform, 4f);

        Image mask = AddImage("ArtMask", frame.transform, roundedRect, Color.white);
        mask.type = Image.Type.Sliced;
        mask.pixelsPerUnitMultiplier = 1.6f; // smaller inner corner radius
        mask.raycastTarget = false;
        mask.gameObject.AddComponent<Mask>().showMaskGraphic = false;
        Stretch(mask.rectTransform, 12f);

        Image art = AddImage("TowerArt", mask.transform, tower, Color.white);
        art.raycastTarget = false;
        Stretch(art.rectTransform, 0f);
        AspectRatioFitter fitter = art.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; // fill and crop, never letterbox
        fitter.aspectRatio = tower.rect.width / tower.rect.height;

        // ---- Left: slanted purple panel (the strip behind it gives the lighter border line) ----
        SlantedPanel edge = AddSlanted("LeftPanelEdge", root, panelEdge);
        SetAnchors(edge.rectTransform, Vector2.zero, new Vector2(0.45f, 1f), Vector2.zero, new Vector2(10f, 0f));
        edge.SetGradient(Color.white, new Color(0.8f, 0.8f, 0.8f, 1f));

        SlantedPanel panel = AddSlanted("LeftPanel", root, panelPurple);
        SetAnchors(panel.rectTransform, Vector2.zero, new Vector2(0.45f, 1f), Vector2.zero, Vector2.zero);
        panel.SetGradient(new Color(1.25f, 1.25f, 1.25f, 1f), new Color(0.65f, 0.65f, 0.65f, 1f));

        // Content area = the part of the panel left of the slant.
        RectTransform content = NewRect("MenuContent", root);
        SetAnchors(content, Vector2.zero, new Vector2(0.42f, 1f), Vector2.zero, Vector2.zero);

        Image logoImg = AddImage("Logo", content, logo, Color.white);
        logoImg.preserveAspect = true;
        logoImg.raycastTarget = false;
        RectTransform logoRt = logoImg.rectTransform;
        logoRt.anchorMin = new Vector2(0.04f, 1f);
        logoRt.anchorMax = new Vector2(0.98f, 1f);
        logoRt.pivot = new Vector2(0.5f, 1f);
        logoRt.sizeDelta = new Vector2(0f, 240f);
        logoRt.anchoredPosition = new Vector2(0f, -95f);

        RectTransform buttons = NewRect("Buttons", content);
        buttons.anchorMin = new Vector2(0.5f, 0.37f);
        buttons.anchorMax = new Vector2(0.5f, 0.37f);
        buttons.sizeDelta = new Vector2(ButtonWidth + 40f, ButtonHeight * 4 + 50f * 3);
        VerticalLayoutGroup layout = buttons.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 50f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;

        AddMenuButton("PLAY", buttons, menu.Play);
        AddMenuButton("OPTIONS", buttons, menu.OpenOptions);
        AddMenuButton("CREDITS", buttons, menu.OpenCredits);
        AddMenuButton("EXIT", buttons, menu.Exit);

        // ---- Options and credits panels (on top, hidden) ----
        GameObject options = AddOptionsPanel(root, menu);
        GameObject credits = AddPlaceholderPanel("CreditsPanel", root, "CREDITS", "DOOMSPIRE\n\nMade by the team.", menu);

        SerializedObject so = new SerializedObject(menu);
        so.FindProperty("optionsPanel").objectReferenceValue = options;
        so.FindProperty("creditsPanel").objectReferenceValue = credits;
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        AddSceneToBuildSettings();
        Debug.Log("[MainMenuBuilder] Built " + ScenePath);
    }

    // ------------------------------------------------------------------ UI pieces

    static void AddMenuButton(string label, Transform parent, UnityAction onClick)
    {
        Image img = AddImage(Capitalize(label) + "Button", parent, pillShaded, buttonPurple);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = pillShaded.rect.height / ButtonHeight; // caps = perfect half circles

        LayoutElement element = img.gameObject.AddComponent<LayoutElement>();
        element.preferredWidth = ButtonWidth;
        element.preferredHeight = ButtonHeight;
        img.rectTransform.sizeDelta = new Vector2(ButtonWidth, ButtonHeight);

        ConfigureButton(img, onClick);
    }

    // Shadow, gloss, label and Button component; onClick is saved into the scene.
    static Button ConfigureButton(Image img, UnityAction onClick)
    {
        Shadow shadow = img.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.08f, 0.01f, 0.12f, 0.75f);
        shadow.effectDistance = new Vector2(0f, -6f);

        // Glossy highlight on the upper half.
        Image gloss = AddImage("Gloss", img.transform, pillFlat, new Color(1f, 1f, 1f, 0.22f));
        gloss.type = Image.Type.Sliced;
        gloss.raycastTarget = false;
        SetAnchors(gloss.rectTransform, new Vector2(0.07f, 0.54f), new Vector2(0.93f, 0.88f), Vector2.zero, Vector2.zero);
        gloss.pixelsPerUnitMultiplier = pillFlat.rect.height / (ButtonHeight * 0.34f);

        string labelText = img.gameObject.name.Replace("Button", "").ToUpperInvariant();
        TextMeshProUGUI text = AddText("Label", img.transform, labelText, 46f);
        text.fontSharedMaterial = buttonTextMaterial;
        text.characterSpacing = 2f;
        Stretch(text.rectTransform, 0f);
        text.rectTransform.offsetMin = new Vector2(0f, 4f); // sit slightly above the bottom lip

        Button button = img.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        UnityEventTools.AddPersistentListener(button.onClick, onClick);

        img.gameObject.AddComponent<ButtonHoverScale>();
        return button;
    }

    // ------------------------------------------------------------------ panels

    // Dimmed full-screen blocker with a rounded "Window" child that has a title.
    // Returns the blocker; the window is panel.transform.Find("Window").
    static GameObject AddPanelShell(string name, Transform parent, string title, Vector2 size)
    {
        Image dim = AddImage(name, parent, null, new Color(0f, 0f, 0f, 0.65f)); // blocks clicks behind it
        Stretch(dim.rectTransform, 0f);

        Image window = AddImage("Window", dim.transform, roundedRect, panelPurple);
        window.type = Image.Type.Sliced;
        Outline outline = window.gameObject.AddComponent<Outline>();
        outline.effectColor = frameOrange;
        outline.effectDistance = new Vector2(4f, -4f);
        window.rectTransform.sizeDelta = size;

        TextMeshProUGUI titleText = AddText("Title", window.transform, title, 64f);
        titleText.fontSharedMaterial = buttonTextMaterial;
        RectTransform trt = titleText.rectTransform;
        trt.anchorMin = new Vector2(0f, 1f);
        trt.anchorMax = new Vector2(1f, 1f);
        trt.pivot = new Vector2(0.5f, 1f);
        trt.sizeDelta = new Vector2(0f, 110f);
        trt.anchoredPosition = new Vector2(0f, -30f);

        return dim.gameObject;
    }

    static RectTransform GetWindow(GameObject panel)
    {
        return panel.transform.Find("Window").GetComponent<RectTransform>();
    }

    // Pill button anchored to the bottom-centre of its parent.
    static Button AddPillButton(string name, Transform parent, Color color, Vector2 position, UnityAction onClick, float width)
    {
        Image img = AddImage(name, parent, pillShaded, color);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = pillShaded.rect.height / ButtonHeight;
        RectTransform rt = img.rectTransform;
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(width, ButtonHeight);
        rt.anchoredPosition = position;
        return ConfigureButton(img, onClick);
    }

    static GameObject AddPlaceholderPanel(string name, Transform parent, string title, string body, MainMenu menu)
    {
        GameObject panel = AddPanelShell(name, parent, title, new Vector2(900f, 560f));
        RectTransform window = GetWindow(panel);

        TextMeshProUGUI bodyText = AddText("Body", window, body, 36f);
        bodyText.fontStyle = FontStyles.Normal;
        SetAnchors(bodyText.rectTransform, new Vector2(0.08f, 0.32f), new Vector2(0.92f, 0.72f), Vector2.zero, Vector2.zero);

        AddPillButton("BackButton", window, buttonPurple, new Vector2(0f, 45f), menu.ClosePanels, ButtonWidth);

        panel.SetActive(false);
        return panel;
    }

    static GameObject AddOptionsPanel(Transform parent, MainMenu menu)
    {
        GameObject panel = AddPanelShell("OptionsPanel", parent, "OPTIONS", new Vector2(1000f, 760f));
        RectTransform window = GetWindow(panel);
        OptionsMenu options = panel.AddComponent<OptionsMenu>();

        float rowHeight = 72f;
        float rowSpacing = 18f;
        RectTransform rows = NewRect("Rows", window);
        rows.anchorMin = new Vector2(0f, 1f);
        rows.anchorMax = new Vector2(1f, 1f);
        rows.pivot = new Vector2(0.5f, 1f);
        rows.sizeDelta = new Vector2(-160f, rowHeight * 4 + rowSpacing * 3); // 80 px side margins
        rows.anchoredPosition = new Vector2(0f, -160f);
        VerticalLayoutGroup layout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = rowSpacing;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        Toggle fullscreen = AddToggleRow(rows, "Fullscreen", rowHeight, options.SetFullscreen);
        TMP_Dropdown resolution = AddDropdownRow(rows, "Resolution", rowHeight, options.SetResolution);
        Toggle damage = AddToggleRow(rows, "Show Damage Numbers", rowHeight, options.SetShowDamageNumbers);
        Toggle shake = AddToggleRow(rows, "Screen Shake", rowHeight, options.SetScreenShake);

        float smallButton = 270f;
        AddPillButton("ResetButton", window, frameOrange, new Vector2(-310f, 45f), options.ResetToDefaults, smallButton);
        Button apply = AddPillButton("ApplyButton", window, buttonPurple, new Vector2(0f, 45f), options.Apply, smallButton);
        AddPillButton("BackButton", window, buttonPurple, new Vector2(310f, 45f), menu.ClosePanels, smallButton);

        SerializedObject so = new SerializedObject(options);
        so.FindProperty("fullscreenToggle").objectReferenceValue = fullscreen;
        so.FindProperty("resolutionDropdown").objectReferenceValue = resolution;
        so.FindProperty("damageNumbersToggle").objectReferenceValue = damage;
        so.FindProperty("screenShakeToggle").objectReferenceValue = shake;
        so.FindProperty("applyButton").objectReferenceValue = apply;
        so.ApplyModifiedPropertiesWithoutUndo();

        panel.SetActive(false);
        return panel;
    }

    // Row with a left-aligned label; the control goes on the right.
    static RectTransform AddRow(Transform parent, string label, float height)
    {
        RectTransform row = NewRect(label.Replace(" ", "") + "Row", parent);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = height;

        TextMeshProUGUI text = AddText("Label", row, label, 36f);
        text.alignment = TextAlignmentOptions.MidlineLeft;
        SetAnchors(text.rectTransform, Vector2.zero, new Vector2(0.58f, 1f), Vector2.zero, Vector2.zero);
        return row;
    }

    static void AnchorRight(RectTransform rt, Vector2 size)
    {
        rt.anchorMin = new Vector2(1f, 0.5f);
        rt.anchorMax = new Vector2(1f, 0.5f);
        rt.pivot = new Vector2(1f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
    }

    static Toggle AddToggleRow(Transform parent, string label, float height, UnityAction<bool> onChanged)
    {
        RectTransform row = AddRow(parent, label, height);

        Image box = AddImage("Toggle", row, roundedRect, controlDark);
        box.type = Image.Type.Sliced;
        box.pixelsPerUnitMultiplier = 2f;
        AnchorRight(box.rectTransform, new Vector2(60f, 60f));
        Outline outline = box.gameObject.AddComponent<Outline>();
        outline.effectColor = frameOrange;
        outline.effectDistance = new Vector2(2f, -2f);

        Image check = AddImage("Checkmark", box.transform, roundedRect, buttonPurple);
        check.type = Image.Type.Sliced;
        check.pixelsPerUnitMultiplier = 3f;
        check.raycastTarget = false;
        Stretch(check.rectTransform, 9f);

        Toggle toggle = box.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = box;
        toggle.graphic = check;
        toggle.isOn = true;
        ColorBlock colors = toggle.colors;
        colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        toggle.colors = colors;
        UnityEventTools.AddPersistentListener(toggle.onValueChanged, onChanged);

        box.gameObject.AddComponent<ButtonHoverScale>();
        return toggle;
    }

    static TMP_Dropdown AddDropdownRow(Transform parent, string label, float height, UnityAction<int> onChanged)
    {
        RectTransform row = AddRow(parent, label, height);

        // TextMeshPro's ready-made dropdown, with our sprites.
        TMP_DefaultControls.Resources resources = new TMP_DefaultControls.Resources();
        resources.standard = roundedRect;
        resources.background = roundedRect;
        resources.inputField = roundedRect;
        resources.knob = roundedRect;
        resources.checkmark = roundedRect;
        resources.dropdown = arrowDown;
        resources.mask = roundedRect;

        GameObject go = TMP_DefaultControls.CreateDropdown(resources);
        go.name = label.Replace(" ", "") + "Dropdown";
        go.transform.SetParent(row, false);
        SetLayerRecursive(go, LayerMask.NameToLayer("UI"));

        TMP_Dropdown dropdown = go.GetComponent<TMP_Dropdown>();
        AnchorRight(go.GetComponent<RectTransform>(), new Vector2(400f, 64f));

        Image img = go.GetComponent<Image>();
        img.color = controlDark;
        img.pixelsPerUnitMultiplier = 2f;
        Outline outline = go.AddComponent<Outline>();
        outline.effectColor = frameOrange;
        outline.effectDistance = new Vector2(2f, -2f);

        StyleText(dropdown.captionText, 32f);
        dropdown.captionText.alignment = TextAlignmentOptions.MidlineLeft;
        dropdown.captionText.rectTransform.offsetMin = new Vector2(24f, 0f);
        dropdown.captionText.rectTransform.offsetMax = new Vector2(-64f, 0f);

        Transform arrow = go.transform.Find("Arrow");
        if (arrow != null)
        {
            RectTransform arrowRect = arrow.GetComponent<RectTransform>();
            arrowRect.sizeDelta = new Vector2(28f, 28f);
            arrowRect.anchoredPosition = new Vector2(-30f, 0f);
            arrow.GetComponent<Image>().color = Color.white;
        }

        // The drop-down list.
        RectTransform template = dropdown.template;
        template.sizeDelta = new Vector2(0f, 330f);
        Image templateImg = template.GetComponent<Image>();
        templateImg.color = controlDark;
        templateImg.pixelsPerUnitMultiplier = 2f;

        Transform viewport = template.Find("Viewport");
        if (viewport != null && viewport.GetComponent<Image>() != null)
        {
            viewport.GetComponent<Image>().pixelsPerUnitMultiplier = 2f;
        }

        RectTransform item = dropdown.itemText.transform.parent.GetComponent<RectTransform>();
        item.sizeDelta = new Vector2(0f, 56f);
        item.parent.GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 56f); // Content

        Toggle itemToggle = item.GetComponent<Toggle>();
        ColorBlock itemColors = itemToggle.colors;
        itemColors.normalColor = itemNormal;
        itemColors.highlightedColor = buttonPurple;
        itemColors.selectedColor = itemNormal;
        itemColors.pressedColor = new Color(buttonPurple.r * 0.8f, buttonPurple.g * 0.8f, buttonPurple.b * 0.8f, 1f);
        itemToggle.colors = itemColors;
        if (itemToggle.targetGraphic != null)
        {
            itemToggle.targetGraphic.color = Color.white;
        }

        Image itemCheck = itemToggle.graphic as Image;
        if (itemCheck != null)
        {
            itemCheck.color = frameOrange;
            itemCheck.type = Image.Type.Sliced;
            itemCheck.pixelsPerUnitMultiplier = 6f;
            itemCheck.rectTransform.sizeDelta = new Vector2(16f, 16f);
            itemCheck.rectTransform.anchoredPosition = new Vector2(20f, 0f);
        }

        StyleText(dropdown.itemText, 28f);
        dropdown.itemText.alignment = TextAlignmentOptions.MidlineLeft;
        dropdown.itemText.rectTransform.offsetMin = new Vector2(44f, 0f);
        dropdown.itemText.rectTransform.offsetMax = new Vector2(-10f, 0f);

        ScrollRect scroll = template.GetComponent<ScrollRect>();
        if (scroll != null && scroll.verticalScrollbar != null)
        {
            Scrollbar scrollbar = scroll.verticalScrollbar;
            Image scrollbarImg = scrollbar.GetComponent<Image>();
            scrollbarImg.color = Hex("#14061A");
            scrollbarImg.pixelsPerUnitMultiplier = 4f;
            if (scrollbar.handleRect != null)
            {
                Image handleImg = scrollbar.handleRect.GetComponent<Image>();
                handleImg.color = buttonPurple;
                handleImg.pixelsPerUnitMultiplier = 4f;
            }
        }

        UnityEventTools.AddPersistentListener(dropdown.onValueChanged, onChanged);
        return dropdown;
    }

    static void StyleText(TMP_Text t, float size)
    {
        t.font = font;
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.color = Color.white;
    }

    static void SetLayerRecursive(GameObject go, int layer)
    {
        go.layer = layer;
        foreach (Transform child in go.transform)
        {
            SetLayerRecursive(child.gameObject, layer);
        }
    }

    static void SetupCamera()
    {
        // Reuse the scene's camera if there is one.
        Camera cam = Object.FindAnyObjectByType<Camera>();
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = background;
            return;
        }

        GameObject go = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        go.tag = "MainCamera";
        cam = go.GetComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = background;
        cam.orthographic = true;
        go.transform.position = new Vector3(0f, 0f, -10f);
    }

    static void CreateEventSystem()
    {
        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    // ------------------------------------------------------------------ helpers

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static Image AddImage(string name, Transform parent, Sprite sprite, Color color)
    {
        Image img = NewRect(name, parent).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        return img;
    }

    static SlantedPanel AddSlanted(string name, Transform parent, Color color)
    {
        SlantedPanel p = NewRect(name, parent).gameObject.AddComponent<SlantedPanel>();
        p.color = color;
        p.Slant = Slant;
        p.raycastTarget = false;
        return p;
    }

    static TextMeshProUGUI AddText(string name, Transform parent, string value, float size)
    {
        TextMeshProUGUI t = NewRect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = value;
        t.fontSize = size;
        t.fontStyle = FontStyles.Bold;
        t.color = Color.white;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.Normal;
        t.raycastTarget = false;
        return t;
    }

    // Fills the parent, leaving "inset" pixels free on every side.
    static void Stretch(RectTransform rt, float inset)
    {
        SetAnchors(rt, Vector2.zero, Vector2.one, new Vector2(inset, inset), new Vector2(-inset, -inset));
    }

    static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    // "OPTIONS" -> "Options"
    static string Capitalize(string s)
    {
        return s.Substring(0, 1) + s.Substring(1).ToLowerInvariant();
    }

    // "#9B30D9" -> colour (magenta if the text is wrong).
    static Color Hex(string hex)
    {
        Color color;
        if (ColorUtility.TryParseHtmlString(hex, out color))
        {
            return color;
        }
        return Color.magenta;
    }

    // The main menu becomes the first scene of the build.
    static void AddSceneToBuildSettings()
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
        foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
        {
            if (s.path != ScenePath)
            {
                scenes.Add(s);
            }
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }

    // ------------------------------------------------------------------ asset generation

    static Sprite LoadArtSprite(string file)
    {
        string path = ArtDir + "/" + file;
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            return null;
        }
        if (importer.textureType != TextureImporterType.Sprite || importer.spriteImportMode != SpriteImportMode.Single)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static void GenerateAssets()
    {
        Directory.CreateDirectory(GenDir);

        // Pill: 256x256 circle sliced at the middle -> stretches into a perfect capsule.
        // Grey-scale so the Image colour gives the exact purple; a darker rim on the lower half = 3D lip.
        pillShaded = MakeRoundedSprite("MenuPill.png", 256, 256, 128f, 127, true);
        pillFlat = MakeRoundedSprite("PillFlat.png", 256, 256, 128f, 127, false);
        roundedRect = MakeRoundedSprite("RoundedRect.png", 128, 128, 32f, 48, false);
        arrowDown = MakeArrowSprite("ArrowDown.png", 64);

        font = TMP_Settings.defaultFontAsset;
        if (font == null)
        {
            font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);
        }

        // Text material: thick outline + soft shadow under the letters.
        string matPath = GenDir + "/MenuButtonText.mat";
        buttonTextMaterial = AssetDatabase.LoadAssetAtPath<Material>(matPath);
        if (buttonTextMaterial == null)
        {
            buttonTextMaterial = new Material(font.material);
            AssetDatabase.CreateAsset(buttonTextMaterial, matPath);
        }
        buttonTextMaterial.CopyPropertiesFromMaterial(font.material);
        buttonTextMaterial.SetFloat("_FaceDilate", 0.1f);
        buttonTextMaterial.SetFloat("_OutlineWidth", 0.18f);
        buttonTextMaterial.SetColor("_OutlineColor", textOutline);
        buttonTextMaterial.EnableKeyword("UNDERLAY_ON");
        buttonTextMaterial.SetColor("_UnderlayColor", new Color(0.05f, 0f, 0.1f, 0.6f));
        buttonTextMaterial.SetFloat("_UnderlayOffsetX", 0f);
        buttonTextMaterial.SetFloat("_UnderlayOffsetY", -0.9f);
        buttonTextMaterial.SetFloat("_UnderlaySoftness", 0.25f);
        EditorUtility.SetDirty(buttonTextMaterial);
        AssetDatabase.SaveAssets();
    }

    // Draws a white rounded rectangle into a PNG and imports it as a 9-sliced sprite.
    // shaded = true gives the 3D pill look (darker lip at the bottom).
    static Sprite MakeRoundedSprite(string file, int w, int h, float radius, int border, bool shaded)
    {
        string path = GenDir + "/" + file;
        Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[w * h];
        Vector2 half = new Vector2(w, h) * 0.5f;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Vector2 p = new Vector2(x + 0.5f, y + 0.5f) - half;
                float distance = DistanceToRoundedRect(p, half, radius);
                float alpha = Mathf.Clamp01(0.5f - distance); // 1 px soft edge

                float brightness = 1f;
                if (shaded)
                {
                    brightness = PillShade((y + 0.5f) / h, -distance);
                }
                pixels[y * w + x] = new Color(brightness, brightness, brightness, alpha);
            }
        }

        return SaveSprite(path, tex, pixels, border);
    }

    // v = 0 at the bottom .. 1 at the top, inside = pixels from the edge. Returns brightness 0..1.
    static float PillShade(float v, float inside)
    {
        float body = Mathf.Lerp(0.9f, 1f, v);
        float lipWeight = Mathf.InverseLerp(0.55f, 0.3f, v);
        float rim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(16f, 7f, inside));
        return body * Mathf.Lerp(1f, 0.62f, rim * lipWeight);
    }

    // Downward-pointing triangle. Each pixel is checked at 4x4 points for smooth edges.
    static Sprite MakeArrowSprite(string file, int size)
    {
        string path = GenDir + "/" + file;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[size * size];
        Vector2 a = new Vector2(size * 0.12f, size * 0.72f);
        Vector2 b = new Vector2(size * 0.88f, size * 0.72f);
        Vector2 c = new Vector2(size * 0.5f, size * 0.25f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < 4; sy++)
                {
                    for (int sx = 0; sx < 4; sx++)
                    {
                        Vector2 point = new Vector2(x + (sx + 0.5f) / 4f, y + (sy + 0.5f) / 4f);
                        if (InTriangle(point, a, b, c))
                        {
                            hits++;
                        }
                    }
                }
                pixels[y * size + x] = new Color(1f, 1f, 1f, hits / 16f);
            }
        }

        return SaveSprite(path, tex, pixels, 0);
    }

    static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
    {
        float d1 = Cross(a, b, p);
        float d2 = Cross(b, c, p);
        float d3 = Cross(c, a, p);
        bool hasNegative = d1 < 0 || d2 < 0 || d3 < 0;
        bool hasPositive = d1 > 0 || d2 > 0 || d3 > 0;
        return !(hasNegative && hasPositive);
    }

    // Which side of the line o->u the point v is on (positive = left).
    static float Cross(Vector2 o, Vector2 u, Vector2 v)
    {
        return (u.x - o.x) * (v.y - o.y) - (u.y - o.y) * (v.x - o.x);
    }

    static Sprite SaveSprite(string path, Texture2D tex, Color32[] pixels, int border)
    {
        tex.SetPixels32(pixels);
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.spritePixelsPerUnit = 100f;
        importer.spriteBorder = new Vector4(border, border, border, border);
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // Distance from point p to the edge of a rounded rectangle (negative = inside).
    static float DistanceToRoundedRect(Vector2 p, Vector2 halfSize, float r)
    {
        Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - (halfSize - new Vector2(r, r));
        Vector2 outside = new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f));
        return outside.magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
    }
}
