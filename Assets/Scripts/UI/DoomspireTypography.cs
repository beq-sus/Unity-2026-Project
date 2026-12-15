using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class DoomspireTypography
{
    private static TMP_FontAsset bodyFont;
    private static TMP_FontAsset displayFont;
    private static TMP_FontAsset floatingNumbersFont;
    private static Font legacyBodyFont;
    private static bool loaded;
    private static Sprite gemButtonSprite;
    private static Sprite gemBackSprite;
    private static Sprite simpleGemButtonSprite;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetForPlaySession()
    {
        // Fast Enter Play Mode can retain C# static fields after Unity destroys runtime font assets.
        loaded = false;
        bodyFont = null;
        displayFont = null;
        floatingNumbersFont = null;
        legacyBodyFont = null;
        gemButtonSprite = null;
        gemBackSprite = null;
        simpleGemButtonSprite = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= ApplyToScene;
        SceneManager.sceneLoaded += ApplyToScene;
    }

    // Folder (inside Resources) with font assets saved by the Level Select bake tool.
    public const string SavedFontFolder = "Doomspire/Fonts/";

    // Used by the editor bake tool: re-reads the fonts and styles every label of the scene.
    public static void ApplyFontsToScene(Scene scene)
    {
        loaded = false;
        ApplyToScene(scene, LoadSceneMode.Single);
    }

    private static void ApplyToScene(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneNames.GameScene && scene.name != SceneNames.MainMenu &&
            scene.name != SceneNames.LevelSelect)
            return;

        LoadFonts();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (scene.name == SceneNames.MainMenu)
                ApplyMainMenuButtons(root);

            foreach (TextMeshProUGUI label in root.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                bool hudCounter = label.name == "WaveText" || label.name == "CoinsCounter" ||
                    label.name == "EnemyCounter";
                if (!hudCounter && (!HasWordsOrNumbers(label.text) || label.text.Trim() == "DOOMSPIRE"))
                    continue;

                UnityEngine.UI.Button button = label.GetComponentInParent<UnityEngine.UI.Button>(true);
                bool onButton = button != null;
                bool important = hudCounter || onButton;
                Apply(label, important);
                bool upgradesCaption = scene.name == SceneNames.GameScene && onButton && button.name == "UpgradesButton";
                if (displayFont != null && ((scene.name == SceneNames.MainMenu && onButton) || upgradesCaption))
                {
                    label.color = Color.white;
                    Color cream = new Color32(255, 236, 196, 255);
                    label.colorGradient = new VertexGradient(Color.white, Color.white, cream, cream);
                }
                else if (displayFont != null && scene.name == SceneNames.GameScene && label.name == "CoinsCounter")
                {
                    label.color = Color.white;
                    Color highlights = new Color32(255, 249, 183, 255);
                    Color gold = new Color32(255, 191, 48, 255);
                    label.colorGradient = new VertexGradient(highlights, highlights, gold, gold);
                }
            }

            foreach (UnityEngine.UI.Text label in root.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                if (legacyBodyFont != null && HasWordsOrNumbers(label.text))
                    label.font = legacyBodyFont;
            }
        }
    }

    private static void ApplyMainMenuButtons(GameObject root)
    {
        foreach (UnityEngine.UI.Button button in root.GetComponentsInChildren<UnityEngine.UI.Button>(true))
        {
            Transform parent = button.transform.parent;
            bool mainButton = parent?.name == "Buttons" &&
                button.name is ("PlayButton" or "OptionsButton" or "CreditsButton" or "ExitButton");
            bool creditsBack = button.name == "BackButton" && parent?.parent?.name == "CreditsPanel";
            if (mainButton || creditsBack)
                ApplyGemButton(button);
        }
    }

    internal static bool ApplyGemButton(UnityEngine.UI.Button button) =>
        ApplyButtonArtwork(button, "MainMenuGemButton", ref gemButtonSprite, false);

    internal static bool ApplyGemBackButton(UnityEngine.UI.Button button) =>
        ApplyButtonArtwork(button, "MapBackButton", ref gemBackSprite, true);

    internal static bool ApplySimpleGemButton(UnityEngine.UI.Button button) =>
        ApplyButtonArtwork(button, "MapSkillButton", ref simpleGemButtonSprite, false);

    private static bool ApplyButtonArtwork(UnityEngine.UI.Button button, string resourceName, ref Sprite sprite,
        bool preserveAspect)
    {
        if (button == null || button.targetGraphic is not UnityEngine.UI.Image image)
            return false;

        if (sprite == null)
        {
            Texture2D texture = Resources.Load<Texture2D>("Doomspire/" + resourceName);
            if (texture == null)
                return false;

            sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        image.sprite = sprite;
        image.type = UnityEngine.UI.Image.Type.Simple;
        image.preserveAspect = preserveAspect;
        image.color = Color.white;
        Transform gloss = button.transform.Find("Gloss");
        if (gloss != null)
            gloss.gameObject.SetActive(false);
        return true;
    }

    private static bool HasWordsOrNumbers(string value) =>
        !string.IsNullOrEmpty(value) && Array.Exists(value.ToCharArray(), char.IsLetterOrDigit);

    internal static void Apply(TMP_Text label, bool important)
    {
        LoadFonts();
        TMP_FontAsset font = important ? displayFont : bodyFont;
        if (font == null)
            return;

        label.font = font;
        label.fontSharedMaterial = font.material;
        if (!important)
            return;

        label.fontStyle &= ~FontStyles.Bold;
        label.enableVertexGradient = true;
        label.extraPadding = true;
        Color light = Color.white;
        Color dark = new Color(0.62f, 0.45f, 0.31f);
        label.colorGradient = new VertexGradient(light, light, dark, dark);
        label.UpdateMeshPadding();
    }

    internal static bool ApplyFloatingNumber(TMP_Text label)
    {
        LoadFonts();
        if (floatingNumbersFont == null)
            return false;

        label.font = floatingNumbersFont;
        label.fontSharedMaterial = floatingNumbersFont.material;
        label.fontStyle &= ~FontStyles.Bold;
        label.extraPadding = true;
        label.UpdateMeshPadding();
        return true;
    }

    private static void LoadFonts()
    {
        if (loaded)
            return;

        loaded = true;
        legacyBodyFont = Resources.Load<Font>("Doomspire/Barlow-SemiBold");
        bodyFont = LoadFont("Barlow-SemiBold");
        displayFont = LoadFont("BarlowCondensed-Black");
        floatingNumbersFont = LoadFont("LilitaOne-Regular");
        if (floatingNumbersFont == null) floatingNumbersFont = LoadFont("Barlow-Black");
        if (floatingNumbersFont != null)
        {
            Material outline = floatingNumbersFont.material;
            outline.EnableKeyword("OUTLINE_ON");
            outline.SetColor("_OutlineColor", new Color32(20, 10, 24, 255));
            outline.SetFloat("_OutlineWidth", 0.48f);
            outline.SetFloat("_OutlineSoftness", 0f);
        }

        if (displayFont == null)
            return;

        Material depth = displayFont.material;
        depth.EnableKeyword("OUTLINE_ON");
        depth.SetColor("_OutlineColor", new Color(0.19f, 0.07f, 0.20f));
        depth.SetFloat("_OutlineWidth", 0.27f);
        depth.EnableKeyword("UNDERLAY_ON");
        depth.SetColor("_UnderlayColor", new Color(0.12f, 0.035f, 0.16f, 0.95f));
        depth.SetFloat("_UnderlayOffsetX", 0.55f);
        depth.SetFloat("_UnderlayOffsetY", -1f);
        depth.SetFloat("_UnderlayDilate", 0.28f);
        depth.SetFloat("_UnderlaySoftness", 0.025f);
    }

    // Saved font asset if the bake tool made one, otherwise a font asset made now from the .ttf.
    private static TMP_FontAsset LoadFont(string fileName)
    {
        TMP_FontAsset saved = Resources.Load<TMP_FontAsset>(SavedFontFolder + fileName + " SDF");
        if (saved != null) return saved;
        return CreateFont(Resources.Load<Font>("Doomspire/" + fileName));
    }

    private static TMP_FontAsset CreateFont(Font source)
    {
        if (source == null)
            return null;

        TMP_FontAsset font = TMP_FontAsset.CreateFontAsset(source);
        TMP_FontAsset fallback = TMP_Settings.defaultFontAsset;
        if (font != null && fallback != null)
        {
            font.fallbackFontAssetTable ??= new System.Collections.Generic.List<TMP_FontAsset>();
            font.fallbackFontAssetTable.Add(fallback);
        }
        return font;
    }
}
