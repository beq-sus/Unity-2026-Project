using TMPro;
using UnityEngine;
using UnityEngine.UI;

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