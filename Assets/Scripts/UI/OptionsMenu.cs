using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Options panel for display, audio and gameplay settings.
/// Changes are pending until APPLY. Audio is previewed live and restored if the panel closes without applying.
/// In the editor, Apply previews the resolution in Game View.
/// </summary>
public class OptionsMenu : MonoBehaviour
{
    // Common 16:9 sizes; only those that fit the monitor are shown, plus the monitor's native size.
    private static readonly Vector2Int[] CommonResolutions =
    {
        new Vector2Int(960, 540),
        new Vector2Int(1280, 720),
        new Vector2Int(1600, 900),
        new Vector2Int(1920, 1080),
        new Vector2Int(2560, 1440),
        new Vector2Int(3840, 2160),
    };

    [SerializeField] private Toggle fullscreenToggle;
    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private Toggle damageNumbersToggle;
    [SerializeField] private Toggle screenShakeToggle;
    [SerializeField] private Button applyButton;

    private Slider musicSlider;
    private Slider effectsSlider;

    private readonly List<Vector2Int> resolutions = new List<Vector2Int>();

    private struct State
    {
        public bool fullscreen;
        public int resolution;
        public bool damageNumbers;
        public bool screenShake;
        public int musicVolume;
        public int effectsVolume;
    }

    private State applied;
    private State pending;
    private bool resolutionPreviewPending;

    private static Sprite checkmark;
    private static readonly Color Cream = new Color32(255, 239, 193, 255);
    private static readonly Color Gold = new Color32(247, 186, 69, 255);
    private static readonly Color DeepPurple = new Color32(45, 17, 66, 255);

    internal static GameObject CreatePauseWindow(Transform parent, UnityEngine.Events.UnityAction goBack)
    {
        RectTransform root = AudioVolumeSlider.Rect("OptionsPanel", parent);
        root.gameObject.SetActive(false);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = Vector2.zero;
        root.offsetMax = Vector2.zero;

        RectTransform window = AudioVolumeSlider.Rect("Window", root);
        window.sizeDelta = new Vector2(1000f, 760f);
        AddControlImage(window, DeepPurple);

        TMP_Text title = AddOptionLabel("Title", "OPTIONS", window, 56f);
        title.rectTransform.anchorMin = new Vector2(0f, 1f);
        title.rectTransform.anchorMax = new Vector2(1f, 1f);
        title.rectTransform.sizeDelta = new Vector2(0f, 110f);
        title.rectTransform.anchoredPosition = new Vector2(0f, -85f);

        RectTransform rows = AudioVolumeSlider.Rect("Rows", window);
        rows.anchorMin = new Vector2(0f, 1f);
        rows.anchorMax = new Vector2(1f, 1f);
        rows.pivot = new Vector2(0.5f, 1f);
        rows.sizeDelta = new Vector2(-160f, 416f);
        rows.anchoredPosition = new Vector2(0f, -160f);
        var layout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var options = root.gameObject.AddComponent<OptionsMenu>();
        options.fullscreenToggle = AddOptionToggle(rows, "Fullscreen", options.SetFullscreen);
        options.resolutionDropdown = AddOptionResolution(rows, options);
        options.damageNumbersToggle = AddOptionToggle(rows, "Show Damage Numbers", options.SetShowDamageNumbers);
        options.screenShakeToggle = AddOptionToggle(rows, "Screen Shake", options.SetScreenShake);
        AddOptionButton(window, "ResetButton", "RESET", -310f, options.ResetToDefaults);
        options.applyButton = AddOptionButton(window, "ApplyButton", "APPLY", 0f, options.Apply);
        AddOptionButton(window, "BackButton", "BACK", 310f, goBack);

        return root.gameObject;
    }

    private static Toggle AddOptionToggle(Transform parent, string caption, UnityEngine.Events.UnityAction<bool> changed)
    {
        RectTransform row = AddOptionRow(parent, caption);
        RectTransform control = AudioVolumeSlider.Rect("Toggle", row);
        PlaceRight(control, new Vector2(60f, 60f));
        Image background = AddControlImage(control, DeepPurple);
        RectTransform mark = AudioVolumeSlider.Rect("Checkmark", control);
        mark.sizeDelta = new Vector2(42f, 42f);
        Image check = AddControlImage(mark, Gold);
        check.raycastTarget = false;

        var toggle = control.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = background;
        toggle.graphic = check;
        toggle.onValueChanged.AddListener(changed);
        return toggle;
    }

