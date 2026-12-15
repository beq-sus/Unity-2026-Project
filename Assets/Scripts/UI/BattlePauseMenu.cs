using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

internal sealed class BattlePauseMenu : MonoBehaviour
{
    internal static bool IsOpen { get; private set; }

    private RectTransform overlay;
    private TMP_Text exitLabel;
    private Slider musicSlider;
    private Slider effectsSlider;
    private bool confirmingExit;
    private float previousTimeScale;

    internal void Configure(Button pauseButton)
    {
        pauseButton.onClick.AddListener(TogglePause);
        Canvas canvas = pauseButton.GetComponentInParent<Canvas>().rootCanvas;
        overlay = CreateRect("Battle Pause", canvas.transform, Vector2.zero, Vector2.zero);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;

        var pauseCanvas = overlay.gameObject.AddComponent<Canvas>();
        pauseCanvas.overrideSorting = true;
        pauseCanvas.sortingLayerID = canvas.sortingLayerID;
        pauseCanvas.sortingOrder = 200;
        overlay.gameObject.AddComponent<GraphicRaycaster>();
        AddImage(overlay, new Color32(15, 7, 24, 185));
        var frame = CreateRect("Frame", overlay, new Vector2(660, 650), Vector2.zero);
        AddRoundedPanel(frame, new Color32(218, 145, 44, 255));
        var panel = CreateRect("Panel", frame, new Vector2(652, 642), Vector2.zero);
        AddRoundedPanel(panel, new Color32(53, 22, 73, 255));
        MakeLabel(panel, "PAUSED", new Vector2(560, 76), new Vector2(0, 252), 64);
        musicSlider = MakeVolumeRow(panel, "MUSIC", 145, value => BattleAudio.MusicVolume = value);
        effectsSlider = MakeVolumeRow(panel, "SOUND EFFECTS", 58, value =>
        {
            BattleAudio.EffectsVolume = value;
            BattleAudio.PreviewEffectsVolume(value);
        });
        MakeSetting(panel, "SCREEN SHAKE", -29, () => GameSettings.ScreenShake, value => GameSettings.ScreenShake = value);
        MakeButton(panel, "RESUME", new Vector2(420, 77), new Vector2(0, -155), Close);
        exitLabel = MakeButton(panel, "LEVEL SELECT", new Vector2(420, 77), new Vector2(0, -250), ExitToMap);
        overlay.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (IsOpen && GameManager.Instance != null && GameManager.Instance.IsGameEnded)
        {
            Close();
            return;
        }

        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            TogglePause();
    }

    private void TogglePause()
    {
        if (IsOpen)
        {
            Close();
            return;
        }

        if (overlay == null || UpgradeShop.IsOpen || Time.timeScale <= 0f ||
            (GameManager.Instance != null && GameManager.Instance.IsGameEnded))
            return;

        previousTimeScale = Time.timeScale;
        IsOpen = true;
        Time.timeScale = 0f;
        confirmingExit = false;
        exitLabel.text = "LEVEL SELECT";
        musicSlider.SetValueWithoutNotify(BattleAudio.MusicVolume);
        effectsSlider.SetValueWithoutNotify(BattleAudio.EffectsVolume);
        overlay.SetAsLastSibling();
        overlay.gameObject.SetActive(true);
        UnityEngine.EventSystems.EventSystem.current?.SetSelectedGameObject(null);
    }

    private void Close()
    {
        if (!IsOpen)
            return;

        IsOpen = false;
        PlayerPrefs.Save();
        if (overlay != null)
            overlay.gameObject.SetActive(false);
        if (GameManager.Instance == null || !GameManager.Instance.IsGameEnded)
            Time.timeScale = previousTimeScale;
    }

    private void OnDestroy() => Close();

    private void ExitToMap()
    {
        if (!confirmingExit)
        {
            confirmingExit = true;
            exitLabel.text = "CONFIRM EXIT";
            return;
        }

        if (!SceneNames.TryLoad(SceneNames.LevelSelect))
            return;
        Close();
    }

    private static Slider MakeVolumeRow(Transform panel, string label, float y, System.Action<int> write)
    {
        var row = CreateRect(label, panel, new Vector2(560, 70), new Vector2(0, y));
        return AudioVolumeSlider.Create(row, label, 280, write);
    }

    private static void MakeSetting(Transform panel, string label, float y, System.Func<bool> read, System.Action<bool> write)
    {
        TMP_Text caption = MakeLabel(panel, label, new Vector2(350, 70), new Vector2(-85, y), 39);
        caption.alignment = TextAlignmentOptions.MidlineLeft;
        TMP_Text value = null;
        value = MakeButton(panel, read() ? "ON" : "OFF", new Vector2(160, 65), new Vector2(175, y), () =>
        {
            write(!read());
            value.text = read() ? "ON" : "OFF";
            value.color = read() ? new Color32(232, 255, 171, 255) : Color.white;
        });
        value.color = read() ? new Color32(232, 255, 171, 255) : Color.white;
    }

    private static TMP_Text MakeButton(Transform parent, string text, Vector2 size, Vector2 position,
        UnityEngine.Events.UnityAction action)
    {
        RectTransform rect = CreateRect(text, parent, size, position);
        Image image = AddImage(rect, new Color32(121, 32, 159, 255));
        Button button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(action);
        DoomspireTypography.ApplyGemButton(button);
        return MakeLabel(rect, text, size - new Vector2(20f, 8f), Vector2.zero, 37);
    }

    private static TMP_Text MakeLabel(Transform parent, string text, Vector2 size, Vector2 position, float fontSize)
    {
        var label = CreateRect(text, parent, size, position).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = text;
        label.fontSize = fontSize;
        label.enableAutoSizing = true;
        label.fontSizeMin = fontSize * 0.72f;
        label.fontSizeMax = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.color = new Color32(255, 239, 193, 255);
        label.raycastTarget = false;
        DoomspireTypography.Apply(label, true);
        return label;
    }

    private static RectTransform CreateRect(string name, Transform parent, Vector2 size, Vector2 position)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = size;
        rect.anchoredPosition = position;
        return rect;
    }

    private static void AddRoundedPanel(RectTransform rect, Color color)
    {
        Image image = AddImage(rect, color);
        image.sprite = DoomspireVictoryOverlay.GetRoundedSprite();
        image.type = Image.Type.Sliced;
    }

    private static Image AddImage(RectTransform rect, Color color)
    {
        Image image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }
}
