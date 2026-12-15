using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Adds the upgrade panel to the Game scene (in the main menu's purple style) and sets starting coins to 0:
//   - UPGRADES button in the bottom-right corner (with a "!" badge when something is affordable),
//   - panel with one row per upgrade: icon, name, "now → next", level, BUY button with price,
//   - UpgradeShop component holding prices / values (edit them on the "Upgrades" object).
// Run from: Tools > Doomspire > Build Upgrade Panel. Safe to run again (replaces the old panel).
// Needs the main menu's generated sprites (Tools > Doomspire > Build Main Menu Scene creates them).
public static class UpgradePanelBuilder
{
    const string GameScenePath = "Assets/Scenes/Game.unity";
    const string GenDir = "Assets/UI/MainMenu/Generated";
    const string IconDir = "Assets/Sprites/UI/Upgrades";
    const string CoinIconPath = "Assets/Sprites/UI/Money.png";
    const string RootName = "Upgrades";

    // Colours of the panel.
    static Color panelPurple = Hex("#3A1446");
    static Color buttonPurple = Hex("#9B30D9");
    static Color frameOrange = Hex("#C8691E");
    static Color rowColor = Hex("#2E1239");
    static Color descriptionColor = Hex("#D9C7E6");
    static Color levelColor = Hex("#F2B54A");

    // Loaded by LoadAssets.
    static Sprite pill;
    static Sprite pillFlat;
    static Sprite roundedRect;
    static Sprite coinIcon;
    static Material titleMaterial;
    static TMP_FontAsset font;

    [MenuItem("Tools/Doomspire/Build Upgrade Panel")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogWarning("[UpgradePanelBuilder] Exit Play Mode first.");
            return;
        }

        if (!LoadAssets())
        {
            return;
        }

        // Open the Game scene in the background if it isn't open.
        Scene scene = SceneManager.GetSceneByPath(GameScenePath);
        bool openedHere = false;
        if (!scene.IsValid() || !scene.isLoaded)
        {
            scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Additive);
            openedHere = true;
        }
        bool wasDirty = scene.isDirty;

        Canvas canvas = FindCanvas(scene);
        if (canvas == null)
        {
            Debug.LogError("[UpgradePanelBuilder] No Canvas in " + GameScenePath);
            return;
        }

        // Remove the panel built last time.
        Transform old = canvas.transform.Find(RootName);
        if (old != null)
        {
            Object.DestroyImmediate(old.gameObject);
        }

        BuildPanel(canvas.transform);
        SetStartingCoins(scene, 0);

        EditorSceneManager.MarkSceneDirty(scene);
        // Don't save someone's unsaved work in the Game scene behind their back.
        if (!wasDirty)
        {
            EditorSceneManager.SaveScene(scene);
        }
        else
        {
            Debug.Log("[UpgradePanelBuilder] Game scene had unsaved changes - panel added, save the scene to keep it.");
        }

        if (openedHere)
        {
            EditorSceneManager.CloseScene(scene, true);
        }

        Debug.Log("[UpgradePanelBuilder] Upgrade panel built, starting coins set to 0.");
    }

    // ---------------------------------------------------------------- layout

    static void BuildPanel(Transform canvas)
    {
        RectTransform root = NewRect(RootName, canvas);
        Stretch(root);

        // Draw under the Victory / Game Over screen.
        Transform endScreen = canvas.Find("EndScreen");
        if (endScreen != null)
        {
            root.SetSiblingIndex(endScreen.GetSiblingIndex());
        }
        else
        {
            root.SetSiblingIndex(canvas.childCount - 1);
        }

        UpgradeShop shop = root.gameObject.AddComponent<UpgradeShop>();
        shop.upgrades = DefaultUpgrades();

        // UPGRADES button, bottom-right.
        Button open = PillButton("UpgradesButton", root, "UPGRADES", buttonPurple, new Vector2(340f, 96f), 40f);
        RectTransform openRt = open.GetComponent<RectTransform>();
        openRt.anchorMin = new Vector2(1f, 0f);
        openRt.anchorMax = new Vector2(1f, 0f);
        openRt.pivot = new Vector2(1f, 0f);
        openRt.anchoredPosition = new Vector2(-40f, 36f);
        shop.openButton = open;

        // "!" badge in the button's top-right corner.
        Image badge = AddImage("AffordableBadge", open.transform, pillFlat, Hex("#5FC23F"));
        badge.raycastTarget = false;
        RectTransform badgeRt = badge.rectTransform;
        badgeRt.anchorMin = new Vector2(1f, 1f);
        badgeRt.anchorMax = new Vector2(1f, 1f);
        badgeRt.sizeDelta = new Vector2(46f, 46f);
        badgeRt.anchoredPosition = new Vector2(-14f, -6f);
        badge.gameObject.AddComponent<Outline>().effectColor = Hex("#1E3A12");
        TextMeshProUGUI bang = AddText("Label", badge.transform, "!", 34f, Color.white);
        bang.fontStyle = FontStyles.Bold;
        Stretch(bang.rectTransform);
        shop.affordableBadge = badge.gameObject;

        // Panel: dark background + window.
        Image dim = AddImage("Panel", root, null, new Color(0f, 0f, 0f, 0.6f));
        Stretch(dim.rectTransform);
        shop.panel = dim.gameObject;

        Image window = AddImage("Window", dim.transform, roundedRect, panelPurple);
        window.type = Image.Type.Sliced;
        Outline outline = window.gameObject.AddComponent<Outline>();
        outline.effectColor = frameOrange;
        outline.effectDistance = new Vector2(4f, -4f);
        window.rectTransform.sizeDelta = new Vector2(1060f, 930f);

        TextMeshProUGUI title = AddText("Title", window.transform, "UPGRADES", 64f, Color.white);
        title.fontSharedMaterial = titleMaterial;
        RectTransform titleRt = title.rectTransform;
        titleRt.anchorMin = new Vector2(0f, 1f);
        titleRt.anchorMax = new Vector2(1f, 1f);
        titleRt.pivot = new Vector2(0.5f, 1f);
        titleRt.sizeDelta = new Vector2(0f, 100f);
        titleRt.anchoredPosition = new Vector2(0f, -18f);

        // Coins in the window's top-right corner.
        RectTransform coins = NewRect("Coins", window.transform);
        coins.anchorMin = new Vector2(1f, 1f);
        coins.anchorMax = new Vector2(1f, 1f);
        coins.pivot = new Vector2(1f, 1f);
        coins.sizeDelta = new Vector2(240f, 70f);
        coins.anchoredPosition = new Vector2(-36f, -34f);

        Image coinImg = AddImage("Icon", coins, coinIcon, Color.white);
        coinImg.preserveAspect = true;
        RectTransform coinImgRt = coinImg.rectTransform;
        coinImgRt.anchorMin = new Vector2(0f, 0.5f);
        coinImgRt.anchorMax = new Vector2(0f, 0.5f);
        coinImgRt.pivot = new Vector2(0f, 0.5f);
        coinImgRt.sizeDelta = new Vector2(58f, 58f);

        TextMeshProUGUI coinText = AddText("Amount", coins, "0", 48f, Color.white);
        coinText.fontSharedMaterial = titleMaterial;
        coinText.alignment = TextAlignmentOptions.Right;
        Stretch(coinText.rectTransform);
        coinText.rectTransform.offsetMin = new Vector2(66f, 0f);
        shop.coinsText = coinText;

        // Rows, one under the other.
        RectTransform list = NewRect("Rows", window.transform);
        list.anchorMin = new Vector2(0f, 0f);
        list.anchorMax = new Vector2(1f, 1f);
        list.offsetMin = new Vector2(36f, 130f);
        list.offsetMax = new Vector2(-36f, -126f);
        VerticalLayoutGroup layout = list.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 10f;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        shop.rowContainer = list;
        shop.rowTemplate = BuildRowTemplate(list);

        // CLOSE, bottom-centre.
        Button close = PillButton("CloseButton", window.transform, "CLOSE", buttonPurple, new Vector2(300f, 90f), 40f);
        RectTransform closeRt = close.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(0.5f, 0f);
        closeRt.anchorMax = new Vector2(0.5f, 0f);
        closeRt.pivot = new Vector2(0.5f, 0f);
        closeRt.anchoredPosition = new Vector2(0f, 26f);
        shop.closeButton = close;

        dim.gameObject.SetActive(false);
    }

    // The hidden row that UpgradeShop copies once per upgrade.
    static UpgradeRow BuildRowTemplate(Transform parent)
    {
        Image bg = AddImage("RowTemplate", parent, roundedRect, rowColor);
        bg.type = Image.Type.Sliced;
        bg.pixelsPerUnitMultiplier = 2f;
        bg.gameObject.AddComponent<LayoutElement>().preferredHeight = 86f;
        UpgradeRow row = bg.gameObject.AddComponent<UpgradeRow>();

        Image icon = AddImage("Icon", bg.transform, null, Color.white);
        icon.preserveAspect = true;
        icon.raycastTarget = false;
        RectTransform iconRt = icon.rectTransform;
        iconRt.anchorMin = new Vector2(0f, 0.5f);
        iconRt.anchorMax = new Vector2(0f, 0.5f);
        iconRt.pivot = new Vector2(0f, 0.5f);
        iconRt.sizeDelta = new Vector2(70f, 70f);
        iconRt.anchoredPosition = new Vector2(14f, 0f);
        row.icon = icon;

        TextMeshProUGUI name = AddText("Name", bg.transform, "Damage", 32f, Color.white);
        name.fontStyle = FontStyles.Bold;
        name.alignment = TextAlignmentOptions.BottomLeft;
        SetAnchors(name.rectTransform, new Vector2(0f, 0.5f), new Vector2(1f, 1f), new Vector2(100f, 0f), new Vector2(-380f, -6f));
        row.nameText = name;

        TextMeshProUGUI desc = AddText("Description", bg.transform, "Click damage 10 → 15", 24f, descriptionColor);
        desc.alignment = TextAlignmentOptions.TopLeft;
        SetAnchors(desc.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0.5f), new Vector2(100f, 6f), new Vector2(-230f, -2f));
        row.descriptionText = desc;

        TextMeshProUGUI level = AddText("Level", bg.transform, "Lv 0/10", 26f, levelColor);
        level.fontStyle = FontStyles.Bold;
        level.alignment = TextAlignmentOptions.Right;
        SetAnchors(level.rectTransform, new Vector2(1f, 0.5f), new Vector2(1f, 1f), new Vector2(-380f, 0f), new Vector2(-232f, -6f));
        row.levelText = level;

        // BUY button: coin + price.
        Button buy = PillButton("BuyButton", bg.transform, "", Hex("#5FB83F"), new Vector2(200f, 66f), 34f);
        RectTransform buyRt = buy.GetComponent<RectTransform>();
        buyRt.anchorMin = new Vector2(1f, 0.5f);
        buyRt.anchorMax = new Vector2(1f, 0.5f);
        buyRt.pivot = new Vector2(1f, 0.5f);
        buyRt.anchoredPosition = new Vector2(-12f, 0f);
        row.buyButton = buy;
        row.buyImage = buy.GetComponent<Image>();

        Image coin = AddImage("Coin", buy.transform, coinIcon, Color.white);
        coin.preserveAspect = true;
        coin.raycastTarget = false;
        RectTransform coinRt = coin.rectTransform;
        coinRt.anchorMin = new Vector2(0f, 0.5f);
        coinRt.anchorMax = new Vector2(0f, 0.5f);
        coinRt.pivot = new Vector2(0f, 0.5f);
        coinRt.sizeDelta = new Vector2(40f, 40f);
        coinRt.anchoredPosition = new Vector2(22f, 2f);
        row.coinIcon = coin.gameObject;

        TextMeshProUGUI price = buy.transform.Find("Label").GetComponent<TextMeshProUGUI>();
        price.text = "20";
        price.rectTransform.offsetMin = new Vector2(46f, 4f);
        row.priceText = price;

        return row;
    }

    // Starting prices and values (they can be changed later on the Upgrades object in the scene).
    static List<UpgradeDefinition> DefaultUpgrades()
    {
        List<UpgradeDefinition> list = new List<UpgradeDefinition>();
        //               type                     name            icon           cost growth max value
        list.Add(NewUpgrade(UpgradeType.Damage,      "Damage",       "Damage",      20, 1.5f,  10, 5f));
        list.Add(NewUpgrade(UpgradeType.CritChance,  "Crit Chance",  "CritChance",  25, 1.5f,  8,  0.05f));
        list.Add(NewUpgrade(UpgradeType.CritDamage,  "Crit Damage",  "CritDamage",  30, 1.6f,  6,  0.5f));
        list.Add(NewUpgrade(UpgradeType.TowerHealth, "Tower Health", "TowerHealth", 30, 1.5f,  8,  25f));
        list.Add(NewUpgrade(UpgradeType.Armor,       "Tower Armor",  "Armor",       35, 1.6f,  5,  0.08f));
        list.Add(NewUpgrade(UpgradeType.Repair,      "Repair",       "Repair",      15, 1.25f, 0,  30f));
        list.Add(NewUpgrade(UpgradeType.GoldBonus,   "Gold Bonus",   "GoldBonus",   40, 1.7f,  5,  0.15f));
        return list;
    }

    static UpgradeDefinition NewUpgrade(UpgradeType type, string name, string icon, int cost, float growth, int max, float value)
    {
        UpgradeDefinition upgrade = new UpgradeDefinition();
        upgrade.type = type;
        upgrade.displayName = name;
        upgrade.icon = ImportSprite(IconDir + "/Upgrade_" + icon + ".png");
        upgrade.baseCost = cost;
        upgrade.costMultiplier = growth;
        upgrade.maxLevel = max;
        upgrade.valuePerLevel = value;
        return upgrade;
    }

    static void SetStartingCoins(Scene scene, int amount)
    {
        GameManager gm = null;
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            gm = go.GetComponentInChildren<GameManager>(true);
            if (gm != null)
            {
                break;
            }
        }
        if (gm == null)
        {
            return;
        }

        SerializedObject so = new SerializedObject(gm);
        so.FindProperty("startingCoins").intValue = amount;
        so.ApplyModifiedProperties();

        if (gm.coinsCounter != null)
        {
            Undo.RecordObject(gm.coinsCounter, "Coins text");
            gm.coinsCounter.text = amount.ToString();
            EditorUtility.SetDirty(gm.coinsCounter);
        }
    }

    // ---------------------------------------------------------------- pieces

    // Rounded purple button with a shine on top and a label.
    static Button PillButton(string name, Transform parent, string label, Color color, Vector2 size, float fontSize)
    {
        Image img = AddImage(name, parent, pill, color);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = pill.rect.height / size.y; // round caps
        img.rectTransform.sizeDelta = size;

        Shadow shadow = img.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.08f, 0.01f, 0.12f, 0.75f);
        shadow.effectDistance = new Vector2(0f, -5f);

        Image gloss = AddImage("Gloss", img.transform, pillFlat, new Color(1f, 1f, 1f, 0.22f));
        gloss.type = Image.Type.Sliced;
        gloss.raycastTarget = false;
        SetAnchors(gloss.rectTransform, new Vector2(0.07f, 0.54f), new Vector2(0.93f, 0.88f), Vector2.zero, Vector2.zero);
        gloss.pixelsPerUnitMultiplier = pillFlat.rect.height / (size.y * 0.34f);

        TextMeshProUGUI text = AddText("Label", img.transform, label, fontSize, Color.white);
        text.fontSharedMaterial = titleMaterial;
        text.characterSpacing = 2f;
        Stretch(text.rectTransform);
        text.rectTransform.offsetMin = new Vector2(0f, 4f);

        Button button = img.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        ColorBlock colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        colors.disabledColor = Color.white; // UpgradeRow colours disabled buttons itself
        colors.fadeDuration = 0.08f;
        button.colors = colors;

        img.gameObject.AddComponent<ButtonHoverScale>();
        return button;
    }

    static RectTransform NewRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    static Image AddImage(string name, Transform parent, Sprite sprite, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        return img;
    }

    static TextMeshProUGUI AddText(string name, Transform parent, string value, float size, Color color)
    {
        RectTransform rt = NewRect(name, parent);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = font;
        t.text = value;
        t.fontSize = size;
        t.color = color;
        t.alignment = TextAlignmentOptions.Center;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.overflowMode = TextOverflowModes.Ellipsis;
        t.raycastTarget = false;
        return t;
    }

    // Fills the whole parent.
    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void SetAnchors(RectTransform rt, Vector2 min, Vector2 max, Vector2 offsetMin, Vector2 offsetMax)
    {
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
    }

    static Canvas FindCanvas(Scene scene)
    {
        foreach (GameObject go in scene.GetRootGameObjects())
        {
            Canvas found = go.GetComponentInChildren<Canvas>(true);
            if (found != null)
            {
                return found;
            }
        }
        return null;
    }

    static bool LoadAssets()
    {
        pill = AssetDatabase.LoadAssetAtPath<Sprite>(GenDir + "/MenuPill.png");
        pillFlat = AssetDatabase.LoadAssetAtPath<Sprite>(GenDir + "/PillFlat.png");
        roundedRect = AssetDatabase.LoadAssetAtPath<Sprite>(GenDir + "/RoundedRect.png");
        titleMaterial = AssetDatabase.LoadAssetAtPath<Material>(GenDir + "/MenuButtonText.mat");
        coinIcon = AssetDatabase.LoadAssetAtPath<Sprite>(CoinIconPath);
        font = TMP_Settings.defaultFontAsset;

        if (pill == null || pillFlat == null || roundedRect == null || titleMaterial == null)
        {
            Debug.LogError("[UpgradePanelBuilder] Main menu sprites missing in " + GenDir +
                           ". Run Tools > Doomspire > Build Main Menu Scene once first.");
            return false;
        }
        return true;
    }

    // Loads an icon and makes sure it is imported as a sprite.
    static Sprite ImportSprite(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            return null;
        }

        if (importer.textureType != TextureImporterType.Sprite || importer.mipmapEnabled || !importer.alphaIsTransparency)
        {
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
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
}
