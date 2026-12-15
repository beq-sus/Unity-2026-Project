using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

// Подключает кнопки навигации в сцене боя, не меняя саму сцену Game и GameManager:
//   BackButton -> battle pause menu.
//   MainMenuButton          -> главное меню (MainMenu)
// Работает автоматически при загрузке сцены Game, ставить в сцену ничего не нужно.
public static class GameSceneNavigation
{
    private static readonly Sprite[] HudIcons = new Sprite[3];
    private static Sprite pauseIcon;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneNames.GameScene)
            return;

        foreach (GameObject root in scene.GetRootGameObjects())
        {
            StyleBattleHud(root);
            // true — включая выключенные объекты (EndScreen скрыт до конца боя).
            foreach (Button button in root.GetComponentsInChildren<Button>(true))
            {
                if (button.name == "BackButton")
                {
                    SetUpPauseButton(button);
                }
                else if (button.name is "MainMenuButton" or "RestartButton")
                {
                    DoomspireTypography.ApplyGemButton(button);
                    if (button.name == "MainMenuButton")
                        Bind(button, SceneNames.MainMenu);
                }
                else if (button.name == "UpgradesButton" && !DoomspireTypography.ApplyGemButton(button))
                    OutlineButton(button);
            }
        }
    }

    internal static void StyleCoin(Image image)
    {
        if (image == null)
            return;

        LoadHudIcons();
        if (HudIcons[1] != null)
            ApplyHudIcon(image, HudIcons[1]);
    }

    private static void LoadHudIcons()
    {
        if (HudIcons[0] == null)
        {
            Texture2D artwork = Resources.Load<Texture2D>("Doomspire/BattleHudIcons");
            if (artwork != null)
            {
                float cell = artwork.width / 3f;
                for (int i = 0; i < HudIcons.Length; i++)
                {
                    Rect crop = new Rect(cell * (i + 0.08f), artwork.height * 0.1f,
                        cell * 0.84f, artwork.height * 0.8f);
                    HudIcons[i] = Sprite.Create(artwork, crop, new Vector2(0.5f, 0.5f));
                }
            }
        }
    }

    private static void StyleBattleHud(GameObject root)
    {
        LoadHudIcons();
        foreach (Image icon in root.GetComponentsInChildren<Image>(true))
        {
            int index = icon.name switch
            {
                "Health" => 0,
                "MoneyIcon" => 1,
                "SkullIcon" => 2,
                _ => -1
            };
            if (index < 0 || HudIcons[index] == null)
                continue;

            ApplyHudIcon(icon, HudIcons[index]);
        }

        foreach (TMP_Text label in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (label.name == "WaveText")
            {
                Vector2 position = label.rectTransform.anchoredPosition;
                label.rectTransform.anchoredPosition = new Vector2(position.x, position.y - 32f);
            }
        }
    }

    private static void ApplyHudIcon(Image icon, Sprite sprite)
    {
        icon.sprite = sprite;
        icon.color = Color.white;
        icon.type = Image.Type.Simple;
        icon.preserveAspect = true;
    }

    private static void OutlineButton(Button button)
    {
        if (button.targetGraphic is not Image image)
            return;

        Outline outline = image.GetComponent<Outline>();
        if (outline == null)
            outline = image.gameObject.AddComponent<Outline>();

        outline.effectColor = new Color32(55, 26, 39, 255);
        outline.effectDistance = new Vector2(3f, -3f);
        outline.useGraphicAlpha = true;
    }

    private static void SetUpPauseButton(Button button)
    {
        if (button.GetComponentInParent<Canvas>() == null)
            return;

        // The pause button owns a new action, independent of the old back navigation.
        button.onClick = new Button.ButtonClickedEvent();
        button.gameObject.AddComponent<BattlePauseMenu>().Configure(button);

        if (button.targetGraphic is not Image image)
            return;

        if (pauseIcon == null)
        {
            Texture2D texture = Resources.Load<Texture2D>("Doomspire/BattlePauseButton");
            if (texture != null)
                pauseIcon = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                    new Vector2(0.5f, 0.5f));
        }

        ((RectTransform)button.transform).sizeDelta = new Vector2(110f, 108f);
        if (pauseIcon != null)
        {
            image.sprite = pauseIcon;
            image.type = Image.Type.Simple;
            image.color = Color.white;
            image.preserveAspect = true;
            foreach (Transform child in button.transform)
                child.gameObject.SetActive(false);
        }
        else
        {
            DoomspireTypography.ApplyGemButton(button);
            TMP_Text caption = button.GetComponentInChildren<TMP_Text>();
            if (caption != null)
                caption.text = "II";
        }
    }
    static void Bind(Button button, string sceneName)
    {
        // Если Сердар позже сам подключит кнопку в Inspector — не дублируем.
        if (button.onClick.GetPersistentEventCount() > 0)
            return;

        button.onClick.AddListener(() => SceneNames.TryLoad(sceneName));
    }
}