    private static TMP_Dropdown AddOptionResolution(Transform parent, OptionsMenu options)
    {
        RectTransform row = AddOptionRow(parent, "Resolution");
        Sprite rounded = DoomspireVictoryOverlay.GetRoundedSprite();
        GameObject control = TMP_DefaultControls.CreateDropdown(new TMP_DefaultControls.Resources
        {
            standard = rounded,
            background = rounded,
            inputField = rounded,
            knob = rounded,
            checkmark = rounded,
            mask = rounded
        });
        control.transform.SetParent(row, false);
        PlaceRight((RectTransform)control.transform, new Vector2(400f, 60f));

        var dropdown = control.GetComponent<TMP_Dropdown>();
        dropdown.captionText.fontSize = 32f;
        dropdown.captionText.rectTransform.offsetMin = new Vector2(24f, 0f);
        dropdown.captionText.rectTransform.offsetMax = new Vector2(-58f, 0f);
        dropdown.itemText.fontSize = 28f;
        dropdown.itemText.rectTransform.offsetMin = new Vector2(42f, 0f);
        dropdown.template.sizeDelta = new Vector2(0f, 230f);

        if (control.transform.Find("Arrow") is RectTransform arrow)
        {
            arrow.GetComponent<Image>().enabled = false;
            TMP_Text chevron = AddOptionLabel("Chevron", "v", arrow, 26f);
            chevron.rectTransform.sizeDelta = new Vector2(32f, 32f);
            chevron.color = Gold;
        }

        dropdown.onValueChanged.AddListener(options.SetResolution);
        return dropdown;
    }

    private static RectTransform AddOptionRow(Transform parent, string caption)
    {
        RectTransform row = AudioVolumeSlider.Rect(caption + "Row", parent);
        row.gameObject.AddComponent<LayoutElement>().preferredHeight = 61f;

        TMP_Text label = AddOptionLabel("Label", caption, row, 36f);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = Vector2.zero;
        return row;
    }

    private static Button AddOptionButton(Transform parent, string name, string caption, float x,
        UnityEngine.Events.UnityAction clicked)
    {
        RectTransform rect = AudioVolumeSlider.Rect(name, parent);
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(270f, 96f);
        rect.anchoredPosition = new Vector2(x, 93f);
        Image image = AddControlImage(rect, new Color32(121, 32, 159, 255));
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(clicked);
        var label = AddOptionLabel("Label", caption, rect, 38f);
        label.rectTransform.sizeDelta = rect.sizeDelta;
        return button;
    }

    private static TMP_Text AddOptionLabel(string name, string caption, Transform parent, float fontSize)
    {
        var label = AudioVolumeSlider.Rect(name, parent).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = caption;
        label.fontSize = fontSize;
        label.alignment = TextAlignmentOptions.Center;
        label.raycastTarget = false;
        StyleText(label);
        return label;
    }

    private static Image AddControlImage(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = DoomspireVictoryOverlay.GetRoundedSprite();
        image.type = Image.Type.Sliced;
        image.color = color;
        return image;
    }

    private static void PlaceRight(RectTransform rect, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = Vector2.zero;
    }

    private void Awake()
    {
        foreach (Button button in GetComponentsInChildren<Button>(true))
        {
            if (button.name is "ResetButton" or "ApplyButton" or "BackButton")
                DoomspireTypography.ApplyGemButton(button);
        }

        StyleWindow();
        StyleResolutionDropdown();
        StyleToggle(fullscreenToggle);
        StyleToggle(damageNumbersToggle);
        StyleToggle(screenShakeToggle);
        AddAudioRows();
    }

    private void StyleWindow()
    {
        if (transform.Find("Window") is not RectTransform window)
            return;

        StyleFrame(window.GetComponent<Image>(), new Color32(57, 23, 79, 255));
        if (window.Find("Title") is not RectTransform titleRect ||
            !titleRect.TryGetComponent(out TMP_Text title))
            return;

        StyleText(title);
        if (applyButton != null && applyButton.targetGraphic is Image buttonArt && buttonArt.sprite != null)
        {
            var banner = AudioVolumeSlider.Rect("Options title frame", window);
            banner.SetSiblingIndex(titleRect.GetSiblingIndex());
            banner.anchorMin = banner.anchorMax = new Vector2(0.5f, 1f);
            banner.sizeDelta = new Vector2(415f, 100f);
            banner.anchoredPosition = new Vector2(0f, -85f);
            var image = banner.gameObject.AddComponent<Image>();
            image.sprite = buttonArt.sprite;
            image.raycastTarget = false;
        }
        title.fontSize = 56f;
        title.characterSpacing = 2f;
    }

