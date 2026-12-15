using System.Collections.Generic;
using System.Linq;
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
        resolutions.AddRange(CommonResolutions.Where(r => r.x <= native.x && r.y <= native.y));
        if (!resolutions.Contains(native)) resolutions.Add(native);
        resolutions.Sort((a, b) => (b.x * b.y).CompareTo(a.x * a.y)); // largest first

        if (resolutionDropdown == null) return;
        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(resolutions.Select(v => $"{v.x} x {v.y}").ToList());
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


internal static class AudioVolumeSlider
{
    internal static Slider Create(RectTransform row, string caption, float width, System.Action<int> onChanged)
    {
        var label = Text(caption, row, TextAlignmentOptions.MidlineLeft);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = Vector2.zero;
        label.rectTransform.offsetMax = new Vector2(-width - 12f, 0f);

        var track = Rect(caption + " Slider", row);
        AnchorRight(track, new Vector2(width - 88f, 46f), -88f);
        var hitArea = track.gameObject.AddComponent<Image>();
        hitArea.color = Color.clear;

        var rail = Rect("Rail", track);
        StretchRail(rail, 0f);
        Panel(rail, new Color32(223, 154, 53, 255));
        var groove = Rect("Purple groove", rail);
        Inset(groove, 2f);
        Panel(groove, new Color32(41, 16, 59, 255));
        var area = Rect("Travel", track);
        StretchRail(area, 12f);
        var fill = Rect("Fill", area);
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = Vector2.one;
        fill.sizeDelta = Vector2.zero;
        fill.offsetMin = new Vector2(0f, 2f);
        fill.offsetMax = new Vector2(0f, -2f);
        Panel(fill, new Color32(157, 68, 215, 255));
        var sheen = Rect("Fill highlight", fill);
        sheen.anchorMin = new Vector2(0f, 0.56f);
        sheen.anchorMax = new Vector2(1f, 0.88f);
        sheen.sizeDelta = Vector2.zero;
        Panel(sheen, new Color32(222, 144, 255, 235));
        var handle = Rect("Handle", area);
        handle.sizeDelta = new Vector2(28f, 28f);
        var bezel = Rect("Gold diamond", handle);
        bezel.sizeDelta = new Vector2(23f, 23f);
        bezel.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Panel(bezel, new Color32(249, 194, 76, 255));
        var gem = Rect("Amethyst", bezel);
        Inset(gem, 3f);
        Image knob = Panel(gem, new Color32(155, 59, 213, 255));
        var gleam = Rect("Gem highlight", gem);
        gleam.sizeDelta = new Vector2(8f, 8f);
        gleam.anchoredPosition = new Vector2(-3f, 3f);
        Panel(gleam, new Color32(232, 157, 255, 230));

        var value = Text("0%", row, TextAlignmentOptions.MidlineRight);
        AnchorRight(value.rectTransform, new Vector2(78, 46), 0f);
        value.color = new Color32(255, 210, 112, 255);
        var slider = track.gameObject.AddComponent<VolumeSlider>();
        slider.Readout = value;
        slider.minValue = 0;
        slider.maxValue = 100;
        slider.wholeNumbers = true;
        slider.fillRect = fill;
        slider.handleRect = handle;
        slider.targetGraphic = knob;
        slider.onValueChanged.AddListener(amount => onChanged(Mathf.RoundToInt(amount)));
        return slider;
    }

    private static void Inset(RectTransform rect, float padding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.one * padding;
        rect.offsetMax = -Vector2.one * padding;
    }

    private static void StretchRail(RectTransform rect, float inset)
    {
        rect.anchorMin = new Vector2(0f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.sizeDelta = new Vector2(-2f * inset, 16f);
    }

    private static void AnchorRight(RectTransform rect, Vector2 size, float x)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.sizeDelta = size;
        rect.anchoredPosition = new Vector2(x, 0f);
    }

    private static Image Panel(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = DoomspireVictoryOverlay.GetRoundedSprite();
        image.type = Image.Type.Sliced;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private static TMP_Text Text(string caption, Transform parent, TextAlignmentOptions alignment)
    {
        var label = Rect(caption, parent).gameObject.AddComponent<TextMeshProUGUI>();
        label.text = caption;
        label.alignment = alignment;
        label.fontSize = 34f;
        label.enableAutoSizing = true;
        label.fontSizeMin = 23f;
        label.fontSizeMax = 34f;
        label.raycastTarget = false;
        DoomspireTypography.Apply(label, true);
        label.color = new Color32(255, 239, 193, 255);
        return label;
    }

    internal static RectTransform Rect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }
}

internal sealed class VolumeSlider : Slider
{
    internal TMP_Text Readout { get; set; }

    protected override void Set(float input, bool sendCallback = true)
    {
        base.Set(input, sendCallback);
        if (Readout != null)
            Readout.SetText("{0}%", value);
    }
}