    private static void StyleFrame(Image image, Color color)
    {
        if (image == null)
            return;

        image.color = color;
        if (!image.TryGetComponent(out Outline border))
            border = image.gameObject.AddComponent<Outline>();
        border.effectColor = Gold;
        border.effectDistance = new Vector2(2f, -2f);
    }

    private static void StyleText(TMP_Text label)
    {
        if (label == null)
            return;

        DoomspireTypography.Apply(label, true);
        label.color = Cream;
    }

    private void StyleResolutionDropdown()
    {
        if (resolutionDropdown == null)
            return;

        StyleFrame(resolutionDropdown.targetGraphic as Image, new Color32(99, 37, 132, 255));
        StyleText(resolutionDropdown.captionText);
        StyleText(resolutionDropdown.itemText);
        if (resolutionDropdown.transform.Find("Arrow")?.GetComponent<Image>() is Image arrow)
            arrow.color = Gold;

        RectTransform template = resolutionDropdown.template;
        if (template != null)
        {
            StyleFrame(template.GetComponent<Image>(), DeepPurple);
            var scrollbar = template.GetComponent<ScrollRect>()?.verticalScrollbar;
            if (scrollbar != null && scrollbar.targetGraphic is Image handle)
                handle.color = Gold;
        }

        var item = resolutionDropdown.itemText?.GetComponentInParent<Toggle>();
        StyleToggle(item);
    }

    private void AddAudioRows()
    {
        if (screenShakeToggle == null ||
            screenShakeToggle.transform.parent?.parent is not RectTransform rows ||
            !rows.TryGetComponent(out VerticalLayoutGroup layout))
            return;

        rows.sizeDelta = new Vector2(rows.sizeDelta.x, 416f);
        layout.spacing = 10f;
        foreach (Transform row in rows)
        {
            StyleText(row.Find("Label")?.GetComponent<TMP_Text>());
            if (row.TryGetComponent(out LayoutElement element))
                element.preferredHeight = 61f;
        }

        musicSlider = AddAudioRow("Music", value =>
        {
            pending.musicVolume = value;
            BattleAudio.PreviewMusicVolume(value);
            UpdateApplyButton();
        });
        effectsSlider = AddAudioRow("Sound Effects", value =>
        {
            pending.effectsVolume = value;
            BattleAudio.PreviewEffectsVolume(value);
            UpdateApplyButton();
        });

        Slider AddAudioRow(string label, System.Action<int> onChanged)
        {
            var row = AudioVolumeSlider.Rect(label, rows);
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 61f;
            return AudioVolumeSlider.Create(row, label, 420, onChanged);
        }
    }

    private static void StyleToggle(Toggle toggle)
    {
        if (toggle == null || toggle.graphic is not Image image)
            return;

        if (toggle.targetGraphic is Image background)
        {
            StyleFrame(background, background.transform == toggle.transform ? new Color32(100, 39, 135, 255) : DeepPurple);
            var colors = toggle.colors;
            colors.highlightedColor = new Color32(240, 190, 255, 255);
            colors.selectedColor = colors.highlightedColor;
            colors.pressedColor = new Color32(197, 137, 230, 255);
            toggle.colors = colors;
        }

        if (checkmark == null)
            checkmark = CreateCheckmark();

        image.sprite = checkmark;
        image.type = Image.Type.Simple;
        image.preserveAspect = true;
        image.color = Gold;
    }

    private static Sprite CreateCheckmark()
    {
        const int size = 32;
        var pixels = new Color32[size * size];
        var start = new Vector2(6f, 15f);
        var bend = new Vector2(13f, 8f);
        var end = new Vector2(26f, 24f);

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                var point = new Vector2(x + 0.5f, y + 0.5f);
                float distance = Mathf.Min(DistanceToStroke(point, start, bend), DistanceToStroke(point, bend, end));
                byte alpha = (byte)Mathf.RoundToInt(255f * Mathf.Clamp01(3f - distance));
                pixels[y * size + x] = new Color32(255, 255, 255, alpha);
            }
        }

        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    private static float DistanceToStroke(Vector2 point, Vector2 from, Vector2 to)
    {
        Vector2 segment = to - from;
        float position = Mathf.Clamp01(Vector2.Dot(point - from, segment) / segment.sqrMagnitude);
        return Vector2.Distance(point, from + segment * position);
    }

    private void OnEnable()
    {
        BuildResolutionList();
        applied = new State
        {
            fullscreen = GameSettings.Fullscreen,
            resolution = ClosestResolution(GameSettings.Resolution),
            damageNumbers = GameSettings.ShowDamageNumbers,
            screenShake = GameSettings.ScreenShake,
            musicVolume = BattleAudio.MusicVolume,
            effectsVolume = BattleAudio.EffectsVolume,
        };
        pending = applied;
        resolutionPreviewPending = Application.isEditor &&
            resolutions[applied.resolution] != new Vector2Int(Screen.width, Screen.height);
        SyncUI();
    }

    private void OnDisable() => BattleAudio.RestoreSavedVolumes();

    // ---- called by the controls (only change pending values) ----

    public void SetFullscreen(bool on) { pending.fullscreen = on; UpdateApplyButton(); }
    public void SetResolution(int index) { pending.resolution = index; UpdateApplyButton(); }
    public void SetShowDamageNumbers(bool on) { pending.damageNumbers = on; UpdateApplyButton(); }
    public void SetScreenShake(bool on) { pending.screenShake = on; UpdateApplyButton(); }

    public void ResetToDefaults()
    {
        pending = new State
        {
            fullscreen = true,
            resolution = 0, // list is sorted largest first, so 0 = native
            damageNumbers = GameSettings.DefaultShowDamageNumbers,
            screenShake = GameSettings.DefaultScreenShake,
            musicVolume = BattleAudio.DefaultVolume,
            effectsVolume = BattleAudio.DefaultVolume,
        };
        BattleAudio.PreviewMusicVolume(pending.musicVolume);
        BattleAudio.PreviewEffectsVolume(pending.effectsVolume);
        SyncUI();
    }

    public void Apply()
    {
        bool displayChanged = resolutionPreviewPending || pending.fullscreen != applied.fullscreen ||
            pending.resolution != applied.resolution;
        if (displayChanged && pending.resolution >= 0 && pending.resolution < resolutions.Count)
            GameSettings.SetDisplay(resolutions[pending.resolution], pending.fullscreen);

        if (pending.damageNumbers != applied.damageNumbers) GameSettings.ShowDamageNumbers = pending.damageNumbers;
        if (pending.screenShake != applied.screenShake) GameSettings.ScreenShake = pending.screenShake;

        if (pending.musicVolume != applied.musicVolume || pending.effectsVolume != applied.effectsVolume)
        {
            BattleAudio.MusicVolume = pending.musicVolume;
            BattleAudio.EffectsVolume = pending.effectsVolume;
            PlayerPrefs.Save();
        }

        applied = pending;
        resolutionPreviewPending = false;
        UpdateApplyButton();
    }

    // ---- helpers ----

    private void SyncUI()
    {
        if (fullscreenToggle) fullscreenToggle.SetIsOnWithoutNotify(pending.fullscreen);
        if (damageNumbersToggle) damageNumbersToggle.SetIsOnWithoutNotify(pending.damageNumbers);
        if (screenShakeToggle) screenShakeToggle.SetIsOnWithoutNotify(pending.screenShake);
        if (musicSlider) musicSlider.SetValueWithoutNotify(pending.musicVolume);
        if (effectsSlider) effectsSlider.SetValueWithoutNotify(pending.effectsVolume);
        if (resolutionDropdown)
        {
            resolutionDropdown.SetValueWithoutNotify(pending.resolution);
            resolutionDropdown.RefreshShownValue();
        }
        UpdateApplyButton();
    }

    private void UpdateApplyButton()
    {
        if (applyButton) applyButton.interactable = resolutionPreviewPending || !pending.Equals(applied);
    }

    private void BuildResolutionList()
    {
        var display = Screen.mainWindowDisplayInfo;
        var native = new Vector2Int(display.width, display.height);
        if (native.x <= 0 || native.y <= 0)
            native = new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);

        if (native.x <= 0 || native.y <= 0)
            native = new Vector2Int(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));

        resolutions.Clear();
        resolutions.Add(native);
        for (int i = CommonResolutions.Length - 1; i >= 0; i--)
        {
            Vector2Int size = CommonResolutions[i];
            if (size != native && size.x <= native.x && size.y <= native.y)
                resolutions.Add(size);
        }

        if (resolutionDropdown == null)
            return;

        var labels = new List<string>();
        foreach (Vector2Int size in resolutions)
            labels.Add($"{size.x} x {size.y}");

        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(labels);
    }

    private int ClosestResolution(Vector2Int size)
    {
        int best = 0;
        for (int i = 1; i < resolutions.Count; i++)
        {
            if ((resolutions[i] - size).sqrMagnitude < (resolutions[best] - size).sqrMagnitude)
                best = i;
        }
        return best;
    }
}
